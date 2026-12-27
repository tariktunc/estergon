using Godot;

namespace Estergon;

/// <summary>Sonradan gelen silahların yandan siluetleri; ölçüsü ve yönü WeaponShapes ile aynıdır. Kaynak/silah/golge.py yazar.</summary>
public static class NativeShapes
{
    public static readonly Vector2[] Mehmetcik =
    [
        new(100f, 9.8f), new(100f, 7.5f), new(80.7f, 7.7f), new(80.5f, 7f), new(79.8f, 7f), new(79.9f, 0f), new(79f, 0f), new(79f, 0.7f),
        new(77.8f, 0.7f), new(77.5f, 0f), new(77.6f, 4.8f), new(77.1f, 5.2f), new(31f, 5.2f), new(29.6f, 3.9f), new(29.9f, 2.1f), new(29.3f, 2f),
        new(29.2f, 0.4f), new(28.8f, 0.4f), new(28.7f, 2f), new(28.1f, 2.1f), new(28.5f, 5.5f), new(26.3f, 5.5f), new(26.2f, 6.6f), new(3.8f, 6.6f),
        new(3.6f, 5.9f), new(0f, 6f), new(3.3f, 21.8f), new(6.6f, 21.8f), new(6.6f, 20.7f), new(9.7f, 20.7f), new(11f, 19.1f), new(10.9f, 14.2f),
        new(6.4f, 14.2f), new(6.4f, 13.3f), new(11.1f, 13.4f), new(11.2f, 18.8f), new(14.8f, 14.4f), new(16.6f, 13.3f), new(27f, 13.3f), new(28.5f, 14.4f),
        new(29f, 16.5f), new(25.3f, 21.4f), new(24.2f, 23.9f), new(29.7f, 26.1f), new(30.3f, 23.4f), new(31.2f, 21.7f), new(32.5f, 20.9f), new(33f, 18.6f),
        new(34.6f, 17.9f), new(36f, 18.2f), new(34.2f, 16.4f), new(34.6f, 14.9f), new(35.4f, 14.6f), new(35.4f, 16.1f), new(36.2f, 18.3f), new(38.1f, 18.8f),
        new(38.1f, 18.4f), new(36.3f, 17.9f), new(35.9f, 15.8f), new(36.5f, 14.4f), new(38.9f, 14.3f), new(40.2f, 15.3f), new(40.3f, 16.5f), new(39.9f, 17.5f),
        new(38.3f, 18.3f), new(38.4f, 18.8f), new(41.1f, 18.2f), new(42.4f, 26.4f), new(41.9f, 26.9f), new(42.2f, 28f), new(51.9f, 25.8f), new(50.3f, 17.2f),
        new(54.3f, 14.3f), new(57.1f, 13.1f), new(64.8f, 11.8f), new(76.4f, 12.1f), new(76.3f, 10.8f), new(80.1f, 10.5f), new(80.1f, 10.1f), new(78.7f, 10.1f),
        new(78.7f, 9.6f),
    ];

    public static readonly Vector2[] Tufan =
    [
        new(0f, 17.2f), new(0.3f, 17.7f), new(6.4f, 17.7f), new(6.3f, 19.2f), new(7.1f, 19.6f), new(7.2f, 20.5f), new(8.9f, 20.5f), new(9f, 19.6f),
        new(10.3f, 18.2f), new(9.8f, 16.6f), new(10.2f, 15.7f), new(14.6f, 15.7f), new(18.1f, 13.6f), new(22.2f, 13.4f), new(23.1f, 15.2f), new(20.5f, 19.5f),
        new(20.8f, 20.1f), new(24.5f, 20.1f), new(25.5f, 15.9f), new(28.2f, 16.5f), new(28.2f, 16f), new(26.3f, 15.4f), new(26.3f, 14.3f), new(27.9f, 14.1f),
        new(28.5f, 16.5f), new(29.2f, 16.5f), new(29.2f, 16f), new(28.5f, 16f), new(28.4f, 14.7f), new(28.8f, 14f), new(29.5f, 14f), new(30.2f, 14.7f),
        new(29.5f, 16.5f), new(30.6f, 15.7f), new(30.7f, 14.6f), new(31.4f, 14.6f), new(31.6f, 20.3f), new(42.6f, 18.9f), new(42.5f, 14f), new(45.1f, 13.9f),
        new(45.3f, 14.8f), new(55.3f, 14f), new(55.2f, 11.3f), new(61.8f, 11.2f), new(62f, 12.7f), new(65.4f, 12.8f), new(66.5f, 14.1f), new(69.3f, 13.4f),
        new(74.8f, 13.4f), new(76f, 14f), new(76.5f, 12.7f), new(75.9f, 12.1f), new(74.8f, 12.6f), new(67.6f, 12.2f), new(66.9f, 11.2f), new(71.3f, 11.2f),
        new(71.3f, 10.4f), new(100f, 10.8f), new(100f, 7.9f), new(71.3f, 8.2f), new(70.4f, 6.6f), new(40.9f, 6.2f), new(40.9f, 4.9f), new(48.9f, 5.7f),
        new(48.9f, 2.1f), new(38.7f, 2.9f), new(38.3f, 2.4f), new(38.4f, 0.2f), new(36.5f, 0f), new(36f, 2.9f), new(25f, 2.6f), new(25f, 5.2f),
        new(33.6f, 5f), new(33.5f, 6f), new(28.1f, 6f), new(27.5f, 7f), new(25.4f, 8.4f), new(25.4f, 11.1f), new(6.7f, 11.1f), new(6.7f, 10.6f),
        new(10.6f, 10.6f), new(12.1f, 9.1f), new(15.6f, 9.2f), new(15.6f, 7.5f), new(0.5f, 7.8f), new(0.2f, 9.2f), new(0.9f, 13.3f),
    ];

    public static readonly Vector2[] Tokmak =
    [
        new(0f, 6.7f), new(0.5f, 12.8f), new(0.3f, 16.8f), new(0.5f, 18.5f), new(1f, 19.4f), new(4.6f, 19.2f), new(5.4f, 17.8f), new(7.1f, 12.8f),
        new(14.7f, 12.5f), new(22.9f, 23.3f), new(24.1f, 24.5f), new(25.3f, 24.7f), new(25.3f, 21.5f), new(24.2f, 20.8f), new(19f, 13.1f), new(19f, 12.5f),
        new(19.6f, 12.2f), new(23.3f, 12.2f), new(24.2f, 11.3f), new(26.5f, 11.3f), new(26.6f, 12f), new(29.4f, 12.4f), new(29.9f, 13.2f), new(30f, 14.6f),
        new(29.7f, 15.7f), new(25.5f, 21.5f), new(25.6f, 24.8f), new(30.7f, 24.7f), new(30.2f, 23.1f), new(31.4f, 21f), new(32.8f, 19.7f), new(32.8f, 18.7f),
        new(33.2f, 17.8f), new(33.8f, 17.6f), new(37f, 18.2f), new(36.9f, 17.5f), new(34.4f, 17.1f), new(34.4f, 14.3f), new(36f, 14.3f), new(36.2f, 15.8f),
        new(37f, 16.5f), new(36.6f, 15.3f), new(37.1f, 14.4f), new(39.1f, 14.3f), new(39.1f, 17.1f), new(37.1f, 17.5f), new(37.2f, 18.2f), new(40.2f, 17.7f),
        new(41.1f, 24f), new(42f, 27.2f), new(50.1f, 24.7f), new(49.9f, 23.9f), new(49.1f, 23.9f), new(47.8f, 17.7f), new(47.8f, 16.6f), new(49.4f, 16.6f),
        new(48.7f, 15.1f), new(49.2f, 13.3f), new(51.3f, 12.2f), new(53.2f, 12.1f), new(54.8f, 11.4f), new(56.6f, 11.4f), new(57.6f, 10.1f), new(81.8f, 10.1f),
        new(81.9f, 9.2f), new(100f, 9.2f), new(100f, 6.4f), new(83.9f, 6.4f), new(84.4f, 5f), new(76.4f, 5f), new(74.5f, 5.6f), new(58.5f, 5.6f),
        new(56.5f, 5f), new(45.4f, 5.2f), new(44.5f, 5f), new(44.5f, 4.2f), new(45.5f, 4f), new(45.4f, 2.7f), new(41.2f, 2.8f), new(39.1f, 0f),
        new(35.4f, 0.3f), new(35.4f, 3.7f), new(36.2f, 3.9f), new(36.1f, 5.2f), new(30.6f, 5f), new(30.4f, 5.9f), new(29.3f, 6.5f), new(25.8f, 6.7f),
        new(21.2f, 6.3f), new(5f, 6.3f),
    ];

    public static readonly Vector2[] Balta =
    [
        new(0f, 11.2f), new(1.3f, 19.2f), new(1.7f, 19.8f), new(6.4f, 17.7f), new(7.4f, 18.3f), new(7.8f, 17.1f), new(24.5f, 9.8f), new(27.1f, 9.3f),
        new(28.3f, 10.5f), new(28.3f, 11.3f), new(25.8f, 15.3f), new(24.9f, 18f), new(31.1f, 19.2f), new(31.1f, 18.7f), new(30.2f, 17.9f), new(30.1f, 16.7f),
        new(33.5f, 10.1f), new(37.1f, 10.9f), new(37.1f, 10.6f), new(35.3f, 10.4f), new(34.9f, 9.6f), new(35.1f, 8.5f), new(36f, 8.1f), new(37.5f, 7.9f),
        new(38f, 8.4f), new(38.2f, 9.4f), new(37.3f, 10.5f), new(37.5f, 10.8f), new(39.3f, 9.2f), new(41.5f, 7.8f), new(45f, 8.1f), new(48.5f, 7.6f),
        new(48.9f, 8f), new(50.5f, 8f), new(50.9f, 7.5f), new(55.3f, 7.4f), new(55.3f, 5.4f), new(51.1f, 5.3f), new(50.5f, 4.7f), new(55.5f, 4.6f),
        new(55.5f, 8.1f), new(75.6f, 8.1f), new(76.1f, 8.8f), new(83.2f, 8.8f), new(83.2f, 8.1f), new(83.7f, 8.1f), new(83.9f, 8.8f), new(84f, 7.4f),
        new(93.7f, 7.4f), new(93.7f, 5.4f), new(84f, 5.4f), new(84f, 4.6f), new(100f, 5f), new(99.5f, 4.5f), new(99.5f, 4f), new(100f, 3.7f),
        new(99.5f, 2.9f), new(100f, 2.4f), new(93.1f, 2.6f), new(91.3f, 0.4f), new(89.4f, 0.4f), new(88.7f, 2.8f), new(83.9f, 2.8f), new(83.8f, 2.4f),
        new(50.6f, 2.3f), new(50.3f, 1.4f), new(38.8f, 1.7f), new(36.4f, 0.8f), new(35.7f, 0f), new(33.6f, 0f), new(32.9f, 2.2f), new(30.6f, 3.6f),
        new(27.2f, 4.9f), new(17.1f, 6.2f), new(15.8f, 5.8f), new(9.8f, 6.6f), new(0.4f, 8.2f),
    ];

    public static readonly Vector2[] Sesper =
    [
        new(0f, 25.2f), new(2.2f, 25.7f), new(20.9f, 21.6f), new(30.4f, 21.6f), new(31.5f, 22.6f), new(31.5f, 24.4f), new(30.3f, 27.2f), new(28f, 29.7f),
        new(25.7f, 35.3f), new(32.3f, 38f), new(34.5f, 30.4f), new(36.1f, 28.1f), new(43.6f, 27.8f), new(43.6f, 27.3f), new(38.2f, 27.3f), new(37.4f, 26.6f),
        new(37.7f, 23.5f), new(38.7f, 23.6f), new(38.6f, 26.1f), new(39.7f, 26.9f), new(39.5f, 24.5f), new(40.4f, 23.5f), new(43.9f, 23.6f), new(44.6f, 24.1f),
        new(44.6f, 26.6f), new(43.8f, 27.3f), new(44.2f, 27.8f), new(45.6f, 26.5f), new(45.8f, 22.8f), new(50.4f, 22f), new(57.1f, 22f), new(57.1f, 17.7f),
        new(46.3f, 17.5f), new(46.4f, 17f), new(57.2f, 17f), new(57.4f, 22f), new(64.1f, 22f), new(65f, 23.7f), new(90.1f, 23.7f), new(96.7f, 24.8f),
        new(96.7f, 21.8f), new(97.9f, 21.6f), new(97.9f, 18f), new(96.8f, 17.9f), new(96.7f, 17f), new(100f, 17f), new(100f, 13.3f), new(97.6f, 13.2f),
        new(97.6f, 9f), new(96.3f, 8.4f), new(95.6f, 7.3f), new(41.9f, 7.7f), new(41.6f, 6.9f), new(42.6f, 6.3f), new(42.8f, 4.9f), new(40.7f, 2.9f),
        new(38.8f, 2.8f), new(38.3f, 0f), new(33.7f, 0f), new(33.8f, 1.9f), new(32.4f, 4.3f), new(32.2f, 7.2f), new(30.8f, 8.4f), new(28.3f, 8.4f),
        new(28.2f, 7.1f), new(27.5f, 7f), new(27.4f, 8.4f), new(0f, 8.8f),
    ];

    /// <summary>Burada olmayan silahta boş.</summary>
    public static Vector2[]? Of(WeaponKind kind) => kind switch
    {
        WeaponKind.Mehmetcik => Mehmetcik, WeaponKind.Tufan => Tufan, WeaponKind.Tokmak => Tokmak, WeaponKind.Balta => Balta, WeaponKind.Sesper => Sesper,
        _ => null,
    };
}
