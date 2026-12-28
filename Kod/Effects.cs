using System.Collections.Generic;
using Godot;

namespace Estergon;

/// <summary>Mermi izi, toz, mermi deliği ve sesler. Hepsi önceden ayrılmış havuzlardan gelir.</summary>
public partial class Effects : Node3D
{
    private const int TracerCount = 48, HoleCount = 96, DustCount = 20, VoiceCount = 40;
    private const float TracerLife = 0.07f;
    private const int ShellCount = 24;

    private readonly MeshInstance3D[] _tracers = new MeshInstance3D[TracerCount];
    private readonly float[] _tracerLeft = new float[TracerCount];
    private readonly MeshInstance3D[] _holes = new MeshInstance3D[HoleCount];
    private readonly CpuParticles3D[] _dust = new CpuParticles3D[DustCount];
    private readonly CpuParticles3D[] _puffs = new CpuParticles3D[DustCount];
    private readonly (MeshInstance3D Mesh, Vector3 Speed, Vector3 Spin, float Left)[] _shells = new (MeshInstance3D, Vector3, Vector3, float)[ShellCount];
    private readonly List<(Soldier Shooter, WeaponKind Kind, float Wait)> _ejecting = []; // Kol çekilince çıkacak kovanlar
    private int _shell;
    private readonly AudioStreamPlayer3D[] _voices = new AudioStreamPlayer3D[VoiceCount];
    private readonly AudioStreamPlayer[] _flat = new AudioStreamPlayer[14];
    private int _tracer, _hole, _dustIndex, _voice, _flatIndex;
    private Match _match = null!;

    public void Setup(Match match) => _match = match;

    public override void _Ready()
    {
        Hearing.Build();
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;

        var tracerMaterial = new StandardMaterial3D
        {
            AlbedoColor = new Color(1f, 0.83f, 0.5f, 0.75f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add,
        };
        var tracerMesh = new BoxMesh { Size = Vector3.One, Material = tracerMaterial };
        for (int i = 0; i < TracerCount; i++) AddChild(_tracers[i] = Hidden(tracerMesh));

        var holeMesh = new BoxMesh { Size = new Vector3(0.06f, 0.06f, 0.006f), Material = new StandardMaterial3D { AlbedoColor = new Color("191613"), Roughness = 1f } };
        for (int i = 0; i < HoleCount; i++) AddChild(_holes[i] = Hidden(holeMesh));

        var shrink = new Curve();
        shrink.AddPoint(new Vector2(0f, 1f));
        shrink.AddPoint(new Vector2(1f, 0f));
        var chip = new BoxMesh { Size = Vector3.One * 0.045f, Material = new StandardMaterial3D { AlbedoColor = new Color("a39273"), Roughness = 1f } };
        for (int i = 0; i < DustCount; i++)
        {
            _dust[i] = new CpuParticles3D
            {
                Amount = 6, Lifetime = 0.35f, OneShot = true, Explosiveness = 1f, Emitting = false, Mesh = chip, LocalCoords = false,
                Spread = 42f, InitialVelocityMin = 1.4f, InitialVelocityMax = 4f, Gravity = new Vector3(0f, -9f, 0f),
                ScaleAmountMin = 0.4f, ScaleAmountMax = 1.2f, ScaleAmountCurve = shrink,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(_dust[i]);
            AddChild(_puffs[i] = Puff());
        }

        var brass = new CylinderMesh
        {
            TopRadius = 0.0021f, BottomRadius = 0.0029f, Height = 0.019f, RadialSegments = 8, Rings = 1,
            Material = new StandardMaterial3D { AlbedoColor = new Color("c79a45"), Metallic = 0.9f, Roughness = 0.35f },
        };
        for (int i = 0; i < ShellCount; i++) AddChild((_shells[i].Mesh = Hidden(brass)));

        for (int i = 0; i < VoiceCount; i++)
            AddChild(_voices[i] = new AudioStreamPlayer3D { AttenuationFilterCutoffHz = 6000f });
        for (int i = 0; i < _flat.Length; i++) AddChild(_flat[i] = new AudioStreamPlayer());

        _match.ShotFired += OnShot;
        _match.Damaged += OnDamaged;
    }

    public override void _ExitTree()
    {
        _match.ShotFired -= OnShot;
        _match.Damaged -= OnDamaged;
        DropSkills();
    }

    public override void _Process(double delta)
    {
        for (int i = 0; i < TracerCount; i++)
        {
            if (_tracerLeft[i] <= 0f) continue;
            _tracerLeft[i] -= (float)delta;
            if (_tracerLeft[i] <= 0f) _tracers[i].Visible = false;
        }

        MoveShells((float)delta);
        StepSkills((float)delta);
        if (_match.LocalSoldier is not { } local) return;
        foreach (Soldier soldier in _match.Soldiers) soldier.Model.ShowTagFor(local.Team);
    }

    /// <summary>Düşen silah yere çarptı.</summary>
    public void GunLanded(Vector3 place) => Voice(Sounds.WeaponDrop, place, -4f, 3f);

    /// <summary>Asker yerden silah aldı.</summary>
    public void GunTaken(Soldier soldier)
    {
        if (soldier.IsLocal) Flat(Sounds.WeaponPickup, -6f, 1f);
        else Voice(Sounds.WeaponPickup, soldier.ChestPosition, -4f, 3f);
    }

    private void OnShot(ShotInfo shot)
    {
        if (shot.Kind == WeaponKind.Knife)
        {
            Slash(shot);
            return;
        }
        if (shot.Kind == WeaponKind.Cutter)
        {
            Sear(shot);
            return;
        }
        Vector3 muzzle = shot.Shooter.IsLocal
            ? _match.Player!.View.MuzzlePosition
            : shot.Shooter.Model.Muzzle.GlobalPosition;

        shot.Shooter.Model.Fire();
        WeaponSpec gun = Arsenal.Of(shot.Kind);
        (float pitch, float volume) = gun.Sound;
        AudioStream bang = Sounds.ShotOf(shot.Kind);
        Sounded?.Invoke(shot.Shooter, bang);
        // Kendi atışın oyunun en gür sesidir; başkalarınınki yakında onu bastırmaz ama yavaş söner, sokağın öbür ucundan da seçilir.
        if (shot.Shooter.IsLocal) Flat(bang, volume - 3f, pitch * (float)GD.RandRange(0.95, 1.05));
        else Voice(bang, muzzle, volume - 2f, 20f * gun.Carry, pitch, 160f * gun.Carry, volume - 3f, shot.Shooter.EyePosition);

        if (GunModel.Of(shot.Kind).ShellSize > 0f && shot.From.DistanceSquaredTo(GetViewport().GetCamera3D()?.GlobalPosition ?? shot.From) < 400f)
            _ejecting.Add((shot.Shooter, shot.Kind, GunModel.Of(shot.Kind).ShellDelay));
        Tracer(muzzle, shot.To);
        if (!shot.HitWorld) return;

        Hole(shot.To, shot.Normal);
        CpuParticles3D dust = _dust[_dustIndex = (_dustIndex + 1) % DustCount];
        dust.GlobalPosition = shot.To + shot.Normal * 0.03f;
        dust.Direction = shot.Normal;
        dust.Restart();
        CpuParticles3D puff = _puffs[_dustIndex];
        puff.GlobalPosition = shot.To + shot.Normal * 0.08f;
        puff.Direction = shot.Normal;
        puff.Restart();
        if (GD.Randf() < 0.5f) Voice(Sounds.Impact, shot.To, -6f, 3f, source: shot.To + shot.Normal * 0.3f);
    }

    private void OnDamaged(DamageInfo info)
    {
        if (info.Attacker.IsLocal && info.Attacker != info.Victim)
        {
            if (!info.Echo) Flat(info.Soaked > 0f ? SkillAudio.ShieldHit : Sounds.HitMark, -5f, info.Headshot ? 1.35f : 1f);
            if (info.Fatal) Flat(Sounds.Kill, -4f, info.Headshot ? 1.2f : 1f);
        }
        if (info.Victim.IsLocal) Flat(Sounds.Hurt, -3f, 1f);
        Cut(info);
        Scorch(info);
    }

    /// <summary>Merminin çarptığı yerden kalkan toz: az öbek, kısa ömür; ekranı kaplamaz ve kartı yormaz.</summary>
    private static CpuParticles3D Puff()
    {
        var soft = new Gradient();
        soft.SetColor(0, new Color(1f, 1f, 1f, 0.55f));
        soft.SetColor(1, new Color(1f, 1f, 1f, 0f));
        var fade = new Gradient();
        fade.SetColor(0, new Color(0.80f, 0.72f, 0.58f, 0.75f));
        fade.SetColor(1, new Color(0.80f, 0.72f, 0.58f, 0f));
        var grow = new Curve { MaxValue = 3f };
        grow.AddPoint(new Vector2(0f, 0.5f));
        grow.AddPoint(new Vector2(1f, 1.7f));
        return new CpuParticles3D
        {
            Amount = 3, Lifetime = 0.4f, OneShot = true, Explosiveness = 0.95f, Emitting = false, LocalCoords = false,
            Mesh = new QuadMesh
            {
                Size = Vector2.One * 0.34f,
                Material = new StandardMaterial3D
                {
                    AlbedoTexture = new GradientTexture2D { Gradient = soft, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(0.5f, 0f), Width = 64, Height = 64 },
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, VertexColorUseAsAlbedo = true,
                },
            },
            Spread = 35f, InitialVelocityMin = 0.5f, InitialVelocityMax = 1.7f, DampingMin = 1.2f, DampingMax = 2f, Gravity = new Vector3(0f, 0.25f, 0f),
            AngleMin = 0f, AngleMax = 360f, ScaleAmountCurve = grow, ColorRamp = fade, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
    }

    /// <summary>Atıştan sonra (kurmalı tüfekte kol çekilince) sağa fırlayan boş kovan.</summary>
    private void Shell(Soldier shooter)
    {
        Basis look = Basis.FromEuler(new Vector3(shooter.Cmd.Pitch, shooter.Cmd.Yaw, 0f));
        Vector3 forward = -look.Z, right = look.X;
        ref var shell = ref _shells[_shell = (_shell + 1) % ShellCount];
        shell.Mesh.GlobalPosition = shooter.IsLocal ? _match.Player!.View.PortPosition : shooter.Model.PortPosition;
        shell.Speed = right * (float)GD.RandRange(1.7, 2.6) + Vector3.Up * (float)GD.RandRange(1.0, 1.9) - forward * 0.4f;
        shell.Spin = new Vector3((float)GD.RandRange(-18.0, 18.0), (float)GD.RandRange(-18.0, 18.0), 9f);
        shell.Mesh.Scale = Vector3.One * (shooter.IsLocal ? 0.5f : Soldier.Scale) * GunModel.Of(shooter.Weapon.Kind).ShellSize; // Göze yakın olan kovan ekranı kapatmasın.
        shell.Left = 0.9f;
        shell.Mesh.Visible = true;
    }

    private void MoveShells(float dt)
    {
        for (int i = _ejecting.Count - 1; i >= 0; i--)
        {
            (Soldier shooter, WeaponKind kind, float wait) = _ejecting[i];
            _ejecting[i] = (shooter, kind, wait - dt);
            if (wait > 0f) continue;
            _ejecting.RemoveAt(i);
            if (shooter.Alive && shooter.Weapon.Kind == kind) Shell(shooter);
        }
        for (int i = 0; i < ShellCount; i++)
        {
            ref var shell = ref _shells[i];
            if (shell.Left <= 0f) continue;
            shell.Left -= dt;
            shell.Speed.Y -= 9.8f * dt;
            shell.Mesh.GlobalPosition += shell.Speed * dt;
            shell.Mesh.Rotation += shell.Spin * dt;
            if (shell.Left <= 0f) shell.Mesh.Visible = false;
        }
    }

    private void Tracer(Vector3 from, Vector3 to)
    {
        Vector3 along = to - from;
        float length = along.Length();
        if (length < 2f) return;
        _tracer = (_tracer + 1) % TracerCount;
        MeshInstance3D tracer = _tracers[_tracer];
        Vector3 up = Mathf.Abs(along.Y / length) > 0.98f ? Vector3.Right : Vector3.Up;
        tracer.GlobalTransform = new Transform3D(Basis.LookingAt(along, up), (from + to) * 0.5f).ScaledLocal(new Vector3(0.014f, 0.014f, length));
        tracer.Visible = true;
        _tracerLeft[_tracer] = TracerLife;
    }

    private void Hole(Vector3 position, Vector3 normal)
    {
        MeshInstance3D hole = _holes[_hole = (_hole + 1) % HoleCount];
        Vector3 up = Mathf.Abs(normal.Y) > 0.98f ? Vector3.Right : Vector3.Up;
        hole.GlobalTransform = new Transform3D(Basis.LookingAt(normal, up), position);
        hole.Visible = true;
    }

    /// <summary>
    /// Dünyanın bir yerinden gelen ses. unit: tam sesle duyulduğu uzaklık, reach: duyulduğu en uzak yer (metre), top: yakındaki en yüksek gürlük (dB),
    /// source: duvar arkasında mı diye bakılan nokta (verilmezse sesin yeri).
    /// </summary>
    private void Voice(AudioStream stream, Vector3 position, float volume, float unit, float pitch = 1f, float reach = 120f, float top = 3f, Vector3? source = null)
    {
        if (!Hearing.Reaches(this, position, reach)) return;
        for (int i = 0; i < VoiceCount; i++)
            if (!_voices[_voice = (_voice + 1) % VoiceCount].Playing) break; // Boş ses yoksa sıradaki kesilir.
        AudioStreamPlayer3D voice = _voices[_voice];
        voice.GlobalPosition = position;
        voice.Stream = stream;
        voice.VolumeDb = volume;
        voice.UnitSize = unit;
        voice.MaxDistance = reach;
        voice.MaxDb = top;
        voice.Bus = Hearing.BusAt(this, source ?? position);
        voice.PitchScale = pitch * (float)GD.RandRange(0.92, 1.08);
        voice.Play();
    }

    private void Flat(AudioStream stream, float volume, float pitch)
    {
        AudioStreamPlayer player = _flat[_flatIndex = (_flatIndex + 1) % _flat.Length];
        player.Stream = stream;
        player.VolumeDb = volume;
        player.PitchScale = pitch;
        player.Play();
    }

    private static MeshInstance3D Hidden(Mesh mesh) =>
        new() { Mesh = mesh, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
}
