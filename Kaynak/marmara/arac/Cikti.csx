using System.Text.Json;
using System.Text.Json.Nodes;

/// <summary>Modeli oyuna aktarılabilir biçimde yazar: marmara.glb (karo ve malzemeye göre ağlar), carpisma.json (yalnız kutular).</summary>
static class Cikti
{
    public static void Yaz(string k, Yuzey[] ys)
    {
        var bin = new MemoryStream(); var w = new BinaryWriter(bin); var acc = new JsonArray(); var bv = new JsonArray(); var img = new JsonArray(); var tex = new JsonArray(); var mats = new JsonArray(); var resim = new Dictionary<string, int>();
        int Al(int tur, int n, string sekil, Action yaz, V3? a = null, V3? b = null, bool norm = false, int hedef = 34962) { while (bin.Length % 4 != 0) w.Write((byte)0); w.Flush(); long s = bin.Length; yaz(); w.Flush(); bv.Add(new JsonObject { ["buffer"] = 0, ["byteOffset"] = s, ["byteLength"] = bin.Length - s, ["target"] = hedef }); var o = new JsonObject { ["bufferView"] = bv.Count - 1, ["componentType"] = tur, ["count"] = n, ["type"] = sekil }; if (norm) o["normalized"] = true; if (a is { } p && b is { } q) { o["min"] = new JsonArray(p.X, p.Y, p.Z); o["max"] = new JsonArray(q.X, q.Y, q.Z); } acc.Add(o); return acc.Count - 1; }
        int Resim(string f) { if (resim.TryGetValue(f, out int i)) return i; img.Add(new JsonObject { ["uri"] = "../doku/" + f }); tex.Add(new JsonObject { ["source"] = img.Count - 1, ["sampler"] = 0 }); return resim[f] = tex.Count - 1; }
        foreach (Mat m in K.Matlar)
        {
            var pbr = new JsonObject { ["metallicFactor"] = m.Metal, ["roughnessFactor"] = m.Tur == "duz" && m.Doku is not null ? 0.7f * m.Puruz : m.Puruz }; float sa = m.Tur == "cam" ? 0.18f : 1f; pbr["baseColorFactor"] = new JsonArray(Min(1, m.Ton.X), Min(1, m.Ton.Y), Min(1, m.Ton.Z), sa); var o = new JsonObject { ["name"] = m.Ad, ["pbrMetallicRoughness"] = pbr };
            if (m.Doku is { } d) { bool png = m.Tur is "yaprak" or "yazi"; pbr["baseColorTexture"] = new JsonObject { ["index"] = Resim(d + (png ? "_renk.png" : "_renk.jpg")) }; if (!png) o["normalTexture"] = new JsonObject { ["index"] = Resim(d + "_normal.jpg"), ["scale"] = m.Kabart }; if (png) { o["alphaMode"] = "MASK"; o["alphaCutoff"] = 0.5f; o["doubleSided"] = m.Tur == "yaprak"; } } if (m.Tur == "cam") { o["alphaMode"] = "BLEND"; o["doubleSided"] = true; }
            if (m.Isik != default) { float g = Max(1, Max(m.Isik.X, Max(m.Isik.Y, m.Isik.Z))); o["emissiveFactor"] = new JsonArray(m.Isik.X / g, m.Isik.Y / g, m.Isik.Z / g); o["extensions"] = new JsonObject { ["KHR_materials_emissive_strength"] = new JsonObject { ["emissiveStrength"] = g } }; } mats.Add(o);
        }
        var meshes = new JsonArray(); var nodes = new JsonArray();
        foreach (var g in ys.GroupBy(y => (y.Karo, y.Ince)).OrderBy(g => g.Key))
        {
            var pr = new JsonArray(); foreach (Yuzey y in g)
            {
                V3 a = new(1e9f), b = new(-1e9f); foreach (V3 p in y.P) { a = V3.Min(a, p); b = V3.Max(b, p); } float o = y.Mat.Olcek; void Uc(List<V3> l) { foreach (V3 p in l) { w.Write(p.X); w.Write(p.Y); w.Write(p.Z); } }
                var at = new JsonObject { ["POSITION"] = Al(5126, y.P.Count, "VEC3", () => Uc(y.P), a, b), ["NORMAL"] = Al(5126, y.P.Count, "VEC3", () => Uc(y.N)), ["TEXCOORD_0"] = Al(5126, y.P.Count, "VEC2", () => { foreach (V2 p in y.Uv) { w.Write(p.X * o); w.Write(p.Y * o); } }) };
                if (y.E.Length == y.P.Count) at["_ISIK"] = Al(5121, y.P.Count, "VEC4", () => { foreach (V3 e in y.E) { V3 q = V3.SquareRoot(V3.Clamp(e / 4f, default, V3.One)); w.Write((byte)(q.X * 255 + .5f)); w.Write((byte)(q.Y * 255 + .5f)); w.Write((byte)(q.Z * 255 + .5f)); w.Write((byte)255); } }, norm: true);
                pr.Add(new JsonObject { ["attributes"] = at, ["indices"] = Al(5125, y.I.Count, "SCALAR", () => { foreach (int i in y.I) w.Write(i); }, hedef: 34963), ["material"] = y.Mat.Id });
            }
            string ad = $"Karo{g.Key.Karo}_{(g.Key.Ince ? "ince" : "ana")}"; meshes.Add(new JsonObject { ["name"] = ad, ["primitives"] = pr }); nodes.Add(new JsonObject { ["name"] = ad, ["mesh"] = meshes.Count - 1 });
        }
        while (bin.Length % 4 != 0) w.Write((byte)0); w.Flush(); var kok = new JsonObject { ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "MARMARA aracı" }, ["extensionsUsed"] = new JsonArray("KHR_materials_emissive_strength"), ["scene"] = 0, ["scenes"] = new JsonArray(new JsonObject { ["name"] = "Sehir", ["nodes"] = new JsonArray([.. Enumerable.Range(0, nodes.Count).Select(i => (JsonNode)i)]) }), ["nodes"] = nodes, ["meshes"] = meshes, ["materials"] = mats, ["textures"] = tex, ["images"] = img, ["samplers"] = new JsonArray(new JsonObject { ["wrapS"] = 10497, ["wrapT"] = 10497, ["minFilter"] = 9987, ["magFilter"] = 9729 }), ["accessors"] = acc, ["bufferViews"] = bv, ["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = bin.Length }) };
        byte[] js = System.Text.Encoding.UTF8.GetBytes(kok.ToJsonString()); int pad = (4 - js.Length % 4) % 4; using var f = new BinaryWriter(File.Create(k + "/marmara.glb")); f.Write(0x46546C67u); f.Write(2u); f.Write((uint)(12 + 8 + js.Length + pad + 8 + bin.Length)); f.Write((uint)(js.Length + pad)); f.Write(0x4E4F534Au); f.Write(js); for (int i = 0; i < pad; i++) f.Write((byte)32); f.Write((uint)bin.Length); f.Write(0x004E4942u); bin.Position = 0; bin.CopyTo(f.BaseStream);
        File.WriteAllText(k + "/carpisma.json", JsonSerializer.Serialize(K.Cisim.Select(c => new { ad = c.Ad, merkez = new[] { c.C.X, c.C.Y, c.C.Z }, boyut = new[] { c.B.X, c.B.Y, c.B.Z }, eksenler = new[] { c.T.X.X, c.T.X.Y, c.T.X.Z, c.T.Y.X, c.T.Y.Y, c.T.Y.Z, c.T.Z.X, c.T.Z.Y, c.T.Z.Z } }))); Console.WriteLine($"marmara.glb {new FileInfo(k + "/marmara.glb").Length / 1048576f:0.0} MB, {ys.Length} yüzey, çarpışma {K.Cisim.Count} kutu");
    }

    /// <summary>Oyun için: kent.txt (malzeme, yüzey, kutu, örtücü satırları) ve kent.bin (köşe dizileri). Kaynak/marmara/yaz.gd okur.</summary>
    public static void Oyun(string k, Yuzey[] ys)
    {
        const float Guc = 1.25f; // Oyunun güneşi aracınkinden bu kadar güçlü; pişmiş ışık da aynı oranda büyür
        using var s = new StreamWriter(k + "/kent.txt"); using var w = new BinaryWriter(File.Create(k + "/kent.bin")); var kul = ys.Select(y => y.Mat).Distinct().ToHashSet();
        foreach (Mat m in K.Matlar.Where(kul.Contains)) { float pur = m.Doku is { } d && m.Tur == "duz" && Doku.Al(d, "normal") is { } nd ? nd.At(0, 0, 9f).W * m.Puruz : m.Puruz; s.WriteLine($"malzeme;{m.Ad};{m.Tur};{m.Doku};{m.Olcek:0.#####};{m.Ton.X:0.####};{m.Ton.Y:0.####};{m.Ton.Z:0.####};{pur:0.###};{m.Metal:0.##};{m.Parlak:0.###};{m.Kabart:0.##};{m.Isik.X * Guc:0.###};{m.Isik.Y * Guc:0.###};{m.Isik.Z * Guc:0.###}"); }
        foreach (Yuzey y in ys)
        {
            var t = new V3[y.P.Count]; var b = new V3[y.P.Count]; float o = y.Mat.Olcek; for (int i = 0; i < y.I.Count; i += 3) { int p = y.I[i], q = y.I[i + 1], r = y.I[i + 2]; V2 u = y.Uv[q] - y.Uv[p], v = y.Uv[r] - y.Uv[p]; float det = u.X * v.Y - u.Y * v.X; if (Abs(det) < 1e-10f) continue; V3 e = y.P[q] - y.P[p], f = y.P[r] - y.P[p], du = (e * v.Y - f * u.Y) / det, dv = (f * u.X - e * v.X) / det; foreach (int j in new[] { p, q, r }) { t[j] += du; b[j] += dv; } }
            s.WriteLine($"yuzey;{y.Karo};{(y.Ince ? "ince" : "ana")};{y.Mat.Ad};{y.P.Count};{y.I.Count};{w.BaseStream.Position}"); foreach (V3 p in y.P) Yaz3(p); foreach (V3 n in y.N) Yaz3(n);
            for (int i = 0; i < t.Length; i++) { V3 n = y.N[i], q = t[i] - n * V3.Dot(n, t[i]); q = q.LengthSquared() < 1e-12f ? V3.Normalize(V3.Cross(n, Abs(n.Z) > 0.9f ? V3.UnitX : V3.UnitZ)) : V3.Normalize(q); Yaz3(q); w.Write(V3.Dot(V3.Cross(n, q), b[i]) > 0 ? -1f : 1f); }
            foreach (V2 v in y.Uv) { w.Write(v.X * o); w.Write(v.Y * o); } foreach (V3 e in y.E) { V3 q = V3.SquareRoot(V3.Clamp(e * Guc / 5f, default, V3.One)); w.Write((byte)(q.X * 255 + .5f)); w.Write((byte)(q.Y * 255 + .5f)); w.Write((byte)(q.Z * 255 + .5f)); w.Write((byte)255); }
            for (int i = 0; i < y.I.Count; i += 3) { int p = y.I[i], q = y.I[i + 1], r = y.I[i + 2]; if (V3.Dot(V3.Cross(y.P[q] - y.P[p], y.P[r] - y.P[p]), y.N[p] + y.N[q] + y.N[r]) > 0) (q, r) = (r, q); w.Write(p); w.Write(q); w.Write(r); } // Godot'ta ön yüz saat yönündedir
        }
        void Yaz3(V3 p) { w.Write(p.X); w.Write(p.Y); w.Write(p.Z); }
        foreach (var c in K.Cisim) s.WriteLine(FormattableString.Invariant($"kutu;{c.Ad};{c.C.X:0.####};{c.C.Y:0.####};{c.C.Z:0.####};{c.B.X:0.####};{c.B.Y:0.####};{c.B.Z:0.####};{c.T.X.X:0.######};{c.T.X.Y:0.######};{c.T.X.Z:0.######};{c.T.Y.X:0.######};{c.T.Y.Y:0.######};{c.T.Y.Z:0.######};{c.T.Z.X:0.######};{c.T.Z.Y:0.######};{c.T.Z.Z:0.######}"));
        // Yapıların içine sığan en büyük dik kutular örtücüdür; vitrin odalarını kapatmasın diye 1,8 m içeride durur
        foreach (Yapi y in Sahne.B) if (Ortucu(y.nok) is var (a, e) && (e - a).X > 2 && (e - a).Y > 2) { float alt = Min(y.taban, y.kot?.Min() ?? y.taban), ust = y.Ust; s.WriteLine($"ortucu;{(a.X + e.X) / 2:0.##};{(alt + ust) / 2 + 0.4f:0.##};{(a.Y + e.Y) / 2:0.##};{e.X - a.X:0.##};{ust - alt - 0.8f:0.##};{e.Y - a.Y:0.##}"); }
        // Gök kubbesi: bulutlu yaz göğü, 2048x1024 (ufkun altı uzak deniz)
        var g = new byte[2048 * 1024 * 3]; for (int j = 0; j < 1024; j++) for (int i = 0; i < 2048; i++) { float t = PI * (j + 0.5f) / 1024, f = Tau * (i + 0.5f) / 2048; V3 c = Gok.Bak(new(Sin(t) * Cos(f), Cos(t), Sin(t) * Sin(f))); int q = (j * 2048 + i) * 3; g[q] = S(c.X); g[q + 1] = S(c.Y); g[q + 2] = S(c.Z); } static byte S(float v) { v = Math.Clamp(v / 2f, 0, 1); return (byte)(255 * (v <= 0.0031308f ? v * 12.92f : 1.055f * Pow(v, 1 / 2.4f) - 0.055f) + .5f); }
        File.WriteAllBytes(k + "/gok_2048x1024.rgb", g); Console.WriteLine($"kent.bin {w.BaseStream.Position / 1048576f:0.0} MB, {kul.Count} malzeme");
    }
    static (V2, V2) Ortucu(V2[] p) => Dik(p, 0.5f, 1.8f, 1).FirstOrDefault();
    /// <summary>Çokgenin içine sığan dik kutular, büyükten küçüğe; pay kadar içeride dururlar.</summary>
    public static List<(V2 A, V2 B)> Dik(V2[] p, float adim, float pay, int enCok)
    {
        bool Ic(float x, float z) { bool c = false; for (int i = 0, j = p.Length - 1; i < p.Length; j = i++) if (p[i].Y > z != p[j].Y > z && x < (p[j].X - p[i].X) * (z - p[i].Y) / (p[j].Y - p[i].Y) + p[i].X) c = !c; return c; }
        float x0 = p.Min(q => q.X), x1 = p.Max(q => q.X), z0 = p.Min(q => q.Y), z1 = p.Max(q => q.Y); int nx = (int)((x1 - x0) / adim), nz = (int)((z1 - z0) / adim); var d = new bool[nx, nz]; var o = new List<(V2, V2)>();
        for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) d[i, j] = Enumerable.Range(0, 12).All(k => Ic(x0 + (i + 0.5f) * adim + pay * Cos(k * Tau / 12), z0 + (j + 0.5f) * adim + pay * Sin(k * Tau / 12))); // Çevresi de içeride kalan kareler
        while (o.Count < enCok)
        {
            int en = 0, a = 0, b = 0, c = 0, e = 0; var h = new int[nx]; for (int j = 0; j < nz; j++) { for (int i = 0; i < nx; i++) h[i] = d[i, j] ? h[i] + 1 : 0; for (int i = 0; i < nx; i++) { int m = h[i]; for (int k = i; k < nx && m > 0; k++) { m = Math.Min(m, h[k]); if (m * (k - i + 1) > en) { en = m * (k - i + 1); (a, b, c, e) = (i, j + 1 - m, k + 1, j + 1); } } } }
            if (en * adim * adim < 0.7f) break; o.Add((new(x0 + a * adim, z0 + b * adim), new(x0 + c * adim, z0 + e * adim))); for (int i = a; i < c; i++) for (int j = b; j < e; j++) d[i, j] = false;
        }
        return o;
    }
}
