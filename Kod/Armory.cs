namespace Estergon;

/// <summary>
/// Sonradan gelen on beş ana silahın sayıları. Ölçü ilk altı silahtır: her yeni silah bir yanıyla öne çıkar, bir yanıyla geride kalır.
/// Mermi nişan alınan yere gider; yalnız dürbünsüz atan keskin nişancı sapar.
/// </summary>
public static class Armory
{
    /// <summary>Keskin nişancının dürbünsüz sapması (derece).</summary>
    private const float Blind = 3f;

    /// <summary>WeaponKind sırasıyla.</summary>
    public static readonly WeaponSpec[] All =
    [
        // Yerli ve varsayılan: otuz metreye kadar üç mermiyle öldürür, ama yavaş atar ve şarjörü yirmi mermidir.
        new()
        {
            Kind = WeaponKind.Mehmetcik, Class = GunClass.Rifle, Native = true, Name = Names.Mehmetcik, Hint = "Yerli, yirmi sert mermi",
            MagazineSize = 20, StartReserve = 100, FireInterval = 60f / 420f, ReloadTime = 2.5f,
            NearDamage = 35f, FarDamage = 27f, FalloffStart = 32f, FalloffEnd = 80f, HeadMultiplier = 2.3f,
            AimTime = 0.23f, AimZoom = 0.6f, Mobility = 0.94f, Sound = (0.84f, 1f), Voice = WeaponKind.Carbine,
        },
        // ---------------------------------------------------------------- Tüfekler

        // Sert ve tepmeli: 40 metreye kadar kafaya tek mermi, gövdede karabinadan yavaş.
        new()
        {
            Kind = WeaponKind.Kaplan, Class = GunClass.Rifle, Name = Names.Kaplan, Hint = "Sert, yakında kafadan tek mermi",
            MagazineSize = 30, StartReserve = 90, FireInterval = 60f / 560f, ReloadTime = 2.5f,
            NearDamage = 32f, FarDamage = 23f, FalloffStart = 36f, FalloffEnd = 80f, HeadMultiplier = 3.2f,
            AimTime = 0.22f, AimZoom = 0.7f, Mobility = 0.95f, Sound = (0.93f, 1f), Voice = WeaponKind.Rifle,
        },
        // Hızlı atan dengeli karabina: yakında BOZKURT'tan çabuk, uzakta ondan zayıf.
        new()
        {
            Kind = WeaponKind.Sahin, Class = GunClass.Rifle, Name = Names.Sahin, Hint = "Karabina, hızlı atar",
            MagazineSize = 30, StartReserve = 120, FireInterval = 60f / 700f, ReloadTime = 2.4f,
            NearDamage = 25f, FarDamage = 16f, FalloffStart = 22f, FalloffEnd = 60f, HeadMultiplier = 2f,
            AimTime = 0.2f, AimZoom = 0.62f, Mobility = 0.99f, Sound = (1.07f, 0f), Voice = WeaponKind.Carbine,
        },
        // Susturuculu: uzaktan duyulmaz, haritada göstermez; bedeli az mermi.
        new()
        {
            Kind = WeaponKind.Baykus, Class = GunClass.Rifle, Name = Names.Baykus, Hint = "Susturuculu, az mermi",
            MagazineSize = 20, StartReserve = 80, FireInterval = 60f / 600f, ReloadTime = 2.2f,
            NearDamage = 28f, FarDamage = 19f, FalloffStart = 30f, FalloffEnd = 75f, HeadMultiplier = 2.2f,
            AimTime = 0.19f, AimZoom = 0.64f, Mobility = 1f, Sound = (1.33f, -2f), Voice = WeaponKind.Smg, Carry = 0.4f,
        },
        // Hafif ve bol mermili, ama mermisi zayıf.
        new()
        {
            Kind = WeaponKind.Cakal, Class = GunClass.Rifle, Name = Names.Cakal, Hint = "Hafif, bol mermi",
            MagazineSize = 35, StartReserve = 140, FireInterval = 60f / 690f, ReloadTime = 2.2f,
            NearDamage = 23f, FarDamage = 14f, FalloffStart = 22f, FalloffEnd = 55f, HeadMultiplier = 2.3f,
            AimTime = 0.16f, AimZoom = 0.7f, Mobility = 1.04f, Sound = (1.16f, 0f), Voice = WeaponKind.Carbine,
        },
        // Tüfeklerin en hızlısı: kısa seride öldürür, şarjörü çabuk biter.
        new()
        {
            Kind = WeaponKind.Turna, Class = GunClass.Rifle, Name = Names.Turna, Hint = "Çok hızlı, kısa atış ister",
            MagazineSize = 25, StartReserve = 125, FireInterval = 60f / 940f, ReloadTime = 2.6f,
            NearDamage = 22f, FarDamage = 12f, FalloffStart = 20f, FalloffEnd = 48f, HeadMultiplier = 1.9f,
            AimTime = 0.18f, AimZoom = 0.66f, Mobility = 0.98f, Sound = (0.86f, 0f), Voice = WeaponKind.Smg,
        },
        // Yarı dürbünlü: orta uzaklıkta üç mermi, ağırca.
        new()
        {
            Kind = WeaponKind.Vasak, Class = GunClass.Rifle, Name = Names.Vasak, Hint = "Yarı dürbünlü, orta mesafe",
            MagazineSize = 30, StartReserve = 90, FireInterval = 60f / 400f, ReloadTime = 2.8f,
            NearDamage = 35f, FarDamage = 26f, FalloffStart = 44f, FalloffEnd = 85f, HeadMultiplier = 2.4f,
            AimTime = 0.26f, AimZoom = 0.46f, Mobility = 0.94f, Sound = (1.1f, 0f), Voice = WeaponKind.Rifle,
        },
        // Dürbünlü: hızlı atan tüfeklerin en uzağa gideni; nişanı ve doldurması yavaş.
        new()
        {
            Kind = WeaponKind.Lacin, Class = GunClass.Rifle, Name = Names.Lacin, Hint = "Dürbünlü, uzakta dengeli",
            MagazineSize = 30, StartReserve = 90, FireInterval = 60f / 620f, ReloadTime = 3f,
            NearDamage = 28f, FarDamage = 21f, FalloffStart = 50f, FalloffEnd = 100f, HeadMultiplier = 2.2f,
            AimTime = 0.28f, AimZoom = 0.36f, Mobility = 0.93f, Sound = (0.92f, 0f), Voice = WeaponKind.Carbine,
        },

        // ---------------------------------------------------------------- Keskin nişancılar

        // Hafif: hızlı koşar, çabuk nişan alır; gövdeye iki mermi ister.
        new()
        {
            Kind = WeaponKind.Simsek, Class = GunClass.Sniper, Name = Names.Simsek, Hint = "Hafif nişancı, gövdede iki",
            MagazineSize = 10, StartReserve = 40, FireInterval = 1.05f, ReloadTime = 2.5f,
            NearDamage = 80f, FarDamage = 72f, FalloffStart = 40f, FalloffEnd = 90f, HeadMultiplier = 2.5f, LegMultiplier = 0.8f,
            HipSpread = Blind, AimTime = 0.2f, AimZoom = 0.28f, Mobility = 1.08f, Sound = (1.14f, 0f), Voice = WeaponKind.Sniper,
        },
        // Ağır: bacağa gelen de neredeyse öldürür, dürbünü en uzağı görür; taşıyanı yavaşlatır.
        new()
        {
            Kind = WeaponKind.Yildirim, Class = GunClass.Sniper, Name = Names.Yildirim, Hint = "Ağır nişancı, tek atış",
            MagazineSize = 8, StartReserve = 24, FireInterval = 1.5f, ReloadTime = 3.6f,
            NearDamage = 145f, FarDamage = 140f, FalloffStart = 60f, FalloffEnd = 120f, HeadMultiplier = 2.5f, LegMultiplier = 0.65f,
            HipSpread = Blind + 1f, AimTime = 0.35f, AimZoom = 0.18f, Mobility = 0.85f, Sound = (0.84f, 1f), Voice = WeaponKind.Sniper,
        },
        // Yarı otomatik, az mermili: ıskalayanın ikinci atışı çabuk gelir, ama en ağırı budur.
        new()
        {
            Kind = WeaponKind.Akinci, Class = GunClass.Sniper, Name = Names.Akinci, Hint = "Yarı otomatik, çok ağır",
            MagazineSize = 10, StartReserve = 30, FireInterval = 0.65f, ReloadTime = 3.4f,
            NearDamage = 104f, FarDamage = 100f, FalloffStart = 40f, FalloffEnd = 90f, HeadMultiplier = 2.5f, LegMultiplier = 0.52f,
            HipSpread = Blind + 2f, AimTime = 0.42f, AimZoom = 0.26f, Mobility = 0.82f, Sound = (0.84f, 1.5f), Voice = WeaponKind.Rifle,
        },
        // Yarı otomatik, bol mermili: AKINCI'dan yavaş atar, ondan biraz hafiftir.
        new()
        {
            Kind = WeaponKind.Sipahi, Class = GunClass.Sniper, Name = Names.Sipahi, Hint = "Yarı otomatik, bol mermi",
            MagazineSize = 20, StartReserve = 40, FireInterval = 0.9f, ReloadTime = 4f,
            NearDamage = 106f, FarDamage = 101f, FalloffStart = 40f, FalloffEnd = 90f, HeadMultiplier = 2.5f, LegMultiplier = 0.52f,
            HipSpread = Blind + 2f, AimTime = 0.38f, AimZoom = 0.3f, Mobility = 0.87f, Sound = (0.92f, 0.5f), Voice = WeaponKind.Sniper,
        },

        // Yerli: en ağırı ve en yavaşı. Gövdede her uzaklıkta tek; ıskalarsan iki saniye beklersin.
        new()
        {
            Kind = WeaponKind.Tufan, Class = GunClass.Sniper, Native = true, Name = Names.Tufan, Hint = "Yerli, en ağır, gövdede hep tek",
            MagazineSize = 10, StartReserve = 20, FireInterval = 2f, ReloadTime = 4.2f,
            NearDamage = 150f, FarDamage = 148f, FalloffStart = 60f, FalloffEnd = 120f, HeadMultiplier = 2.5f, LegMultiplier = 0.62f,
            HipSpread = Blind + 2f, AimTime = 0.45f, AimZoom = 0.15f, Mobility = 0.77f, Sound = (0.74f, 1f), Voice = WeaponKind.Sniper,
        },

        // ---------------------------------------------------------------- Pompalılar (hasar tek saçmanındır)

        // Yerli: şarjörlü ve yarı otomatik. Üç adımda tek atış, sekiz metreye kadar iki; beş atışta biter ama şarjörü çabuk değişir.
        new()
        {
            Kind = WeaponKind.Tokmak, Class = GunClass.Shotgun, Native = true, Name = Names.Tokmak, Hint = "Yerli, şarjörlü, seri atar",
            MagazineSize = 5, StartReserve = 25, FireInterval = 0.42f, HoldInterval = 0.5f, ReloadTime = 2.6f, Pellets = Blast.Count, Spray = 1.2f,
            NearDamage = 14f, FarDamage = 3f, FalloffStart = 3f, FalloffEnd = 12f, HeadMultiplier = 1.4f,
            AimTime = 0.22f, AimZoom = 0.8f, Mobility = 0.95f, Sound = (1.22f, 0f), Voice = WeaponKind.Shotgun,
        },
        // Yerli: hafif pompalı. ARSLAN'dan sert vurur, bir fişek az taşır.
        new()
        {
            Kind = WeaponKind.Balta, Class = GunClass.Shotgun, Native = true, Name = Names.Balta, Hint = "Yerli, hafif, yakında çok sert",
            MagazineSize = 5, StartReserve = 25, FireInterval = 0.98f, ReloadTime = 2.8f, Pellets = Blast.Count, Spray = 0.95f, ShellTime = 0.45f,
            NearDamage = 17f, FarDamage = 3f, FalloffStart = 5f, FalloffEnd = 14f, HeadMultiplier = 1.4f,
            AimTime = 0.17f, AimZoom = 0.8f, Mobility = 1.04f, Sound = (1.06f, 0.5f), Voice = WeaponKind.Shotgun,
        },
        // Yerli: iki borudan on dört fişek; kurması yavaştır, boşalınca doldurması uzun sürer.
        new()
        {
            Kind = WeaponKind.Sesper, Class = GunClass.Shotgun, Native = true, Name = Names.Sesper, Hint = "Yerli, on dört fişek, yavaş kurar",
            MagazineSize = 14, StartReserve = 28, FireInterval = 1.25f, ReloadTime = 6.15f, Pellets = Blast.Count, Spray = 0.9f, ShellTime = 0.4f,
            NearDamage = 14f, FarDamage = 4f, FalloffStart = 6f, FalloffEnd = 18f, HeadMultiplier = 1.4f,
            AimTime = 0.25f, AimZoom = 0.78f, Mobility = 0.91f, Sound = (0.87f, 1f), Voice = WeaponKind.Shotgun,
        },

        // Dar saçar ve uzağa gider; atışlarının arası uzundur.
        new()
        {
            Kind = WeaponKind.Kocbasi, Class = GunClass.Shotgun, Name = Names.Kocbasi, Hint = "Dar saçar, uzağa gider",
            MagazineSize = 8, StartReserve = 32, FireInterval = 1.05f, ReloadTime = 4.55f, Pellets = Blast.Count, Spray = 0.75f, ShellTime = 0.5f,
            NearDamage = 13f, FarDamage = 5f, FalloffStart = 7f, FalloffEnd = 22f, HeadMultiplier = 1.4f,
            AimTime = 0.2f, AimZoom = 0.76f, Mobility = 0.98f, Sound = (0.93f, 1f), Voice = WeaponKind.Shotgun,
        },
        // Tek atışı öldürmez, ama ardı ardına atar.
        new()
        {
            Kind = WeaponKind.Gurz, Class = GunClass.Shotgun, Name = Names.Gurz, Hint = "Seri atar, iki atış ister",
            MagazineSize = 7, StartReserve = 28, FireInterval = 0.34f, HoldInterval = 0.42f, ReloadTime = 4.05f, Pellets = Blast.Count, Spray = 1.1f, ShellTime = 0.5f,
            NearDamage = 9f, FarDamage = 3f, FalloffStart = 5f, FalloffEnd = 16f, HeadMultiplier = 1.4f,
            AimTime = 0.19f, AimZoom = 0.8f, Mobility = 0.97f, Sound = (1.14f, 0f), Voice = WeaponKind.Shotgun,
        },
        // Kısa çifte: iki fişek, burun buruna en güçlüsü; sekiz metrede biter.
        new()
        {
            Kind = WeaponKind.Topuz, Class = GunClass.Shotgun, Name = Names.Topuz, Hint = "Çifte: iki fişek, burun buruna",
            MagazineSize = 2, StartReserve = 24, FireInterval = 0.25f, ReloadTime = 1.55f, Pellets = Blast.Count, Spray = 1.6f, ShellTime = 0.5f, DrawTime = 0.5f,
            NearDamage = 22f, FarDamage = 2f, FalloffStart = 3f, FalloffEnd = 11f, HeadMultiplier = 1.4f,
            AimTime = 0.14f, AimZoom = 0.84f, Mobility = 1.1f, Sound = (0.82f, 1f), Voice = WeaponKind.Shotgun,
        },

        // ---------------------------------------------------------------- Makineli tüfek

        // ŞAHİ'den sert ve uzağa gider; ondan da ağırdır.
        new()
        {
            Kind = WeaponKind.Balyemez, Class = GunClass.Lmg, Name = Names.Balyemez, Hint = "Çok ağır, uzağa da sert",
            MagazineSize = 100, StartReserve = 200, FireInterval = 60f / 600f, ReloadTime = 5.2f,
            NearDamage = 29f, FarDamage = 20f, FalloffStart = 38f, FalloffEnd = 85f, HeadMultiplier = 1.8f,
            AimTime = 0.42f, AimZoom = 0.68f, Mobility = 0.84f, Sound = (0.86f, 0.5f), Voice = WeaponKind.Lmg,
        },
    ];
}
