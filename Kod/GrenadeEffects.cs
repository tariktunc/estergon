using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Bombaların görüntüsü ve sesi: uçan modeller, patlama, flaş, alev, sis, yanık izi ve kamera sarsıntısı.
/// Hepsi maç başında ayrılan havuzlardan gelir ve gölgelendiriciler ısınsın diye bir an gözle görülmeyecek boyda çizilir.
/// </summary>
public partial class GrenadeEffects : Node3D
{
    private const int BlastCount = 4, PopCount = 4, ScorchCount = 12, VoiceCount = 12, Areas = GrenadeRules.Most / 2;
    /// <summary>
    /// Sayılar üst üste binen saydam katmana göre seçildi: siste en çok 9 kat, alevde 4-7 kat. Sis görüşü herkeste
    /// aynı kapatsın diye görüntü ayarına bağlı değildir; ortasını tek büyük öbek örter. Alev sayısı ayara bağlıdır.
    /// </summary>
    private const int Puffs = 23, MostFlames = 48;
    private static int Flames => TownLight.Quality switch { Quality.Low => 22, Quality.Medium => 32, _ => MostFlames };
    /// <summary>Patlama ve duman parçacıklarının ayara göre kalan payı.</summary>
    private static int Few(int amount) => Mathf.CeilToInt(amount * TownLight.Quality switch { Quality.Low => 0.45f, Quality.Medium => 0.7f, _ => 1f });
    /// <summary>Isınma: havuzlar bu kadar kare boyunca kameranın önünde, bu ölçekte durur.</summary>
    private const int WarmFrames = 20;
    private const float WarmSize = 0.0005f;

    private sealed class Body
    {
        public MeshInstance3D Mesh = null!;
        public Vector3 Axis;
        public float Spin;
        public double Knocked;
    }

    /// <summary>Patlamanın parçaları; biri bitmeden ötekisi başlayabilir.</summary>
    private sealed class Bang
    {
        public Node3D Root = null!;
        public CpuParticles3D[] Parts = [];
        public OmniLight3D Light = null!;
        public float Power, Left, Time;
    }

    private sealed class Fire
    {
        public MultiMeshInstance3D Flames = null!;
        public ShaderMaterial Look = null!;
        public CpuParticles3D Smoke = null!;
        public AudioStreamPlayer3D Voice = null!;
        public bool On;
        public float Age;
    }

    private sealed class Cloud
    {
        public MultiMeshInstance3D Puffs = null!;
        public ShaderMaterial Look = null!;
        public AudioStreamPlayer3D Voice = null!;
        public bool On;
        public float Age;
    }

    private readonly Body[] _bodies = new Body[GrenadeRules.Most];
    private readonly Bang[] _blasts = new Bang[BlastCount], _pops = new Bang[PopCount];
    private readonly Decal[] _scorches = new Decal[ScorchCount];
    private readonly Fire[] _fires = new Fire[Areas];
    private readonly Cloud[] _clouds = new Cloud[Areas];
    private readonly AudioStreamPlayer3D[] _voices = new AudioStreamPlayer3D[VoiceCount];
    private readonly AudioStreamPlayer[] _flat = new AudioStreamPlayer[3];
    private AudioStreamPlayer _ear = null!;
    private OmniLight3D _glow = null!; // Bütün ateşlerin tek ışığı: kameraya en yakın olanı aydınlatır.
    private GrenadeBelt.Step[] _hands = [];
    private Match _match = null!;
    private int _blast, _pop, _scorch, _voice, _flatIndex, _warm;
    private float _shake, _time;

    /// <summary>Kameraya eklenen sarsıntı (radyan).</summary>
    public Vector3 Shake { get; private set; }

    public void Setup(Match match) => _match = match;

    public override void _Ready()
    {
        _hands = new GrenadeBelt.Step[_match.Slots.Count];
        for (int i = 0; i < _bodies.Length; i++)
        {
            // Uçan bomba fizik adımlarıyla ilerler; ekrandaki yerini Godot yumuşatır.
            _bodies[i] = new Body { Mesh = new MeshInstance3D { Mesh = GrenadeModels.Of((GrenadeKind)(i % GrenadeRules.Kinds)), Visible = false } };
            AddChild(_bodies[i].Mesh);
        }
        for (int i = 0; i < BlastCount; i++) _blasts[i] = Still(BuildBlast());
        for (int i = 0; i < PopCount; i++) _pops[i] = Still(BuildPop());
        for (int i = 0; i < ScorchCount; i++)
            AddChild(_scorches[i] = new Decal
            {
                Size = new Vector3(3.4f, 0.8f, 3.4f), TextureAlbedo = Surfaces.Stains[2], Modulate = new Color(0.16f, 0.14f, 0.13f), AlbedoMix = 0.85f, UpperFade = 0.05f, LowerFade = 0.05f, NormalFade = 0.4f,
                CullMask = Surfaces.StainLayer, DistanceFadeEnabled = true, DistanceFadeBegin = 45f, DistanceFadeLength = 12f, Visible = false, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off,
            });
        var flame = new Shader { Code = FlameCode };
        var fog = new Shader { Code = SmokeCode };
        using var noise = new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth, Frequency = 0.05f, FractalOctaves = 2 };
        ImageTexture lick = ImageTexture.CreateFromImage(noise.GetSeamlessImage(64, 64));
        for (int i = 0; i < Areas; i++)
        {
            AddChild((_fires[i] = BuildFire(flame, lick)).Flames);
            AddChild((_clouds[i] = BuildCloud(fog)).Puffs);
        }
        AddChild(_glow = new OmniLight3D { LightColor = new Color("ff9440"), LightEnergy = 0f, OmniRange = 9f, Visible = false, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off });
        for (int i = 0; i < VoiceCount; i++) AddChild(_voices[i] = new AudioStreamPlayer3D { MaxDistance = 180f, AttenuationFilterCutoffHz = 5000f });
        for (int i = 0; i < _flat.Length; i++) AddChild(_flat[i] = new AudioStreamPlayer());
        AddChild(_ear = new AudioStreamPlayer { Stream = Sounds.EarRing });
        _warm = WarmFrames;
    }

    private Bang Still(Bang bang)
    {
        bang.Root.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        bang.Root.Visible = false;
        AddChild(bang.Root);
        return bang;
    }

    // ---------------------------------------------------------------- Uçan bombalar

    public void Throw(int index, GrenadeKind kind, Vector3 from, Vector3 velocity, Soldier owner)
    {
        Body body = _bodies[index];
        body.Mesh.Mesh = GrenadeModels.Of(kind);
        body.Axis = velocity.Cross(Vector3.Up).LengthSquared() > 0.01f ? velocity.Cross(Vector3.Down).Normalized() : Vector3.Right;
        body.Spin = (float)GD.RandRange(7.0, 12.0);
        body.Knocked = 0;
        body.Mesh.Transform = new Transform3D(Basis.Identity, from);
        body.Mesh.Visible = true;
        body.Mesh.ResetPhysicsInterpolation();
        if (owner.IsLocal) Flat(Sounds.GrenadeThrow, -8f);
        else Voice(Sounds.GrenadeThrow, from, -4f, 3f);
    }

    public void Hide(int index) => _bodies[index].Mesh.Visible = false;

    public void Move(int index, in GrenadeFlight flight, float dt, float knock)
    {
        Body body = _bodies[index];
        Basis turn = body.Mesh.Basis;
        if (!flight.Landed) turn = new Basis(body.Axis, -body.Spin * dt) * turn;
        else if (!flight.Resting)
        {
            // Yerde yan yatar ve gittiği yöne yuvarlanır.
            Vector3 side = body.Axis;
            Basis lying = new Basis(Vector3.Up.Cross(side).Normalized(), side, (Vector3.Up.Cross(side).Normalized()).Cross(side));
            turn = new Basis(turn.GetRotationQuaternion().Slerp(lying.GetRotationQuaternion(), 1f - Mathf.Exp(-14f * dt)));
        }
        body.Mesh.Transform = new Transform3D(turn.Orthonormalized(), flight.Position + (flight.Landed ? Vector3.Down * 0.013f : Vector3.Zero));
        if (knock < 0.8f || _time - body.Knocked < 0.08) return;
        body.Knocked = _time;
        Voice(Sounds.GrenadeBounce, flight.Position, Mathf.Lerp(-16f, -3f, Mathf.Min(1f, knock / 8f)), 3f);
    }

    // ---------------------------------------------------------------- Patlama ve flaş

    public void Blast(Vector3 at)
    {
        Start(_blasts[_blast = (_blast + 1) % BlastCount], at + Vector3.Up * 0.1f);
        Decal scorch = _scorches[_scorch = (_scorch + 1) % ScorchCount];
        scorch.Transform = new Transform3D(new Basis(Vector3.Up, GD.Randf() * Mathf.Tau), at);
        scorch.Visible = true;
        Voice(Sounds.Explosion, at, 8f, 24f);
        if (GetViewport().GetCamera3D() is not { } camera) return;
        float near = Mathf.Clamp(1f - camera.GlobalPosition.DistanceTo(at) / 20f, 0f, 1f);
        _shake = Mathf.Max(_shake, near * near);
    }

    public void Pop(Vector3 at)
    {
        Start(_pops[_pop = (_pop + 1) % PopCount], at + Vector3.Up * 0.1f);
        Voice(Sounds.FlashBang, at, 6f, 18f);
    }

    /// <summary>Kör olan oyuncunun kulağı, körlük ne kadar uzunsa o kadar gür çınlar.</summary>
    public void Ring(float seconds)
    {
        _ear.VolumeDb = Mathf.Lerp(-24f, -8f, Mathf.Clamp(seconds / GrenadeRules.BlindLongest, 0f, 1f));
        _ear.Play();
    }

    private static void Start(Bang bang, Vector3 at)
    {
        (bang.Root.Position, bang.Root.Scale, bang.Root.Visible) = (at, Vector3.One, true);
        foreach (CpuParticles3D part in bang.Parts) part.Restart();
        bang.Left = bang.Time;
        bang.Light.LightEnergy = bang.Power;
    }

    // ---------------------------------------------------------------- Ateş ve sis

    public void Burn(int index, Vector3 at, Vector3[] spots, float age)
    {
        Fire fire = _fires[index];
        MultiMesh flames = fire.Flames.Multimesh;
        int count = Mathf.Min(spots.Length, Flames);
        float gap = spots.Length / (float)count, wide = Mathf.Min(1.5f, Mathf.Sqrt(gap)); // Seyrek alev o kadar enlidir.
        for (int i = 0; i < count; i++)
        {
            Vector3 way = spots[(int)(i * gap)] - at;
            float share = Mathf.Clamp(way.Length() / GrenadeRules.FireRadius, 0f, 1f);
            Vector3 spot = way + new Vector3((float)GD.RandRange(-0.16, 0.16), 0f, (float)GD.RandRange(-0.16, 0.16));
            flames.SetInstanceTransform(i, new Transform3D(Basis.Identity, spot));
            flames.SetInstanceCustomData(i, new Color(GD.Randf(), share, Mathf.Lerp(1.45f, 0.75f, share) * (float)GD.RandRange(0.8, 1.2), wide));
        }
        flames.VisibleInstanceCount = count;
        (fire.Flames.Position, fire.Flames.Scale) = (at, Vector3.One);
        fire.Flames.Visible = fire.On = true;
        fire.Age = age;
        fire.Look.SetShaderParameter("age", age);
        fire.Look.SetShaderParameter("size", 1f); // Süren maça giren konukta ısınma bitmemiş olabilir.
        fire.Smoke.Emitting = true;
        if (age <= 0.5f) Voice(Sounds.FireBreak, at, 2f, 8f);
        fire.Voice.Play();
    }

    public void Quench(int index)
    {
        Fire fire = _fires[index];
        fire.On = fire.Flames.Visible = false;
        fire.Smoke.Emitting = false;
        fire.Voice.Stop();
    }

    public void Smoke(int index, Vector3 at, float age, Grenades world)
    {
        Cloud cloud = _clouds[index];
        MultiMesh puffs = cloud.Puffs.Multimesh;
        const int around = Puffs - 1;
        const float shell = 2.7f, wide = 2.9f, thick = 1f; // Öbeklerin dizildiği küre, boyları ve duvarın içine taşmasınlar diye bıraktıkları pay.
        // Ortadaki büyük öbek; çevresi dar yerde açıldıysa o da küçülür.
        float room = 0f;
        for (int i = 0; i < around; i++)
        {
            // Küreye eşit dağılan yönler
            float up = 1f - 2f * (i + 0.5f) / around, turn = i * 2.39996f, flat = Mathf.Sqrt(1f - up * up);
            var way = new Vector3(Mathf.Cos(turn) * flat, up, Mathf.Sin(turn) * flat);
            float reach = world.Trace(at, at + way * (shell + thick), out Vector3 wall, out _) ? Mathf.Clamp(at.DistanceTo(wall) - thick, 0f, shell) : shell;
            room += reach / shell / around;
            puffs.SetInstanceTransform(i + 1, new Transform3D(Basis.Identity, way * reach));
            puffs.SetInstanceCustomData(i + 1, new Color(GD.Randf(), reach / GrenadeRules.SmokeRadius, wide * (float)GD.RandRange(0.95, 1.2)));
        }
        puffs.SetInstanceTransform(0, Transform3D.Identity);
        puffs.SetInstanceCustomData(0, new Color(0.5f, 0f, Mathf.Lerp(2.5f, 5.6f, room)));
        (cloud.Puffs.Position, cloud.Puffs.Scale) = (at, Vector3.One);
        cloud.Puffs.Visible = cloud.On = true;
        cloud.Age = age;
        cloud.Look.SetShaderParameter("age", age);
        cloud.Look.SetShaderParameter("size", 1f);
        cloud.Look.SetShaderParameter("middle", at);
        if (age <= 1f) cloud.Voice.Play();
    }

    public void Clear(int index)
    {
        _clouds[index].On = _clouds[index].Puffs.Visible = false;
        _clouds[index].Voice.Stop();
    }

    // ---------------------------------------------------------------- Her kare

    public override void _Process(double delta)
    {
        float dt = Mathf.Min((float)delta, 0.1f);
        _time += dt;
        Warm();
        foreach (Bang bang in _blasts) Fade(bang, dt);
        foreach (Bang bang in _pops) Fade(bang, dt);
        Vector3 eye = GetViewport().GetCamera3D()?.GlobalPosition ?? Vector3.Zero;
        float nearest = float.MaxValue;
        foreach (Fire fire in _fires)
        {
            if (!fire.On) continue;
            fire.Age += dt;
            fire.Look.SetShaderParameter("age", fire.Age);
            float power = Mathf.SmoothStep(0f, 0.4f, fire.Age) * (1f - Mathf.SmoothStep(GrenadeRules.FireTime - 1.2f, GrenadeRules.FireTime, fire.Age));
            float distance = fire.Flames.Position.DistanceSquaredTo(eye);
            if (distance < nearest)
            {
                nearest = distance;
                _glow.Position = fire.Flames.Position + Vector3.Up * 1.1f;
                _glow.LightEnergy = power * (2.6f + 0.5f * Mathf.Sin(_time * 17f) + 0.4f * Mathf.Sin(_time * 29f + 1f));
            }
            fire.Voice.VolumeDb = Mathf.LinearToDb(Mathf.Max(0.001f, power)) - 2f;
            if (fire.Age > GrenadeRules.FireTime - 1.5f) fire.Smoke.Emitting = false;
        }
        if (_glow.Visible != nearest < float.MaxValue) _glow.Visible = !_glow.Visible;
        foreach (Cloud cloud in _clouds)
        {
            if (!cloud.On) continue;
            cloud.Age += dt;
            cloud.Look.SetShaderParameter("age", cloud.Age);
        }
        _shake *= Mathf.Exp(-4.5f * dt);
        Shake = _shake < 0.004f ? Vector3.Zero : new Vector3(Mathf.Sin(_time * 53f), Mathf.Sin(_time * 41f + 1f), Mathf.Sin(_time * 47f + 2f)) * _shake * 0.05f;
        foreach (Soldier soldier in _match.Soldiers)
        {
            GrenadeBelt.Step now = soldier.Belt.Now;
            if (now == GrenadeBelt.Step.Pin && _hands[soldier.Id] != now)
            {
                if (soldier.IsLocal) Flat(Sounds.GrenadePin, -8f);
                else Voice(Sounds.GrenadePin, soldier.GlobalPosition + Vector3.Up * 1.3f * Soldier.Scale, -8f, 2f);
            }
            _hands[soldier.Id] = now;
        }
    }

    private static void Fade(Bang bang, float dt)
    {
        if (bang.Left <= 0f) return;
        bang.Left -= dt;
        float share = Mathf.Max(0f, 1f - (bang.Time - bang.Left) / 0.28f);
        bang.Light.LightEnergy = bang.Power * share * share;
        if (bang.Left <= 0f) bang.Root.Visible = false;
    }

    /// <summary>İlk patlamada takılma olmasın: her etki bir kez, kameranın önünde nokta kadar çizilir.</summary>
    private void Warm()
    {
        if (_warm <= 0 || GetViewport().GetCamera3D() is not { } camera) return;
        Vector3 spot = camera.GlobalTransform * new Vector3(0f, -0.1f, -1.5f);
        bool first = _warm == WarmFrames, last = --_warm == 0;
        float size = last ? 1f : WarmSize;
        foreach (Bang bang in new[] { _blasts[0], _pops[0] })
        {
            if (bang.Left > 0f) continue; // Gerçek bir patlama bozulmaz.
            if (first) foreach (CpuParticles3D part in bang.Parts) part.Restart();
            (bang.Root.Position, bang.Root.Scale, bang.Root.Visible) = (spot, Vector3.One * size, !last);
            bang.Light.LightEnergy = last ? 0f : 0.001f;
        }
        if (!_fires[0].On)
        {
            Fire fire = _fires[0];
            if (first)
            {
                fire.Flames.Multimesh.VisibleInstanceCount = 1;
                fire.Flames.Multimesh.SetInstanceTransform(0, Transform3D.Identity);
                fire.Smoke.Restart();
            }
            (fire.Flames.Position, fire.Flames.Scale, fire.Flames.Visible, fire.Smoke.Emitting) = (spot, Vector3.One * size, !last, !last);
            fire.Look.SetShaderParameter("size", size);
            fire.Look.SetShaderParameter("age", 1f);
        }
        if (!_clouds[0].On)
        {
            Cloud cloud = _clouds[0];
            (cloud.Puffs.Position, cloud.Puffs.Scale, cloud.Puffs.Visible) = (spot, Vector3.One * size, !last);
            cloud.Look.SetShaderParameter("size", size);
            cloud.Look.SetShaderParameter("middle", spot);
            cloud.Look.SetShaderParameter("age", 1f);
        }
        for (int i = 0; i < GrenadeRules.Kinds; i++)
        {
            if (_match.Grenades.Flying > 0) continue;
            (_bodies[i].Mesh.Position, _bodies[i].Mesh.Scale, _bodies[i].Mesh.Visible) = (spot, Vector3.One * size, !last);
        }
    }

    // ---------------------------------------------------------------- Kurulum

    private static StandardMaterial3D PuffLook(bool glow) => new()
    {
        AlbedoTexture = Surfaces.Puff, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, BillboardKeepScale = true, VertexColorUseAsAlbedo = true,
        BlendMode = glow ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix, DisableFog = glow,
    };

    private static Curve Grow(float from, float to)
    {
        var curve = new Curve { MaxValue = Mathf.Max(from, to) };
        curve.AddPoint(new Vector2(0f, from));
        curve.AddPoint(new Vector2(0.25f, Mathf.Lerp(from, to, 0.6f)));
        curve.AddPoint(new Vector2(1f, to));
        return curve;
    }

    private static Gradient Ramp(params (float At, Color Color)[] stops)
    {
        var ramp = new Gradient();
        ramp.Offsets = [.. stops.Select(s => s.At)];
        ramp.Colors = [.. stops.Select(s => s.Color)];
        return ramp;
    }

    /// <summary>Bir kerelik parçacık öbeği. Yerel uzayda durur; ısınırken bütün öbek küçültülebilir.</summary>
    private static CpuParticles3D Once(int amount, float life, Mesh mesh, float slow, float fast, float damping, float gravity, float spread, Curve grow, Gradient ramp) => new()
    {
        Amount = amount, Lifetime = life, OneShot = true, Explosiveness = 1f, Emitting = false, LocalCoords = true, Mesh = mesh,
        Direction = Vector3.Up, Spread = spread, InitialVelocityMin = slow, InitialVelocityMax = fast, DampingMin = damping * 0.8f, DampingMax = damping * 1.2f, Gravity = new Vector3(0f, gravity, 0f),
        AngleMin = 0f, AngleMax = 360f, ScaleAmountMin = 0.75f, ScaleAmountMax = 1.25f, ScaleAmountCurve = grow, ColorRamp = ramp, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };

    private static Bang Assemble(float power, float range, float time, Color color, params CpuParticles3D[] parts)
    {
        var bang = new Bang { Root = new Node3D(), Parts = parts, Power = power, Time = time, Light = new OmniLight3D { LightColor = color, LightEnergy = 0f, OmniRange = range, OmniAttenuation = 1.2f, Position = Vector3.Up * 0.4f } };
        bang.Root.AddChild(bang.Light);
        foreach (CpuParticles3D part in parts) bang.Root.AddChild(part);
        return bang;
    }

    private static Bang BuildBlast()
    {
        var soft = new QuadMesh { Size = Vector2.One, Material = PuffLook(false) };
        var glow = new QuadMesh { Size = Vector2.One, Material = PuffLook(true) };
        var chip = new BoxMesh { Size = new Vector3(0.05f, 0.03f, 0.04f), Material = new StandardMaterial3D { AlbedoColor = new Color("5b5044"), Roughness = 1f } };
        CpuParticles3D ball = Once(Few(14), 0.38f, glow, 3f, 8f, 10f, 1.5f, 85f, Grow(0.7f, 2.4f), Ramp((0f, new Color(3.2f, 2.5f, 1.4f, 1f)), (0.35f, new Color(2.4f, 1.05f, 0.25f, 0.9f)), (1f, new Color(0.35f, 0.08f, 0.02f, 0f))));
        CpuParticles3D smoke = Once(Few(16), 2.8f, soft, 1.5f, 5.5f, 3.4f, 0.5f, 75f, Grow(0.9f, 3.6f), Ramp((0f, new Color(0.10f, 0.09f, 0.08f, 0.9f)), (0.25f, new Color(0.26f, 0.24f, 0.21f, 0.75f)), (1f, new Color(0.46f, 0.43f, 0.38f, 0f))));
        CpuParticles3D dust = Once(Few(16), 1.9f, soft, 5f, 9f, 6.5f, 0.2f, 180f, Grow(0.7f, 2.8f), Ramp((0f, new Color(0.72f, 0.64f, 0.51f, 0.7f)), (1f, new Color(0.76f, 0.69f, 0.56f, 0f))));
        (dust.Direction, dust.Flatness) = (Vector3.Back, 0.92f); // Toz yerden yanlara yayılır.
        CpuParticles3D chips = Once(Few(22), 1.1f, chip, 5f, 13f, 0.5f, -14f, 62f, Grow(1f, 0.6f), Ramp((0f, Colors.White), (1f, Colors.White)));
        CpuParticles3D sparks = Once(Few(24), 0.42f, new BoxMesh { Size = new Vector3(0.02f, 0.02f, 0.05f), Material = new StandardMaterial3D { AlbedoColor = new Color(6f, 3.4f, 1.1f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded } }, 9f, 22f, 6f, -9f, 80f, Grow(1f, 0.1f), Ramp((0f, Colors.White), (1f, Colors.White)));
        return Assemble(14f, 17f, 3f, new Color("ffb870"), smoke, dust, ball, chips, sparks);
    }

    private static Bang BuildPop()
    {
        var soft = new QuadMesh { Size = Vector2.One, Material = PuffLook(false) };
        var glow = new QuadMesh { Size = Vector2.One, Material = PuffLook(true) };
        CpuParticles3D core = Once(6, 0.16f, glow, 0f, 2f, 1f, 0f, 180f, Grow(1.6f, 3f), Ramp((0f, new Color(5f, 5f, 5.4f, 1f)), (1f, new Color(1.5f, 1.6f, 1.9f, 0f))));
        CpuParticles3D smoke = Once(Few(9), 1.5f, soft, 0.8f, 2.6f, 2.4f, 0.4f, 180f, Grow(0.5f, 1.9f), Ramp((0f, new Color(0.82f, 0.82f, 0.82f, 0.75f)), (1f, new Color(0.8f, 0.8f, 0.8f, 0f))));
        return Assemble(26f, 24f, 1.7f, new Color("f2f5ff"), smoke, core);
    }

    /// <summary>Örnekleri gölgelendiricide kameraya dönen düz yüzler; hepsi tek çizimdir.</summary>
    private static (MultiMeshInstance3D, ShaderMaterial) Crowd(Shader shader, int count, Vector3 pivot)
    {
        var look = new ShaderMaterial { Shader = shader };
        var many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new QuadMesh { Size = Vector2.One, CenterOffset = pivot, Material = look } };
        many.InstanceCount = count;
        return (new MultiMeshInstance3D
        {
            Multimesh = many, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off,
            CustomAabb = new Aabb(-Vector3.One * 6f, Vector3.One * 12f),
        }, look);
    }

    private static Fire BuildFire(Shader shader, Texture2D lick)
    {
        var fire = new Fire();
        (fire.Flames, fire.Look) = Crowd(shader, MostFlames, new Vector3(0f, 0.5f, 0f));
        fire.Look.SetShaderParameter("life", GrenadeRules.FireTime);
        fire.Look.SetShaderParameter("lick", lick);
        fire.Smoke = new CpuParticles3D
        {
            Amount = Few(13), Lifetime = 2.2f, Emitting = false, LocalCoords = true, Mesh = new QuadMesh { Size = Vector2.One, Material = PuffLook(false) }, Position = Vector3.Up * 0.9f,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = 1.7f, Direction = Vector3.Up, Spread = 14f, InitialVelocityMin = 0.9f, InitialVelocityMax = 1.7f, Gravity = new Vector3(0.15f, 0.3f, 0f),
            AngleMin = 0f, AngleMax = 360f, ScaleAmountMin = 0.8f, ScaleAmountMax = 1.3f, ScaleAmountCurve = Grow(0.7f, 2.4f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            ColorRamp = Ramp((0f, new Color(0.12f, 0.10f, 0.09f, 0f)), (0.2f, new Color(0.13f, 0.12f, 0.11f, 0.42f)), (1f, new Color(0.25f, 0.24f, 0.22f, 0f))),
        };
        fire.Flames.AddChild(fire.Smoke);
        fire.Flames.AddChild(fire.Voice = new AudioStreamPlayer3D { Stream = Sounds.FireLoop, UnitSize = 6f, MaxDistance = 60f, AttenuationFilterCutoffHz = 7000f });
        return fire;
    }

    private static Cloud BuildCloud(Shader shader)
    {
        var cloud = new Cloud();
        (cloud.Puffs, cloud.Look) = Crowd(shader, Puffs, Vector3.Zero);
        cloud.Look.SetShaderParameter("life", GrenadeRules.SmokeTime);
        cloud.Look.SetShaderParameter("puff", Surfaces.Puff);
        cloud.Puffs.AddChild(cloud.Voice = new AudioStreamPlayer3D { Stream = Sounds.SmokeHiss, VolumeDb = -2f, UnitSize = 5f, MaxDistance = 50f, AttenuationFilterCutoffHz = 9000f });
        return cloud;
    }

    // ---------------------------------------------------------------- Sesler

    private void Voice(AudioStream stream, Vector3 position, float volume, float unit)
    {
        AudioStreamPlayer3D voice = _voices[_voice = (_voice + 1) % VoiceCount];
        voice.GlobalPosition = position;
        voice.Stream = stream;
        voice.VolumeDb = volume;
        voice.UnitSize = unit;
        voice.PitchScale = (float)GD.RandRange(0.94, 1.06);
        voice.Play();
    }

    private void Flat(AudioStream stream, float volume)
    {
        AudioStreamPlayer player = _flat[_flatIndex = (_flatIndex + 1) % _flat.Length];
        player.Stream = stream;
        player.VolumeDb = volume;
        player.PitchScale = (float)GD.RandRange(0.95, 1.05);
        player.Play();
    }

    // ---------------------------------------------------------------- Gölgelendiriciler

    // Örnek verisi: x rastgele, y merkeze uzaklık payı, z boy, w en. Alev dik durur, yalnız yatayda kameraya döner.
    private const string FlameCode = """
        shader_type spatial;
        render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled, skip_vertex_transform;
        uniform float age = 0.0;
        uniform float life = 6.0;
        uniform float size = 1.0;
        uniform sampler2D lick : filter_linear, repeat_enable;
        varying float seed;
        varying float power;
        void vertex() {
            seed = INSTANCE_CUSTOM.x;
            power = smoothstep(0.0, 0.3, age - INSTANCE_CUSTOM.y * 0.5) * (1.0 - smoothstep(life - 1.1, life - 0.1, age + seed * 0.4));
            vec3 base = MODEL_MATRIX[3].xyz;
            vec3 to = CAMERA_POSITION_WORLD - base;
            to.y = 0.0;
            vec3 side = normalize(vec3(to.z, 0.0, -to.x) + vec3(0.0001, 0.0, 0.0));
            float tall = INSTANCE_CUSTOM.z * (0.35 + 0.65 * power) * (0.92 + 0.16 * sin(TIME * 9.0 + seed * 40.0));
            vec3 at = base + (side * VERTEX.x * 0.95 * INSTANCE_CUSTOM.w + vec3(0.0, VERTEX.y * tall - 0.05, 0.0)) * size;
            VERTEX = (VIEW_MATRIX * vec4(at, 1.0)).xyz;
        }
        void fragment() {
            float up = 1.0 - UV.y;
            float rough = texture(lick, vec2(UV.x * 0.45 + seed * 17.0, UV.y * 0.36 + TIME * 0.33 + seed * 9.0)).r * 0.62 + texture(lick, vec2(UV.x * 1.05 - seed * 5.0, UV.y * 0.85 + TIME * 0.6)).r * 0.38;
            float wide = abs(UV.x - 0.5 + (rough - 0.5) * 0.25 * up) * 2.0;
            float shape = 1.0 - wide * (1.0 + up * 1.3) - up * 0.8 + (rough - 0.5) * 1.15;
            float body = smoothstep(0.02, 0.42, shape) * smoothstep(0.0, 0.08, up);
            ALBEDO = mix(vec3(1.5, 0.24, 0.03), vec3(3.4, 1.75, 0.42), smoothstep(0.2, 0.85, shape));
            ALPHA = clamp(body * power, 0.0, 1.0);
        }
        """;

    // Sis öbekleri merkezden yerlerine açılır; tepeleri açık, dipleri koyudur, duvara ve kameraya yaklaşınca erir.
    private const string SmokeCode = """
        shader_type spatial;
        render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, skip_vertex_transform;
        uniform sampler2D puff : source_color, filter_linear_mipmap, repeat_disable;
        uniform sampler2D behind : hint_depth_texture, filter_nearest, repeat_disable;
        uniform vec3 tint : source_color = vec3(0.80, 0.80, 0.78);
        uniform float age = 0.0;
        uniform float life = 12.0;
        uniform float size = 1.0;
        uniform vec3 middle;
        varying float shade;
        varying float power;
        void vertex() {
            float seed = INSTANCE_CUSTOM.x;
            float open = 1.0 - exp(-max(age - INSTANCE_CUSTOM.y * 0.2, 0.0) * 5.5);
            power = smoothstep(0.0, 0.15, age) * (1.0 - smoothstep(life - 2.0, life - 0.15, age + seed * 0.3));
            vec3 spot = mix(middle, MODEL_MATRIX[3].xyz, open);
            spot += vec3(sin(TIME * 0.35 + seed * 20.0), sin(TIME * 0.27 + seed * 31.0) * 0.6, cos(TIME * 0.31 + seed * 13.0)) * 0.2 * size;
            shade = mix(0.62, 1.05, clamp((spot.y - middle.y) / 5.0 + 0.5, 0.0, 1.0)) * mix(0.92, 1.06, seed);
            float wide = INSTANCE_CUSTOM.z * mix(0.3, 1.0, open) * size;
            float turn = (seed - 0.5) * 1.3 + sin(TIME * 0.2 + seed * 9.0) * 0.25;
            vec2 corner = mat2(vec2(cos(turn), sin(turn)), vec2(-sin(turn), cos(turn))) * VERTEX.xy * wide;
            vec3 view = (VIEW_MATRIX * vec4(spot, 1.0)).xyz;
            VERTEX = view + vec3(corner, 0.0);
        }
        void fragment() {
            vec4 cloud = texture(puff, UV);
            vec4 scene = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, texture(behind, SCREEN_UV).x, 1.0);
            float soft = clamp((VERTEX.z - scene.z / scene.w) / 0.6, 0.0, 1.0);
            float near = smoothstep(0.3, 1.5, -VERTEX.z);
            ALBEDO = tint * mix(0.75, 1.0, cloud.r) * shade;
            ALPHA = min(cloud.a * 1.6, 1.0) * power * soft * near;
        }
        """;
}
