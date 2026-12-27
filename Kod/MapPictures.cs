using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Haritanın resimleri.
///   -- --test=kartresmi [--harita=1]                 seçim kartının resmini oyunun kendi görüntüsünden üretir (pencere ister)
///   -- --test=dokum --harita=1 --klasor=C:/...       kurulmuş haritayı üçgenleriyle dosyaya yazar; pencere açmadan çizmek ve yükü saymak için
/// </summary>
public partial class Tests
{
    /// <summary>MapPlan.View yerinden bakar, üstte yazı ve asker olmadan çeker: Varliklar/ekran/harita_(Id).webp. Sonra --import gerekir.</summary>
    private async Task CardPictures()
    {
        if (DisplayServer.GetName() == "headless")
        {
            Check(false, "kart resmi pencere ister");
            return;
        }
        TownLight.Quality = Quality.High;
        int[] which = _args.TryGetValue("harita", out string? one) ? [Maps.Clamp(int.Parse(one))] : [.. Enumerable.Range(0, Maps.All.Length)];
        foreach (int index in which)
        {
            Check(await _main.OpenMapAsync(index), $"{Maps.Of(index).Name} yüklendi");
            _main.Menu.Visible = false;
            MapPlan plan = Maps.Of(index);
            var camera = new Camera3D { Fov = 62f };
            _main.AddChild(camera);
            camera.LookAtFromPosition(plan.View.From, plan.View.To, Vector3.Up);
            camera.MakeCurrent();
            await Seconds(2f); // Gölgeler, dokular ve ışık otursun.
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            Image picture = GetViewport().GetTexture().GetImage();
            int wide = Math.Min(picture.GetWidth(), picture.GetHeight() * 2), tall = wide / 2;
            picture = picture.GetRegion(new Rect2I((picture.GetWidth() - wide) / 2, (picture.GetHeight() - tall) / 2, wide, tall));
            picture.Resize(640, 320, Image.Interpolation.Lanczos);
            string file = ProjectSettings.GlobalizePath($"res://Varliklar/ekran/harita_{plan.Id}.webp");
            Check(picture.SaveWebp(file, true, 0.88f) == Error.Ok, file);
            camera.QueueFree();
            _main.Menu.Visible = true;
        }
    }

    private async Task Dump()
    {
        string folder = _args["klasor"];
        MapPlan plan = _main.Map.Plan;
        MapPlan[] all = Maps.All;
        Maps.All = [plan, plan with { Name = "İKİZ" }]; // Aynı haritanın ikinci tanımına geçip dönünce harita baştan kurulur.
        Check(await _main.OpenMapAsync(1) && await _main.OpenMapAsync(0), "harita yeniden kuruldu");
        Maps.All = all;
        Directory.CreateDirectory(folder);
        using var file = new BinaryWriter(File.Create($"{folder}/{_main.Map.Plan.Id}.bin"));
        var materials = new Dictionary<Material, int>();
        var lines = new List<string>();
        int MaterialOf(Material? material)
        {
            if (material is null) return -1;
            if (materials.TryGetValue(material, out int id)) return id;
            materials[material] = id = materials.Count;
            var parts = new List<string>();
            string Path(Variant v) => v.Obj is Texture2D t ? t.ResourcePath : "";
            if (material is ShaderMaterial shader)
            {
                parts.Add(shader.Shader.ResourcePath.GetFile() is { Length: > 0 } name ? name : "kod");
                foreach (Godot.Collections.Dictionary p in shader.Shader.GetShaderUniformList())
                {
                    string key = p["name"].AsString();
                    Variant value = shader.GetShaderParameter(key);
                    parts.Add($"{key}={(Path(value) is { Length: > 0 } path ? path : value.ToString().Replace("(", "").Replace(")", ""))}");
                }
            }
            else if (material is BaseMaterial3D m)
            {
                Color c = m.AlbedoColor.SrgbToLinear();
                FormattableString look = $"ton={c.R},{c.G},{c.B};renk={m.AlbedoTexture?.ResourcePath};puruz={m.Roughness};isilti={(m.EmissionEnabled ? m.EmissionEnergyMultiplier : 0f)};kose={(m.VertexColorUseAsAlbedo ? 1 : 0)};uv={m.Uv1Scale.X};metal={m.MetallicSpecular};saydam={(int)m.Transparency}";
                parts.Add("duz;" + FormattableString.Invariant(look));
            }
            lines.Add(string.Join(";", parts));
            return id;
        }
        var meshes = new Dictionary<Mesh, int>();
        var items = new List<(int Mesh, Transform3D At, float Range, bool Shadow, bool Drawn)>();
        void Write(Vector3 v) { file.Write(v.X); file.Write(v.Y); file.Write(v.Z); }
        int MeshOf(Mesh mesh)
        {
            if (meshes.TryGetValue(mesh, out int id)) return id;
            meshes[mesh] = id = meshes.Count;
            file.Write(1);
            file.Write(mesh.GetSurfaceCount());
            for (int s = 0; s < mesh.GetSurfaceCount(); s++)
            {
                Godot.Collections.Array a = mesh.SurfaceGetArrays(s);
                Vector3[] points = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(), normals = a[(int)Mesh.ArrayType.Normal].AsVector3Array();
                Vector2[] uvs = a[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                Color[] colors = a[(int)Mesh.ArrayType.Color].AsColorArray();
                float[] tangents = a[(int)Mesh.ArrayType.Tangent].AsFloat32Array();
                byte[] custom = a[(int)Mesh.ArrayType.Custom0].AsByteArray();
                int[] index = a[(int)Mesh.ArrayType.Index].AsInt32Array();
                if (index.Length == 0) index = [.. Enumerable.Range(0, points.Length)];
                file.Write(MaterialOf(mesh.SurfaceGetMaterial(s)));
                file.Write(points.Length);
                file.Write(index.Length);
                for (int i = 0; i < points.Length; i++)
                {
                    Write(points[i]);
                    Write(normals.Length > i ? normals[i] : Vector3.Up);
                    Write(tangents.Length > i * 4 + 2 ? new Vector3(tangents[i * 4], tangents[i * 4 + 1], tangents[i * 4 + 2]) : Vector3.Right);
                    file.Write(tangents.Length > i * 4 + 3 ? tangents[i * 4 + 3] : 1f);
                    Vector2 uv = uvs.Length > i ? uvs[i] : Vector2.Zero;
                    file.Write(uv.X); file.Write(uv.Y);
                    Color c = colors.Length > i ? colors[i] : Colors.White;
                    file.Write(c.R); file.Write(c.G); file.Write(c.B); file.Write(c.A);
                    for (int k = 0; k < 4; k++) file.Write(custom.Length == points.Length * 4 ? custom[i * 4 + k] : (byte)(k == 0 ? 255 : 0));
                }
                foreach (int i in index) file.Write(i);
            }
            return id;
        }
        foreach (GeometryInstance3D node in _main.Map.FindChildren("*", "GeometryInstance3D", true, false).Cast<GeometryInstance3D>())
        {
            bool shadow = node.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off, drawn = node.CastShadow != GeometryInstance3D.ShadowCastingSetting.ShadowsOnly;
            if (node is MeshInstance3D { Mesh: { } single }) items.Add((MeshOf(single), node.GlobalTransform, node.VisibilityRangeEnd, shadow, drawn));
            else if (node is MultiMeshInstance3D { Multimesh: { } many } copies)
                foreach ((int i, Transform3D at) in TownMap.PlacesOf(copies).Index()) items.Add((MeshOf(many.Mesh), at, i == 0 ? node.VisibilityRangeEnd : -1f, shadow, drawn));
        }
        file.Write(0);
        file.Write(items.Count);
        foreach (var item in items)
        {
            file.Write(item.Mesh);
            Write(item.At.Basis.X); Write(item.At.Basis.Y); Write(item.At.Basis.Z); Write(item.At.Origin);
            file.Write(item.Range); file.Write(item.Shadow); file.Write(item.Drawn);
        }
        File.WriteAllLines($"{folder}/{_main.Map.Plan.Id}.txt", lines);
        GD.Print($"{meshes.Count} ağ, {items.Count} parça, {materials.Count} malzeme");
        Check(items.Count > 0, "harita döküldü");
    }
}
