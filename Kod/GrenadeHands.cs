using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Askerin bombayı ele alması, atması ve önceki yuvaya dönmesi.</summary>
public partial class Soldier
{
    private bool _fresh, _quick; // Ateş tuşu, bomba ele alındıktan sonra bir kez bırakıldı; bomba G ile alındı.

    public GrenadeBelt Belt { get; } = new();

    /// <summary>Bombadan sonra silahın ateşe hazır olması için kalan süre; elde hafif silah varsa onun çekilişi kadardır.</summary>
    public float BackTime => Mathf.Min(GrenadeBelt.Lock - GrenadeBelt.SwingTime, Weapon.Spec.DrawTime);

    /// <summary>İstenen yuvayı ele alır. Bomba eldeyse komutu bombaya çevirir ve true döner; o karede silah kullanılamaz.</summary>
    private bool HoldBomb(float dt)
    {
        if (Blade.Kind == WeaponKind.Cutter) KeepCutter();
        if (Held != HeldSlot.Bomb)
        {
            if (!_match.Frozen && Belt.Any && (Cmd.Throw || Cmd.Slot == HeldSlot.Bomb)) TakeBomb(quick: Cmd.Throw);
            else if (Cmd.Slot != HeldSlot.Bomb) Hold(Cmd.Slot);
        }
        else if (_match.Frozen) DropBomb(Previous);
        else if (Cmd.NextBomb) Belt.Next();
        else if (Cmd.Slot != HeldSlot.Bomb && !_quick && Belt.Now != GrenadeBelt.Step.Swing) DropBomb(Cmd.Slot);
        if (Held != HeldSlot.Bomb)
        {
            Belt.Tick(dt, false); // Savrulan kol yerine döner.
            return false;
        }

        _fresh |= !Cmd.Fire;
        bool trigger = Cmd.Throw || (Cmd.Fire && _fresh && !_quick) || _match.Grenades.Full; // G ile alınan, G bırakılınca gider.
        if (Skills.On && !Skill.MayThrow) trigger = Belt.Now == GrenadeBelt.Step.Ready; // Kilitliyken pim çekilmez; çekilmişse bomba elde bekler, tuş bırakıldı sanılıp atılmaz.
        if (Belt.Tick(dt, trigger)) _match.Grenades.Throw(this);
        if (Belt.Now == GrenadeBelt.Step.None) DropBomb(Previous);
        Cmd.Aim = Cmd.Fire = Cmd.Reload = false;
        return true;
    }

    private void TakeBomb(bool quick)
    {
        (_fresh, _quick) = (!Cmd.Fire, quick);
        Switch(HeldSlot.Bomb);
        Belt.Take(quick);
    }

    private void DropBomb(HeldSlot slot)
    {
        Switch(slot);
        Weapon.Draw(BackTime);
    }
}

/// <summary>Birinci şahısta bombayı tutan kollar. Silahın kolları kullanılır; sağ el bombayı, sol el pimi tutar.</summary>
public partial class GrenadeHand : Node3D
{
    /// <summary>Elin görünmediği yer; kalkışın başı ve savruluşun sonu.</summary>
    private static readonly Vector3 Low = new(0.04f, -0.30f, 0.12f);
    /// <summary>Sol elin parmaklarının baktığı yön: kol sol alttan gelir, nişangâhın altında kalır.</summary>
    private static readonly Vector3 Fingers = new Vector3(0.55f, 0.58f, -0.60f).Normalized(), Level = (Vector3.Up - Fingers * Fingers.Y).Normalized();
    /// <summary>Sol elin halkaya göre yolu (göz uzayı): ekranın dışı, halkaya varmadan geçtiği yer, tuttuğu yer, pimi çekişi; sonunda çıktığı yer ve elin duruşu.</summary>
    private static readonly Vector3 Entry = new(-0.20f, -0.25f, 0.10f), Above = new(-0.06f, -0.03f, 0.03f), Edge = new(-0.018f, 0.007f, -0.007f), Draw = new(-0.10f, -0.06f, 0.03f), Exit = new(-0.30f, -0.50f, 0.10f);
    private static readonly Basis Reaching = new Basis(Fingers, Mathf.DegToRad(-75f)) * new Basis(Fingers, Level, Fingers.Cross(Level));

    private readonly Soldier _soldier;
    private readonly MeshInstance3D[] _bombs = new MeshInstance3D[GrenadeRules.Kinds], _pins = new MeshInstance3D[GrenadeRules.Kinds];
    private readonly Vector3[] _rings = new Vector3[GrenadeRules.Kinds]; // Halkanın ekranda en soldaki noktası; sol el oradan tutar.
    private static readonly GrenadeGrip?[] _grips = new GrenadeGrip?[GrenadeRules.Kinds]; // Bir kez hesaplanır, her maçta aynıdır.
    private readonly Transform3D[] _homes = new Transform3D[GrenadeRules.Kinds];
    private readonly List<MeshInstance3D> _arms = [];
    private GunRig _rig = null!;
    private Skeleton3D _skeleton = null!;
    private PinHand _pull = null!;
    private Vector3 _place, _start; // Elin duruştan ayrılığı ve adımın başındaki hâli.
    private GrenadeBelt.Step _step;
    private float _pinned = -1f; // Pimin çekilmeye başladığı an
    private bool _held;

    public GrenadeHand() : this(null!) { }

    public GrenadeHand(Soldier soldier) => _soldier = soldier;

    /// <summary>Tutuşları oyun yüklenirken hesaplar; ilk maçın açılışı uzamasın.</summary>
    public static void Load()
    {
        var hand = new GrenadeHand();
        hand._Ready();
        hand.Free();
    }

    public override void _Ready()
    {
        Node3D scene = GunModel.Of(WeaponKind.Smg).Create(_soldier is null ? Team.Blue : _soldier.Team);
        scene.Name = "Eller";
        AddChild(scene);
        _rig = new GunRig(scene);
        _skeleton = scene.FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>().First();
        // Silahın kendisi değil, yalnız kollar görünür.
        foreach (MeshInstance3D part in scene.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>())
            if (part.Skin is null) part.Mesh = null;
            else _arms.Add(part);
        _rig.Mix("Idle", 0f);
        _rig.Apply();
        Vector3 Middle(params string[] bones) => bones.Aggregate(Vector3.Zero, (sum, bone) => sum + _skeleton.GetBonePosePosition(_skeleton.FindBone(bone))) / bones.Length;
        Vector3 palm = Middle("DEF-f_middle_02_R", "DEF-f_ring_02_R", "DEF-palm_02_R", "DEF-thumb_02_R");
        _pull = new PinHand(_skeleton, GunRig.Side(_skeleton, "L"));
        var fingers = new Dictionary<int, Transform3D>(); // Tetik parmağı da bombayı sarsın: orta parmak gibi kapanır.
        Transform3D PoseOf(int bone) => fingers.TryGetValue(bone, out Transform3D pose) ? pose : new Transform3D(new Basis(_skeleton.GetBonePoseRotation(bone)), _skeleton.GetBonePosePosition(bone));
        Basis Bind(int bone) => _arms[0].Skin.GetBindPose(Enumerable.Range(0, _arms[0].Skin.GetBindCount()).First(b => _arms[0].Skin.GetBindName(b) == _skeleton.GetBoneName(bone))).Basis;
        Vector3 beside = PoseOf(_skeleton.FindBone("DEF-f_index_01_R")).Origin - PoseOf(_skeleton.FindBone("DEF-f_middle_01_R")).Origin;
        for (int i = 1; i <= 3; i++)
        {
            (int middle, int index) = (_skeleton.FindBone($"DEF-f_middle_0{i}_R"), _skeleton.FindBone($"DEF-f_index_0{i}_R"));
            fingers[index] = new Transform3D(PoseOf(middle).Basis * (Bind(middle) * Bind(index).Inverse()).Orthonormalized(), PoseOf(middle).Origin + beside);
        }
        GrenadeGrip.Glove? glove = null;
        for (int i = 0; i < _bombs.Length; i++)
        {
            ArrayMesh bomb = GrenadeModels.InHand((GrenadeKind)i);
            GrenadeGrip grip = _grips[i] ??= new GrenadeGrip(_skeleton, glove ??= new GrenadeGrip.Glove(_skeleton, _arms), PoseOf, bomb, palm);
            _homes[i] = HipPose.OfBomb(grip.Place.Origin, GunModel.Of(WeaponKind.Smg).HipFov, _rig.Body.Transform);
            _rig.Body.AddChild(_bombs[i] = new MeshInstance3D { Mesh = bomb, Transform = grip.Place, Visible = false, ExtraCullMargin = 4f });
        }
        for (int i = 0; i < _pins.Length; i++)
        {
            _pins[i] = new MeshInstance3D { Mesh = GrenadeModels.PinOf((GrenadeKind)i), Visible = false, ExtraCullMargin = 4f };
            _rig.Body.AddChild(_pins[i]);
            Transform3D seen = _homes[i] * _rig.Body.Transform * _bombs[i].Transform;
            _rings[i] = _pins[i].Mesh.GetFaces().MinBy(p => (seen * p).X);
        }
        Visible = false;
    }

    /// <summary>Takım değişince kolların kumaşı ve eldiveni.</summary>
    public void Wear(Team team)
    {
        foreach (MeshInstance3D arm in _arms) GunModel.Dress(arm, team);
    }

    /// <summary>Ellerin duruşunu kurar. Bomba eldeyken true döner; done: bomba bu karede elden çıktı.</summary>
    public bool Pose(float time, out bool done)
    {
        GrenadeBelt belt = _soldier.Belt;
        bool held = _soldier.Held == HeldSlot.Bomb;
        done = _held && !held;
        _held = Visible = held;
        if (!held)
        {
            _place = Low;
            return false;
        }

        _rig.Mix("Idle", time % _rig.Length("Idle"));
        _rig.Apply();
        int kind = (int)belt.Selected;
        Transform3D grip = _grips[kind]!.Place, home = _homes[kind];
        _grips[kind]!.Apply(_skeleton);
        float Part(float length) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp(belt.Time / length, 0f, 1f));
        // Duruşun üstüne eklenen hareket (göz uzayı): bomba aşağıdan kalkar, pim çekilirken biraz iner, geride bekler, atarken öne savrulur.
        Vector3 pin = new(-0.01f, -0.035f, 0f), back = new(0.05f, 0.05f, 0.12f), front = new(-0.08f, 0.04f, -0.14f);
        if (_step != belt.Now)
        {
            (_step, _start) = (belt.Now, _place);
            if (_step != GrenadeBelt.Step.Ready && _step != GrenadeBelt.Step.Swing) _pinned = _step == GrenadeBelt.Step.Pin ? time - belt.Time : -1f;
        }
        float since = _pinned < 0f ? 9f : time - _pinned, pull = since < GrenadeBelt.PinTime ? since / GrenadeBelt.PinTime : Mathf.Min(2f, 1f + (since - GrenadeBelt.PinTime) / 0.2f); // 1: pim çıktı, 2: sol el gitti
        (_place, float tilt) = belt.Now switch
        {
            GrenadeBelt.Step.Raise => (Low.Lerp(Vector3.Zero, Part(GrenadeBelt.RaiseTime)), 0.5f * (1f - Part(GrenadeBelt.RaiseTime))),
            GrenadeBelt.Step.Pin => (_start.Lerp(pin, Part(GrenadeBelt.PinTime * 0.6f)), 0.1f),
            GrenadeBelt.Step.Ready => (pin.Lerp(back, Part(0.18f)), 0.1f + 0.5f * Part(0.18f)),
            GrenadeBelt.Step.Swing => belt.Time < 0.09f ? (back.Lerp(front, belt.Time / 0.09f), 0.6f - 0.9f * belt.Time / 0.09f) : (front.Lerp(Low, Mathf.SmoothStep(0.09f, GrenadeBelt.SwingTime, belt.Time)), -0.3f),
            _ => (Vector3.Zero, 0f),
        };
        Transform3D body = _rig.Body.Transform;
        Vector3 palm = home * body * grip.Origin;
        Transform = new Transform3D(new Basis(Vector3.Right, tilt), palm + _place) * new Transform3D(Basis.Identity, -palm) * home;

        for (int i = 0; i < _bombs.Length; i++)
        {
            _bombs[i].Visible = i == kind && belt.Now != GrenadeBelt.Step.Swing;
            _pins[i].Visible = i == kind && (_pinned < 0f || pull < 2f);
        }
        _pins[kind].Transform = grip;

        // Sol el yalnız pimi çekerken görünür: soldan açık gelir, halkayı iki parmağıyla tutar, pimle birlikte sola aşağı çekilip çıkar.
        Vector3 rest = Transform * body * grip * _rings[kind], ring = rest + Entry;
        if (pull < 2f)
        {
            float near = Mathf.SmoothStep(0f, 0.5f, pull);
            ring = (rest + Entry).Lerp(rest + Above, near).Lerp((rest + Above).Lerp(rest + Edge, near), near) + Draw * Mathf.SmoothStep(0.55f, 1f, pull);
            if (pull > 1f) ring = ring.Lerp(Exit, pull - 1f);
        }
        _pull.Apply((Transform * body).AffineInverse() * new Transform3D(Reaching, ring), 1f - Mathf.SmoothStep(0.25f, 0.5f, pull));
        _rig.Reach(GetParent<Node3D>());
        // Çekiş başlarken halka parmakların arasına gelir, sonra elle gider.
        if (pull is > 0.5f and < 2f) _pins[kind].Position += (Transform * body).Basis.Inverse() * (ring - rest - Edge * (1f - Mathf.SmoothStep(0.5f, 0.65f, pull)));
        return true;
    }
}

/// <summary>Başkalarının gördüğü asker: sağ kolun pimi çekip bombayı savuruşu.</summary>
public partial class SoldierModel
{
    private MeshInstance3D? _bomb;
    private GrenadeKind _bombKind;

    /// <summary>Sağ elin yeri: bomba yoksa silahın kabzası, varsa atma hareketi.</summary>
    private Transform3D Toss(Transform3D grip)
    {
        GrenadeBelt belt = _soldier.Belt;
        bool shown = belt.Now is not (GrenadeBelt.Step.None or GrenadeBelt.Step.Swing);
        if (_bomb is not null) _bomb.Visible = shown;
        if (belt.Now == GrenadeBelt.Step.None) return grip;

        // Omuza göre: göğüs önü, omuz arkası, savruluşun sonu (iskelet uzayı, sağ -X, ileri +Z).
        Vector3 shoulder = _rig.Global(_clavicle[1]).Origin, chest = shoulder + new Vector3(0.02f, -0.16f, 0.27f), back = shoulder + new Vector3(-0.30f, 0.14f, -0.16f), front = shoulder + new Vector3(-0.10f, 0.05f, 0.46f);
        Vector3 at = belt.Now switch
        {
            GrenadeBelt.Step.Raise => grip.Origin.Lerp(chest, Mathf.SmoothStep(0f, GrenadeBelt.RaiseTime, belt.Time)),
            GrenadeBelt.Step.Pin => grip.Origin.Lerp(chest, Mathf.SmoothStep(0f, GrenadeBelt.PinTime, belt.Time)),
            GrenadeBelt.Step.Ready => chest.Lerp(back, Mathf.SmoothStep(0f, 0.18f, belt.Time)),
            GrenadeBelt.Step.Swing when belt.Time < 0.1f => back.Lerp(front, belt.Time / 0.1f),
            GrenadeBelt.Step.Swing => front.Lerp(grip.Origin, Mathf.SmoothStep(0.1f, GrenadeBelt.SwingTime, belt.Time)),
            _ => chest,
        };
        if (!shown) return new Transform3D(grip.Basis, at);
        if (_bomb is null || _bombKind != belt.Selected)
        {
            if (_bomb is null)
            {
                AddChild(_bomb = new MeshInstance3D { PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off });
                if (_soldier.IsLocal) _bomb.CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly;
            }
            (_bombKind, _bomb.Mesh) = (belt.Selected, GrenadeModels.Of(belt.Selected));
        }
        _bomb.Transform = Flip * new Transform3D(Basis.Identity, at + new Vector3(0.02f, 0.03f, 0.08f));
        return new Transform3D(grip.Basis, at);
    }
}
