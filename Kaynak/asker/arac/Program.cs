using System.Diagnostics; using System.Numerics;
var sw = Stopwatch.StartNew(); string D = args[1]; void Yaz(string s) => Console.WriteLine($"[{sw.Elapsed.TotalSeconds:0.0}] {s}");
switch (args[0])
{
    case "ham": // Yüksek modelin yakın resimleri
    {
        var H = Ag.Oku($"{D}/soldier.ham"); var ag = new Agac(H); var renk = Doku.Oku($"{D}/soldier_renk.bgr", 4096, 4096); Yaz("kuruldu");
        Vector3 V(string s) { var a = s.Split(',').Select(float.Parse).ToArray(); return new(a[0], a[1], a[2]); }
        var kare = args[3..].Select(s => s.Split(';')).ToArray(); int S = 700; var cik = new byte[S * S * 3 * kare.Length];
        for (int k = 0; k < kare.Length; k++) Ciz.Isinla(H, ag, renk, V(kare[k][0]), V(kare[k][1]), float.Parse(kare[k][2]), S, cik, k * S, S * kare.Length);
        File.WriteAllBytes(args[2], cik); Yaz($"{S * kare.Length}x{S}"); break;
    }
    case "sahne": Sahne.Ciz(args[1], Yaz); break;
    case "atlas": Atlas.Yap(args[1], Yaz); break; // Hazır karakter: kaplamaları tek karede toplar
    case "aciklik": // ağ, çıktı, ışın sayısı
        File.WriteAllBytes(args[2], System.Runtime.InteropServices.MemoryMarshal.AsBytes(Atlas.Aciklik(Ag.Oku(args[1]), int.Parse(args[3])).AsSpan()).ToArray()); Yaz("bitti"); break;
    case "azalt": // ağ, üçgenlerin adaları, köşe önemleri, göz sıklığı (göz/m), doku boyu, çıktı, hedef:ufak parça boyu...
    {
        X[] Oku<X>(string yol) where X : unmanaged => System.Runtime.InteropServices.MemoryMarshal.Cast<byte, X>(File.ReadAllBytes(yol)).ToArray(); float Sa(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        var g = Ag.Oku(args[1]); var az = new Azalt(g, Oku<int>(args[2]), Oku<float>(args[3]), Sa(args[5]) / Sa(args[4])); var yeni = new Dictionary<int, int>(); var kose = new List<(Vector3 P, Vector3 N, Vector2 T, int Kaynak)>(); int d = 0; var tum = new List<int[]>();
        foreach (string h in args[7..]) { var p = h.Split(':'); int sil = az.Ufak(Sa(p[1])); double hata = az.Yap(int.Parse(p[0])); var f = az.Topla(yeni, kose); tum.Add(f); File.WriteAllBytes($"{args[6]}_f{d++}.i4", System.Runtime.InteropServices.MemoryMarshal.AsBytes(f.AsSpan()).ToArray()); Yaz($"{f.Length / 3} üçgen, ufak parçadan silinen {sil}, hata {hata * 1000:0.000}, köşe {kose.Count}"); }
        new Ag { P = [.. kose.Select(k => k.P)], N = [.. kose.Select(k => k.N)], T = [.. kose.Select(k => k.T)], F = [], J = [.. kose.SelectMany(k => g.J[(k.Kaynak * 4)..(k.Kaynak * 4 + 4)])], W = [.. kose.SelectMany(k => g.W[(k.Kaynak * 4)..(k.Kaynak * 4 + 4)])] }.Yaz(args[6] + ".ham");
        // Teğet, köşeyi kullanan en ayrıntılı düzeyden gelir.
        var tg = new Vector4[kose.Count]; var var_ = new bool[kose.Count]; foreach (var f in tum) { var t = Pisir.Teget(new Ag { P = [.. kose.Select(k => k.P)], N = [.. kose.Select(k => k.N)], T = [.. kose.Select(k => k.T)], F = f }); foreach (int v in f) if (!var_[v]) { var_[v] = true; tg[v] = t[v]; } }
        File.WriteAllBytes(args[6] + "_teget.f4", System.Runtime.InteropServices.MemoryMarshal.AsBytes(tg.AsSpan()).ToArray()); break;
    }
    case "ao": // ağ, göz başına üçgen, doku boyu, çıktı: kuytu gölgesi
    {
        var g = Ag.Oku(args[1]); int S = int.Parse(args[3]); var yz = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, int>(File.ReadAllBytes(args[2])).ToArray(); File.WriteAllBytes(args[4], Atlas.Kuytu(g, yz, S)); Yaz("bitti"); break;
    }
    case "sade": // Sadeleştir: hedef üçgen sayısı
    {
        var R = Ag.Oku($"{D}/soldier-rigged.ham").Kaynastir(); var om = new float[R.P.Length]; for (int i = 0; i < om.Length; i++) om[i] = Onem(R.P[i]);
        var L = Sade.Yap(R, int.Parse(args[2]), om); L.Yaz($"{D}/sade.ham"); Yaz($"köşe {L.P.Length}, üçgen {L.F.Length / 3}"); string Say(string a, Func<Vector3, bool> b) => $"{a} {Enumerable.Range(0, L.F.Length / 3).Count(t => b(L.P[L.F[t * 3]]))}"; Yaz(string.Join(", ", Say("yüz", Yuzde), Say("baş", p => p.Y > 1.5f), Say("eller", El), Say("bot", p => p.Y < .22f))); break;
    }
    case "uv":
    {
        var L = Ag.Oku($"{D}/sade.ham"); L.Normaller(); var ad = Ada.Bol(L, 0, Bolge, Yogun, Yaz); Ada.Yerlestir(ad, 1024, 2, Yaz); var g = Ada.Topla(L, ad, out _); g.Yaz($"{D}/acik.ham"); Yaz($"köşe {g.P.Length}, üçgen {g.F.Length / 3}"); break;
    }
    case "pisir":
    {
        int S = int.Parse(args[2]); var L = Ag.Oku($"{D}/acik.ham"); var H = Ag.Oku($"{D}/soldier.ham"); H.N = NormalKaynak(H); var ag = new Agac(H); Yaz("ağaç"); Pisir.Yap(L, H, ag, Doku.Oku($"{D}/soldier_renk.bgr", 4096, 4096), Doku.Oku($"{D}/soldier_normal.bgr", 4096, 4096), S, $"{D}/pis", Yaz);
        // Kemik ağırlıkları için: her köşenin iskeletli modeldeki en yakın yeri
        var R = Ag.Oku($"{D}/soldier-rigged.ham"); var ra = new Agac(R); var J = new float[L.P.Length * 24]; Parallel.For(0, L.P.Length, i => { int f = ra.Yakin(L.P[i], out float u, out float v, out _); for (int c = 0; c < 3; c++) { int k = R.F[f * 3 + c]; float w = c == 0 ? 1 - u - v : c == 1 ? u : v; for (int q = 0; q < 4; q++) J[i * 24 + R.J[k * 4 + q]] += w * R.W[k * 4 + q]; } });
        File.WriteAllBytes($"{D}/agirlik24.f4", System.Runtime.InteropServices.MemoryMarshal.AsBytes(J.AsSpan()).ToArray()); var tg = Pisir.Teget(L); File.WriteAllBytes($"{D}/teget.f4", System.Runtime.InteropServices.MemoryMarshal.AsBytes(tg.AsSpan()).ToArray()); Yaz("bitti"); break;
    }
}
static Vector3[] NormalKaynak(Ag h) => [.. h.N.Select(n => n.LengthSquared() > 0 ? Vector3.Normalize(n) : Vector3.UnitY)];
static bool Yuzde(Vector3 p) => p.Y is > 1.50f and < 1.70f && p.Z > .03f && MathF.Abs(p.X) < .085f;
static bool El(Vector3 p) => MathF.Abs(p.X) > .485f;
// Hata çarpanı: yüz ve parmaklar daha çok üçgen alır, düz bez daha az.
static float Onem(Vector3 p) => Yuzde(p) ? 9 : El(p) ? 7 : p.Y > 1.48f ? 2.5f : p.Y < .22f ? 1.6f : 1;
static float Yogun(Vector3 p) => Yuzde(p) ? 1.9f : p.Y > 1.48f ? 1.25f : El(p) ? 1.25f : p.Y < .02f ? .45f : p.Y < .22f ? 1f : p.Z < -.02f && p.Y > .9f ? .9f : 1;
// Dikişler gözden uzak yerlere gelsin: gövde ön/arka, bacak ve kol iç/dış, baş ön/arka.
static int Bolge(Vector3 p, Vector3 n)
{
    int yan = p.X > 0 ? 1 : 0; float ax = MathF.Abs(p.X);
    if (p.Y < .035f && n.Y < -.5f) return 10 + yan; // Taban
    if (p.Y < .235f) return n.X * (p.X > 0 ? 1 : -1) > 0 ? 12 + yan : 14 + yan;
    float el = (ax - .485f) * .77f + (1.03f - p.Y) * .64f; // Kolun gidiş yönünde bilekten öte
    if (ax > .46f && el > 0) return n.Z > 0 ? 16 + yan : 18 + yan;
    if (ax > .215f && p.Y > .95f && p.Y < 1.42f && ax > .215f + (p.Y - .95f) * -.0f + MathF.Max(0, 1.18f - p.Y) * .35f) return n.Z > 0 ? 20 + yan : 22 + yan;
    if (p.Y > 1.475f) { if (p.Y > 1.66f + (p.Z < 0 ? -.05f : 0) && n.Y > .55f) return 30; return n.Z > (p.Z > 0 ? -.45f : .6f) ? 31 : 32; }
    if (p.Y > .93f) return n.Z > 0 ? 40 : 41;
    return n.X * (p.X > 0 ? 1 : -1) > 0 ? 50 + yan : 52 + yan;
}
public static class Ciz
{
    public static void Isinla(Ag H, Agac ag, Doku? renk, Vector3 goz, Vector3 hedef, float fov, int S, byte[] cik, int ox, int en)
    {
        var f = Vector3.Normalize(hedef - goz); var r = Vector3.Normalize(Vector3.Cross(f, Vector3.UnitY)); var u = Vector3.Cross(r, f); float k = MathF.Tan(fov * MathF.PI / 360); var gun = Vector3.Normalize(goz - hedef + new Vector3(.6f, 1.2f, .3f)); Parallel.For(0, S, y =>
        {
            for (int x = 0; x < S; x++)
            {
                var yon = Vector3.Normalize(f + r * ((x + .5f) / S * 2 - 1) * k - u * ((y + .5f) / S * 2 - 1) * k); int h = ag.Isin(goz, yon, 50, out float t, out float a, out float b); Vector3 c = new(90); if (h >= 0)
                {
                    int i = H.F[h * 3], j = H.F[h * 3 + 1], l = H.F[h * 3 + 2]; var n = Vector3.Normalize(H.N[i] * (1 - a - b) + H.N[j] * a + H.N[l] * b); float g = .45f + .75f * MathF.Max(0, Vector3.Dot(n, gun)); c = renk is null ? new(150) : renk.Al(H.T[i] * (1 - a - b) + H.T[j] * a + H.T[l] * b) * 1.7f; c *= g;
                }
                int q = (y * en + ox + x) * 3; cik[q] = (byte)Math.Clamp(c.X, 0, 255); cik[q + 1] = (byte)Math.Clamp(c.Y, 0, 255); cik[q + 2] = (byte)Math.Clamp(c.Z, 0, 255);
            }
        });
    }
}
