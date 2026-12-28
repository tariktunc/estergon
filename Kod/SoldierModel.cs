using System;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Askerin görünen gövdesi. Bacaklar, kalça ve gövde duruşu hareket kayıtlarından gelir (Moves); göğüs nişan yönünü izler,
/// kollar silahın tutma noktalarına uzanır. İskelet +Z yönüne bakar; o yüzden 180° dönük durur.
/// </summary>
public partial class SoldierModel : Node3D
{
    private static readonly Transform3D Flip = new(new Basis(Vector3.Up, Mathf.Pi), Vector3.Zero);

    private Soldier _soldier = null!;
    private Rig _rig = null!;
    private Node3D _gun = null!;
    private MeshInstance3D _body = null!, _magazine = null!;
    private GunModel _model = null!;
    private byte _look;
    private Arm _left = null!, _right = null!;
    private Label3D? _tag, _botTag;
    private int[] _driven = [], _recorded = [], _fingers = [], _arms = [];
    private int _pelvis, _spine, _spine1, _spine2, _neck, _head, _hand;
    private readonly int[] _clavicle = new int[2];
    private readonly Transform3D[] _plant = new Transform3D[2]; // Ayakların basacağı yer
    private readonly Vector3[] _knee = new Vector3[2]; // Dizlerin baktığı yön
    private readonly Vector3[] _slip = new Vector3[2], _lastToe = new Vector3[2]; // Yere basan ayağı yerinde tutan düzeltme (dünya yönünde, iskelet ölçeğinde)
    private Vector3 _pocket, _pouch, _eye;
    private Vector3 _hipTop, _chestTop; // Kalça ve göğüs kemiğinin dik dururken yukarı bakan ekseni
    private Quaternion _square; // Nişan kaydındaki öne kapanmış göğsü dikleştirir
    private readonly int[] _thigh = new int[2], _calf = new int[2], _foot = new int[2], _toe = new int[2];

    private readonly Pose _pose = new(), _last = new(); // Bu karenin karışımı; ölürken son canlı duruş
    private Vector2 _pace; // İskelet uzayında yumuşatılmış hız: x sola, y öne
    private float _phase, _speed, _crouch, _dash, _aim, _reload, _reloadTime, _idle, _low;
    private float _deadFor, _kick, _flashLeft, _firedFor = 9f, _hurtFor = 9f, _health;
    private float _base, _turned = 1f, _turnFrom; // Ayakların dünyadaki yönü; yerinde dönerken adımın neresinde olduğu
    private int _hurt, _deaths;
    private MeshInstance3D? _flash;
    private Clip _fall = null!;
    private float _fallYaw;
    private float _seed;

    public Node3D Muzzle { get; private set; } = null!;
    /// <summary>Giysisi hangi takımın?</summary>
    public Team Side { get; private set; }
    /// <summary>Hangi karakterin gövdesiyle kuruldu? Askerin seçimi değiştiyse gövde doğarken yenilenir.</summary>
    public CharacterKind Look { get; private set; }
    /// <summary>Elinde görünen silah.</summary>
    public WeaponKind Gun => _model.Kind;
    /// <summary>Boş kovanın çıktığı yer (dünyada).</summary>
    public Vector3 PortPosition => _gun.GlobalTransform * _model.PropPort;

    public void Setup(Soldier soldier) => _soldier = soldier;

    public override void _Ready()
    {
        Scale = Vector3.One * Soldier.Scale; // Poz 1,8 m'lik iskelette hesaplanır; gövde, silah ve etiket birlikte büyür.
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; // Gövde zaten yumuşatılmış askere bağlı.
        Assets.Load();
        (Side, Look) = (_soldier.Team, _soldier.Look);
        Node3D body = Assets.CreateSoldier(Side, Look, out Skeleton3D skeleton, _soldier.Id / 2 % Assets.Looks);
        body.Transform = Flip;
        AddChild(body);
        _rig = new Rig(skeleton);
        _pelvis = _rig.Bone("Pelvis");
        _spine = _rig.Bone("Spine");
        _spine1 = _rig.Bone("Spine1");
        _spine2 = _rig.Bone("Spine2");
        _neck = _rig.Bone("Neck");
        _head = _rig.Bone("Head");
        _hand = _rig.Bone("R Hand");
        string[] sides = ["L", "R"];
        for (int i = 0; i < 2; i++)
        {
            _thigh[i] = _rig.Bone($"{sides[i]} Thigh");
            _calf[i] = _rig.Bone($"{sides[i]} Calf");
            _foot[i] = _rig.Bone($"{sides[i]} Foot");
            _toe[i] = _rig.Bone($"{sides[i]} Toe0");
            _clavicle[i] = _rig.Bone($"{sides[i]} Clavicle");
        }
        _recorded = [.. Moves.Bones.Select(_rig.Bone)];
        _arms = [.. sides.SelectMany(s => new[] { "UpperArm", "UpperArmTwist", "Forearm", "ForeTwist", "Hand" }.Select(b => _rig.Bone($"{s} {b}")))];
        _driven = [.. _recorded.Union(_arms)];

        _fingers = [.. sides.SelectMany(s => Enumerable.Range(0, 15).Select(i => _rig.Bone($"{s} Finger{i / 3}{(i % 3 == 0 ? "" : i % 3)}")))];
        _rig.Apply(Enumerable.Range(0, _rig.Local.Length).ToArray());
        _left = new Arm(_rig, "L");
        _right = new Arm(_rig, "R");
        CharacterModels.Fit fit = CharacterModels.FitOf(Look); // Omuz, cep ve göz karakterin giysisine göre
        _pocket = _rig.GlobalRest(_clavicle[1]).AffineInverse() * fit.Pocket;
        _pouch = _rig.GlobalRest(_spine1).AffineInverse() * fit.Pouch;
        _eye = fit.Eye - _rig.GlobalRest(_head).Origin;
        MeasureStance();
        MeasureSoles();

        AddChild(_gun = new Node3D { Name = "Silah" });
        _gun.AddChild(_body = new MeshInstance3D { Name = "Govde" });
        _gun.AddChild(_magazine = new MeshInstance3D { Name = "Sarjor" });
        _gun.AddChild(Muzzle = new Node3D());
        Take(_soldier.Weapon);
        _seed = _soldier.Id * 1.37f;

        foreach (GeometryInstance3D mesh in FindChildren("*", "GeometryInstance3D", true, false).Cast<GeometryInstance3D>())
        {
            mesh.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
            if (_soldier.Probed) mesh.GIMode = GeometryInstance3D.GIModeEnum.Dynamic;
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
        _botTag = BotTag.Overhead(_tag);
    }

    /// <summary>Askerin eline verilen silahı koyar: biçim, namlu ucu ve parmakların duruşu değişir.</summary>
    private void Take(Weapon weapon)
    {
        _look = weapon.Look;
        GunModel model = _model = Looks.Model(weapon.Kind, weapon.Look);
        (_body.Mesh, _magazine.Mesh, Muzzle.Position) = (model.Body, model.Magazine, model.PropMuzzle);
        _long = 1.6f * Mathf.Clamp(model.Hold.Butt.Z - model.Hold.Left.Wrist.Z - 0.56f, 0f, 0.12f);
        _short = Mathf.Clamp(model.Hold.Butt.Z - model.Body.GetAabb().End.Z, 0f, 0.12f);
        model.Wear(_body, Looks.Skin(weapon));
        for (int i = 0; i < _rig.Local.Length; i++) _rig.Local[i] = _rig.Rest(i);
        Wrap("L", model.Hold.Left, GunHold.LeftThumb, [30f, 55f, 35f], [30f, 55f, 35f]);
        if (model.Name == Slap.Name) Wrap("R", model.Hold.Right, Slap.Thumb, [4f, 6f, 5f], [6f, 9f, 8f], true); // Açık el, parmaklar bitişik
        else Wrap("R", model.Hold.Right, GunHold.RightThumb, [26f, 30f, 20f], [40f, 66f, 62f]);
        _rig.Apply(_fingers);
    }

    /// <summary>Parmakları silaha sarar. Ele göre duruşları değişmediği için silah başına bir kez hesaplanır.</summary>
    private void Wrap(string side, Grip grip, Vector3 thumb, float[] index, float[] others, bool together = false)
    {
        _rig.Begin();
        (Vector3 fingers, Vector3 palm) = Assets.HandAxes(_rig, side);
        Vector3 axis = fingers.Cross(palm).Normalized();
        for (int f = 1; together && f <= 4; f++)
        {
            int root = _rig.Bone($"{side} Finger{f}");
            Vector3 now = (_rig.Global(_rig.Bone($"{side} Finger{f}1")).Origin - _rig.Global(root).Origin).Normalized();
            Vector3 straight = (now - axis * now.Dot(axis) * 0.9f).Normalized(), turn = now.Cross(straight);
            if (turn.LengthSquared() > 1e-6f) _rig.Rotate(root, new Basis(turn.Normalized(), now.AngleTo(straight)));
        }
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
        BotTag.Arrange(_tag, _botTag!, _soldier);
    }

    public void OnSpawn()
    {
        _deadFor = 0f;
        _speed = _reload = _reloadTime = 0f;
        _pace = Vector2.Zero;
        _firedFor = _hurtFor = 9f;
        _health = _soldier.Health;
        _base = _soldier.Cmd.Yaw;
        _turned = 1f;
        ResetMoves();
        Rotation = new Vector3(0f, _soldier.Cmd.Yaw, 0f);
        Visible = _gun.Visible = true;
    }

    /// <summary>Elden bırakılan silahın dünyadaki yeri. Ölenin elindeki gizlenir: silahı artık yerde ayrı durur.</summary>
    public Transform3D LetGo()
    {
        if (!_soldier.Alive) _gun.Visible = false;
        return _gun.GlobalTransform;
    }

    /// <summary>Ateş edince namlu parlar, tüfek omza vurur.</summary>
    public void Fire()
    {
        if (_model.Melee)
        {
            _slash = 0f;
            FromRight = !FromRight;
            return;
        }
        _kick = 1f;
        _firedFor = 0f;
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
        if (_bomb is not null) _bomb.Visible = false;
        _magazine.Transform = Transform3D.Identity;
        // Merminin geldiği yönün tersine devrilir (iskelet uzayında): kayıtlardan düşüş yönü en uygun olan seçilir,
        // kalan fark gövde düşerken kapanır. Aynı asker art arda aynı biçimde düşmez.
        Vector3 push = (_soldier.GlobalPosition - from) with { Y = 0f };
        push = push.LengthSquared() < 0.01f ? Vector3.Back : push.Normalized();
        Vector3 local = (Flip.Basis * new Basis(Vector3.Up, -_soldier.Cmd.Yaw)) * push;
        _deaths++;
        float best = float.MinValue;
        for (int i = 0; i < 3; i++)
        {
            Clip clip = Moves.Of(Move.Die, i);
            float fit = clip.Falls.Dot(local) + 0.75f * ((_soldier.Id + _deaths * 2 + i) % 3 / 2f);
            if (fit > best) (best, _fall) = (fit, clip);
        }
        float want = Mathf.Atan2(local.X, local.Z), have = Mathf.Atan2(_fall.Falls.X, _fall.Falls.Z);
        _fallYaw = Mathf.Clamp(Mathf.Wrap(want - have, -Mathf.Pi, Mathf.Pi), -1.2f, 1.2f);
        for (int i = 0; i < _recorded.Length; i++) _last.Turn[i] = _rig.Local[_recorded[i]].Basis.GetRotationQuaternion();
        _last.Root = _rig.Local[_pelvis].Origin;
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

        if ((_soldier.Weapon.Kind, _soldier.Weapon.Look) != (_model.Kind, _look)) Take(_soldier.Weapon);
        Rotation = new Vector3(0f, _soldier.Cmd.Yaw, 0f);
        Vector3 local = new Basis(Vector3.Up, -_soldier.Cmd.Yaw) * _soldier.Velocity; // -Z ileri
        float blend = 1f - Mathf.Exp(-12f * dt);
        // İskelet uzayında: büyüyen adım aynı hızda daha seyrek atılır. Yön değişince hız sıfırdan geçer, adımlar birbirine girmez.
        _pace = _pace.Lerp(new Vector2(-local.X, -local.Z) / Soldier.Scale, blend);
        _speed = _pace.Length();
        _crouch = Mathf.Lerp(_crouch, _soldier.Crouching ? 1f : 0f, 1f - Mathf.Exp(-14f * dt));
        // Tam hızda, öne ve çaprazına giderken bacaklar uzun adım atar; gövde ve silah yürüyüşteki gibi durur.
        bool ahead = _pace.Y > 0.6f * _speed && !_soldier.Silent && !_soldier.Crouching;
        _dash = Mathf.Lerp(_dash, ahead ? Mathf.SmoothStep(4.35f, 4.95f, _speed) : 0f, blend);
        _aim = Mathf.Lerp(_aim, _soldier.AimAmount, blend);
        _low = Mathf.MoveToward(_low, _soldier.Skill.Lowered ? 1f : 0f, dt * 6f); // Yetenek yaparken silah iner.
        _reload = Mathf.Lerp(_reload, _soldier.Reloading ? 1f : 0f, blend);
        _reloadTime = _soldier.Reloading ? _reloadTime + dt : 0f;
        _kick *= Mathf.Exp(-22f * dt);
        _firedFor += dt;
        _hurtFor += dt;
        _rest = Mathf.Lerp(_rest, _firedFor > 0.5f ? 1f : 0f, 1f - Mathf.Exp((_firedFor > 0.5f ? -5f : -30f) * dt));
        if (_soldier.Health < _health - 0.5f && _hurtFor > 0.18f) (_hurtFor, _hurt) = (0f, 1 - _hurt); // Can azaldı: vuruldu.
        _health = _soldier.Health;
        if (_flash is not null) _flash.Visible = _flashLeft > 0f; // Süre sonra düşer: yavaş bilgisayarda da en az bir kare görünür.
        _flashLeft -= dt;
        _slash += dt;
        _idle += dt;
        FollowMoves(dt);
        float around = Turn(dt);

        Record(dt);
        for (int i = 0; i < _recorded.Length; i++)
        {
            int bone = _recorded[i];
            _rig.Local[bone] = new Transform3D(new Basis(_pose.Turn[i]), bone == _pelvis ? _pose.Root : _rig.Rest(bone).Origin);
        }
        _rig.Begin();

        Nudge.Frame extra = Extra();
        Legs(dt, around, extra);
        AimBody(extra);
        Transform3D gun = GunPose(extra);
        AimHead(ref gun, extra);
        Draw(ref gun);
        Transform3D left = Reload(gun);
        _left.Solve(gun * left, new Vector3(0.45f, -1f, 0f));
        if (_model.Melee) gun *= Slash();
        _right.Solve(Toss(gun * _model.Hold.Right.Frame), new Vector3(-0.45f - 0.25f * _aim, -1f, -0.12f));
        if (_model.Melee) gun.Origin += _rig.Global(_hand).Origin - gun * _model.Hold.Right.Wrist; // Kol yetişmezse bıçak elle kalır.
        _rig.Apply(_driven);
        _gun.Transform = Flip * gun;
    }

    /// <summary>
    /// Kayıtları karıştırır: durma, gidilen yöne en yakın iki yürüme ve koşma, uzun adım, eğilme, havada durma ve yere inme.
    /// Adımın evresi gidilen yola bağlıdır; ayak, asker ne kadar ilerlerse o kadar geri gider.
    /// </summary>
    private void Record(float dt)
    {
        float idle = _idle / Moves.Of(Move.Stand).Length + _seed;
        float going = Mathf.SmoothStep(0.10f, 1.10f, _speed) * (1f - _slide), up = 1f - _crouch, air = 0.92f * _air * (1f - _slide) * up; // Eğilen, havada da eğik kalır.
        float run = Mathf.Clamp((_speed - Moves.Of(Move.Walk).Speed) / (Moves.Of(Move.Run).Speed - Moves.Of(Move.Walk).Speed), 0f, 1f) * (1f - _dash);
        float walk = 1f - run - _dash;
        float way = _speed > 0.01f ? Mathf.PosMod((Mathf.Atan2(_pace.X, _pace.Y) - Lead) / (Mathf.Pi / 4f), 8f) : 0f;
        int near = (int)way % 8, next = (near + 1) % 8;
        float part = way - Mathf.Floor(way);

        float stride = up * (Side(Move.Walk) * walk + Side(Move.Run) * run + Moves.Of(Move.Sprint).Stride * _dash) + _crouch * Side(Move.CrouchWalk);
        _phase = Mathf.PosMod(_phase + Mathf.Min(dt * _speed * Striding / Mathf.Max(stride * going, 0.3f), 0.2f), 1f);

        _pose.Clear();
        _pose.Mix(Moves.Of(Move.Stand), idle, Mathf.Max(up, _slide) * (1f - going));
        Both(Move.Walk, going * up * walk);
        Both(Move.Run, going * up * run);
        _pose.Mix(Moves.Of(Move.Sprint), _phase, going * up * _dash);
        _pose.Mix(Moves.Of(Move.Crouch), idle, (1f - going) * _crouch * (1f - _slide));
        Both(Move.CrouchWalk, going * _crouch);
        // Yere inince dizler kırılır; koşarken daha az, çünkü adım sürer.
        float land = _landing * (1f - Mathf.SmoothStep(0.10f, 0.55f, _landed)) * (0.62f - 0.40f * going) * up * (1f - _slide);
        if (land > 0.004f) Over(Moves.Of(Move.Land), (_landed + 0.05f) / Moves.Of(Move.Land).Length, land);
        if (air > 0.004f) Over(Moves.Of(Move.Air), 0.35f * Mathf.Min(1f, _airTime / 0.22f) + 0.65f * _drop, air);

        float Side(Move move) => Mathf.Lerp(Moves.Of(move, near).Stride, Moves.Of(move, next).Stride, part);
        void Both(Move move, float weight)
        {
            _pose.Mix(Moves.Of(move, near), _phase, weight * (1f - part));
            _pose.Mix(Moves.Of(move, next), _phase, weight * part);
        }
        void Over(Clip clip, float at, float weight) => _pose.Mix(clip, at, weight / (1f - weight) * _pose.Total); // Ötekilerin üstüne: payı tam weight olur.
    }

    /// <summary>
    /// Yerinde dönerken ayaklar bastıkları yerde kalır; gövde fazla dönünce kısa bir adımla yetişir.
    /// Dönen değer ayakların gövdeye göre açısıdır (iskelet uzayında).
    /// </summary>
    private float Turn(float dt)
    {
        const float most = 0.62f, step = 0.30f;
        float yaw = _soldier.Cmd.Yaw, off = Mathf.Wrap(_base - yaw, -Mathf.Pi, Mathf.Pi);
        if (_speed > 0.35f || _slide > 0.05f || _air > 0.05f) off *= Mathf.Exp(-14f * dt);
        else if (_turned < 1f)
        {
            _turned = Mathf.Min(1f, _turned + dt / step);
            off = Mathf.Lerp(_turnFrom, 0f, Mathf.SmoothStep(0f, 1f, _turned));
        }
        else if (Mathf.Abs(off) > most) (_turned, _turnFrom) = (0f, Mathf.Clamp(off, -most, most));
        off = Mathf.Clamp(off, -1.1f * most, 1.1f * most);
        _base = yaw + off;
        return off;
    }

    /// <summary>O an süren kısa hareketlerin toplamı.</summary>
    private Nudge.Frame Extra()
    {
        Nudge.Frame sum = new(Vector3.Zero, Vector3.Zero, Quaternion.Identity, Quaternion.Identity, Quaternion.Identity, Quaternion.Identity);
        if (_reload > 0.01f) Add(Moves.Extra(Move.Reload).At(_reloadTime / _soldier.Weapon.Spec.ReloadTime), _reload);
        Nudge fire = Moves.Extra(Move.Fire), hurt = Moves.Extra(Move.Hurt, _hurt);
        if (_firedFor < fire.Length) Add(fire.At(_firedFor / fire.Length), 0.7f);
        if (_hurtFor < hurt.Length) Add(hurt.At(_hurtFor / hurt.Length), 1f);
        if (_model.Name == Slap.Name && _slash < Slap.Time) sum = sum with { Chest = Slap.Chest(_slash / Slap.Time, FromRight) * sum.Chest };
        if (_model.Kind == WeaponKind.Cutter && _slash < Cutter.SweepTime) sum = sum with { Chest = Cutter.Chest(_slash / Cutter.SweepTime, FromRight) * sum.Chest };
        return sum;

        void Add(Nudge.Frame f, float k) => sum = new(sum.Hips + f.Hips * k, sum.Gun + f.Gun * k, Part(f.HipTurn, k) * sum.HipTurn, Part(f.Chest, k) * sum.Chest, Part(f.Head, k) * sum.Head, Part(f.GunTurn, k) * sum.GunTurn);
        static Quaternion Part(Quaternion q, float k) => Pose.Blend(Quaternion.Identity, q, k);
    }

    /// <summary>Uzun adımın yalnız öne giden kaydı vardır: çapraz giderken bütün alt gövde o yöne döner. Öteki adımların her yöne kaydı vardır.</summary>
    private float Lead => _dash * (1f - _slide) * (_speed > 0.3f ? Mathf.Clamp(Mathf.Atan2(_pace.X, _pace.Y), -0.8f, 0.8f) : 0f);

    /// <summary>Kalçanın ve ayakların yeri kayıttan gelir; basan ayak yerinde tutulur, kayma duruşu üstüne biner.</summary>
    private void Legs(float dt, float around, in Nudge.Frame extra)
    {
        float slideWay = _slide * (_speed > 0.3f ? Mathf.Clamp(Mathf.Atan2(_pace.X, _pace.Y), -0.60f, 0.75f) : 0f);
        var turn = new Basis(Vector3.Up, Lead + around);
        Transform3D pelvis = _rig.Global(_pelvis);
        float step = _turned < 1f ? _turned * 2f : 0f;
        for (int i = 0; i < 2; i++)
        {
            Transform3D foot = _rig.Global(_foot[i]);
            Vector3 toe = turn * _rig.Global(_toe[i]).Origin + Ahead;
            _plant[i] = new Transform3D(turn * foot.Basis, turn * foot.Origin + Ahead);
            _plant[i].Origin += Hold(i, toe, toe.Y - _rig.GlobalRest(_toe[i]).Origin.Y, dt);
            if (step > i && step < i + 1) _plant[i].Origin.Y += 0.055f * Mathf.Sin((step - i) * Mathf.Pi);
            _knee[i] = _plant[i].Basis * Vector3.Back;
        }
        var hips = new Basis(Vector3.Up, slideWay);
        PlaceFeet(hips);
        for (int i = 0; i < 2; i++) _plant[i].Origin.Y += Sunk(i);
        float down = Mathf.Max(0f, -_soldier.Cmd.Pitch);
        pelvis.Origin.Y = Steady(pelvis.Origin.Y);
        Vector3 at = turn * pelvis.Origin + Ahead + extra.Hips + new Vector3(0f, -0.10f * Bounce * (1f - _crouch), -0.05f * down);
        _rig.SetGlobal(_pelvis, Seat(Hinge(new Transform3D(turn * pelvis.Basis, at), extra.HipTurn), hips));
        for (int i = 0; i < 2; i++)
        {
            _rig.Pull(_thigh[i], _calf[i], _foot[i], _plant[i].Origin, _knee[i], _slide);
            OpenKnee(i);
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
        Vector3 now = _soldier.GetGlobalTransformInterpolated().Origin / Soldier.Scale + toWorld * toe, move = (now - _lastToe[i]) with { Y = 0f };
        _lastToe[i] = now;
        if (height < 0.03f && move.Length() < (height < 0.008f ? 0.95f : 0.45f) * _speed * dt) _slip[i] = (_slip[i] - move).LimitLength(Mathf.Lerp(0.14f, 0.24f, Mathf.Max(_crouch, Mathf.SmoothStep(4.7f, 6.3f, _speed))));
        else _slip[i] *= Mathf.Exp(-14f * dt);
        return toWorld.Transposed() * _slip[i];
    }

    /// <summary>
    /// Göğüs silaha göre yan durur ve bakış yönünü izler; giderken adımın sağa sola dönüşünden bir pay alır.
    /// Eğim kalçadan gelir (Hinge), sırt düz kalır; kalan dönüş bel omurlarına dağılır.
    /// </summary>
    private void AimBody(in Nudge.Frame extra)
    {
        float pitch = Mathf.Clamp(_soldier.Cmd.Pitch, -1.1f, 1.0f), going = Mathf.SmoothStep(0.2f, 1.2f, _speed);
        Clip stand = Moves.Of(Move.Stand);
        stand.Find(_idle / stand.Length + _seed, out int a, out int b, out float mix);
        Quaternion aim = Quaternion.Identity;
        for (int i = 0; i < 4; i++) aim *= Pose.Blend(stand.Turn[a][i], stand.Turn[b][i], mix); // Kalça ve üç bel omuru
        // Yukarı bakarken bel, aşağı bakarken daha çok omuz ve boyun çalışır.
        float lean = Lean - pitch * (pitch > 0f ? 0.55f : 0.36f);
        Quaternion chest = new Quaternion(Vector3.Right, lean) * new Quaternion(Vector3.Up, 0.72f - _model.Hold.Twist - _long) * _square * aim;
        Quaternion own = Tip(_rig.Global(_spine2).Basis, _chestTop, lean, 0f).GetRotationQuaternion();
        float sway = Mathf.Lerp(0.16f, 0.03f, Mathf.SmoothStep(3.8f, 5.2f, _speed)); // Hızlı adımın dönüşü büyüktür: uzun silahta sol el kabzaya yetişsin.
        chest = Pose.Blend(chest, own, sway * going * (1f - _slide) * (1f - _air));
        chest = extra.Chest * chest;
        Quaternion hips = _rig.Global(_pelvis).Basis.GetRotationQuaternion();
        Bend(_spine, 0.25f);
        Bend(_spine1, 0.62f);
        Bend(_spine2, 1f);
        // Omuzlar geride ve açık durur; kayıttaki öne kapanışın yalnız bir payı kalır.
        for (int i = 0; i < 2; i++)
        {
            int at = i == 0 ? LeftClavicle : RightClavicle;
            Quaternion open = _rig.Rest(_clavicle[i]).Basis.GetRotationQuaternion(), closed = Pose.Blend(stand.Turn[a][at], stand.Turn[b][at], mix);
            _rig.SetGlobal(_clavicle[i], _rig.Global(_spine2) * new Transform3D(new Basis(Pose.Blend(open, closed, i == 0 ? 0.60f : 0.30f)), _rig.Rest(_clavicle[i]).Origin));
            if (i == 1) _rig.Rotate(_clavicle[i], new Basis(Vector3.Back, -0.12f * _aim)); // Dipçiği karşılayan omuz bir parmak kalkar.
        }

        void Bend(int bone, float share) => _rig.SetGlobal(bone, new Transform3D(new Basis(Pose.Blend(hips, chest, share)), _rig.Global(bone).Origin));
    }

    private const int LeftClavicle = 6, RightClavicle = 10; // Moves.Bones içindeki sıraları

    /// <summary>Tüfeğin iskelet uzayındaki yeri: dipçik omuz çukurunda, namlu nişan yönünde.</summary>
    private Transform3D GunPose(in Nudge.Frame extra)
    {
        Vector3 pocket = _rig.Global(_clavicle[1]) * _pocket;
        float loose = 1f - _aim;
        var up = new Basis(Vector3.Right, -_soldier.Cmd.Pitch);
        var hold = new Basis(Vector3.Right, 0.14f * loose * _rest + 0.75f * _low);
        Basis basis = up * hold * Flip.Basis;
        basis *= new Basis(Vector3.Back, 0.12f * _aim); // Nişanda silahın üstü biraz yüze yatar, dipçik omuza açılır.
        Vector3 offset = new Vector3(0f, -0.035f, 0f) * loose;
        basis *= new Basis(Vector3.Right, 0.025f * _kick);
        offset += basis * new Vector3(0f, 0f, 0.018f * _kick);
        var gun = new Transform3D(basis, pocket + offset - basis * _model.Hold.Butt);
        // Ateş ve şarjör kaydında sağ elin göğse göre hareketi: silah sağ bilekle birlikte döner.
        Basis chest = _rig.Global(_spine2).Basis;
        Vector3 wrist = gun * _model.Hold.Right.Wrist;
        gun.Basis = chest * new Basis(extra.GunTurn) * chest.Transposed() * gun.Basis;
        gun.Origin = wrist + chest * extra.Gun - gun.Basis * _model.Hold.Right.Wrist;
        return gun;
    }

    /// <summary>Baş omuzların üstünde dik durur ve hedefe bakar. Nişanda baş silaha inmez, silah göze kalkar; boyun yalnız biraz dipçiğe yatar.</summary>
    private void AimHead(ref Transform3D gun, in Nudge.Frame extra)
    {
        float cheek = _aim * (1f - _reload), pitch = _soldier.Cmd.Pitch;
        var view = new Basis(Vector3.Right, 0.04f + 0.12f * cheek - pitch * 0.9f) * new Basis(Vector3.Back, 0.03f + 0.27f * cheek);
        view = new Basis(extra.Head) * view;
        Vector3 eye = view * _eye;

        // Boyun göğsün doğrultusundan ayrılmaz: bakarken payı küçüktür.
        Transform3D neck = _rig.Global(_neck);
        Vector3 spine = _rig.Global(_spine2).Basis * _chestTop, up = (spine.Lerp(Vector3.Up, 0.45f) + new Vector3(0f, 0f, 0.02f - 0.12f * pitch)).Normalized();
        Vector3 toGun = gun * _model.Hold.Eye - eye - neck.Origin, side = up.Cross(toGun);
        if (side.LengthSquared() > 1e-6f) up = new Basis(side.Normalized(), Mathf.Min(up.AngleTo(toGun), 0.125f) * cheek) * up;
        _rig.Rotate(_neck, Rig.Shortest((_rig.Global(_head).Origin - neck.Origin).Normalized(), up));
        Vector3 head = _rig.Global(_head).Origin;
        _rig.SetGlobal(_head, new Transform3D(view * _rig.GlobalRest(_head).Basis, head));
        // Silah nişangâhı gözün önüne getirecek kadar kalkar ve omuza çekilir.
        Vector3 rise = gun.Basis.Transposed() * (head + eye - gun * _model.Hold.Eye);
        gun.Origin += gun.Basis * (rise + new Vector3(0f, -0.007f, -0.25f * rise.Z)) * cheek;
    }

    /// <summary>Sol elin tüfek uzayındaki yeri. Şarjör değişirken eski şarjörü çeker, cepten yenisini alıp takar.</summary>
    private Transform3D Reload(Transform3D gun)
    {
        if (_soldier.Weapon.Spec.ShellTime > 0f) return LoadShells(gun);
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

    /// <summary>Ölüm kaydını oynatır: ilk anda son canlı duruştan kayda geçer, düşerken vurulma yönüne döner. Yere yatınca hesap durur.</summary>
    private void Fall(float dt)
    {
        const float join = 0.14f;
        bool settled = _deadFor > _fall.Length + join + 1f;
        _deadFor += dt;
        if (settled) return;
        _pose.Clear();
        _pose.Mix(_fall, _deadFor / _fall.Length, 1f);
        float into = Mathf.SmoothStep(0f, join, _deadFor);
        var turn = new Quaternion(Vector3.Up, _fallYaw * Mathf.SmoothStep(0f, 0.35f, _deadFor));
        for (int i = 0; i < _recorded.Length; i++)
        {
            int bone = _recorded[i];
            Quaternion now = bone == _pelvis ? turn * _pose.Turn[i] : _pose.Turn[i];
            Vector3 place = bone == _pelvis ? _last.Root.Lerp(turn * _pose.Root, into) : _rig.Rest(bone).Origin;
            _rig.Local[bone] = new Transform3D(new Basis(Pose.Blend(_last.Turn[i], now, into)), place);
        }
        foreach (int bone in _arms) // Burulma kemikleri kayıtta yoktur: silahı bırakan kol gevşer.
            if (Array.IndexOf(_recorded, bone) < 0) _rig.Local[bone] = new Transform3D(new Basis(Pose.Blend(_rig.Local[bone].Basis.GetRotationQuaternion(), Quaternion.Identity, 1f - Mathf.Exp(-9f * dt))), _rig.Rest(bone).Origin);
        _rig.Apply(_driven);
        if (!_gun.Visible) return;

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
