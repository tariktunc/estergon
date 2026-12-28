using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Oynanan harita. Yapılar, siperler ve ışık Varliklar/(Id)/sehir.scn ile carpisma.scn içinde hazır durur (Kaynak/(Id) üretir);
/// tanım, hedefler ve doğuş yerleri her haritanın kendi dosyasındadır (TownBozkir.cs, TownMarmara.cs, TownToros.cs).
/// Burada kurulum ve yol ağı, TownLight.cs'te ışık vardır.
/// </summary>
public partial class TownMap : Node3D
{
    /// <summary>Kurulan haritanın tanımı; sahneye eklenmeden önce verilir.</summary>
    public MapPlan Plan { get; init; } = Bozkir;
    public float HalfX => Plan.HalfX;
    public float HalfZ => Plan.HalfZ;
    private (Vector3 Center, float Radius, float Yaw)[] Bases => Plan.Bases;

    private readonly List<Vector3>[] _spawns = [[], []];
    private StaticBody3D _body = null!;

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

    /// <summary>Kapmaca bölgeleri; her maçta yeniden kurulur.</summary>
    public Zone[] CreateZones()
    {
        Vector3[] around = [new(3.6f, 0f, 2.9f), new(-3.6f, 0f, 2.9f), new(-3.6f, 0f, -2.9f), new(3.6f, 0f, -2.9f)];
        return [.. Plan.Zones.Select((z, i) => new Zone(i, z.Name, z.Center, z.Radius, [.. around.Select(p => z.Center + p * z.Spread)]))];
    }

    public override void _Ready()
    {
        Surfaces.Build();
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; // Harita kımıldamaz.
        AddChild(GD.Load<PackedScene>(Plan.Folder + "sehir.scn").Instantiate());
        _body = GD.Load<PackedScene>(Plan.Folder + "carpisma.scn").Instantiate<StaticBody3D>();
        _body.CollisionLayer = Layers.World;
        AddChild(_body);
        foreach (CollisionShape3D part in _body.GetChildren().Cast<CollisionShape3D>())
            if (part.Name.ToString().StartsWith("Siper")) Footprint(part.Transform, ((BoxShape3D)part.Shape).Size);
        AddChild(new TownLight { Name = "Isik", Ambient = Plan.Ambient, Sun = Plan.Sun });
        if (Plan.Baked) AddChild(new LightmapGI { LightData = GD.Load<LightmapGIData>(Plan.Folder + "isik.lmbake") }); // Sekmiş ışık; ağların yolu kardeş "Sehir" düğümüne göredir.

        Plan.Build(this);
        HangPaintings();
        BakeNavigation();
        Tune();
    }

    /// <summary>
    /// Adım sesi için yüzeyin türü. Her çarpışma kutusunun üstü tek malzemedir, bu yüzden bilgi kutunun kendisinde durur ve yükleme sırasında bir kez yazılır.
    /// Haritaların bütün yolları taş döşeme ya da asfalttır; yazılmayan kutu taş sayılır. Harita yeniden üretilirse kutu numaraları değişebilir: --test=ses söyler.
    /// </summary>
    private void Ground(Footing kind, params string[] parts)
    {
        foreach (string part in parts)
            if (_body.GetNodeOrNull(part) is { } box) box.SetMeta(Effects.FootingKey, (int)kind);
            else GD.PushError($"{Plan.Id}: zemin türü verilen kutu yok: {part}");
    }

    private void Footprint(Transform3D world, Vector3 size)
    {
        float bottom = world.Origin.Y - size.Y * 0.5f, top = world.Origin.Y + size.Y * 0.5f;
        if (top > 0.7f && bottom < 1.2f && size.X < 100f)
            Footprints.Add((new Vector2(world.Origin.X, world.Origin.Z), new Vector2(size.X, size.Z) * 0.5f, -world.Basis.GetEuler().Y, top));
    }

    // ---------------------------------------------------------------- Yol bulma

    private void BakeNavigation()
    {
        Walkable = new NavigationMesh
        {
            AgentRadius = Measures.WalkRadius, AgentHeight = Measures.WalkHeight, AgentMaxClimb = 0.25f, AgentMaxSlope = 40f,
            CellSize = 0.25f, CellHeight = 0.125f, // 0,25 iken 38 cm'lik rampa kenarı basamak sayılıyordu, bot oradan çıkmaya çalışıyordu.
            RegionMinSize = 12f,
            EdgeMaxError = 0.7f, // Varsayılanı (1,3) kenarları siperlere 32 cm yaklaştırır, bot köşeye sürtünür.
            GeometryParsedGeometryType = NavigationMesh.ParsedGeometryType.StaticColliders,
            GeometrySourceGeometryMode = NavigationMesh.SourceGeometryMode.RootNodeChildren,
            GeometryCollisionMask = Layers.World,
            FilterBakingAabb = new Aabb(new Vector3(-HalfX, -0.5f, -HalfZ), new Vector3(HalfX * 2f, Plan.Top + 0.5f, HalfZ * 2f)),
        };
        var source = new NavigationMeshSourceGeometryData3D();
        NavigationServer3D.ParseSourceGeometryData(Walkable, source, _body);
        NavigationServer3D.BakeFromSourceGeometryData(Walkable, source);
        NavigationServer3D.MapSetCellHeight(NavigationMap, Walkable.CellHeight);
        AddChild(new NavigationRegion3D { NavigationMesh = Walkable });
    }
}
