/// <summary>Yapı. Room: camın ardındaki iç taban kotu; Deep 0 ise iç yok (çevre duvarı).</summary>
record Bina(string Name, Foot F, float Top, string Skin, float Room, float Deep, float Eave);
/// <summary>Siper: plan2/duzen.py'deki dikdörtgen.</summary>
record Siper(string Kind, float X, float Z, float W, float D, float H);
/// <summary>Zemin parçası: x ya da z boyunca h0'dan h1'e düz eğim.</summary>
record Kat(float X0, float X1, float Z0, float Z1, float H0, float H1, bool AlongX = false)
{
    public bool Has(V2 p) => p.X >= X0 && p.X <= X1 && p.Y >= Z0 && p.Y <= Z1;
    public float At(V2 p) => H0 + (H1 - H0) * (AlongX ? (p.X - X0) / (X1 - X0) : (p.Y - Z0) / (Z1 - Z0));
}

/// <summary>BOZKIR'ın planı plan2/duzen.py'den gelir (yapi.py &gt; plan.txt). -z kuzey (mavi üs), +z güney (kırmızı üs); A kuzeydoğuda, B kuzeybatıda.</summary>
static partial class City
{
    public const float HX = 35f, HZ = 37f; public static readonly List<Bina> Houses = []; public static readonly List<Siper> Covers = []; public static readonly List<(V2 A, V2 B, float W)> Leaves = []; public static readonly List<(V2 A, V2 B, float Y)> Frames = [];
    /// <summary>Yalnız kuş bakışı resmi için: saçak, gölgelik, dam eşyası ve ağaç yok, damlar düz renk.</summary>
    public static readonly bool Flat = Environment.GetCommandLineArgs().Contains("kus");

    static void Layout(string file)
    {
        float N(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        foreach (string line in File.ReadAllLines(file))
        {
            string[] v = line.Split(';'); switch (v[0])
            {
                case "yapi": Houses.Add(new(v[1], Foot.Of([.. v[7].Split(' ').Select(c => { string[] q = c.Split(','); return (N(q[0]), N(q[1]), N(q[2])); })]), N(v[2]), v[3], N(v[4]), N(v[5]), N(v[6]))); break;
                case "siper": Covers.Add(new(v[1], N(v[2]), N(v[3]), N(v[4]), N(v[5]), N(v[6]))); break;
                case "kapi": Frames.Add((new(N(v[1]), N(v[2])), new(N(v[3]), N(v[4])), N(v[5]))); break;
                case "kanat": Leaves.Add((new(N(v[1]), N(v[2])), new(N(v[3]), N(v[4])), N(v[5]))); break;
            }
        }
    }

    /// <summary>Kotlar: kırmızı yan +1, orta yol 1'den 0'a iner, mavi yan ve B 0, A +2. Parçalar üst üste binmez.</summary>
    public static readonly Kat[] Floors =
    [
        new(-35, 28.4f, 14, 37, 1, 1), new(28.4f, 33, 14, 23.4f, 1, 1), new(28.4f, 33, 26.6f, 37, 1, 1), new(33, 35, 14, 37, 1, 1),            // kırmızı yan
        new(28.4f, 30.8f, 23.4f, 26.6f, 1, 0, true), new(30.8f, 33, 23.4f, 26.6f, 0, 0),                                                                      // çukur
        new(-26, -2, 11, 14, 1, 1), new(-2, 0, 12.6f, 14, 1, 1), new(-2, 0, 8.6f, 12.6f, .64f, .9067f), new(-35, -26, 8.4f, 14, 1, 1), new(-35, -26, 5, 8.4f, 0, 0), new(0, 7, -1, 14, 0, 1),                                      // sokak, B basamağının altı, orta
        new(7, 7.4f, -.6f, 1.2f, .0267f, .1467f), new(7, 11.4f, 1.2f, 14, 1, 1), new(11.4f, 13.4f, 1.2f, 6.4f, 1, 1), new(13.4f, 16, -.6f, 6.4f, 2, 2),                                                // kısa, basamak altı, teras
        new(26, 35, 9, 14, 1, 1), new(26, 35, 4.6f, 9, 2, 1), new(16, 35, -13, 4.6f, 2, 2), new(16, 26, 4.6f, 6.2f, 2, 2), new(16, 21, -20.5f, -13, 0, 2), new(21, 35, -20.5f, -13, 0, 0), // uzun, A, arka rampa, kenarın altı
        new(7, 9.5f, -12, -.6f, 0, 0), new(9.5f, 15, -12, -.6f, 0, 2, true), new(15, 16, -12, -.6f, 2, 2),                                                     // arka geçit
        new(-35, -17, -12, 5.2f, 0, 0), new(-17, 0, -12, 5, 0, 0), new(0, 7, -12, -1, 0, 0), new(-35, 16, -37, -12, 0, 0), new(16, 35, -37, -20.5f, 0, 0),
    ];
    public const float StairX = 11.4f, StairRun = .4f, SekiB = .6f, KenarB = -4.8f;
    public static float Floor(V2 p)
    {
        if (p.X is >= 28.4f and <= 33.6f && p.Y is >= -12.99f and <= -8.2f) return 2.6f; if (p.X is >= 28.4f and <= 33.6f && p.Y is >= 26.9f and <= 29.6f) return 2f;
        if (p.X is <= -16.95f and >= -33.7f && p.Y is >= -12.2f and <= KenarB) return SekiB; if (p.X is <= -16.95f and >= -33.7f && (p.X < -29.65f || p.X > -22.5f) && p.Y is > KenarB and < KenarB + .7f) return p.Y < KenarB + .35f ? .4f : .2f; // B sekisi
        if (p.X is > StairX and < 13.4f && p.Y is > 1.2f and < 6.2f) return 1 + .2f * MathF.Ceiling((p.X - StairX) / StairRun); if (p.X < -26 && p.Y is > 6.4f and < 8.4f) return .2f * MathF.Ceiling((p.Y - 6.4f) / .4f);
        float best = -1; foreach (Kat k in Floors) if (k.Has(p)) best = MathF.Max(best, k.At(p)); return MathF.Max(0, best);
    }
    /// <summary>Yapı dışında ve sınırın içinde mi</summary>
    public static bool Open(V2 p, float room = 0f) => MathF.Abs(p.X) < HX - .1f && MathF.Abs(p.Y) < HZ - .1f && Houses.All(h => !h.F.Inside(p) && (room <= 0 || h.F.Far(p) > room));
}

/// <summary>Görüş hatları gerçek yüzeylere ışınla ölçülür: ayakta göz 2,0 m, 1 m'lik kareler.</summary>
static class Olcum
{
    /// <summary>Her ok, gösterdiği yana doğru yürüyünce bölgeye yaklaştırmalı: yarım metrelik ızgarada yol uzaklığı.</summary>
    static void Arrows()
    {
        const float S = .5f; const int NX = 140, NZ = 148; static V2 At(int i) => new(-35 + S * (i % NX + .5f), -37 + S * (i / NX + .5f)); static int Of(V2 p) => Math.Clamp((int)((p.X + 35) / S), 0, NX - 1) + NX * Math.Clamp((int)((p.Y + 37) / S), 0, NZ - 1);
        static float Seg(V2 p, V2 a, V2 b) { V2 d = b - a; return V2.Distance(p, a + d * Math.Clamp(V2.Dot(p - a, d) / d.LengthSquared(), 0, 1)); }
        bool[] free = [.. Enumerable.Range(0, NX * NZ).Select(i => { V2 p = At(i); return City.Open(p, .4f) && City.Covers.All(c => MathF.Abs(p.X - c.X) > c.W / 2 + .35f || MathF.Abs(p.Y - c.Z) > c.D / 2 + .35f) && City.Leaves.All(l => Seg(p, l.A, l.B) > l.W / 2 + .35f) && City.Frames.All(f => MathF.Min(V2.Distance(p, f.A), V2.Distance(p, f.B)) > .8f) && !(MathF.Abs(p.X + 15.6f) < 1.8f && MathF.Abs(p.Y + 7.5f) < 1.6f) && !(MathF.Abs(p.X - 7.13f) < .5f && p.Y > 1.2f && p.Y < 17.2f) && !(p.X > 20.6f && p.X < 28.5f && MathF.Abs(p.Y + 13) < .5f) && !(MathF.Abs(p.X - 21) < .5f && p.Y > -19.4f && p.Y < -13); })];
        // Yazının önü kapatılır: ok yönünden geri dönmeden varılabilmeli ve yol en kısa yoldan çok uzun olmamalı
        float[] Walk(V2 goal, Func<V2, bool>? shut) { float[] d = new float[NX * NZ]; Array.Fill(d, 1e9f); var q = new PriorityQueue<int, float>(); int g = Of(goal); d[g] = 0; q.Enqueue(g, 0); while (q.TryDequeue(out int i, out float c)) { if (c > d[i]) continue; for (int k = 0; k < 9; k++) { int x = i % NX + k % 3 - 1, z = i / NX + k / 3 - 1; if (k == 4 || x < 0 || z < 0 || x >= NX || z >= NZ) continue; int j = x + NX * z; float e = c + S * (k % 2 == 0 ? 1.414f : 1); if (free[j] && e < d[j] && !(shut?.Invoke(At(j)) ?? false)) { d[j] = e; q.Enqueue(j, e); } } } return d; }
        for (int i = 0; i < City.Arrows.Count; i++)
        {
            var a = City.Arrows[i]; V2 goal = a.Letter == 0 ? new(24.4f, -1.6f) : new(-25f, 1.4f); float[] open = Walk(goal, null), shut = Walk(goal, p => { V2 d = p - a.P; float o = V2.Dot(d, a.N); return o > -.5f && o < 9 && MathF.Abs(V2.Dot(d, a.Way)) < .75f; });
            float Best(float[] d, float side) { float best = 1e9f; for (float o = .6f; o < 6.6f; o += .3f) for (float t = side; t < side + 1.6f; t += .5f) best = MathF.Min(best, d[Of(a.P + a.N * o + a.Way * t)]); return best; }
            float to = Best(shut, 1.5f), any = Best(open, -.5f); Console.WriteLine($"  ok {i} {a.House} {"AB"[a.Letter]}: ok yönünden {to:0.0} m, en kısa {any:0.0} m {(to < any * 1.35f + 2 ? "DOĞRU" : "TERS")}");
        }
    }
    public static void Run(Tree tree, string file)
    {
        Arrows(); int holes = 0; float jump = 0; V2 worst = default; for (float x = -34.9f; x < 35; x += .1f) for (float z = -36.9f; z < 37; z += .1f) { V2 p = new(x, z); if (!City.Open(p)) continue; if (!City.Floors.Any(k => k.Has(p))) { if (holes++ % 12 == 0) Console.WriteLine($"  DELİK {p}"); } }
        // Gerçek yüzeyle plan kotu: yukarıdan inen ışın zemini bulmalı
        int low = 0; for (float x = -34.03f; x < 34.6f; x += .487f) for (float z = -36.07f; z < 36.6f; z += .493f) { V2 p = new(x, z); if (!City.Open(p, .45f)) continue; float drop = 9; V3 o = K.At(p, City.Floor(p) + .5f); int under = tree.Hit(o, -V3.UnitY, ref drop, out _, out _); if (under < 0 || drop > .62f) { if (low++ < 8) Console.WriteLine($"  BOŞLUK {p} derinlik {drop:0.00}"); } }
        foreach (var (n, c, y, rs) in ((string, V2, float, float[])[])[("A", new(25, -4), 2, [7]), ("B", new(-25, -.6f), 0, [3.6f, 5, 5.5f, 6, 6.5f, 7])]) foreach (float r in rs) { int disc = 0, free = 0, flat = 0; for (float x = -r; x <= r; x += .25f) for (float z = -r; z <= r; z += .25f) { if (x * x + z * z > r * r) continue; disc++; V2 q = c + new V2(x, z); if (City.Open(q, .45f) && City.Covers.All(k => MathF.Abs(q.X - k.X) > k.W / 2 + .45f || MathF.Abs(q.Y - k.Z) > k.D / 2 + .45f)) { free++; if (City.Floor(q) <= y + .05f) flat++; } } Console.WriteLine($"  bölge {n} yarıçap {r}: durulabilen {free / 16f:0} m2, aynı kotta %{100 * flat / disc}"); }
        Console.WriteLine($"zemin deliği {holes}, kot boşluğu {low}");
        var pts = new List<V2>(); for (float x = -34; x < 34.6f; x++) for (float z = -36; z < 36.6f; z++) { V2 p = new(x, z); if (City.Open(p, .43f) && City.Covers.All(c => MathF.Abs(x - c.X) > c.W / 2 + .3f || MathF.Abs(z - c.Z) > c.D / 2 + .3f)) pts.Add(p); }
        var far = new List<(float D, V2 A, V2 B)>[pts.Count]; Parallel.For(0, pts.Count, new ParallelOptions { MaxDegreeOfParallelism = Bake.Threads }, i => { far[i] = []; V3 a = K.At(pts[i], City.Floor(pts[i]) + 2f); for (int j = i + 1; j < pts.Count; j++) { float d = V2.Distance(pts[i], pts[j]); if (d < 36) continue; V3 b = K.At(pts[j], City.Floor(pts[j]) + 2f), way = b - a; float len = way.Length(); if (tree.Hit(a, way / len, ref len, out _, out _, true) < 0) far[i].Add((d, pts[i], pts[j])); } });
        var all = far.SelectMany(f => f).OrderByDescending(f => f.D).ToList(); Console.WriteLine($"ölçülen yer {pts.Count}, 36 m'yi aşan hat {all.Count}, 45 m'yi aşan {all.Count(f => f.D > 45)}"); var kept = new List<(float D, V2 A, V2 B)>(); foreach (var f in all) { if (kept.Any(k => V2.Distance(k.A, f.A) + V2.Distance(k.B, f.B) < 14)) continue; kept.Add(f); if (kept.Count > 7) break; }
        foreach (var k in kept) Console.WriteLine($"  hat {k.D:0.0} m {k.A} - {k.B}"); File.WriteAllLines(file, kept.Select(k => $"{K.S(k.D)};{K.S(k.A.X)};{K.S(k.A.Y)};{K.S(k.B.X)};{K.S(k.B.Y)}"));
    }
}
