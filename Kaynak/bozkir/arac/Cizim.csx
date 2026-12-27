using System.IO.Compression;

/// <summary>Ham doku ve küçültülmüş katları. renk doğrusal ışığa çevrilir; nro: normal xy, pürüz, oyuk karanlığı.</summary>
sealed class Tex
{
    readonly List<(int N, V4[] P)> _levels = []; static readonly Dictionary<string, Tex?> Known = []; public static string Folder = ""; public V3 Mean { get { V4 v = _levels[^1].P[0]; return new(v.X, v.Y, v.Z); } }
    public static Tex? Get(string name, string kind)
    {
        string file = $"{Folder}/{name}_{kind}.raw"; lock (Known)
        {
            if (Known.TryGetValue(file, out Tex? t)) return t; if (!File.Exists(file)) return Known[file] = null; byte[] b = File.ReadAllBytes(file); int ch = b.Length % (1024 * 1024 * 3) == 0 ? 3 : 4, n = (int)MathF.Round(MathF.Sqrt(b.Length / ch)); var p = new V4[n * n]; var lut = new float[256]; for (int i = 0; i < 256; i++) { float c = i / 255f; lut[i] = kind != "renk" || name == "leke" ? c : c <= .04045f ? c / 12.92f : MathF.Pow((c + .055f) / 1.055f, 2.4f); }
            for (int i = 0; i < p.Length; i++) p[i] = new(lut[b[i * ch]], lut[b[i * ch + 1]], lut[b[i * ch + 2]], ch == 4 ? b[i * 4 + 3] / 255f : 1f); t = new(); t._levels.Add((n, p));
            while (n > 1) { int m = n / 2; var q = new V4[m * m]; for (int y = 0; y < m; y++) for (int x = 0; x < m; x++) q[y * m + x] = (p[2 * y * n + 2 * x] + p[2 * y * n + 2 * x + 1] + p[(2 * y + 1) * n + 2 * x] + p[(2 * y + 1) * n + 2 * x + 1]) * .25f; p = q; n = m; t._levels.Add((n, p)); }
            return Known[file] = t;
        }
    }
    public V4 At(float u, float v, float foot) { float l = Math.Clamp(MathF.Log2(MathF.Max(foot * _levels[0].N, 1e-6f)), 0f, _levels.Count - 1.001f); int i = (int)l; return V4.Lerp(Bi(i, u, v), Bi(i + 1, u, v), l - i); }
    V4 Bi(int l, float u, float v) { (int n, V4[] p) = _levels[l]; u = (u - MathF.Floor(u)) * n - .5f; v = (v - MathF.Floor(v)) * n - .5f; int x = (int)MathF.Floor(u), y = (int)MathF.Floor(v); float fx = u - x, fy = v - y; int m = n - 1; int x0 = x & m, x1 = (x + 1) & m, y0 = (y & m) * n, y1 = ((y + 1) & m) * n; return V4.Lerp(V4.Lerp(p[y0 + x0], p[y0 + x1], fx), V4.Lerp(p[y1 + x0], p[y1 + x1], fx), fy); }
}

static class Draw
{
    public record View(string Name, V3 Eye, V3 To, float Fov = 62f, float Bright = 1f, float Wide = 0f); // Wide > 0: eğimsiz (ortografik), resim genişliği metre
    static float Rnd(ref uint s) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s >> 8) / 16777216f; }

    /// <summary>gather: her piksel örneğinde yumuşak ışık ışını; 0 ise yalnız köşelere pişmiş ışık (oyundaki kaba hâli).</summary>
    public static void Shoot(Tree tree, Batch[] parts, View view, int w, int h, int aa, int gather, string file)
    {
        V3 fw = V3.Normalize(view.To - view.Eye), rt = fw.Y < -.9999f ? V3.UnitX : V3.Normalize(V3.Cross(fw, V3.UnitY)), up = V3.Cross(rt, fw); float foc = view.Wide > 0 ? w * V3.Distance(view.Eye, view.To) / view.Wide : w * .5f / MathF.Tan(view.Fov * MathF.PI / 360f); var img = new V3[w * h]; var seen = new bool[parts.Length]; Tex leke = Tex.Get("leke", "renk")!;

        V3 Light(V3 o, V3 d) { float far = 900f; int hit = tree.Hit(o, d, ref far, out float u, out float v, false, true); return hit < 0 ? Sky.Plain(d) : Bake.Bounce(tree, parts, hit, o + d * far, d, u, v); }
        V3 Trace(V3 o, V3 d, float gone, int depth, ref uint seed, bool pass, int k9)
        {
            float far = 1500f; int hit = tree.Hit(o, d, ref far, out float u, out float v, false, pass); if (hit < 0) return Sky.Seen(d, true); V3 pos = o + d * far;
            var (q, a, b, c) = Bake.Of(parts, hit); if (depth == 0) seen[Bake.PartOf(hit)] = true; Skin skin = K.Skins[q.Skin]; float s = 1 - u - v; V3 n = V3.Normalize(q.N[a] * s + q.N[b] * u + q.N[c] * v), face = tree.Normals[hit]; if (V3.Dot(face, d) > 0) { face = -face; } if (V3.Dot(n, face) < 0) n = -n; float cos = MathF.Max(.02f, -V3.Dot(n, d));
            if (skin.Kind == "cam")
            {
                float fr = .07f + .93f * MathF.Pow(1 - cos, 5); V3 rd = V3.Reflect(d, n), refl = depth < 2 ? Trace(pos + n * .01f, rd, gone + far, depth + 1, ref seed, true, k9) : Sky.Plain(rd); V3 thru = depth < 3 ? Trace(pos + d * .01f, d, gone + far, depth + 1, ref seed, depth > 0, k9) : default; return refl * fr + thru * skin.Tone * (1 - fr);
            }
            float spin = Rnd(ref seed) * .05f; V2 uv = q.Uv[a] * s + q.Uv[b] * u + q.Uv[c] * v; V3 col = q.C[a] * s + q.C[b] * u + q.C[c] * v, alb = skin.Tone * col, nn = n; float rough = skin.Rough, ao = 1f, foot = (gone + far) / (foc * aa) / MathF.Sqrt(cos); bool thin = q.Skin is "ot" or "yaprak";
            if (skin.Kind == "doku")
            {
                float g = skin.Scale; V4 k = Tex.Get(skin.Tex!, "renk")!.At(uv.X * g, uv.Y * g, foot * g), m = Tex.Get(skin.Tex!, "nro")!.At(uv.X * g, uv.Y * g, foot * g); float iri = leke.At(uv.X * .037f, uv.Y * .037f, foot * .037f).X; alb *= new V3(k.X, k.Y, k.Z) * (.94f + .12f * iri); rough = Math.Clamp(rough * m.Z, .05f, 1f); ao = m.W;
                V4 t4 = q.T[a] * s + q.T[b] * u + q.T[c] * v; V3 t = new(t4.X, t4.Y, t4.Z); t = V3.Normalize(t - n * V3.Dot(t, n)); V3 bi = V3.Cross(n, t) * (t4.W < 0 ? 1f : -1f); float nx = m.X * 2 - 1, ny = m.Y * 2 - 1; nn = V3.Normalize(t * nx + bi * ny + n * MathF.Sqrt(MathF.Max(.05f, 1 - nx * nx - ny * ny)));
            }
            if (depth > 1) { float k = V3.Dot(n, Sky.Sun), away = 300f; bool sunny = k > 0 && tree.Hit(pos + n * .02f, Sky.Sun, ref away, out _, out _, true, true) < 0; return alb * (q.L[a] * s + q.L[b] * u + q.L[c] * v + (sunny ? Sky.SunColor * k : default)) + skin.Glow; }
            V3 soft; V3 sx = V3.Normalize(V3.Cross(MathF.Abs(n.Y) > .9f ? V3.UnitX : V3.UnitY, n)), sy = V3.Cross(n, sx); if (gather == 0 || depth > 0 || thin) soft = q.L[a] * s + q.L[b] * u + q.L[c] * v;
            else { soft = default; float j0 = Rnd(ref seed), j1 = Rnd(ref seed); for (int i = 0; i < gather; i++) { float r = (i + j0) / gather, t = MathF.Tau * (i * .61803399f + j1), z = MathF.Sqrt(r); V3 way = sx * (MathF.Cos(t) * z) + sy * (MathF.Sin(t) * z) + n * MathF.Sqrt(1 - r); soft += V3.Min(Light(pos + n * .006f, way), new(4f)); } soft /= gather; }
            soft *= ao; float ndl = V3.Dot(nn, Sky.Sun), lit = 0;
            if (V3.Dot(n, Sky.Sun) > 0 || thin) { float r = MathF.Sqrt((k9 + Rnd(ref seed)) / (aa * aa)) * .012f, t = MathF.Tau * (k9 * .61803399f + Rnd(ref seed) * .16f + spin), away = 400f; V3 to = V3.Normalize(Sky.Sun + Sky.X * (r * MathF.Cos(t)) + Sky.Y * (r * MathF.Sin(t))); lit = tree.Hit(pos + n * .012f, to, ref away, out _, out _, true, true) < 0 ? 1 : 0; }
            V3 sun = Sky.SunColor * lit, o2 = alb * (1 - skin.Metal) * (sun * (thin ? .22f + .62f * MathF.Abs(ndl) : MathF.Max(0, ndl)) + soft) + skin.Glow; if (thin) return o2;
            V3 f0 = V3.Lerp(new(.08f * skin.Spec), alb, skin.Metal); V3 half = V3.Normalize(Sky.Sun - d); float al = rough * rough; al *= al; float nh = MathF.Max(0, V3.Dot(nn, half)), dn = nh * nh * (al - 1) + 1; if (ndl > 0) o2 += f0 * sun * (ndl * MathF.Min(30f, al / (4 * dn * dn + 1e-6f)));
            float fg = MathF.Pow(1 - MathF.Max(0, -V3.Dot(nn, d)), 5) * (1 - rough); V3 fe = f0 + (V3.One - f0) * fg; if (rough < .45f && depth < 2) { V3 rd = V3.Reflect(d, nn); float r = rough * rough * .8f; rd = V3.Normalize(rd + new V3(Rnd(ref seed) - .5f, Rnd(ref seed) - .5f, Rnd(ref seed) - .5f) * r); if (V3.Dot(rd, n) < .01f) rd = V3.Normalize(rd + n * (.02f - V3.Dot(rd, n))); o2 += fe * Trace(pos + n * .01f, rd, gone + far, depth + 1, ref seed, true, k9); } else o2 += fe * soft * (1 - .5f * rough);
            return o2;
        }
        int done = 0; Parallel.For(0, h, new ParallelOptions { MaxDegreeOfParallelism = Bake.Threads }, y =>
        {
            for (int x = 0; x < w; x++)
            {
                uint seed = (uint)(y * 73856093 ^ x * 19349663 ^ 83492791) | 1; for (int i = 0; i < 3; i++) Rnd(ref seed); V3 sum = default;
                for (int j = 0; j < aa; j++) for (int i = 0; i < aa; i++) { float sx = x + (i + .25f + .5f * Rnd(ref seed)) / aa - w * .5f, sy = y + (j + .25f + .5f * Rnd(ref seed)) / aa - h * .5f; sum += Tone(Trace(view.Wide > 0 ? view.Eye + (rt * sx - up * sy) * (view.Wide / w) : view.Eye, view.Wide > 0 ? fw : V3.Normalize(fw * foc + rt * sx - up * sy), 0, 0, ref seed, false, j * aa + i) * view.Bright); }
                img[y * w + x] = sum / (aa * aa);
            }
            Interlocked.Increment(ref done);
        });
        Png(file, img, w, h); var kinds = new HashSet<string>(); long tris = 0; for (int p = 0; p < parts.Length; p++) if (seen[p] && !parts[p].Ghost) { Batch q = parts[p]; kinds.Add(q.Copy == "" ? q.Key : q.Copy + q.Skin); tris += q.I.Count / 3; } int n = kinds.Count; Console.WriteLine($"{view.Name}: görünen {n} yüzey (çizim), {tris / 1000} bin üçgen");
    }

    static V3 Tone(V3 c)
    {
        c *= .765f; var v = new V3(.842479062f * c.X + .0784335999f * c.Y + .0792237451f * c.Z, .0423282422f * c.X + .878468636f * c.Y + .0791661274f * c.Z, .0423756995f * c.X + .0784336f * c.Y + .879142973f * c.Z);
        static float Q(float x) { x = Math.Clamp((MathF.Log2(MathF.Max(x, 1e-10f)) + 12.47393f) / 16.5f, 0, 1); float x2 = x * x, x4 = x2 * x2; return 15.5f * x4 * x2 - 40.14f * x4 * x + 31.96f * x4 - 6.868f * x2 * x + .4298f * x2 + .1191f * x - .00232f; }
        v = new(Q(v.X), Q(v.Y), Q(v.Z)); c = new(1.19687900512f * v.X - .0980208811f * v.Y - .0990297441f * v.Z, -.0528968517f * v.X + 1.15190312990f * v.Y - .0989611768f * v.Z, -.0529716355f * v.X - .0980434501f * v.Y + 1.15107367264f * v.Z);
        c = (c - new V3(.5f)) * 1.17f + new V3(.515f); float g = (c.X + c.Y + c.Z) / 3; c = new V3(g) + (c - new V3(g)) * 1.16f; return V3.Clamp(c, V3.Zero, V3.One);
    }

    static void Png(string file, V3[] img, int w, int h)
    {
        using FileStream f = File.Create(file); f.Write([137, 80, 78, 71, 13, 10, 26, 10]); var table = new uint[256]; for (uint i = 0; i < 256; i++) { uint c = i; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; table[i] = c; }
        void Chunk(string name, byte[] data) { byte[] n = System.Text.Encoding.ASCII.GetBytes(name); byte[] Big(uint v) => [(byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v]; uint c = 0xFFFFFFFF; foreach (byte b in n.Concat(data)) c = table[(c ^ b) & 255] ^ (c >> 8); f.Write(Big((uint)data.Length)); f.Write(n); f.Write(data); f.Write(Big(c ^ 0xFFFFFFFF)); }
        Chunk("IHDR", [(byte)(w >> 24), (byte)(w >> 16), (byte)(w >> 8), (byte)w, (byte)(h >> 24), (byte)(h >> 16), (byte)(h >> 8), (byte)h, 8, 2, 0, 0, 0]);
        var raw = new byte[h * (w * 3 + 1)]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int k = y * (w * 3 + 1) + 1 + x * 3; V3 c = img[y * w + x]; raw[k] = (byte)(c.X * 255 + .5f); raw[k + 1] = (byte)(c.Y * 255 + .5f); raw[k + 2] = (byte)(c.Z * 255 + .5f); }
        var m = new MemoryStream(); using (var z = new ZLibStream(m, CompressionLevel.Fastest, true)) z.Write(raw); Chunk("IDAT", m.ToArray()); Chunk("IEND", []);
    }
}
