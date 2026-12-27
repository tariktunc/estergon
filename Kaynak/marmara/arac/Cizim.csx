using System.IO.Compression;

/// <summary>1024'lük doku ve küçültülmüş katları. renk doğrusal ışığa çevrilir; alfa korunur (küçük katlarda örtü oranı saklanır).</summary>
sealed class Doku
{
    readonly List<(int N, V4[] P)> _k = []; static readonly Dictionary<string, Doku?> Bilinen = []; public static string Klasor = "";
    public static Doku? Al(string ad, string tur)
    {
        string f = $"{ad}_{tur}"; lock (Bilinen) { if (Bilinen.TryGetValue(f, out Doku? t)) return t; string yol = $"{Klasor}/{f}.raw"; if (!File.Exists(yol)) return Bilinen[f] = null; byte[] b = File.ReadAllBytes(yol); int n = 1024; var p = new V4[n * n]; var l = new float[256]; for (int i = 0; i < 256; i++) { float c = i / 255f; l[i] = tur != "renk" ? c : c <= 0.04045f ? c / 12.92f : Pow((c + 0.055f) / 1.055f, 2.4f); }
            for (int i = 0; i < p.Length; i++) p[i] = new(l[b[i * 4]], l[b[i * 4 + 1]], l[b[i * 4 + 2]], b[i * 4 + 3] / 255f); t = new(); t._k.Add((n, p)); while (n > 1) { int m = n / 2; var q = new V4[m * m]; for (int y = 0; y < m; y++) for (int x = 0; x < m; x++) q[y * m + x] = (p[2 * y * n + 2 * x] + p[2 * y * n + 2 * x + 1] + p[(2 * y + 1) * n + 2 * x] + p[(2 * y + 1) * n + 2 * x + 1]) * 0.25f; p = q; n = m; t._k.Add((n, p)); } return Bilinen[f] = t; }
    }
    public V3 Orta { get { V4 v = _k[^1].P[0]; return new(v.X, v.Y, v.Z); } }
    public V4 At(float u, float v, float ayak) { float l = Math.Clamp(Log2(Max(ayak * 1024f, 1e-6f)), 0, _k.Count - 1.001f); int i = (int)l; V4 a = Iki(i, u, v); return l - i < 0.02f ? a : V4.Lerp(a, Iki(i + 1, u, v), l - i); }
    V4 Iki(int l, float u, float v) { (int n, V4[] p) = _k[l]; u = (u - Floor(u)) * n - 0.5f; v = (v - Floor(v)) * n - 0.5f; int x = (int)Floor(u), y = (int)Floor(v), m = n - 1; float fx = u - x, fy = v - y; int x1 = x + 1 & m, y1 = y + 1 & m; x &= m; y &= m; return V4.Lerp(V4.Lerp(p[y * n + x], p[y * n + x1], fx), V4.Lerp(p[y1 * n + x], p[y1 * n + x1], fx), fy); }
}

sealed record Bakis(string Ad, V3 Goz, V3 Nokta, float Aci = 62f, bool Model = false, bool Ust = false, float Poz = 1f);

static class Ciz
{
    struct Zar(uint s) { uint _s = s * 747796405u + 2891336453u; public float Al() { _s = _s * 747796405u + 2891336453u; uint w = ((_s >> (int)((_s >> 28) + 4)) ^ _s) * 277803737u; w = (w >> 22) ^ w; return (w >> 8) / 16777216f; } }

    public static void Cek(Dunya d, Bakis b, int w, int h, int ornek, string dosya)
    {
        V3 il = b.Ust ? -V3.UnitY : V3.Normalize(b.Nokta - b.Goz), sag = b.Ust ? V3.UnitX : V3.Normalize(V3.Cross(il, V3.UnitY)), yuk = b.Ust ? -V3.UnitZ : V3.Cross(sag, il); float od = h * 0.5f / Tan(b.Aci * PI / 360f), px = b.Aci / h;
        var alb = new V3[w * h]; var dol = new V3[w * h]; var kal = new V3[w * h]; var nor = new V3[w * h]; var yer = new V3[w * h]; var gorunen = new bool[d.Y.Length]; int kok = (int)Ceiling(Sqrt(ornek));
        V3 Arka(V3 g) => b.Model ? V3.Lerp(new(1.00f, 1.05f, 1.08f), new(0.78f, 0.86f, 0.93f), Math.Clamp(-g.Y, 0, 1)) : Gok.Bak(g);
        Parallel.For(0, h, new ParallelOptions { MaxDegreeOfParallelism = Ayar.Is }, y =>
        {
            for (int x = 0; x < w; x++)
            {
                var z = new Zar((uint)(y * w + x + 1)); int id = y * w + x; V3 A = default, D = default, R = default, N = default, P = default; float W = 0;
                for (int s = 0; s < ornek; s++)
                {
                    float sx = x + (s % kok + z.Al()) / kok - w * 0.5f, sy = y + (s / kok + z.Al()) / Max(1, (ornek + kok - 1) / kok) - h * 0.5f; V3 o = b.Ust ? b.Goz + sag * sx * px - yuk * sy * px : b.Goz, g = b.Ust ? il : V3.Normalize(il * od + sag * sx - yuk * sy); float ayak = 1f / od, far = 4000f; V3 gec = V3.One, art = default; int t = d.Kati.Hit(o, g, ref far, out float u, out float v);
                    V3 co = o; for (int k = 0; k < 4; k++) { float cf = far - V3.Distance(co, o); if (cf <= 0.002f) break; int c = d.Cam.Hit(co, g, ref cf, out float cu, out float cv); if (c < 0) break; (Yuzey cy, int ca, int cb, int cc, int cno) = d.Uc(c, true); gorunen[cno] = true; V3 cn = V3.Normalize(cy.N[ca] * (1 - cu - cv) + cy.N[cb] * cu + cy.N[cc] * cv); if (V3.Dot(cn, g) > 0) cn = -cn; float fr = 0.045f + 0.955f * Pow(1 - Math.Clamp(-V3.Dot(cn, g), 0, 1), 5); fr = Min(1, fr * 1.7f); V3 cp = co + g * cf; art += gec * fr * V3.Min(d.Isik(cp + cn * 0.01f, V3.Reflect(g, cn), ayak * 2, true), new(5)); gec *= (1 - fr) * cy.Mat.Ton; co = cp + g * 0.004f; }
                    if (t < 0) { R += art + gec * Arka(g); if (s == 0) { N = default; P = o + g * 4000; } continue; }
                    (Yuzey q, int a, int bb, int cc2, int no) = d.Uc(t); gorunen[no] = true; float w0 = 1 - u - v; V3 p = o + g * far, n = V3.Normalize(q.N[a] * w0 + q.N[bb] * u + q.N[cc2] * v), gn = d.Kati.Normal(t); Mat m = q.Mat; bool yap = m.Tur == "yaprak"; if (V3.Dot(gn, g) > 0) { gn = -gn; if (!yap) n = -n; }
                    V2 uv = (q.Uv[a] * w0 + q.Uv[bb] * u + q.Uv[cc2] * v) * m.Olcek; float cos = Max(0.10f, -V3.Dot(gn, g)), iz = (b.Ust ? px : far * ayak) / Sqrt(cos) * m.Olcek * (m.Doku == "yon" || m.Doku?[..2] == "hz" ? 0.3f : 0.8f); V3 renk = m.Ton; float pur = m.Puruz; V3 nn = n;
                    if (m.Tur != "yazi" && m.Doku is { } dk)
                    {
                        V4 k = Doku.Al(dk, "renk")!.At(uv.X, uv.Y, iz); renk = new V3(k.X, k.Y, k.Z) * m.Ton;
                        if (!yap && Doku.Al(dk, "normal") is { } nd) { V4 e = nd.At(uv.X, uv.Y, iz); if (m.Tur == "su") { V4 e2 = nd.At(uv.X * 0.27f + 0.3f, uv.Y * 0.31f, iz * 0.3f); e = (e + e2) * 0.5f; } pur = Math.Clamp(e.W * m.Puruz, 0.03f, 1f); V3 e1 = d_(q, a, bb, cc2, n), by = V3.Cross(n, e1); float gx = (e.X * 2 - 1) * m.Kabart, gy = (e.Y * 2 - 1) * m.Kabart, gz = Max(0.2f, e.Z * 2 - 1); nn = V3.Normalize(e1 * gx - by * gy + n * gz); if (V3.Dot(nn, g) > -0.02f) nn = V3.Normalize(nn - g * (V3.Dot(nn, g) + 0.02f)); if (m.Tur == "su") pur = 0.03f; }
                    }
                    V3 of = p + gn * 0.006f + n * 0.004f; V3 sun = Gok.Gunes; { float r1 = Sqrt(z.Al()) * 0.011f, r2 = z.Al() * Tau; V3 sx1 = V3.Normalize(V3.Cross(sun, V3.UnitX)), sy1 = V3.Cross(sun, sx1); sun = V3.Normalize(sun + sx1 * r1 * Cos(r2) + sy1 * r1 * Sin(r2)); }
                    float nl = V3.Dot(nn, sun), isi = 0; if (yap) { nl = 0.30f + 0.70f * Max(0, V3.Dot(n, sun)); if (!d.Golge(p + sun * 0.10f, sun)) isi = 1; } else if (V3.Dot(gn, sun) > 0 && nl > 0 && !d.Golge(of, sun)) isi = 1; V3 dif = renk * (1 - m.Metal), F0 = V3.Lerp(new(m.Parlak), renk, m.Metal);
                    // Dolaylı ışık: yarım küreden üç ışın
                    V3 top = default; const int G = 3; V3 tn = yap ? n : nn; V3 ex = V3.Normalize(V3.Cross(Abs(tn.Y) > 0.9f ? V3.UnitX : V3.UnitY, tn)), ez = V3.Cross(tn, ex); for (int k = 0; k < G; k++) { float r1 = (k + z.Al()) / G, r2 = z.Al() * Tau; V3 yn = ex * Cos(r2) * Sqrt(r1) + ez * Sin(r2) * Sqrt(r1) + tn * Sqrt(1 - r1); if (!yap && V3.Dot(yn, gn) <= 0) yn = V3.Reflect(yn, gn); top += V3.Min(d.Isik(yap ? p + yn * 0.12f : of, yn, 0.15f), new(3f)); } top /= G; if (yap) top = V3.Lerp(top, q.E[a] * w0 + q.E[bb] * u + q.E[cc2] * v, 0.6f);
                    V3 sa = gec * dif; float wl = sa.X * 0.3f + sa.Y * 0.6f + sa.Z * 0.1f + 0.002f; A += sa; D += top * wl; W += wl; V3 rr = dif * Gok.GunesRenk * (yap ? nl * isi : Max(0, nl) * isi) + m.Isik;
                    if (!yap)
                    {
                        float ndv = Math.Clamp(-V3.Dot(nn, g), 0, 1); V3 F = F0 + (V3.One - F0) * Pow(1 - ndv, 5) * (1 - pur) * (1 - pur);
                        if (pur < 0.55f) { float r1 = z.Al(), r2 = z.Al() * Tau, ap = pur * pur; r1 *= 0.72f; float tt = ap * Sqrt(r1 / Max(1e-3f, 1 - r1)); V3 hh = V3.Normalize(ex * Cos(r2) * tt + ez * Sin(r2) * tt + nn), yn = V3.Reflect(g, hh); if (V3.Dot(yn, gn) < 0.01f) yn = V3.Normalize(yn - gn * (V3.Dot(yn, gn) - 0.02f)); rr += F * V3.Min(d.Isik(of, yn, ayak * (1 + 20 * pur), true), new(4)); }
                        else rr += F * top * 0.6f; if (isi > 0) { V3 hv = V3.Normalize(sun - g); float al = Max(0.0025f, pur * pur); al *= al; float nh = Max(0, V3.Dot(nn, hv)), dn = nh * nh * (al - 1) + 1; rr += Gok.GunesRenk * nl * F0 * Min(8f, al / (4 * dn * dn * Max(0.1f, V3.Dot(hv, sun)))); }
                    }
                    R += V3.Min(art + gec * rr, new(7)); if (s == 0) { N = tn; P = p; }
                }
                alb[id] = A / ornek; dol[id] = W > 0 ? D / W : default; kal[id] = R / ornek; nor[id] = N; yer[id] = P;
            }
        });
        // Dolaylı ışığın kumlanması, kenarları koruyan süzgeçle alınır
        foreach (int adim in new[] { 1, 2, 4 }) { var yeni = new V3[w * h]; Parallel.For(0, h, new ParallelOptions { MaxDegreeOfParallelism = Ayar.Is }, y => { for (int x = 0; x < w; x++) { int id = y * w + x; if (nor[id] == default) continue; V3 s = default; float ws = 0; float uz = b.Ust ? px * 3 : V3.Distance(yer[id], b.Goz) / od * 3f; for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++) { int X = x + i * adim, Y = y + j * adim; if (X < 0 || Y < 0 || X >= w || Y >= h) continue; int k = Y * w + X; float nd = V3.Dot(nor[id], nor[k]); if (nd < 0.7f) continue; float dz = Abs(V3.Dot(yer[k] - yer[id], nor[id])) / (uz * adim + 0.004f); float g = Exp(-(i * i + j * j) / 3f - dz * dz) * Pow(nd, 24); s += dol[k] * g; ws += g; } yeni[id] = ws > 0 ? s / ws : dol[id]; } }); dol = yeni; }
        if (Ayar.Ham) { using var q = new BinaryWriter(File.Create(dosya + ".ham")); for (int i = 0; i < alb.Length; i++) { V3 c = alb[i] * dol[i] + kal[i]; q.Write(c.X); q.Write(c.Y); q.Write(c.Z); } } var son = new V3[w * h]; for (int i = 0; i < son.Length; i++) son[i] = Ton((alb[i] * dol[i] + kal[i]) * 0.88f * b.Poz); Png(dosya, son, w, h);
        if (!b.Ust) { long uc = 0, ut = 0; int yz = 0, yt = 0; for (int i = 0; i < d.Y.Length; i++) { if (gorunen[i]) { yz++; uc += d.Y[i].I.Count / 3; } if (Kesik(d.Y[i], b.Goz, il, sag, yuk, w / (2 * od), h / (2 * od))) { yt++; ut += d.Y[i].I.Count / 3; } } Console.WriteLine($"{b.Ad}: görünen {yz} çizim, {uc / 1000} bin üçgen; bakış açısındaki hepsi {yt} çizim, {ut / 1000} bin üçgen"); }
    }
    static V3 d_(Yuzey q, int a, int b, int c, V3 n) { V2 u = q.Uv[b] - q.Uv[a], v = q.Uv[c] - q.Uv[a]; float det = u.X * v.Y - u.Y * v.X; V3 t = Abs(det) < 1e-9f ? V3.UnitX : ((q.P[b] - q.P[a]) * v.Y - (q.P[c] - q.P[a]) * u.Y) / det; t -= n * V3.Dot(n, t); return t.LengthSquared() < 1e-9f ? V3.Normalize(V3.Cross(n, V3.UnitZ + V3.UnitX * 0.01f)) : V3.Normalize(t); }
    static bool Kesik(Yuzey y, V3 o, V3 il, V3 sag, V3 yuk, float tx, float ty)
    {
        if (y.Sinir is not { } s) { V3 a = new(1e9f), b = new(-1e9f); foreach (V3 p in y.P) { a = V3.Min(a, p); b = V3.Max(b, p); } y.Sinir = s = (a, b); } if (y.Ince && V3.Distance(V3.Clamp(o, s.A, s.B), o) > 40) return false;
        foreach (V3 n in new[] { il, il * tx + sag, il * tx - sag, il * ty + yuk, il * ty - yuk }) { V3 q = new(n.X > 0 ? s.B.X : s.A.X, n.Y > 0 ? s.B.Y : s.A.Y, n.Z > 0 ? s.B.Z : s.A.Z); if (V3.Dot(q - o, n) < 0) return false; } return true;
    }
    /// <summary>Yumuşak film eğrisi: beyaz cephe patlamaz, gölge kapanmaz.</summary>
    static V3 Ton(V3 c)
    {
        static float F(float x) { x = Max(0, x); return x * (2.51f * x + 0.05f) / (x * (2.43f * x + 0.62f) + 0.16f); } c *= 0.72f; V3 q = new(F(c.X), F(c.Y), F(c.Z)); float m = Max(c.X, Max(c.Y, c.Z)); if (m > 1e-4f) { V3 r = c / m * F(m); q = V3.Lerp(q, r, 0.35f); } q = V3.Clamp(q, default, V3.One); static float S(float v) => v <= 0.0031308f ? v * 12.92f : 1.055f * Pow(v, 1 / 2.4f) - 0.055f; return new(S(q.X), S(q.Y), S(q.Z));
    }
    static void Png(string dosya, V3[] img, int w, int h)
    {
        using FileStream f = File.Create(dosya); f.Write([137, 80, 78, 71, 13, 10, 26, 10]); var t = new uint[256]; for (uint i = 0; i < 256; i++) { uint c = i; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; t[i] = c; } static byte[] B(uint v) => [(byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v];
        void Parca(string ad, byte[] v) { byte[] n = System.Text.Encoding.ASCII.GetBytes(ad); uint c = 0xFFFFFFFF; foreach (byte q in n) c = t[(c ^ q) & 255] ^ (c >> 8); foreach (byte q in v) c = t[(c ^ q) & 255] ^ (c >> 8); f.Write(B((uint)v.Length)); f.Write(n); f.Write(v); f.Write(B(c ^ 0xFFFFFFFF)); }
        Parca("IHDR", [.. B((uint)w), .. B((uint)h), 8, 2, 0, 0, 0]); var ham = new byte[h * (w * 3 + 1)]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int k = y * (w * 3 + 1) + 1 + x * 3; V3 c = img[y * w + x]; ham[k] = (byte)(c.X * 255 + .5f); ham[k + 1] = (byte)(c.Y * 255 + .5f); ham[k + 2] = (byte)(c.Z * 255 + .5f); } var m = new MemoryStream(); using (var z = new ZLibStream(m, CompressionLevel.Fastest, true)) z.Write(ham); Parca("IDAT", m.ToArray()); Parca("IEND", []);
    }
}
