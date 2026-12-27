/// <summary>Bütün malzemeler. Beyaz ve açık gri esastır; mavi-turkuaz yalnız vurgu.</summary>
static class T
{
    static V3 W => V3.One;
    public static readonly Mat Siva = K.M("siva", W * 0.93f, "siva", 0.25f, 1f, kabart: 0.22f), SivaGri = Siva, Kutle = K.M("kutle", K.C(150, 163, 178), puruz: 1f), KutleTurkuaz = K.M("kutle_turkuaz", K.C(52, 160, 156), puruz: 1f), BetonAcik = K.M("beton_acik", W * 1.16f, "beton", 0.25f, 1f), SivaTurkuaz = K.M("siva_turkuaz", K.C(66, 186, 182), "siva", 0.25f, 1f, kabart: 0.22f), CaliIc = K.M("cali_ic", new V3(0.16f, 0.20f, 0.12f), puruz: 1f), IsaretA = K.M("isaret_a", K.C(24, 104, 176), "isaret", 1f, 0.5f, tur: "yazi"), IsaretB = K.M("isaret_b", K.C(226, 122, 30), "isaret", 1f, 0.5f, tur: "yazi"), IsaretBeyaz = K.M("isaret_beyaz", W * 0.92f, "isaret", 1f, 0.5f, tur: "yazi"), SeritTuruncu = K.M("serit_turuncu", K.C(232, 140, 48), puruz: 0.5f), SivaSicak = K.M("siva_sicak", K.C(243, 234, 220), "siva", 0.25f, 1f, kabart: 0.22f),
        Kaplama = K.M("kaplama", W, "kaplama", 1 / 4.8f, 1f, parlak: 0.045f), Beton = K.M("beton", W, "beton", 0.25f, 1f), Ahsap = K.M("ahsap", W, "ahsap", 0.72f, 1f), Guverte = K.M("guverte", W, "guverte", 0.9f, 1f),
        TasAcik = K.M("tas_acik", W, "tas_acik", 1 / 4.8f, 1f), TasGri = K.M("tas_gri", W * 1.05f, "tas_gri", 1 / 3.6f, 1f), Asfalt = K.M("asfalt", W, "asfalt", 0.35f, 1f), Cim = K.M("cim", new V3(0.95f, 0.88f, 1.0f), "cim", 0.32f, 1f),
        SeritMavi = K.M("serit_mavi", K.C(44, 128, 190), puruz: 0.45f), SeritKoyu = K.M("serit_koyu", K.C(128, 132, 136), "beton", 0.4f, 1f), Beyaz = K.M("beyaz", K.C(238, 240, 240), puruz: 0.35f, parlak: 0.045f), Turkuaz = K.M("turkuaz", K.C(28, 150, 164), puruz: 0.4f), Serit = Turkuaz, Lacivert = K.M("lacivert", K.C(24, 70, 104), puruz: 0.35f), Kehribar = K.M("kehribar", K.C(228, 160, 74), puruz: 0.45f),
        Metal = K.M("metal", K.C(196, 200, 204), puruz: 0.32f, metal: 1f), KoyuMetal = K.M("koyu_metal", K.C(58, 62, 68), puruz: 0.38f, metal: 0.6f), Siyah = K.M("siyah", K.C(28, 30, 33), puruz: 0.55f),
        Pencere = K.M("pencere", K.C(46, 66, 78), puruz: 0.03f, parlak: 0.10f), PencereAcik = K.M("pencere_perde", K.C(150, 160, 164), puruz: 0.03f, parlak: 0.09f), Cam = K.M("cam", K.C(214, 238, 236), puruz: 0.02f, parlak: 0.045f, tur: "cam"), AracCam = K.M("arac_cam", K.C(18, 24, 30), puruz: 0.03f, parlak: 0.07f),
        Panel = K.M("panel", W, "panel", 1f, 1f, parlak: 0.05f), Toprak = K.M("toprak", K.Kus ? K.C(96, 132, 62) : K.C(86, 70, 54), puruz: 0.95f), Kabuk = K.M("agac_kabuk", K.C(140, 126, 104), puruz: 0.9f), KabukKoyu = Kabuk,
        Cinar = K.M("yaprak_cinar", new V3(0.50f, 0.52f, 0.78f), "yaprak_cinar", 1f, 0.6f, tur: "yaprak"), Zeytin = K.M("yaprak_zeytin", W * 1.05f, "yaprak_zeytin", 1f, 0.6f, tur: "yaprak"),
        Led = K.M("led_beyaz", W * 0.8f, puruz: 0.5f, isik: new(2.6f, 2.45f, 2.2f)), LedMavi = K.M("led_turkuaz", K.C(120, 220, 224), puruz: 0.5f, isik: new(0.5f, 1.9f, 2.0f)), LedKirmizi = K.M("led_kirmizi", K.C(200, 40, 36), puruz: 0.4f, isik: new(1.2f, 0.08f, 0.06f)), IcIsik = K.M("ic_isik", W * 0.9f, puruz: 0.6f, isik: new(2.4f, 2.0f, 1.5f)),
        IcDuvar = SivaSicak, Tabela = K.M("tabela", K.C(22, 62, 84), "tabela", 1f, 0.5f, tur: "yazi"), TabelaBeyaz = K.M("tabela_beyaz", W * 0.9f, "tabela", 1f, 0.5f, isik: new(0.35f, 0.35f, 0.35f), tur: "yazi"), Yon = K.M("yon", W, "yon", 1f, 0.35f), Deniz = K.M("deniz", W, "su", 0.11f, 0.05f, parlak: 0.03f, tur: "su", kabart: 0.55f), Kaya = K.M("rihtim", K.C(190, 190, 184), "beton", 0.25f, 1f), Tepe = K.M("tepe", K.C(132, 156, 168), puruz: 1f), Asker = K.M("asker_mavi", K.C(30, 48, 82), puruz: 0.7f), AskerBordo = K.M("asker_bordo", K.C(110, 26, 38), puruz: 0.7f), Ten = K.M("ten", K.C(196, 150, 118), puruz: 0.6f);
}

/// <summary>Yuvarlak köşeli yapı: katlar, pencere kuşakları, dalgalı balkonlar, dükkânlar, çatı.</summary>
sealed class Yapi
{
    public string ad { get; set; } = ""; public V2[] nok = []; public V4[] dam = []; public float[] r { get; set; } = []; public float taban { get; set; } public int kat { get; set; }
    public string uslup { get; set; } = ""; public string zemin { get; set; } = ""; public string balkon { get; set; } = ""; public string cati { get; set; } = ""; public int ton { get; set; }
    public const float Zemin = 4.2f, Kat = 3.3f;
    /// <summary>Cephe başına zemin kotu (kapı yapının batısı 0, doğusu -2). Boşsa taban.</summary>
    public float[]? kot { get; set; } public bool havada { get; set; } public bool catisiz { get; set; }
    Yol _y = null!; Random _r = new(1); Mat _duvar = T.Siva;
    static int _tabela;
    public float Ust => taban + Zemin + kat * Kat; int N => nok.Length; bool Kapali(int k) => zemin[k % N] == 'x';

    (float A, float B) Kenar(int i) { i %= N; return i == 0 ? (0, _y.Kose[1].A) : (_y.Kose[i].B, _y.Kose[(i + 1) % N].A); }
    /// <summary>Köşe dışa mı dönüyor (içbükey köşede saçak ve balkon kesilir).</summary>
    bool Dis(int i) { V2 a = nok[(i + N - 1) % N], b = nok[i % N], c = nok[(i + 1) % N]; return (b.X - a.X) * (c.Y - b.Y) - (b.Y - a.Y) * (c.X - b.X) > -0.01f; }
    /// <summary>Verilen koşulu sağlayan bitişik cepheler, dış köşeleriyle birlikte tek aralık.</summary>
    List<(float A, float B, int Ilk, int Son)> Kos(Func<int, bool> f, float pay)
    {
        bool Bag(int i) => f(i % N) && f((i + N - 1) % N) && Dis(i) && r[i % N] > 0.3f && (kot is null || kot[i % N] == kot[(i + N - 1) % N]); var l = new List<(float, float, int, int)>();
        for (int i = 0; i < N; i++) if (f(i) && !Bag(i)) { int j = i; while (Bag(j + 1) && j - i < N) j++; float a = Kenar(i).A + (Dis(i) ? pay : 1.75f), b = Kenar(j).B - (Dis(j + 1) ? pay : 1.75f); if (j >= N) b += _y.Boy; if (b > a + 1) l.Add((a, b, i, j % N)); }
        return l;
    }
    static float Uc(float t, float boy, float e) { float s = Min(t, 1 - t) * boy / e; return s >= 1 ? 1 : Sqrt(Max(0, 1 - (1 - s) * (1 - s))); }

    void Duvar(Mat m, float a, float b, float y0, float y1, float o = 0f) { if (b - a > 0.004f && y1 - y0 > 0.004f) K.Supur(m, _y.Alt(a, b), K.Kesit(0, (o, y0), (o, y1))); }
    /// <summary>Çıkıntılı yumuşak kuşak (kat döşemesi, parapet, denizlik).</summary>
    void Kusak(Mat m, float a, float b, float y0, float y1, float ic, float dis, float yum = 0.09f) => K.Supur(m, _y.Alt(a, b), K.Kesit(yum, (ic, y0), (dis, y0), (dis, y1), (ic, y1)));
    void Dikme(Mat m, float s, float w, float y0, float y1, float o) { (V2 p, V2 n) = _y.At(s); K.Kutu(m, new(p.X + n.X * o, (y0 + y1) / 2, p.Y + n.Y * o), new(w, y1 - y0, 0.07f), 0.012f, Cerceve(n)); }
    static Fr Cerceve(V2 n) => new(new(n.Y, 0, -n.X), V3.UnitY, new(n.X, 0, n.Y), default);

    /// <summary>Duvarda açıklık: yanak, eşik, üst ve cam.</summary>
    void Acik(float a, float b, float y0, float y1, float derin, Mat cam, int bol, float yatay = 0f)
    {
        foreach ((float s, float w) in new[] { (a, 1f), (b, -1f) }) { (V2 p, V2 n) = _y.At(s); V3 q = new(p.X, y0, p.Y), i = new(-n.X * derin, 0, -n.Y * derin); if (w > 0) K.Dort(_duvar, q, V3.UnitY * (y1 - y0), i); else K.Dort(_duvar, q, i, V3.UnitY * (y1 - y0)); }
        Yol alt = _y.Alt(a, b); K.Supur(_duvar, alt, K.Kesit(0, (-derin, y0), (0, y0))); K.Izgara(_duvar, alt.P.Length, 2, (i, j) => { V2 q = alt.P[i] - alt.N[i] * derin * j; return (new(q.X, y1, q.Y), -V3.UnitY, new(alt.S[i], j * derin)); }); K.Izgara(_duvar, alt.P.Length, 2, (i, j) => { V2 q = alt.P[i] - alt.N[i] * derin * j; return (new(q.X, y0, q.Y), V3.UnitY, new(alt.S[i], j * derin)); });
        K.Supur(cam, alt, K.Kesit(0, (-derin, y0), (-derin, y1))); K.Ince = true; float c = 0.055f;
        for (int k = 0; k <= bol; k++) { float s = k == 0 ? a + c / 2 : k == bol ? b - c / 2 : a + (b - a) * k / bol; Dikme(T.KoyuMetal, s, c, y0, y1, -derin + 0.02f); }
        foreach (float y in yatay > 0 ? new[] { y0 + c / 2, y1 - c / 2, yatay } : [y0 + c / 2, y1 - c / 2]) Kusak(T.KoyuMetal, a, b, y - c / 2, y + c / 2, -derin, -derin + 0.055f, 0.01f); K.Ince = false;
    }

    public void Kur()
    {
        _y = Yol.Yuvarla(nok, r, true); _r = new(ad.Sum(c => c * 31) + ad[^1] * 7); _duvar = ton switch { 1 => T.SivaSicak, 2 => T.SivaTurkuaz, 3 => T.Kaplama, 4 => T.BetonAcik, _ => T.Siva }; K.F = Fr.Id; float y = taban + Zemin; if (K.Kus) { K.Levha(ton == 2 ? T.KutleTurkuaz : T.Kutle, _y, -0.7f, 5.6f, 0f, null, false); Kaldirim(); return; } ZeminKat(taban, y);
        for (int f = 0; f < kat; f++) { if (uslup == "bant") Bant(y, f); else if (uslup == "dalga") Dalga(y, f); else AhsapKat(y, f); y += Kat; }
        Cati(y);
        // Çarpışma: cepheyi içerden izleyen kutular; yuvarlak köşede iki ya da üç kısa kutu
        void Kut(V2 a, V2 b) { V2 d = b - a; float l = d.Length(); if (l < 0.02f) return; V2 n = new(d.Y / l, -d.X / l), o = (a + b) / 2 - n * 0.4f; K.Sert("Duvar", new(o.X, (y + 0.95f - 1f) / 2, o.Y), new(0.8f, y + 1.95f, l + 0.06f), Fr.Don(default, Atan2(d.X, d.Y) * 180f / PI)); }
        for (int k = 0; k < N; k++) { (float a, float b) = Kenar(k); Kut(_y.At(a + 1e-3f).P, _y.At(b - 1e-3f).P); (a, b) = _y.Kose[(k + 1) % N]; if (b - a < 0.05f) continue; int m = r[(k + 1) % N] > 1.2f ? 3 : r[(k + 1) % N] > 0.45f ? 2 : 1; for (int i = 0; i < m; i++) Kut(_y.At(a + (b - a) * i / m).P, _y.At(a + (b - a) * (i + 1) / m - 1e-3f).P); }
        Kaldirim();
    }
    /// <summary>Cephenin dibinde koyu taş kaldırım ve ince ışık renginde kenar çizgisi (yalnız düz yerlerde).</summary>
    void Kaldirim()
    {
        for (int k = 0; k < N; k++)
        {
            if (zemin[k] is 'x' or 'r' || arka.Contains(k)) continue; float y = kot is null ? taban : kot[k]; (float a, float b) = Kenar(k); void Bnt(Yol q) { foreach ((Mat m, float o0, float o1, float yy) in new[] { (T.TasGri, 0f, 0.95f, 0.008f), (T.Serit, 0.95f, 1.03f, 0.009f) }) K.Izgara(m, q.P.Length, 2, (i, j) => { V2 p = q.P[i] + q.N[i] * (j == 0 ? o0 : o1); return (new(p.X, y + yy, p.Y), V3.UnitY, new(p.X, p.Y)); }); }
            Bnt(_y.Alt(a + (Dis(k) ? 0 : 0.9f), b - (Dis(k + 1) ? 0 : 0.9f), 2.5f)); int s = (k + 1) % N; if (Dis(s) && zemin[s] is not ('x' or 'r') && !arka.Contains(s) && (kot is null || kot[s] == y) && _y.Kose[s].B - _y.Kose[s].A > 0.05f) Bnt(_y.Alt(_y.Kose[s].A, _y.Kose[s].B, 0.8f));
        }
    }
    /// <summary>Haritanın dışına bakan cepheler.</summary>
    public int[] arka = [];

    // ---------------------------------------------------------------- Zemin kat
    /// <summary>Sade cephede çerçeveli yatay pencere ve altında ince ahşap kuşak: duvar boş kalmaz.</summary>
    void YanPencere(float a, float b, float y0, float y1)
    {
        int n = Math.Max(1, (int)Round((b - a) / 3.6f)); float w = (b - a) / n; for (int i = 0; i < n; i++) { float s0 = a + w * i + 0.55f, s1 = a + w * (i + 1) - 0.55f, u = Min(y1 - 0.15f, y0 + 3.0f), alt = y0 + 1.25f; if (u - alt < 0.7f) return; Kusak(T.Beyaz, s0, s1, alt, u, -0.02f, 0.07f, 0.04f); K.Supur(T.Pencere, _y.Alt(s0 + 0.12f, s1 - 0.12f), K.Kesit(0, (0.076f, alt + 0.12f), (0.076f, u - 0.12f))); K.Ince = true; Dikme(T.KoyuMetal, (s0 + s1) / 2, 0.05f, alt + 0.12f, u - 0.12f, 0.06f); K.Ince = false; }
        Kusak(T.Ahsap, a + 0.3f, b - 0.3f, y0 + 0.42f, y0 + 0.78f, -0.02f, 0.05f, 0.03f);
    }
    void ZeminKat(float y0, float y1)
    {
        float Kt(int k) => kot is null ? y0 : kot[k % N]; float Vit(float y) => Min(y1 - 0.87f, y + 3.45f);
        for (int k = 0; k < N; k++)
        {
            float alt = Min(Kt(k), Kt(k + 1)); (float a, float b) = _y.Kose[(k + 1) % N]; if (b > a) { float yar = r[(k + 1) % N]; if (yar > 1.5f && Kt(k) == Kt(k + 1) && (zemin[k] == 'd' || zemin[(k + 1) % N] == 'd')) { Acik(a, b, alt + 1.0f, Vit(alt), 0.16f, T.Pencere, 3); Duvar(_duvar, a, b, alt, alt + 1.0f); Duvar(_duvar, a, b, Vit(alt), y1); } else Duvar(_duvar, a, b, -0.7f, y1); if (zemin[k] is not ('r' or 'x') && zemin[(k + 1) % N] is not ('r' or 'x')) Kusak(T.SeritKoyu, a, b, alt - 0.7f, alt + 0.14f, -0.1f, 0.035f, 0.025f); }
            (a, b) = Kenar(k); Duvar(_duvar, a, b, Vit(Kt(k)), y1); if (!K.Kus && zemin[k] is not ('r' or 'x')) Kusak(T.SeritKoyu, a, b, Kt(k) - 0.7f, Kt(k) + 0.14f, -0.1f, 0.035f, 0.025f);
        }
        for (int k = 0; k < N; k++)
        {
            (float a, float b) = Kenar(k); float boy = b - a; char t = zemin[k]; y0 = Kt(k); float vit = Vit(y0);
            if (t is '-' or 'x' or 'h') { Duvar(_duvar, a, b, -0.7f, vit); if (t == '-' && !arka.Contains(k) && b - a > 2.6f) YanPencere(a, b, y0, vit); continue; } if (t == 'r') { Duvar(_duvar, a, b, -0.7f, vit); if (b - a > 2f && y1 - y0 > 3f) Kaplamali(a, b, y0 + 0.75f, y1 - 0.45f); continue; }
            if (t == 'k') { Duvar(_duvar, a, b, y0, vit); Kaplamali(a, b, y0, y1 - 0.45f); continue; }
            if (t == 'g') { Giris(a, b, y0, vit); continue; }
            float pay = Max(0.35f, 1.75f - Max(r[k], r[(k + 1) % N])); int n = Math.Max(1, (int)Round((boy - 2 * pay) / 5.2f)); float w = (boy - 2 * pay) / n;
            Duvar(_duvar, a, a + pay + 0.22f, y0, vit); Duvar(_duvar, b - pay - 0.22f, b, y0, vit);
            for (int i = 0; i < n; i++)
            {
                float s0 = a + pay + w * i + 0.22f, s1 = s0 + w - 0.44f; if (i > 0) Duvar(_r.Next(3) == 0 ? T.Ahsap : _duvar, s0 - 0.44f, s0, y0, vit); Duvar(_duvar, s0, s1, y0, y0 + 1.0f); Kusak(T.Beyaz, s0 - 0.05f, s1 + 0.05f, y0 + 0.95f, y0 + 1.03f, -0.1f, 0.07f, 0.03f);
                Acik(s0, s1, y0 + 1.0f, vit, 0.14f, T.Cam, Math.Max(2, (int)Round((s1 - s0) / 1.7f)), y0 + 2.75f); Oda(s0, s1, y0 + 1.0f, vit, _tabela++);
            }
            if (y1 - vit > 1.8f) for (int i = 0; i < n; i++) { float s0 = a + pay + w * i + 0.22f, s1 = s0 + w - 0.44f; Kusak(T.KoyuMetal, s0, s1, vit + 1.12f, y1 - 0.42f, -0.02f, 0.05f, 0.05f); K.Supur(T.Pencere, _y.Alt(s0 + 0.09f, s1 - 0.09f), K.Kesit(0, (0.056f, vit + 1.21f), (0.056f, y1 - 0.51f))); }
        }
        // Dükkân sırasının üstünde köşeleri de dönen geniş, yumuşak saçak ve altında ışık çizgisi
        foreach ((float a, float b, int ilk, _) in Kos(k => zemin[k] == 'd', 0.25f))
        {
            float vit = Vit(Kt(ilk));
            float boy = b - a; Func<float, float> d = t => 1.55f * Uc(t, boy, 1.6f); K.Sacak(T.Beyaz, _y, a, b, d, vit + 0.36f, 0.20f, T.Ahsap, adim: 0.24f, orta: 3.4f);
            K.Ince = true; if (b - a > 3.4f) { Yol q = _y.Alt(a + 1.5f, b - 1.5f, 3f); K.Izgara(T.Led, q.P.Length, 2, (i, j) => { V2 p = q.P[i] + q.N[i] * (1.02f + 0.09f * j); return (new(p.X, vit + 0.155f, p.Y), -V3.UnitY, new(q.S[i], j)); }); } K.Ince = false;
        }
        for (int k = 0; k < N; k++) if (zemin[k] == 'g') { (float a, float b) = Kenar(k); float vit = Vit(Kt(k)), o = (a + b) / 2; K.Sacak(T.Beyaz, _y, o - 3.6f, o + 3.6f, t => 2.1f * Uc(t, 7.2f, 2.0f), vit + 0.36f, 0.22f, T.Ahsap); }
    }

    /// <summary>Vitrinin arkasında sığ, aydınlık gerçek oda: raf, tezgâh ve ürünler.</summary>
    void Oda(float a, float b, float y0, float y1, int no)
    {
        const float D = 1.55f; (V2 p, V2 n) = _y.At((a + b) / 2); Fr eski = K.F; K.F = new(new(n.Y, 0, -n.X), V3.UnitY, new(n.X, 0, n.Y), new(p.X - n.X * 0.15f, y0, p.Y - n.Y * 0.15f)); float w = b - a, h = y1 - y0; Mat ark = (no % 4) switch { 0 => T.Ahsap, 1 => T.IcDuvar, 2 => T.IcDuvar, _ => T.Turkuaz };
        K.Dort(ark, new(-w / 2, 0, -D), new(w, 0, 0), new(0, h, 0)); K.Dort(T.IcDuvar, new(-w / 2, 0, 0), new(0, 0, -D), new(0, h, 0)); K.Dort(T.IcDuvar, new(w / 2, 0, -D), new(0, 0, D), new(0, h, 0)); K.Dort(T.Guverte, new(-w / 2, 0, 0), new(w, 0, 0), new(0, 0, -D)); K.Dort(T.IcDuvar, new(-w / 2, h, -D), new(w, 0, 0), new(0, 0, D));
        K.Ince = true; K.Dort(T.IcIsik, new(-w / 2 + 0.3f, h - 0.02f, -D * 0.62f), new(w - 0.6f, 0, 0), new(0, 0, 0.35f)); Mat[] renk = [T.Beyaz, T.Kehribar, T.Turkuaz, T.Ahsap, T.Lacivert, T.SivaSicak];
        int raf = Math.Max(1, (int)(w / 1.9f)); for (int i = 0; i < raf; i++) { float x = -w / 2 + w * (i + 0.5f) / raf; for (int j = 0; j < 3; j++) { float yy = 0.42f + 0.62f * j; K.Kutu(T.Beyaz, new(x, yy, -D + 0.17f), new(w / raf - 0.35f, 0.04f, 0.30f), 0.01f); if (_r.Next(5) > 0) for (int q = 0; q < 3; q++) { float bb = 0.14f + 0.12f * (float)_r.NextDouble(), hh = 0.14f + 0.24f * (float)_r.NextDouble(); K.Kutu(renk[_r.Next(renk.Length)], new(x + (q - 1) * 0.36f, yy + 0.02f + hh / 2, -D + 0.18f), new(bb, hh, 0.18f), 0.03f); } } }
        // Tabela: saçağın üstünde ışıklı harfler
        int g = no % 13; float tw = 2.5f, th = tw * 0.25f * 1.0f; float u0 = (g % 2) * 0.5f, v0 = (g / 2) / 8f; K.F = K.F with { O = new(p.X + n.X * 0.045f, 0, p.Y + n.Y * 0.045f) }; float yt = y0 + (y1 - y0) + 0.72f; _ = th;
        if (Ust - y1 > 1.2f) K.Dort(T.Tabela, new(-tw / 2, yt - 0.31f, 0), new(tw, 0, 0), new(0, 0.62f, 0), 9f, new(u0, v0 + 0.125f), new(u0 + 0.5f, v0)); K.Ince = false; K.F = eski;
    }

    void Giris(float a, float b, float y0, float y1)
    {
        float o = (a + b) / 2, h = Min(3.2f, (b - a) / 2 - 0.4f); Duvar(_duvar, a, o - h, y0, y1); Duvar(_duvar, o + h, b, y0, y1); Duvar(T.Ahsap, o - h, o - h * 0.62f, y0, y1, 0.0f); Duvar(T.Ahsap, o + h * 0.62f, o + h, y0, y1, 0.0f); float s0 = o - h * 0.62f, s1 = o + h * 0.62f;
        Duvar(_duvar, s0, s1, y0, y0 + 1.0f); Kusak(T.Beyaz, s0 - 0.05f, s1 + 0.05f, y0 + 0.95f, y0 + 1.03f, -0.1f, 0.07f, 0.03f); Acik(s0, s1, y0 + 1.0f, y1, 0.22f, T.Cam, 4, y0 + 2.75f); Oda(s0, s1, y0 + 1.0f, y1, 3); // Giriş holü
        foreach ((float q0, float q1) in new[] { (a, o - h), (o + h, b) }) if (q1 - q0 > 2.6f) { int n = Math.Max(1, (int)((q1 - q0) / 3.4f)); float w = (q1 - q0) / n; for (int i = 0; i < n; i++) Yesil(q0 + w * i + 0.5f, q0 + w * (i + 1) - 0.5f, y0 + 0.3f, y1 - 0.35f); }
    }
    /// <summary>Kapalı cephe: ahşap çıtalı ve bitkili yumuşak panolar; boş duvar kalmaz.</summary>
    void Kaplamali(float a, float b, float y0, float y1)
    {
        int n = Math.Max(1, (int)Round((b - a) / 3.7f)); float w = (b - a) / n, ust = y1 - 0.1f, alt = y0 + 0.3f;
        for (int i = 0; i < n; i++) if (i % 3 == 1) Yesil(a + w * i + 0.18f, a + w * (i + 1) - 0.18f, alt, ust); else Kusak(i % 3 == 0 ? T.Ahsap : T.Kaplama, a + w * i + 0.18f, a + w * (i + 1) - 0.18f, alt, ust, -0.05f, 0.06f, 0.05f);
        K.Ince = true; Kusak(T.Led, a + 0.3f, b - 0.3f, ust + 0.06f, ust + 0.10f, 0f, 0.05f, 0.015f); K.Ince = false;
    }
    /// <summary>Dikey bahçe: çerçeve içinde yaprak kümeleri.</summary>
    void Yesil(float a, float b, float y0, float y1)
    {
        Kusak(T.Kaplama, a, b, y0, y1, -0.05f, 0.05f, 0.04f); (V2 p, V2 n) = _y.At((a + b) / 2); V3 x = new(n.Y, 0, -n.X), z = new(n.X, 0, n.Y); float w = b - a; int say = (int)(w * (y1 - y0) * 15f);
        for (int i = 0; i < say; i++) { float u = ((float)_r.NextDouble() - 0.5f) * (w - 0.4f), v = y0 + 0.2f + (float)_r.NextDouble() * (y1 - y0 - 0.4f); Parca.Yaprak(_r.Next(4) == 0 ? T.Cinar : T.Zeytin, new V3(p.X, v, p.Y) + x * u + z * (0.09f + 0.10f * (float)_r.NextDouble()), 0.56f, V3.Normalize(z + V3.UnitY * 0.25f), _r, 0.45f); }
    }

    // ---------------------------------------------------------------- Üst katlar
    /// <summary>Akan yatay kuşaklar: köşeleri dönen kesintisiz pencere bandı.</summary>
    void Bant(float y, int f)
    {
        const float A = 0.72f, U = 2.72f, O = -0.24f; Kusak(_duvar, 0, _y.Boy, y - (Kat - U) + (f == 0 ? 0.35f : 0f), y + A, O - 0.05f, 0.10f, 0.13f); if (f == kat - 1) Kusak(_duvar, 0, _y.Boy, y + U, y + Kat + 0.6f, O - 0.05f, 0.10f, 0.13f);
        float s = 0; while (s < _y.Boy - 0.05f)
        {
            float w = Min(_y.Boy - s, 2.9f + 2.2f * _r.Next(3)); if (_y.Boy - s - w < 1.2f) w = _y.Boy - s; int c = _r.Next(9); bool kap = Enumerable.Range(0, N).Any(k => Kapali(k) && s + w / 2 > Kenar(k).A && s + w / 2 < Kenar(k).B); Mat m = kap ? _duvar : c < 6 ? T.Pencere : c < 7 ? T.PencereAcik : T.Ahsap; K.Supur(m, _y.Alt(s, s + w), K.Kesit(0, (m == T.Ahsap ? -0.10f : O, y + A), (m == T.Ahsap ? -0.10f : O, y + U)));
            if (m == T.Ahsap) foreach (float q in new[] { s, s + w }) { (V2 p, V2 n) = _y.At(q); V3 d = new(n.X * 0.15f, 0, n.Y * 0.15f), t = new(p.X + n.X * O, y + A, p.Y + n.Y * O); if (q == s) K.Dort(T.Ahsap, t + d, new(0, U - A, 0), -d); else K.Dort(T.Ahsap, t, new(0, U - A, 0), d); }
            K.Ince = true; int b = Math.Max(1, (int)Round(w / 1.5f)); if (m != T.Ahsap && !kap) for (int i = 0; i < b; i++) Dikme(T.KoyuMetal, s + w * i / b, 0.05f, y + A, y + U, O + 0.02f); K.Ince = false; s += w;
        }
    }

    /// <summary>Boydan cam ve dalgalı balkonlar.</summary>
    void Dalga(float y, int f)
    {
        const float O = -0.16f; Kusak(_duvar, 0, _y.Boy, y - 0.32f, y + 0.10f, O - 0.05f, 0.09f, 0.10f); if (f == kat - 1) Kusak(_duvar, 0, _y.Boy, y + Kat - 0.32f, y + Kat + 0.55f, O - 0.05f, 0.09f, 0.12f);
        for (int k = 0; k < N; k++)
        {
            (float a, float b) = Kenar(k); (float ka, float kb) = _y.Kose[(k + 1) % N]; if (kb > ka) K.Supur(r[(k + 1) % N] > 1 ? T.Pencere : _duvar, _y.Alt(ka, kb), K.Kesit(0, (O, y), (O, y + Kat)));
            int n = Math.Max(1, (int)Round((b - a) / 3.5f)); float w = (b - a) / n; bool ark = arka.Contains(k); if (Kapali(k)) { Duvar(_duvar, a, b, y, y + Kat); continue; }
            for (int i = 0; i < n; i++)
            {
                float s0 = a + w * i, d = (i + f) % 2 == 0 ? 0.62f : 1.25f; Mat dolu = (i * 2 + f) % 5 == 0 ? T.Ahsap : _duvar; Kusak2(dolu, s0, s0 + d, y, O);
                K.Supur(_r.Next(4) == 0 ? T.PencereAcik : T.Pencere, _y.Alt(s0 + d, s0 + w), K.Kesit(0, (O, y), (O, y + Kat))); K.Ince = true; Dikme(T.KoyuMetal, s0 + d + (w - d) / 2, 0.05f, y, y + Kat - 0.3f, O + 0.02f); if (!ark) Dikme(T.KoyuMetal, s0 + d + 0.03f, 0.05f, y, y + Kat - 0.3f, O + 0.02f); K.Ince = false;
            }
        }
        foreach ((float a, float b, _, _) in Kos(k => balkon[k] == '1', 0.45f))
        {
            float boy = b - a, faz = f * 1.9f + ad[^1]; Func<float, float> d = t => (1.28f + 0.38f * Sin(t * boy * Tau / 9.5f + faz)) * Uc(t, boy, 1.7f); K.Sacak(T.Beyaz, _y, a, b, d, y + 0.10f, 0.26f, ustMat: T.Guverte, altMat: f % 2 == 0 ? T.Ahsap : null); K.Korkuluk(T.Cam, T.Metal, _y, a + 0.25f, b - 0.25f, t => { float g = (0.25f + t * (boy - 0.5f)) / boy; return d(g); }, y + 0.10f);
        }
    }
    void Kusak2(Mat m, float a, float b, float y, float o) => K.Supur(m, _y.Alt(a, b), K.Kesit(0.05f, (o, y), (0.0f, y), (0.0f, y + Kat - 0.3f), (o, y + Kat - 0.3f))) ;

    /// <summary>Boydan pencere ile ahşap pano; ikişer gözde yuvarlak balkon.</summary>
    void AhsapKat(float y, int f)
    {
        for (int k = 0; k < N; k++)
        {
            (float ka, float kb) = _y.Kose[(k + 1) % N]; if (kb > ka) Duvar(_duvar, ka, kb, y, y + Kat);
            (float a, float b) = Kenar(k); int n = Math.Max(1, (int)Round((b - a) / 3.9f)); float w = (b - a) / n; bool bal = balkon[k] == '1'; if (Kapali(k)) { Duvar(_duvar, a, b, y, y + Kat); continue; }
            for (int i = 0; i < n; i++)
            {
                float s = a + w * i, p0 = s + 0.45f, p1 = s + w - 0.45f, yan = (i + f) % 2 == 0 ? p0 + 0.85f : p1 - 0.85f; Duvar(_duvar, s, p0, y, y + Kat); Duvar(_duvar, p1, s + w, y, y + Kat); Duvar(_duvar, p0, p1, y, y + 0.12f); Duvar(_duvar, p0, p1, y + 2.78f, y + Kat);
                bool sol = (i + f) % 2 == 0; (float c0, float c1) = sol ? (yan, p1) : (p0, yan); (float t0, float t1) = sol ? (p0, yan) : (yan, p1); Kusak(T.Ahsap, t0, t1, y + 0.12f, y + 2.78f, -0.06f, 0.035f, 0.02f); Acik(c0, c1, y + 0.12f, y + 2.78f, 0.17f, _r.Next(4) == 0 ? T.PencereAcik : T.Pencere, 2);
            }
            if (!bal) continue; int cift = Math.Max(1, n / 2); for (int i = 0; i < cift; i++) { float o = a + (b - a) * (i + 0.5f) / cift, h = Min(3.3f, (b - a) / cift / 2 - 0.35f); Func<float, float> d = t => 1.45f * Uc(t, 2 * h, 1.35f); K.Sacak(T.Beyaz, _y, o - h, o + h, d, y + 0.10f, 0.24f, ustMat: T.Guverte, adim: 0.28f); K.Korkuluk(T.Cam, T.Metal, _y, o - h + 0.12f, o + h - 0.12f, t => d((0.12f + t * (2 * h - 0.24f)) / (2 * h)), y + 0.10f); }
        }
        Kusak(T.Beyaz, 0, _y.Boy, y - 0.13f, y + 0.05f, -0.05f, 0.07f, 0.06f);
    }

    // ---------------------------------------------------------------- Çatı
    void Cati(float y)
    {
        float dis = uslup == "ahsap" ? 0.0f : 0.09f, p = y + 0.95f; if (kat == 0 || uslup == "ahsap") Kusak(T.Beyaz, 0, _y.Boy, y - 0.13f, y + 0.05f, -0.05f, 0.07f, 0.06f);
        K.Supur(_duvar, _y.Alt(0, _y.Boy), K.Kesit(0.10f, (dis, y + (uslup == "ahsap" || kat == 0 ? 0 : 0.5f)), (dis, p), (-0.24f, p), (-0.24f, y + 0.02f))); K.Kapak(T.TasAcik, _y, y + 0.05f, true, -0.2f);
        foreach (V4 q in dam)
        {   // Çatı: güneş panelleri ya da çimli bahçe ve ince gölgelik
            float x0 = q.X, z0 = q.Y, x1 = q.Z, z1 = q.W, w = x1 - x0, d = z1 - z0, cx = (x0 + x1) / 2, cz = (z0 + z1) / 2; if (tur == "panel") { Paneller(cx, cz, w, d, y + 0.05f); continue; }
            bool en = w > d; Yol b = en ? Yol.Kutu(x0, z0, x0 + w * 0.5f, z1, 0.9f) : Yol.Kutu(x0, z0, x1, z0 + d * 0.5f, 0.9f); K.Levha(T.Kaplama, b, y + 0.05f, y + 0.42f, 0.05f, T.Cim, false); for (int i = 0; i < (int)(w * d * 0.16f); i++) { float u = (float)_r.NextDouble(), v = (float)_r.NextDouble(); Parca.Cali(new(x0 + 0.6f + (en ? w * 0.5f - 1.2f : w - 1.2f) * u, y + 0.42f, z0 + 0.6f + (en ? d - 1.2f : d * 0.5f - 1.2f) * v), 0.4f + 0.3f * (float)_r.NextDouble(), _r); }
            float gx = en ? x0 + w * 0.77f : cx, gz = en ? cz : z0 + d * 0.77f, gw = en ? w * 0.42f : w, gd = en ? d : d * 0.42f; K.Levha(T.Beyaz, Yol.Kutu(gx - gw / 2, gz - gd / 2, gx + gw / 2, gz + gd / 2, 0.7f), y + 2.75f, y + 2.93f, 0.08f); foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) K.Boru(T.Beyaz, [new(gx + sx * (gw / 2 - 0.45f), y, gz + sz * (gd / 2 - 0.45f)), new(gx + sx * (gw / 2 - 0.45f), y + 2.8f, gz + sz * (gd / 2 - 0.45f))], _ => 0.06f, 8); Paneller(gx, gz, gw - 0.5f, gd - 0.5f, y + 2.93f, 4f);
        }
    }
    public string tur = "";
    static void Paneller(float cx, float cz, float w, float d, float y, float egim = 14f)
    {
        int nx = Math.Max(1, (int)(w / 1.9f)), nz = Math.Max(1, (int)(d / (egim < 5 ? 1.35f : 1.9f))); if (w < 1 || d < 1) return;
        for (int j = 0; j < nz; j++) { float z = cz - d / 2 + d * (j + 0.5f) / nz, b = nx * 1.78f; Fr eski = K.F; K.F = K.F.In(Fr.Don(new(cx, y + (egim < 5 ? 0.12f : 0.34f), z), 0, egim)); K.Kutu(T.Metal, default, new(b + 0.06f, 0.05f, 1.2f), 0.015f); K.Dort(T.Panel, new(-b / 2, 0.031f, 0.57f), new(b, 0, 0), new(0, 0, -1.14f), 30f, default, new(nx, 1)); K.F = eski; }
    }
}
