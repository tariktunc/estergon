using System.Numerics;

/// <summary>
/// Dokusu hazır ağı doku adalarını koruyarak sadeleştirir. Köşeler taşınmaz, biri komşusunun üstüne kapanır; doku yeri, normal ve kemik ağırlığı
/// hedef köşeninkidir. Hata sekiz ölçülü (yer, doku, normal) karesel hatadır. Ardışık hedeflerle uzak ayrıntılar aynı ağdan çıkar.
/// </summary>
public sealed class Azalt
{
    const int D = 8, M = D * (D + 1) / 2; // Kare biçimin üst üçgeni
    sealed class Q
    {
        public readonly double[] A = new double[M], B = new double[D]; public double C;
        public void Ekle(Q o) { for (int i = 0; i < M; i++) A[i] += o.A[i]; for (int i = 0; i < D; i++) B[i] += o.B[i]; C += o.C; }
        public double Hata(double[] x) { double s = C; int k = 0; for (int i = 0; i < D; i++) { double t = 0; s += 2 * B[i] * x[i]; for (int j = i; j < D; j++, k++) t += (i == j ? 1 : 2) * A[k] * x[j]; s += t * x[i]; } return Math.Max(0, s); }
        public static Q Ucgen(double[] p, double[] q, double[] r, double w)
        {
            var e1 = new double[D]; var e2 = new double[D]; double l = 0; for (int i = 0; i < D; i++) { e1[i] = q[i] - p[i]; l += e1[i] * e1[i]; } l = Math.Sqrt(l) + 1e-30; for (int i = 0; i < D; i++) e1[i] /= l;
            double d = 0; for (int i = 0; i < D; i++) { e2[i] = r[i] - p[i]; d += e2[i] * e1[i]; } l = 0; for (int i = 0; i < D; i++) { e2[i] -= d * e1[i]; l += e2[i] * e2[i]; } l = Math.Sqrt(l) + 1e-30; for (int i = 0; i < D; i++) e2[i] /= l;
            double p1 = 0, p2 = 0, pp = 0; for (int i = 0; i < D; i++) { p1 += p[i] * e1[i]; p2 += p[i] * e2[i]; pp += p[i] * p[i]; } var s = new Q(); int k = 0;
            for (int i = 0; i < D; i++) { for (int j = i; j < D; j++, k++) s.A[k] = w * ((i == j ? 1 : 0) - e1[i] * e1[j] - e2[i] * e2[j]); s.B[i] = w * (p1 * e1[i] + p2 * e2[i] - p[i]); } s.C = w * (pp - p1 * p1 - p2 * p2); return s;
        }
        public static Q Duzlem(Vector3 n, Vector3 p, double w) { var s = new Q(); double d = -Vector3.Dot(n, p); double[] v = [n.X, n.Y, n.Z]; int k = 0; for (int i = 0; i < D; i++) { for (int j = i; j < D; j++, k++) if (j < 3) s.A[k] = w * v[i] * v[j]; if (i < 3) s.B[i] = w * v[i] * d; } s.C = w * d * d; return s; }
    }
    // Kama: bir köşenin bir doku adasındaki hâli
    readonly List<Vector3> n = []; readonly List<Vector2> t = []; readonly List<int> kos = [], ada = [], kay = []; readonly List<Q> q = []; readonly List<double[]> x = [];
    readonly Vector3[] P; readonly int[] F; readonly bool[] olu; readonly List<int>[] yuz; readonly Q[] kq; readonly float[] onem; readonly int[] damga; readonly bool[] yok; readonly float dUv; readonly float dN; int canli;
    readonly List<int>[] adaYuz; readonly Vector2[] asilT; readonly int[] asilF; readonly Ag g;
    public int Canli => canli;

    double[] Oz(int k) => [P[kos[k]].X, P[kos[k]].Y, P[kos[k]].Z, t[k].X * dUv, t[k].Y * dUv, n[k].X * dN, n[k].Y * dN, n[k].Z * dN];
    int Kama(int kose, Vector2 uv, Vector3 nn, int a, int kaynak) { kos.Add(kose); t.Add(uv); n.Add(nn); ada.Add(a); kay.Add(kaynak); q.Add(new Q()); x.Add([]); x[^1] = Oz(kos.Count - 1); return kos.Count - 1; }

    /// <param name="ad">Üçgen başına doku adası.</param>
    /// <param name="om">Köşe başına hata çarpanı.</param>
    /// <param name="uvOlc">Dokunun metre karşılığı (doku yeri × bu = metre).</param>
    public Azalt(Ag ag, int[] ad, float[] om, float uvOlc, float uvPay = .35f, float nPay = .012f)
    {
        g = ag; dUv = uvOlc * uvPay; dN = nPay; int nf = g.F.Length / 3; var yer = new Dictionary<(int, int, int), int>(); var p = new List<Vector3>(); var ob = new List<float>(); var kose = new int[g.P.Length];
        for (int i = 0; i < g.P.Length; i++) { var k = ((int)MathF.Round(g.P[i].X * 4e4f), (int)MathF.Round(g.P[i].Y * 4e4f), (int)MathF.Round(g.P[i].Z * 4e4f)); if (!yer.TryGetValue(k, out kose[i])) { yer[k] = kose[i] = p.Count; p.Add(g.P[i]); ob.Add(om[i]); } }
        P = [.. p]; onem = [.. ob]; F = new int[nf * 3]; olu = new bool[nf]; yuz = new List<int>[P.Length]; for (int i = 0; i < P.Length; i++) yuz[i] = new(8); kq = new Q[P.Length]; for (int i = 0; i < P.Length; i++) kq[i] = new Q(); damga = new int[P.Length]; yok = new bool[P.Length];
        asilT = g.T; asilF = g.F; adaYuz = new List<int>[ad.Max() + 1]; for (int i = 0; i < adaYuz.Length; i++) adaYuz[i] = [];
        var kosKama = new List<int>[P.Length]; for (int i = 0; i < P.Length; i++) kosKama[i] = new(4);
        for (int f = 0; f < nf; f++)
        {
            adaYuz[ad[f]].Add(f); for (int k = 0; k < 3; k++) { int v = g.F[f * 3 + k], c = kose[v], bul = -1; foreach (int w in kosKama[c]) if (ada[w] == ad[f] && (t[w] - g.T[v]).LengthSquared() < 1e-9f && Vector3.Dot(n[w], g.N[v]) > .985f) { bul = w; break; } if (bul < 0) { bul = Kama(c, g.T[v], g.N[v], ad[f], v); kosKama[c].Add(bul); } F[f * 3 + k] = bul; }
            int a = kos[F[f * 3]], b = kos[F[f * 3 + 1]], d = kos[F[f * 3 + 2]]; if (a == b || b == d || a == d) { olu[f] = true; continue; } canli++; yuz[a].Add(f); yuz[b].Add(f); yuz[d].Add(f);
            var nn = Vector3.Cross(P[b] - P[a], P[d] - P[a]); float al = nn.Length() / 2; if (al < 1e-12f) continue; var s = Q.Ucgen(x[F[f * 3]], x[F[f * 3 + 1]], x[F[f * 3 + 2]], al / 3); for (int k = 0; k < 3; k++) q[F[f * 3 + k]].Ekle(s);
        }
        // Açık kenarlar ve doku dikişleri yerinde kalmaya çalışır.
        var kenar = new Dictionary<(int, int), (int, int, int)>(); for (int f = 0; f < nf; f++) if (!olu[f]) for (int k = 0; k < 3; k++) { int wa = F[f * 3 + k], wb = F[f * 3 + (k + 1) % 3], a = kos[wa], b = kos[wb]; bool ters = a > b; var e = ters ? (b, a) : (a, b); if (ters) (wa, wb) = (wb, wa); if (!kenar.TryGetValue(e, out var o)) kenar[e] = (f, wa, wb); else if (o.Item1 >= 0 && o.Item2 == wa && o.Item3 == wb) kenar[e] = (-1, 0, 0); else if (o.Item1 >= 0) kenar[e] = (-2 - f, o.Item2, o.Item3); }
        foreach (var ((a, b), (f0, _, _)) in kenar)
        {
            if (f0 == -1) continue; bool acik = f0 >= 0; int f = acik ? f0 : -2 - f0; var e = P[b] - P[a]; float l = e.Length(); if (l < 1e-9f) continue; var fn = Vector3.Cross(P[kos[F[f * 3 + 1]]] - P[kos[F[f * 3]]], P[kos[F[f * 3 + 2]]] - P[kos[F[f * 3]]]); if (fn.LengthSquared() < 1e-20f) continue;
            var pn = Vector3.Normalize(Vector3.Cross(e, fn)); var s = Q.Duzlem(pn, P[a], l * l * (acik ? .8 : .25)); kq[a].Ekle(s); kq[b].Ekle(s);
        }
    }
    readonly Dictionary<int, int> es = []; readonly HashSet<int> kom = [], kb = [];

    /// <summary>u köşesinin kamalarının v üstündeki karşılıkları: -1 ise ada v'ye uzanmıyor.</summary>
    void Esle(int u, int v)
    {
        es.Clear(); foreach (int f in yuz[u]) { int wu = -1, wv = -1; for (int k = 0; k < 3; k++) { int w = F[f * 3 + k]; if (kos[w] == u) wu = w; else if (kos[w] == v) wv = w; } if (wv >= 0) es[wu] = wv; }
        foreach (int f in yuz[u]) for (int k = 0; k < 3; k++) { int w = F[f * 3 + k]; if (kos[w] != u || es.ContainsKey(w)) continue; int bul = -1; foreach (var (a, b) in es) if (b >= 0 && ada[a] == ada[w] && (t[a] - t[w]).LengthSquared() < 1e-9f) { bul = b; break; } es[w] = bul; }
    }
    double Bedel(int u, int v)
    {
        Esle(u, v); double s = kq[u].Hata(Yer(P[v])) + kq[v].Hata(Yer(P[v])); float boy = (P[u] - P[v]).LengthSquared();
        foreach (var (a, b) in es)
        {
            if (b >= 0) { var h = (double[])x[b].Clone(); if (Vector3.Dot(n[a], n[b]) < .8f) { h[5] = x[a][5]; h[6] = x[a][6]; h[7] = x[a][7]; } s += q[a].Hata(h); }
            else { var h = (double[])x[a].Clone(); h[0] = P[v].X; h[1] = P[v].Y; h[2] = P[v].Z; double al = 0; foreach (int f in yuz[u]) if (F[f * 3] == a || F[f * 3 + 1] == a || F[f * 3 + 2] == a) al += Vector3.Cross(P[kos[F[f * 3 + 1]]] - P[kos[F[f * 3]]], P[kos[F[f * 3 + 2]]] - P[kos[F[f * 3]]]).Length() / 6; s += q[a].Hata(h) + boy * .35 * al; }
        }
        foreach (int f in yuz[v]) for (int k = 0; k < 3; k++) { int w = F[f * 3 + k]; if (kos[w] == v) s += q[w].Hata(x[w]) / Math.Max(1, yuz[v].Count) ; }
        return (s + 1e-10 * boy) * MathF.Max(onem[u], onem[v]);
    }
    static double[] Yer(Vector3 p) => [p.X, p.Y, p.Z, 0, 0, 0, 0, 0];

    bool Olmaz(int u, int v)
    {
        kom.Clear(); int ortak = 0; foreach (int f in yuz[u]) { bool var_ = false; for (int k = 0; k < 3; k++) { int c = kos[F[f * 3 + k]]; if (c == v) var_ = true; if (c != u) kom.Add(c); } if (var_) ortak++; }
        kb.Clear(); foreach (int f in yuz[v]) for (int k = 0; k < 3; k++) { int c = kos[F[f * 3 + k]]; if (c != v && c != u && kom.Contains(c)) kb.Add(c); } if (kb.Count > ortak) return true;
        foreach (int f in yuz[u])
        {
            int a = kos[F[f * 3]], b = kos[F[f * 3 + 1]], c = kos[F[f * 3 + 2]]; if (a == v || b == v || c == v) continue; Vector3 n0 = Vector3.Cross(P[b] - P[a], P[c] - P[a]), A = a == u ? P[v] : P[a], B = b == u ? P[v] : P[b], C = c == u ? P[v] : P[c], n1 = Vector3.Cross(B - A, C - A); float l0 = n0.Length(), l1 = n1.Length();
            if (l1 < 1e-11f || Vector3.Dot(n0, n1) < .3f * l0 * l1) return true; float en = MathF.Max((B - A).LengthSquared(), MathF.Max((C - A).LengthSquared(), (C - B).LengthSquared())); if (l1 < .02f * en && l1 / en < .7f * l0 / MathF.Max(1e-20f, MathF.Max((P[b] - P[a]).LengthSquared(), MathF.Max((P[c] - P[a]).LengthSquared(), (P[c] - P[b]).LengthSquared())))) return true;
        }
        return false;
    }

    /// <summary>Ada dışına düşen doku yerini adanın en yakın noktasına çeker.</summary>
    Vector2 Adada(int a, Vector2 p)
    {
        float en = 9e9f; Vector2 r = p; foreach (int f in adaYuz[a])
        {
            Vector2 A = asilT[asilF[f * 3]], B = asilT[asilF[f * 3 + 1]], C = asilT[asilF[f * 3 + 2]]; float d = (B.X - A.X) * (C.Y - A.Y) - (B.Y - A.Y) * (C.X - A.X); if (MathF.Abs(d) > 1e-14f) { var o = p - A; float u = (o.X * (C.Y - A.Y) - o.Y * (C.X - A.X)) / d, v = ((B.X - A.X) * o.Y - (B.Y - A.Y) * o.X) / d; if (u >= 0 && v >= 0 && u + v <= 1) return p; }
            foreach (var (s, e) in new[] { (A, B), (B, C), (C, A) }) { var k = e - s; float z = Math.Clamp(Vector2.Dot(p - s, k) / MathF.Max(k.LengthSquared(), 1e-20f), 0, 1); var m = s + k * z; float u = (m - p).LengthSquared(); if (u < en) { en = u; r = m; } }
        }
        return r;
    }
    Vector2 Uzat(int w, int u, int v)
    {
        float en = 0; Vector2 r = t[w]; foreach (int f in yuz[u])
        {
            int a = F[f * 3], b = F[f * 3 + 1], c = F[f * 3 + 2]; if (a != w && b != w && c != w) continue; Vector3 e1 = P[kos[b]] - P[kos[a]], e2 = P[kos[c]] - P[kos[a]]; float al = Vector3.Cross(e1, e2).Length(); if (al <= en) continue; en = al;
            float d11 = Vector3.Dot(e1, e1), d12 = Vector3.Dot(e1, e2), d22 = Vector3.Dot(e2, e2), z = d11 * d22 - d12 * d12; if (z < 1e-20f) continue; var o = P[v] - P[kos[a]]; float y1 = Vector3.Dot(o, e1), y2 = Vector3.Dot(o, e2), k1 = (d22 * y1 - d12 * y2) / z, k2 = (d11 * y2 - d12 * y1) / z; r = t[a] + (t[b] - t[a]) * k1 + (t[c] - t[a]) * k2;
        }
        return Adada(ada[w], r);
    }

    void Kapat(int u, int v)
    {
        Esle(u, v); var yeni = new Dictionary<int, int>();
        foreach (var (a, b) in es)
        {
            int h = b; if (b < 0) h = Kama(v, Uzat(a, u, v), n[a], ada[a], kay[a]);
            else if (Vector3.Dot(n[a], n[b]) < .8f) { h = -1; float iyi = .8f; foreach (int f in yuz[v]) for (int k = 0; k < 3; k++) { int w = F[f * 3 + k]; if (kos[w] == v && ada[w] == ada[b] && (t[w] - t[b]).LengthSquared() < 1e-9f) { float d = Vector3.Dot(n[w], n[a]); if (d > iyi) { iyi = d; h = w; } } } if (h < 0) h = Kama(v, t[b], n[a], ada[b], kay[b]); }
            yeni[a] = h; q[h].Ekle(q[a]);
        }
        kq[v].Ekle(kq[u]); onem[v] = MathF.Max(onem[u], onem[v]); yok[u] = true;
        foreach (int f in yuz[u]) { if (olu[f]) continue; bool var_ = false; for (int k = 0; k < 3; k++) if (kos[F[f * 3 + k]] == v) var_ = true; if (var_) { olu[f] = true; canli--; continue; } for (int k = 0; k < 3; k++) if (yeni.TryGetValue(F[f * 3 + k], out int h) && kos[F[f * 3 + k]] == u) F[f * 3 + k] = h; yuz[v].Add(f); }
        yuz[u].Clear(); yuz[v].RemoveAll(f => olu[f]);
    }

    /// <summary>Küçük kopuk parçaları (vida, toka) siler.</summary>
    public int Ufak(float boy)
    {
        var et = new int[P.Length]; Array.Fill(et, -1); int sil = 0; var y = new Stack<int>(); for (int s = 0; s < P.Length; s++)
        {
            if (et[s] >= 0 || yok[s] || yuz[s].Count == 0) continue; var l = new List<int>(); et[s] = s; y.Push(s); while (y.Count > 0) { int c = y.Pop(); l.Add(c); foreach (int f in yuz[c]) for (int k = 0; k < 3; k++) { int o = kos[F[f * 3 + k]]; if (et[o] < 0) { et[o] = s; y.Push(o); } } }
            Vector3 lo = new(9e9f), hi = new(-9e9f); foreach (int c in l) { lo = Vector3.Min(lo, P[c]); hi = Vector3.Max(hi, P[c]); } if ((hi - lo).Length() > boy) continue;
            foreach (int c in l) { foreach (int f in yuz[c]) if (!olu[f]) { olu[f] = true; canli--; sil++; } yuz[c].Clear(); yok[c] = true; }
        }
        return sil;
    }

    public double Yap(int hedef)
    {
        var pq = new PriorityQueue<(int, int, int, int), double>(); double son = 0;
        void Koy(int a, int b) { pq.Enqueue((a, b, damga[a], damga[b]), Bedel(a, b)); pq.Enqueue((b, a, damga[b], damga[a]), Bedel(b, a)); }
        var gor = new HashSet<(int, int)>(); for (int f = 0; f < olu.Length; f++) if (!olu[f]) for (int k = 0; k < 3; k++) { int a = kos[F[f * 3 + k]], b = kos[F[f * 3 + (k + 1) % 3]]; if (gor.Add(a < b ? (a, b) : (b, a))) Koy(a, b); }
        var cevre = new HashSet<int>(); while (canli > hedef && pq.TryDequeue(out var e, out double be))
        {
            (int u, int v, int du, int dv) = e; if (yok[u] || yok[v] || damga[u] != du || damga[v] != dv || Olmaz(u, v)) continue; Kapat(u, v); son = be; damga[v]++;
            cevre.Clear(); foreach (int f in yuz[v]) for (int k = 0; k < 3; k++) { int c = kos[F[f * 3 + k]]; if (c != v) { cevre.Add(c); yuz[c].RemoveAll(z => olu[z]); } } foreach (int c in cevre) Koy(v, c);
        }
        return Math.Sqrt(son);
    }
    /// <summary>Kalan üçgenler. Köşeler ortak listeye eklenir: ayrıntı düzeyleri aynı köşeleri paylaşır.</summary>
    public int[] Topla(Dictionary<int, int> yeni, List<(Vector3 P, Vector3 N, Vector2 T, int Kaynak)> kose)
    {
        var f2 = new List<int>(); for (int f = 0; f < olu.Length; f++) if (!olu[f]) for (int k = 0; k < 3; k++) { int w = F[f * 3 + k]; if (!yeni.TryGetValue(w, out int i)) { yeni[w] = i = kose.Count; kose.Add((P[kos[w]], n[w], t[w], KoseKaynagi(kos[w], kay[w]))); } f2.Add(i); } return [.. f2];
    }
    int KoseKaynagi(int c, int k) => (g.P[k] - P[c]).LengthSquared() < 1e-8f ? k : AsilKose(c); Dictionary<int, int>? ak;
    int AsilKose(int c) { if (ak is null) { ak = []; var yer = new Dictionary<Vector3, int>(); for (int i = 0; i < g.P.Length; i++) yer.TryAdd(g.P[i], i); for (int i = 0; i < P.Length; i++) ak[i] = yer[P[i]]; } return ak[c]; }
}
