using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Ekranda görünen birinci şahıs silahı ve kollar: ateş, şarjör, nişan, koşu ve sallanma hareketleri.</summary>
public partial class ViewModel : Node3D
{
    /// <summary>Kurulmuş bir silah; değişince biri gizlenir, öbürü görünür.</summary>
    private sealed record Gun(GunModel Model, Node3D Scene, GunRig Rig, Transform3D Hip)
    {
        public Node3D Body => Rig.Body;
        /// <summary>En son gerektiği kare (_frame).</summary>
        public ulong Wanted { get; set; }
        /// <summary>Üstündeki desen.</summary>
        public byte Skin { get; set; }
    }

    private static readonly HeldSlot[] Slots = [HeldSlot.Main, HeldSlot.Pistol, HeldSlot.Knife];

    /// <summary>Yerdeki ağır dosyalı silahlardan bu uzaklıktakiler (m), en çok bu kadarı, alınmadan önce yüklenir.</summary>
    private const float Nearby = 8f;
    private const int MostNearby = 3;

    /// <summary>Kurulu silahlar: yalnız taşınanlar ve az sonra ele alınabilecek ağır dosyalılar (Prepare).</summary>
    private readonly List<Gun> _guns = [];
    /// <summary>Ağır dosyası arka planda yüklenenler.</summary>
    private readonly List<GunModel> _coming = [];
    private ulong _frame;
    private Gun _gun = null!;
    private Scope _scope = null!;
    private Soldier _soldier = null!;
    private Node3D _pivot = null!;
    private GrenadeHand _bomb = null!;
    private MeshInstance3D _flash = null!;
    private OmniLight3D _light = null!;
    private float _kick, _kickVelocity, _roll, _flashLeft, _bob;
    /// <summary>Hareketlerin karışımdaki payı ve kayıtlarındaki yeri (saniye).</summary>
    private float _walk, _reload, _breath, _stride, _draw = 10f, _low, _sinceShot = 10f, _reloadAt;
    private bool _back, _landed; // Bıçak bir sağdan, bir soldan savrulur; son savuruş bir şeye değdi mi?
    private Vector2 _sway;
    private float _lastYaw, _lastPitch;

    /// <summary>Dünyada namlu ucunun ve kovan yuvasının ekranda göründüğü yer.</summary>
    public Vector3 MuzzlePosition => OnScreen(_gun.Body.GlobalTransform * _gun.Model.Muzzle);
    public Vector3 PortPosition => OnScreen(_gun.Body.GlobalTransform * _gun.Model.Port);

    public void Setup(Soldier soldier) => _soldier = soldier;

    public override void _Ready()
    {
        AddChild(_pivot = new Node3D());
        Loadout gear = GameSettings.Gear; // İlk doğuşta takılacaklar maç açılırken kurulur.
        foreach (GunModel model in Slots.Select(slot => Looks.Model(gear.In(slot).Kind, gear.In(slot).Look)).Append(_soldier.InHand).Distinct()) Build(model);
        _gun = Built(_soldier.InHand)!;
        _gun.Scene.Visible = true;
        GunModel.Fov = _gun.Model.HipFov;

        _pivot.AddChild(_bomb = new GrenadeHand(_soldier));
        _pivot.AddChild(_flash = GunModel.CreateFlash(true));
        _light = new OmniLight3D { LightColor = new Color("ffbf73"), LightEnergy = 0f, OmniRange = 7f };
        _pivot.AddChild(_light);
        AddChild(_scope = new Scope());
        VisibilityChanged += () => { if (!Visible) _scope.Close(); };
        Plain(_bomb);
        Plain(_pivot);
    }

    /// <summary>Eldekiler gölge düşürmez, kareler arasında kendi hareketini yumuşatmaz.</summary>
    private static void Plain(Node root)
    {
        foreach (GeometryInstance3D part in root.FindChildren("*", "GeometryInstance3D", true, false).Cast<GeometryInstance3D>())
        {
            part.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            part.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        }
    }

    /// <summary>Silahı gizli olarak kurar.</summary>
    private Gun Build(GunModel model)
    {
        Node3D scene = model.Create(_soldier.Team);
        scene.Visible = false;
        _pivot.AddChild(scene);
        var rig = new GunRig(scene) { OneHanded = model.Melee };
        rig.Mix("Idle", 0f);
        rig.Apply();
        Plain(scene);
        model.Settle(scene);
        var gun = new Gun(model, scene, rig, HipPose.Of(model, rig.Body.Transform)) { Wanted = _frame };
        _guns.Add(gun);
        return gun;
    }

    private Gun? Built(GunModel model)
    {
        foreach (Gun gun in _guns) if (gun.Model == model) return gun;
        return null;
    }

    /// <summary>
    /// Taşınan silahlar (ana, tabanca, bıçak) gizli kurulu durur, elden bırakılan kalkar. Dosyası açılışta yüklenmiş olan hemen kurulur; ağır
    /// dosyalı olan seçilince ya da yakınına gelinince arka planda yüklenir, ele alınınca beklenmez. Bir karede en çok bir ağır silah kurulur.
    /// </summary>
    private void Prepare()
    {
        _frame++;
        if (_coming.Find(model => model.Fetch()) is { } ready)
        {
            _coming.Remove(ready);
            Build(ready);
        }
        Loadout gear = GameSettings.Gear;
        foreach (HeldSlot slot in Slots)
        {
            Weapon carried = _soldier.In(slot);
            Want(Looks.Model(carried.Kind, carried.Look));
            if (Looks.Model(gear.In(slot).Kind, gear.In(slot).Look) is { Light: true } chosen) Want(chosen); // Bir sonraki doğuşta takılacak.
        }
        if (_soldier.Skill is { Usable: true, Kit.Who: CharacterKind.Barlas }) foreach (GunModel cutter in Cutter.Models) Want(cutter); // Çekilirken beklenmesin.
        IReadOnlyList<Drop> drops = _soldier.GetParent<Match>().Drops.All;
        for (int i = drops.Count - 1, near = 0; i >= 0 && near < MostNearby; i--)
        {
            if (GunModel.Of(drops[i].Gun.Kind) is not { Light: true } model) continue;
            float reach = Built(model) is null ? Nearby : Nearby * 1.5f; // Sınırda gidip gelirken yeniden yüklenmesin.
            if (drops[i].Spot.DistanceSquaredTo(_soldier.GlobalPosition) > reach * reach) continue;
            Want(model);
            near++;
        }
        for (int i = _guns.Count - 1; i >= 0; i--)
            if (_guns[i].Wanted != _frame && _guns[i].Model != _gun.Model) Remove(_guns[i]);
    }

    private void Want(GunModel model)
    {
        if (Built(model) is { } gun) gun.Wanted = _frame;
        else if (!model.Light) Build(model);
        else if (!_coming.Contains(model))
        {
            _coming.Add(model);
            model.Fetch();
        }
    }

    private void Remove(Gun gun)
    {
        _guns.Remove(gun);
        gun.Scene.Free();
        gun.Model.Release();
    }

    public override void _ExitTree()
    {
        foreach (Gun gun in _guns) gun.Model.Release(); // Maç bitince ağır dokular bellekte kalmasın.
    }

    private Vector3 OnScreen(Vector3 world)
    {
        var camera = GetParent<Camera3D>();
        Vector3 view = camera.GlobalTransform.AffineInverse() * world;
        float k = Mathf.Tan(Mathf.DegToRad(camera.Fov) * 0.5f) / Mathf.Tan(Mathf.DegToRad(GunModel.Fov) * 0.5f);
        return camera.GlobalTransform * new Vector3(view.X * k, view.Y * k, view.Z);
    }

    /// <summary>Doğunca ve silah değişince silah aşağıdan kaldırılır.</summary>
    public void Draw()
    {
        Select();
        _draw = _walk = _reload = _kick = _kickVelocity = 0f;
        _sinceShot = 10f;
        _lastYaw = _soldier.Cmd.Yaw;
    }

    /// <summary>landed: vuruş bir askere ya da duvara değdi.</summary>
    public void Kick(bool landed)
    {
        _draw = 10f;
        _sinceShot = 0f;
        _back = !_back;
        _landed = landed;
        if (_gun.Model.Melee) return;
        _kickVelocity += _gun.Model.Kick;
        _roll = (float)GD.RandRange(-0.022, 0.022);
        _flashLeft = 0.035f;
        _flash.RotationDegrees = new Vector3(0f, 0f, GD.Randf() * 360f);
        _flash.Scale = Vector3.One * (float)GD.RandRange(0.75, 1.3) * _gun.Model.FlashSize * (1f - 0.55f * _soldier.AimAmount); // Nişanda hedefi ve kırmızı noktayı kapatmasın.
    }

    /// <summary>Askerin elindeki silahı görünür yapar; değiştiyse true döner. Dosyası daha yükleniyorsa eskisi kalır.</summary>
    private bool Select()
    {
        bool changed = Swap();
        byte skin = Looks.Skin(_soldier.Weapon);
        if (_gun.Model == _soldier.InHand && _gun.Skin != skin) _gun.Model.Paint(_gun.Scene, _gun.Skin = skin);
        return changed;
    }

    private bool Swap()
    {
        if (_soldier.InHand is var model && model == _gun.Model) return false;
        if ((Built(model) ?? (model.Light ? null : Build(model))) is not { } next) return false;
        _gun.Scene.Visible = false;
        _gun = next;
        _gun.Scene.Visible = true;
        return true;
    }

    public override void _Process(double delta)
    {
        Prepare();
        if (!Visible) return;
        if (Select()) Draw();
        bool bomb = _bomb.Pose(_breath, out bool thrown);
        if (thrown)
        {
            Draw();
            _draw = _gun.Rig.Length("Draw") * (1f - _soldier.BackTime / _soldier.Weapon.Spec.DrawTime); // Bomba gidince silah yarı yoldan kalkar.
        }
        GunModel model = _gun.Model;
        float dt = Mathf.Min((float)delta, 0.05f);
        float aim = Mathf.SmoothStep(0f, 1f, _soldier.AimAmount);
        float loose = 1f - aim * 0.88f;
        float speed = _soldier.Grounded ? _soldier.HorizontalSpeed : 0f;
        GunModel.Fov = Mathf.Lerp(model.HipFov, model.AimFov, aim);
        Pose(dt, speed, aim);

        // Yaylı geri tepme (kayıttaki sert vuruşun üstüne binen yumuşak kısım)
        _kickVelocity += (-_kick * 420f - _kickVelocity * 30f) * dt;
        _kick += _kickVelocity * dt;
        _roll = Mathf.Lerp(_roll, 0f, 1f - Mathf.Exp(-14f * dt));

        // Fareyi çevirince silah hafif geriden gelir
        float yawDelta = Mathf.AngleDifference(_lastYaw, _soldier.Cmd.Yaw);
        float pitchDelta = _soldier.Cmd.Pitch - _lastPitch;
        _lastYaw = _soldier.Cmd.Yaw;
        _lastPitch = _soldier.Cmd.Pitch;
        _sway = (_sway + new Vector2(yawDelta, -pitchDelta) * 0.16f).LimitLength(0.05f).Lerp(Vector2.Zero, 1f - Mathf.Exp(-11f * dt));

        // Nişandayken yalnızca küçük bir adım salınımı kalır; kalçadaki yürüme kayıttan gelir.
        _bob += speed * dt * 1.75f;
        float step = Mathf.Clamp(speed / 5f, 0f, 1.3f) * 0.0012f;
        var bob = new Vector3(Mathf.Sin(_bob) * step, -Mathf.Abs(Mathf.Cos(_bob)) * step + Mathf.Sin(_breath * 1.5f) * 0.0002f, 0f);

        _pivot.Position = bob + new Vector3(_sway.X * loose, _sway.Y * loose, _kick * (0.9f - 0.4f * aim));
        _pivot.Rotation = new Vector3(_kick * (0.35f - 0.25f * aim), _sway.X * 0.9f * loose, -_sway.X * 1.2f * loose + _roll * loose);
        _low = Mathf.MoveToward(_low, _soldier.Skill.Lowered && _sinceShot > 0.2f ? 1f : 0f, dt * 6f);
        if (_low > 0f) // Yetenek yaparken silah iner.
        {
            float low = Mathf.SmoothStep(0f, 1f, _low);
            _pivot.Position += new Vector3(0.02f, -0.12f, 0.03f) * low;
            _pivot.Rotation += new Vector3(-0.45f, 0.25f, 0f) * low;
        }

        // Dürbün: silah göze yaklaşınca yerini bütün ekranı kaplayan görüntü alır.
        float open = model.Scoped ? Mathf.SmoothStep(0.70f, 0.98f, _soldier.AimAmount) : 0f;
        _scope.Look(open, _sway * 5f + new Vector2(bob.X, bob.Y) * 14f + Vector2.Up * _kick * 2.5f);
        _gun.Scene.Visible = open < 1f && !bomb && model.Kind == _soldier.Weapon.Kind;

        _flash.Visible = _flashLeft > 0f && open < 1f && !bomb;
        _flash.Position = _pivot.GlobalTransform.AffineInverse() * (_gun.Body.GlobalTransform * model.Muzzle);
        _light.Position = _flash.Position + new Vector3(0f, 0.03f, -0.12f);
        _light.LightEnergy = _flashLeft > 0f ? 0.45f - 0.3f * aim : 0f;
        _flashLeft -= dt;
    }

    /// <summary>Kayıtları karıştırıp silahın ve kolların o anki duruşunu kurar.</summary>
    private void Pose(float dt, float speed, float aim)
    {
        GunRig rig = _gun.Rig;
        Weapon weapon = _soldier.Weapon;
        float free = aim; // Kalça duruşundan ayrılış: 1 iken kayıt olduğu yerde oynar.
        Transform3D swing = Transform3D.Identity;
        _breath += dt;
        _sinceShot += dt;
        _draw += dt * (_soldier.Cmd.Aim ? 2.5f : 1f) * rig.Length("Draw") / weapon.Spec.DrawTime; // Ateşe hazır olduğu anda kalkmış olur.
        bool drawing = _draw < rig.Length("Draw"), busy = drawing || weapon.Reloading;
        float Toward(float now, bool on, float rate) => Mathf.MoveToward(now, on ? 1f : 0f, dt * rate);
        _walk = Toward(_walk, !busy && speed > 1f, 5f);
        _reload = weapon.Reloading ? Toward(_reload, true, 8f) : _reloadAt < 0.93f ? Toward(_reload, false, 7f) : 0f; // Şarjör kaydı duruşta biter; yarıda kesilen yumuşakça söner.
        _stride += dt * Mathf.Clamp(speed / 5f, 0.6f, 1.3f);

        void Loop(string clip, float time, float weight) => rig.Mix(clip, time % rig.Length(clip), Mathf.SmoothStep(0f, 1f, weight));
        Loop("Idle", _breath, 1f);
        Loop("Walk", _stride, _walk);
        rig.Mix("Aim", _soldier.AimAmount * rig.Length("Aim"), Mathf.Min(1f, _soldier.AimAmount * 4f));
        if (weapon.Reloading)
        {
            string clip = weapon.Magazine == 0 ? "ReloadEmpty" : "Reload";
            rig.Mix(clip, (_reloadAt = weapon.ReloadClip) * rig.Length(clip), _reload);
        }
        else if (_reload > 0f) rig.Mix("Reload", _reloadAt * rig.Length("Reload"), _reload);
        else if (drawing) rig.Mix("Draw", _draw);
        else if (weapon.Spec.Melee)
        {
            if (_gun.Model.Name == Slap.Name)
            {
                if (_sinceShot < Slap.Time) swing = Slap.At(_sinceShot / Slap.Time, _soldier.Model.FromRight, _landed, _gun.Hip * rig.Body.Transform * _gun.Model.Wrist);
                rig.Mix("Fire", 0f, Slap.Flat(_sinceShot / Slap.Time), body: false);
            }
            else if (_gun.Model.Kind == WeaponKind.Cutter)
            {
                if (_sinceShot < Cutter.SwingTime) swing = Cutter.Swing(_sinceShot / Cutter.SwingTime, _soldier.Model.FromRight, _gun.Hip * rig.Body.Transform * _gun.Model.Wrist);
            }
            else if (_sinceShot < KnifeSwing.Time) swing = KnifeSwing.At(_sinceShot / KnifeSwing.Time, _back, _gun.Hip * rig.Body.Transform * _gun.Model.Wrist);
            free = 0f;
        }
        else if (_sinceShot < rig.Length("Fire")) rig.Shake("Fire", _sinceShot, 1f - 0.65f * aim);
        rig.Apply();
        _gun.Scene.Transform = swing * _gun.Hip.InterpolateWith(new Transform3D(Basis.Identity, Vector3.Back * _gun.Model.AimNear), free); // Nişan çizgisi kayıttaki gibi tam ortada kalır.
        rig.Reach(_pivot);
    }
}
