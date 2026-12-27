/// <summary>Kutu ağacı: ışın-üçgen kesişimi. İki yüzü de görür.</summary>
sealed class Tree
{
    readonly V3[] _a, _e1, _e2; readonly int[] _id; readonly V3[] _min, _max; readonly int[] _left, _count; int _n;
    public readonly int[] Tag; public Func<int, float, float, bool>? Clear; public bool[]? Holed;

    public Tree(V3[] v, int[] tag)
    {
        int n = v.Length / 3; Tag = tag; _a = new V3[n]; _e1 = new V3[n]; _e2 = new V3[n]; _id = [.. Enumerable.Range(0, n)];
        _min = new V3[n * 2 + 1]; _max = new V3[n * 2 + 1]; _left = new int[n * 2 + 1]; _count = new int[n * 2 + 1];
        var c = new V3[n]; var lo = new V3[n]; var hi = new V3[n];
        for (int i = 0; i < n; i++) { _a[i] = v[i * 3]; _e1[i] = v[i * 3 + 1] - v[i * 3]; _e2[i] = v[i * 3 + 2] - v[i * 3]; lo[i] = V3.Min(v[i * 3], V3.Min(v[i * 3 + 1], v[i * 3 + 2])); hi[i] = V3.Max(v[i * 3], V3.Max(v[i * 3 + 1], v[i * 3 + 2])); c[i] = (lo[i] + hi[i]) * 0.5f; }
        _n = 1; Split(0, 0, n, lo, hi, c);
    }

    void Split(int node, int from, int count, V3[] lo, V3[] hi, V3[] c)
    {
        V3 mn = new(1e9f), mx = new(-1e9f), cn = mn, cx = mx;
        for (int i = from; i < from + count; i++) { int t = _id[i]; mn = V3.Min(mn, lo[t]); mx = V3.Max(mx, hi[t]); cn = V3.Min(cn, c[t]); cx = V3.Max(cx, c[t]); }
        _min[node] = mn; _max[node] = mx;
        if (count <= 4) { _left[node] = from; _count[node] = count; return; }
        float best = 1e30f; int axis = 0; float cut = 0f; const int B = 12; Span<int> num = stackalloc int[B]; Span<V3> bl = stackalloc V3[B], bh = stackalloc V3[B]; Span<float> right = stackalloc float[B];
        static float Area(V3 a, V3 b) { V3 d = b - a; return d.X * d.Y + d.Y * d.Z + d.Z * d.X; }
        for (int x = 0; x < 3; x++)
        {
            float w = cx[x] - cn[x]; if (w < 1e-5f) continue;
            for (int b = 0; b < B; b++) { num[b] = 0; bl[b] = new(1e9f); bh[b] = new(-1e9f); }
            for (int i = from; i < from + count; i++) { int t = _id[i], b = Math.Min(B - 1, (int)((c[t][x] - cn[x]) / w * B)); num[b]++; bl[b] = V3.Min(bl[b], lo[t]); bh[b] = V3.Max(bh[b], hi[t]); }
            V3 l = new(1e9f), h = new(-1e9f); int k = 0;
            for (int b = B - 1; b > 0; b--) { l = V3.Min(l, bl[b]); h = V3.Max(h, bh[b]); k += num[b]; right[b] = k == 0 ? 0 : Area(l, h) * k; }
            l = new(1e9f); h = new(-1e9f); k = 0;
            for (int b = 0; b < B - 1; b++) { l = V3.Min(l, bl[b]); h = V3.Max(h, bh[b]); k += num[b]; if (k == 0 || k == count) continue; float cost = Area(l, h) * k + right[b + 1]; if (cost < best) { best = cost; axis = x; cut = cn[x] + w * (b + 1) / B; } }
        }
        int mid = from;
        if (best < 1e30f) for (int i = from; i < from + count; i++) if (c[_id[i]][axis] < cut) { (_id[i], _id[mid]) = (_id[mid], _id[i]); mid++; }
        if (mid == from || mid == from + count) { mid = from + count / 2; Array.Sort(_id, from, count, Comparer<int>.Create((p, q) => (c[p].X + c[p].Z).CompareTo(c[q].X + c[q].Z))); }
        int left = _n; _n += 2; _left[node] = left; _count[node] = 0;
        Split(left, from, mid - from, lo, hi, c); Split(left + 1, mid, from + count - mid, lo, hi, c);
    }

    /// <summary>En yakın üçgen; yoksa -1. any açıkken ilk bulunanda durur.</summary>
    public int Hit(V3 o, V3 d, ref float far, out float u, out float v, bool any = false)
    {
        u = v = 0; int found = -1; Span<int> stack = stackalloc int[64]; int top = 0; stack[top++] = 0; V3 inv = new(1f / (MathF.Abs(d.X) < 1e-9f ? 1e-9f : d.X), 1f / (MathF.Abs(d.Y) < 1e-9f ? 1e-9f : d.Y), 1f / (MathF.Abs(d.Z) < 1e-9f ? 1e-9f : d.Z));
        while (top > 0)
        {
            int node = stack[--top]; if (Enter(node, o, inv, far) > far) continue;
            while (_count[node] == 0)
            {
                int l = _left[node]; float a = Enter(l, o, inv, far), b = Enter(l + 1, o, inv, far);
                if (a > b) { (a, b) = (b, a); node = l + 1; l = l; if (b <= far) stack[top++] = l; } else { node = l; if (b <= far) stack[top++] = l + 1; }
                if (a > far) { node = -1; break; }
            }
            if (node < 0) continue;
            for (int i = _left[node]; i < _left[node] + _count[node]; i++)
            {
                int t = _id[i]; V3 p = V3.Cross(d, _e2[t]); float det = V3.Dot(_e1[t], p); if (MathF.Abs(det) < 1e-12f) continue;
                float f = 1f / det; V3 s = o - _a[t]; float uu = V3.Dot(s, p) * f; if (uu < 0 || uu > 1) continue; V3 q = V3.Cross(s, _e1[t]); float vv = V3.Dot(d, q) * f; if (vv < 0 || uu + vv > 1) continue;
                float at = V3.Dot(_e2[t], q) * f; if (at < 1e-4f || at >= far) continue;
                if (Holed is not null && Holed[t] && Clear!(t, uu, vv)) continue;
                far = at; u = uu; v = vv; found = t; if (any) return t;
            }
        }
        return found;
    }

    float Enter(int n, V3 o, V3 inv, float far)
    {
        V3 a = (_min[n] - o) * inv, b = (_max[n] - o) * inv, l = V3.Min(a, b), h = V3.Max(a, b);
        float t0 = MathF.Max(l.X, MathF.Max(l.Y, MathF.Max(l.Z, 0f))), t1 = MathF.Min(h.X, MathF.Min(h.Y, h.Z)); return t0 <= t1 ? t0 : float.MaxValue;
    }

    public V3 Normal(int t) => V3.Normalize(V3.Cross(_e1[t], _e2[t]));
}

/// <summary>Açık yaz öğleni: hesapla çizilen gök, seyrek yumuşak bulut, güneydoğudan yüksek güneş.</summary>
static class Gok
{
    public static readonly V3 Gunes = V3.Normalize(K.Kus ? new V3(0.16f, 1f, 0.20f) : new V3(0.52f, 0.92f, 0.56f)), GunesRenk = new(2.75f, 2.50f, 2.12f); const int W = 1024, H = 512; static readonly V3[] _t = new V3[W * H];
    static float G(int x, int y, int k) { uint h = (uint)(x * 374761393 + y * 668265263 + k * 1274126177); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f; }
    static float N2(float x, float y, int k) { int i = (int)Floor(x), j = (int)Floor(y); float u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); return (G(i, j, k) * (1 - u) + G(i + 1, j, k) * u) * (1 - v) + (G(i, j + 1, k) * (1 - u) + G(i + 1, j + 1, k) * u) * v; }
    static float Bulut(float x, float y) { float s = 0, a = 0.5f; for (int o = 0; o < 6; o++) { s += a * N2(x, y, o); x = x * 2.03f + 7.1f; y = y * 2.03f + 3.3f; a *= 0.5f; } return s; }
    static V3 Hesap(V3 d)
    {
        float y = d.Y; if (y < 0) return new V3(0.34f, 0.46f, 0.52f) * 0.8f; V3 ust = new(0.115f, 0.265f, 0.62f), ufuk = new(0.56f, 0.73f, 0.90f); V3 c = V3.Lerp(ufuk, ust, Pow(Min(1, y * 1.05f), 0.48f)) * 1.12f; float g = Max(0, V3.Dot(d, Gunes)); c += new V3(1f, 0.92f, 0.78f) * (0.25f * Pow(g, 24) + 0.6f * Pow(g, 220));
        float k = 1f / (y + 0.10f), b = Bulut(d.X * k * 0.85f + 11.3f, d.Z * k * 0.85f + 4.7f), o = Math.Clamp((b - 0.52f) / 0.20f, 0, 1); o = o * o * (3 - 2 * o) * Math.Clamp(y * 7f, 0, 1); V3 bul = V3.Lerp(new(1.32f, 1.33f, 1.34f), new(0.92f, 0.97f, 1.05f), Math.Clamp((b - 0.62f) * 4, 0, 1)); return V3.Lerp(c, bul, o * 0.82f);
    }
    public static void Hazirla() { Parallel.For(0, H, new ParallelOptions { MaxDegreeOfParallelism = Ayar.Is }, j => { for (int i = 0; i < W; i++) { float t = PI * (j + 0.5f) / H, f = Tau * (i + 0.5f) / W; _t[j * W + i] = Hesap(new(Sin(t) * Cos(f), Cos(t), Sin(t) * Sin(f))); } }); }
    /// <summary>Gölgeyi dolduran gök ışığı: beyaz dengesi yapılmış ve biraz güçlü, gölgeler morarmaz.</summary>
    public static V3 Ortam(V3 d) { V3 c = Bak(d); float g = c.X * 0.3f + c.Y * 0.55f + c.Z * 0.15f; return V3.Lerp(c, new V3(1.03f, 1.0f, 0.97f) * g, 0.55f) * 1.35f; }
    public static V3 Bak(V3 d) { float x = Atan2(d.Z, d.X) / Tau; x -= Floor(x); float u = x * W - 0.5f, v = Acos(Math.Clamp(d.Y, -1, 1)) / PI * H - 0.5f; int i = (int)Floor(u), j = (int)Floor(v); u -= i; v -= j; V3 P(int a, int b) => _t[Math.Clamp(b, 0, H - 1) * W + (a + W) % W]; return V3.Lerp(V3.Lerp(P(i, j), P(i + 1, j), u), V3.Lerp(P(i, j + 1), P(i + 1, j + 1), u), v); }
}
static class Ayar { public static int Is = 6; /** Resmin ham ışığını da yaz (kart.py oyunun renk düzenini ona uygular) */ public static bool Ham; }

/// <summary>Sahnenin ışın ağaçları ve yüzey bilgisi. Cam ayrı ağaçtadır; gölge ve dolaylı ışık camdan geçer.</summary>
sealed class Dunya
{
    public readonly Tree Kati, Cam; public readonly Yuzey[] Y; readonly int[] _p, _f, _cp, _cf;
    public Dunya(Yuzey[] y, bool uzak = true)
    {
        Y = y; (Kati, _p, _f) = Kur(y.Select((q, i) => (q, i)).Where(q => q.q.Mat.Tur != "cam" && (uzak || q.q.Karo != 100))); (Cam, _cp, _cf) = Kur(y.Select((q, i) => (q, i)).Where(q => q.q.Mat.Tur == "cam"));
    }
    static (Tree, int[], int[]) Kur(IEnumerable<(Yuzey q, int i)> l)
    {
        var v = new List<V3>(); var p = new List<int>(); var f = new List<int>(); var d = new List<bool>(); var uv = new List<(V2, V2, V2)>(); var tex = new List<Doku?>();
        foreach ((Yuzey q, int no) in l) { bool del = q.Mat.Tur is "yaprak" or "yazi"; Doku? t = del ? Doku.Al(q.Mat.Doku!, "renk") : null; for (int i = 0; i < q.I.Count; i += 3) { v.Add(q.P[q.I[i]]); v.Add(q.P[q.I[i + 1]]); v.Add(q.P[q.I[i + 2]]); p.Add(no); f.Add(i); d.Add(del); uv.Add(del ? (q.Uv[q.I[i]], q.Uv[q.I[i + 1]], q.Uv[q.I[i + 2]]) : default); tex.Add(t); } }
        var u = uv.ToArray(); var tx = tex.ToArray(); return (new Tree([.. v], [.. p]) { Holed = [.. d], Clear = (t, a, b) => { V2 q = u[t].Item1 * (1 - a - b) + u[t].Item2 * a + u[t].Item3 * b; return tx[t]!.At(q.X, q.Y, 0.0012f).W < 0.5f; } }, [.. p], [.. f]);
    }
    public (Yuzey Y, int A, int B, int C, int No) Uc(int t, bool cam = false) { int no = (cam ? _cp : _p)[t], f = (cam ? _cf : _f)[t]; Yuzey q = Y[no]; return (q, q.I[f], q.I[f + 1], q.I[f + 2], no); }
    public bool Golge(V3 o, V3 d) { float far = 260f; return Kati.Hit(o, d, ref far, out _, out _, true) >= 0; }

    /// <summary>Bir ışının gördüğü ışık: pişmiş dolaylı ışık + doğrudan güneş + kendi ışığı.</summary>
    public V3 Isik(V3 o, V3 d, float ayak, bool doku = false)
    {
        float far = 3000f; int h = Kati.Hit(o, d, ref far, out float u, out float v); if (h < 0) return doku ? Gok.Bak(d) : Gok.Ortam(d); (Yuzey q, int a, int b, int c, _) = Uc(h); V3 g = Kati.Normal(h); bool y = q.Mat.Tur == "yaprak"; if (V3.Dot(g, d) > 0) { if (!y) return default; g = -g; } float w = 1 - u - v;
        V3 e = q.E.Length > 0 ? q.E[a] * w + q.E[b] * u + q.E[c] * v : default, r = q.Mat.Orta; if (doku && q.Mat.Doku is { } ad && q.Mat.Tur is "duz" or "yaprak") { V2 uv = (q.Uv[a] * w + q.Uv[b] * u + q.Uv[c] * v) * q.Mat.Olcek; V4 k = Doku.Al(q.Mat.Doku!, "renk")?.At(uv.X, uv.Y, far * ayak * q.Mat.Olcek) ?? new V4(r, 1); if (q.Mat.Doku is not null) r = new V3(k.X, k.Y, k.Z) * q.Mat.Ton; }
        if (q.Mat.Tur == "su") return new V3(0.10f, 0.24f, 0.30f); float nl = V3.Dot(g, Gok.Gunes); if (nl > 0 && !Golge(o + d * (far - 0.004f) + g * 0.012f, Gok.Gunes)) e += Gok.GunesRenk * nl; V3 s = r * e * (1 - 0.6f * q.Mat.Metal) + q.Mat.Isik;
        if (q.Mat.Puruz < 0.1f || q.Mat.Metal > 0.5f) s += (q.Mat.Puruz < 0.1f ? 0.14f : 0.5f) * Gok.Bak(V3.Reflect(d, g) is var m && m.Y < 0 ? m with { Y = 0.05f } : m); return s;
    }
}

static class Pisir
{
    /// <summary>Her köşeye gelen dolaylı ışık (gök + seken güneş + ışıklı yüzeyler), birkaç tur sekme.</summary>
    public static void Kos(Dunya w, int isin, int tur)
    {
        var yon = new V3[isin]; for (int i = 0; i < isin; i++) { float u = (i + 0.5f) / isin, a = i * 2.399963f; yon[i] = new(Cos(a) * Sqrt(u), Sin(a) * Sqrt(u), Sqrt(1 - u)); }
        var orta = w.Y.Select(y => { var s = new Dictionary<int, (V3 P, int N)>(); for (int i = 0; i < y.P.Count; i++) { s.TryGetValue(y.Grup[i], out var q); s[y.Grup[i]] = (q.P + y.P[i], q.N + 1); } return y.Grup.Select(g => s[g].P / s[g].N).ToArray(); }).ToArray(); foreach (Yuzey y in w.Y) y.E = new V3[y.P.Count];
        var is_ = w.Y.SelectMany((y, i) => Enumerable.Range(0, (y.P.Count + 255) / 256).Select(b => (i, b * 256))).ToArray();
        for (int t = 0; t < tur; t++)
        {
            var yeni = w.Y.Select(y => new V3[y.P.Count]).ToArray(); var kotu = w.Y.Select(y => new bool[y.P.Count]).ToArray();
            Parallel.ForEach(is_, new ParallelOptions { MaxDegreeOfParallelism = Ayar.Is }, j =>
            {
                Yuzey y = w.Y[j.i]; for (int k = j.Item2; k < Math.Min(j.Item2 + 256, y.P.Count); k++)
                {
                    V3 n = y.N[k], cek = orta[j.i][k] - y.P[k], o = y.P[k] + cek * Min(0.4f, 0.05f / Max(cek.Length(), 1e-3f)) + n * 0.015f, x = V3.Normalize(V3.Cross(Abs(n.Y) > 0.9f ? V3.UnitX : V3.UnitY, n)), z = V3.Cross(n, x), top = default; int geri = 0;
                    foreach (V3 d in yon) { V3 g = x * d.X + z * d.Y + n * d.Z; float far = 3000f; int h = w.Kati.Hit(o, g, ref far, out _, out _); if (h >= 0 && far < 2f && V3.Dot(w.Kati.Normal(h), g) > 0 && w.Uc(h).Y.Mat.Tur != "yaprak") { geri++; continue; } top += w.Isik(o, g, 0.1f); }
                    kotu[j.i][k] = geri > isin / 3; yeni[j.i][k] = top / Math.Max(1, isin - geri);
                }
            });
            for (int i = 0; i < w.Y.Length; i++) { Onar(w.Y[i], kotu[i], yeni[i]); w.Y[i].E = yeni[i]; }
        }
    }
    /// <summary>Başka parçanın içinde kalan köşe, aynı yüzeyin en yakın açık köşesinden ışık alır.</summary>
    static void Onar(Yuzey y, bool[] kotu, V3[] e) { for (int i = 0; i < y.P.Count;) { int j = i; while (j < y.P.Count && y.Grup[j] == y.Grup[i]) j++; for (int k = i; k < j; k++) if (kotu[k]) { int b = -1; float en = 1e9f; for (int m = i; m < j; m++) if (!kotu[m] && V3.DistanceSquared(y.P[m], y.P[k]) is var d && d < en) { en = d; b = m; } if (b >= 0) e[k] = e[b]; } i = j; } }
}
