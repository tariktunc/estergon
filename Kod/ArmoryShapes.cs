using Godot;

namespace Estergon;

/// <summary>Sonradan gelen silahların yandan siluetleri; ölçüsü ve yönü WeaponShapes ile aynıdır. Kaynak/silah/golge.py yazar.</summary>
public static class ArmoryShapes
{
    public static readonly Vector2[] Sahin =
    [
        new(100f, 11.7f), new(91.4f, 11.9f), new(90.7f, 10f), new(85.5f, 10.6f), new(84.4f, 9.4f), new(63.4f, 9f), new(62.8f, 9.8f), new(60.3f, 9.3f),
        new(59.6f, 10f), new(59.6f, 8.4f), new(53.7f, 8.4f), new(53.6f, 7.7f), new(51.5f, 7.1f), new(51.4f, 6.1f), new(55.2f, 6.2f), new(55.2f, 1.4f),
        new(52.5f, 1.4f), new(52.2f, 0f), new(43.5f, 1.8f), new(42.7f, 0.5f), new(40.8f, 0.5f), new(40.6f, 1.6f), new(34.2f, 1.9f), new(34.2f, 5.1f),
        new(37.5f, 5.2f), new(39f, 6f), new(40.9f, 5.5f), new(41.5f, 8.3f), new(32.3f, 8.4f), new(32.2f, 10.2f), new(31f, 10.2f), new(30.9f, 10.9f),
        new(24.2f, 10.9f), new(24.2f, 10.1f), new(0f, 9.6f), new(0f, 25.4f), new(7f, 21.7f), new(7.4f, 24.1f), new(12.1f, 21.3f), new(13.3f, 21.2f),
        new(13.3f, 22.3f), new(14.8f, 22.4f), new(15.1f, 21.2f), new(17.7f, 21.2f), new(18.3f, 20.7f), new(18.4f, 16.9f), new(24.2f, 16.9f), new(24.2f, 16.1f),
        new(26.2f, 14.7f), new(30.9f, 14.7f), new(31.2f, 17.8f), new(34.3f, 19.2f), new(34.3f, 22.2f), new(26.9f, 32.7f), new(34.6f, 34.9f), new(34.6f, 32.8f),
        new(37.2f, 28.6f), new(38.7f, 28.5f), new(38.2f, 27f), new(39.5f, 25f), new(43.9f, 25.4f), new(40.9f, 23.5f), new(41f, 21.1f), new(42.7f, 20.3f),
        new(44f, 23.6f), new(43.5f, 21.6f), new(44.2f, 20.3f), new(47.2f, 20.5f), new(48f, 22f), new(47.3f, 24.1f), new(44.1f, 24.8f), new(44.2f, 25.3f),
        new(48.4f, 25f), new(49.3f, 27.3f), new(51.3f, 40.4f), new(52.5f, 40.8f), new(60.6f, 38.3f), new(57.7f, 24.2f), new(58.2f, 17.8f), new(60f, 16f),
        new(62.8f, 16f), new(63.4f, 16.7f), new(82.9f, 16.5f), new(85.4f, 15.2f), new(85.5f, 13.8f), new(100f, 14f), new(99.3f, 13f),
    ];

    public static readonly Vector2[] Baykus =
    [
        new(0f, 8.3f), new(0.5f, 20.2f), new(2f, 22.7f), new(2.1f, 24.1f), new(5f, 23.6f), new(3.5f, 16.4f), new(4.5f, 15.2f), new(18.1f, 15.1f),
        new(20.1f, 13.4f), new(22f, 13.1f), new(22f, 12.4f), new(23.2f, 11.5f), new(27.8f, 11.5f), new(27.9f, 14.1f), new(29.7f, 15.9f), new(29.9f, 17.3f),
        new(25.1f, 25.5f), new(31.9f, 28.7f), new(31.8f, 26.9f), new(34.8f, 20.3f), new(35.7f, 19.8f), new(38.7f, 20.6f), new(38.7f, 19.9f), new(36.2f, 18.9f),
        new(36.3f, 16.8f), new(37.9f, 16f), new(38.6f, 17.4f), new(38.5f, 18.9f), new(39.2f, 19.2f), new(39.6f, 16.1f), new(41.4f, 16.2f), new(41.7f, 19.1f),
        new(38.9f, 19.8f), new(39f, 20.5f), new(42.8f, 20f), new(45.3f, 33.4f), new(53.1f, 30.6f), new(51.6f, 27f), new(50.4f, 18.5f), new(51.1f, 18.4f),
        new(50.8f, 14.3f), new(51.9f, 13.3f), new(80.1f, 13f), new(80.2f, 11.2f), new(80.7f, 12.3f), new(100f, 11.8f), new(100f, 8.6f), new(99.5f, 8.2f),
        new(80.6f, 8.1f), new(80.2f, 9.2f), new(80.1f, 6.7f), new(45.3f, 7.1f), new(45.4f, 5.3f), new(51.3f, 5.3f), new(51.3f, 4.7f), new(48.3f, 4.7f),
        new(47.6f, 2.8f), new(41.9f, 2.8f), new(41.4f, 0f), new(38.1f, 0f), new(38f, 1.6f), new(37f, 3.1f), new(37f, 6.6f), new(36.2f, 7.1f),
        new(29.7f, 6.7f), new(28.6f, 7.1f), new(28.6f, 8.1f),
    ];

    public static readonly Vector2[] Yildirim =
    [
        new(0f, 18f), new(2.6f, 17.1f), new(6.1f, 17.2f), new(6.1f, 15.6f), new(7f, 15.5f), new(7.3f, 17.3f), new(6.2f, 17.5f), new(7f, 18.1f),
        new(6.4f, 18.9f), new(7f, 19.7f), new(8.7f, 19.7f), new(9.2f, 18.7f), new(8.6f, 18.1f), new(9.4f, 17.5f), new(8.3f, 17.3f), new(8.6f, 15.1f),
        new(12.8f, 15.1f), new(15.9f, 17.3f), new(18.4f, 17.6f), new(18.4f, 15f), new(17.5f, 14.9f), new(16.7f, 13.7f), new(17.6f, 11.4f), new(19.8f, 11.4f),
        new(21f, 12.4f), new(20.5f, 14f), new(18.6f, 15f), new(18.6f, 17.7f), new(22.4f, 18.2f), new(23.5f, 14f), new(25.9f, 14.6f), new(24.2f, 13.4f),
        new(24.8f, 11.9f), new(25.3f, 12f), new(26.2f, 14.6f), new(25.7f, 12f), new(27.7f, 12.1f), new(28f, 13.5f), new(26.8f, 14.5f), new(28.7f, 13.7f),
        new(29.3f, 15.7f), new(35.8f, 15f), new(35.8f, 12.8f), new(40.7f, 11.5f), new(54.6f, 11.9f), new(55.5f, 11.5f), new(55.7f, 12.2f), new(57.1f, 12.5f),
        new(67.9f, 12.2f), new(68.2f, 12.9f), new(69.9f, 12.1f), new(71.3f, 12.5f), new(71.1f, 10.4f), new(70.4f, 10.4f), new(70.5f, 11.6f), new(56.7f, 11.2f),
        new(56.7f, 9.4f), new(55.4f, 9.4f), new(55.4f, 8.9f), new(82.4f, 8.6f), new(84.5f, 9.4f), new(100f, 9.4f), new(100f, 6.3f), new(84.5f, 6.3f),
        new(82.4f, 7.3f), new(45.2f, 7f), new(45.2f, 6.4f), new(41.7f, 6.4f), new(41.6f, 5.1f), new(53.7f, 6f), new(53.7f, 2f), new(39.5f, 2.9f),
        new(38.9f, 0f), new(37f, 0f), new(36.4f, 2.9f), new(24.6f, 2.5f), new(24.6f, 5.5f), new(33.2f, 5.2f), new(33.2f, 6.4f), new(23.9f, 7.1f),
        new(23.4f, 9.2f), new(14.9f, 9.2f), new(14.4f, 7.6f), new(5.8f, 7.6f), new(3.2f, 8.7f), new(0.6f, 8.3f),
    ];
}
