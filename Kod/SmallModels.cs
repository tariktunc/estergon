using Godot;
using static Estergon.ArmoryModels;

namespace Estergon;

/// <summary>
/// Tabancaların ve hafif makinelilerin görünüşü ve elde duruşu, WeaponKind sırasıyla. Ölçülerini uret.py yazdırdı; bu silahların üretim araçları
/// (guns_kisa.py ve ona uyan uret.py) 8981af5 commit'inin Kaynak/silah klasöründedir, buradakilerle daha birleştirilmedi.
/// Eldeki sürümleri ağırdır: ViewModel yalnız ele alınabilecek olanı arka planda yükler; askerler ve yerdekiler hafif sürümü kullanır.
/// </summary>
public static class SmallModels
{
    public static readonly GunModel[] All =
    [
        new GunModel
        {
            Kind = WeaponKind.Tazi, Name = "tazi", Light = true,
            Muzzle = new(0f, 0.040f, -0.441f), Port = new(0.021f, 0.040f, -0.100f), Kick = 0.34f, FlashSize = 1.3f, ShellSize = 0.8f,
            Hold = Hold(butt: new(0f, 0.030f, 0.258f), sight: 0.100f, grip: new(0f, -0.026f, 0.039f), fore: new(0f, 0.019f, -0.231f), magazine: new(-0.010f, -0.123f, -0.100f)),
        },
        new GunModel
        {
            Kind = WeaponKind.Karakulak, Name = "karakulak", Light = true,
            Muzzle = new(0f, 0.024f, -0.338f), Port = new(0.024f, 0.028f, -0.115f), Kick = 0.32f, FlashSize = 1.3f, ShellSize = 0.8f,
            Hold = Hold(butt: new(0f, -0.012f, 0.304f), sight: 0.081f, grip: new(0f, -0.025f, 0.033f), fore: new(0f, 0.007f, -0.209f), magazine: new(-0.009f, -0.107f, -0.149f)),
        },
        new GunModel
        {
            Kind = WeaponKind.Sahbaz, Name = "sahbaz", Light = true,
            Muzzle = new(0f, 0.009f, -0.180f), Port = new(0.013f, 0.014f, -0.031f), Kick = 0.45f, FlashSize = 1.1f, ShellSize = 0.8f,
            Hold = Pistol(sight: 0.039f, grip: new(0f, -0.044f, 0.057f), fore: new(0f, -0.054f, 0.038f), magazine: new(-0.010f, -0.151f, 0.041f)),
        },
        new GunModel
        {
            Kind = WeaponKind.Balaban, Name = "balaban", Light = true,
            Muzzle = new(0f, 0.015f, -0.192f), Port = new(0.013f, 0.023f, -0.039f), Kick = 0.85f, FlashSize = 1.6f, ShellSize = 1.1f,
            Hold = Pistol(sight: 0.040f, grip: new(0f, -0.050f, 0.045f), fore: new(0f, -0.060f, 0.017f), magazine: new(-0.009f, -0.117f, 0.014f)),
        },
        new GunModel
        {
            Kind = WeaponKind.Cavus, Name = "cavus", Light = true,
            Muzzle = new(0f, 0.015f, -0.121f), Port = new(0.008f, 0.022f, -0.035f), Kick = 0.45f, FlashSize = 1.1f, ShellSize = 0.8f,
            Hold = Pistol(sight: 0.031f, grip: new(0f, -0.050f, 0.057f), fore: new(0f, -0.060f, 0.033f), magazine: new(-0.006f, -0.109f, 0.034f)),
        },
        new GunModel
        {
            Kind = WeaponKind.Kuzgun, Name = "kuzgun", Light = true,
            Muzzle = new(0f, 0.016f, -0.127f), Port = new(0.013f, 0.023f, -0.032f), Kick = 0.45f, FlashSize = 1.1f, ShellSize = 0.8f,
            Hold = Pistol(sight: 0.032f, grip: new(0f, -0.050f, 0.057f), fore: new(0f, -0.060f, 0.030f), magazine: new(-0.014f, -0.110f, 0.038f)),
        },
        new GunModel
        {
            Kind = WeaponKind.Demir, Name = "demir", Light = true,
            Muzzle = new(0f, 0.004f, -0.133f), Port = new(0.013f, 0.015f, -0.034f), Kick = 0.45f, FlashSize = 1.1f, ShellSize = 0.8f,
            Hold = Pistol(sight: 0.022f, grip: new(0f, -0.050f, 0.051f), fore: new(0f, -0.060f, 0.029f), magazine: new(-0.008f, -0.108f, 0.030f)),
        },
        new GunModel
        {
            Kind = WeaponKind.Altipatlar, Name = "altipatlar", Light = true, // Kovanlar atarken değil, doldururken çıkar.
            Muzzle = new(0f, 0.035f, -0.187f), Port = new(0.020f, 0.020f, -0.020f), Kick = 0.90f, FlashSize = 1.6f, ShellSize = 0f,
            Hold = Pistol(sight: 0.076f, grip: new(0f, -0.046f, 0.060f), fore: new(0f, -0.060f, 0.040f), magazine: new(0f, 0.035f, -0.033f)),
        },
        new GunModel
        {
            Kind = WeaponKind.Ari, Name = "ari", Light = true,
            Muzzle = new(0f, 0.001f, -0.162f), Port = new(0.016f, 0.010f, 0.021f), Kick = 0.30f, FlashSize = 1.2f, ShellSize = 0.8f,
            Hold = Hold(butt: new(0f, -0.054f, 0.360f), sight: 0.039f, grip: new(0f, -0.027f, 0.046f), fore: new(0f, -0.030f, -0.095f), magazine: new(-0.007f, -0.143f, 0.029f), Fore.Upright),
        },
        new GunModel
        {
            Kind = WeaponKind.Cevik, Name = "cevik", Light = true,
            Muzzle = new(0f, -0.006f, -0.225f), Port = new(0.021f, 0.005f, 0.012f), Kick = 0.30f, FlashSize = 1.3f, ShellSize = 0.7f, AimNear = -0.09f,
            Hold = Hold(butt: new(0f, -0.029f, 0.413f), sight: 0.081f, grip: new(0f, -0.025f, 0.065f), fore: new(0f, -0.024f, -0.114f), magazine: new(-0.006f, -0.149f, 0.018f), Fore.Upright),
        },
        new GunModel
        {
            Kind = WeaponKind.Golge, Name = "golge", Light = true, // Susturucu alevi büyük ölçüde tutar.
            Muzzle = new(0f, 0.037f, -0.464f), Port = new(0.016f, 0.062f, -0.086f), Kick = 0.28f, FlashSize = 0.5f, ShellSize = 0.8f,
            Hold = Hold(butt: new(0f, 0.008f, 0.319f), sight: 0.097f, grip: new(0f, -0.025f, 0.036f), fore: new(0f, 0.023f, -0.228f), magazine: new(-0.007f, -0.091f, -0.137f)),
        },
    ];

    /// <summary>İki elle tutulan tabanca. Dipçiği yoktur: Butt, omuz çukurundan silaha uzanan boşluktur. sight: nişan çizgisinin yüksekliği.</summary>
    private static GunHold Pistol(float sight, Vector3 grip, Vector3 fore, Vector3 magazine) => new()
    {
        Butt = new(0.110f, -0.130f, 0.480f), Eye = new(0f, sight, 0.366f), Twist = 0.30f,
        Right = GunHold.Hand(grip + GunModel.Seat + new Vector3(0.005f, -0.001f, -0.028f), new(0.30f, -0.26f, -0.91f), new(-0.93f, 0f, -0.35f)),
        Left = GunHold.Hand(fore + GunModel.Seat + new Vector3(-0.030f, -0.010f, -0.007f), new(0.10f, -0.12f, -0.99f), new(1f, 0f, 0f), left: true),
        Magazine = GunHold.Hand(magazine + GunModel.Seat + new Vector3(-0.004f, 0.005f, -0.003f), new(0.10f, 0.35f, -0.93f), new(1f, 0f, 0f), left: true),
    };
}
