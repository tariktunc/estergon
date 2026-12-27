using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Ekran kartının yükü. "olcu": altı sabit noktadan görünen çizim ve üçgen sayısı, pencere açmadan (motorun ayıklama kuralları burada
/// yinelenir: görüş açısı, uzaklık sınırı, uzakta sadeleşme, örtücüler). --klasor verilirse her noktanın yazılımla çizilmiş resmi de çıkar.
/// --tara=1 her <see cref="Tuning"/> seçeneğini tek tek ve hepsini birlikte sayar. Aynı noktalarda gerçek kare hızı: SpeedTests.cs, "kare".
/// </summary>
public partial class Tests
{
    private async Task Measure()
    {
        await Ticks(2);
        if (_args.ContainsKey("tara"))
        {
            Compare();
            return;
        }
        string folder = _args.GetValueOrDefault("klasor", "");
        var town = new Scenery(_main.Map, bool.Parse(_args.GetValueOrDefault("ortu", "true")));
        GD.Print($"sahne: {town.Items.Count} parça, {town.Items.Sum(i => i.Full * (long)i.Places.Length)} üçgen; doku {town.TextureMegabytes(_main.Map):0} MB, ağ {town.MeshMegabytes():0.0} MB; kalite {TownLight.Quality}, {town.Lights} yönlü ışık");
        GD.Print($"{"nokta",-14}{"parça",7}{"çizim",7}{"üçgen",10}{"gölge çizim",13}{"gölge üçgen",13}{"saydam %",10}");
        var size = new Vector2I(1920, 1080);
        foreach ((string name, Vector3 eye, Vector3 look) in Views(_main.Map))
        {
            Scenery.Count c = town.Look(eye, look, GameSettings.CameraFov, size, town.ShadowSplits, town.ShadowReach);
            float clear = 0f;
            if (folder.Length > 0) clear = town.Paint(eye, look, GameSettings.CameraFov, new Vector2I(1600, 900), $"{folder}/{name.Replace(' ', '_')}.png");
            if (_args.ContainsKey("tur")) foreach ((string kind, (int draws, long mass)) in town.Kinds.OrderByDescending(k => k.Value.Triangles).Take(16)) GD.Print($"    {kind,-28}{draws,6}{mass,10}");
            GD.Print($"{name,-14}{c.Items,7}{c.Draws,7}{c.Triangles,10}{c.ShadowDraws,13}{c.ShadowTriangles,13}{clear * 100f,10:0.0}");
        }
        if (folder.Length > 0) town.Paint(new Vector3(0f, 150f, 1f), new Vector3(0f, 0f, 0f), 50f, new Vector2I(1600, 1600), $"{folder}/ustten.png");
    }

    /// <summary>Seçeneklerin altı noktadaki toplam yükü. Ekran kartının süresi buradan çıkmaz; yalnız motorun çizeceği parçalar sayılır.</summary>
    private void Compare()
    {
        GD.Print($"kalite {TownLight.Quality}; altı noktanın toplamı");
        GD.Print($"{"seçenek",-12}{"çizim",8}{"üçgen",11}{"gölge çizim",13}{"gölge üçgen",13}{"işaret",8}{"yönlü ışık",12}{"asker+harita doku MB",22}{"ağ MB",8}");
        foreach (string[] names in Tuning.All.Select(o => new[] { o.Name }).Prepend([]).Append(["hepsi"]))
        {
            Tuning.Set(names);
            var town = new Scenery(_main.Map, true);
            (long draws, long triangles, long shadowDraws, long shadowTriangles, long signs) = (0, 0, 0, 0, 0);
            foreach ((_, Vector3 eye, Vector3 look) in Views(_main.Map))
            {
                Scenery.Count c = town.Look(eye, look, GameSettings.CameraFov, new Vector2I(1920, 1080), town.ShadowSplits, town.ShadowReach);
                (draws, triangles, shadowDraws, shadowTriangles, signs) = (draws + c.Draws, triangles + c.Triangles, shadowDraws + c.ShadowDraws, shadowTriangles + c.ShadowTriangles, signs + c.Signs);
            }
            GD.Print($"{(names.Length == 0 ? "(yok)" : names[0]),-12}{draws,8}{triangles,11}{shadowDraws,13}{shadowTriangles,13}{signs,8}{town.Lights,12}{town.TextureMegabytes(_main.Map),22:0}{town.MeshMegabytes(),8:0.0}");
        }
        Tuning.Set([]);
    }
}

/// <summary>Kurulu haritanın bütün çizilen parçaları; motorun o noktadan ne çizeceğini sayar ve yazılımla resmini çıkarır.</summary>
public sealed class Scenery
{
    public sealed class Item
    {
        public required string Name;
        public required Mesh Mesh;
        public required int Surface;
        public required Transform3D[] Places;
        public required Aabb Bounds;
        public required Material? Material;
        public required bool Drawn, Casts;
        public required float Range, Bias;
        public required int[][] Index; // İlki en ayrıntılı hâl
        public required float[] Edges; // Her sade hâlin hatası (m)
        public Rect2 Baked; // Işık haritasındaki yeri; boşsa haritada yok
        public int Slice;
        public int Full => Index[0].Length / 3;
        /// <summary>Adın türü: "Yuzey_c0_1_12" → "Yuzey_c", "window_wood_013" → "window_wood_".</summary>
        public string Kind => Name.StartsWith("Yuzey_") ? new string([.. Name.TakeWhile((c, i) => i < 6 || char.IsLetter(c))]) : Name.StartsWith('@') ? "kod" : Name.TrimEnd("0123456789".ToCharArray());
        public Vector3[] Points = null!, Normals = null!;
        public Vector2[]? Uv, Uv2;
        public Color[]? Colors;
        public bool Clear; // Saydam
    }

    /// <summary>Son bakışta parça türlerinin çizimi ve üçgeni.</summary>
    public readonly Dictionary<string, (int Draws, long Triangles)> Kinds = [];

    public readonly record struct Count(int Items, int Draws, long Triangles, int ShadowDraws, long ShadowTriangles, int Signs);

    public readonly List<Item> Items = [];
    private readonly List<(Transform3D At, Vector3 Size)> _blocks = [];
    private readonly bool _occlude;
    private readonly DirectionalLight3D? _sun;
    private readonly string _bake;

    public int ShadowSplits => _sun!.DirectionalShadowMode switch { DirectionalLight3D.ShadowMode.Parallel4Splits => 4, DirectionalLight3D.ShadowMode.Parallel2Splits => 2, _ => 1 };
    public float ShadowReach => _sun!.DirectionalShadowMaxDistance;
    /// <summary>Yanan yönlü ışıklar; her biri ekrandaki her noktada hesaplanır.</summary>
    public readonly int Lights;
    private readonly List<Decal> _signs;
    private long _meshBytes;
    private readonly float _loose; // Sadeleşen ağın ekranda kaç nokta kaymasına izin var

    public Scenery(TownMap map, bool occlude)
    {
        _loose = map.GetViewport().MeshLodThreshold;
        _occlude = occlude && map.GetViewport().UseOcclusionCulling;
        Lights = map.FindChildren("*", "DirectionalLight3D", true, false).Cast<DirectionalLight3D>().Count(l => l.Visible);
        _signs = [.. map.FindChildren("*", "Decal", true, false).Cast<Decal>()];
        var baked = new Dictionary<Node, (Rect2, int)>();
        LightmapGI? gi = map.GetChildren().OfType<LightmapGI>().FirstOrDefault();
        _bake = ProjectSettings.GlobalizePath(map.Plan.Folder + "isik.exr");
        if (gi is not null)
        {
            var users = gi.LightData.Get("user_data").AsGodotArray();
            for (int i = 0; i < users.Count; i += 4)
                if (gi.GetNodeOrNull(users[i].AsNodePath()) is { } node) baked[node] = (users[i + 1].AsRect2(), users[i + 2].AsInt32());
        }
        _sun = map.FindChildren("*", "DirectionalLight3D", true, false).Cast<DirectionalLight3D>().FirstOrDefault(l => l.ShadowEnabled);
        var parts = new Dictionary<(Mesh, int), (int[][], float[], Vector3[], Vector3[], Vector2[]?, Vector2[]?, Color[]?)>();
        foreach (Node node in map.FindChildren("*", "GeometryInstance3D", true, false))
        {
            var shape = (GeometryInstance3D)node;
            if (!shape.IsVisibleInTree()) continue;
            Mesh? mesh = node switch { MeshInstance3D m => m.Mesh, MultiMeshInstance3D m => m.Multimesh.Mesh, _ => null };
            if (mesh is null) continue;
            Transform3D[] places = node is MultiMeshInstance3D many
                ? TownMap.PlacesOf(many)
                : [shape.GlobalTransform];
            Aabb box = places[0] * mesh.GetAabb();
            foreach (Transform3D at in places) box = box.Merge(at * mesh.GetAabb());
            (Rect2 spot, int slice) = baked.GetValueOrDefault(node);
            for (int s = 0; s < mesh.GetSurfaceCount(); s++)
            {
                if (!parts.TryGetValue((mesh, s), out var data)) parts[(mesh, s)] = data = Read(mesh, s);
                Material? skin = shape.MaterialOverride ?? (node as MeshInstance3D)?.GetSurfaceOverrideMaterial(s) ?? mesh.SurfaceGetMaterial(s);
                Items.Add(new Item
                {
                    Name = node.Name, Mesh = mesh, Surface = s, Places = places, Bounds = box, Material = skin, Range = shape.VisibilityRangeEnd, Bias = shape.LodBias,
                    Drawn = shape.CastShadow != GeometryInstance3D.ShadowCastingSetting.ShadowsOnly, Casts = shape.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off,
                    Index = data.Item1, Edges = data.Item2, Points = data.Item3, Normals = data.Item4, Uv = data.Item5, Uv2 = data.Item6, Colors = data.Item7, Baked = spot, Slice = slice,
                    Clear = skin is ShaderMaterial { Shader.Code: var code } && code.Contains("ALPHA =") || skin is BaseMaterial3D { Transparency: BaseMaterial3D.TransparencyEnum.Alpha },
                });
            }
        }
        foreach (Node node in map.FindChildren("*", "OccluderInstance3D", true, false))
            if (node is OccluderInstance3D { Occluder: BoxOccluder3D shape } block) _blocks.Add((block.GlobalTransform, shape.Size));
    }

    private (int[][], float[], Vector3[], Vector3[], Vector2[]?, Vector2[]?, Color[]?) Read(Mesh mesh, int s)
    {
        Godot.Collections.Array a = mesh.SurfaceGetArrays(s);
        Vector3[] points = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        int[] full = a[(int)Mesh.ArrayType.Index].AsInt32Array();
        if (full.Length == 0) full = [.. Enumerable.Range(0, points.Length)];
        var index = new List<int[]> { full };
        var edges = new List<float>();
        var data = RenderingServer.MeshGetSurface(mesh.GetRid(), s);
        foreach (string part in new[] { "vertex_data", "attribute_data", "index_data" })
            if (data.TryGetValue(part, out Variant buffer)) _meshBytes += buffer.AsByteArray().Length;
        if (data.TryGetValue("lods", out Variant lods))
            foreach (Godot.Collections.Dictionary lod in lods.AsGodotArray<Godot.Collections.Dictionary>())
            {
                byte[] bytes = lod["index_data"].AsByteArray();
                _meshBytes += bytes.Length;
                bool wide = data["vertex_count"].AsInt32() > 65536;
                var list = new int[bytes.Length / (wide ? 4 : 2)];
                for (int i = 0; i < list.Length; i++) list[i] = wide ? BitConverter.ToInt32(bytes, i * 4) : BitConverter.ToUInt16(bytes, i * 2);
                index.Add(list);
                edges.Add(lod["edge_length"].AsSingle());
            }
        T[]? Some<T>(T[] values) => values.Length == points.Length ? values : null;
        return ([.. index], [.. edges], points, Some(a[(int)Mesh.ArrayType.Normal].AsVector3Array()) ?? new Vector3[points.Length],
            Some(a[(int)Mesh.ArrayType.TexUV].AsVector2Array()), Some(a[(int)Mesh.ArrayType.TexUV2].AsVector2Array()), Some(a[(int)Mesh.ArrayType.Color].AsColorArray()));
    }

    /// <summary>Ağların köşe ve üçgen sıraları (sade hâlleriyle).</summary>
    public double MeshMegabytes() => _meshBytes / 1048576.0;

    /// <summary>Haritada ve askerlerde kullanılan dokuların ekran kartındaki yeri.</summary>
    public double TextureMegabytes(TownMap map)
    {
        var seen = new HashSet<ulong>();
        double total = 0.0;
        void Add(Texture2D? texture)
        {
            if (texture is null || !seen.Add(texture.GetInstanceId())) return;
            if (texture.GetImage() is { } image) total += (image.GetData().Length - map.Shrunk.GetValueOrDefault(texture)) / 1048576.0;
        }
        foreach (Material material in Items.Select(i => i.Material).OfType<Material>().Distinct())
            if (material is ShaderMaterial { Shader: { } shader } made)
                foreach (Godot.Collections.Dictionary uniform in shader.GetShaderUniformList()) Add(made.GetShaderParameter(uniform["name"].AsString()).AsGodotObject() as Texture2D);
            else if (material is BaseMaterial3D plain)
                for (int i = 0; i < (int)BaseMaterial3D.TextureParam.Max; i++) Add(plain.GetTexture((BaseMaterial3D.TextureParam)i));
        foreach (string file in Assets.Files.Where(f => f.StartsWith("res://Varliklar/asker/") && f.EndsWith(".jpg"))) Add(GD.Load<Texture2D>(file));
        return total;
    }

    // ---------------------------------------------------------------- Sayma

    private const float Near = 0.05f;

    /// <summary>Görüş noktasından bir karede çizilenler. Aynı ağ ve sadelikteki ışık haritalı parçaları motor tek çağrıda toplar.</summary>
    public Count Look(Vector3 eye, Vector3 look, float fov, Vector2I size, int splits, float reach)
    {
        Transform3D camera = new Transform3D(Basis.Identity, eye).LookingAt(look, Vector3.Up);
        float tall = Mathf.Tan(Mathf.DegToRad(fov) * 0.5f), wide = tall * size.X / size.Y;
        float[]? depth = _occlude ? Blocks(camera, tall, wide) : null;
        int items = 0;
        long triangles = 0;
        Kinds.Clear();
        var draws = new HashSet<(Mesh, int, int, Material?, bool)>();
        foreach (Item item in Items.Where(i => i.Drawn))
        {
            if (!InView(camera, tall, wide, item.Bounds) || item.Range > 0f && item.Bounds.GetCenter().DistanceTo(eye) > item.Range) continue;
            if (depth is not null && Hidden(camera, tall, wide, depth, item.Bounds)) continue;
            int lod = Lod(item, camera, wide, size.X);
            items++;
            triangles += item.Index[lod].Length / 3 * (long)item.Places.Length;
            bool fresh = draws.Add((item.Mesh, item.Surface, lod, item.Material, item.Bounds.Size.X < 0f));
            (int own, long mass) = Kinds.GetValueOrDefault(item.Kind);
            Kinds[item.Kind] = (own + (fresh ? 1 : 0), mass + item.Index[lod].Length / 3 * (long)item.Places.Length);
        }

        // Gölge: her basamakta, güneş yönünde o basamağın görüş hacmine değen parçalar
        var shadow = (Draws: 0, Triangles: 0L);
        Basis sun = _sun!.GlobalBasis.Orthonormalized();
        float[] ends = splits switch { 1 => [1f], 2 => [_sun.DirectionalShadowSplit1, 1f], _ => [_sun.DirectionalShadowSplit1, _sun.DirectionalShadowSplit2, _sun.DirectionalShadowSplit3, 1f] };
        for (int s = 0; s < splits; s++)
        {
            float from = (s == 0 ? 0f : ends[s - 1]) * reach, to = ends[s] * reach;
            Vector3 low = Vector3.One * 1e9f, high = -low;
            foreach (float d in (ReadOnlySpan<float>)[from, to])
            foreach (float x in (ReadOnlySpan<float>)[-1f, 1f])
            foreach (float y in (ReadOnlySpan<float>)[-1f, 1f])
            {
                Vector3 p = (camera * new Vector3(x * wide * d, y * tall * d, -d)) * sun; // Işığın eksenlerinde
                low = low.Min(p);
                high = high.Max(p);
            }
            var seen = new HashSet<(Mesh, int, int, Material?)>();
            foreach (Item item in Items.Where(i => i.Casts && !i.Clear))
            {
                Vector3 a = Vector3.One * 1e9f, b = -a;
                for (int k = 0; k < 8; k++) { Vector3 p = item.Bounds.GetEndpoint(k) * sun; a = a.Min(p); b = b.Max(p); }
                if (b.X < low.X || a.X > high.X || b.Y < low.Y || a.Y > high.Y || b.Z < low.Z) continue;
                if (item.Range > 0f && item.Bounds.GetCenter().DistanceTo(eye) > item.Range) continue;
                int lod = Lod(item, camera, wide, size.X);
                seen.Add((item.Mesh, item.Surface, lod, null));
                shadow.Triangles += item.Index[lod].Length / 3 * (long)item.Places.Length;
            }
            shadow.Draws += seen.Count;
        }
        return new Count(items, draws.Count, triangles, shadow.Draws, shadow.Triangles,
            _signs.Count(d => InView(camera, tall, wide, d.GlobalTransform * new Aabb(d.Size * -0.5f, d.Size)) && !(d.DistanceFadeEnabled && d.GlobalPosition.DistanceTo(eye) > d.DistanceFadeBegin + d.DistanceFadeLength)));
    }

    private static bool InView(Transform3D camera, float tall, float wide, Aabb box)
    {
        Transform3D view = camera.AffineInverse();
        Span<int> outside = stackalloc int[5];
        for (int k = 0; k < 8; k++)
        {
            Vector3 p = view * box.GetEndpoint(k);
            if (p.Z > -Near) outside[0]++;
            if (p.X > -p.Z * wide) outside[1]++;
            if (p.X < p.Z * wide) outside[2]++;
            if (p.Y > -p.Z * tall) outside[3]++;
            if (p.Y < p.Z * tall) outside[4]++;
        }
        foreach (int n in outside) if (n == 8) return false;
        return true;
    }

    /// <summary>Motorun kuralı: sadeleştirme hatası ekranda bir noktadan küçük kaldığı sürece daha sade hâl seçilir.</summary>
    private int Lod(Item item, Transform3D camera, float wide, int pixels)
    {
        if (item.Edges.Length == 0) return 0;
        Vector3 back = camera.Basis.Z, eye = camera.Origin;
        float distance = 0f;
        if (!item.Bounds.HasPoint(eye)) distance = Mathf.Min(eye.DistanceTo(item.Bounds.GetSupport(back)), eye.DistanceTo(item.Bounds.GetSupport(-back)));
        Basis turn = item.Places[0].Basis;
        float scale = Mathf.Max(turn.X.Length(), Mathf.Max(turn.Y.Length(), turn.Z.Length())), span = distance * 2f * wide;
        int lod = 0;
        while (lod < item.Edges.Length && item.Edges[lod] * scale / Mathf.Max(span, 1e-6f) <= _loose / item.Bias / pixels) lod++;
        return lod;
    }

    private const int BlockWide = 320, BlockTall = 180;

    private float[] Blocks(Transform3D camera, float tall, float wide)
    {
        var depth = new float[BlockWide * BlockTall]; // Uzaklığın tersi; 0 boş
        Transform3D view = camera.AffineInverse();
        Parallel.For(0, BlockTall, y =>
        {
            for (int x = 0; x < BlockWide; x++)
            {
                var way = new Vector3(((x + 0.5f) / BlockWide * 2f - 1f) * wide, (1f - (y + 0.5f) / BlockTall * 2f) * tall, -1f);
                Vector3 ray = camera.Basis * way;
                float near = float.MaxValue;
                foreach ((Transform3D at, Vector3 size) in _blocks)
                {
                    Transform3D into = at.AffineInverse();
                    Vector3 o = into * camera.Origin, d = into.Basis * ray, h = size * 0.5f;
                    float a = 0f, b = near;
                    for (int k = 0; k < 3 && a <= b; k++)
                    {
                        if (Mathf.Abs(d[k]) < 1e-9f) { if (Mathf.Abs(o[k]) > h[k]) a = float.MaxValue; continue; }
                        float t0 = (-h[k] - o[k]) / d[k], t1 = (h[k] - o[k]) / d[k];
                        if (t0 > t1) (t0, t1) = (t1, t0);
                        a = Mathf.Max(a, t0);
                        b = Mathf.Min(b, t1);
                    }
                    if (a <= b && a > 0f) near = Mathf.Min(near, a);
                }
                if (near < float.MaxValue) depth[y * BlockWide + x] = 1f / near;
            }
        });
        return depth;
    }

    private static bool Hidden(Transform3D camera, float tall, float wide, float[] depth, Aabb box)
    {
        if (box.Grow(0.1f).HasPoint(camera.Origin)) return false;
        Transform3D view = camera.AffineInverse();
        float x0 = 1f, y0 = 1f, x1 = 0f, y1 = 0f, near = float.MaxValue;
        for (int k = 0; k < 8; k++)
        {
            Vector3 p = view * box.GetEndpoint(k);
            if (p.Z > -Near) return false;
            float x = p.X / -p.Z / wide * 0.5f + 0.5f, y = 0.5f - p.Y / -p.Z / tall * 0.5f;
            (x0, x1, y0, y1) = (Mathf.Min(x0, x), Mathf.Max(x1, x), Mathf.Min(y0, y), Mathf.Max(y1, y));
            near = Mathf.Min(near, -p.Z);
        }
        int ax = Mathf.Clamp((int)(x0 * BlockWide) - 1, 0, BlockWide - 1), bx = Mathf.Clamp((int)(x1 * BlockWide) + 1, 0, BlockWide - 1);
        int ay = Mathf.Clamp((int)(y0 * BlockTall) - 1, 0, BlockTall - 1), by = Mathf.Clamp((int)(y1 * BlockTall) + 1, 0, BlockTall - 1);
        for (int y = ay; y <= by; y++)
        for (int x = ax; x <= bx; x++)
            if (depth[y * BlockWide + x] < 1f / near) return false;
        return true;
    }

    // ---------------------------------------------------------------- Resim

    private readonly Dictionary<Texture2D, (int Wide, int Tall, Color[][] Levels)> _pictures = [];
    private float[] _bakeData = [];
    private int _bakeSize;
    private float[] _shade = [];
    private const int ShadeSize = 8192;
    private const float ShadeReach = 92f;

    private (int Wide, int Tall, Color[][] Levels) Picture(Texture2D texture)
    {
        if (_pictures.TryGetValue(texture, out var made)) return made;
        Image image = texture.GetImage();
        if (image.IsCompressed()) image.Decompress();
        if (image.HasMipmaps()) image.ClearMipmaps();
        image.Convert(Image.Format.Rgba8);
        if (image.GetWidth() > 1024) image.Resize(1024, 1024 * image.GetHeight() / image.GetWidth());
        int w = image.GetWidth(), h = image.GetHeight();
        byte[] raw = image.GetData();
        var level = new Color[w * h];
        for (int i = 0; i < level.Length; i++) level[i] = new Color(raw[i * 4] / 255f, raw[i * 4 + 1] / 255f, raw[i * 4 + 2] / 255f, raw[i * 4 + 3] / 255f).SrgbToLinear();
        var levels = new List<Color[]> { level };
        for (int lw = w, lh = h; lw > 1 && lh > 1;)
        {
            int nw = lw / 2, nh = lh / 2;
            var next = new Color[nw * nh];
            for (int y = 0; y < nh; y++)
            for (int x = 0; x < nw; x++)
                next[y * nw + x] = (level[y * 2 * lw + x * 2] + level[y * 2 * lw + x * 2 + 1] + level[(y * 2 + 1) * lw + x * 2] + level[(y * 2 + 1) * lw + x * 2 + 1]) * 0.25f;
            levels.Add(level = next);
            (lw, lh) = (nw, nh);
        }
        return _pictures[texture] = (w, h, [.. levels]);
    }

    private static Color Sample((int Wide, int Tall, Color[][] Levels) picture, Vector2 uv, float texels)
    {
        int level = Mathf.Clamp(Mathf.RoundToInt(Mathf.Log(Mathf.Max(texels, 1f)) / Mathf.Log(2f)), 0, picture.Levels.Length - 1);
        int w = Math.Max(1, picture.Wide >> level), h = Math.Max(1, picture.Tall >> level);
        float x = Mathf.PosMod(uv.X, 1f) * w - 0.5f, y = Mathf.PosMod(uv.Y, 1f) * h - 0.5f;
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float fx = x - xi, fy = y - yi;
        Color At(int a, int b) => picture.Levels[level][(b + h) % h * w + (a + w) % w];
        return At(xi, yi).Lerp(At(xi + 1, yi), fx).Lerp(At(xi, yi + 1).Lerp(At(xi + 1, yi + 1), fx), fy);
    }

    private struct Corner { public float X, Y, W, A, B; } // W: uzaklığın tersi, A ve B: üçgen içindeki ağırlıklar
    private struct Piece { public int Item, Place, First; public Corner P, Q, R; }

    /// <summary>Üçgenleri ekrana serer; every nokta için en yakın üçgeni ve içindeki yerini verir. flat ise bakış paraleldir (gölge ve plan).</summary>
    private List<Piece>[] Project(IEnumerable<(Item Item, int Lod)> items, Transform3D camera, float tall, float wide, int w, int h, bool flat)
    {
        const int strip = 32;
        int strips = (h + strip - 1) / strip;
        var bins = new List<Piece>[strips];
        for (int i = 0; i < strips; i++) bins[i] = [];
        Transform3D view = camera.AffineInverse();
        Parallel.ForEach(items.SelectMany(i => Enumerable.Range(0, i.Item.Places.Length).Select(p => (i.Item, i.Lod, Place: p))), job =>
        {
            (Item item, int lod, int place) = job;
            Transform3D at = view * item.Places[place];
            var points = new Vector3[item.Points.Length];
            for (int i = 0; i < points.Length; i++) points[i] = at * item.Points[i];
            int[] index = item.Index[lod];
            int id = Items.IndexOf(item);
            var mine = new List<Piece>[strips];
            Span<Vector3> cut = stackalloc Vector3[4];
            Span<Vector2> weight = stackalloc Vector2[4];
            Span<Vector3> three = stackalloc Vector3[3];
            Span<Vector2> own = [new(0f, 0f), new(1f, 0f), new(0f, 1f)];
            for (int t = 0; t < index.Length; t += 3)
            {
                (three[0], three[1], three[2]) = (points[index[t]], points[index[t + 1]], points[index[t + 2]]);
                int n = 0;
                if (flat) for (; n < 3; n++) (cut[n], weight[n]) = (three[n], own[n]);
                else
                    for (int i = 0; i < 3; i++)
                    {
                        int j = (i + 1) % 3;
                        bool a = three[i].Z < -Near, b = three[j].Z < -Near;
                        if (a) (cut[n], weight[n++]) = (three[i], own[i]);
                        if (a == b) continue;
                        float k = (-Near - three[i].Z) / (three[j].Z - three[i].Z);
                        (cut[n], weight[n++]) = (three[i].Lerp(three[j], k) with { Z = -Near }, own[i].Lerp(own[j], k));
                    }
                for (int i = 2; i < n; i++)
                {
                    var piece = new Piece { Item = id, Place = place, First = t };
                    (piece.P, piece.Q, piece.R) = (Screen(cut[0], weight[0]), Screen(cut[i - 1], weight[i - 1]), Screen(cut[i], weight[i]));
                    float x0 = Mathf.Min(piece.P.X, Mathf.Min(piece.Q.X, piece.R.X)), x1 = Mathf.Max(piece.P.X, Mathf.Max(piece.Q.X, piece.R.X));
                    float y0 = Mathf.Min(piece.P.Y, Mathf.Min(piece.Q.Y, piece.R.Y)), y1 = Mathf.Max(piece.P.Y, Mathf.Max(piece.Q.Y, piece.R.Y));
                    if (x1 < 0f || x0 > w || y1 < 0f || y0 > h) continue;
                    for (int s = Math.Max(0, (int)y0 / strip); s <= Math.Min(strips - 1, (int)y1 / strip); s++) (mine[s] ??= []).Add(piece);
                }
            }
            for (int s = 0; s < strips; s++)
                if (mine[s] is { } list) lock (bins[s]) bins[s].AddRange(list);
        });
        return bins;

        Corner Screen(Vector3 p, Vector2 own)
        {
            float depth = flat ? 1f : -p.Z;
            return new Corner { X = (p.X / depth / wide * 0.5f + 0.5f) * w, Y = (0.5f - p.Y / depth / tall * 0.5f) * h, W = flat ? 1000f + p.Z : 1f / depth, A = own.X, B = own.Y };
        }
    }

    private static void Fill(List<Piece> pieces, int w, int from, int to, bool flat, bool back, Action<int, float, Piece, float, float, float> put)
    {
        foreach (Piece t in pieces)
        {
            float area = (t.Q.X - t.P.X) * (t.R.Y - t.P.Y) - (t.R.X - t.P.X) * (t.Q.Y - t.P.Y);
            if (area == 0f || !back && area < 0f) continue; // Godot'da ön yüz saat yönündedir
            float k = 1f / area;
            int x0 = Math.Max(0, (int)Mathf.Min(t.P.X, Mathf.Min(t.Q.X, t.R.X))), x1 = Math.Min(w - 1, (int)Mathf.Max(t.P.X, Mathf.Max(t.Q.X, t.R.X)));
            int y0 = Math.Max(from, (int)Mathf.Min(t.P.Y, Mathf.Min(t.Q.Y, t.R.Y))), y1 = Math.Min(to - 1, (int)Mathf.Max(t.P.Y, Mathf.Max(t.Q.Y, t.R.Y)));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float q = ((px - t.P.X) * (t.R.Y - t.P.Y) - (t.R.X - t.P.X) * (py - t.P.Y)) * k, r = ((t.Q.X - t.P.X) * (py - t.P.Y) - (px - t.P.X) * (t.Q.Y - t.P.Y)) * k, p = 1f - q - r;
                if (p < 0f || q < 0f || r < 0f) continue;
                put(y * w + x, t.P.W * p + t.Q.W * q + t.R.W * r, t, p, q, r);
            }
        }
    }

    private void Shade()
    {
        if (_shade.Length > 0) return;
        _shade = new float[ShadeSize * ShadeSize];
        Transform3D sun = new(_sun!.GlobalBasis.Orthonormalized(), Vector3.Zero);
        List<Piece>[] bins = Project(Items.Where(i => i.Casts && !i.Clear).Select(i => (i, 0)), sun, ShadeReach, ShadeReach, ShadeSize, ShadeSize, true);
        Parallel.For(0, bins.Length, s => Fill(bins[s], ShadeSize, s * 32, Math.Min(ShadeSize, s * 32 + 32), true, false, (at, w, _, _, _, _) => { if (w > _shade[at]) _shade[at] = w; }));
    }

    /// <summary>Kaba ama ölçülü resim: gerçek dokular, pişmiş ışık, güneş ve gölgesi. Kabartma, yansıma ve ekran etkileri yoktur. Saydam alanın payını döner.</summary>
    public float Paint(Vector3 eye, Vector3 look, float fov, Vector2I size, string path)
    {
        Shade();
        if (_bakeData.Length == 0 && Items.Any(i => i.Baked.Size.X > 0f))
        {
            Image bake = Image.LoadFromFile(_bake);
            bake.Convert(Image.Format.Rgbf);
            _bakeSize = bake.GetWidth();
            byte[] raw = bake.GetData();
            _bakeData = new float[raw.Length / 4];
            Buffer.BlockCopy(raw, 0, _bakeData, 0, raw.Length);
        }
        const int sharp = 2;
        int w = size.X * sharp, h = size.Y * sharp;
        Transform3D camera = new Transform3D(Basis.Identity, eye).LookingAt(look, Mathf.Abs((look - eye).Normalized().Y) > 0.95f ? Vector3.Forward : Vector3.Up);
        float tall = Mathf.Tan(Mathf.DegToRad(fov) * 0.5f), wide = tall * w / h;
        var chosen = Items.Where(i => i.Drawn && InView(camera, tall, wide, i.Bounds) && !(i.Range > 0f && i.Bounds.GetCenter().DistanceTo(eye) > i.Range)).Select(i => (i, Lod(i, camera, wide, size.X))).ToList();
        foreach (Texture2D texture in chosen.Select(i => Albedo(i.i.Material).Texture).OfType<Texture2D>().Distinct().ToList()) Picture(texture);
        List<Piece>[] bins = Project(chosen, camera, tall, wide, w, h, false);
        Transform3D sun = new(_sun!.GlobalBasis.Orthonormalized(), Vector3.Zero), into = sun.AffineInverse();
        Vector3 toSun = sun.Basis.Z;
        var skins = Items.Select(i => Albedo(i.Material)).ToArray();
        var picture = new byte[size.X * size.Y * 3];
        var light = new Vector3[w * h];
        int clear = 0;
        Parallel.For(0, bins.Length, s =>
        {
            int from = s * 32, to = Math.Min(h, from + 32);
            var depth = new float[(to - from) * w];
            var over = new float[(to - from) * w];
            var best = new (Piece Piece, float P, float Q, float R)[(to - from) * w];
            Fill(bins[s], w, from, to, false, false, (at, d, piece, p, q, r) =>
            {
                at -= from * w;
                if (Items[piece.Item].Clear) { over[at] = Mathf.Max(over[at], d); return; }
                if (d > depth[at]) (depth[at], best[at]) = (d, (piece, p, q, r));
            });
            for (int at = 0; at < depth.Length; at++)
            {
                if (over[at] > depth[at]) System.Threading.Interlocked.Increment(ref clear);
                if (depth[at] == 0f)
                {
                    float up = 1f - (at / w + from) / (float)h;
                    light[from * w + at] = new Vector3(0.55f, 0.72f, 1.05f).Lerp(new Vector3(0.95f, 0.92f, 0.86f), 1f - Mathf.Clamp(up * 1.6f - 0.6f, 0f, 1f));
                    continue;
                }
                (Piece t, float p, float q, float r) = best[at];
                Item item = Items[t.Item];
                float z = 1f / depth[at];
                float a = (t.P.A * t.P.W * p + t.Q.A * t.Q.W * q + t.R.A * t.R.W * r) * z, b = (t.P.B * t.P.W * p + t.Q.B * t.Q.W * q + t.R.B * t.R.W * r) * z, c = 1f - a - b;
                int[] index = item.Index.First(l => true);
                foreach ((Item other, int lod) in chosen) if (ReferenceEquals(other, item)) { index = item.Index[lod]; break; }
                int i0 = index[t.First], i1 = index[t.First + 1], i2 = index[t.First + 2];
                Transform3D place = item.Places[t.Place];
                Vector3 world = place * (item.Points[i0] * c + item.Points[i1] * a + item.Points[i2] * b);
                Vector3 normal = (place.Basis.Inverse().Transposed() * (item.Normals[i0] * c + item.Normals[i1] * a + item.Normals[i2] * b)).Normalized();
                var skin = skins[t.Item];
                Color color = skin.Tint;
                if (item.Colors is { } tints && skin.Vertex) { Color v = tints[i0] * c + tints[i1] * a + tints[i2] * b; color = new Color(color.R * v.R, color.G * v.G, color.B * v.B); }
                if (skin.Texture is { } texture && item.Uv is { } uvs)
                {
                    var map = _pictures[texture];
                    Vector2 uv = (uvs[i0] * c + uvs[i1] * a + uvs[i2] * b) * skin.Scale;
                    Vector3 e1 = place.Basis * (item.Points[i1] - item.Points[i0]), e2 = place.Basis * (item.Points[i2] - item.Points[i0]);
                    Vector2 u1 = (uvs[i1] - uvs[i0]) * skin.Scale, u2 = (uvs[i2] - uvs[i0]) * skin.Scale;
                    float density = Mathf.Sqrt(Mathf.Abs(u1.Cross(u2)) / Mathf.Max(e1.Cross(e2).Length(), 1e-9f)) * map.Wide; // Metreye düşen doku noktası
                    Color k = Sample(map, uv, density * z * 2f * tall / h);
                    color = new Color(color.R * k.R, color.G * k.G, color.B * k.B);
                }
                Vector3 ambient = new Vector3(0.62f, 0.66f, 0.74f) * (0.75f + 0.45f * normal.Y);
                if (item.Baked.Size.X > 0f && item.Uv2 is { } seconds)
                {
                    Vector2 uv = (seconds[i0] * c + seconds[i1] * a + seconds[i2] * b) * item.Baked.Size + item.Baked.Position;
                    ambient = Baked(uv, item.Slice);
                }
                Vector3 there = into * (world + normal * 0.05f);
                float face = Mathf.Max(0f, normal.Dot(toSun)), lit = 0f;
                if (face > 0f)
                {
                    float x = (there.X / ShadeReach * 0.5f + 0.5f) * ShadeSize, y = (0.5f - there.Y / ShadeReach * 0.5f) * ShadeSize;
                    for (int k = 0; k < 4; k++)
                    {
                        int sx = (int)(x + (k & 1) - 0.5f), sy = (int)(y + (k >> 1) - 0.5f);
                        lit += sx < 0 || sy < 0 || sx >= ShadeSize || sy >= ShadeSize || _shade[sy * ShadeSize + sx] < 1000f + there.Z + 0.03f ? 0.25f : 0f;
                    }
                }
                Vector3 all = ambient + new Vector3(4.3f, 3.11f, 2.04f) * face * lit;
                light[from * w + at] = new Vector3(color.R * all.X, color.G * all.Y, color.B * all.Z);
            }
        });
        Parallel.For(0, size.Y, y =>
        {
            for (int x = 0; x < size.X; x++)
            {
                Vector3 sum = Vector3.Zero;
                for (int j = 0; j < sharp; j++)
                for (int i = 0; i < sharp; i++) sum += Tone(light[(y * sharp + j) * w + x * sharp + i]);
                sum /= sharp * sharp;
                for (int k = 0; k < 3; k++) picture[(y * size.X + x) * 3 + k] = (byte)Mathf.Clamp(sum[k] * 255f, 0f, 255f);
            }
        });
        Image.CreateFromData(size.X, size.Y, false, Image.Format.Rgb8, picture).SavePng(path);
        return clear / (float)(w * h);
    }

    private static Vector3 Tone(Vector3 c)
    {
        static float One(float x) { x *= 0.8f; x = x * (2.51f * x + 0.03f) / (x * (2.43f * x + 0.59f) + 0.14f); return Mathf.Pow(Mathf.Clamp(x, 0f, 1f), 1f / 2.2f); }
        return new Vector3(One(c.X), One(c.Y), One(c.Z));
    }

    private Vector3 Baked(Vector2 uv, int slice)
    {
        float x = uv.X * _bakeSize - 0.5f, y = uv.Y * _bakeSize - 0.5f;
        int xi = Mathf.Clamp((int)x, 0, _bakeSize - 2), yi = Mathf.Clamp((int)y, 0, _bakeSize - 2);
        float fx = x - xi, fy = y - yi;
        Vector3 At(int a, int b) { int i = ((slice * _bakeSize + b) * _bakeSize + a) * 3; return new Vector3(_bakeData[i], _bakeData[i + 1], _bakeData[i + 2]); }
        return At(xi, yi).Lerp(At(xi + 1, yi), fx).Lerp(At(xi, yi + 1).Lerp(At(xi + 1, yi + 1), fx), fy);
    }

    private static (Texture2D? Texture, Color Tint, float Scale, bool Vertex) Albedo(Material? material)
    {
        switch (material)
        {
            case BaseMaterial3D plain:
                Color c = plain.AlbedoColor;
                return (plain.AlbedoTexture, new Color(c.R, c.G, c.B).SrgbToLinear(), plain.Uv1Scale.X, plain.VertexColorUseAsAlbedo);
            case ShaderMaterial made:
                var texture = (made.GetShaderParameter("renk").AsGodotObject() ?? made.GetShaderParameter("kum_renk").AsGodotObject()) as Texture2D;
                Variant tone = made.GetShaderParameter("ton");
                Vector3 t = tone.VariantType == Variant.Type.Vector3 ? tone.AsVector3() : Vector3.One;
                Variant scale = made.GetShaderParameter("olcek");
                bool doubled = !made.Shader.ResourcePath.StartsWith("res://Varliklar"); // Köşe rengi 0,5 iken değişmeyen gölgelendirici
                return (texture, new Color(t.X, t.Y, t.Z) * (doubled ? 2f : 1f), scale.VariantType == Variant.Type.Float ? scale.AsSingle() : 0.5f, true);
            default: return (null, new Color(0.4f, 0.4f, 0.4f), 1f, false);
        }
    }
}
