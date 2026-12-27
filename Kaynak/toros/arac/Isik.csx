using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

/// <summary>Kutu ağacı: ışın-üçgen kesişimi. Cam istenirse geçirgendir; yazı levhasının boşluğu her zaman geçirgendir.</summary>
sealed class Tree
{
    struct Node { public V3 Min; public int Left; public V3 Max; public int Count; }
    struct Face { public V3 A, E1, E2; public int Id; public int Kind; }
    readonly Node[] _n; readonly Face[] _f; int _used; public readonly V3[] Normals; public Func<int, float, float, bool>? Clear;

    public Tree(V3[] v, byte[] kind)
    {
        int n = v.Length / 3; var id = Enumerable.Range(0, n).ToArray(); _n = new Node[n * 2 + 1]; var c = new V3[n]; var lo = new V3[n]; var hi = new V3[n]; Normals = new V3[n];
        for (int i = 0; i < n; i++) { lo[i] = V3.Min(v[i * 3], V3.Min(v[i * 3 + 1], v[i * 3 + 2])); hi[i] = V3.Max(v[i * 3], V3.Max(v[i * 3 + 1], v[i * 3 + 2])); c[i] = (lo[i] + hi[i]) * .5f; Normals[i] = V3.Normalize(V3.Cross(v[i * 3 + 1] - v[i * 3], v[i * 3 + 2] - v[i * 3])); }
        _used = 1; Split(0, 0, n, id, lo, hi, c); _f = [.. id.Select(t => new Face { A = v[t * 3], E1 = v[t * 3 + 1] - v[t * 3], E2 = v[t * 3 + 2] - v[t * 3], Id = t, Kind = kind[t] })];
    }

    void Split(int node, int from, int count, int[] id, V3[] lo, V3[] hi, V3[] c)
    {
        V3 mn = new(1e9f), mx = new(-1e9f), cn = mn, cx = mx; for (int i = from; i < from + count; i++) { int t = id[i]; mn = V3.Min(mn, lo[t]); mx = V3.Max(mx, hi[t]); cn = V3.Min(cn, c[t]); cx = V3.Max(cx, c[t]); }
        ref Node nd = ref _n[node]; nd.Min = mn; nd.Max = mx; if (count <= 4) { nd.Left = from; nd.Count = count; return; }
        float best = 1e30f, cut = 0; int axis = 0; const int B = 14; Span<int> num = stackalloc int[B]; Span<V3> bl = stackalloc V3[B], bh = stackalloc V3[B]; Span<float> right = stackalloc float[B]; static float Area(V3 a, V3 b) { V3 d = b - a; return d.X * d.Y + d.Y * d.Z + d.Z * d.X; }
        for (int x = 0; x < 3; x++)
        {
            float w = cx[x] - cn[x]; if (w < 1e-5f) continue; for (int b = 0; b < B; b++) { num[b] = 0; bl[b] = new(1e9f); bh[b] = new(-1e9f); }
            for (int i = from; i < from + count; i++) { int t = id[i], b = Math.Min(B - 1, (int)((c[t][x] - cn[x]) / w * B)); num[b]++; bl[b] = V3.Min(bl[b], lo[t]); bh[b] = V3.Max(bh[b], hi[t]); }
            V3 l = new(1e9f), h = new(-1e9f); int k = 0; for (int b = B - 1; b > 0; b--) { l = V3.Min(l, bl[b]); h = V3.Max(h, bh[b]); k += num[b]; right[b] = k == 0 ? 0 : Area(l, h) * k; }
            l = new(1e9f); h = new(-1e9f); k = 0; for (int b = 0; b < B - 1; b++) { l = V3.Min(l, bl[b]); h = V3.Max(h, bh[b]); k += num[b]; if (k == 0 || k == count) continue; float cost = Area(l, h) * k + right[b + 1]; if (cost < best) { best = cost; axis = x; cut = cn[x] + w * (b + 1) / B; } }
        }
        int mid = from; if (best < 1e30f) for (int i = from; i < from + count; i++) if (c[id[i]][axis] < cut) { (id[i], id[mid]) = (id[mid], id[i]); mid++; }
        if (mid == from || mid == from + count) mid = from + count / 2;
        int left = _used; _used += 2; nd.Left = left; nd.Count = 0; Split(left, from, mid - from, id, lo, hi, c); Split(left + 1, mid, from + count - mid, id, lo, hi, c);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static float Enter(in Node n, V3 o, V3 inv, float far)
    {
        V3 a = (n.Min - o) * inv, b = (n.Max - o) * inv, l = V3.Min(a, b), h = V3.Max(a, b); float t0 = MathF.Max(l.X, MathF.Max(l.Y, MathF.Max(l.Z, 0f))), t1 = MathF.Min(h.X, MathF.Min(h.Y, MathF.Min(h.Z, far))); return t0 <= t1 ? t0 : float.MaxValue;
    }

    /// <summary>En yakın üçgen; yoksa -1. any: ilk bulunanda dur. pass: cam ışığı geçirir.</summary>
    [SkipLocalsInit]
    public int Hit(V3 o, V3 d, ref float far, out float u, out float v, bool any = false, bool pass = false)
    {
        u = v = 0; int found = -1; Span<int> stack = stackalloc int[72]; int top = 0, node = 0; V3 inv = new(1f / (MathF.Abs(d.X) < 1e-9f ? 1e-9f : d.X), 1f / (MathF.Abs(d.Y) < 1e-9f ? 1e-9f : d.Y), 1f / (MathF.Abs(d.Z) < 1e-9f ? 1e-9f : d.Z)); if (Enter(_n[0], o, inv, far) == float.MaxValue) return -1;
        while (true)
        {
            ref Node nd = ref _n[node];
            if (nd.Count == 0)
            {
                int l = nd.Left; float a = Enter(_n[l], o, inv, far), b = Enter(_n[l + 1], o, inv, far); if (a > b) { (a, b) = (b, a); node = l + 1; if (b < float.MaxValue) stack[top++] = l; } else { node = l; if (b < float.MaxValue) stack[top++] = l + 1; }
                if (a < float.MaxValue) continue;
            }
            else for (int i = nd.Left; i < nd.Left + nd.Count; i++)
            {
                ref Face t = ref _f[i]; V3 p = V3.Cross(d, t.E2); float det = V3.Dot(t.E1, p); if (MathF.Abs(det) < 1e-13f) continue; float f = 1f / det; V3 s = o - t.A; float uu = V3.Dot(s, p) * f; if (uu < 0 || uu > 1) continue; V3 q = V3.Cross(s, t.E1); float vv = V3.Dot(d, q) * f; if (vv < 0 || uu + vv > 1) continue;
                float at = V3.Dot(t.E2, q) * f; if (at < 1e-4f || at >= far) continue; if (t.Kind != 0 && (t.Kind == 1 ? pass : Clear!(t.Id, uu, vv))) continue; far = at; u = uu; v = vv; found = t.Id; if (any) return found;
            }
            do { if (top == 0) return found; node = stack[--top]; } while (Enter(_n[node], o, inv, far) == float.MaxValue);
        }
    }
}

/// <summary>Açık, temiz dağ göğü: güneş tam güneyde, yüksek; iki takımın yarısı aynı ışığı alır. Değerler ışıma/pi birimindedir.</summary>
static class Sky
{
    public static readonly V3 Sun = V3.Normalize(City.Flat ? new(-.30f, 1f, .24f) : new(0f, .7660f, .6428f)), SunColor = new V3(3.25f, 2.92f, 2.46f), X = V3.Normalize(V3.Cross(V3.UnitY, Sun)), Y = V3.Cross(Sun, X);
    static float H(int x, int y) { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; }
    static float Ns(float x, float y) { int a = (int)MathF.Floor(x), b = (int)MathF.Floor(y); float u = x - a, v = y - b; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); return (H(a, b) * (1 - u) + H(a + 1, b) * u) * (1 - v) + (H(a, b + 1) * (1 - u) + H(a + 1, b + 1) * u) * v; }
    /// <summary>Bulutsuz gök: ışık hesabında kullanılır.</summary>
    public static V3 Plain(V3 d)
    {
        if (d.Y < 0) return new(.34f, .29f, .21f); float k = MathF.Pow(1f - d.Y, 3.2f), s = MathF.Max(0, V3.Dot(d, Sun)); return V3.Lerp(new(.15f, .36f, .90f), new(.76f, .88f, 1.04f), k) + new V3(1f, .85f, .62f) * (.22f * MathF.Pow(s, 8f) + .5f * MathF.Pow(s, 90f));
    }
    public static V3 Seen(V3 d, bool sun = false)
    {
        V3 c = Plain(d); if (d.Y > .02f) { float x = d.X / (d.Y + .18f) * 1.1f + 3.7f, z = d.Z / (d.Y + .18f) * 1.9f + 8.1f, n = 0, a = .5f; for (int i = 0; i < 6; i++) { n += Ns(x, z) * a; a *= .52f; x = x * 2.03f + 1.7f; z = z * 2.03f + 9.2f; } float q = Math.Clamp((n - .53f) / .30f, 0, 1); q = q * q * (3 - 2 * q) * Math.Clamp((d.Y - .02f) * 7f, 0, 1) * .75f; c = V3.Lerp(c, new(1.35f, 1.33f, 1.30f), q); }
        if (sun && V3.Dot(d, Sun) > .99996f) c += new V3(60f, 54f, 44f); return c;
    }
}

static class Bake
{
    public static int Threads = 6; static int[] _part = [], _first = [];
    public static void Index(Batch[] parts) { int n = parts.Sum(p => p.I.Count / 3), t = 0; _part = new int[n]; _first = new int[n]; for (int p = 0; p < parts.Length; p++) for (int i = 0; i < parts[p].I.Count; i += 3) { _part[t] = p; _first[t++] = i; } }
    public static (Batch B, int I, int J, int K) Of(Batch[] parts, int hit) { Batch q = parts[_part[hit]]; int f = _first[hit]; return (q, q.I[f], q.I[f + 1], q.I[f + 2]); }
    public static int PartOf(int hit) => _part[hit];

    /// <summary>Bir noktanın çıkardığı kaba ışık: pişmiş ışık + güneş, malzemenin ortalama rengiyle.</summary>
    public static V3 Bounce(Tree tree, Batch[] parts, int hit, V3 pos, V3 way, float u, float v)
    {
        var (q, a, b, c) = Of(parts, hit); Skin s = K.Skins[q.Skin]; float w = 1 - u - v; V3 face = tree.Normals[hit]; if (V3.Dot(face, way) > 0) face = -face; V3 light = q.L[a] * w + q.L[b] * u + q.L[c] * v; float k = V3.Dot(face, Sky.Sun);
        if (k > 0) { float far = 300f; if (tree.Hit(pos + face * .02f, Sky.Sun, ref far, out _, out _, true, true) < 0) light += Sky.SunColor * k; } return s.Mean * (q.C[a] * w + q.C[b] * u + q.C[c] * v) * light + s.Glow;
    }

    public static void Run(Tree tree, Batch[] parts, int rays, int bounces)
    {
        var dirs = new V3[rays]; for (int i = 0; i < rays; i++) { float u = (i + .5f) / rays, a = i * 2.399963f; dirs[i] = new(MathF.Cos(a) * MathF.Sqrt(u), MathF.Sin(a) * MathF.Sqrt(u), MathF.Sqrt(1f - u)); }
        foreach (Batch p in parts) p.L = new V3[p.P.Count]; var next = parts.Select(p => new V3[p.P.Count]).ToArray(); var bad = parts.Select(p => new bool[p.P.Count]).ToArray();
        // Her köşe kendi yüzeyinin ortasına doğru bir parmak çekilir: komşu duvarın içinden bakmasın
        var from = parts.Select(p => { var s = new V3[p.P.Count]; var n = new int[p.P.Count]; for (int i = 0; i < p.I.Count; i += 3) { V3 m = (p.P[p.I[i]] + p.P[p.I[i + 1]] + p.P[p.I[i + 2]]) / 3; for (int k = 0; k < 3; k++) { s[p.I[i + k]] += m; n[p.I[i + k]]++; } } for (int i = 0; i < s.Length; i++) { V3 pull = n[i] == 0 ? default : s[i] / n[i] - p.P[i]; float len = pull.Length(); s[i] = p.P[i] + pull * MathF.Min(.35f, .10f / MathF.Max(len, 1e-3f)) + p.N[i] * .03f; } return s; }).ToArray();
        var jobs = parts.SelectMany((p, i) => Enumerable.Range(0, (p.P.Count + 255) / 256).Select(b => (i, b * 256))).ToArray();
        for (int round = 0; round < bounces; round++)
        {
            Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = Threads }, job =>
            {
                Batch part = parts[job.i]; if (part.Skin == "cam") return; bool thin = part.Skin is "ot" or "yaprak";
                for (int k = job.Item2; k < Math.Min(job.Item2 + 256, part.P.Count); k++)
                {
                    V3 n = part.N[k], o = from[job.i][k], x = V3.Normalize(V3.Cross(MathF.Abs(n.Y) > .9f ? V3.UnitX : V3.UnitY, n)), y = V3.Cross(n, x), sum = default; int back = 0; int count = thin ? rays / 4 : rays, stride = thin ? 4 : 1;
                    for (int r = 0; r < count; r++) { V3 d = dirs[r * stride]; V3 way = x * d.X + y * d.Y + n * d.Z; float far = 400f; int hit = tree.Hit(o, way, ref far, out float u, out float v, false, true); if (hit < 0) { sum += Sky.Plain(way); continue; } if (V3.Dot(tree.Normals[hit], way) > 0 && far < 1.5f && parts[_part[hit]].Skin is not ("ot" or "yaprak")) { back++; continue; } sum += Bounce(tree, parts, hit, o + way * far, way, u, v); }
                    bad[job.i][k] = !thin && back > count * .35f; next[job.i][k] = sum / Math.Max(1, count - back);
                }
            });
            for (int p = 0; p < parts.Length; p++) { Mend(parts[p], bad[p], next[p]); (parts[p].L, next[p]) = (next[p], parts[p].L); }
        }
    }

    static void Mend(Batch p, bool[] bad, V3[] glow)
    {
        for (int i = 0; i < p.P.Count;) { int j = i; while (j < p.P.Count && p.Group[j] == p.Group[i]) j++; for (int k = i; k < j; k++) { if (!bad[k]) continue; int best = -1; float near = 1e9f; for (int m = i; m < j; m++) if (!bad[m] && V3.DistanceSquared(p.P[m], p.P[k]) is var d && d < near) { near = d; best = m; } if (best >= 0) glow[k] = glow[best]; } i = j; }
    }
}
