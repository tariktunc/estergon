/// <summary>Bina dışı parçalar: ağaç, saksı, araç, tramvay, durak, büfe, lamba, pano, dalga duvarı, asker silueti. Hepsi yuvarlatılmış gerçek geometri.</summary>
static class Parca
{
    /// <summary>Tabandaki koyu gölge çizgisi (ince süs).</summary>
    static void Dip(Yol y, Yol k) { bool e = K.Ince; K.Ince = true; K.Supur(T.KoyuMetal, y, k); K.Ince = e; }
    static float R(Random r, float a, float b) => a + (b - a) * (float)r.NextDouble();
    public static void Yaprak(Mat m, V3 o, float b, V3 n, Random r, float sap = 0.6f, V3? isik = null)
    {
        V3 k = V3.Normalize(n + new V3(R(r, -1, 1), R(r, -1, 1), R(r, -1, 1)) * sap), x = V3.Normalize(V3.Cross(Abs(k.Y) > 0.9f ? V3.UnitX : V3.UnitY, k)), y = V3.Cross(k, x); float w = R(r, 0, Tau); V3 u = (x * Cos(w) + y * Sin(w)) * b, v = (y * Cos(w) - x * Sin(w)) * b, nn = isik ?? n;
        K.Izgara(m, 2, 2, (i, j) => (o + u * (i - 0.5f) + v * (j - 0.5f), nn, new(i, j)));
    }
    public static void Cali(V3 o, float b, Random r) { int n = (int)(10 + b * 18); for (int i = 0; i < n; i++) { float w = R(r, 0, Tau), t = R(r, 0.05f, 1.45f); V3 d = new(Cos(w) * Cos(t), Sin(t), Sin(w) * Cos(t)); Yaprak(T.Zeytin, o + d * b * new V3(1, 0.85f, 1) * R(r, 0.6f, 1f), 0.50f + 0.2f * b, d, r, 0.7f, V3.Normalize(d + V3.UnitY * 0.5f)); } }

    public static void Agac(string tur, V3 o, int tohum, float olcek = 1f)
    { if (K.Kus) return;
        var r = new Random(tohum); bool c = tur == "cinar"; Mat kab = c ? T.Kabuk : T.KabukKoyu, yap = c ? T.Cinar : T.Zeytin; float govde = (c ? 3.4f : 1.25f) * olcek, tac = (c ? 3.3f : 1.35f) * olcek, kal = (c ? 0.24f : 0.13f) * olcek;
        V3 G(float t) => o + new V3(Sin(t * 2.1f + tohum) * (c ? 0.12f : 0.20f) * t, t * govde, Cos(t * 1.7f + tohum) * (c ? 0.10f : 0.18f) * t) * 1f; V3 tepe = G(1);
        K.Boru(kab, [.. Enumerable.Range(0, 6).Select(i => G(i / 5f))], t => kal * (1.35f - 0.55f * Sqrt(t)), 10); int dal = c ? 6 : 4; var uc = new List<V3>();
        for (int i = 0; i < dal; i++)
        {
            float w = Tau * (i + R(r, -0.2f, 0.2f)) / dal, yat = R(r, 0.55f, 0.85f) * tac, yuk = R(r, 0.45f, 1.05f) * tac; V3 u = tepe + new V3(Cos(w) * yat, yuk, Sin(w) * yat); uc.Add(u);
            K.Boru(kab, [.. Enumerable.Range(0, 5).Select(k => { float t = k / 4f; return V3.Lerp(tepe - V3.UnitY * 0.1f, u, t) + V3.UnitY * Sin(t * PI) * -0.10f * tac; })], t => kal * 0.62f * (1 - 0.75f * t), 6);
        }
        V3 orta = tepe + V3.UnitY * tac * 0.72f; var lob = uc.Select(u => (O: V3.Lerp(orta, u, 0.62f), R: tac * R(r, 0.52f, 0.66f))).Append((O: orta + V3.UnitY * tac * 0.32f, R: tac * 0.66f)).ToArray(); int say = c ? 900 : 240; float boy = (c ? 0.86f : 0.66f) * olcek;
        for (int i = 0; i < say; i++) { var l = lob[i % lob.Length]; float a = R(r, 0, Tau), t = Asin(R(r, -0.75f, 1f)); V3 d = new(Cos(a) * Cos(t), Sin(t), Sin(a) * Cos(t)), p = l.O + d * l.R * new V3(1, 0.82f, 1) * Pow(R(r, 0.25f, 1f), 0.4f); Yaprak(yap, p, boy * R(r, 0.8f, 1.2f), d, r, 0.9f, V3.Normalize((p - orta) / tac + d * 0.5f + V3.UnitY * 0.25f)); }
    }

    /// <summary>Uçları yuvarlak saksı: gömme ışık çizgisi, çalılar ve zeytin.</summary>
    public static void Saksi(float x, float z, float w, float d, float y, float h, string? agac, int tohum, float yon = 0)
    {
        Fr e = K.F; K.F = Fr.Don(new(x, y, z), yon); float r = Min(w, d) / 2 * 0.96f; Yol p = Yol.Kutu(-w / 2, -d / 2, w / 2, d / 2, r); var g = new Random(tohum);
        Dip( p.Alt(0, p.Boy), K.Kesit(0, (-0.06f, 0), (-0.06f, 0.1f))); K.Supur(T.Siva, p.Alt(0, p.Boy), K.Kesit(0.07f, (-0.09f, 0.08f), (0, 0.08f), (0, h), (-0.20f, h), (-0.20f, h - 0.16f))); K.Kapak(T.Toprak, p, h - 0.12f, true, -0.18f); K.Ince = true; K.Supur(T.LedMavi, p.Alt(0, p.Boy), K.Kesit(0, (0.004f, 0.16f), (0.004f, 0.185f))); K.Ince = false;
        float L = Max(w, d); bool xb = w >= d; int n = Math.Max(3, (int)(L / 0.40f)); for (int i = 0; i < n; i++) { float t = ((i + 0.5f) / n - 0.5f) * (L - 0.85f), q = (i % 2 - 0.5f) * 0.40f * Min(w, d); Cali(new(xb ? t : q, h - 0.16f, xb ? q : t), 0.36f + 0.10f * (float)g.NextDouble(), g); }
        if (agac is not null) { int m = L > 3.8f ? 2 : 1; for (int i = 0; i < m; i++) { float t = m == 1 ? 0 : (i - 0.5f) * L * 0.52f; Agac(agac, new(xb ? t : 0, h - 0.15f, xb ? 0 : t), tohum * 7 + i, 1f); } }
        K.Sert("Siper", new(0, h / 2, 0), new(w, h, Max(d - (xb ? 0 : 2 * r) * 0.6f, 0.4f))); K.F = e;
    }

    public static void CinarHalka(float x, float z, float cap, float y, float h, int tohum)
    {
        float r = cap / 2; Yol p = Yol.Daire(x, z, r, 48); Dip( p, K.Kesit(0, (-0.08f, y), (-0.08f, y + 0.12f))); K.Supur(T.Siva, p, K.Kesit(0.09f, (-0.1f, y + 0.1f), (0, y + 0.1f), (0, y + h), (-0.45f, y + h), (-0.45f, y + h - 0.2f))); K.Kapak(T.Cim, p, y + h - 0.1f, true, -0.44f);
        K.Levha(T.Ahsap, Yol.Serit([.. Enumerable.Range(0, 25).Select(i => { float w = PI * 0.15f + PI * 1.2f * i / 24; return new V2(x + Cos(w) * (r + 0.28f), z + Sin(w) * (r + 0.28f)); })], 0.5f), y + 0.42f, y + 0.50f, 0.035f); foreach (float w in new[] { 0.3f, 0.7f, 1.1f }) K.Kutu(T.Siva, new(x + Cos(w * PI) * (r + 0.2f), y + 0.21f, z + Sin(w * PI) * (r + 0.2f)), new(0.5f, 0.42f, 0.3f), 0.05f, Fr.Don(default, -w * 180f + 90f));
        K.Ince = true; K.Supur(T.LedMavi, p, K.Kesit(0, (0.004f, y + 0.20f), (0.004f, y + 0.23f))); K.Ince = false; Agac("cinar", new(x, y + h - 0.15f, z), tohum, 1.12f); var g = new Random(tohum); for (int i = 0; i < 9; i++) { float w = Tau * i / 9; Cali(new(x + Cos(w) * (r - 1.05f), y + h - 0.12f, z + Sin(w) * (r - 1.05f)), 0.34f, g); }
        foreach (float w in new[] { 0f, 45f, 90f, 135f }) K.Sert("Siper", new(x, y + h / 2, z), new(cap * 0.98f, h, cap * 0.40f), Fr.Don(default, w)); K.Sert("Duvar", new(x, y + 2.5f, z), new(0.6f, 4f, 0.6f));
    }

    /// <summary>Sahildeki yay siper: iç yüzünde ahşap oturma.</summary>
    public static void Yay(V2[] eksen, float y, float h, V2 ic)
    {
        Yol s = Yol.Serit(eksen, 0.75f); Dip( s.Alt(0, s.Boy, 1.2f), K.Kesit(0, (-0.06f, y), (-0.06f, y + 0.1f))); K.Levha(T.Siva, s, y + 0.08f, y + h, 0.08f); V2 orta = eksen[eksen.Length / 2]; float yan = V2.Dot(ic - orta, Yol.Egri(eksen).N[eksen.Length / 2]) > 0 ? 1 : -1; Yol o = Yol.Egri(eksen).Kay(0); var otur = o.P.Select((q, i) => q + o.N[i] * yan * 0.62f).Skip(3).Take(eksen.Length - 6).ToArray();
        K.Levha(T.Ahsap, Yol.Serit(otur, 0.52f), y + 0.42f, y + 0.51f, 0.035f); K.Levha(T.Siva, Yol.Serit(otur, 0.30f), y, y + 0.42f, 0.03f); K.Ince = true; K.Supur(T.LedMavi, s.Alt(0, s.Boy, 1.2f), K.Kesit(0, (0.004f, y + 0.16f), (0.004f, y + 0.185f))); K.Ince = false;
        for (int i = 0; i + 4 < eksen.Length; i += 4) { V2 a = eksen[i], b = eksen[i + 4], d = b - a; K.Sert("Siper", new((a.X + b.X) / 2, y + h / 2, (a.Y + b.Y) / 2), new(0.75f, h, d.Length() + 0.1f), Fr.Don(default, Atan2(d.X, d.Y) * 180f / PI)); }
    }

    /// <summary>Orta meydandaki DALGA: kalınlığı yumuşak, tepesi dalgalanan duvar.</summary>
    public static void Dalga(V2[] eksen, float bas = 2.75f)
    {
        const float H = 0.42f; Yol s = Yol.Serit(eksen, 2 * H, 10); V2 a = eksen[0], u = V2.Normalize(eksen[^1] - a); float L = V2.Distance(eksen[^1], a); float Boy(V2 p) { float t = Math.Clamp(V2.Dot(p - a, u) / L, 0, 1); return bas + 0.18f * Sin(t * Tau * 1.0f + 0.6f) + 0.12f * Sin(t * PI); }
        int m = 7; K.Izgara(T.Beyaz, s.P.Length, 4 + m, (i, j) => { V2 p = s.P[i]; float h = Boy(p); if (j < 4) { float y = 0.12f + (h - H - 0.12f) * j / 3f; return (new(p.X, y, p.Y), new(s.N[i].X, 0, s.N[i].Y), new(s.S[i], -y)); } float w = PI / 2 * (j - 3) / m; V2 q = p - s.N[i] * H * (1 - Cos(w)); return (new(q.X, h - H + H * Sin(w), q.Y), new V3(s.N[i].X * Cos(w), Sin(w), s.N[i].Y * Cos(w)), new(s.S[i], -h)); });
        Dip( s, K.Kesit(0, (-0.06f, 0), (-0.06f, 0.14f))); K.Ince = true; K.Supur(T.LedMavi, s, K.Kesit(0, (0.005f, 0.20f), (0.005f, 0.235f))); K.Ince = false;
        // Alt bölümünde yüzeye gömülü turkuaz akış çizgileri
        foreach (float k in new[] { 0.42f, 0.58f, 0.70f }) K.Izgara(T.Turkuaz, s.P.Length, 2, (i, j) => { V2 p = s.P[i] + s.N[i] * 0.004f; float y = Boy(s.P[i]) * k * 0.9f + 0.045f * j; return (new(p.X, y, p.Y), new(s.N[i].X, 0, s.N[i].Y), new(s.S[i], y)); });
        for (int i = 0; i + 4 < eksen.Length; i += 4) { V2 p = eksen[i], b = eksen[i + 4], d = b - p; K.Sert("Duvar", new((p.X + b.X) / 2, 1.95f, (p.Y + b.Y) / 2), new(2 * H, 3.9f, d.Length() + 0.2f), Fr.Don(default, Atan2(d.X, d.Y) * 180f / PI)); }
    }

    /// <summary>Yuvarlak büfe: tezgâh, cam kuşak, geniş yumuşak çatı.</summary>
    public static void Bufe(float x, float z, float cap, float y, Mat renk, int yazi)
    { if (K.Kus) { K.Donel(T.Beyaz, new(x, y, z), 0.05f, 48, (cap / 2 - 0.02f, 0), (cap / 2, 0.1f), (cap / 2, 2.6f), (cap / 2 - 0.3f, 2.62f)); K.Kapak(renk == T.Beyaz ? T.SeritTuruncu : renk, Yol.Daire(x, z, cap / 2 - 0.28f, 48), y + 2.62f); return; }
        float r = cap / 2, sac = Min(0.75f, r * 0.36f + 0.03f); V3 o = new(x, y, z); K.Donel(T.Siva, o, 0.08f, 40, (r - 0.1f, 0), (r - 0.1f, 0.12f), (r, 0.12f), (r, 1.05f), (r - 0.02f, 1.05f)); K.Donel(T.Ahsap, o, 0.04f, 40, (r - 0.1f, 1.02f), (r + 0.20f, 1.02f), (r + 0.20f, 1.10f), (r - 0.1f, 1.10f)); K.Donel(T.Pencere, o, 0, 40, (r - 0.12f, 1.05f), (r - 0.12f, 2.45f));
        K.Donel(renk, o, 0.05f, 40, (r - 0.12f, 2.42f), (r + 0.02f, 2.42f), (r + 0.02f, 2.82f), (r - 0.12f, 2.82f)); K.Donel(T.Beyaz, o, 0.10f, 48, (r - 0.2f, 2.80f), (r + sac, 2.80f), (r + sac, 3.02f), (0.01f, 3.10f)); K.Ince = true; K.Donel(T.Led, o, 0, 40, (r + 0.32f, 2.793f), (r + 0.40f, 2.793f)); int n = 12; for (int i = 0; i < n; i++) { float w = Tau * i / n; K.Kutu(T.KoyuMetal, o + new V3(Cos(w) * (r - 0.1f), 1.75f, Sin(w) * (r - 0.1f)), new(0.07f, 1.4f, 0.07f), 0.02f, Fr.Don(default, -w * 180 / PI)); }
        for (int k = 0; k < 3; k++) { float w0 = Tau * k / 3 + 0.4f, aci = 1.7f / r; float u0 = (yazi % 2) * 0.5f, v0 = (yazi / 2) / 8f; K.Izgara(T.TabelaBeyaz, 9, 2, (i, j) => { float w = w0 - aci * (i / 8f - 0.5f); V3 v = new(Cos(w), 0, Sin(w)); return (o + v * (r + 0.03f) + V3.UnitY * (2.42f + 0.42f * j), v, new(u0 + 0.05f + 0.40f * i / 8f, v0 + 0.125f * (1 - j))); }); } K.Ince = false;
        foreach (float w in new[] { 0f, 45f, 90f, 135f }) K.Sert("Duvar", o + new V3(0, 1.5f, 0), new(cap, 3f, cap * 0.41f), Fr.Don(default, w));
    }

    public static void Ekran(float x, float z, float en, float y, float h, float yon = 90)
    {
        Fr e = K.F; K.F = Fr.Don(new(x, y, z), yon); Yol p = Yol.Kutu(-en / 2, -0.26f, en / 2, 0.26f, 0.25f); K.Levha(T.Siva, p, 0, h, 0.10f, null, false); foreach (float s in new[] { 1f, -1f }) { Fr q = K.F; K.F = K.F.In(Fr.Don(default, s > 0 ? 0 : 180)); K.Kutu(T.Ahsap, new(-en * 0.24f, h * 0.5f, 0.26f), new(en * 0.44f, h - 0.5f, 0.06f), 0.025f); K.Kutu(T.KoyuMetal, new(en * 0.24f, h * 0.53f, 0.26f), new(1.9f, 1.9f, 0.08f), 0.03f); K.Dort(T.Yon, new(en * 0.24f - 0.9f, h * 0.53f - 0.9f, 0.304f), new(1.8f, 0, 0), new(0, 1.8f, 0), 9, new(0.5f, 1f), new(1f, 0.5f)); K.F = q; }
        K.Ince = true; K.Supur(T.LedMavi, p.Alt(0, p.Boy), K.Kesit(0, (0.004f, 0.15f), (0.004f, 0.18f))); K.Ince = false; K.Sert("Duvar", new(0, h / 2, 0), new(en, h, 0.52f)); K.F = e;
    }
    /// <summary>Bölge levhası: ince yuvarlak direkte iki yüzlü A, B ya da C.</summary>
    public static void Levha(float x, float z, float y, int harf, float yon) { Fr e = K.F; K.F = Fr.Don(new(x, y, z), yon); K.Kutu(T.Beyaz, new(0, 1.55f, 0), new(0.95f, 3.1f, 0.22f), 0.09f, null, 2); foreach (int s in new[] { 0, 180 }) { Fr q = K.F; K.F = K.F.In(Fr.Don(default, s)); K.Dort(T.Yon, new(-0.40f, 2.05f, 0.114f), new(0.8f, 0, 0), new(0, 0.8f, 0), 9, new((harf % 2) * 0.5f, (harf / 2) * 0.5f + 0.5f), new((harf % 2) * 0.5f + 0.5f, (harf / 2) * 0.5f)); K.F = q; } K.Sert("Duvar", new(0, 1.55f, 0), new(0.95f, 3.1f, 0.22f)); K.F = e; }

    public static void Tramvay(float x, float z, float w, float boy, float h)
    {
        Yol p = Yol.Kutu(x - w / 2, z - boy / 2, x + w / 2, z + boy / 2, 1.05f); var q = p.Alt(0, p.Boy, 1.2f); K.Supur(T.KoyuMetal, q, K.Kesit(0.05f, (-0.25f, 0.12f), (-0.06f, 0.12f), (-0.03f, 0.45f))); K.Supur(T.Beyaz, q, K.Kesit(0.10f, (-0.10f, 0.42f), (0, 0.42f), (0, 0.98f))); K.Supur(T.Turkuaz, q, K.Kesit(0, (0, 0.98f), (0, 1.16f))); K.Supur(T.Beyaz, q, K.Kesit(0, (0, 1.16f), (0, 1.24f)));
        K.Supur(T.AracCam, q, K.Kesit(0, (-0.002f, 1.24f), (-0.012f, 2.62f))); K.Supur(T.Beyaz, q, K.Kesit(0.34f, (0, 2.60f), (0, 3.12f), (-0.62f, 3.22f))); K.Kapak(T.Beyaz, p, 3.22f, true, -0.62f); K.Levha(T.Metal, Yol.Kutu(x - 0.6f, z - boy * 0.38f, x + 0.6f, z + boy * 0.38f, 0.4f), 3.20f, h, 0.09f, T.Panel, false); K.Ince = true;
        foreach (float s in new[] { -1f, 1f }) { foreach (float t in new[] { -0.33f, -0.02f, 0.30f }) { float zz = z + boy * t; foreach (float k in new[] { -0.72f, 0f, 0.72f }) K.Kutu(k == 0 ? T.Siyah : T.Beyaz, new(x + s * (w / 2 + 0.004f), 1.55f, zz + k), new(0.02f, 2.15f, k == 0 ? 0.03f : 0.07f), 0.008f); K.Kutu(T.LedMavi, new(x + s * (w / 2 + 0.006f), 2.68f, zz), new(0.02f, 0.05f, 1.4f), 0.008f); } }
        foreach (float s in new[] { -1f, 1f }) { foreach (float k in new[] { -0.62f, 0.62f }) K.Kutu(s < 0 ? T.Led : T.LedKirmizi, new(x + k, 0.80f, z + s * (boy / 2 - 0.045f)), new(0.42f, 0.09f, 0.10f), 0.04f); float w0 = (12 % 2) * 0.5f, v0 = 6 / 8f; K.Dort(T.Tabela, new(x - s * 0.62f, 2.66f, z + s * (boy / 2 + 0.004f)), new(s * 1.24f, 0, 0), new(0, 0.31f, 0), 9, new(w0, v0 + 0.125f), new(w0 + 0.5f, v0)); }
        K.Ince = false; K.Sert("Duvar", new(x, 1.7f, z), new(w, 3.4f, boy - 1.2f)); K.Sert("Duvar", new(x, 1.7f, z), new(w - 1.2f, 3.4f, boy));
    }

    public static void Durak(float x, float z, float w, float boy)
    {   // Kavisli çatı, arkada cam, ahşap sıra
        K.Levha(T.TasAcik, Yol.Kutu(x - 1.75f, z - boy / 2 - 0.6f, x + 0.75f, z + boy / 2 + 0.6f, 0.7f), 0, 0.14f, 0.03f, null, false); int n = 13; float g = 2.7f; V2 A(int i) { float t = i / (n - 1f); return new(x + 0.35f - g * t, 2.72f + 0.42f * Sin(t * PI * 0.62f)); }
        float yb = z + boy / 2, ya = z - boy / 2; V3 N(int i) { V2 d = V2.Normalize(A(Math.Min(n - 1, i + 1)) - A(Math.Max(0, i - 1))); return new(d.Y, -d.X, 0); }
        foreach (float s in new[] { 1f, -1f }) K.Izgara(s > 0 ? T.Beyaz : T.Ahsap, n, 5, (i, j) => { V2 p = A(i); V3 v = N(i) * -s; return (new V3(p.X, p.Y, ya + (yb - ya) * j / 4f) + (s > 0 ? -N(i) * 0.14f : default), v * (s > 0 ? 1 : 1), new(j * boy / 4, i * 0.22f)); });
        foreach (float zz in new[] { ya, yb }) K.Boru(T.Beyaz, [.. Enumerable.Range(0, n).Select(i => { V2 p = A(i); return new V3(p.X, p.Y, zz) - N(i) * 0.07f; })], _ => 0.075f, 8); foreach (int i in new[] { 0, n - 1 }) { V2 p = A(i); V3 q = -N(i) * 0.07f; K.Boru(T.Beyaz, [new V3(p.X, p.Y, ya) + q, new V3(p.X, p.Y, yb) + q], _ => 0.075f, 8); }
        K.Dort(T.Panel, new V3(A(3).X, A(3).Y + 0.19f, yb - 0.5f), new(0, 0, -(boy - 1f)), new(A(9).X - A(3).X, A(9).Y - A(3).Y + 0.03f, 0), 30, default, new(5, 1));
        foreach (float t in new[] { -0.36f, 0.36f }) K.Boru(T.Beyaz, [new(x + 0.05f, 0.1f, z + boy * t), new(x + 0.05f, 2.0f, z + boy * t), new(x - 0.15f, 2.72f, z + boy * t)], _ => 0.075f, 10); K.Dort(T.Cam, new(x + 0.05f, 0.35f, z - boy * 0.36f + 0.1f), new(0, 0, boy * 0.72f - 0.2f), new(0, 2.05f, 0)); K.Levha(T.Ahsap, Yol.Kutu(x - 0.62f, z - 2.4f, x - 0.14f, z + 2.4f, 0.2f), 0.52f, 0.60f, 0.03f); foreach (float t in new[] { -1.6f, 1.6f }) K.Kutu(T.Siva, new(x - 0.38f, 0.32f, z + t), new(0.3f, 0.4f, 0.36f), 0.05f);
        K.Ince = true; K.Kutu(T.Led, new(x - 0.9f, 3.02f, z), new(0.05f, 0.03f, boy - 1.2f), 0.01f); K.Ince = false; K.Sert("Duvar", new(x + 0.05f, 1.3f, z), new(0.14f, 2.6f, boy * 0.74f)); K.Sert("Siper", new(x - 0.38f, 0.3f, z), new(0.5f, 0.6f, 4.8f)); K.Sert("Zemin", new(x - 0.5f, 0.07f, z), new(2.5f, 0.14f, boy + 1.2f));
    }

    /// <summary>Elektrikli araç: tek parça akan gövde, cam kabin, ışık şeridi.</summary>
    public static void Araba(float x, float z, float yon, float y, int renk)
    {
        Fr e = K.F; K.F = Fr.Don(new(x, y, z), yon); Mat m = new[] { T.Beyaz, T.Turkuaz, T.Lacivert, T.Metal }[renk % 4]; const float W = 1.98f, L = 4.6f; Yol p = Yol.Kutu(-W / 2, -L / 2, W / 2, L / 2, 0.78f), q = p.Alt(0, p.Boy, 0.35f);
        // Gövde: yükseklik uzunluk boyunca akar (burun alçak, arka yüksek)
        float Omuz(float zz) { float t = zz / (L / 2); return 0.90f + 0.07f * t - 0.16f * Pow(Max(0, -t), 3) - 0.04f * Pow(Max(0, t), 4); }
        var kes = K.Kesit(0.16f, (-0.12f, 0.22f), (-0.02f, 0.24f), (0f, 0.55f), (-0.03f, 0.86f), (-0.34f, 1.0f)); K.Izgara(m, q.P.Length, kes.P.Length, (i, j) => { V2 a = q.P[i] + q.N[i] * kes.P[j].X; float k = Omuz(a.Y) / 0.95f, yy = kes.P[j].Y < 0.5f ? kes.P[j].Y : 0.5f + (kes.P[j].Y - 0.5f) * (Omuz(a.Y) - 0.45f) / 0.5f; _ = k; V2 n = q.N[i] * kes.N[j].X; return (new(a.X, yy, a.Y), new(n.X, kes.N[j].Y, n.Y), new(q.S[i], yy)); });
        Yol ic = p.Kay(-0.34f); K.Izgara(m, q.P.Length, 2, (i, j) => { V2 a = q.P[i] - q.N[i] * 0.34f; if (j == 1) a = new(0, a.Y * 0.92f); float yy = 0.5f + 0.5f * (Omuz(a.Y) - 0.45f) / 0.5f; return (new(a.X, yy + 0.02f * j, a.Y), new(a.X * 0.06f, 1, a.Y < -1.2f ? -0.12f : 0), new(a.X, a.Y)); }); _ = ic;
        // Kabin: öne ve arkaya yatık cam kubbe
        Yol c = Yol.Kutu(-0.86f, -1.38f, 0.86f, 2.0f, 0.62f), cq = c.Alt(0, c.Boy, 0.35f); float On(V2 a) => a.Y < 0 ? 1.55f : a.Y > 1.3f ? 1.15f : 0.62f; var kk = K.Kesit(0.22f, (0, 0.86f), (-0.16f, 1.18f), (-0.36f, 1.47f), (-0.62f, 1.52f)); V3 KP(int i, int j) { V2 a = cq.P[i], n = cq.N[i]; float o = kk.P[j].X, f = 1 + Abs(n.Y) * (On(a) - 0.62f); return new(a.X + n.X * o, kk.P[j].Y, a.Y + n.Y * o * f); }
        int cam = 0; while (cam < kk.P.Length - 1 && kk.P[cam].Y < 1.40f) cam++; K.Izgara(T.AracCam, cq.P.Length, cam + 1, (i, j) => (KP(i, j), new(cq.N[i].X * kk.N[j].X, kk.N[j].Y + Abs(cq.N[i].Y) * 0.35f, cq.N[i].Y * kk.N[j].X), new(cq.S[i], j))); K.Izgara(m, cq.P.Length, kk.P.Length - cam, (i, j) => (KP(i, j + cam), new(cq.N[i].X * kk.N[j + cam].X, kk.N[j + cam].Y, cq.N[i].Y * kk.N[j + cam].X), new(cq.S[i], j)));
        K.Izgara(m, cq.P.Length, 2, (i, j) => { V3 a = KP(i, kk.P.Length - 1); if (j == 1) a = new(0, a.Y + 0.02f, a.Z * 0.8f); return (a, new(a.X * 0.05f, 1, 0), new(a.X, a.Z)); });
        foreach (float sx in new[] { -1f, 1f }) foreach (float zz in new[] { -1.42f, 1.42f }) { Fr t = K.F; K.F = K.F.In(new Fr(new(0, 0, 1), new(1, 0, 0), new(0, 1, 0), new(sx * 0.80f, 0.36f, zz))); K.Donel(T.Siyah, new(0, -0.17f, 0), 0.05f, 24, (0.02f, 0), (0.36f, 0), (0.36f, 0.36f), (0.02f, 0.36f)); K.Donel(T.Metal, new(0, sx > 0 ? 0.185f : -0.185f, 0), 0, 20, sx > 0 ? [(0.25f, 0.008f), (0.02f, 0.014f)] : [(0.02f, -0.014f), (0.25f, -0.008f)]); K.Donel(T.Siyah, new(0, sx > 0 ? 0.176f : -0.176f, 0), 0, 24, sx > 0 ? [(0.44f, 0.0f), (0.3f, 0.004f)] : [(0.3f, -0.004f), (0.44f, 0.0f)]); K.F = t; }
        K.Ince = true; K.Kutu(T.Led, new(0, 0.70f, -L / 2 + 0.03f), new(1.15f, 0.045f, 0.10f), 0.02f); K.Kutu(T.LedKirmizi, new(0, 0.82f, L / 2 - 0.03f), new(1.15f, 0.045f, 0.10f), 0.02f); K.Ince = false; K.Sert("Siper", new(0, 0.5f, 0), new(W, 1f, L)); K.Sert("Siper", new(0, 1.2f, 0.3f), new(1.5f, 0.6f, 2.7f)); K.F = e;
    }
    public static void Sarj(float x, float z, float y, float yon) { Fr e = K.F; K.F = Fr.Don(new(x, y, z), yon); K.Kutu(T.Beyaz, new(0, 0.75f, 0), new(0.36f, 1.5f, 0.24f), 0.10f, null, 2); K.Ince = true; K.Kutu(T.Siyah, new(0, 1.18f, 0.115f), new(0.22f, 0.26f, 0.03f), 0.012f); K.Kutu(T.LedMavi, new(0, 0.92f, 0.118f), new(0.22f, 0.03f, 0.02f), 0.008f); K.Ince = false; K.F = e; }

    public static void Lamba(float x, float z, float y, float yon) { if (K.Kus) { K.Sert("Direk", new(x, y + 2.5f, z), new(0.16f, 5f, 0.16f)); return; } Fr e = K.F; K.F = Fr.Don(new(x, y, z), yon); K.Boru(T.Beyaz, [new(0, 0, 0), new(0, 2.5f, 0), new(0, 4.4f, 0.03f), new(0, 5.3f, 0.22f), new(0, 5.7f, 0.7f), new(0, 5.78f, 1.5f)], t => 0.075f - 0.03f * t, 10); K.Kutu(T.Beyaz, new(0, 5.78f, 1.55f), new(0.26f, 0.07f, 0.95f), 0.03f); K.Ince = true; K.Kutu(T.Led, new(0, 5.742f, 1.6f), new(0.16f, 0.02f, 0.75f), 0.008f); K.Ince = false; K.Sert("Direk", new(0, 2.5f, 0), new(0.16f, 5f, 0.16f)); K.F = e; }
    public static void Semsiye(float x, float z, float y, Mat m) { if (K.Kus) return; V3 o = new(x, y, z); K.Boru(T.Beyaz, [o, o + new V3(0, 2.75f, 0)], _ => 0.032f, 8); K.Donel(m, o, 0.10f, 28, (1.45f, 2.38f), (1.47f, 2.46f), (0.8f, 2.66f), (0.01f, 2.82f)); K.Donel(T.Beyaz, o, 0, 28, (0.01f, 2.74f), (0.8f, 2.60f), (1.44f, 2.39f)); K.Donel(T.Beyaz, o, 0.02f, 28, (0.01f, 0.71f), (0.48f, 0.71f), (0.48f, 0.75f), (0.01f, 0.75f)); foreach (float w in new[] { 0.4f, 2.5f, 4.6f }) { V3 q = o + new V3(Cos(w) * 0.85f, 0, Sin(w) * 0.85f); Fr e = K.F; K.F = Fr.Don(q, -w * 180 / PI + 90); K.Kutu(T.Ahsap, new(0, 0.45f, 0), new(0.44f, 0.05f, 0.42f), 0.02f); K.Kutu(T.Ahsap, new(0, 0.70f, 0.20f), new(0.42f, 0.28f, 0.04f), 0.018f); foreach (float a in new[] { -0.17f, 0.17f }) foreach (float b in new[] { -0.16f, 0.17f }) K.Boru(T.KoyuMetal, [new(a, 0, b), new(a, 0.45f, b)], _ => 0.014f, 5); K.F = e; } }
    public static void Sira(float x, float z, float y, float yon, float boy = 2.6f) { Fr e = K.F; K.F = Fr.Don(new(x, y, z), yon); K.Levha(T.Ahsap, Yol.Kutu(-boy / 2, -0.26f, boy / 2, 0.26f, 0.22f), 0.42f, 0.50f, 0.035f); foreach (float s in new[] { -1f, 1f }) K.Kutu(T.Siva, new(s * boy * 0.33f, 0.21f, 0), new(0.36f, 0.42f, 0.38f), 0.06f); K.Sert("Siper", new(0, 0.25f, 0), new(boy, 0.5f, 0.5f)); K.F = e; }
    /// <summary>Uçları uzun, sivri burunlu küçük elektrikli tekne.</summary>
    public static void Tekne(float x, float z, float y, float yon, float b)
    {
        Fr e = K.F; K.F = Fr.Don(new(x, y, z), yon); Yol p = Yol.Yuvarla([new(-1.3f * b, 3.6f * b), new(-1.45f * b, 0), new(0, -4.2f * b), new(1.45f * b, 0), new(1.3f * b, 3.6f * b)], [0.5f * b, 6f, 0.5f * b, 6f, 0.5f * b], true); K.Supur(T.Beyaz, p.Alt(0, p.Boy, 1f), K.Kesit(0.08f, (-0.6f * b, -0.4f), (0, 0.75f * b), (-0.16f, 0.78f * b), (-0.18f, 0.5f * b))); K.Kapak(T.Guverte, p, 0.52f * b, true, -0.17f); K.Supur(T.Lacivert, p.Alt(0, p.Boy, 1f), K.Kesit(0, (-0.13f * b, 0.5f * b), (-0.05f * b, 0.63f * b)).Kay(0.012f));
        Yol c = Yol.Kutu(-0.85f * b, -1.1f * b, 0.85f * b, 1.7f * b, 0.55f * b); K.Supur(T.Beyaz, c.Alt(0, c.Boy, 1f), K.Kesit(0, (0, 0.5f * b), (0, 0.95f * b))); K.Supur(T.AracCam, c.Alt(0, c.Boy, 1f), K.Kesit(0, (0, 0.95f * b), (-0.14f * b, 1.6f * b))); K.Levha(T.Beyaz, c.Kay(0.05f * b), 1.58f * b, 1.74f * b, 0.07f * b); K.F = e;
    }

    // ------------------------------------------------------------------ Yeni yerleşimin parçaları
    /// <summary>Duvara boyanmış harf ya da ok (0 A, 1 B, 2 ok, 3 halka).</summary>
    public static void Harf(Mat m, V3 o, V3 n, float b, int goz, bool ters = false)
    {
        if (K.Kus) return; V3 x = new(n.Z, 0, -n.X); o += n * 0.012f; float u0 = (goz % 2) * 0.5f, v0 = (goz / 2) * 0.5f, u1 = u0 + 0.5f; if (ters) (u0, u1) = (u1, u0); K.Dort(m, o - x * b / 2 - V3.UnitY * b / 2, x * b, V3.UnitY * b, 9f, new(u0, v0 + 0.5f), new(u1, v0));
    }
    /// <summary>Orta meydanın dalga duvarı: hafif S çizen beyaz gövde, üstünde ince ahşap altlı gölgelik kanadı.</summary>
    public static void DalgaDuvar(float x, float z, float boy, float yon, float y, float h)
    {
        Fr e = K.F; K.F = Fr.Don(new(x, y, z), yon); V2[] ek = [.. Enumerable.Range(0, 25).Select(i => { float t = i / 24f * 2 - 1; return new V2(t * (boy / 2 - 0.35f), 0.30f * Sin(t * PI)); })]; Dalga(ek, h - 0.55f);
        if (K.Kus) { K.F = e; return; }
        // Kanat: duvarın üstünden iki yana taşan yumuşak saçak
        Yol k = Yol.Serit([.. ek.Skip(1).Take(23)], 2.5f, 10); K.Levha(T.Beyaz, k, h + 0.02f, h + 0.24f, 0.10f, T.Beyaz, false); K.Kapak(T.Ahsap, k, h + 0.02f, false, -0.02f); foreach (int i in new[] { 4, 12, 20 }) K.Boru(T.Beyaz, [new(ek[i].X, h - 0.9f, ek[i].Y), new(ek[i].X, h + 0.1f, ek[i].Y)], _ => 0.09f, 10);
        K.Ince = true; K.Izgara(T.Led, 23, 2, (i, j) => { V2 q = ek[i + 1]; return (new(q.X, h + 0.015f, q.Y + 0.75f + 0.05f * j), -V3.UnitY, new(i, j)); }); K.Izgara(T.Led, 23, 2, (i, j) => { V2 q = ek[i + 1]; return (new(q.X, h + 0.015f, q.Y - 0.75f - 0.05f * j), -V3.UnitY, new(i, j)); }); K.Ince = false; K.F = e;
    }
    /// <summary>Bilgi kulesi: yuvarlak gövde, cam kuşak, dönen ekran ve ışık halkaları.</summary>
    public static void Kule(float x, float z, float r, float y)
    {
        V3 o = new(x, y, z); K.Donel(T.KoyuMetal, o, 0, 40, (r - 0.06f, 0), (r - 0.06f, 0.12f)); K.Donel(T.Siva, o, 0.06f, 40, (r - 0.1f, 0.10f), (r, 0.10f), (r, 1.0f), (r - 0.1f, 1.0f)); K.Donel(T.Ahsap, o, 0.03f, 40, (r - 0.08f, 1.0f), (r - 0.04f, 1.0f), (r - 0.04f, 2.75f), (r - 0.08f, 2.75f)); K.Donel(T.Beyaz, o, 0.10f, 40, (r - 0.1f, 2.72f), (r + 0.28f, 2.72f), (r + 0.28f, 2.96f), (r - 0.1f, 2.96f)); K.Donel(T.Lacivert, o, 0, 40, (r - 0.05f, 2.96f), (r - 0.05f, 4.62f)); K.Donel(T.Beyaz, o, 0.12f, 40, (r - 0.1f, 4.60f), (r + 0.12f, 4.60f), (r + 0.12f, 4.92f), (0.01f, 5.02f));
        K.Ince = true; K.Donel(T.LedMavi, o, 0, 40, (r + 0.004f, 0.20f), (r + 0.004f, 0.23f)); K.Donel(T.Led, o, 0, 40, (r + 0.02f, 2.715f), (r + 0.12f, 2.715f)); K.Donel(T.LedMavi, o, 0, 40, (r - 0.03f, 3.0f), (r - 0.03f, 3.05f));
        for (int k = 0; k < 4; k++) { float w0 = PI / 2 * k + 0.5f, aci = 1.25f / r; int g = k % 2; float u0 = g * 0.5f; K.Izgara(T.IsaretBeyaz, 9, 2, (i, j) => { float w = w0 - aci * (i / 8f - 0.5f); V3 v = new(Cos(w), 0, Sin(w)); return (o + v * (r - 0.035f) + V3.UnitY * (3.2f + 1.25f * j), v, new(u0 + 0.5f * i / 8f, 0.5f * (1 - j))); }); } K.Ince = false;
        foreach (float w in new[] { 0f, 45f, 90f, 135f }) K.Sert("Duvar", o + new V3(0, 2.5f, 0), new(2 * r, 5f, 2 * r * 0.41f), Fr.Don(default, w));
    }
    /// <summary>A bölgesinin yelkeni: beyaz kanat duvar, iki yüzünde büyük harf, bir yanında gerili gölgelik ve oturma.</summary>
    public static void Yelken(float x, float z, float boy, float yon, float y)
    {
        Fr e = K.F; K.F = Fr.Don(new(x, y, z), yon); Yol p = Yol.Kutu(-boy / 2, -0.35f, boy / 2, 0.35f, 0.34f); Dip(p, K.Kesit(0, (-0.05f, 0), (-0.05f, 0.12f))); int m = 6; float H(float u) => 3.75f + 0.55f * Sin((u / boy + 0.5f) * PI * 0.9f + 0.15f); Yol q = p.Alt(0, p.Boy, 0.5f);
        K.Izgara(T.Siva, q.P.Length, 4 + m, (i, j) => { V2 a = q.P[i], n = q.N[i]; float h = H(a.X); if (j < 4) return (new(a.X, 0.10f + (h - 0.40f) * j / 3f, a.Y), new(n.X, 0, n.Y), new(q.S[i], -(h - 0.3f) * j / 3f)); float w = PI / 2 * (j - 3) / m; V2 b = a - n * 0.30f * (1 - Cos(w)); return (new(b.X, h - 0.30f + 0.30f * Sin(w), b.Y), new V3(n.X * Cos(w), Sin(w), n.Y * Cos(w)), new(q.S[i], -h)); });
        K.Izgara(T.Siva, 15, 2, (i, j) => { float u = -boy / 2 + 0.3f + (boy - 0.6f) * i / 14f; return (new(u, H(u) - 0.001f, j * 0.12f - 0.06f), V3.UnitY, new(u, j)); }); foreach (int s in new[] { 1, -1 }) { Harf(T.IsaretA, new(1.6f * s, 2.15f, 0.352f * s), new(0, 0, s), 2.4f, 0); K.Kutu(T.SeritMavi, new(1.6f * s, 0.62f, 0.352f * s), new(2.6f, 0.10f, 0.02f), 0.008f); }
        // Gölgelik yelkeni: üç noktadan gerilmiş ince kumaş
        if (K.Kus) { K.F = e; return; }
        V3 a0 = new(-boy / 2 + 0.6f, 3.65f, 0.2f), a1 = new(boy / 2 - 0.5f, 3.75f, 0.2f), c0 = new(-0.9f, 3.05f, 3.0f); foreach (float d in new[] { 0f, 0.03f }) K.Izgara(T.Beyaz, 11, 9, (i, j) => { float u = i / 10f, v = j / 8f; V3 a = V3.Lerp(a0, a1, u), s = V3.Lerp(a, c0 + new V3((u - 0.5f) * 2.2f, 0, 0), v); s.Y -= 0.30f * Sin(PI * v) * (0.4f + 0.6f * Sin(PI * u)) - d; return (s, d > 0 ? V3.UnitY : -V3.UnitY, new(u * 5, v * 3)); });
        K.Boru(T.Metal, [new(c0.X, 0, c0.Z + 0.12f), new(c0.X, 3.1f, c0.Z + 0.06f)], _ => 0.05f, 10); K.Sert("Direk", new(c0.X, 1.5f, c0.Z + 0.1f), new(0.12f, 3f, 0.12f)); K.Levha(T.Ahsap, Yol.Kutu(0.2f, 0.36f, 3.0f, 0.86f, 0.05f, 0.05f, 0.22f, 0.22f), 0.42f, 0.50f, 0.03f); K.Kutu(T.Siva, new(1.6f, 0.21f, 0.56f), new(2.2f, 0.42f, 0.3f), 0.05f); K.Sert("Siper", new(1.6f, 0.25f, 0.6f), new(2.8f, 0.5f, 0.5f)); K.Sert("Duvar", new(0, 2.05f, 0), new(boy - 0.1f, 4.1f, 0.7f)); K.F = e;
    }
    /// <summary>Akıllı kargo dolabı: gözlü yumuşak kutu, üstünde bitkiler.</summary>
    public static void Dolap(float x, float z, float w, float d, float h, float y, float yon, Mat renk)
    {
        Fr e = K.F; K.F = Fr.Don(new(x, y, z), yon); Yol p = Yol.Kutu(-w / 2, -d / 2, w / 2, d / 2, 0.22f); Dip(p, K.Kesit(0, (-0.06f, 0), (-0.06f, 0.12f))); K.Supur(T.Beyaz, p, K.Kesit(0.05f, (-0.08f, 0.10f), (0, 0.10f), (0, h - 0.42f))); K.Supur(renk, p, K.Kesit(0.05f, (0, h - 0.42f), (0.02f, h - 0.42f), (0.02f, h), (-0.25f, h), (-0.25f, h - 0.12f))); K.Kapak(T.Toprak, p, h - 0.1f, true, -0.24f); var g = new Random((int)(x * 10 + z)); for (int i = 0; i < 9; i++) Cali(new((i % 3 - 1) * w * 0.27f, h - 0.14f, (i / 3 - 1) * d * 0.27f), 0.42f, g);
        K.Ince = true; K.Supur(T.LedMavi, p, K.Kesit(0, (0.004f, h - 0.47f), (0.004f, h - 0.445f))); foreach (int k in new[] { 0, 90, 180, 270 }) { Fr q = K.F; K.F = K.F.In(Fr.Don(default, k)); float ge = (k % 180 == 0 ? w : d) - 0.56f, o = (k % 180 == 0 ? d : w) / 2; int n = 4; for (int i = 0; i < n; i++) for (int j = 0; j < 4; j++) { float hh = (h - 0.72f) / 4; bool ek = k == 0 && i == 1 && j == 2; K.Kutu(ek ? T.Siyah : (i * 3 + j * 5 + k / 90) % 7 == 0 ? renk : T.Kaplama, new(-ge / 2 + ge * (i + 0.5f) / n, 0.20f + hh * (j + 0.5f), o + 0.008f), new(ge / n - 0.035f, hh - 0.035f, 0.03f), 0.01f); } K.F = q; } K.Ince = false;
        K.Sert("Duvar", new(0, h / 2, 0), new(w - 0.06f, h, d - 0.06f)); K.F = e;
    }
    /// <summary>Ağaçlı set: alçak saksı içinde sık çit, istenirse ağaç.</summary>
    public static void Cit(float x, float z, float w, float d, float h, float y, float yon, int agac, int tohum)
    {
        Fr e = K.F; K.F = Fr.Don(new(x, y, z), yon); float s = 0.62f; Yol p = Yol.Kutu(-w / 2, -d / 2, w / 2, d / 2, Min(0.32f, d * 0.4f)); Dip(p, K.Kesit(0, (-0.05f, 0), (-0.05f, 0.1f))); K.Supur(T.Siva, p, K.Kesit(0.05f, (-0.07f, 0.08f), (0, 0.08f), (0, s), (-0.13f, s), (-0.13f, s - 0.1f))); K.Kapak(T.Toprak, p, s - 0.06f, true, -0.12f); K.Ince = true; K.Supur(T.LedMavi, p, K.Kesit(0, (0.004f, 0.15f), (0.004f, 0.175f))); K.Ince = false;
        var g = new Random(tohum); float iw = w - 0.42f, id = Max(0.3f, d - 0.5f), ih = h - s - 0.12f; K.Levha(T.CaliIc, Yol.Kutu(-iw / 2 + 0.05f, -id / 2 + 0.05f, iw / 2 - 0.05f, id / 2 - 0.05f, 0.12f), s - 0.05f, s + ih - 0.08f, 0.1f, null, false);
        void Yuz(V3 o, V3 u, V3 v, V3 n) { int say = (int)(u.Length() * v.Length() * 17f) + 2; for (int i = 0; i < say; i++) { float a = (float)g.NextDouble() - 0.5f, b = (float)g.NextDouble() - 0.5f; Yaprak(g.Next(6) == 0 ? T.Zeytin : T.Cinar, o + u * a + v * b + n * R(g, -0.02f, 0.07f), R(g, 0.36f, 0.50f), n, g, 0.38f, V3.Normalize(n + V3.UnitY * 0.35f)); } }
        float my = s + ih / 2; foreach (float q in new[] { 1f, -1f }) { Yuz(new(0, my, q * id / 2), new(iw, 0, 0), new(0, ih, 0), new(0, 0, q)); Yuz(new(q * iw / 2, my, 0), new(0, 0, id), new(0, ih, 0), new(q, 0, 0)); } Yuz(new(0, s + ih, 0), new(iw, 0, 0), new(0, 0, id), V3.UnitY);
        for (int i = 0; i < agac; i++) Agac("cinar", new(agac == 1 ? 0 : (i - 0.5f) * w * 0.56f, s - 0.05f, 0), tohum + i, 0.80f); K.Sert("Duvar", new(0, h / 2, 0), new(w, h, d)); K.F = e;
    }
    /// <summary>Çevresi ızgaralı ağaç yuvası.</summary>
    public static void AgacYuva(float x, float z, float y, int tohum) { V3 o = new(x, y, z); K.Donel(T.Siva, o, 0.05f, 32, (0.86f, 0), (0.86f, 0.36f), (0.62f, 0.36f), (0.62f, 0.26f)); K.Kapak(T.Toprak, Yol.Daire(x, z, 0.63f, 20), y + 0.28f); K.Donel(T.Ahsap, o, 0.02f, 32, (0.88f, 0.36f), (0.88f, 0.42f), (0.60f, 0.42f), (0.60f, 0.36f)); Agac("cinar", o + new V3(0, 0.25f, 0), tohum, 0.95f); K.Sert("Siper", o + new V3(0, 0.21f, 0), new(1.5f, 0.42f, 1.5f), Fr.Don(default, 22)); K.Sert("Direk", o + new V3(0, 2f, 0), new(0.42f, 4f, 0.42f)); }
    /// <summary>Terasın ahşap çıtalı gölgeliği: çıtalı pano, üstünde ince tabla ve sıra.</summary>
    public static void Pergola(float x, float z, float w, float h, float y, float yon)
    {
        Fr e = K.F; K.F = Fr.Don(new(x, y, z), yon); K.Kutu(T.Beyaz, new(0, h / 2, 0), new(w, h, 0.12f), 0.05f); int n = (int)(w / 0.2f); foreach (float s in new[] { 1f, -1f }) for (int i = 0; i < n; i++) K.Kutu(T.Ahsap, new(-w / 2 + w * (i + 0.5f) / n, h / 2, s * 0.10f), new(0.12f, h - 0.24f, 0.10f), 0.02f);
        if (!K.Kus) K.Levha(T.Beyaz, Yol.Kutu(-w / 2 - 0.1f, -0.35f, w / 2 + 0.1f, 1.5f, 0.3f), h, h + 0.14f, 0.05f); K.Ince = true; K.Kutu(T.Led, new(0, h - 0.004f, 0.9f), new(w - 0.6f, 0.02f, 0.06f), 0.006f); K.Ince = false; K.Sert("Duvar", new(0, h / 2, 0), new(w, h, 0.34f)); K.F = e;
    }
    /// <summary>B bölgesinin yuvarlak köşkü: çiçekçi-kafe, geniş yumuşak çatı ve her yöne bakan B harfi.</summary>
    public static void Kosk(float x, float z, float r, float y)
    {
        Bufe(x, z, 2 * r, y, T.Beyaz, 3); if (K.Kus) return; V3 o = new(x, y, z); K.Donel(T.SeritTuruncu, o, 0.10f, 40, (r - 0.35f, 3.0f), (r - 0.35f, 4.55f), (0.01f, 4.62f)); K.Ince = true; for (int k = 0; k < 3; k++) { float rr = r - 0.34f, w0 = Tau * k / 3 + 0.9f, aci = 1.35f / rr; K.Izgara(T.IsaretBeyaz, 11, 2, (i, j) => { float w = w0 - aci * (i / 10f - 0.5f); V3 v = new(Cos(w), 0, Sin(w)); return (o + v * rr + V3.UnitY * (3.13f + 1.32f * j), v, new(0.5f + 0.05f * i, 0.5f * (1 - j))); }); } K.Ince = false;
        foreach (float w in new[] { 0f, 45f, 90f, 135f }) K.Sert("Duvar", o + new V3(0, 3.8f, 0), new(2 * r - 0.7f, 1.6f, (2 * r - 0.7f) * 0.41f), Fr.Don(default, w));
    }
    /// <summary>Elektrikli dağıtım aracı: tek hacimli yumuşak gövde.</summary>
    public static void Van(float x, float z, float yon, float y)
    {
        Fr e = K.F; K.F = Fr.Don(new(x, y, z), yon); const float W = 2.06f, L = 5.2f; Yol p = Yol.Kutu(-W / 2, -L / 2, W / 2, L / 2, 0.55f, 0.55f, 0.28f, 0.28f), q = p.Alt(0, p.Boy, 0.5f); K.Supur(T.KoyuMetal, q, K.Kesit(0.04f, (-0.2f, 0.2f), (-0.02f, 0.24f), (-0.01f, 0.5f)));
        var kes = K.Kesit(0.30f, (0, 0.48f), (0, 1.25f), (-0.06f, 2.62f), (-0.6f, 2.68f)); V3 G(int i, int j) { V2 a = q.P[i], n = q.N[i]; float on = Max(0, -n.Y), yy = kes.P[j].Y, yat = on * 0.62f * Math.Clamp((yy - 1.15f) / 1.4f, 0, 1); V2 b = a + n * kes.P[j].X; return new(b.X, yy, b.Y + yat); }
        K.Izgara(T.Beyaz, q.P.Length, kes.P.Length, (i, j) => (G(i, j), new(q.N[i].X * kes.N[j].X, kes.N[j].Y + Max(0, -q.N[i].Y) * 0.3f, q.N[i].Y * kes.N[j].X), new(q.S[i], j))); K.Kapak(T.Beyaz, Yol.Kutu(-W / 2 + 0.55f, -L / 2 + 1.15f, W / 2 - 0.55f, L / 2 - 0.55f, 0.1f), 2.675f); K.Izgara(T.Beyaz, 2, 2, (i, j) => (new((i - 0.5f) * (W - 0.9f), 2.66f, -L / 2 + 0.9f + 0.6f * j), V3.UnitY, default));
        // Ön cam, yan cam ve renkli kuşak
        K.Izgara(T.AracCam, 9, 5, (i, j) => { float u = i / 8f * 2 - 1, v = j / 4f, yy = 1.22f + 1.05f * v, zz = -L / 2 + 0.62f * Math.Clamp((yy - 1.15f) / 1.4f, 0, 1) - 0.045f; return (new(u * 0.70f, yy, zz - 0.012f + 0.02f * u * u), new(0, 0.35f, -1), new(u, v)); });
        foreach (float s in new[] { -1f, 1f }) { K.Kutu(T.AracCam, new(s * (W / 2 - 0.012f), 1.75f, -1.25f), new(0.03f, 0.72f, 1.05f), 0.012f, Fr.Don(default, 0, 0, s * 2.5f)); K.Kutu(T.Turkuaz, new(s * (W / 2 + 0.002f), 0.98f, 0.2f), new(0.02f, 0.16f, 4.0f), 0.008f); K.Ince = true; K.Kutu(T.SeritKoyu, new(s * (W / 2 - 0.01f), 1.5f, -0.55f), new(0.03f, 1.9f, 0.02f), 0.006f); K.Kutu(T.SeritKoyu, new(s * (W / 2 - 0.01f), 1.5f, 0.75f), new(0.03f, 1.9f, 0.02f), 0.006f); K.Ince = false; }
        foreach (float sx in new[] { -1f, 1f }) foreach (float zz in new[] { -1.62f, 1.62f }) { Fr t = K.F; K.F = K.F.In(new Fr(new(0, 0, 1), new(1, 0, 0), new(0, 1, 0), new(sx * 0.86f, 0.37f, zz))); K.Donel(T.Siyah, new(0, -0.17f, 0), 0.05f, 24, (0.02f, 0), (0.37f, 0), (0.37f, 0.36f), (0.02f, 0.36f)); K.Donel(T.Metal, new(0, sx > 0 ? 0.195f : -0.195f, 0), 0, 20, sx > 0 ? [(0.25f, 0.008f), (0.02f, 0.014f)] : [(0.02f, -0.014f), (0.25f, -0.008f)]); K.F = t; }
        K.Ince = true; K.Kutu(T.Led, new(0, 0.86f, -L / 2 - 0.005f), new(1.3f, 0.05f, 0.06f), 0.02f); K.Kutu(T.LedKirmizi, new(0, 1.0f, L / 2), new(1.5f, 0.05f, 0.05f), 0.02f); K.Ince = false; K.Sert("Duvar", new(0, 1.32f, 0), new(W, 2.64f, L)); K.F = e;
    }
    /// <summary>B'nin batı girişi: kapı aralığı ile alçak pencere duvarı; üstünde yalnız ince levha kirişi vardır, geçit kapalı değildir.</summary>
    public static void BKapi(float x, float y)
    {
        void Ayak(float z0, float z1, float h) { Yol p = Yol.Kutu(x - 0.3f, z0, x + 0.3f, z1, 0.14f); K.Levha(T.Siva, p, y, y + h, 0.06f, null, false); Dip(p, K.Kesit(0, (0.006f, y), (0.006f, y + 0.12f))); K.Sert(h > 2 ? "Duvar" : "Siper", new(x, y + h / 2, (z0 + z1) / 2), new(0.6f, h, z1 - z0)); }
        Ayak(-20.65f, -20.2f, 3.3f); Ayak(-24.2f, -23.75f, 3.3f); Ayak(-27.1f, -24.1f, 2.75f); K.Levha(T.Ahsap, Yol.Kutu(x - 0.36f, -27.0f, x + 0.36f, -24.25f, 0.08f), y + 2.73f, y + 2.80f, 0.03f);
        K.Kutu(T.SeritTuruncu, new(x, y + 3.72f, -22.2f), new(0.34f, 0.92f, 4.1f), 0.10f, null, 2); foreach (float s in new[] { 1f, -1f }) { Harf(T.IsaretBeyaz, new(x + s * 0.171f, y + 3.72f, -22.2f), new(s, 0, 0), 0.8f, 1); Harf(T.IsaretBeyaz, new(x + s * 0.171f, y + 3.72f, -22.2f + s * 1.1f), new(s, 0, 0), 0.55f, 2, s > 0); }
        K.Ince = true; K.Kutu(T.Led, new(x, y + 3.25f, -22.3f), new(0.10f, 0.02f, 2.6f), 0.006f); K.Ince = false;
    }
    /// <summary>Kısa yolun ağzını ikiye bölen ince bilgi panosu.</summary>
    public static void Totem(float x, float z, float y, float en, float h, float yon) { Fr e = K.F; K.F = Fr.Don(new(x, y, z), yon); K.Kutu(T.SeritTuruncu, new(0, h / 2, 0), new(en, h, 0.6f), 0.16f, null, 3); foreach (float s in new[] { 1f, -1f }) { Harf(T.IsaretBeyaz, new(0, h - 0.85f, 0.302f * s), new(0, 0, s), 1.0f, 1); K.Kutu(T.Siyah, new(0, 1.25f, 0.30f * s), new(en - 0.36f, 1.1f, 0.03f), 0.012f); } K.Sert("Duvar", new(0, h / 2, 0), new(en, h, 0.6f)); K.F = e; }

    // ------------------------------------------------------------------ Siper parçaları (iki boy)
    /// <summary>Taşıma kasası: yumuşak köşeli gövde, gömme yan panolar, renkli köşe takozları ve kapak.</summary>
    public static void Sandik(float x, float z, float w, float d, float h, float y, float yon, Mat renk)
    {
        Fr e = K.F; K.F = Fr.Don(new(x, y, z), yon); Yol p = Yol.Kutu(-w / 2, -d / 2, w / 2, d / 2, 0.14f); Dip(p, K.Kesit(0, (-0.06f, 0), (-0.06f, 0.1f))); K.Levha(T.Kaplama, p, 0.08f, h - 0.20f, 0.05f, null, false); K.Levha(renk, p.Kay(0.025f), h - 0.20f, h, 0.06f);
        foreach (int k in new[] { 0, 90, 180, 270 }) { Fr q = K.F; K.F = K.F.In(Fr.Don(default, k)); bool u = k % 180 == 0; float ge = (u ? w : d) - 0.46f, o = (u ? d : w) / 2; K.Kutu(T.Ahsap, new(0, h * 0.46f, o + 0.004f), new(ge, h * 0.52f, 0.05f), 0.02f); K.Ince = true; K.Kutu(T.KoyuMetal, new(0, h * 0.46f, o + 0.034f), new(0.34f, 0.07f, 0.02f), 0.008f); K.Ince = false; K.F = q; }
        K.Sert(h > 2 ? "Duvar" : "Siper", new(0, h / 2, 0), new(w, h, d)); K.F = e;
    }
    /// <summary>Üst üste yüksek kutular: altta iki, üstte bir kasa.</summary>
    public static void Yigin(float x, float z, float y, float yon) { Fr f = Fr.Don(new(x, y, z), yon); void S(float a, float b, float w, float d, float h, float yy, float dy, Mat m) { V3 q = f.P(new(a, yy, b)); Sandik(q.X, q.Z, w, d, h, q.Y, yon + dy, m); } S(-0.05f, -0.68f, 2.7f, 1.3f, 1.35f, 0, 0, T.SeritMavi); S(0.0f, 0.72f, 2.6f, 1.35f, 1.35f, 0, 1.5f, T.Turkuaz); S(0.05f, 0.0f, 2.4f, 2.1f, 1.45f, 1.35f, -3, T.Beyaz); }
    /// <summary>Duvara dayalı basamaklı yığın: 0,6 - 1,2 - 2,3 m.</summary>
    public static void BasamakliYigin(float x, float z, float y, float yon) { Fr f = Fr.Don(new(x, y, z), yon); void S(float a, float w, float h, Mat m) { V3 q = f.P(new(a, 0, 0)); Sandik(q.X, q.Z, w, 1.35f, h, q.Y, yon, m); } S(1.62f, 1.1f, 0.62f, T.SeritMavi); S(0.38f, 1.35f, 1.2f, T.Beyaz); S(-1.15f, 1.65f, 2.3f, T.Turkuaz); }
    /// <summary>Servis arabası: tekerlekli tezgâh, itme kolu, renkli kuşak.</summary>
    public static void ServisArabasi(float x, float z, float y, float yon)
    {
        Fr e = K.F; K.F = Fr.Don(new(x, y, z), yon); Yol p = Yol.Kutu(-0.85f, -0.55f, 0.85f, 0.55f, 0.24f); K.Levha(T.Beyaz, p, 0.26f, 1.06f, 0.06f); K.Supur(T.Turkuaz, p.Kay(0.006f), K.Kesit(0, (0, 0.72f), (0, 0.86f))); K.Levha(T.Ahsap, p.Kay(0.08f), 1.10f, 1.20f, 0.04f); K.Boru(T.Metal, [new(0.8f, 0.95f, -0.4f), new(1.02f, 1.02f, -0.4f), new(1.02f, 1.02f, 0.4f), new(0.8f, 0.95f, 0.4f)], _ => 0.025f, 8);
        foreach (float s in new[] { -1f, 1f }) foreach (float zz in new[] { -0.36f, 0.36f }) { Fr t = K.F; K.F = K.F.In(new Fr(new(1, 0, 0), new(0, 0, 1), new(0, 1, 0), new(s * 0.52f, 0.19f, zz))); K.Donel(T.Siyah, new(0, -0.05f, 0), 0.03f, 18, (0.01f, 0), (0.19f, 0), (0.19f, 0.10f), (0.01f, 0.10f)); K.F = t; } K.Sert("Siper", new(0, 0.6f, 0), new(1.8f, 1.2f, 1.2f)); K.F = e;
    }
    /// <summary>Bitkili sütun: taş gövde, ahşap kuşak, tepesinde çalı.</summary>
    public static void Sutun(float x, float z, float y, float h, int tohum) { V3 o = new(x, y, z); Yol p = Yol.Kutu(x - 0.6f, z - 0.6f, x + 0.6f, z + 0.6f, 0.26f); Dip(p, K.Kesit(0, (-0.05f, y), (-0.05f, y + 0.1f))); K.Supur(T.Siva, p, K.Kesit(0.05f, (-0.08f, y + 0.08f), (0, y + 0.08f), (0, y + h), (-0.16f, y + h), (-0.16f, y + h - 0.12f))); K.Supur(T.Ahsap, p, K.Kesit(0.03f, (-0.02f, y + 0.55f), (0.04f, y + 0.55f), (0.04f, y + h - 0.45f), (-0.02f, y + h - 0.45f))); K.Kapak(T.Toprak, p, y + h - 0.1f, true, -0.15f); K.Ince = true; K.Supur(T.LedMavi, p, K.Kesit(0, (0.004f, y + h - 0.32f), (0.004f, y + h - 0.29f))); K.Ince = false; var g = new Random(tohum); for (int i = 0; i < 4; i++) Cali(o + new V3((i % 2 - 0.5f) * 0.42f, h - 0.12f, (i / 2 - 0.5f) * 0.42f), 0.40f, g); K.Sert("Duvar", o + new V3(0, h / 2, 0), new(1.2f, h, 1.2f)); }
    /// <summary>Alçak set: taş gövde, ahşap üst; üstünde yürünebilir.</summary>
    public static void AlcakSet(float x, float z, float w, float d, float h, float y) { Yol p = Yol.Kutu(x - w / 2, z - d / 2, x + w / 2, z + d / 2, 0.16f); Dip(p, K.Kesit(0, (-0.05f, y), (-0.05f, y + 0.1f))); K.Levha(T.Siva, p, y + 0.08f, y + h - 0.09f, 0.03f, null, false); K.Levha(T.Ahsap, p.Kay(0.03f), y + h - 0.09f, y + h, 0.03f); K.Sert("Siper", new(x, y + h / 2, z), new(w, h, d)); }
    /// <summary>Kısa duvar ve önünde bank.</summary>
    public static void KisaDuvar(float x, float z, float w, float h, float y, float yon) { Fr e = K.F; K.F = Fr.Don(new(x, y, z), yon); Yol p = Yol.Kutu(-w / 2, -0.28f, w / 2, 0.28f, 0.27f); Dip(p, K.Kesit(0, (-0.05f, 0), (-0.05f, 0.1f))); K.Levha(T.BetonAcik, p, 0.08f, h, 0.08f, null, false); K.Kutu(T.SeritTuruncu, new(0, h - 0.42f, 0), new(w - 0.6f, 0.12f, 0.575f), 0.02f); K.Levha(T.Ahsap, Yol.Kutu(-w / 2 + 0.2f, 0.28f, w / 2 - 0.2f, 0.80f, 0.05f, 0.05f, 0.2f, 0.2f), 0.42f, 0.50f, 0.03f); K.Kutu(T.Siva, new(0, 0.21f, 0.5f), new(w - 1.0f, 0.42f, 0.3f), 0.05f); K.Sert("Duvar", new(0, h / 2, 0), new(w, h, 0.56f)); K.Sert("Siper", new(0, 0.25f, 0.54f), new(w - 0.4f, 0.5f, 0.52f)); K.F = e; }

    /// <summary>Alan ağzı: iki yanda ince söve, üstte dar renkli kiriş ve bölge harfi. Üstü açıktır, yalnız "buradan geçilir" der. harf: 0 A, 1 B, -1 ara geçiş.</summary>
    public static void Agiz(V2 a, V2 b, float y, int harf, float h = 3.5f)
    {
        V2 d = b - a; float w = d.Length(); d /= w; Fr e = K.F; K.F = Fr.Don(new((a.X + b.X) / 2, y, (a.Y + b.Y) / 2), -Atan2(d.Y, d.X) * 180f / PI); Mat m = harf == 0 ? T.SeritMavi : harf == 1 ? T.SeritTuruncu : T.Turkuaz;
        foreach (float s in new[] { -1f, 1f }) { K.Kutu(T.Beyaz, new(s * (w / 2 + 0.12f), h / 2, 0), new(0.36f, h, 0.46f), 0.09f, null, 2); K.Ince = true; K.Kutu(m, new(s * (w / 2 - 0.062f), h / 2, 0), new(0.012f, h - 0.4f, 0.10f), 0.004f); K.Ince = false; K.Sert("Duvar", new(s * (w / 2 + 0.12f), h / 2, 0), new(0.36f, h, 0.46f)); }
        K.Kutu(m, new(0, h + 0.13f, 0), new(w + 0.6f, 0.30f, 0.40f), 0.09f, null, 2); K.Ince = true; K.Kutu(T.Led, new(0, h - 0.025f, 0), new(w - 0.6f, 0.02f, 0.08f), 0.006f); K.Ince = false; if (harf >= 0) { K.Kutu(m, new(0, h + 0.52f, 0), new(1.25f, 0.98f, 0.24f), 0.10f, null, 2); Fr f = K.F; K.F = Fr.Id; foreach (float s in new[] { 1f, -1f }) Harf(T.IsaretBeyaz, f.P(new(0, h + 0.52f, 0.121f * s)), f.D(new(0, 0, s)), 0.82f, harf); }
        K.F = e;
    }

    /// <summary>Yolun ucundaki balkon: göğüs hizası ahşap üstlü parapet, üstünde iki açıklık bırakan ince çerçeve.</summary>
    public static void Balkon(float x, float z0, float z1, float x1, float y)
    {
        float h = 1.15f, H = 2.75f; void Par(float a0, float a1, float b0, float b1) { Yol p = Yol.Kutu(a0, b0, a1, b1, 0.08f); K.Levha(T.Siva, p, y, y + h - 0.07f, 0.03f, null, false); K.Levha(T.Ahsap, p.Kay(0.03f), y + h - 0.07f, y + h, 0.025f); K.Sert("Siper", new((a0 + a1) / 2, y + h / 2, (b0 + b1) / 2), new(a1 - a0, h, b1 - b0)); }
        Par(x - 0.18f, x + 0.18f, z0, z1); Par(x + 0.18f, x1, z1 - 0.36f, z1); float m = (z0 + z1) / 2; foreach (float z in new[] { z0 + 0.15f, m, z1 - 0.15f }) { K.Kutu(T.Beyaz, new(x, y + H / 2, z), new(0.34f, H, z == m ? 0.26f : 0.30f), 0.08f, null, 2); K.Sert("Duvar", new(x, y + H / 2, z), new(0.34f, H, 0.28f)); } K.Kutu(T.SeritTuruncu, new(x, y + H + 0.10f, m), new(0.40f, 0.26f, z1 - z0 + 0.1f), 0.08f, null, 2);
    }

    /// <summary>2,16 m boyunda basit asker silueti (yalnız ölçek içindir, modele yazılmaz).</summary>
    public static void Asker(float x, float z, float y, float yon, bool bordo = false)
    {
        Fr e = K.F; K.F = Fr.Don(new(x, y, z), yon); Mat m = bordo ? T.AskerBordo : T.Asker, k = T.Siyah;
        foreach (float s in new[] { -1f, 1f }) { K.Boru(m, [new(s * 0.13f, 1.08f, 0), new(s * 0.15f, 0.80f, -0.02f), new(s * 0.16f, 0.56f, -0.03f), new(s * 0.16f, 0.30f, 0.02f), new(s * 0.16f, 0.08f, 0.02f)], t => 0.125f - 0.045f * t, 12); K.Kutu(k, new(s * 0.16f, 0.075f, -0.05f), new(0.14f, 0.15f, 0.36f), 0.06f, null, 2); K.Boru(m, [new(s * 0.27f, 1.70f, 0), new(s * 0.36f, 1.50f, -0.02f), new(s * 0.36f, 1.33f, -0.12f), new(s * 0.20f, 1.36f, -0.36f), new(s * (s > 0 ? 0.10f : 0.04f), 1.42f, s > 0 ? -0.30f : -0.52f)], t => 0.085f - 0.03f * t, 10); K.Yumurta(m, new(s * 0.28f, 1.70f, 0), new(0.12f, 0.11f, 0.13f)); K.Yumurta(k, new(s * (s > 0 ? 0.09f : 0.03f), 1.42f, s > 0 ? -0.32f : -0.55f), new(0.06f, 0.06f, 0.07f)); }
        K.Kutu(m, new(0, 1.12f, 0), new(0.42f, 0.26f, 0.28f), 0.11f, null, 2); K.Kutu(m, new(0, 1.46f, 0), new(0.52f, 0.62f, 0.32f), 0.14f, null, 2); K.Kutu(k, new(0, 1.48f, 0), new(0.47f, 0.46f, 0.40f), 0.08f, null, 2); K.Kutu(k, new(0, 1.48f, 0.24f), new(0.36f, 0.44f, 0.18f), 0.07f, null, 2); K.Boru(T.Ten, [new(0, 1.70f, 0), new(0, 1.86f, -0.01f)], _ => 0.07f, 10); K.Yumurta(T.Ten, new(0, 1.94f, -0.02f), new(0.095f, 0.13f, 0.11f)); K.Donel(m, new(0, 1.90f, 0.0f), 0.05f, 20, (0.150f, 0.04f), (0.155f, 0.10f), (0.12f, 0.22f), (0.01f, 0.26f)); K.Kutu(T.AracCam, new(0, 1.955f, -0.125f), new(0.17f, 0.06f, 0.05f), 0.025f);
        K.Kutu(k, new(0.04f, 1.47f, -0.42f), new(0.06f, 0.11f, 0.50f), 0.02f); K.Boru(k, [new(0.04f, 1.49f, -0.62f), new(0.04f, 1.49f, -1.0f)], _ => 0.018f, 8); K.Kutu(k, new(0.04f, 1.35f, -0.40f), new(0.045f, 0.20f, 0.09f), 0.015f, Fr.Don(default, 0, 14)); K.Kutu(k, new(0.06f, 1.45f, -0.08f), new(0.05f, 0.13f, 0.26f), 0.02f); K.Kutu(k, new(0.04f, 1.56f, -0.38f), new(0.045f, 0.06f, 0.14f), 0.018f); K.F = e;
    }
}
