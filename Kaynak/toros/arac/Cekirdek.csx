global using System.Numerics;
global using V2 = System.Numerics.Vector2;
global using V3 = System.Numerics.Vector3;
global using V4 = System.Numerics.Vector4;
using System.Globalization;

/// <summary>Malzeme. Tur: doku, duz, cam, yazi. Scale: bir metrede kaç doku tekrarı. Glow: kendi ışığı.</summary>
record Skin(string Kind, string? Tex, float Scale, V3 Tone, float Rough = 1f, float Spec = 0.5f, float Metal = 0f, V3 Glow = default) { public V3 Mean; }

/// <summary>Bir karodaki tek malzemeli ağ. L: güneş dışındaki pişmiş ışık (gök + seken).</summary>
class Batch
{
    public string Skin = "", Copy = ""; public int Tile, Turn; public bool Fine, Ghost, Proto; public string Key = "";
    public List<V3> P = [], N = []; public List<V2> Uv = []; public List<V3> C = []; public List<int> I = [], Group = [];
    public V4[] T = []; public V3[] L = [];
}

/// <summary>Çarpışma kutusu; Roll: z ekseninde eğim (rampa), derece.</summary>
record Solid(string Name, V3 Center, V3 Size, float Yaw, float Roll = 0f);

static class K
{
    public static readonly Dictionary<string, Skin> Skins = []; public static readonly Dictionary<string, Batch> All = []; public static readonly List<Solid> Solids = [];
    /// <summary>Fine: küçük parça (gölge vermez, uzaktan çizilmez). Ghost: yalnız resimdeki ölçek askeri; modele yazılmaz.</summary>
    public static bool Fine, Ghost; static int _group;
    public static V3 Rgb(float r, float g, float b) { static float L(float c) => c <= .04045f ? c / 12.92f : MathF.Pow((c + .055f) / 1.055f, 2.4f); return new(L(r), L(g), L(b)); }
    public static V3 At(V2 p, float y) => new(p.X, y, p.Y);
    public static void NewGroup() => _group++;

    /// <summary>Çoğaltılan parça: aynı ağ, ayrı yer. Oyunda tek MultiMesh olur; far uzaktan görünen sade hâlidir.</summary>
    public record Copy(string Name, V3 At, float Yaw, float Size); public static readonly List<Copy> Copies = []; static Copy? _copy; static bool _proto; static string _part = "";
    public static void Place(string name, V3 at, float yaw, float size, Action build, Action? far = null)
    {
        if (Copies.All(c => c.Name != name)) { _proto = true; _part = name; build(); if (far is not null) { _part = name + "_uzak"; far(); } _proto = false; }
        _part = name; _copy = new(name, at, yaw, size); Copies.Add(_copy); build(); _copy = null; _part = "";
    }
    static V3 Turn(V3 v) { float a = _copy!.Yaw * MathF.PI / 180f, c = MathF.Cos(a), s = MathF.Sin(a); return new(v.X * c + v.Z * s, v.Y, -v.X * s + v.Z * c); }
    static V3 Pos(V3 p) => _copy is null ? p : _copy.At + Turn(p) * _copy.Size; static V3 Dir(V3 n) => _copy is null ? n : Turn(n);

    static Batch Of(string skin, V3 mid)
    {
        if (_part != "") { string id = $"{_part}|{(_proto ? "asil" : Copies.Count)}|{skin}"; if (!All.TryGetValue(id, out Batch? c)) All[id] = c = new() { Skin = skin, Tile = 100, Copy = _part, Turn = Copies.Count - 1, Proto = _proto, Key = id }; return c; }
        int tile = MathF.Abs(mid.X) > 57f || MathF.Abs(mid.Z) > 28f ? 100 : Math.Clamp((int)((mid.X + 56f) / 28f), 0, 3) * 3 + Math.Clamp((int)((mid.Z + 27f) / 18f), 0, 2);
        string key = $"{tile}|{skin}|{(Ghost ? "olcek" : Fine ? "ince" : "ana")}"; if (!All.TryGetValue(key, out Batch? b)) All[key] = b = new() { Skin = skin, Tile = tile, Fine = Fine, Ghost = Ghost, Key = key };
        return b;
    }

    /// <summary>Izgara yüzey. Yönü normalden bulur; çökmüş üçgenleri atar.</summary>
    public static void Grid(string skin, int nu, int nv, Func<int, int, (V3 P, V3 N, V2 Uv)> f, V3? tint = null, bool group = true)
    {
        if (group) _group++;
        var v = new (V3 P, V3 N, V2 Uv)[(nu + 1) * (nv + 1)]; V3 mid = default; for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++) { v[j * (nu + 1) + i] = f(i, j); mid += v[j * (nu + 1) + i].P; }
        Batch b = Of(skin, mid / v.Length); int first = b.P.Count; V3 c = tint ?? V3.One;
        foreach (var q in v) { b.P.Add(Pos(q.P)); b.N.Add(q.N.LengthSquared() < 1e-14f ? V3.UnitY : V3.Normalize(Dir(q.N))); b.Uv.Add(q.Uv); b.C.Add(c); b.Group.Add(_group); }
        for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++) { int a = first + j * (nu + 1) + i; Face(b, a, a + 1, a + nu + 2); Face(b, a, a + nu + 2, a + nu + 1); }
    }

    static void Face(Batch b, int i, int j, int k)
    {
        V3 n = V3.Cross(b.P[j] - b.P[i], b.P[k] - b.P[i]); if (n.LengthSquared() < 1e-12f) return;
        if (V3.Dot(n, b.N[i] + b.N[j] + b.N[k]) < 0f) (j, k) = (k, j); b.I.Add(i); b.I.Add(j); b.I.Add(k);
    }

    public static void Tri(string skin, V3 a, V3 b, V3 c, V3 na, V3 nb, V3 nc, V2 ua, V2 ub, V2 uc, V3? tint = null)
    {
        Batch m = Of(skin, (a + b + c) / 3f); int f = m.P.Count; m.P.AddRange([Pos(a), Pos(b), Pos(c)]); m.N.AddRange([Dir(na), Dir(nb), Dir(nc)]); m.Uv.AddRange([ua, ub, uc]); V3 t = tint ?? V3.One; m.C.AddRange([t, t, t]); m.Group.AddRange([_group, _group, _group]); Face(m, f, f + 1, f + 2);
    }

    /// <summary>Dörtgen: o köşe, u sağa, v yukarı.</summary>
    public static void Quad(string skin, V3 o, V3 u, V3 v, V3? tint = null, float step = 2f, V2? uv0 = null, V2? uv1 = null)
    {
        int nu = Math.Max(1, (int)MathF.Ceiling(u.Length() / step)), nv = Math.Max(1, (int)MathF.Ceiling(v.Length() / step)); V3 n = V3.Cross(u, v);
        Grid(skin, nu, nv, (i, j) => { float a = i / (float)nu, b = j / (float)nv; V2 q = uv0 is { } p0 ? new(p0.X + (uv1!.Value.X - p0.X) * a, uv1.Value.Y + (p0.Y - uv1.Value.Y) * b) : new(a * u.Length(), -b * v.Length()); return (o + u * a + v * b, n, q); }, tint);
    }

    /// <summary>Boru: noktalar boyunca, her noktada yarıçapla; uçları yuvarlak kapanır.</summary>
    public static void Tube(string skin, V3[] at, float[] r, int n = 10, V3? tint = null, bool cap = true)
    {
        var p = new List<V3>(at); var q = new List<float>(r);
        if (cap) { V3 a = V3.Normalize(at[0] - at[1]) * r[0], b = V3.Normalize(at[^1] - at[^2]) * r[^1]; p.Insert(0, at[0] + a * .7f); q.Insert(0, r[0] * .7f); p.Insert(0, at[0] + a); q.Insert(0, .001f); p.Add(at[^1] + b * .7f); q.Add(r[^1] * .7f); p.Add(at[^1] + b); q.Add(.001f); }
        V3 way0 = V3.Normalize(at[1] - at[0]), side = V3.Normalize(V3.Cross(MathF.Abs(way0.Y) > .9f ? V3.UnitX : V3.UnitY, way0)); var len = new float[p.Count]; for (int i = 1; i < len.Length; i++) len[i] = len[i - 1] + V3.Distance(p[i], p[i - 1]);
        var ways = new V3[p.Count]; var sides = new V3[p.Count]; for (int j = 0; j < p.Count; j++) { ways[j] = V3.Normalize(p[Math.Min(j + 1, p.Count - 1)] - p[Math.Max(j - 1, 0)]); side = V3.Normalize(side - ways[j] * V3.Dot(side, ways[j])); sides[j] = side; } // Eksen boru boyunca taşınır; dönüşte burulmaz
        Grid(skin, n, p.Count - 1, (i, j) =>
        {
            V3 w = ways[j], x = sides[j], y = V3.Cross(w, x); float t = MathF.Tau * i / n; V3 d = x * MathF.Cos(t) + y * MathF.Sin(t);
            float lean = -(q[Math.Min(j + 1, q.Count - 1)] - q[Math.Max(j - 1, 0)]) / MathF.Max(1e-4f, len[Math.Min(j + 1, q.Count - 1)] - len[Math.Max(j - 1, 0)]); return (p[j] + d * q[j], d + w * lean, new(i / (float)n * MathF.Tau * r[0], len[j]));
        }, tint);
    }

    /// <summary>Dönel yüzey: (yarıçap, yükseklik) çizgisi, pürüzsüz.</summary>
    public static void Lathe(string skin, V3 at, V2[] line, int n = 24, V3? tint = null)
    {
        Grid(skin, n, line.Length - 1, (i, j) => { V2 d = line[Math.Min(j + 1, line.Length - 1)] - line[Math.Max(j - 1, 0)]; float t = MathF.Tau * i / n; V3 o = new(MathF.Sin(t), 0, MathF.Cos(t)); return (at + o * line[j].X + V3.UnitY * line[j].Y, o * d.Y - V3.UnitY * d.X, new(t * MathF.Max(.3f, line[0].X), -line[j].Y)); }, tint);
    }

    public static void Hard(string name, V3 center, V3 size, float yaw = 0f, float roll = 0f) { if (!Ghost && !_proto) Solids.Add(new(name, Pos(center), size, yaw + (_copy?.Yaw ?? 0), roll)); }

    /// <summary>Aynı köşeleri birleştirir, teğetleri kurar.</summary>
    public static Batch[] Finish()
    {
        foreach (Batch b in All.Values)
        {
            var known = new Dictionary<(V3, V3, V2, V3), int>(); var map = new int[b.P.Count]; List<V3> p = [], n = [], c = []; List<V2> uv = []; List<int> g = [];
            for (int i = 0; i < map.Length; i++) { var k = (b.P[i], b.N[i], b.Uv[i], b.C[i]); if (!known.TryGetValue(k, out int at)) { known[k] = at = p.Count; p.Add(b.P[i]); n.Add(b.N[i]); uv.Add(b.Uv[i]); c.Add(b.C[i]); g.Add(b.Group[i]); } map[i] = at; }
            b.P = p; b.N = n; b.Uv = uv; b.C = c; b.Group = g; b.I = [.. b.I.Select(i => map[i])]; var t = new V3[p.Count]; var s = new V3[p.Count];
            for (int i = 0; i < b.I.Count; i += 3)
            {
                int x = b.I[i], y = b.I[i + 1], z = b.I[i + 2]; V3 e = p[y] - p[x], f = p[z] - p[x]; V2 q = uv[y] - uv[x], r = uv[z] - uv[x]; float det = q.X * r.Y - r.X * q.Y; if (MathF.Abs(det) < 1e-12f) continue;
                V3 tt = (e * r.Y - f * q.Y) / det, ss = (f * q.X - e * r.X) / det; foreach (int k in (int[])[x, y, z]) { t[k] += tt; s[k] += ss; }
            }
            b.T = [.. Enumerable.Range(0, p.Count).Select(i => { V3 a = t[i] - n[i] * V3.Dot(t[i], n[i]); a = a.LengthSquared() < 1e-12f ? V3.Normalize(V3.Cross(MathF.Abs(n[i].Y) > .9f ? V3.UnitX : V3.UnitY, n[i])) : V3.Normalize(a); return new V4(a, V3.Dot(V3.Cross(n[i], a), s[i]) < 0f ? 1f : -1f); })];
        }
        return [.. All.Values.Where(b => b.I.Count > 0)];
    }

    public static string S(float v) => v.ToString("0.#####", CultureInfo.InvariantCulture);
}

/// <summary>Yuvarlak köşeli plan çizgisi. Dışarısı N yönüdür; S başlangıçtan uzunluk. Runs: düz koşular.</summary>
class Foot
{
    public List<V2> P = [], N = []; public List<float> S = []; public float Len; public List<(float A, float B)> Runs = []; public (V2 P, float R)[] Corners = [];

    public static Foot Of(params (float X, float Z, float R)[] c) => Make([.. c.Select(q => (new V2(q.X, q.Z), q.R))]);
    public static Foot Rect(float x, float z, float w, float d, float r, float yaw = 0f)
    {
        float a = yaw * MathF.PI / 180f; V2 u = new(MathF.Cos(a), -MathF.Sin(a)), v = new(MathF.Sin(a), MathF.Cos(a)), o = new(x, z); r = MathF.Min(r, MathF.Min(w, d) * .4995f);
        return Make([(o - u * w / 2 - v * d / 2, r), (o + u * w / 2 - v * d / 2, r), (o + u * w / 2 + v * d / 2, r), (o - u * w / 2 + v * d / 2, r)]);
    }
    public static Foot Circle(float x, float z, float r, int n = 32) => Smooth([.. Enumerable.Range(0, n).Select(i => new V2(x + r * MathF.Cos(-MathF.Tau * i / n), z + r * MathF.Sin(-MathF.Tau * i / n)))]);
    /// <summary>Kavisli kalın çizgi (siper, bank): yay ekseni çevresinde w kalınlık, uçları yuvarlak.</summary>
    public static Foot Arc(float x, float z, float radius, float from, float to, float w, int n = 14)
    {
        var p = new List<V2>(); V2 o = new(x, z); V2 D(float a) => new(MathF.Cos(a * MathF.PI / 180f), MathF.Sin(a * MathF.PI / 180f)); float h = w / 2;
        for (int i = 0; i <= n; i++) p.Add(o + D(from + (to - from) * i / n) * (radius + h));
        V2 e = D(to), et = new(-e.Y, e.X); for (int i = 1; i < 8; i++) { float t = MathF.PI * i / 8; p.Add(o + e * radius + (e * MathF.Cos(t) + et * MathF.Sin(t)) * h); }
        for (int i = n; i >= 0; i--) p.Add(o + D(from + (to - from) * i / n) * (radius - h));
        V2 s = D(from), st = new(s.Y, -s.X); for (int i = 1; i < 8; i++) { float t = MathF.PI * i / 8; p.Add(o + s * radius + (-s * MathF.Cos(t) + st * MathF.Sin(t)) * h); }
        return Smooth(p);
    }

    static float Area(IList<V2> p) { float a = 0; for (int i = 0; i < p.Count; i++) { V2 b = p[i], c = p[(i + 1) % p.Count]; a += b.X * c.Y - c.X * b.Y; } return a / 2; }

    /// <summary>Hazır kapalı eğriden (köşesiz) plan.</summary>
    public static Foot Smooth(List<V2> p)
    {
        if (Area(p) > 0) p.Reverse(); var f = new Foot(); int n = p.Count;
        for (int i = 0; i <= n; i++) { V2 d = V2.Normalize(p[(i + 1) % n] - p[(i - 1 + n) % n]); f.Add(p[i % n], new(-d.Y, d.X)); }
        f.Corners = [.. p.Select(q => (q, 0f))]; f.Len = f.S[^1]; return f;
    }

    void Add(V2 p, V2 n) { if (P.Count > 0 && V2.Distance(P[^1], p) < 1e-4f) { N[^1] = n; return; } S.Add(P.Count == 0 ? 0f : S[^1] + V2.Distance(P[^1], p)); P.Add(p); N.Add(n); }

    public static Foot Make((V2 P, float R)[] c)
    {
        if (Area([.. c.Select(q => q.P)]) > 0) c = [.. c.Reverse()]; int n = c.Length; var f = new Foot { Corners = c };
        var cut = new float[n]; var arcs = new List<(V2 P, V2 N)>[n];
        for (int i = 0; i < n; i++)
        {
            V2 a = c[(i - 1 + n) % n].P, b = c[i].P, d = c[(i + 1) % n].P, d0 = V2.Normalize(b - a), d1 = V2.Normalize(d - b), n0 = new(-d0.Y, d0.X), n1 = new(-d1.Y, d1.X);
            float turn = MathF.Atan2(d0.X * d1.Y - d0.Y * d1.X, V2.Dot(d0, d1)), half = MathF.Tan(MathF.Abs(turn) / 2), r = c[i].R, t = MathF.Min(r * half, .497f * MathF.Min(V2.Distance(a, b), V2.Distance(b, d))); r = half > 1e-4f ? t / half : 0f;
            arcs[i] = []; if (r < .005f || MathF.Abs(turn) < .01f) { arcs[i].Add((b, V2.Normalize(n0 + n1))); continue; }
            bool convex = turn < 0; V2 o = b - d0 * t + (convex ? -n0 : n0) * r; int k = Math.Max(2, (int)MathF.Ceiling(MathF.Abs(turn) * 180 / MathF.PI / (r > 2.5f ? 7.5f : r > .45f ? 11.25f : 18f)));
            for (int j = 0; j <= k; j++) { float q = turn * j / k; V2 m = new(n0.X * MathF.Cos(q) - n0.Y * MathF.Sin(q), n0.X * MathF.Sin(q) + n0.Y * MathF.Cos(q)); arcs[i].Add((o + (convex ? m : -m) * r, m)); }
        }
        for (int i = 0; i < n; i++)
        {
            (V2 a, V2 na) = arcs[i][^1]; (V2 b, V2 nb) = arcs[(i + 1) % n][0]; float len = V2.Distance(a, b); int k = Math.Max(1, (int)MathF.Ceiling(len / 2f)); V2 u = len > 1e-4f ? (b - a) / len : default, m = new(-u.Y, u.X);
            f.Add(a, na); float s = f.S[^1]; for (int j = 1; j < k; j++) f.Add(V2.Lerp(a, b, j / (float)k), m); f.Add(b, nb); if (len > .5f) f.Runs.Add((s, f.S[^1]));
            foreach (var q in arcs[(i + 1) % n].Skip(1)) f.Add(q.P, q.N);
        }
        f.Len = f.S[^1]; for (int i = 0; i < f.P.Count; i++) if (!float.IsFinite(f.P[i].X + f.P[i].Y + f.N[i].X + f.N[i].Y)) { Console.WriteLine($"plan bozuk {i}/{f.P.Count} {f.P[i]} {f.N[i]} : {string.Join(' ', c.Select(q => q.ToString()))}"); break; }
        return f;
    }

    /// <summary>Dışa (+) ya da içe (-) kaydırılmış plan; köşeler gönyeli, yarıçap uyarlanır.</summary>
    public Foot Grow(float d)
    {
        int n = Corners.Length; if (Corners.All(c => c.R == 0f)) return Smooth([.. P.Take(P.Count - 1).Select((p, i) => p + N[i] * d)]);
        var c = new (V2, float)[n];
        for (int i = 0; i < n; i++)
        {
            V2 a = Corners[(i - 1 + n) % n].P, b = Corners[i].P, e = Corners[(i + 1) % n].P, d0 = V2.Normalize(b - a), d1 = V2.Normalize(e - b), n0 = new(-d0.Y, d0.X), n1 = new(-d1.Y, d1.X), m = n0 + n1; m /= MathF.Max(.3f, V2.Dot(m, n0));
            bool convex = d0.X * d1.Y - d0.Y * d1.X < 0; c[i] = (b + m * d, MathF.Max(.08f, Corners[i].R + (convex ? d : -d)));
        }
        return Make(c);
    }

    public (V2 P, V2 N) At(float s)
    {
        s = Math.Clamp(s, 0f, Len); int lo = 0, hi = S.Count - 1; while (hi - lo > 1) { int m = (lo + hi) / 2; if (S[m] <= s) lo = m; else hi = m; }
        float t = (s - S[lo]) / MathF.Max(1e-6f, S[hi] - S[lo]); return (V2.Lerp(P[lo], P[hi], t), V2.Normalize(V2.Lerp(N[lo], N[hi], t)));
    }
    public bool Inside(V2 q) { bool r = false; for (int i = 0, j = P.Count - 2; i < P.Count - 1; j = i++) if (P[i].Y > q.Y != P[j].Y > q.Y && q.X < (P[j].X - P[i].X) * (q.Y - P[i].Y) / (P[j].Y - P[i].Y) + P[i].X) r = !r; return r; }
    public float Far(V2 q) { float best = 1e9f; for (int i = 0; i + 1 < P.Count; i++) { V2 d = P[i + 1] - P[i]; float t = Math.Clamp(V2.Dot(q - P[i], d) / d.LengthSquared(), 0, 1); best = MathF.Min(best, V2.Distance(q, P[i] + d * t)); } return best; }
    public (V2 Lo, V2 Hi) Box() => (P.Aggregate(V2.Min), P.Aggregate(V2.Max));
}
