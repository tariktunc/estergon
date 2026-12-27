using System.Text.Json;

/// <summary>MARMARA sahnesi: iki bölgeli yeni yerleşim. Kotlar: üst 3,0, seyir terası 2,0, yürüyüş yolu 1,2, A bölgesi 1,0, orta ve sokaklar 0.</summary>
static class Sahne
{
    public const float UST = 3f, SEYIR = 2f, YUR = 1.2f, AK = 1f, SU = -1.3f;
    static V2 P(float x, float z) => new(x, z);
    public static Yapi[] B = [];

    // ------------------------------------------------------------------ Yapılar. Köşeler saat yönünde (kuzey kenar doğuya gider).
    // zemin: d dükkân, g giriş, k ahşap/yeşil pano, r rampa ya da basamak yanı, - sade pencereli, x bitişik yapı
    static Yapi[] Yapilar() =>
    [
        new() { ad = "CARSI", nok = [P(-38.5f, -14), P(-30.6f, -14), P(-30.6f, 3.5f), P(-38.5f, 3.5f)], r = [0.2f, 0.05f, 0.05f, 0.2f], zemin = "xdx-", balkon = "0100", arka = [3], taban = 0, kat = 1, uslup = "dalga", ton = 1, tur = "panel", dam = [new(-37.3f, -12.6f, -32f, 2.2f)] },
        new() { ad = "MAVIUS", nok = [P(-38.5f, 3.5f), P(-31, 3.5f), P(-31, 19.6f), P(-38.5f, 19.6f)], r = [0.2f, 0.35f, 0.6f, 0.2f], zemin = "xg--", balkon = "0100", arka = [2, 3], taban = 0, kat = 2, uslup = "ahsap", tur = "bahce", dam = [new(-37.2f, 5, -32.4f, 18)] },
        new() { ad = "KIYIKAFE", nok = [P(-38.5f, 19.6f), P(-29.4f, 19.6f), P(-28.3f, 24.6f), P(-22.6f, 30.9f), P(-25.4f, 33.2f), P(-38.5f, 33.2f)], r = [0.2f, 0.3f, 4f, 1.2f, 1.2f, 1f], zemin = "xdd---", balkon = "000000", arka = [3, 4, 5], taban = 0, kat = 0, uslup = "ahsap", tur = "bahce", dam = [new(-37, 21.5f, -31, 31.5f)] },
        new() { ad = "KUZEYBATI", nok = [P(-38.5f, -38.5f), P(-17.3f, -38.5f), P(-17.3f, -26.9f), P(-25.3f, -26.6f), P(-30.6f, -19.8f), P(-30.6f, -14), P(-38.5f, -14)], r = [0.4f, 0.4f, 0.5f, 5f, 5f, 0.05f, 0.3f], zemin = "-hdddx-", balkon = "0000000", arka = [0, 6], taban = 0, kat = 2, uslup = "bant", ton = 3, tur = "bahce", dam = [new(-37, -37, -26.8f, -27.5f)] },
        new() { ad = "BKUZEY", nok = [P(-17.3f, -38.5f), P(0.7f, -38.5f), P(0.7f, -32.2f), P(-17.3f, -32.2f)], r = [0.2f, 0.4f, 0.4f, 0.2f], zemin = "--dx", balkon = "0010", arka = [0, 1], taban = 0, kat = 2, uslup = "dalga", tur = "panel", dam = [new(-16, -37.4f, -0.6f, -33.4f)] },
        new() { ad = "MAHALLE", nok = [P(0.7f, -38.5f), P(13.5f, -38.5f), P(13.5f, -30.3f), P(5.8f, -30.3f), P(0.7f, -30.3f)], r = [0.4f, 0.05f, 0.05f, 0, 0.5f], zemin = "-xdr-", balkon = "00100", arka = [0, 4], kot = [3, 3, 3, 3, 0], taban = 3, kat = 1, uslup = "ahsap", ton = 1, tur = "bahce", dam = [new(2, -37, 12.4f, -31.6f)] },
        new() { ad = "KUZEYDOGU", nok = [P(13.5f, -38.5f), P(39.5f, -38.5f), P(39.5f, -16.3f), P(29.3f, -16.3f), P(29.3f, -22.6f), P(22.6f, -30.3f), P(13.5f, -30.3f)], r = [0.05f, 0.6f, 0.4f, 0.8f, 5f, 5f, 0.05f], zemin = "--k-ddx", balkon = "0000110", arka = [0, 1], taban = 3, kat = 2, uslup = "dalga", tur = "panel", dam = [new(15, -37, 38, -31.8f), new(31, -30.4f, 38, -18)] },
        new() { ad = "KIRMIZIUS", nok = [P(32.5f, -16.3f), P(39.5f, -16.3f), P(39.5f, 1), P(32.5f, 1)], r = [0.05f, 0.3f, 0.05f, 0.4f], zemin = "x-xg", balkon = "0000", arka = [1], taban = 3, kat = 1, uslup = "bant", ton = 3, tur = "panel", dam = [new(33.6f, -15, 38.4f, 0)] },
        new() { ad = "TERASEV", nok = [P(31.6f, 1), P(39.5f, 1), P(39.5f, 22.6f), P(31.6f, 22.6f)], r = [0.4f, 0.4f, 0.8f, 0.8f], zemin = "x--d", balkon = "0001", arka = [1, 2], taban = 3, kat = 1, uslup = "ahsap", ton = 1, tur = "bahce", dam = [new(33, 3, 38.3f, 21)] },
        // Turkuaz yapı: haritanın her yerinden seçilen yön simgesi
        new() { ad = "TURKUAZ", nok = [P(0.5f, -24.5f), P(5.8f, -24.5f), P(17.4f, -24.6f), P(23, -20.7f), P(11.7f, -20.7f), P(11.7f, -15.9f), P(11.7f, -7.4f), P(8, -7.4f), P(8, -10.6f), P(4.6f, -11.3f), P(1.9f, -11.2f), P(-6.3f, -10.6f), P(-6.3f, -13.9f), P(-6.3f, -17.3f), P(0.5f, -17.6f)],
            r = [0.7f, 0, 3f, 0.22f, 0.2f, 0, 1.1f, 0.7f, 0.2f, 0, 0, 1.0f, 0, 0.7f, 0.2f], zemin = "rd-dkrk--rd-rkd", balkon = "000000000010000", kot = [3, 3, 3, 3, 3, 3, 0, 0, 0, 1.2f, 1.2f, 1.2f, 1.2f, 0, 0], taban = 3, kat = 1, uslup = "dalga", ton = 2, tur = "bahce", dam = [new(2.4f, -23, 14, -18.6f), new(-5, -15.8f, 6, -12.2f)] },
        new() { ad = "KISAYOL", nok = [P(-17.2f, -20.4f), P(-17.2f, -16.7f), P(-12.9f, -16.7f), P(-12.9f, -13.9f), P(-12.9f, -9.8f), P(-20.2f, -9.8f), P(-20.2f, -5.9f), P(-24.3f, -5.9f), P(-24.3f, -13.2f), P(-21.4f, -19.5f)],
            r = [0.35f, 0.15f, 0.5f, 0, 0.6f, 0.15f, 0.4f, 0.6f, 2.5f, 1.6f], zemin = "-krhdkrddd", balkon = "0000000000", kot = [0, 0, 1.2f, 1.2f, 2, 2, 2, 0, 0, 0], taban = 2, kat = 1, uslup = "ahsap", tur = "bahce", dam = [new(-23, -15.6f, -14, -10.8f)] },
        new() { ad = "MEYDANGUNEY", nok = [P(-24.3f, -0.7f), P(-20.2f, -0.7f), P(-20.2f, 1.8f), P(-13.1f, 1.8f), P(-12.1f, 1.8f), P(-12.1f, 5.8f), P(-1.9f, 5.8f), P(-1.9f, 9.6f), P(-21.5f, 9.6f), P(-21.5f, 4), P(-24.3f, 4)],
            r = [0.6f, 0.4f, 0.15f, 0, 0.6f, 0.15f, 1.6f, 0.05f, 0.05f, 0.15f, 0.6f], zemin = "rkdrkd-x-kd", balkon = "00000100000", kot = [2, 2, 2, 2, 0, 0, 0, 0, 0, 0, 0], taban = 2, kat = 1, uslup = "bant", tur = "panel", dam = [new(-18.5f, 3.4f, -3.4f, 8.6f)] },
        new() { ad = "SAHILOTEL", nok = [P(-21.5f, 9.6f), P(-1.9f, 9.6f), P(-1.9f, 10.2f), P(-1.9f, 13.4f), P(-1.9f, 16.2f), P(-3.1f, 16.2f), P(-3.1f, 23.7f), P(-6.6f, 23.7f), P(-15.6f, 23.7f), P(-21.5f, 18.8f)],
            r = [0.05f, 0.05f, 0, 0, 0.5f, 0.15f, 1.3f, 0, 4f, 3f], zemin = "x-r--drddg", balkon = "0000010110", kot = [0, 0, 1, 1, 1, 1, 1, 0, 0, 0], taban = 1, kat = 2, uslup = "dalga", tur = "panel", dam = [new(-19.6f, 11, -4, 21.6f)] },
        new() { ad = "BAKIS", nok = [P(1.5f, 10.2f), P(4.3f, 10.2f), P(4.3f, 16.3f), P(1.5f, 16.3f)], r = [0.35f, 0.35f, 0.7f, 0.7f], zemin = "hrkr", balkon = "0000", kot = [0, 1, 1, 1], taban = 0, kat = 0, uslup = "ahsap", ton = 1, tur = "panel", dam = [] },
        new() { ad = "GALERI", nok = [P(17.2f, -15.7f), P(19.5f, -15.7f), P(19.5f, 1), P(19.5f, 3.5f), P(16.7f, 3.5f), P(16.7f, -7.4f), P(17.2f, -7.4f)], r = [0.7f, 0.7f, 0, 0.05f, 0.05f, 0.4f, 0], zemin = "kdrxd-r", balkon = "0000000", kot = [3, 3, 3, 3, 0, 0, 3], taban = 3, kat = 0, uslup = "ahsap", ton = 4, tur = "panel", dam = [new(17.6f, -14.6f, 19, 2)] },
        new() { ad = "RAMPAEV", nok = [P(10, 5.4f), P(16.7f, 3.5f), P(19.5f, 3.5f), P(19.5f, 12.6f), P(18.4f, 15.2f), P(14.4f, 16.2f), P(10, 15.8f), P(10, 13.2f)], r = [1.2f, 0.05f, 0.05f, 1.2f, 1.6f, 0.8f, 0.9f, 0], zemin = "dxr--krd", balkon = "00000000", kot = [0, 0, 3, 1, 1, 1, 1, 0], taban = 1, kat = 2, uslup = "bant", ton = 3, tur = "bahce", dam = [new(11.6f, 6.6f, 18, 13.6f)] },
        new() { ad = "ISKELEKAFE", nok = [P(15.1f, 23.4f), P(20.3f, 21.5f), P(24.9f, 18.2f), P(25.3f, 19.4f), P(25.3f, 23.4f), P(23.2f, 26), P(19.7f, 26), P(15.1f, 26)], r = [0.7f, 2f, 0.3f, 0.3f, 1.2f, 1.2f, 0, 0.7f], zemin = "d----krk", balkon = "00000000", kot = [1, 1, 1, 3, 3, 3, 3, 1], taban = 1, kat = 0, uslup = "ahsap", ton = 4, tur = "bahce", dam = [new(18.4f, 22.8f, 24.2f, 25)] },
    ];

    // ------------------------------------------------------------------ Yardımcılar
    static bool Ic(V2[] k, float x, float z) { bool c = false; for (int i = 0, j = k.Length - 1; i < k.Length; j = i++) if (k[i].Y > z != k[j].Y > z && x < (k[j].X - k[i].X) * (z - k[i].Y) / (k[j].Y - k[i].Y) + k[i].X) c = !c; return c; }
    static readonly (float X0, float X1, float Z0, float Z1, float Y)[] Set =
    [
        (5.6f, 33, -31, -16.9f, UST), (17.2f, 33, -16.9f, 0.9f, UST), (2.2f, 5.7f, -31, -28.1f, UST), (25.55f, 32, 0.9f, 22.5f, UST), (-20.1f, -13.1f, -9.9f, 1.9f, SEYIR), (-13.0f, -6.2f, -13.9f, -9.8f, YUR),
        (-2.9f, 1.6f, 13.4f, 16.6f, AK), (-4.2f, -2.9f, 16.2f, 23.7f, AK), (1.6f, 4.3f, 15.2f, 16.6f, AK), (10, 14.9f, 14.2f, 16.6f, AK), (-2.9f, 14.9f, 16.6f, 33.2f, AK), (14.9f, 25.55f, 13, 26.2f, AK),
    ];
    /// <summary>Döşeme: yapıların ve setlerin altında kalan karolar çizilmez.</summary>
    static void Zemin(Mat m, float x0, float x1, float z0, float z1, float y, bool set = false, float adim = 1.5f)
    {
        int nx = Math.Max(1, (int)Ceiling((x1 - x0) / adim - 0.01f)), nz = Math.Max(1, (int)Ceiling((z1 - z0) / adim - 0.01f)); float dx = (x1 - x0) / nx, dz = (z1 - z0) / nz;
        for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++)
        {
            float a = x0 + dx * i, b = z0 + dz * j; (float, float)[] q = [(a, b), (a + dx, b), (a, b + dz), (a + dx, b + dz), (a + dx / 2, b + dz / 2)]; if (B.Any(e => q.All(v => Ic(e.nok, v.Item1, v.Item2)))) continue;
            if (!set && Set.Any(s => a > s.X0 - 0.01f && a + dx < s.X1 + 0.01f && b > s.Z0 - 0.01f && b + dz < s.Z1 + 0.01f)) continue;
            K.Izgara(m, 2, 2, (u, v) => { V3 p = new(a + dx * u, y, b + dz * v); return (p, V3.UnitY, new(p.X, p.Z)); });
        }
    }
    static void Halka(Mat m, float x, float z, float r0, float r1, float y, float a0 = 0, float a1 = Tau) { int n = Math.Max(6, (int)((a1 - a0) * r1 / 0.7f)); K.Izgara(m, n + 1, 2, (i, j) => { float w = a0 + (a1 - a0) * i / n, r = j == 0 ? r0 : r1; V3 p = new(x + Cos(w) * r, y, z + Sin(w) * r); return (p, V3.UnitY, new(p.X, p.Z)); }); }
    static void Serit(Mat m, float x0, float x1, float z0, float z1, float y) => K.Dort(m, new(x0, y, z1), new(x1 - x0, 0, 0), new(0, 0, z0 - z1), 2.5f, new(x0, z1), new(x1, z0));
    /// <summary>Set duvarı: beton yüz, yuvarlak beyaz harpuşta. Dışı, a'dan b'ye gidişin sağındadır.</summary>
    static void Istinat(V2 a, V2 b, float y0, float y1, Mat? m = null)
    {
        V2 d = V2.Normalize(b - a), n = new(d.Y, -d.X); Yol y = new() { P = [a, b], N = [n, n], S = [0, V2.Distance(a, b)] }; Yol q = y.Alt(0, y.Boy, 2.5f); K.Supur(m ?? T.Beton, q, K.Kesit(0, (0, y0), (0, y1 - 0.10f))); K.Supur(T.Beyaz, q, K.Kesit(0.045f, (-0.02f, y1 - 0.14f), (0.05f, y1 - 0.14f), (0.05f, y1 + 0.035f), (-0.34f, y1 + 0.035f), (-0.34f, y1)));
        K.Ince = true; K.Supur(T.LedMavi, q, K.Kesit(0, (0.006f, y1 - 0.20f), (0.006f, y1 - 0.17f))); K.Ince = false;
    }
    /// <summary>Cam korkuluk: ince metal küpeşte ve dikmeler.</summary>
    static void Korkuluk(V2[] k, float y, bool sert = true, float r = 0f, bool cam = true)
    {
        Yol e = Yol.Yuvarla(k, [r], false), q = e.Alt(0, e.Boy, 1.6f); if (cam) K.Izgara(T.Cam, q.P.Length, 2, (i, j) => (new(q.P[i].X, y + 0.10f + 0.90f * j, q.P[i].Y), new(q.N[i].X, 0, q.N[i].Y), new(q.S[i], j))); K.Boru(T.Metal, [.. q.P.Select(p => new V3(p.X, y + 1.05f, p.Y))], _ => 0.032f, 8);
        K.Ince = true; for (int i = 0; i < q.P.Length; i++) K.Kutu(T.Metal, new(q.P[i].X, y + 0.53f, q.P[i].Y), new(0.05f, 1.02f, 0.05f), 0.012f); K.Ince = false; if (!sert) return;
        Yol s = e; for (int i = 0; i + 1 < s.P.Length; i++) { V2 d = s.P[i + 1] - s.P[i]; if (d.Length() < 0.05f) continue; V2 o = (s.P[i] + s.P[i + 1]) / 2; K.Sert("Korkuluk", new(o.X, y + 0.53f, o.Y), new(0.10f, 1.06f, d.Length() + 0.04f), Fr.Don(default, Atan2(d.X, d.Y) * 180f / PI)); if (o.Y > 22) K.Sert("Sinir", new(o.X, y + 3.06f, o.Y), new(0.10f, 4, d.Length() + 0.04f), Fr.Don(default, Atan2(d.X, d.Y) * 180f / PI)); /* Deniz korkuluğunun üstüne çıkılmaz */ }
    }
    /// <summary>Eğik düzlem (rampa ya da basamağın çarpışması). yx: eğim x boyunca, değilse z boyunca.</summary>
    static void Egik(float x0, float x1, float z0, float z1, bool yx, float h0, float h1)
    {
        V3 a = yx ? new(x0, h0, (z0 + z1) / 2) : new((x0 + x1) / 2, h0, z0), b = yx ? new(x1, h1, (z0 + z1) / 2) : new((x0 + x1) / 2, h1, z1), d = V3.Normalize(b - a), yan = yx ? V3.UnitZ : V3.UnitX, ust = V3.Cross(yan, d); if (ust.Y < 0) ust = -ust; V3 sag = V3.Cross(ust, d);
        K.Sert("Rampa", (a + b) / 2 - ust * 0.25f, new(yx ? z1 - z0 : x1 - x0, 0.5f, V3.Distance(a, b)), new Fr(sag, ust, d, default));
    }
    static void Rampa(float x0, float x1, float z0, float z1, bool yx, float h0, float h1)
    {
        float L = yx ? x1 - x0 : z1 - z0, G = yx ? z1 - z0 : x1 - x0; int n = (int)(L / 1.4f) + 1, g = 5; V3 N = yx ? new(-(h1 - h0), L, 0) : new(0, L, -(h1 - h0)); V3 Q(float t, float s, float o = 0) { float y = h0 + (h1 - h0) * t + o; return yx ? new(x0 + L * t, y, z0 + G * s) : new(x0 + G * s, y, z0 + L * t); }
        K.Izgara(T.TasGri, n + 1, g, (i, j) => { V3 p = Q(i / (float)n, j / (g - 1f)); return (p, N, new(p.X, p.Z)); });
        foreach (float s in new[] { 0.05f, 0.95f }) K.Izgara(T.Serit, n + 1, 2, (i, j) => { V3 p = Q(i / (float)n, s + (j - 0.5f) * 0.09f / G, 0.009f); return (p, N, new(p.X, p.Z)); });
        for (float t = 0.6f; t < L - 0.3f; t += 1.2f) K.Izgara(T.TasAcik, 2, g, (i, j) => { V3 p = Q((t + i * 0.16f) / L, 0.09f + 0.82f * j / (g - 1f), 0.007f); return (p, N, new(p.X, p.Z)); }); foreach (float s in new[] { 0f, 1f }) K.Izgara(T.Beton, n + 1, 2, (i, j) => { V3 p = Q(i / (float)n, s); if (j == 0) p.Y = Min(h0, h1) - 0.1f; return (p, (yx ? V3.UnitZ : V3.UnitX) * (s * 2 - 1), new(i, p.Y)); }); Egik(x0, x1, z0, z1, yx, h0, h1);
    }
    /// <summary>Basamak: yuvarlak burunlu taş, her ikinci basamakta ince renkli çizgi. h0: küçük eksendeki kot.</summary>
    static void Basamak(float x0, float x1, float z0, float z1, bool yx, float h0, float h1, bool yanA = false, bool yanB = false)
    {
        float L = yx ? x1 - x0 : z1 - z0, en = yx ? z1 - z0 : x1 - x0, bo = Min(h0, h1), dh = Abs(h1 - h0); int n = (int)Ceiling(dh / 0.20f); float ad = L / n, ri = dh / n; bool in_ = h1 < h0;
        for (int i = 0; i < n; i++)
        {   // i: aşağıdan yukarı
            float t = in_ ? L - ad * i : ad * i, ic = in_ ? -1 : 1, y1 = bo + ri * (i + 1); V3 O(float u, float s, float y) => yx ? new(x0 + u, y, z0 + s) : new(x0 + s, y, z0 + u); V3 yon = yx ? V3.UnitX : V3.UnitZ, yan = yx ? V3.UnitZ : V3.UnitX;
            V2 A(float s) { V3 q = O(t, s, 0); return new(q.X, q.Z); } V3 nn = yon * -ic; Yol e = new() { P = [A(0), A(en)], N = [new(nn.X, nn.Z), new(nn.X, nn.Z)], S = [0, en] };
            K.Supur(T.TasAcik, e.Alt(0, en, 2.5f), K.Kesit(0.03f, (0, y1 - ri), (0, y1), (-ad - 0.03f, y1))); if (i % 2 == 0 || i == n - 1) { V3 a = O(t + ic * 0.07f, 0.12f, y1 + 0.005f); K.Dort(T.SeritKoyu, a, yan * (en - 0.24f), yon * ic * 0.05f * (Sign(V3.Cross(yan, yon * ic).Y)), 5f); }
            foreach ((bool var, float s, float ys) in new[] { (yanA, 0f, -1f), (yanB, en, 1f) }) if (var) { float t1 = t + ic * ad; V3 a = O(Min(t, t1), s, bo - 0.02f), u = yon * ad, v = V3.UnitY * (y1 - bo + 0.02f); if (V3.Dot(V3.Cross(u, v), yan * ys) < 0) { a += u; u = -u; } K.Dort(T.Beton, a, u, v, 5f); }
        }
        Egik(x0, x1, z0, z1, yx, h0, h1);
    }
    static void Kati(float x0, float x1, float z0, float z1, float y) => K.Sert("Zemin", new((x0 + x1) / 2, y - 0.75f, (z0 + z1) / 2), new(x1 - x0, 1.5f, z1 - z0));

    // ------------------------------------------------------------------
    public static void Kur() { B = Yapilar(); Yer(); foreach (Yapi b in B) b.Kur();
        // Yapıların içi doludur: içeride doğulmaz, mermi ve bakış arkaya geçmez
        foreach (Yapi b in B) foreach ((V2 a, V2 e) in Cikti.Dik(b.nok, 0.25f, 0.22f, 14)) K.Sert("Duvar", new((a.X + e.X) / 2, (b.Ust - 0.7f) / 2, (a.Y + e.Y) / 2), new(e.X - a.X, b.Ust + 0.7f, e.Y - a.Y));
        // Tek katlı damlara arkadaşının omzundan da çıkılamaz
        foreach (Yapi b in B) if (b.kat == 0) foreach ((V2 a, V2 e) in Cikti.Dik(b.nok, 0.25f, 0.03f, 14)) K.Sert("Sinir", new((a.X + e.X) / 2, b.Ust + 1.5f, (a.Y + e.Y) / 2), new(e.X - a.X, 3, e.Y - a.Y));
        Siperler(); Isaretler(); Esya(); Sahil(); }

    static void Yer()
    {
        Zemin(T.TasAcik, -31, 17.4f, -32.5f, 31.1f, 0); K.Sert("Zemin", new(-8, -0.5f, 0), new(60, 1, 66)); K.Sert("Zemin", new(0, -1.1f, 0), new(90, 1, 90)); K.Sert("Zemin", new(33, -0.5f, -2), new(22, 1, 66));
        foreach (var s in Set) { Zemin(T.TasAcik, s.X0, s.X1, s.Z0, s.Z1, s.Y, true); Kati(s.X0, s.X1, s.Z0, s.Z1, s.Y); }
        // Yürüyüş yolunun verev kenarı ve terasın denize bakan yuvarlak köşesi
        Yol yy = Yol.Yuvarla([P(-11.6f, -9.9f), P(1.9f, -11.4f), P(1.9f, -7.9f), P(-11.6f, -6.5f)], [0], true); K.Kapak(T.TasAcik, yy, YUR); Kati(-11.6f, 1.9f, -11.3f, -7.9f, YUR); K.Sert("Zemin", new(-4.85f, YUR - 0.75f, -8.0f), new(13.5f, 1.5f, 1.7f), Fr.Don(default, 5.9f)); Kati(-11.6f, -6, -9.9f, -6.9f, YUR);
        Yol te = Yol.Yuvarla([P(25.3f, 22.5f), P(32, 22.5f), P(31.6f, 26.4f), P(27.4f, 32f), P(22, 32.6f), P(19.7f, 32.6f), P(19.7f, 25.9f), P(23.6f, 25.9f), P(23.6f, 23.8f), P(25.3f, 23.8f)], [0, 0, 3.2f, 3.2f, 0, 0, 0, 0, 0, 0], true); K.Kapak(T.TasAcik, te, UST); Kati(25.3f, 32, 22.4f, 27, UST); Kati(19.7f, 30, 25.9f, 32.6f, UST); Kati(23.6f, 25.6f, 23.8f, 26, UST); if (K.Kus) { K.Levha(T.Kutle, Yol.Kutu(-60, -40, -30.9f, 33, 0.05f), -0.7f, 5.58f, 0f, null, false); K.Levha(T.Kutle, Yol.Kutu(31.7f, -40, 60, 22.6f, 0.05f), -0.7f, 5.58f, 0f, null, false); K.Levha(T.Kutle, Yol.Kutu(-60, -60, 60, -32.4f, 0.05f), -0.7f, 5.58f, 0f, null, false); }
        Istinat(P(-13.1f, -9.9f), P(-13.1f, -2.4f), 0, SEYIR); Istinat(P(1.9f, -7.9f), P(-11.6f, -6.5f), 0, YUR); Istinat(P(-11.6f, -6.5f), P(-13.1f, -6.5f), 0, YUR); Istinat(P(25.55f, 22), P(25.55f, 0.9f), AK - 0.1f, UST);
        // Mahalle yolunun B'ye bakan balkonu: göğüs hizası parapet ve iki açıklıklı çerçeve
        Istinat(P(2.2f, -30.4f), P(2.2f, -28.1f), 0, UST); Istinat(P(2.2f, -28.1f), P(5.7f, -28.1f), 0, UST); Parca.Balkon(2.38f, -30.3f, -28.1f, 5.6f, UST); Parca.AlcakSet(-13.32f, -4.45f, 0.5f, 3.9f, COM, SEYIR);
        // Kot geçişleri
        Rampa(-24.6f, -20.1f, -5.9f, -0.7f, true, 0, SEYIR); Rampa(11.7f, 17.2f, -16.9f, -5.4f, false, UST, 0); Rampa(19.5f, 25.55f, 0.9f, 13, false, UST, AK);
        Basamak(-13.1f, -9.9f, -2.4f, 1.8f, true, SEYIR, 0, true, true); Basamak(-13.1f, -11.6f, -9.9f, -6.5f, true, SEYIR, YUR, false, true); Basamak(1.9f, 4.6f, -11.4f, -7.9f, true, YUR, 0, false, true); Basamak(-12.9f, -6.3f, -17.6f, -13.9f, false, 0, YUR);
        Basamak(0.5f, 5.7f, -28.1f, -24.5f, true, 0, UST); Basamak(-6.6f, -2.9f, 23.7f, 31.1f, true, 0, AK); Basamak(14.9f, 19.7f, 26, 32.6f, true, AK, UST); Basamak(4.3f, 10, 13.2f, 16.6f, false, 0, AK); Basamak(-1.9f, 1.5f, 10.2f, 13.4f, false, 0, AK);
        // Yol dokusu: çarşıda ve mahallede orta şerit, ortada geniş daireler, üslerde renkli çizgi
        Serit(T.TasGri, -28.4f, -26.6f, -13, 4, 0.007f); Serit(T.TasGri, 6, 18, -28.3f, -26.6f, UST + 0.007f); Serit(T.TasGri, -16.5f, -7, 26.4f, 28.4f, 0.007f); Serit(T.TasGri, 27.9f, 29.1f, 1.5f, 22, UST + 0.007f); foreach (float x in new[] { 27.9f, 29.1f }) Serit(T.Serit, x - 0.03f, x + 0.03f, 1.5f, 22, UST + 0.009f);
        Halka(T.TasGri, 1.8f, -1.2f, 5.6f, 7.6f, 0.007f, -0.72f, 3.4f); Halka(T.Serit, 1.8f, -1.2f, 7.6f, 7.72f, 0.008f, -0.72f, 3.4f); Halka(T.TasGri, 1.8f, -1.2f, 0.01f, 2.6f, 0.007f); Halka(T.Serit, 1.8f, -1.2f, 2.6f, 2.68f, 0.008f);
        Halka(T.SeritMavi, 5.8f, 24.4f, 5.42f, 5.56f, AK + 0.012f); Halka(T.TasGri, 5.8f, 24.4f, 4.2f, 5.3f, AK + 0.010f); Halka(T.SeritTuruncu, -6.8f, -24.4f, 4.92f, 5.06f, 0.012f); Halka(T.TasGri, -6.8f, -24.4f, 3.7f, 4.8f, 0.010f);
        Serit(T.SeritMavi, -30, -22.6f, 5.6f, 5.75f, 0.010f); Serit(T.SeritMavi, -30, -22.6f, 16.6f, 16.75f, 0.010f); Serit(T.SeritTuruncu, 20.6f, 31.4f, -14.9f, -14.75f, UST + 0.010f);
        // Haritanın altı ve dış çevresi (kuş bakışı için düz taban)
        K.Levha(T.Beton, Yol.Kutu(-39.5f, -39.5f, 40.5f, 31.1f, 0.6f), -2.2f, -0.03f, 0.1f, null, false);
    }

    const float BOY = 2.3f, COM = 1.2f;   // iki siper boyu: ayakta saklayan, çömelince saklayan
    static void Siperler()
    {
        // Orta meydan: ortada dalga; kırmızı tarafta duvara kadar uzanan küme; karşı köşede tek kişilik saklanma yeri
        Parca.DalgaDuvar(-2.2f, -0.8f, 7.0f, 38, 0, 3.75f); Parca.Saksi(3.4f, -4.8f, 3.0f, 1.7f, 0, COM, "zeytin", 3, 10);
        Parca.Kule(10.5f, 0.2f, 1.5f, 0); Parca.Dolap(13.1f, 0.3f, 2.3f, 1.6f, BOY + 0.3f, 0, 4, T.Turkuaz); Parca.ServisArabasi(15.25f, 0.5f, 0, 0); Parca.Sandik(9.2f, -1.75f, 1.7f, 1.3f, COM, 0, -20, T.Turkuaz);
        Hazir.Kulube(-9.3f, 4.75f, 0, 180);
        // Bağlantının önündeki küçük alan: ortadan çerçeveli ağızla girilir
        Parca.Cit(0.45f, 6.35f, 5.0f, 0.9f, 2.7f, 0, 0, 1, 39);
        // A: Bağlantı yanında üst üste kutular, duvar dibinde ikili, balkon altında ikili, rampa çıkışında basamaklı yığın, sahil basamağının iki yanında sütun
        Parca.Yelken(4.5f, 26.3f, 7.2f, -62, AK); Parca.Yigin(0.2f, 22.1f, AK, -12);
        Parca.Dolap(10.9f, 28.6f, 2.2f, 2.2f, BOY + 0.3f, AK, 6, T.Ahsap); Parca.Sandik(10.8f, 26.75f, 1.7f, 1.4f, COM, AK, 6, T.SeritMavi);
        Parca.Dolap(1.4f, 31.95f, 1.8f, 1.5f, BOY, AK, 0, T.Turkuaz); Parca.Sandik(3.1f, 32.0f, 1.5f, 1.3f, COM, AK, 0, T.Beyaz);
        Parca.BasamakliYigin(16.0f, 16.75f, AK, -14); Parca.Cit(11.2f, 20.5f, 2.6f, 1.9f, 2.9f, AK, -8, 1, 21); Parca.Sutun(-7.4f, 24.3f, 0, BOY, 51); Parca.Sutun(-7.4f, 30.4f, 0, BOY, 52);
        // B: ortada köşk; Mahalle çıkışının altında alçak set ve araca çıkan basamak; kısa duvar ve bank; Kısa yolun yanında büyük kutu
        Parca.Kosk(-6.8f, -24.7f, 2.0f, 0); Parca.Van(-2.75f, -18.95f, 90, 0); Parca.AlcakSet(-0.15f, -22.6f, 1.2f, 3.2f, COM, 0); Parca.Sandik(-0.2f, -20.5f, 1.1f, 0.95f, 1.95f, 0, 0, T.SeritTuruncu); Parca.BKapi(-17.3f, 0);
        Parca.KisaDuvar(-13.9f, -30.3f, 3.0f, BOY, 0, 0); Parca.Dolap(-14.3f, -17.75f, 1.9f, 1.8f, BOY, 0, 0, T.SeritTuruncu);
        // Yollar: çarşıda saklanma köşesi, mahallede tek kasa, terasta üç sütun boyu siper
        Parca.Bufe(-26.0f, -11, 3.2f, 0, T.Turkuaz, 0); Parca.Dolap(-28.95f, -17.0f, 2.9f, 1.6f, BOY, 0, 0, T.Ahsap); Parca.Bufe(-18.6f, 27.4f, 3.2f, 0, T.Lacivert, 5);
        Parca.Dolap(9.6f, -28.95f, 2.0f, 2.5f, BOY, UST, 0, T.SeritTuruncu); Parca.Ekran(30.1f, 8, 2.8f, UST, 2.6f, 0); Hazir.ElektrikDolabi(31.0f, 16.2f, UST, 0); Parca.Sutun(25.8f, 24.3f, UST, BOY, 54);
        Parca.Cit(26.1f, 12.5f, 4.0f, 0.9f, 2.6f, UST, 90, 1, 35); Parca.Pergola(26.1f, 16.1f, 3.3f, 2.7f, UST, 90); Parca.Cit(26.1f, 19.7f, 4.0f, 0.9f, 2.6f, UST, 90, 1, 37); Parca.Ekran(20.4f, 31.05f, 2.8f, UST, 2.6f, 90);
        // Üs ağızları
        Parca.Cit(26.0f, -3.2f, 6.5f, 1.0f, 2.7f, UST, 0, 2, 31); Parca.Ekran(24.0f, -20.6f, 3.6f, UST, 2.7f, 0); Parca.Cit(-24.0f, 18.6f, 4.4f, 0.9f, 2.6f, 0, 0, 1, 33); Parca.Araba(-29.3f, 0.4f, 180, 0, 0);
    }

    /// <summary>Alan ağızları: her geçişin iki yanında söve, üstünde kiriş (a, b, kot, bölge harfi).</summary>
    public static readonly (V2 A, V2 B, float Y, int H)[] Agizlar =
    [
        (P(-30.6f, 3.6f), P(-24.3f, 3.6f), 0, 1), (P(-24.4f, -5.9f), P(-24.4f, -0.7f), 0, -1), (P(-31, 18.6f), P(-26.2f, 18.6f), 0, 0), (P(-7.4f, 24.9f), P(-7.4f, 29.8f), 0, 0), (P(-13.0f, -2.4f), P(-13.0f, 1.8f), SEYIR, -1), (P(-13.0f, -6.4f), P(-13.0f, -2.5f), SEYIR, -1),
        (P(3.2f, 6.7f), P(10, 6.7f), 0, 0), (P(-1.9f, 10.6f), P(1.5f, 10.6f), 0, 0), (P(4.8f, -11.3f), P(4.8f, -7.8f), 0, 1), (P(-12.9f, -17.75f), P(-9.85f, -17.75f), 0, 1), (P(-9.35f, -17.75f), P(-6.3f, -17.75f), 0, 1), (P(5.9f, -28.0f), P(5.9f, -24.5f), UST, 1),
        (P(25.9f, -20.6f), P(29.3f, -20.6f), UST, 1), (P(19.6f, -20.7f), P(19.6f, -15.7f), UST, -1), (P(11.7f, -7.3f), P(16.7f, -7.3f), 0.5f, -1), (P(19.5f, 0.8f), P(25.4f, 0.8f), UST, 0), (P(25.7f, 0.8f), P(31.6f, 0.8f), UST, 0), (P(18.7f, 15.3f), P(20.5f, 21.4f), AK, 0), (P(20.4f, 26), P(20.4f, 29.65f), UST, 0),
    ];
    static void Isaretler()
    {
        foreach ((V2 a, V2 b, float y, int h) in Agizlar) Parca.Agiz(a, b, y, h);
        // Duvarda büyük harfler ve oklar: A mavi, B turuncu, turkuaz yapının üstünde beyaz
        foreach ((Mat m, int h, float x, float y, float z, V3 n, float b, int ok) in Harfler) { Parca.Harf(m, new(x, y, z), n, b, h); if (ok == 0) continue; V3 s = new(n.Z, 0, -n.X); Parca.Harf(m, new V3(x, y - b * 0.02f, z) + s * (ok * b * 0.95f), n, b * 0.72f, 2, ok < 0); }
        Parca.Levha(-22.3f, 20.6f, 0, 0, 45); Parca.Levha(28.4f, -15.4f, UST, 1, 0);
    }
    /// <summary>Malzeme, harf (0 A, 1 B), yer, dış normal, boy (m), ok: 1 sağa, -1 sola, 0 yok (duvara bakana göre).</summary>
    static readonly (Mat M, int H, float X, float Y, float Z, V3 N, float B, int Ok)[] Harfler =
    [
        (T.IsaretB, 1, -17.29f, 2.45f, -29.6f, V3.UnitX, 2.9f, 0), (T.IsaretB, 1, -12.89f, 3.1f, -11.2f, V3.UnitX, 1.7f, 1), (T.IsaretBeyaz, 1, 8.0f, 6.9f, -24.60f, -V3.UnitZ, 1.7f, 1),
        (T.IsaretA, 0, 2.5f, 2.6f, 10.19f, -V3.UnitZ, 1.15f, -1), (T.IsaretA, 0, 19.51f, 3.95f, 5.2f, V3.UnitX, 1.7f, -1), (T.IsaretA, 0, -5.5f, 3.45f, 23.71f, V3.UnitZ, 1.7f, 1), (T.IsaretA, 0, 18.4f, 4.15f, 26.01f, V3.UnitZ, 1.3f, -1),
    ];

    static void Esya()
    {
        foreach ((float x, float z, float y, float yon) in new[] { (-30.4f, -8.4f, 0f, 90f), (-24.0f, 8f, 0f, -90f), (-16.5f, 30.6f, 0f, 180f), (31.2f, 3.5f, UST, -90f), (31.9f, -9f, UST, -90f), (-1.6f, 4.9f, 0f, 180f), (13.4f, -29.9f, UST, 0f), (13.9f, 32.6f, AK, 180f), (-16.6f, -31.5f, 0f, 45f) }) Parca.Lamba(x, z, y, yon);
        Parca.Semsiye(-28.2f, 25.2f, 0, T.Beyaz); Hazir.Durak(-29.95f, -4.7f, 0, 90); Hazir.Bank(-12.6f, 30.3f, 0, 90); Hazir.Bank(-15.4f, 0.9f, SEYIR, 90); Parca.AgacYuva(30.6f, -14.6f, UST, 43); Parca.AgacYuva(-9.4f, -31.1f, 0, 42);
    }

    static void Sahil()
    {
        // Sahil yolunun deniz yanı: alçak çiçeklik ve korkuluk; A'nın ve terasın önü cam korkuluk, arkası açık deniz
        K.Levha(T.Siva, Yol.Kutu(-23.4f, 31.1f, -2.9f, 33.2f, 0.05f, 0.05f, 0.05f, 0.9f), -0.05f, 0.45f, 0.06f, T.Cim, false); K.Sert("Siper", new(-13.2f, 0.2f, 32.2f), new(20.6f, 0.5f, 2.1f)); var g = new Random(3); for (int i = 0; i < 26; i++) Parca.Cali(new(-22.4f + 0.74f * i, 0.42f, 32.5f + 0.35f * Sin(i * 1.7f)), 0.34f + 0.12f * (float)g.NextDouble(), g);
        if (!K.Kus) foreach ((float x, float z, float y) in new[] { (-15.2f, 32.3f, 0.42f), (-4.9f, 32.3f, 0.42f), (34.6f, 25.4f, 0.88f), (37.6f, 24.6f, 0.88f) }) Hazir.Koy("servi", x, z, y, x * 40);
        foreach (float x in new[] { -20.4f, -9.2f }) Parca.Agac("zeytin", new(x, 0.4f, 32.2f), (int)(x * 3), 1.5f);
        Korkuluk([P(-23.4f, 31.25f), P(-2.9f, 31.25f)], 0.44f, false, 0, false); Korkuluk([P(-2.8f, 33.0f), P(14.8f, 33.0f)], AK); Korkuluk([P(19.8f, 32.45f), P(22, 32.45f), P(27.35f, 31.85f), P(31.45f, 26.35f), P(31.75f, 22.6f)], UST, true, 3.1f);
        K.Levha(T.Siva, Yol.Kutu(14.9f, 32.6f, 19.7f, 33.6f, 0.05f), -2.2f, UST + 0.5f, 0.08f, T.Cim, false); K.Sert("Duvar", new(17.3f, 1, 33.1f), new(4.8f, 6, 1));
        // Rıhtım duvarları
        void Rihtim(V2 a, V2 b, float y) { V2 d = V2.Normalize(b - a), n = new(d.Y, -d.X); Yol q = new Yol { P = [a, b], N = [n, n], S = [0, V2.Distance(a, b)] }.Alt(0, V2.Distance(a, b), 3); K.Supur(T.Beton, q, K.Kesit(0, (0, -3.2f), (0, y - 0.2f))); K.Supur(T.Beyaz, q, K.Kesit(0.06f, (-0.02f, y - 0.24f), (0.12f, y - 0.24f), (0.12f, y + 0.05f), (-0.35f, y + 0.05f), (-0.35f, y))); }
        Rihtim(P(-3, 33.3f), P(-39.5f, 33.3f), 0.1f); Rihtim(P(14.9f, 33.2f), P(-2.9f, 33.2f), AK); Istinat(P(-2.9f, 33.2f), P(-2.9f, 31), 0, AK);
        Yol tq = Yol.Yuvarla([P(32, 22.6f), P(31.6f, 26.4f), P(27.4f, 32), P(22, 32.6f), P(19.7f, 32.6f)], [3.2f], false); tq = new Yol { P = tq.P, N = [.. tq.N.Select(v => V2.Dot(v, P(1, 1)) < 0 ? -v : v)], S = tq.S }; tq = tq.Alt(0, tq.Boy, 2); K.Supur(T.Beton, tq, K.Kesit(0, (0, -3.2f), (0, UST - 0.2f))); K.Supur(T.Beyaz, tq, K.Kesit(0.06f, (-0.02f, UST - 0.24f), (0.12f, UST - 0.24f), (0.12f, UST + 0.05f), (-0.35f, UST + 0.05f), (-0.35f, UST)));
        K.Levha(T.Beton, Yol.Kutu(31.4f, 22.3f, 40.5f, 28.4f, 0.1f, 0.1f, 2f, 0.1f), -3.2f, 0.9f, 0.1f, T.Cim, false); for (int i = 0; i < 6; i++) Parca.Cali(new(33.4f + 1.1f * i, 0.9f, 26.6f + 0.5f * Sin(i * 2.3f)), 0.7f, g); K.Levha(T.Beton, Yol.Kutu(-39.5f, 30.9f, -2.9f, 33.25f, 0.1f), -2.2f, -0.04f, 0.05f, null, false);
        // Görünmez sınır: deniz yanından düşülmez
        foreach (int s in new[] { -1, 1 }) K.Sert("Sinir", new(35.6f * s, 6, 0), new(0.2f, 14, 71)); K.Sert("Sinir", new(0, 6, -35.6f), new(71, 14, 0.2f)); K.Sert("Sinir", new(1, 5, 33.5f), new(66, 12, 0.2f)); K.Sert("Sinir", new(33.2f, 5, 27.5f), new(0.2f, 12, 12.5f)); K.Sert("Sinir", new(-13, 4, 31.5f), new(20.6f, 8, 0.2f)); K.Sert("Sinir", new(6, 5, 33.2f), new(18, 8, 0.2f)); K.Sert("Sinir", new(21.5f, 7, 32.7f), new(5.6f, 8, 0.2f)); K.Sert("Sinir", new(29.6f, 7, 29.2f), new(0.2f, 8, 7.6f), Fr.Don(default, -37)); K.Sert("Sinir", new(32.0f, 7, 24.4f), new(0.2f, 8, 4));
        // Küçük iskele, tekneler, ucuz tek düzlem deniz
        K.Levha(T.Guverte, Yol.Kutu(-14.6f, 33.4f, -12.2f, 43.5f, 0.05f, 0.05f, 0.9f, 0.9f), -0.62f, -0.36f, 0.06f); foreach (float z in new[] { 35.5f, 39.2f, 42.6f }) foreach (float x in new[] { -14.4f, -12.4f }) K.Boru(T.Beyaz, [new(x, -3.2f, z), new(x, 0.2f, z)], _ => 0.12f, 10);
        Parca.Tekne(-17.2f, 38.6f, SU, 180, 0.95f); Parca.Tekne(-9.4f, 40.2f, SU, 0, 1.05f); Parca.Tekne(10, 46, SU, 78, 1.25f); K.Dort(T.Deniz, new(-39.5f, SU, 52), new(80, 0, 0), new(0, 0, -29.5f), 13f, new(-39.5f, 52), new(40.5f, 22.5f));
        float ufuk = K.Oyun ? 385f : 1500f, uz = K.Oyun ? 0.28f : 1f; K.Uzak = true; foreach ((float x0, float x1, float z0, float z1) in new[] { (-39.5f, 40.5f, 52f, ufuk), (-ufuk, -39.5f, 22.5f, ufuk), (40.5f, ufuk, 22.5f, ufuk) }) K.Dort(T.Deniz, new(x0, SU, z1), new(x1 - x0, 0, 0), new(0, 0, z0 - z1), 400f, new(x0, z1), new(x1, z0));
        foreach ((float x, float z, float w, float h, float yon) in new[] { (-420f, 1180f, 330f, 58f, 110f), (90f, 1320f, 420f, 76f, 85f), (560f, 1080f, 260f, 44f, 62f) }) { Fr e = K.F; K.F = Fr.Don(new(x * uz, K.Oyun ? -2f : -6f, z * uz), yon); K.Izgara(T.Tepe, 25, 13, (i, j) => { float u = i / 24f * 2 - 1, v = j / 12f * 2 - 1; float H(float a, float b) => h * Max(0, (1 - a * a) * (1 - b * b)) * (0.72f + 0.28f * Sin(a * 5f + x) * Cos(b * 3f)); V3 q = new(v * w * 0.35f, H(u, v), u * w); float d = 0.02f; return (q * uz, new(-(H(u, v + d) - H(u, v - d)) / (2 * d * w * 0.35f), 1, -(H(u + d, v) - H(u - d, v)) / (2 * d * w)), new(u, v)); }); K.F = e; }
        var gg = new Random(9); foreach ((float x, float z, float w, int k) in new[] { (-62f, -30f, 16f, 8), (-70f, 6f, 19f, 6), (-24f, -66f, 18f, 7), (12f, -72f, 16f, 9), (44f, -62f, 20f, 6), (66f, -26f, 17f, 8), (70f, 8f, 18f, 5) }) { Yol y = Yol.Yuvarla([new(x - w / 2, z - w * 0.4f), new(x + w / 2, z - w * 0.4f), new(x + w / 2, z + w * 0.4f), new(x - w / 2, z + w * 0.4f)], [w * 0.22f], true, 5); for (int f = 0; f < k; f++) { K.Supur(T.Pencere, y, K.Kesit(0, (-0.3f, f * 3.6f + 1f), (-0.3f, f * 3.6f + 3.2f))); K.Supur(gg.Next(2) == 0 ? T.Siva : T.SivaSicak, y, K.Kesit(0, (-0.35f, f * 3.6f - 0.6f), (0.15f, f * 3.6f - 0.6f), (0.15f, f * 3.6f + 1f), (-0.35f, f * 3.6f + 1f))); } K.Levha(T.Beyaz, y.Kay(0.5f), k * 3.6f - 0.4f, k * 3.6f + 0.2f, 0.2f); }
        K.Dort(T.Cim, new(-ufuk, -0.4f, 22.5f), new(2 * ufuk, 0, 0), new(0, 0, -ufuk), 400f); K.Uzak = false;
    }
}
