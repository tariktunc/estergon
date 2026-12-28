using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Yerdeki silahların denemesi: düşme, kaybolma, alma, şarjörün taşınması ve oda sahibinin denetimi.
///   -- --test=yerdeki                          tek bilgisayarda bütün kurallar
///   python Test/ag_testi.py yerdeki            iki oyun kopyası arasında (--rol ile çağrılır)
/// </summary>
public partial class Tests
{
    private async Task Dropped()
    {
        if (_args.ContainsKey("rol"))
        {
            GameSettings.PlayerName = Hosting ? "Kurucu" : "Konuk";
            GameSettings.Weapon = WeaponKind.Carbine;
            await (Hosting ? DropHost() : DropGuest());
            return;
        }
        await DropRules();
        await DropPlaces();
        await DropControl();
    }

    private static readonly WeaponSpec[] Guns = [.. Arsenal.Mains];

    /// <summary>Askeri silahın yanına koyup ona baktırır.</summary>
    private static SoldierCommand LookAt(Soldier me, Vector3 point) => AimFrom(me, point) with { Aim = false };

    private static Aabb ShapeOf(Drop drop)
    {
        var body = drop.Shape.GetChild<MeshInstance3D>(0);
        return body.GlobalTransform * body.Mesh.GetAabb();
    }

    private async Task DropRules()
    {
        SpeedUp(6);
        const float east = -Mathf.Pi / 2f;
        GameSettings.Weapon = WeaponKind.Carbine;
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 2 }, captureMouse: false);
        Soldier me = match.LocalSoldier!, mate = match.Soldiers[1], foe = match.Soldiers[2], foe2 = match.Soldiers[3];
        PlayerController player = match.Player!;
        Drops drops = match.Drops;
        Silence(match);
        Hud hud = _main.GetChildren().OfType<CanvasLayer>().SelectMany(l => l.GetChildren()).OfType<Hud>().Single();
        bool Hinted(string text) => hud.FindChildren("*", "Label", true, false).Cast<Label>().Any(l => l.IsVisibleInTree() && l.Text == text);
        await Until(() => !match.Frozen, 5f);

        // Ölünce düşer
        match.Teleport(me, Open, east);
        match.Teleport(foe, Open + new Vector3(6f, 0f, 0f), -east);
        foe.Weapon.Equip(WeaponKind.Smg);
        foe.Weapon.Load(17, 88);
        me.Weapon.Load(11, 45);
        player.Scripted = new SoldierCommand { Yaw = east };
        await Ticks(110); // doğuş koruması bitsin
        Check(drops.All.Count == 0, "başta yerde silah yok");
        match.ApplyDamage(me, foe, 999f, false);
        Check(drops.All.Count == 1 && drops.All[0].Gun is { Kind: WeaponKind.Smg, Magazine: 17, Reserve: 88 }, "ölenin silahı şarjörü ve yedeğiyle düşer");
        Drop first = drops.All[0];
        Check(first.Spot.DistanceTo(foe.GlobalPosition) < 1f && Mathf.Abs(first.Spot.Y) < 0.1f, $"öldüğü yere düşer ({first.Spot.DistanceTo(foe.GlobalPosition):0.00} m)");
        float high = first.Shape.GlobalPosition.Y;
        await Ticks(6);
        await Drawn();
        float half = first.Shape.GlobalPosition.Y;
        await Ticks(40);
        await Drawn();
        Aabb lying = ShapeOf(first);
        Check(high > 0.9f && half < high && first.Landed, $"elden yere iner ({high:0.00} m'den)");
        Check(Mathf.Abs(lying.Position.Y - first.Spot.Y) < 0.02f && lying.Size.Y < 0.15f, $"yere yatık durur (altı {lying.Position.Y - first.Spot.Y:0.000} m, kalınlığı {lying.Size.Y:0.00} m)");
        Check(!foe.Model.GetNode<Node3D>("Silah").Visible, "ölenin elinde ikinci bir silah görünmez");
        await Until(() => foe.Alive, 6f);
        Check(foe.Model.GetNode<Node3D>("Silah").Visible && foe.Weapon.Magazine == foe.Weapon.Spec.MagazineSize, "yeniden doğanın silahı elinde ve dolu");

        // Uzaktan ve bakmadan alınmaz
        Check(!drops.Give(me, first.Id) && drops.Target is null && me.Main.Kind == WeaponKind.Carbine, "uzaktan alınamaz");
        match.Teleport(me, first.Spot + new Vector3(-1.4f, 0.05f, 0f), east);
        me.Weapon.Load(11, 45);
        player.Scripted = new SoldierCommand { Yaw = -east };
        await Ticks(6);
        Check(drops.Target is null, "arkası dönükken alınamaz");
        drops.Take();
        Check(me.Main.Kind == WeaponKind.Carbine && drops.All.Count == 1, "bakmadan E'ye basınca bir şey olmaz");
        player.Scripted = LookAt(me, first.Spot);
        await Ticks(12);
        await Drawn();
        Check(drops.Target == first && Hinted(Words.Of("{0} AL", Names.Smg)) && Hinted(Skills.TakeKey), $"yanındayken bakınca \"{Skills.TakeKey} PARS AL\" yazar");

        // Alma: şarjör taşınır, eldeki düşer
        Check(InputMap.ActionGetEvents("al").OfType<InputEventKey>().Any(k => k.PhysicalKeycode == (Skills.On ? Key.F : Key.E)), $"alma tuşu {Skills.TakeKey}");
        drops.Take();
        Check(me.Main is { Kind: WeaponKind.Smg, Magazine: 17, Reserve: 88 }, $"alınan silah içindeki mermiyle ele geçer ({me.Main.Magazine}/{me.Main.Reserve})");
        Check(drops.All.Count == 1 && drops.All[0].Id != first.Id && drops.All[0].Gun is { Kind: WeaponKind.Carbine, Magazine: 11, Reserve: 45 }, "eldeki silah mermisiyle yere düşer");
        Check(GameSettings.Weapon == WeaponKind.Carbine, "kalıcı silah seçimi değişmez");
        player.Scripted = new SoldierCommand { Yaw = east, Fire = true };
        await Ticks(20);
        Check(me.Main.Magazine == 17, "silah ele alınana kadar ateş etmez");
        await Until(() => me.Main.Magazine < 17, 1f);
        player.Scripted = new SoldierCommand { Yaw = east };
        Check(me.Main.Magazine < 17, "sonra ateş eder");

        // Süre: on saniye durur, son saniyede solar
        Drop mine = drops.All[0];
        await Until(() => mine.Left < 1.5f, 11f);
        SpeedUp(1); // Hızlıyken tek bir uzun kare solmanın tamamını yutabilir.
        float before = 0f, fading = 0f, off = 0f;
        await Drawn();
        while (mine.Left > 0f) // En çok bir buçuk saniye: süre her adımda azalır.
        {
            float seen = mine.Shape.GetChild<MeshInstance3D>(0).Transparency;
            if (mine.Left >= 1f) before = Mathf.Max(before, seen);
            else fading = Mathf.Max(fading, seen);
            off = Mathf.Max(off, Mathf.Abs(seen - Mathf.Max(0f, 1f - mine.Left)));
            await Drawn();
        }
        SpeedUp(6);
        Check(before < 0.1f && fading > 0.5f && off < 0.01f, $"son saniyede solar ({before:0.00} -> {fading:0.00}, kalan süreden sapması {off:0.000})");
        await Until(() => drops.All.Count == 0, 2f);
        Check(drops.All.Count == 0 && !mine.Shape.Visible, "süresi dolunca kaybolur");
        match.Teleport(foe2, Open + new Vector3(3f, 0f, 0f), -east);
        await Ticks(100);
        match.ApplyDamage(me, foe2, 999f, false);
        int ticks = 0;
        for (; ticks < 700 && drops.All.Count > 0; ticks++) await Ticks(1);
        Near(ticks / 60f, Drops.Life, 0.1f, "yerde kalma süresi (saniye)");

        // Birden çok silah: bakışa en yakın olan; aynı silahı iki kişi alamaz
        match.Teleport(foe, Open + new Vector3(4f, 0f, 0f), east);
        match.Teleport(foe2, Open + new Vector3(4f, 0f, 1.5f), east);
        foe.Weapon.Equip(WeaponKind.Sniper);
        foe2.Weapon.Equip(WeaponKind.Carbine);
        await Ticks(100);
        match.ApplyDamage(me, foe, 999f, false);
        match.ApplyDamage(me, foe2, 999f, false);
        (Drop left, Drop right) = (drops.All[0], drops.All[1]);
        Vector3 between = (left.Spot + right.Spot) * 0.5f + new Vector3(-1.2f, 0.05f, 0f);
        match.Teleport(me, between, east);
        match.Teleport(mate, between + new Vector3(2.4f, 0f, 0f), -east);
        foreach (Drop wanted in new[] { left, right })
        {
            player.Scripted = LookAt(me, wanted.Spot);
            await Ticks(6);
            Check(drops.Target == wanted, $"iki silahtan bakılan seçilir ({wanted.Gun.Kind})");
        }
        Check(drops.Give(mate, right.Id) && mate.Main.Kind == WeaponKind.Carbine, "takım arkadaşı silahı aldı");
        Check(!drops.Give(me, right.Id), "aynı silahı ikinci kişi alamaz");
        Check(drops.Target != right, "alınan silahın ipucu kalkar");

        // Yeniden doğunca seçilen silah gelir
        Check(drops.Give(me, left.Id) && me.Main.Kind == WeaponKind.Sniper, "keskin nişancı alındı");
        await Ticks(100);
        match.ApplyDamage(foe, me, 999f, false);
        Check(!me.Alive && drops.All[^1].Gun.Kind == WeaponKind.Sniper, "ölünce yerden aldığım silah düşer");
        await Ticks(3);
        drops.Take();
        Check(drops.Target is null && !drops.Give(me, drops.All[^1].Id), "ölü asker silah alamaz");
        await Until(() => me.Alive, 6f);
        Check(me.Main.Kind == WeaponKind.Carbine && me.Main.Magazine == me.Main.Spec.MagazineSize, "yeniden doğunca seçtiğim silah dolu gelir");

        // Sınır ve maç sonu
        for (int i = 0; i < 40; i++) drops.Leave(foe2);
        Check(drops.All.Count == Drops.Max && drops.All.Zip(drops.All.Skip(1), (a, b) => b.Id - a.Id).All(d => d == 1), $"en çok {Drops.Max} silah durur, eskisi silinir");
        match.Teleport(me, drops.All[^1].Spot, east);
        await FinishNow(match);
        Check(match.Over && !drops.Give(me, drops.All.Count > 0 ? drops.All[^1].Id : 0), "maç bitince silah alınmaz");
        _main.ShowMenu();
        await Ticks(5);
    }

    /// <summary>Haritanın her yerinde silah zemine oturur, duvara girmez, dışarıda oluşmaz.</summary>
    private async Task DropPlaces()
    {
        SpeedUp(1);
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false);
        Soldier me = match.LocalSoldier!, foe = match.Soldiers[1];
        Drops drops = match.Drops;
        Silence(match);
        match.Player!.Scripted = default(SoldierCommand);
        await Until(() => !match.Frozen, 5f);

        // Yol ağının surların dışında kalan parçaları da var: oraya kimse gidemez, silah da orada oluşmaz.
        Rid ways = match.Map.NavigationMap;
        Vector3[] points = [.. match.Map.Walkable.GetVertices().Where(p => NavigationServer3D.MapGetPath(ways, match.Map.HotSpots[0], p, true) is { Length: > 1 } way && way[^1].DistanceTo(p) < 0.8f)];
        int made = 0, high = 0, inside = 0, tried = 0;
        PhysicsDirectSpaceState3D space = me.GetWorld3D().DirectSpaceState;
        for (int i = 0; i < points.Length && tried < 400; i += Mathf.Max(1, points.Length / 400))
        {
            tried++;
            foe.Weapon.Equip(Guns[tried % Guns.Length].Kind);
            // Yol ağının köşesi basamak ve kaldırım kenarında zeminden 0,75 m'ye dek yüksek olabilir; asker zeminde durur.
            var under = space.IntersectRay(PhysicsRayQueryParameters3D.Create(points[i] + Vector3.Up * 0.5f, points[i] + Vector3.Down * 2f, Layers.World));
            Vector3 foot = under.Count > 0 ? under["position"].AsVector3() : points[i];
            (foe.GlobalPosition, foe.Cmd.Yaw) = (foot, i * 0.7f);
            int last = drops.All.Count > 0 ? drops.All[^1].Id : 0;
            drops.Leave(foe);
            if (drops.All.Count == 0 || drops.All[^1].Id == last) continue;
            made++;
            Drop drop = drops.All[^1];
            if (Mathf.Abs(drop.Spot.Y - foot.Y) > 0.6f) high++;
            Vector3 middle = drop.Spot + drop.Normal * 0.12f, along = drop.Rest.Basis.Z * GunModel.Of(drop.Gun.Kind).Body.GetAabb().Size.Z * 0.5f;
            if (new[] { along, -along }.Any(end => space.IntersectRay(PhysicsRayQueryParameters3D.Create(middle, middle + end, Layers.World)).Count > 0)) inside++;
            if (tried % 40 == 0) await Ticks(1);
        }
        GD.Print($"  {tried} nokta: {made} silah, {high} tanesi farklı yükseklikte, {inside} tanesinin ucu bir yere değiyor");
        Check(made == tried && high < tried * 0.05f && inside < tried * 0.03f, "haritanın her yerinde zemine oturur, duvara girmez");

        int count = drops.All.Count, newest = drops.All[^1].Id;
        foreach (Vector3 outside in new[] { new Vector3(200f, 3f, 0f), new Vector3(0f, 3f, -150f), new Vector3(10f, -25f, 10f) })
        {
            foe.GlobalPosition = outside;
            drops.Leave(foe);
        }
        Check(drops.All.Count == count && drops.All[^1].Id == newest, "haritanın dışında silah oluşmaz");

        // Her ana silah kendi mermisiyle düşer, yere yatar, alınır.
        match.Teleport(me, Open, 0f);
        foreach (WeaponSpec gun in Guns)
        {
            match.Teleport(foe, Open + new Vector3(1f, 0f, 0f), 0f);
            foe.TakeMain(gun.Kind, gun.MagazineSize - 1, gun.StartReserve - 2);
            drops.Leave(foe);
            Drop drop = drops.All[^1];
            Aabb lying = drop.Rest * GunModel.Of(gun.Kind).Body.GetAabb();
            bool flat = Mathf.Abs(lying.Position.Y - drop.Spot.Y) < 0.02f && lying.Size.Y < 0.2f;
            bool taken = drops.Give(me, drop.Id) && me.Main.Kind == gun.Kind && me.Main.Magazine == gun.MagazineSize - 1 && me.Main.Reserve == gun.StartReserve - 2;
            Check(flat && taken, $"{gun.Kind}: yere yatar (kalınlığı {lying.Size.Y:0.00} m), {me.Main.Magazine}/{me.Main.Reserve} mermiyle alınır");
        }
        _main.ShowMenu();
        await Ticks(5);
    }

    /// <summary>Oda sahibinin denetimi: konuğun paketleri elle verilir, ikinci bir oyun gerekmez.</summary>
    private async Task DropControl()
    {
        const float east = -Mathf.Pi / 2f;
        Check(await Net.HostAsync(false, new MatchSettings { TeamSize = 2 }) is null, "oda kuruldu");
        Net.Begin();
        Match match = _main.Match!;
        Drops drops = match.Drops;
        Silence(match);
        await Until(() => !match.Frozen, 5f);
        const int peer = 2;
        Check(match.Seat(peer, "Konuk", Team.Red), "konuk maça alındı");
        Silence(match);
        Soldier me = match.LocalSoldier!, guest = match.Soldiers.First(s => s.DisplayName == "Konuk"), foe = match.Soldiers.First(s => s.Team == Team.Red && s != guest);
        match.Player!.Scripted = new SoldierCommand { Yaw = east };
        double time = 100.0;
        void Send(Vector3 at, WeaponKind kind, int magazine, int reserve, int taken = 0) =>
            match.RemoteState(peer, time += 0.03, new SoldierState { Position = at, Life = guest.Life, Weapon = kind, Flags = SoldierState.GroundBit }, new Carried(kind, magazine, reserve, (byte)taken));

        foreach (Carried full in Guns.Select(g => new Carried(g.Kind, g.MagazineSize, g.StartReserve, 7)))
        {
            var packet = new System.IO.MemoryStream();
            full.Write(new System.IO.BinaryWriter(packet));
            packet.Position = 0;
            Check(packet.Length == Carried.Size && Carried.Read(new System.IO.BinaryReader(packet)) == full, $"dolu silahın bilgisi ağdan aynen okunur ({Pack(full)})");
        }
        foreach (WeaponSpec spec in Guns)
        {
            Carried read = Carried.Read(new System.IO.BinaryReader(new System.IO.MemoryStream([(byte)spec.Kind, 255, 255, 255, 255, 0])));
            Check(read == new Carried(spec.Kind, spec.MagazineSize, spec.StartReserve), $"bozuk sayılar silahın sınırına çekilir ({Pack(read)})");
        }
        Check(Enumerable.Range(0, 256).All(k => Arsenal.Of(Carried.Read(new System.IO.BinaryReader(new System.IO.MemoryStream([(byte)k, 0, 1, 1, 0, 0]))).Kind).Main), "bozuk tür hep bir ana silah olur");

        async Task<Drop> Fresh(Vector3 spot, WeaponKind kind)
        {
            match.Teleport(foe, spot, east);
            foe.Weapon.Equip(kind);
            await Exposed(foe);
            match.ApplyDamage(me, foe, 999f, false);
            return drops.All[^1];
        }
        match.Teleport(me, Open, east);
        match.Teleport(guest, Open + new Vector3(14f, 0f, 0f), east);
        Vector3 far = guest.GlobalPosition;
        Drop gun = await Fresh(Open + new Vector3(4f, 0f, 0f), WeaponKind.Sniper);
        Send(far, WeaponKind.Smg, 9, 40);
        await Ticks(3);
        match.RemoteTake(peer, gun.Id);
        Check(drops.All.Contains(gun), "oda sahibi uzaktaki konuğa vermez");
        match.RemoteTake(peer, 9999);
        match.RemoteTake(77, gun.Id);
        Check(drops.All.Contains(gun), "olmayan silah ve bilinmeyen oyuncu sayılmaz");

        Vector3 near = gun.Spot + new Vector3(1.3f, 0f, 0f);
        Send(near, WeaponKind.Smg, 9, 40);
        match.RemoteTake(peer, gun.Id);
        Check(!drops.All.Contains(gun) && drops.All[^1].Gun is { Kind: WeaponKind.Smg, Magazine: 9, Reserve: 40 }, "yanındaki konuk alır, elindeki kendi mermisiyle düşer");
        Check(!drops.Give(me, gun.Id), "konuğun aldığını oda sahibi alamaz");

        // Haber konuğa varmadan yola çıkmış eski paket yeni silahı geri almaz.
        Send(near, WeaponKind.Smg, 8, 40);
        await Exposed(guest);
        match.ApplyDamage(me, guest, 999f, false);
        Check(drops.All[^1].Gun.Kind == WeaponKind.Sniper && drops.All.Count(d => d.Gun.Kind == WeaponKind.Smg) == 1, "eski paket silahı çoğaltmaz");
        await Until(() => guest.Alive, 6f);
        Send(guest.GlobalPosition, WeaponKind.Carbine, 30, 120, gun.Id);
        Check(guest.Weapon.Kind == WeaponKind.Carbine, "konuk yeniden doğunca kendi silahıyla görünür");

        // Haber vardıktan sonra konuğun bildirdiği mermi geçerlidir; sırasız paket sayılmaz.
        gun = await Fresh(Open + new Vector3(4f, 0f, 0f), WeaponKind.Smg);
        near = gun.Spot + new Vector3(1.3f, 0f, 0f);
        Send(near, WeaponKind.Carbine, 21, 60, 1);
        match.RemoteTake(peer, gun.Id);
        Send(near, WeaponKind.Smg, 30, 150, gun.Id);
        Send(near, WeaponKind.Smg, 12, 128, gun.Id);
        match.RemoteState(peer, time - 0.05, new SoldierState { Position = near, Life = guest.Life, Weapon = WeaponKind.Smg }, new Carried(WeaponKind.Smg, 31, 160, (byte)gun.Id));
        await Exposed(guest);
        match.ApplyDamage(me, guest, 999f, false);
        Check(drops.All[^1].Gun is { Kind: WeaponKind.Smg, Magazine: 12, Reserve: 128 }, $"ölen konuğun silahı son bildirdiği mermiyle düşer ({drops.All[^1].Gun.Magazine}/{drops.All[^1].Gun.Reserve})");
        int left = drops.All.Count;
        match.Unseat(peer);
        Check(drops.All.Count == left && guest is { Remote: false, Alive: true }, "ayrılan konuk silah bırakmaz, yerine bot geçer");

        // Yeni konuğun saati geride, can numarası (0-7) eskisiyle aynı olabilir: yine de onun sözü geçer.
        match.Seat(peer, "Konuk", Team.Red);
        byte life = guest.Life;
        Send(guest.GlobalPosition, WeaponKind.Carbine, 25, 90);
        match.Unseat(peer);
        guest.AdoptLife((byte)((life + 7) & 7));
        match.Seat(peer, "Konuk", Team.Red);
        time = 5.0;
        Send(guest.GlobalPosition, WeaponKind.Sniper, 2, 6);
        await Exposed(guest);
        match.ApplyDamage(me, guest, 999f, false);
        Check(guest.Life == life && drops.All[^1].Gun is { Kind: WeaponKind.Sniper, Magazine: 2, Reserve: 6 }, $"yeni konuğun silahı eskisininkiyle karışmaz ({Pack(drops.All[^1].Gun)})");
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Ticks(5);
    }

    // ---------------------------------------------------------------- İki oyun kopyası

    private static string Pack(Carried gun) => $"{gun.Kind} {gun.Magazine}/{gun.Reserve}";

    private async Task DropHost()
    {
        const float east = -Mathf.Pi / 2f;
        Check(await Net.HostAsync(OverEpic, new MatchSettings { TeamSize = 2 }) is null, "oda kuruldu");
        GD.Print($"VERI oda {Net.RoomCode}");
        await Until(() => Net.Members.Count == 2, 40f);
        Net.Begin();
        Match match = _main.Match!;
        Drops drops = match.Drops;
        Silence(match);
        await Hear("hazir");
        Soldier me = match.LocalSoldier!, guest = match.Soldiers.First(s => s.DisplayName == "Konuk"), foe = match.Soldiers.First(s => s.Team == Team.Red && s != guest);
        PlayerController player = match.Player!;
        async Task<Drop> Kill(WeaponKind kind, int magazine, int reserve)
        {
            match.Teleport(foe, Open + new Vector3(6f, 0f, 0f), east);
            foe.Weapon.Equip(kind);
            foe.Weapon.Load(magazine, reserve);
            player.Scripted = LookAt(me, foe.GlobalPosition);
            await Exposed(foe);
            match.ApplyDamage(me, foe, 999f, false);
            return drops.All[^1];
        }

        // 1) Konuk alır
        match.Teleport(me, Open + new Vector3(4.6f, 0f, 0f), east);
        match.Teleport(guest, Open + new Vector3(7.6f, 0f, 0f), -east);
        Tell("harca");
        await Hear("harcadim");
        Drop gun = await Kill(WeaponKind.Sniper, 3, 12);
        Tell("al", $"{gun.Id} {Pack(gun.Gun)} {Pack(gun.Spot)}");
        string old = await Hear("aldim");
        await Until(() => guest.Weapon.Kind == WeaponKind.Sniper, 3f);
        Check(guest.Weapon.Kind == WeaponKind.Sniper && !drops.All.Contains(gun), "konuğun aldığı silah oda sahibinde de elinde");
        Check(drops.All.Count == 1 && Pack(drops.All[0].Gun) == old, $"konuğun bıraktığı silah iki ekranda aynı ({Pack(drops.All[0].Gun)}, konukta {old})");
        await Hear("mermi");

        // 2) İkisi birden ister: yalnız biri alır
        await Until(() => drops.All.Count == 0, 12f);
        Tell("yaris");
        gun = await Kill(WeaponKind.Smg, 20, 100);
        await Until(() => drops.Target == gun, 1f);
        await Seconds(0.11f); // Konuğun isteği yaklaşık bu sırada varır; kimin önce davrandığı her koşuda değişebilir.
        drops.Take();
        bool mine = me.Main.Kind == WeaponKind.Smg;
        string guestGun = await Hear("yaristim");
        Check(mine != (guestGun == WeaponKind.Smg.ToString()), $"aynı silahı yalnız biri aldı (oda sahibi: {me.Main.Kind}, konuk: {guestGun})");

        // 3) Konuk ölür: silahı son mermisiyle düşer, sonra kendi seçtiğiyle doğar
        await Exposed(guest);
        match.ApplyDamage(me, guest, 999f, false);
        string dropped = Pack(drops.All[^1].Gun);
        string seen = await Hear("oldum");
        Check(dropped == seen, $"konuğun ölünce düşen silahı iki ekranda aynı ({dropped})");
        Check(await Hear("dogdum") == Pack(new Carried(WeaponKind.Carbine, 30, 120)), "konuk kendi seçtiği silahla doğdu");

        // 4) Konuk çıkar, silah düşer, konuk döner
        Tell("cik");
        await Until(() => Net.Members.Count == 1, 12f);
        await Until(() => drops.All.Count == 0, 12f);
        gun = await Kill(WeaponKind.Sniper, 2, 7);
        GD.Print("VERI dustu");
        _heard.Remove("hazir");
        Tell("don");
        string there = await Hear("donunce", 15f);
        Check(there == $"{gun.Id} {Pack(gun.Gun)}", $"sonradan giren konuk yerdeki silahı görüyor ({there})");

        // 5) Maç sonu
        await FinishNow(match);
        await Hear("bitti");
        Net.ReopenRoom();
        await Hear("odada");
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.5f);
    }

    private async Task DropGuest()
    {
        const float west = Mathf.Pi / 2f;
        string address = _args["adres"];
        Check(await Net.JoinAsync(address) is null, "odaya bağlanıldı");
        await Until(() => _main.Match?.LocalSoldier is { Alive: true }, 20f);
        Match match = _main.Match!;
        Soldier me = match.LocalSoldier!;
        Drops drops = match.Drops;
        PlayerController player = match.Player!;
        player.Scripted = new SoldierCommand { Yaw = west };
        await Until(() => !match.Frozen, 6f);
        Tell("hazir");

        // 1)
        await Hear("harca");
        await Seconds(0.3f);
        player.Scripted = new SoldierCommand { Yaw = west, Pitch = 1f, Fire = true };
        await Until(() => me.Main.Magazine <= 24, 3f);
        player.Scripted = new SoldierCommand { Yaw = west };
        await Seconds(0.3f);
        Tell("harcadim");
        string[] told = (await Hear("al")).Split(' ', 4);
        await Until(() => drops.All.Count == 1, 3f);
        Drop gun = drops.All[0];
        Check(gun.Id.ToString() == told[0] && Pack(gun.Gun) == $"{told[1]} {told[2]}" && gun.Spot.DistanceTo(Unpack(told[3])) < 0.01f, $"düşen silah konukta aynı numara, yer ve mermiyle ({Pack(gun.Gun)})");
        Check(!match.Soldiers.First(s => !s.Alive).Model.GetNode<Node3D>("Silah").Visible, "ölenin elindeki silah gizlendi");
        Carried had = Carried.Of(me.Main);
        player.Scripted = LookAt(me, gun.Spot);
        await Until(() => drops.Target == gun, 2f);
        Check(drops.Target == gun, "konuk silahı alabileceğini görüyor");
        drops.Take();
        Check(me.Main.Kind == WeaponKind.Carbine, "yanıt gelmeden silah değişmez");
        double asked = Net.Now;
        await Until(() => me.Main.Kind == WeaponKind.Sniper, 3f);
        Check(me.Main is { Kind: WeaponKind.Sniper, Magazine: 3, Reserve: 12 }, $"silah {(Net.Now - asked) * 1000.0:0} ms sonra mermisiyle elde");
        await Until(() => drops.All.Any(d => d.Gun.Kind == WeaponKind.Carbine), 2f);
        Tell("aldim", Pack(drops.All.Count == 1 ? drops.All[0].Gun : default));
        await Seconds(1f);
        Check(me.Main is { Kind: WeaponKind.Sniper, Magazine: 3 } && had.Magazine <= 24, "silah elde kalıyor");
        Tell("mermi");

        // 2)
        await Hear("yaris");
        player.Scripted = LookAt(me, gun.Spot);
        // Düşme iletisi kaybolup yeniden yollanırsa silah, oda sahibi almış olduğu için hiç görünmeyebilir.
        await Until(() => drops.All.Any(d => d.Gun.Kind == WeaponKind.Smg), 4f);
        for (int i = 0; i < 30 && drops.All.Any(d => d.Gun.Kind == WeaponKind.Smg); i++)
        {
            drops.Take();
            await Ticks(1);
        }
        await Seconds(1f);
        player.Scripted = new SoldierCommand { Yaw = west };
        Tell("yaristim", me.Main.Kind.ToString());

        // 3)
        await Until(() => !me.Alive, 8f);
        await Seconds(0.3f);
        Tell("oldum", Pack(drops.All[^1].Gun));
        await Until(() => me.Alive, 8f);
        Tell("dogdum", Pack(Carried.Of(me.Main)));

        // 4)
        await Hear("cik");
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(11f); // Yerdekiler kaybolsun, oda sahibi yeni silahı düşürsün.
        Check(await Net.JoinAsync(address) is null, "yeniden bağlanıldı");
        await Until(() => _main.Match?.LocalSoldier is { Alive: true }, 12f);
        match = _main.Match!;
        drops = match.Drops;
        await Until(() => drops.All.Count > 0, 1f);
        gun = drops.All.Count > 0 ? drops.All[0] : null!;
        Check(gun is { Left: < 9.9f and > 0f, Landed: true }, $"yerdeki silah kalan süresiyle geldi ({gun?.Left:0.0} sn)");
        Tell("donunce", gun is null ? "yok" : $"{gun.Id} {Pack(gun.Gun)}");

        // 5)
        await Until(() => match.Over, 100f);
        Check(match.Over, "maç bitti");
        Tell("bitti");
        await Until(() => _main.Match is null, 10f);
        Tell("odada");
        await Until(() => !Net.Active, 10f);
        await Seconds(0.3f);
    }
}
