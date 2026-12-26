using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Godot;

namespace KasabaCephesi;

/// <summary>
/// ÖTÜKEN: Orta Asya tarzı çöl şehri. Yapılar, taş ve ahşap siperler, çarpışma kutuları ve pişmiş ışık Varliklar/otuken altında
/// hazır durur (Kaynak/otuken/kur.gd üretir); askerî siperler, bölgeler ve doğuş yerleri burada kurulur.
/// Güney yarısı kuzeyin aynadaki görüntüsüdür: mavi üs kuzeyde, kırmızı üs güneydedir. Üslerden üç yol çıkar: doğuda kapılı UZUN yol,
/// ortada çift kapılı ORTA ve ona bağlı, basamakla çıkılan KISA yol, batıda üstü kapalı TÜNEL. Üç bölge de orta çizgidedir.
/// Bu dosyada yerleşim ve çarpışma; TownDetails.cs ile TownProps.cs'te eşyalar, TownLight.cs'te ışık vardır.
/// </summary>
public partial class TownMap : Node3D
{
    public const float HalfX = 51f, HalfZ = 63f;
    private const string Folder = "res://Varliklar/otuken/";

    /// <summary>Üslerin ortası, silah değiştirilebilen yarıçapı ve doğan askerin baktığı yön (derece).</summary>
    private static readonly (Vector3 Center, float Radius, float Yaw)[] Bases = [(new(0f, 0f, -55f), 16f, 180f), (new(0f, 0f, 55f), 16f, 0f)];

    /// <summary>Kısa yolun yüksek kısmının yerden yüksekliği (Kaynak/otuken/kur.gd ile aynı).</summary>
    private const float Raised = 1.3f;

    private readonly RandomNumberGenerator _rng = new();
    private readonly Dictionary<(Material, int, int, bool), Batch> _batches = [];
    private readonly Dictionary<string, List<(Mesh Mesh, Transform3D At)>> _models = [];
    private readonly Dictionary<(Mesh, int, int), List<Transform3D>> _copies = [];
    private readonly List<Vector3>[] _spawns = [[], []];
    private StaticBody3D _body = null!;
    private Transform3D _side = Transform3D.Identity;
    private bool _south; // Haritanın öbür yarısı kuruluyor

    /// <summary>Şehrin görünüşü açık kaynak deposunda bulunmaz (README, "Depoda olmayan parçalar"); yokken şehir çarpışma kutularından düz çizilir.</summary>
    private static bool Dressed => ResourceLoader.Exists(Folder + "sehir.scn");

    public static IEnumerable<string> Files => Dressed ? [Folder + "sehir.scn", Folder + "carpisma.scn", Folder + "isik.lmbake"] : [Folder + "carpisma.scn"];
    public List<Vector3> HotSpots { get; } = [];
    /// <summary>Mini haritada çizilen siperler: merkez, yarı boyutlar, dönüş.</summary>
    public List<(Vector2 Center, Vector2 Half, float Angle, float Height)> Footprints { get; } = [];
    public Rid NavigationMap => GetWorld3D().NavigationMap;
    /// <summary>Yürünebilen yüzey; mini haritadaki sokaklar bundan çizilir.</summary>
    public NavigationMesh Walkable { get; private set; } = null!;
    public IReadOnlyList<Vector3> SpawnsOf(Team team) => _spawns[(int)team];
    public float SpawnYaw(Team team) => Mathf.DegToRad(Bases[(int)team].Yaw);
    /// <summary>Noktanın cephedeki yeri: 0 kendi üssü, 1 düşman üssü.</summary>
    public float Advance(Team team, Vector3 p)
    {
        float own = p.DistanceTo(Bases[(int)team].Center), other = p.DistanceTo(Bases[1 - (int)team].Center);
        return own / (own + other);
    }
    public bool AtBase(Team team, Vector3 p) => (p - Bases[(int)team].Center) with { Y = 0f } is var way && way.Length() < Bases[(int)team].Radius;

    /// <summary>Kapmaca bölgeleri orta çizgidedir, iki üsse de eşit uzaktır: A uzun yolun meydanı, B yazıtlı orta meydan, C tünelin ağzı.</summary>
    public Zone[] CreateZones()
    {
        Vector3[] around = [new(3.6f, 0f, 2.9f), new(-3.6f, 0f, 2.9f), new(-3.6f, 0f, -2.9f), new(3.6f, 0f, -2.9f)];
        Zone Make(int i, float x, float radius, float k) => new(i, Names.Zones[i], new Vector3(x, 0f, 0f), radius, [.. around.Select(p => new Vector3(x, 0f, 0f) + p * k)]);
        return [Make(0, 36f, 7f, 1f), Make(1, 0f, 7.5f, 1.25f), Make(2, -34.5f, 7f, 1f)];
    }

    public override void _Ready()
    {
        Surfaces.Build();
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; // Harita kımıldamaz.
        if (Dressed) AddChild(GD.Load<PackedScene>(Folder + "sehir.scn").Instantiate());
        _body = GD.Load<PackedScene>(Folder + "carpisma.scn").Instantiate<StaticBody3D>();
        _body.CollisionLayer = Layers.World;
        AddChild(_body);
        foreach (CollisionShape3D part in _body.GetChildren().Cast<CollisionShape3D>())
            if (part.Name.ToString().StartsWith("Siper")) Footprint(part.Transform, ((BoxShape3D)part.Shape).Size);
        AddChild(new TownLight { Name = "Isik" });
        if (Dressed) AddChild(new LightmapGI { LightData = GD.Load<LightmapGIData>(Folder + "isik.lmbake") }); // Sekmiş ışık; ağların yolu kardeş "Sehir" düğümüne göredir.
        else PlainCity();

        _rng.Seed = 20261226;
        foreach (bool south in (ReadOnlySpan<bool>)[false, true])
        {
            _south = south;
            Streets();
        }
        Middle();
        Spawns();
        Commit();
        BakeNavigation();
        if (DisplayServer.GetName() != "headless") AddChild(new Horizon { Name = "Ufuk" });
    }

    /// <summary>Şehrin görünüşü yokken duvarları ve siperleri çarpışma kutularıyla aynı yerde düz sıva olarak çizer.</summary>
    private void PlainCity()
    {
        foreach (CollisionShape3D part in _body.GetChildren().Cast<CollisionShape3D>())
        {
            Vector3 size = ((BoxShape3D)part.Shape).Size;
            Place(part.Transform, size, size.X > 100f ? Surfaces.Ground : Surfaces.Plaster, false);
        }
    }

    // ---------------------------------------------------------------- Yerleşim

    /// <summary>Kuzey yarısında verilen yerin ve yönün, kurulmakta olan yarıdaki karşılığı.</summary>
    private Vector3 At(float x, float z, float y = 0f) => new(x, y, _south ? -z : z);
    private float Yaw(float yaw) => _south ? 180f - yaw : yaw;
    private Vector3 At(Vector3 local) => _side * local;

    private void Block(float x, float z, float yaw) => Item("concrete_road_barrier", At(x, z), Yaw(yaw), new Vector3(1.95f, 0.98f, 0.55f), 2500);

    /// <summary>Kuzey yarısının askerî siperleri; güney yarısı için _south açıkken yeniden çağrılır.</summary>
    private void Streets()
    {
        // Üs ve iki yanındaki sokak
        BagWall(At(-6f, -51f), Yaw(4f), 3.4f);
        Wreck(At(24.6f, -55.4f), Yaw(4f), 0);
        Block(-24.4f, -52.6f, 84f);
        Crate(At(-34.2f, -47.8f), 1.05f, Yaw(8f));
        Block(40.4f, -48.8f, -10f);
        // Tünel ve batı meydanı
        Crate(At(-38.3f, -30.4f), 1.05f, Yaw(4f));
        Crate(At(-38.3f, -30.4f, 1.05f), 0.8f, Yaw(22f));
        BarrelGroup(At(-34.5f, -21.4f), Yaw(20f));
        Crate(At(-20.6f, -28.1f), 1.05f, Yaw(-7f));
        Block(-14.6f, -31.6f, 80f);
        BagWall(At(-35.6f, -10f), Yaw(3f), 2.8f);
        // Üst orta, orta kapının önü ve orta meydan
        BagWall(At(0.6f, -38.4f), Yaw(-8f), 2.8f);
        Crate(At(-1.9f, -16.6f), 1.05f, Yaw(10f));
        BagWall(At(-3.4f, -4.6f), Yaw(18f), 2.6f);
        Crate(At(10.9f, -4.6f), 1.05f, Yaw(9f));
        BarrelGroup(At(-10.5f, -12.8f), Yaw(60f));
        // Kısa yol
        Crate(At(15.8f, -28.4f, Raised), 1.05f, Yaw(-5f));
        // Uzun yol ve doğu meydanı
        Block(38.6f, -36.6f, 82f);
        Wreck(At(36f, -27.4f), Yaw(100f), 1);
        BagWall(At(35.4f, -14.4f), Yaw(4f), 2.8f);
        BagWall(At(36.4f, -6.9f), Yaw(-4f), 2.8f);
        Crate(At(43.9f, -8.6f), 1.05f, Yaw(-6f));
        Crate(At(43.9f, -8.6f, 1.05f), 0.8f, Yaw(20f));
        foreach ((float x, float z) in (ReadOnlySpan<(float, float)>)
        [
            (-6f, -49.6f), (22f, -52.4f), (-24f, -54.6f), (37.4f, -50f), (-37.4f, -48.4f), (-36f, -27f), (-36f, -13f), (-28.4f, -13.2f), (-41f, -6.6f),
            (-18f, -30f), (-6.4f, -39.6f), (5.6f, -36.4f), (3f, -25f), (2.4f, -17.6f), (-9.6f, -10.4f), (8.4f, -11.6f), (17.8f, -36f), (18f, -17f),
            (27.6f, -14.4f), (37.4f, -34.6f), (37.4f, -23.6f), (33.6f, -9.4f), (42.6f, -2.4f), (24f, -1.6f), (-15f, -1.6f),
        ]) HotSpots.Add(At(x, z));
        HotSpots.Add(At(17f, -25.6f, Raised));
    }

    /// <summary>Tam orta çizgideki siperler: iki yarıya ortaktır.</summary>
    private void Middle()
    {
        Wreck(new Vector3(-37.4f, 0f, 0f), 4f, 1); // Tünelin iki ucu birbirini görmesin
        Crate(new Vector3(-18f, 0f, 0f), 1.05f, 12f);
        Pile(new Vector3(43.2f, 0f, 0f), 1.4f, 1.15f, 80);
    }

    private void Spawns()
    {
        for (int i = 0; i < 16; i++)
        {
            var spot = new Vector3(-14f + i % 8 * 4f, 0.05f, i < 8 ? -56.4f : -53.4f);
            _spawns[0].Add(spot);
            _spawns[1].Add(spot with { Z = -spot.Z });
        }
    }

    // ---------------------------------------------------------------- Kutular

    /// <summary>Malzeme ve parçanın tonu. Ton 0,5 iken renk değişmez; alfa hasar miktarıdır (sıva dökülmesi, kurşun izi).</summary>
    private readonly record struct Skin(Material Material, Color Tint)
    {
        public static implicit operator Skin(Material material) => new(material, new Color(0.5f, 0.5f, 0.5f, 0.2f));
    }

    private static Skin Tone(Material material, float r, float g, float b, float damage = 0.2f) => new(material, new Color(r * 0.5f, g * 0.5f, b * 0.5f, damage));
    private static Skin Shade(Skin skin, float k) => skin with { Tint = new Color(skin.Tint.R * k, skin.Tint.G * k, skin.Tint.B * k, skin.Tint.A) };
    private static Skin Shade(Material material, float k) => Shade((Skin)material, k);
    private static Skin Fabric(string hex) => new(Surfaces.Cloth, new Color(hex).SrgbToLinear());
    private static Skin Painted(string hex) => new(Surfaces.Paint, new Color(hex).SrgbToLinear());
    private static Skin Tin(string hex) => new(Surfaces.Sheet, new Color(hex).SrgbToLinear() * 2.2f);
    private static Skin Black => Painted("1c1917");

    private void Box(Vector3 center, Vector3 size, Skin skin, float yaw = 0f, float pitch = 0f, bool collide = true) =>
        Place(new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(yaw)) * new Basis(Vector3.Right, Mathf.DegToRad(pitch)), center), size, skin, collide);

    private void Place(Transform3D local, Vector3 size, Skin skin, bool collide)
    {
        Transform3D world = _side * local;
        Batch batch = BatchOf(skin.Material, world.Origin);
        if (skin.Material == Surfaces.Concrete && Mathf.Min(size.X, Mathf.Min(size.Y, size.Z)) > 0.14f) batch.AddChipped(world, size, skin.Tint);
        else batch.AddBox(world, size, skin.Tint, skin.Material == Surfaces.Wood);
        if (collide) Collide(local, size);
    }

    private void Collide(Transform3D local, Vector3 size)
    {
        Transform3D world = _side * local;
        _body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Transform = world });
        Footprint(world, size);
    }

    private void Footprint(Transform3D world, Vector3 size)
    {
        float bottom = world.Origin.Y - size.Y * 0.5f, top = world.Origin.Y + size.Y * 0.5f;
        if (top > 0.7f && bottom < 1.2f && size.X < 100f)
            Footprints.Add((new Vector2(world.Origin.X, world.Origin.Z), new Vector2(size.X, size.Z) * 0.5f, -world.Basis.GetEuler().Y, top));
    }

    /// <summary>Parçalar bu genişlikteki karelere göre birleşir: her ağ dolaylı ışığı tek noktadan alır, geniş olursa gölgedekiyle güneşteki karışır.</summary>
    private const float Cell = 8f;

    /// <summary>Açıkken eklenen kırıntılar gölge düşürmez ve uzaktan çizilmez.</summary>
    private bool _fine;

    private Batch BatchOf(Material material, Vector3 at)
    {
        var key = (material, Mathf.FloorToInt(at.X / Cell), Mathf.FloorToInt(at.Z / Cell), _fine);
        return _batches.TryGetValue(key, out Batch? batch) ? batch : _batches[key] = new Batch();
    }

    private void Commit()
    {
        foreach (((Material material, _, _, bool fine), Batch batch) in _batches)
        {
            var node = new MeshInstance3D { Mesh = batch.Build(material), Layers = Surfaces.StainLayer };
            if (fine)
            {
                node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                node.VisibilityRangeEnd = 44f;
            }
            AddChild(node);
        }
        _batches.Clear();
        foreach (((Mesh mesh, _, _), List<Transform3D> places) in _copies)
        {
            var copies = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = places.Count };
            for (int i = 0; i < places.Count; i++) copies.SetInstanceTransform(i, places[i]);
            bool small = mesh.GetAabb().Size.Length() * places[0].Basis.X.Length() < 0.5f;
            AddChild(new MultiMeshInstance3D { Multimesh = copies, CastShadow = small ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On });
        }
        _copies.Clear();
    }

    /// <summary>Aynı malzemeli parçaların tek ağda toplandığı yer. UV, yüzey boyunca metre cinsinden dünya konumudur.</summary>
    private sealed partial class Batch
    {
        private readonly List<Vector3> _vertices = [], _normals = [];
        private readonly List<Vector2> _uvs = [];
        private readonly List<float> _tangents = [];
        private readonly List<Color> _colors = [];
        private readonly List<Half> _edges = [];
        private readonly List<int> _index = [];

        private void Vertex(Vector3 p, Vector3 n, Vector2 uv, Vector3 tangent, Color color, Vector4 edge = default)
        {
            _vertices.Add(p);
            _edges.Add((Half)edge.X); _edges.Add((Half)edge.Y); _edges.Add((Half)edge.Z); _edges.Add((Half)edge.W);
            _normals.Add(n);
            _uvs.Add(uv);
            _tangents.Add(tangent.X); _tangents.Add(tangent.Y); _tangents.Add(tangent.Z); _tangents.Add(1f);
            _colors.Add(color);
        }

        private void Triangle(int a, int b, int c) { _index.Add(a); _index.Add(b); _index.Add(c); }

        /// <summary>grain: ahşabın damarı parçanın uzun kenarı boyunca akar ve her tahta dokunun başka yerinden kesilir.</summary>
        public void AddBox(Transform3D at, Vector3 size, Color tint, bool grain = false, Vector2 shift = default)
        {
            Vector3 h = size * 0.5f;
            Basis turn = at.Basis;
            Vector3 x = turn.X, y = turn.Y, z = turn.Z, c = at.Origin;
            Vector2 slide = grain ? new Vector2(c.X * 3.17f + c.Y * 5.3f, c.Z * 2.41f + c.Y * 1.7f) : shift;
            void Side(Vector3 n, float hn, Vector3 across, float ha, Vector3 up, float hu)
            {
                if (grain && ha > hu) { (across, up) = (up, -across); (ha, hu) = (hu, ha); }
                Vector3 mid = c + n * hn, u = across * ha, v = up * hu;
                Vector2 uv = grain ? slide : slide + new Vector2(mid.Dot(across), -mid.Dot(up));
                int i = _vertices.Count;
                Vertex(mid - u - v, n, uv + new Vector2(-ha, hu), across, tint, new Vector4(-ha, -hu, ha, hu));
                Vertex(mid + u - v, n, uv + new Vector2(ha, hu), across, tint, new Vector4(ha, -hu, ha, hu));
                Vertex(mid + u + v, n, uv + new Vector2(ha, -hu), across, tint, new Vector4(ha, hu, ha, hu));
                Vertex(mid - u + v, n, uv + new Vector2(-ha, -hu), across, tint, new Vector4(-ha, hu, ha, hu));
                Triangle(i, i + 2, i + 1);
                Triangle(i, i + 3, i + 2);
            }
            Side(x, h.X, -z, h.Z, y, h.Y);
            Side(-x, h.X, z, h.Z, y, h.Y);
            Side(z, h.Z, x, h.X, y, h.Y);
            Side(-z, h.Z, -x, h.X, y, h.Y);
            Side(y, h.Y, x, h.X, -z, h.Z);
            Side(-y, h.Y, x, h.X, z, h.Z);
        }

        private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color tint, Vector4 edge = default)
        {
            Vector3 n = (b - a).Cross(d - a).Normalized(), across = (b - a).Normalized(), up = n.Cross(across);
            int i = _vertices.Count;
            foreach (Vector3 p in (ReadOnlySpan<Vector3>)[a, b, c, d]) Vertex(p, n, new Vector2(p.Dot(across), -p.Dot(up)), across, tint, edge);
            Triangle(i, i + 2, i + 1);
            Triangle(i, i + 3, i + 2);
        }

        /// <summary>Köşeleri rastgele oynatılmış kutu: taş parçası.</summary>
        public void AddShard(Transform3D at, Vector3 size, Color tint, RandomNumberGenerator rng)
        {
            Span<Vector3> p = stackalloc Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
                float pull = rng.RandfRange(0.45f, 1f);
                p[i] = at * (corner * size * 0.5f * new Vector3(pull, rng.RandfRange(0.6f, 1f), rng.RandfRange(0.5f, 1f)));
            }
            Face(p[1], p[3], p[7], p[5], tint);
            Face(p[4], p[6], p[2], p[0], tint);
            Face(p[2], p[6], p[7], p[3], tint);
            Face(p[0], p[1], p[5], p[4], tint);
            Face(p[5], p[7], p[6], p[4], tint);
            Face(p[0], p[2], p[3], p[1], tint);
        }

        /// <summary>Köşeleri yumuşak dolgun torba.</summary>
        public void AddPillow(Transform3D at, Vector3 size, Color tint, int rings = 6, int sides = 12)
        {
            int start = _vertices.Count;
            float around = (size.X + size.Z) * 1.6f;
            for (int r = 0; r <= rings; r++)
            for (int s = 0; s <= sides; s++)
            {
                float a = Mathf.Pi * (r / (float)rings - 0.5f), b = Mathf.Tau * s / sides;
                float ca = Bulge(Mathf.Cos(a), 0.45f);
                var p = new Vector3(ca * Bulge(Mathf.Cos(b), 0.5f), Bulge(Mathf.Sin(a), 0.6f), ca * Bulge(Mathf.Sin(b), 0.5f));
                Vector3 n = (at.Basis * new Vector3(p.X / size.X, p.Y / size.Y, p.Z / size.Z)).Normalized();
                Vector3 across = at.Basis * new Vector3(-Mathf.Sin(b), 0f, Mathf.Cos(b));
                Vertex(at * (p * size * 0.5f), n, new Vector2(around * s / sides + at.Origin.X * 3f, -size.Y * r / rings + at.Origin.Z * 3f), across, tint);
                if (r == rings || s == sides) continue;
                int i = start + r * (sides + 1) + s;
                Triangle(i, i + 1, i + sides + 1);
                Triangle(i + 1, i + sides + 2, i + sides + 1);
            }
        }

        /// <summary>Ekseni yerel Y olan silindir ya da koni; at tabanın ortasıdır.</summary>
        public void AddCylinder(Transform3D at, float bottom, float top, float height, Color tint, int sides = 12)
        {
            int start = _vertices.Count;
            Vector3 up = at.Basis.Y.Normalized();
            for (int s = 0; s <= sides; s++)
            {
                float a = Mathf.Tau * s / sides;
                var ring = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 n = (at.Basis * new Vector3(ring.X * height, bottom - top, ring.Z * height)).Normalized();
                Vector3 across = at.Basis * new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a));
                float u = -a * Mathf.Max(bottom, top);
                Vertex(at * (ring * bottom), n, new Vector2(u, 0f), across, tint);
                Vertex(at * (ring * top + Vector3.Up * height), n, new Vector2(u, -height), across, tint);
                if (s == sides) continue;
                int i = start + s * 2;
                Triangle(i, i + 2, i + 1);
                Triangle(i + 1, i + 2, i + 3);
            }
            foreach (bool lid in (ReadOnlySpan<bool>)[true, false])
            {
                float radius = lid ? top : bottom;
                if (radius < 0.01f) continue;
                Vector3 n = lid ? up : -up, middle = at * (Vector3.Up * (lid ? height : 0f)), across = at.Basis.X;
                int hub = _vertices.Count;
                Vertex(middle, n, new Vector2(middle.X, middle.Z), across, tint);
                for (int s = 0; s <= sides; s++)
                {
                    float a = Mathf.Tau * s / sides;
                    Vector3 p = at * new Vector3(Mathf.Cos(a) * radius, lid ? height : 0f, Mathf.Sin(a) * radius);
                    Vertex(p, n, new Vector2(p.X, p.Z), across, tint);
                    if (s == sides) continue;
                    if (lid) Triangle(hub, hub + s + 1, hub + s + 2);
                    else Triangle(hub, hub + s + 2, hub + s + 1);
                }
            }
        }

        /// <summary>Izgara üstünde tanımlı yüzey (bez, moloz tümseği). shape(u, v) dünya konumunu verir; flat ise doku yukarıdan serilir.</summary>
        public void AddSheet(Func<float, float, Vector3> shape, int nu, int nv, Color tint, bool flat = false)
        {
            int start = _vertices.Count;
            const float e = 0.01f;
            for (int j = 0; j <= nv; j++)
            for (int i = 0; i <= nu; i++)
            {
                float u = i / (float)nu, v = j / (float)nv;
                Vector3 p = shape(u, v), du = shape(u + e, v) - shape(u - e, v), dv = shape(u, v + e) - shape(u, v - e);
                Vector3 n = dv.Cross(du);
                n = n.LengthSquared() < 1e-12f ? Vector3.Up : n.Normalized();
                Vector3 across = flat || du.LengthSquared() < 1e-12f ? Vector3.Right : du.Normalized();
                Vertex(p, n, flat ? new Vector2(p.X, p.Z) : new Vector2(p.Dot(across), v * dv.Length() / (2f * e)), across, tint);
                if (i == nu || j == nv) continue;
                int k = start + j * (nu + 1) + i;
                Triangle(k, k + 1, k + nu + 1);
                Triangle(k + 1, k + nu + 2, k + nu + 1);
            }
        }

        private static float Bulge(float x, float power) => Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), power);

        public ArrayMesh Build(Material material)
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _vertices.ToArray();
            arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
            arrays[(int)Mesh.ArrayType.Tangent] = _tangents.ToArray();
            arrays[(int)Mesh.ArrayType.Color] = _colors.ToArray();
            arrays[(int)Mesh.ArrayType.TexUV] = _uvs.ToArray();
            arrays[(int)Mesh.ArrayType.Custom0] = MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(_edges)).ToArray();
            arrays[(int)Mesh.ArrayType.Index] = _index.ToArray();
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, flags: (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaHalf << (int)Mesh.ArrayFormat.FormatCustom0Shift));
            mesh.SurfaceSetMaterial(0, material);
            return mesh;
        }
    }

    // ---------------------------------------------------------------- Yol bulma

    private void BakeNavigation()
    {
        Walkable = new NavigationMesh
        {
            AgentRadius = 0.5f, AgentHeight = 1.75f, AgentMaxClimb = 0.25f, AgentMaxSlope = 40f,
            CellSize = 0.25f, CellHeight = 0.25f, RegionMinSize = 12f,
            GeometryParsedGeometryType = NavigationMesh.ParsedGeometryType.StaticColliders,
            GeometrySourceGeometryMode = NavigationMesh.SourceGeometryMode.RootNodeChildren,
            GeometryCollisionMask = Layers.World,
            FilterBakingAabb = new Aabb(new Vector3(-HalfX, -0.5f, -HalfZ), new Vector3(HalfX * 2f, 4f, HalfZ * 2f)),
        };
        var source = new NavigationMeshSourceGeometryData3D();
        NavigationServer3D.ParseSourceGeometryData(Walkable, source, _body);
        NavigationServer3D.BakeFromSourceGeometryData(Walkable, source);
        AddChild(new NavigationRegion3D { NavigationMesh = Walkable });
    }
}
