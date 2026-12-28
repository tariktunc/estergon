/// <summary>Cephedeki açıklık: X koşu üstünde yer, Y yerden; R köşe yarıçapı; Back dip malzemesi (cam: arkası görünür); Bars dikey kayıt aralığı; Fins ahşap dilme aralığı.</summary>
record Op(float X, float W, float Y, float H, float R = .3f, float Deep = .22f, string Back = "cam", float Bars = 0f, float Fins = 0f, string Frame = "koyu", float Soft = .035f, V3? Tint = null);

/// <summary>Yumuşak parçalar: her kenar pahlı ya da yuvarlak, normaller pürüzsüz.</summary>
static class B
{
    static V3 At(Foot f, float s, float y, float off) { var (p, n) = f.At(s); p += n * off; return new(p.X, y, p.Y); }
    static V3 Out(Foot f, float s) { var (_, n) = f.At(s); return new(n.X, 0, n.Y); }

    /// <summary>Kesiti plan çizgisi boyunca yürütür. line: (dışa kayma, yükseklik).</summary>
    public static void Sweep(string skin, Foot f, V2[] line, V3? tint = null)
    {
        var v = new float[line.Length]; for (int i = 1; i < v.Length; i++) v[i] = v[i - 1] + V2.Distance(line[i], line[i - 1]);
        K.Grid(skin, f.P.Count - 1, line.Length - 1, (i, j) => { V2 d = line[Math.Min(j + 1, line.Length - 1)] - line[Math.Max(j - 1, 0)]; V2 n = f.N[i], p = f.P[i] + n * line[j].X; return (new(p.X, line[j].Y, p.Y), new(n.X * d.Y, -d.X, n.Y * d.Y), new(f.S[i], -v[j])); }, tint);
    }

    /// <summary>Çeyrek yay: a noktasından b noktasına, köşesi c.</summary>
    public static IEnumerable<V2> Bend(V2 a, V2 c, V2 b, int n = 5) => Enumerable.Range(0, n + 1).Select(i => { float t = i / (float)n; return a * (1 - t) * (1 - t) + c * 2 * t * (1 - t) + b * t * t; });

    /// <summary>Planın içini düz kapatır (yukarı ya da aşağı).</summary>
    public static void Cap(string skin, Foot f, float y, bool up = true, V3? tint = null, float most = 3.5f)
    {
        K.NewGroup(); var p = new List<V2>(); foreach (V2 q in f.P.Take(f.P.Count - 1)) if (p.Count == 0 || V2.Distance(p[^1], q) > .004f) p.Add(q);
        var id = Enumerable.Range(0, p.Count).ToList(); V3 n = up ? V3.UnitY : -V3.UnitY; float Cr(V2 a, V2 b, V2 c) => (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
        void Put(V2 a, V2 b, V2 c)
        {
            float x = V2.Distance(a, b), z = V2.Distance(b, c), w = V2.Distance(c, a), m = MathF.Max(x, MathF.Max(z, w));
            if (m > most) { if (m == x) { V2 h = (a + b) / 2; Put(a, h, c); Put(h, b, c); } else if (m == z) { V2 h = (b + c) / 2; Put(a, b, h); Put(a, h, c); } else { V2 h = (c + a) / 2; Put(a, b, h); Put(h, b, c); } return; }
            K.Tri(skin, new(a.X, y, a.Y), new(b.X, y, b.Y), new(c.X, y, c.Y), n, n, n, a, b, c, tint);
        }
        int guard = 0; while (id.Count > 2 && guard++ < 4000)
        {
            int best = -1; float score = -1e9f;
            for (int i = 0; i < id.Count; i++)
            {
                V2 a = p[id[(i - 1 + id.Count) % id.Count]], b = p[id[i]], c = p[id[(i + 1) % id.Count]]; float cr = Cr(a, b, c); if (cr > 1e-7f) continue; bool free = true;
                foreach (int k in id) { V2 q = p[k]; if (q == a || q == b || q == c) continue; if (Cr(a, b, q) < 0 && Cr(b, c, q) < 0 && Cr(c, a, q) < 0) { free = false; break; } }
                if (!free) continue; float s = -V2.Distance(a, c); if (s > score) { score = s; best = i; }
            }
            if (best < 0) best = 0; Put(p[id[(best - 1 + id.Count) % id.Count]], p[id[best]], p[id[(best + 1) % id.Count]]); id.RemoveAt(best);
        }
    }

    /// <summary>Kenarları yuvarlak dolu gövde (siper, bank, döşeme). r üst, s alt kenar yumuşaklığı.</summary>
    public static void Body(string skin, Foot f, float y0, float y1, float r = .06f, float s = 0f, V3? tint = null, string? cap = null, bool under = false)
    {
        var line = new List<V2>(); if (s > 0) line.AddRange(Bend(new(-s, y0), new(0, y0), new(0, y0 + s), 4)); else line.Add(new(0, y0));
        if (y1 - y0 - r - s > 1.8f) line.Add(new(0, (y0 + y1) / 2)); line.AddRange(Bend(new(0, y1 - r), new(0, y1), new(-r, y1), 4)); Sweep(skin, f, [.. line], tint); Cap(cap ?? skin, Inset(f, r), y1, true, tint, 2.5f); if (under) Cap(skin, Inset(f, s), y0, false, tint);
    }
    /// <summary>Köşe noktaları birebir tutan küçük içe kayma (saçak ve pah için).</summary>
    public static Foot Inset(Foot f, float r) { var g = new Foot { P = [.. f.P.Select((p, i) => p - f.N[i] * r)], N = f.N }; g.S = [0f]; for (int i = 1; i < g.P.Count; i++) g.S.Add(g.S[^1] + V2.Distance(g.P[i], g.P[i - 1])); g.Len = g.S[^1]; g.Corners = f.Corners; return g; }

    /// <summary>Açıklıklı cephe: duvar sütun sütun örülür, açıklıkların köşesi yuvarlak, kenarı pahlıdır; kavisli köşeyi de döner.</summary>
    public static void Facade(string skin, Foot f, float y0, float y1, List<Op> ops, V3? tint = null, IEnumerable<float>? more = null)
    {
        K.NewGroup(); const int Q = 5; var cut = new SortedSet<float>(f.S.Concat(more ?? []));
        foreach (Op o in ops) { float r = o.R + o.Soft; for (int i = 0; i <= Q; i++) { float a = MathF.PI / 2 * i / Q; cut.Add(o.X + o.R - r * MathF.Cos(a)); cut.Add(o.X + o.W - o.R + r * MathF.Cos(a)); } }
        var x = new List<float>(); foreach (float c in cut) { if (c < 0 || c > f.Len) continue; if (x.Count > 0 && c - x[^1] < .0008f) continue; x.Add(c); }
        for (int i = 0; i + 1 < x.Count; i++)
        {
            float a = x[i], b = x[i + 1], m = (a + b) / 2, ya = y0, yb = y0; V3 na = Out(f, a), nb = Out(f, b);
            void Fill(float ta, float tb)
            {
                float pa = ya, pb = yb; if (MathF.Max(ta - pa, tb - pb) < .001f) return; int n = Math.Max(1, (int)MathF.Ceiling(MathF.Max(ta - pa, tb - pb) / 1.7f)); V3 A = At(f, a, 0, 0), C = At(f, b, 0, 0);
                K.Grid(skin, 1, n, (u, v) => { float t = v / (float)n, y = u == 0 ? pa + (ta - pa) * t : pb + (tb - pb) * t; return ((u == 0 ? A : C) + V3.UnitY * y, u == 0 ? na : nb, new(u == 0 ? a : b, -y)); }, tint, false);
            }
            foreach (Op o in ops.Where(o => m > o.X - o.Soft && m < o.X + o.W + o.Soft).OrderBy(o => o.Y))
            {
                float r = o.R + o.Soft; float Dip(float s) { float d = MathF.Max(o.X + o.R - s, s - (o.X + o.W - o.R)); return d <= 0 ? 0 : r - MathF.Sqrt(MathF.Max(0, r * r - d * d)); }
                float lo = o.Y - o.Soft, hi = o.Y + o.H + o.Soft; Fill(lo + Dip(a), lo + Dip(b)); ya = hi - Dip(a); yb = hi - Dip(b);
            }
            Fill(y1, y1);
        }
        foreach (Op o in ops) Hole(skin, f, o, tint);
    }

    static void Hole(string skin, Foot f, Op o, V3? tint)
    {
        const int Q = 5; var ring = new List<(float S, float Y, V2 D)>(); float[] mid = [.. f.S.Where(s => s > o.X + o.R + .01f && s < o.X + o.W - o.R - .01f)];
        void Corner(float cx, float cy, float from) { for (int i = 0; i <= Q; i++) { float a = from + MathF.PI / 2 * i / Q; V2 d = new(MathF.Cos(a), MathF.Sin(a)); ring.Add((cx + d.X * o.R, cy + d.Y * o.R, d)); } }
        Corner(o.X + o.R, o.Y + o.R, MathF.PI); foreach (float s in mid) ring.Add((s, o.Y, new(0, -1))); Corner(o.X + o.W - o.R, o.Y + o.R, -MathF.PI / 2);
        Corner(o.X + o.W - o.R, o.Y + o.H - o.R, 0); foreach (float s in mid.Reverse()) ring.Add((s, o.Y + o.H, new(0, 1))); Corner(o.X + o.R, o.Y + o.H - o.R, MathF.PI / 2); ring.Add(ring[0]);
        var len = new float[ring.Count]; for (int i = 1; i < len.Length; i++) len[i] = len[i - 1] + MathF.Sqrt(MathF.Pow(ring[i].S - ring[i - 1].S, 2) + MathF.Pow(ring[i].Y - ring[i - 1].Y, 2));
        // line: (açıklığın dışına, duvarın dışına)
        void Rim(string sk, V2[] line, V3? tn) => K.Grid(sk, ring.Count - 1, line.Length - 1, (i, j) =>
        {
            var (s, y, d) = ring[i]; V2 l = line[j], q = line[Math.Min(j + 1, line.Length - 1)] - line[Math.Max(j - 1, 0)]; V3 n = Out(f, s), u = new(n.Z, 0, -n.X), dir = u * d.X + V3.UnitY * d.Y;
            return (At(f, s + d.X * l.X, y + d.Y * l.X, l.Y), dir * q.Y + n * -q.X, new(len[i], l.Y + l.X));
        }, tn);
        float b = o.Soft, e = o.Deep; Rim(skin, [.. Bend(new(b, 0), new(0, 0), new(0, -b), 3)], tint); if (e > b + .01f) Rim(skin, [new(0, -b), new(0, -e)], tint);
        bool glass = o.Back == "cam"; if (o.Frame != "" && o.W > .5f) { K.Fine = true; Rim(o.Frame, [new(.005f, -e + .07f), new(-.055f, -e + .07f)], null); Rim(o.Frame, [new(-.055f, -e + .07f), new(-.055f, -e)], null); K.Fine = false; }
        float[] x = [o.X, .. f.S.Where(s => s > o.X + .02f && s < o.X + o.W - .02f), o.X + o.W]; int nv = Math.Max(1, (int)MathF.Ceiling(o.H / 1.8f));
        K.Grid(o.Back, x.Length - 1, nv, (i, j) => { float y = o.Y + o.H * j / nv; return (At(f, x[i], y, -e), Out(f, x[i]), new(x[i], -y)); }, o.Tint);
        K.Fine = true;
        void Post(string sk, float s, float w, float d) { V3 a = At(f, s - w / 2, 0, 0), c = At(f, s + w / 2, 0, 0), n = Out(f, s), u = new(n.Z, 0, -n.X); V3[] p = [a - n * e, a + n * (-e + d), c + n * (-e + d), c - n * e]; V3[] m = [-u, V3.Normalize(n - u * .4f), V3.Normalize(n + u * .4f), u]; for (int i = 0; i < 3; i++) { int k = i; K.Grid(sk, 1, 1, (g, v) => (p[k + g] + V3.UnitY * (v == 0 ? o.Y + .01f : o.Y + o.H - .01f), i == 1 ? n : k == 0 ? -u : u, new(s + g * w, v * -o.H)), sk == "ahsap_dilme" ? K.Rgb(.9f, .88f, .86f) * (1 + .18f * MathF.Sin(s * 37)) : null, false); } }
        if (o.Bars > 0) { int n = Math.Max(1, (int)MathF.Round(o.W / o.Bars)); for (int i = 1; i < n; i++) Post(o.Frame == "" ? "koyu" : o.Frame, o.X + o.W * i / n, .045f, .08f); }
        if (o.Fins > 0) { int n = (int)MathF.Round((o.W - .1f) / o.Fins); for (int i = 0; i < n; i++) Post("ahsap_dilme", o.X + .05f + (o.W - .1f) * (i + .5f) / n, .06f, e - .02f); }
        K.Fine = false;
    }

    /// <summary>Kavisli saçak: duvardan dışa yumuşakça taşar, üstü yuvarlak döner, damın içine iner.</summary>
    public static void Eave(string skin, Foot f, float y, float reach, float thick, V3? tint = null)
    {
        Sweep(skin, f, [.. Bend(new(0, y - thick - reach * .45f), new(0, y - thick), new(reach * .7f, y - thick), 3), .. Bend(new(reach - thick * .25f, y - thick), new(reach, y - thick), new(reach, y - thick * .5f), 2), .. Bend(new(reach, y - thick * .4f), new(reach, y), new(reach - thick * .5f, y), 2), new(-.25f, y)], tint); Sweep(skin, f, [new(-.25f, y), new(-.25f, y - .35f)], tint);
    }

    /// <summary>Camın ardındaki sığ iç mekân: döşeme, tavan, ışık çizgileri ve iç duvar. Girilmez.</summary>
    public static void Room(Foot f, float y0, float y1, float deep, string core = "ic_duvar", bool lamps = true)
    {
        Foot g = f.Grow(-deep), shell = Inset(f, .24f); Cap("ic_zemin", shell, y0 + .03f, true); Cap("ic_tavan", shell, y1, false); Sweep(core, g, [new(0, y0), new(0, (y0 + y1) / 2), new(0, y1)]);
        if (!lamps) return; Foot h = f.Grow(-deep * .5f); Sweep("ic_isik", Inset(h, .06f), [new(0, y1 - .03f), new(.12f, y1 - .03f)]);
        foreach (var (p, n, s) in h.P.Select((p, i) => (p, h.N[i], h.S[i])).Where((_, i) => i % 4 == 2)) if (g.Far(p) > .5f) { K.Fine = true; Foot t = Foot.Rect(p.X, p.Y, 1.3f, .5f, .01f, MathF.Atan2(-n.X, -n.Y) * 180 / MathF.PI); Sweep("ahsap_dilme", t, [new(0, y0), new(0, y0 + .85f)]); Cap("beyaz", t, y0 + .85f); K.Fine = false; }
    }

    /// <summary>Dalgalı güneş gölgeliği: eğri beyaz kabuk, üstünde panel, altında ahşap; ince direkler. Yerel eksen: u boyunca w, v boyunca d.</summary>
    public static void Canopy(float cx, float cz, float yaw, float w, float d, float y, float amp, float waves, (float U, float V)[] posts, float phase = 0f, float floor = 0f, float tilt = 0f)
    {
        float a = yaw * MathF.PI / 180f; V3 X = new(MathF.Cos(a), 0, -MathF.Sin(a)), Z = new(MathF.Sin(a), 0, MathF.Cos(a)), o = new(cx, 0, cz); const float T = .16f;
        float H(float u, float v) => y + amp * MathF.Sin(MathF.Tau * waves * u / w + phase) + tilt * v; V3 S(float u, float v) => o + X * u + Z * v + V3.UnitY * H(u, v);
        V3 Nn(float u, float v) { float e = .01f; return V3.Normalize(V3.Cross(S(u, v + e) - S(u, v - e), S(u + e, v) - S(u - e, v))); }
        // Kenarı yuvarlak plan: köşeleri 0,8 m
        float R = MathF.Min(.9f, d * .3f); float Half(float u) { float q = MathF.Abs(u) - (w / 2 - R); return q <= 0 ? d / 2 : d / 2 - R + MathF.Sqrt(MathF.Max(0, R * R - q * q)); }
        var us = new List<float>(); for (int i = 0; i <= 5; i++) us.Add(-w / 2 + R - R * MathF.Cos(MathF.PI / 2 * i / 5) ); int m = Math.Max(4, (int)MathF.Ceiling((w - 2 * R) / .7f)); for (int i = 1; i < m; i++) us.Add(-w / 2 + R + (w - 2 * R) * i / m); for (int i = 5; i >= 0; i--) us.Add(w / 2 - R + R * MathF.Cos(MathF.PI / 2 * i / 5));
        int nv = Math.Max(2, (int)MathF.Ceiling(d / 1.2f)); V3 G(int i, int j, float lift, float pull = 0f) { float h = Half(us[i]) - pull, v = -h + 2 * h * j / nv; return S(us[i], v) + Nn(us[i], v) * lift; }
        K.Grid("beyaz", us.Count - 1, nv, (i, j) => (G(i, j, 0, .06f), Nn(us[i], 0), new(us[i], j))); K.Grid("ahsap_tavan", us.Count - 1, nv, (i, j) => (G(i, j, -T, .06f), -Nn(us[i], 0), new(us[i], (float)j / nv * d)));
        var rim = new List<(V3 P, V3 D)>(); for (int i = 0; i < us.Count; i++) rim.Add((S(us[i], Half(us[i])), default)); for (int i = us.Count - 1; i >= 0; i--) rim.Add((S(us[i], -Half(us[i])), default)); rim.Add(rim[0]);
        K.Grid("beyaz", rim.Count - 1, 6, (i, j) => { int n = rim.Count - 1; V3 t = V3.Normalize(rim[(i + 1) % n].P - rim[(i - 1 + n) % n].P), e = V3.Normalize(V3.Cross(V3.UnitY, t)), up = V3.Normalize(V3.Cross(t, e)); float q = MathF.PI * j / 6; V3 dir = up * MathF.Cos(q) + e * MathF.Sin(q); return (rim[i].P - e * .06f - up * T / 2 + new V3(0, 0, 0) + up * MathF.Cos(q) * T / 2 + e * MathF.Sin(q) * .09f, dir, new(i * .5f, j * .05f)); });
        // Panel yüzeyi: kabuğun üstünde, kenardan içeride, bütün modül
        int cols = (int)((w - .9f) / 1f); float pw = cols, pd = MathF.Floor((d - .5f) / 2f) * 2f; if (pd < 1f) pd = d - .5f; int su = cols * 2, sv = Math.Max(1, (int)(pd / 2)); K.Grid("panel", su, sv, (i, j) => { float u = -pw / 2 + pw * i / su, v = -pd / 2 + pd * j / sv; return (S(u, v) + Nn(u, v) * .05f, Nn(u, v), new(u + pw / 2, v + pd / 2)); });
        foreach ((float s, float len, V3 u0, V3 v0, V3 n0) in ((float, float, V3, V3, V3)[])[(1, pw, X, Z * pd / 2, Z), (-1, pw, X, -Z * pd / 2, -Z)]) K.Grid("beyaz", su, 1, (i, j) => { float u = -pw / 2 + pw * i / su, v = s * pd / 2; return (S(u, v) + Nn(u, v) * (j == 0 ? 0 : .05f), n0, new(u, j)); });
        foreach ((float u, float v) in posts)
        {
            float top = H(u, v) - T, tall = top - floor; V3 at = o + X * u + Z * v + V3.UnitY * floor; K.Lathe("beyaz", at, [new(.24f, 0), new(.24f, .04f), new(.15f, .16f), new(.10f, tall * .35f), new(.10f, tall * .68f), new(.15f, tall * .84f), new(.30f, tall * .94f), new(.62f, tall + .02f)], 16); K.Hard("Direk", at + V3.UnitY * tall / 2, new(.3f, tall, .3f));
        }
    }

    static Random Dice = new(41); public static void Reseed(int s) => Dice = new(s);
    static float R(float a, float b) => a + (b - a) * (float)Dice.NextDouble();

    /// <summary>Bozkır otu: gerçek geometri, öbek öbek ince yaprak. Uçları güneşte altın, dibi yeşil.</summary>
    public static void Grass(Foot f, float y, float per, float tall = .55f, float edge = .15f, bool green = false)
    {
        var (lo, hi) = f.Box(); int n = (int)((hi.X - lo.X) * (hi.Y - lo.Y) * per * 2.1f); K.Fine = true;
        for (int k = 0; k < n; k++)
        {
            V2 q = new(R(lo.X, hi.X), R(lo.Y, hi.Y)); if (!f.Inside(q) || f.Far(q) < edge) continue; float size = tall * R(.7f, 1.25f), mix = R(0, 1); V3 tone = green ? V3.Lerp(K.Rgb(.36f, .47f, .24f), K.Rgb(.55f, .60f, .33f), mix) : V3.Lerp(K.Rgb(.62f, .62f, .38f), K.Rgb(.86f, .74f, .48f), mix); int blades = 13; float spin = R(0, 6.28f); K.NewGroup();
            for (int b = 0; b < blades; b++)
            {
                float a = spin + b * 2.4f, lean = size * R(.10f, .75f), h = size * R(.65f, 1f), w = R(.0065f, .012f); V3 d = new(MathF.Cos(a), 0, MathF.Sin(a)), s = new(-d.Z, 0, d.X), p = new V3(q.X, y, q.Y) + d * .03f, m = p + d * lean * .35f + V3.UnitY * h * .62f, t = p + d * lean + V3.UnitY * h, nn = V3.Normalize(V3.UnitY + d * .5f);
                K.Tri("ot", p - s * w, p + s * w, m + s * w * .8f, nn, nn, nn, default, default, default, tone * .62f); K.Tri("ot", p - s * w, m + s * w * .8f, m - s * w * .8f, nn, nn, nn, default, default, default, tone * .8f); K.Tri("ot", m - s * w * .8f, m + s * w * .8f, t, nn, nn, nn, default, default, default, tone);
            }
        }
        K.Fine = false;
    }

    /// <summary>İğde benzeri ince ağaç: kıvrık gövde, dallar, yumaklar hâlinde yaprak.</summary>
    public static void Tree(float x, float z, float y, float h, int leaves = 1100, float big = 1f)
    {
        V3 o = new(x, y, z), tip = o + new V3(R(-.35f, .35f), h * .5f, R(-.35f, .35f)); V3 mid = V3.Lerp(o, tip, .5f) + new V3(R(-.15f, .15f), 0, R(-.15f, .15f)); K.Tube("govde", [o - V3.UnitY * .1f, mid, tip], [h * .026f, h * .020f, h * .015f], 8, null, false); K.Hard("Agac", o + V3.UnitY * 1.5f, new(.35f, 3f, .35f));
        var puff = new List<(V3 C, float R)>(); int arms = 5; for (int i = 0; i < arms; i++) { float a = i * MathF.Tau / arms + R(-.4f, .4f), r = h * R(.16f, .24f); V3 e = tip + new V3(MathF.Cos(a) * r, h * R(.10f, .26f), MathF.Sin(a) * r); K.Tube("govde", [tip - V3.UnitY * h * .06f, V3.Lerp(tip, e, .55f) + V3.UnitY * .08f, e], [h * .011f, h * .008f, h * .004f], 6, null, false); puff.Add((e, h * R(.14f, .19f))); }
        puff.Add((tip + V3.UnitY * h * .34f, h * .18f)); V3 core = tip + V3.UnitY * h * .18f; K.Fine = false; K.NewGroup();
        for (int i = 0; i < leaves; i++)
        {
            var (c, r) = puff[i % puff.Count]; float u = R(-1, 1), a = R(0, MathF.Tau), s = MathF.Sqrt(1 - u * u); V3 dir = new(s * MathF.Cos(a), u * .8f, s * MathF.Sin(a)), p = c + dir * r * MathF.Pow(R(.15f, 1f), .45f), n = V3.Normalize(dir + V3.Normalize(p - core) * .8f + V3.UnitY * .35f); float w = h * R(.0072f, .0118f) * big;
            V3 along = V3.Normalize(new V3(R(-1, 1), R(-.8f, .5f), R(-1, 1))), face = V3.Normalize(n + new V3(R(-.7f, .7f), R(-.7f, .7f), R(-.7f, .7f))), side = V3.Normalize(V3.Cross(along, face)); V3 t = V3.Lerp(K.Rgb(.40f, .48f, .30f), K.Rgb(.60f, .65f, .44f), R(0, 1)) * (.72f + .28f * (u + 1) / 2);
            K.Tri("yaprak", p - along * w * 1.5f, p + side * w * .6f, p + along * w * 1.5f, n, n, n, default, default, default, t); K.Tri("yaprak", p - along * w * 1.5f, p + along * w * 1.5f, p - side * w * .6f, n, n, n, default, default, default, t);
        }
    }

    /// <summary>Çiçeklik siper: gövde, yuvarlak ağız, çakıl ve ot.</summary>
    public static void Planter(Foot f, float y, float h, string skin, float per = 5f, float tall = .5f, bool wood = false)
    {
        Sweep("koyu", f, [new(-.06f, y), new(-.06f, y + .09f)]); Sweep(wood ? "ahsap" : skin, f, [new(-.05f, y + .08f), new(0, y + .11f), new(0, y + h - .07f)]); Sweep(skin, f, [new(wood ? .03f : 0, y + h - (wood ? .16f : .07f)), .. Bend(new(wood ? .03f : 0, y + h - .07f), new(wood ? .03f : 0, y + h), new(-.07f, y + h), 4), .. Bend(new(-.20f, y + h), new(-.26f, y + h), new(-.26f, y + h - .06f), 4), new(-.26f, y + h - .18f)]);
        Foot g = Inset(f, .25f); Cap("cakil", g, y + h - .14f, true, null, 2f); Grass(g, y + h - .14f, per, tall);
    }
}
