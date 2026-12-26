using System.Linq;
using Godot;

namespace KasabaCephesi;

/// <summary>
/// Askerin görünen gövdesi. Bacaklar hazır yürüme/koşma kayıtlarından, gövde nişan açısından,
/// kollar silahın tutma noktalarından gelir. İskelet +Z yönüne bakar; o yüzden 180° dönük durur.
/// </summary>
public partial class SoldierModel : Node3D
{
    private static readonly Transform3D Flip = new(new Basis(Vector3.Up, Mathf.Pi), Vector3.Zero);
    // Dinlenme pozunda (iskelet uzayı, +Z ileri) dipçiğin oturduğu omuz çukuru ve yeleğin sol önündeki şarjör cebi.
    private static readonly Vector3 ShoulderPocket = new(-0.145f, 1.375f, 0.098f), Pouch = new(0.105f, 1.20f, 0.17f);

    /// <summary>Tüfek omuzdayken gövdenin yana dönüşü (radyan): sol omuz önde.</summary>
    private const float Blade = 0.52f;

    private Soldier _soldier = null!;
    private Rig _rig = null!;
    private Node3D _gun = null!;
    private MeshInstance3D _body = null!, _magazine = null!;
    private GunModel _model = null!;
    private Arm _left = null!, _right = null!;
    private Label3D? _tag;
    private int[] _driven = [], _lower = [], _torso = [], _fingers = [];
    private int _pelvis, _spine, _spine1, _spine2, _neck, _head;
    private readonly int[] _clavicle = new int[2];
    private readonly Transform3D[] _plant = new Transform3D[2]; // Ayakların basacağı yer
    private readonly Vector3[] _knee = new Vector3[2]; // Dizlerin baktığı yön
    private readonly Vector3[] _slip = new Vector3[2], _lastToe = new Vector3[2]; // Yere basan ayağı yerinde tutan düzeltme (dünyada)
    private Vector3 _pocket, _pouch, _eye;
    private readonly int[] _thigh = new int[2], _calf = new int[2], _foot = new int[2], _toe = new int[2];

    private float _phase, _speed, _hipYaw, _stepYaw, _crouch, _sprint, _aim, _reload, _reloadTime, _idle;
    private float _deadFor, _kick, _flashLeft;
    private MeshInstance3D? _flash;
    private Vector3 _fallAxis = Vector3.Right;
    private float _seed;

    public Node3D Muzzle { get; private set; } = null!;
    /// <summary>Boş kovanın çıktığı yer (dünyada).</summary>
    public Vector3 PortPosition => _gun.GlobalTransform * _model.PropPort;

    public void Setup(Soldier soldier) => _soldier = soldier;

    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; // Gövde zaten yumuşatılmış askere bağlı.
        Assets.Load();
        Node3D body = Assets.CreateSoldier(_soldier.Team, out Skeleton3D skeleton);
        body.Transform = Flip;
        AddChild(body);
        _rig = new Rig(skeleton);
        _pelvis = _rig.Bone("Pelvis");
        _spine = _rig.Bone("Spine");
        _spine1 = _rig.Bone("Spine1");
        _spine2 = _rig.Bone("Spine2");
        _torso = [_spine, _spine1, _spine2];
        _neck = _rig.Bone("Neck");
        _head = _rig.Bone("Head");
        string[] sides = ["L", "R"];
        for (int i = 0; i < 2; i++)
        {
            _thigh[i] = _rig.Bone($"{sides[i]} Thigh");
            _calf[i] = _rig.Bone($"{sides[i]} Calf");
            _foot[i] = _rig.Bone($"{sides[i]} Foot");
            _toe[i] = _rig.Bone($"{sides[i]} Toe0");
            _clavicle[i] = _rig.Bone($"{sides[i]} Clavicle");
        }
        _lower = [0, _pelvis, _spine, _spine1, _spine2, _neck, _head, .. _thigh, .. _calf, .. _foot, .. _toe];
        _driven = [.. _lower, .. sides.SelectMany(s => new[] { "Clavicle", "UpperArm", "UpperArmTwist", "Forearm", "ForeTwist", "Hand" }.Select(b => _rig.Bone($"{s} {b}")))];

        _fingers = [.. sides.SelectMany(s => Enumerable.Range(0, 15).Select(i => _rig.Bone($"{s} Finger{i / 3}{(i % 3 == 0 ? "" : i % 3)}")))];
        _rig.Apply(Enumerable.Range(0, _rig.Local.Length).ToArray());
        _left = new Arm(_rig, "L");
        _right = new Arm(_rig, "R");
        _pocket = _rig.GlobalRest(_clavicle[1]).AffineInverse() * ShoulderPocket;
        _pouch = _rig.GlobalRest(_spine1).AffineInverse() * Pouch;
        _eye = _rig.GlobalRest(_rig.Bone("REye")).Origin - _rig.GlobalRest(_head).Origin;

        AddChild(_gun = new Node3D { Name = "Silah" });
        _gun.AddChild(_body = new MeshInstance3D { Name = "Govde" });
        _gun.AddChild(_magazine = new MeshInstance3D { Name = "Sarjor" });
        _gun.AddChild(Muzzle = new Node3D());
        Take(GunModel.Of(_soldier.Weapon.Kind));
        _seed = _soldier.Id * 1.37f;

        foreach (GeometryInstance3D mesh in FindChildren("*", "GeometryInstance3D", true, false).Cast<GeometryInstance3D>())
        {
            mesh.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
            // Kendi gövdeni görmezsin ama gölgen düşer.
            if (_soldier.IsLocal) mesh.CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly;
        }
        if (_soldier.IsLocal) return;
        Muzzle.AddChild(_flash = GunModel.CreateFlash(false));
        _flash.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;

        _tag = new Label3D
        {
            Text = _soldier.DisplayName, Font = Ui.Bold,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Position = new Vector3(0f, 2.08f, 0f),
            Modulate = Palette.Of(_soldier.Team).Lightened(0.25f),
            OutlineSize = 10, OutlineModulate = new Color(0f, 0f, 0f, 0.65f),
            FontSize = 44, PixelSize = 0.0042f, FixedSize = false,
            NoDepthTest = true, Visible = false,
        };
        AddChild(_tag);
    }

    /// <summary>Askerin eline verilen silahı koyar: biçim, namlu ucu ve parmakların duruşu değişir.</summary>
    private void Take(GunModel model)
    {
        _model = model;
        (_body.Mesh, _magazine.Mesh, Muzzle.Position) = (model.Body, model.Magazine, model.PropMuzzle);
        for (int i = 0; i < _rig.Local.Length; i++) _rig.Local[i] = _rig.Rest(i);
        Wrap("L", model.Hold.Left, GunHold.LeftThumb, [30f, 62f, 40f], [30f, 62f, 40f]);
        Wrap("R", model.Hold.Right, GunHold.RightThumb, [14f, 34f, 24f], [52f, 76f, 44f]);
        _rig.Apply(_fingers);
    }

    /// <summary>Parmakları silaha sarar. Ele göre duruşları değişmediği için silah başına bir kez hesaplanır.</summary>
    private void Wrap(string side, Grip grip, Vector3 thumb, float[] index, float[] others)
    {
        _rig.Begin();
        (Vector3 fingers, Vector3 palm) = Assets.HandAxes(_rig, side);
        Vector3 axis = fingers.Cross(palm).Normalized();
        for (int f = 1; f <= 4; f++)
        for (int j = 0; j < 3; j++)
            _rig.Rotate(_rig.Bone($"{side} Finger{f}{(j == 0 ? "" : j)}"), new Basis(axis, Mathf.DegToRad((f == 1 ? index : others)[j])));

        // Baş parmağın boğumları sırayla istenen yöne döner.
        Vector3 along = Rig.Frame(fingers, palm) * grip.Frame.Basis.Transposed() * thumb.Normalized();
        for (int j = 0; j < 3; j++)
        {
            int bone = _rig.Bone($"{side} Finger0{(j == 0 ? "" : j)}");
            int next = j < 2 ? _rig.Bone($"{side} Finger0{j + 1}") : bone, from = j < 2 ? bone : _rig.Bone($"{side} Finger01");
            Vector3 now = (_rig.Global(next).Origin - _rig.Global(from).Origin).Normalized(), turn = now.Cross(along);
            if (turn.LengthSquared() > 1e-6f) _rig.Rotate(bone, new Basis(turn.Normalized(), now.AngleTo(along) * (j == 0 ? 0.6f : j == 1 ? 0.8f : 0.5f)));
        }
    }

    /// <summary>İsim etiketi yalnızca takım arkadaşlarında görünür.</summary>
    public void ShowTagFor(Team viewer)
    {
        if (_tag is null) return;
        _tag.Visible = _soldier.Alive && viewer == _soldier.Team;
        _tag.Text = _soldier.DisplayName;
    }

    public void OnSpawn()
    {
        _deadFor = 0f;
        _speed = 0f;
        _reload = _reloadTime = 0f;
        Rotation = new Vector3(0f, _soldier.Cmd.Yaw, 0f);
        Visible = true;
    }

    /// <summary>Ateş edince namlu parlar, tüfek omza vurur.</summary>
    public void Fire()
    {
        _kick = 1f;
        if (_flash is null) return;
        _flashLeft = 0.045f;
        _flash.Visible = true;
        _flash.RotationDegrees = new Vector3(0f, 0f, GD.Randf() * 360f);
        _flash.Scale = Vector3.One * (float)GD.RandRange(0.75, 1.3) * _model.FlashSize;
    }

    public void OnDeath(Vector3 from)
    {
        if (_flash is not null) _flash.Visible = false;
        if (_tag is not null) _tag.Visible = false;
        _magazine.Transform = Transform3D.Identity;
        // Merminin geldiği yönün tersine devrilir (iskelet uzayında).
        Vector3 push = (_soldier.GlobalPosition - from) with { Y = 0f };
        push = push.LengthSquared() < 0.01f ? Vector3.Back : push.Normalized();
        Vector3 local = (Flip.Basis * new Basis(Vector3.Up, -_soldier.Cmd.Yaw)) * push;
        _fallAxis = Vector3.Up.Cross(local).Normalized();
        _deadFor = 0.0001f;
    }

    public override void _Process(double delta)
    {
        float dt = Mathf.Min((float)delta, 0.05f);
        if (!_soldier.Active) { Visible = false; return; }
        if (!_soldier.Alive)
        {
            if (_deadFor > 0f) Fall(dt);
            else Visible = false;
            return;
        }

        if (_soldier.Weapon.Kind != _model.Kind) Take(GunModel.Of(_soldier.Weapon.Kind));
        Rotation = new Vector3(0f, _soldier.Cmd.Yaw, 0f);
        Vector3 local = new Basis(Vector3.Up, -_soldier.Cmd.Yaw) * _soldier.Velocity; // -Z ileri
        local.Y = 0f;
        float blend = 1f - Mathf.Exp(-12f * dt);
        _speed = Mathf.Lerp(_speed, local.Length(), blend);
        _crouch = Mathf.Lerp(_crouch, _soldier.Crouching ? 1f : 0f, 1f - Mathf.Exp(-14f * dt));
        _sprint = Mathf.Lerp(_sprint, _soldier.Sprinting ? 1f : 0f, blend);
        _aim = Mathf.Lerp(_aim, _soldier.AimAmount, blend);
        _reload = Mathf.Lerp(_reload, _soldier.Reloading ? 1f : 0f, blend);
        _reloadTime = _soldier.Reloading ? _reloadTime + dt : 0f;
        _kick *= Mathf.Exp(-22f * dt);
        if (_flash is not null) _flash.Visible = _flashLeft > 0f; // Süre sonra düşer: yavaş bilgisayarda da en az bir kare görünür.
        _flashLeft -= dt;
        _idle += dt;

        // Adımlar hareket yönüne gider, kalça bu yöne yarı yarıya döner; geri giderken adımlar ters oynar.
        float yaw = 0f, way = 1f;
        if (local.Length() > 0.4f)
        {
            yaw = Mathf.Atan2(-local.X, -local.Z);
            if (Mathf.Abs(yaw) > 1.75f) { yaw = Mathf.Wrap(yaw + Mathf.Pi, -Mathf.Pi, Mathf.Pi); way = -1f; }
        }
        // Dururken sol omuz önde: tüfek duruşu. Sola giderken kalça az döner, yoksa bel fazla burulur.
        float hips = local.Length() > 0.4f ? Mathf.Min(yaw * 0.5f - 0.15f * (1f - _sprint), 0.25f) : -0.48f;
        float swing = 1f - Mathf.Exp(-9f * dt);
        _hipYaw = Mathf.Lerp(_hipYaw, hips, swing);
        _stepYaw = Mathf.Lerp(_stepYaw, yaw, swing);

        float pace = _speed * (1f - 0.4f * _crouch); // Eğilerek giderken koşu değil, sık adım.
        (Clip a, Clip b) = pace < Assets.Walk.Speed ? (Assets.Idle, Assets.Walk) : pace < Assets.Run.Speed ? (Assets.Walk, Assets.Run) : (Assets.Run, Assets.Sprint);
        float mix = Mathf.Clamp((pace - a.Speed) / (b.Speed - a.Speed), 0f, 1f);
        float stride = a == Assets.Idle ? b.Stride : Mathf.Lerp(a.Stride, b.Stride, mix);
        _phase = Mathf.PosMod(_phase + way * dt * _speed / stride, 1f);
        float idlePhase = _idle / Assets.Idle.Length + _seed;

        foreach (int bone in _lower)
        {
            Quaternion q = a.Sample(bone, a == Assets.Idle ? idlePhase : _phase).Slerp(b.Sample(bone, _phase), mix);
            _rig.Local[bone] = new Transform3D(new Basis(q), _rig.Rest(bone).Origin);
        }
        // Tüfek omuzdayken gövde, adımların salınımına daha az uyar.
        foreach (int bone in _torso)
        {
            Quaternion calm = Assets.Idle.Sample(bone, idlePhase);
            _rig.Local[bone].Basis = new Basis(_rig.Local[bone].Basis.GetRotationQuaternion().Slerp(calm, 0.55f * (1f - _sprint)).Normalized());
        }
        foreach (int bone in _clavicle) _rig.Local[bone] = _rig.Rest(bone);
        _rig.Local[0].Origin = a.SampleRoot(a == Assets.Idle ? idlePhase : _phase).Lerp(b.SampleRoot(_phase), mix);
        _rig.Begin();

        Legs(dt);
        AimBody();
        Transform3D gun = GunPose();
        AimHead(ref gun);
        Transform3D left = Reload(gun);
        _left.Solve(gun * left, new Vector3(0.45f, -1f, 0f));
        _right.Solve(gun * _model.Hold.Right.Frame, new Vector3(-0.62f, -1f, -0.12f));
        ApplyPose();
        _gun.Transform = Flip * gun;
    }

    /// <summary>Pozu ekrana verir. Kalça eklemleri belden ayrı durduğu için yerleri de yazılır.</summary>
    private void ApplyPose()
    {
        _rig.Apply(_driven);
        foreach (int bone in _thigh) _rig.Skeleton.SetBonePosePosition(bone, _rig.Local[bone].Origin);
    }

    /// <summary>
    /// Kalçanın yüksekliği ve ayakların yeri. Yürürken adımlar kayıttan gelir ve hareket yönüne çevrilir;
    /// dururken sol ayak önde, dizler hafif kırıktır; eğilince sağ diz yere iner.
    /// </summary>
    private void Legs(float dt)
    {
        float still = 1f - Mathf.SmoothStep(0.2f, 1.2f, _speed), run = Mathf.SmoothStep(2.5f, 4.8f, _speed) * (1f - _crouch), turn = _stepYaw - _hipYaw;
        float down = Mathf.Max(0f, -_soldier.Cmd.Pitch) * (1f - _sprint);
        var hips = new Basis(Vector3.Up, _hipYaw);
        // Gövde öne eğildikçe kalça geri gider; ağırlık ayakların üstünde kalır.
        var shift = new Vector3(0f, 0f, -0.04f * run - 0.09f * _sprint);
        for (int i = 0; i < 2; i++)
        {
            Transform3D foot = _rig.Global(_foot[i]), rest = _rig.GlobalRest(_foot[i]);
            Vector3 bend = _rig.Global(_calf[i]).Origin - (_rig.Global(_thigh[i]).Origin + foot.Origin) / 2f;
            // Yere basan yer parmak ucudur: hareket yönüne onun yolu çevrilir, bilek onu izler.
            Vector3 toe = _rig.Global(_toe[i]).Origin, heel = foot.Origin - toe;
            var way = new Basis(Vector3.Up, _hipYaw + turn * 0.5f);
            var step = new Transform3D(way * foot.Basis, (shift + hips * new Vector3(toe.X + toe.Z * Mathf.Sin(turn), 0f, toe.Z * Mathf.Cos(turn)) + way * heel) with { Y = foot.Origin.Y });
            step.Origin += Hold(i, step.Origin - way * heel, toe.Y - _rig.GlobalRest(_toe[i]).Origin.Y, dt);
            // Taban yere düz basar: sol ayak hedefe, sağ ayak dışa dönük.
            var stand = new Transform3D(new Basis(Vector3.Up, i == 0 ? -0.18f : -0.62f) * rest.Basis, new Vector3(i == 0 ? 0.10f : -0.15f, rest.Origin.Y, i == 0 ? 0.17f : -0.15f));
            var kneel = i == 0
                ? new Transform3D(hips * rest.Basis, hips * new Vector3(0.13f, rest.Origin.Y, 0.27f))
                : new Transform3D(new Basis(hips * Vector3.Right, 1.05f) * hips * rest.Basis, hips * new Vector3(-0.13f, 0.155f, -0.11f));
            _plant[i] = step.InterpolateWith(stand, still * (1f - _crouch)).InterpolateWith(kneel, still * _crouch);
            Vector3 rested = _plant[i].Basis * rest.Basis.Transposed() * Vector3.Back, walking = new Basis(Vector3.Up, _hipYaw + turn * 0.35f) * (bend + Vector3.Back * 0.15f);
            Vector3 kneeling = hips * new Vector3(i == 0 ? 0.3f : -0.3f, 0f, 1f);
            _knee[i] = walking.Normalized().Lerp(rested, still * (1f - _crouch)).Lerp(kneeling, still * _crouch);
        }

        Transform3D root = _rig.Global(0);
        Vector3 at = hips * root.Origin + shift + new Vector3(0f, -0.045f * still + 0.05f * _sprint, 0.015f * still - 0.10f * down);
        Vector3 low = hips * new Vector3(0f, 0.40f, -0.14f);
        _rig.SetGlobal(0, new Transform3D(hips * root.Basis, at.Lerp(low, _crouch)));
        for (int i = 0; i < 2; i++)
        {
            _rig.Reach(_thigh[i], _calf[i], _foot[i], _plant[i].Origin, _knee[i]);
            _rig.SetGlobal(_foot[i], new Transform3D(_plant[i].Basis, _rig.Global(_foot[i]).Origin));
        }
    }

    /// <summary>
    /// Yere değen parmak ucu bastığı noktada kalır: kaydın adımı ile askerin gerçek hızı arasındaki küçük fark
    /// ayağı kaydırmaz, ayak kalkınca yumuşakça kapanır. Dönen değer iskelet uzayında eklenecek kaymadır.
    /// </summary>
    private Vector3 Hold(int i, Vector3 toe, float height, float dt)
    {
        Basis toWorld = new Basis(Vector3.Up, _soldier.Cmd.Yaw) * Flip.Basis;
        Vector3 now = _soldier.GetGlobalTransformInterpolated().Origin + toWorld * toe, move = (now - _lastToe[i]) with { Y = 0f };
        _lastToe[i] = now;
        if (height < 0.03f && move.Length() < 0.45f * _speed * dt) _slip[i] = (_slip[i] - move).LimitLength(0.14f);
        else _slip[i] *= Mathf.Exp(-14f * dt);
        return toWorld.Transposed() * _slip[i];
    }

    private void AimBody()
    {
        float pitch = Mathf.Clamp(_soldier.Cmd.Pitch, -1.1f, 1.0f), hold = 1f - _sprint;
        float lean = 0.15f + 0.05f * _aim + (0.14f + 0.30f * Mathf.SmoothStep(0.2f, 1.2f, _speed)) * _crouch - 0.10f * _sprint;
        // Yukarı bakarken bel, aşağı bakarken daha çok omuz ve boyun eğilir.
        lean -= pitch * (pitch > 0f ? 0.60f : 0.42f);
        // Gövdeyi kalçadan bağımsız olarak nişan yönüne çevirir; tüfek için sol omuz öne geçer.
        float twist = -_hipYaw - Blade * hold;
        // Bu iskelette bacaklar bel kemiğine bağlıdır; bel dönerken oldukları yerde kalmaları gerekir.
        Transform3D left = _rig.Global(_thigh[0]), right = _rig.Global(_thigh[1]);
        foreach (int bone in _torso)
        {
            var turn = new Basis(Vector3.Up, twist / 3f);
            var bend = new Basis(Vector3.Right, lean / 3f);
            _rig.Rotate(bone, new Basis(Vector3.Back, 0.03f * _aim) * bend * turn);
        }
        _rig.SetGlobal(_thigh[0], left);
        _rig.SetGlobal(_thigh[1], right);
        // Omuzlar dipçiğin çevresinde öne toplanır; sol omuz kundağa uzanır.
        _rig.Rotate(_clavicle[0], new Basis(Vector3.Up, -0.30f * hold - 0.12f * _sprint));
        _rig.Rotate(_clavicle[1], new Basis(Vector3.Up, 0.16f) * new Basis(Vector3.Back, -0.10f * _aim * hold));
    }

    /// <summary>Tüfeğin iskelet uzayındaki yeri: dipçik omuz çukurunda, namlu nişan yönünde.</summary>
    private Transform3D GunPose()
    {
        Vector3 pocket = _rig.Global(_clavicle[1]) * _pocket;
        float loose = (1f - _aim) * (1f - _sprint);
        var up = new Basis(Vector3.Right, -_soldier.Cmd.Pitch * (1f - 0.6f * _sprint));
        // Koşarken namlu sola ve aşağı bakar; şarjör değişirken kalkar ve yana yatar.
        Basis hold = new Basis(Vector3.Up, 0.95f * _sprint) * new Basis(Vector3.Right, 0.45f * _sprint + 0.05f * loose - 0.20f * _reload) * new Basis(Vector3.Back, 0.38f * _reload);
        Basis basis = up * hold * Flip.Basis;
        Vector3 offset = new Vector3(0f, -0.035f, 0f) * loose + new Vector3(-0.07f, -0.06f, 0.03f) * _sprint;
        basis *= new Basis(Vector3.Right, 0.035f * _kick);
        offset += basis * new Vector3(0f, 0f, 0.022f * _kick);
        return new Transform3D(basis, pocket + offset - basis * _model.Hold.Butt);
    }

    /// <summary>Baş hedefe bakar; nişanda sağ göz nişangâhın arkasına gelecek kadar dipçiğe yatar.</summary>
    private void AimHead(ref Transform3D gun)
    {
        float cheek = _aim * (1f - _sprint) * (1f - _reload);
        var view = new Basis(Vector3.Right, 0.04f - _soldier.Cmd.Pitch * 0.9f) * new Basis(Vector3.Back, 0.05f + 0.20f * cheek);
        Vector3 eye = view * _eye, target = gun * _model.Hold.Eye - eye;

        Transform3D neck = _rig.Global(_neck);
        Vector3 have = (_rig.Global(_head).Origin - neck.Origin).Normalized(), want = (target - neck.Origin).Normalized();
        Vector3 axis = have.Cross(want);
        float angle = Mathf.Min(have.AngleTo(want), 0.75f) * (0.25f + 0.75f * cheek);
        if (axis.LengthSquared() > 1e-6f) _rig.Rotate(_neck, new Basis(axis.Normalized(), angle));
        Vector3 head = _rig.Global(_head).Origin;
        _rig.SetGlobal(_head, new Transform3D(view * _rig.GlobalRest(_head).Basis, head));
        // Kalan küçük farkı tüfek kapatır.
        gun.Origin += (head - target).LimitLength(0.045f) * cheek;
    }

    /// <summary>Sol elin tüfek uzayındaki yeri. Şarjör değişirken eski şarjörü çeker, cepten yenisini alıp takar.</summary>
    private Transform3D Reload(Transform3D gun)
    {
        Transform3D grip = _model.Hold.Left.Frame;
        float t = _reloadTime / _soldier.Weapon.Spec.ReloadTime;
        Transform3D shift = Transform3D.Identity;
        if (t is > 0f and < 1f)
        {
            Transform3D seated = _model.Hold.Magazine.Frame, pulled = seated.Translated(new Vector3(-0.01f, -0.15f, 0.02f));
            Transform3D pouch = new(seated.Basis, gun.AffineInverse() * (_rig.Global(_spine1) * _pouch));
            Transform3D hand = grip.InterpolateWith(seated, Mathf.SmoothStep(0f, 0.15f, t));
            hand = hand.InterpolateWith(pulled, Mathf.SmoothStep(0.20f, 0.32f, t));
            hand = hand.InterpolateWith(pouch, Mathf.SmoothStep(0.30f, 0.46f, t));
            hand = hand.InterpolateWith(pulled, Mathf.SmoothStep(0.50f, 0.66f, t));
            hand = hand.InterpolateWith(seated, Mathf.SmoothStep(0.66f, 0.76f, t));
            if (t is > 0.20f and < 0.76f) shift = hand * seated.AffineInverse();
            grip = hand.InterpolateWith(grip, Mathf.SmoothStep(0.84f, 1f, t));
        }
        _magazine.Transform = shift;
        return grip;
    }

    // ---------------------------------------------------------------- Ölüm

    private void Fall(float dt)
    {
        _deadFor += dt;
        float t = Mathf.Min(1f, _deadFor / 0.62f);
        float down = t * t * (3f - 2f * t);
        float limp = Mathf.SmoothStep(0f, 0.6f, t);

        foreach (int bone in _lower)
            _rig.Local[bone] = new Transform3D(new Basis(Assets.Idle.Sample(bone, _seed)), _rig.Rest(bone).Origin);
        foreach (string side in new[] { "L", "R" })
        foreach (string part in new[] { "Clavicle", "UpperArm", "UpperArmTwist", "Forearm", "ForeTwist", "Hand" })
        {
            int bone = _rig.Bone($"{side} {part}");
            Transform3D rest = _rig.Rest(bone);
            _rig.Local[bone] = new Transform3D(_rig.Local[bone].Basis.Orthonormalized().Slerp(rest.Basis.Orthonormalized(), limp * 0.4f), rest.Origin);
        }
        float tall = _rig.Rest(0).Origin.Y;
        _rig.Local[0].Origin = new Vector3(0f, tall, 0f);
        _rig.Begin();

        // Önce dizler çözülür, sonra gövde yere yatar.
        float bendy = Mathf.Sin(Mathf.Min(1f, t * 1.25f) * Mathf.Pi) * 0.5f + 0.14f * down;
        float hip = Mathf.Lerp(tall, 0.15f, down);
        var tilt = new Basis(_fallAxis, Mathf.DegToRad(86f) * down);
        Transform3D root = _rig.Global(0);
        Vector3 away = _fallAxis.Cross(Vector3.Up) * -0.42f * down;
        _rig.SetGlobal(0, new Transform3D(tilt * root.Basis, new Vector3(0f, hip, 0f) - away));
        for (int i = 0; i < 2; i++)
        {
            float own = bendy * (i == 0 ? 1.25f : 0.8f);
            Vector3 hinge = tilt * new Vector3(1f, 0f, i == 0 ? 0.25f : -0.25f).Normalized();
            _rig.Rotate(_thigh[i], new Basis(hinge, -own * 0.75f));
            _rig.Rotate(_calf[i], new Basis(hinge, own * 1.3f));
        }
        _rig.Rotate(_spine1, new Basis(tilt * Vector3.Right, 0.10f * down));
        _rig.Rotate(_head, new Basis(tilt * Vector3.Up, 0.5f * down * Mathf.Sin(_seed * 5f)));
        ApplyPose();

        // Tüfek elden düşer.
        Transform3D gun = _gun.Transform;
        var ground = new Transform3D(new Basis(Vector3.Up, 0.9f + _seed) * new Basis(Vector3.Back, Mathf.Pi / 2f), new Vector3(0.55f, 0.04f, -0.25f));
        _gun.Transform = new Transform3D(new Basis(gun.Basis.GetRotationQuaternion().Slerp(ground.Basis.GetRotationQuaternion(), 1f - Mathf.Exp(-7f * dt))),
            gun.Origin.Lerp(ground.Origin, 1f - Mathf.Exp(-7f * dt)));
    }

    /// <summary>Kolu, bileği verilen yere getirecek şekilde uzatır.</summary>
    private sealed class Arm(Rig rig, string side)
    {
        private readonly int _clavicle = rig.Bone($"{side} Clavicle"), _upper = rig.Bone($"{side} UpperArm"), _fore = rig.Bone($"{side} Forearm"), _hand = rig.Bone($"{side} Hand");
        private readonly int _shoulder = rig.Bone($"{side} UpperArmTwist"), _wrist = rig.Bone($"{side} ForeTwist");
        private readonly Basis _toBone = RestFrame(rig, side).Transposed() * rig.GlobalRest(rig.Bone($"{side} Hand")).Basis;
        private readonly Basis _straightHand = rig.Natural(rig.Bone($"{side} Forearm"), rig.Bone($"{side} Hand"));
        private readonly Basis _straightArm = rig.Natural(rig.Bone($"{side} Clavicle"), rig.Bone($"{side} UpperArm"));

        private static Basis RestFrame(Rig rig, string side)
        {
            (Vector3 fingers, Vector3 palm) = Assets.HandAxes(rig, side);
            return Rig.Frame(fingers, palm);
        }

        /// <summary>wrist: bileğin iskelet uzayındaki yeri ve parmak/avuç yönleri. pole: dirseğin bakacağı yön.</summary>
        public void Solve(Transform3D wrist, Vector3 pole)
        {
            rig.Local[_wrist] = rig.Rest(_wrist); // Burulma her karede sıfırdan hesaplanır, birikmez.
            rig.Reach(_upper, _fore, _hand, wrist.Origin, pole);
            // Kolun kendi ekseninde dönüşü omuzda değil dirseğe doğru artar: omuz kumaşı burulmaz.
            Transform3D upper = rig.Global(_upper);
            Basis hanging = (rig.Global(_clavicle).Basis * _straightArm).Orthonormalized();
            Vector3 was = (hanging * rig.Rest(_fore).Origin).Normalized(), now = (rig.Global(_fore).Origin - upper.Origin).Normalized();
            Basis swung = new Basis(new Quaternion(was, now)) * hanging;
            rig.SetGlobal(_shoulder, new Transform3D(swung.Orthonormalized().Slerp(upper.Basis.Orthonormalized(), 0.3f), upper.Origin));

            Basis wanted = wrist.Basis * _toBone;
            // Bileğin dönüşü de ön kol boyunca yayılır.
            Transform3D fore = rig.Global(_fore);
            Vector3 axis = (rig.Global(_hand).Origin - fore.Origin).Normalized();
            Quaternion turn = (wanted * (fore.Basis * _straightHand).Transposed()).GetRotationQuaternion().Normalized();
            float roll = Mathf.Wrap(2f * Mathf.Atan2(new Vector3(turn.X, turn.Y, turn.Z).Dot(axis), turn.W), -Mathf.Pi, Mathf.Pi);
            rig.Rotate(_fore, new Basis(axis, roll * 0.15f));
            rig.Rotate(_wrist, new Basis(axis, roll * 0.65f));
            rig.SetGlobal(_hand, new Transform3D(wanted, rig.Global(_hand).Origin));
        }
    }
}
