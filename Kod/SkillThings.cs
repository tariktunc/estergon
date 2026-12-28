using System;
using System.Collections.Generic;
using Godot;

namespace Estergon;

/// <summary>
/// Yetenek görüntülerinin ortak havuzları: kalkan levhası 32, halka 24, yer dairesi 4, köpük 4, semaver 4. Hepsi maç kurulurken açılır, sonra
/// düğüm eklenmez. Ring herkese açıktır; yerdeki nesnelerin görüntüsü Match.ObjectPlaced ve ObjectOver ile gelir gider, nesne türü başına
/// Place içinde bir satırdır.
/// </summary>
public partial class SkillEffects
{
    private const int PlateCount = 32, RingCount = 24, GroundCount = 4, Lumps = 24;
    private const float FoamFlight = 0.45f, Fade = 0.5f, PulseEvery = 2f;

    private struct RingMark { public MeshInstance3D Node; public StandardMaterial3D Look; public float Age, Time, From, To, Strong; }

    /// <summary>Yerdeki nesnenin görüntüsü. Left: kalktıktan sonra sönmesine kalan süre.</summary>
    private sealed class Prop
    {
        public Node3D Node = null!;
        public SkillObject? Of;
        public float Left, Pulse;
        public CpuParticles3D? Steam;
        public MultiMesh? Many;
        public readonly Transform3D[] Spots = new Transform3D[Lumps + 1];
        public bool Settled;
    }

    private readonly MeshInstance3D[] _plates = new MeshInstance3D[PlateCount];
    private readonly RingMark[] _rings = new RingMark[RingCount];
    private readonly (MeshInstance3D Node, StandardMaterial3D Look, SkillObject? Of)[] _circles = new (MeshInstance3D, StandardMaterial3D, SkillObject?)[GroundCount];
    private readonly Prop[] _foams = new Prop[GroundCount], _teas = new Prop[GroundCount];
    private int _ring;

    /// <summary>Test ölçümü: görünen levha, köpük ve semaver sayısı.</summary>
    public int Plates { get; private set; }
    public int Foams => Array.FindAll(_foams, p => p.Of is not null).Length;
    public int Teas => Array.FindAll(_teas, p => p.Of is not null).Length;

    private void BuildThings()
    {
        var steel = new StandardMaterial3D { AlbedoColor = new Color("4f7f9f"), Metallic = 0.5f, Roughness = 0.38f, EmissionEnabled = true, Emission = new Color("2f7fb8"), EmissionEnergyMultiplier = 0.3f };
        Mesh plate = PlateMesh();
        for (int i = 0; i < PlateCount; i++) AddChild(_plates[i] = Hidden(plate, steel));
        Mesh thin = Annulus(0.90f), edge = Annulus(0.972f);
        for (int i = 0; i < RingCount; i++) 
        {
            StandardMaterial3D look = Flat();
            AddChild((_rings[i] = new RingMark { Look = look, Node = Hidden(thin, look) }).Node);
        }
        for (int i = 0; i < GroundCount; i++)
        {
            StandardMaterial3D look = Flat();
            AddChild((_circles[i] = (Hidden(edge, look), look, null)).Node);
        }

        var foam = new StandardMaterial3D { AlbedoColor = Colors.White, VertexColorUseAsAlbedo = true, Roughness = 0.95f, EmissionEnabled = true, Emission = new Color("c9dbe6"), EmissionEnergyMultiplier = 0.18f };
        var lump = new SphereMesh { Radius = 1f, Height = 2f, RadialSegments = 14, Rings = 7, Material = foam };
        for (int i = 0; i < GroundCount; i++)
        {
            var many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = lump, InstanceCount = Lumps + 1 };
            var node = new MultiMeshInstance3D { Multimesh = many, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-20f, -16f, -20f), new Vector3(40f, 32f, 40f)) };
            AddChild(node);
            _foams[i] = new Prop { Node = node, Many = many };
        }

        Mesh tea = TeaMesh();
        var fog = new Gradient();
        fog.SetColor(0, new Color(1f, 1f, 1f, 0.55f));
        fog.SetColor(1, new Color(1f, 1f, 1f, 0f));
        var grow = new Curve();
        grow.AddPoint(new Vector2(0f, 0.35f));
        grow.AddPoint(new Vector2(1f, 1f));
        var puff = new QuadMesh
        {
            Size = Vector2.One * 0.55f,
            Material = new StandardMaterial3D
            {
                AlbedoTexture = Surfaces.Puff, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, VertexColorUseAsAlbedo = true,
            },
        };
        for (int i = 0; i < GroundCount; i++)
        {
            var node = new Node3D { Visible = false };
            node.AddChild(new MeshInstance3D { Mesh = tea });
            var steam = new CpuParticles3D
            {
                Amount = 10, Lifetime = 1.7f, Emitting = false, LocalCoords = false, Mesh = puff, Direction = Vector3.Up, Spread = 14f, Gravity = new Vector3(0f, 0.25f, 0f), InitialVelocityMin = 0.5f,
                InitialVelocityMax = 0.8f, ColorRamp = fog, ScaleAmountCurve = grow, Position = Vector3.Up * 1.0f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            node.AddChild(steam);
            AddChild(node);
            _teas[i] = new Prop { Node = node, Steam = steam };
        }
        BuildMarks();
        _match.ObjectPlaced += Place;
        _match.ObjectOver += Lift;
    }

    public override void _ExitTree()
    {
        _match.ObjectPlaced -= Place;
        _match.ObjectOver -= Lift;
        _match.SeenShown -= ShowSeen;
    }

    private static MeshInstance3D Hidden(Mesh mesh, Material look) => new() { Mesh = mesh, MaterialOverride = look, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };

    private static StandardMaterial3D Flat() => new()
    {
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
    };

    // ---------------------------------------------------------------- Halka

    /// <summary>Yerde açılan (ya da kapanan) halka: from metreden to metreye time saniyede. Hepsi doluysa en eskisi alınır.</summary>
    public void Ring(Vector3 at, float from, float to, float time, Color color, float strong = 0.7f)
    {
        ref RingMark ring = ref _rings[_ring = (_ring + 1) % RingCount];
        (ring.Age, ring.Time, ring.From, ring.To, ring.Strong) = (0f, time, from, to, strong);
        ring.Look.AlbedoColor = color with { A = strong };
        ring.Node.Position = at + Vector3.Up * 0.12f;
        ring.Node.Scale = new Vector3(from, 1f, from);
        ring.Node.Visible = true;
    }

    /// <summary>Bu ekrandaki oyuncunun gözünde: onun tarafı yeşil, karşı taraf kırmızı.</summary>
    private Color Tone(SkillObject thing) => Sided(_match.LocalSoldier is not { } me || _match.Ours(thing, me));
    private static Color Sided(bool ours) => ours ? new Color("9be8a0") : new Color("ff7a62");

    /// <summary>Yeteneğin başlangıcındaki halka: düdüğün ve KALE'nin ulaştığı yer.</summary>
    private void Announce(SkillEvent e)
    {
        AnnounceMarks(e, Sided(_match.LocalSoldier is not { } self || !_match.Hostile(self, e.Soldier)));
        if (e.Age > 0.5f) return;
        Color color = _match.LocalSoldier is { } me && _match.Hostile(me, e.Soldier) ? Sided(false) : e.Skill.Kind == SkillKind.Kale ? new Color("9fd8ff") : Palette.Accent;
        if (e.Skill.Kind == SkillKind.Duduk) Ring(e.Soldier.GlobalPosition, 0.6f, SkillTable.Duduk.Reach, 0.55f, color);
        if (e.Skill.Kind == SkillKind.Kale) Ring(e.Soldier.GlobalPosition, SkillTable.Kale.Reach, 0.6f, SkillTable.Windup, color); // Hazırlık: halka ona toplanır.
    }

    // ---------------------------------------------------------------- Yerdeki nesneler

    private void Place(SkillObject thing)
    {
        switch (thing.Kind)
        {
            case SkillKind.Kopuk: Pour(thing); break;
            case SkillKind.Semaver: Serve(thing); break;
            case SkillKind.Cingirak or SkillKind.Yanki: Drop(thing); break;
        }
    }

    private static Prop Free(Prop[] pool)
    {
        Prop best = pool[0];
        foreach (Prop prop in pool)
        {
            if (prop.Of is null && prop.Left <= 0f) return prop;
            if (best.Of is not null && prop.Of is null) best = prop;
        }
        return best;
    }

    private void Lift(SkillObject thing, bool broken)
    {
        LiftSmall(thing, broken);
        foreach (Prop prop in _foams) if (prop.Of == thing) (prop.Of, prop.Left) = (null, Fade);
        foreach (Prop prop in _teas)
        {
            if (prop.Of != thing) continue;
            (prop.Of, prop.Left) = (null, broken ? 0.12f : Fade);
            prop.Steam!.Emitting = false;
            if (broken) Ring(thing.Place, 0.3f, 1.8f, 0.35f, new Color("fff2d8"), 0.9f);
        }
        for (int i = 0; i < GroundCount; i++)
        {
            if (_circles[i].Of != thing) continue;
            _circles[i].Of = null;
            _circles[i].Node.Visible = false;
        }
    }

    private void Serve(SkillObject thing)
    {
        Prop prop = Free(_teas);
        (prop.Of, prop.Left, prop.Pulse) = (thing, 0f, 0f);
        prop.Node.Transform = new Transform3D(new Basis(Vector3.Up, thing.Yaw + Mathf.Pi), thing.Place);
        prop.Node.Visible = prop.Steam!.Emitting = true;
        for (int i = 0; i < GroundCount; i++)
        {
            if (_circles[i].Of is not null) continue;
            _circles[i].Of = thing;
            _circles[i].Look.AlbedoColor = Tone(thing) with { A = 0.8f };
            _circles[i].Node.Position = thing.Place + Vector3.Up * 0.08f;
            _circles[i].Node.Scale = new Vector3(thing.Shape.Reach, 1f, thing.Shape.Reach);
            _circles[i].Node.Visible = true;
            break;
        }
    }

    /// <summary>Topaklar alana sarmal dağılır, duvarı geçmez, zemine oturur; ilk an atandan uçarak gelir.</summary>
    private void Pour(SkillObject thing)
    {
        Prop prop = Free(_foams);
        (prop.Of, prop.Left, prop.Settled) = (thing, 0f, false);
        var random = new Random(thing.Id);
        float Roll(float from, float to) => from + (to - from) * (float)random.NextDouble();
        bool ours = _match.LocalSoldier is not { } me || _match.Ours(thing, me);
        Color shade = ours ? new Color("eef7ff") : new Color("ffe6da"); // Rakibinki hafif sıcak tonda
        float least = thing.Shape.Reach;
        foreach (float far in thing.Edge) least = Mathf.Min(least, far);
        prop.Spots[Lumps] = new Transform3D(Basis.FromScale(new Vector3(least, 0.07f, least)), thing.Place);
        prop.Many!.SetInstanceColor(Lumps, shade);
        for (int i = 0; i < Lumps; i++)
        {
            float turn = i * 2.39996f, wide = Roll(0.62f, 0.92f);
            int at = (int)(Mathf.PosMod(turn / Mathf.Tau, 1f) * SkillObject.Rays);
            float edge = Mathf.Min(thing.Edge[at], thing.Edge[(at + 1) % SkillObject.Rays]) - wide * 0.8f;
            float far = Mathf.Max(0f, Mathf.Min(Mathf.Sqrt((i + 0.5f) / Lumps) * thing.Shape.Reach, edge));
            Vector3 spot = thing.Place + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * far;
            bool floor = _match.Grenades.Trace(spot + Vector3.Up * 0.7f, spot + Vector3.Down * 1.2f, out Vector3 ground, out _);
            Basis size = Basis.FromScale(floor ? new Vector3(wide, Roll(0.28f, 0.5f), wide * Roll(0.85f, 1.1f)) : Vector3.One * 0.001f);
            prop.Spots[i] = new Transform3D(new Basis(Vector3.Up, Roll(0f, 6f)) * size, floor ? ground : spot);
            prop.Many.SetInstanceColor(i, shade.Darkened(Roll(0f, 0.07f)));
        }
        prop.Node.Transform = Transform3D.Identity;
        prop.Node.Visible = true;
        Fly(prop, thing);
    }

    private static void Fly(Prop prop, SkillObject thing)
    {
        Vector3 from = thing.Owner.ChestPosition;
        bool flies = thing.Owner.Alive && from.DistanceTo(thing.Place) < SkillTable.Kopuk.Reach + 6f;
        for (int i = 0; i <= Lumps; i++)
        {
            Transform3D spot = prop.Spots[i];
            float t = Mathf.Clamp((thing.Age - i * 0.006f) / (FoamFlight - Lumps * 0.006f), 0f, 1f);
            if (i == Lumps) t = Mathf.Clamp((thing.Age - 0.25f) / 0.2f, 0f, 1f);
            if (t < 1f)
            {
                float air = Mathf.Min(1f, t * 1.6f), size = Mathf.Lerp(0.12f, 1f, Mathf.Max(0f, t * 1.6f - 0.6f)); // Uçar, değdiği yerde kabarır.
                Vector3 at = flies && i < Lumps ? from.Lerp(spot.Origin, air) + Vector3.Up * Mathf.Sin(air * Mathf.Pi) * 0.5f : spot.Origin;
                spot = new Transform3D(spot.Basis.Scaled(Vector3.One * size), at);
            }
            prop.Many!.SetInstanceTransform(i, spot);
        }
        prop.Settled = thing.Age >= FoamFlight;
    }

    private void StepThings(float dt)
    {
        for (int i = 0; i < RingCount; i++)
        {
            ref RingMark ring = ref _rings[i];
            if (!ring.Node.Visible) continue;
            ring.Age += dt;
            float t = ring.Age / ring.Time, size = Mathf.Lerp(ring.From, ring.To, 1f - (1f - Mathf.Min(t, 1f)) * (1f - Mathf.Min(t, 1f)));
            ring.Node.Visible = t < 1f;
            ring.Node.Scale = new Vector3(size, 1f, size);
            ring.Look.AlbedoColor = ring.Look.AlbedoColor with { A = ring.Strong * (1f - Mathf.Clamp(t, 0f, 1f)) };
        }
        foreach (Prop prop in _foams)
        {
            if (prop.Of is { } thing) { if (!prop.Settled) Fly(prop, thing); }
            else if (prop.Left > 0f) Sink(prop, dt);
        }
        foreach (Prop prop in _teas)
        {
            if (prop.Of is { } thing)
            {
                if ((prop.Pulse -= dt) > 0f) continue;
                prop.Pulse = PulseEvery;
                Ring(thing.Place, 0.5f, thing.Shape.Reach, 0.9f, Tone(thing), 0.35f);
            }
            else if (prop.Left > 0f) Sink(prop, dt);
        }
        StepMarks(dt);
        Shield();
    }

    /// <summary>Kalkan nesne yere çöker.</summary>
    private static void Sink(Prop prop, float dt)
    {
        prop.Left -= dt;
        prop.Node.Visible = prop.Left > 0f;
        prop.Node.Position += Vector3.Down * dt * (prop.Many is null ? 1.2f : 1f);
    }

    // ---------------------------------------------------------------- Kalkan levhaları

    /// <summary>Kalkanlı askerin iki omzunda levha; TUNGA'nın KALE'sinde göğsünde ve sırtında da. Kalkan kırılınca aynı karede kaybolur.</summary>
    private void Shield()
    {
        int next = 0;
        foreach (Soldier soldier in _match.Soldiers)
        {
            if (soldier.IsLocal || !soldier.Alive || !soldier.Skill.Shielded) continue;
            int count = soldier.Skill.Kit.Who == CharacterKind.Tunga && soldier.Skill.Active(SkillSlot.Power) ? 4 : 2;
            for (int i = 0; i < count && next < PlateCount; i++)
            {
                _plates[next].GlobalTransform = soldier.Model.PlateAt(i);
                _plates[next++].Visible = true;
            }
        }
        for (int i = next; i < Plates; i++) _plates[i].Visible = false;
        Plates = next;
    }

    // ---------------------------------------------------------------- Biçimler

    /// <summary>Yerde yatan, dış yarıçapı 1 m olan halka.</summary>
    private static ArrayMesh Annulus(float inner)
    {
        const int parts = 64;
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetNormal(Vector3.Up);
        for (int i = 0; i < parts; i++)
        {
            Vector3 At(int k, float far) => new(Mathf.Cos(k * Mathf.Tau / parts) * far, 0f, Mathf.Sin(k * Mathf.Tau / parts) * far);
            foreach (Vector3 v in new[] { At(i, inner), At(i, 1f), At(i + 1, 1f), At(i, inner), At(i + 1, 1f), At(i + 1, inner) }) tool.AddVertex(v);
        }
        return tool.Commit();
    }

    /// <summary>Omza oturan kavisli levha: +X dışarı, Y yukarı, Z boyunca uzanır.</summary>
    private static ArrayMesh PlateMesh()
    {
        const int parts = 8;
        const float inner = 0.112f, outer = 0.130f, half = 0.105f;
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        Vector3 At(int k, float far, float z)
        {
            float turn = Mathf.Lerp(-0.45f, 1.45f, k / (float)parts), narrow = 1f - 0.35f * Mathf.Abs(k / (float)parts - 0.6f);
            return new Vector3(Mathf.Cos(turn) * far, Mathf.Sin(turn) * far, z * narrow);
        }
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 normal = (c - a).Cross(b - a).Normalized();
            foreach (Vector3 v in new[] { a, b, c, a, c, d }) { tool.SetNormal(normal); tool.AddVertex(v); }
        }
        for (int i = 0; i < parts; i++)
        {
            Quad(At(i, outer, half), At(i + 1, outer, half), At(i + 1, outer, -half), At(i, outer, -half));
            Quad(At(i, inner, -half), At(i + 1, inner, -half), At(i + 1, inner, half), At(i, inner, half));
            Quad(At(i, inner, half), At(i + 1, inner, half), At(i + 1, outer, half), At(i, outer, half));
            Quad(At(i, outer, -half), At(i + 1, outer, -half), At(i + 1, inner, -half), At(i, inner, -half));
        }
        Quad(At(0, inner, -half), At(0, inner, half), At(0, outer, half), At(0, outer, -half));
        Quad(At(parts, outer, -half), At(parts, outer, half), At(parts, inner, half), At(parts, inner, -half));
        return tool.Commit();
    }

    /// <summary>Semaver: pirinç gövde, üstünde porselen demlik, Nermin Usta'nın bakır yaması. Musluğu +Z'ye bakar; boyu 1,05 m.</summary>
    private static ArrayMesh TeaMesh()
    {
        var mesh = new ArrayMesh();
        void Part(Color color, float metal, float rough, params (Mesh Shape, Transform3D At)[] shapes)
        {
            var tool = new SurfaceTool();
            tool.Begin(Mesh.PrimitiveType.Triangles);
            foreach ((Mesh shape, Transform3D at) in shapes) tool.AppendFrom(shape, 0, at);
            tool.SetMaterial(new StandardMaterial3D { AlbedoColor = color, Metallic = metal, Roughness = rough });
            tool.Commit(mesh);
        }
        static CylinderMesh Tube(float low, float high, float tall) => new() { BottomRadius = low, TopRadius = high, Height = tall, RadialSegments = 24, Rings = 0 };
        static Transform3D Up(float y) => new(Basis.Identity, new Vector3(0f, y, 0f));
        static Transform3D Put(float x, float y, float z, float turnX, float turnZ = 0f) => new(Basis.FromEuler(new Vector3(turnX, 0f, turnZ)), new Vector3(x, y, z));
        var ear = new TorusMesh { InnerRadius = 0.045f, OuterRadius = 0.068f, Rings = 16, RingSegments = 8 };
        Part(new Color("e0b04a"), 0.55f, 0.28f,
            (Tube(0.23f, 0.20f, 0.05f), Up(0.025f)), (Tube(0.09f, 0.08f, 0.12f), Up(0.10f)), (Tube(0.10f, 0.22f, 0.10f), Up(0.20f)), (Tube(0.22f, 0.26f, 0.28f), Up(0.39f)),
            (Tube(0.26f, 0.15f, 0.10f), Up(0.58f)), (Tube(0.18f, 0.18f, 0.025f), Up(0.64f)), (Tube(0.10f, 0.12f, 0.08f), Up(0.69f)),
            (ear, Put(0.29f, 0.45f, 0f, Mathf.Pi / 2f)), (ear, Put(-0.29f, 0.45f, 0f, Mathf.Pi / 2f)),
            (Tube(0.022f, 0.022f, 0.15f), Put(0f, 0.31f, 0.29f, Mathf.Pi / 2f)), (Tube(0.018f, 0.018f, 0.07f), Up(0.28f) with { Origin = new Vector3(0f, 0.28f, 0.36f) }), (new BoxMesh { Size = new Vector3(0.10f, 0.016f, 0.016f) }, Up(0.35f) with { Origin = new Vector3(0f, 0.35f, 0.32f) }));
        Part(new Color("f4f1e8"), 0f, 0.25f,
            (new SphereMesh { Radius = 0.135f, Height = 0.21f, RadialSegments = 24, Rings = 10 }, Up(0.83f)), (Tube(0.075f, 0.055f, 0.03f), Up(0.935f)), (new SphereMesh { Radius = 0.024f, Height = 0.048f, RadialSegments = 12, Rings = 6 }, Up(0.97f)),
            (Tube(0.026f, 0.014f, 0.15f), Put(0f, 0.87f, 0.17f, 0.75f)), (new TorusMesh { InnerRadius = 0.05f, OuterRadius = 0.07f, Rings = 16, RingSegments = 8 }, Put(0f, 0.84f, -0.155f, 0f, Mathf.Pi / 2f)));
        Part(new Color("c46a3c"), 0.5f, 0.32f, (new BoxMesh { Size = new Vector3(0.13f, 0.11f, 0.014f) }, new Transform3D(new Basis(Vector3.Up, 0.7f) * new Basis(Vector3.Right, 0.14f), new Vector3(0.158f, 0.40f, 0.190f))));
        return mesh;
    }
}

public partial class SoldierModel
{
    private int[]? _shoulder;

    /// <summary>Kalkan levhasının yeri (dünyada): 0 ve 1 omuzlar, 2 göğüs, 3 sırt.</summary>
    public Transform3D PlateAt(int index)
    {
        _shoulder ??= [_rig.Bone("L UpperArm"), _rig.Bone("R UpperArm")];
        if (index < 2)
        {
            // Omuz kemiği: levhanın dışı, gövdenin ortasından o omuza doğru bakar.
            Vector3 at = _rig.Global(_shoulder[index]).Origin, other = _rig.Global(_shoulder[1 - index]).Origin, away = ((at - other) with { Y = 0f }).Normalized();
            return GlobalTransform * Flip * new Transform3D(new Basis(away, Vector3.Up, away.Cross(Vector3.Up)), at + new Vector3(0f, -0.035f, 0f) - away * 0.025f);
        }
        Transform3D chest = _rig.Global(_spine2);
        Vector3 way = index == 2 ? Vector3.Back : Vector3.Forward;
        return GlobalTransform * Flip * new Transform3D(new Basis(way, Vector3.Up, way.Cross(Vector3.Up)) * new Basis(Vector3.Back, -0.5f) * Basis.FromScale(new Vector3(1f, 1.15f, 1.35f)), chest.Origin + new Vector3(0f, -0.03f, 0f) + way * 0.085f);
    }
}
