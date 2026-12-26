using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace KasabaCephesi;

/// <summary>Bir hareket kaydının önceden örneklenmiş hâli: her karede her kemiğin yerel dönüşü.</summary>
public sealed class Clip
{
    private const int Frames = 40;

    public readonly Quaternion[][] Rotations = new Quaternion[Frames][];
    public readonly Vector3[] Root = new Vector3[Frames];

    /// <summary>Bir adım döngüsünde alınan yol (m). Kayıt yerinde oynar; oyun, asker bu kadar ilerledikçe bir döngü oynatır ve ayak kaymaz.</summary>
    public float Stride { get; }
    /// <summary>Kaydın doğal hızı (m/sn).</summary>
    public float Speed => Stride / Length;
    public float Length { get; }

    /// <param name="height">Askerin kalçasının, kaydı yapılan iskeletinkine oranı: adımlar bacak boyuna uyar.</param>
    public Clip(Animation animation, Rig rig, float height)
    {
        Length = (float)animation.Length;
        var bones = new List<(int Track, int Bone)>();
        int rootTrack = -1;
        for (int t = 0; t < animation.GetTrackCount(); t++)
        {
            string name = animation.TrackGetPath(t).GetConcatenatedSubNames();
            int bone = rig.Skeleton.FindBone(name);
            if (bone < 0) continue;
            if (animation.TrackGetType(t) == Animation.TrackType.Rotation3D) bones.Add((t, bone));
            else if (animation.TrackGetType(t) == Animation.TrackType.Position3D && bone == 0) rootTrack = t;
        }

        Vector3 Place(double time) => animation.PositionTrackInterpolate(rootTrack, time) * height;
        Vector3 travel = (Place(animation.Length) - Place(0)) with { Y = 0f };
        var raw = new (Quaternion[] Rotation, Vector3 Root)[Frames];
        for (int f = 0; f < Frames; f++)
        {
            double time = animation.Length * f / Frames;
            var pose = new Quaternion[rig.Local.Length];
            for (int b = 0; b < pose.Length; b++) pose[b] = rig.Rest(b).Basis.GetRotationQuaternion().Normalized();
            foreach ((int track, int bone) in bones) pose[bone] = animation.RotationTrackInterpolate(track, time).Normalized();
            raw[f] = (pose, Place(time) - travel * f / Frames);
        }

        // Ortalama yer sıfırlanır; bütün hareketler sol ayağın en önde olduğu anda başlar ki karışınca uyuşsunlar.
        Vector3 mean = Vector3.Zero;
        foreach (var (_, root) in raw) mean += root / Frames;
        int left = rig.Bone("L Toe0"), right = rig.Bone("R Toe0"), start = 0;
        var foot = new Vector3[Frames];
        var other = new Vector3[Frames];
        for (int f = 0; f < Frames; f++)
        {
            for (int b = 0; b < rig.Local.Length; b++) rig.Local[b] = new Transform3D(new Basis(raw[f].Rotation[b]), rig.Rest(b).Origin);
            rig.Local[0].Origin = new Vector3(raw[f].Root.X - mean.X, raw[f].Root.Y, raw[f].Root.Z - mean.Z);
            rig.Begin();
            foot[f] = rig.Global(left).Origin;
            other[f] = rig.Global(right).Origin;
            if (foot[f].Z - other[f].Z > foot[start].Z - other[start].Z) start = f;
        }
        // Gerçek adım boyu, ayağın yere bastığı karelerdeki geri gidişinden bulunur (kalçanın yolu biraz uzundur, ayak kaydırır).
        float ground = foot.Concat(other).Min(p => p.Y), floor = ground + 0.015f, sink = ground - rig.GlobalRest(left).Origin.Y;
        float[] steps = [.. Enumerable.Range(0, Frames).Where(f => foot[f].Y < floor && foot[(f + 1) % Frames].Y < floor).Select(f => (foot[f].Z - foot[(f + 1) % Frames].Z) * Frames).Where(d => d > travel.Length() * 0.5f).Order()];
        Stride = steps.Length > 0 ? steps[steps.Length / 2] : 0f;
        for (int f = 0; f < Frames; f++)
        {
            (Quaternion[] rotation, Vector3 root) = raw[(f + start) % Frames];
            Rotations[f] = rotation;
            Root[f] = new Vector3(root.X - mean.X, root.Y - sink, root.Z - mean.Z); // En alçak adımda taban yere değer.
        }
    }

    public Quaternion Sample(int bone, float phase)
    {
        float at = Mathf.PosMod(phase, 1f) * Frames;
        int a = (int)at % Frames;
        return Rotations[a][bone].Slerp(Rotations[(a + 1) % Frames][bone], at - Mathf.Floor(at));
    }

    public Vector3 SampleRoot(float phase)
    {
        float at = Mathf.PosMod(phase, 1f) * Frames;
        int a = (int)at % Frames;
        return Root[a].Lerp(Root[(a + 1) % Frames], at - Mathf.Floor(at));
    }
}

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

    /// <summary>Baş parmakların uzandığı yönler: sağda kabzanın, solda kundağın yanı boyunca.</summary>
    public static readonly Vector3 RightThumb = new(-0.22f, -0.12f, -0.97f), LeftThumb = new(0.05f, 0.42f, -0.90f);

    /// <summary>Avucun yüzeye değdiği yer ile bilek arasındaki uzaklıklar (asker elinin ölçüsü, silaha bağlı değildir).</summary>
    private const float PalmReach = 0.097f, PalmDepth = 0.034f;

    /// <summary>Avucun yüzeye değdiği noktadan ve parmaklarla avuç içinin baktığı yönlerden bileğin yerini bulur.</summary>
    public static Grip Hand(Vector3 palm, Vector3 fingers, Vector3 facing)
    {
        fingers = fingers.Normalized();
        facing = (facing - fingers * facing.Dot(fingers)).Normalized();
        return new Grip(palm - fingers * PalmReach - facing * PalmDepth, fingers, facing);
    }
}

/// <summary>Bir kez yüklenip paylaşılan asker, silah ve hareket parçaları.</summary>
public static class Assets
{
    private static readonly PackedScene?[] Soldiers = new PackedScene?[2];
    private static readonly OrmMaterial3D?[] Materials = new OrmMaterial3D?[2];

    public static Clip Idle { get; private set; } = null!;
    public static Clip Walk { get; private set; } = null!;
    public static Clip Run { get; private set; } = null!;
    public static Clip Sprint { get; private set; } = null!;

    /// <summary>Açılışta arka planda yüklenecek dosyalar.</summary>
    public static IEnumerable<string> Files
    {
        get
        {
            foreach (string name in new[] { "barrel_03", "concrete_road_barrier", "old_tyre", "ammo_box" })
                yield return $"res://Varliklar/model/{name}/{name}.gltf";
            foreach (string name in new[] { "mavi.glb", "kirmizi.glb", "mavi_renk.jpg", "kirmizi_renk.jpg", "asker_normal.jpg", "asker_orm.jpg",
                "m_idle_breathe_01.fbx", "m_walk_neutral.fbx", "m_run_neutral.fbx", "m_run_fast_01.fbx" })
                yield return $"res://Varliklar/asker/{name}";
            foreach (string file in GunModel.Files) yield return file;
            foreach (string file in Sounds.Files) yield return file;
            yield return "res://Varliklar/gok/gok.hdr";
            foreach (string name in new[] { "baslik", "menu", "lobi", "sonuc", "kart_bot", "kart_oda", "ayarlar", "asker", "garaj", "harita" }) yield return $"res://Varliklar/ekran/{name}.webp";
        }
    }

    public static void Load()
    {
        if (Idle is not null) return;
        Node body = CreateSoldier(Team.Blue, out Skeleton3D skeleton);
        var rig = new Rig(skeleton);
        Clip Read(string name)
        {
            Node scene = GD.Load<PackedScene>($"res://Varliklar/asker/{name}.fbx").Instantiate();
            var player = scene.GetNode<AnimationPlayer>("AnimationPlayer");
            float height = rig.Rest(0).Origin.Y / SkeletonOf(scene).GetBoneRest(0).Origin.Y;
            var clip = new Clip(player.GetAnimation(player.GetAnimationList()[0]), rig, height);
            scene.Free();
            return clip;
        }
        Idle = Read("m_idle_breathe_01");
        Walk = Read("m_walk_neutral");
        Run = Read("m_run_neutral");
        Sprint = Read("m_run_fast_01");
        body.Free();
        foreach (GunModel gun in GunModel.All) gun.BuildProp();
    }

    private static Skeleton3D SkeletonOf(Node scene) => scene.FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>().First();

    /// <summary>Askerin iskeleti ve gövdesi: tek ağ, tek malzeme.</summary>
    public static Node3D CreateSoldier(Team team, out Skeleton3D skeleton)
    {
        string name = team == Team.Blue ? "mavi" : "kirmizi";
        PackedScene scene = Soldiers[(int)team] ??= GD.Load<PackedScene>($"res://Varliklar/asker/{name}.glb");
        var body = scene.Instantiate<Node3D>();
        skeleton = SkeletonOf(body);
        skeleton.GetChildren().OfType<MeshInstance3D>().First().MaterialOverride = Materials[(int)team] ??= new OrmMaterial3D
        {
            AlbedoTexture = GD.Load<Texture2D>($"res://Varliklar/asker/{name}_renk.jpg"),
            OrmTexture = GD.Load<Texture2D>("res://Varliklar/asker/asker_orm.jpg"),
            NormalEnabled = true, NormalTexture = GD.Load<Texture2D>("res://Varliklar/asker/asker_normal.jpg"),
            CullMode = BaseMaterial3D.CullModeEnum.Disabled, // Yaka, kayış ve cep kapakları tek katlıdır.
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
        };
        return body;
    }

    /// <summary>Dinlenme pozunda parmakların ve avuç içinin baktığı yönler.</summary>
    public static (Vector3 Fingers, Vector3 Palm) HandAxes(Rig rig, string side)
    {
        Vector3 hand = rig.GlobalRest(rig.Bone($"{side} Hand")).Origin;
        Vector3 fingers = (rig.GlobalRest(rig.Bone($"{side} Finger2")).Origin - hand).Normalized();
        Vector3 across = rig.GlobalRest(rig.Bone($"{side} Finger1")).Origin - rig.GlobalRest(rig.Bone($"{side} Finger4")).Origin;
        Vector3 palm = side == "L" ? fingers.Cross(across) : across.Cross(fingers);
        return (fingers, palm.Normalized());
    }
}
