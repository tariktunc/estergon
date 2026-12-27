using Godot;

namespace Estergon;

/// <summary>
/// Üç ağır ana silah: tüfek, pompalı ve makineli tüfek. Sayıları ve botların onları kullanışı buradadır.
/// Mermi nişan alınan yere gider; yalnız pompalının saçmaları, hep aynı desende açılır.
/// </summary>
public static class HeavyGuns
{
    /// <summary>Yavaş ve sert: gövdede üç, kafada tek mermi. Uzakta gücünü yitirmez.</summary>
    public static readonly WeaponSpec Rifle = new()
    {
        Kind = WeaponKind.Rifle, Name = Names.Rifle, Hint = "Tüfek, uzakta sert vurur",
        MagazineSize = 20, StartReserve = 100, FireInterval = 60f / 330f, ReloadTime = 2.6f,
        NearDamage = 38f, FarDamage = 34f, FalloffStart = 40f, FalloffEnd = 90f, HeadMultiplier = 3f,
        AimTime = 0.22f, AimZoom = 0.56f, Mobility = 0.96f, Sound = (1f, 1f),
    };

    /// <summary>Hasar tek saçmanındır. Yakında bir atış yeter, 12 metreden sonra zayıftır.</summary>
    public static readonly WeaponSpec Shotgun = new()
    {
        Kind = WeaponKind.Shotgun, Name = Names.Shotgun, Hint = "Pompalı, burun buruna",
        MagazineSize = 6, StartReserve = 30, FireInterval = 0.9f, ReloadTime = 3.55f, Pellets = Blast.Count, ShellTime = 0.5f,
        NearDamage = 15f, FarDamage = 4f, FalloffStart = 5f, FalloffEnd = 16f, HeadMultiplier = 1.4f,
        AimTime = 0.17f, AimZoom = 0.8f, Mobility = 1.02f, Sound = (1f, 1f),
    };

    /// <summary>Bol mermili ve ağır: taşıyan yavaş koşar, doldurması uzun sürer.</summary>
    public static readonly WeaponSpec Lmg = new()
    {
        Kind = WeaponKind.Lmg, Name = Names.Lmg, Hint = "Ağır makineli, bol mermi",
        MagazineSize = 100, StartReserve = 200, FireInterval = 60f / 750f, ReloadTime = 4.2f,
        NearDamage = 24f, FarDamage = 16f, FalloffStart = 30f, FalloffEnd = 70f, HeadMultiplier = 1.8f,
        AimTime = 0.36f, AimZoom = 0.7f, Mobility = 0.9f, Sound = (1f, 0f),
    };

    // ---------------------------------------------------------------- Botlar

    /// <summary>Botun bir basışta atacağı mermi sayısı; ağır silah değilse 0.</summary>
    public static int Burst(WeaponKind kind, float distance, RandomNumberGenerator random) => kind switch
    {
        WeaponKind.Rifle => distance > 30f ? random.RandiRange(1, 3) : random.RandiRange(2, 4),
        WeaponKind.Shotgun => random.RandiRange(1, 2),
        WeaponKind.Lmg => distance > 30f ? random.RandiRange(4, 7) : random.RandiRange(7, 14),
        _ => 0,
    };

    /// <summary>Bot pompalıyla uzağa atmaz; doldururken iki fişek girince yeniden ateşe döner.</summary>
    public static bool Holds(Weapon gun, float distance) => gun.Kind == WeaponKind.Shotgun && (distance > 22f || (gun.Reloading && gun.Magazine < 2));
}

/// <summary>Ağır silahların görünüşü ve elde duruşu. Dosyalarını Kaynak/agir.py üretir.</summary>
public static class HeavyModels
{
    public static readonly GunModel[] All =
    [
        new GunModel
        {
            Kind = WeaponKind.Rifle, Name = "tufek",
            Muzzle = new(0f, 0.058f, -0.710f), Port = new(0.018f, 0.053f, -0.200f), Kick = 0.70f, FlashSize = 1.6f, ShellSize = 1.5f,
            Hold = new GunHold
            {
                Butt = new(0f, -0.028f, 0.366f), Eye = new(0f, 0.095f, 0.250f),
                Right = GunHold.Hand(new(0.009f, 0.008f, 0.062f), new(0.30f, -0.26f, -0.91f), new(-0.93f, 0f, -0.35f)),
                Left = GunHold.Hand(new(0.002f, -0.006f, -0.240f), new(0.62f, 0.28f, -0.73f), new(0.12f, 0.95f, 0.25f), left: true),
                Magazine = GunHold.Hand(new(-0.012f, -0.050f, -0.108f), new(0.10f, 0.35f, -0.93f), new(1f, 0f, 0f), left: true),
            },
        },
        new GunModel
        {
            Kind = WeaponKind.Shotgun, Name = "pompali", ShellDelay = 0.50f, // Pompa geri çekilince
            Muzzle = new(0f, 0.049f, -0.7665f), Port = new(0.015f, 0.040f, -0.205f), Kick = 0.95f, FlashSize = 1.9f, ShellSize = 1.9f,
            Hold = new GunHold
            {
                Butt = new(0f, -0.065f, 0.385f), Eye = new(0f, 0.067f, 0.271f), // Dipçiği kısa: omuzla arası boştur.
                Right = GunHold.Hand(new(0.007f, -0.002f, 0.058f), new(0.30f, -0.26f, -0.91f), new(-0.93f, 0f, -0.35f)),
                Left = GunHold.Hand(new(0.002f, -0.022f, -0.330f), new(0.62f, 0.28f, -0.73f), new(0.12f, 0.95f, 0.25f), left: true),
                Magazine = GunHold.Hand(new(-0.004f, -0.008f, -0.134f), new(0.30f, 0.20f, -0.93f), new(0.75f, 0.66f, 0f), left: true),
            },
        },
        new GunModel
        {
            Kind = WeaponKind.Lmg, Name = "agir",
            Muzzle = new(0f, 0.090f, -0.647f), Port = new(0.030f, 0.060f, -0.150f), Kick = 0.38f, FlashSize = 1.5f, ShellSize = 1.4f,
            Hold = new GunHold
            {
                Butt = new(0f, 0.045f, 0.373f), Eye = new(0f, 0.164f, 0.256f),
                Right = GunHold.Hand(new(0.007f, -0.008f, 0.068f), new(0.30f, -0.26f, -0.91f), new(-0.93f, 0f, -0.35f)),
                Left = GunHold.Hand(new(-0.012f, -0.018f, -0.246f), new(0.10f, 0.20f, -0.97f), new(1f, 0f, 0f), left: true), // Öndeki dik tutamak
                Magazine = GunHold.Hand(new(-0.056f, -0.004f, -0.080f), new(0.10f, 0.35f, -0.93f), new(1f, 0f, 0f), left: true),
            },
        },
    ];
}
