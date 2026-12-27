using System.Numerics;
using System.Runtime.InteropServices;

/// <summary>Üçgen ağ: konum, normal, doku yeri, isteğe bağlı kemik ağırlığı.</summary>
public sealed class Ag
{
    public Vector3[] P = [], N = []; public Vector2[] T = []; public byte[] J = []; public float[] W = []; public int[] F = [];
    public static Ag Oku(string yol)
    {
        using var f = new BinaryReader(File.OpenRead(yol)); int nv = f.ReadInt32(), nf = f.ReadInt32(), sk = f.ReadInt32();
        X[] Al<X>(int n) where X : unmanaged { var a = new X[n]; f.BaseStream.ReadExactly(MemoryMarshal.AsBytes(a.AsSpan())); return a; }
        var g = new Ag { P = Al<Vector3>(nv), N = Al<Vector3>(nv), T = Al<Vector2>(nv) };
        if (sk == 1) { g.J = Al<byte>(nv * 4); g.W = Al<float>(nv * 4); }
        g.F = Al<int>(nf * 3); return g;
    }
    public void Yaz(string yol)
    {
        using var f = new BinaryWriter(File.Create(yol)); f.Write(P.Length); f.Write(F.Length / 3); f.Write(J.Length > 0 ? 1 : 0);
        void K<X>(X[] a) where X : unmanaged => f.Write(MemoryMarshal.AsBytes(a.AsSpan()));
        K(P); K(N); K(T); if (J.Length > 0) { K(J); K(W); } K(F);
    }
    /// <summary>Aynı yerdeki köşeleri birleştirir (doku sınırları silinir).</summary>
    public Ag Kaynastir()
    {
        var ad = new Dictionary<(int, int, int), int>(); var g = new Ag(); var p = new List<Vector3>(); var m = new int[P.Length]; var ilk = new List<int>();
        for (int i = 0; i < P.Length; i++) { var k = ((int)MathF.Round(P[i].X * 1e5f), (int)MathF.Round(P[i].Y * 1e5f), (int)MathF.Round(P[i].Z * 1e5f)); if (!ad.TryGetValue(k, out m[i])) { ad[k] = m[i] = p.Count; p.Add(P[i]); ilk.Add(i); } }
        g.P = [.. p]; var f = new List<int>(); for (int t = 0; t < F.Length; t += 3) { int a = m[F[t]], b = m[F[t + 1]], c = m[F[t + 2]]; if (a != b && b != c && a != c) { f.Add(a); f.Add(b); f.Add(c); } }
        g.F = [.. f]; g.T = new Vector2[p.Count]; if (J.Length > 0) { g.J = new byte[p.Count * 4]; g.W = new float[p.Count * 4]; for (int i = 0; i < p.Count; i++) for (int k = 0; k < 4; k++) { g.J[i * 4 + k] = J[ilk[i] * 4 + k]; g.W[i * 4 + k] = W[ilk[i] * 4 + k]; } }
        g.Normaller(); return g;
    }
    public void Normaller()
    {
        N = new Vector3[P.Length];
        for (int t = 0; t < F.Length; t += 3) for (int k = 0; k < 3; k++) { int a = F[t + k], b = F[t + (k + 1) % 3], c = F[t + (k + 2) % 3]; Vector3 u = P[b] - P[a], v = P[c] - P[a], n = Vector3.Cross(u, v); float l = n.Length(); if (l < 1e-14f) continue; N[a] += n / l * MathF.Atan2(l, Vector3.Dot(u, v)); }
        for (int i = 0; i < N.Length; i++) N[i] = N[i].LengthSquared() > 1e-20f ? Vector3.Normalize(N[i]) : Vector3.UnitY;
    }
}

/// <summary>Işın ve en yakın nokta sorgusu için kutu ağacı.</summary>
public sealed class Agac
{
    struct Dal { public Vector3 Lo, Hi; public int Sol, Say; } // Say>0: yaprak
    readonly Ag g; readonly int[] sira; readonly Dal[] d; int n;
    public Agac(Ag ag)
    {
        g = ag; int nf = g.F.Length / 3; sira = [.. Enumerable.Range(0, nf)]; d = new Dal[nf * 2]; var c = new Vector3[nf]; for (int i = 0; i < nf; i++) c[i] = (g.P[g.F[i * 3]] + g.P[g.F[i * 3 + 1]] + g.P[g.F[i * 3 + 2]]) / 3; n = 1; Kur(0, 0, nf, c);
    }
    static float E(Vector3 v, int a) => a == 0 ? v.X : a == 1 ? v.Y : v.Z;
    static float Alan(Vector3 lo, Vector3 hi) { var e = hi - lo; return e.X * e.Y + e.Y * e.Z + e.Z * e.X; }
    void Kur(int i, int from, int say, Vector3[] c)
    {
        Vector3 lo = new(9e9f), hi = new(-9e9f), cl = lo, ch = hi;
        for (int k = from; k < from + say; k++) { for (int q = 0; q < 3; q++) { var p = g.P[g.F[sira[k] * 3 + q]]; lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); } cl = Vector3.Min(cl, c[sira[k]]); ch = Vector3.Max(ch, c[sira[k]]); }
        d[i].Lo = lo; d[i].Hi = hi; if (say <= 4) { d[i].Sol = from; d[i].Say = say; return; }
        var ex = ch - cl; int ax = ex.X > ex.Y ? (ex.X > ex.Z ? 0 : 2) : ex.Y > ex.Z ? 1 : 2; float s = E(cl, ax), w = E(ex, ax); int mid;
        if (w < 1e-9f) mid = from + say / 2;
        else
        {
            const int B = 12; var bl = new Vector3[B]; var bh = new Vector3[B]; var bn = new int[B]; Array.Fill(bl, new(9e9f)); Array.Fill(bh, new(-9e9f));
            int Bin(int t) => Math.Min(B - 1, (int)((E(c[t], ax) - s) / w * B));
            for (int k = from; k < from + say; k++) { int b = Bin(sira[k]); bn[b]++; for (int q = 0; q < 3; q++) { var p = g.P[g.F[sira[k] * 3 + q]]; bl[b] = Vector3.Min(bl[b], p); bh[b] = Vector3.Max(bh[b], p); } }
            float best = 9e9f; int cut = B / 2; for (int b = 1; b < B; b++) { Vector3 l1 = new(9e9f), h1 = new(-9e9f), l2 = l1, h2 = h1; int n1 = 0, n2 = 0; for (int q = 0; q < B; q++) if (bn[q] > 0) { if (q < b) { l1 = Vector3.Min(l1, bl[q]); h1 = Vector3.Max(h1, bh[q]); n1 += bn[q]; } else { l2 = Vector3.Min(l2, bl[q]); h2 = Vector3.Max(h2, bh[q]); n2 += bn[q]; } } if (n1 == 0 || n2 == 0) continue; float k = Alan(l1, h1) * n1 + Alan(l2, h2) * n2; if (k < best) { best = k; cut = b; } }
            int lo2 = from, hi2 = from + say - 1; while (lo2 <= hi2) { if (Bin(sira[lo2]) < cut) lo2++; else { (sira[lo2], sira[hi2]) = (sira[hi2], sira[lo2]); hi2--; } }
            mid = lo2 == from || lo2 == from + say ? from + say / 2 : lo2;
        }
        int sol = n; n += 2; d[i].Sol = sol; d[i].Say = 0; Kur(sol, from, mid - from, c); Kur(sol + 1, mid, from + say - mid, c);
    }
    static bool Kutu(in Dal k, Vector3 o, Vector3 inv, float max) { var a = (k.Lo - o) * inv; var b = (k.Hi - o) * inv; var lo = Vector3.Min(a, b); var hi = Vector3.Max(a, b); float t0 = MathF.Max(MathF.Max(lo.X, lo.Y), lo.Z), t1 = MathF.Min(MathF.Min(hi.X, hi.Y), hi.Z); return t1 >= MathF.Max(t0, 0) && t0 < max; }
    /// <summary>En yakın kesişim. yon: 1 yalnız önden görünen, 0 hepsi. any: ilk bulunanda dur.</summary>
    public int Isin(Vector3 o, Vector3 r, float max, out float t, out float u, out float v, int yon = 0, bool any = false)
    {
        t = max; u = v = 0; int hit = -1; var inv = new Vector3(1 / (r.X == 0 ? 1e-20f : r.X), 1 / (r.Y == 0 ? 1e-20f : r.Y), 1 / (r.Z == 0 ? 1e-20f : r.Z)); Span<int> y = stackalloc int[96]; int s = 0; y[s++] = 0;
        while (s > 0)
        {
            ref Dal k = ref d[y[--s]]; if (!Kutu(k, o, inv, t)) continue;
            if (k.Say == 0) { bool sf = Vector3.Dot(d[k.Sol].Lo + d[k.Sol].Hi - d[k.Sol + 1].Lo - d[k.Sol + 1].Hi, r) > 0; y[s++] = sf ? k.Sol : k.Sol + 1; y[s++] = sf ? k.Sol + 1 : k.Sol; continue; }
            for (int q = k.Sol; q < k.Sol + k.Say; q++)
            {
                int f = sira[q]; Vector3 a = g.P[g.F[f * 3]], e1 = g.P[g.F[f * 3 + 1]] - a, e2 = g.P[g.F[f * 3 + 2]] - a, h = Vector3.Cross(r, e2); float det = Vector3.Dot(e1, h); if (yon == 1 ? det < 1e-16f : MathF.Abs(det) < 1e-16f) continue;
                float id = 1 / det; var sv = o - a; float uu = Vector3.Dot(sv, h) * id; if (uu < -1e-5f || uu > 1.00001f) continue; var qv = Vector3.Cross(sv, e1); float vv = Vector3.Dot(r, qv) * id; if (vv < -1e-5f || uu + vv > 1.00001f) continue; float tt = Vector3.Dot(e2, qv) * id;
                if (tt > 1e-6f && tt < t) { t = tt; u = uu; v = vv; hit = f; if (any) return hit; }
            }
        }
        return hit;
    }
    public int Yakin(Vector3 p, out float u, out float v, out float uzak, Func<int, bool>? uygun = null)
    {
        float en = 9e9f; int hit = 0; u = v = 0; Span<int> y = stackalloc int[96]; int s = 0; y[s++] = 0;
        float Kd(in Dal k) { var q = Vector3.Clamp(p, k.Lo, k.Hi) - p; return q.LengthSquared(); }
        while (s > 0)
        {
            ref Dal k = ref d[y[--s]]; if (Kd(k) >= en) continue;
            if (k.Say == 0) { bool b = Kd(d[k.Sol]) < Kd(d[k.Sol + 1]); y[s++] = b ? k.Sol + 1 : k.Sol; y[s++] = b ? k.Sol : k.Sol + 1; continue; }
            for (int q = k.Sol; q < k.Sol + k.Say; q++)
            {
                int f = sira[q]; if (uygun is not null && !uygun(f)) continue; Vector3 a = g.P[g.F[f * 3]], b = g.P[g.F[f * 3 + 1]], c = g.P[g.F[f * 3 + 2]]; Ucgen(p, a, b, c, out float uu, out float vv); float m = (a + (b - a) * uu + (c - a) * vv - p).LengthSquared(); if (m < en) { en = m; hit = f; u = uu; v = vv; }
            }
        }
        uzak = MathF.Sqrt(en); return hit;
    }
    static void Ucgen(Vector3 p, Vector3 a, Vector3 b, Vector3 c, out float u, out float v)
    {
        Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0 && d2 <= 0) { u = v = 0; return; }
        var bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0 && d4 <= d3) { u = 1; v = 0; return; }
        float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) { u = d1 / (d1 - d3); v = 0; return; }
        var cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0 && d5 <= d6) { u = 0; v = 1; return; }
        float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) { u = 0; v = d2 / (d2 - d6); return; }
        float va = d3 * d6 - d5 * d4; if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) { v = (d4 - d3) / (d4 - d3 + (d5 - d6)); u = 1 - v; return; }
        float dn = 1 / (va + vb + vc); u = vb * dn; v = vc * dn;
    }
}

public sealed class Doku(byte[] b, int w, int h)
{
    public static Doku Oku(string yol, int w, int h) => new(File.ReadAllBytes(yol), w, h);
    /// <summary>İki yönlü yumuşatmayla BGR 0-255.</summary>
    public Vector3 Al(Vector2 t)
    {
        float x = t.X * w - .5f, y = t.Y * h - .5f; int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y); float fx = x - i, fy = y - j;
        Vector3 C(int a, int c) { a = Math.Clamp(a, 0, w - 1); c = Math.Clamp(c, 0, h - 1); int k = (c * w + a) * 3; return new(b[k], b[k + 1], b[k + 2]); }
        return Vector3.Lerp(Vector3.Lerp(C(i, j), C(i + 1, j), fx), Vector3.Lerp(C(i, j + 1), C(i + 1, j + 1), fx), fy);
    }
}
