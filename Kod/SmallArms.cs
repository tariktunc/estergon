namespace Estergon;

/// <summary>
/// Sonradan gelen hafif makinelilerin ve tabancaların sayıları. Ölçü PARS ile ATMACA'dır: hafif makineli yakında kazanır, elli metrede kaybeder;
/// tabanca ana silahın yerini tutmaz, ama kafaya giden mermisi işe yarar.
/// </summary>
public static class SmallArms
{
    public static readonly WeaponSpec[] All =
    [
        // ---------------------------------------------------------------- Hafif makineli

        // Yerli: dört mermiyle yakında en çabuk öldüren, uzağa hiç gitmez.
        new()
        {
            Kind = WeaponKind.Tazi, Class = GunClass.Smg, Native = true, Name = Names.Tazi, Hint = "Yerli, yakında çok sert",
            MagazineSize = 30, StartReserve = 120, FireInterval = 60f / 720f, ReloadTime = 2f,
            NearDamage = 26f, FarDamage = 12f, FalloffStart = 11f, FalloffEnd = 36f, HeadMultiplier = 1.6f,
            AimTime = 0.15f, AimZoom = 0.76f, Mobility = 1.07f, Sound = (0.93f, 0f), Voice = WeaponKind.Smg,
        },
        // Yerli: tüfeğe en yakın olanı; orta uzaklıkta da tutunur, ötekilerden ağırdır.
        new()
        {
            Kind = WeaponKind.Karakulak, Class = GunClass.Smg, Native = true, Name = Names.Karakulak, Hint = "Yerli, orta mesafeye de yeter",
            MagazineSize = 30, StartReserve = 150, FireInterval = 60f / 670f, ReloadTime = 2.1f,
            NearDamage = 26f, FarDamage = 15f, FalloffStart = 18f, FalloffEnd = 52f, HeadMultiplier = 1.8f,
            AimTime = 0.16f, AimZoom = 0.7f, Mobility = 1.03f, Sound = (0.81f, 0.5f), Voice = WeaponKind.Smg,
        },
        // En hafifi, en çabuk nişan alanı.
        new()
        {
            Kind = WeaponKind.Ari, Class = GunClass.Smg, Name = Names.Ari, Hint = "En hafif, çok hızlı atar",
            MagazineSize = 28, StartReserve = 140, FireInterval = 60f / 1000f, ReloadTime = 1.6f,
            NearDamage = 18f, FarDamage = 9f, FalloffStart = 10f, FalloffEnd = 30f, HeadMultiplier = 1.7f,
            AimTime = 0.11f, AimZoom = 0.78f, Mobility = 1.13f, Sound = (1.12f, 0f), Voice = WeaponKind.Smg,
        },
        // Zırh delen küçük mermi: hasarı uzakta az düşer.
        new()
        {
            Kind = WeaponKind.Cevik, Class = GunClass.Smg, Name = Names.Cevik, Hint = "Uzakta gücünü korur",
            MagazineSize = 35, StartReserve = 140, FireInterval = 60f / 850f, ReloadTime = 2.3f,
            NearDamage = 20f, FarDamage = 15f, FalloffStart = 18f, FalloffEnd = 55f, HeadMultiplier = 2f,
            AimTime = 0.15f, AimZoom = 0.68f, Mobility = 1.05f, Sound = (1.06f, 0f), Voice = WeaponKind.Smg,
        },
        // Susturuculu: BAYKUŞ gibi uzaktan duyulmaz.
        new()
        {
            Kind = WeaponKind.Golge, Class = GunClass.Smg, Name = Names.Golge, Hint = "Susturuculu, hafif",
            MagazineSize = 25, StartReserve = 100, FireInterval = 60f / 780f, ReloadTime = 2.2f,
            NearDamage = 22f, FarDamage = 13f, FalloffStart = 16f, FalloffEnd = 46f, HeadMultiplier = 1.9f,
            AimTime = 0.14f, AimZoom = 0.68f, Mobility = 1.08f, Sound = (1.42f, -2.5f), Voice = WeaponKind.Smg, Carry = 0.4f,
        },
        // Burun buruna mermi yağdırır, koşarak girilir.
        new()
        {
            Kind = WeaponKind.Kasirga, Class = GunClass.Smg, Name = Names.Kasirga, Hint = "Burun buruna mermi yağdırır",
            MagazineSize = 30, StartReserve = 150, FireInterval = 60f / 980f, ReloadTime = 1.9f,
            NearDamage = 20f, FarDamage = 7f, FalloffStart = 7f, FalloffEnd = 22f, HeadMultiplier = 1.5f,
            AimTime = 0.12f, AimZoom = 0.84f, Mobility = 1.12f, Sound = (1.19f, 0.5f), Voice = WeaponKind.Smg,
        },
        // Ağır mermi, yavaş atış; kafaya iki.
        new()
        {
            Kind = WeaponKind.Poyraz, Class = GunClass.Smg, Name = Names.Poyraz, Hint = "Ağır mermi, yavaş atar",
            MagazineSize = 25, StartReserve = 100, FireInterval = 60f / 600f, ReloadTime = 2.4f,
            NearDamage = 31f, FarDamage = 15f, FalloffStart = 13f, FalloffEnd = 42f, HeadMultiplier = 1.9f,
            AimTime = 0.16f, AimZoom = 0.74f, Mobility = 1.04f, Sound = (0.76f, 1f), Voice = WeaponKind.Smg,
        },
        // Elli mermi: birkaç rakibe yeter, doldurması uzundur.
        new()
        {
            Kind = WeaponKind.Lodos, Class = GunClass.Smg, Name = Names.Lodos, Hint = "Elli mermi, uzun doldurur",
            MagazineSize = 50, StartReserve = 150, FireInterval = 60f / 880f, ReloadTime = 3.1f,
            NearDamage = 20f, FarDamage = 11f, FalloffStart = 14f, FalloffEnd = 42f, HeadMultiplier = 1.5f,
            AimTime = 0.17f, AimZoom = 0.7f, Mobility = 1.02f, Sound = (1.26f, 0.5f), Voice = WeaponKind.Smg,
        },

        // ---------------------------------------------------------------- Tabanca

        // Yerli ve varsayılan: bol mermi, çabuk çekilir.
        new()
        {
            Kind = WeaponKind.Sahbaz, Class = GunClass.Pistol, Native = true, Name = Names.Sahbaz, Hint = "Yerli, bol mermi, çabuk çekilir",
            MagazineSize = 18, StartReserve = 54, FireInterval = 0.145f, HoldInterval = 0.18f, ReloadTime = 1.4f, DrawTime = 0.38f,
            NearDamage = 27f, FarDamage = 15f, FalloffStart = 14f, FalloffEnd = 40f, HeadMultiplier = 2.5f,
            AimTime = 0.12f, AimZoom = 0.84f, Mobility = 1.07f, Sound = (1.06f, 0f), Voice = WeaponKind.Pistol,
        },
        // Yedi mermi: yakında kafadan tek, gövdeden iki. Ağır, geç çekilir.
        new()
        {
            Kind = WeaponKind.Balaban, Class = GunClass.Pistol, Name = Names.Balaban, Hint = "Ağır, yakında kafadan tek mermi",
            MagazineSize = 7, StartReserve = 28, FireInterval = 0.42f, HoldInterval = 0.5f, ReloadTime = 2.1f, DrawTime = 0.6f,
            NearDamage = 56f, FarDamage = 34f, FalloffStart = 12f, FalloffEnd = 38f, HeadMultiplier = 2.1f,
            AimTime = 0.2f, AimZoom = 0.8f, Mobility = 1f, Sound = (0.72f, 1.5f), Voice = WeaponKind.Pistol,
        },
        // Üç mermiyle öldürür, yavaş atar.
        new()
        {
            Kind = WeaponKind.Cavus, Class = GunClass.Pistol, Name = Names.Cavus, Hint = "Yakında üç mermi yeter",
            MagazineSize = 13, StartReserve = 39, FireInterval = 0.19f, HoldInterval = 0.23f, ReloadTime = 1.7f, DrawTime = 0.45f,
            NearDamage = 35f, FarDamage = 17f, FalloffStart = 9f, FalloffEnd = 36f, HeadMultiplier = 2.2f,
            AimTime = 0.13f, AimZoom = 0.84f, Mobility = 1.05f, Sound = (0.885f, 0f), Voice = WeaponKind.Pistol,
        },
        // Uzakta en güveniliri.
        new()
        {
            Kind = WeaponKind.Kuzgun, Class = GunClass.Pistol, Name = Names.Kuzgun, Hint = "Uzakta da gücünü korur",
            MagazineSize = 13, StartReserve = 26, FireInterval = 0.17f, HoldInterval = 0.21f, ReloadTime = 1.8f, DrawTime = 0.45f,
            NearDamage = 31f, FarDamage = 25f, FalloffStart = 20f, FalloffEnd = 60f, HeadMultiplier = 2.4f,
            AimTime = 0.14f, AimZoom = 0.76f, Mobility = 1.05f, Sound = (1.13f, 0.5f), Voice = WeaponKind.Pistol,
        },
        // Basılı tutunca tarar; şarjörü bir saniyede biter.
        new()
        {
            Kind = WeaponKind.Demir, Class = GunClass.Pistol, Name = Names.Demir, Hint = "Otomatik, şarjörü çabuk biter",
            MagazineSize = 12, StartReserve = 36, FireInterval = 60f / 780f, ReloadTime = 2.2f, DrawTime = 0.45f,
            NearDamage = 20f, FarDamage = 9f, FalloffStart = 8f, FalloffEnd = 26f, HeadMultiplier = 1.8f,
            AimTime = 0.14f, AimZoom = 0.86f, Mobility = 1.05f, Sound = (1.2f, 0.5f), Voice = WeaponKind.Pistol,
        },
        // Toplu: altı fişek tek tek dolar; uzakta da sert.
        new()
        {
            Kind = WeaponKind.Altipatlar, Class = GunClass.Pistol, Name = Names.Altipatlar, Hint = "Altı fişek, yavaş ve çok sert",
            MagazineSize = 6, StartReserve = 24, FireInterval = 0.6f, ReloadTime = 2.83f, ShellTime = 0.30f, ShellEntry = 0.73f, DrawTime = 0.55f,
            NearDamage = 68f, FarDamage = 52f, FalloffStart = 22f, FalloffEnd = 60f, HeadMultiplier = 2f,
            AimTime = 0.22f, AimZoom = 0.76f, Mobility = 0.99f, Sound = (0.62f, 1.5f), Voice = WeaponKind.Pistol,
        },
        // Yerli: hızlı atar, şarjörü çabuk değişir.
        new()
        {
            Kind = WeaponKind.Kerkenez, Class = GunClass.Pistol, Native = true, Name = Names.Kerkenez, Hint = "Yerli, hızlı atar",
            MagazineSize = 17, StartReserve = 51, FireInterval = 0.13f, HoldInterval = 0.165f, ReloadTime = 1.35f, DrawTime = 0.42f,
            NearDamage = 26f, FarDamage = 13f, FalloffStart = 11f, FalloffEnd = 34f, HeadMultiplier = 2.4f,
            AimTime = 0.13f, AimZoom = 0.84f, Mobility = 1.07f, Sound = (0.94f, 0f), Voice = WeaponKind.Pistol,
        },
        // En hafifi; çok mermiyle, zayıf vurur.
        new()
        {
            Kind = WeaponKind.Serce, Class = GunClass.Pistol, Name = Names.Serce, Hint = "En hafif, zayıf vurur",
            MagazineSize = 20, StartReserve = 100, FireInterval = 0.125f, HoldInterval = 0.155f, ReloadTime = 1.3f, DrawTime = 0.36f,
            NearDamage = 22f, FarDamage = 12f, FalloffStart = 11f, FalloffEnd = 34f, HeadMultiplier = 2.3f,
            AimTime = 0.11f, AimZoom = 0.86f, Mobility = 1.11f, Sound = (1.27f, 1f), Voice = WeaponKind.Pistol,
        },
        // Susturuculu: uzaktan duyulmaz, az mermi taşır.
        new()
        {
            Kind = WeaponKind.Pusat, Class = GunClass.Pistol, Name = Names.Pusat, Hint = "Susturuculu, on iki mermi",
            MagazineSize = 12, StartReserve = 24, FireInterval = 0.175f, HoldInterval = 0.21f, ReloadTime = 1.8f, DrawTime = 0.45f,
            NearDamage = 34f, FarDamage = 19f, FalloffStart = 11f, FalloffEnd = 38f, HeadMultiplier = 2.2f,
            AimTime = 0.13f, AimZoom = 0.82f, Mobility = 1.05f, Sound = (1.45f, -2.5f), Voice = WeaponKind.Pistol, Carry = 0.4f,
        },
        // Yirmi mermi, uzağa düz gider.
        new()
        {
            Kind = WeaponKind.Kirlangic, Class = GunClass.Pistol, Name = Names.Kirlangic, Hint = "Yirmi mermi, uzağa düz gider",
            MagazineSize = 20, StartReserve = 60, FireInterval = 0.155f, HoldInterval = 0.19f, ReloadTime = 1.9f, DrawTime = 0.42f,
            NearDamage = 26f, FarDamage = 20f, FalloffStart = 18f, FalloffEnd = 55f, HeadMultiplier = 2.2f,
            AimTime = 0.13f, AimZoom = 0.8f, Mobility = 1.08f, Sound = (1.34f, 1f), Voice = WeaponKind.Pistol,
        },
        // Koşarken atılır: çok hızlı, yalnız yakında.
        new()
        {
            Kind = WeaponKind.Cekirge, Class = GunClass.Pistol, Name = Names.Cekirge, Hint = "Çok hızlı, yalnız yakında",
            MagazineSize = 24, StartReserve = 72, FireInterval = 0.105f, HoldInterval = 0.125f, ReloadTime = 2f, DrawTime = 0.45f,
            NearDamage = 25f, FarDamage = 9f, FalloffStart = 7f, FalloffEnd = 24f, HeadMultiplier = 1.8f,
            AimTime = 0.15f, AimZoom = 0.88f, Mobility = 1.09f, Sound = (0.83f, 0f), Voice = WeaponKind.Pistol,
        },
        // İki elde iki tabanca: otuz mermi, en uzun doldurma.
        new()
        {
            Kind = WeaponKind.Ikizler, Class = GunClass.Pistol, Name = Names.Ikizler, Hint = "Çift tabanca, otuz mermi",
            MagazineSize = 30, StartReserve = 90, FireInterval = 0.12f, HoldInterval = 0.14f, ReloadTime = 3.2f, DrawTime = 0.6f,
            NearDamage = 27f, FarDamage = 13f, FalloffStart = 9f, FalloffEnd = 30f, HeadMultiplier = 2f,
            AimTime = 0.2f, AimZoom = 0.9f, Mobility = 1.02f, Sound = (0.78f, 0f), Voice = WeaponKind.Pistol,
        },
    ];
}
