using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Askerin elini silaha oturtan ölçüler. Silah uzayında ileri -Z, yukarı +Y'dir.</summary>
public readonly record struct Grip(Vector3 Wrist, Vector3 Fingers, Vector3 Thumb)
{
    /// <summary>Bileğin silah uzayındaki yeri; ilk ekseni parmaklara, ikincisi avuç içine bakar.</summary>
    public Transform3D Frame => new(Rig.Frame(Fingers, Thumb), Wrist);
}

/// <summary>
/// Askerlerin (üçüncü şahıs) bir silahı tuttuğu yerler; her silahınki GunModel içindedir.
/// Ölçüler metre, askerin elindeki silahın uzayındadır: ileri -Z, yukarı +Y, sağ +X.
/// </summary>
public sealed class GunHold
{
    /// <summary>Dipçik tabanının omuz çukuruna dayanan noktası (dipçiksiz silahta arkasındaki boşluk).</summary>
    public required Vector3 Butt { get; init; }
    /// <summary>Nişan alırken sağ gözün geldiği nokta: nişangâhın ekseninde, dipçiğin üstünde.</summary>
    public required Vector3 Eye { get; init; }
    /// <summary>Kabzadaki sağ el, el kundağındaki sol el ve şarjör değişirken takılı şarjörü kavrayan sol el.</summary>
    public required Grip Right { get; init; }
    public required Grip Left { get; init; }
    public required Grip Magazine { get; init; }
    /// <summary>Silah eldeyken gövdenin yana dönüşü (radyan): sol omuz önde.</summary>
    public float Twist { get; init; } = 0.52f;

    /// <summary>Baş parmakların uzandığı yönler: sağda kabzanın, solda kundağın yanı boyunca.</summary>
    public static readonly Vector3 RightThumb = new(-0.22f, -0.12f, -0.97f), LeftThumb = new(0.05f, 0.42f, -0.90f);

    /// <summary>Bilekten avucun yüzeye değdiği yere: parmaklar boyunca, avuç içine doğru ve küçük parmak yanına (asker elinin ölçüsü, silaha bağlı değildir).</summary>
    private const float PalmReach = 0.069f, PalmDepth = 0.022f, PalmSide = 0.0265f;

    /// <summary>Avucun yüzeye değdiği noktadan ve parmaklarla avuç içinin baktığı yönlerden bileğin yerini bulur.</summary>
    public static Grip Hand(Vector3 palm, Vector3 fingers, Vector3 facing, bool left = false)
    {
        fingers = fingers.Normalized();
        facing = (facing - fingers * facing.Dot(fingers)).Normalized();
        return new Grip(palm - Rig.Frame(fingers, facing) * new Vector3(PalmReach, PalmDepth, left ? -PalmSide : PalmSide), fingers, facing);
    }
}

/// <summary>Bir kez yüklenip paylaşılan asker, silah ve hareket parçaları.</summary>
public static class Assets
{
    private const string Folder = "res://Varliklar/asker/";
    private static PackedScene? _soldier;
    private static readonly OrmMaterial3D?[,] Materials = new OrmMaterial3D?[2, Looks];

    /// <summary>Takım başına kıyafet sayısı: aynı ağ, ayrı renk dokusu.</summary>
    public const int Looks = 2;

    /// <summary>Açılışta arka planda yüklenecek dosyalar.</summary>
    public static IEnumerable<string> Files
    {
        get
        {
            foreach (string name in new[] { "asker.glb", "mavi_renk.jpg", "mavi2_renk.jpg", "kirmizi_renk.jpg", "kirmizi2_renk.jpg", "asker_normal.jpg", "asker_orm.jpg" })
                yield return Folder + name;
            foreach (string file in CharacterModels.Files) yield return file;
            foreach (string file in GunModel.Files) yield return file;
            foreach (string file in GrenadeModels.Files) yield return file;
            foreach (string file in Sounds.Files) yield return file;
            yield return "res://Varliklar/gok/gok.hdr";
            foreach (string name in new[] { "baslik", "menu", "lobi", "sonuc", "kart_bot", "kart_oda", "ayarlar", "asker", "garaj", "harita", "nisangah_aydinlik", "nisangah_golge" }) yield return $"res://Varliklar/ekran/{name}.webp";
        }
    }

    public static void Load()
    {
        if (Moves.Loaded) return;
        Node body = CreateSoldier(Team.Blue, out Skeleton3D skeleton);
        Moves.Load(new Rig(skeleton));
        body.Free();
        StandIns.Keep();
        foreach (GunModel gun in GunModel.All.Concat(KnifeModels.All)) gun.BuildProp();
        // Maç ortasında takım değiştiren askerin kıyafeti diskten yüklenmesin.
        foreach (Team team in new[] { Team.Blue, Team.Red })
            for (int look = 0; look < Looks; look++) Uniform(team, look);
        CharacterModels.Load();
    }

    private static Skeleton3D SkeletonOf(Node scene) => scene.FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>().First();

    /// <summary>ÇERİ'nin iskeleti ve gövdesi.</summary>
    public static Node3D CreateSoldier(Team team, out Skeleton3D skeleton, int look = 0) => CreateSoldier(team, CharacterKind.Ceri, out skeleton, look);

    /// <summary>Askerin iskeleti ve gövdesi: iki takımda da aynı ağ, tek malzeme. Modeli olmayan karakterin yerine ÇERİ gelir. variant: ÇERİ'nin kaçıncı kıyafeti.</summary>
    public static Node3D CreateSoldier(Team team, CharacterKind kind, out Skeleton3D skeleton, int variant)
    {
        _soldier ??= GD.Load<PackedScene>(Folder + "asker.glb");
        var body = _soldier.Instantiate<Node3D>();
        skeleton = SkeletonOf(body);
        MeshInstance3D shape = skeleton.GetChildren().OfType<MeshInstance3D>().First();
        if (!CharacterModels.Dress(shape, team, kind)) shape.MaterialOverride = Uniform(team, variant);
        return body;
    }

    /// <summary>Aynı kıyafeti giyen askerler tek malzemeyi paylaşır.</summary>
    private static OrmMaterial3D Uniform(Team team, int look)
    {
        if (Materials[(int)team, look] is { } ready) return ready;
        string name = team == Team.Blue ? "mavi" : "kirmizi";
        var color = GD.Load<Texture2D>($"{Folder}{name}{(look == 0 ? "" : $"{look + 1}")}_renk.jpg");
        return Materials[(int)team, look] = new OrmMaterial3D
        {
            AlbedoTexture = color,
            OrmTexture = GD.Load<Texture2D>(Folder + "asker_orm.jpg"),
            NormalEnabled = true, NormalTexture = GD.Load<Texture2D>(Folder + "asker_normal.jpg"),
            CullMode = BaseMaterial3D.CullModeEnum.Disabled, // Yaka, kayış ve cep kapakları tek katlıdır.
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
            // Gölgede takım rengi kararmasın: kıyafet kendi dokusunun rengini çok az yansıtır. Duvar arkasından görünmez.
            EmissionEnabled = true, EmissionTexture = color, EmissionOperator = BaseMaterial3D.EmissionOperatorEnum.Multiply,
            Emission = Colors.White, EmissionEnergyMultiplier = ShadeLift,
        };
    }

    /// <summary>Kıyafetin gölgede eklediği ışık (dokunun rengine oranı).</summary>
    private const float ShadeLift = 0.16f;

    /// <summary>Dinlenme pozunda parmakların ve avuç içinin baktığı yönler.</summary>
    public static (Vector3 Fingers, Vector3 Palm) HandAxes(Rig rig, string side)
    {
        Vector3 fingers = Vector3.Zero;
        for (int f = 1; f <= 4; f++) fingers += (rig.GlobalRest(rig.Bone($"{side} Finger{f}2")).Origin - rig.GlobalRest(rig.Bone($"{side} Finger{f}")).Origin).Normalized();
        fingers = fingers.Normalized();
        Vector3 across = rig.GlobalRest(rig.Bone($"{side} Finger1")).Origin - rig.GlobalRest(rig.Bone($"{side} Finger4")).Origin;
        Vector3 palm = side == "L" ? fingers.Cross(across) : across.Cross(fingers);
        return (fingers, palm.Normalized());
    }
}
