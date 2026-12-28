using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>Silahın deseni. Yalnız görünüştür; sıra ağdaki ve kayıttaki sayıdır, yeni desen sona eklenir.</summary>
public enum GunSkin : byte { Sade, Turkuaz, AyYildiz, Kilim, Neon, Karbon }

/// <summary>
/// Silah desenleri. Resimleri Kaynak/silah/desen/uret.py çizer, silaha GunModel.Wear ve GunModel.Paint giydirir.
/// Desen silahın dokusuna değil uzaydaki yerine göre oturur: bütün silahlarda silah başına iş istemeden aynı görünür, parçalar arasında kesilmez.
/// </summary>
public static class GunSkins
{
    /// <summary>File: Varliklar/silah/desen_ad. Tile: resmin silahtaki boyu (m). Finish: mat ve parlak yerin pürüzü, metalliği, ışıması. Mark: ay yıldız basılır.</summary>
    public sealed record Style(string Title, string File, Vector2 Tile, Vector4 Finish, bool Mark = false);

    /// <summary>GunSkin sırasıyla; ilki düz silahtır.</summary>
    private static readonly Style?[] Styles =
    [
        null,
        new("TURKUAZ", "turkuaz", new(0.48f, 0.24f), new(0.58f, 0.46f, 0f, 0f)),
        new("AY YILDIZ", "ayyildiz", new(0.48f, 0.24f), new(0.66f, 0.46f, 0f, 0f), Mark: true),
        new("KİLİM", "kilim", new(0.192f, 0.096f), new(0.62f, 0.56f, 0f, 0f)),
        new("NEON", "neon", new(0.48f, 0.24f), new(0.46f, 0.34f, 0.1f, 0.9f)),
        new("KARBON", "karbon", new(0.128f, 0.128f), new(0.52f, 0.30f, 0.1f, 0f)),
    ];

    public static int Count => Styles.Length;

    public static Style? Of(byte look) => look < Styles.Length ? Styles[look] : null;

    public static string Title(byte look) => Words.Of(Of(look)?.Title ?? "SADE");

    private static string PathOf(string name) => $"res://Varliklar/silah/desen_{name}.webp";

    /// <summary>Açılışta yüklenecek resimler.</summary>
    public static IEnumerable<string> Files => Styles.OfType<Style>().Select(s => PathOf(s.File)).Append(PathOf("isaret")).Concat(Enumerable.Range(0, Count).Select(i => SampleOf((byte)i)));

    private static string SampleOf(byte look) => $"res://Varliklar/ekran/desen_{Of(look)?.File ?? "sade"}.webp";

    /// <summary>Seçme ekranındaki küçük örnek.</summary>
    public static Texture2D Sample(byte look) => GD.Load<Texture2D>(SampleOf(look));

    private static readonly Dictionary<string, Texture2D> Images = []; // Bir kez açılır, oyun boyunca bellekte kalır.

    /// <summary>Desenin resmi; "isaret": ay yıldız.</summary>
    public static Texture2D Image(string name) => Images.TryGetValue(name, out Texture2D? made) ? made : Images[name] = GD.Load<Texture2D>(PathOf(name));
}

public sealed partial class GunModel
{
    /// <summary>Boyanan parçalar; tetik, şarjör, mermi, kurma kolu ve düğmeler olduğu gibi kalır. Sürgü yalnız tabancada gövdenin parçasıdır.</summary>
    private static readonly HashSet<string> Coated = ["govde", "stock", "pump", "pompa", "lid", "kapak"];
    private bool Handgun => Arsenal.Of(Kind).Class == GunClass.Pistol;
    private bool Coats(string part) => Coated.Contains(part) || (part == "surgu" && Handgun);
    private static bool Clear(string surface) => surface == Glass || surface.StartsWith(Lens);

    private static readonly Dictionary<string, Task<GunFace>> Faces = [];
    /// <summary>Desenin silaha oturacağı ölçüler.</summary>
    public GunFace Face => Study().Result;

    /// <summary>Ölçüleri askerlerin elindeki modelden arka planda bulur; açılışta istenir, maçta beklenmez.</summary>
    private Task<GunFace> Study()
    {
        if (Faces.TryGetValue(Name, out Task<GunFace>? known)) return known;
        List<Vector3> spots = [];
        List<int> order = [];
        for (int i = 0; i < Body.GetSurfaceCount(); i++)
        {
            Godot.Collections.Array arrays = Body.SurfaceGetArrays(i);
            int start = spots.Count;
            spots.AddRange(arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array().Select(p => p - Seat));
            order.AddRange(arrays[(int)Mesh.ArrayType.Index].AsInt32Array().Select(k => start + k));
        }
        (Vector3 grip, bool pistol) = (Wrist, Handgun);
        return Faces[Name] = Task.Run(() => GunFace.Measure(spots, order, grip, pistol));
    }

    // ---------------------------------------------------------------- Giydirme

    /// <summary>Askerin elindeki, yerdeki ve menüdeki silahın gövdesine desenini giydirir; 0 düz silahtır.</summary>
    public void Wear(MeshInstance3D body, byte look)
    {
        for (int i = 0; i < Body.GetSurfaceCount(); i++)
        {
            Material plain = Body.SurfaceGetMaterial(i);
            body.SetSurfaceOverrideMaterial(i, GunSkins.Of(look) is { } style && plain is StandardMaterial3D { NormalTexture: not null } ? Worn(plain, look, style) : null);
        }
    }

    private static readonly Dictionary<(string Gun, Rid Texture, byte Look), ShaderMaterial> Outside = [];

    private ShaderMaterial Worn(Material plain, byte look, GunSkins.Style style)
    {
        var key = (Name, ((StandardMaterial3D)plain).AlbedoTexture.GetRid(), look);
        return Outside.TryGetValue(key, out ShaderMaterial? made) ? made : Outside[key] = Coat(plain, style, held: false);
    }

    /// <summary>Eldeki silahın durağan hâlinde parçalarının yerini yazar: desen parçalar oynarken üstlerinde kalır.</summary>
    public void Settle(Node3D scene)
    {
        foreach (MeshInstance3D part in Parts(scene))
        {
            if (!Coats(part.Name)) continue;
            Transform3D place = part.Name == "govde" ? Transform3D.Identity : part.Transform;
            (Vector3 x, Vector3 y, Vector3 z) = (place.Basis.Row0, place.Basis.Row1, place.Basis.Row2);
            part.SetInstanceShaderParameter("row_x", new Vector4(x.X, x.Y, x.Z, place.Origin.X));
            part.SetInstanceShaderParameter("row_y", new Vector4(y.X, y.Y, y.Z, place.Origin.Y));
            part.SetInstanceShaderParameter("row_z", new Vector4(z.X, z.Y, z.Z, place.Origin.Z));
        }
    }

    /// <summary>Eldeki silaha desenini giydirir; kollar, camlar ve boyanmayan parçalar değişmez.</summary>
    public void Paint(Node3D scene, byte look)
    {
        foreach (MeshInstance3D part in Parts(scene))
        {
            if (part.Skin is not null || !Coats(part.Name)) continue;
            for (int i = 0; i < part.Mesh.GetSurfaceCount(); i++)
            {
                string surface = part.Mesh.SurfaceGetMaterial(i).ResourceName;
                if (!Clear(surface)) part.SetSurfaceOverrideMaterial(i, GunSkins.Of(look) is { } style ? Painted(surface, look, style) : Near(surface, Team.Blue));
            }
        }
    }

    private Material Painted(string surface, byte look, GunSkins.Style style)
    {
        string key = $"{surface}#{look}";
        return Held.TryGetValue(key, out Material? made) ? made : Held[key] = Coat(Near(surface, Team.Blue), style, held: true);
    }

    /// <summary>Bellekten kalkan silahın boyalı malzemeleri de kalkar; dokuları düz malzemesiyle ortaktır.</summary>
    private void Strip()
    {
        for (int look = 1; look < GunSkins.Count; look++)
            if (Held.Remove($"{Name}#{look}", out Material? made)) made.Dispose();
    }

    /// <summary>Desenli ve boru dürbünlü silahların göze görünmeyecek kadar küçük örnekleri: programları maçın başında hazırlanır, böyle bir silah ilk kez ele alınınca takılma olmaz.</summary>
    public static IEnumerable<MeshInstance3D> Samples()
    {
        GunModel gun = Of(WeaponKind.Carbine);
        Material plain = gun.Body.SurfaceGetMaterial(0);
        const byte look = (byte)GunSkin.Karbon;
        ShaderMaterial hollow = Hollow((StandardMaterial3D)plain, new Vector4(0f, 1f, 0f, 0.01f));
        Node3D scene = gun.Open(gun.Name); // Eldeki silahın ağı uzaktakinden başka düzendedir; program ağın düzenine göre hazırlanır.
        Mesh near = Parts(scene).First(part => part.Name == "govde").Mesh;
        scene.Free();
        foreach ((Mesh mesh, Material paint) in new (Mesh, Material)[] { (near, gun.Coat(plain, GunSkins.Of(look)!, held: true)), (gun.Body, gun.Worn(plain, look, GunSkins.Of(look)!)),
            (near, hollow), (near, gun.Coat(hollow, GunSkins.Of(look)!, held: true)), (near, LensOf(true)) })
            yield return new MeshInstance3D { Mesh = mesh, MaterialOverride = paint, Scale = Vector3.One * 0.0004f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }

    // ---------------------------------------------------------------- Boya

    private static readonly Dictionary<(bool Held, bool Tube), Shader> Paints = [];

    /// <summary>Düz malzemenin dokuları üstünde desen. Düz malzeme içi boş dürbünlü silahta bir gölgelendiricidir; onun borusu burada da açık kalır.</summary>
    private ShaderMaterial Coat(Material plain, GunSkins.Style style, bool held)
    {
        var solid = plain as StandardMaterial3D;
        var other = plain as ShaderMaterial;
        Variant tube = other?.GetShaderParameter("tube") ?? default;
        bool hollow = held && tube.VariantType == Variant.Type.Vector4;
        if (!Paints.TryGetValue((held, hollow), out Shader? shader))
            Paints[(held, hollow)] = shader = new Shader { Code = $"shader_type spatial;\n{(held ? "#define HELD\n" : "")}{(hollow ? "#define TUBE\n" : "")}#define BARE {GunFace.Bare.ToString("0.0###", System.Globalization.CultureInfo.InvariantCulture)}\n{PaintCode}" };
        var made = new ShaderMaterial { Shader = shader };
        void Set(string name, Variant value) => made.SetShaderParameter(name, value);
        Set("color_map", solid is not null ? solid.AlbedoTexture : other!.GetShaderParameter("color_map"));
        Set("normal_map", solid is not null ? solid.NormalTexture : other!.GetShaderParameter("normal_map"));
        Set("pack_map", solid is not null ? solid.RoughnessTexture : other!.GetShaderParameter("pack_map"));
        Set("pattern", GunSkins.Image(style.File));
        Set("tile", style.Tile);
        Set("finish", style.Finish);
        Set("face", new Vector4(Face.Top, Face.Half, Face.Middle, Face.Nose));
        Set("bore", new Vector4(Muzzle.X, Face.Axis, Port.Z, GunFace.Barrel * (Handgun ? 0.6f : 1f)));
        if (style.Mark)
        {
            Set("mark", GunSkins.Image("isaret"));
            Set("mark_left", Face.Left);
            Set("mark_right", Face.Right);
        }
        if (held) Set("fov", _fov);
        else Set("seat", Seat);
        if (hollow) Set("tube", tube);
        return made;
    }

    // Desen, yüzeyin silahtaki yerinden okunur: yatayı ileri, dikeyi yukarı. Üst ve alt yüzeylerde dikey yön içe doğru sürer; böylece yandan üste
    // geçerken kesilmez ve tek okuma yeter. Kabartma ve gölge silahın kendi dokusundan gelir; çizikleri ve lekeleri boyanın altında kalır.
    // Boyanmayan yerler: gövdenin üst çizgisinin üstü (nişangâh), öndeki namlu ve dokunun iyice gölgeli dediği iç yüzeyler.
    private const string PaintCode = """
        uniform sampler2D color_map : source_color, filter_linear_mipmap_anisotropic;
        uniform sampler2D normal_map : hint_normal, filter_linear_mipmap_anisotropic;
        uniform sampler2D pack_map : filter_linear_mipmap_anisotropic;
        uniform sampler2D pattern : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
        uniform sampler2D mark : filter_linear_mipmap_anisotropic, repeat_disable;
        uniform vec2 tile = vec2(0.5, 0.25);
        uniform vec4 finish;     // Mat ve parlak yerin pürüzü, metallik, ışıma
        uniform vec4 face;       // Üst çizgi, gövdenin yarı eni, desenin ortası, önde namlunun başı (z)
        uniform vec4 bore;       // Namlunun ekseni (x, y), çıplaklığın arka sınırı (z), yarıçapı
        uniform vec3 mark_left;  // Ay yıldızın karesi: z, y, kenarı; 0 ise yok
        uniform vec3 mark_right;
        varying vec3 spot;       // Yüzeyin silah uzayındaki yeri ve baktığı yön
        varying vec3 facing;
        #ifdef HELD
        uniform float fov = 50.0;
        instance uniform vec4 row_x = vec4(1.0, 0.0, 0.0, 0.0);
        instance uniform vec4 row_y = vec4(0.0, 1.0, 0.0, 0.0);
        instance uniform vec4 row_z = vec4(0.0, 0.0, 1.0, 0.0);
        #else
        uniform vec3 seat;
        #endif
        #ifdef TUBE
        uniform vec4 tube;
        varying vec3 eye;
        #endif

        void vertex() {
        #ifdef HELD
            float f = sign(PROJECTION_MATRIX[1][1]) / tan(fov * PI / 360.0);
            float aspect = PROJECTION_MATRIX[1][1] / PROJECTION_MATRIX[0][0];
            PROJECTION_MATRIX[0][0] = f / aspect;
            PROJECTION_MATRIX[1][1] = f;
            Z_CLIP_SCALE = 0.25;
            spot = vec3(dot(row_x, vec4(VERTEX, 1.0)), dot(row_y, vec4(VERTEX, 1.0)), dot(row_z, vec4(VERTEX, 1.0)));
            facing = vec3(dot(row_x.xyz, NORMAL), dot(row_y.xyz, NORMAL), dot(row_z.xyz, NORMAL));
        #else
            spot = VERTEX - seat;
            facing = NORMAL;
        #endif
        #ifdef TUBE
            vec4 lens = inverse(MODEL_MATRIX) * vec4(INV_VIEW_MATRIX[3].xyz, 1.0);
            eye = vec3(dot(row_x, lens), dot(row_y, lens), dot(row_z, lens));
        #endif
        }

        void fragment() {
        #ifdef TUBE
            vec3 ray = spot - eye;
            float share = (tube.z - eye.z) / ray.z;
            if (share > 0.0 && share < 1.0 && distance(eye.xy + ray.xy * share, tube.xy) < tube.w) discard;
        #endif
            vec3 pack = texture(pack_map, UV).rgb;
            vec3 plain = texture(color_map, UV).rgb;
            vec3 n = normalize(facing);
            float inward = face.y - abs(spot.x);
            vec2 at = vec2(-spot.z - inward * n.z, spot.y - face.z + inward * n.y);
            vec4 paint = texture(pattern, vec2(at.x, -at.y) / tile + 0.5);

            vec3 square = n.x > 0.0 ? mark_right : mark_left;
            if (square.z > 0.0 && abs(n.x) > 0.6) {
                vec2 on = vec2((spot.z - square.x) * (n.x > 0.0 ? -1.0 : 1.0), square.y - spot.y) / square.z;
                float near = 1.0 - smoothstep(0.52, 0.56, max(abs(on.x), abs(on.y))); // Desenin kırmızı çizgisi ay yıldızın içinden geçmez.
                paint.rgb = mix(paint.rgb, min(paint.rgb, vec3(max(paint.g, 0.007) * 1.3)), near);
                float red = textureGrad(mark, on + 0.5, dFdx(on), dFdy(on)).a;
                paint = mix(paint, vec4(0.46, 0.001, 0.006, 0.6), red);
            }

            float cover = 1.0 - smoothstep(face.x, face.x + 0.0012, spot.y);
            cover *= max(step(bore.z, spot.z), smoothstep(bore.w, bore.w + 0.0006, distance(spot.xy, bore.xy)));
            cover *= max(step(face.w, spot.z), step(BARE, distance(spot.xy, bore.xy)));
            cover *= smoothstep(0.10, 0.32, pack.r);

            ALBEDO = mix(plain, paint.rgb * mix(0.72, 1.0, pack.r), cover);
            ROUGHNESS = mix(pack.g, mix(finish.x, finish.y, paint.a), cover);
            METALLIC = mix(pack.b, finish.z, cover);
            EMISSION = paint.rgb * (paint.a * paint.a * finish.w * cover);
            NORMAL_MAP = texture(normal_map, UV).rgb;
            AO = pack.r;
        }
        """;
}
