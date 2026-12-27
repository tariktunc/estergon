using System.Numerics; using System.Text.Json;

/// <summary>Birkaç malzemeli hazır modelin doku adalarını, kendi açılımlarını bozmadan tek kareye yeniden yerleştirir ve kaplamaları aktarır.</summary>
public static class Atlas
{
    sealed class Kume { public List<int> F = []; public int Mal; public Vector2 Lo, Hi; public float Kat; public int W, H, X, Y, R; public ulong[][] Bit = []; public bool[] Dolu = []; }
    sealed record Kap(byte[]? R, byte[]? N, byte[]? O, int W, int H);

    /// <summary>Üçgenleri doku yerine göre adalara ayırır; üst üste binen adalar (aynalı parçalar) bir kümede kalır.</summary>
    static List<Kume> Bol(Ag g, int[] mal, out int[] ada)
    {
        int nf = g.F.Length / 3; var kok = new int[nf]; for (int i = 0; i < nf; i++) kok[i] = i; int Bul(int a) { while (kok[a] != a) a = kok[a] = kok[kok[a]]; return a; } void Bir(int a, int b) { a = Bul(a); b = Bul(b); if (a != b) kok[Math.Max(a, b)] = Math.Min(a, b); }
        var ilk = new Dictionary<(int, int, int), int>(); for (int f = 0; f < nf; f++) for (int k = 0; k < 3; k++) { var u = g.T[g.F[f * 3 + k]]; var a = (mal[f], (int)MathF.Round(u.X * 1e5f), (int)MathF.Round(u.Y * 1e5f)); if (ilk.TryGetValue(a, out int o)) Bir(f, o); else ilk[a] = f; }
        ada = new int[nf]; var no = new Dictionary<int, int>(); for (int f = 0; f < nf; f++) { int r = Bul(f); if (!no.TryGetValue(r, out ada[f])) no[r] = ada[f] = no.Count; }
        const int G = 2048; int na = no.Count; var kk = new int[na]; for (int i = 0; i < na; i++) kk[i] = i; int Bk(int a) { while (kk[a] != a) a = kk[a] = kk[kk[a]]; return a; }
        foreach (int m in mal.Distinct()) { var har = new int[G * G]; Array.Fill(har, -1); var say = new Dictionary<(int, int), int>(); var top = new int[na]; for (int f = 0; f < nf; f++) if (mal[f] == m) { var (a, b, c) = (g.T[g.F[f * 3]] * G, g.T[g.F[f * 3 + 1]] * G, g.T[g.F[f * 3 + 2]] * G); foreach (var (x, y) in Ada.Tara(a, b, c, G, G, -.05f)) { ref int h = ref har[y * G + x]; top[ada[f]]++; if (h < 0) h = ada[f]; else if (h != ada[f]) { var e = h < ada[f] ? (h, ada[f]) : (ada[f], h); say[e] = say.GetValueOrDefault(e) + 1; } } } foreach (var ((a, b), s) in say) if (s > 3 + .06f * Math.Min(top[a], top[b])) { int p = Bk(a), r = Bk(b); if (p != r) kk[Math.Max(p, r)] = Math.Min(p, r); } }
        var l = new Dictionary<int, Kume>(); for (int f = 0; f < nf; f++) { int c = Bk(ada[f]); if (!l.TryGetValue(c, out var u)) l[c] = u = new Kume { Mal = mal[f], Lo = new(9e9f), Hi = new(-9e9f) }; u.F.Add(f); for (int k = 0; k < 3; k++) { var p = g.T[g.F[f * 3 + k]]; u.Lo = Vector2.Min(u.Lo, p); u.Hi = Vector2.Max(u.Hi, p); } } return [.. l.Values];
    }
    static Vector2 Cevir(Vector2 p, int r) => r == 0 ? p : new(-p.Y, p.X);

    public static void Yap(string yol, Action<string> yaz)
    {
        using var js = JsonDocument.Parse(File.ReadAllText(yol)); var j = js.RootElement; string cik = j.GetProperty("cikti").GetString()!; int S = j.GetProperty("s").GetInt32(); var g = Ag.Oku(j.GetProperty("ag").GetString()!); int nf = g.F.Length / 3;
        X[] Oku<X>(string ad) where X : unmanaged { var b = File.ReadAllBytes(j.GetProperty(ad).GetString()!); return System.Runtime.InteropServices.MemoryMarshal.Cast<byte, X>(b).ToArray(); } var mal = Oku<int>("mal"); var onem = Oku<float>("onem");
        byte[]? Al(JsonElement e, string ad) => e.TryGetProperty(ad, out var v) ? File.ReadAllBytes(v.GetString()!) : null; var kap = j.GetProperty("doku").EnumerateArray().Select(e => new Kap(Al(e, "renk"), Al(e, "normal"), Al(e, "orm"), e.GetProperty("w").GetInt32(), e.GetProperty("h").GetInt32())).ToArray();
        var l = Bol(g, mal, out var ada); yaz($"{ada.Max() + 1} ada, {l.Count} küme");
        foreach (var u in l)
        {   // Kaynaktaki göz sıklığına göre çarpan: her yüzeye istenen sıklık düşer.
            double al = 0, uv = 0, om = 0; foreach (int f in u.F) { Vector3 a = g.P[g.F[f * 3]]; double s = Vector3.Cross(g.P[g.F[f * 3 + 1]] - a, g.P[g.F[f * 3 + 2]] - a).Length() / 2; var p = g.T[g.F[f * 3]]; var b = g.T[g.F[f * 3 + 1]] - p; var c = g.T[g.F[f * 3 + 2]] - p; double t = Math.Abs(b.X * c.Y - b.Y * c.X) / 2 * kap[u.Mal].W * kap[u.Mal].H; al += s; uv += t; om += onem[f] * s; }
            u.Kat = (float)(Math.Sqrt(al / Math.Max(uv, 1e-9)) * om / Math.Max(al, 1e-12)); // metre / kaynak gözü
        }
        const int H = 2; int G = S / H, kel = (G + 63) / 64; // Yerleştirme ızgarası
        void Maske(Kume u, float olc)
        {
            float s = MathF.Min(olc * u.Kat, 1.25f); var bo = new Vector2(kap[u.Mal].W, kap[u.Mal].H) * s / H; Vector2 Yeni(Vector2 p) { var q = (p - u.Lo) * bo; return u.R == 0 ? q : new((u.Hi.Y - u.Lo.Y) * bo.Y - q.Y, q.X); }
            var dis = (u.Hi - u.Lo) * bo; if (u.R == 1) dis = new(dis.Y, dis.X); u.W = (int)MathF.Ceiling(dis.X) + 3; u.H = (int)MathF.Ceiling(dis.Y) + 3; u.Bit = new ulong[u.H][]; int kw = (u.W + 63) / 64; for (int y = 0; y < u.H; y++) u.Bit[y] = new ulong[kw];
            void Isa(int x, int y) { if (x >= 0 && y >= 0 && x < u.W && y < u.H) u.Bit[y][x >> 6] |= 1UL << (x & 63); }
            foreach (int f in u.F) { var (a, b, c) = (Yeni(g.T[g.F[f * 3]]) + Vector2.One, Yeni(g.T[g.F[f * 3 + 1]]) + Vector2.One, Yeni(g.T[g.F[f * 3 + 2]]) + Vector2.One); foreach (var (x, y) in Ada.Tara(a, b, c, u.W, u.H, 1.45f)) Isa(x, y); foreach (var p in new[] { a, b, c }) for (int q = 0; q < 9; q++) Isa((int)p.X + q % 3 - 1, (int)p.Y + q / 3 - 1); }
        }
        bool Dene(float olc, List<Kume> k)
        {
            Parallel.ForEach(k, u => { u.R = (u.Hi.X - u.Lo.X) * kap[u.Mal].W < (u.Hi.Y - u.Lo.Y) * kap[u.Mal].H ? 0 : 1; Maske(u, olc); }); var dolu = new ulong[(G + 1) * (kel + 1)]; int ks = kel + 1; var bas = new Dictionary<(int, int), int>();
            foreach (var u in k.OrderByDescending(u => Math.Max(u.W, u.H) + .5f * Math.Min(u.W, u.H)))
            {
                if (u.W > G || u.H > G) return false; var sn = ((int)(MathF.Log2(u.W) * 3), (int)(MathF.Log2(u.H) * 3)); int y0 = bas.GetValueOrDefault(sn); var satir = Enumerable.Range(0, u.H).OrderByDescending(y => u.Bit[y].Sum(b => BitOperations.PopCount(b))).ToArray(); int bx = -1, by = -1;
                for (int y = y0; y <= G - u.H && bx < 0; y++) for (int x = 0; x <= G - u.W; x++) { bool ok = true; int o = x & 63, s0 = x >> 6; foreach (int yy in satir) { int b0 = (y + yy) * ks + s0; var sb = u.Bit[yy]; for (int q = 0; q < sb.Length; q++) { ulong b = sb[q]; if (b == 0) continue; if ((dolu[b0 + q] & (b << o)) != 0 || o > 0 && (dolu[b0 + q + 1] & (b >> (64 - o))) != 0) { ok = false; break; } } if (!ok) break; } if (ok) { bx = x; by = y; break; } }
                if (bx < 0) return false; bas[sn] = Math.Max(y0, by - 6); u.X = bx; u.Y = by; for (int yy = 0; yy < u.H; yy++) for (int q = 0; q < u.Bit[yy].Length; q++) { ulong b = u.Bit[yy][q]; int o = bx & 63, b0 = (by + yy) * ks + (bx >> 6) + q; dolu[b0] |= b << o; if (o > 0) dolu[b0 + 1] |= b >> (64 - o); }
            }
            return true;
        }
        double top = 0; foreach (var u in l) foreach (int f in u.F) { var p = g.T[g.F[f * 3]]; var b = g.T[g.F[f * 3 + 1]] - p; var c = g.T[g.F[f * 3 + 2]] - p; top += Math.Abs(b.X * c.Y - b.Y * c.X) / 2 * kap[u.Mal].W * kap[u.Mal].H * u.Kat * u.Kat; }
        float ust = (float)Math.Sqrt((double)S * S / top); var ols = Enumerable.Range(0, 14).Select(i => ust * (1.0f - i * .045f)).ToArray(); List<Kume>? son = null; float sec = 0; var son2 = new List<Kume>?[ols.Length]; Parallel.For(0, ols.Length, i => { var k = l.Select(u => new Kume { F = u.F, Mal = u.Mal, Lo = u.Lo, Hi = u.Hi, Kat = u.Kat }).ToList(); if (Dene(ols[i], k)) son2[i] = k; }); for (int i = 0; i < ols.Length; i++) if (son2[i] is not null) { son = son2[i]; sec = ols[i]; break; } if (son is null) throw new("sığmadı"); yaz($"yerleşti: sıklık {sec:0} göz/m, doluluk %{100 * sec * sec / (ust * ust):0}");
        // Yeni doku yerleri ve kaplama aktarımı
        var T = new Vector2[nf * 3]; var R = new byte[S * S * 3]; var N = new byte[S * S * 3]; var O = new byte[S * S * 3]; var M = new byte[S * S]; Array.Fill(N, (byte)128);
        Parallel.ForEach(son, u =>
        {
            var kp = kap[u.Mal]; float s = MathF.Min(sec * u.Kat, 1.25f); var bo = new Vector2(kp.W, kp.H) * s; float hy = (u.Hi.Y - u.Lo.Y) * bo.Y; var ko = new Vector2(u.X + 1, u.Y + 1) * H; Vector2 Yeni(Vector2 p) { var q = (p - u.Lo) * bo; return (u.R == 0 ? q : new(hy - q.Y, q.X)) + ko; } Vector2 Eski(Vector2 p) { p -= ko; if (u.R == 1) p = new(p.Y, hy - p.X); return p / bo + u.Lo; }
            foreach (int f in u.F) for (int k = 0; k < 3; k++) T[f * 3 + k] = Yeni(g.T[g.F[f * 3 + k]]) / S; int ad = Math.Max(1, (int)MathF.Round(1 / s));
            for (int y = 0; y < u.H; y++) for (int x = 0; x < u.W; x++) if ((u.Bit[y][x >> 6] >> (x & 63) & 1) != 0) for (int q = 0; q < H * H; q++)
            {
                int px = (u.X + x) * H + q % H, py = (u.Y + y) * H + q / H; if (px >= S || py >= S) continue; Vector3 r = default, n = default, o = default; for (int sy = 0; sy < ad; sy++) for (int sx = 0; sx < ad; sx++) { var e = Eski(new(px + (sx + .5f) / ad, py + (sy + .5f) / ad)); if (kp.R is not null) r += Al2(kp.R, kp.W, kp.H, e); if (kp.N is not null) n += Al2(kp.N, kp.W, kp.H, e); if (kp.O is not null) o += Al2(kp.O, kp.W, kp.H, e); } float b = 1f / (ad * ad); r *= b; n *= b; o *= b; int i = (py * S + px) * 3; M[py * S + px] = 255;
                void Yz(byte[] h, Vector3 c) { h[i] = (byte)Math.Clamp(c.X + .5f, 0, 255); h[i + 1] = (byte)Math.Clamp(c.Y + .5f, 0, 255); h[i + 2] = (byte)Math.Clamp(c.Z + .5f, 0, 255); }
                Yz(R, r); if (kp.O is not null) Yz(O, o); else Yz(O, new(0, 200, 255)); if (kp.N is null) { N[i] = 255; N[i + 1] = N[i + 2] = 128; } else { if (u.R == 1) n = new(n.X, 255 - n.Z, n.Y); Yz(N, n); }
            }
        });
        // Dokusu değişen köşeler çoğalır.
        var P2 = new List<Vector3>(); var N2 = new List<Vector3>(); var T2 = new List<Vector2>(); var J2 = new List<byte>(); var W2 = new List<float>(); var kay = new List<int>(); var F2 = new int[nf * 3]; var va = new Dictionary<(int, int, int), int>(); for (int i = 0; i < nf * 3; i++) { int v = g.F[i]; var k = (v, (int)MathF.Round(T[i].X * 4e5f), (int)MathF.Round(T[i].Y * 4e5f)); if (!va.TryGetValue(k, out F2[i])) { va[k] = F2[i] = P2.Count; P2.Add(g.P[v]); N2.Add(g.N[v]); T2.Add(T[i]); kay.Add(v); for (int c = 0; c < 4; c++) { J2.Add(g.J[v * 4 + c]); W2.Add(g.W[v * 4 + c]); } } }
        var y2 = new Ag { P = [.. P2], N = [.. N2], T = [.. T2], F = F2, J = [.. J2], W = [.. W2] }; y2.Yaz(cik + ".ham"); void Bay<X>(string ad, X[] a) where X : unmanaged => File.WriteAllBytes(cik + ad, System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()).ToArray()); Bay("_ada.i4", ada); Bay("_kaynak.i4", kay.ToArray()); File.WriteAllBytes(cik + "_renk.bgr", R); File.WriteAllBytes(cik + "_normal.bgr", N); File.WriteAllBytes(cik + "_orm.bgr", O); File.WriteAllBytes(cik + "_maske.g", M);
        // Göz başına üçgen: boyama betiği yerini ve yönünü buradan bulur.
        var yz = new int[S * S]; Array.Fill(yz, -1); foreach (float pay in new[] { 1.2f, 0f }) for (int f = 0; f < nf; f++) foreach (var (x, y) in Ada.Tara(T[f * 3] * S, T[f * 3 + 1] * S, T[f * 3 + 2] * S, S, S, pay)) if (pay == 0 || yz[y * S + x] < 0) yz[y * S + x] = f; Bay("_yuz.i4", yz); File.WriteAllText(cik + "_siklik.txt", sec.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
    static Vector3 Al2(byte[] b, int w, int h, Vector2 t) { float x = t.X * w - .5f, y = t.Y * h - .5f; int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y); float fx = x - i, fy = y - j; Vector3 C(int a, int c) { a = Math.Clamp(a, 0, w - 1); c = Math.Clamp(c, 0, h - 1); int k = (c * w + a) * 3; return new(b[k], b[k + 1], b[k + 2]); } return Vector3.Lerp(Vector3.Lerp(C(i, j), C(i + 1, j), fx), Vector3.Lerp(C(i, j + 1), C(i + 1, j + 1), fx), fy); }

    /// <summary>Dışarıdan hiç görünmeyen üçgenleri bulur (kıyafet altındaki gövde, miğfer içi). Çıktı: üçgen başına açıklık.</summary>
    public static float[] Aciklik(Ag g, int say)
    {
        var ag = new Agac(g); int nf = g.F.Length / 3; var r = new float[nf]; var yon = new Vector3[say]; for (int i = 0; i < say; i++) { float z = 1 - 2 * (i + .5f) / say, a = i * 2.399963f, q = MathF.Sqrt(1 - z * z); yon[i] = new(q * MathF.Cos(a), z, q * MathF.Sin(a)); }
        Parallel.For(0, nf, f => { Vector3 a = g.P[g.F[f * 3]], b = g.P[g.F[f * 3 + 1]], c = g.P[g.F[f * 3 + 2]], n = Vector3.Cross(b - a, c - a); if (n.LengthSquared() < 1e-20f) return; n = Vector3.Normalize(n); int acik = 0; foreach (var (u, v) in new[] { (.33f, .33f), (.08f, .08f), (.84f, .08f), (.08f, .84f) }) { var p = a + (b - a) * u + (c - a) * v; foreach (var d in yon) { float s = Vector3.Dot(d, n); if (MathF.Abs(s) < .05f) continue; if (ag.Isin(p + n * (s > 0 ? 2e-4f : -2e-4f), d, 3, out _, out _, out _, 0, true) < 0) acik++; } } r[f] = acik / (4f * say); }); return r;
    }

    /// <summary>Göz başına kuytu gölgesi (16 cm içindeki açıklık); yarı çözünürlükte ölçülür.</summary>
    public static byte[] Kuytu(Ag g, int[] yz, int S)
    {
        var ag = new Agac(g); var G = new byte[S * S]; Array.Fill(G, (byte)255);
        Parallel.For(0, S / 2, yy =>
        {
            var rng = new Random(yy * 7919 + 13); for (int xx = 0; xx < S / 2; xx++)
            {
                int f = -1, x = 0, y = 0; for (int q = 0; q < 4 && f < 0; q++) { x = xx * 2 + q % 2; y = yy * 2 + q / 2; f = yz[y * S + x]; } if (f < 0) continue; int i = g.F[f * 3], j = g.F[f * 3 + 1], l = g.F[f * 3 + 2]; Vector2 a = g.T[i] * S, b = g.T[j] * S - a, c = g.T[l] * S - a, p = new Vector2(x + .5f, y + .5f) - a; float d = b.X * c.Y - b.Y * c.X; if (MathF.Abs(d) < 1e-9f) continue; float u = Math.Clamp((p.X * c.Y - p.Y * c.X) / d, 0, 1), v = Math.Clamp((b.X * p.Y - b.Y * p.X) / d, 0, 1); if (u + v > 1) { float t = u + v; u /= t; v /= t; }
                var P = g.P[i] * (1 - u - v) + g.P[j] * u + g.P[l] * v; var n = Vector3.Cross(g.P[j] - g.P[i], g.P[l] - g.P[i]); if (n.LengthSquared() < 1e-20f) continue; n = Vector3.Normalize(n); if (Vector3.Dot(n, g.N[i] + g.N[j] + g.N[l]) < 0) n = -n; const int say = 32; float acik = 0; var q1 = Vector3.Normalize(Vector3.Cross(n, MathF.Abs(n.X) < .9f ? Vector3.UnitX : Vector3.UnitY)); var q2 = Vector3.Cross(n, q1); float don = rng.NextSingle();
                for (int s = 0; s < say; s++) { float r2 = (s + rng.NextSingle()) / say, an = MathF.Tau * (s * .61803f + don), rr = MathF.Sqrt(r2); int h = ag.Isin(P + n * .0015f, q1 * (rr * MathF.Cos(an)) + q2 * (rr * MathF.Sin(an)) + n * MathF.Sqrt(1 - r2), .16f, out float t, out _, out _); acik += h < 0 ? 1 : t / .16f * .8f; } byte k = (byte)(255 * acik / say); for (int q = 0; q < 4; q++) G[(yy * 2 + q / 2) * S + xx * 2 + q % 2] = k;
            }
        }); return G;
    }
}
