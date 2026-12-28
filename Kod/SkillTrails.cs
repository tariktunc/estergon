using System.Collections.Generic;
using Godot;

namespace Estergon;

/// <summary>
/// TOYGAR'ın görüntüsü: belindeki iki itici hep hafif yanar, fırlayınca arkasında ışık izi kalır, KANAT'ta sırtında iki ışık kanadı açılır.
/// SESSİZ AYAK'ta iticiler mora döner: duyulmayan yine görünür. İzler maç kurulurken açılan havuzdandır; fırlama durum baytından okunur.
/// </summary>
public partial class SkillEffects
{
    private const int TrailCount = 8, TrailPoints = 48;
    private const float TrailLife = 0.7f, TrailAfter = 0.22f, TrailGap = 0.12f;

    private sealed class Trail
    {
        public required MeshInstance3D Node;
        public required ImmediateMesh Mesh;
        public Soldier? On;
        public float Follow; // İşaret kesildikten sonra izlenecek süre: başkasının yeri ekranda biraz geriden gelir.
        public readonly List<(Vector3 Place, float Age)> Points = new(TrailPoints);
    }

    private readonly Trail[] _trails = new Trail[TrailCount];
    private readonly Dictionary<Soldier, (MeshInstance3D Belt, MeshInstance3D Wings)> _jets = [];
    private StandardMaterial3D _jetCalm = null!, _jetHot = null!, _jetHush = null!;

    /// <summary>Test ölçümü: şu an görünen iz sayısı.</summary>
    public int Trails
    {
        get
        {
            int count = 0;
            foreach (Trail trail in _trails) if (trail.Points.Count > 1) count++;
            return count;
        }
    }

    private void BuildTrails()
    {
        static StandardMaterial3D Glow(Color color, float energy) => new() { AlbedoColor = color, EmissionEnabled = true, Emission = color, EmissionEnergyMultiplier = energy, Roughness = 0.5f };
        _jetCalm = Glow(new Color("4f9a80"), 0.7f);
        _jetHot = Glow(new Color("b8ffe2"), 4f);
        _jetHush = Glow(new Color("7a5cff"), 1.6f);
        var light = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, // Toplanan ışık aydınlık duvarda kaybolur; bu her zeminde görünür.
            CullMode = BaseMaterial3D.CullModeEnum.Disabled, VertexColorUseAsAlbedo = true,
        };
        for (int i = 0; i < TrailCount; i++)
        {
            var mesh = new ImmediateMesh();
            var node = new MeshInstance3D { Mesh = mesh, MaterialOverride = light, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            AddChild(node);
            _trails[i] = new Trail { Node = node, Mesh = mesh };
        }

        ArrayMesh belt = Belt(), wings = Wings();
        foreach (Soldier soldier in _match.Soldiers)
        {
            if (soldier.IsLocal) continue;
            MeshInstance3D Part(Mesh mesh, Material wear)
            {
                var part = new MeshInstance3D { Mesh = mesh, MaterialOverride = wear, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                AddChild(part);
                return part;
            }
            _jets[soldier] = (Part(belt, _jetCalm), Part(wings, light));
        }
    }

    /// <summary>İki küçük itici: belin arkasında, aşağı ve dışa bakan kısa şeritler.</summary>
    private static ArrayMesh Belt()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        var strip = new BoxMesh { Size = new Vector3(0.035f, 0.13f, 0.03f) * Soldier.Scale };
        for (int side = -1; side <= 1; side += 2)
            tool.AppendFrom(strip, 0, new Transform3D(new Basis(Vector3.Back, side * 0.32f), new Vector3(side * 0.095f, -0.31f, -0.172f) * Soldier.Scale));
        return tool.Commit();
    }

    /// <summary>Işıktan iki kanat: sırttan dışa ve yukarı uzanan üçer tüy; ucuna doğru söner.</summary>
    private static ArrayMesh Wings()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        Color root = new(0.60f, 1f, 0.86f, 0.95f), tip = new(0.12f, 0.80f, 0.62f, 0.15f);
        for (int side = -1; side <= 1; side += 2)
        for (int i = 0; i < 3; i++)
        {
            float rise = 0.42f - 0.34f * i, reach = 0.78f - 0.14f * i;
            Vector3 from = new(side * 0.07f, 0.06f - 0.07f * i, -0.19f), to = from + new Vector3(side * reach, rise, -0.22f);
            Vector3 wide = new(side * 0.05f, -0.15f, -0.01f);
            foreach ((Vector3 place, Color color) in new[] { (from, root), (to, tip), (from + wide, root) })
            {
                tool.SetColor(color);
                tool.AddVertex(place * Soldier.Scale);
            }
        }
        return tool.Commit();
    }

    private void StepTrails(float dt)
    {
        foreach (Soldier soldier in _match.Soldiers)
        {
            bool dash = soldier.Alive && soldier.Active && soldier.Skill.Dash;
            if (dash) Follow(soldier);
            if (!_jets.TryGetValue(soldier, out var jets)) continue;
            bool own = soldier.Alive && soldier.Active && soldier.Skill.Usable && soldier.Skill.Kit.Who == CharacterKind.Toygar;
            if (jets.Belt.Visible != own) jets.Belt.Visible = own;
            bool rising = own && _warming.ContainsKey(soldier), open = own && (rising || soldier.Skill.Active(SkillSlot.Power));
            if (jets.Wings.Visible != open) jets.Wings.Visible = open;
            if (!own) continue;
            jets.Belt.GlobalTransform = soldier.Model.Back;
            Material wear = dash || open ? _jetHot : soldier.Skill.Active(SkillSlot.Two) ? _jetHush : _jetCalm;
            if (jets.Belt.MaterialOverride != wear) jets.Belt.MaterialOverride = wear;
            if (!open) continue;
            float grown = rising && !soldier.Skill.Active(SkillSlot.Power) ? Mathf.Clamp(1f - _warming[soldier] / SkillTable.Windup, 0.15f, 1f) : 1f;
            jets.Wings.GlobalTransform = soldier.Model.Back.ScaledLocal(new Vector3(grown, grown, 1f));
        }
        foreach (Trail trail in _trails) Draw(trail, dt);
    }

    private void Follow(Soldier soldier)
    {
        Trail? free = null;
        foreach (Trail trail in _trails)
        {
            if (trail.On == soldier)
            {
                trail.Follow = TrailAfter;
                return;
            }
            if (free is null && trail.On is null && trail.Points.Count == 0) free = trail;
        }
        if (free is not null) (free.On, free.Follow) = (soldier, TrailAfter);
    }

    private void Draw(Trail trail, float dt)
    {
        if (trail.On is null && trail.Points.Count == 0) return;
        for (int i = 0; i < trail.Points.Count; i++) trail.Points[i] = (trail.Points[i].Place, trail.Points[i].Age + dt);
        trail.Points.RemoveAll(p => p.Age > TrailLife);
        if (trail.On is { } soldier)
        {
            Vector3 place = soldier.GetGlobalTransformInterpolated().Origin;
            bool far = trail.Points.Count > 0 && place.DistanceSquaredTo(trail.Points[^1].Place) > 9f; // Yeniden doğdu ya da yeri düzeltildi.
            if (!far && trail.Points.Count < TrailPoints && (trail.Points.Count == 0 || place.DistanceSquaredTo(trail.Points[^1].Place) > TrailGap * TrailGap)) trail.Points.Add((place, 0f));
            if ((trail.Follow -= dt) <= 0f || far || !soldier.Alive) trail.On = null;
        }
        trail.Mesh.ClearSurfaces();
        trail.Node.Visible = trail.Points.Count > 1;
        if (!trail.Node.Visible) return;

        trail.Mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        for (int i = 1; i < trail.Points.Count; i++)
        {
            (Vector3 a, float old) = trail.Points[i - 1];
            (Vector3 b, float fresh) = trail.Points[i];
            Vector3 aside = (b - a).Cross(Vector3.Up).Normalized() * 0.13f * Soldier.Scale;
            for (int side = -1; side <= 1; side += 2) // İticilerin iki parlak şeridi
            {
                Strip(a + aside * side, b + aside * side, 1.10f, 1.22f, old, fresh, 0.95f);
                Flat(a + aside * side, b + aside * side, aside * 0.35f, 1.16f, old, fresh, 0.8f);
            }
            Fade(a, b, 0.25f, old, fresh); // Gövdenin soluk izi; kenarlarına doğru söner.
            Fade(a, b, 1.75f, old, fresh);
        }
        trail.Mesh.SurfaceEnd();

        void Point(Vector3 place, float age, float strength)
        {
            float left = Mathf.Clamp(1f - age / TrailLife, 0f, 1f);
            trail.Mesh.SurfaceSetColor(new Color(0.16f + 0.60f * left * left, 0.92f, 0.70f + 0.16f * left, left * strength));
            trail.Mesh.SurfaceAddVertex(place);
        }
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float old, float fresh, float strength)
        {
            Point(a, old, strength); Point(b, fresh, strength); Point(c, fresh, strength);
            Point(a, old, strength); Point(c, fresh, strength); Point(d, old, strength);
        }
        void Strip(Vector3 a, Vector3 b, float low, float high, float old, float fresh, float strength) =>
            Quad(a + Vector3.Up * low, b + Vector3.Up * low, b + Vector3.Up * high, a + Vector3.Up * high, old, fresh, strength);
        void Fade(Vector3 a, Vector3 b, float edge, float old, float fresh)
        {
            Vector3 middle = Vector3.Up * 1.05f, end = Vector3.Up * edge;
            Point(a + middle, old, 0.3f); Point(b + middle, fresh, 0.3f); Point(b + end, fresh, 0f);
            Point(a + middle, old, 0.3f); Point(b + end, fresh, 0f); Point(a + end, old, 0f);
        }
        void Flat(Vector3 a, Vector3 b, Vector3 half, float high, float old, float fresh, float strength) =>
            Quad(a - half + Vector3.Up * high, b - half + Vector3.Up * high, b + half + Vector3.Up * high, a + half + Vector3.Up * high, old, fresh, strength);
    }
}

public partial class SoldierModel
{
    /// <summary>Sırtın ortası (dünyada; +Z öne). Yelek bu kemikle döner: kemerin iticileri de buna bağlıdır, koşarken gövdeye gömülmez.</summary>
    public Transform3D Back => At(_spine2);

    private Transform3D At(int bone)
    {
        // Kemiğin duruştan farkı kadar döner: koşarken kalça yatınca bele takılan parça gövdeye gömülmez.
        Transform3D body = GlobalTransform * Flip, now = _rig.Global(bone);
        return new Transform3D((body.Basis * now.Basis * _rig.GlobalRest(bone).Basis.Inverse()).Orthonormalized(), body * now.Origin);
    }
}

/// <summary>Kendi fırlayışında ekranın kenarından geçen kısa ışık çizgileri. Ortası boştur: nişanı ve yazıları örtmez.</summary>
public partial class DashStreaks : Control
{
    private Soldier _me = null!;
    private float _shown, _run;

    public void Setup(Soldier me) => _me = me;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Visible = false;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _shown = Mathf.MoveToward(_shown, _me.Alive && _me.Skill.Dash ? 1f : 0f, dt * (_me.Skill.Dash ? 16f : 5f));
        Visible = _shown > 0f;
        if (!Visible) return;
        _run += dt;
        QueueRedraw();
    }

    public override void _Draw()
    {
        Vector2 middle = Size * 0.5f;
        for (int i = 0; i < 26; i++)
        {
            Vector2 way = Vector2.FromAngle((i + 0.37f * Mathf.Sin(i * 5.1f)) * Mathf.Tau / 26f);
            float at = Mathf.PosMod(i * 0.618f + _run * 3.2f, 1f);
            Vector2 from = middle + way * middle * new Vector2(1f, 1.15f) * (0.78f + 0.34f * at), to = from + way * 70f;
            DrawLine(from, to, new Color(0.72f, 1f, 0.9f, 0.34f * _shown * (1f - at)), 2.5f, true);
        }
    }
}
