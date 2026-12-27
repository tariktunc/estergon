/// <summary>BOZKIR'ın yapıları, zemini, siperleri ve çevresi. Bütün ölçüler metre.</summary>
static partial class City
{
    static void Skins()
    {
        void S(string n, Skin s) => K.Skins[n] = s; V3 C(float r, float g, float b) => K.Rgb(r, g, b);
        S("kum_beton", new("doku", "beton", .25f, C(.945f, .905f, .845f), 1f, .4f)); S("seramik", new("doku", "seramik", 1 / 2.4f, C(1f, .99f, .965f), 1f, .5f)); S("siva_kum", new("doku", "siva", 1 / 3f, C(.975f, .885f, .765f), 1f, .35f)); S("seramik_serin", new("doku", "seramik", 1 / 2.4f, C(.955f, .985f, 1f), 1f, .5f)); S("sacak_siva_kum", new("duz", null, 1, C(.89f, .805f, .69f), .7f, .4f)); S("sacak_seramik_serin", new("duz", null, 1, C(.875f, .90f, .915f), .5f, .5f)); S("asfalt", new("doku", "asfalt", .5f, C(1f, .985f, .96f), 1f, .25f)); S("firca", new("doku", "metal", .5f, V3.One, 1f, .5f, .6f)); S("cizgi", new("duz", null, 1, C(.93f, .92f, .89f), .7f, .3f)); S("harf_a", new("yazi", null, 1, C(.10f, .33f, .52f), .5f)); S("harf_b", new("yazi", null, 1, C(.62f, .30f, .07f), .5f)); S("beyaz", new("duz", null, 1, C(.90f, .89f, .865f), .45f)); S("zemin", new("doku", "zemin", .25f, V3.One, 1f, .3f)); S("sacak_kum_beton", new("duz", null, 1, C(.845f, .80f, .735f), .7f, .4f)); S("sacak_seramik", new("duz", null, 1, C(.895f, .885f, .855f), .5f, .5f)); S("serit", new("doku", "serit", 1 / 3f, V3.One, 1f, .3f));
        S("ahsap", new("doku", "ahsap", .5f, C(1f, .97f, .93f), 1f, .35f)); S("ahsap_tavan", new("doku", "ahsap", .5f, C(1f, .95f, .88f), 1f, .3f)); S("ahsap_dilme", new("duz", null, 1, C(.77f, .645f, .50f), .6f, .35f)); S("panel", new("doku", "panel", .5f, V3.One, 1f, .7f)); S("cakil", new("doku", "cakil", 1 / 1.5f, V3.One, 1f, .2f)); S("bozkir", new("doku", "bozkir", .125f, V3.One, 1f, .15f)); S("yesil_dam", new("doku", "bozkir", .25f, C(.80f, .86f, .72f), 1f, .15f)); S("yol", new("doku", "beton", .25f, C(.62f, .61f, .60f), 1f, .3f)); S("izgara", new("doku", "izgara", 1f, C(.95f, .96f, .97f), 1f, .5f));
        S("koyu", new("duz", null, 1, C(.24f, .25f, .27f), .42f, .5f)); S("metal", new("duz", null, 1, C(.78f, .79f, .80f), .32f, .5f, .8f)); S("cam", new("cam", null, 1, new(.70f, .80f, .82f), .05f)); S("cam_sera", new("cam", null, 1, new(.90f, .95f, .93f), .05f)); foreach (var (n, m) in ((string, float)[])[("guvenlik_kulubesi0", .05f), ("elektrik_dolabi0", .3f), ("elektrik_dolabi1", .3f), ("donanim_sandigi0", .3f), ("bilgi_ekrani0", .1f), ("sade_bank0", .1f)]) S("hz_" + n, new("doku", "hz_" + n, 1, V3.One, n[0] is 'e' or 'd' ? 1.8f : 1f, n[0] is 'e' or 'd' ? .3f : .5f, n[0] is 'e' or 'd' ? .08f : m)); S("cam_mat", new("duz", null, 1, C(.50f, .585f, .625f), .34f, .7f)); S("cati", new("duz", null, 1, C(.545f, .575f, .605f), .9f, .1f)); S("cam_koyu", new("duz", null, 1, C(.07f, .085f, .10f), .06f, 1f)); S("led", new("duz", null, 1, C(.95f, .94f, .9f), .5f, .3f, 0, new(2.3f, 2.1f, 1.75f)));
        S("led_mavi", new("duz", null, 1, C(.2f, .4f, .8f), .5f, .3f, 0, new(.10f, .42f, 1.6f))); S("led_bordo", new("duz", null, 1, C(.6f, .1f, .15f), .5f, .3f, 0, new(1.5f, .08f, .12f))); S("mavi", new("duz", null, 1, C(.13f, .24f, .42f), .5f)); S("bordo", new("duz", null, 1, C(.45f, .10f, .15f), .5f));
        S("ic_zemin", new("duz", null, 1, C(.70f, .64f, .56f), .35f)); S("ic_tavan", new("duz", null, 1, C(.88f, .87f, .84f), .9f)); S("ic_duvar", new("duz", null, 1, C(.86f, .83f, .775f), .8f, .3f)); S("ic_serin", new("duz", null, 1, C(.83f, .86f, .88f), .8f, .3f)); S("ic_isik", new("duz", null, 1, C(.95f, .93f, .88f), .5f, .3f, 0, new(9f, 8f, 6.2f)));
        S("ot", new("duz", null, 1, V3.One, .9f, .1f)); S("yaprak", new("duz", null, 1, V3.One, .7f, .2f)); S("govde", new("duz", null, 1, C(.46f, .39f, .32f), .9f, .1f)); S("lastik", new("duz", null, 1, C(.10f, .10f, .11f), .7f, .3f)); S("boya", new("duz", null, 1, V3.One, .22f, .6f)); S("yazi", new("yazi", null, 1, C(.20f, .21f, .23f), .5f)); S("yazi_ak", new("yazi", null, 1, C(.97f, .96f, .93f), .5f)); S("asker", new("duz", null, 1, V3.One, .75f, .2f));
    }

    static readonly V3 Cool = new(1.16f, 1.46f, 2.12f), Warm = new(1.12f, .98f, .78f), Plain = new(1.04f, 1.03f, 1.02f);

    public static void Build(string plan) { Skins(); Layout(plan); Ground(); foreach (Bina h in Houses) House(h); foreach (Siper c in Covers) Cover(c); foreach (var (a, b, w) in Leaves) Leaf(a, b, w); Gates(); Shades(); Green(); Extras(); Stairs(); Signs(); Outside(); }

    // ---------------------------------------------------------------- Zemin

    static void Ground()
    {
        foreach (Kat k in Floors)
        {
            int nx = Math.Max(1, (int)MathF.Ceiling((k.X1 - k.X0) / 1.25f)), nz = Math.Max(1, (int)MathF.Ceiling((k.Z1 - k.Z0) / 1.25f)); float sx = (k.X1 - k.X0) / nx, sz = (k.Z1 - k.Z0) / nz; V3 n = k.AlongX ? new((k.H0 - k.H1) / (k.X1 - k.X0), 1, 0) : new(0, 1, (k.H0 - k.H1) / (k.Z1 - k.Z0)); K.NewGroup();
            bool a = k.X0 == 16 && k.Z0 == -13, b = k.X1 == -17; V3 tint = a ? Cool : b || k.X0 == -35 && k.X1 == -26 && k.Z1 < 7 ? Warm : Plain;
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { float x = k.X0 + i * sx, z = k.Z0 + j * sz; V2[] q = [new(x, z), new(x + sx, z), new(x + sx, z + sz), new(x, z + sz)]; if (Houses.Any(h => q.All(p => h.F.Inside(p) && h.F.Far(p) > .3f))) continue; K.Grid("zemin", 1, 1, (u, v) => { V2 p = new(x + u * sx, z + v * sz); return (K.At(p, k.At(p)), n, p); }, tint, false); }
            // Çarpışma: düz parça kutu, eğim yatırılmış kutu
            float w = k.X1 - k.X0, d = k.Z1 - k.Z0, m = (k.H0 + k.H1) / 2; if (k.H0 == k.H1) { K.Hard("Zemin", new((k.X0 + k.X1) / 2, k.H0 - .5f, (k.Z0 + k.Z1) / 2), new(w, 1, d)); continue; }
            float run = k.AlongX ? w : d, rise = k.H1 - k.H0, t = MathF.Atan2(rise, run), len = MathF.Sqrt(run * run + rise * rise), deg = t * 180 / MathF.PI; V3 c = new((k.X0 + k.X1) / 2, m, (k.Z0 + k.Z1) / 2); if (k.AlongX) K.Hard("Egim", c - new V3(-MathF.Sin(t), MathF.Cos(t), 0) * .25f, new(len, .5f, d), 0, deg); else K.Hard("Egim", c - new V3(0, MathF.Cos(t), -MathF.Sin(t)) * .25f, new(len, .5f, w), 90, -deg);
        }
        // Çukurun yanları ve yumuşak kenarı
        foreach (var (o, u, n) in ((V3, V3, V3)[])[(new(28.4f, 0, 23.4f), new(4.6f, 0, 0), V3.UnitZ), (new(28.4f, 0, 26.6f), new(4.6f, 0, 0), -V3.UnitZ), (new(33, 0, 23.4f), new(0, 0, 3.2f), -V3.UnitX)]) { int c = 4; K.Grid("kum_beton", c, 1, (i, j) => (o + u * i / c + V3.UnitY * j, n, new(i * u.Length() / c, -j))); }
        foreach (float z in (float[])[23.4f, 26.6f]) B.Body("serit", Foot.Rect(30.7f, z, 4.6f, .30f, .12f), .9f, 1.06f, .05f);
        // Kısa'nın kenarı: ortaya bakan alçak bordür, altında duvar
        K.Grid("seramik", 12, 1, (i, j) => { float z = 1.3f + 12.7f * i / 12; return (new(7f, j == 0 ? Floor(new(6.9f, z)) - .05f : 1.02f, z), -V3.UnitX, new(z, -j)); }); B.Body("beyaz", Foot.Rect(7.13f, 9.2f, .34f, 15.6f, .15f), .95f, Rail, .06f); K.Fine = true; B.Body("led", Foot.Rect(6.955f, 8.2f, .02f, 13f, .005f), Rail - .14f, Rail - .1f, .005f); K.Fine = false; K.Hard("Siper", new(7.13f, Rail / 2, 9.2f), new(.34f, Rail, 15.6f));
        // Kısa'dan A'ya beş basamak
        for (int k = 0; k < 5; k++) { float y = 1.2f + .2f * k, x = StairX + StairRun * k; B.Body("serit", Foot.Rect((x + 13.8f) / 2, 3.75f, 13.8f - x, 5.2f, .05f), y - .2f, y, .03f, 0, k % 1 == 0 ? new V3(1.02f, 1.05f, 1.12f) : null); K.Hard("Basamak", new((x + 13.4f) / 2, y / 2, 3.75f), new(13.4f - x, y, 5.6f)); }
        // Sekiler: bölgenin yüksek köşesi
        B.Body("seramik_serin", Foot.Rect(31.4f, -10.8f, 6.0f, 5.2f, .7f), 1.9f, 2.6f, .08f, 0, null, "serit"); K.Hard("Seki", new(31.4f, 2.3f, -10.8f), new(6, .6f, 5.2f)); for (int k = 0; k < 2; k++) { float y = 2.2f + .2f * k; B.Body("serit", Foot.Rect(27.95f + .2f * k, -10.4f, 1.3f - .4f * k, 3f, .1f), y - .2f, y, .03f, 0, new V3(1.02f, 1.05f, 1.12f)); K.Hard("Basamak", new(27.95f + .2f * k, y - .1f, -10.4f), new(1.3f - .4f * k, .2f, 3)); }
        // Dar Sokak'tan B'ye beş geniş basamak
        for (int k = 0; k < 5; k++) { float y = .2f + .2f * k, z = 6.4f + .4f * k; B.Body("serit", Foot.Rect(-29.9f, (z + 8.8f) / 2, 5.9f, 8.8f - z, .05f), y - .2f, y, .03f, 0, new V3(1.05f, .97f, .82f)); K.Hard("Basamak", new(-29.9f, y / 2, (z + 8.4f) / 2), new(5.9f, y, 8.4f - z)); }
        // B'nin yarısı geniş seki: önünde alçak duvar, iki yanında üçer basamak
        B.Body("siva_kum", Foot.Rect(-25.2f, -8.45f, 16.8f, 7.3f, .06f), -.05f, SekiB, .04f, 0, null, "serit"); K.Hard("Seki", new(-25.2f, SekiB / 2, -8.45f), new(16.8f, SekiB, 7.3f)); foreach (var (x, w) in ((float, float)[])[(-31.6f, 3.9f), (-19.75f, 5.5f)]) for (int k = 0; k < 2; k++) { float y = .2f + .2f * k, z = KenarB + .7f - .35f * k; B.Body("serit", Foot.Rect(x, (z - 5.1f) / 2, w, z + 5.1f, .05f), y - .2f, y, .03f, 0, new V3(1.05f, .97f, .82f)); K.Hard("Basamak", new(x, y / 2, (z + KenarB) / 2), new(w, y, z - KenarB)); }
        // A terasının atlanan kenarı: altında açık avlu, yanında arka rampa
        K.Grid("seramik_serin", 6, 1, (i, j) => { float x = 21 + 7.7f * i / 6; return (new(x, 2.02f * j - .02f, -13f), -V3.UnitZ, new(x, -2f * j)); }); K.Grid("seramik_serin", 6, 1, (i, j) => { float z = -20.5f + 7.5f * i / 6; return (new(21f, j == 0 ? -.05f : 2 * (z + 20.5f) / 7.5f, z), V3.UnitX, new(z, -2f * j)); });
        B.Body("beyaz", Foot.Rect(24.8f, -12.93f, 7.9f, .32f, .12f), 1.92f, 2.13f, .06f); K.Tube("beyaz", [new(20.95f, .06f, -20.4f), new(20.95f, 1.03f, -16.75f), new(20.95f, 2.06f, -12.9f)], [.13f, .13f, .13f], 10); K.Fine = true; K.Quad("led", new(28.4f, 1.78f, -13.012f), new(-7.2f, 0, 0), new(0, .05f, 0), null, 9); K.Fine = false;
        K.Hard("Duvar", new(24.8f, .95f, -12.7f), new(7.9f, 2.1f, .6f)); for (int k = 0; k < 6; k++) { float z = -20.5f + 1.25f * k, top = MathF.Max(.55f, 2 * (z + 20.5f + 1.25f) / 7.5f); K.Hard("Duvar", new(20.85f, top / 2, z + .625f), new(.3f, top, 1.25f)); }
        // Çukurun yanında basamaklı uzun seki
        B.Body("seramik", Foot.Rect(30.95f, 28.2f, 5.1f, 2.7f, .5f), .95f, 2f, .07f, 0, null, "serit"); K.Hard("Seki", new(30.95f, 1.5f, 28.2f), new(5.1f, 1, 2.7f)); for (int k = 0; k < 4; k++) { float y = 1.2f + .2f * k; B.Body("serit", Foot.Rect(27.85f + .16f * k, 28.2f, 1.4f - .32f * k, 2.2f, .08f), y - .2f, y, .03f, 0, new V3(1.02f, 1.05f, 1.12f)); K.Hard("Basamak", new(27.85f + .16f * k, (y + 1) / 2, 28.2f), new(1.4f - .32f * k, y - 1, 2.2f)); }
        // Yol şeritleri üsten çıkar, bölgenin içine kadar kesintisiz gider; yalnız basamakta basamak görünür
        Roads(); Ring(25, -2.2f, 7f); Ring(ZoneB.X, ZoneB.Y, ZoneB.Z);
    }

    static void Ribbon(V2[] p, float w, float y = .012f, string skin = "asfalt", bool follow = true, float side = 0f)
    {
        var c = new List<V2>(); for (int i = 0; i + 1 < p.Length; i++) for (int k = 0; k < 14; k++) { V2 a = p[Math.Max(0, i - 1)], b = p[i], d = p[i + 1], e = p[Math.Min(p.Length - 1, i + 2)]; float t = k / 14f; c.Add(.5f * (2 * b + (d - a) * t + (2 * a - 5 * b + 4 * d - e) * t * t + (3 * b - a - 3 * d + e) * t * t * t)); } c.Add(p[^1]); float len = 0; var at = c.Select((q, i) => len += i == 0 ? 0 : V2.Distance(q, c[i - 1])).ToArray();
        K.Fine = true; K.Grid(skin, c.Count - 1, 3, (i, j) => { V2 d = V2.Normalize(c[Math.Min(i + 1, c.Count - 1)] - c[Math.Max(i - 1, 0)]), n = new(-d.Y, d.X); float o = side + Skirt[j].X * (w / 2 - Skirt[j].Y * .012f); V2 q = c[i] + n * o; float at0 = follow ? Floor(q) : 0, lift = follow ? Math.Clamp(at0 - (Floor(q + d * .4f) + Floor(q - d * .4f) + Floor(q + n * .4f) + Floor(q - n * .4f)) / 4, 0, .035f) : 0; return (new(q.X, at0 + lift + y - (1 - Skirt[j].Y) * .014f, q.Y), V3.UnitY, new(o + w / 2, at[i])); }); K.Fine = false;
    }
    /// <summary>Kenarı yere inen ince şerit kesiti: x yan, y 1 ise üst.</summary>
    static readonly V2[] Skirt = [new(-1, 0), new(-1, 1), new(1, 1), new(1, 0)];
static readonly V3 ZoneB = new(-26.6f, -.4f, 6f);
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
        (float W, V2[] P)[] lanes =
        [
            (2.4f, [new(-29.9f, 9.4f), new(-29.9f, 11), new(-26.8f, 14.4f), new(-21.6f, 21), new(-21.1f, 27), new(-18.6f, 31.2f), new(-12, 32.3f), new(-6, 32.4f), new(0, 31.6f), new(5.6f, 29.9f), new(10, 26.8f), new(13.6f, 25.2f), new(19.6f, 25.6f), new(23.6f, 24.4f), new(27.0f, 21.4f), new(29.2f, 17.4f), new(29.7f, 11), new(29.6f, 4.6f), new(27.4f, .2f), new(23.6f, -1.6f), new(20.9f, -3.6f), new(20.1f, -8), new(19.4f, -13), new(19.3f, -20.6f), new(20.1f, -26.4f), new(17.6f, -30), new(12.8f, -31), new(5, -31.6f), new(-1.2f, -32.9f), new(-4.8f, -32.4f), new(-6.8f, -28.6f), new(-7.1f, -22), new(-7.4f, -14), new(-9.6f, -6.8f), new(-12.8f, -2.2f), new(-16.4f, -.9f), new(-19.8f, -.3f), new(-23, 1.3f), new(-27, 2.0f), new(-29.5f, 3.6f), new(-29.9f, 5.6f), new(-29.9f, 9.4f)]), // Dar Sokak, Uzun, A, Arka A, Arka B, B
            (2.4f, [new(-.2f, 31.6f), new(-.9f, 28.0f), new(-.3f, 24.6f), new(2.4f, 20.6f), new(3.2f, 14), new(3.0f, 7), new(2.1f, 1.4f), new(1.9f, -2.4f), new(3.5f, -4.3f), new(5.2f, -6.2f), new(3.4f, -8.3f), new(-1.4f, -8.4f), new(-9.0f, -8.0f)]), // Orta
            (1.7f, [new(2.4f, 20.6f), new(6.4f, 19.6f), new(9.2f, 16.2f), new(9.4f, 8.8f), new(9.7f, 5.6f), new(10.6f, 4.05f), new(12.4f, 3.75f), new(14.2f, 3.6f), new(16.6f, 2.7f), new(19.4f, .6f), new(22.4f, -2.2f)]), // Kısa
            (1.7f, [new(-24.2f, 17.4f), new(-20.5f, 15.6f), new(-12, 15.4f), new(-5, 15.9f), new(-.2f, 16.9f), new(3.1f, 16.8f)]), // Dar Sokak'ın kolu
            (1.8f, [new(3.8f, -8.1f), new(8.4f, -8.8f), new(12.2f, -5.0f), new(15.7f, -3.3f), new(20.8f, -3.6f)]), // Arka geçit
        ];
        (float X0, float X1, float Z0, float Z1)[] gaps = [(11.36f, 13.44f, 0, 7), (-34, -26, 6.36f, 8.84f)]; // Basamaklar
        V2[][] mid = [.. lanes.Select(l => { V2[] p = l.P; var c = new List<V2>(); for (int i = 0; i + 1 < p.Length; i++) for (int k = 0; k < 10; k++) { V2 a = p[Math.Max(0, i - 1)], b = p[i], d = p[i + 1], e = p[Math.Min(p.Length - 1, i + 2)]; float t = k / 10f; c.Add(.5f * (2 * b + (d - a) * t + (2 * a - 5 * b + 4 * d - e) * t * t + (3 * b - a - 3 * d + e) * t * t * t)); } c.Add(p[^1]); return c.ToArray(); })];
        float Far(V2 q)
        {
            float all = 9; for (int l = 0; l < lanes.Length; l++) { float d = 1e9f; for (int i = 0; i + 1 < mid[l].Length; i++) { V2 a = mid[l][i], s = mid[l][i + 1] - a; d = MathF.Min(d, V2.DistanceSquared(q, a + s * Math.Clamp(V2.Dot(q - a, s) / MathF.Max(s.LengthSquared(), 1e-8f), 0, 1))); } d = MathF.Sqrt(d) - lanes[l].W / 2; float h = MathF.Max(1.5f - MathF.Abs(all - d), 0) / 1.5f; all = MathF.Min(all, d) - h * h * 1.5f / 4; }
            foreach (var g in gaps) all = MathF.Max(all, MathF.Min(MathF.Min(q.X - g.X0, g.X1 - q.X), MathF.Min(q.Y - g.Z0, g.Z1 - q.Y))); return all;
        }
        const float S = .4f; const int NX = 176, NZ = 186; V2 P(int i, int j) => new(-35.2f + i * S, -37.2f + j * S); var f = new float[NX + 1, NZ + 1]; Parallel.For(0, NX + 1, new ParallelOptions { MaxDegreeOfParallelism = 6 }, i => { for (int j = 0; j <= NZ; j++) f[i, j] = Far(P(i, j)); });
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
        Foot f = h.F; string skin = Wall(h.Skin); float top = h.Top; List<Op> ops = []; int k = h.Name.Length; bool room = h.Deep > 0;
        void Add(Op o)
        {
            // Yerel zemine oturt, komşu yapıya dayanan ya da sınır dışına bakan açıklığı atla
            float y = -1; for (int i = 0; i <= 4; i++) { var (p, n) = f.At(o.X + o.W * i / 4); V2 q = p + n * .45f; bool rim = MathF.Abs(q.X) > HX || MathF.Abs(q.Y) > HZ; if (rim ? o.Back == "cam" || o.Fins > 0 : !Open(q)) return; y = MathF.Max(y, Floor(q)); }
            if (o.Back == "cam" && y + o.Y < h.Room + .1f) { float up = h.Room + .3f - y - o.Y; o = o with { Y = o.Y + up, H = o.H - up }; if (o.H < .9f) return; }
            float roof = top - 1.0f; if (y + o.Y + o.H > roof) o = o with { H = roof - y - o.Y }; if (o.H < MathF.Min(.5f, o.R * 2.2f) && o.Back != "led") return; if (o.Back == "led" && y + o.Y > top - .85f) return; ops.Add(o with { Y = y + o.Y, R = MathF.Min(o.R, MathF.Min(o.W, o.H) * .48f) });
        }
        foreach (var (a, b) in f.Runs) { float len = b - a; if (len < 1.9f) continue; var (p, n) = f.At((a + b) / 2); Program(Add, Style(h, p, n, len), a, len, top, room, k++); }
        for (int i = 0; i < f.Runs.Count && room; i++) { float a = f.Runs[i].B, b = i + 1 < f.Runs.Count ? f.Runs[i + 1].A : f.Len, len = b - a; if (len < 2.2f || f.Corners.Length < 3) continue; var (p, n) = f.At((a + b) / 2); if (h.Name == "Tohum Evi" && p.X > -4) continue; var (p0, _) = f.At(a); var (p1, _) = f.At(b); if (V2.Dot((p0 + p1) / 2 - p, n) > 0) continue; Add(new(a + .2f, len - .4f, .28f, 2.67f, .4f, .16f, "cam_mat", 0)); }
        // Süpürgelik zemini izler
        K.Grid("koyu", f.P.Count - 1, 1, (i, j) => { V2 p = f.P[i] + f.N[i] * .012f; return (K.At(p, Floor(f.P[i] + f.N[i] * .3f) + (j == 0 ? -.3f : .11f)), new(f.N[i].X, 0, f.N[i].Y), new(f.S[i], j)); });
        B.Facade(skin, f, -.05f, top - .55f, ops); B.Eave("sacak_" + skin, f, top, Flat ? .03f : h.Eave, .28f); if (Flat) { B.Cap("cati", B.Inset(f, .25f), top - .05f); return; } B.Cap("beyaz", B.Inset(f, .25f), top - .33f, true, K.Rgb(.97f, .96f, .94f)); if (room && ops.Any(o => o.Back == "cam")) B.Room(f, h.Room - .02f, top - .62f, h.Deep, h.Skin == "serin" ? "ic_serin" : "ic_duvar"); Roof(h);
        for (int i = 0; i + 1 < f.P.Count;) { int j = i + 1; while (j + 1 < f.P.Count && V2.Dot(f.N[j], f.N[i]) > .9995f && V2.Dot(f.N[j + 1], f.N[i]) > .9995f) j++; V2 p = f.P[i], q = f.P[j], d = V2.Normalize(q - p), n = new(-d.Y, d.X), m = (p + q) / 2 - n * .3f; K.Hard("Duvar", new(m.X, top / 2 + 1, m.Y), new(V2.Distance(p, q), top + 2, .6f), MathF.Atan2(-d.Y, d.X) * 180 / MathF.PI); i = j; }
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

    /// <summary>Cephe türü: bakılan yere göre. Bölge duvarları harf için sade kalır.</summary>
    static string Style(Bina h, V2 p, V2 n, float len) => MathF.Abs(p.X) > HX - .2f || MathF.Abs(p.Y) > HZ - .2f ? "dis" : h.Name switch
    {
        "Rüzgâr Evi" => n.Y > .8f ? "harf" : n.X < -.8f ? "cam" : "karma", "Veri Merkezi" => n.Y > .8f && p.X < -17 ? "harf" : n.X > .8f ? "depo" : "karma2",
        "B Batı Duvarı" => "dilme", "Doğu Duvarı" => "dilme2", "Güney Duvarı" => "dilme", "Kuzey Duvarı" => "dilme", "B Duvarı Kuzey" or "B Duvarı Orta" => "duz",
        "Enerji Merkezi" => n.X > .8f ? "cam" : n.Y < -.8f ? "karma" : n.X < -.8f ? "karma2" : "karma", "Güneş Evi" => n.X > .8f ? "cam" : n.X < -.8f ? "dilme" : "karma2",
        "Araştırma Merkezi" => n.X < -.8f ? "cam" : n.X > .8f ? "karma" : "karma2", "Tohum Evi" => n.X > .8f ? "karma2" : n.Y < -.8f ? "ahsap" : "karma2", "Seramik Atölyesi" => n.X < -.8f ? "ahsap" : "karma2", "Laboratuvar" => "karma", _ => "karma2",
    };

    static void Program(Action<Op> add, string kind, float a, float len, float top, bool room, int seed)
    {
        const float M = .8f, Lo = .28f, Hi = 2.95f; float free = len - 2 * M;
        void Glass(float x, float w, float lo = Lo) { add(new(x, w, lo, Hi - lo, MathF.Min(.4f, w * .45f), .16f, "cam_mat", 1.5f)); add(new(x, w, 3.75f, 1.35f, .35f, .24f, "cam", 1.5f)); }
        void Wood(float x, float w) => add(new(x, w, Lo, Hi - Lo, .32f, .14f, "ahsap", 0, .17f, "", .05f)); void Louver(float x, float w) => add(new(x, w, Lo, 2.3f, .3f, .12f, "izgara", 0, 0, "koyu", .04f)); void Led(float x, float w) => add(new(x, w, 3.22f, .06f, .025f, .03f, "led", 0, 0, "", .012f));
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
            case "harf": add(new(a + M, free, 4.15f, .06f, .025f, .03f, "led", 0, 0, "", .012f)); break;
            case "dis": for (int i = 0, n = (int)(free / 5.2f); i < n; i++) add(new(a + M + free * (i + .5f) / n - 1.9f, 3.8f, .9f, 2.3f, .4f, .12f, (i + seed) % 3 == 0 ? "izgara" : "ahsap", 0, 0, "", .05f)); break;
        }
    }

    /// <summary>Damlar: eğik panel sıraları ya da yeşil yatak.</summary>
    static void Roof(Bina h)
    {
        float y = h.Top - .3f; if (h.Deep <= 0 || h.Name is "Konut" or "Tohum Evi" or "Güneş Evi") { if (h.Deep <= 0) return; Foot bed = B.Inset(h.F, .62f); B.Sweep("beyaz", bed, [new(.12f, y - .05f), new(.12f, y + .16f), new(0, y + .16f), new(0, y + .05f)]); B.Cap("yesil_dam", bed, y + .08f); return; }
        Foot g = h.F.Grow(-1.6f); var (lo, hi) = g.Box(); bool Clear(V2 p) => h.F.Inside(p) && h.F.Far(p) > 1.2f && (h.Name != "Enerji Merkezi" || V2.Distance(p, new(18.6f, 14)) > 3f); K.Fine = true;
        for (float z = lo.Y + 1.2f; z < hi.Y - 1; z += 2.9f) { float from = float.NaN; for (float x = lo.X; x <= hi.X + 1; x += 1f) { bool ok = Clear(new(x, z - .9f)) && Clear(new(x, z + .9f)); if (ok && float.IsNaN(from)) from = x; if (!ok && !float.IsNaN(from)) { float w = MathF.Floor(x - 1 - from); if (w >= 2) { float x0 = from; V3 v = new(0, .52f, -1.75f); K.Grid("panel", (int)w, 1, (i, j) => (new V3(x0 + i, y + .28f, z + .85f) + v * j, new(0, 1.75f, .52f), new(i, j * 2f))); K.Quad("beyaz", new V3(x0 + w, y + .28f, z + .85f) + v, new(-w, 0, 0), new(0, -.78f, 0), null, 4f); } from = float.NaN; } } }
        K.Fine = false;
    }

    // ---------------------------------------------------------------- Kapılar, gölgelikler

    /// <summary>Kapı kanadı: görüşü kesen ince duvar; ahşap yüz, beyaz yumuşak başlık.</summary>
    static void Leaf(V2 a, V2 b, float w)
    {
        V2 m = (a + b) / 2, d = b - a; float len = d.Length(), yaw = MathF.Atan2(-d.Y, d.X) * 180 / MathF.PI, y = Floor(m) - .15f, h = Floor(m) + (len > 2 ? 2.7f : 3.3f); Foot f = Foot.Rect(m.X, m.Y, len, w, .3f, yaw); bool wood = len > 2; B.Sweep("koyu", f, [new(-.05f, y), new(-.05f, y + .28f)]); B.Sweep(wood ? "ahsap" : "beyaz", f, [new(-.03f, y + .26f), new(0, y + .29f), new(0, y + 1.4f), new(0, h - .2f)]); B.Body("beyaz", f, h - .22f, h, .08f); K.Hard("Siper", new(m.X, y + (h - y) / 2, m.Y), new(len, h - y, w), yaw);
    }

    /// <summary>Kapı çerçevesi: yumuşak köşeli ters U, altında ince ışık. Üstü açıktır, yalnız ince kiriş geçer.</summary>
    static void Gate(V2 a, V2 b, float floor, string skin)
    {
        V2 d = V2.Normalize(b - a), m = (a + b) / 2; float len = V2.Distance(a, b), h = floor + 3.7f; const float T = .5f, R = .9f, W = .95f; V3 u = new(d.X, 0, d.Y), n = new(-d.Y, 0, d.X), o = new(m.X, 0, m.Y); var line = new List<(V2 P, V2 N)>(); float x = len / 2;
        line.Add((new(-x, floor - .3f), new(-1, 0))); line.Add((new(-x, floor + 1.4f), new(-1, 0))); for (int i = 0; i <= 8; i++) { float t = MathF.PI / 2 * i / 8; V2 q = new(-MathF.Cos(t), MathF.Sin(t)); line.Add((new V2(-x + R, h - R) + q * R, q)); } for (int i = 0; i <= 8; i++) { float t = MathF.PI / 2 * i / 8; V2 q = new(MathF.Sin(t), MathF.Cos(t)); line.Add((new V2(x - R, h - R) + q * R, q)); } line.Add((new(x, floor + 1.4f), new(1, 0))); line.Add((new(x, floor - .3f), new(1, 0)));
        const float C = .08f; (V2 P, V2 N)[] ring = [(new(0, -W / 2 + C), new(1, -.3f)), (new(0, W / 2 - C), new(1, .3f)), (new(-C, W / 2), new(.3f, 1)), (new(-T + C, W / 2), new(-.3f, 1)), (new(-T, W / 2 - C), new(-1, .3f)), (new(-T, -W / 2 + C), new(-1, -.3f)), (new(-T + C, -W / 2), new(-.3f, -1)), (new(-C, -W / 2), new(.3f, -1)), (new(0, -W / 2 + C), new(1, -.3f))];
        K.Grid(skin, line.Count - 1, 8, (i, j) => { var (p, q) = line[i]; var (r, s) = ring[j]; V2 at = p + q * r.X; V3 dir = u * (q.X * s.X) + V3.UnitY * (q.Y * s.X) + n * s.Y; return (o + u * at.X + V3.UnitY * at.Y + n * r.Y, dir, new(i * .5f, j * .2f)); });
        K.Fine = true; K.Quad("led", o - u * (x - R - .1f) + V3.UnitY * (h - T - .004f) - n * .04f, u * (2 * (x - R - .1f)), n * .08f, null, 9); K.Fine = false;
        foreach (float s in (float[])[-1, 1]) { V3 c = o + u * (s * (x - T / 2)) + V3.UnitY * (floor + 1.8f); K.Hard("Kapi", c, new(T, 3.8f, W), MathF.Atan2(-d.Y, d.X) * 180 / MathF.PI); }
    }

    static void Gates()
    {
        foreach (var (a, b, y) in Frames) Gate(a, b, y, "beyaz");
        // B duvarındaki yüksek pencere: alçak eşik, üstte ince lento
        Foot sill = Foot.Rect(-15.6f, -7.5f, 2.7f, 2.4f, .1f); B.Body("siva_kum", sill, -.05f, 1.5f, .08f, 0, null, "serit"); K.Hard("Siper", new(-15.6f, .75f, -7.5f), new(2.7f, 1.5f, 2.4f)); B.Body("siva_kum", sill, 3.8f, 4.72f, .12f, .12f, null, null, true); B.Eave("sacak_siva_kum", sill, 5.0f, Flat ? .03f : .3f, .28f); if (Flat) B.Cap("cati", sill, 4.95f); K.Hard("Duvar", new(-15.6f, 4.4f, -7.5f), new(2.7f, 1.2f, 2.4f)); K.Fine = true; B.Body("led", Foot.Rect(-15.6f, -7.5f, 2.2f, .08f, .03f), 3.78f, 3.81f, .005f, 0, null, null, true); K.Fine = false;
    }

    static void Shades()
    {
        if (Flat) return;
        // Duvar dibinde ince gölgelik: yolun üstü açık kalır
        B.Canopy(32.2f, 13.6f, 90, 9.6f, 2.3f, 4.5f, .20f, 1.5f, [(-3.4f, .8f), (3.4f, .8f)], 0, 1); B.Canopy(-32.1f, 1.2f, 90, 7f, 2.4f, 3.6f, .18f, 1f, [(-2.3f, -.8f), (2.3f, -.8f)], 0, 0); B.Canopy(1.5f, 34f, 0, 15f, 2.0f, 4.6f, .22f, 2f, [(-5.4f, .7f), (0, .7f), (5.4f, .7f)], 0, 1); B.Canopy(4, -34.5f, 0, 13f, 2.0f, 3.6f, .22f, 2f, [(-4.6f, -.7f), (0, -.7f), (4.6f, -.7f)], 0, 0);
        SunTree(18.6f, 14f, 6.1f);
        foreach (var (x, z, w) in ((float, float, float)[])[(32.9f, 5.6f, -90), (11.6f, 9.5f, -90 + 180), (.45f, 2.4f, -90), (-18.1f, 24, 90), (-26.7f, 8.6f, -90), (17.95f, -22.5f, -90), (-9.1f, -19, -90), (-3.4f, -2.2f, 90), (-17.45f, -5.6f, 90), (-9.2f, 27, -90)]) Lamp(x, z, w);
    }

    /// <summary>Aydınlatma direği: kökten kıvrılan tek boru, ucunda ince ışık.</summary>
    static void Lamp(float x, float z, float yaw)
    {
        K.Place("lamba", new(x, Floor(new(x, z)), z), yaw, 1, () => { V3 d = -V3.UnitZ, o = default; K.Tube("koyu", [o, o + V3.UnitY * 2f, o + V3.UnitY * 3.9f, o + V3.UnitY * 4.35f + d * .12f, o + V3.UnitY * 4.62f + d * .42f, o + V3.UnitY * 4.70f + d * .8f, o + V3.UnitY * 4.70f + d * 1.5f], [.065f, .055f, .05f, .05f, .05f, .05f, .045f], 10); K.Fine = true; K.Tube("led", [o + V3.UnitY * 4.645f + d * .85f, o + V3.UnitY * 4.645f + d * 1.45f], [.022f, .022f], 6); K.Fine = false; K.Hard("Direk", o + V3.UnitY * 2, new(.16f, 4, .16f)); });
    }

    /// <summary>Yön bulmaya yarayan simge: Enerji Merkezi'nin damında beş kanatlı güneş ağacı.</summary>
    static void SunTree(float cx, float cz, float foot)
    {
        const int NA = 80, NR = 10; float y0 = foot + 5.2f; float Edge(float a) => 6.3f + .75f * MathF.Cos(5 * a); V3 S(float a, float t, float lift = 0) { float r = .25f + (Edge(a) - .25f) * t; return new(cx + r * MathF.Cos(a), y0 + 1.15f * t * t + .42f * MathF.Cos(5 * a) * t * t + lift, cz + r * MathF.Sin(a)); }
        V3 N(float a, float t) { float e = .01f; return V3.Normalize(V3.Cross(S(a + e, t) - S(a - e, t), S(a, MathF.Min(1, t + e)) - S(a, t - e))); } V2 U(V3 p) => new(p.X, p.Z);
        K.Grid("beyaz", NA, NR, (i, j) => { float a = MathF.Tau * i / NA, t = j / (float)NR; V3 p = S(a, t); return (p, -N(a, MathF.Max(.05f, t)) * MathF.Sign(-N(a, .5f).Y) * -1, U(p)); }); K.Grid("panel", NA, NR, (i, j) => { float a = MathF.Tau * i / NA, t = .22f + .70f * j / NR; V3 p = S(a, t, .05f); V3 n = N(a, t); if (n.Y < 0) n = -n; return (p, n, U(p)); });
        K.Grid("ahsap_tavan", NA, NR, (i, j) => { float a = MathF.Tau * i / NA, t = j / (float)NR; V3 p = S(a, t, -.2f); V3 n = N(a, MathF.Max(.05f, t)); if (n.Y > 0) n = -n; return (p, n, new(a * 4f, t * 6f)); });
        K.Grid("beyaz", NA, 6, (i, j) => { float a = MathF.Tau * i / NA, q = MathF.PI * j / 6; V3 o = new(MathF.Cos(a), 0, MathF.Sin(a)), d = V3.UnitY * MathF.Cos(q) + o * MathF.Sin(q); return (S(a, 1, -.1f) + V3.UnitY * MathF.Cos(q) * .1f + o * MathF.Sin(q) * .12f, d, new(i * .5f, j * .05f)); });
        K.Lathe("beyaz", new(cx, foot, cz), [new(.95f, .9f), new(.70f, 1.15f), new(.50f, 1.7f), new(.42f, 2.5f), new(.42f, 3.3f), new(.55f, 4.0f), new(.90f, 4.6f), new(1.5f, 4.95f), new(2.3f, 5.16f)], 32);
        K.Fine = true; K.Grid("led", 64, 1, (i, j) => { float a = MathF.Tau * i / 64, r = 2.75f + j * .09f; float t = (r - .25f) / (Edge(a) - .25f); return (S(a, t, -.215f), -V3.UnitY, default); }); K.Fine = false;
    }

    // ---------------------------------------------------------------- Siperler

    /// <summary>ORTA ile KISA arasındaki alçak duvarın üstü: KISA zemininden 55 cm yukarıda. Daha alçağını yol ağı yürünür sayıyor, botlar duvara dayanıp kalıyordu.</summary>
    const float Rail = 1.55f;

    /// <summary>
    /// Merdivenlerin görünmez eğimi: asker basamak çıkmaz, eğimde yürür. Dip ve tepe, basamak burunlarından geçen doğrunun uçlarıdır.
    /// Basamak kutuları altında durur, mermi ve bomba onlara da çarpar.
    /// </summary>
    static void Stairs()
    {
        void Slope(V3 a, V3 b, float wide)
        {
            bool x = MathF.Abs(b.X - a.X) > MathF.Abs(b.Z - a.Z); float run = x ? b.X - a.X : b.Z - a.Z, t = MathF.Atan2(b.Y - a.Y, run < 0 ? -run : run) * MathF.Sign(run), len = V3.Distance(a, b); V3 m = (a + b) / 2;
            if (x) K.Hard("Egim", m - new V3(-MathF.Sin(t), MathF.Cos(t), 0) * .25f, new(len, .5f, wide), 0, t * 180 / MathF.PI); else K.Hard("Egim", m - new V3(0, MathF.Cos(t), -MathF.Sin(t)) * .25f, new(len, .5f, wide), 90, -t * 180 / MathF.PI);
        }
        K.Hard("Duvar", new(24.8f, 4.74f, -4.6f), new(5, .52f, 2.2f)); // A ana siperinin üstü: makaradan sıçrayan çıkıp bütün alanı görmesin
        Slope(new(StairX - .4f, 1, 3.75f), new(StairX + 1.6f, 2, 3.75f), 5.6f); // KISA
        Slope(new(-29.9f, 0, 6), new(-29.9f, 1, 8), 5.9f); // DAR SOKAK'tan B'ye
        Slope(new(26.9f, 2, -10.4f), new(28.1f, 2.6f, -10.4f), 3); // A sekisi
        Slope(new(26.83f, 1, 28.2f), new(28.43f, 2, 28.2f), 2.2f); // çukurun yanındaki seki
        foreach (var (x, w) in ((float, float)[])[(-31.6f, 3.9f), (-19.75f, 5.5f)]) Slope(new(x, 0, KenarB + 1.05f), new(x, .6f, KenarB), w); // B sekisi
    }

    /// <summary>Hazır CC0 parça (parca/*.glb), oyundaki askere göre 1,2 kat; uzaktan sade düzeyi çizilir. Çarpışmasını çağıran koyar.</summary>
    static void Ready(string name, float x, float z, float yaw, int far)
    {
        byte[] b = File.ReadAllBytes($"../resimler/kaynak/parca/{name}.glb"); int n = BitConverter.ToInt32(b, 12), bin = 28 + n; var g = System.Text.Json.JsonDocument.Parse(b.AsMemory(20, n)).RootElement;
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
        Put("bilgi_ekrani", 2.2f, -27.1f, 180, new(.81f, 1.8f, .55f)); Put("bilgi_ekrani", 11.4f, 33.9f, 270, new(.81f, 1.8f, .55f)); Put("sade_bank", 5.8f, -27, 90, new(.48f, .54f, 3.18f)); Put("sade_bank", -8.6f, 1.6f, 90, new(.48f, .54f, 3.18f));
    }

    static void Cover(Siper c)
    {
        float y = Floor(new(c.X, c.Z)); Foot f = Foot.Rect(c.X, c.Z, c.W, c.D, .5f);
        switch (c.Kind)
        {
            case "kirmizi" or "mavi": string team = c.Kind == "mavi" ? "mavi" : "bordo"; B.Sweep("koyu", f, [new(-.05f, y), new(-.05f, y + .12f)]); B.Sweep("beyaz", f, [new(-.03f, y + .11f), new(0, y + .14f), new(0, y + 1.2f), new(0, y + c.H - .55f)]); B.Sweep("led_" + team, f, [new(-.02f, y + c.H - .56f), new(-.02f, y + c.H - .48f)]); B.Body(team, f, y + c.H - .49f, y + c.H, .08f); break;
            case "kutu": B.Sweep("koyu", f, [new(-.06f, y - .1f), new(-.06f, y + .1f)]); B.Sweep("ahsap", f, [new(-.04f, y + .09f), new(0, y + .12f), new(0, y + c.H - .16f)]); B.Body("firca", f, y + c.H - .17f, y + c.H, .06f); break;
            case "birim" or "dolap": Unit(c); break;
            case "kume": // Köşede yığılı küme: geniş taban, üstünde küçük kutu
                Battery(new("batarya", c.X, c.Z, c.W, c.D, 1.2f), y); Foot top = Foot.Rect(c.X - .35f, c.Z - .2f, c.W - .8f, c.D - .5f, .2f); B.Sweep("ahsap", top, [new(-.03f, y + 1.19f), new(0, y + 1.22f), new(0, y + c.H - .13f)]); B.Body("firca", top, y + c.H - .14f, y + c.H, .05f); K.Hard("Siper", new(c.X, y + .6f, c.Z), new(c.W, 1.2f, c.D)); K.Hard("Siper", new(c.X - .35f, y + 1.2f + (c.H - 1.2f) / 2, c.Z - .2f), new(c.W - .8f, c.H - 1.2f, c.D - .5f)); return;
            case "batarya": Battery(c, y); break;
            case "kulube": Ready("guvenlik_kulubesi", c.X, c.Z, 180, 2); break;
            case "sandik": Ready("donanim_sandigi", c.X, c.Z, c.X < -14 ? 90 : 0, 2); break;
            case "pano": foreach (float s in (float[])[-.36f, .36f]) Ready("elektrik_dolabi", c.X + s, c.Z + .14f, 0, 1); break; // Yan yana iki elektrik dolabı
            case "duvar": f = Foot.Rect(c.X, c.Z, c.W, c.D, .19f); B.Body("siva_kum", f, y - .05f, y + c.H, .12f); break;
            case "arac": Car(c.X, c.Z, c.W > c.D ? 90 : 0, c.X > 0 ? 0 : 2); break;
            case "baba": // Şarj babası: yuvarlak, üstü yumuşak, ışık halkalı
                V3 o = new(c.X, y, c.Z); float r = c.W / 2; K.Lathe("koyu", o, [new(r + .03f, -.05f), new(r + .03f, .10f), new(r - .02f, .12f)], 32); K.Lathe("beyaz", o, [new(r - .02f, .11f), new(r, .16f), new(r, c.H - .36f)], 32); K.Lathe("led", o, [new(r - .012f, c.H - .36f), new(r - .012f, c.H - .30f)], 32); K.Lathe("beyaz", o, [new(r, c.H - .30f), .. Enumerable.Range(0, 7).Select(i => { float a = MathF.PI / 2 * i / 6; return new V2(r - .16f + .16f * MathF.Cos(a), c.H - .16f + .16f * MathF.Sin(a)); }), new(.02f, c.H)], 32); break;
            case "makara": // Kablo makarası: iki yuvarlak yanak arasında sarılı kablo
                V3 m = new(c.X, y, c.Z); float w = c.W / 2; V2[] Disc(float a, float b) => [new(.05f, a), new(w - .05f, a), new(w, a + .05f), new(w, b - .05f), new(w - .05f, b), new(.05f, b)]; K.Lathe("ahsap", m, Disc(0, .16f), 36); K.Lathe("ahsap", m, Disc(c.H - .16f, c.H), 36); K.Lathe("firca", m, [new(.24f, c.H - .02f), new(.24f, c.H + .03f), new(.02f, c.H + .03f)], 24);
                var turns = new List<V2>(); for (int i = 0; i < 9; i++) { float at = .16f + (c.H - .32f) * i / 9, s = (c.H - .32f) / 9; for (int k = 0; k < 4; k++) turns.Add(new(w - .20f + .045f * MathF.Sin(MathF.PI * (k + .5f) / 4), at + s * (k + .5f) / 4)); } K.Lathe("koyu", m, [.. turns], 32); break;
            case "yigin": // İki basamaklı yığın: pencere eşiğine çıkarır
                foreach (var (dz, h) in ((float, float)[])[(-c.D / 4, c.H), (c.D / 4, c.H / 2)]) { Foot g = Foot.Rect(c.X, c.Z + dz, c.W, c.D / 2 - .03f, .16f); B.Sweep("koyu", g, [new(-.05f, y - .05f), new(-.05f, y + .08f)]); B.Sweep("ahsap", g, [new(-.03f, y + .07f), new(0, y + .10f), new(0, y + h - .13f)]); B.Body("firca", g, y + h - .14f, y + h, .05f); K.Hard("Siper", new(c.X, y + h / 2, c.Z + dz), new(c.W, h, c.D / 2)); } return;
            default: B.Planter(f, y, c.H, "beyaz", 5f, .42f, c.X < 0); break;
        }
        K.Hard("Siper", new(c.X, y + c.H / 2, c.Z), c.Kind is "baba" or "makara" ? new(c.W * .9f, c.H, c.D * .9f) : new(c.W, c.H, c.D));
    }

    /// <summary>Batarya ünitesi: bel hizasında, yumuşak köşeli; yanında ızgara, üstünde ışık çizgisi ve metal kapak.</summary>
    static void Battery(Siper c, float y)
    {
        Foot f = Foot.Rect(c.X, c.Z, c.W, c.D, .26f); List<Op> ops = []; V3 tone = c.X < -14 ? K.Rgb(.86f, .80f, .70f) : K.Rgb(.74f, .81f, .82f); foreach (var (a, b) in f.Runs) { float len = b - a; if (len < .4f) continue; ops.Add(new(a + .06f, len - .12f, y + .30f, .44f, .10f, .05f, "izgara", 0, 0, "", .025f)); ops.Add(new(a + .06f, len - .12f, y + c.H - .30f, .045f, .02f, .02f, "led", 0, 0, "", .01f)); }
        B.Sweep("koyu", f, [new(-.05f, y - .05f), new(-.05f, y + .10f)]); B.Facade("beyaz", f, y + .09f, y + c.H - .12f, ops, tone); B.Body("firca", f, y + c.H - .13f, y + c.H, .06f);
    }

    /// <summary>Enerji depolama birimi: yuvarlak beyaz gövde, ızgaralı yanlar, ince ışık çizgisi.</summary>
    static void Unit(Siper c)
    {
        Foot f = Foot.Rect(c.X, c.Z, c.W, c.D, c.Kind is "dolap" or "ust" ? .2f : MathF.Min(.5f, c.D * .24f)); float y = Floor(new(c.X, c.Z)), h = y + c.H; List<Op> ops = []; foreach (var (a, b) in f.Runs) { float len = b - a; if (len > 2.5f) { float w = (len - .5f) / 2; ops.Add(new(a + .12f, w, y + .42f, 1.35f, .16f, .07f, "izgara", 0, 0, "", .03f)); ops.Add(new(a + .38f + w, w, y + .42f, 1.35f, .16f, .07f, "izgara", 0, 0, "", .03f)); ops.Add(new(a + .12f, len - .24f, y + c.H - .52f, .05f, .02f, .02f, "led", 0, 0, "", .01f)); } else if (len > .6f) ops.Add(new(a + .1f, len - .2f, y + .42f, 1.35f, .14f, .06f, "ahsap", 0, 0, "", .03f)); }
        B.Sweep("koyu", f, [new(-.07f, y), new(-.07f, y + .13f)]); B.Sweep("beyaz", f, [.. B.Bend(new(-.08f, y + .12f), new(0, y + .12f), new(0, y + .2f), 3)]); B.Facade("beyaz", f, y + .2f, h - .22f, ops); B.Sweep("beyaz", f, [.. B.Bend(new(0, h - .22f), new(0, h), new(-.22f, h), 6)]); B.Cap("beyaz", B.Inset(f, .22f), h);
    }

    /// <summary>Elektrikli araç: tek hacimli, yumuşak gövde.</summary>
    public static void Car(float x, float z, float yaw, int seed)
    {
        float a = yaw * MathF.PI / 180; V3 X = new(MathF.Cos(a), 0, -MathF.Sin(a)), Z = new(MathF.Sin(a), 0, MathF.Cos(a)), o = new(x, Floor(new(x, z)), z); V3[] paint = [K.Rgb(.93f, .93f, .92f), K.Rgb(.80f, .72f, .60f), K.Rgb(.55f, .63f, .62f), K.Rgb(.30f, .33f, .36f)]; V3 tone = paint[((seed % 4) + 4) % 4]; const float L = 4.45f; const int NU = 36, NV = 32;
        float End(float t) { float q = MathF.Abs(2 * t - 1); return MathF.Pow(MathF.Max(0, 1 - MathF.Pow(q, 7f)), .36f); } float Top(float t) => .92f + .66f * MathF.Pow(MathF.Max(0, MathF.Sin(MathF.PI * Math.Clamp((t - .06f) / .90f, 0, 1))), .62f);
        V3 S(float t, float q) { float e = End(t), hi = Top(t), lo = .26f, mid = .74f; float c = MathF.Cos(q), s = MathF.Sin(q), ex = 2f / 3.4f, w = .95f * e; float px = w * MathF.Sign(c) * MathF.Pow(MathF.Abs(c), ex), up = MathF.Sign(s) * MathF.Pow(MathF.Abs(s), s > 0 ? 2f / 2.5f : ex); float y = s > 0 ? mid + (hi - mid) * up * (.35f + .65f * e) : mid + (mid - lo) * up * (.55f + .45f * e); if (s > 0) px *= 1 - .20f * MathF.Pow(up, 1.6f); return o + X * px + Z * ((t - .5f) * L) + V3.UnitY * y; }
        V3 N(float t, float q) { float e = .004f, tt = Math.Clamp(t, .006f, .994f); V3 n = V3.Cross(S(tt, q + e) - S(tt, q - e), S(tt + e, q) - S(tt - e, q)); n = V3.Normalize(n); V3 p = S(tt, q) - (o + V3.UnitY * .74f + Z * ((tt - .5f) * L * .8f)); return V3.Dot(n, p) < 0 ? -n : n; }
        float T(int i) => .5f - .5f * MathF.Cos(MathF.PI * i / NU); float qa = .36f, qb = .98f; float[] qs = [.. Enumerable.Range(0, NV + 1).Select(j => MathF.Tau * j / NV)]; K.Grid("boya", NU, NV, (i, j) => (S(T(i), qs[j]), N(T(i), qs[j]), new(i, j)), tone);
        // Cam kuşağı: gövdenin 4 mm üstünde tek parça, önden arkaya
        void Pane(float t0, float t1, float q0, float q1, int nu, int nv) => K.Grid("cam_koyu", nu, nv, (i, j) => { float t = t0 + (t1 - t0) * i / nu, q = q0 + (q1 - q0) * j / nv; V3 n = N(t, q); return (S(t, q) + n * .006f, n, default); }); Pane(.17f, .86f, qa, qb, 20, 5); Pane(.17f, .86f, MathF.PI - qb, MathF.PI - qa, 20, 5); Pane(.10f, .30f, 1.02f, MathF.PI - 1.02f, 8, 8); Pane(.80f, .925f, 1.02f, MathF.PI - 1.02f, 6, 8);
        K.Fine = true; void Bar(string sk, float t, float q0, float q1) => K.Grid(sk, 10, 1, (i, j) => { float q = q0 + (q1 - q0) * i / 10; V3 n = N(t, q); return (S(t + (j - .5f) * .004f, q) + n * .008f + V3.UnitY * (j - .5f) * .035f, n, default); }); Bar("led", .012f, .12f, MathF.PI - .12f); Bar("led_bordo", .988f, .12f, MathF.PI - .12f); K.Fine = false;
        foreach (float sz in (float[])[-1.38f, 1.38f]) foreach (float sx in (float[])[-1, 1]) { V3 c = o + X * (sx * .80f) + Z * sz + V3.UnitY * .345f, d = X * sx; K.Grid("lastik", 24, 5, (i, j) => { V2[] pr = [new(.30f, -.12f), new(.345f, -.09f), new(.345f, .10f), new(.31f, .145f), new(.24f, .15f), new(.235f, .13f)]; float t = MathF.Tau * i / 24; V3 r = Z * MathF.Cos(t) + V3.UnitY * MathF.Sin(t); V2 q = pr[Math.Min(5, j + 1)] - pr[Math.Max(0, j - 1)]; return (c + r * pr[j].X + d * pr[j].Y, r * q.Y - d * q.X, default); }); K.Grid("metal", 24, 1, (i, j) => { float t = MathF.Tau * i / 24; V3 r = Z * MathF.Cos(t) + V3.UnitY * MathF.Sin(t); return (c + r * (j == 0 ? .01f : .24f) + d * (j == 0 ? .165f : .135f), d, default); }); }
    }

    // ---------------------------------------------------------------- Peyzaj, yazı, çevre

    /// <summary>Duvar dibi yatakları ve birkaç ağaç: yolu daraltmadan duvarı yumuşatır.</summary>
    /// <summary>Ağaç: tek ağ, döndürülüp boylanarak çoğaltılır; uzakta az ve iri yapraklı hâli çizilir.</summary>
    static void Agac(float x, float z, float y, float size) => K.Place("agac", new(x, y, z), x * 53 + z * 31, size, () => { B.Reseed(7); B.Tree(0, 0, 0, 4.8f, 1900); }, () => { B.Reseed(7); B.Tree(0, 0, 0, 4.8f, 260, 2.5f); });

    static void Green()
    {
        void Bed(float x, float z, float w, float d, bool tree = false) { float y = Floor(new(x, z)); Foot f = Foot.Rect(x, z, w, d, .4f); B.Sweep("beyaz", f, [new(0, y - .1f), .. B.Bend(new(0, y + .20f), new(0, y + .26f), new(-.06f, y + .26f), 3), .. B.Bend(new(-.10f, y + .26f), new(-.15f, y + .26f), new(-.15f, y + .20f), 3), new(-.15f, y + .12f)]); B.Cap("cakil", B.Inset(f, .14f), y + .17f, true, null, 2f); B.Grass(B.Inset(f, .14f), y + .17f, 5f, .55f); if (tree && !Flat) Agac(x, z, y + .15f, 1f); K.Hard("Yatak", new(x, y + .13f, z), new(w, .26f, d)); }
        Bed(17f, -9.6f, .9f, 4.4f, true); Bed(22.4f, 3.9f, 5f, .9f, true); Bed(-26.2f, -11.55f, 6.4f, .7f); Bed(24.6f, -18.45f, 4.4f, .8f, true); Bed(-23.1f, 27f, .8f, 4f); Bed(-9f, -24.4f, .8f, 4.6f); Bed(-8.6f, 2.5f, 4.6f, .9f, true); Bed(10.5f, -27f, 4.4f, .8f); Bed(-14.5f, 34.4f, 5.4f, .9f, true); Bed(23.1f, -26.4f, .8f, 4.4f); Bed(.45f, 4.9f, .75f, 3.6f);
    }

    /// <summary>Yazı: row 0 harf (A,B,C: col), 1.. sözcük satırı.</summary>
    static void Sign(int row, int col, V3 mid, V3 n, float h, string skin = "yazi")
    {
        V3 u = new(n.Z, 0, -n.X); float w = row == 0 ? h : h * 8; V2 a = row == 0 ? new(col * .25f, 0) : new(0, .25f + (row - 1) * .125f), b = a + (row == 0 ? new V2(.25f, .25f) : new V2(1, .125f)); K.Fine = true; K.Quad(skin, mid - u * w / 2 - V3.UnitY * h / 2 + n * .025f, u * w, V3.UnitY * h, null, 50f, a, b); K.Fine = false;
    }

    /// <summary>Yön yazıları: duvardaki yer, dış yön, okun gösterdiği yön. Olcum yolla sınar.</summary>
    public static readonly List<(string House, int Letter, V2 P, V2 N, V2 Way, float Y)> Arrows = [];

    static void Signs()
    {
        // Yapının verilen noktaya en yakın duvarına yazı ya da harf koyar; y yerel zeminden
        void On(string house, V2 near, float y, int row, int col, float h, float side = 0, string skin = "yazi") { Foot f = Houses.First(q => q.Name == house).F; float best = 1e9f, s = 0; for (float t = 0; t < f.Len; t += .05f) if (V2.Distance(f.At(t).P, near) is var d && d < best) { best = d; s = t; } var (p, n) = f.At(s); V2 u = new(n.Y, -n.X); p += u * side; Sign(row, col, K.At(p, Floor(p + n * .5f) + y), new(n.X, 0, n.Y), h, skin); }
        void Way(string house, V2 near, int letter, bool right, float y = 3.75f, float h = .72f)
        {
            Foot f = Houses.First(q => q.Name == house).F; float best = 1e9f, at = 0; for (float t = 0; t < f.Len; t += .05f) if (V2.Distance(f.At(t).P, near) is var d && d < best) { best = d; at = t; } var (p, n) = f.At(at); Arrows.Add((house, letter, p, n, new V2(n.Y, -n.X) * (right ? 1 : -1), Floor(p + n * .5f) + y));
            string s = letter == 0 ? "harf_a" : "harf_b"; On(house, near, y, 0, letter, h, right ? -h * .5f : h * .5f, s); On(house, near, y, 0, right ? 2 : 3, h, right ? h * .5f : -h * .5f, s); }
        On("Rüzgâr Evi", new(31.2f, -13), 2.95f, 0, 0, 2.4f, 0, "harf_a"); On("Veri Merkezi", new(-25.4f, -12), 2.35f, 0, 1, 2.6f, 0, "harf_b"); On("Enerji Merkezi", new(22, 4.6f), 3.9f, 2, 0, .5f); On("Tohum Evi", new(-22, 5), 3.75f, 5, 0, .5f); On("Araştırma Merkezi", new(-3, -18), 4.75f, 1, 0, .6f); On("Laboratuvar", new(17, 28.7f), 3.75f, 6, 0, .5f); On("Kuzey Duvarı", new(4, -35.5f), 3.75f, 3, 0, .5f); On("Güney Duvarı", new(-6, 35), 3.4f, 3, 0, .5f);
        Way("Enerji Merkezi", new(10.4f, 24), 0, true, 3.75f, .8f); Way("Seramik Atölyesi", new(-6.4f, 24.3f), 1, false, 3.6f, .7f); Way("Enerji Merkezi", new(26, 15.5f), 0, true, 4.55f); Way("Enerji Merkezi", new(11.3f, 11.1f), 0, false); Way("Tohum Evi", new(0, 6.6f), 1, true, 3.62f, .6f); Way("Tohum Evi", new(-19, 13.3f), 1, false, 3.3f, .55f); Way("Seramik Atölyesi", new(-18.6f, 26), 1, false, 3.6f); Way("Araştırma Merkezi", new(17.5f, -24), 0, false, 4.05f, .85f); Way("Araştırma Merkezi", new(6.2f, -11), 0, true, 3.7f, .7f); Way("Veri Merkezi", new(-9.5f, -25.6f), 1, false, 3.85f, .85f);
    }

    /// <summary>Yerleşkenin dışı: yumuşak bozkır tepeleri, güneş tarlası, odak kulesi, uzakta rüzgâr gülleri. Oyuncu ulaşamaz.</summary>
    static void Outside()
    {
        static float Hill(V2 p) { float r = MathF.Max(MathF.Abs(p.X) - HX, MathF.Abs(p.Y) - HZ); float k = Math.Clamp((r - 120) / 420f, 0, 1); return -.06f + k * k * (3 - 2 * k) * (34 + 24 * MathF.Sin(p.X * .0061f + 1.2f) * MathF.Cos(p.Y * .0052f) + 13 * MathF.Sin(p.X * .015f + p.Y * .011f)) + Math.Clamp((r - 8) / 60f, 0, 1) * .9f * MathF.Sin(p.X * .045f) * MathF.Cos(p.Y * .038f); }
        float[] ring = [0, 4, 10, 20, 35, 55, 80, 115, 160, 220, 300, 400, 520, 680, 900]; const int N = 96; V2 P(int i, int j) { float a = MathF.Tau * i / N; V2 d = new(MathF.Cos(a), MathF.Sin(a)); float t = MathF.Min(HX / MathF.Max(1e-4f, MathF.Abs(d.X)), HZ / MathF.Max(1e-4f, MathF.Abs(d.Y))); return d * (t + ring[j]); }
        K.Grid("bozkir", N, ring.Length - 1, (i, j) => { V2 p = P(i, j); float e = 2f; V3 n = new(Hill(p - new V2(e, 0)) - Hill(p + new V2(e, 0)), 2 * e, Hill(p - new V2(0, e)) - Hill(p + new V2(0, e))); return (new(p.X, Hill(p), p.Y), n, p); });
        // Güneydeki yol ve yol boyu ağaçlar
        Ribbon([new(-420, 108), new(-200, 78), new(-70, 58), new(0, 52), new(70, 56), new(200, 82), new(420, 100)], 7f, .10f, "yol", false); foreach (var (x, z) in ((float, float)[])[(-44, 45), (-22, 43), (0, 42), (22, 43), (44, 46), (43, 24), (44, 2), (42, -20), (-43, 26), (-42, 2), (-44, -22), (-24, -45), (2, -44), (26, -46)]) { if (!Flat) Agac(x, z, Hill(new(x, z)), 1.25f); }
        for (int r = 0; r < 14; r++) for (int c = 0; c < 9; c++) foreach (bool west in (bool[])[true, false]) { float x = west ? -58 - r * 7.5f : -92 + c * 21.5f, z = west ? -88 + c * 21.5f : -60 - r * 7.5f; if (!west && r > 11) continue; float y = Hill(new(x, z)); K.Place("tarla", new(x, y, z), 0, 1, () => { K.NewGroup(); V3 o = new(-9.5f, .7f, 1.6f), u = new(19, 0, 0), v = new(0, 1.7f, -3.2f); K.Grid("panel", 1, 1, (i, j) => (o + u * i + v * j, V3.Cross(u, v), new(i * 19, j * 4))); K.Quad("beyaz", o + u + v - new V3(0, .06f, 0), -u, -v, null, 30); foreach (float q in (float[])[-6, 6]) K.Quad("metal", new(q - .08f, -.3f, 0), new(.16f, 0, 0), new(0, 1.8f, 0), null, 30); }); }
        V3 k0 = new(-95, -1, -300); K.Lathe("beyaz", k0, [new(6.5f, 0), new(5f, 12), new(3.9f, 30), new(3.4f, 52), new(3.6f, 60), new(4.6f, 64)], 28); K.Lathe("cam_koyu", k0, [new(4.6f, 64), new(4.8f, 70), new(4.6f, 75)], 28); K.Lathe("beyaz", k0, [new(4.6f, 75), new(3.8f, 78), new(.1f, 79)], 28);
        foreach (var (x, z, h) in ((float, float, float)[])[(180, -420, 62), (260, -380, 62), (330, -300, 62), (-330, 260, 62), (-280, 340, 62)]) { K.Place("turbin", new(x, Hill(new(x, z)) - 1, z), 0, 1, () => { V3 o = default, top = o + V3.UnitY * h; K.Tube("beyaz", [o, o + V3.UnitY * h * .5f, top], [2f, 1.6f, 1.1f], 14); for (int b = 0; b < 3; b++) { float a = b * MathF.Tau / 3 + .4f; V3 d = new(MathF.Cos(a), MathF.Sin(a), 0); K.Tube("beyaz", [top + new V3(0, 0, 2.2f), top + new V3(0, 0, 2.2f) + d * 9, top + new V3(0, 0, 2.2f) + d * 30], [.9f, 1.05f, .18f], 8); } }); }
        // Ufukta yerleşke kulesi kümesi: yön bulmaya yarar
        foreach (var (x, z, w, h) in ((float, float, float, float)[])[(150, -260, 13, 62), (178, -286, 11, 84), (206, -262, 14, 50), (-210, -190, 12, 58), (-236, -170, 14, 40)]) { float y = Hill(new(x, z)) - 1; V2[] line = [new(w, y), new(w * 1.02f, y + h * .4f), new(w * .9f, y + h * .8f), new(w * .7f, y + h * .95f), new(w * .3f, y + h), new(.05f, y + h)]; K.Lathe("beyaz", new(x, 0, z), line, 28); for (float q = 8; q < h * .86f; q += 6.5f) { float r = q < h * .4f ? w * (1 + .02f * q / (h * .4f)) : w * (1.02f - .12f * (q - h * .4f) / (h * .4f)), r1 = q + 3 < h * .4f ? w * (1 + .02f * (q + 3) / (h * .4f)) : w * (1.02f - .12f * (q + 3 - h * .4f) / (h * .4f)); K.Lathe("cam_koyu", new(x, y, z), [new(r + .12f, q), new(r1 + .12f, q + 3)], 28); } }
    }
    // ---------------------------------------------------------------- Ölçek askeri (yalnız resimde)

    /// <summary>2,16 m'lik basit asker. Modele yazılmaz.</summary>
    static void Soldier(float x, float z, float yaw, bool blue)
    {
        K.Ghost = true; float y = Floor(new(x, z)), a = yaw * MathF.PI / 180; V3 R = new(MathF.Cos(a), 0, -MathF.Sin(a)), Fw = new(MathF.Sin(a), 0, MathF.Cos(a)), o = new(x, y, z); V3 c = blue ? K.Rgb(.12f, .20f, .38f) : K.Rgb(.42f, .10f, .14f), dark = c * .45f + new V3(.01f), skin = K.Rgb(.72f, .55f, .43f); V3 P(float r, float h, float f) => o + R * r + V3.UnitY * h + Fw * f; void T(V3 t, float n0, params (V3 P, float R)[] q) => K.Tube("asker", [.. q.Select(k => k.P)], [.. q.Select(k => k.R)], 14, t);
        foreach (float s in (float[])[-1, 1]) { float st = s * .10f; T(c, 0, (P(s * .13f, 1.02f, 0), .125f), (P(s * .15f, .58f, st + .03f), .095f), (P(s * .16f, .14f, st), .065f)); T(dark, 0, (P(s * .16f, .07f, st - .06f), .065f), (P(s * .17f, .06f, st + .20f), .055f)); T(c, 0, (P(s * .25f, 1.65f, 0), .075f), (P(s * .31f, 1.40f, .06f), .066f), (P(s * .13f, 1.33f, .36f), .055f)); }
        T(c, 0, (P(0, 1.05f, 0), .185f), (P(0, 1.35f, 0), .19f), (P(0, 1.62f, 0), .215f), (P(0, 1.74f, 0), .13f)); T(dark, 0, (P(0, 1.28f, .03f), .215f), (P(0, 1.60f, .03f), .225f)); T(skin, 0, (P(0, 1.76f, 0), .06f), (P(0, 1.92f, .02f), .105f), (P(0, 1.98f, .02f), .10f)); T(dark, 0, (P(0, 2.00f, -.01f), .142f), (P(0, 2.04f, -.01f), .12f)); T(new V3(.02f), 0, (P(.10f, 1.40f, .16f), .035f), (P(.05f, 1.42f, .55f), .035f), (P(.03f, 1.43f, .92f), .014f)); K.Ghost = false;
    }
    public static void Scale() { foreach (var (x, z, w, b) in ((float, float, float, bool)[])[(28.9f, 8.4f, 10, true), (9.3f, 5.6f, -20, true), (3.9f, 5.2f, 10, true), (-22.3f, 18.6f, 30, true), (21.8f, -1.4f, 60, false), (-30.6f, -2.6f, -150, false), (21.4f, 25.6f, 90, true), (-11.4f, -2.6f, 60, false), (22.4f, -12.0f, 170, true), (12.6f, -4.6f, -60, false)]) Soldier(x, z, w, b); }

    static Draw.View Eye(string name, float x, float z, float tx, float tz, float fov, float rise = 0) { V2 e = new(x, z), t = new(tx, tz); return new(name, K.At(e, Floor(e) + 2f), K.At(t, Floor(e) + 2f + rise), fov); }
    /// <summary>Her yön yazısının karşıdan resmi (yalnız denetim için)</summary>
    public static Draw.View[] SignViews => [.. Arrows.Select((a, i) => new Draw.View($"yazi{i}", K.At(a.P + a.N * 2.6f, a.Y - .5f), K.At(a.P, a.Y), 50))];
    public static Draw.View[] Views =>
    [
        new("ustten", new(0, 200, 0), new(0, 0, 0), Wide: 72), new("model", new(-52f, 74f, 78f), new(0f, -3f, 1.5f), 48), Eye("uzun", 28.4f, 21.6f, 29.6f, 0, 74, .3f), Eye("kisa", 8.6f, 18.6f, 10.4f, 3, 74, .1f), Eye("orta", 3.4f, 21.6f, 3.2f, -3, 72, -.5f), Eye("sokak", -20.3f, 29.3f, -22.6f, 13, 74, .2f), Eye("a", 30.8f, 2.9f, 24.4f, -8, 82, .1f), Eye("b", -31.4f, 4.0f, -23.6f, -6.8f, 84, .15f), Eye("kapi", 14.5f, 24.3f, 23.4f, 26.4f, 82, 0), Eye("arka", -5.0f, -7.6f, -14.4f, -5.2f, 84, .1f), Eye("kenar", 18.6f, -25.4f, 24.6f, -13, 78, .9f), Eye("parca", 26.8f, 25.4f, 22.6f, 19.6f, 78, .4f), Eye("parca2", 8, -31.6f, 3.4f, -26.8f, 78, .3f), Eye("dolap", 15.4f, 24.6f, 18.4f, 23.2f, 70, .2f), Eye("dolap2", 3.2f, 5.4f, .85f, 8.4f, 70, .2f), Eye("gecit", 1.4f, -9.6f, 13, -5.4f, 78, .7f),
    ];
}
