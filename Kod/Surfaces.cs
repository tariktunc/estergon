using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace KasabaCephesi;

/// <summary>
/// Kasabanın yüzeyleri. Dokular Poly Haven'dan (CC0); üstlerine kodla üretilen leke, çatlak ve kurşun izi biner.
/// Köşe rengi parçanın tonunu (0,5 = değişmez), alfası hasarını taşır. CUSTOM0 kutularda yüzün kenarlarına
/// uzaklığı (x, y, yarı en, yarı boy), sıva kabuğunda kırık kenara uzaklığı verir.
/// </summary>
public static class Surfaces
{
    private static readonly string[] Names =
    [
        "siva_duz", "siva_boya", "beton_kalip", "beton_kirik", "tas_yuzey", "kum", "cakil", "parke", "cuval", "kepenk",
        "ahsap", "oluklu_sac", "yesil_metal",
    ];
    private static readonly string[] Heights = ["parke", "cakil"];

    /// <summary>hazirla.py'nin rengini sabitlediği dokuların doğrusal ortalaması.</summary>
    private const float Mean = 0.35f;

    /// <summary>Açılışta arka planda yüklenecek dosyalar.</summary>
    public static IEnumerable<string> Files =>
        Names.SelectMany(n => new[] { "renk", "normal", "arm" }.Select(k => $"res://Varliklar/doku/{n}_{k}.jpg"))
            .Concat(Heights.Select(n => $"res://Varliklar/doku/{n}_yukseklik.png")).Append("res://Varliklar/doku/yikik_renk.jpg").Append("res://Varliklar/gok/gok.hdr").Concat(TownMap.Files);

    /// <summary>Duvar sıvası: 0 mavi taraf, 1 meydan, 2 kırmızı taraf; 3 badanalı ve 4 sarı boyalı evler sınırda araya girer.</summary>
    public static Material[] Crust { get; private set; } = null!;
    public static Material Plaster { get; private set; } = null!;
    public static Material PlasterWarm => Plaster;
    public static Material PlasterOld => Plaster;
    public static Material Brick { get; private set; } = null!;
    public static Material Mortar { get; private set; } = null!;
    public static Material Concrete { get; private set; } = null!;
    public static Material Rubble { get; private set; } = null!;
    public static Material Wood { get; private set; } = null!;
    public static Material Sheet { get; private set; } = null!;
    public static Material GreenMetal { get; private set; } = null!;
    public static Material Shutter { get; private set; } = null!;
    public static Material Sandbag { get; private set; } = null!;
    public static Material Cloth { get; private set; } = null!;
    public static Material Paint { get; private set; } = null!;
    public static Material Ground { get; private set; } = null!;
    /// <summary>Yerden yükselen kum ve moloz tümseği; kenarı zemine karışır. Köşe alfası çakıl oranıdır.</summary>
    public static Material Drift { get; private set; } = null!;
    /// <summary>Sınırın ötesindeki hazır yıkık binalar; her birinin rengi "boya" örnek değeridir.</summary>
    public static Material Ruin { get; private set; } = null!;

    /// <summary>Çıkartma lekeler: is, su akıntısı, yağ. Askerlere değil yalnızca StainLayer'daki haritaya düşer.</summary>
    public static Texture2D[] Stains { get; private set; } = null!;
    public const uint StainLayer = 1u << 1;

    /// <summary>Duman ve toz öbeklerinin kenarı dağınık yumuşak dokusu.</summary>
    public static Texture2D Puff { get; private set; } = null!;

    /// <summary>Zemindeki taşların gerçek derinliği; görüntü kalitesi ayarlar.</summary>
    public static bool Detailed { set => ((ShaderMaterial)Ground).SetShaderParameter("ayrinti", value); }

    public static void Build()
    {
        if (Plaster is not null) return;

        Image marks = null!, puff = null!;
        var stains = new Image[3];
        Parallel.Invoke(() => marks = Marks(), () => puff = PuffImage(), () => stains[0] = StainImage(0), () => stains[1] = StainImage(1), () => stains[2] = StainImage(2));
        Stains = [.. stains.Select(ImageTexture.CreateFromImage)];
        _marks = ImageTexture.CreateFromImage(marks);
        Puff = ImageTexture.CreateFromImage(puff);

        Shader crust = Code("#define KABUK\n#define KIRIK\n#define IZ\n"), stone = Code("#define KIRIK\n#define IZ\n"), plain = Code("#define IZ\n"), small = Code(""), cloth = Code("#define BEZ\n");
        ShaderMaterial Coat(string name, float scale, Color wall, Color band)
        {
            ShaderMaterial m = Make(crust, name, scale, wall, 0.8f, 0.9f, broken: Even(0.36f, 0.31f, 0.25f));
            m.SetShaderParameter("bant_ton", new Vector3(band.R, band.G, band.B));
            return m;
        }
        Crust =
        [
            Coat("siva_boya", 0.42f, Even(0.50f, 0.475f, 0.42f), Even(0.10f, 0.22f, 0.27f)),
            Coat("siva_duz", 0.55f, Even(0.50f, 0.39f, 0.255f), Even(0.33f, 0.19f, 0.095f)),
            Coat("siva_boya", 0.42f, Even(0.47f, 0.285f, 0.19f), Even(0.24f, 0.075f, 0.05f)),
            Coat("siva_duz", 0.55f, Even(0.55f, 0.52f, 0.47f), Even(0.34f, 0.33f, 0.30f)),
            Coat("siva_boya", 0.42f, Even(0.50f, 0.36f, 0.17f), Even(0.19f, 0.22f, 0.14f)),
        ];
        Plaster = Make(plain, "siva_duz", 0.5f, Even(0.46f, 0.38f, 0.28f), 0.8f, 0.9f);
        Brick = Make(small, "tas_yuzey", 1.1f, Even(0.36f, 0.36f, 0.36f), 0.35f, 1f, wear: 0.5f, round: 0.012f);
        Mortar = Make(small, "beton_kirik", 0.8f, Even(0.27f, 0.22f, 0.165f), 0.5f, 1f);
        Concrete = Make(stone, "beton_kalip", 0.4f, Even(0.40f, 0.355f, 0.295f), 0.6f, 1f, wear: 0.4f, round: 0.02f, broken: Even(0.36f, 0.31f, 0.25f));
        Rubble = Make(small, "beton_kirik", 0.7f, Even(0.34f, 0.29f, 0.23f), 0.7f, 1f, wear: 0.3f, round: 0.015f);
        Wood = Make(small, "ahsap", 0.7f, new Color(0.86f, 0.78f, 0.68f), 0.55f, 0.95f, dust: 0.45f, wear: 0.5f, round: 0.008f);
        Sheet = Make(small, "oluklu_sac", 0.42f, new Color(0.95f, 0.92f, 0.86f), 0.7f, 0.9f, metal: 0.35f, dust: 0.5f, wear: 0.4f, round: 0.01f);
        GreenMetal = Make(small, "yesil_metal", 0.6f, Colors.White, 0.9f, 1f, metal: 0.3f, dust: 0.5f, wear: 0.4f, round: 0.01f);
        Shutter = Make(small, "kepenk", 0.5f, Even(0.30f, 0.29f, 0.27f), 0.6f, 1f, metal: 0.3f, dust: 0.6f, wear: 0.4f, round: 0.008f);
        Sandbag = Make(small, "cuval", 2.6f, Even(0.34f, 0.27f, 0.18f), 0.6f, 1.1f, dust: 0.35f);
        Cloth = Make(cloth, "cuval", 2.2f, Even(0.36f, 0.36f, 0.36f), 0.1f, 0.7f, dust: 0.2f);
        var drift = new ShaderMaterial { Shader = new Shader { Code = DriftCode } };
        foreach (string name in new[] { "kum", "cakil" })
        {
            drift.SetShaderParameter(name + "_renk", Load(name, "renk"));
            drift.SetShaderParameter(name + "_kabartma", Load(name, "normal"));
        }
        drift.SetShaderParameter("iz", _marks);
        Drift = drift;

        var ruin = new ShaderMaterial { Shader = new Shader { Code = RuinCode } };
        ruin.SetShaderParameter("renk", Load("yikik", "renk"));
        ruin.SetShaderParameter("ayrinti", Load("beton_kirik", "renk"));
        ruin.SetShaderParameter("kabartma", Load("siva_boya", "normal"));
        ruin.SetShaderParameter("iz", _marks);
        Ruin = ruin;
        Paint = new StandardMaterial3D { AlbedoColor = Colors.White, VertexColorUseAsAlbedo = true, Roughness = 0.85f };

        var ground = new ShaderMaterial { Shader = new Shader { Code = GroundCode } };
        foreach (string name in new[] { "parke", "kum", "cakil" })
        {
            ground.SetShaderParameter(name + "_renk", Load(name, "renk"));
            ground.SetShaderParameter(name + "_kabartma", Load(name, "normal"));
        }
        foreach (string name in Heights) ground.SetShaderParameter(name + "_yuk", GD.Load<Texture2D>($"res://Varliklar/doku/{name}_yukseklik.png"));
        ground.SetShaderParameter("iz", _marks);
        ground.SetShaderParameter("gunes", TownLight.ToSun);
        Ground = ground;
    }

    /// <summary>Kara yanık izlerinin yeri ve çapı (x, z, yarıçap, koyuluk).</summary>
    public static void SetScorches(Vector4[] spots) => ((ShaderMaterial)Ground).SetShaderParameter("yanik", spots);

    private static ImageTexture _marks = null!;

    private static Texture2D Load(string name, string kind) => GD.Load<Texture2D>($"res://Varliklar/doku/{name}_{kind}.jpg");

    /// <summary>Ortalaması sabit dokuya verilecek çarpan: istenen gerçek renk (doğrusal).</summary>
    private static Color Even(float r, float g, float b) => new(r / Mean, g / Mean, b / Mean);

    private static ShaderMaterial Make(Shader shader, string name, float scale, Color tone, float saturation, float contrast,
        float metal = 0f, float dust = 0.7f, float wear = 0f, float round = 0f, Color? broken = null)
    {
        var m = new ShaderMaterial { Shader = shader };
        m.SetShaderParameter("renk", Load(name, "renk"));
        m.SetShaderParameter("kabartma", Load(name, "normal"));
        m.SetShaderParameter("arm", Load(name, "arm")); // R: gölge, G: pürüz, B: metal
        m.SetShaderParameter("iz", _marks);
        m.SetShaderParameter("ton", new Vector3(tone.R, tone.G, tone.B));
        m.SetShaderParameter("olcek", scale);
        m.SetShaderParameter("doygunluk", saturation);
        m.SetShaderParameter("karsitlik", contrast);
        m.SetShaderParameter("metal", metal);
        m.SetShaderParameter("toz", dust);
        m.SetShaderParameter("asinma", wear);
        m.SetShaderParameter("yuvar", round);
        if (broken is { } b)
        {
            m.SetShaderParameter("kirik_renk", Load("beton_kirik", "renk"));
            m.SetShaderParameter("kirik_kabartma", Load("beton_kirik", "normal"));
            m.SetShaderParameter("kirik_ton", new Vector3(b.R, b.G, b.B));
        }
        return m;
    }

    private static Shader Code(string defines) =>
        new() { Code = "shader_type spatial;\nrender_mode " + (defines.Contains("BEZ") ? "cull_disabled" : "cull_back") + ";\n" + defines + Common };

    // ---------------------------------------------------------------- Gölgelendiriciler

    /// <summary>
    /// Duvar, taş, ahşap, metal ve bez aynı kodu kullanır. KABUK: dökülmüş sıva, kırık kenarında altındaki kaba kat görünür.
    /// KIRIK: kopan yüzlerde çakıllı beton. IZ: kurşun izi, çatlak ve yağmur akıntısı. UV metre cinsindendir.
    /// </summary>
    private const string Common = """
        uniform sampler2D renk : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
        uniform sampler2D kabartma : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic;
        uniform sampler2D arm : repeat_enable, filter_linear_mipmap;
        uniform sampler2D iz : repeat_enable, filter_linear_mipmap;
        #ifdef KIRIK
        uniform sampler2D kirik_renk : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
        uniform sampler2D kirik_kabartma : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic;
        uniform vec3 kirik_ton = vec3(1.0);
        #endif
        #ifdef KABUK
        uniform vec3 bant_ton = vec3(1.0);
        #endif
        uniform vec3 ton = vec3(1.0);
        uniform float olcek = 0.3;
        uniform float doygunluk = 1.0;
        uniform float karsitlik = 1.0;
        uniform float metal = 0.0;
        uniform float toz = 0.7;
        uniform float asinma = 0.0;
        uniform float yuvar = 0.0;
        varying vec3 dunya;
        varying vec3 yon;
        varying vec4 kenar;

        void vertex() {
            dunya = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
            yon = (MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz;
            kenar = CUSTOM0;
        }

        void fragment() {
            vec2 uv = UV * olcek;
            vec4 iri = texture(iz, UV * 0.083);
            vec4 orta = texture(iz, UV * 0.31 + vec2(0.37, 0.11));
            vec3 c = texture(renk, uv).rgb;
            c = mix(vec3(dot(c, vec3(0.3, 0.55, 0.15))), c, doygunluk);
            c = pow(c, vec3(karsitlik));
            vec3 n = texture(kabartma, uv).xyz;
            vec3 a = texture(arm, uv).rgb;
            float ao = a.r;
            float puruz = max(a.g, 0.6);
            float yatik = 1.0 - abs(yon.y);
            vec3 boya = ton * COLOR.rgb * 2.0;

            #ifdef KABUK
            vec4 pulluk = texture(iz, UV * 0.93 + vec2(0.2, 0.7));
            float pul = pulluk.g * 0.6 + texture(iz, UV * 3.1).r * 0.4;
            // Alttaki yağlı boya kuşağı: üst kenarı elle çekilmiş, yer yer soyulmuş.
            float kusak = 1.0 - smoothstep(0.0, 0.012, dunya.y - 1.12 - 0.03 * orta.r);
            kusak *= 1.0 - smoothstep(0.50, 0.54, orta.g * 0.55 + pul * 0.45);
            boya = mix(boya, bant_ton * COLOR.rgb * 2.0, kusak * 0.92);
            c *= boya;
            // Kırığın çevresinde ince son kat dökülür, altındaki kaba sıva görünür.
            float sinir = 0.02 + 0.17 * smoothstep(0.38, 0.72, pul);
            float kaba = max(1.0 - smoothstep(0.0, 0.006, kenar.x - sinir), kenar.y);
            float esik = mix(0.90, 0.735, COLOR.a);
            float soyuk = iri.r * 0.5 + pul * 0.5;
            kaba = max(kaba, smoothstep(esik, esik + 0.01, soyuk));
            float dudak = max(1.0 - smoothstep(0.0, 0.028, abs(kenar.x - sinir)), 1.0 - smoothstep(0.0, 0.02, abs(soyuk - esik)));
            vec3 alt = texture(kirik_renk, UV * 0.9).rgb * kirik_ton;
            c = mix(c * (1.0 + 0.12 * dudak), alt * (1.0 - 0.35 * dudak), kaba);
            n = mix(n, texture(kirik_kabartma, UV * 0.9).xyz, kaba);
            #else
            c *= boya;
            #endif

            #if defined(KIRIK) && !defined(KABUK)
            float kopuk = step(kenar.z, -0.5);
            c = mix(c, texture(kirik_renk, UV * 0.9).rgb * kirik_ton * COLOR.rgb * 2.0, kopuk);
            n = mix(n, texture(kirik_kabartma, UV * 0.9).xyz, kopuk);
            #endif

            #ifndef KABUK
            if (kenar.z > 0.0 && yuvar > 0.0) {
                // Kutunun kenarı düz bıçak gibi durmaz: ışığı yuvarlak kenar gibi alır, köşesi aşınmıştır.
                float bolge = min(yuvar * (0.5 + 1.6 * orta.g), min(kenar.z, kenar.w) * 0.45);
                vec2 e = clamp(1.0 - (kenar.zw - abs(kenar.xy)) / bolge, 0.0, 1.0);
                n.xy += e * e * sign(kenar.xy) * 0.42;
                float asinik = max(e.x, e.y);
                c *= 1.0 + asinma * asinik * smoothstep(0.35, 0.6, orta.r + 0.15 * asinik);
            }
            #endif

            #ifdef IZ
            vec4 yakin = texture(iz, UV * 0.25);
            float akinti = texture(iz, vec2(UV.x * 0.47, UV.y * 0.045)).g;
            c *= 1.0 - 0.34 * smoothstep(0.55, 0.85, akinti) * yatik;
            c *= mix(1.0, 0.5, yakin.a * smoothstep(0.4, 0.65, iri.g));
            float vurus = (yakin.b - 0.5) * 2.0 * smoothstep(0.15, 0.45, COLOR.a);
            c *= 1.0 + (vurus < 0.0 ? 0.85 : 0.35) * vurus;
            #endif

            c *= mix(0.80, 1.14, iri.g) * mix(0.90, 1.08, orta.r);
            // Yere yakın kesimler çamur ve kum, yatay yüzeyler toz tutar.
            float ust = smoothstep(0.45, 0.9, yon.y) * (0.35 + 0.65 * smoothstep(0.35, 0.6, iri.r));
            float etek = exp(-max(dunya.y, 0.0) * 4.5) * (0.35 + 0.6 * orta.g);
            float kum = clamp(max(ust, etek) * toz, 0.0, 1.0);
            c = mix(c, vec3(0.30, 0.243, 0.178) * mix(0.8, 1.15, iri.g), kum);

            ALBEDO = c;
            NORMAL_MAP = n;
            NORMAL_MAP_DEPTH = mix(1.2, 0.7, kum);
            ROUGHNESS = mix(puruz, 1.0, kum);
            METALLIC = a.b * metal * (1.0 - kum);
            SPECULAR = 0.35;
            AO = ao;
            AO_LIGHT_AFFECT = 0.3;
            #ifdef BEZ
            BACKLIGHT = c * 0.7; // Güneş arkadan vurunca bez ışığı geçirir.
            #endif
        }
        """;

    /// <summary>
    /// Zemin: caddede ve meydanda küçük taş parke, dışında sıkışmış toprak ve çakıl. Taşlar yükseklik haritasıyla gerçekten
    /// kabarıktır (bakış ışını yüzeye kadar yürütülür); derzlere ve çukurlara kum dolar, yer yer taş eksiktir.
    /// Cadde ölçüleri mini haritadakiyle aynıdır.
    /// </summary>
    private const string GroundCode = """
        shader_type spatial;
        uniform sampler2D parke_renk : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
        uniform sampler2D parke_kabartma : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic;
        uniform sampler2D parke_yuk : repeat_enable, filter_linear_mipmap;
        uniform sampler2D kum_renk : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
        uniform sampler2D kum_kabartma : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic;
        uniform sampler2D cakil_renk : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
        uniform sampler2D cakil_kabartma : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic;
        uniform sampler2D cakil_yuk : repeat_enable, filter_linear_mipmap;
        uniform sampler2D iz : repeat_enable, filter_linear_mipmap;
        uniform vec4 yanik[12];
        uniform vec3 gunes = vec3(0.0, 1.0, 0.0);
        uniform bool ayrinti = true;
        const float TAS = 0.32;    // Bir parke taşı (m)
        const vec3 KUM = vec3(0.80, 0.690, 0.555), CAKIL = vec3(0.74, 0.66, 0.555);
        const float DERIN = 0.05;  // En derin derz (m)
        varying vec3 dunya;

        float kutu(vec2 p, vec2 b) {
            vec2 d = abs(p) - b;
            return length(max(d, vec2(0.0))) + min(max(d.x, d.y), 0.0);
        }

        float teker(float d) { return 1.0 - smoothstep(0.08, 0.20, abs(abs(d) - 0.78)); }

        vec4 rasgele(vec2 h) {
            vec4 k = fract(vec4(h.xyxy) * vec4(0.1031, 0.1030, 0.0973, 0.1099));
            k += dot(k, k.wzxy + 33.33);
            return fract((k.xxyz + k.yzzw) * k.zywx);
        }

        // Her taş dokudaki yüz taştan rastgele birini alır; yan yana aynı desen çıkmaz.
        vec2 tas(vec2 p, out vec4 r) {
            vec2 g = p / TAS, h = floor(g);
            r = rasgele(h);
            return (floor(r.xy * 10.0) + g - h) * 0.1;
        }

        float yuzey(vec2 p, float kum, float dis, float lod) {
            vec4 r;
            vec2 u = tas(p, r);
            float t = textureLod(parke_yuk, u, lod).r;
            t = mix(0.30 + 0.62 * t - 0.22 * r.z, 0.18, step(r.w, 0.045));
            float c = textureLod(cakil_yuk, p * 0.5, lod).r;
            return max(mix(t, 0.0, dis), kum + 0.24 * (c - 0.5));
        }

        void vertex() { dunya = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }

        void fragment() {
            vec2 p = dunya.xz, dx = dFdx(p), dy = dFdy(p);
            vec4 genis = texture(iz, p * 0.027), iri = texture(iz, p * 0.105 + vec2(0.4, 0.1)), ince = texture(iz, p * 0.47);

            // Parke dışarı doğru kuma gömülerek biter. kum: 0 taşın dibi, 1 taşın üstü.
            float uzak = min(min(kutu(p, vec2(47.0, 5.45)), kutu(p, vec2(4.5, 34.0))), kutu(p, vec2(13.0, 12.0)));
            float dis = smoothstep(-0.1, 0.25, uzak + (iri.r - 0.5) * 2.2);
            float yol = teker(p.y - 1.6 - 1.1 * sin(p.x * 0.11)) + teker(p.y + 1.9 - 0.8 * sin(p.x * 0.083 + 1.7));
            yol = clamp(max(yol * step(abs(p.x), 46.0), teker(p.x - 1.3 * sin(p.y * 0.09 + 0.6)) * step(12.5, abs(p.y))), 0.0, 1.0);
            float leke = genis.r * 0.45 + iri.r * 0.40 + ince.g * 0.15;
            float kum = 0.36 + 0.75 * smoothstep(0.47, 0.68, leke) + 0.55 * smoothstep(-1.6, 0.1, uzak + (iri.r - 0.5) * 2.6);
            kum -= 0.10 * yol;

            float bakis = length(CAMERA_POSITION_WORLD - dunya);
            float lod = max(0.0, log2(max(length(dx), length(dy)) * 341.0));
            vec2 q = p;
            float h = yuzey(p, kum, dis, lod), acik = 1.0;
            float yakin = 1.0 - smoothstep(11.0, 19.0, bakis);
            if (ayrinti && yakin > 0.0) {
                vec3 v = (CAMERA_POSITION_WORLD - dunya) / bakis;
                vec2 kay = v.xz / max(v.y, 0.14) * DERIN * yakin;
                float adim = 1.0 / mix(22.0, 9.0, v.y), d = 0.0, once = 0.0, onceki = 1.0 - h;
                for (int i = 0; i < 22 && d < 1.0 - h; i++) {
                    onceki = 1.0 - h - d;
                    once = d;
                    d += adim;
                    q = p - kay * d;
                    h = yuzey(q, kum, dis, lod);
                }
                float fazla = d - (1.0 - h);
                d = d > 0.0 ? mix(once, d, onceki / max(onceki + fazla, 1e-4)) : 0.0;
                q = p - kay * d;
                h = yuzey(q, kum, dis, lod);
                // Taşın kendi üstüne ve derze düşen gölgesi
                vec2 g = gunes.xz / gunes.y * DERIN;
                float ortu = 0.0;
                for (int i = 1; i <= 5; i++) {
                    float t = float(i) * 0.12;
                    ortu = max(ortu, yuzey(q + g * t, kum, dis, lod) - h - t);
                }
                acik = 1.0 - 0.75 * yakin * smoothstep(0.0, 0.14, ortu);
            }

            vec4 r;
            vec2 u = tas(q, r);
            vec2 ox = dx * 0.1 / TAS, oy = dy * 0.1 / TAS;
            float th = mix(0.30 + 0.62 * textureLod(parke_yuk, u, lod).r - 0.22 * r.z, 0.18, step(r.w, 0.045));
            vec3 levha = textureGrad(parke_renk, u, ox, oy).rgb;
            levha = mix(vec3(dot(levha, vec3(0.33))), levha, 0.5) * vec3(0.74, 0.745, 0.73) * mix(0.66, 1.24, r.z) * mix(0.74, 1.12, genis.g);
            levha *= mix(1.0, 0.72, smoothstep(0.55, 0.8, iri.g));
            vec3 ln = textureGrad(parke_kabartma, u, ox, oy).xyz;
            ln.xy += (r.xz - 0.5) * 0.10;

            // Kum, çakıl ve sıkışmış toprak
            vec3 toprak = texture(kum_renk, q * 0.55).rgb * KUM * mix(0.80, 1.16, genis.g);
            vec3 n = texture(kum_kabartma, q * 0.55).xyz;
            float ck = texture(cakil_yuk, q * 0.5).r;
            float tasli = smoothstep(0.42, 0.60, ck * 0.5 + iri.g * 0.35 + ince.r * 0.25) * mix(0.55, 1.0, dis);
            toprak = mix(toprak, texture(cakil_renk, q * 0.5).rgb * CAKIL, tasli);
            n = mix(n, texture(cakil_kabartma, q * 0.5).xyz, tasli);

            float ustte = kum + 0.24 * (ck - 0.5);
            float gorunen = smoothstep(-0.05, 0.07, th - ustte) * (1.0 - dis);
            vec3 c = mix(toprak, levha, gorunen);
            n = mix(n, ln, gorunen);
            // Taşın dibindeki ince kum daha koyu ve nemlidir.
            c *= mix(1.0, 0.72, (1.0 - gorunen) * smoothstep(0.35, 0.0, h) * (1.0 - dis));
            c = mix(c, toprak, 0.30 * gorunen * smoothstep(0.35, 0.6, leke)); // Taşın üstündeki toz

            float dis_izi = 0.6 + 0.4 * smoothstep(-0.2, 0.2, sin((abs(p.y) < 6.0 ? p.x : p.y) * 26.0));
            c *= 1.0 - 0.30 * yol * dis_izi * smoothstep(0.30, 0.55, iri.g + 0.1);
            for (int i = 0; i < 12; i++) {
                float m = length(p - yanik[i].xy) / max(yanik[i].z, 0.01);
                c *= 1.0 - yanik[i].w * (1.0 - smoothstep(0.15, 1.0, m + (iri.r - 0.5) * 0.9 + (ince.r - 0.5) * 0.5));
            }

            ALBEDO = c * acik;
            NORMAL_MAP = n;
            NORMAL_MAP_DEPTH = 1.1;
            ROUGHNESS = mix(0.96, 0.78, gorunen);
            SPECULAR = 0.35;
            AO = mix(0.6, 1.0, smoothstep(0.0, 0.7, h));
            AO_LIGHT_AFFECT = 0.25;
        }
        """;

    /// <summary>Tümsek: zeminin kum ve çakılıyla aynı renkte, eteği dalgalı bir çizgide yere karışır.</summary>
    private const string DriftCode = """
        shader_type spatial;
        uniform sampler2D kum_renk : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
        uniform sampler2D kum_kabartma : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic;
        uniform sampler2D cakil_renk : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
        uniform sampler2D cakil_kabartma : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic;
        uniform sampler2D iz : repeat_enable, filter_linear_mipmap;
        const vec3 KUM = vec3(0.80, 0.690, 0.555), CAKIL = vec3(0.74, 0.66, 0.555);
        varying vec3 dunya;

        void vertex() { dunya = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }

        void fragment() {
            vec2 p = dunya.xz;
            vec4 genis = texture(iz, p * 0.027), ince = texture(iz, p * 0.47);
            if (dunya.y < 0.004 + 0.03 * ince.r) discard;
            float tasli = smoothstep(0.35, 0.60, COLOR.a * 0.75 + (ince.g - 0.5) * 0.8);
            vec3 c = texture(kum_renk, p * 0.55).rgb * KUM * mix(0.80, 1.16, genis.g);
            c = mix(c, texture(cakil_renk, p * 0.9).rgb * CAKIL * 0.85, tasli);
            ALBEDO = c * COLOR.rgb * 2.0 * mix(0.85, 1.05, ince.r);
            NORMAL_MAP = mix(texture(kum_kabartma, p * 0.55).xyz, texture(cakil_kabartma, p * 0.9).xyz, tasli);
            NORMAL_MAP_DEPTH = 1.2;
            ROUGHNESS = 0.97;
            SPECULAR = 0.3;
        }
        """;

    /// <summary>Hazır yıkık bina: kendi dokusu bulanık olduğundan üstüne dünya ölçüsünde sıva ayrıntısı ve kir bindirilir.</summary>
    private const string RuinCode = """
        shader_type spatial;
        render_mode cull_disabled;
        uniform sampler2D renk : source_color, filter_linear_mipmap_anisotropic;
        uniform sampler2D ayrinti : source_color, repeat_enable, filter_linear_mipmap;
        uniform sampler2D kabartma : hint_normal, repeat_enable, filter_linear_mipmap;
        uniform sampler2D iz : repeat_enable, filter_linear_mipmap;
        instance uniform vec3 boya = vec3(0.6);
        varying vec3 dunya;
        varying vec3 yon;

        void vertex() {
            dunya = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
            yon = normalize(MODEL_NORMAL_MATRIX * NORMAL);
        }

        void fragment() {
            vec3 y = abs(yon);
            vec2 uv = y.y > 0.6 ? dunya.xz : y.x > y.z ? dunya.zy : dunya.xy;
            vec4 kir = texture(iz, uv * 0.11), ince = texture(iz, uv * 0.37 + vec2(0.3, 0.6));
            vec3 c = texture(renk, UV).rgb;
            float parlak = dot(c, vec3(0.33));
            // Düz sıvalı yerler evin rengini alır; koyu delik, demir ve çamaşır kendi renginde kalır.
            c = mix(c, vec3(parlak) * boya * 2.1, smoothstep(0.10, 0.28, parlak) * 0.85);
            c *= mix(0.75, 1.2, dot(texture(ayrinti, uv * 0.35).rgb, vec3(0.33)) / 0.35 * 0.5 + 0.1);
            c *= mix(0.62, 1.15, kir.g) * mix(0.85, 1.1, ince.r);
            c = mix(c, vec3(0.30, 0.243, 0.178), smoothstep(0.5, 0.9, yon.y) * 0.55 * ince.g);
            ALBEDO = c;
            vec3 n = texture(kabartma, uv * 0.3).xyz * 2.0 - 1.0;
            vec3 yana = normalize(cross(y.y > 0.6 ? vec3(0.0, 0.0, 1.0) : vec3(0.0, 1.0, 0.0), yon));
            vec3 bakan = normalize((VIEW_MATRIX * vec4(yon, 0.0)).xyz);
            bakan *= dot(bakan, VIEW) < 0.0 ? -1.0 : 1.0; // Çift yüzlü ve aynalı bina: yüz hep bakana dönüktür
            NORMAL = normalize(bakan + (VIEW_MATRIX * vec4(yana * n.x + cross(yon, yana) * n.y, 0.0)).xyz * 0.8);
            ROUGHNESS = 0.95;
            SPECULAR = 0.3;
        }
        """;

    // ---------------------------------------------------------------- Kodla üretilen haritalar

    /// <summary>Kendini tekrar eden değer gürültüsü (0…1).</summary>
    private static float Noise(float x, float y, int period, int seed)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        float H(int a, int b)
        {
            uint h = (uint)(((a % period + period) % period) * 374761393 + ((b % period + period) % period) * 668265263 + seed * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }
        float top = H(xi, yi) + (H(xi + 1, yi) - H(xi, yi)) * fx, bottom = H(xi, yi + 1) + (H(xi + 1, yi + 1) - H(xi, yi + 1)) * fx;
        return top + (bottom - top) * fy;
    }

    private static float Fractal(float u, float v, int period, int octaves, int seed, float gain = 0.5f)
    {
        float sum = 0f, weight = 1f, total = 0f;
        for (int o = 0; o < octaves; o++)
        {
            sum += Noise(u * period, v * period, period, seed + o * 17) * weight;
            total += weight;
            weight *= gain;
            period *= 2;
        }
        return sum / total;
    }

    /// <summary>R ve G: bulut gibi lekeler, B: kurşun izleri (0,5 düz, altı çukur, üstü soyulmuş kenar), A: çatlaklar.</summary>
    private static Image Marks()
    {
        const int size = 1024;
        var r = new float[size * size];
        var g = new float[size * size];
        var hole = new float[size * size];
        var crack = new float[size * size];
        Parallel.For(0, size, y =>
        {
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                r[y * size + x] = Mathf.Clamp((Fractal(u, v, 5, 7, 11, 0.55f) - 0.5f) * 1.9f + 0.5f, 0f, 1f);
                g[y * size + x] = Mathf.Clamp((Fractal(u, v, 7, 7, 83, 0.6f) - 0.5f) * 1.9f + 0.5f, 0f, 1f);
            }
        });

        var random = new Random(5);
        float F(float a, float b) => a + (b - a) * (float)random.NextDouble();
        static int Wrap(int i) => (i % size + size) % size;
        for (int cluster = 0; cluster < 14; cluster++) // Yaylım ateşi izleri
        {
            float cx = F(0f, size), cy = F(0f, size), angle = F(-0.6f, 0.6f);
            for (int i = random.Next(3, 9); i >= 0; i--)
            {
                float hx = cx + F(-1f, 1f) * 120f * MathF.Cos(angle) + F(-18f, 18f), hy = cy + F(-1f, 1f) * 80f * MathF.Sin(angle) + F(-28f, 28f);
                float radius = F(2.2f, 5.2f), ring = radius * F(1.7f, 2.8f);
                for (int y = -16; y <= 16; y++)
                for (int x = -16; x <= 16; x++)
                {
                    float d = MathF.Sqrt(x * x + y * y) * (0.85f + 0.3f * Noise(MathF.Atan2(y, x) * 2f + 7f, i, 64, cluster));
                    float value = d < radius ? -1f : d < ring ? 0.8f * (1f - (d - radius) / (ring - radius)) : 0f;
                    int at = Wrap((int)hy + y) * size + Wrap((int)hx + x);
                    if (value < 0f || hole[at] >= 0f && value > hole[at]) hole[at] = value;
                }
            }
        }
        for (int line = 0; line < 13; line++) // Dallanarak ilerleyen çatlaklar
        {
            float x = F(0f, size), y = F(0f, size), angle = F(0f, MathF.Tau);
            int length = random.Next(200, 560);
            for (int i = 0; i < length; i++)
            {
                angle += F(-0.36f, 0.36f);
                x += MathF.Cos(angle);
                y += MathF.Sin(angle);
                float strength = MathF.Min(1f, (length - i) / 130f);
                crack[Wrap((int)y) * size + Wrap((int)x)] = strength;
                crack[Wrap((int)y) * size + Wrap((int)x + 1)] = MathF.Max(crack[Wrap((int)y) * size + Wrap((int)x + 1)], strength * 0.45f);
                if (random.NextDouble() < 0.012) angle += F(-1.4f, 1.4f);
            }
        }
        var data = new byte[size * size * 4];
        for (int i = 0; i < size * size; i++)
        {
            data[i * 4] = (byte)(r[i] * 255f);
            data[i * 4 + 1] = (byte)(g[i] * 255f);
            data[i * 4 + 2] = (byte)(127.5f + hole[i] * 127f);
            data[i * 4 + 3] = (byte)(crack[i] * 255f);
        }
        return Finish(size, data);
    }

    private static Image PuffImage()
    {
        const int size = 128;
        var data = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
            float d = MathF.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f;
            float cloud = Fractal(u, v, 4, 5, 41, 0.6f);
            float alpha = Mathf.Clamp((1f - d - (1f - cloud) * 0.55f) * 2.6f, 0f, 1f) * Mathf.Clamp((1f - d) * 4f, 0f, 1f);
            // Üstten ışık alan, altı koyu öbek
            float light = Mathf.Clamp(0.62f + (0.5f - v) * 0.55f + (cloud - 0.5f) * 1.1f, 0.25f, 1f);
            int at = (y * size + x) * 4;
            data[at] = data[at + 1] = data[at + 2] = (byte)(light * 255f);
            data[at + 3] = (byte)(alpha * 255f);
        }
        return Finish(size, data);
    }

    /// <summary>0: alttan üste doğru dağılan is, 1: yukarıdan inen su izleri, 2: ortası koyu yağ lekesi. Doku üstü duvarın üstüdür.</summary>
    private static Image StainImage(int kind)
    {
        const int size = 256;
        var data = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (x + 0.5f) / size, v = (y + 0.5f) / size, side = Mathf.Abs(u - 0.5f) * 2f;
            float cloud = Fractal(u, v, 5, 5, 23 + kind, 0.6f), fine = Fractal(u, v, 24, 3, 57, 0.6f), alpha;
            if (kind == 0)
            {
                float wide = Mathf.Lerp(0.95f, 0.55f, v); // Yukarı çıktıkça genişler
                alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((wide - side + (cloud - 0.5f) * 0.9f) * 2.2f, 0f, 1f)) * Mathf.SmoothStep(0.02f, 0.75f, v + (cloud - 0.5f) * 0.3f) * Mathf.Clamp((1f - v) * 14f, 0f, 1f);
            }
            else if (kind == 1)
            {
                float run = Fractal(u, 0.3f, 18, 3, 91, 0.7f), length = 0.35f + 0.9f * Fractal(u, 0.7f, 14, 2, 13);
                alpha = Mathf.SmoothStep(0.46f, 0.72f, run) * Mathf.Clamp((length - v) * 2.4f, 0f, 1f) * Mathf.Clamp((1f - side) * 5f, 0f, 1f) * Mathf.Clamp(v * 30f, 0f, 1f) * (0.6f + 0.6f * fine);
            }
            else
            {
                float d = new Vector2(u - 0.5f, v - 0.5f).Length() * 2f;
                alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((0.72f - d + (cloud - 0.5f) * 1.3f) * 2.4f, 0f, 1f)) * Mathf.Clamp((1f - d) * 6f, 0f, 1f) * 0.75f;
            }
            float tone = 0.7f + 0.6f * fine;
            (float r, float g, float b) = kind == 1 ? (0.27f, 0.19f, 0.12f) : (0.085f, 0.072f, 0.062f);
            int at = (y * size + x) * 4;
            data[at] = (byte)(r * tone * 255f);
            data[at + 1] = (byte)(g * tone * 255f);
            data[at + 2] = (byte)(b * tone * 255f);
            data[at + 3] = (byte)(Mathf.Clamp(alpha, 0f, 1f) * 255f);
        }
        return Finish(size, data);
    }

    private static Image Finish(int size, byte[] data)
    {
        Image image = Image.CreateFromData(size, size, false, Image.Format.Rgba8, data);
        image.GenerateMipmaps();
        return image;
    }
}
