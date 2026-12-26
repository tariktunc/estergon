using System;
using System.Collections.Generic;
using Godot;

namespace KasabaCephesi;

/// <summary>Kırık kenarlı şekiller: köşesi kopmuş beton, kenarı parçalanmış döşeme.</summary>
public partial class TownMap
{
    private sealed partial class Batch
    {
        /// <summary>Başka bir ağın parçalarını buna katar.</summary>
        public void Append(Batch other)
        {
            int start = _vertices.Count;
            _vertices.AddRange(other._vertices);
            _normals.AddRange(other._normals);
            _uvs.AddRange(other._uvs);
            _tangents.AddRange(other._tangents);
            _colors.AddRange(other._colors);
            _edges.AddRange(other._edges);
            foreach (int i in other._index) _index.Add(start + i);
        }

        /// <summary>
        /// Kenarları aşınmış, yer yer parça kopmuş beton blok. Kenar boyunca 14 cm'de bir kopma derinliği seçilir;
        /// yüzler bu girintili çizgide biter, aradaki kırık yüzde betonun içi görünür (CUSTOM0.z = -1).
        /// </summary>
        public void AddChipped(Transform3D at, Vector3 size, Color tint)
        {
            Vector3 h = size * 0.5f;
            float smallest = Mathf.Min(size.X, Mathf.Min(size.Y, size.Z)), limit = Mathf.Min(0.075f, smallest * 0.26f);
            int seed = Mathf.RoundToInt(at.Origin.X * 91f) + Mathf.RoundToInt(at.Origin.Y * 57f) * 31 + Mathf.RoundToInt(at.Origin.Z * 73f) * 97;
            Span<int> parts = stackalloc int[3];
            for (int k = 0; k < 3; k++) parts[k] = Mathf.Clamp(Mathf.RoundToInt(size[k] / 0.14f), 1, 100);
            var bite = new Vector2[12][];
            for (int e = 0; e < 12; e++)
            {
                bite[e] = new Vector2[parts[e / 4] + 1];
                for (int i = 0; i < bite[e].Length; i++)
                {
                    float roll = Grain(i, e, seed), deep = roll > 0.88f ? limit * Mathf.Lerp(0.45f, 1f, Grain(i, e, seed + 1)) : 0.006f + 0.012f * Grain(i, e, seed + 2);
                    bite[e][i] = new Vector2(deep * Mathf.Lerp(0.6f, 1.3f, Grain(i, e, seed + 3)), deep * Mathf.Lerp(0.6f, 1.3f, Grain(i, e, seed + 4)));
                    bite[e][i] = bite[e][i].Clamp(Vector2.Zero, Vector2.One * limit);
                }
            }
            // k ekseni boyunca giden kenar; a ve b öteki eksenlerin yönü (0 eksi, 1 artı). X a eksenindeki, Y b eksenindeki girinti.
            Vector2 Bite(int k, int a, int b, int i) => bite[k * 4 + a * 2 + b][i];
            var parts0 = (parts[0], parts[1], parts[2]);
            int Count(int k) => k == 0 ? parts0.Item1 : k == 1 ? parts0.Item2 : parts0.Item3;

            // n yüzünün, u ekseni boyunca giden (v = sv) kenarındaki i. noktası; first: u = n + 1, değilse u = n + 2
            Vector3 Rim(int n, int sn, bool first, int side, int i)
            {
                int u = first ? (n + 1) % 3 : (n + 2) % 3, v = first ? (n + 2) % 3 : (n + 1) % 3;
                float Inset(int s, int j) => first ? Bite(u, s, sn, j).X : Bite(u, sn, s, j).Y; // v yönünde
                float Across(int s) => first ? Bite(v, sn, s, side * Count(v)).Y : Bite(v, s, sn, side * Count(v)).X; // u yönünde
                Vector3 p = default;
                p[n] = sn == 1 ? h[n] : -h[n];
                p[v] = (side == 1 ? 1f : -1f) * (h[v] - Inset(side, i));
                p[u] = i == 0 ? -h[u] + Across(0) : i == Count(u) ? h[u] - Across(1) : -h[u] + size[u] * i / Count(u);
                return p;
            }
            void Broken(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
            {
                if ((c - a).Cross(d - b).Dot(outward) < 0f) (b, d) = (d, b);
                if ((c - a).Cross(d - b).LengthSquared() > 1e-12f) Face(at * a, at * b, at * c, at * d, tint, new Vector4(0f, 0f, -1f, 0f));
            }

            for (int n = 0; n < 3; n++)
            for (int sn = 0; sn < 2; sn++)
            {
                int u = (n + 1) % 3, v = (n + 2) % 3;
                Vector3 normal = Vector3.Zero;
                normal[n] = sn * 2 - 1;
                Vector3 across = n == 0 ? new Vector3(0f, 0f, -normal.X) : n == 2 ? new Vector3(normal.Z, 0f, 0f) : Vector3.Right, up = normal.Cross(across);
                Vector3 wn = at.Basis * normal, wa = at.Basis * across, wu = at.Basis * up;
                float ha = Mathf.Abs(across.Dot(h)), hu = Mathf.Abs(up.Dot(h)), margin = limit + 0.004f;
                int Put(Vector3 p)
                {
                    Vector3 w = at * p;
                    Vertex(w, wn, new Vector2(w.Dot(wa), -w.Dot(wu)), wa, tint, new Vector4(p.Dot(across), p.Dot(up), ha, hu));
                    return _vertices.Count - 1;
                }
                Vector3 middle = Vector3.Zero;
                middle[n] = normal[n] * h[n];
                int hub = Put(middle);
                void Flat(int a, int b, int c)
                {
                    if ((_vertices[b] - _vertices[a]).Cross(_vertices[c] - _vertices[a]).Dot(wn) > 0f) Triangle(a, c, b); else Triangle(a, b, c);
                }
                for (int edge = 0; edge < 4; edge++)
                {
                    bool first = edge < 2;
                    int side = edge % 2, along = first ? u : v, other = first ? v : u;
                    int outer = 0, inner = 0;
                    for (int i = 0; i <= Count(along); i++)
                    {
                        Vector3 p = Rim(n, sn, first, side, i), q = p;
                        q[other] = (side * 2 - 1) * (h[other] - margin);
                        q[along] = Mathf.Clamp(p[along], -h[along] + margin, h[along] - margin);
                        int o = Put(p), t = Put(q);
                        if (i > 0)
                        {
                            Flat(outer, o, t);
                            Flat(outer, t, inner);
                            Flat(hub, inner, t);
                        }
                        (outer, inner) = (o, t);
                    }
                }
            }
            for (int k = 0; k < 3; k++)
            for (int sa = 0; sa < 2; sa++)
            for (int sb = 0; sb < 2; sb++)
                for (int i = 0; i < parts[k]; i++)
                {
                    int a = (k + 1) % 3, b = (k + 2) % 3;
                    Vector3 outward = Vector3.Zero;
                    outward[a] = sa * 2 - 1;
                    outward[b] = sb * 2 - 1;
                    Broken(Rim(b, sb, true, sa, i), Rim(b, sb, true, sa, i + 1), Rim(a, sa, false, sb, i + 1), Rim(a, sa, false, sb, i), outward);
                }
            for (int c = 0; c < 8; c++)
            {
                int x = c & 1, y = c >> 1 & 1, z = c >> 2;
                Vector3 p = Rim(0, x, true, z, y * parts[1]), q = Rim(1, y, true, x, z * parts[2]), r = Rim(2, z, true, y, x * parts[0]);
                Broken(p, q, r, r, new Vector3(x * 2 - 1, y * 2 - 1, z * 2 - 1));
            }
        }

        /// <summary>
        /// Bir ucu kopmuş döşeme. at: X genişlik (ortalı), Z uzunluk (0 sağlam uç), Y kalınlığın ortası.
        /// cut her adımda üst yüzün, lip alt yüzün geri çekilmesidir; aradaki kopuk yüz iki sıra kırık düzlemden oluşur.
        /// </summary>
        public void AddSlab(Transform3D at, float width, float thick, float[] cut, float[] lip, float length, Color tint, int seed)
        {
            int n = cut.Length - 1;
            float t = thick * 0.5f;
            Vector3 P(int k, float y, float z) => at * new Vector3(-width * 0.5f + width * k / n, y, z);
            var broken = new Vector4(0f, 0f, -1f, 0f);
            for (int k = 0; k < n; k++)
            {
                float a = length - cut[k], b = length - cut[k + 1], c = length - lip[k], d = length - lip[k + 1];
                float ma = Mathf.Max(a, c) + 0.05f * (Grain(k, 1, seed) - 0.6f), mb = Mathf.Max(b, d) + 0.05f * (Grain(k + 1, 1, seed) - 0.6f);
                float ya = t * (Grain(k, 2, seed) - 0.5f), yb = t * (Grain(k + 1, 2, seed) - 0.5f);
                Face(P(k, t, 0f), P(k, t, a), P(k + 1, t, b), P(k + 1, t, 0f), tint);
                Face(P(k, -t, c), P(k, -t, 0f), P(k + 1, -t, 0f), P(k + 1, -t, d), tint);
                Face(P(k, ya, ma), P(k + 1, yb, mb), P(k + 1, t, b), P(k, t, a), tint, broken);
                Face(P(k, -t, c), P(k + 1, -t, d), P(k + 1, yb, mb), P(k, ya, ma), tint, broken);
            }
            Face(P(0, -t, 0f), P(0, -t, length - lip[0]), P(0, t, length - cut[0]), P(0, t, 0f), tint);
            Face(P(n, -t, length - lip[n]), P(n, -t, 0f), P(n, t, 0f), P(n, t, length - cut[n]), tint);
            Face(P(n, -t, 0f), P(0, -t, 0f), P(0, t, 0f), P(n, t, 0f), tint);
        }
    }

    private static float Grain(int x, int y, int seed)
    {
        uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
        h = (h ^ (h >> 13)) * 1274126177u;
        return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
    }

    /// <summary>Yumuşak rastgele yüzey, 0…1.</summary>
    private static float Rough(float x, float y, int seed, int octaves = 1)
    {
        float sum = 0f, weight = 1f, total = 0f;
        for (int o = 0; o < octaves; o++)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Mathf.Lerp(Grain(xi, yi, seed), Grain(xi + 1, yi, seed), fx), b = Mathf.Lerp(Grain(xi, yi + 1, seed), Grain(xi + 1, yi + 1, seed), fx);
            sum += Mathf.Lerp(a, b, fy) * weight;
            total += weight;
            (x, y, weight, seed) = (x * 2.03f, y * 2.03f, weight * 0.5f, seed + 101);
        }
        return sum / total;
    }

    // ---------------------------------------------------------------- Kopmuş döşemeler

    private void Slab(Transform3D local, float width, float length, float thick, float bite, Skin skin)
    {
        Transform3D world = _side * local;
        int steps = Mathf.Max(4, Mathf.RoundToInt(width / 0.14f)), seed = Mathf.RoundToInt(world.Origin.X * 13f) + Mathf.RoundToInt(world.Origin.Z * 29f) * 7;
        var cut = new float[steps + 1];
        var lip = new float[steps + 1];
        for (int k = 0; k <= steps; k++)
        {
            float x = width * k / steps;
            cut[k] = bite * Mathf.Clamp((Rough(x * 1.1f, 0.5f, seed, 3) - 0.5f) * 1.9f + 0.55f, 0.03f, 1f);
            lip[k] = Mathf.Max(0f, cut[k] + 0.14f * (Rough(x * 3f, 4.5f, seed, 2) - 0.75f));
        }
        BatchOf(skin.Material, world.Origin).AddSlab(world, width, thick, cut, lip, length, skin.Tint, seed);
        Vector3 outward = local.Basis.Z;
        for (int k = 1; k < steps; k++) // Kopuk uçtan çıkan demirler
            if (_rng.Randf() < 0.32f) BentRod(local * new Vector3(width * k / steps - width * 0.5f, 0f, length - cut[k] - 0.03f), outward, _rng.RandfRange(0.3f, 1.0f));
    }

    private static Skin Rust => Painted("5a3a28");

    /// <summary>Döşemeden dışarı uzayıp aşağı bükülen demir.</summary>
    private void BentRod(Vector3 from, Vector3 outward, float length)
    {
        Vector3 a = from + outward * length * 0.4f + Vector3.Down * length * _rng.RandfRange(-0.05f, 0.12f);
        Vector3 b = a + outward * length * 0.35f + Vector3.Down * length * _rng.RandfRange(0.1f, 0.5f);
        Line(from, a, 0.018f, Rust);
        Line(a, b, 0.018f, Rust);
        Line(b, b + outward * length * 0.12f + Vector3.Down * length * _rng.RandfRange(0.1f, 0.5f), 0.018f, Rust);
    }
}
