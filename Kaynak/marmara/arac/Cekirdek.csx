global using System.Numerics;
global using V3 = System.Numerics.Vector3;
global using V2 = System.Numerics.Vector2;
global using V4 = System.Numerics.Vector4;
global using static System.MathF;

/// <summary>Çerçeve: yerel eksenler ve başlangıç.</summary>
readonly record struct Fr(V3 X, V3 Y, V3 Z, V3 O)
{
    public static readonly Fr Id = new(V3.UnitX, V3.UnitY, V3.UnitZ, default);
    public V3 P(V3 p) => X * p.X + Y * p.Y + Z * p.Z + O;
    public V3 D(V3 d) => X * d.X + Y * d.Y + Z * d.Z;
    public Fr In(Fr c) => new(D(c.X), D(c.Y), D(c.Z), P(c.O));
    /// <summary>Derece ile dönmüş çerçeve: yön (y), eğim (x), yatış (z).</summary>
    public static Fr Don(V3 at, float yon, float egim = 0f, float yatis = 0f)
    {
        Matrix4x4 m = Matrix4x4.CreateRotationZ(yatis * PI / 180f) * Matrix4x4.CreateRotationX(egim * PI / 180f) * Matrix4x4.CreateRotationY(yon * PI / 180f);
        return new(new(m.M11, m.M12, m.M13), new(m.M21, m.M22, m.M23), new(m.M31, m.M32, m.M33), at);
    }
}

/// <summary>Malzeme. Ton doğrusal ışıktadır. Tur: duz, yaprak (iki yüzlü, delikli), cam (saydam), su, yazi (alfa harf).</summary>
sealed record Mat(string Ad, V3 Ton, string? Doku = null, float Olcek = 1f, float Puruz = 0.7f, float Metal = 0f, float Parlak = 0.04f, V3 Isik = default, string Tur = "duz", float Kabart = 1f)
{
    public int Id; public V3 Orta = new(0.5f);
}

sealed class Yuzey
{
    public required Mat Mat; public bool Ince; public int Karo, Id;
    public List<V3> P = [], N = []; public List<V2> Uv = []; public List<int> I = [], Grup = []; public V3[] E = []; public (V3 A, V3 B)? Sinir;
}

/// <summary>Yumuşak köşeli çizgi: noktalar, dış normaller ve başlangıçtan uzaklık. Gidişin sağı dıştır.</summary>
sealed class Yol
{
    public V2[] P = [], N = []; public float[] S = []; public bool Kapali; public (float A, float B)[] Kose = [];
    public float Boy => S[^1];
    static V2 Sag(V2 d) => new(d.Y, -d.X);

    /// <summary>Köşeleri verilen yarıçapla yuvarlatır; yarıçap 0 keskin kenardır.</summary>
    public static Yol Yuvarla(V2[] k, float[] r, bool kapali, int parca = 0)
    {
        int n = k.Length; var p = new List<V2>(); var nn = new List<V2>(); var kose = new (int, int)[n];
        void Kose(int i)
        {
            V2 a = k[(i + n - 1) % n], b = k[i], c = k[(i + 1) % n], d0 = V2.Normalize(b - a), d1 = V2.Normalize(c - b), n0 = Sag(d0), n1 = Sag(d1); float don = d0.X * d1.Y - d0.Y * d1.X, aci = Atan2(don, V2.Dot(d0, d1)), t = Tan(Abs(aci) / 2f);
            float kes = Min(r[i % r.Length] * t, 0.49f * Min(V2.Distance(a, b), V2.Distance(b, c))), q = t > 1e-4f ? kes / t : 0f; int ilk = p.Count;
            if (q < 1e-4f || Abs(aci) < 0.01f) { p.Add(b); nn.Add(n0); p.Add(b); nn.Add(n1); }
            else
            {
                int m = parca > 0 ? parca : Math.Max(1, (int)Ceiling(Abs(aci) / (PI / 2f) * (q < 0.05f ? 2 : q < 0.4f ? 3 : q < 1.2f ? 5 : 8))); float yon = Sign(aci); V2 o = b - d0 * kes - n0 * q * yon;
                for (int j = 0; j <= m; j++) { float w = aci * j / m; V2 v = new(n0.X * Cos(w) - n0.Y * Sin(w), n0.X * Sin(w) + n0.Y * Cos(w)); p.Add(o + v * q * yon); nn.Add(v); }
            }
            kose[i] = (ilk, p.Count - 1);
        }
        if (kapali) { for (int i = 1; i < n; i++) Kose(i); Kose(0); p.Insert(0, p[^1]); nn.Insert(0, nn[^1]); for (int i = 0; i < n; i++) kose[i] = (kose[i].Item1 + 1, kose[i].Item2 + 1); }
        else { p.Add(k[0]); nn.Add(Sag(V2.Normalize(k[1] - k[0]))); for (int i = 1; i < n - 1; i++) Kose(i); p.Add(k[^1]); nn.Add(Sag(V2.Normalize(k[^1] - k[^2]))); }
        var y = Kur(p, nn, kapali); y.Kose = [.. kose.Select(q => (y.S[q.Item1], y.S[q.Item2]))]; return y;
    }
    static Yol Kur(List<V2> p, List<V2> n, bool kapali) { var s = new float[p.Count]; for (int i = 1; i < s.Length; i++) s[i] = s[i - 1] + V2.Distance(p[i], p[i - 1]); return new() { P = [.. p], N = [.. n], S = s, Kapali = kapali }; }

    /// <summary>Düzgün eğriden (ör. örneklenmiş eksen) yol; normaller komşulardan.</summary>
    public static Yol Egri(IReadOnlyList<V2> p)
    {
        var n = new List<V2>(); for (int i = 0; i < p.Count; i++) n.Add(Sag(V2.Normalize(p[Math.Min(i + 1, p.Count - 1)] - p[Math.Max(i - 1, 0)]))); return Kur([.. p], n, false);
    }
    /// <summary>Kalın şerit: eksenin iki yanı ve yuvarlak uçları.</summary>
    public static Yol Serit(IReadOnlyList<V2> eksen, float kalin, int uc = 8)
    {
        Yol e = Egri(eksen); float h = kalin / 2f; var p = new List<V2>(); var n = new List<V2>();
        for (int i = 0; i < e.P.Length; i++) { p.Add(e.P[i] + e.N[i] * h); n.Add(e.N[i]); }
        void Uc(V2 o, V2 bas) { for (int j = 1; j < uc; j++) { float w = PI * j / uc; V2 v = new(bas.X * Cos(w) - bas.Y * Sin(w), bas.X * Sin(w) + bas.Y * Cos(w)); p.Add(o + v * h); n.Add(v); } }
        Uc(e.P[^1], e.N[^1]); for (int i = e.P.Length - 1; i >= 0; i--) { p.Add(e.P[i] - e.N[i] * h); n.Add(-e.N[i]); }
        Uc(e.P[0], -e.N[0]); p.Add(p[0]); n.Add(n[0]); return Kur(p, n, true);
    }
    public static Yol Kutu(float x0, float z0, float x1, float z1, params float[] r) => Yuvarla([new(x0, z0), new(x1, z0), new(x1, z1), new(x0, z1)], r, true);
    public static Yol Daire(float x, float z, float r, int n = 40)
    {
        var p = new List<V2>(); var nn = new List<V2>(); for (int i = 0; i <= n; i++) { float w = Tau * i / n; V2 v = new(Cos(w), Sin(w)); p.Add(new V2(x, z) + v * r); nn.Add(v); }
        return Kur(p, nn, true);
    }
    public (V2 P, V2 N) At(float s)
    {
        if (Kapali) s -= Floor(s / Boy) * Boy; s = Math.Clamp(s, 0, Boy); int i = Array.BinarySearch(S, s); if (i < 0) i = ~i - 1; i = Math.Clamp(i, 0, P.Length - 2); while (i < P.Length - 2 && S[i + 1] - S[i] < 1e-6f) i++;
        float l = S[i + 1] - S[i], t = l < 1e-6f ? 0 : (s - S[i]) / l; return (V2.Lerp(P[i], P[i + 1], t), V2.Normalize(V2.Lerp(N[i], N[i + 1], t)));
    }
    /// <summary>Bir parçası; aralar en çok adim olacak biçimde sıklaştırılır.</summary>
    public Yol Alt(float a, float b, float adim = 3.4f)
    {
        var p = new List<V2>(); var n = new List<V2>(); var at = new List<float>(); void Koy(V2 q, V2 m) { p.Add(q); n.Add(m); }
        (V2 x, V2 y) = At(a); Koy(x, y); at.Add(a);
        for (int tur = 0; tur < 2; tur++) for (int i = 0; i < S.Length; i++) { float s = S[i] + tur * Boy; if (s > a + 1e-4f && s < b - 1e-4f && !(tur == 1 && (i == 0 || !Kapali))) { Koy(P[i], N[i]); at.Add(s); } }
        (x, y) = At(b - (Kapali && b >= Boy && b - Boy < 1e-4f ? 1e-4f : 0)); Koy(x, y); at.Add(b);
        var p2 = new List<V2>(); var n2 = new List<V2>();
        for (int i = 0; i < p.Count; i++)
        {
            if (i > 0) { float l = V2.Distance(p[i], p[i - 1]); int m = (int)Ceiling(l / adim - 0.01f); for (int j = 1; j < m; j++) { p2.Add(V2.Lerp(p[i - 1], p[i], j / (float)m)); n2.Add(V2.Normalize(V2.Lerp(n[i - 1], n[i], j / (float)m))); } }
            p2.Add(p[i]); n2.Add(n[i]);
        }
        Yol o = Kur(p2, n2, false); return o;
    }
    public static Yol Ekle(params Yol[] y) { var p = new List<V2>(); var n = new List<V2>(); foreach (Yol q in y) for (int i = p.Count > 0 ? 1 : 0; i < q.P.Length; i++) { p.Add(q.P[i]); n.Add(q.N[i]); } return Kur(p, n, false); }
    public Yol Kay(float o) { var p = new List<V2>(); for (int i = 0; i < P.Length; i++) p.Add(P[i] + N[i] * o); return Kur(p, [.. N], Kapali); }
}

/// <summary>Ağ kurucu. Bütün parçalar buradan geçer; karo ve malzemeye göre birleştirilir.</summary>
static partial class K
{
    public static readonly Dictionary<string, Yuzey> Hepsi = [];
    public static readonly List<Mat> Matlar = [];
    public static readonly List<(string Ad, V3 C, V3 B, Fr T)> Cisim = [];
    public static Fr F = Fr.Id;
    /// <summary>Küçük süs: gölge vermez, uzaktan çizilmez. Uzak: haritanın dışı.</summary>
    public static bool Ince, Uzak;
    /// <summary>Tam tepeden plan görünüşü: çatı, ağaç ve gölgelikler çizilmez, yapılar düz kütledir.</summary>
    public static bool Kus;
    /// <summary>Oyun dosyası yazılırken: uzak deniz kameranın 400 m sınırına sığar, gök kubbesi ayrı çizilir.</summary>
    public static bool Oyun; static int _grup;
    public static Mat M(string ad, V3 ton, string? doku = null, float olcek = 1f, float puruz = 0.7f, float metal = 0f, float parlak = 0.04f, V3 isik = default, string tur = "duz", float kabart = 1f)
    { var m = new Mat(ad, ton, doku, olcek, puruz, metal, parlak, isik, tur, kabart) { Id = Matlar.Count }; Matlar.Add(m); return m; }
    /// <summary>Ekran rengi (sRGB 0-255) -> doğrusal ışık.</summary>
    public static V3 C(int r, int g, int b) { static float L(int v) { float c = v / 255f; return c <= 0.04045f ? c / 12.92f : Pow((c + 0.055f) / 1.055f, 2.4f); } return new(L(r), L(g), L(b)); }

    static Yuzey Sec(Mat m, V3 mid)
    {
        int tx = Math.Clamp((int)Floor((mid.X + 36f) / 24f), 0, 2), tz = Math.Clamp((int)Floor((mid.Z + 38f) / 24f), 0, 2), karo = Uzak ? 100 : tx * 3 + tz; string key = $"{karo}|{m.Ad}|{Ince}";
        if (!Hepsi.TryGetValue(key, out Yuzey? b)) Hepsi[key] = b = new() { Mat = m, Ince = Ince, Karo = karo, Id = Hepsi.Count }; return b;
    }

    /// <summary>Izgara yüzey: yönü normalden bulur, alanı olmayan üçgeni atlar. Dünya yerine yerel çerçevede verilir.</summary>
    public static void Izgara(Mat m, int nu, int nv, Func<int, int, (V3 P, V3 N, V2 Uv)> f)
    {
        var p = new V3[nu * nv]; var n = new V3[nu * nv]; var uv = new V2[nu * nv]; V3 mid = default;
        for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++) { (V3 a, V3 b, V2 c) = f(i, j); int k = j * nu + i; p[k] = F.P(a); V3 d = F.D(b); n[k] = d.LengthSquared() > 1e-12f ? V3.Normalize(d) : V3.UnitY; uv[k] = c; mid += p[k]; }
        Yuzey y = Sec(m, mid / p.Length); _grup++; var yer = new int[p.Length]; Array.Fill(yer, -1);
        int Koy(int k) { if (yer[k] < 0) { yer[k] = y.P.Count; y.P.Add(p[k]); y.N.Add(n[k]); y.Uv.Add(uv[k]); y.Grup.Add(_grup); } return yer[k]; }
        void Uc(int a, int b, int c) { V3 g = V3.Cross(p[b] - p[a], p[c] - p[a]); if (g.LengthSquared() < 1e-11f) return; if (V3.Dot(g, n[a] + n[b] + n[c]) < 0) (b, c) = (c, b); y.I.Add(Koy(a)); y.I.Add(Koy(b)); y.I.Add(Koy(c)); }
        for (int j = 0; j + 1 < nv; j++) for (int i = 0; i + 1 < nu; i++) { int a = j * nu + i, b = a + 1, c = a + nu + 1, d = a + nu; if ((p[a] - p[c]).LengthSquared() <= (p[b] - p[d]).LengthSquared()) { Uc(a, b, c); Uc(a, c, d); } else { Uc(a, b, d); Uc(b, c, d); } }
    }
    /// <summary>Hazır ağı olduğu gibi ekler; boy ölçektir. Parça bölünmez, tek karoya düşer.</summary>
    public static void Uc(Mat m, V3[] p, V3[] n, V2[] uv, int[] i, float boy)
    {
        Yuzey y = Sec(m, F.O); _grup++; int ilk = y.P.Count; for (int k = 0; k < p.Length; k++) { y.P.Add(F.P(p[k] * boy)); y.N.Add(V3.Normalize(F.D(n[k]))); y.Uv.Add(uv[k]); y.Grup.Add(_grup); } foreach (int k in i) y.I.Add(ilk + k);
    }
    public static void Dort(Mat m, V3 o, V3 u, V3 v, float adim = 3f, V2? uv0 = null, V2? uv1 = null)
    {
        float lu = u.Length(), lv = v.Length(); if (lu < 1e-3f || lv < 1e-3f) return; int a = Math.Max(1, (int)Ceiling(lu / adim)), b = Math.Max(1, (int)Ceiling(lv / adim)); V3 n = V3.Cross(u, v); V2 p = uv0 ?? default, q = uv1 ?? new V2(lu, lv);
        Izgara(m, a + 1, b + 1, (i, j) => { float s = i / (float)a, t = j / (float)b; return (o + u * s + v * t, n, new(p.X + (q.X - p.X) * s, p.Y + (q.Y - p.Y) * t)); });
    }

    /// <summary>Kesiti yol boyunca süpürür. Kesit: x dışarı, y yukarı.</summary>
    public static void Supur(Mat m, Yol a, Yol kesit, float y = 0f, bool dik = false)
        => Izgara(m, a.P.Length, kesit.P.Length, (i, j) => { V2 q = a.P[i] + a.N[i] * kesit.P[j].X; V2 n = a.N[i] * kesit.N[j].X; return (new(q.X, y + kesit.P[j].Y, q.Y), new(n.X, kesit.N[j].Y, n.Y), dik ? new(kesit.S[j], a.S[i]) : new(a.S[i], -(y + kesit.P[j].Y))); });
    /// <summary>Kesit: noktalar aşağıdan yukarı, dışı sağda.</summary>
    public static Yol Kesit(float r, params (float O, float Y)[] k) { if (Ince) r = 0; var q = Yol.Yuvarla([.. k.Select(p => new V2(p.O, p.Y))], [r], false); return q.Alt(0, q.Boy, 2.6f); }

    /// <summary>Düz kapak: çokgeni kulaktan keserek üçgenler.</summary>
    public static void Kapak(Mat m, Yol yol, float y, bool ust = true, float kay = 0f)
    {
        // İçe kaydırma köşe yarıçapından büyükse küçük yaylar ters döner; ters dönen kenarlar komşu doğruların kesişimiyle değişir
        int say = yol.P.Length - (yol.Kapali ? 1 : 0); var ham = new V2[say]; for (int i = 0; i < say; i++) ham[i] = yol.P[i] + yol.N[i] * kay; var ters = new bool[say];
        if (kay != 0) for (int i = 0; i < say; i++) { int j = (i + 1) % say; V2 o = yol.P[j] - yol.P[i]; ters[i] = o.LengthSquared() < 1e-7f ? V2.DistanceSquared(ham[i], ham[j]) > 1e-7f : V2.Dot(ham[j] - ham[i], o) <= 0; }
        var p = new List<V2>(); int bas = Array.FindIndex(ters, t => !t); if (bas < 0) bas = 0;
        for (int s0 = 0; s0 < say; s0++)
        {
            int i = (bas + 1 + s0) % say; V2 q = ham[i];
            if (ters[i])
            {
                int son = i, adim = 0; while (ters[son] && adim < say) { son = (son + 1) % say; adim++; }
                V2 a = ham[(i + say - 1) % say], u = q - a, c = ham[son], v = ham[(son + 1) % say] - c; float pay = u.X * v.Y - u.Y * v.X; q = Abs(pay) < 1e-6f ? (q + c) / 2 : a + u * (((c.X - a.X) * v.Y - (c.Y - a.Y) * v.X) / pay); s0 += adim;
            }
            if (p.Count == 0 || V2.DistanceSquared(p[^1], q) > 1e-7f) p.Add(q);
        }
        if (p.Count > 2 && V2.DistanceSquared(p[0], p[^1]) < 1e-7f) p.RemoveAt(p.Count - 1); if (p.Count < 3) return;
        V2 orta = default; foreach (V2 q in p) orta += q / p.Count; V3 w0 = F.P(new(orta.X, y, orta.Y)); Yuzey s = Sec(m, w0); _grup++; int ilk = s.P.Count; V3 n = V3.Normalize(F.D(ust ? V3.UnitY : -V3.UnitY));
        foreach (V2 q in p) { s.P.Add(F.P(new(q.X, y, q.Y))); s.N.Add(n); s.Uv.Add(q); s.Grup.Add(_grup); }
        static float Al(V2 a, V2 b, V2 c) => (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X); float alan = 0; for (int i = 0; i < p.Count; i++) { V2 a = p[i], b = p[(i + 1) % p.Count]; alan += a.X * b.Y - a.Y * b.X; }
        float yon = Sign(alan); var idx = Enumerable.Range(0, p.Count).ToList(); int bekci = 0;
        void Uc(int a, int b, int c) { V3 g = V3.Cross(s.P[ilk + b] - s.P[ilk + a], s.P[ilk + c] - s.P[ilk + a]); if (V3.Dot(g, n) < 0) (b, c) = (c, b); s.I.AddRange([ilk + a, ilk + b, ilk + c]); }
        while (idx.Count > 3 && bekci++ < 4000)
        {
            int best = -1; float iyi = -1;
            for (int i = 0; i < idx.Count; i++)
            {
                int a = idx[(i + idx.Count - 1) % idx.Count], b = idx[i], c = idx[(i + 1) % idx.Count]; float al = Al(p[a], p[b], p[c]) * yon; if (al <= 1e-9f) { if (Abs(al) <= 1e-9f) { best = i; break; } continue; }
                bool bos = true; foreach (int k in idx) if (k != a && k != b && k != c && Al(p[a], p[b], p[k]) * yon >= -1e-7f && Al(p[b], p[c], p[k]) * yon >= -1e-7f && Al(p[c], p[a], p[k]) * yon >= -1e-7f) { bos = false; break; }
                if (!bos) continue; float kal = al / (V2.DistanceSquared(p[a], p[c]) + 0.01f); if (kal > iyi) { iyi = kal; best = i; }
            }
            if (best < 0) break; { int a = idx[(best + idx.Count - 1) % idx.Count], b = idx[best], c = idx[(best + 1) % idx.Count]; if (Abs(Al(p[a], p[b], p[c])) > 1e-8f) Uc(a, b, c); idx.RemoveAt(best); }
        }
        if (idx.Count == 3) Uc(idx[0], idx[1], idx[2]);
    }

    /// <summary>Kenarı yuvarlatılmış levha ya da blok.</summary>
    public static void Levha(Mat m, Yol yol, float y0, float y1, float pah, Mat? ust = null, bool alt = true)
    {
        pah = Min(pah, (y1 - y0) * 0.49f); float ic = pah * 1.6f;
        Supur(m, yol, alt ? Kesit(pah, (-ic, y0), (0, y0), (0, y1), (-ic, y1)) : Kesit(pah, (0, y0), (0, y1), (-ic, y1))); Kapak(ust ?? m, yol, y1, true, -ic); if (alt) Kapak(m, yol, y0, false, -ic);
    }

    /// <summary>Bütün kenarları yuvarlak kutu.</summary>
    public static void Kutu(Mat m, V3 o, V3 b, float r = 0.04f, Fr? don = null, int n = 1)
    {
        if (Ince && r <= 0.03f)
        {   // Ince parçada pah görünmez: altı düz yüz yeter
            Fr e = F; F = F.In((don ?? Fr.Id) with { O = o }); V3 q = b * 0.5f; foreach ((V3 z, V3 x, V3 y) in new[] { (V3.UnitX, V3.UnitZ, V3.UnitY), (-V3.UnitX, V3.UnitZ, V3.UnitY), (V3.UnitY, V3.UnitX, V3.UnitZ), (V3.UnitZ, V3.UnitX, V3.UnitY) }.Concat(b.Z > 0.08f ? [(-V3.UnitZ, V3.UnitX, V3.UnitY)] : []).Concat(o.Y > 2.2f && b.Y < 0.2f ? [(-V3.UnitY, V3.UnitX, V3.UnitZ)] : []))
                Izgara(m, 2, 2, (i, j) => { V3 p = q * (z + x * (2 * i - 1) + y * (2 * j - 1)); return (p, z, new(V3.Dot(p, x), -V3.Dot(p, y))); }); F = e; return;
        }
        Fr eski = F; F = F.In((don ?? Fr.Id) with { O = o }); V3 h = b * 0.5f; r = Min(r, Min(h.X, Min(h.Y, h.Z)) * 0.98f); V3 ic = h - new V3(r);
        var w = new List<(float S, float A)>(); for (int i = 0; i <= n; i++) w.Add((-1, -45f + 45f * i / n)); for (int i = 0; i <= n; i++) w.Add((1, 45f * i / n));
        foreach ((V3 z, V3 x, V3 y) in new[] { (V3.UnitX, V3.UnitZ, V3.UnitY), (-V3.UnitX, V3.UnitZ, V3.UnitY), (V3.UnitY, V3.UnitX, V3.UnitZ), (-V3.UnitY, V3.UnitX, V3.UnitZ), (V3.UnitZ, V3.UnitX, V3.UnitY), (-V3.UnitZ, V3.UnitX, V3.UnitY) })
            Izgara(m, w.Count, w.Count, (i, j) => { V3 d = V3.Normalize(z + x * Tan(w[i].A * PI / 180f) + y * Tan(w[j].A * PI / 180f)); V3 p = z * V3.Dot(ic, V3.Abs(z)) + x * w[i].S * V3.Dot(ic, x) + y * w[j].S * V3.Dot(ic, y) + d * r; return (p, d, new(V3.Dot(p, x), -V3.Dot(p, y))); });
        F = eski;
    }

    /// <summary>Boru: noktalar boyunca, yarıçapı uca doğru değişebilir.</summary>
    public static void Boru(Mat m, IReadOnlyList<V3> p, Func<float, float> r, int n = 8)
    {
        var x = new V3[p.Count]; var y = new V3[p.Count]; V3 on = V3.UnitX; float[] s = new float[p.Count];
        for (int i = 0; i < p.Count; i++) { V3 d = V3.Normalize(p[Math.Min(i + 1, p.Count - 1)] - p[Math.Max(0, i - 1)]); if (Abs(V3.Dot(on, d)) > 0.95f) on = V3.UnitZ; x[i] = V3.Normalize(on - d * V3.Dot(on, d)); y[i] = V3.Cross(d, x[i]); on = x[i]; if (i > 0) s[i] = s[i - 1] + V3.Distance(p[i], p[i - 1]); }
        Izgara(m, n + 1, p.Count, (i, j) => { float w = Tau * i / n; V3 v = x[j] * Cos(w) + y[j] * Sin(w); float q = r(j / (p.Count - 1f)); return (p[j] + v * q, v, new(w * q, -s[j])); });
    }

    /// <summary>Dönel biçim: (yarıçap, yükseklik) kesiti, kenarları yuvarlatılır.</summary>
    public static void Donel(Mat m, V3 o, float yum, int n, params (float R, float Y)[] k)
    {
        Yol q = Yol.Yuvarla([.. k.Select(p => new V2(p.R, p.Y))], [yum], false);
        Izgara(m, n + 1, q.P.Length, (i, j) => { float w = Tau * i / n; V3 v = new(Cos(w), 0, Sin(w)); return (o + v * q.P[j].X + V3.UnitY * q.P[j].Y, v * q.N[j].X + V3.UnitY * q.N[j].Y, new(w * Max(q.P[j].X, 0.3f), -q.P[j].Y)); });
    }
    public static void Yumurta(Mat m, V3 o, V3 b, Fr? don = null, int n = 12) { Fr e = F; F = F.In((don ?? Fr.Id) with { O = o }); Izgara(m, n + 1, n / 2 + 1, (i, j) => { float w = Tau * i / n, t = PI * j / (n / 2f) - PI / 2; V3 v = new(Cos(w) * Cos(t), Sin(t), Sin(w) * Cos(t)); return (v * b, v / b, new(w, t)); }); F = e; }

    /// <summary>Duvardan taşan yumuşak saçak ya da balkon tabanı: derinlik yol boyunca değişir, dış kenarı yuvarlaktır.</summary>
    public static void Sacak(Mat m, Yol yol, float s0, float s1, Func<float, float> der, float ust, float kalin, Mat? altMat = null, Mat? ustMat = null, float adim = 0.45f, float orta = 0f)
    {
        const float U = 1.9f; Yol a = orta > 0 && s1 - s0 > 2 * U + 1 ? Yol.Ekle(yol.Alt(s0, s0 + U, adim), yol.Alt(s0 + U, s1 - U, orta), yol.Alt(s1 - U, s1, adim)) : yol.Alt(s0, s1, adim); int n = a.P.Length; float r = kalin / 2f; float D(int i) => der(Math.Clamp(a.S[i] / a.Boy, 0, 1));
        V3 Yatay(int i) { int p = Math.Max(0, i - 1), q = Math.Min(n - 1, i + 1); V2 t = new(-a.N[i].Y, a.N[i].X), g = a.P[q] + a.N[q] * D(q) - a.P[p] - a.N[p] * D(p); V2 v = g.LengthSquared() < 1e-8f ? a.N[i] : V2.Normalize(new V2(g.Y, -g.X)); if (V2.Dot(v, a.N[i]) < 0) v = -v; return new(v.X, 0, v.Y); }
        V3 Nokta(int i, float o, float y) { V2 q = a.P[i] + a.N[i] * o; return new(q.X, y, q.Y); }
        var yat = Enumerable.Range(0, n).Select(Yatay).ToArray(); int B = Ince ? 2 : 4;
        Izgara(m, n, B + 1, (i, j) => { float w = -PI / 2 + PI * j / B, q = Min(r, D(i)); V3 v = yat[i] * Cos(w) + V3.UnitY * Sin(w); return (Nokta(i, D(i) - q, ust - r) + yat[i] * q * Cos(w) + V3.UnitY * r * Sin(w), v, new(a.S[i], w * r)); });
        foreach ((float y, V3 v, Mat mm) in new[] { (ust, V3.UnitY, ustMat ?? m), (ust - kalin, -V3.UnitY, altMat ?? m) }) Izgara(mm, n, 3, (i, j) => { float o = j == 0 ? -0.05f : (D(i) - Min(r, D(i))) * j / 2f; return (Nokta(i, o, y), v, new(a.S[i], o)); });
    }
    /// <summary>Cam korkuluk: saçağın dış kenarını içerden izler; üstünde ince metal küpeşte.</summary>
    public static void Korkuluk(Mat cam, Mat metal, Yol yol, float s0, float s1, Func<float, float> der, float taban, float boy = 1.02f, float adim = 0.6f)
    {
        Yol a = yol.Alt(s0, s1, adim); V3 P(int i) { V2 q = a.P[i] + a.N[i] * Max(0.02f, der(Math.Clamp(a.S[i] / a.Boy, 0, 1)) - 0.10f); return new(q.X, taban, q.Y); }
        var p = Enumerable.Range(0, a.P.Length).Select(P).ToArray(); Izgara(cam, p.Length, 2, (i, j) => (p[i] + V3.UnitY * boy * j, new V3(a.N[i].X, 0, a.N[i].Y), new(a.S[i], j))); Boru(metal, [.. p.Select(q => q + V3.UnitY * boy)], _ => 0.028f, 6);
    }

    /// <summary>Çarpışma kutusu (dünya ekseninde ya da döndürülmüş).</summary>
    public static void Sert(string ad, V3 c, V3 b, Fr? t = null) { Fr f = F.In((t ?? Fr.Id) with { O = c }); Cisim.Add((ad, f.O, b, f)); }
    /// <summary>Yuvarlak köşeli bloğun çarpışması: artı biçiminde iki kutu, köşelerde dönük kutular.</summary>
    public static void SertYuvar(string ad, float x0, float z0, float x1, float z1, float y0, float y1, float[] r)
    {
        float h = y1 - y0, y = (y0 + y1) / 2, k = Math.Clamp(r.Max(), 0, Min(x1 - x0, z1 - z0) / 2); Sert(ad, new((x0 + x1) / 2, y, (z0 + z1) / 2), new(x1 - x0, h, Max(0.1f, z1 - z0 - 2 * k))); if (k < 0.05f) return; Sert(ad, new((x0 + x1) / 2, y, (z0 + z1) / 2), new(Max(0.1f, x1 - x0 - 2 * k), h, z1 - z0));
        (float X, float Z, int I)[] q = [(x0, z0, 0), (x1, z0, 1), (x1, z1, 2), (x0, z1, 3)]; foreach (var c in q) { float sx = c.X == x0 ? 1 : -1, sz = c.Z == z0 ? 1 : -1, rr = r[c.I % r.Length]; if (rr < k - 0.05f) { Sert(ad, new(c.X + sx * k / 2, y, c.Z + sz * k / 2), new(k, h, k)); if (rr < 0.5f) continue; } foreach (float w in rr > 1f ? new[] { 22.5f, 45f, 67.5f } : [45f]) Sert(ad, new(c.X + sx * k, y, c.Z + sz * k), new(k * 1.9f, h, k * 0.42f), Fr.Don(default, w * sx * sz * -1f)); }
    }
}
