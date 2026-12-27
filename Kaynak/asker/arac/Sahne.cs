using System.Numerics; using System.Text.Json;
/// <summary>Pozlu ağları ışın izleyerek çizer. Işık, gök ve ton eşleme oyundakinin (TownLight.cs) yaklaşığıdır.</summary>
public static class Sahne
{
    sealed record Kap(byte[] R, byte[]? N, byte[]? O, int W, int H);
    static Vector3 Lin(Vector3 c) { float F(float x) { x /= 255; return x <= .04045f ? x / 12.92f : MathF.Pow((x + .055f) / 1.055f, 2.4f); } return new(F(c.X), F(c.Y), F(c.Z)); }
    static Vector3 Al(byte[] b, int w, int h, Vector2 t, float lod)
    {
        // Uzakta kırpışmasın: gerekirse 2^n gözlük kare ortalaması
        int ad = Math.Clamp((int)MathF.Round(lod), 1, 12); float x = t.X * w - .5f, y = t.Y * h - .5f; if (ad == 1) { int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y); float fx = x - i, fy = y - j; Vector3 C(int a, int c) { a = ((a % w) + w) % w; c = ((c % h) + h) % h; int k = (c * w + a) * 3; return new(b[k + 2], b[k + 1], b[k]); } return Vector3.Lerp(Vector3.Lerp(C(i, j), C(i + 1, j), fx), Vector3.Lerp(C(i, j + 1), C(i + 1, j + 1), fx), fy); }
        var s = Vector3.Zero; int n = 0; int st = Math.Max(1, ad / 4); for (int dy = -ad / 2; dy <= ad / 2; dy += st) for (int dx = -ad / 2; dx <= ad / 2; dx += st) { int a = Math.Clamp((int)x + dx, 0, w - 1), c = Math.Clamp((int)y + dy, 0, h - 1), k = (c * w + a) * 3; s += new Vector3(b[k + 2], b[k + 1], b[k]); n++; } return s / n;
    }
    static float Eg(float x) { x = Math.Clamp(x, 0, 1); return .021f * x + 4.0111f * x * x - 25.682f * x * x * x + 70.359f * MathF.Pow(x, 4) - 74.778f * MathF.Pow(x, 5) + 27.069f * MathF.Pow(x, 6); }
    static Vector3 Ekran(Vector3 c)
    {
        c *= 1.02f; var i = new Vector3(.5449f * c.X + .3738f * c.Y + .0814f * c.Z, .1404f * c.X + .7541f * c.Y + .1054f * c.Z, .0888f * c.X + .1789f * c.Y + .7322f * c.Z); float L(float x) => Eg((MathF.Log2(MathF.Max(x, 1e-10f)) + 12.47393f) / 16.5f); i = new(MathF.Max(0, L(i.X)), MathF.Max(0, L(i.Y)), MathF.Max(0, L(i.Z)));
        var s = Vector3.Clamp(new(1.9646f * i.X - .8559f * i.Y - .1089f * i.Z, -.2993f * i.X + 1.3265f * i.Y - .0271f * i.Z, -.1644f * i.X - .2382f * i.Y + 1.4027f * i.Z), Vector3.Zero, Vector3.One); s = new Vector3(.5f) + (s - new Vector3(.5f)) * 1.18f; float g = (s.X + s.Y + s.Z) / 3; return Vector3.Clamp(new Vector3(g) + (s - new Vector3(g)) * 1.08f, Vector3.Zero, Vector3.One) * 255;
    }
    public static void Ciz(string yol, Action<string> yaz)
    {
        using var js = JsonDocument.Parse(File.ReadAllText(yol)); var k = js.RootElement; int W = k.GetProperty("w").GetInt32(), H = k.GetProperty("h").GetInt32(), aa = k.TryGetProperty("aa", out var q) ? q.GetInt32() : 2;
        var kap = k.GetProperty("doku").EnumerateArray().Select(d => new Kap(File.ReadAllBytes(d.GetProperty("renk").GetString()!), d.TryGetProperty("normal", out var n) ? File.ReadAllBytes(n.GetString()!) : null, d.TryGetProperty("orm", out var o) ? File.ReadAllBytes(o.GetString()!) : null, d.GetProperty("w").GetInt32(), d.GetProperty("h").GetInt32())).ToArray(); var ham = new Dictionary<string, (Ag, Vector4[], int, Vector3)>();
        Vector3 V(JsonElement e) => new(e[0].GetSingle(), e[1].GetSingle(), e[2].GetSingle()); var kareler = k.GetProperty("kare").EnumerateArray().ToArray(); int say = 0;
        Parallel.ForEach(kareler, new ParallelOptions { MaxDegreeOfParallelism = kareler.Length > 6 ? 10 : 1 }, kr =>
        {
            var P = new List<Vector3>(); var N = new List<Vector3>(); var T = new List<Vector2>(); var F = new List<int>(); var mal = new List<int>(); var rn = new List<Vector3>(); var tg = new List<Vector4>();
            foreach (var m in kr.GetProperty("ag").EnumerateArray()) { var g = Ag.Oku(m.GetProperty("yol").GetString()!); int d = m.TryGetProperty("doku", out var dd) ? dd.GetInt32() : -1; var c = m.TryGetProperty("renk", out var cc) ? Lin(V(cc)) : new(.03f); int f0 = P.Count; P.AddRange(g.P); N.AddRange(g.N); T.AddRange(g.T); tg.AddRange(d >= 0 ? Pisir.Teget(g) : new Vector4[g.P.Length]); foreach (int f in g.F) F.Add(f + f0); for (int i = 0; i < g.F.Length / 3; i++) { mal.Add(d); rn.Add(c); } }
            var top = new Ag { P = [.. P], N = [.. N], T = [.. T], F = [.. F] }; var ag = new Agac(top); var tt = tg.ToArray(); Vector3 goz = V(kr.GetProperty("goz")), hed = V(kr.GetProperty("hedef")); float fov = kr.GetProperty("fov").GetSingle(); bool golge = kr.TryGetProperty("golge", out var gg) && gg.GetBoolean(); bool zemin = !kr.TryGetProperty("zemin", out var zz) || zz.GetBoolean(); var arka = kr.TryGetProperty("arka", out var ar) ? V(ar) : new(126, 128, 132); var zr = kr.TryGetProperty("zeminrenk", out var zq) ? Lin(V(zq)) : Lin(new(168, 148, 122));
            var fw = Vector3.Normalize(hed - goz); var r = Vector3.Normalize(Vector3.Cross(fw, Vector3.UnitY)); var u = Vector3.Cross(r, fw); float ta = MathF.Tan(fov * MathF.PI / 360); var gun = Vector3.Normalize(kr.TryGetProperty("gunes", out var gn) ? V(gn) : new(-.306f, .695f, .651f)); var gc = new Vector3(1, .73f, .468f) * 4.3f; Vector3 gok = new Vector3(.76f, .74f, .76f) * 2.4f, yer = new Vector3(.74f, .54f, .35f) * 3.4f; float px = 2 * ta / (H * aa); var cik = new byte[W * H * 3];
            void Satir(int y)
            {
                var toplam = new Vector3[W]; for (int sy = 0; sy < aa; sy++) for (int x = 0; x < W; x++) for (int sx = 0; sx < aa; sx++)
                {
                    var yon = Vector3.Normalize(fw + r * ((x + (sx + .5f) / aa) / W * 2 - 1) * ta * W / H - u * ((y + (sy + .5f) / aa) / H * 2 - 1) * ta); int h = ag.Isin(goz, yon, 200, out float t, out float a, out float b); float tz = zemin && yon.Y < 0 ? -goz.Y / yon.Y : 1e9f; Vector3 renk;
                    if (h >= 0 && t < tz)
                    {
                        int i = top.F[h * 3], j = top.F[h * 3 + 1], l = top.F[h * 3 + 2]; float w = 1 - a - b; var n = Vector3.Normalize(top.N[i] * w + top.N[j] * a + top.N[l] * b); var fn = Vector3.Normalize(Vector3.Cross(top.P[j] - top.P[i], top.P[l] - top.P[i])); if (Vector3.Dot(fn, yon) > 0) { fn = -fn; } if (Vector3.Dot(n, fn) < 0) n = -n; var alb = rn[h]; float ac = 1, pu = .6f, lift = 0, met = 0;
                        if (mal[h] >= 0) { var kp = kap[mal[h]]; var uv = top.T[i] * w + top.T[j] * a + top.T[l] * b; float ua = MathF.Abs((top.T[j].X - top.T[i].X) * (top.T[l].Y - top.T[i].Y) - (top.T[j].Y - top.T[i].Y) * (top.T[l].X - top.T[i].X)), wa = Vector3.Cross(top.P[j] - top.P[i], top.P[l] - top.P[i]).Length(); float lod = t * px * MathF.Sqrt(ua / MathF.Max(wa, 1e-12f)) * kp.W; alb = Lin(Al(kp.R, kp.W, kp.H, uv, lod)); if (kp.N is not null) { var nm = Al(kp.N, kp.W, kp.H, uv, lod) / 127.5f - Vector3.One; var t4 = tt[i] * w + tt[j] * a + tt[l] * b; var tv = new Vector3(t4.X, t4.Y, t4.Z); tv = Vector3.Normalize(tv - n * Vector3.Dot(n, tv)); var bv = Vector3.Cross(n, tv) * tt[i].W; n = Vector3.Normalize(tv * nm.X + bv * nm.Y + n * MathF.Max(nm.Z, .05f)); } if (kp.O is not null) { var o = Al(kp.O, kp.W, kp.H, uv, lod) / 255; ac = o.X; pu = o.Y; met = o.Z; } lift = kr.TryGetProperty("lift", out var lf) ? lf.GetSingle() : .16f; }
                        var p = goz + yon * t; float isik = golge ? 0 : ag.Isin(p + fn * .003f, gun, 50, out _, out _, out _, 0, true) < 0 ? 1 : 0; float nl = MathF.Max(0, Vector3.Dot(n, gun)); var hv = Vector3.Normalize(gun - yon); float nh = MathF.Max(0, Vector3.Dot(n, hv)), al2 = pu * pu; al2 *= al2; float D = al2 / (MathF.PI * MathF.Pow(nh * nh * (al2 - 1) + 1, 2)), sp = MathF.Min(D * .04f * .5f, 1.2f);
                        // Yakın kuytuluk: birkaç ışın
                        float ku = 0; { var q1 = Vector3.Normalize(Vector3.Cross(fn, MathF.Abs(fn.X) < .9f ? Vector3.UnitX : Vector3.UnitY)); var q2 = Vector3.Cross(fn, q1); const int ks = 6; for (int s = 0; s < ks; s++) { float an = MathF.Tau * (s + ((x * 7 + y * 13 + sx * 3 + sy * 5) % 11) / 11f) / ks; var d = Vector3.Normalize(fn + (q1 * MathF.Cos(an) + q2 * MathF.Sin(an)) * 1.1f); if (ag.Isin(p + fn * .003f, d, .35f, out _, out _, out _, 0, true) < 0) ku += 1f / ks; } }
                        var ort = (gok * (.5f + .5f * n.Y) + yer * (.5f - .5f * n.Y)) * ac * (.45f + .55f * ku); var kn = new Vector3(.74f, .79f, .87f) * .7f * (MathF.Max(0, Vector3.Dot(n, new(.85f, .47f, .23f))) + MathF.Max(0, Vector3.Dot(n, new(-.85f, .47f, -.23f)))); float fr = .04f + .5f * MathF.Pow(1 - MathF.Max(0, -Vector3.Dot(n, yon)), 5) * (1 - pu);
                        renk = alb * (1 - met * .6f) * (gc * nl * isik + ort + kn) + alb * lift + gc * sp * nl * isik + gok * fr * .3f * ac;
                        renk = Ekran(renk);
                    }
                    else if (tz < 60) { var p = goz + yon * tz; bool is2 = !golge && ag.Isin(p + new Vector3(0, .002f, 0), gun, 50, out _, out _, out _, 0, true) < 0; float ku = 0; const int ks = 6; for (int s = 0; s < ks; s++) { float an = MathF.Tau * (s + ((x * 7 + y * 13 + sx * 3 + sy * 5) % 11) / 11f) / ks; if (ag.Isin(p + new Vector3(0, .002f, 0), Vector3.Normalize(new Vector3(MathF.Cos(an), .8f, MathF.Sin(an))), .4f, out _, out _, out _, 0, true) < 0) ku += 1f / ks; } var kare = (MathF.Abs(p.X / .5f - MathF.Round(p.X / .5f)) < .012f || MathF.Abs(p.Z / .5f - MathF.Round(p.Z / .5f)) < .012f) ? .82f : 1; renk = Ekran(zr * kare * (gc * (is2 ? .695f : 0) + gok * (.4f + .6f * ku))); renk = Vector3.Lerp(renk, arka, Math.Clamp((tz - 8) / 30, 0, 1)); }
                    else renk = arka;
                    toplam[x] += renk;
                }
                for (int x = 0; x < W; x++) { var c = toplam[x] / (aa * aa); int o = (y * W + x) * 3; cik[o] = (byte)Math.Clamp(c.Z, 0, 255); cik[o + 1] = (byte)Math.Clamp(c.Y, 0, 255); cik[o + 2] = (byte)Math.Clamp(c.X, 0, 255); }
            }
            if (kareler.Length > 6) for (int y = 0; y < H; y++) Satir(y); else Parallel.For(0, H, Satir);
            File.WriteAllBytes(kr.GetProperty("cikti").GetString()!, cik); Interlocked.Increment(ref say);
        });
        yaz($"{say} kare çizildi");
    }
}
