using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Seçilebilen karakterlerin ağı ve kumaşı. Hepsi şimdiki askerin iskeletini ve deri bağını kullanır: hareketler, silah tutuşu ve vuruş kutuları
/// ortaktır, değişen yalnız görünüştür. İki takım aynı dokuyu kullanır: hangi gözün kumaş, zırh ya da kol bandı olduğu dokudadır, rengi gölgelendirici verir.
/// Dosyaları Kaynak/asker/karakter üretir.
/// </summary>
public static class CharacterModels
{
    private const string Folder = "res://Varliklar/asker/";

    /// <summary>Dinlenme pozunda (iskelet uzayı, +Z ileri) dipçiğin oturduğu omuz çukuru, şarjörün alındığı cep ve sağ göz.</summary>
    public readonly record struct Fit(Vector3 Pocket, Vector3 Pouch, Vector3 Eye);

    private static readonly Fit Usual = new(new(-0.125f, 1.395f, 0.078f), new(0.105f, 1.20f, 0.23f), new(-0.034f, 1.650f, 0.118f));

    private static readonly Dictionary<CharacterKind, Fit> Fits = new()
    {
        [CharacterKind.Ceri] = Usual,
    };

    private static readonly Dictionary<CharacterKind, Mesh> Meshes = [];
    private static readonly Dictionary<(CharacterKind, Team), Material> Cloths = [];
    private static Shader? _shader;

    /// <summary>Modeli girmiş karakter; yoksa ÇERİ.</summary>
    public static CharacterKind Known(CharacterKind kind) => Characters.Of(kind).Kind;

    public static Fit FitOf(CharacterKind kind) => Fits.GetValueOrDefault(Known(kind), Usual);

    private static IEnumerable<Characters.Look> Extra => Characters.All.Where(c => c.Ready && c.Kind != CharacterKind.Ceri);

    /// <summary>Açılışta arka planda yüklenecek dosyalar.</summary>
    public static IEnumerable<string> Files => Extra.SelectMany(c => new[] { $"{Folder}{c.File}.res", $"{Folder}{c.File}_renk.jpg", $"{Folder}{c.File}_normal.jpg", $"{Folder}{c.File}_orm.jpg" });

    /// <summary>Maç ortasında diskten yükleme olmasın diye hepsini önden kurar.</summary>
    public static void Load()
    {
        foreach (Characters.Look look in Extra)
        {
            BodyOf(look.Kind);
            foreach (Team team in new[] { Team.Blue, Team.Red }) ClothOf(look.Kind, team);
        }
    }

    /// <summary>Askerin sahnesindeki ağı karakterinkiyle değiştirir. ÇERİ kendi ağı ve kıyafetleriyle kalır: yanlış döner.</summary>
    public static bool Dress(MeshInstance3D body, Team team, CharacterKind kind)
    {
        kind = Known(kind);
        if (kind == CharacterKind.Ceri) return false;
        body.Mesh = BodyOf(kind);
        body.MaterialOverride = ClothOf(kind, team);
        return true;
    }

    private static Mesh BodyOf(CharacterKind kind)
    {
        if (!Meshes.TryGetValue(kind, out Mesh? mesh)) Meshes[kind] = mesh = GD.Load<Mesh>($"{Folder}{Characters.Of(kind).File}.res");
        return mesh;
    }

    private static Material ClothOf(CharacterKind kind, Team team)
    {
        if (Cloths.TryGetValue((kind, team), out Material? ready)) return ready;
        string file = Folder + Characters.Of(kind).File;
        var cloth = new ShaderMaterial { Shader = _shader ??= new Shader { Code = Code } };
        cloth.SetShaderParameter("renk", GD.Load<Texture2D>(file + "_renk.jpg"));
        cloth.SetShaderParameter("yuzey", GD.Load<Texture2D>(file + "_orm.jpg"));
        cloth.SetShaderParameter("ayrinti", GD.Load<Texture2D>(file + "_normal.jpg"));
        (string dark, string light, string gear, string band) = team == Team.Blue ? ("1e2734", "5c6c82", "0d182d", "1450cc") : ("1c1e22", "565a61", "2a0e15", "c8161b");
        cloth.SetShaderParameter("koyu", new Color(dark));
        cloth.SetShaderParameter("acik", new Color(light));
        cloth.SetShaderParameter("zirh", new Color(gear));
        cloth.SetShaderParameter("bant", new Color(band));
        return Cloths[(kind, team)] = cloth;
    }

    // yuzey: kırmızı kuytu gölgesi, yeşil pürüz, mavi bölge numarası (0 kendi rengi, 1/3 yelek ve kask, 2/3 kumaş, 1 kol bandı).
    // Kumaş takımın koyu ve açık tonu arasında kendi kamuflajıyla kalır; asıl takım rengi zırhta ve parlak banttadır (ÇERİ'deki ölçü).
    // Gölgede takım rengi kararmasın diye kıyafet kendi renginin azını yayar.
    private const string Code = """
        shader_type spatial;
        render_mode cull_disabled;
        uniform sampler2D renk : source_color, filter_linear_mipmap_anisotropic;
        uniform sampler2D yuzey : filter_linear_mipmap_anisotropic;
        uniform sampler2D ayrinti : hint_normal, filter_linear_mipmap_anisotropic;
        uniform vec3 koyu : source_color;
        uniform vec3 acik : source_color;
        uniform vec3 zirh : source_color;
        uniform vec3 bant : source_color;
        void fragment() {
            vec3 r = texture(renk, UV).rgb, y = texture(yuzey, UV).rgb;
            vec3 c = mix(r, 2.0 * r * zirh, smoothstep(0.10, 0.24, y.b));
            c = mix(c, mix(koyu, acik, r.g), smoothstep(0.43, 0.57, y.b));
            ALBEDO = mix(c, 2.0 * r * bant, smoothstep(0.76, 0.90, y.b));
            AO = y.r;
            ROUGHNESS = y.g;
            NORMAL_MAP = texture(ayrinti, UV).xyz;
            EMISSION = ALBEDO * 0.16;
        }
        """;
}
