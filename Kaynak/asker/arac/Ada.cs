using System.Numerics;

/// <summary>Ağı doku adalarına böler, az gerilmeyle açar ve tek karede yerleştirir.</summary>
public sealed class Ada
{
    public int[] Yuz = []; public Vector2[] Uv = []; public int[] Kose = []; public float Kat = 1; // Kose: yereldeki köşenin ağdaki sırası; F: yerel üçgenler
    public int[] F = []; public (float, float, float) Hata;

    public static List<Ada> Bol(Ag g, int sayi, Func<Vector3, Vector3, int> bolge, Func<Vector3, float> kat, Action<string> yaz)
    {
        int nf = g.F.Length / 3; var n = new Vector3[nf]; var m = new Vector3[nf]; var al = new float[nf]; for (int t = 0; t < nf; t++) { Vector3 a = g.P[g.F[t * 3]], b = g.P[g.F[t * 3 + 1]], c = g.P[g.F[t * 3 + 2]], k = Vector3.Cross(b - a, c - a); al[t] = k.Length() / 2; n[t] = al[t] > 1e-12f ? k / (2 * al[t]) : Vector3.UnitY; m[t] = (a + b + c) / 3; }
        var kenar = new Dictionary<(int, int), List<int>>(); for (int t = 0; t < nf; t++) for (int k = 0; k < 3; k++) { int a = g.F[t * 3 + k], b = g.F[t * 3 + (k + 1) % 3]; var e = a < b ? (a, b) : (b, a); if (!kenar.TryGetValue(e, out var l)) kenar[e] = l = []; l.Add(t); }
        var kom = new List<int>[nf]; for (int t = 0; t < nf; t++) kom[t] = []; foreach (var l in kenar.Values) if (l.Count == 2) { kom[l[0]].Add(l[1]); kom[l[1]].Add(l[0]); }
        // Yumuşatılmış yüz yönü: küçük cep ve kayışlar adaları parçalamasın.
        var ns = (Vector3[])n.Clone(); for (int i = 0; i < 6; i++) { var y = new Vector3[nf]; for (int t = 0; t < nf; t++) { y[t] = ns[t] * al[t]; foreach (int k in kom[t]) y[t] += ns[k] * al[k]; y[t] = Vector3.Normalize(y[t] + new Vector3(1e-12f)); } ns = y; }
        var bg = new int[nf]; for (int t = 0; t < nf; t++) bg[t] = bolge(m[t], ns[t]);
        // Bölge içinde kopuk küçük parçaları komşu bölgeye kat.
        for (int tur = 0; tur < 12; tur++) { var et = Bilesen(nf, kom, bg); var say = new Dictionary<int, float>(); for (int t = 0; t < nf; t++) say[et[t]] = say.GetValueOrDefault(et[t]) + al[t]; int d = 0; for (int t = 0; t < nf; t++) if (say[et[t]] < .0035f) { var oy = kom[t].Where(k => bg[k] != bg[t]).ToArray(); if (oy.Length > 0) { bg[t] = bg[oy[0]]; d++; } } if (d == 0) break; }
        var nd = new Dictionary<string, int>(); var sonuc = new List<Ada>(); var kuyruk = new Queue<int[]>(); { var et = Bilesen(nf, kom, bg); foreach (var gr in Enumerable.Range(0, nf).GroupBy(t => et[t])) kuyruk.Enqueue([.. gr]); } yaz($"bölge parçası {kuyruk.Count}"); int bolunen = 0;
        while (kuyruk.Count > 0)
        {
            var yuz = kuyruk.Dequeue(); var a = new Ada { Yuz = yuz }; a.Kes(g, m); string? neden = a.Disk() ? a.Ac(g, n, al) : "disk değil"; if (Environment.GetEnvironmentVariable("ADA") is not null && yuz.Length > 150) yaz($"{yuz.Length} {neden} {a.Hata}"); if (neden is not null && yuz.Length == 1) { Vector3 q0 = g.P[g.F[yuz[0] * 3]], q1 = g.P[g.F[yuz[0] * 3 + 1]] - q0, q2 = g.P[g.F[yuz[0] * 3 + 2]] - q0; float l1 = MathF.Max(q1.Length(), 1e-6f), cx = Vector3.Dot(q1, q2) / l1; a.F = [0, 1, 2]; a.Kose = [g.F[yuz[0] * 3], g.F[yuz[0] * 3 + 1], g.F[yuz[0] * 3 + 2]]; a.Uv = [new(0, 0), new(l1, 0), new(cx, MathF.Max(MathF.Sqrt(MathF.Max(0, q2.LengthSquared() - cx * cx)), 1e-5f))]; neden = null; }
            if (neden is not null && yuz.Length < 4) { foreach (int t in yuz) kuyruk.Enqueue([t]); continue; }
            if (neden is null) { float w = 0, s = 0; foreach (int t in yuz) { w += al[t]; s += al[t] * kat(m[t]); } a.Kat = s / MathF.Max(w, 1e-9f); sonuc.Add(a); continue; }
            if (neden is "üst üste" or "ters" && a.Ayikla(kom, al) is { } parca) { foreach (var p in parca) kuyruk.Enqueue(p); float w = 0, s = 0; foreach (int t in a.Yuz) { w += al[t]; s += al[t] * kat(m[t]); } a.Kat = s / MathF.Max(w, 1e-9f); sonuc.Add(a); nd["ayıklanan"] = nd.GetValueOrDefault("ayıklanan") + 1; continue; }
            bolunen++; { string ek = neden + (yuz.Length < 12 ? " (küçük)" : ""); nd[ek] = nd.GetValueOrDefault(ek) + 1; } foreach (var p in Ikiye(yuz, ns, m, al, kom)) kuyruk.Enqueue(p);
        }
        yaz("boylar " + string.Join(" ", sonuc.Select(a => a.Yuz.Length).OrderDescending())); yaz($"ada {sonuc.Count}, bölünen {bolunen} ({string.Join(", ", nd)})"); return sonuc;
    }
    static int[] Bilesen(int nf, List<int>[] kom, int[] bg) { var et = new int[nf]; Array.Fill(et, -1); int c = 0; var y = new Stack<int>(); for (int s = 0; s < nf; s++) { if (et[s] >= 0) continue; et[s] = c; y.Push(s); while (y.Count > 0) { int t = y.Pop(); foreach (int k in kom[t]) if (et[k] < 0 && bg[k] == bg[s]) { et[k] = c; y.Push(k); } } c++; } return et; }
    static IEnumerable<int[]> Ikiye(int[] yuz, Vector3[] n, Vector3[] m, float[] al, List<int>[] kom)
    {
        var ic = new HashSet<int>(yuz); var orta = yuz.Aggregate(Vector3.Zero, (s, t) => s + m[t]) / yuz.Length; int A = yuz.MaxBy(t => (m[t] - orta).LengthSquared()), B = yuz.MaxBy(t => (m[t] - m[A]).Length() + .15f * (1 - Vector3.Dot(n[t], n[A]))); var bg = new Dictionary<int, int>();
        for (int tur = 0; tur < 5; tur++)
        {
            bg.Clear(); Vector3 na = n[A], nb = n[B]; var pq = new PriorityQueue<(int, int), float>(); pq.Enqueue((A, 0), 0); pq.Enqueue((B, 1), 0); var mes = new Dictionary<int, float>();
            while (pq.TryDequeue(out var e, out float d)) { if (!bg.TryAdd(e.Item1, e.Item2)) continue; foreach (int k in kom[e.Item1]) if (ic.Contains(k) && !bg.ContainsKey(k)) pq.Enqueue((k, e.Item2), d + (m[k] - m[e.Item1]).Length() * (1 + 3 * (1 - Vector3.Dot(n[k], e.Item2 == 0 ? na : nb)))); }
            foreach (int q in new[] { 0, 1 }) { var g = bg.Where(p => p.Value == q).Select(p => p.Key).ToArray(); if (g.Length == 0) continue; var o = g.Aggregate(Vector3.Zero, (s, t) => s + m[t]) / g.Length; int y = g.MinBy(t => (m[t] - o).LengthSquared()); if (q == 0) A = y; else B = y; } if (A == B) break;
        }
        foreach (int q in new[] { 0, 1 }) { var g = yuz.Where(t => bg.GetValueOrDefault(t, 0) == q).ToArray(); if (g.Length == 0) continue; var ic2 = new HashSet<int>(g); while (ic2.Count > 0) { var y = new Stack<int>(); var c = new List<int>(); int s = ic2.First(); ic2.Remove(s); y.Push(s); while (y.Count > 0) { int t = y.Pop(); c.Add(t); foreach (int k in kom[t]) if (ic2.Remove(k)) y.Push(k); } yield return [.. c]; } }
    }
    void Yerel(Ag g) { var ad = new Dictionary<int, int>(); var l = new List<int>(); F = new int[Yuz.Length * 3]; for (int i = 0; i < Yuz.Length; i++) for (int k = 0; k < 3; k++) { int v = g.F[Yuz[i] * 3 + k]; if (!ad.TryGetValue(v, out int y)) { ad[v] = y = l.Count; l.Add(v); } F[i * 3 + k] = y; } Kose = [.. l]; }
    /// <summary>Delikli ya da kulplu parçayı en az dikişle kesip tek parça düz yaprağa çevirir.</summary>
    void Kes(Ag g, Vector3[] m)
    {
        int nt = Yuz.Length; var ke = new Dictionary<(int, int), List<int>>(); for (int t = 0; t < nt; t++) for (int k = 0; k < 3; k++) { int a = g.F[Yuz[t] * 3 + k], b = g.F[Yuz[t] * 3 + (k + 1) % 3]; var e = a < b ? (a, b) : (b, a); if (!ke.TryGetValue(e, out var l)) ke[e] = l = []; l.Add(t); }
        var kom = new List<(int, (int, int))>[nt]; for (int t = 0; t < nt; t++) kom[t] = []; foreach (var (e, l) in ke) if (l.Count == 2) { kom[l[0]].Add((l[1], e)); kom[l[1]].Add((l[0], e)); }
        // Yüzleri ortadan dışa doğru birbirine bağla; bağlanmayan kenarların çıkmaz dalları silinince geriye gerekli kesik kalır.
        var orta = Yuz.Aggregate(Vector3.Zero, (s, t) => s + m[t]) / nt; int kok = Enumerable.Range(0, nt).MinBy(t => (m[Yuz[t]] - orta).LengthSquared()); var bag = new HashSet<(int, int)>(); var gor = new bool[nt]; var pq = new PriorityQueue<(int, (int, int)), float>(); pq.Enqueue((kok, (-1, -1)), 0);
        while (pq.TryDequeue(out var x, out float d)) { if (gor[x.Item1]) continue; gor[x.Item1] = true; if (x.Item2.Item1 >= 0) bag.Add(x.Item2); foreach (var (k, e) in kom[x.Item1]) if (!gor[k]) pq.Enqueue((k, e), d + (m[Yuz[k]] - m[Yuz[x.Item1]]).Length()); }
        var kes = new HashSet<(int, int)>(ke.Keys.Where(e => !bag.Contains(e))); var der = new Dictionary<int, List<(int, int)>>(); foreach (var e in kes) foreach (int v in new[] { e.Item1, e.Item2 }) { if (!der.TryGetValue(v, out var l)) der[v] = l = []; l.Add(e); }
        var y = new Stack<int>(der.Keys); while (y.Count > 0) { int v = y.Pop(); var l = der[v]; if (l.Count != 1 || ke[l[0]].Count != 2) continue; var e = l[0]; kes.Remove(e); l.Clear(); int o = e.Item1 == v ? e.Item2 : e.Item1; der[o].Remove(e); y.Push(o); }
        var ata = Enumerable.Range(0, nt * 3).ToArray(); int B(int i) { while (ata[i] != i) i = ata[i] = ata[ata[i]]; return i; } int Kos(int t, int v) { for (int k = 0; k < 3; k++) if (g.F[Yuz[t] * 3 + k] == v) return t * 3 + k; return -1; }
        foreach (var (e, l) in ke) if (l.Count == 2 && !kes.Contains(e)) foreach (int v in new[] { e.Item1, e.Item2 }) ata[B(Kos(l[0], v))] = B(Kos(l[1], v));
        var ad = new Dictionary<int, int>(); var ks = new List<int>(); F = new int[nt * 3]; for (int i = 0; i < nt * 3; i++) { int r = B(i); if (!ad.TryGetValue(r, out int n)) { ad[r] = n = ks.Count; ks.Add(g.F[Yuz[i / 3] * 3 + i % 3]); } F[i] = n; } Kose = [.. ks];
    }
    List<int>? sinir;
    bool Disk()
    {
        var e = new Dictionary<(int, int), int>(); for (int i = 0; i < F.Length; i += 3) for (int k = 0; k < 3; k++) { int a = F[i + k], b = F[i + (k + 1) % 3]; if (!e.TryAdd((a, b), i)) return false; }
        var son = new Dictionary<int, int>(); foreach (var (a, b) in e.Keys) if (!e.ContainsKey((b, a))) if (!son.TryAdd(a, b)) return false; if (son.Count == 0) return false;
        int kn = e.Count(k => k.Key.Item1 < k.Key.Item2 || !e.ContainsKey((k.Key.Item2, k.Key.Item1))); if (Kose.Length - kn + F.Length / 3 != 1) return false;
        sinir = []; int s = son.Keys.First(), v = s; do { sinir.Add(v); v = son[v]; } while (v != s && sinir.Count <= son.Count); return sinir.Count == son.Count;
    }
    /// <summary>Çembere gererek başlar, sonra üçgenleri gerçek biçimine yaklaştırır (ARAP). Olmazsa nedenini döner.</summary>
    string? Ac(Ag g, Vector3[] n, float[] al)
    {
        int nv = Kose.Length, nt = Yuz.Length; var P = Kose.Select(v => g.P[v]).ToArray(); float alan = Yuz.Sum(t => al[t]);
        var ag = new Dictionary<(int, int), double>(); double Kot(Vector3 u, Vector3 v) { double c = Vector3.Dot(u, v), s = Vector3.Cross(u, v).Length(); return Math.Clamp(c / Math.Max(s, 1e-12), .02, 20); }
        var yer = new Vector2[nt * 3]; var kot = new double[nt * 3];
        for (int t = 0; t < nt; t++) { int a = F[t * 3], b = F[t * 3 + 1], c = F[t * 3 + 2]; Vector3 e1 = P[b] - P[a], e2 = P[c] - P[a]; float l = e1.Length(); var x = e1 / MathF.Max(l, 1e-9f); float cx = Vector3.Dot(e2, x); yer[t * 3 + 1] = new(l, 0); yer[t * 3 + 2] = new(cx, (e2 - x * cx).Length()); for (int k = 0; k < 3; k++) { int i = F[t * 3 + k], j = F[t * 3 + (k + 1) % 3], o = F[t * 3 + (k + 2) % 3]; kot[t * 3 + k] = Kot(P[i] - P[o], P[j] - P[o]) / 2; } }
        for (int t = 0; t < nt; t++) for (int k = 0; k < 3; k++) { int i = F[t * 3 + k], j = F[t * 3 + (k + 1) % 3]; ag[(i, j)] = ag.GetValueOrDefault((i, j)) + kot[t * 3 + k]; ag[(j, i)] = ag.GetValueOrDefault((j, i)) + kot[t * 3 + k]; }
        var kom = new List<(int, double)>[nv]; for (int i = 0; i < nv; i++) kom[i] = []; foreach (var (k, w) in ag) kom[k.Item1].Add((k.Item2, w)); var kos = new double[nv]; for (int i = 0; i < nv; i++) kos[i] = kom[i].Sum(k => k.Item2);
        // Başlangıç: sınır çembere, içi eşit ağırlıklı ortalama (Tutte: ters dönme olmaz).
        var u = new Vector2[nv]; var sab = new bool[nv]; float cev = 0; for (int i = 0; i < sinir!.Count; i++) cev += (P[sinir[i]] - P[sinir[(i + 1) % sinir.Count]]).Length(); float r = MathF.Sqrt(alan / MathF.PI), y0 = 0; for (int i = 0; i < sinir.Count; i++) { float an = y0 / cev * MathF.Tau; u[sinir[i]] = new(r * MathF.Cos(an), r * MathF.Sin(an)); sab[sinir[i]] = true; y0 += (P[sinir[i]] - P[sinir[(i + 1) % sinir.Count]]).Length(); }
        for (int i = 0; i < 600; i++) { float enb = 0; for (int v = 0; v < nv; v++) { if (sab[v]) continue; var s = Vector2.Zero; foreach (var (k, _) in kom[v]) s += u[k]; s /= kom[v].Count; var y = u[v] + (s - u[v]) * 1.7f; enb = MathF.Max(enb, (y - u[v]).Length()); u[v] = y; } if (enb < 1e-6f) break; }
        // ARAP: her üçgenin en iyi dönüşü, sonra bütün köşeler.
        var R = new Vector2[nt]; var bx = new Vector2[nv]; for (int it = 0; it < 60; it++)
        {
            for (int t = 0; t < nt; t++) { float c = 0, s = 0; for (int k = 0; k < 3; k++) { int k2 = (k + 1) % 3; Vector2 q = yer[t * 3 + k] - yer[t * 3 + k2], p = u[F[t * 3 + k]] - u[F[t * 3 + k2]]; float w = (float)kot[t * 3 + k]; c += w * (q.X * p.X + q.Y * p.Y); s += w * (q.X * p.Y - q.Y * p.X); } float l = MathF.Sqrt(c * c + s * s); R[t] = l > 1e-20f ? new(c / l, s / l) : new(1, 0); }
            Array.Clear(bx); for (int t = 0; t < nt; t++) for (int k = 0; k < 3; k++) { int k2 = (k + 1) % 3, i = F[t * 3 + k], j = F[t * 3 + k2]; var q = yer[t * 3 + k] - yer[t * 3 + k2]; var d = new Vector2(R[t].X * q.X - R[t].Y * q.Y, R[t].Y * q.X + R[t].X * q.Y) * (float)kot[t * 3 + k]; bx[i] += d; bx[j] -= d; }
            { double X = 0, Y = 0; foreach (var p in bx) { X += p.X; Y += p.Y; } var o = new Vector2((float)(X / nv), (float)(Y / nv)); for (int i = 0; i < nv; i++) bx[i] -= o; }
            Cg(kom, kos, bx, u, 40);
            { double X = 0, Y = 0; foreach (var p in u) { X += p.X; Y += p.Y; } var o = new Vector2((float)(X / nv), (float)(Y / nv)); for (int i = 0; i < nv; i++) u[i] -= o; } // Çözüm kaymaya serbesttir; ortada tutulur.
        }
        // Denetim: ters dönen, çok gerilen ya da üst üste binen yer var mı?
        float ters = 0, ger = 0, uzama = 0; for (int t = 0; t < nt; t++) { Vector2 a = u[F[t * 3]], b = u[F[t * 3 + 1]] - a, c = u[F[t * 3 + 2]] - a; float s = (b.X * c.Y - b.Y * c.X) / 2, e = al[Yuz[t]]; if (s <= 0) ters += e; ger += MathF.Abs(s - e); Vector2 q1 = yer[t * 3 + 1], q2 = yer[t * 3 + 2]; float dt = q1.X * q2.Y; if (dt < 1e-12f) continue; Vector2 fx = b / q1.X, fy = (c - fx * q2.X) / q2.Y; float A = fx.LengthSquared(), B = fy.LengthSquared(), C = Vector2.Dot(fx, fy), buy = (A + B) / 2 + MathF.Sqrt((A - B) * (A - B) / 4 + C * C); if (buy > 9 || A * B - C * C < .02f) uzama += e; }
        Uv = u; if (u.Any(p => !float.IsFinite(p.X + p.Y))) return "sayı bozuk"; Hata = (ters / alan, ger / alan, uzama / alan); if (ters > .012f * alan) return "ters"; if (ger > .5f * alan) return "alan"; if (uzama > .08f * alan) return "uzama"; if (Biner(alan)) return "üst üste"; return null;
    }
    static void Cg(List<(int, double)>[] kom, double[] kos, Vector2[] b, Vector2[] x, int en)
    {
        int n = x.Length; var r = new Vector2[n]; var p = new Vector2[n]; var ap = new Vector2[n]; void M(Vector2[] v, Vector2[] o) { for (int i = 0; i < n; i++) { double X = kos[i] * v[i].X, Y = kos[i] * v[i].Y; foreach (var (k, w) in kom[i]) { X -= w * v[k].X; Y -= w * v[k].Y; } o[i] = new((float)X, (float)Y); } }
        double D(Vector2[] a, Vector2[] c) { double s = 0; for (int i = 0; i < n; i++) s += (a[i].X * c[i].X + (double)a[i].Y * c[i].Y); return s; } M(x, ap); var z = new Vector2[n]; for (int i = 0; i < n; i++) { r[i] = b[i] - ap[i]; z[i] = r[i] / (float)Math.Max(kos[i], 1e-9); p[i] = z[i]; } double rz = D(r, z), rz0 = rz;
        for (int it = 0; it < en && rz > 1e-10 * rz0 && rz > 1e-18; it++) { M(p, ap); double pap = D(p, ap); if (pap <= 0) break; float a = (float)(rz / pap); for (int i = 0; i < n; i++) { x[i] += a * p[i]; r[i] -= a * ap[i]; z[i] = r[i] / (float)Math.Max(kos[i], 1e-9); } double yeni = D(r, z); float be = (float)(yeni / rz); rz = yeni; for (int i = 0; i < n; i++) p[i] = z[i] + be * p[i]; }
    }
    /// <summary>Üst üste binen iki öbekten küçüğünü (bir sıra çevresiyle) çıkarır; geri kalan açılım olduğu gibi kullanılır. Çok yer biniyorsa null.</summary>
    List<int[]>? Ayikla(List<int>[] kom, float[] al)
    {
        const int G = 500; Vector2 lo = Uv.Aggregate(Vector2.Min), hi = Uv.Aggregate(Vector2.Max); float s = G / MathF.Max(hi.X - lo.X, hi.Y - lo.Y), alan = Yuz.Sum(t => al[t]); var yer = new Dictionary<int, int>(); for (int i = 0; i < Yuz.Length; i++) yer[Yuz[i]] = i; var cik = new HashSet<int>();
        for (int tur = 0; tur < 40; tur++)
        {
            var goz = new int[(G + 1) * (G + 1)]; var cift = new HashSet<(int, int)>(); for (int t = 0; t < Yuz.Length; t++) { if (cik.Contains(t)) continue; Vector2 a = (Uv[F[t * 3]] - lo) * s, b = (Uv[F[t * 3 + 1]] - lo) * s, c = (Uv[F[t * 3 + 2]] - lo) * s; if ((b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X) <= 0) { cift.Add((t, t)); } foreach (var (x, y) in Tara(a, b, c, G, G, -.05f)) { int k = y * (G + 1) + x; if (goz[k] > 0) cift.Add((goz[k] - 1, t)); else goz[k] = t + 1; } }
            if (cift.Count == 0) break; var C = new HashSet<int>(); foreach (var (a, b) in cift) { C.Add(a); C.Add(b); } var et = new Dictionary<int, int>(); var bal = new List<float>(); foreach (int t0 in C) { if (et.ContainsKey(t0)) continue; int id = bal.Count; bal.Add(0); var y = new Stack<int>(); y.Push(t0); et[t0] = id; while (y.Count > 0) { int t = y.Pop(); bal[id] += al[Yuz[t]]; foreach (int k in kom[Yuz[t]]) if (yer.TryGetValue(k, out int q) && C.Contains(q) && et.TryAdd(q, id)) y.Push(q); } }
            var sil = new HashSet<int>(); foreach (var (a, b) in cift) { int A = et[a], B = et[b]; if (A == B) { if (a == b || al[Yuz[a]] <= al[Yuz[b]]) sil.Add(-1 - a); else sil.Add(-1 - b); } else sil.Add(bal[A] <= bal[B] ? A : B); }
            foreach (int t in C) if (sil.Contains(et[t]) || sil.Contains(-1 - t)) { cik.Add(t); if (tur == 0) foreach (int k in kom[Yuz[t]]) if (yer.TryGetValue(k, out int q)) cik.Add(q); }
            if (cik.Sum(t => al[Yuz[t]]) > .3f * alan) return null;
        }
        var f = new List<int>(); var yz = new List<int>(); for (int t = 0; t < Yuz.Length; t++) if (!cik.Contains(t)) { yz.Add(Yuz[t]); f.Add(F[t * 3]); f.Add(F[t * 3 + 1]); f.Add(F[t * 3 + 2]); }
        var par = new List<int[]>(); var kal = cik.Select(t => Yuz[t]).ToHashSet(); while (kal.Count > 0) { int t0 = kal.First(); kal.Remove(t0); var l = new List<int>(); var y = new Stack<int>(); y.Push(t0); while (y.Count > 0) { int t = y.Pop(); l.Add(t); foreach (int k in kom[t]) if (kal.Remove(k)) y.Push(k); } par.Add([.. l]); }
        var ad = new Dictionary<int, int>(); var uv = new List<Vector2>(); var ks = new List<int>(); for (int i = 0; i < f.Count; i++) { if (!ad.TryGetValue(f[i], out int n)) { ad[f[i]] = n = ks.Count; ks.Add(Kose[f[i]]); uv.Add(Uv[f[i]]); } f[i] = n; }
        if (yz.Count == 0) return null; Yuz = [.. yz]; F = [.. f]; Kose = [.. ks]; Uv = [.. uv]; return par;
    }
    bool Biner(float alan)
    {
        const int G = 220; Vector2 lo = Uv.Aggregate(Vector2.Min), hi = Uv.Aggregate(Vector2.Max); float s = G / MathF.Max(hi.X - lo.X, hi.Y - lo.Y); var say = new byte[(G + 1) * (G + 1)]; int cok = 0, dolu = 0;
        for (int t = 0; t < F.Length; t += 3) { Vector2 a = (Uv[F[t]] - lo) * s, b = (Uv[F[t + 1]] - lo) * s, c = (Uv[F[t + 2]] - lo) * s; foreach (var (x, y) in Tara(a, b, c, G, G, 0)) { int k = y * (G + 1) + x; if (say[k]++ == 0) dolu++; else cok++; } } return cok > .003f * dolu + 2;
    }
    /// <summary>Merkezi üçgenin içine düşen gözler.</summary>
    public static IEnumerable<(int, int)> Tara(Vector2 a, Vector2 b, Vector2 c, int W, int H, float pay)
    {
        float s = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X); if (MathF.Abs(s) < 1e-12f) yield break; if (s < 0) (b, c) = (c, b); int x0 = Math.Max(0, (int)MathF.Floor(MathF.Min(a.X, MathF.Min(b.X, c.X)) - pay - .5f)), x1 = Math.Min(W - 1, (int)MathF.Ceiling(MathF.Max(a.X, MathF.Max(b.X, c.X)) + pay)), y0 = Math.Max(0, (int)MathF.Floor(MathF.Min(a.Y, MathF.Min(b.Y, c.Y)) - pay - .5f)), y1 = Math.Min(H - 1, (int)MathF.Ceiling(MathF.Max(a.Y, MathF.Max(b.Y, c.Y)) + pay));
        float K(Vector2 p, Vector2 q, float x, float y) => ((q.X - p.X) * (y - p.Y) - (q.Y - p.Y) * (x - p.X)) + pay * (q - p).Length();
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { float X = x + .5f, Y = y + .5f; if (K(a, b, X, Y) >= 0 && K(b, c, X, Y) > 0 && K(c, a, X, Y) > 0) yield return (x, y); }
    }

    /// <summary>Adaları G×G gözlü kareye sığan en büyük ölçekle yerleştirir; doku yerleri 0-1 olur.</summary>
    public static float Yerlestir(List<Ada> l, int G, int bosluk, Action<string> yaz)
    {
        foreach (var a in l) { // En dar kutusu yatay dursun.
            float en = 9e9f; float ac = 0; for (int d = 0; d < 90; d += 3) { float c = MathF.Cos(d * MathF.PI / 180), s = MathF.Sin(d * MathF.PI / 180), x0 = 9e9f, x1 = -9e9f, y0 = 9e9f, y1 = -9e9f; foreach (var p in a.Uv) { float x = p.X * c - p.Y * s, y = p.X * s + p.Y * c; x0 = MathF.Min(x0, x); x1 = MathF.Max(x1, x); y0 = MathF.Min(y0, y); y1 = MathF.Max(y1, y); } if ((x1 - x0) * (y1 - y0) < en) { en = (x1 - x0) * (y1 - y0); ac = d; } }
            var k = Matrix3x2.CreateRotation(ac * MathF.PI / 180); a.Uv = [.. a.Uv.Select(p => Vector2.Transform(p, k) * a.Kat)]; }
        var sira = l.OrderByDescending(a => { var lo = a.Uv.Aggregate(Vector2.Min); var hi = a.Uv.Aggregate(Vector2.Max); return MathF.Max(hi.X - lo.X, hi.Y - lo.Y) + .5f * MathF.Min(hi.X - lo.X, hi.Y - lo.Y); }).ToArray(); int kel = (G + 63) / 64;
        (Vector2[][]?, bool) Dene(float olc)
        {
            var dolu = new ulong[G * kel]; var cik = new Vector2[sira.Length][];
            for (int i = 0; i < sira.Length; i++)
            {
                (int y, int x, int r) en = (int.MaxValue, 0, 0); (int, int)[]? eng = null; Vector2[]? enu = null;
                for (int r = 0; r < 4; r++)
                {
                    var k = Matrix3x2.CreateRotation(r * MathF.PI / 2); var u = sira[i].Uv.Select(p => { var q = r switch { 0 => p, 1 => new Vector2(-p.Y, p.X), 2 => -p, _ => new Vector2(p.Y, -p.X) }; return q * olc; }).ToArray(); var lo = u.Aggregate(Vector2.Min) - new Vector2(bosluk + .5f); for (int q = 0; q < u.Length; q++) u[q] -= lo; var hi = u.Aggregate(Vector2.Max); int w = (int)MathF.Ceiling(hi.X + bosluk + 1), h = (int)MathF.Ceiling(hi.Y + bosluk + 1); if (w > G || h > G) continue;
                    var mas = new HashSet<(int, int)>(); var F = sira[i].F; for (int t = 0; t < F.Length; t += 3) foreach (var p in Tara(u[F[t]], u[F[t + 1]], u[F[t + 2]], w, h, bosluk * .5f + .71f)) mas.Add(p); foreach (var p in u) mas.Add(((int)p.X, (int)p.Y)); var sat = new (int, int, int)[h]; var bit = new ulong[h][]; int kw = (w + 63) / 64; for (int y = 0; y < h; y++) bit[y] = new ulong[kw]; foreach (var (x, y) in mas) if (x < w && y < h) bit[y][x >> 6] |= 1UL << (x & 63);
                    var satir = Enumerable.Range(0, h).OrderByDescending(y => bit[y].Sum(b => BitOperations.PopCount(b))).ToArray(); int bulX = -1, bulY = -1; for (int y = 0; y <= Math.Min(G - h, en.y); y++) { for (int x = 0; x <= G - w; x++) { bool ok = true; int o = x & 63, s0 = x >> 6; foreach (int yy in satir) { int b0 = (y + yy) * kel + s0; for (int q = 0; q < kw; q++) { ulong b = bit[yy][q]; if (b == 0) continue; if ((dolu[b0 + q] & (b << o)) != 0 || o > 0 && b0 + q + 1 < dolu.Length && (dolu[b0 + q + 1] & (b >> (64 - o))) != 0) { ok = false; break; } } if (!ok) break; } if (ok) { bulX = x; bulY = y; break; } } if (bulX >= 0) break; }
                    if (bulX >= 0 && (bulY + h * .3f, bulX).CompareTo((en.y == int.MaxValue ? 1e9f : en.y + en.r * .3f, en.x)) < 0) { en = (bulY, bulX, h); eng = [.. mas.Where(p => p.Item1 < w && p.Item2 < h)]; enu = [.. u.Select(p => p + new Vector2(bulX, bulY))]; }
                }
                if (eng is null) return (null, false); foreach (var (x, y) in eng) dolu[(y + en.y) * kel + ((x + en.x) >> 6)] |= 1UL << ((x + en.x) & 63); cik[i] = enu!;
            }
            return (cik, true);
        }
        float alan = l.Sum(a => { float s = 0; for (int t = 0; t < a.F.Length; t += 3) { var b = a.Uv[a.F[t + 1]] - a.Uv[a.F[t]]; var c = a.Uv[a.F[t + 2]] - a.Uv[a.F[t]]; s += MathF.Abs(b.X * c.Y - b.Y * c.X) / 2; } return s; }), ust = MathF.Sqrt(G * G / alan); float[] ol = [.. Enumerable.Range(0, 11).Select(i => ust * (.92f - i * .03f))]; var son = new Vector2[ol.Length][][]; Parallel.For(0, ol.Length, i => { var (c, ok) = Dene(ol[i]); if (ok) son[i] = c!; }); int s2 = Array.FindIndex(son, x => x is not null); if (s2 < 0) throw new("sığmadı");
        for (int i = 0; i < sira.Length; i++) sira[i].Uv = [.. son[s2][i].Select(p => p / G)]; yaz($"doluluk %{100 * MathF.Pow(ol[s2] / ust, 2):0}, ölçek {ol[s2] / G:0.000}"); return ol[s2] / G;
    }
    /// <summary>Adaları tek ağa toplar: doku sınırında köşeler çoğalır.</summary>
    public static Ag Topla(Ag g, List<Ada> l, out int[] ada)
    {
        var P = new List<Vector3>(); var N = new List<Vector3>(); var T = new List<Vector2>(); var F = new List<int>(); var A = new List<int>(); var J = new List<byte>(); var W = new List<float>();
        for (int i = 0; i < l.Count; i++) { int from = P.Count; for (int k = 0; k < l[i].Kose.Length; k++) { int v = l[i].Kose[k]; P.Add(g.P[v]); N.Add(g.N[v]); T.Add(l[i].Uv[k]); A.Add(i); } foreach (int f in l[i].F) F.Add(from + f); }
        ada = [.. A]; return new Ag { P = [.. P], N = [.. N], T = [.. T], F = [.. F] };
    }
}
