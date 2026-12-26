using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace KasabaCephesi;

/// <summary>
/// Kasabanın eşyaları, yıkıntı parçaları ve sınırın dışındaki binalar. Aksi yazmıyorsa çarpışmasızdır;
/// siper gibi duran her şey (sandık, tezgâh, varil, büyük moloz) çarpışır.
/// </summary>
public partial class TownMap
{
    // ---------------------------------------------------------------- Temel çizgiler

    /// <summary>İki nokta arasında ince çubuk: tel, demir, boru.</summary>
    private void Line(Vector3 a, Vector3 b, float thick, Skin skin)
    {
        Vector3 along = b - a;
        float length = along.Length();
        if (length < 0.005f) return;
        Vector3 up = Mathf.Abs(along.Y / length) > 0.98f ? Vector3.Right : Vector3.Up;
        Place(new Transform3D(Basis.LookingAt(along, up), (a + b) * 0.5f), new Vector3(thick, thick, length + thick * 0.5f), skin, false);
    }

    private void Cylinder(Vector3 foot, float bottom, float top, float height, Skin skin, int sides = 12, Basis? turn = null)
    {
        var at = new Transform3D(turn ?? Basis.Identity, foot);
        BatchOf(skin.Material, _side * foot).AddCylinder(_side * at, bottom, top, height, skin.Tint, sides);
    }

    private void Cable(Vector3 a, Vector3 b, float sag, float thick = 0.018f)
    {
        const int parts = 8;
        Vector3 Point(int i) { float t = i / (float)parts; return a.Lerp(b, t) + Vector3.Down * sag * 4f * t * (1f - t); }
        for (int i = 0; i < parts; i++) Line(Point(i), Point(i + 1), thick, Black);
    }

    // ---------------------------------------------------------------- Taş, moloz, demir

    private static readonly (Color Tint, float Weight)[] DebrisTones =
    [
        (new Color(0.52f, 0.50f, 0.46f), 0.34f), (new Color(0.62f, 0.60f, 0.56f), 0.16f), (new Color(0.55f, 0.30f, 0.21f), 0.24f),
        (new Color(0.30f, 0.26f, 0.22f), 0.16f), (new Color(0.13f, 0.11f, 0.095f), 0.10f),
    ];

    private Skin DebrisSkin()
    {
        float roll = _rng.Randf(), k = _rng.RandfRange(0.75f, 1.15f);
        foreach ((Color tint, float weight) in DebrisTones)
            if ((roll -= weight) <= 0f) return new Skin(Surfaces.Rubble, new Color(tint.R * k, tint.G * k, tint.B * k, 0.2f));
        return Surfaces.Rubble;
    }

    private static Skin BrickBit(float k) => new(Surfaces.Rubble, new Color(0.56f * k, 0.31f * k, 0.22f * k, 0.2f));

    private void Shard(Vector3 position, float size, Skin skin)
    {
        _fine = size < 0.075f;
        position.Y += size * 0.2f;
        var basis = Basis.FromEuler(new Vector3(_rng.RandfRange(-0.5f, 0.5f), _rng.Randf() * Mathf.Tau, _rng.RandfRange(-0.5f, 0.5f)));
        BatchOf(skin.Material, _side * position).AddShard(_side * new Transform3D(basis, position), new Vector3(size * 1.5f, size * 0.8f, size), skin.Tint, _rng);
        _fine = false;
    }

    /// <summary>Tek bir yıkıntı parçası: çoğu kırık taş, bir kısmı bütün tuğla.</summary>
    private void Debris(Vector3 position, float size)
    {
        if (size > 0.07f && _rng.Randf() < 0.22f)
            Box(position + Vector3.Up * 0.03f, new Vector3(_rng.RandfRange(0.14f, 0.23f), 0.075f, 0.11f), BrickBit(_rng.RandfRange(0.7f, 1.1f)), _rng.RandfRange(0f, 180f), _rng.RandfRange(-14f, 14f), false);
        else Shard(position, size, DebrisSkin());
    }

    private void Planks(Vector3 center, float radius, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = _rng.Randf() * Mathf.Tau, r = Mathf.Sqrt(_rng.Randf()) * radius;
            Plank(center + new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r));
        }
    }

    /// <summary>Yerde yatan kırık tahta; bir kısmı yanmış.</summary>
    private void Plank(Vector3 position)
    {
        float yaw = _rng.RandfRange(0f, 360f), length = _rng.RandfRange(0.3f, 1.3f), width = _rng.RandfRange(0.06f, 0.17f), tilt = _rng.RandfRange(-3f, 3f);
        Skin skin = Shade(Surfaces.Wood, _rng.Randf() < 0.35f ? 0.22f : _rng.RandfRange(0.55f, 1.05f));
        Box(position + Vector3.Up * 0.025f, new Vector3(width, 0.03f, length), skin, yaw, tilt, false);
        var turn = new Basis(Vector3.Up, Mathf.DegToRad(yaw)); // Kırık ucundaki kıymıklar
        for (int i = 0; i < 2; i++)
            Box(position + Vector3.Up * 0.025f + turn * new Vector3((i - 0.5f) * width * 0.55f, 0f, length * 0.5f + 0.03f), new Vector3(width * 0.3f, 0.022f, _rng.RandfRange(0.06f, 0.22f)), skin, yaw + _rng.RandfRange(-8f, 8f), tilt, false);
    }

    // ---------------------------------------------------------------- Sokak eşyaları

    /// <summary>Çakılmış tahtalardan sandık; arasından karanlık içi görünür.</summary>
    private void Crate(Vector3 position, float size, float yaw = 0f)
    {
        var turn = new Basis(Vector3.Up, Mathf.DegToRad(yaw));
        Vector3 center = position + Vector3.Up * size * 0.5f;
        float h = size * 0.5f, tone = _rng.RandfRange(0.6f, 0.95f);
        Collide(new Transform3D(turn, center), Vector3.One * (size - 0.03f));
        Box(center, Vector3.One * (size - 0.11f), Shade(Surfaces.Wood, 0.16f), yaw, collide: false);
        int boards = Mathf.Max(3, Mathf.RoundToInt(size / 0.2f));
        float board = (size - 0.06f) / boards;
        void Part(Vector3 c, Vector3 s) => Box(center + turn * c, s, Shade(Surfaces.Wood, tone * _rng.RandfRange(0.8f, 1.15f)), yaw, collide: false);
        for (int i = 0; i < boards; i++)
        {
            float o = -h + 0.03f + (i + 0.5f) * board, w = board - 0.014f;
            foreach (float s in new[] { -1f, 1f })
            {
                Part(new Vector3(0f, o, s * (h - 0.045f)), new Vector3(size - 0.07f, w, 0.025f));
                Part(new Vector3(s * (h - 0.045f), o, 0f), new Vector3(0.025f, w, size - 0.07f));
            }
            Part(new Vector3(o, h - 0.03f, 0f), new Vector3(w, 0.03f, size - 0.04f));
        }
        foreach (float a in new[] { -1f, 1f })
        foreach (float b in new[] { -1f, 1f })
        {
            Part(new Vector3(a * (h - 0.035f), 0f, b * (h - 0.035f)), new Vector3(0.085f, size - 0.02f, 0.085f));
            Part(new Vector3(0f, a * (h - 0.05f), b * (h - 0.02f)), new Vector3(size - 0.15f, 0.09f, 0.04f));
            Part(new Vector3(a * (h - 0.02f), b * (h - 0.05f), 0f), new Vector3(0.04f, 0.09f, size - 0.15f));
        }
    }

    private void Tyres(Vector3 position)
    {
        for (int i = 0; i < 4; i++)
        {
            var basis = new Basis(Vector3.Up, _rng.Randf() * Mathf.Tau) * new Basis(Vector3.Right, Mathf.Pi / 2f);
            Vector3 at = position + new Vector3(_rng.RandfRange(-0.05f, 0.05f), 0.085f + i * 0.165f, _rng.RandfRange(-0.05f, 0.05f));
            if (i == 3) { basis = new Basis(Vector3.Up, 0.6f) * new Basis(Vector3.Right, 0.25f); at = position + new Vector3(0.62f, 0.29f, 0.1f); }
            foreach ((Mesh mesh, Transform3D local) in Parts("old_tyre")) Copy(mesh, new Transform3D(basis, at) * local);
        }
        Collide(new Transform3D(Basis.Identity, position + Vector3.Up * 0.25f), new Vector3(0.55f, 0.5f, 0.55f));
    }

    /// <summary>Uzakta yükselen kalın, kara duman sütunu.</summary>
    private void Smoke(Vector3 position, float size)
    {
        if (DisplayServer.GetName() == "headless") return;
        AddChild(new CpuParticles3D
        {
            Position = At(position), Amount = 90, Lifetime = 20f, Preprocess = 20f, LocalCoords = false,
            Mesh = new QuadMesh { Size = Vector2.One * 9f * size, Material = Horizon.PuffMaterial() },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = 1.6f * size,
            Direction = new Vector3(0.32f, 1f, 0.1f), Spread = 7f, Gravity = new Vector3(0.05f, 0f, 0.02f) * size,
            InitialVelocityMin = 1.7f * size, InitialVelocityMax = 2.5f * size, ScaleAmountMin = 0.8f, ScaleAmountMax = 1.25f,
            ScaleAmountCurve = Horizon.Ramp((0f, 0.55f), (0.35f, 1.2f), (1f, 2.9f)),
            AngleMin = 0f, AngleMax = 360f, AngularVelocityMin = -7f, AngularVelocityMax = 7f,
            ColorRamp = Horizon.Fade((0f, new Color(0.05f, 0.04f, 0.035f, 0f)), (0.05f, new Color(0.075f, 0.062f, 0.052f, 0.95f)), (0.4f, new Color(0.17f, 0.145f, 0.12f, 0.75f)), (1f, new Color(0.46f, 0.40f, 0.33f, 0f))),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityAabb = new Aabb(new Vector3(-45f, -5f, -45f) * size, new Vector3(90f, 75f, 90f) * size),
        });
    }

    // ---------------------------------------------------------------- Hazır modeller

    private List<(Mesh Mesh, Transform3D At)> Parts(string name)
    {
        if (_models.TryGetValue(name, out var parts)) return parts;
        parts = [];
        var scene = GD.Load<PackedScene>($"res://Varliklar/model/{name}/{name}.gltf").Instantiate<Node3D>();
        foreach (MeshInstance3D m in scene.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>())
        {
            Transform3D at = m.Transform;
            for (Node? up = m.GetParent(); up is Node3D parent; up = parent.GetParent()) at = parent.Transform * at;
            parts.Add((m.Mesh, at));
        }
        scene.Free();
        return _models[name] = parts;
    }

    /// <summary>Hazır modelin bir kopyası; aynı bölgedeki kopyalar tek seferde çizilir.</summary>
    private void Copy(Mesh mesh, Transform3D local)
    {
        Transform3D world = _side * local;
        var key = (mesh, Mathf.FloorToInt(world.Origin.X / Cell), Mathf.FloorToInt(world.Origin.Z / Cell));
        if (!_copies.TryGetValue(key, out var places)) _copies[key] = places = [];
        places.Add(world);
    }

    private void Model(string name, Vector3 position, float yaw, Vector3? collider)
    {
        var at = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(yaw)), position);
        foreach ((Mesh mesh, Transform3D local) in Parts(name)) Copy(mesh, at * local);
        if (collider is { } size) Collide(at * new Transform3D(Basis.Identity, Vector3.Up * size.Y * 0.5f), size);
    }
}

/// <summary>
/// Haritanın havası: uçuşan toz ve kül, sınırın çok dışında arada bir patlayan top mermileri.
/// Yalnızca görüntüdür; ağla, hasarla ve harita kurulumuyla ilgisi yoktur.
/// </summary>
public partial class Horizon : Node3D
{
    private CpuParticles3D _fire = null!, _cloud = null!;
    private float _wait = 5f;

    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        AddChild(Motes(420, 0.028f, new Color(0.95f, 0.84f, 0.66f, 0.55f), new Vector3(0.5f, -0.05f, 0.2f))); // Güneşte parlayan toz
        AddChild(Motes(160, 0.03f, new Color(0.10f, 0.09f, 0.08f, 0.85f), new Vector3(0.7f, -0.35f, 0.3f))); // Dökülen kül
        AddChild(_fire = Burst(26, 1.1f, 7f, 9f, -2f, Fade((0f, new Color(1.9f, 1.35f, 0.7f, 1f)), (0.35f, new Color(1.5f, 0.55f, 0.14f, 0.9f)), (1f, new Color(0.2f, 0.1f, 0.05f, 0f)))));
        AddChild(_cloud = Burst(46, 9f, 9f, 5f, 0.55f, Fade((0f, new Color(0.30f, 0.22f, 0.15f, 0f)), (0.08f, new Color(0.26f, 0.21f, 0.16f, 0.95f)), (0.5f, new Color(0.42f, 0.36f, 0.29f, 0.6f)), (1f, new Color(0.6f, 0.53f, 0.44f, 0f)))));
    }

    public override void _Process(double delta)
    {
        if ((_wait -= (float)delta) > 0f) return;
        _wait = (float)GD.RandRange(9.0, 21.0);
        float angle = GD.Randf() * Mathf.Tau, reach = (float)GD.RandRange(84.0, 125.0);
        _fire.Position = _cloud.Position = new Vector3(Mathf.Cos(angle) * reach, (float)GD.RandRange(5.0, 12.0), Mathf.Sin(angle) * reach);
        _fire.Restart();
        _cloud.Restart();
    }

    private static CpuParticles3D Burst(int amount, float life, float size, float speed, float lift, Gradient colors) => new()
    {
        Amount = amount, Lifetime = life, OneShot = true, Explosiveness = 0.92f, Emitting = false, LocalCoords = false,
        Mesh = new QuadMesh { Size = Vector2.One * size, Material = PuffMaterial() },
        EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = 2.2f,
        Direction = Vector3.Up, Spread = 60f, InitialVelocityMin = speed * 0.25f, InitialVelocityMax = speed, DampingMin = speed * 0.25f, DampingMax = speed * 0.5f,
        Gravity = new Vector3(0.15f, lift, 0f), AngleMin = 0f, AngleMax = 360f, ScaleAmountMin = 0.6f, ScaleAmountMax = 1.2f,
        ScaleAmountCurve = Ramp((0f, 0.35f), (0.2f, 1.1f), (1f, 2.4f)), ColorRamp = colors, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };

    private static CpuParticles3D Motes(int amount, float size, Color color, Vector3 drift) => new()
    {
        Position = new Vector3(0f, 5f, 0f), Amount = amount, Lifetime = 9f, Preprocess = 9f, LocalCoords = false,
        Mesh = new QuadMesh
        {
            Size = Vector2.One * size,
            Material = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, VertexColorUseAsAlbedo = true,
            },
        },
        EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(TownMap.HalfX, 5.5f, TownMap.HalfZ),
        Direction = drift.Normalized(), Spread = 40f, InitialVelocityMin = drift.Length() * 0.4f, InitialVelocityMax = drift.Length() * 1.3f, Gravity = Vector3.Zero,
        AngleMin = 0f, AngleMax = 360f, AngularVelocityMin = -90f, AngularVelocityMax = 90f, ScaleAmountMin = 0.4f, ScaleAmountMax = 1.3f,
        ColorRamp = Fade((0f, color with { A = 0f }), (0.2f, color), (0.8f, color), (1f, color with { A = 0f })), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        VisibilityAabb = new Aabb(new Vector3(-60f, -12f, -45f), new Vector3(120f, 30f, 90f)),
    };

    public static StandardMaterial3D PuffMaterial() => new()
    {
        AlbedoTexture = Surfaces.Puff, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, VertexColorUseAsAlbedo = true, DisableFog = true,
    };

    public static Curve Ramp(params (float At, float Value)[] points)
    {
        var curve = new Curve { MaxValue = 4f };
        foreach ((float at, float value) in points) curve.AddPoint(new Vector2(at, value));
        return curve;
    }

    public static Gradient Fade(params (float At, Color Color)[] points) =>
        new() { Offsets = points.Select(p => p.At).ToArray(), Colors = points.Select(p => p.Color).ToArray() };
}
