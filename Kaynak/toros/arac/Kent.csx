/// <summary>TOROS'un yapıları, zemini, siperleri ve çevresi. Bütün ölçüler metre.</summary>
static partial class City
{
    static void Skins()
    {
        void S(string n, Skin s) => K.Skins[n] = s; V3 C(float r, float g, float b) => K.Rgb(r, g, b);
        S("kum_beton", new("doku", "beton", .25f, C(.945f, .905f, .845f), 1f, .4f)); S("seramik", new("doku", "seramik", 1 / 2.4f, C(1f, .99f, .965f), 1f, .5f)); S("siva_kum", new("doku", "siva", 1 / 3f, C(.975f, .885f, .765f), 1f, .35f)); S("seramik_serin", new("doku", "seramik", 1 / 2.4f, C(.955f, .985f, 1f), 1f, .5f)); S("sacak_siva_kum", new("duz", null, 1, C(.89f, .805f, .69f), .7f, .4f)); S("sacak_seramik_serin", new("duz", null, 1, C(.875f, .90f, .915f), .5f, .5f)); S("asfalt", new("doku", "asfalt", .5f, C(1f, .985f, .96f), 1f, .25f)); S("firca", new("doku", "metal", .5f, V3.One, 1f, .5f, .6f)); S("cizgi", new("duz", null, 1, C(.93f, .92f, .89f), .7f, .3f)); S("harf_a", new("yazi", null, 1, C(.10f, .33f, .52f), .5f)); S("harf_b", new("yazi", null, 1, C(.62f, .30f, .07f), .5f)); S("beyaz", new("duz", null, 1, C(.90f, .89f, .865f), .45f)); S("zemin", new("doku", "zemin", .25f, V3.One * Lift, 1f, .3f)); S("sacak_kum_beton", new("duz", null, 1, C(.845f, .80f, .735f), .7f, .4f)); S("sacak_seramik", new("duz", null, 1, C(.895f, .885f, .855f), .5f, .5f)); S("serit", new("doku", "serit", 1 / 3f, V3.One, 1f, .3f));
        S("ahsap", new("doku", "ahsap", .5f, C(1f, .97f, .93f), 1f, .35f)); S("ahsap_tavan", new("doku", "ahsap", .5f, C(1f, .95f, .88f), 1f, .3f)); S("ahsap_dilme", new("duz", null, 1, C(.77f, .645f, .50f), .6f, .35f)); S("panel", new("doku", "panel", .5f, V3.One, 1f, .7f)); S("cakil", new("doku", "cakil", 1 / 1.5f, V3.One, 1f, .2f)); S("bozkir", new("doku", "bozkir", .125f, V3.One, 1f, .15f)); S("yesil_dam", new("doku", "bozkir", .25f, C(.80f, .86f, .72f), 1f, .15f)); S("yol", new("doku", "beton", .25f, C(.62f, .61f, .60f), 1f, .3f)); S("izgara", new("doku", "izgara", 1f, C(.95f, .96f, .97f), 1f, .5f));
        S("koyu", new("duz", null, 1, C(.24f, .25f, .27f), .42f, .5f)); S("metal", new("duz", null, 1, C(.78f, .79f, .80f), .32f, .5f, .8f)); S("cam", new("cam", null, 1, new(.70f, .80f, .82f), .05f)); S("cam_sera", new("cam", null, 1, new(.90f, .95f, .93f), .05f)); foreach (var (n, m) in ((string, float)[])[("guvenlik_kulubesi0", .05f), ("elektrik_dolabi0", .3f), ("elektrik_dolabi1", .3f), ("donanim_sandigi0", .3f), ("bilgi_ekrani0", .1f), ("sade_bank0", .1f)]) S("hz_" + n, new("doku", "hz_" + n, 1, V3.One, n[0] is 'e' or 'd' ? 1.8f : 1f, n[0] is 'e' or 'd' ? .3f : .5f, n[0] is 'e' or 'd' ? .08f : m)); S("cam_mat", new("duz", null, 1, C(.50f, .585f, .625f), .34f, .7f)); S("cati", new("duz", null, 1, C(.545f, .575f, .605f), .9f, .1f)); S("cam_koyu", new("duz", null, 1, C(.07f, .085f, .10f), .06f, 1f)); S("led", new("duz", null, 1, C(.95f, .94f, .9f), .5f, .3f, 0, new(2.3f, 2.1f, 1.75f)));
        S("led_mavi", new("duz", null, 1, C(.2f, .4f, .8f), .5f, .3f, 0, new(.10f, .42f, 1.6f))); S("led_bordo", new("duz", null, 1, C(.6f, .1f, .15f), .5f, .3f, 0, new(1.5f, .08f, .12f))); S("mavi", new("duz", null, 1, C(.13f, .24f, .42f), .5f)); S("bordo", new("duz", null, 1, C(.45f, .10f, .15f), .5f));
        S("ic_zemin", new("duz", null, 1, C(.70f, .64f, .56f), .35f)); S("ic_tavan", new("duz", null, 1, C(.88f, .87f, .84f), .9f)); S("ic_duvar", new("duz", null, 1, C(.86f, .83f, .775f), .8f, .3f)); S("ic_serin", new("duz", null, 1, C(.83f, .86f, .88f), .8f, .3f)); S("ic_isik", new("duz", null, 1, C(.95f, .93f, .88f), .5f, .3f, 0, new(9f, 8f, 6.2f)));
        S("tren", new("duz", null, 1, C(.93f, .935f, .93f), .24f, .5f)); S("yamac", new("doku", "bozkir", .11f, C(.44f, .66f, .52f), 1f, .1f)); S("cam_tren", new("duz", null, 1, C(.20f, .27f, .32f), .10f, .9f)); S("igne", new("duz", null, 1, C(.235f, .37f, .235f), .9f, .1f)); S("kaya", new("duz", null, 1, C(.56f, .62f, .68f), .95f, .1f)); S("kar", new("duz", null, 1, C(.74f, .80f, .87f), .8f, .2f));
        S("ot", new("duz", null, 1, V3.One, .9f, .1f)); S("yaprak", new("duz", null, 1, V3.One, .7f, .2f)); S("govde", new("duz", null, 1, C(.46f, .39f, .32f), .9f, .1f)); S("lastik", new("duz", null, 1, C(.10f, .10f, .11f), .7f, .3f)); S("boya", new("duz", null, 1, V3.One, .22f, .6f)); S("yazi", new("yazi", null, 1, C(.20f, .21f, .23f), .5f)); S("yazi_ak", new("yazi", null, 1, C(.97f, .96f, .93f), .5f)); S("sari", new("duz", null, 1, C(.88f, .60f, .06f), .6f, .3f)); S("turkuaz", new("duz", null, 1, C(.05f, .50f, .54f), .4f, .5f)); S("ray_yatak", new("duz", null, 1, C(.30f, .31f, .33f), .85f, .2f)); S("tabela", new("yazi", "tabela", 1, C(.98f, .98f, .96f), .5f)); S("tabela_isik", new("yazi", "tabela", 1, C(.98f, .98f, .96f), .5f, Glow: new(1.5f, 1.5f, 1.5f))); S("asker", new("duz", null, 1, V3.One, .75f, .2f));
    }

    /// <summary>Köşe rengi oyunda 1'de kesilir; döşemenin rengi bu yüzden Lift'e bölünür, gereçte geri çarpılır.</summary>
    const float Lift = 2.2f;
    static readonly V3 Cool = new V3(1.10f, 1.36f, 1.92f) / Lift, Warm = new V3(1.12f, .98f, .78f) / Lift, Plain = new V3(1.04f, 1.03f, 1.02f) / Lift;

    public static void Build(string plan) { Skins(); Layout(plan); Ground(); foreach (Bina h in Houses) House(h); foreach (Siper c in Covers) Cover(c); foreach (var (a, b, w) in Leaves) Leaf(a, b, w); Gates(); Shades(); Green(); Extras(); Signs(); Outside(); }

    // ---------------------------------------------------------------- Zemin

    /// <summary>Kuzey (A yolu) serin, güney (B yolu) ılık döşeme; üsler ikisinin arası.</summary>
    static V3 Shade(float x, float z) => MathF.Abs(x) > 42.5f && MathF.Abs(z) < 10.5f ? Plain * new V3(1.05f, 1.12f, 1.25f) : z < 0 ? Cool : Warm;

    static void Ground()
    {
        foreach (Kat k in Floors)
        {
            int nx = Math.Max(1, (int)MathF.Ceiling((k.X1 - k.X0) / 1.25f)), nz = Math.Max(1, (int)MathF.Ceiling((k.Z1 - k.Z0) / 1.25f)); float sx = (k.X1 - k.X0) / nx, sz = (k.Z1 - k.Z0) / nz; V3 n = k.AlongX ? new((k.H0 - k.H1) / (k.X1 - k.X0), 1, 0) : new(0, 1, (k.H0 - k.H1) / (k.Z1 - k.Z0)); K.NewGroup();
            bool kerb = k.Z1 - k.Z0 < 1;
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { float x = k.X0 + i * sx, z = k.Z0 + j * sz; V2[] q = [new(x, z), new(x + sx, z), new(x + sx, z + sz), new(x, z + sz)]; if (Houses.Any(h => q.All(p => h.F.Inside(p) && h.F.Far(p) > .3f))) continue; K.Grid(kerb ? "serit" : "zemin", 1, 1, (u, v) => { V2 p = new(x + u * sx, z + v * sz); return (K.At(p, k.At(p)), n, p); }, kerb ? new V3(1.02f, 1.05f, 1.12f) : Shade(x + sx / 2, z + sz / 2), false); }
            // Çarpışma: düz parça kutu, eğim yatırılmış kutu
            float w = k.X1 - k.X0, d = k.Z1 - k.Z0, m = (k.H0 + k.H1) / 2; if (k.H0 == k.H1) { K.Hard("Zemin", new((k.X0 + k.X1) / 2, k.H0 - .5f, (k.Z0 + k.Z1) / 2), new(w, 1, d)); continue; }
            float run = k.AlongX ? w : d, rise = k.H1 - k.H0, t = MathF.Atan2(rise, run), len = MathF.Sqrt(run * run + rise * rise) + .04f, deg = t * 180 / MathF.PI; V3 c = new((k.X0 + k.X1) / 2, m, (k.Z0 + k.Z1) / 2); if (k.AlongX) K.Hard("Egim", c - new V3(-MathF.Sin(t), MathF.Cos(t), 0) * .25f, new(len, .5f, d), 0, deg); else K.Hard("Egim", c - new V3(0, MathF.Cos(t), -MathF.Sin(t)) * .25f, new(len, .5f, w), 90, -deg);
        }
        K.Fine = true;
        foreach (float s in (float[])[-1, 1])
        {
            // Peron kıyısındaki uyarı çizgisi: dış yolun kuzeyi ve trenin önü
            K.Quad("sari", new(s * 38.5f - 12.4f, .214f, -22.10f), new(24.8f, 0, 0), new(0, 0, -.26f), null, 4f);
            // Geçitte trenin yolu: koyu yatağın içinde iki parlak ray, iki yanında sarı uyarı çizgisi
            foreach (float z in (float[])[-.72f, .72f]) { K.Quad("ray_yatak", new(s * 22.2f - 2.3f, .024f, z + .22f), new(4.6f, 0, 0), new(0, 0, -.44f), null, 3f); K.Quad("metal", new(s * 22.2f - 2.3f, .030f, z + .07f), new(4.6f, 0, 0), new(0, 0, -.14f), null, 3f); }
            foreach (float z in (float[])[-1.7f, 1.7f]) K.Quad("sari", new(s * 22.2f - 1.75f, .026f, z + .12f), new(3.5f, 0, 0), new(0, 0, -.24f), null, 3f);
            // Trenin önünde peron kıyısı: kuzeyde 1. peron, güneyde 2. peron
            foreach (var (x0, x1, y, z) in ((float, float, float, float)[])[(1.1f, 10.7f, 1f, -3.7f), (17.9f, 19.9f, 0, -3.7f), (24.6f, 34.2f, 0, -3.7f), (17.3f, 19.9f, 0, 3.55f), (25.6f, 33.8f, 0, 3.55f)]) K.Quad("sari", new(s > 0 ? x0 : -x1, y + .026f, z + .13f), new(x1 - x0, 0, 0), new(0, 0, -.26f), null, 4f);
        }
        K.Fine = false;
        Roads(); Ring(0, -16.2f, 6.5f); Ring(0, 13.4f, 6f);
    }

    static void Ribbon(V2[] p, float w, float y = .012f, string skin = "asfalt", bool follow = true, float side = 0f)
    {
        var c = new List<V2>(); for (int i = 0; i + 1 < p.Length; i++) for (int k = 0; k < 14; k++) { V2 a = p[Math.Max(0, i - 1)], b = p[i], d = p[i + 1], e = p[Math.Min(p.Length - 1, i + 2)]; float t = k / 14f; c.Add(.5f * (2 * b + (d - a) * t + (2 * a - 5 * b + 4 * d - e) * t * t + (3 * b - a - 3 * d + e) * t * t * t)); } c.Add(p[^1]); float len = 0; var at = c.Select((q, i) => len += i == 0 ? 0 : V2.Distance(q, c[i - 1])).ToArray();
        K.Fine = true; K.Grid(skin, c.Count - 1, 3, (i, j) => { V2 d = V2.Normalize(c[Math.Min(i + 1, c.Count - 1)] - c[Math.Max(i - 1, 0)]), n = new(-d.Y, d.X); float o = side + Skirt[j].X * (w / 2 - Skirt[j].Y * .012f); V2 q = c[i] + n * o; float at0 = follow ? Floor(q) : 0, lift = follow ? Math.Clamp(at0 - (Floor(q + d * .4f) + Floor(q - d * .4f) + Floor(q + n * .4f) + Floor(q - n * .4f)) / 4, 0, .035f) : 0; return (new(q.X, at0 + lift + y - (1 - Skirt[j].Y) * .014f, q.Y), V3.UnitY, new(o + w / 2, at[i])); }); K.Fine = false;
    }
    /// <summary>Kenarı yere inen ince şerit kesiti: x yan, y 1 ise üst.</summary>
    static readonly V2[] Skirt = [new(-1, 0), new(-1, 1), new(1, 1), new(1, 0)];
    static void Ring(float x, float z, float r)
    {
        // Kotu değişen yerde (seki, basamak) çizgi kesilir, üstünde kendi kotundan sürer
        K.Fine = true; const int N = 144; V2 At(int i, float q) => new(x + q * MathF.Cos(MathF.Tau * i / N), z + q * MathF.Sin(MathF.Tau * i / N));
        for (int i = 0; i < N; i++) { V2 a = At(i, r - .12f), b = At(i, r + .12f), c = At(i + 1, r + .12f), d = At(i + 1, r - .12f); float y = Floor(a); if (!Open(a, .1f) || !Open(c, .1f) || MathF.Abs(Floor(b) - y) + MathF.Abs(Floor(c) - y) + MathF.Abs(Floor(d) - y) > .05f) continue; y += .026f; V2 u = new(i * .3f, 0), v = new(i * .3f + .3f, .24f); K.NewGroup(); Up("cizgi", K.At(a, y), K.At(b, y), K.At(c, y)); Up("cizgi", K.At(a, y), K.At(c, y), K.At(d, y)); }
        K.Fine = false;
    }
    /// <summary>Yukarı bakan üçgen; köşe sırası kendiliğinden düzelir.</summary>
    static void Up(string skin, V3 a, V3 b, V3 c) { if (V3.Cross(b - a, c - a).Y < 0) (b, c) = (c, b); K.Tri(skin, a, b, c, V3.UnitY, V3.UnitY, V3.UnitY, new(a.X, a.Z), new(b.X, b.Z), new(c.X, c.Z)); }

    /// <summary>Bütün yollar tek parça asfalttır: orta çizgilere uzaklıktan bir alan kurulur, kavşaklar yumuşak birleşir, kenarından tek beyaz çizgi döner.</summary>
    static void Roads()
    {
        V2[] Mirror(V2[] p) => [.. p.Select(q => new V2(-q.X, q.Y))]; V2[] Whole(V2[] p) => [.. p, .. Mirror(p).Reverse()];
        V2[] a0 = [new(50.6f, 0), new(50.4f, -5f), new(48.9f, -9.4f), new(45.6f, -12.6f), new(44.7f, -16.4f), new(43.2f, -20f), new(39.4f, -21.9f), new(35f, -23.1f), new(31.9f, -21.6f), new(31.2f, -17f), new(31.4f, -12.6f), new(29.4f, -8.4f), new(25.6f, -8.6f), new(22.4f, -11.2f), new(17.6f, -12.4f), new(12.5f, -12.6f), new(8.2f, -14.2f), new(4f, -16.9f)],
             b0 = [new(50.6f, 0), new(50.4f, 5f), new(48.9f, 9f), new(45.6f, 11.8f), new(44.8f, 15.4f), new(44f, 19.4f), new(41.4f, 21.9f), new(37.6f, 22.4f), new(35.5f, 20.2f), new(35.7f, 15.4f), new(36.3f, 10f), new(34.6f, 6f), new(30.6f, 4.6f), new(27f, 5f), new(23.4f, 6.9f), new(20.4f, 8.6f), new(19.6f, 12.4f), new(18.6f, 16.2f), new(15.6f, 17.8f), new(11.4f, 17.6f), new(6.8f, 15.2f), new(3.2f, 13.6f)],
             c0 = [new(25.8f, -8.6f), new(22.6f, -5.2f), new(22.1f, 0), new(21.6f, 4.2f), new(20.6f, 8.2f)];
        (float W, V2[] P)[] lanes = [(2.4f, Whole(a0)), (2.4f, Whole(b0)), (1.6f, c0), (1.6f, Mirror(c0))]; // A yolu, B yolu ve trenin arasındaki iki geçit
        V2[][] mid = [.. lanes.Select(l => { V2[] p = l.P; var c = new List<V2>(); for (int i = 0; i + 1 < p.Length; i++) for (int k = 0; k < 10; k++) { V2 a = p[Math.Max(0, i - 1)], b = p[i], d = p[i + 1], e = p[Math.Min(p.Length - 1, i + 2)]; float t = k / 10f; c.Add(.5f * (2 * b + (d - a) * t + (2 * a - 5 * b + 4 * d - e) * t * t + (3 * b - a - 3 * d + e) * t * t * t)); } c.Add(p[^1]); return c.ToArray(); })];
        float Far(V2 q)
        {
            float all = 9; for (int l = 0; l < lanes.Length; l++) { float d = 1e9f; for (int i = 0; i + 1 < mid[l].Length; i++) { V2 a = mid[l][i], s = mid[l][i + 1] - a; d = MathF.Min(d, V2.DistanceSquared(q, a + s * Math.Clamp(V2.Dot(q - a, s) / MathF.Max(s.LengthSquared(), 1e-8f), 0, 1))); } d = MathF.Sqrt(d) - lanes[l].W / 2; float h = MathF.Max(1.5f - MathF.Abs(all - d), 0) / 1.5f; all = MathF.Min(all, d) - h * h * 1.5f / 4; }
            return all;
        }
        const float S = .4f; const int NX = 280, NZ = 136; V2 P(int i, int j) => new(-56f + i * S, -27.2f + j * S); var f = new float[NX + 1, NZ + 1]; Parallel.For(0, NX + 1, new ParallelOptions { MaxDegreeOfParallelism = 6 }, i => { for (int j = 0; j <= NZ; j++) f[i, j] = Far(P(i, j)); });
        V3 Lay(V2 q, float y) { float at = Floor(q), lift = Math.Clamp(at - (Floor(q + new V2(.3f, 0)) + Floor(q - new V2(.3f, 0)) + Floor(q + new V2(0, .3f)) + Floor(q - new V2(0, .3f))) / 4, 0, .035f); return K.At(q, at + lift + y); }
        V2 Out(V2 q) { V2 g = new(Far(q + new V2(.05f, 0)) - Far(q - new V2(.05f, 0)), Far(q + new V2(0, .05f)) - Far(q - new V2(0, .05f))); return g.LengthSquared() < 1e-9f ? default : V2.Normalize(g); }
        K.Fine = true; K.NewGroup();
        for (int i = 0; i < NX; i++) for (int j = 0; j < NZ; j++)
        {
            (V2 Q, float F)[] c = [(P(i, j), f[i, j]), (P(i + 1, j), f[i + 1, j]), (P(i + 1, j + 1), f[i + 1, j + 1]), (P(i, j + 1), f[i, j + 1])]; if (c.All(k => k.F >= 0)) continue; var poly = new List<V2>(); var edge = new List<V2>();
            for (int k = 0; k < 4; k++) { var (a, fa) = c[k]; var (b, fb) = c[(k + 1) % 4]; if (fa < 0) poly.Add(a); if (fa < 0 != fb < 0) { V2 lo = a, hi = b; for (int t = 0; t < 14; t++) { V2 m = (lo + hi) / 2; if (Far(m) < 0 == fa < 0) lo = m; else hi = m; } V2 q = (lo + hi) / 2; poly.Add(q); edge.Add(q); } }
            for (int k = 1; k + 1 < poly.Count; k++) if (MathF.Abs((poly[k].X - poly[0].X) * (poly[k + 1].Y - poly[0].Y) - (poly[k].Y - poly[0].Y) * (poly[k + 1].X - poly[0].X)) > 1e-6f) Up("asfalt", Lay(poly[0], .016f), Lay(poly[k], .016f), Lay(poly[k + 1], .016f));
            for (int k = 0; k + 1 < edge.Count; k += 2) { V2 a = edge[k], b = edge[k + 1]; if (V2.Distance(a, b) < 1e-3f) continue; V2 a2 = a + Out(a) * .16f, b2 = b + Out(b) * .16f; V3 A = Lay(a, .018f), B3 = Lay(b, .018f), C = Lay(b2, .012f), D = Lay(a2, .012f); Up("cizgi", A, B3, C); Up("cizgi", A, C, D); }
        }
        K.Fine = false;
    }

    // ---------------------------------------------------------------- Yapılar

    static string Wall(string s) => s switch { "kum" => "siva_kum", "serin" => "seramik_serin", _ => "seramik" };

    static void House(Bina h)
    {
        if (h.Name.StartsWith("Tren")) { Train(h); return; }
        Foot f = h.F; string skin = Wall(h.Skin); float top = h.Top; List<Op> ops = []; int k = h.Name.Length; bool room = h.Deep > 0;
        void Add(Op o)
        {
            // Yerel zemine oturt, komşu yapıya dayanan ya da sınır dışına bakan açıklığı atla
            float y = -1; for (int i = 0; i <= 4; i++) { var (p, n) = f.At(o.X + o.W * i / 4); V2 q = p + n * .45f; bool rim = MathF.Abs(q.X) > HX || MathF.Abs(q.Y) > HZ; if (rim ? o.Back == "cam" || o.Fins > 0 : !Open(q)) return; y = MathF.Max(y, Floor(q)); }
            if (o.Back == "cam" && y + o.Y < h.Room + .1f) { float up = h.Room + .3f - y - o.Y; o = o with { Y = o.Y + up, H = o.H - up }; if (o.H < .9f) return; }
            float roof = top - 1.0f; if (y + o.Y + o.H > roof) o = o with { H = roof - y - o.Y }; if (o.H < MathF.Min(.5f, o.R * 2.2f) && !o.Back.StartsWith("led")) return; if (o.Back.StartsWith("led") && y + o.Y > top - .85f) return; ops.Add(o with { Y = y + o.Y, R = MathF.Min(o.R, MathF.Min(o.W, o.H) * .48f) });
        }
        foreach (var (a, b) in f.Runs) { float len = b - a; if (len < 1.9f) continue; var (p, n) = f.At((a + b) / 2); Program(Add, Style(h, p, n), a, len, top, room, k++, MathF.Abs(p.X) < 30 ? "led" : p.X > 0 ? "led_bordo" : "led_mavi"); }
        for (int i = 0; i < f.Runs.Count && room; i++) { float a = f.Runs[i].B, b = i + 1 < f.Runs.Count ? f.Runs[i + 1].A : f.Len, len = b - a; if (len < 2.2f || f.Corners.Length < 3) continue; var (p, n) = f.At((a + b) / 2); var (p0, _) = f.At(a); var (p1, _) = f.At(b); if (V2.Dot((p0 + p1) / 2 - p, n) > 0) continue; Add(new(a + .2f, len - .4f, .28f, 2.67f, .4f, .16f, "cam_mat", 0)); }
        // Süpürgelik zemini izler
        K.Grid("koyu", f.P.Count - 1, 1, (i, j) => { V2 p = f.P[i] + f.N[i] * .012f; return (K.At(p, Floor(f.P[i] + f.N[i] * .3f) + (j == 0 ? -.3f : .11f)), new(f.N[i].X, 0, f.N[i].Y), new(f.S[i], j)); });
        B.Facade(skin, f, -.05f, top - (Flat ? .27f : .25f + h.Eave * .45f), ops, null, Seams(h)); // Duvar saçağın altına kadar çıkar; saçağın eni yapıdan yapıya değişir
        B.Eave("sacak_" + skin, f, top, Flat ? .03f : h.Eave, .28f); if (Flat) { B.Cap("cati", B.Inset(f, .25f), top - .05f); return; } B.Cap("beyaz", B.Inset(f, .25f), top - .33f, true, K.Rgb(.97f, .96f, .94f)); if (room && ops.Any(o => o.Back == "cam")) B.Room(f, h.Room - .02f, top - .62f, h.Deep, h.Skin == "serin" ? "ic_serin" : "ic_duvar"); Roof(h);
        Walls(f, top + 2); Lid(f, top);
    }

    /// <summary>Komşu yapının duvara dayandığı yerler: ışık köşelere pişer, duvar burada bölünmezse gizli köşenin yanlış ışığı görünen yüze taşar.</summary>
    static List<float> Seams(Bina h)
    {
        var cut = new List<float>(); bool Shut(float s) { var (p, n) = h.F.At(s); V2 q = p + n * .12f; return Houses.Any(o => o != h && o.F.Inside(q)); }
        bool was = Shut(0); for (float s = .02f; s < h.F.Len; s += .02f) { bool now = Shut(s); if (now != was) { float d = now ? -1 : 1; cut.Add(s + d * .03f); cut.Add(s + d * .5f); } was = now; }
        return cut;
    }

    /// <summary>Plan çizgisi boyunca duvar kutuları.</summary>
    static void Walls(Foot f, float tall)
    {
        for (int i = 0; i + 1 < f.P.Count;) { int j = i + 1; while (j + 1 < f.P.Count && V2.Dot(f.N[j], f.N[i]) > .9995f && V2.Dot(f.N[j + 1], f.N[i]) > .9995f) j++; V2 p = f.P[i], q = f.P[j], d = V2.Normalize(q - p), n = new(-d.Y, d.X), m = (p + q) / 2 - n * .3f; K.Hard("Duvar", new(m.X, tall / 2, m.Y), new(V2.Distance(p, q), tall, .6f), MathF.Atan2(-d.Y, d.X) * 180 / MathF.PI); i = j; }
    }

    /// <summary>Çatının çarpışması.</summary>
    static void Lid(Foot f, float top)
    {
        // Çatı: yarım metrelik şeritler, aynı genişliktekiler tek kutu. Üstten atılan bomba binanın içine düşmez; kenar payını duvar kutuları kapatır
        var (lo, hi) = f.Box(); var open = new List<(float A, float B, float Z)>();
        for (float z = lo.Y; ; z += .5f)
        {
            var row = new List<(float A, float B)>(); bool In(float x) => z < hi.Y && f.Inside(new(x, z + .02f)) && f.Inside(new(x, z + .25f)) && f.Inside(new(x, z + .48f));
            for (float x = lo.X + .125f, from = float.NaN; x < hi.X + .5f; x += .25f) if (In(x)) { if (float.IsNaN(from)) from = x - .125f; } else if (!float.IsNaN(from)) { row.Add((from, x - .125f)); from = float.NaN; }
            foreach (var o in open.Where(o => !row.Contains((o.A, o.B))).ToList()) { K.Hard("Dam", new((o.A + o.B) / 2, top - .15f, (o.Z + z) / 2), new(o.B - o.A, .3f, z - o.Z)); open.Remove(o); }
            foreach (var r in row) if (!open.Any(o => (o.A, o.B) == r)) open.Add((r.A, r.B, z));
            if (z >= hi.Y) break;
        }
    }

    /// <summary>
    /// Duran hızlı tren: iki yolu ayıran uzun beyaz gövde. Burnu ve omuzları yuvarlak, camı tek koyu kuşak; üstüne çıkılmaz.
    /// </summary>
    static void Train(Bina h)
    {
        Foot f = h.F; float top = h.Top; const float In = 1.35f;
        B.Sweep("koyu", f, [new(-.34f, -.05f), new(-.34f, .16f), new(-.12f, .34f)]); B.Sweep("tren", f, [.. B.Bend(new(-.14f, .30f), new(0, .34f), new(0, .62f), 4), new(0, 1.25f), new(0, 1.93f)]);
        B.Sweep("cam_tren", f, [new(-.035f, 1.92f), new(-.035f, 2.45f), new(-.035f, 3.0f)]); B.Sweep("tren", f, [new(-.04f, 1.93f), new(0, 1.93f)]); B.Sweep("tren", f, [new(0, 2.99f), new(-.04f, 2.99f)]);
        B.Sweep("tren", f, [new(0, 2.99f), .. B.Bend(new(0, 3.3f), new(-.05f, top - .12f), new(-In, top), 9)]); Foot roof = B.Inset(f, In); B.Cap("tren", roof, top);
        K.Fine = true; B.Sweep("led", f, [new(.006f, 1.70f), new(.006f, 1.745f)]); B.Sweep("turkuaz", f, [new(.006f, 1.30f), new(.006f, 1.56f)]);
        // Vagon arası körükler ve kapılar: ince koyu çizgiler
        foreach (var (a, b) in f.Runs) { float len = b - a; if (len < 5) continue; int n = Math.Max(1, (int)MathF.Round(len / 8f)); for (int i = 0; i < n; i++) { float s = a + len * (i + .5f) / n; foreach (float o in (float[])[-.62f, 0, .62f]) { var (p, q) = f.At(s + o); if (Houses.Any(k => k != h && k.F.Inside(p + q * .4f))) continue; V3 u = new(-q.Y, 0, q.X); K.Quad("koyu", K.At(p + q * .005f, .62f) - u * .012f, u * .024f, new(0, 1.05f, 0), null, 9); } } }
        K.Fine = false; Walls(f, top); Lid(f, top);
    }

    /// <summary>Cephe türü: yapının adına ve bakılan yöne göre. Üslere bakan duvarlar tablolar için sade kalır; içi olmayan yapıda cam yoktur.</summary>
    static string Style(Bina h, V2 p, V2 n)
    {
        if (MathF.Abs(p.X) > HX - .2f || MathF.Abs(p.Y) > HZ - .2f) return "dis"; bool out_ = n.X * MathF.Sign(p.X) > .8f; // Üsse bakan yüz
        return h.Name.Replace(" Doğu", "").Replace(" Batı", "") switch
        {
            "Gar" => out_ ? MathF.Abs(p.Y) < 10.5f ? "harf" : "karma2" : n.Y < -.8f ? "karma" : "cam", "Bilet Evi" => out_ && p.Y < 10.5f ? "harf" : "dilme",
            "Kuzey Evi" => n.Y > .8f ? "cam" : "karma", "Bekleme Evi" => "karma", "Yamaç Evi" => n.Y < -.8f ? "cam" : "karma2", "Çarşı" or "Kuzey Orta" => "orta",
            "Kuzey Duvarı İç" or "Kuzey Duvarı Dış" or "Kuzey Köşe" => "dilme2", "Yan Duvar" => "harf", _ => "dilme",
        };
    }

    static void Program(Action<Op> add, string kind, float a, float len, float top, bool room, int seed, string glow)
    {
        if (kind == "orta") { float side = (len - 4.4f) / 2; Program(add, room ? "cam" : "dilme", a, side, top, room, seed, glow); Program(add, room ? "cam" : "dilme", a + len - side, side, top, room, seed, glow); return; } // Ortası bölgenin harfine kalır
        const float M = .8f, Lo = .28f, Hi = 2.95f; float free = len - 2 * M;
        void Glass(float x, float w, float lo = Lo) { add(new(x, w, lo, Hi - lo, MathF.Min(.4f, w * .45f), .16f, "cam_mat", 1.5f)); add(new(x, w, 3.75f, 1.35f, .35f, .24f, "cam", 1.5f)); }
        void Wood(float x, float w) => add(new(x, w, Lo, Hi - Lo, .32f, .14f, "ahsap", 0, .17f, "", .05f)); void Louver(float x, float w) => add(new(x, w, Lo, 2.3f, .3f, .12f, "izgara", 0, 0, "koyu", .04f)); void Led(float x, float w) => add(new(x, w, 3.22f, .06f, .025f, .03f, glow, 0, 0, "", .012f));
        void Line(float gap, params (string K, float W)[] seq)
        {
            var got = new List<(string K, float W)>(); float sum = 0; for (int i = 0; i < 40; i++) { var s = seq[(i + seed) % seq.Length]; if (sum + s.W + (got.Count > 0 ? gap : 0) > free + .01f) break; sum += s.W + (got.Count > 0 ? gap : 0); got.Add(s); } if (got.Count == 0) { if (free > 1f) got.Add((room ? "cam" : "ahsap", sum = free)); else return; }
            float grow = (free - sum) / got.Count, x = a + M; foreach (var (k, w0) in got) { float w = w0 + MathF.Min(grow, w0 * .8f), g = grow - (w - w0); x += g / 2; switch (k) { case "cam": Glass(x, w); break; case "ahsap": Wood(x, w); break; case "pencere": Glass(x, w, 1.2f); break; case "izgara": Louver(x, w); break; } x += w + g / 2 + gap; }
        }
        switch (kind)
        {
            case "cam": Line(.8f, ("cam", 4.6f)); Led(a + M, free); break;
            case "karma": Line(.75f, ("cam", 3.8f), ("ahsap", 2.4f)); Led(a + M, free); break;
            case "karma2": Line(.75f, ("ahsap", 2.4f), ("pencere", 3.0f)); Led(a + M, free); break;
            case "ahsap": Line(.7f, ("ahsap", 3.6f), ("pencere", 2.2f)); Led(a + M, free); break;
            case "depo": Line(.9f, ("izgara", 3.0f), ("cam", 3.0f)); Led(a + M, free); break;
            case "dilme": Line(1.6f, ("ahsap", 3.4f)); Led(a + M, free); break;
            case "dilme2": Line(1.8f, ("izgara", 3.2f), ("ahsap", 3.4f)); Led(a + M, free); break;
            case "harf": add(new(a + M, free, 4.15f, .06f, .025f, .03f, glow, 0, 0, "", .012f)); break;
            case "dis": for (int i = 0, n = (int)(free / 5.2f); i < n; i++) add(new(a + M + free * (i + .5f) / n - 1.9f, 3.8f, .9f, 2.3f, .4f, .12f, (i + seed) % 3 == 0 ? "izgara" : "ahsap", 0, 0, "", .05f)); break;
        }
    }

    /// <summary>Damlar: eğik panel sıraları ya da yeşil yatak.</summary>
    static void Roof(Bina h)
    {
        float y = h.Top - .3f; if (h.Deep <= 0 || h.Name.StartsWith("Bekleme") || h.Name.StartsWith("Yamaç")) { if (h.Deep <= 0) return; Foot bed = B.Inset(h.F, .62f); B.Sweep("beyaz", bed, [new(.12f, y - .05f), new(.12f, y + .16f), new(0, y + .16f), new(0, y + .05f)]); B.Cap("yesil_dam", bed, y + .08f); return; }
        Foot g = h.F.Grow(-1.6f); var (lo, hi) = g.Box(); bool Clear(V2 p) => h.F.Inside(p) && h.F.Far(p) > 1.2f; K.Fine = true;
        for (float z = lo.Y + 1.2f; z < hi.Y - 1; z += 2.9f) { float from = float.NaN; for (float x = lo.X; x <= hi.X + 1; x += 1f) { bool ok = Clear(new(x, z - .9f)) && Clear(new(x, z + .9f)); if (ok && float.IsNaN(from)) from = x; if (!ok && !float.IsNaN(from)) { float w = MathF.Floor(x - 1 - from); if (w >= 2) { float x0 = from; V3 v = new(0, .52f, -1.75f); K.Grid("panel", (int)w, 1, (i, j) => (new V3(x0 + i, y + .28f, z + .85f) + v * j, new(0, 1.75f, .52f), new(i, j * 2f))); K.Quad("beyaz", new V3(x0 + w, y + .28f, z + .85f) + v, new(-w, 0, 0), new(0, -.78f, 0), null, 4f); } from = float.NaN; } } }
        K.Fine = false;
    }

    // ---------------------------------------------------------------- Kapılar, gölgelikler

    /// <summary>Kapı kanadı: görüşü kesen ince duvar; ahşap yüz, beyaz yumuşak başlık.</summary>
    static void Leaf(V2 a, V2 b, float w)
    {
        V2 m = (a + b) / 2, d = b - a; float len = d.Length(), yaw = MathF.Atan2(-d.Y, d.X) * 180 / MathF.PI, y = Floor(m) - .15f, h = Floor(m) + 3.4f; Foot f = Foot.Rect(m.X, m.Y, len, w, .3f, yaw); bool wood = len > 2; B.Sweep("koyu", f, [new(-.05f, y), new(-.05f, y + .28f)]); B.Sweep(wood ? "ahsap" : "beyaz", f, [new(-.03f, y + .26f), new(-.015f, y + .29f), new(-.015f, y + 1.4f), new(-.015f, h - .2f)]); B.Sweep("beyaz", f, [new(-.015f, h - .22f), new(0, h - .205f), .. B.Bend(new(0, h - .08f), new(0, h), new(-.08f, h), 4)]); B.Cap("beyaz", B.Inset(f, .08f), h, true, null, 2.5f); /* başlık ahşaptan 1,5 cm taşar: aynı düzlemde titremezler */ K.Hard("Siper", new(m.X, y + (h - y) / 2, m.Y), new(len, h - y, w), yaw);
    }

    /// <summary>Kapı çerçevesi: yumuşak köşeli ters U, altında ince ışık. Üstü açıktır, yalnız ince kiriş geçer.</summary>
    static void Gate(V2 a, V2 b, float floor, string skin, string glow)
    {
        V2 d = V2.Normalize(b - a), m = (a + b) / 2; float len = V2.Distance(a, b), h = floor + 3.7f; const float T = .5f, R = .9f, W = .95f; V3 u = new(d.X, 0, d.Y), n = new(-d.Y, 0, d.X), o = new(m.X, 0, m.Y); var line = new List<(V2 P, V2 N)>(); float x = len / 2;
        line.Add((new(-x, floor - .3f), new(-1, 0))); line.Add((new(-x, floor + 1.4f), new(-1, 0))); for (int i = 0; i <= 8; i++) { float t = MathF.PI / 2 * i / 8; V2 q = new(-MathF.Cos(t), MathF.Sin(t)); line.Add((new V2(-x + R, h - R) + q * R, q)); } for (int i = 0; i <= 8; i++) { float t = MathF.PI / 2 * i / 8; V2 q = new(MathF.Sin(t), MathF.Cos(t)); line.Add((new V2(x - R, h - R) + q * R, q)); } line.Add((new(x, floor + 1.4f), new(1, 0))); line.Add((new(x, floor - .3f), new(1, 0)));
        const float C = .08f; (V2 P, V2 N)[] ring = [(new(0, -W / 2 + C), new(1, -.3f)), (new(0, W / 2 - C), new(1, .3f)), (new(-C, W / 2), new(.3f, 1)), (new(-T + C, W / 2), new(-.3f, 1)), (new(-T, W / 2 - C), new(-1, .3f)), (new(-T, -W / 2 + C), new(-1, -.3f)), (new(-T + C, -W / 2), new(-.3f, -1)), (new(-C, -W / 2), new(.3f, -1)), (new(0, -W / 2 + C), new(1, -.3f))];
        K.Grid(skin, line.Count - 1, 8, (i, j) => { var (p, q) = line[i]; var (r, s) = ring[j]; V2 at = p + q * r.X; V3 dir = u * (q.X * s.X) + V3.UnitY * (q.Y * s.X) + n * s.Y; return (o + u * at.X + V3.UnitY * at.Y + n * r.Y, dir, new(i * .5f, j * .2f)); });
        K.Fine = true; K.Quad(glow, o - u * (x - R - .1f) + V3.UnitY * (h - T - .004f) - n * .04f, u * (2 * (x - R - .1f)), n * .08f, null, 9); K.Fine = false;
        foreach (float s in (float[])[-1, 1]) { V3 c = o + u * (s * (x - T / 2)) + V3.UnitY * (floor + 1.8f); K.Hard("Kapi", c, new(T, 3.8f, W), MathF.Atan2(-d.Y, d.X) * 180 / MathF.PI); }
    }

    /// <summary>Kapıların ışığı takımın yarısını söyler: batıda mavi, doğuda kırmızı.</summary>
    static void Gates() { foreach (var (a, b, y) in Frames) Gate(a, b, y, "beyaz", a.X < 0 ? "led_mavi" : "led_bordo"); }

    static void Shades()
    {
        if (Flat) return;
        foreach (float s in (float[])[-1, 1])
        {
            // Duvara bağlı ince gölgelikler: direksiz, yolun üstü açık kalır
            B.Canopy(s * 33.35f, -8.4f, 90, 12.6f, 2.2f, 4.5f, .16f, 1.5f, []); B.Canopy(s * 27.8f, 9.2f, 0, 10f, 2.1f, 4.4f, .16f, 1f, [], s > 0 ? 0 : MathF.PI); B.Canopy(s * 53.5f, 0, 90, 15f, 2.1f, 4.5f, .16f, 2f, []);
            foreach (var (x, z, yaw) in ((float, float, float)[])[(50.7f, -17f, 90), (26.3f, -15.4f, -90), (34.1f, -15.6f, 90), (10.68f, -17f, 90), (49.2f, 16.6f, 90), (34.3f, 16f, -90), (21.2f, 11.4f, 90), (11.3f, 10.9f, 90)]) Lamp(s * x, z, s * yaw);
        }
    }

    /// <summary>Aydınlatma direği: kökten kıvrılan tek boru, ucunda ince ışık.</summary>
    static void Lamp(float x, float z, float yaw)
    {
        K.Place("lamba", new(x, Floor(new(x, z)), z), yaw, 1, () => { V3 d = -V3.UnitZ, o = default; K.Tube("koyu", [o, o + V3.UnitY * 2f, o + V3.UnitY * 3.9f, o + V3.UnitY * 4.35f + d * .12f, o + V3.UnitY * 4.62f + d * .42f, o + V3.UnitY * 4.70f + d * .8f, o + V3.UnitY * 4.70f + d * 1.5f], [.065f, .055f, .05f, .05f, .05f, .05f, .045f], 10); K.Fine = true; K.Tube("led", [o + V3.UnitY * 4.645f + d * .85f, o + V3.UnitY * 4.645f + d * 1.45f], [.022f, .022f], 6); K.Fine = false; K.Hard("Direk", o + V3.UnitY * 2, new(.16f, 4, .16f)); });
    }

    // ---------------------------------------------------------------- Siperler

    /// <summary>Hazır CC0 parça (parca/*.glb), oyundaki askere göre 1,2 kat; uzaktan sade düzeyi çizilir. Çarpışmasını çağıran koyar.</summary>
    static void Ready(string name, float x, float z, float yaw, int far)
    {
        byte[] b = File.ReadAllBytes($"{Parts}/{name}.glb"); int n = BitConverter.ToInt32(b, 12), bin = 28 + n; var g = System.Text.Json.JsonDocument.Parse(b.AsMemory(20, n)).RootElement;
        void Mesh(int level)
        {
            K.NewGroup(); foreach (var p in g.GetProperty("meshes")[g.GetProperty("nodes")[level].GetProperty("mesh").GetInt32()].GetProperty("primitives").EnumerateArray())
            {
                (int At, int Step, int Kind, int Count) Of(int a) { var q = g.GetProperty("accessors")[a]; var v = g.GetProperty("bufferViews")[q.GetProperty("bufferView").GetInt32()]; int Get(System.Text.Json.JsonElement e, string k) => e.TryGetProperty(k, out var t) ? t.GetInt32() : 0; return (bin + Get(v, "byteOffset") + Get(q, "byteOffset"), Get(v, "byteStride"), q.GetProperty("componentType").GetInt32(), q.GetProperty("count").GetInt32()); }
                var at = p.GetProperty("attributes"); var pos = Of(at.GetProperty("POSITION").GetInt32()); var nor = Of(at.GetProperty("NORMAL").GetInt32()); var uv = Of(at.GetProperty("TEXCOORD_0").GetInt32()); var ix = Of(p.GetProperty("indices").GetInt32());
                float F(int o) => BitConverter.ToSingle(b, o); V3 V(in (int At, int Step, int Kind, int Count) a, int i) { int o = a.At + i * (a.Step == 0 ? 12 : a.Step); return new(F(o), F(o + 4), F(o + 8)); } V2 U(int i) { int o = uv.At + i * (uv.Step == 0 ? 8 : uv.Step); return new(F(o), F(o + 4)); }
                int I(int i) => ix.Kind == 5125 ? BitConverter.ToInt32(b, ix.At + i * 4) : BitConverter.ToUInt16(b, ix.At + i * 2); int m = p.GetProperty("material").GetInt32(); string skin = K.Skins.ContainsKey($"hz_{name}{m}") ? $"hz_{name}{m}" : "cam_mat";
                bool door = skin == "hz_elektrik_dolabi1"; V3 hinge = new(.2825f, 0, .2191f); V3 T(V3 v, V3 h) { if (!door) return v; v -= h; return new V3(.9063f * v.X - .4226f * v.Z, v.Y, .4226f * v.X + .9063f * v.Z) + h; } // Dolabın aralık gelen kapağı menteşesinden 25 derece kapatılır
                for (int i = 0; i < ix.Count; i += 3) { int j = I(i), k = I(i + 1), l = I(i + 2); K.Tri(skin, T(V(pos, j), hinge), T(V(pos, k), hinge), T(V(pos, l), hinge), T(V(nor, j), default), T(V(nor, k), default), T(V(nor, l), default), U(j), U(k), U(l)); }
            }
        }
        K.Place(name, new(x, Floor(new(x, z)), z), yaw, 1.2f, () => Mesh(0), () => Mesh(far));
    }
    /// <summary>Duvar dibindeki birkaç süs; yola taşmaz.</summary>
    static void Extras()
    {
        void Put(string name, float x, float z, float yaw, V3 size) { Ready(name, x, z, yaw, 1); K.Hard("Esya", new(x, Floor(new(x, z)) + size.Y / 2, z), yaw % 180 == 0 ? size : new(size.Z, size.Y, size.X)); }
        foreach (float s in (float[])[-1, 1]) { Put("bilgi_ekrani", s * 16.36f, -8.1f, s * 90, new(.81f, 1.8f, .55f)); Put("bilgi_ekrani", s * 54.16f, 0, s * 270, new(.81f, 1.8f, .55f)); }
    }

    static void Cover(Siper c)
    {
        float y = Floor(new(c.X, c.Z)); Foot f = Foot.Rect(c.X, c.Z, c.W, c.D, .5f);
        switch (c.Kind)
        {
            case "kirmizi" or "mavi": string team = c.Kind == "mavi" ? "mavi" : "bordo"; B.Sweep("koyu", f, [new(-.05f, y), new(-.05f, y + .12f)]); B.Sweep("beyaz", f, [new(-.03f, y + .11f), new(0, y + .14f), new(0, y + 1.2f), new(0, y + c.H - .55f)]); B.Sweep("led_" + team, f, [new(-.02f, y + c.H - .56f), new(-.02f, y + c.H - .48f)]); B.Body(team, f, y + c.H - .49f, y + c.H, .08f); break;
            case "kutu": B.Sweep("koyu", f, [new(-.06f, y - .1f), new(-.06f, y + .1f)]); B.Sweep("ahsap", f, [new(-.04f, y + .09f), new(0, y + .12f), new(0, y + c.H - .17f)]); B.Body("firca", f, y + c.H - .17f, y + c.H, .06f); break;
            case "birim" or "dolap": Unit(c); break;
            case "batarya": Battery(c, y); break;
            case "baba": // Şarj babası: yuvarlak, üstü yumuşak, ışık halkalı
                V3 o = new(c.X, y, c.Z); float r = c.W / 2; K.Lathe("koyu", o, [new(r + .03f, -.05f), new(r + .03f, .10f), new(r - .02f, .12f)], 32); K.Lathe("beyaz", o, [new(r - .02f, .11f), new(r, .16f), new(r, c.H - .36f)], 32); K.Lathe("led", o, [new(r - .012f, c.H - .36f), new(r - .012f, c.H - .30f)], 32); K.Lathe("beyaz", o, [new(r, c.H - .30f), .. Enumerable.Range(0, 7).Select(i => { float a = MathF.PI / 2 * i / 6; return new V2(r - .16f + .16f * MathF.Cos(a), c.H - .16f + .16f * MathF.Sin(a)); }), new(.02f, c.H)], 32); break;
            case "bank": // Uzun ahşap oturak: açık renk kaide, üstü yumuşak ahşap
                B.Sweep("koyu", f, [new(-.10f, y), new(-.10f, y + .12f)]); B.Body("beyaz", f, y + .11f, y + .62f, .05f, .05f, null, null, true); B.Sweep("koyu", f, [new(-.09f, y + .60f), new(-.09f, y + .72f)]); B.Body("ahsap", f, y + .70f, y + c.H, .09f, .05f, null, null, true); K.Fine = true; B.Sweep("led", f, [new(-.08f, y + .64f), new(-.08f, y + .68f)]); K.Fine = false; break;
            case "kiosk": Unit(c); break; // Peron büfesi: A bölgesinin ana siperi
            case "saksi": B.Planter(f, y, c.H, "beyaz", 5f, .42f, c.Z > 0); break;
            default: throw new($"bilinmeyen siper: {c.Kind}");
        }
        K.Hard("Siper", new(c.X, y + c.H / 2, c.Z), c.Kind is "baba" ? new(c.W * .9f, c.H, c.D * .9f) : new(c.W, c.H, c.D));
    }

    /// <summary>Batarya ünitesi: bel hizasında, yumuşak köşeli; yanında ızgara, üstünde ışık çizgisi ve metal kapak.</summary>
    static void Battery(Siper c, float y)
    {
        Foot f = Foot.Rect(c.X, c.Z, c.W, c.D, .26f); List<Op> ops = []; V3 tone = c.Z > 0 ? K.Rgb(.86f, .80f, .70f) : K.Rgb(.74f, .81f, .82f); foreach (var (a, b) in f.Runs) { float len = b - a; if (len < .4f) continue; ops.Add(new(a + .06f, len - .12f, y + .30f, .44f, .10f, .05f, "izgara", 0, 0, "", .025f)); ops.Add(new(a + .06f, len - .12f, y + c.H - .30f, .045f, .02f, .02f, "led", 0, 0, "", .01f)); }
        B.Sweep("koyu", f, [new(-.05f, y - .05f), new(-.05f, y + .10f)]); B.Facade("beyaz", f, y + .09f, y + c.H - .13f, ops, tone); B.Body("firca", f, y + c.H - .13f, y + c.H, .06f);
    }

    /// <summary>Enerji depolama birimi: yuvarlak beyaz gövde, ızgaralı yanlar, ince ışık çizgisi.</summary>
    static void Unit(Siper c)
    {
        Foot f = Foot.Rect(c.X, c.Z, c.W, c.D, c.Kind == "dolap" ? .2f : MathF.Min(.5f, c.D * .24f)); float y = Floor(new(c.X, c.Z)), h = y + c.H; List<Op> ops = []; bool warm = c.Z > 0, kiosk = c.Kind == "kiosk";
        foreach (var (a, b) in f.Runs)
        {
            float len = b - a; if (len < .6f) continue; int n = Math.Max(1, (int)MathF.Round(len / (kiosk ? 1.8f : 1.5f))); float w = (len - .2f - .16f * (n - 1)) / n;
            for (int i = 0; i < n; i++) ops.Add(new(a + .1f + i * (w + .16f), w, y + .42f, kiosk ? 1.5f : 1.35f, .15f, .06f, kiosk ? (i % 2 == 0 ? "cam_mat" : "ahsap") : n > 1 && !warm || i % 2 == 1 ? "izgara" : "ahsap", 0, 0, "", .03f));
            if (len > 1.2f) ops.Add(new(a + .12f, len - .24f, y + c.H - .4f, .05f, .02f, .02f, "led", 0, 0, "", .01f));
        }
        B.Sweep("koyu", f, [new(-.07f, y), new(-.07f, y + .13f)]); B.Sweep("beyaz", f, [.. B.Bend(new(-.08f, y + .12f), new(0, y + .12f), new(0, y + .2f), 3)]); B.Facade("beyaz", f, y + .2f, h - .22f, ops); B.Sweep("beyaz", f, [.. B.Bend(new(0, h - .22f), new(0, h), new(-.22f, h), 6)]); B.Cap("beyaz", B.Inset(f, .22f), h);
    }

    // ---------------------------------------------------------------- Peyzaj, yazı, çevre

    /// <summary>Duvar dibi yatakları ve birkaç ağaç: yolu daraltmadan duvarı yumuşatır.</summary>
    /// <summary>Ağaç: tek ağ, döndürülüp boylanarak çoğaltılır; uzakta az ve iri yapraklı hâli çizilir.</summary>
    static void Agac(float x, float z, float y, float size) => K.Place("agac", new(x, y, z), x * 53 + z * 31, size, () => { B.Reseed(7); B.Tree(0, 0, 0, 4.8f, 1350, 1.18f); }, () => { B.Reseed(7); B.Tree(0, 0, 0, 4.8f, 260, 2.5f); });

    static void Green()
    {
        void Bed(float x, float z, float w, float d, bool tree = false) { float y = Floor(new(x, z)); Foot f = Foot.Rect(x, z, w, d, .4f); B.Sweep("beyaz", f, [new(0, y - .1f), .. B.Bend(new(0, y + .20f), new(0, y + .26f), new(-.06f, y + .26f), 3), .. B.Bend(new(-.10f, y + .26f), new(-.15f, y + .26f), new(-.15f, y + .20f), 3), new(-.15f, y + .12f)]); B.Cap("cakil", B.Inset(f, .14f), y + .17f, true, null, 2f); B.Grass(B.Inset(f, .14f), y + .17f, 5f, .55f); if (tree && !Flat) Agac(x, z, y + .15f, 1f); K.Hard("Yatak", new(x, y + .13f, z), new(w, .26f, d)); }
        foreach (float s in (float[])[-1, 1])
        {
            Bed(s * 50.45f, -20.6f, .9f, 5.6f, true); Bed(s * 26.55f, -20f, .9f, 5f, true); Bed(s * 5.4f, -22.05f, 2.8f, .7f); // A yolu
            Bed(s * 49.0f, 21.4f, .8f, 5f, true); Bed(s * 21.05f, 17.8f, .7f, 5f, true); Bed(s * 5f, 8.95f, 4.4f, .7f); Bed(s * 54.05f, 5.4f, .7f, 4.4f); Bed(s * 54.05f, -5.4f, .7f, 4.4f); // B yolu, üsler
        }
    }

    /// <summary>Yazı: row 0 harf (A,B,C: col), 1.. sözcük satırı.</summary>
    static void Sign(int row, int col, V3 mid, V3 n, float h, string skin = "yazi")
    {
        V3 u = new(n.Z, 0, -n.X); float w = row == 0 ? h : h * 8; V2 a = row == 0 ? new(col * .25f, 0) : new(0, .25f + (row - 1) * .125f), b = a + (row == 0 ? new V2(.25f, .25f) : new V2(1, .125f)); K.Fine = true; K.Quad(skin, mid - u * w / 2 - V3.UnitY * h / 2 + n * .025f, u * w, V3.UnitY * h, null, 50f, a, b); K.Fine = false;
    }

    /// <summary>Yön yazıları: duvardaki yer, dış yön, okun gösterdiği yön. Olcum yolla sınar.</summary>
    public static readonly List<(string House, int Letter, V2 P, V2 N, V2 Way, float Y)> Arrows = [];

    /// <summary>Tabela satırları (tabela.py): sözcük ve yazının levhadaki eni.</summary>
    static readonly (string Word, float Wide)[] Words = [("TOROS GARI", 0.253f), ("PERON 1", 0.177f), ("PERON 2", 0.186f), ("BİLETLER", 0.206f), ("ÇARŞI", 0.132f), ("BEKLEME SALONU", 0.374f)];

    /// <summary>Az üçgenli ince pano: köşeleri yuvarlak, alt ve üst kenarı pahlı.</summary>
    static void Panel(string skin, Foot f, float y0, float y1) { B.Sweep(skin, f, [new(-.02f, y0), new(0, y0 + .02f), new(0, y1 - .02f), new(-.02f, y1)]); B.Cap(skin, B.Inset(f, .02f), y1, true, null, 9f); B.Cap(skin, B.Inset(f, .02f), y0, false, null, 9f); }

    /// <summary>Turkuaz tabela: yuvarlak köşeli ince pano, üstünde beyaz yazı. mid duvarın üstündeki orta nokta, n duvarın dışı.</summary>
    static void Plate(string word, V3 mid, V3 n, float h)
    {
        int row = Array.FindIndex(Words, w => w.Word == word); float half = Words[row].Wide / 2, w = h * 16 * half * 2, yaw = MathF.Atan2(n.X, n.Z) * 180 / MathF.PI; V3 u = new(n.Z, 0, -n.X);
        Panel("turkuaz", Foot.Rect(mid.X + n.X * .05f, mid.Z + n.Z * .05f, w + h * .7f, .10f, .04f, yaw), mid.Y - h * .72f, mid.Y + h * .72f);
        K.Fine = true; K.Quad("tabela", mid - u * w / 2 - V3.UnitY * h / 2 + n * .112f, u * w, V3.UnitY * h, null, 50f, new(.5f - half, row / 16f), new(.5f + half, (row + 1) / 16f)); K.Fine = false;
    }

    /// <summary>Kalkış panosunun ışıklı yazısı.</summary>
    static void Timetable(V3 mid, V3 u, V3 v) { K.Fine = true; K.Quad("tabela_isik", mid - u / 2 - v / 2, u, v, null, 50f, new(0, .4375f), new(1, 1)); K.Fine = false; }

    static void Stations()
    {
        foreach (float s in (float[])[-1, 1])
        {
            V3 e = new(s, 0, 0), south = new(0, 0, 1);
            Plate("TOROS GARI", new(s * 42.5f, 5.35f, -2.4f), e, .8f); Plate("TOROS GARI", new(s * 34.4f, 5.55f, -8f), -e, .6f); Plate("BİLETLER", new(s * 42.5f, 4.75f, 4.6f), e, .55f); Plate("BİLETLER", new(s * 40f, 4.6f, 7.4f), -e, .5f);
            Plate("PERON 1", new(s * 16f, 4.35f, -6.2f), e, .6f); Plate("PERON 2", new(s * 17f, 4.2f, 3.55f), e, .42f); Plate("BEKLEME SALONU", new(s * 21.5f, 4.1f, -13.5f), south, .5f); Plate("ÇARŞI", new(s * 7.6f, 4.3f, 8.5f), south, .6f);
            // Üste büyük kalkış panosu, küçük ekranlarda aynı liste
            V3 wall = new(s * 54.5f, 3.05f, 0), m = -e; Panel("cam_koyu", Foot.Rect(wall.X + m.X * .06f, 0, 3.3f, .12f, .05f, 90), 2.05f, 4.05f); Timetable(wall + m * .135f, new V3(m.Z, 0, -m.X) * 3f, V3.UnitY * 1.7f);
            foreach (var (x, z, yaw) in ((float, float, float)[])[(s * 16.36f, -8.1f, s * 90), (s * 54.16f, 0, s * 270)]) { float a = yaw * MathF.PI / 180; V3 f = new(MathF.Sin(a), 0, MathF.Cos(a)), r = new(f.Z, 0, -f.X); Timetable(new V3(x, Floor(new(x, z)) + 1.6146f, z) - f * .0342f + (f * .643f + V3.UnitY * .766f) * .012f, r * .70f, (V3.UnitY * .643f - f * .766f) * .40f); }
        }
    }

    static void Signs()
    {
        Stations();
        // Yapının verilen noktaya en yakın duvarına yazı ya da harf koyar; y yerel zeminden
        void On(string house, V2 near, float y, int row, int col, float h, float side = 0, string skin = "yazi") { Foot f = Houses.First(q => q.Name == house).F; float best = 1e9f, s = 0; for (float t = 0; t < f.Len; t += .05f) if (V2.Distance(f.At(t).P, near) is var d && d < best) { best = d; s = t; } var (p, n) = f.At(s); V2 u = new(n.Y, -n.X); p += u * side; Sign(row, col, K.At(p, Floor(p + n * .5f) + y), new(n.X, 0, n.Y), h, skin); }
        void Way(string house, V2 near, int letter, bool right, float y = 3.75f, float h = .72f)
        {
            Foot f = Houses.First(q => q.Name == house).F; float best = 1e9f, at = 0; for (float t = 0; t < f.Len; t += .05f) if (V2.Distance(f.At(t).P, near) is var d && d < best) { best = d; at = t; } var (p, n) = f.At(at); Arrows.Add((house, letter, p, n, new V2(n.Y, -n.X) * (right ? 1 : -1), Floor(p + n * .5f) + y));
            string s = letter == 0 ? "harf_a" : "harf_b"; On(house, near, y, 0, letter, h, right ? -h * .5f : h * .5f, s); On(house, near, y, 0, right ? 2 : 3, h, right ? h * .5f : -h * .5f, s); }
        On("Kuzey Orta", new(0, -22.5f), 3.1f, 0, 0, 2.6f, 0, "harf_a"); On("Çarşı", new(0, 8.5f), 3.0f, 0, 1, 2.4f, 0, "harf_b");
        void Both(string house, float x, float z, int letter, bool right, float y = 3.75f, float h = .8f) { Way(house + " Doğu", new(x, z), letter, right, y, h); Way(house + " Batı", new(-x, z), letter, !right, y, h); }
        Both("Gar", 42.5f, -8.6f, 0, true); Both("Bilet Evi", 42.5f, 8.8f, 1, false); Both("Kuzey Duvarı Dış", 46.2f, -25.5f, 0, false); Both("Kuzey Evi", 26f, -20f, 0, false, 5.5f); Both("Kuzey Evi", 21.5f, -13.5f, 0, false, 5.5f);
        Both("Güney Duvarı Dış", 46.2f, 25f, 1, true); Both("Yamaç Evi", 34f, 19.4f, 1, true, 4.3f, .7f); Both("Çarşı Ucu", 15.5f, 10f, 1, false);
    }

    /// <summary>Garın dışı: çamlı yeşil yamaçlar, uzakta açık renk kayalık ve karlı doruklar. Oyuncu ulaşamaz; çarpışması ve gölgesi yoktur.</summary>
    static void Outside()
    {
        static float Soft(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
        static float Hill(V2 p)
        {
            float r = MathF.Max(MathF.Abs(p.X) - HX, MathF.Abs(p.Y) - HZ); V2 d = V2.Normalize(p); float side = d.X > 0 ? 1.0f : .42f, much = V2.Dot(new(d.X * d.X, d.Y * d.Y), new(side, d.Y < 0 ? 1.15f : .72f));
            return -.06f + Soft((r - 7) / 110f) * much * (36 + 7 * MathF.Sin(p.X * .043f + 1.1f) + 6 * MathF.Cos(p.Y * .051f + p.X * .017f)) + Soft((r - 110) / 240f) * much * 34;
        }
        float[] ring = [0, 4, 9, 16, 26, 38, 54, 74, 100, 140, 200, 290, 420]; const int N = 88; V2 P(int i, int j) { float a = MathF.Tau * i / N; V2 d = new(MathF.Cos(a), MathF.Sin(a)); float t = MathF.Min(HX / MathF.Max(1e-4f, MathF.Abs(d.X)), HZ / MathF.Max(1e-4f, MathF.Abs(d.Y))); return d * (t + ring[j]); }
        K.Grid("yamac", N, ring.Length - 1, (i, j) => { V2 p = P(i, j); float e = 2f; V3 n = new(Hill(p - new V2(e, 0)) - Hill(p + new V2(e, 0)), 2 * e, Hill(p - new V2(0, e)) - Hill(p + new V2(0, e))); return (new(p.X, Hill(p), p.Y), n, p); });
        // Uzak sıradağ: kuzeyde en yüksek; üstü karlı
        const int M = 120; static float Crest(float a) { float north = MathF.Max(0, -MathF.Sin(a)); float Peak(float k, float at) => MathF.Pow(1.14f - MathF.Sqrt(MathF.Pow(MathF.Sin(a * k + at), 2) + .02f), 1.4f); return 62 + 48 * north + 82 * Peak(3.5f, .5f) + 44 * Peak(8.5f, 1.9f); }
        static V3 R(float a, float t) { float h = Crest(a), rib = MathF.Sin(a * 23 + 6 * t) * 9 * t * (1 - t) + MathF.Sin(a * 13 + 3 * t) * 12 * t * (1 - t), far = 330 + 230 * t + rib; return new(MathF.Cos(a) * far, h * MathF.Pow(t, 1.25f), MathF.Sin(a) * far); }
        static V3 Rn(float a, float t) { const float e = .03f; V3 n = V3.Normalize(V3.Cross(R(a, t + e) - R(a, MathF.Max(t - e, 0)), R(a + e, t) - R(a - e, t))); return n.Y < 0 ? -n : n; }
        float Snow(float a) => Math.Clamp(1.36f - Crest(a) / 260f + .05f * MathF.Sin(a * 17) + .03f * MathF.Sin(a * 29), .5f, .985f);
        K.Grid("kaya", M, 5, (i, j) => { float a = MathF.Tau * i / M, t = .02f + (Snow(a) - .02f) * j / 5; V3 p = R(a, t); return (p, Rn(a, t), new(a * 480, t * 260)); }); K.Grid("kar", M, 3, (i, j) => { float a = MathF.Tau * i / M, s = Snow(a), t = s + (1 - s) * j / 3; return (R(a, t), Rn(a, MathF.Min(t, .99f)), default); });
        // Çamlar: üç kat koni, tek ağ
        var dice = new Random(12); float D(float a, float b) => a + (b - a) * (float)dice.NextDouble();
        for (int k = 0; k < 120; k++) { float a = D(0, MathF.Tau); V2 d = new(MathF.Cos(a), MathF.Sin(a)); float t = MathF.Min(HX / MathF.Max(1e-4f, MathF.Abs(d.X)), HZ / MathF.Max(1e-4f, MathF.Abs(d.Y))); V2 p = d * (t + 9 + 95 * MathF.Pow(D(0, 1), 1.3f)); K.Place("cam_agaci", new(p.X, Hill(p) - .3f, p.Y), D(0, 360), D(.8f, 1.5f), () => { foreach (var (y, r, h) in ((float, float, float)[])[(1.1f, 2.0f, 3.6f), (3.0f, 1.55f, 3.2f), (4.9f, 1.05f, 3.2f)]) K.Lathe("igne", new(0, y, 0), [new(r, 0), new(r * .5f, h * .5f), new(.02f, h)], 6); K.Tube("govde", [new(0, -.6f, 0), new(0, 1.3f, 0)], [.22f, .18f], 5, null, false); }); }
        // Duvar dibindeki yapraklı ağaçlar: damların üstünden görünür
        if (!Flat) foreach (var (x, z) in ((float, float)[])[(62, -14), (61, 6), (44, -32), (14, -31), (38, 32), (10, 32)]) foreach (float s in (float[])[-1, 1]) Agac(s * x, z, Hill(new(s * x, z)), 1.45f);
    }
    // ---------------------------------------------------------------- Ölçek askeri (yalnız resimde)

    /// <summary>2,16 m'lik basit asker. Modele yazılmaz.</summary>
    static void Soldier(float x, float z, float yaw, bool blue)
    {
        K.Ghost = true; float y = Floor(new(x, z)), a = yaw * MathF.PI / 180; V3 R = new(MathF.Cos(a), 0, -MathF.Sin(a)), Fw = new(MathF.Sin(a), 0, MathF.Cos(a)), o = new(x, y, z); V3 c = blue ? K.Rgb(.12f, .20f, .38f) : K.Rgb(.42f, .10f, .14f), dark = c * .45f + new V3(.01f), skin = K.Rgb(.72f, .55f, .43f); V3 P(float r, float h, float f) => o + R * r + V3.UnitY * h + Fw * f; void T(V3 t, float n0, params (V3 P, float R)[] q) => K.Tube("asker", [.. q.Select(k => k.P)], [.. q.Select(k => k.R)], 14, t);
        foreach (float s in (float[])[-1, 1]) { float st = s * .10f; T(c, 0, (P(s * .13f, 1.02f, 0), .125f), (P(s * .15f, .58f, st + .03f), .095f), (P(s * .16f, .14f, st), .065f)); T(dark, 0, (P(s * .16f, .07f, st - .06f), .065f), (P(s * .17f, .06f, st + .20f), .055f)); T(c, 0, (P(s * .25f, 1.65f, 0), .075f), (P(s * .31f, 1.40f, .06f), .066f), (P(s * .13f, 1.33f, .36f), .055f)); }
        T(c, 0, (P(0, 1.05f, 0), .185f), (P(0, 1.35f, 0), .19f), (P(0, 1.62f, 0), .215f), (P(0, 1.74f, 0), .13f)); T(dark, 0, (P(0, 1.28f, .03f), .215f), (P(0, 1.60f, .03f), .225f)); T(skin, 0, (P(0, 1.76f, 0), .06f), (P(0, 1.92f, .02f), .105f), (P(0, 1.98f, .02f), .10f)); T(dark, 0, (P(0, 2.00f, -.01f), .142f), (P(0, 2.04f, -.01f), .12f)); T(new V3(.02f), 0, (P(.10f, 1.40f, .16f), .035f), (P(.05f, 1.42f, .55f), .035f), (P(.03f, 1.43f, .92f), .014f)); K.Ghost = false;
    }
public static void Scale() { foreach (var (x, z, w, b) in ((float, float, float, bool)[])[(44.6f, -18, 200, false), (30.8f, -12, 250, false), (18.6f, -11.4f, 270, false), (4.6f, -17.6f, 270, false), (-4, -8, 90, true), (-29, -7, 90, true), (45, 17, 200, false), (31.4f, 4.4f, 270, false), (19.4f, 15, 200, false), (4.4f, 14.4f, 300, false), (-6, 18.6f, 90, true), (-22.2f, 1.2f, 0, true), (49.6f, -3.3f, 270, false), (-49.6f, 3.3f, 90, true)]) Soldier(x, z, w, b); }

    static Draw.View Eye(string name, float x, float z, float tx, float tz, float fov, float rise = 0) { V2 e = new(x, z), t = new(tx, tz); return new(name, K.At(e, Floor(e) + 2f), K.At(t, Floor(e) + 2f + rise), fov); }
    /// <summary>Her yön yazısının karşıdan resmi (yalnız denetim için)</summary>
    public static Draw.View[] SignViews => [.. Arrows.Select((a, i) => new Draw.View($"yazi{i}", K.At(a.P + a.N * 2.6f, a.Y - .5f), K.At(a.P, a.Y), 50))];
    public static Draw.View[] Views =>
    [
        new("ustten", new(0, 200, 0), new(0, 0, 0), Wide: 116), new("model", new(-62f, 82f, 84f), new(0f, -6f, 0f), 50),
        Eye("us_dogu", 53.4f, 8.6f, 44, -6, 84, .1f), Eye("us_bati", -53.4f, 8.6f, -44, -6, 84, .1f), Eye("a_cikis", 45.2f, -11.2f, 42, -24, 80, .2f), Eye("a_dis", 47, -21, 33, -23, 78, .1f), Eye("a_donus", 31.6f, -23, 30, -6, 78, .1f), Eye("a_peron", 32.8f, -5.8f, 12, -11.6f, 78, .2f), Eye("a", 9.6f, -14.6f, -8, -17, 84, .2f), Eye("a_karsi", -9.4f, -5.6f, 6, -16, 84, .1f),
        Eye("b_cikis", 45.2f, 11, 43.4f, 24, 80, .1f), Eye("b_dis", 46.6f, 22.6f, 34, 21.6f, 78, 0), Eye("b_donus", 36.6f, 17.4f, 34, 4, 78, -.2f), Eye("b_peron", 34, 5.6f, 18, 6.6f, 78, .1f), Eye("b_ara", 19.6f, 7, 17.6f, 20, 78, .1f), Eye("b", 10.2f, 14.6f, -8, 14, 84, .2f), Eye("b_karsi", -10f, 21.6f, 5, 9, 84, .2f), Eye("gecit", 22.2f, -6.6f, 21.8f, 6, 80, .2f),
    ];
}
