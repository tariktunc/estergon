using System;
using System.Collections.Generic;
using Godot;

namespace Estergon;

/// <summary>BARLAS'ın görüntüsü: kolundaki kehribar bilezik, keskinin döktüğü kıvılcımlar ve SAVURMA'nın perdesi. Işık kaynağı yoktur.</summary>
public partial class SkillEffects
{
    private const int DripCount = 8, CurtainCount = 4;

    private readonly Dictionary<Soldier, MeshInstance3D> _cuffs = [];
    private readonly (CpuParticles3D Node, Soldier? On)[] _drips = new (CpuParticles3D, Soldier?)[DripCount], _curtains = new (CpuParticles3D, Soldier?)[CurtainCount];
    private CylinderMesh _cuffMesh = null!;
    private StandardMaterial3D _cuffCalm = null!, _cuffHot = null!;

    /// <summary>Test ölçümü: açık perde sayısı.</summary>
    public int Curtains
    {
        get
        {
            int count = 0;
            foreach (var curtain in _curtains) if (curtain.On is not null) count++;
            return count;
        }
    }

    private void BuildCutter()
    {
        static StandardMaterial3D Glow(Color color, float energy) => new() { AlbedoColor = color, EmissionEnabled = true, Emission = color, EmissionEnergyMultiplier = energy, Roughness = 0.5f };
        _cuffCalm = Glow(new Color("c0661a"), 0.7f);
        _cuffHot = Glow(new Color("ffc060"), 3.2f);
        foreach (GunModel model in Cutter.Models) _ = model.Body; // Maçın ortasında kurulmasın.

        var spark = new QuadMesh { Size = new Vector2(0.006f, 0.04f), Material = SparkMaterial() };
        var streak = new QuadMesh { Size = new Vector2(0.008f, 0.17f), Material = SparkMaterial() };
        var fade = new Gradient();
        fade.SetColor(0, new Color(1f, 0.85f, 0.5f));
        fade.SetColor(1, new Color(0.95f, 0.28f, 0.04f, 0f));
        for (int i = 0; i < DripCount; i++)
            AddChild(_drips[i].Node = new CpuParticles3D
            {
                Amount = 10, Lifetime = 0.5f, Emitting = false, LocalCoords = false, Mesh = spark, ColorRamp = fade, EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = 0.06f,
                Direction = Vector3.Down, Spread = 70f, InitialVelocityMin = 0.3f, InitialVelocityMax = 1.1f, Gravity = new Vector3(0f, -7f, 0f), ScaleAmountMin = 0.6f, ScaleAmountMax = 1.2f,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        for (int i = 0; i < CurtainCount; i++)
            AddChild(_curtains[i].Node = new CpuParticles3D
            {
                Amount = 18, Lifetime = 0.42f, Emitting = false, LocalCoords = false, Mesh = streak, ColorRamp = fade, EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(0.75f, 0.22f, 0.08f),
                Direction = Vector3.Down, Spread = 12f, InitialVelocityMin = 1.2f, InitialVelocityMax = 2.6f, Gravity = new Vector3(0f, -6f, 0f), ScaleAmountMin = 0.7f, ScaleAmountMax = 1.3f,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });

        _cuffMesh = new CylinderMesh { TopRadius = 0.052f * Soldier.Scale, BottomRadius = 0.056f * Soldier.Scale, Height = 0.016f * Soldier.Scale, RadialSegments = 14, Rings = 1, CapTop = false, CapBottom = false };
    }

    private static StandardMaterial3D SparkMaterial() => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add,
        AlbedoColor = new Color(1.6f, 1.2f, 0.8f), BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, VertexColorUseAsAlbedo = true,
    };

    private void StepCutter(Soldier soldier)
    {
        SkillState skill = soldier.Skill;
        bool on = soldier.Alive && soldier.Active && skill.Usable && skill.Kit.Who == CharacterKind.Barlas;
        if (!soldier.IsLocal) // Kendi kolunda keskinin kendisi yanar.
        {
            // Model karakter değişince yeniden kurulur, bilezik de onunla gider. Modele bağlıdır: koşarken kolundan geride kalmaz.
            bool have = _cuffs.TryGetValue(soldier, out MeshInstance3D? cuff) && IsInstanceValid(cuff);
            if (on && !have)
            {
                _cuffs[soldier] = cuff = new MeshInstance3D { Mesh = _cuffMesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
                soldier.Model.AddChild(cuff);
                have = true;
            }
            if (have && cuff!.Visible != on) cuff.Visible = on;
            if (on)
            {
                cuff!.Transform = soldier.Model.ForearmBand;
                Material wear = soldier.Cutting || skill.Active(SkillSlot.Two) || _warming.ContainsKey(soldier) ? _cuffHot : _cuffCalm;
                if (cuff.MaterialOverride != wear) cuff.MaterialOverride = wear;
            }
        }
        if (Claim(_drips, soldier, on && soldier.Cutting) is { } drip) drip.GlobalPosition = soldier.IsLocal ? _match.Player!.View.MuzzlePosition : soldier.Model.Muzzle.GlobalPosition;
        if (Claim(_curtains, soldier, on && skill.Active(SkillSlot.Two)) is { } curtain)
        {
            // Oyuncunun kendi perdesi biraz ileride durur: gözünün önünü kapatmasın.
            var facing = new Basis(Vector3.Up, soldier.Cmd.Yaw);
            curtain.GlobalTransform = new Transform3D(facing, soldier.ChestPosition + Vector3.Up * 0.25f - facing.Z * (soldier.IsLocal ? 1.3f : 0.85f));
        }
    }

    /// <summary>Etki sürerken havuzdan askere ayrılan kaynak; hepsi doluysa ya da etki yoksa boştur.</summary>
    private static CpuParticles3D? Claim((CpuParticles3D Node, Soldier? On)[] pool, Soldier soldier, bool on)
    {
        int mine = Array.FindIndex(pool, p => p.On == soldier);
        if (!on)
        {
            if (mine >= 0) (pool[mine].Node.Emitting, pool[mine].On) = (false, null);
            return null;
        }
        if (mine < 0 && (mine = Array.FindIndex(pool, p => p.On is null)) < 0) return null;
        (pool[mine].On, pool[mine].Node.Emitting) = (soldier, true);
        return pool[mine].Node;
    }
}

public partial class SoldierModel
{
    /// <summary>Sağ ön kolun ortası (modelin uzayında); dikey ekseni kol boyuncadır.</summary>
    public Transform3D ForearmBand
    {
        get
        {
            Vector3 elbow = Flip * _rig.Global(_rig.Bone("R Forearm")).Origin, wrist = Flip * _rig.Global(_hand).Origin, along = (wrist - elbow).Normalized();
            return new Transform3D(Rig.Frame(along, Vector3.Up) * new Basis(Vector3.Back, -Mathf.Pi / 2f), elbow.Lerp(wrist, 0.62f));
        }
    }
}

/// <summary>Keskinin sesleri: kesme hamlacının patlayarak yanışı, tıslaması ve çıtırtısı. Uğultusu yoktur.</summary>
public static class CutterAudio
{
    /// <summary>E sürerken, perdede ve T sürerken duyulan; savuruş, bedene ve duvara değiş.</summary>
    public static AudioStreamWav Burn { get; private set; } = null!;
    public static AudioStreamWav Curtain { get; private set; } = null!;
    public static AudioStreamWav Surge { get; private set; } = null!;
    public static AudioStreamWav Swing { get; private set; } = null!;
    public static AudioStreamWav Hit { get; private set; } = null!;
    public static AudioStreamWav Wall { get; private set; } = null!;

    public static void Build()
    {
        if (Burn is not null) return;
        var random = new Random(23);
        float Noise() => (float)(random.NextDouble() * 2.0 - 1.0);

        // Çıtırtı: seyrek, sert ve düzensiz patlamalar. Tıslama: yalnız tizleri kalan gürültü.
        Func<float, float> Torch(float rate)
        {
            float soft = 0f, pop = 0f, last = 0f;
            return hiss =>
            {
                float n = Noise();
                soft += (n - soft) * 0.55f;
                if (random.NextDouble() < rate) pop = 0.5f + 0.5f * (float)random.NextDouble();
                pop *= 0.975f;
                float crack = pop * n;
                last += (crack - last) * 0.6f;
                return (n - soft) * hiss + last * 0.9f;
            };
        }

        Func<float, float> e = Torch(0.0016f);
        Burn = Looped(Sounds.Make(4.2f, t =>
        {
            float light = t < 0.05f ? Noise() * (1f - t * 14f) : 0f; // Tutuşma
            return light * 0.8f + e(0.16f + 0.55f * MathF.Exp(-t * 3.5f)) * Math.Min(1f, 0.3f + t * 8f);
        }), 1.2f);

        Func<float, float> r = Torch(0.012f);
        Curtain = Sounds.Make(1.25f, t => r(0.30f) * Math.Min(1f, t * 22f) * Math.Min(1f, (1.25f - t) * 3.2f));

        Func<float, float> p = Torch(0.0030f);
        float low = 0f;
        Surge = Looped(Sounds.Make(5.4f, t =>
        {
            float rise = Math.Clamp(t / SkillTable.Windup, 0f, 1f), after = Math.Max(0f, t - SkillTable.Windup);
            low += (Noise() - low) * 0.05f;
            float burst = t > SkillTable.Windup ? MathF.Exp(-after * 7f) : 0f;
            return p(0.08f + 0.40f * rise * rise + 0.3f * burst - (after > 0f ? 0.20f * Math.Min(1f, after * 2f) : 0f)) * (0.35f + 0.65f * rise) + low * burst * 2.4f;
        }), 2.2f);

        Func<float, float> s = Torch(0.006f);
        Swing = Sounds.Make(0.34f, t => s(0.75f) * MathF.Sin(MathF.PI * Math.Min(1f, t / 0.30f)) * 0.8f);

        Func<float, float> h = Torch(0.02f);
        float thud = 0f;
        Hit = Sounds.Make(0.42f, t =>
        {
            thud += (Noise() - thud) * 0.12f;
            return thud * 2.2f * MathF.Exp(-t * 30f) + h(0.45f) * MathF.Exp(-t * 9f);
        });

        Func<float, float> w = Torch(0.03f);
        Wall = Sounds.Make(0.36f, t => w(0.55f) * MathF.Exp(-t * 8f) + (MathF.Sin(MathF.Tau * 2130f * t) + 0.6f * MathF.Sin(MathF.Tau * 3370f * t)) * MathF.Exp(-t * 45f) * 0.25f);
    }

    /// <summary>Tutuşması bir kez, gerisi etki bitene kadar döner. Make'in sondaki kısılması dışarıda kalır.</summary>
    private static AudioStreamWav Looped(AudioStreamWav wave, float from)
    {
        (wave.LoopMode, wave.LoopBegin, wave.LoopEnd) = (AudioStreamWav.LoopModeEnum.Forward, (int)(from * wave.MixRate), wave.Data.Length / 2 - 220);
        return wave;
    }
}

public partial class Effects
{
    /// <summary>Keski savruldu: hışırtı; duvara değerse kıvılcım ve kısa bir tıngırtı.</summary>
    private void Sear(ShotInfo shot)
    {
        shot.Shooter.Model.Fire();
        Sounded?.Invoke(shot.Shooter, CutterAudio.Swing);
        if (shot.Shooter.IsLocal) Flat(CutterAudio.Swing, -9f, (float)GD.RandRange(0.94, 1.06));
        else Voice(CutterAudio.Swing, shot.From, -3f, 4f, top: -3f);
        if (!shot.HitWorld) return;
        Voice(CutterAudio.Wall, shot.To, -6f, 4f, top: -4f);
        Dust(shot);
    }

    /// <summary>Keskinin değdiği yerden gelen cızırtı.</summary>
    private void Scorch(DamageInfo info)
    {
        if (info.Kind != WeaponKind.Cutter || info.Cause != DamageCause.Weapon || info.Attacker.IsLocal && info.Echo) return;
        Voice(CutterAudio.Hit, info.Victim.ChestPosition, -1f, 5f, top: -2f);
    }
}
