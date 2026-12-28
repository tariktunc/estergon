using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Bir ana silah ve içindeki mermiler. Konuk kendininkini her durum paketine ekler: ölünce yere düşecek silah budur.
/// Taken: konuğun yerden son aldığı silahın numarası (son sekiz biti); eski paketler bundan anlaşılır.
/// </summary>
public readonly record struct Carried(WeaponKind Kind, int Magazine, int Reserve, byte Taken = 0, byte Look = 0)
{
    public const int Size = 6; // Write ile yazılan bayt sayısı

    public static Carried Of(Weapon gun, byte taken = 0) => new(gun.Kind, gun.Magazine, gun.Reserve, taken, gun.Look);

    public void Write(BinaryWriter w)
    {
        w.Write((byte)Kind);
        w.Write(Look);
        w.Write((byte)Mathf.Clamp(Magazine, 0, 255));
        w.Write((ushort)Mathf.Clamp(Reserve, 0, ushort.MaxValue));
        w.Write(Taken);
    }

    public static Carried Read(BinaryReader r)
    {
        return Valid(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadUInt16()) with { Taken = r.ReadByte() };
    }

    /// <summary>Ağdan gelen sayılardan geçerli bir ana silah: tanınmayan tür en yakına çekilir, tabanca ya da bıçak karabina olur, fazla mermi kırpılır.</summary>
    public static Carried Valid(int kind, int look, int magazine, int reserve)
    {
        WeaponSpec gun = Arsenal.Of(Arsenal.Known(kind));
        if (!gun.Main) gun = Arsenal.Of(WeaponKind.Carbine);
        return new Carried(gun.Kind, Mathf.Clamp(magazine, 0, gun.MagazineSize), Mathf.Clamp(reserve, 0, gun.StartReserve), Look: Looks.Valid(gun.Kind, look));
    }
}

/// <summary>Yerde duran bir silah. Numarasını oda sahibi verir, her ekranda aynıdır.</summary>
public sealed class Drop
{
    public required int Id { get; init; }
    public required Carried Gun { get; init; }
    /// <summary>Değdiği zemin noktası ve zeminin baktığı yön.</summary>
    public required Vector3 Spot { get; init; }
    public required Vector3 Normal { get; init; }
    public required float Yaw { get; init; }
    /// <summary>Kaybolmasına kalan süre (saniye).</summary>
    public required float Left { get; set; }

    /// <summary>Görünüşü: elden çıktığı yer, yerde durduğu yer ve düşmeye başlayalı geçen süre.</summary>
    public Node3D Shape { get; set; } = null!;
    public Transform3D From { get; set; }
    public Transform3D Rest { get; set; }
    public float Fallen { get; set; }
    public bool Landed { get; set; }
}

/// <summary>
/// Yerdeki silahlar. Ölenin ana silahı düşer, on saniye durur, solarak kaybolur; yanındaki oyuncu alma tuşuyla (Skills.TakeKey) alır.
/// Neyin düştüğüne ve kimin aldığına oda sahibi karar verir, konuklar gelen iletileri gösterir.
/// </summary>
public partial class Drops : Node3D
{
    public const int Max = 32;
    /// <summary>Yerde kalma süresi (saniye) ve alınabildiği en büyük uzaklık (m).</summary>
    public const float Life = 10f, Reach = 2f;

    private const float FallTime = 0.45f, FadeTime = 1f;
    /// <summary>Bakışla silah arasındaki en büyük açının (35°) kosinüsü.</summary>
    private const float InView = 0.82f;
    /// <summary>Konuğun yeri oda sahibine biraz geç gelir; uzaklık denetiminde bu kadar pay bırakılır (m).</summary>
    private const float Slack = 0.75f;
    /// <summary>Silah en çok bu kadar aşağıdaki zemine düşer; altında zemin yoksa oluşmaz (m).</summary>
    private const float Depth = 14f;

    /// <summary>Oda sahibinin konuktan aldığı son haber. Wait: verdiği ama konuğun daha eline almadığı silah.</summary>
    private readonly record struct Known(byte Life, double Time, Vector3 Position, Carried Gun, byte? Wait);

    private readonly List<Drop> _drops = []; // Eskiden yeniye
    private readonly Stack<Node3D> _free = [];
    private readonly Dictionary<Soldier, Known> _known = [];
    private readonly List<Node3D> _samples = [];
    private Match _match = null!;
    private Net? _net;
    private int _last, _warm = 10;
    private byte _taken;

    public IReadOnlyList<Drop> All => _drops;
    /// <summary>Bu bilgisayardaki oyuncunun alabileceği silah.</summary>
    public Drop? Target { get; private set; }

    public void Setup(Match match, Net? net)
    {
        _match = match;
        _net = net;
    }

    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        Assets.Load();
        for (int i = 0; i < Max; i++) _free.Push(Shape());
        foreach (GunModel gun in GunModel.All.Where(gun => Arsenal.Of(gun.Kind).Main && Arsenal.Shown(gun.Kind)).DistinctBy(gun => gun.Name))
        {
            Node3D sample = Shape();
            Dress(sample, gun.Kind);
            Fade(sample, 0.99f);
            _samples.Add(sample);
        }
    }

    // ---------------------------------------------------------------- Oda sahibinin kararları

    /// <summary>Ölen askerin ana silahı yere düşer.</summary>
    public void Leave(Soldier dead) => Put(dead, GunOf(dead));

    /// <summary>Silah hâlâ yerdeyse ve asker yanındaysa ona verir; elindeki ana silah yere düşer.</summary>
    public bool Give(Soldier soldier, int id)
    {
        if (!_match.Authority || _match.Frozen || !soldier.Alive) return false;
        if (_drops.Find(d => d.Id == id) is not { } drop || !Near(soldier, drop)) return false;
        Carried old = GunOf(soldier);
        if (soldier.Remote)
        {
            if (!_known.TryGetValue(soldier, out Known known) || known.Life != soldier.Life) known = new Known(soldier.Life, 0.0, soldier.GlobalPosition, old, null);
            _known[soldier] = known with { Gun = drop.Gun, Wait = (byte)id };
        }
        _net?.SendTaken(id, soldier.Id, drop.Gun);
        ShowTaken(id, soldier, drop.Gun);
        Put(soldier, old);
        return true;
    }

    /// <summary>Konuğun durum paketi: nerede ve ana silahında kaç mermi var?</summary>
    public void Report(Soldier soldier, double time, Vector3 position, Carried gun)
    {
        bool same = _known.TryGetValue(soldier, out Known known) && known.Life == soldier.Life;
        if (same && time <= known.Time) return; // Geç kalan paket atılır.
        // Alma haberi konuğa varmadan yola çıkmış paketteki silah eskidir, yeri doğrudur.
        bool stale = same && known.Wait is { } wait && gun.Taken != wait;
        _known[soldier] = new Known(soldier.Life, time, position, stale ? known.Gun : gun, stale ? known.Wait : null);
        if (stale || (soldier.Main.Kind, soldier.Main.Look) == (gun.Kind, gun.Look)) return;
        soldier.Main.Equip(gun.Kind, gun.Look); // Elindeki yuvayı kendi durumu söyler (Soldier.Show).
        soldier.Main.Load(gun.Magazine, gun.Reserve);
    }

    /// <summary>Askeri başkası yönetecek: eskisinin haberleri (saati de başkadır) yenisine sayılmaz.</summary>
    public void Forget(Soldier soldier) => _known.Remove(soldier);

    /// <summary>Sonradan giren konuğa yerdekileri anlatır.</summary>
    public void Describe(int peer)
    {
        foreach (Drop drop in _drops) _net!.SendDrop(drop, -1, peer);
    }

    private Carried GunOf(Soldier soldier) =>
        soldier.Remote && _known.TryGetValue(soldier, out Known known) && known.Life == soldier.Life ? known.Gun : Carried.Of(soldier.Main);

    private bool Near(Soldier soldier, Drop drop)
    {
        if (soldier.GlobalPosition.DistanceTo(drop.Spot) <= Reach) return true;
        if (!soldier.Remote) return false;
        return soldier.WasNear(drop.Spot, Reach + Slack, 60)
            || (_known.TryGetValue(soldier, out Known known) && known.Life == soldier.Life && known.Position.DistanceTo(drop.Spot) <= Reach + Slack);
    }

    private void Put(Soldier owner, Carried gun)
    {
        if (Ground(owner, gun.Kind) is not var (spot, normal, yaw)) return;
        var drop = new Drop { Id = ++_last, Gun = gun, Spot = spot, Normal = normal, Yaw = yaw, Left = Life };
        _net?.SendDrop(drop, owner.Id);
        Show(drop, owner);
    }

    /// <summary>Silahın yatacağı yer: ölenin yanı, silah değiştirenin önü. Altında zemin yoksa (haritanın dışı) boştur.</summary>
    private (Vector3 Spot, Vector3 Normal, float Yaw)? Ground(Soldier owner, WeaponKind kind)
    {
        Vector3 from = owner.GlobalPosition + Vector3.Up * 0.8f;
        Vector3 aside = new Basis(Vector3.Up, owner.Cmd.Yaw) * (owner.Alive ? new Vector3(0f, 0f, -0.7f) : new Vector3(0.5f, 0f, -0.2f));
        if (Hit(from, from + aside * 1.4f).Count > 0) aside = Vector3.Zero; // Duvarın içine düşmez.
        var ground = Hit(from + aside, from + aside + Vector3.Down * Depth);
        if (ground.Count == 0) return null;
        Vector3 spot = ground["position"].AsVector3(), normal = ground["normal"].AsVector3();
        if (normal.IsZeroApprox() || Mathf.Abs(spot.X) > _match.Map.HalfX || Mathf.Abs(spot.Z) > _match.Map.HalfZ) return null;

        // Ucu duvara girmeyecek biçimde döner.
        float half = GunModel.Of(kind).Body.GetAabb().Size.Z * 0.5f, first = owner.Cmd.Yaw + 0.9f;
        for (int i = 0; i < 8; i++)
        {
            float yaw = Mathf.Wrap(first + i * Mathf.Pi / 8f, -Mathf.Pi, Mathf.Pi);
            Vector3 middle = spot + normal * 0.12f, along = new Basis(Vector3.Up, yaw) * Vector3.Back * half;
            if (Hit(middle, middle + along).Count == 0 && Hit(middle, middle - along).Count == 0) return (spot, normal, yaw);
        }
        return (spot, normal, first);
    }

    private Godot.Collections.Dictionary Hit(Vector3 from, Vector3 to) =>
        GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(from, to, Layers.World));

    // ---------------------------------------------------------------- Her ekranda

    /// <summary>Konuk ekranında: oda sahibi yeni düşen (ya da maça girerken yerde duran) bir silahı bildirdi.</summary>
    public void Show(Drop drop, Soldier? owner)
    {
        if (drop.Left <= 0f || _drops.Exists(d => d.Id == drop.Id)) return;
        if (_drops.Count >= Max) Remove(_drops[0]);
        drop.Shape = _free.Pop();
        drop.Rest = Lying(drop);
        drop.From = owner?.Model.LetGo() ?? drop.Rest.Translated(Vector3.Up * 0.6f);
        drop.Fallen = Life - drop.Left;
        Dress(drop.Shape, drop.Gun.Kind, drop.Gun.Look);
        Fade(drop.Shape, 0f);
        drop.Landed = drop.Fallen >= FallTime;
        drop.Shape.GlobalTransform = drop.Landed ? drop.Rest : drop.From;
        drop.Shape.Visible = true;
        _drops.Add(drop);
    }

    /// <summary>
    /// Bir asker yerdeki silahı aldı. Eline yalnız yürütüldüğü bilgisayarda geçer;
    /// ötekiler elindekini, seçtiği her silah gibi durum paketinden görür.
    /// </summary>
    public void ShowTaken(int id, Soldier soldier, Carried gun)
    {
        if (_drops.Find(d => d.Id == id) is { } drop) Remove(drop);
        _match.Effects.GunTaken(soldier);
        if (soldier.IsLocal) _taken = (byte)id;
        if (soldier.Remote || !soldier.Alive) return;
        soldier.TakeMain(gun.Kind, gun.Magazine, gun.Reserve, gun.Look);
        if (soldier.IsLocal) _match.Player?.View.Draw();
    }

    /// <summary>E tuşu: bakılan silahı ister. Oda sahibinde hemen, konukta yanıt gelince ele geçer.</summary>
    public void Take()
    {
        if (Target is not { } drop) return;
        if (_match.Authority) Give(_match.LocalSoldier!, drop.Id);
        else _net!.AskGun(drop.Id);
    }

    /// <summary>Konuğun durum paketine eklenen ana silahı.</summary>
    public Carried Mine(Soldier me) => Carried.Of(me.Main, _taken);

    private void Remove(Drop drop)
    {
        _drops.Remove(drop);
        drop.Shape.Visible = false;
        _free.Push(drop.Shape);
        if (Target == drop) Target = null;
    }

    public override void _PhysicsProcess(double delta)
    {
        for (int i = _drops.Count - 1; i >= 0; i--)
            if ((_drops[i].Left -= (float)delta) <= 0f) Remove(_drops[i]);
        Target = Aimed();
    }

    /// <summary>Oyuncunun yakınında, baktığı yöne en yakın ve arada duvar olmayan silah.</summary>
    private Drop? Aimed()
    {
        if (_match.LocalSoldier is not { Alive: true } me || _match.Frozen) return null;
        Vector3 eye = me.EyePosition, look = Basis.FromEuler(new Vector3(me.Cmd.Pitch, me.Cmd.Yaw, 0f)) * Vector3.Forward;
        Drop? best = null;
        float closest = InView;
        foreach (Drop drop in _drops)
        {
            if (drop.Spot.DistanceTo(me.GlobalPosition) > Reach) continue;
            float facing = look.Dot((drop.Spot - eye).Normalized());
            if (facing <= closest || Hit(eye, drop.Spot + drop.Normal * 0.1f).Count > 0) continue;
            closest = facing;
            best = drop;
        }
        return best;
    }

    // ---------------------------------------------------------------- Görünüş

    public override void _Process(double delta)
    {
        if (_samples.Count > 0) Warm();
        foreach (Drop drop in _drops)
        {
            if (!drop.Landed) Fall(drop, (float)delta);
            if (drop.Left < FadeTime) Fade(drop.Shape, 1f - drop.Left / FadeTime);
        }
    }

    /// <summary>Elden çıkan silah hızlanarak düşer, düşerken yan yatar.</summary>
    private void Fall(Drop drop, float dt)
    {
        drop.Fallen += dt;
        float t = Mathf.Min(1f, drop.Fallen / FallTime);
        Vector3 place = drop.From.Origin.Lerp(drop.Rest.Origin, t) with { Y = Mathf.Lerp(drop.From.Origin.Y, drop.Rest.Origin.Y, t * t) };
        Quaternion turn = drop.From.Basis.GetRotationQuaternion().Slerp(drop.Rest.Basis.GetRotationQuaternion(), t);
        drop.Shape.GlobalTransform = new Transform3D(new Basis(turn.Normalized()), place);
        if (t < 1f) return;
        drop.Landed = true;
        _match.Effects.GunLanded(drop.Rest.Origin);
    }

    /// <summary>Yerde yan yatan silahın yeri: sağ yanı üstte, eğimli zeminde eğime yaslı.</summary>
    private static Transform3D Lying(Drop drop)
    {
        Aabb box = GunModel.Of(drop.Gun.Kind).Body.GetAabb();
        Basis basis = new Basis(new Quaternion(Vector3.Up, drop.Normal)) * new Basis(Vector3.Up, drop.Yaw) * new Basis(Vector3.Back, Mathf.Pi / 2f);
        return new Transform3D(basis, drop.Spot + drop.Normal * (box.Size.X * 0.5f) - basis * box.GetCenter());
    }

    private Node3D Shape()
    {
        var shape = new Node3D { Visible = false };
        shape.AddChild(new MeshInstance3D { Name = "Govde" });
        shape.AddChild(new MeshInstance3D { Name = "Sarjor" });
        AddChild(shape);
        return shape;
    }

    /// <summary>Askerlerin elindeki silahla aynı parçaları takar; yeni bir şey yüklenmez.</summary>
    private static void Dress(Node3D shape, WeaponKind kind, byte look = 0)
    {
        GunModel gun = GunModel.Of(kind);
        shape.GetChild<MeshInstance3D>(0).Mesh = gun.Body;
        shape.GetChild<MeshInstance3D>(1).Mesh = gun.Magazine;
        gun.Wear(shape.GetChild<MeshInstance3D>(0), look);
    }

    /// <summary>0: olduğu gibi, 1: görünmez.</summary>
    private static void Fade(Node3D shape, float amount)
    {
        for (int i = 0; i < 2; i++) shape.GetChild<MeshInstance3D>(i).Transparency = amount;
    }

    /// <summary>
    /// Solan silah saydam çizilir. İlk silah solarken ekran kartı buna hazırlanıp takılmasın diye
    /// maçın ilk karelerinde her silah gözle seçilmeyecek kadar silik ve küçük bir kez çizilir.
    /// </summary>
    private void Warm()
    {
        if (GetViewport().GetCamera3D() is { } camera && _warm-- > 0)
        {
            foreach (Node3D sample in _samples)
            {
                sample.GlobalTransform = camera.GlobalTransform * new Transform3D(Basis.FromScale(Vector3.One * 0.004f), new Vector3(0f, 0f, -0.5f));
                sample.Visible = true;
            }
            return;
        }
        if (_warm > 0) return;
        foreach (Node3D sample in _samples) sample.QueueFree();
        _samples.Clear();
    }
}
