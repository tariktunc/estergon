using System.Collections.Generic;
using Godot;

namespace Estergon;

/// <summary>
/// Deathmatch doğuş yerleri: haritanın yürünebilen yüzeyine aralıklı dağıtılmış, ulaşılabilen ve
/// duvara yapışık olmayan noktalar. Haritadan kendiliğinden çıkar; harita değişince elle liste gerekmez.
/// </summary>
public static class OpenSpawns
{
    private const float Apart = 6.5f, Room = 0.9f * Soldier.Scale;
    private const int Samples = 700;

    public static Vector3[] Find(TownMap map)
    {
        NavigationMesh mesh = map.Walkable;
        Vector3[] points = mesh.GetVertices();
        var triangles = new List<(Vector3 A, Vector3 B, Vector3 C)>();
        var edges = new List<float>();
        float total = 0f;
        for (int p = 0; p < mesh.GetPolygonCount(); p++)
        {
            int[] shape = mesh.GetPolygon(p);
            for (int i = 2; i < shape.Length; i++)
            {
                (Vector3 a, Vector3 b, Vector3 c) = (points[shape[0]], points[shape[i - 1]], points[shape[i]]);
                triangles.Add((a, b, c));
                edges.Add(total += (b - a).Cross(c - a).Length());
            }
        }

        var rng = new RandomNumberGenerator { Seed = 20261226 }; // Her maçta aynı yerler.
        PhysicsDirectSpaceState3D space = map.GetWorld3D().DirectSpaceState;
        Vector3 home = map.HotSpots[0];
        var found = new List<Vector3>();
        for (int n = 0; n < Samples; n++)
        {
            int at = edges.BinarySearch(rng.Randf() * total);
            (Vector3 a, Vector3 b, Vector3 c) = triangles[Mathf.Min(at < 0 ? ~at : at, triangles.Count - 1)];
            (float u, float v) = (rng.Randf(), rng.Randf());
            if (u + v > 1f) (u, v) = (1f - u, 1f - v);
            Vector3 spot = a + (b - a) * u + (c - a) * v;
            if (found.Exists(f => f.DistanceTo(spot) < Apart) || !Free(space, ref spot)) continue;
            Vector3[] path = NavigationServer3D.MapGetPath(map.NavigationMap, home, spot, true);
            if (path.Length > 1 && path[^1].DistanceTo(spot) < 1f) found.Add(spot);
        }
        return found.Count > 0 ? [.. found] : [.. map.HotSpots];
    }

    /// <summary>Noktayı yere indirir; dört yanında bir asker boyu yer var mı bakar.</summary>
    private static bool Free(PhysicsDirectSpaceState3D space, ref Vector3 spot)
    {
        var ground = space.IntersectRay(PhysicsRayQueryParameters3D.Create(spot + Vector3.Up * 0.8f, spot + Vector3.Down * 1.2f, Layers.World));
        if (ground.Count == 0) return false;
        spot = ground["position"].AsVector3() + Vector3.Up * 0.05f;
        var body = new CapsuleShape3D { Radius = Room, Height = 2f * Soldier.Scale };
        var query = new PhysicsShapeQueryParameters3D { Shape = body, Transform = new Transform3D(Basis.Identity, spot + Vector3.Up * 1.25f * Soldier.Scale), CollisionMask = Layers.World };
        return space.IntersectShape(query, 1).Count == 0;
    }
}
