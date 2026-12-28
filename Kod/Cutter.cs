using System;
using Godot;

namespace Estergon;

/// <summary>
/// BARLAS'ın ışın keskisi: metal kesen bir atölye aletinin ağzından çıkan, birbirini çaprazlayan iki yassı kor şerit. Bıçağın yerine yalnız E ya da T
/// sürerken çıkar; bıçak kınında durur, etki bitince yerine döner. Sayıları SkillTable'dadır, savuruşunun kuralları bıçağınkidir (Knife).
/// Ayrı dosyası yoktur: aleti burada kurulur, kolları bıçağınkidir.
/// </summary>
public static class Cutter
{
    /// <summary>TAM GÜÇ'teki uzun şeritli hâli (silahın Look baytı).</summary>
    public const byte Long = 1;

    public static readonly WeaponSpec Spec = new()
    {
        Kind = WeaponKind.Cutter, Class = GunClass.Knife, Name = Names.Keski, Melee = true, Voice = WeaponKind.Knife,
        MagazineSize = 0, StartReserve = 0, ReloadTime = 1f, DrawTime = SkillTable.Keski.Draw,
        FireInterval = SkillTable.CutterKills ? SkillTable.Keski.Every : SkillTable.CutterWeakRest,
        NearDamage = SkillTable.CutterKills ? SkillTable.Keski.Damage : SkillTable.CutterWeakDamage,
        FarDamage = SkillTable.CutterKills ? SkillTable.Keski.Damage : SkillTable.CutterWeakDamage,
        FalloffStart = SkillTable.Keski.Reach, FalloffEnd = SkillTable.Keski.Reach + 1f, HeadMultiplier = 1f, // Nereye ve hangi yandan vurduğu fark etmez.
        AimTime = 0.15f, AimZoom = 1f, Mobility = 1.1f, Sound = (0.85f, 0f),
    };

    // ---------------------------------------------------------------- Görünüşü

    /// <summary>Sapın doğrultusu (bıçağınkiyle aynı, el ona göre sarar), şeridin sırtına bakan yön; ikisi de gövdenin uzayında.</summary>
    private static readonly Vector3 Along = new Vector3(0f, 0.90f, -0.44f).Normalized(), Back = Vector3.Right.Cross(Along);
    private const float Middle = -0.004f, Wide = 0.050f, Root = 0.070f, Slant = 0.075f;

    /// <summary>Askerin elinde bu kadar öne yatar (radyan): uzun şerit başının üstüne dikilmesin.</summary>
    private const float Leaning = 0.45f;
    private static readonly Basis Tilt = new(Vector3.Right, -Leaning);

    /// <summary>Kısa ve uzun hâli.</summary>
    public static readonly GunModel[] Models = [Shaped("keski", 0.50f), Shaped("keski_uzun", 0.72f)];

    public static GunModel ModelOf(byte look) => Models[look == Long ? 1 : 0];

    private static GunModel Shaped(string name, float length)
    {
        Grip hand = GunHold.Hand(new(0.010f, -0.068f, 0.101f), new(0f, -0.44f, -0.90f), new(-1f, 0f, 0f)), left = GunHold.Hand(new(-0.200f, 0.100f, 0f), new(0.30f, 0.80f, -0.50f), Vector3.Right, left: true);
        return new GunModel
        {
            Kind = WeaponKind.Cutter, Name = name, Muzzle = Along * length + Back * (Middle - Wide * 0.4f), Port = Vector3.Zero, Kick = 0f, Lean = Leaning,
            Hold = new GunHold
            {
                Butt = new(-0.060f, 0.240f, 0.300f), Eye = new(-0.100f, 0.400f, 0.300f), Twist = 0.30f,
                Right = new Grip(hand.Wrist, Tilt * hand.Fingers, Tilt * hand.Thumb), Left = left, Magazine = left,
            },
        };
    }

    /// <summary>Bıçağın sahnesinde bıçağın yerine aleti koyar; kollar ve hareket kayıtları olduğu gibi kalır.</summary>
    public static Node3D Build(Node3D scene, GunModel model)
    {
        foreach (Node node in scene.FindChildren("govde", "MeshInstance3D", true, false)) ((MeshInstance3D)node).Mesh = Shape3D(model);
        return scene;
    }

    private static readonly ArrayMesh?[] Made = new ArrayMesh?[2];

    private static ArrayMesh Shape3D(GunModel model)
    {
        int which = Array.IndexOf(Models, model);
        if (Made[which] is { } ready) return ready;
        bool power = which == 1;
        float length = model.Muzzle.Dot(Along);
        var (body, grip, blade, edge) = (new Solid(), new Solid(), new Solid(), new Solid());

        // Kabza: bıçağınkinin kalınlığında, köşeleri kırık; altında pili.
        grip.Bar(-0.142f, -0.034f, 0.0112f, 0.0145f, -0.0065f);
        body.Bar(-0.158f, -0.142f, 0.0125f, 0.0165f, -0.0065f);
        // Kesme başlığı: öne doğru genişleyen kutu, iki yanında kor görünen üç yarık, şeridi tutan iki ray.
        body.Plate([new(-0.034f, -0.022f), new(-0.034f, 0.010f), new(0.002f, 0.030f), new(0.066f, 0.030f), new(0.078f, 0.020f), new(0.078f, -0.028f), new(0.060f, -0.040f), new(-0.008f, -0.040f)], 0.0155f);
        for (int i = 0; i < 3; i++) blade.Plate([new(0.008f + i * 0.017f, -0.022f), new(0.014f + i * 0.017f, 0.014f), new(0.019f + i * 0.017f, 0.014f), new(0.013f + i * 0.017f, -0.022f)], 0.0162f);
        body.Plate([new(0.070f, 0.022f), new(0.070f, 0.031f), new(0.150f, 0.029f), new(0.165f, 0.023f)], 0.0060f);
        body.Plate([new(0.070f, -0.039f), new(0.070f, -0.030f), new(0.185f, -0.031f), new(0.170f, -0.037f)], 0.0060f);

        // İki yassı şerit X biçiminde çaprazlanır; ucu eğik kesiktir. Kenarları gövdesinden sıcak yanar.
        const float half = Wide * 0.5f, rim = 0.0055f;
        foreach (float angle in new[] { 0.26f, -0.26f })
        {
            Transform3D turn = new Transform3D(new Basis(Along, angle), Vector3.Zero);
            Vector2[] outline = [new(Root, -half), new(Root, half), new(length - Slant, half), new(length, -half)];
            blade.Plate(outline, 0.0011f, turn);
            edge.Plate([new(Root, half - rim), new(Root, half + 0.001f), new(length - Slant, half + 0.001f), new(length - Slant + rim, half - rim)], 0.0017f, turn);
            edge.Plate([new(Root, -half - 0.001f), new(Root, -half + rim), new(length - rim * 2f, -half + rim), new(length, -half - 0.001f)], 0.0017f, turn);
            edge.Plate([new(length - Slant - rim, half), new(length - Slant, half), new(length, -half), new(length - rim * 1.6f, -half)], 0.0017f, turn);
        }

        var mesh = new ArrayMesh();
        body.Into(mesh, "keski_govde");
        grip.Into(mesh, "keski_kabza");
        blade.Into(mesh, power ? "keski_serit_ak" : "keski_serit");
        edge.Into(mesh, power ? "keski_agiz_ak" : "keski_agiz");
        return Made[which] = mesh;
    }

    /// <summary>Düz yüzlü parçaların ağı. Ölçüler sapın doğrultusunda (x) ve şeridin sırtına doğrudur (y).</summary>
    private sealed class Solid
    {
        private readonly SurfaceTool _tool = new();

        public Solid() => _tool.Begin(Mesh.PrimitiveType.Triangles);

        private static Vector3 At(float along, float back, float side) => Along * along + Back * (back + Middle) + Vector3.Right * side;

        /// <summary>Dışbükey biçimi iki yana half kadar kalınlaştırır.</summary>
        public void Plate(Vector2[] outline, float half, Transform3D? turn = null)
        {
            Transform3D axis = new Transform3D(Basis.Identity, Back * Middle) * (turn ?? Transform3D.Identity) * new Transform3D(Basis.Identity, -Back * Middle);
            Prism(Array.ConvertAll(outline, p => axis * At(p.X, p.Y, -half)), axis.Basis * Vector3.Right * half * 2f);
        }

        /// <summary>Kesiti köşeleri kırık dikdörtgen olan çubuk.</summary>
        public void Bar(float from, float to, float side, float back, float middle)
        {
            const float cut = 0.55f;
            Vector2[] ring = [new(side, back * cut), new(side * cut, back), new(-side * cut, back), new(-side, back * cut), new(-side, -back * cut), new(-side * cut, -back), new(side * cut, -back), new(side, -back * cut)];
            Prism(Array.ConvertAll(ring, p => At(from, p.Y + middle - Middle, p.X)), Along * (to - from));
        }

        private void Prism(Vector3[] ring, Vector3 way)
        {
            Vector3 center = way * 0.5f;
            foreach (Vector3 p in ring) center += p / ring.Length;
            for (int i = 2; i < ring.Length; i++)
            {
                Face(center, ring[0], ring[i - 1], ring[i]);
                Face(center, ring[0] + way, ring[i - 1] + way, ring[i] + way);
            }
            for (int i = 0; i < ring.Length; i++)
            {
                (Vector3 a, Vector3 b) = (ring[i], ring[(i + 1) % ring.Length]);
                Face(center, a, b, b + way);
                Face(center, a, b + way, a + way);
            }
        }

        private void Face(Vector3 center, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 normal = (c - a).Cross(b - a).Normalized();
            if (normal.Dot((a + b + c) / 3f - center) < 0f) (b, c, normal) = (c, b, -normal);
            foreach (Vector3 p in new[] { a, b, c })
            {
                _tool.SetNormal(normal);
                _tool.SetUV(Vector2.Zero);
                _tool.AddVertex(p);
            }
        }

        public void Into(ArrayMesh mesh, string surface)
        {
            _tool.Index();
            _tool.SetMaterial(new StandardMaterial3D { ResourceName = surface });
            _tool.Commit(mesh);
        }
    }

    /// <summary>Aletin boyaları: kurşuni metal, mat kabza, kehribar kor; TAM GÜÇ'te beyaz altın. Başka yüzeyde boştur.</summary>
    public static StandardMaterial3D? Paint(string surface) => surface switch
    {
        "keski_govde" => new() { AlbedoColor = new Color("5a636b"), Metallic = 0.65f, Roughness = 0.36f },
        "keski_kabza" => new() { AlbedoColor = new Color("1d2023"), Roughness = 0.82f },
        "keski_serit" => Lit(new Color(1.05f, 0.36f, 0.03f)),
        "keski_agiz" => Lit(new Color(1.9f, 1.05f, 0.30f)),
        "keski_serit_ak" => Lit(new Color(1.7f, 1.12f, 0.42f)),
        "keski_agiz_ak" => Lit(new Color(2.8f, 2.5f, 1.9f)),
        _ => null,
    };

    private static StandardMaterial3D Lit(Color color) => new() { AlbedoColor = color, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };

    /// <summary>Yandan silueti: genişliği 100, ucu sağda.</summary>
    public static readonly Vector2[] Shape =
    [
        new(0f, 9.5f), new(2.6f, 8.6f), new(17.5f, 9.4f), new(23.5f, 5f), new(34f, 5f), new(36.5f, 6.4f), new(49f, 6.8f), new(51.5f, 8.2f),
        new(88f, 8.2f), new(100f, 17.8f), new(54f, 17.8f), new(51.5f, 20.2f), new(36.5f, 20.2f), new(34f, 22f), new(22f, 22f), new(17.5f, 17.6f), new(2.6f, 18f), new(0f, 17f),
    ];

    // ---------------------------------------------------------------- Savuruşu

    /// <summary>Savuruşun süresi: oyuncunun gözünden ve öbür askerlerde (saniye).</summary>
    public const float SwingTime = 0.50f, SweepTime = 0.46f;

    // Uzun şerit göze yaklaşmasın diye bıçaktan geniş ve ileride savrulur; ağız hep gidilen yana bakar.
    private static readonly KnifeSwing.Key Rest = new(0f, Vector3.Zero, Vector3.Zero), Home = Rest with { At = 1f };
    private static readonly KnifeSwing.Key[]
        FromRight = [Rest, new(0.14f, new(6f, 3f, 3f), new(-20f, 19f, -14f)), new(0.40f, new(-20f, 1f, 12f), new(52f, -6f, 40f)), new(0.54f, new(-22f, -2f, 11f), new(58f, -9f, 44f)), Home],
        FromLeft = [Rest, new(0.14f, new(-19f, 6f, 5f), new(50f, 12f, 20f)), new(0.40f, new(12f, -2f, 20f), new(20f, -4f, -30f)), new(0.54f, new(16f, -6f, 18f), new(14f, -6f, -30f)),
            new(0.74f, new(10f, -16f, 10f), new(6f, -4f, -14f)), Home]; // Dönerken kol alttan geçer: yukarıda kalsa yen gözün içine girerdi.

    public static Transform3D Swing(float share, bool fromRight, Vector3 hand) => KnifeSwing.Along(fromRight ? FromRight : FromLeft, share, hand);

    private static float Around(float share, bool fromRight)
    {
        float sweep = Mathf.SmoothStep(0.10f, 0.52f, share);
        return fromRight ? Mathf.Lerp(-1.15f, 1.0f, sweep) : Mathf.Lerp(1.0f, -1.10f, sweep);
    }

    private static float Out(float share) => Mathf.SmoothStep(0f, 0.16f, share) * (1f - Mathf.SmoothStep(0.62f, 1f, share));

    /// <summary>Öbür askerlerin savuruşu, silahın uzayında: kol uzanır, şerit göğüs hizasında yatay bir yay çizer.</summary>
    public static Transform3D Sweep(float share, bool fromRight, GunHold hold)
    {
        if (share >= 1f) return Transform3D.Identity;
        var turn = new Basis(Vector3.Up, Around(share, fromRight));
        Transform3D held = hold.Right.Frame;
        var there = new Transform3D(turn * new Basis(Vector3.Right, -0.50f) * held.Basis, hold.Butt + turn * new Vector3(0.02f, -0.02f, -0.48f));
        return held.InterpolateWith(there, Out(share)) * held.AffineInverse();
    }

    /// <summary>Gövde savuruşla birlikte döner.</summary>
    public static Quaternion Chest(float share, bool fromRight) => new(Vector3.Up, 0.34f * Around(share, fromRight) * Out(share));
}

public partial class Soldier
{
    private byte _sheathed; // Keski çıkınca kınında bekleyen bıçağın biçimi
    private HeldSlot _cutFrom, _cutBefore, _cutAsked; // Keskiden önce eldeki yuva, ondan önceki (Q) ve son istenen
    private double _cutUntil = -1.0, _strongUntil = -1.0, _cutClaimed = -1.0;

    /// <summary>Keski elinde. Başka bilgisayardaki askerde de doğrudur.</summary>
    public bool Cutting => Held == HeldSlot.Knife && Blade.Kind == WeaponKind.Cutter;

    /// <summary>TAM GÜÇ sürüyor ya da konuğun son savuruşu daha yolda.</summary>
    private bool Strong => Skill.Active(SkillSlot.Power) || Skill.Match is { } match && match.RateTime < _strongUntil;

    /// <summary>Keskiye izni var mı? Yalnız kendi saatinde E ya da T sürerken; konuğa yoldaki vuruşu için Keski.Grace kadar pay kalır.</summary>
    private bool MayCut => Skills.On && Skill.Set is SkillBarlas &&
        (Skill.Active(SkillSlot.One) || Skill.Active(SkillSlot.Power) || Skill.Match is { } match && match.RateTime < _cutUntil);

    /// <summary>Keskinin gözden başlayan menzili (metre).</summary>
    public float CutReach => Strong ? SkillTable.TamGuc.Reach : SkillTable.Keski.Reach;

    /// <summary>Elindekinin bu isabette verdiği hasar.</summary>
    public float Harm(WeaponSpec gun, float distance, bool headshot, bool leg) =>
        gun.Kind != WeaponKind.Cutter ? gun.Damage(distance, headshot, leg) : Strong ? SkillTable.TamGuc.Damage : gun.NearDamage;

    private void Unsheathe(byte look)
    {
        if (Blade.Kind == WeaponKind.Cutter)
        {
            Blade.Restyle(look);
            return;
        }
        _sheathed = Blade.Look;
        Blade.Equip(WeaponKind.Cutter, look);
    }

    private void Sheathe()
    {
        if (Blade.Kind == WeaponKind.Cutter) Blade.Equip(WeaponKind.Knife, _sheathed);
    }

    /// <summary>Etki başladı. Başka bilgisayarın yürüttüğü asker keskiyi kendisi bildirir; burada yalnız izni başlar.</summary>
    public void DrawCutter(byte look)
    {
        _cutClaimed = -1.0;
        if (Remote) return;
        if (Blade.Kind != WeaponKind.Cutter) (_cutFrom, _cutBefore) = Held == HeldSlot.Bomb ? (Previous, _before) : (Held, Previous);
        Unsheathe(look);
        _cutAsked = Cmd.Slot;
        Hold(HeldSlot.Knife);
    }

    /// <summary>E ya da T bitti: öbürü sürmüyorsa keski kapanır, önceki silah ele gelir.</summary>
    public void DropCutter(SkillSlot slot)
    {
        double until = (Skill.Match?.RateTime ?? 0.0) + SkillTable.Keski.Grace;
        _cutUntil = until;
        if (slot == SkillSlot.Power) _strongUntil = until;
        if (!Remote && !Skill.Active(SkillSlot.One) && !Skill.Active(SkillSlot.Power)) PutCutterAway();
    }

    private void PutCutterAway()
    {
        if (Blade.Kind != WeaponKind.Cutter) return;
        bool held = Held == HeldSlot.Knife;
        Sheathe();
        if (!held || !Alive || _cutFrom == HeldSlot.Knife) return;
        Hold(_cutFrom);
        Previous = _cutBefore;
    }

    /// <summary>Keski eldeyken yuva isteği: yeni seçilen silah ya da bomba E'yi bitirir, T'de hiçbiri ele alınmaz.</summary>
    private void KeepCutter()
    {
        bool power = Skill.Active(SkillSlot.Power), fresh = Cmd.Slot != _cutAsked && Cmd.Slot != HeldSlot.Knife;
        _cutAsked = Cmd.Slot;
        if (!power && !Skill.Active(SkillSlot.One)) PutCutterAway(); // Maç ya da takım değişti.
        else if (!power && (fresh || Held != HeldSlot.Knife || Cmd.Throw && Belt.Any)) Skill.Finish(SkillSlot.One, cut: true);
        else (Cmd.Slot, Cmd.Throw) = (HeldSlot.Knife, false);
    }

    /// <summary>Oda sahibinde: konuğun bildirdiği silah. İzni yoksa keski yerine bıçak görünür; E sürerken başka silaha geçtiyse E biter.</summary>
    public void ShowClaimed(WeaponKind kind, byte look, double time)
    {
        if (kind == WeaponKind.Cutter)
        {
            if (!MayCut) (kind, look) = (WeaponKind.Knife, (byte)KnifeLook);
            else (_cutClaimed, look) = (Math.Max(time, _cutClaimed), Strong ? Cutter.Long : (byte)0);
        }
        else if (Skills.On && Skill.Set is SkillBarlas && Skill.Active(SkillSlot.One) && (_cutClaimed >= 0.0 ? time > _cutClaimed : Skill.Age(SkillSlot.One) > 1f))
            Skill.Finish(SkillSlot.One, cut: true);
        Show(kind, look);
    }
}
