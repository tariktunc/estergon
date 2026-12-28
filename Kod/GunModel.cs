using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Bir silahın görünüşü: dosyası, önemli noktaları ve elde duruşu. Hareketleri dosyadaki adlı kayıtlardır (GunRig oynatır).
/// Ölçüler metre, silahın gövdesinin uzayındadır: sağ +X, yukarı +Y, ileri -Z. Dosyaları Kaynak/silahlar.py, agir.py ve silah/uret.py üretir.
/// </summary>
public sealed partial class GunModel
{
    public required WeaponKind Kind { get; init; }
    /// <summary>Varliklar/silah içindeki dosyanın adı.</summary>
    public required string Name { get; init; }
    /// <summary>
    /// Askerlerin elindeki ve yerdeki kopya için ayrı hafif dosyası (ad_uzak) vardır; tek yüzeyli ağır dosyası yalnız ele alınabileceği
    /// zaman, arka planda yüklenir.
    /// </summary>
    public bool Light { get; init; }
    /// <summary>Boru biçimli nişangâhın arka camı: gövde uzayındaki ortası ve yarıçapı (w). İçinden bakınca karşısı görünür.</summary>
    public Vector4? Tube { get; init; }

    /// <summary>Yakın dövüş silahı: tek elle tutulur, savrulur.</summary>
    public bool Melee => Kind is WeaponKind.Knife or WeaponKind.Cutter;
    /// <summary>Askerlerin elindeki kopyanın bileğin çevresinde öne yatışı (radyan); el de onunla döner.</summary>
    public float Lean { get; init; }

    public required Vector3 Muzzle { get; init; }
    public required Vector3 Port { get; init; }
    /// <summary>Kovanın atıştan kaç saniye sonra çıktığı.</summary>
    public float ShellDelay { get; init; }

    /// <summary>Silah ve eller, oyuncunun görüş açısı ayarından bağımsız hep bu açılarla çizilir (kalça, nişan).</summary>
    public float HipFov { get; init; } = 54f;
    public float AimFov { get; init; } = 40f;
    /// <summary>Nişanda silah, kayıttaki yerinden bu kadar (metre) göze yaklaşır, eksiyse uzaklaşır; nişan çizgisi bozulmaz.</summary>
    public float AimNear { get; init; }
    /// <summary>Nişanda bütün ekranı kaplayan dürbün görüntüsü açılır.</summary>
    public bool Scoped { get; init; }

    /// <summary>Geri tepmenin eldeki silahı itişi; alevin ve kovanın büyüklüğü.</summary>
    public required float Kick { get; init; }
    public float FlashSize { get; init; } = 1f;
    public float ShellSize { get; init; } = 1f; // 0: atışta kovan fırlamaz (namlusu kırılan çifte, toplu tabanca)

    /// <summary>Diğer askerlerin elindeki kopyada gövde bu kadar geridedir; Hold'un noktaları o kopyanın uzayındadır.</summary>
    public static readonly Vector3 Seat = new(0f, 0f, 0.0753f);
    public required GunHold Hold { get; init; }
    /// <summary>Kabzayı tutan elin bileği.</summary>
    public Vector3 Wrist => Hold.Right.Wrist - Seat;

    /// <summary>WeaponKind sırasıyla. Kendi modeli pakette olan silahta o, olmayanda StandIns'in ödünç verdiği durur.</summary>
    public static readonly GunModel[] All = [.. new[]
    {
        new GunModel
        {
            Kind = WeaponKind.Carbine, Name = "karabina",
            Muzzle = new(0f, 0.034f, -0.430f), Port = new(0.026f, 0.036f, -0.100f), Kick = 0.55f, FlashSize = 1.6f,
            Hold = new GunHold
            {
                Butt = new(0f, -0.060f, 0.398f), Eye = new(0f, 0.097f, 0.284f),
                Right = GunHold.Hand(new(0.003f, -0.060f, 0.112f), new(0.30f, -0.26f, -0.91f), new(-0.93f, 0f, -0.35f)),
                Left = GunHold.Hand(new(0.004f, -0.040f, -0.200f), new(0.62f, 0.28f, -0.73f), new(0.12f, 0.95f, 0.25f), left: true),
                Magazine = GunHold.Hand(new(-0.012f, -0.130f, -0.040f), new(0.10f, 0.35f, -0.93f), new(1f, 0f, 0f), left: true),
            },
        },
        new GunModel
        {
            Kind = WeaponKind.Smg, Name = "makineli",
            Muzzle = new(-0.0076f, 0.003f, -0.255f), Port = new(0.014f, 0.020f, -0.060f), Kick = 0.30f, FlashSize = 1.3f, ShellSize = 0.8f, AimNear = -0.06f,
            Hold = new GunHold
            {
                Butt = new(-0.008f, -0.105f, 0.441f), Eye = new(-0.008f, 0.050f, 0.327f),
                Right = GunHold.Hand(new(0.003f, -0.052f, 0.102f), new(0.30f, -0.12f, -0.93f), new(-0.93f, 0f, -0.35f)),
                Left = GunHold.Hand(new(-0.006f, -0.024f, -0.045f), new(0.62f, 0.28f, -0.73f), new(0.12f, 0.95f, 0.25f), left: true),
                Magazine = GunHold.Hand(new(-0.020f, -0.155f, 0.090f), new(0.10f, 0.35f, -0.93f), new(1f, 0f, 0f), left: true),
            },
        },
        new GunModel
        {
            Kind = WeaponKind.Sniper, Name = "keskin", ShellDelay = 0.68f, Scoped = true,
            Muzzle = new(0f, 0.067f, -0.765f), Port = new(0.018f, 0.078f, -0.150f), Kick = 0.9f, FlashSize = 1.6f, ShellSize = 1.6f,
            Hold = new GunHold
            {
                Butt = new(0f, -0.007f, 0.384f), Eye = new(0f, 0.123f, 0.250f),
                Right = GunHold.Hand(new(0.008f, -0.018f, 0.098f), new(0.30f, -0.26f, -0.91f), new(-0.93f, 0f, -0.35f)),
                Left = GunHold.Hand(new(0.002f, 0.020f, -0.255f), new(0.62f, 0.28f, -0.73f), new(0.12f, 0.95f, 0.25f), left: true),
                Magazine = GunHold.Hand(new(-0.004f, -0.022f, -0.094f), new(0.30f, 0.20f, -0.93f), new(0.75f, 0.66f, 0f), left: true),
            },
        },
        // Tabanca ve bıçak dipçiksizdir: Butt, omuz çukurundan silaha uzanan boşluktur.
        new GunModel
        {
            Kind = WeaponKind.Pistol, Name = "tabanca",
            Muzzle = new(0f, 0.011f, -0.116f), Port = new(0.013f, 0.021f, -0.024f), Kick = 0.45f, FlashSize = 1.1f, ShellSize = 0.8f,
            Hold = new GunHold
            {
                Butt = new(0.110f, -0.130f, 0.480f), Eye = new(0f, 0.030f, 0.366f), Twist = 0.30f,
                Right = GunHold.Hand(new(0.005f, -0.051f, 0.100f), new(0.30f, -0.26f, -0.91f), new(-0.93f, 0f, -0.35f)),
                Left = GunHold.Hand(new(-0.030f, -0.070f, 0.095f), new(0.10f, -0.12f, -0.99f), new(1f, 0f, 0f), left: true),
                Magazine = GunHold.Hand(new(-0.014f, -0.125f, 0.116f), new(0.10f, 0.35f, -0.93f), new(1f, 0f, 0f), left: true),
            },
        },
        new GunModel
        {
            Kind = WeaponKind.Knife, Name = "bicak",
            Muzzle = new(0f, 0.140f, -0.075f), Port = Vector3.Zero, Kick = 0f,
            Hold = new GunHold
            {
                Butt = new(-0.060f, 0.240f, 0.300f), Eye = new(-0.100f, 0.400f, 0.300f), Twist = 0.30f,
                Right = GunHold.Hand(new(0.010f, -0.068f, 0.101f), new(0f, -0.44f, -0.90f), new(-1f, 0f, 0f)),
                Left = GunHold.Hand(new(-0.200f, 0.100f, 0.000f), new(0.30f, 0.80f, -0.50f), new(1f, 0f, 0f), left: true),
                Magazine = GunHold.Hand(new(-0.200f, 0.100f, 0.000f), new(0.30f, 0.80f, -0.50f), new(1f, 0f, 0f), left: true),
            },
        },
    }.Concat(HeavyModels.All).Concat(ArmoryModels.All.Concat(NativeModels.All).Concat(SmallModels.All).Where(gun => StandIns.Of(gun.Kind) == gun.Kind)).Append(Cutter.Models[0]).GroupBy(gun => gun.Kind).Select(same => same.Last()).OrderBy(gun => gun.Kind)];

    public static GunModel Of(WeaponKind kind) => All[(int)Arsenal.Of(kind).Kind];

    private const string Folder = "res://Varliklar/silah/";
    private const string Sleeve = "kol_kumas", Glove = "kol_eldiven", Lens = "cam", TubeLens = "cam_boru", Glass = "mercek", Far = "_uzak";

    /// <summary>Tek yüzeyli bir modelin dosyaları: ağı ve üç dokusu.</summary>
    private static string[] FilesOf(string name) => [$"{Folder}{name}.glb", $"{Folder}{name}_renk.jpg", $"{Folder}{name}_normal.jpg", $"{Folder}{name}_arm.jpg"];

    /// <summary>Oyunda seçilebilen silahlar ve bıçak biçimleri. Gizli silah hiçbir şey yüklemez; modeli, konuğun elinde görülürse o an kurulur.</summary>
    private static IEnumerable<GunModel> Shown => All.Where(gun => Arsenal.Shown(gun.Kind)).Concat(KnifeModels.All);

    /// <summary>Açılışta yüklenecek dosyalar; ayrı hafif dosyası olanın yalnız o sürümü.</summary>
    public static IEnumerable<string> Files =>
        Shown.Where(gun => !gun.Light).Select(gun => $"{Folder}{gun.Name}.glb").Distinct()
            .Concat(new[] { "karabina_ust", "karabina_alt", "makineli", "makineli_sarjor", "keskin", "keskin_durbun", "tabanca", "bicak", "tufek", "pompali", "agir" }.SelectMany(name => new[] { "renk", "normal", "arm" }, (name, end) => $"{Folder}{name}_{end}.jpg"))
            .Concat(new[] { "mavi_renk", "kirmizi_renk", "normal", "arm" }.SelectMany(end => new[] { Sleeve, Glove }, (end, name) => $"{Folder}{name}_{end}.jpg"))
            .Concat(Shown.Where(gun => gun.Light).SelectMany(gun => FilesOf(gun.Name + Far)))
            .Concat(GunSkins.Files);

    /// <summary>Açık silahların uzak modellerini, desen ölçülerini ve eldeki malzemelerini açılışta kurar; maçta ele alınınca diskten bir şey okunmaz.</summary>
    public static void Load()
    {
        foreach (GunModel gun in Shown)
        {
            _ = gun.Study();
            if (gun.Light) continue;
            Node3D scene = gun.Open(gun.Name);
            Dress(scene, Team.Blue);
            _ = new GunRig(scene);
            scene.Free();
        }
    }

    // ---------------------------------------------------------------- Birinci şahıs

    private bool _asked;

    /// <summary>Ağır dosyaları arka planda ister; hepsi yüklendiyse true döner, hiç beklemez.</summary>
    public bool Fetch()
    {
        if (!Light) return true;
        if (!_asked) foreach (string file in FilesOf(Name)) ResourceLoader.LoadThreadedRequest(file);
        _asked = true;
        return FilesOf(Name).All(file => ResourceLoader.LoadThreadedGetStatus(file) == ResourceLoader.ThreadLoadStatus.Loaded);
    }

    /// <summary>Kaldırılan silahın dokularını bellekten bırakır.</summary>
    public void Release()
    {
        if (!Light || !Held.Remove(Name, out Material? made)) return;
        Strip();
        Texture2D[] images = made is StandardMaterial3D look ? [look.AlbedoTexture, look.NormalTexture, look.RoughnessTexture]
            : [.. new[] { "color_map", "normal_map", "pack_map" }.Select(map => ((ShaderMaterial)made).GetShaderParameter(map).As<Texture2D>())];
        made.Dispose();
        foreach (Texture2D image in images) image.Dispose(); // C# sarmalayıcısı toplanana kadar bellekte kalmasın.
    }

    /// <summary>Kollarıyla birlikte silah.</summary>
    public Node3D Create(Team team)
    {
        Resource[] ready = _asked ? [.. FilesOf(Name).Select(file => ResourceLoader.LoadThreadedGet(file))] : []; // Malzemeler kurulana kadar bellekte kalır.
        _asked = false;
        Node3D scene = Open(Name);
        scene.Name = Kind.ToString();
        foreach (MeshInstance3D part in Parts(scene)) part.ExtraCullMargin = 4f; // Çizim açısı kameradan farklı olduğu için kenarda yanlışlıkla elenmesin.
        Dress(scene, team);
        System.GC.KeepAlive(ready);
        return scene;
    }

    /// <summary>Yüzeylere malzemelerini verir; kol kumaşı ve eldiven takımın rengindedir.</summary>
    public static void Dress(Node3D scene, Team team)
    {
        foreach (MeshInstance3D part in Parts(scene)) Dress(part, team);
    }

    public static void Dress(MeshInstance3D part, Team team)
    {
        for (int i = 0; i < part.Mesh.GetSurfaceCount(); i++)
            part.SetSurfaceOverrideMaterial(i, Near(part.Mesh.SurfaceGetMaterial(i).ResourceName, team));
    }

    private static readonly Dictionary<string, PackedScene> Scenes = [];

    /// <summary>Dosyadaki sahne. Tek dosyalı silahınki bellekte kalır: ele alınınca beklemeden kurulur. Ağır ve uzak dosyalar kullanılıp bırakılır.</summary>
    private Node3D Open(string name)
    {
        if (Kind == WeaponKind.Cutter) return Cutter.Build(GunModel.Of(WeaponKind.Knife).Open("bicak"), this); // Kolları bıçağınkidir.
        if (!Scenes.TryGetValue(name, out PackedScene? file)) file = GD.Load<PackedScene>($"{Folder}{name}.glb");
        if (!Light) Scenes[name] = file;
        return file.Instantiate<Node3D>();
    }

    private static IEnumerable<MeshInstance3D> Parts(Node scene) => scene.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>();

    // ---------------------------------------------------------------- Diğer askerlerin elindeki silah

    private static readonly Dictionary<string, (ArrayMesh Body, ArrayMesh Magazine)> Props = [];
    private (ArrayMesh Body, ArrayMesh Magazine)? _prop;

    /// <summary>Kolsuz silahın gövdesi ve şarjörü; ilk istendiğinde bir kez kurulur, bütün askerler ve aynı dosyayı kullanan silahlar paylaşır.</summary>
    public ArrayMesh Body => Prop.Body;
    public ArrayMesh Magazine => Prop.Magazine;
    private (ArrayMesh Body, ArrayMesh Magazine) Prop => _prop ??= Props.TryGetValue(Name, out var ready) ? ready : Props[Name] = BuildProp();
    /// <summary>Bellekteki uzak model sayısı.</summary>
    public static int PropCount => Props.Count;

    public Vector3 PropMuzzle => Leaning * (Seat + Muzzle);
    private Transform3D Leaning => Lean == 0f ? Transform3D.Identity : new Transform3D(Basis.Identity, Hold.Right.Wrist) * new Transform3D(new Basis(Vector3.Right, -Lean), Vector3.Zero) * new Transform3D(Basis.Identity, -Hold.Right.Wrist);
    public Vector3 PropPort => Seat + Port;

    private (ArrayMesh Body, ArrayMesh Magazine) BuildProp()
    {
        Node3D scene = Open(Light ? Name + Far : Name);
        if (!Light)
        {
            var rig = new GunRig(scene);
            rig.Mix("Idle", 0f);
            rig.Apply();
        }
        Dictionary<string, SurfaceTool> fixedParts = [], loose = [];
        foreach (MeshInstance3D part in Parts(scene))
        {
            if (part.Skin is not null || part.Name == "yedek") continue;
            Transform3D place = Leaning * new Transform3D(Basis.Identity, Seat) * (part.Name == "govde" ? Transform3D.Identity : part.Transform);
            Dictionary<string, SurfaceTool> group = part.Name == "sarjor" || part.Name.ToString().StartsWith("mermiler") ? loose : fixedParts;
            for (int i = 0; i < part.Mesh.GetSurfaceCount(); i++)
            {
                string surface = part.Mesh.SurfaceGetMaterial(i).ResourceName;
                if (!group.TryGetValue(surface, out SurfaceTool? tool)) (group[surface] = tool = new SurfaceTool()).Begin(Mesh.PrimitiveType.Triangles);
                tool.AppendFrom(part.Mesh, i, place);
            }
        }
        scene.Free();
        return (Finish(fixedParts), Finish(loose));

        static ArrayMesh Finish(Dictionary<string, SurfaceTool> parts)
        {
            if (parts.Count == 0) return new ArrayMesh(); // Bıçağın şarjörü yok.
            var mesh = new ImporterMesh();
            foreach ((string surface, SurfaceTool tool) in parts)
                mesh.AddSurface(Mesh.PrimitiveType.Triangles, tool.CommitToArrays(), material: Build(surface == Lens ? Glass : surface));
            mesh.GenerateLods(60f, 25f, []); // Uzaktaki askerlerin silahı daha az üçgenle çizilir.
            return mesh.GetMesh();
        }
    }

    // ---------------------------------------------------------------- Namlu alevi

    private static ImageTexture? _spark;

    /// <summary>Önden ve yandan görünen yıldız biçimli alev; ateş edince kısa süre açılır.</summary>
    public static MeshInstance3D CreateFlash(bool near)
    {
        if (_spark is null)
        {
            const int size = 64;
            var image = Image.CreateEmpty(size, size, true, Image.Format.Rgba8);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f) / (size / 2f);
                float star = 0.55f + 0.45f * Mathf.Abs(Mathf.Cos(p.Angle() * 2.5f));
                image.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp(1f - p.Length() / star, 0f, 1f), 1.4f)));
            }
            image.GenerateMipmaps();
            _spark = ImageTexture.CreateFromImage(image);
        }
        var material = new StandardMaterial3D
        {
            AlbedoColor = near ? new Color(1f, 0.72f, 0.34f) : new Color(3.4f, 2.1f, 0.9f), AlbedoTexture = _spark,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        if (near) Held["alev"] = Near(material);
        float scale = near ? 1f : 1.35f;
        var flash = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One * 0.20f * scale, Material = material }, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        flash.AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(0.26f, 0.09f) * scale, Material = material }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            RotationDegrees = new Vector3(0f, 90f, 0f), Position = new Vector3(0f, 0f, -0.09f * scale),
        });
        return flash;
    }

    // ---------------------------------------------------------------- Malzemeler

    private static readonly Dictionary<string, Material> Held = [];
    private static float _fov = 50f;

    /// <summary>Elde görünen yüzeyin malzemesi: duvara girmez ve kendi görüş açısıyla çizilir.</summary>
    private static Material Near(string surface, Team team)
    {
        string look = surface is not (Sleeve or Glove) ? "" : team == Team.Blue ? "_mavi" : "_kirmizi", key = surface + look;
        if (Held.TryGetValue(key, out Material? made)) return made;
        if (surface is Lens or TubeLens) return Held[key] = LensOf(surface == TubeLens);
        StandardMaterial3D plain = Build(surface, look);
        return Held[key] = System.Array.Find(All, gun => gun.Name == surface)?.Tube is { } tube ? Hollow(plain, tube) : Near(plain);
    }

    private static readonly Shader TubeShader = new() { Code = TubeCode }, LensShader = new() { Code = LensCode }; // Bir kez hazırlanır, silahlar ortak kullanır.

    /// <summary>Aynı görünüş, ama dürbün borusunun camından bakınca arkada kalan yerleri çizilmez.</summary>
    private static ShaderMaterial Hollow(StandardMaterial3D plain, Vector4 tube)
    {
        var open = new ShaderMaterial { Shader = TubeShader };
        foreach ((string name, Variant value) in new (string, Variant)[] { ("color_map", plain.AlbedoTexture), ("normal_map", plain.NormalTexture), ("pack_map", plain.RoughnessTexture), ("tube", tube), ("fov", _fov) })
            open.SetShaderParameter(name, value);
        return open;
    }

    private static ShaderMaterial LensOf(bool tube)
    {
        var lens = new ShaderMaterial { Shader = LensShader };
        lens.SetShaderParameter("tube", tube ? 1f : 0f);
        lens.SetShaderParameter("fov", _fov);
        return lens;
    }

    /// <summary>Yüzeyin adıyla başlayan dokulardan malzeme.</summary>
    public static StandardMaterial3D Build(string surface, string look = "")
    {
        if (Cutter.Paint(surface) is { } paint) return paint;
        if (surface == Glass) return new StandardMaterial3D { AlbedoColor = new Color(0.17f, 0.22f, 0.32f), Metallic = 1f, Roughness = 0.12f };
        Texture2D Load(string end) => GD.Load<Texture2D>($"{Folder}{surface}{end}.jpg");
        Texture2D pack = Load("_arm");
        return new StandardMaterial3D
        {
            AlbedoColor = surface == Glove ? new Color(0.6f, 0.6f, 0.6f) : Colors.White, // Eldiven güneşin altında da siyah durur.
            AlbedoTexture = Load(look + "_renk"), NormalEnabled = true, NormalTexture = Load("_normal"),
            Metallic = 1f, MetallicTexture = pack, MetallicTextureChannel = BaseMaterial3D.TextureChannel.Blue,
            MetallicSpecular = look.Length > 0 ? 0.2f : 0.5f, // Kumaş ve deri güneşte grileşmez.
            RoughnessTexture = pack, RoughnessTextureChannel = BaseMaterial3D.TextureChannel.Green,
            AOEnabled = true, AOTexture = pack, AOTextureChannel = BaseMaterial3D.TextureChannel.Red,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
            CullMode = look.Length > 0 ? BaseMaterial3D.CullModeEnum.Disabled : BaseMaterial3D.CullModeEnum.Back, // Kolun açık ucundan içi boş görünmesin.
        };
    }

    /// <summary>Elde tutulan başka bir eşyanın malzemesini de silahın görüş açısıyla çizdirir.</summary>
    public static StandardMaterial3D Near(string key, StandardMaterial3D material)
    {
        Held[key] = Near(material);
        return material;
    }

    private static StandardMaterial3D Near(StandardMaterial3D material)
    {
        material.UseZClipScale = true;
        material.ZClipScale = 0.25f;
        material.UseFovOverride = true;
        material.FovOverride = _fov;
        return material;
    }

    /// <summary>Eldeki silahın çizildiği görüş açısı.</summary>
    public static float Fov
    {
        get => _fov;
        set
        {
            if (Mathf.IsEqualApprox(value, _fov)) return;
            _fov = value;
            foreach (Material material in Held.Values)
                if (material is StandardMaterial3D solid) solid.FovOverride = value;
                else ((ShaderMaterial)material).SetShaderParameter("fov", value);
        }
    }

    // Eldeki silahın kendi görüş açısı; spot ve eye: yüzeyin ve gözün parça uzayındaki yeri.
    private const string HeldCode = """

        uniform float fov = 50.0;
        varying vec3 spot;
        varying vec3 eye;
        void vertex() {
            float f = sign(PROJECTION_MATRIX[1][1]) / tan(fov * PI / 360.0);
            float aspect = PROJECTION_MATRIX[1][1] / PROJECTION_MATRIX[0][0];
            PROJECTION_MATRIX[0][0] = f / aspect;
            PROJECTION_MATRIX[1][1] = f;
            Z_CLIP_SCALE = 0.25;
            spot = VERTEX;
            eye = (inverse(MODEL_MATRIX) * vec4(INV_VIEW_MATRIX[3].xyz, 1.0)).xyz;
        }
        """;

    private const string TubeCode = """
        shader_type spatial;
        uniform sampler2D color_map : source_color, filter_linear_mipmap_anisotropic;
        uniform sampler2D normal_map : hint_normal, filter_linear_mipmap_anisotropic;
        uniform sampler2D pack_map : filter_linear_mipmap_anisotropic;
        uniform vec4 tube;
        """ + HeldCode + """

        void fragment() {
            vec3 ray = spot - eye;
            float share = (tube.z - eye.z) / ray.z;
            if (share > 0.0 && share < 1.0 && distance(eye.xy + ray.xy * share, tube.xy) < tube.w) discard;
            vec3 pack = texture(pack_map, UV).rgb;
            ALBEDO = texture(color_map, UV).rgb;
            NORMAL_MAP = texture(normal_map, UV).rgb;
            AO = pack.r;
            ROUGHNESS = pack.g;
            METALLIC = pack.b;
        }
        """;

    // Kırmızı nokta cama çizilmiş gibi değil, gerçek nişangâhtaki gibi sonsuzda durur: silah sallansa da namlunun baktığı yeri gösterir.
    // Boru biçimli dürbünün (tube) içi boştur: arkadan düz bakınca saydam, yandan bakınca koyu camdır.
    private const string LensCode = """
        shader_type spatial;
        render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
        uniform float tube = 0.0;
        """ + HeldCode + """

        void fragment() {
            vec3 ray = spot - eye;
            float r = length(ray.xy / ray.z);
            float w = max(fwidth(r), 0.00005);
            float dot_mark = 1.0 - smoothstep(0.0015 - w, 0.0015 + w, r);
            float ring = 1.0 - smoothstep(0.0007 - w, 0.0007 + w, abs(r - 0.0110));
            float mark = clamp(max(dot_mark, ring), 0.0, 1.0);
            float side = tube * smoothstep(0.16, 0.45, r);
            ALBEDO = mix(mix(vec3(0.05, 0.09, 0.11), vec3(0.008, 0.011, 0.016), side), vec3(3.2, 0.16, 0.07), mark);
            ALPHA = max(mark, mix(0.05, 1.0, side));
        }
        """;
}
