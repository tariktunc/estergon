using System.Diagnostics;
using System.Globalization;
using System.Text;

// Toros HAM CIKTI [bak=ad,ad|hepsi|yok] [boy=1600x900] [aa=2] [ince=16] [isin=48] [tur=4] [plan=plan.txt] [olc] [yaz] [is=6]
//   HAM: TOROS'ın dokuları, ham (Kaynak/toros/ham.py). parca: hazır parçaların klasörü (Kaynak/bozkir/parca). olc: yol ve görüş ölçümü, plan.json. yaz: toros.bin ve toros.txt (yaz.gd bunları Godot sahnesine çevirir).
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; Console.OutputEncoding = Encoding.UTF8; string ham = args[0], dir = args[1]; Directory.CreateDirectory(dir); string Arg(string k, string d) => args.FirstOrDefault(a => a.StartsWith(k + "=")) is { } v ? v[(k.Length + 1)..] : d;
var clock = Stopwatch.StartNew(); Tex.Folder = ham; Bake.Threads = int.Parse(Arg("is", "6")); City.Parts = Arg("parca", "Kaynak/bozkir/parca"); City.Build(Arg("plan", "Kaynak/toros/plan2/plan.txt")); int solids = K.Solids.Count; if (!City.Flat && !args.Contains("askersiz")) City.Scale();
foreach (Skin s in K.Skins.Values) s.Mean = s.Kind == "doku" ? Tex.Get(s.Tex!, "renk")!.Mean * s.Tone : s.Tone;
Batch[] whole = K.Finish(), parts = [.. whole.Where(p => !p.Proto)], real = [.. parts.Where(p => !p.Ghost)], once = [.. whole.Where(p => p.Proto)]; Console.WriteLine($"tekil ağ: {real.Where(p => p.Copy == "").Sum(p => p.I.Count / 3)} üçgen; çoğaltılan {once.Length} ağ, {once.Sum(p => p.I.Count / 3)} üçgen, {K.Copies.Count} yer"); Console.WriteLine($"model: {real.Sum(p => p.I.Count / 3)} üçgen, {real.Sum(p => p.P.Count)} köşe, {real.Length} yüzey, {solids} çarpışma kutusu, {clock.ElapsedMilliseconds} ms");
foreach (Batch b in parts) { int bad = b.P.Count(p => !float.IsFinite(p.X + p.Y + p.Z)) + b.N.Count(p => !float.IsFinite(p.X + p.Y + p.Z)); if (bad > 0) Console.WriteLine($"BOZUK {b.Key}: {bad}, grup {b.Group[Math.Max(0, b.P.FindIndex(p => !float.IsFinite(p.X + p.Y + p.Z)))]} n {b.N[Math.Max(0, b.P.FindIndex(p => !float.IsFinite(p.X + p.Y + p.Z)))]} {b.P[Math.Max(0, b.P.FindIndex(p => !float.IsFinite(p.X + p.Y + p.Z)))]}, ilk {b.P.FindIndex(p => !float.IsFinite(p.X + p.Y + p.Z))} {b.P.First(p => float.IsFinite(p.X))}"); }
foreach (var g in real.GroupBy(p => p.Skin).OrderByDescending(g => g.Sum(p => p.I.Count)).Take(8)) Console.WriteLine($"  {g.Key}: {g.Sum(p => p.I.Count / 3)}");
var v3 = new V3[parts.Sum(p => p.I.Count)]; var kind = new byte[v3.Length / 3]; int at = 0; foreach (Batch p in parts) { byte k = K.Skins[p.Skin].Kind switch { "cam" => 1, "yazi" => 2, _ => 0 }; for (int i = 0; i < p.I.Count; i++) { if (i % 3 == 0) kind[at / 3] = k; v3[at++] = p.P[p.I[i]]; } }
Bake.Index(parts); Tex? letters = Tex.Get("yazi", "renk"); var tree = new Tree(v3, kind) { Clear = (t, u, v) => { var (q, a, b, c) = Bake.Of(parts, t); V2 w = q.Uv[a] * (1 - u - v) + q.Uv[b] * u + q.Uv[c] * v; return letters!.At(w.X, w.Y, .0006f).W < .5f; } }; Console.WriteLine($"ağaç {clock.ElapsedMilliseconds} ms");
if (args.Contains("olc")) { Olcum.Run(tree, dir + "/hatlar.txt"); Console.WriteLine($"ölçüm {clock.ElapsedMilliseconds} ms"); }
string look = Arg("bak", "hepsi"); if (look != "yok" || args.Contains("yaz")) { Bake.Run(tree, parts, int.Parse(Arg("isin", "48")), int.Parse(Arg("tur", "4"))); Console.WriteLine($"ışık {clock.ElapsedMilliseconds} ms"); }
if (args.Contains("yaz")) Export.Write(dir, real, once, solids); int[] size = [.. Arg("boy", "1600x900").Split('x').Select(int.Parse)];
foreach (Draw.View v in City.Views.Concat(look == "yazi" ? City.SignViews : [])) { if (look == "yok" || look != "hepsi" && !look.Split(',').Contains(v.Name) && !(look == "yazi" && v.Name.StartsWith("yazi"))) continue; int w = size[0], h = size[1]; if (v.Name == "model") { w = w * 6 / 5; h = w * 5 / 8; } if (v.Wide > 0) h = w * 58 / 116; Draw.Shoot(tree, parts, v, w, h, int.Parse(Arg("aa", "2")), int.Parse(Arg("ince", "16")), $"{dir}/{v.Name}{Arg("ek", "")}.png"); Console.WriteLine($"  {clock.ElapsedMilliseconds / 1000} sn"); }

static class Export
{
    public static void Write(string dir, Batch[] real, Batch[] once, int solids)
    {
        using var f = new BinaryWriter(File.Create(dir + "/toros.bin")); var lines = new List<string>(); void V(V3 v) { f.Write(v.X); f.Write(v.Y); f.Write(v.Z); }
        var used = real.Concat(once).Select(b => b.Skin).ToHashSet(); foreach (var (name, s) in K.Skins.Where(k => used.Contains(k.Key))) lines.Add($"malzeme;{name};{s.Kind};{s.Tex};{K.S(s.Scale)};{K.S(s.Tone.X)};{K.S(s.Tone.Y)};{K.S(s.Tone.Z)};{K.S(s.Rough)};{K.S(s.Spec)};{K.S(s.Metal)};{K.S(s.Glow.X)};{K.S(s.Glow.Y)};{K.S(s.Glow.Z)}");
        // Çoğaltılan ağın ışığı ilk yerinden alınır; her yer kendi ortalama ışığını taşır
        static V3 Mean(IEnumerable<Batch> b) { V3 s = default; int n = 0; foreach (Batch q in b) foreach (V3 l in q.L) { s += l; n++; } return s / Math.Max(1, n); }
        foreach (Batch p in once) { Batch? q = real.FirstOrDefault(r => r.Copy == p.Copy && r.Skin == p.Skin && r.L.Length == p.P.Count); V3 mean = Mean(real.Where(r => r.Copy == p.Copy.Replace("_uzak", ""))); p.L = q?.L ?? [.. p.P.Select(_ => mean)]; }
        for (int i = 0; i < K.Copies.Count; i++) { var c = K.Copies[i]; V3 g = Mean(real.Where(r => r.Copy == c.Name && r.Turn == i)) / V3.Max(new V3(.01f), Mean(once.Where(r => r.Copy == c.Name))); lines.Add($"kopya;{c.Name};{K.S(c.At.X)};{K.S(c.At.Y)};{K.S(c.At.Z)};{K.S(c.Yaw)};{K.S(c.Size)};{K.S(g.X)};{K.S(g.Y)};{K.S(g.Z)}"); }
        foreach (Batch p in real.Where(r => r.Copy == "").Concat(once)) { lines.Add(p.Proto ? $"parca;{p.Copy};;{p.Skin};{p.P.Count};{p.I.Count};{f.BaseStream.Position}" : $"yuzey;{p.Tile};{(p.Fine ? "ince" : "ana")};{p.Skin};{p.P.Count};{p.I.Count};{f.BaseStream.Position}"); foreach (V3 v in p.P) V(v); foreach (V3 v in p.N) V(v); foreach (V4 t in p.T) { f.Write(t.X); f.Write(t.Y); f.Write(t.Z); f.Write(t.W); } foreach (V2 u in p.Uv) { f.Write(u.X); f.Write(u.Y); } foreach (V3 c in p.C) { V(c); f.Write(1f); } foreach (V3 l in p.L) { V3 g = V3.SquareRoot(V3.Clamp(l / 4f, default, V3.One)) * 255; f.Write((byte)(g.X + .5f)); f.Write((byte)(g.Y + .5f)); f.Write((byte)(g.Z + .5f)); f.Write((byte)255); } for (int i = 0; i < p.I.Count; i += 3) { f.Write(p.I[i]); f.Write(p.I[i + 2]); f.Write(p.I[i + 1]); } }
        foreach (Solid s in K.Solids.Take(solids)) lines.Add($"kutu;{s.Name};{K.S(s.Center.X)};{K.S(s.Center.Y)};{K.S(s.Center.Z)};{K.S(s.Size.X)};{K.S(s.Size.Y)};{K.S(s.Size.Z)};{K.S(s.Yaw)};{K.S(s.Roll)}"); File.WriteAllLines(dir + "/toros.txt", lines);
    }
}
