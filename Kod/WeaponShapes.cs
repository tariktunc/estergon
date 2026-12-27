using Godot;

namespace Estergon;

/// <summary>Silahların yandan siluetleri: oyundaki modellerden çıkarıldı, genişlik 100 birimdir, namlu sağa bakar.</summary>
public static class WeaponShapes
{
    private static readonly Vector2[] Carbine =
    [
        new(100f, 10.1f), new(97.6f, 9.8f), new(97.6f, 6.7f), new(61.9f, 6.7f), new(61.8f, 4.3f), new(59.8f, 3f), new(58.3f, 3.4f), new(57.2f, 0f),
        new(52.6f, 0f), new(51.1f, 4.9f), new(45.8f, 4.9f), new(45.7f, 7.2f), new(36.4f, 6.7f), new(34.8f, 8.5f), new(7.1f, 8.4f), new(7.1f, 12.8f),
        new(2.2f, 9.4f), new(2.2f, 8.4f), new(0.4f, 8.4f), new(0f, 26.8f), new(5.6f, 27f), new(5.6f, 24.8f), new(4.1f, 23.6f), new(3.8f, 18.7f),
        new(5.6f, 15.7f), new(12.4f, 15.6f), new(13.8f, 16.4f), new(13f, 18.2f), new(6.1f, 24.6f), new(6.1f, 27f), new(7.1f, 27f), new(17.2f, 18.5f),
        new(22f, 17.4f), new(23.7f, 18.2f), new(23.9f, 17f), new(27.7f, 16.2f), new(27.8f, 14.4f), new(32f, 14.4f), new(32f, 15.7f), new(34.5f, 15.7f),
        new(36.2f, 17.4f), new(36.6f, 19.7f), new(31.1f, 29.6f), new(39.2f, 33.2f), new(39f, 31.4f), new(42.8f, 22.9f), new(47.3f, 23.5f), new(47.3f, 22.6f),
        new(44.4f, 21.5f), new(44.4f, 19f), new(46.3f, 18.1f), new(46.9f, 20.2f), new(47.9f, 18f), new(50.1f, 18f), new(51.1f, 21.4f), new(47.8f, 22.6f),
        new(47.8f, 23.4f), new(52.2f, 22.8f), new(54.1f, 34.2f), new(56.3f, 39.1f), new(64.6f, 36.3f), new(61.6f, 22f), new(62f, 16.2f), new(63.1f, 14.8f),
        new(69.9f, 14.3f), new(71.4f, 15.6f), new(74f, 22.4f), new(75.4f, 23.6f), new(76.4f, 21.7f), new(80.9f, 18.9f), new(82.7f, 18.8f), new(84.7f, 16.5f),
        new(89.3f, 16.4f), new(91.1f, 18.2f), new(92.3f, 15.1f), new(97f, 15.5f), new(97.6f, 12.1f), new(99.8f, 11.9f),
    ];

    private static readonly Vector2[] Smg =
    [
        new(0f, 21.2f), new(0.8f, 22f), new(2.4f, 22.3f), new(2.4f, 16.2f), new(3.5f, 16.2f), new(8.2f, 10.9f), new(12.5f, 8.8f), new(29.4f, 8.8f),
        new(29.6f, 10.4f), new(30.6f, 11.2f), new(46f, 11f), new(46f, 12f), new(48f, 12f), new(48.1f, 13.2f), new(48.8f, 13.3f), new(49.5f, 14.3f),
        new(49.7f, 25.7f), new(51.2f, 28.1f), new(52.8f, 28.3f), new(52.8f, 40.2f), new(58.1f, 40.2f), new(58.1f, 28.3f), new(58.7f, 28.2f), new(58.4f, 17.9f),
        new(58.8f, 17.8f), new(58.8f, 13.6f), new(60.8f, 13.3f), new(60.8f, 15.4f), new(61.4f, 15.4f), new(61.5f, 14f), new(62.2f, 13.3f), new(82.8f, 13.2f),
        new(82.9f, 12.8f), new(86.1f, 12.8f), new(86.2f, 11.4f), new(90.1f, 11.3f), new(90.4f, 10.1f), new(100f, 10.1f), new(100f, 7.7f), new(90.4f, 7.7f),
        new(90.1f, 6.4f), new(87.2f, 6.4f), new(87.2f, 3.4f), new(85.7f, 3.4f), new(85.5f, 1.5f), new(83.8f, 0.6f), new(82.4f, 0.8f), new(81.4f, 1.5f),
        new(81.1f, 4f), new(72.6f, 3.9f), new(72.7f, 1.2f), new(70.2f, 1.2f), new(70.1f, 3.8f), new(51.8f, 3.4f), new(40.8f, 4.2f), new(39f, 3.9f),
        new(38.9f, 1.7f), new(38.1f, 0.6f), new(35.4f, 0f), new(34f, 0.6f), new(33.3f, 1.5f), new(33.1f, 3.7f), new(32.5f, 3.8f), new(32.5f, 5.8f),
        new(1.5f, 5.7f), new(0f, 7.4f),
    ];

    private static readonly Vector2[] Sniper =
    [
        new(0.4f, 22.1f), new(12.7f, 22.7f), new(13.9f, 20.4f), new(23f, 19.4f), new(29.6f, 21.1f), new(30.9f, 16f), new(32.8f, 14.5f), new(34f, 14.6f),
        new(35f, 17.1f), new(35.6f, 17.1f), new(35.8f, 15f), new(39.1f, 14.6f), new(39.4f, 17f), new(40.3f, 17f), new(40.4f, 15.4f), new(41f, 15.4f),
        new(41f, 17.9f), new(48.3f, 17.4f), new(48.4f, 13.9f), new(73f, 13.3f), new(74.8f, 13.8f), new(74.9f, 13.2f), new(80.1f, 12.9f), new(80.3f, 10.8f),
        new(100f, 10.9f), new(100f, 8.4f), new(53.3f, 8.2f), new(52.8f, 7.1f), new(47.6f, 7.1f), new(47.5f, 8.4f), new(41.8f, 8.4f), new(41.8f, 7.6f),
        new(47.3f, 7.6f), new(47.4f, 6.2f), new(64.6f, 6.7f), new(64.6f, 2.2f), new(52.2f, 2.2f), new(51.6f, 2.8f), new(51f, 0.7f), new(48.9f, 0.6f),
        new(48.6f, 2.4f), new(36.1f, 2.4f), new(35.3f, 0.1f), new(32.1f, 0.1f), new(31.6f, 2f), new(28.9f, 2.2f), new(28.9f, 6.7f), new(38.6f, 6.8f),
        new(39.8f, 6.1f), new(40f, 7.1f), new(38.4f, 7.1f), new(38.4f, 8.5f), new(34.3f, 8.9f), new(34.2f, 10.5f), new(29.5f, 11.8f), new(26.2f, 14.1f),
        new(25.1f, 14f), new(23.7f, 12.5f), new(24.2f, 9.6f), new(9.2f, 9.6f), new(9.2f, 10.4f), new(0.5f, 10.6f), new(0f, 11.8f),
    ];

    private static readonly Vector2[] Pistol =
    [
        new(8.8f, 80.3f), new(8.5f, 78.6f), new(9.0f, 74.7f), new(9.4f, 74.3f), new(10.6f, 74.2f), new(10.1f, 72.1f), new(11.8f, 57.0f), new(14.4f, 40.0f),
        new(14.1f, 34.8f), new(13.4f, 31.3f), new(11.5f, 29.0f), new(0.9f, 23.6f), new(0.0f, 22.7f), new(0.8f, 21.7f), new(5.7f, 18.7f), new(5.7f, 18.2f),
        new(3.7f, 18.2f), new(3.2f, 17.8f), new(3.2f, 7.5f), new(6.3f, 3.4f), new(6.4f, 0.1f), new(9.0f, 0.0f), new(9.7f, 3.0f), new(89.1f, 3.0f),
        new(89.2f, 0.1f), new(91.7f, 0.0f), new(92.5f, 3.0f), new(94.4f, 3.4f), new(97.4f, 7.8f), new(100.0f, 8.0f), new(100.0f, 14.2f), new(98.2f, 14.4f),
        new(95.2f, 18.1f), new(93.1f, 18.2f), new(93.1f, 22.9f), new(92.7f, 23.6f), new(89.9f, 25.3f), new(73.7f, 25.3f), new(72.3f, 25.7f), new(71.4f, 27.0f),
        new(67.7f, 38.6f), new(66.2f, 40.5f), new(64.5f, 40.9f), new(48.9f, 40.9f), new(50.4f, 38.8f), new(62.1f, 38.8f), new(63.7f, 37.4f), new(65.3f, 32.1f),
        new(65.3f, 27.6f), new(64.0f, 26.8f), new(55.3f, 26.8f), new(55.3f, 30.2f), new(57.2f, 35.1f), new(57.0f, 35.5f), new(55.8f, 36.0f), new(52.8f, 32.1f),
        new(51.8f, 26.8f), new(47.7f, 26.9f), new(46.6f, 27.8f), new(45.3f, 30.3f), new(45.7f, 35.4f), new(46.5f, 36.5f), new(50.6f, 38.8f), new(49.1f, 40.9f),
        new(43.2f, 38.9f), new(40.6f, 37.4f), new(40.0f, 37.5f), new(39.4f, 39.8f), new(39.1f, 48.2f), new(36.3f, 72.3f), new(35.8f, 73.8f), new(31.5f, 73.8f),
        new(31.6f, 79.8f), new(30.8f, 81.7f), new(28.6f, 82.2f), new(10.7f, 81.0f),
    ];

    private static readonly Vector2[] Knife =
    [
        new(0.0f, 9.4f), new(0.0f, 6.1f), new(0.5f, 4.4f), new(2.0f, 3.1f), new(3.8f, 2.9f), new(5.3f, 3.6f), new(13.3f, 2.9f), new(20.4f, 2.7f),
        new(34.3f, 3.3f), new(39.3f, 3.3f), new(39.4f, 2.5f), new(40.5f, 0.7f), new(41.8f, 0.0f), new(42.2f, 0.1f), new(42.7f, 0.8f), new(42.0f, 2.8f),
        new(42.0f, 3.3f), new(53.7f, 3.2f), new(72.3f, 2.7f), new(86.9f, 1.9f), new(100.0f, 0.8f), new(100.0f, 1.2f), new(97.2f, 3.8f), new(92.7f, 7.2f),
        new(87.2f, 10.1f), new(83.9f, 11.3f), new(81.3f, 12.1f), new(78.4f, 12.6f), new(75.6f, 12.8f), new(68.5f, 13.0f), new(53.5f, 12.8f), new(42.0f, 12.2f),
        new(42.0f, 12.6f), new(42.9f, 15.3f), new(42.6f, 16.1f), new(42.2f, 16.4f), new(41.2f, 16.2f), new(40.7f, 15.7f), new(39.4f, 12.8f), new(39.3f, 12.1f),
        new(34.3f, 12.1f), new(20.4f, 12.8f), new(13.3f, 12.5f), new(5.3f, 11.9f), new(3.8f, 12.5f), new(1.8f, 12.2f), new(0.5f, 11.0f),
    ];

    /// <summary>look: bıçakta biçimi.</summary>
    public static Vector2[] Of(WeaponKind kind, byte look = 0) => StandIns.Of(kind) switch
    {
        WeaponKind.Tazi => SmallShapes.Tazi, WeaponKind.Karakulak => SmallShapes.Karakulak, WeaponKind.Sahbaz => SmallShapes.Sahbaz, WeaponKind.Balaban => SmallShapes.Balaban,
        WeaponKind.Cavus => SmallShapes.Cavus, WeaponKind.Kuzgun => SmallShapes.Kuzgun, WeaponKind.Demir => SmallShapes.Demir, WeaponKind.Altipatlar => SmallShapes.Altipatlar,
        WeaponKind.Ari => SmallShapes.Ari, WeaponKind.Cevik => SmallShapes.Cevik, WeaponKind.Golge => SmallShapes.Golge,
        WeaponKind.Smg => Smg, WeaponKind.Sniper => Sniper, WeaponKind.Pistol => Pistol, WeaponKind.Knife when look != 0 => KnifeShapes.Of((KnifeLook)look), WeaponKind.Knife => Knife, WeaponKind.Rifle => HeavyShapes.Rifle, WeaponKind.Shotgun => HeavyShapes.Shotgun, WeaponKind.Lmg => HeavyShapes.Lmg,
        _ => Carbine,
    };
}
