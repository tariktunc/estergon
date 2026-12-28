using Godot;

namespace Estergon;

/// <summary>Bıçakların ve bombaların yandan siluetleri; ölçüsü ve yönü WeaponShapes ile aynıdır, bombanın tepesi yukarıdadır. Kaynak/bicak/golge.py yazar.</summary>
public static class KnifeShapes
{
    private static readonly Vector2[] Kelebek =
    [
        new(0f, 6.5f), new(0f, 8.8f), new(0.2f, 8.9f), new(0.6f, 11.4f), new(1.4f, 13.1f), new(2.2f, 13.7f), new(3.3f, 13.7f), new(5.7f, 12.6f),
        new(9.4f, 12.1f), new(18.7f, 12.3f), new(20.4f, 12f), new(22.8f, 12.5f), new(24.3f, 12.2f), new(27.2f, 12.7f), new(28.8f, 12.4f), new(30f, 12.4f),
        new(31.1f, 13f), new(32.5f, 13f), new(33.2f, 12.6f), new(33.8f, 12.6f), new(36.2f, 13.2f), new(36.7f, 13.2f), new(37.7f, 12.7f), new(41f, 13.1f),
        new(43.5f, 12.4f), new(45.8f, 12.3f), new(47.7f, 12.7f), new(48.4f, 14.7f), new(48.9f, 15.6f), new(49.9f, 15.5f), new(51.7f, 13.7f), new(53.1f, 12.8f),
        new(54.8f, 12.1f), new(57.3f, 11.6f), new(59f, 11.9f), new(61f, 13f), new(85.2f, 13.2f), new(88.9f, 13.1f), new(91.6f, 12.7f), new(93.8f, 12f),
        new(96.7f, 10.6f), new(99.1f, 9.1f), new(100f, 8.2f), new(99.9f, 8f), new(97.7f, 7.3f), new(93.3f, 6.3f), new(77.5f, 4.5f), new(61.4f, 3.8f),
        new(58.7f, 4.6f), new(57f, 4.6f), new(55f, 3.9f), new(53.9f, 2.8f), new(52.8f, 2.4f), new(50.1f, 0f), new(49.7f, 0f), new(49.2f, 0.6f),
        new(48.4f, 2.3f), new(46.6f, 2.8f), new(43.9f, 2.6f), new(41.3f, 1.6f), new(39.9f, 1.6f), new(39f, 2f), new(38f, 2f), new(37.1f, 1.5f),
        new(36.5f, 1.4f), new(34.2f, 1.9f), new(33.6f, 1.8f), new(32.8f, 1.3f), new(29.8f, 1.6f), new(28.2f, 1.2f), new(26.8f, 1.2f), new(25.3f, 1.6f),
        new(24.7f, 1.5f), new(23.8f, 1f), new(20.8f, 1.3f), new(19.1f, 0.9f), new(7.9f, 0.5f), new(5.2f, 0.9f), new(4.6f, 0.4f), new(2.4f, 0.1f),
        new(1.8f, 0.3f), new(2f, 0.7f), new(1.2f, 1.2f), new(0.7f, 3.3f), new(0.6f, 4.5f), new(1.1f, 5f), new(1.8f, 5f), new(1.9f, 5.3f),
        new(7f, 5.6f), new(46.1f, 6.9f), new(46f, 8.2f), new(6.5f, 6.9f), new(3.8f, 6.3f), new(3.6f, 5.6f), new(1.8f, 5.6f), new(1.7f, 6.1f),
        new(0.7f, 6.1f),
    ];

    private static readonly Vector2[] Pala =
    [
        new(0f, 26.2f), new(0.4f, 27.3f), new(1.2f, 27.7f), new(2.2f, 31.1f), new(2.9f, 30.9f), new(2.7f, 29.3f), new(4.5f, 31.2f), new(5.2f, 31.1f),
        new(5.2f, 30.5f), new(3.1f, 27.4f), new(3.8f, 24.9f), new(3.5f, 23.7f), new(5.6f, 20.9f), new(9.6f, 17.1f), new(8.7f, 16.7f), new(4.9f, 19.8f),
        new(6.3f, 15.6f), new(7.4f, 14.3f), new(7.7f, 14.3f), new(7.9f, 15.1f), new(9.4f, 14.5f), new(8.9f, 16.4f), new(9.8f, 16.9f), new(10.5f, 15.2f),
        new(10f, 12.8f), new(12.7f, 11f), new(15.6f, 10.3f), new(23.5f, 11.4f), new(30.4f, 11.2f), new(38.3f, 10.3f), new(40.6f, 11.8f), new(39.3f, 16.6f),
        new(40.1f, 16.8f), new(40.8f, 14.6f), new(42.6f, 12.5f), new(42.6f, 11.6f), new(44.4f, 12.8f), new(45.4f, 14.4f), new(53.3f, 13.8f), new(77.3f, 16.5f),
        new(84.2f, 15.8f), new(93.2f, 13.6f), new(99.9f, 10.8f), new(100f, 10.2f), new(89.9f, 7.5f), new(82.9f, 4.6f), new(72.5f, 4.8f), new(71.8f, 6f),
        new(70.9f, 5.9f), new(70.4f, 4.8f), new(69.7f, 4.9f), new(69.1f, 6f), new(68.1f, 5.9f), new(67.6f, 4.8f), new(67f, 4.9f), new(66.3f, 6f),
        new(65.4f, 5.9f), new(64.9f, 4.8f), new(64.2f, 4.9f), new(63.6f, 6f), new(62.7f, 5.9f), new(62.2f, 4.8f), new(61.5f, 4.9f), new(60.8f, 6f),
        new(59.9f, 5.9f), new(59.3f, 4.8f), new(58.8f, 4.9f), new(58.1f, 6f), new(57.2f, 5.9f), new(56.7f, 4.8f), new(56f, 4.9f), new(55.4f, 6f),
        new(54.4f, 5.9f), new(53.9f, 4.8f), new(53.3f, 4.9f), new(52.6f, 6f), new(51.7f, 5.9f), new(51.2f, 4.8f), new(50.5f, 4.9f), new(50f, 6f),
        new(49.2f, 6f), new(48.6f, 4.9f), new(47.9f, 4.8f), new(47.3f, 6f), new(46.5f, 6f), new(45.8f, 4.8f), new(42.6f, 4.7f), new(42.5f, 0f),
        new(41.5f, 0f), new(41.1f, 3f), new(38.7f, 4f), new(26.2f, 3.9f), new(13.4f, 5.1f), new(8.1f, 4.7f), new(7.8f, 6f), new(7.7f, 12.9f),
        new(5.6f, 14.8f), new(2.5f, 21.7f), new(1.9f, 22.4f), new(0.7f, 22.7f), new(0.2f, 24f),
    ];

    private static readonly Vector2[] Caki =
    [
        new(0f, 12f), new(1.5f, 14f), new(2.1f, 16.7f), new(3.4f, 17.2f), new(5.8f, 17.1f), new(8.1f, 15.4f), new(11f, 14.7f), new(12f, 14.7f),
        new(12f, 12f), new(8.7f, 12.1f), new(7.1f, 12.5f), new(6f, 13.2f), new(5.7f, 13.2f), new(5.4f, 12.7f), new(5.3f, 11f), new(5.6f, 10.5f),
        new(8.6f, 8.5f), new(10.8f, 7.9f), new(12.1f, 8.2f), new(13.5f, 9f), new(15.5f, 11.7f), new(15.4f, 12.1f), new(12.3f, 12f), new(12.3f, 14.7f),
        new(18.7f, 15f), new(25.2f, 15f), new(25.3f, 14.8f), new(24.8f, 11.8f), new(21.7f, 11.9f), new(16.8f, 6.3f), new(16.6f, 5.7f), new(23.5f, 4.3f),
        new(29.4f, 3.7f), new(29.9f, 4f), new(29.9f, 4.4f), new(28.9f, 5.7f), new(24.3f, 6.2f), new(23.6f, 6.5f), new(23f, 7.1f), new(22.9f, 7.7f),
        new(23.5f, 8.8f), new(24.3f, 9.2f), new(26.4f, 9.2f), new(25.1f, 11.6f), new(25.6f, 14.9f), new(33.6f, 13.2f), new(39.1f, 13.2f), new(40.4f, 12.5f),
        new(38.8f, 9.6f), new(34.7f, 9.5f), new(30.9f, 10f), new(30.9f, 9.6f), new(31.5f, 8.9f), new(39f, 9.1f), new(40.6f, 12.4f), new(43.4f, 11.5f),
        new(48.7f, 11.5f), new(49.7f, 12.2f), new(49.8f, 12.6f), new(52.8f, 14.4f), new(54.2f, 13.9f), new(55.3f, 11.4f), new(56.5f, 11.6f), new(57.3f, 12f),
        new(58.2f, 13f), new(59.1f, 13.3f), new(82.1f, 13.7f), new(89.3f, 13.4f), new(93.2f, 12.5f), new(96.1f, 11.5f), new(99.8f, 9.2f), new(100f, 8.9f),
        new(79.1f, 2.1f), new(55.2f, 1.5f), new(54.5f, 0.9f), new(48f, 0.9f), new(38.1f, 0.4f), new(38.1f, 3.7f), new(44f, 4.3f), new(44f, 4.7f),
        new(35.2f, 5.1f), new(35.1f, 4.7f), new(35.8f, 4f), new(36.5f, 3.7f), new(37.8f, 3.7f), new(37.8f, 0.4f), new(34f, 0.2f), new(34f, 0f),
        new(30.9f, 0f), new(30.9f, 0.2f), new(25.8f, 0.4f), new(20.1f, 1.3f), new(13.5f, 3.2f), new(8.4f, 5.3f), new(4.6f, 7.4f), new(2.2f, 9.4f),
    ];

    private static readonly Vector2[] Tokat =
    [
        new(100f, 30.1f), new(99.7f, 29.4f), new(98.8f, 28.6f), new(97.7f, 28.1f), new(96f, 27.8f), new(81.5f, 26.8f), new(70.1f, 26.8f), new(63.3f, 26f),
        new(63.3f, 25.7f), new(63.8f, 25.3f), new(70.4f, 23.9f), new(77f, 23f), new(83.3f, 22.5f), new(88f, 21.6f), new(91.5f, 21.6f), new(94.2f, 21.1f),
        new(95.3f, 20.6f), new(96.2f, 19.8f), new(96.6f, 18.6f), new(96.2f, 17.1f), new(95.7f, 16.4f), new(94.6f, 15.8f), new(92.5f, 15.6f), new(83.7f, 15.8f),
        new(61.5f, 17.9f), new(56f, 18.2f), new(51.1f, 18.1f), new(51.1f, 17.8f), new(58.9f, 10f), new(62.8f, 7.9f), new(64f, 7f), new(65.2f, 5.5f),
        new(65.9f, 4f), new(66.2f, 1.6f), new(65.6f, 0.5f), new(64.9f, 0f), new(64.1f, 0f), new(62.6f, 0.6f), new(57.5f, 3.7f), new(53.5f, 6.5f),
        new(51.7f, 7f), new(46f, 9.8f), new(45.5f, 10.6f), new(40.1f, 12.3f), new(38f, 13.4f), new(33.4f, 16.5f), new(29.9f, 18.2f), new(25.6f, 20.1f),
        new(22.8f, 20.8f), new(22.1f, 19.6f), new(13.2f, 21.6f), new(12.4f, 21.9f), new(12.2f, 22.4f), new(0.3f, 24f), new(0.2f, 24.8f), new(0f, 24.9f),
        new(0f, 29f), new(0.2f, 29.1f), new(1.1f, 41.1f), new(1.9f, 46.8f), new(2.7f, 48.6f), new(14.2f, 47.2f), new(14.4f, 47.5f), new(22.1f, 47.6f),
        new(22.7f, 47.5f), new(23f, 46.8f), new(31.5f, 48f), new(44.1f, 48.6f), new(44.4f, 49f), new(46.1f, 49.6f), new(50.1f, 49.8f), new(52.8f, 49.3f),
        new(54.2f, 49.4f), new(58.8f, 50f), new(68.7f, 52.9f), new(74.5f, 54.4f), new(79f, 56.1f), new(80.8f, 56.1f), new(82f, 55.4f), new(82.3f, 54.5f),
        new(82.3f, 53.6f), new(81.5f, 52.3f), new(79.6f, 51.2f), new(74f, 48.9f), new(67.3f, 46.5f), new(65.7f, 45.7f), new(64.7f, 44.9f), new(63.9f, 43.8f),
        new(63.9f, 42.7f), new(66.4f, 42.2f), new(88.5f, 45f), new(92.9f, 45.3f), new(94f, 45.2f), new(94.8f, 44.8f), new(95.7f, 43.9f), new(96f, 43f),
        new(95.7f, 42f), new(94.8f, 41f), new(93.7f, 40.2f), new(87f, 39.4f), new(75.3f, 36.8f), new(67.5f, 35.4f), new(65.4f, 34.9f), new(64.2f, 34.4f),
        new(64.1f, 34f), new(68.8f, 33.7f), new(96f, 33.8f), new(97.8f, 33.4f), new(99f, 32.7f), new(100f, 31.4f),
    ];

    private static readonly Vector2[] Frag =
    [
        new(28.1f, 1f), new(26.6f, 1.8f), new(25.8f, 3.5f), new(24.3f, 3.6f), new(24.6f, 5.3f), new(25.4f, 6.7f), new(26.6f, 7.6f), new(27.6f, 8f),
        new(27.7f, 8.6f), new(30.6f, 10.5f), new(30.9f, 11.1f), new(31.5f, 36.4f), new(30.9f, 36.4f), new(30.9f, 39.3f), new(31.4f, 39.7f), new(32.5f, 39.7f),
        new(32.3f, 52.4f), new(24.3f, 55.2f), new(19.5f, 58.1f), new(16.4f, 60.7f), new(10.8f, 66.6f), new(6.6f, 72.2f), new(5f, 75.3f), new(2.8f, 80.6f),
        new(1.2f, 86.5f), new(0.3f, 91.9f), new(0f, 96.3f), new(0.4f, 103.5f), new(1.5f, 109.1f), new(3.5f, 115f), new(6.2f, 120.6f), new(10.6f, 126.8f),
        new(15.5f, 132.1f), new(19.1f, 135.1f), new(23f, 137.6f), new(26.2f, 139.2f), new(32f, 141.3f), new(38.7f, 142.9f), new(42.4f, 143.3f), new(51f, 143.3f),
        new(53.8f, 142.9f), new(60.5f, 141.3f), new(66.3f, 139.2f), new(69.5f, 137.6f), new(73.4f, 135.1f), new(77.4f, 131.7f), new(82.2f, 126.5f), new(86.3f, 120.6f),
        new(89f, 115f), new(91f, 109.1f), new(92.2f, 103.1f), new(92.6f, 98f), new(92.4f, 92.6f), new(91.4f, 86.5f), new(89.7f, 80.6f), new(87.6f, 75.3f),
        new(85.8f, 72.2f), new(81.6f, 66.6f), new(72.9f, 58.1f), new(65.9f, 54.1f), new(62f, 52.4f), new(61.8f, 39.7f), new(63f, 39.7f), new(63.4f, 39.3f),
        new(63.4f, 36.5f), new(74.2f, 36.4f), new(76.4f, 40.1f), new(78.6f, 40.1f), new(79.6f, 42.2f), new(78.2f, 42.3f), new(81f, 45.5f), new(81.7f, 45.7f),
        new(94.3f, 68.4f), new(96.6f, 73.2f), new(100f, 71.5f), new(76.6f, 10.7f), new(74.6f, 6.1f), new(72.4f, 2.2f), new(71.4f, 1.3f), new(70.4f, 0.9f),
        new(68f, 0.4f), new(35.8f, 0f), new(35.8f, 0.2f), new(33.8f, 0.6f), new(32.6f, 2f), new(31f, 2f), new(29.4f, 1f),
    ];

    private static readonly Vector2[] Fire =
    [
        new(7.9f, 0.3f), new(7.9f, 7.2f), new(17.7f, 10.2f), new(17.8f, 10.6f), new(10.6f, 15.8f), new(10.4f, 21.9f), new(9.5f, 21.9f), new(9.8f, 27.2f),
        new(9.5f, 33.2f), new(5.2f, 37.8f), new(1.9f, 42.4f), new(1.4f, 45.9f), new(2.1f, 49.6f), new(6.3f, 49.7f), new(6.1f, 52.5f), new(6.3f, 56.1f),
        new(4.9f, 56.1f), new(4.6f, 102f), new(4.9f, 139.6f), new(6.4f, 139.7f), new(6.4f, 141.5f), new(4.9f, 141.5f), new(5f, 148.2f), new(4.7f, 153.7f),
        new(0.9f, 156.1f), new(0f, 165.3f), new(0.9f, 172.7f), new(6.9f, 181.3f), new(14.1f, 188.8f), new(13.7f, 189.5f), new(13.9f, 191.1f), new(14.5f, 192.8f),
        new(82.4f, 192.8f), new(83f, 191.1f), new(83.2f, 189.5f), new(82.8f, 188.8f), new(90.1f, 181.3f), new(95.9f, 172.9f), new(97f, 164.8f), new(96f, 156.2f),
        new(92.3f, 153.7f), new(91.9f, 148.2f), new(92f, 141.5f), new(90.5f, 141.5f), new(90.5f, 139.7f), new(92f, 139.6f), new(92.3f, 102.1f), new(92f, 56.1f),
        new(90.6f, 56.1f), new(90.9f, 53.1f), new(90.6f, 49.7f), new(94.9f, 49.6f), new(95.5f, 45.9f), new(95f, 42.4f), new(91.7f, 37.8f), new(87.4f, 33.2f),
        new(87.1f, 28.3f), new(87.4f, 21.6f), new(88.2f, 21.6f), new(88.2f, 32.9f), new(90.5f, 34.8f), new(92.3f, 32.9f), new(92.3f, 19.6f), new(100f, 18.2f),
        new(100f, 14.3f), new(89.1f, 14.7f), new(89f, 8.2f), new(87.1f, 6f), new(73.6f, 6f), new(73.6f, 10.5f), new(75f, 10.6f), new(76.1f, 11.3f),
        new(76.9f, 12.4f), new(77.1f, 14f), new(76.9f, 15f), new(76.1f, 16.1f), new(74.8f, 16.8f), new(73.5f, 16.9f), new(71.6f, 16.1f), new(70.8f, 15f),
        new(70.7f, 14.2f), new(70.8f, 12.7f), new(71.2f, 11.8f), new(72.1f, 11f), new(73.2f, 10.5f), new(73.2f, 6f), new(68.4f, 6f), new(63.6f, 7.5f),
        new(43f, 7.5f), new(42.5f, 2.7f), new(39.2f, 0f), new(21.2f, 0f),
    ];

    /// <summary>Biçimin silueti; modeli daha gelmemiş olan klasiğinkiyle görünür.</summary>
    public static Vector2[] Of(KnifeLook look) => look switch { KnifeLook.Kelebek => Kelebek, KnifeLook.Pala => Pala, KnifeLook.Caki => Caki, KnifeLook.Tokat => Tokat, _ => WeaponShapes.Of(WeaponKind.Knife) };

    /// <summary>Bombanın silueti; flaş ile sisin modeli gelene kadar yoktur.</summary>
    public static Vector2[]? Of(GrenadeKind kind) => kind switch { GrenadeKind.Frag => Frag, GrenadeKind.Fire => Fire, _ => null };
}
