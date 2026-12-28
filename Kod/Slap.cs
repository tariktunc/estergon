using Godot;

namespace Estergon;

/// <summary>
/// Osmanlı tokadı: bıçağın yerine seçilen boş el. Menzili, hızı, duvar ve gecikme denetimleri bıçağınkidir (Knife); tek ayrılığı, değen her
/// vuruşun önden de öldürmesidir. Ağda ayrı bir silah değil, bıçağın bir biçimidir: vuranın elindekine bakılarak bilinir.
/// Kolun modelini Kaynak/bicak/tokat.py, seslerini Kaynak/ses/tokat.py üretir.
/// </summary>
public static class Slap
{
    public const string Name = "tokat";
    /// <summary>Bir savuruşun süresi (saniye) ve elin hedefe vardığı an (sürenin payı); ses de 0,085 saniye sonra şaklar.</summary>
    public const float Time = 0.48f, Contact = 0.177f;

    /// <summary>Parmakların ve avcun baktığı yön: el öne ve biraz yukarı uzanır, avuç soldadır.</summary>
    private static readonly Vector3 Way = new Vector3(0f, 0.40f, -0.92f).Normalized(), Inside = Vector3.Left;
    public static readonly Vector3 Thumb = new(-0.12f, 0.70f, -0.70f);

    /// <summary>Orta parmağın ucu, gövdenin uzayında.</summary>
    public static readonly Vector3 Tip = new(-0.003f, 0.005f, -0.056f);

    /// <summary>Askerin duruşu bıçağınkidir, eli açıktır.</summary>
    public static readonly GunHold Hold = new()
    {
        Butt = GunModel.Of(WeaponKind.Knife).Hold.Butt, Eye = GunModel.Of(WeaponKind.Knife).Hold.Eye, Twist = GunModel.Of(WeaponKind.Knife).Hold.Twist,
        Left = GunModel.Of(WeaponKind.Knife).Hold.Left, Magazine = GunModel.Of(WeaponKind.Knife).Hold.Magazine,
        Right = new Grip(new Vector3(-0.0027f, -0.0749f, 0.1271f) + GunModel.Seat, Way, Inside),
    };

    /// <summary>Bu vuruş tokat mıydı?</summary>
    public static bool Did(Soldier attacker, WeaponKind kind) => kind == WeaponKind.Knife && attacker.Slaps;

    /// <summary>Ölenin devrilirken kaçtığı yer: silahta saldıranın durduğu nokta; tokatta elin geldiği yan, gövde elin gittiği yana devrilir.</summary>
    public static Vector3 Push(Soldier attacker, Soldier victim, WeaponKind kind)
    {
        Vector3 ahead = (victim.GlobalPosition - attacker.GlobalPosition) with { Y = 0f };
        if (!Did(attacker, kind) || ahead.LengthSquared() < 0.01f) return attacker.GlobalPosition;
        ahead = ahead.Normalized();
        Vector3 hand = ahead.Cross(Vector3.Up) * (attacker.Model.HandFromRight ? -1f : 1f); // Sağdan gelen el sola gider.
        return victim.GlobalPosition - (hand + ahead * 0.45f).Normalized() * 2f;
    }

    // ---------------------------------------------------------------- Oyuncunun gözünden

    // Avuçla: el sağdan, ekranın dışından gelir. Elin tersiyle: soldan döner.
    private static readonly KnifeSwing.Key Rest = new(0f, Vector3.Zero, Vector3.Zero), Back = Rest with { At = 1f };
    private static readonly KnifeSwing.Key PalmOut = new(0.07f, new(15f, 7f, -2f), new(-55f, 8f, -45f)), PalmHit = new(Contact, new(-9f, 4f, 12f), new(15f, 5f, -50f), true);
    private static readonly KnifeSwing.Key KnuckleOut = new(0.07f, new(-27f, 3f, 2f), new(70f, 5f, -30f)), KnuckleHit = new(Contact, new(-7f, 4f, 13f), new(10f, 6f, -40f), true);

    private static readonly KnifeSwing.Key[]
        PalmLands = [Rest, PalmOut, PalmHit, new(0.42f, new(-7.5f, 3.5f, 10.5f), new(9f, 4f, -48f)), Back],
        PalmMisses = [Rest, PalmOut, new(0.40f, new(-30f, 1f, 4f), new(62f, 0f, -40f)), new(0.52f, new(-31f, 0f, 3f), new(66f, -2f, -38f)), Back],
        KnuckleLands = [Rest, KnuckleOut, KnuckleHit, new(0.42f, new(-8.5f, 3.5f, 11.5f), new(16f, 5f, -40f)), Back],
        KnuckleMisses = [Rest, KnuckleOut, new(0.40f, new(14f, 3f, 6f), new(-45f, 4f, -45f)), new(0.52f, new(15f, 2f, 5f), new(-48f, 2f, -44f)), Back];

    /// <summary>Kalça duruşunun üstüne binen hareket; değen el kısa bir an durur, boşa giden ekranı boydan boya geçer. hand: bileğin gözün uzayındaki yeri.</summary>
    public static Transform3D At(float share, bool fromRight, bool landed, Vector3 hand) =>
        KnifeSwing.Along(fromRight ? landed ? PalmLands : PalmMisses : landed ? KnuckleLands : KnuckleMisses, share, hand);

    /// <summary>Gevşek parmakların savuruşta dümdüz oluşu (0-1).</summary>
    public static float Flat(float share) => Mathf.SmoothStep(0f, 0.08f, share) * (1f - Mathf.SmoothStep(0.55f, 0.95f, share));

    // ---------------------------------------------------------------- Öbür askerler

    /// <summary>Kolun omuz çevresinde dönüşü (radyan, sola artar): bir yandan öbürüne.</summary>
    private static float Around(float share, bool fromRight)
    {
        float sweep = Mathf.SmoothStep(0.06f, 0.46f, share);
        return fromRight ? Mathf.Lerp(-1.25f, 0.95f, sweep) : Mathf.Lerp(1.0f, -1.15f, sweep);
    }

    private static float Out(float share) => Mathf.SmoothStep(0f, 0.12f, share) * (1f - Mathf.SmoothStep(0.60f, 1f, share));

    /// <summary>Elin silah uzayındaki hareketi: kol uzanır, el omuz hizasında geniş bir yay çizer.</summary>
    public static Transform3D Reach(float share, bool fromRight)
    {
        if (share >= 1f) return Transform3D.Identity;
        var turn = new Basis(Vector3.Up, Around(share, fromRight));
        Transform3D held = Hold.Right.Frame;
        Vector3 wrist = Hold.Butt + turn * new Vector3(0.02f, 0.06f, -0.50f);
        var there = new Transform3D(Rig.Frame(turn * new Basis(Vector3.Right, -0.15f) * Way, turn * Inside), wrist);
        return held.InterpolateWith(there, Out(share)) * held.AffineInverse();
    }

    /// <summary>Gövde de elle birlikte döner: tokat omuzdan gelir.</summary>
    public static Quaternion Chest(float share, bool fromRight) => new(Vector3.Up, 0.38f * Around(share, fromRight) * Out(share));
}

public partial class Soldier
{
    /// <summary>Bıçağın yerine tokadı seçmiş.</summary>
    public bool Slaps => KnifeLook == KnifeLook.Tokat;
}

public partial class SoldierModel
{
    /// <summary>Son savuruş sağdan mı geldi? Tokat bir avuçla sağdan, bir elin tersiyle soldan iner.</summary>
    public bool FromRight { get; private set; }

    /// <summary>
    /// Öldüren elin geldiği yan. Konuğa ölüm mesajı savuruştan önce varabilir; son savuruş eskiyse (iki savuruş arası en az 0,5 saniyedir)
    /// yenisi yoldadır ve öbür yandan gelecektir. Kendi savuruşumuz hep önce görünür.
    /// </summary>
    public bool HandFromRight => FromRight != (!_soldier.IsLocal && _slash > 0.35f);
}

public partial class Effects
{
    /// <summary>Açık elin savruluşu; duvara inerse yassı bir şap duyulur, biraz toz kalkar.</summary>
    private void Swat(ShotInfo shot)
    {
        if (shot.Shooter.IsLocal) Flat(Sounds.SlapSwing, -5f, (float)GD.RandRange(0.95, 1.05));
        else Voice(Sounds.SlapSwing, shot.From, -2f, 3f);
        if (!shot.HitWorld) return;
        Voice(Sounds.SlapWall, shot.To, -2f, 4f, top: -4f); // Boşa giden el, öldüren tokattan belirgin kısık kalır.
        Dust(shot);
    }
}
