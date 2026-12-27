using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// GEÇİCİ: kendi modeli gelene kadar yeni silahlar en yakın eski silahın modeli, silueti, kalça duruşu ve doldurma anlarıyla görünür.
/// Modeller gelince: HeavyModels.All'daki ".. StandIns.Models" satırı kalkar, bu dosya silinir, StandIns.Of çağrıları (HipPose, WeaponShapes,
/// SoldierSounds) yeni silahların kendi değerlerine bağlanır.
/// </summary>
public static class StandIns
{
    /// <summary>Yeni silahlar WeaponKind sırasıyla: görünüşünü aldığı eski silah ve nişanda dürbün görüntüsü açılıyor mu? Modeli gelenin satırı silinir.</summary>
    private static readonly (WeaponKind Kind, WeaponKind Like, bool Scoped)[] Table =
    [
        (WeaponKind.Kaplan, WeaponKind.Rifle, false),
        (WeaponKind.Sahin, WeaponKind.Carbine, false),
        (WeaponKind.Baykus, WeaponKind.Carbine, false),
        (WeaponKind.Cakal, WeaponKind.Carbine, false),
        (WeaponKind.Turna, WeaponKind.Carbine, false),
        (WeaponKind.Vasak, WeaponKind.Rifle, false),
        (WeaponKind.Lacin, WeaponKind.Carbine, true),
        (WeaponKind.Simsek, WeaponKind.Sniper, true),
        (WeaponKind.Yildirim, WeaponKind.Sniper, true),
        (WeaponKind.Akinci, WeaponKind.Rifle, true),
        (WeaponKind.Sipahi, WeaponKind.Rifle, true),
        (WeaponKind.Kocbasi, WeaponKind.Shotgun, false),
        (WeaponKind.Gurz, WeaponKind.Shotgun, false),
        (WeaponKind.Topuz, WeaponKind.Shotgun, false),
        (WeaponKind.Balyemez, WeaponKind.Lmg, false),
        (WeaponKind.Mehmetcik, WeaponKind.Rifle, false),
        (WeaponKind.Tufan, WeaponKind.Sniper, true),
        (WeaponKind.Tokmak, WeaponKind.Shotgun, false),
        (WeaponKind.Balta, WeaponKind.Shotgun, false),
        (WeaponKind.Sesper, WeaponKind.Shotgun, false),
        (WeaponKind.Tazi, WeaponKind.Smg, false),
        (WeaponKind.Karakulak, WeaponKind.Smg, false),
        (WeaponKind.Sahbaz, WeaponKind.Pistol, false),
        (WeaponKind.Balaban, WeaponKind.Pistol, false),
        (WeaponKind.Cavus, WeaponKind.Pistol, false),
        (WeaponKind.Kuzgun, WeaponKind.Pistol, false),
        (WeaponKind.Demir, WeaponKind.Pistol, false),
        (WeaponKind.Altipatlar, WeaponKind.Pistol, false),
        (WeaponKind.Ari, WeaponKind.Smg, false),
        (WeaponKind.Cevik, WeaponKind.Smg, false),
        (WeaponKind.Golge, WeaponKind.Smg, false),
        (WeaponKind.Kerkenez, WeaponKind.Pistol, false),
        (WeaponKind.Serce, WeaponKind.Pistol, false),
        (WeaponKind.Pusat, WeaponKind.Pistol, false),
        (WeaponKind.Kirlangic, WeaponKind.Pistol, false),
        (WeaponKind.Cekirge, WeaponKind.Pistol, false),
        (WeaponKind.Ikizler, WeaponKind.Pistol, false),
        (WeaponKind.Kasirga, WeaponKind.Smg, false),
        (WeaponKind.Poyraz, WeaponKind.Smg, false),
        (WeaponKind.Lodos, WeaponKind.Smg, false),
    ];
    private static readonly Dictionary<WeaponKind, WeaponKind> Likes = Table.ToDictionary(t => t.Kind, t => t.Like);

    private static PackedScene[] _kept = [];

    /// <summary>Aynı dosya onlarca silah için ardı ardına açılır; Godot'nun C# nesnesi arada toplanıp hata vermesin diye elde tutulur.</summary>
    public static void Keep()
    {
        if (_kept.Length == 0) _kept = [.. Models.Select(m => m.Name).Distinct().Select(name => GD.Load<PackedScene>($"res://Varliklar/silah/{name}.glb"))];
    }

    /// <summary>Görünüşü ödünç alınan silah; modeli olan silahta kendisi.</summary>
    public static WeaponKind Of(WeaponKind kind) => Likes.GetValueOrDefault(kind, kind);

    /// <summary>Yeni silahların modelleri, WeaponKind sırasıyla. Listeler birbirini kurarken okunduğu için ölçüler GunModel.cs ve HeavyGuns.cs'ten kopyadır.</summary>
    public static GunModel[] Models => [.. Table.Select(t => t.Like switch
    {
        WeaponKind.Sniper => new GunModel
        {
            Kind = t.Kind, Name = "keskin", ShellDelay = 0.68f, Scoped = t.Scoped,
            Muzzle = new(0f, 0.067f, -0.765f), Port = new(0.018f, 0.078f, -0.150f), Kick = 0.9f, FlashSize = 1.6f, ShellSize = 1.6f,
            Hold = new GunHold
            {
                Butt = new(0f, -0.007f, 0.384f), Eye = new(0f, 0.123f, 0.250f),
                Right = GunHold.Hand(new(0.008f, -0.018f, 0.098f), new(0.30f, -0.26f, -0.91f), new(-0.93f, 0f, -0.35f)),
                Left = GunHold.Hand(new(0.002f, 0.020f, -0.255f), new(0.62f, 0.28f, -0.73f), new(0.12f, 0.95f, 0.25f), left: true),
                Magazine = GunHold.Hand(new(-0.004f, -0.022f, -0.094f), new(0.30f, 0.20f, -0.93f), new(0.75f, 0.66f, 0f), left: true),
            },
        },
        WeaponKind.Smg => new GunModel
        {
            Kind = t.Kind, Name = "makineli",
            Muzzle = new(-0.0076f, 0.003f, -0.255f), Port = new(0.014f, 0.020f, -0.060f), Kick = 0.30f, FlashSize = 1.3f, ShellSize = 0.8f, AimNear = -0.06f,
            Hold = new GunHold
            {
                Butt = new(-0.008f, -0.105f, 0.441f), Eye = new(-0.008f, 0.050f, 0.327f),
                Right = GunHold.Hand(new(0.003f, -0.052f, 0.102f), new(0.30f, -0.12f, -0.93f), new(-0.93f, 0f, -0.35f)),
                Left = GunHold.Hand(new(-0.006f, -0.024f, -0.045f), new(0.62f, 0.28f, -0.73f), new(0.12f, 0.95f, 0.25f), left: true),
                Magazine = GunHold.Hand(new(-0.020f, -0.155f, 0.090f), new(0.10f, 0.35f, -0.93f), new(1f, 0f, 0f), left: true),
            },
        },
        WeaponKind.Pistol => new GunModel
        {
            Kind = t.Kind, Name = "tabanca",
            Muzzle = new(0f, 0.011f, -0.116f), Port = new(0.013f, 0.021f, -0.024f), Kick = 0.45f, FlashSize = 1.1f, ShellSize = 0.8f,
            Hold = new GunHold
            {
                Butt = new(0.110f, -0.130f, 0.480f), Eye = new(0f, 0.030f, 0.366f), Twist = 0.30f,
                Right = GunHold.Hand(new(0.005f, -0.051f, 0.100f), new(0.30f, -0.26f, -0.91f), new(-0.93f, 0f, -0.35f)),
                Left = GunHold.Hand(new(-0.030f, -0.070f, 0.095f), new(0.10f, -0.12f, -0.99f), new(1f, 0f, 0f), left: true),
                Magazine = GunHold.Hand(new(-0.014f, -0.125f, 0.116f), new(0.10f, 0.35f, -0.93f), new(1f, 0f, 0f), left: true),
            },
        },
        WeaponKind.Rifle => new GunModel
        {
            Kind = t.Kind, Name = "tufek", Scoped = t.Scoped,
            Muzzle = new(0f, 0.058f, -0.710f), Port = new(0.018f, 0.053f, -0.200f), Kick = 0.70f, FlashSize = 1.6f, ShellSize = 1.5f,
            Hold = new GunHold
            {
                Butt = new(0f, -0.028f, 0.366f), Eye = new(0f, 0.095f, 0.250f),
                Right = GunHold.Hand(new(0.009f, 0.008f, 0.062f), new(0.30f, -0.26f, -0.91f), new(-0.93f, 0f, -0.35f)),
                Left = GunHold.Hand(new(0.002f, -0.006f, -0.240f), new(0.62f, 0.28f, -0.73f), new(0.12f, 0.95f, 0.25f), left: true),
                Magazine = GunHold.Hand(new(-0.012f, -0.050f, -0.108f), new(0.10f, 0.35f, -0.93f), new(1f, 0f, 0f), left: true),
            },
        },
        WeaponKind.Shotgun => new GunModel
        {
            Kind = t.Kind, Name = "pompali", ShellDelay = 0.50f, Scoped = t.Scoped,
            Muzzle = new(0f, 0.049f, -0.7665f), Port = new(0.015f, 0.040f, -0.205f), Kick = 0.95f, FlashSize = 1.9f, ShellSize = 1.9f, AimNear = 0.2f,
            Hold = new GunHold
            {
                Butt = new(0f, -0.065f, 0.385f), Eye = new(0f, 0.067f, 0.271f),
                Right = GunHold.Hand(new(0.007f, -0.002f, 0.058f), new(0.30f, -0.26f, -0.91f), new(-0.93f, 0f, -0.35f)),
                Left = GunHold.Hand(new(0.002f, -0.022f, -0.330f), new(0.62f, 0.28f, -0.73f), new(0.12f, 0.95f, 0.25f), left: true),
                Magazine = GunHold.Hand(new(-0.004f, -0.008f, -0.134f), new(0.30f, 0.20f, -0.93f), new(0.75f, 0.66f, 0f), left: true),
            },
        },
        WeaponKind.Lmg => new GunModel
        {
            Kind = t.Kind, Name = "agir", Scoped = t.Scoped,
            Muzzle = new(0f, 0.090f, -0.647f), Port = new(0.030f, 0.060f, -0.150f), Kick = 0.38f, FlashSize = 1.5f, ShellSize = 1.4f,
            Hold = new GunHold
            {
                Butt = new(0f, 0.045f, 0.373f), Eye = new(0f, 0.164f, 0.256f),
                Right = GunHold.Hand(new(0.007f, -0.008f, 0.068f), new(0.30f, -0.26f, -0.91f), new(-0.93f, 0f, -0.35f)),
                Left = GunHold.Hand(new(-0.012f, -0.018f, -0.246f), new(0.10f, 0.20f, -0.97f), new(1f, 0f, 0f), left: true),
                Magazine = GunHold.Hand(new(-0.056f, -0.004f, -0.080f), new(0.10f, 0.35f, -0.93f), new(1f, 0f, 0f), left: true),
            },
        },
        _ => new GunModel
        {
            Kind = t.Kind, Name = "karabina", Scoped = t.Scoped,
            Muzzle = new(0f, 0.034f, -0.430f), Port = new(0.026f, 0.036f, -0.100f), Kick = 0.55f, FlashSize = 1.6f,
            Hold = new GunHold
            {
                Butt = new(0f, -0.060f, 0.398f), Eye = new(0f, 0.097f, 0.284f),
                Right = GunHold.Hand(new(0.003f, -0.060f, 0.112f), new(0.30f, -0.26f, -0.91f), new(-0.93f, 0f, -0.35f)),
                Left = GunHold.Hand(new(0.004f, -0.040f, -0.200f), new(0.62f, 0.28f, -0.73f), new(0.12f, 0.95f, 0.25f), left: true),
                Magazine = GunHold.Hand(new(-0.012f, -0.130f, -0.040f), new(0.10f, 0.35f, -0.93f), new(1f, 0f, 0f), left: true),
            },
        },
    })];
}
