using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// <see cref="Tuning"/> seçeneklerinin haritaya uygulanması. Her düğümün ilk hâli saklanır; seçenek kapanınca harita eskisine döner.
/// Seçeneğin aradığı parça haritada yoksa o seçenek bir şey değiştirmez.
/// </summary>
public partial class TownMap
{
    /// <summary>Sahnedeki gruplar: gölgesini sade gövdeye bırakan parçalar ve o gövdeler.</summary>
    private const string Relieved = "golge_ayrinti", Bodies = "golge_govde";
    /// <summary>Parça, boyunun bu katı uzaktayken 1080 satırlı ekranda altı noktadan küçüktür ve çizilmez.</summary>
    private const float TinyAt = 130f;
    private const float DecalEnd = 45f, Block16 = 16f;

    private readonly record struct Original(Mesh? Mesh, GeometryInstance3D.ShadowCastingSetting Cast, bool Visible, float Range, float Margin, float Bias);
    private readonly Dictionary<GeometryInstance3D, Original> _original = [];
    private readonly List<MeshInstance3D> _merged = [];
    private readonly HashSet<GeometryInstance3D> _mergedFrom = [];
    private readonly Dictionary<Texture2D, long> _shrunk = [];
    private bool _listening, _tuned;

    public override void _ExitTree()
    {
        if (_listening) Tuning.Changed -= Tune;
        _listening = false;
    }

    /// <summary>Açık seçenekleri uygular. Harita kurulunca ve ölçümde seçenek değişince çağrılır.</summary>
    private void Tune()
    {
        if (!_listening) Tuning.Changed += Tune;
        _listening = true;
        if (!_tuned && !new[] { "govde", "uzaklik", "birlestir", "decal", "doku", "lod" }.Any(Tuning.On)) return; // Hiç kullanılmayan seçenek yük getirmez
        _tuned = true;
        if (_original.Count == 0)
            foreach (GeometryInstance3D part in FindChildren("*", "GeometryInstance3D", true, false).Cast<GeometryInstance3D>())
                _original[part] = new Original(MeshOf(part), part.CastShadow, part.Visible, part.VisibilityRangeEnd, part.VisibilityRangeEndMargin, part.LodBias);
        if (Tuning.On("birlestir") && _merged.Count == 0) Merge();

        bool bodies = Tuning.On("govde"), merged = Tuning.On("birlestir"), far = Tuning.On("uzaklik");
        foreach ((GeometryInstance3D part, Original first) in _original)
        {
            bool own = _mergedFrom.Contains(part), replaced = part is MeshInstance3D fused && _merged.Contains(fused);
            part.Visible = part.IsInGroup(Bodies) ? bodies : replaced ? merged : first.Visible && !(own && merged);
            part.CastShadow = bodies && (part.IsInGroup(Relieved) || Small(part, 0.5f)) ? GeometryInstance3D.ShadowCastingSetting.Off : first.Cast;
            float end = far && Size(part) is < 1f and var size ? size * TinyAt : 0f;
            part.VisibilityRangeEnd = end > 0f && first.Range > 0f ? Mathf.Min(end, first.Range) : end > 0f ? end : first.Range;
            part.VisibilityRangeEndMargin = end > 0f ? 2f : first.Margin; // Sınırda duran oyuncuya yanıp sönmesin
            part.LodBias = Tuning.On("lod") && part.Name.ToString().StartsWith("agac") ? 4f : first.Bias; // İnce yaprak erken seyrelmesin
        }
        foreach (Decal sign in FindChildren("*", "Decal", true, false).Cast<Decal>())
            (sign.DistanceFadeEnabled, sign.DistanceFadeBegin, sign.DistanceFadeLength) = (Tuning.On("decal"), DecalEnd - 8f, 8f);
        Shrink(Tuning.On("doku"));
    }

    private static Mesh? MeshOf(GeometryInstance3D part) => part switch { MeshInstance3D m => m.Mesh, MultiMeshInstance3D m => m.Multimesh.Mesh, _ => null };

    /// <summary>Parçanın (çoğaltılmışsa tek kopyasının ve kopyaların dağıldığı alanın büyüğünün) boyu.</summary>
    private float Size(GeometryInstance3D part)
    {
        if (_original[part].Mesh is not { } mesh) return float.MaxValue;
        if (part is not MultiMeshInstance3D many) return mesh.GetAabb().Size.Length() * part.GlobalBasis.Scale.X;
        Transform3D[] places = PlacesOf(many);
        float widest = places.Max(p => p.Origin.DistanceTo(places[0].Origin));
        return Mathf.Max(widest, mesh.GetAabb().Size.Length() * places[0].Basis.Scale.X);
    }

    private bool Small(GeometryInstance3D part, float limit) => part is MeshInstance3D && Size(part) < limit;

    /// <summary>Çoğaltılmış parçanın kopyalarının dünyadaki yerleri. Penceresiz motorda da dolu olan ham diziden okunur.</summary>
    public static Transform3D[] PlacesOf(MultiMeshInstance3D many)
    {
        float[] raw = many.Multimesh.Buffer;
        int count = many.Multimesh.InstanceCount, step = raw.Length / count;
        return [.. Enumerable.Range(0, count).Select(i => i * step).Select(i => many.GlobalTransform * new Transform3D(
            new Basis(new Vector3(raw[i], raw[i + 4], raw[i + 8]), new Vector3(raw[i + 1], raw[i + 5], raw[i + 9]), new Vector3(raw[i + 2], raw[i + 6], raw[i + 10])), new Vector3(raw[i + 3], raw[i + 7], raw[i + 11])))];
    }

    /// <summary>
    /// Işık haritasına girmeyen ufak parçalar (Yuzey_ince_, Yuzey_acik_) aynı malzemeyle tek ağda toplanır. Aynı ağın kopyalarını motor zaten
    /// tek çağrıda çizer; onlara dokunulmaz.
    /// </summary>
    private void Merge()
    {
        var groups = new Dictionary<(Vector2I, Material, GeometryInstance3D.ShadowCastingSetting, float), (SurfaceTool Tool, List<MeshInstance3D> From)>();
        foreach (MeshInstance3D part in _original.Keys.OfType<MeshInstance3D>().Where(p => p.GIMode == GeometryInstance3D.GIModeEnum.Dynamic && (p.Name.ToString().StartsWith("Yuzey_ince") || p.Name.ToString().StartsWith("Yuzey_acik"))).ToList())
        {
            Vector3 middle = part.GlobalTransform * part.Mesh.GetAabb().GetCenter();
            var cell = new Vector2I(Mathf.FloorToInt(middle.X / Block16), Mathf.FloorToInt(middle.Z / Block16));
            for (int s = 0; s < part.Mesh.GetSurfaceCount(); s++)
            {
                var key = (cell, part.Mesh.SurfaceGetMaterial(s), part.CastShadow, part.VisibilityRangeEnd);
                if (!groups.TryGetValue(key, out var group)) groups[key] = group = (new SurfaceTool(), []);
                group.Tool.AppendFrom(part.Mesh, s, part.GlobalTransform);
                group.From.Add(part);
            }
            _mergedFrom.Add(part);
        }
        foreach (((Vector2I _, Material skin, var cast, float range), var group) in groups)
        {
            var whole = new MeshInstance3D { Mesh = group.Tool.Commit(), CastShadow = cast, VisibilityRangeEnd = range, GIMode = GeometryInstance3D.GIModeEnum.Dynamic, Layers = group.From[0].Layers };
            whole.Mesh.SurfaceSetMaterial(0, skin);
            if (group.From.All(p => p.IsInGroup(Relieved))) whole.AddToGroup(Relieved);
            AddChild(whole);
            _merged.Add(whole);
            _original[whole] = new Original(whole.Mesh, cast, true, range, 0f, 1f);
        }
    }

    // ---------------------------------------------------------------- Dokular

    /// <summary>Küçültülen dokular ve ekran kartında kazandırdıkları bayt.</summary>
    public IReadOnlyDictionary<Texture2D, long> Shrunk => _shrunk;

    /// <summary>
    /// Askerlerin 4096'lık dokuları bir boy küçülür. Dosyadaki hazır küçük hâl kullanılır, yeniden sıkıştırılmaz.
    /// Değişiklik dokunun kendisindedir; onu kullanan her malzeme küçüğünü görür.
    /// </summary>
    private void Shrink(bool on)
    {
        if (!on)
        {
            foreach (Texture2D full in _shrunk.Keys)
                if (full is CompressedTexture2D packed) packed.Load(packed.LoadPath);
            _shrunk.Clear();
            return;
        }
        if (_shrunk.Count > 0) return;
        foreach (string file in Assets.Files.Where(f => f.StartsWith("res://Varliklar/asker/") && f.EndsWith(".jpg")))
        {
            var full = GD.Load<Texture2D>(file);
            if (Mathf.Max(full.GetWidth(), full.GetHeight()) < 4096) continue;
            if (full.GetImage() is not { } image || !image.HasMipmaps()) continue;
            byte[] data = image.GetData();
            byte[] rest = data[(int)image.GetMipmapOffset(1)..];
            var half = Image.CreateFromData(image.GetWidth() / 2, image.GetHeight() / 2, true, image.GetFormat(), rest);
            RenderingServer.TextureReplace(full.GetRid(), RenderingServer.Texture2DCreate(half));
            _shrunk[full] = data.Length - rest.Length;
        }
    }
}
