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
    private static readonly string[] Pulling = ["DEF-upper_arm", "DEF-forearm", "DEF-hand", "DEF-palm", "DEF-thumb", "DEF-f_"];

    private readonly Soldier _soldier;
    private readonly MeshInstance3D[] _bombs = new MeshInstance3D[GrenadeRules.Kinds];
    private readonly List<MeshInstance3D> _arms = [];
    private GunRig _rig = null!;
    private Skeleton3D _skeleton = null!;
    private int[] _left = [], _right = [];
    private Vector3 _palm, _pull;
    private bool _held;

    public GrenadeHand() : this(null!) { }

    public GrenadeHand(Soldier soldier) => _soldier = soldier;

    public override void _Ready()
    {
        Node3D scene = GunModel.Of(WeaponKind.Smg).Create(_soldier.Team);
        AddChild(scene);
        _rig = new GunRig(scene);
        _skeleton = scene.FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>().First();
        // Silahın kendisi değil, yalnız kollar görünür.
        foreach (MeshInstance3D part in scene.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>())
            if (part.Skin is null) part.Mesh = null;
            else _arms.Add(part);
        int[] Side(string end) => [.. Enumerable.Range(0, _skeleton.GetBoneCount()).Where(i => _skeleton.GetBoneName(i) is var name && Pulling.Any(name.StartsWith) && (name.EndsWith(end) || name.Contains(end + "_") || name.Contains(end + ".")))];
        (_left, _right) = (Side("_L"), Side("_R"));
        _rig.Mix("Idle", 0f);
        _rig.Apply();
        // Bomba, kabzayı saran parmakların ortasında durur.
        Vector3 Middle(params string[] bones) => bones.Aggregate(Vector3.Zero, (sum, bone) => sum + _skeleton.GetBonePosePosition(_skeleton.FindBone(bone))) / bones.Length;
        _palm = Middle("DEF-f_middle_02_R", "DEF-f_ring_02_R", "DEF-palm_02_R", "DEF-thumb_02_R");
        _pull = Middle("DEF-f_index_03_L", "DEF-thumb_03_L");
        for (int i = 0; i < _bombs.Length; i++)
        {
            _bombs[i] = new MeshInstance3D { Mesh = GrenadeModels.InHand((GrenadeKind)i), Visible = false, ExtraCullMargin = 4f };
            _rig.Body.AddChild(_bombs[i]);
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
        if (!held) return false;

        _rig.Mix("Idle", time % _rig.Length("Idle"));
        _rig.Apply();
        float Part(float length) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp(belt.Time / length, 0f, 1f));
        // Sağ el: aşağıdan kalkar, pim çekilirken göğüs önünde, sonra geride bekler, atarken öne savrulur.
        Vector3 low = new(0.04f, -0.26f, 0.10f), hold = new(0.02f, 0.045f, -0.05f), back = new(0.09f, 0.12f, 0.10f), front = new(-0.06f, 0.16f, -0.34f);
        (Vector3 place, float tilt) = belt.Now switch
        {
            GrenadeBelt.Step.Raise => (low.Lerp(hold, Part(GrenadeBelt.RaiseTime)), 0.5f * (1f - Part(GrenadeBelt.RaiseTime))),
            GrenadeBelt.Step.Pin => (low.Lerp(hold, Part(GrenadeBelt.PinTime * 0.6f)), 0.15f),
            GrenadeBelt.Step.Ready => (hold.Lerp(back, Part(0.18f)), 0.15f + 0.55f * Part(0.18f)),
            GrenadeBelt.Step.Swing => belt.Time < 0.09f ? (back.Lerp(front, belt.Time / 0.09f), 0.7f - 1.7f * belt.Time / 0.09f) : (front.Lerp(low, Mathf.SmoothStep(0.09f, GrenadeBelt.SwingTime, belt.Time)), -1f),
            _ => (hold, 0.1f),
        };
        // Sol el yalnız pimi çekerken görünür.
        float pull = belt.Now == GrenadeBelt.Step.Pin ? Mathf.Clamp(belt.Time / GrenadeBelt.PinTime, 0f, 1f) : belt.Now == GrenadeBelt.Step.Ready ? 1f + Mathf.Min(belt.Time / 0.2f, 1f) : 2f;
        var hand = new Transform3D(new Basis(Vector3.Right, tilt), place);
        Transform3D right = Around(_palm, hand);
        Vector3 pin = right * _palm + new Vector3(-0.015f, 0.05f, 0f), away = pull < 1f ? pin.Lerp(pin + new Vector3(-0.05f, 0.02f, 0.02f), Mathf.SmoothStep(0.55f, 1f, pull)) : pin.Lerp(new Vector3(-0.30f, -0.40f, 0.10f), Mathf.Min(1f, pull - 1f));
        Move(_right, right);
        Move(_left, new Transform3D(Basis.Identity, away - _pull));

        for (int i = 0; i < _bombs.Length; i++) _bombs[i].Visible = i == (int)belt.Selected && belt.Now != GrenadeBelt.Step.Swing;
        _bombs[(int)belt.Selected].Transform = right * new Transform3D(new Basis(Vector3.Right, -0.25f), _palm);
        return true;
    }

    /// <summary>Verilen noktanın çevresinde dönen ve kayan hareket.</summary>
    private static Transform3D Around(Vector3 center, Transform3D move) => new(move.Basis, center + move.Origin - move.Basis * center);

    /// <summary>Kemikler iskelete tek tek bağlıdır; bir kolun tamamı aynı hareketle taşınır.</summary>
    private void Move(int[] bones, Transform3D move)
    {
        foreach (int bone in bones)
        {
            _skeleton.SetBonePosePosition(bone, move * _skeleton.GetBonePosePosition(bone));
            _skeleton.SetBonePoseRotation(bone, (move.Basis.GetRotationQuaternion() * _skeleton.GetBonePoseRotation(bone)).Normalized());
        }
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
