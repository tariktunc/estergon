using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;

namespace Estergon;

/// <summary>
/// Botların haritayı tanıması: iki üs arasındaki ayrı yollar ve aranacak parçalar. Hepsi haritanın yürünebilen
/// yüzeyinden çıkar (o da MapPlan ölçülerinden pişer); harita değişince elle yazılacak bir şey yoktur.
/// Harita başına bir kez, maç kurulurken hesaplanır.
/// </summary>
public sealed class BotRoutes
{
    /// <summary>Haritanın kaba bir parçası: durağı, en uzun bakış hattı (metre) ve yönü.</summary>
    public readonly record struct Sector(Vector3 Spot, float View, Vector3 Look);

    /// <summary>Yüzey bu genişlikte karelere bölünür (metre).</summary>
    private const float Cell = 0.8f;
    private const int MostLanes = 8;
    /// <summary>Bir yolun yanındaki bu şerit aynı yol sayılır (metre).</summary>
    private const float LaneWidth = 9f;
    private const float SectorSize = 10f;

    private static readonly ConditionalWeakTable<NavigationMesh, BotRoutes> Ready = [];

    private readonly List<Vector3> _cells = [];
    private readonly Dictionary<(int, int), List<int>> _columns = [];
    private readonly List<(int To, float Cost)>[] _links;
    private readonly Vector3 _home, _axis;
    private readonly float _widest;

    /// <summary>Mavi üsten kırmızı üsse giden, birbirinden ayrı yollar; en kısası baştadır. Noktalar bir kare aralıklıdır.</summary>
    public IReadOnlyList<Vector3[]> Lanes { get; }
    /// <summary>Yolun haritanın kenarından dolanması: 0 en ortadan geçen, 1 en dıştan.</summary>
    public IReadOnlyList<float> LaneEdges { get; }
    /// <summary>Aranacak parçalar; köşeler dahil bütün harita.</summary>
    public IReadOnlyList<Sector> Sectors { get; }
    /// <summary>Haritanın uçları.</summary>
    public IReadOnlyList<Vector3> Corners { get; }

    public static BotRoutes Of(TownMap map) => Ready.GetValue(map.Walkable, _ => new BotRoutes(map));

    private BotRoutes(TownMap map)
    {
        Divide(map.Walkable);
        _links = [.. Enumerable.Range(0, _cells.Count).Select(Around)];
        foreach (NavigationLink3D link in map.FindChildren("*", nameof(NavigationLink3D), true, false).Cast<NavigationLink3D>())
        {
            (int start, int end) = (Nearest(link.ToGlobal(link.StartPosition)), Nearest(link.ToGlobal(link.EndPosition)));
            if (start < 0 || end < 0) continue;
            float far = _cells[start].DistanceTo(_cells[end]);
            _links[start].Add((end, far));
            if (link.Bidirectional) _links[end].Add((start, far));
        }
        Vector3 blue = Middle(map.SpawnsOf(Team.Blue)), red = Middle(map.SpawnsOf(Team.Red));
        Lanes = FindLanes(map, blue, red);
        Sectors = FindSectors(map, Field(blue));
        Corners = FindCorners(map, Sectors);
        (_home, _axis) = (blue, (red - blue).Normalized());
        _widest = Sectors.Count == 0 ? 1f : Mathf.Max(1f, Sectors.Max(s => Off(s.Spot)));
        Vector3 line = _axis;
        float[] aside = [.. Lanes.Select(l => l.Average(p => ((p - blue) - line * (p - blue).Dot(line)).Length()))];
        LaneEdges = [.. aside.Select(a => aside.Max() - aside.Min() < 1f ? 0f : (a - aside.Min()) / (aside.Max() - aside.Min()))];
    }

    /// <summary>İki üssün arasındaki çizgiye uzaklık (metre).</summary>
    private float Off(Vector3 p) => ((p - _home) - _axis * (p - _home).Dot(_axis)).Length();

    /// <summary>Yanda oluş: 0 iki üssün arasındaki çizgide, 1 haritanın en dış yanında.</summary>
    public float Flank(Vector3 p) => Off(p) / _widest;

    private static Vector3 Middle(IReadOnlyList<Vector3> spots) => spots.Aggregate(Vector3.Zero, (sum, p) => sum + p) / Math.Max(1, spots.Count);

    // ---------------------------------------------------------------- Kareler

    /// <summary>Yol ağının üçgenlerini karelere döker. Üst üste iki kat varsa ikisi de ayrı kare olur.</summary>
    private void Divide(NavigationMesh mesh)
    {
        Vector3[] points = mesh.GetVertices();
        for (int p = 0; p < mesh.GetPolygonCount(); p++)
        {
            int[] shape = mesh.GetPolygon(p);
            for (int i = 2; i < shape.Length; i++) Fill(points[shape[0]], points[shape[i - 1]], points[shape[i]]);
        }
    }

    private void Fill(Vector3 a, Vector3 b, Vector3 c)
    {
        float area = (b.X - a.X) * (c.Z - a.Z) - (c.X - a.X) * (b.Z - a.Z);
        if (Mathf.Abs(area) < 0.001f) return;
        float slack = 0.2f / Mathf.Abs(area); // Dar kapılar iki karenin arasında kalıp kaybolmasın.
        (float ab, float bc, float ca) = (slack * a.DistanceTo(b), slack * b.DistanceTo(c), slack * c.DistanceTo(a));
        int left = Mathf.FloorToInt(Mathf.Min(a.X, Mathf.Min(b.X, c.X)) / Cell), right = Mathf.FloorToInt(Mathf.Max(a.X, Mathf.Max(b.X, c.X)) / Cell);
        int top = Mathf.FloorToInt(Mathf.Min(a.Z, Mathf.Min(b.Z, c.Z)) / Cell), bottom = Mathf.FloorToInt(Mathf.Max(a.Z, Mathf.Max(b.Z, c.Z)) / Cell);
        for (int x = left; x <= right; x++)
        for (int z = top; z <= bottom; z++)
        {
            (float px, float pz) = ((x + 0.5f) * Cell, (z + 0.5f) * Cell);
            float v = ((px - a.X) * (c.Z - a.Z) - (c.X - a.X) * (pz - a.Z)) / area;
            float w = ((b.X - a.X) * (pz - a.Z) - (px - a.X) * (b.Z - a.Z)) / area;
            if (v < -ca || w < -ab || v + w > 1f + bc) continue;
            float y = a.Y + (b.Y - a.Y) * Mathf.Clamp(v, 0f, 1f) + (c.Y - a.Y) * Mathf.Clamp(w, 0f, 1f);
            if (!_columns.TryGetValue((x, z), out List<int>? column)) _columns[(x, z)] = column = [];
            if (column.Exists(i => Mathf.Abs(_cells[i].Y - y) < 0.7f)) continue;
            column.Add(_cells.Count);
            _cells.Add(new Vector3(px, y, pz));
        }
    }

    private List<(int, float)> Around(int from)
    {
        var links = new List<(int, float)>(8);
        Vector3 here = _cells[from];
        (int x, int z) = (Mathf.FloorToInt(here.X / Cell), Mathf.FloorToInt(here.Z / Cell));
        for (int dx = -1; dx <= 1; dx++)
        for (int dz = -1; dz <= 1; dz++)
        {
            if ((dx == 0 && dz == 0) || !_columns.TryGetValue((x + dx, z + dz), out List<int>? column)) continue;
            foreach (int to in column)
                if (Mathf.Abs(_cells[to].Y - here.Y) < 0.9f) links.Add((to, here.DistanceTo(_cells[to])));
        }
        return links;
    }

    private int Nearest(Vector3 p)
    {
        (int x, int z) = (Mathf.FloorToInt(p.X / Cell), Mathf.FloorToInt(p.Z / Cell));
        int best = -1;
        float least = float.MaxValue;
        for (int ring = 0; ring <= 6 && best < 0; ring++)
        for (int dx = -ring; dx <= ring; dx++)
        for (int dz = -ring; dz <= ring; dz++)
        {
            if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != ring || !_columns.TryGetValue((x + dx, z + dz), out List<int>? column)) continue;
            foreach (int i in column)
            {
                float far = _cells[i].DistanceSquaredTo(p);
                if (far < least) (least, best) = (far, i);
            }
        }
        return best;
    }

    // ---------------------------------------------------------------- Uzaklık ve yollar

    /// <summary>Her karenin bu noktaya yürüyerek uzaklığı; Distance ile okunur.</summary>
    public float[] Field(Vector3 from) => Search(Nearest(from), null).Far;

    /// <summary>Alanın bu noktadaki değeri; ulaşılamıyorsa sonsuz.</summary>
    public float Distance(float[] field, Vector3 at) => Nearest(at) is >= 0 and var i ? field[i] : float.PositiveInfinity;

    private (float[] Far, int[] Back) Search(int from, float[]? toll)
    {
        var far = new float[_cells.Count];
        var back = new int[_cells.Count];
        Array.Fill(far, float.PositiveInfinity);
        Array.Fill(back, -1);
        if (from < 0) return (far, back);
        var open = new PriorityQueue<int, float>();
        far[from] = 0f;
        open.Enqueue(from, 0f);
        while (open.TryDequeue(out int at, out float cost))
        {
            if (cost > far[at]) continue;
            foreach ((int to, float step) in _links[at])
            {
                float next = cost + step * (toll is null ? 1f : toll[to]);
                if (next >= far[to]) continue;
                (far[to], back[to]) = (next, at);
                open.Enqueue(to, next);
            }
        }
        return (far, back);
    }

    /// <summary>En kısa yolu bulur, üstünü pahalı yapıp yeniden arar: her turda haritanın başka bir yolu çıkar.</summary>
    private List<Vector3[]> FindLanes(TownMap map, Vector3 blue, Vector3 red)
    {
        var lanes = new List<Vector3[]>();
        (int from, int to) = (Nearest(blue), Nearest(red));
        if (from < 0 || to < 0) return lanes;
        var toll = new float[_cells.Count];
        Array.Fill(toll, 1f);
        var known = new bool[_cells.Count];
        float shortest = 0f;
        for (int round = 0; round < 14 && lanes.Count < MostLanes; round++)
        {
            (float[] far, int[] back) = Search(from, toll);
            if (!float.IsFinite(far[to])) break;
            var lane = new List<int>();
            for (int at = to; at >= 0; at = back[at]) lane.Add(at);
            lane.Reverse();
            Vector3[] way = [.. lane.Select(i => _cells[i])];
            float length = Length(way);
            if (round == 0) shortest = length;
            int[] open = [.. lane.Where(i => map.Advance(Team.Blue, _cells[i]) is > 0.2f and < 0.8f)];
            bool apart = lanes.Count == 0 || open.Count(i => !known[i]) * Cell > shortest * 0.17f;
            if (length < shortest * 2.2f && apart) lanes.Add(way);
            var beside = new HashSet<int>();
            for (int i = 0; i < open.Length; i += 3) Within(_cells[open[i]], LaneWidth, beside);
            foreach (int i in beside) (toll[i], known[i]) = (toll[i] + 1.2f, true);
        }
        return lanes;
    }

    private void Within(Vector3 p, float radius, HashSet<int> found)
    {
        (int x, int z, int reach) = (Mathf.FloorToInt(p.X / Cell), Mathf.FloorToInt(p.Z / Cell), Mathf.CeilToInt(radius / Cell));
        for (int dx = -reach; dx <= reach; dx++)
        for (int dz = -reach; dz <= reach; dz++)
        {
            if (dx * dx + dz * dz > reach * reach || !_columns.TryGetValue((x + dx, z + dz), out List<int>? column)) continue;
            foreach (int i in column) if (Mathf.Abs(_cells[i].Y - p.Y) < 2f) found.Add(i);
        }
    }

    public static float Length(IReadOnlyList<Vector3> path)
    {
        float sum = 0f;
        for (int i = 1; i < path.Count; i++) sum += path[i - 1].DistanceTo(path[i]);
        return sum;
    }

    /// <summary>
    /// Yürünebilen yüzeyi kaba parçalara böler. Parçanın durağı haritanın kendi noktası varsa odur, yoksa ortasındaki
    /// ferah bir karedir; köşeler ve çıkmazlar da birer parçadır.
    /// </summary>
    private List<Sector> FindSectors(TownMap map, float[] reach)
    {
        int[] open = [.. Enumerable.Range(0, _cells.Count).Where(i => float.IsFinite(reach[i]))];
        if (open.Length == 0) return [];
        (float west, float east) = (open.Min(i => _cells[i].X), open.Max(i => _cells[i].X));
        (float north, float south) = (open.Min(i => _cells[i].Z), open.Max(i => _cells[i].Z));
        var sectors = new List<Sector>();
        foreach (IGrouping<(int, int), int> part in open.GroupBy(i => (Mathf.FloorToInt((_cells[i].X - west) / SectorSize), Mathf.FloorToInt((_cells[i].Z - north) / SectorSize))))
        {
            int[] cells = [.. part];
            if (cells.Length < 14) continue; // Kırıntı: komşusundan görünür.
            Vector3 centre = cells.Aggregate(Vector3.Zero, (sum, i) => sum + _cells[i]) / cells.Length;
            int stand = cells.MinBy(i => _cells[i].DistanceTo(centre) + (8 - Math.Min(8, _links[i].Count)) * 2f);
            foreach (Vector3 hot in map.HotSpots)
                if (Nearest(hot) is >= 0 and var i && cells.Contains(i)) stand = i;
            (Vector3 look, float view) = LongestView(stand);
            sectors.Add(new Sector(_cells[stand], view, look));
        }
        return sectors;
    }

    /// <summary>Bu kareden yürünerek düz gidilebilen en uzun yön: orada uzun bir bakış hattı vardır.</summary>
    private (Vector3 Look, float Far) LongestView(int from)
    {
        (Vector3 look, float best) = (Vector3.Forward, 0f);
        for (int turn = 0; turn < 16; turn++)
        {
            Vector3 way = Vector3.Forward.Rotated(Vector3.Up, turn * Mathf.Tau / 16f), at = _cells[from];
            float far = 0f;
            while (far < 60f && Open(at + way * Cell)) (far, at) = (far + Cell, at + way * Cell);
            if (far > best) (look, best) = (way, far);
        }
        return (look, best);
    }

    /// <summary>Haritanın dört köşesi ve dört kenarının ucu; üslerin içine düşenler sayılmaz.</summary>
    private static List<Vector3> FindCorners(TownMap map, IReadOnlyList<Sector> sectors)
    {
        var corners = new List<Vector3>();
        Sector[] field = [.. sectors.Where(s => !map.AtBase(Team.Blue, s.Spot) && !map.AtBase(Team.Red, s.Spot))];
        for (int turn = 0; turn < 8 && field.Length > 0; turn++)
        {
            Vector3 way = Vector3.Forward.Rotated(Vector3.Up, turn * Mathf.Tau / 8f);
            Vector3 end = field.MaxBy(s => s.Spot.Dot(way)).Spot;
            if (!corners.Exists(c => c.DistanceTo(end) < SectorSize)) corners.Add(end);
        }
        return corners;
    }

    /// <summary>Burada durulabilir mi? Işın atmadan, karelere bakar.</summary>
    public bool Open(Vector3 p) =>
        _columns.TryGetValue((Mathf.FloorToInt(p.X / Cell), Mathf.FloorToInt(p.Z / Cell)), out List<int>? column) && column.Exists(i => Mathf.Abs(_cells[i].Y - p.Y) < 1.2f);

    /// <summary>Noktanın yakınında, yürüyerek hemen varılan rastgele bir yer: aynı yere giden botlar üst üste binmesin.</summary>
    public Vector3 Beside(Vector3 p, float radius, RandomNumberGenerator rng)
    {
        int at = Nearest(p);
        if (at < 0) return p;
        Vector3 way = Vector3.Forward.Rotated(Vector3.Up, rng.Randf() * Mathf.Tau);
        float reach = radius * Mathf.Sqrt(rng.Randf());
        for (int step = 0; step < 12 && _cells[at].DistanceTo(p) < reach; step++)
        {
            int next = -1;
            float most = 0.35f;
            foreach ((int to, float cost) in _links[at])
            {
                float along = (_cells[to] - _cells[at]).Dot(way) / cost;
                if (along > most) (most, next) = (along, to);
            }
            if (next < 0) break;
            at = next;
        }
        return _cells[at];
    }
}
