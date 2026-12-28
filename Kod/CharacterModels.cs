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

    /// <summary>Dinlenme pozunda (iskelet uzayı, +Z ileri) dipçiğin oturduğu omuz çukuru, şarjörün alındığı cep ve sağ göz. Rise: başın yukarı alınması (metre, 1,8 m'lik boyda); Head: başın büyüklüğü.</summary>
    public readonly record struct Fit(Vector3 Pocket, Vector3 Pouch, Vector3 Eye, float Rise = 0f, float Head = 1f);

    private static readonly Fit Usual = new(new(-0.125f, 1.395f, 0.078f), new(0.105f, 1.20f, 0.23f), new(-0.034f, 1.650f, 0.118f));

    private static readonly Dictionary<CharacterKind, Fit> Fits = new()
    {
        [CharacterKind.Ceri] = Usual,
        [CharacterKind.Alpagut] = Usual with { Pocket = Usual.Pocket + new Vector3(0f, 0f, 0.025f), Rise = 0.042f, Head = 1.06f }, // Göğüs zırhı kalın; başlıksız başı omuzlarına gömüktü
    };

    private static readonly Dictionary<CharacterKind, (Mesh Body, Texture2D[] Skin)> Parts = [];
    private static readonly Dictionary<(CharacterKind, Team), Material> Cloths = [];
    private static readonly Dictionary<CharacterKind, Skin> Risen = [];
    private static Shader? _shader;

    /// <summary>Modeli girmiş karakter; yoksa ÇERİ.</summary>
    public static CharacterKind Known(CharacterKind kind) => Characters.Of(kind).Kind;

    public static Fit FitOf(CharacterKind kind) => Fits.GetValueOrDefault(Known(kind), Usual);

    private static IEnumerable<Characters.Look> Extra => Characters.All.Where(c => c.Ready && c.Kind != CharacterKind.Ceri);

    /// <summary>Açılışta arka planda yüklenecek dosyalar.</summary>
    public static IEnumerable<string> Files => Extra.Where(c => !SealedModel.Has(c.File)).SelectMany(c => FilesOf(c.File));

    private static string[] FilesOf(string file) => [$"{Folder}{file}.res", $"{Folder}{file}_renk.jpg", $"{Folder}{file}_normal.jpg", $"{Folder}{file}_orm.jpg"];

    /// <summary>Maç ortasında diskten yükleme olmasın diye hepsini önden kurar.</summary>
    public static void Load()
    {
        foreach (Characters.Look look in Extra)
        {
            foreach (Team team in new[] { Team.Blue, Team.Red }) ClothOf(look.Kind, team);
        }
    }

    /// <summary>Askerin sahnesindeki ağı karakterinkiyle değiştirir. ÇERİ kendi ağı ve kıyafetleriyle kalır: yanlış döner.</summary>
    public static bool Dress(MeshInstance3D body, Team team, CharacterKind kind)
    {
        kind = Known(kind);
        if (kind == CharacterKind.Ceri) return false;
        body.Mesh = PartsOf(kind).Body;
        body.MaterialOverride = ClothOf(kind, team);
        if (FitOf(kind).Rise > 0f) body.Skin = RisenOf(kind, body.Skin);
        return true;
    }

    /// <summary>Başı yukarı alınmış ve büyütülmüş deri bağı: arası köşelerin ağırlığıyla yumuşar. İskelet, pozlar ve ağ dosyası değişmez.</summary>
    private static Skin RisenOf(CharacterKind kind, Skin usual)
    {
        if (Risen.TryGetValue(kind, out Skin? ready)) return ready;
        Fit fit = FitOf(kind);
        var skin = (Skin)usual.Duplicate();
        int head = Enumerable.Range(0, skin.GetBindCount()).First(i => skin.GetBindName(i) == "Bip01 Head");
        skin.SetBindPose(head, Transform3D.Identity.Scaled(Vector3.One * fit.Head) * skin.GetBindPose(head).TranslatedLocal(Vector3.Up * fit.Rise));
        return Risen[kind] = skin;
    }

    /// <summary>Ağ ve sırayla renk, normal, yüzey dokusu.</summary>
    private static (Mesh Body, Texture2D[] Skin) PartsOf(CharacterKind kind)
    {
        if (Parts.TryGetValue(kind, out (Mesh, Texture2D[]) ready)) return ready;
        string file = Characters.Of(kind).File;
        if (SealedModel.Has(file)) return Parts[kind] = SealedModel.Open(file);
        string[] files = FilesOf(file);
        return Parts[kind] = (GD.Load<Mesh>(files[0]), [.. files.Skip(1).Select(f => GD.Load<Texture2D>(f))]);
    }

    private static Material ClothOf(CharacterKind kind, Team team)
    {
        if (Cloths.TryGetValue((kind, team), out Material? ready)) return ready;
        Texture2D[] skin = PartsOf(kind).Skin;
        var cloth = new ShaderMaterial { Shader = _shader ??= new Shader { Code = Code } };
        cloth.SetShaderParameter("renk", skin[0]);
        cloth.SetShaderParameter("yuzey", skin[2]);
        cloth.SetShaderParameter("ayrinti", skin[1]);
        (string dark, string light, string gear, string band) = team == Team.Blue ? ("1e2734", "5c6c82", "0d182d", "1450cc") : ("1c1e22", "565a61", "2a0e15", "c8161b");
        cloth.SetShaderParameter("koyu", new Color(dark));
        cloth.SetShaderParameter("acik", new Color(light));
        cloth.SetShaderParameter("zirh", new Color(gear));
        cloth.SetShaderParameter("bant", new Color(band));
        if (kind == CharacterKind.Alpagut) cloth.SetShaderParameter("astar", new Vector4(0.912f, 0.12f, 0.945f, 0.21f)); // Yakanın içi: baş yükselince çenenin altından açık renk görünmesin
        return Cloths[(kind, team)] = cloth;
    }

    // yuzey: kırmızı kuytu gölgesi, yeşil pürüz, mavi bölge numarası (0 kendi rengi, 1/3 yelek ve kask, 2/3 kumaş, 1 kol bandı).
    // Kumaş takımın koyu ve açık tonu arasında kendi kamuflajıyla kalır; asıl takım rengi zırhta ve parlak banttadır (ÇERİ'deki ölçü).
    // astar: iç yüzü koyu kalan karakterin yaka astarı (kaplamada sol üst ve sağ alt köşe); sıfırsa hiçbir şey koyulmaz.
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
        uniform vec4 astar = vec4(0.0);
        void fragment() {
            vec3 r = texture(renk, UV).rgb, y = texture(yuzey, UV).rgb;
            vec3 c = mix(r, 2.0 * r * zirh, smoothstep(0.10, 0.24, y.b));
            c = mix(c, mix(koyu, acik, r.g), smoothstep(0.43, 0.57, y.b));
            ALBEDO = mix(c, 2.0 * r * bant, smoothstep(0.76, 0.90, y.b));
            if (astar.z > 0.0 && (!FRONT_FACING || (all(greaterThan(UV, astar.xy)) && all(lessThan(UV, astar.zw))))) ALBEDO *= 0.2;
            AO = y.r;
            ROUGHNESS = y.g;
            NORMAL_MAP = texture(ayrinti, UV).xyz;
            EMISSION = ALBEDO * 0.16;
        }
        """;
}
