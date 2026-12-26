using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace KasabaCephesi;

/// <summary>Taranmış modellerle kurulan eşyalar: yanık araç, kum torbası, moloz, klima; duvarlardaki is ve akıntı lekeleri.</summary>
public partial class TownMap
{
    // ---------------------------------------------------------------- Hafifletilmiş modeller

    private readonly Dictionary<(string, int), List<(Mesh Mesh, Transform3D At)>> _slim = [];

    /// <summary>
    /// Modelin en çok bu kadar üçgenli hâli. Çok sayıda kopya tek seferde çizildiğinden uzaklığa göre sadeleşme işlemez;
    /// içe aktarmada hazırlanan sade hâllerden uygun olanı baştan seçilir.
    /// </summary>
    private List<(Mesh Mesh, Transform3D At)> Slim(string name, int triangles)
    {
        if (_slim.TryGetValue((name, triangles), out var parts)) return parts;
        parts = [];
        foreach ((Mesh mesh, Transform3D at) in Parts(name))
        {
            var light = new ArrayMesh();
            for (int s = 0; s < mesh.GetSurfaceCount(); s++)
            {
                Godot.Collections.Array arrays = mesh.SurfaceGetArrays(s);
                for (var extra = Mesh.ArrayType.Custom0; extra <= Mesh.ArrayType.Custom3; extra++) arrays[(int)extra] = default; // Kullanılmayan ek dokular
                var data = RenderingServer.MeshGetSurface(mesh.GetRid(), s);
                if (arrays[(int)Mesh.ArrayType.Index].AsInt32Array().Length / 3 > triangles && data.TryGetValue("lods", out Variant lods))
                    foreach (Godot.Collections.Dictionary lod in lods.AsGodotArray<Godot.Collections.Dictionary>())
                    {
                        byte[] bytes = lod["index_data"].AsByteArray();
                        bool wide = data["vertex_count"].AsInt32() > 65536;
                        var index = new int[bytes.Length / (wide ? 4 : 2)];
                        for (int i = 0; i < index.Length; i++) index[i] = wide ? BitConverter.ToInt32(bytes, i * 4) : BitConverter.ToUInt16(bytes, i * 2);
                        arrays[(int)Mesh.ArrayType.Index] = index;
                        if (index.Length / 3 <= triangles) break;
                    }
                light.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
                light.SurfaceSetMaterial(s, mesh.SurfaceGetMaterial(s));
            }
            parts.Add((light, at));
        }
        return _slim[(name, triangles)] = parts;
    }

    private void Scatter(string name, int part, int triangles, Transform3D at)
    {
        (Mesh mesh, Transform3D local) = Slim(name, triangles)[part];
        Copy(mesh, at * Middle(mesh, local));
    }

    /// <summary>Parçayı kendi tabanının ortasına getirir.</summary>
    private static Transform3D Middle(Mesh mesh, Transform3D local)
    {
        Aabb box = local * mesh.GetAabb();
        Vector3 foot = box.GetCenter();
        foot.Y = box.Position.Y;
        return new Transform3D(Basis.Identity, -foot) * local;
    }

    private Basis Turned(float yaw, float scale) => new Basis(Vector3.Up, Mathf.DegToRad(yaw)).Scaled(Vector3.One * scale);

    // ---------------------------------------------------------------- Siperler

    /// <summary>Yanmış araç; çarpışması örtülü araçla aynıdır.</summary>
    private void Wreck(Vector3 position, float yaw, int kind)
    {
        var turn = new Basis(Vector3.Up, Mathf.DegToRad(yaw + 90f));
        (Mesh mesh, Transform3D local) = Parts("arac_yanik")[kind];
        Vector3 size = (local * mesh.GetAabb()).Size;
        Copy(mesh, new Transform3D(turn * Basis.FromScale(new Vector3(1.78f / size.X, 1.40f / size.Y, 4.4f / size.Z)), position + Vector3.Down * 0.03f) * Middle(mesh, local));
        Collide(new Transform3D(turn, position + Vector3.Up * 0.45f), new Vector3(1.75f, 0.9f, 4.35f));
        Collide(new Transform3D(turn, position + turn * new Vector3(0f, 1.1f, -0.15f)), new Vector3(1.5f, 0.6f, 2.5f));
        for (int i = 0; i < 26; i++) // Cam ve kaporta kırıntısı
            Shard(position + turn * new Vector3(_rng.RandfRange(-1.5f, 1.5f), 0f, _rng.RandfRange(-2.8f, 2.8f)), _rng.RandfRange(0.03f, 0.1f), Shade(Painted("3a3330"), _rng.RandfRange(0.4f, 1.2f)));
    }

    /// <summary>Üst üste dizilmiş gerçek kum torbaları.</summary>
    private void BagWall(Vector3 position, float yaw, float length)
    {
        var turn = new Basis(Vector3.Up, Mathf.DegToRad(yaw));
        Collide(new Transform3D(turn, position + Vector3.Up * 0.52f), new Vector3(length, 1.04f, 0.55f));
        (Mesh mesh, Transform3D local) = Slim("torba", 1300)[0];
        const float row = 0.2f, bag = 0.62f;
        int columns = Mathf.RoundToInt(length / (bag * 0.86f));
        void Bag(Vector3 offset, float twist, float roll) =>
            // Torbanın yazılı üst yüzü alta çevrilir.
            Copy(mesh, new Transform3D(turn * Basis.FromEuler(new Vector3(roll, Mathf.Pi * 0.5f + twist, Mathf.Pi + _rng.RandfRange(-0.05f, 0.05f))) * Basis.FromScale(new Vector3(_rng.RandfRange(0.70f, 0.80f), _rng.RandfRange(1.0f, 1.2f), bag / 0.84f * _rng.RandfRange(0.94f, 1.05f))), position + turn * offset) * local);
        for (int y = 0; y < 5; y++)
        for (int line = 0; line < 2; line++)
        for (int i = 0; i < columns; i++)
        {
            float shift = (y + line) % 2 == 0 ? -0.14f : 0.14f, x = ((i + 0.5f) / columns - 0.5f) * (length - 0.28f) + shift;
            Bag(new Vector3(x, 0.115f + y * row, (line - 0.5f) * 0.29f + _rng.RandfRange(-0.03f, 0.03f)), _rng.RandfRange(-0.2f, 0.2f) + (_rng.Randf() < 0.5f ? Mathf.Pi : 0f), _rng.RandfRange(-0.09f, 0.09f));
        }
        for (int i = 0; i < 3; i++) Bag(new Vector3(length * 0.5f + _rng.RandfRange(-0.5f, 0.4f), 0.1f, (_rng.Randf() < 0.5f ? -1f : 1f) * _rng.RandfRange(0.5f, 0.75f)), _rng.RandfRange(-1.4f, 1.4f), 0f); // Düşmüş torbalar
        Drift(position + turn * new Vector3(length * 0.3f, 0f, 0.35f), 1.0f, 0.16f, 0f);
    }

    private void BarrelGroup(Vector3 position, float yaw)
    {
        Model("barrel_03", position, yaw, new Vector3(0.6f, 0.93f, 0.6f));
        Keg(position + new Vector3(0.72f, 0f, 0.16f), 0);
        Keg(position + new Vector3(0.28f, 0f, -0.66f), 1);
        Model("ammo_box", position + new Vector3(-0.55f, 0f, 0.35f), _rng.RandfRange(0f, 360f), null);
    }

    private void Keg(Vector3 position, int kind)
    {
        foreach ((Mesh mesh, Transform3D local) in Parts(kind == 0 ? "Barrel_01" : "Barrel_02"))
            Copy(mesh, new Transform3D(Turned(_rng.RandfRange(0f, 360f), 1.02f), position) * local);
        Collide(new Transform3D(Basis.Identity, position + Vector3.Up * 0.45f), new Vector3(0.56f, 0.9f, 0.56f));
    }

    // ---------------------------------------------------------------- Moloz

    /// <summary>Kenarı yere karışan kum (gravel = 0) ya da moloz (1) tümseği.</summary>
    private void Drift(Vector3 center, float radius, float height, float gravel)
    {
        float stretch = _rng.RandfRange(0.75f, 1.3f), turn = _rng.Randf() * Mathf.Tau;
        int seed = _rng.RandiRange(0, 9999);
        Vector3 Shape(float u, float v)
        {
            float angle = u * Mathf.Tau, r = (1f - v) * radius * (0.8f + 0.45f * Rough(Mathf.Cos(angle) * 1.6f + 9f, Mathf.Sin(angle) * 1.6f + 9f, seed, 2));
            var p = new Vector2(Mathf.Cos(angle) * r * stretch, Mathf.Sin(angle) * r);
            float y = height * v * v * (3f - 2f * v) * (0.55f + 0.9f * Rough(p.X * 1.7f + 30f, p.Y * 1.7f + 30f, seed, 3)) + 0.05f * gravel * v * (Rough(p.X * 7f + 90f, p.Y * 7f + 90f, seed, 2) - 0.4f);
            p = p.Rotated(turn);
            return _side * (center + new Vector3(p.X, y, p.Y));
        }
        BatchOf(Surfaces.Drift, _side * center).AddSheet(Shape, 26, 10, new Color(0.5f, 0.5f, 0.5f, gravel), true);
    }

    /// <summary>Siper olmayan alçak moloz: tümsek, taş, kırık tahta ve demir.</summary>
    private void Spill(Vector3 center, float radius, float height, int count)
    {
        Drift(center, radius * 1.15f, height, 1f);
        for (int i = 0; i < count; i++)
        {
            float angle = _rng.Randf() * Mathf.Tau, r = Mathf.Sqrt(_rng.Randf()), v = 1f - r;
            Debris(center + new Vector3(Mathf.Cos(angle) * r * radius * 1.2f, Mathf.Max(0f, height * v * v * (3f - 2f * v) - 0.03f), Mathf.Sin(angle) * r * radius * 1.2f), Mathf.Lerp(0.05f, 0.26f, Mathf.Pow(_rng.Randf(), 2.2f)));
        }
        for (int i = 0; i < 1 + count / 24; i++)
        {
            float angle = _rng.Randf() * Mathf.Tau, r = _rng.Randf() * radius * 0.6f;
            Vector3 p = center + new Vector3(Mathf.Cos(angle) * r, height * (1f - r / radius) * 0.7f, Mathf.Sin(angle) * r);
            Box(p, new Vector3(_rng.RandfRange(0.7f, 1.6f), 0.035f, _rng.RandfRange(0.09f, 0.18f)), Shade(Surfaces.Wood, _rng.RandfRange(0.45f, 1f)), _rng.RandfRange(0f, 360f), _rng.RandfRange(-12f, 12f), false);
            BentRod(p, new Vector3(_rng.RandfRange(-0.6f, 0.6f), _rng.RandfRange(0.4f, 0.9f), _rng.RandfRange(-0.6f, 0.6f)), _rng.RandfRange(0.4f, 0.9f));
        }
    }

    /// <summary>Hazır modelin sade kopyası; collider verilirse çarpışır.</summary>
    private void Item(string name, Vector3 position, float yaw, Vector3? collider, int triangles)
    {
        var at = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(yaw)), position);
        foreach ((Mesh mesh, Transform3D local) in Slim(name, triangles)) Copy(mesh, at * local);
        if (collider is { } size) Collide(at * new Transform3D(Basis.Identity, Vector3.Up * size.Y * 0.5f), size);
    }

    /// <summary>Siper olan moloz öbeği: taranmış kiremit yığını, içinde beton parçaları, tahta ve demir.</summary>
    private void Pile(Vector3 center, float radius, float height, int count)
    {
        Spill(center, radius, height * 0.93f, count);
        Tiles(center, radius * 1.08f, height);
        Chunks(center, radius * 0.85f, 9, 0.45f, 1.15f, height * 0.45f);
        Collide(new Transform3D(Basis.Identity, center + Vector3.Up * height * 0.24f), new Vector3(radius * 1.25f, height * 0.48f, radius * 1.25f));
        Collide(new Transform3D(Basis.Identity, center + Vector3.Up * height * 0.62f), new Vector3(radius * 0.72f, height * 0.62f, radius * 0.72f));
    }

    /// <summary>
    /// Taranmış kiremit yıkıntısını öbeğin üstüne örter: taramanın kendi eğimi çıkarılır, kalan kiremit kabartısı
    /// öbeğin yüksekliğine eklenir; öbeğin dışında kalan kısmı atılır.
    /// </summary>
    private void Tiles(Vector3 center, float radius, float height)
    {
        const int cells = 9;
        const float scale = 0.62f;
        (Mesh scan, Transform3D local) = Slim("moloz_kiremit", 14000)[0];
        Godot.Collections.Array arrays = scan.SurfaceGetArrays(0);
        Vector3[] points = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array(), normals = arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
        int[] index = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
        for (int i = 0; i < points.Length; i++) points[i] = local * points[i];
        Aabb box = local * scan.GetAabb();
        var sum = new float[cells + 1, cells + 1];
        var weight = new float[cells + 1, cells + 1];
        (float U, float V) Cell(Vector3 p) => ((p.X - box.Position.X) / box.Size.X * cells, (p.Z - box.Position.Z) / box.Size.Z * cells);
        foreach (Vector3 p in points)
        {
            (float u, float v) = Cell(p);
            sum[Mathf.RoundToInt(u), Mathf.RoundToInt(v)] += p.Y;
            weight[Mathf.RoundToInt(u), Mathf.RoundToInt(v)]++;
        }
        float Level(Vector3 p)
        {
            (float u, float v) = Cell(p);
            int x = Mathf.Min((int)u, cells - 1), y = Mathf.Min((int)v, cells - 1);
            float total = 0f, all = 0f;
            for (int k = 0; k < 4; k++)
            {
                int i = x + (k & 1), j = y + (k >> 1);
                if (weight[i, j] == 0f) continue;
                float w = Mathf.Abs(1f - (k & 1) - (u - x)) * Mathf.Abs(1f - (k >> 1) - (v - y)) + 1e-4f;
                total += sum[i, j] / weight[i, j] * w;
                all += w;
            }
            return all > 0f ? total / all : 0f;
        }
        Vector3 middle = box.GetCenter();
        float turn = _rng.Randf() * Mathf.Tau;
        for (int i = 0; i < points.Length; i++)
        {
            float bump = (points[i].Y - Level(points[i])) * scale;
            Vector3 p = new Vector3(points[i].X - middle.X, 0f, points[i].Z - middle.Z).Rotated(Vector3.Up, turn) * scale;
            float r = new Vector2(p.X, p.Z).Length() / radius, v = Mathf.Max(0f, 1f - r);
            Vector3 slope = p.Normalized() * (r < 1f ? 6f * v * (1f - v) * height / radius : 0f);
            points[i] = new Vector3(p.X, height * v * v * (3f - 2f * v) + bump * Mathf.Min(1f, v * 5f) - 0.05f * (1f - Mathf.Min(1f, v * 4f)), p.Z);
            Vector3 n = (local.Basis * normals[i]).Normalized().Rotated(Vector3.Up, turn);
            normals[i] = (n + slope * n.Y).Normalized();
        }
        var kept = new List<int>();
        for (int i = 0; i < index.Length; i += 3)
            if (Mathf.Min(points[index[i]].Length(), points[index[i + 1]].Length()) < radius) kept.AddRange([index[i], index[i + 1], index[i + 2]]);
        arrays[(int)Mesh.ArrayType.Vertex] = points;
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        arrays[(int)Mesh.ArrayType.Index] = kept.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, scan.SurfaceGetMaterial(0));
        Copy(mesh, new Transform3D(Basis.Identity, center));
    }

    /// <summary>Taranmış beton parçaları; scale 1 iken yaklaşık 60 cm'dir.</summary>
    private void Chunks(Vector3 center, float radius, int count, float min, float max, float lift = 0f)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = _rng.Randf() * Mathf.Tau, r = Mathf.Sqrt(_rng.Randf()), scale = Mathf.Lerp(min, max, Mathf.Pow(_rng.Randf(), 2.2f));
            var turn = Basis.FromEuler(new Vector3(_rng.RandfRange(-0.4f, 0.4f), _rng.Randf() * Mathf.Tau, _rng.RandfRange(-0.4f, 0.4f)));
            Vector3 p = center + new Vector3(Mathf.Cos(angle) * r * radius, lift * (1f - r) - 0.12f * scale, Mathf.Sin(angle) * r * radius);
            Scatter("beton_parca", _rng.RandiRange(0, 3), 1100, new Transform3D(turn.Scaled(Vector3.One * scale), p));
        }
    }

    // ---------------------------------------------------------------- Klima, çöp, bitki

    private void Trash(Vector3 position)
    {
        for (int i = _rng.RandiRange(2, 4); i > 0; i--)
        {
            Vector3 p = position + new Vector3(_rng.RandfRange(-0.6f, 0.6f), 0f, _rng.RandfRange(-0.6f, 0.6f));
            foreach ((Mesh mesh, Transform3D local) in Parts("trashbag")) Copy(mesh, new Transform3D(Turned(_rng.RandfRange(0f, 360f), _rng.RandfRange(0.65f, 0.95f)), p) * local);
        }
        for (int i = _rng.RandiRange(1, 3); i > 0; i--)
            Scatter("cardboard_box_01", 0, 900, new Transform3D(Turned(_rng.RandfRange(0f, 360f), _rng.RandfRange(0.7f, 1.1f)), position + new Vector3(_rng.RandfRange(-1f, 1f), 0f, _rng.RandfRange(-1f, 1f))));
    }

    // ---------------------------------------------------------------- Lekeler

    /// <summary>Duvara ya da yere işlenmiş leke. kind: 0 is, 1 su akıntısı, 2 yağ. Yalnızca haritaya düşer.</summary>
    private void Stain(Vector3 position, float yaw, float width, float height, int kind, float strength, bool floor = false)
    {
        Basis turn = floor ? new Basis(Vector3.Up, Mathf.DegToRad(yaw)) : new Basis(Vector3.Up, Mathf.DegToRad(yaw)) * new Basis(Vector3.Right, Mathf.Pi * 0.5f);
        AddChild(new Decal
        {
            Transform = _side * new Transform3D(turn, position), Size = new Vector3(width, 0.36f, height), TextureAlbedo = Surfaces.Stains[kind],
            AlbedoMix = strength, UpperFade = 0.02f, LowerFade = 0.02f, NormalFade = 0.35f, CullMask = Surfaces.StainLayer,
            DistanceFadeEnabled = true, DistanceFadeBegin = 45f, DistanceFadeLength = 12f,
        });
    }

    // ---------------------------------------------------------------- Yerleşim
}
