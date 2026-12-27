using System.Numerics;

/// <summary>Karesel hata ölçüsüyle kenar daraltarak ağı sadeleştirir. Köşeler en iyi yere taşınır; onem köşe başına hata çarpanıdır.</summary>
public static class Sade
{
    struct Q { public double a, b, c, d, e, f, g, h, i, j; // xx xy xz xw yy yz yw zz zw ww
        public void Ekle(in Q o) { a += o.a; b += o.b; c += o.c; d += o.d; e += o.e; f += o.f; g += o.g; h += o.h; i += o.i; j += o.j; }
        public readonly double Hata(double x, double y, double z) => a * x * x + 2 * b * x * y + 2 * c * x * z + 2 * d * x + e * y * y + 2 * f * y * z + 2 * g * y + h * z * z + 2 * i * z + j; }
    static Q Duzlem(Vector3 n, double w, double k) => new() { a = k * n.X * n.X, b = k * n.X * n.Y, c = k * n.X * n.Z, d = k * n.X * w, e = k * n.Y * n.Y, f = k * n.Y * n.Z, g = k * n.Y * w, h = k * n.Z * n.Z, i = k * n.Z * w, j = k * w * w };

    public static Ag Yap(Ag g, int hedef, float[] onem)
    {
        int nv = g.P.Length, nf = g.F.Length / 3; var P = (Vector3[])g.P.Clone(); var F = (int[])g.F.Clone(); var om = (float[])onem.Clone(); var q = new Q[nv]; var yuz = new List<int>[nv]; for (int i = 0; i < nv; i++) yuz[i] = new(8);
        var olu = new bool[nf]; var damga = new int[nv]; var yok = new bool[nv]; int canli = nf;
        for (int t = 0; t < nf; t++) { Vector3 a = P[F[t * 3]], n = Vector3.Cross(P[F[t * 3 + 1]] - a, P[F[t * 3 + 2]] - a); float l = n.Length(); for (int k = 0; k < 3; k++) yuz[F[t * 3 + k]].Add(t); if (l < 1e-14f) continue; n /= l; var d = Duzlem(n, -Vector3.Dot(n, a), l * .5); for (int k = 0; k < 3; k++) q[F[t * 3 + k]].Ekle(d); }
        var pq = new PriorityQueue<(int, int, int, int), double>(); var komsu = new HashSet<int>(); var kb = new HashSet<int>();
        (Vector3, double) EnIyi(int a, int b)
        {
            Q s = q[a]; s.Ekle(q[b]); double A = s.a, B = s.b, C = s.c, D = s.e, E = s.f, G = s.h, det = A * (D * G - E * E) - B * (B * G - C * E) + C * (B * E - C * D); Vector3 m = (P[a] + P[b]) / 2, best = m; double hata = s.Hata(m.X, m.Y, m.Z);
            foreach (var p in new[] { P[a], P[b] }) { double h = s.Hata(p.X, p.Y, p.Z); if (h < hata) { hata = h; best = p; } }
            double iz = A + D + G; if (Math.Abs(det) > 1e-7 * iz * iz * iz) { double x = -s.d, y = -s.g, z = -s.i; double px = (x * (D * G - E * E) - B * (y * G - z * E) + C * (y * E - z * D)) / det, py = (A * (y * G - z * E) - x * (B * G - C * E) + C * (B * z - C * y)) / det, pz = (A * (D * z - E * y) - B * (B * z - C * y) + x * (B * E - C * D)) / det; var p = new Vector3((float)px, (float)py, (float)pz); if ((p - m).Length() < (P[a] - P[b]).Length()) { double h = s.Hata(px, py, pz); if (h < hata) { hata = h; best = p; } } }
            float u = (P[a] - P[b]).LengthSquared(); return (best, (Math.Max(hata, 0) + 1e-9 * u) * Math.Max(om[a], om[b]));
        }
        void Koy(int a, int b) { if (a > b) (a, b) = (b, a); pq.Enqueue((a, b, damga[a], damga[b]), EnIyi(a, b).Item2); }
        for (int t = 0; t < nf; t++) for (int k = 0; k < 3; k++) { int a = F[t * 3 + k], b = F[t * 3 + (k + 1) % 3]; if (a < b) Koy(a, b); }
        while (canli > hedef && pq.TryDequeue(out var e, out _))
        {
            (int a, int b, int da, int db) = e; if (yok[a] || yok[b] || damga[a] != da || damga[b] != db) continue; (Vector3 p, _) = EnIyi(a, b);
            // Ortak komşu sayısı ortak üçgen sayısına eşit olmalı, yoksa ağ bozulur.
            komsu.Clear(); int ortakYuz = 0; foreach (int t in yuz[a]) { bool v = false; for (int k = 0; k < 3; k++) { int c = F[t * 3 + k]; if (c == b) v = true; if (c != a) komsu.Add(c); } if (v) ortakYuz++; }
            kb.Clear(); foreach (int t in yuz[b]) for (int k = 0; k < 3; k++) { int c = F[t * 3 + k]; if (c != b && c != a && komsu.Contains(c)) kb.Add(c); } if (kb.Count != ortakYuz) continue;
            bool Bozar(int v, int o) { foreach (int t in yuz[v]) { int x = F[t * 3], y = F[t * 3 + 1], z = F[t * 3 + 2]; if (x == o || y == o || z == o) continue; Vector3 n0 = Vector3.Cross(P[y] - P[x], P[z] - P[x]), X = x == v ? p : P[x], Y = y == v ? p : P[y], Z = z == v ? p : P[z], n1 = Vector3.Cross(Y - X, Z - X); float l0 = n0.Length(), l1 = n1.Length(); if (l1 < 1e-12f || Vector3.Dot(n0, n1) < .25f * l0 * l1) return true; float en = MathF.Max((Y - X).LengthSquared(), MathF.Max((Z - X).LengthSquared(), (Z - Y).LengthSquared())); if (l1 < .03f * en) return true; } return false; }
            if (Bozar(a, b) || Bozar(b, a)) continue;
            P[a] = p; q[a].Ekle(q[b]); om[a] = MathF.Max(om[a], om[b]); yok[b] = true; damga[a]++;
            foreach (int t in yuz[b]) { if (olu[t]) continue; bool v = false; for (int k = 0; k < 3; k++) { if (F[t * 3 + k] == a) v = true; if (F[t * 3 + k] == b) F[t * 3 + k] = a; } if (v) { olu[t] = true; canli--; } else yuz[a].Add(t); }
            yuz[a].RemoveAll(t => olu[t]); yuz[b].Clear(); komsu.Clear(); foreach (int t in yuz[a]) for (int k = 0; k < 3; k++) { int c = F[t * 3 + k]; if (c != a) komsu.Add(c); }
            foreach (int c in komsu) { yuz[c].RemoveAll(t => olu[t]); Koy(a, c); }
        }
        var m2 = new int[nv]; Array.Fill(m2, -1); var np = new List<Vector3>(); var f2 = new List<int>(); for (int t = 0; t < nf; t++) if (!olu[t]) for (int k = 0; k < 3; k++) { int v = F[t * 3 + k]; if (m2[v] < 0) { m2[v] = np.Count; np.Add(P[v]); } f2.Add(m2[v]); }
        var r = new Ag { P = [.. np], F = [.. f2], T = new Vector2[np.Count] }; r.Normaller(); return r;
    }
}
