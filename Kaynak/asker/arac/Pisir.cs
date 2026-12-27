using System.Numerics;
/// <summary>Yüksek modelin rengini, ayrıntısını ve kuytu gölgesini sade ağın dokusuna aktarır.</summary>
public static class Pisir
{
    /// <summary>Köşe başına teğet; ikinci yön dokunun yukarısıdır (glTF ve Godot düzeni).</summary>
    public static Vector4[] Teget(Ag g)
    {
        var t = new Vector3[g.P.Length]; var b = new Vector3[g.P.Length]; for (int f = 0; f < g.F.Length; f += 3) { int i = g.F[f], j = g.F[f + 1], k = g.F[f + 2]; Vector3 e1 = g.P[j] - g.P[i], e2 = g.P[k] - g.P[i]; Vector2 u1 = g.T[j] - g.T[i], u2 = g.T[k] - g.T[i]; float d = u1.X * u2.Y - u1.Y * u2.X; if (MathF.Abs(d) < 1e-14f) continue; Vector3 T = (e1 * u2.Y - e2 * u1.Y) / d, B = (e2 * u1.X - e1 * u2.X) / d; float w = Vector3.Cross(e1, e2).Length(); if (T.Length() < 1e-9f) continue; T = Vector3.Normalize(T) * w; B = Vector3.Normalize(B) * w; foreach (int v in new[] { i, j, k }) { t[v] += T; b[v] += B; } }
        return [.. Enumerable.Range(0, t.Length).Select(v => { var n = g.N[v]; var T = t[v] - n * Vector3.Dot(n, t[v]); if (T.LengthSquared() < 1e-18f) T = Vector3.Cross(n, MathF.Abs(n.X) < .9f ? Vector3.UnitX : Vector3.UnitY); T = Vector3.Normalize(T); return new Vector4(T, Vector3.Dot(Vector3.Cross(n, T), -b[v]) < 0 ? -1 : 1); })];
    }
    public static void Yap(Ag L, Ag H, Agac ag, Doku renk, Doku nor, int S, string on, Action<string> yaz)
    {
        var Lt = Teget(L); var Ht = Teget(H); var yuz = new int[S * S]; Array.Fill(yuz, -1); var bar = new Vector2[S * S];
        Parallel.For(0, L.F.Length / 3, f => { Vector2 a = L.T[L.F[f * 3]] * S, b = L.T[L.F[f * 3 + 1]] * S, c = L.T[L.F[f * 3 + 2]] * S; float d = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X); foreach (var (x, y) in Ada.Tara(a, b, c, S, S, 1.2f)) { var p = new Vector2(x + .5f, y + .5f) - a; float u = (p.X * (c.Y - a.Y) - p.Y * (c.X - a.X)) / d, v = ((b.X - a.X) * p.Y - (b.Y - a.Y) * p.X) / d; bool ic = u >= -1e-4 && v >= -1e-4 && u + v <= 1.0001; int k = y * S + x; if (yuz[k] < 0 || ic) { yuz[k] = f; float uu = Math.Clamp(u, 0, 1), vv = Math.Clamp(v, 0, 1); if (uu + vv > 1) { float s = uu + vv; uu /= s; vv /= s; } bar[k] = new(uu, vv); } } });
        var R = new byte[S * S * 3]; var N = new byte[S * S * 3]; var K = new float[S * S * 3]; var O = new sbyte[S * S * 3]; var G = new byte[S * S]; var M = new byte[S * S]; int kacan = 0;
        Parallel.For(0, S, y =>
        {
            var rng = new Random(y * 7919 + 13);
            for (int x = 0; x < S; x++)
            {
                int k = y * S + x, f = yuz[k]; if (f < 0) continue; M[k] = 255; int i = L.F[f * 3], j = L.F[f * 3 + 1], l = L.F[f * 3 + 2]; float u = bar[k].X, v = bar[k].Y, w = 1 - u - v; Vector3 p = L.P[i] * w + L.P[j] * u + L.P[l] * v, n = Vector3.Normalize(L.N[i] * w + L.N[j] * u + L.N[l] * v); var t4 = Lt[i] * w + Lt[j] * u + Lt[l] * v; var t = new Vector3(t4.X, t4.Y, t4.Z); var ts = Vector3.Normalize(t); var bs = Vector3.Cross(n, ts) * Lt[i].W;
                int h = -1; float hu = 0, hv = 0; { const float D = .022f; int a = ag.Isin(p + n * D, -n, 2 * D, out float ta, out float ua, out float va, 1); // Dıştan içe ilk ön yüz; yakınındaki ikinci yüz daha yakınsa o alınır.
                    float en = 9; float bas = 0; for (int d = 0; d < 6 && a >= 0; d++) { float uz = MathF.Abs(bas + ta - D); int fi = H.F[a * 3], fj = H.F[a * 3 + 1], fl = H.F[a * 3 + 2]; var hn0 = Vector3.Normalize(H.N[fi] + H.N[fj] + H.N[fl]); if (Vector3.Dot(hn0, n) > .05f && uz < en - .002f) { en = uz; h = a; hu = ua; hv = va; } bas += ta + 1e-5f; if (bas >= 2 * D) break; a = ag.Isin(p + n * (D - bas), -n, 2 * D - bas, out ta, out ua, out va, 1); } }
                if (h < 0) { h = ag.Yakin(p, out hu, out hv, out _); Interlocked.Increment(ref kacan); }
                int hi = H.F[h * 3], hj = H.F[h * 3 + 1], hl = H.F[h * 3 + 2]; float hw = 1 - hu - hv; Vector3 hp = H.P[hi] * hw + H.P[hj] * hu + H.P[hl] * hv, hn = Vector3.Normalize(H.N[hi] * hw + H.N[hj] * hu + H.N[hl] * hv); var uv = H.T[hi] * hw + H.T[hj] * hu + H.T[hl] * hv; var c = renk.Al(uv); var nm = nor.Al(uv) / 127.5f - Vector3.One; var h4 = Ht[hi]; var hT = new Vector3(h4.X, h4.Y, h4.Z); hT = Vector3.Normalize(hT - hn * Vector3.Dot(hn, hT)); var hB = Vector3.Cross(hn, hT) * h4.W; var hx = Vector3.Normalize(hT * nm.Z + hB * nm.Y + hn * MathF.Max(nm.X, .1f));
                R[k * 3] = (byte)(c.X + .5f); R[k * 3 + 1] = (byte)(c.Y + .5f); R[k * 3 + 2] = (byte)(c.Z + .5f); var o = new Vector3(Vector3.Dot(hx, ts), Vector3.Dot(hx, bs), Vector3.Dot(hx, n)); if (o.Z < .12f) o.Z = .12f; o = Vector3.Normalize(o); N[k * 3] = (byte)(o.Z * 127.5f + 128); N[k * 3 + 1] = (byte)(o.Y * 127.5f + 127.5f); N[k * 3 + 2] = (byte)(o.X * 127.5f + 127.5f);
                K[k * 3] = hp.X; K[k * 3 + 1] = hp.Y; K[k * 3 + 2] = hp.Z; O[k * 3] = (sbyte)(hx.X * 127); O[k * 3 + 1] = (sbyte)(hx.Y * 127); O[k * 3 + 2] = (sbyte)(hx.Z * 127);
                if (((x | y) & 1) == 0) { const int say = 40; float acik = 0; var q1 = Vector3.Normalize(Vector3.Cross(hn, MathF.Abs(hn.X) < .9f ? Vector3.UnitX : Vector3.UnitY)); var q2 = Vector3.Cross(hn, q1); float don = rng.NextSingle(); for (int s = 0; s < say; s++) { float r2 = (s + rng.NextSingle()) / say, an = MathF.Tau * (s * .61803f + don), rr = MathF.Sqrt(r2); var d = q1 * (rr * MathF.Cos(an)) + q2 * (rr * MathF.Sin(an)) + hn * MathF.Sqrt(1 - r2); int b = ag.Isin(hp + hn * .0008f, d, .16f, out float tt, out _, out _); acik += b < 0 ? 1 : tt / .16f * .8f; } byte g = (byte)(255 * acik / say); G[k] = g; if (x + 1 < S) G[k + 1] = g; if (y + 1 < S) { G[k + S] = g; if (x + 1 < S) G[k + S + 1] = g; } }
            }
        });
        File.WriteAllBytes(on + "_renk.bgr", R); File.WriteAllBytes(on + "_normal.bgr", N); File.WriteAllBytes(on + "_ao.g", G); File.WriteAllBytes(on + "_maske.g", M); File.WriteAllBytes(on + "_yer.f3", System.Runtime.InteropServices.MemoryMarshal.AsBytes(K.AsSpan()).ToArray()); File.WriteAllBytes(on + "_yon.i3", System.Runtime.InteropServices.MemoryMarshal.AsBytes(O.AsSpan()).ToArray()); yaz($"pişti, ışını kaçan {kacan}");
    }
}
