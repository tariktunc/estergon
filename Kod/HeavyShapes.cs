using Godot;

namespace Estergon;

/// <summary>Ağır silahların yandan siluetleri; ölçüsü ve yönü WeaponShapes ile aynıdır.</summary>
public static class HeavyShapes
{
    public static readonly Vector2[] Rifle =
    [
        new(100f, 4f), new(98.2f, 3.9f), new(98f, 5.4f), new(97.2f, 5.2f), new(97.2f, 3.9f), new(96f, 3.9f), new(95.8f, 5.4f), new(95f, 5.2f),
        new(95f, 3.9f), new(81.7f, 4.2f), new(81.5f, 0f), new(80.2f, 0f), new(80f, 4.2f), new(78.7f, 4.2f), new(78.5f, 3.2f), new(75.5f, 3.2f),
        new(75.4f, 4f), new(74.8f, 4f), new(74.8f, 3.2f), new(73f, 3.2f), new(72.9f, 4f), new(72.3f, 4f), new(72.3f, 3.2f), new(70.5f, 3.2f),
        new(70.5f, 4f), new(69.8f, 4f), new(69.8f, 3.2f), new(68.1f, 3.2f), new(68f, 4f), new(67.3f, 4f), new(67.3f, 3.2f), new(65.7f, 3.2f),
        new(65.5f, 4f), new(64.8f, 4f), new(64.8f, 3.2f), new(63.1f, 3.2f), new(63f, 4f), new(62.4f, 4f), new(62.4f, 3.2f), new(60.7f, 3.2f),
        new(60.5f, 4f), new(59.9f, 4f), new(59.9f, 3.2f), new(58.2f, 3.2f), new(58.2f, 4f), new(57.5f, 4f), new(57.5f, 3.2f), new(54.3f, 3.1f),
        new(54.3f, 2f), new(55.5f, 2f), new(55.5f, 1.6f), new(53.6f, 1.6f), new(53.5f, 2.2f), new(38.7f, 1.9f), new(38.4f, 0.3f), new(38.8f, 2.9f),
        new(37.3f, 3.5f), new(33.2f, 3.5f), new(27.4f, 8f), new(25.4f, 8.7f), new(23.6f, 8.3f), new(22.1f, 6.8f), new(2.6f, 6.8f), new(2.5f, 5.6f),
        new(0.5f, 5.6f), new(0f, 6.1f), new(0.5f, 18.6f), new(2.8f, 19.9f), new(3f, 18.5f), new(11f, 14.4f), new(20f, 14.3f), new(23.1f, 15.4f),
        new(24.9f, 16.8f), new(27.6f, 16.9f), new(30.5f, 12.8f), new(33.9f, 10.2f), new(35f, 10.7f), new(36.2f, 12.8f), new(37.8f, 13.4f), new(39.8f, 13.2f),
        new(42f, 11.8f), new(41.8f, 13.5f), new(43f, 12.8f), new(43f, 17.2f), new(43.8f, 17.4f), new(51.9f, 16f), new(52.9f, 10.1f), new(55.7f, 10.1f),
        new(55.9f, 11.1f), new(58.9f, 10.6f), new(73f, 10.6f), new(76f, 11.1f), new(76.2f, 10f), new(80.1f, 10f), new(80.3f, 11.3f), new(81f, 11.6f),
        new(81.7f, 10f), new(81.7f, 6.7f), new(99.9f, 7f),
    ];

    public static readonly Vector2[] Shotgun =
    [
        new(0f, 10.6f), new(1.2f, 13.4f), new(3.7f, 14.8f), new(5.5f, 14.1f), new(10.4f, 10.2f), new(14.8f, 9.2f), new(15.8f, 9.4f), new(16.7f, 12.1f),
        new(18.8f, 12.9f), new(22.9f, 12.3f), new(25f, 10.8f), new(26.8f, 10.6f), new(28.9f, 8.7f), new(53.4f, 9.2f), new(53.5f, 10.7f), new(55.2f, 11.2f),
        new(79.3f, 10.9f), new(79.5f, 9.2f), new(87.8f, 9.4f), new(88.5f, 8.5f), new(88.5f, 6.4f), new(87.8f, 6.1f), new(87.9f, 5.2f), new(88.7f, 5.8f),
        new(100f, 5.6f), new(100f, 1.7f), new(98.3f, 1.7f), new(98f, 3.6f), new(97.5f, 3.5f), new(97.4f, 1.7f), new(95.6f, 1.7f), new(95.6f, 3.1f),
        new(95f, 3.6f), new(94.7f, 1.7f), new(88.7f, 1.5f), new(87.9f, 2.1f), new(87.8f, 0.1f), new(85.8f, 2.1f), new(82.8f, 2.1f), new(82.7f, 1f),
        new(20.6f, 1.5f), new(20.2f, 0f), new(20.2f, 1.5f), new(17.5f, 1.6f), new(9.6f, 5.2f), new(1.8f, 7.2f), new(0.3f, 8.5f),
    ];

    public static readonly Vector2[] Lmg =
    [
        new(100f, 7.5f), new(86.2f, 7.8f), new(86.1f, 6f), new(85.7f, 6f), new(85.8f, 0f), new(83.9f, 0f), new(84.2f, 6f), new(83.8f, 6f),
        new(83.7f, 7.8f), new(60.9f, 7.7f), new(60.8f, 6.4f), new(56f, 6.7f), new(56f, 5.8f), new(57f, 5.8f), new(57f, 4.8f), new(29.4f, 5f),
        new(29.2f, 3.8f), new(27.8f, 2.9f), new(27.8f, 0.5f), new(27.1f, 0.5f), new(26.8f, 4.5f), new(24.1f, 4.6f), new(24.1f, 5.7f), new(23.2f, 6f),
        new(23.2f, 7.2f), new(21.9f, 7.2f), new(21.5f, 7.8f), new(3.1f, 7.6f), new(3.1f, 6.1f), new(0.3f, 6.1f), new(0f, 19f), new(1.9f, 19.2f),
        new(3.1f, 15.1f), new(3.2f, 10.8f), new(21.5f, 10.6f), new(21.9f, 11.2f), new(23.2f, 11.2f), new(23.4f, 12.7f), new(29.1f, 12.7f), new(30.5f, 13.5f),
        new(30.6f, 15.9f), new(25.6f, 23.9f), new(31.1f, 25.2f), new(31f, 23.9f), new(32.6f, 20.8f), new(33.8f, 20.5f), new(33.4f, 19.4f), new(34f, 18.1f),
        new(41f, 18f), new(41f, 15.3f), new(41.5f, 14.7f), new(44.1f, 14.1f), new(44.2f, 22.8f), new(51.7f, 22.8f), new(51.9f, 14f), new(53.6f, 14f),
        new(54.4f, 13.3f), new(66f, 13f), new(66f, 14.2f), new(65.5f, 14.6f), new(65.8f, 17.6f), new(65.3f, 24.9f), new(66f, 25.6f), new(68.3f, 25.6f),
        new(69f, 24.9f), new(68.5f, 17.9f), new(68.9f, 14.6f), new(68.3f, 14.2f), new(68.3f, 13f), new(86.1f, 13f), new(86.2f, 9.9f), new(100f, 10.4f),
    ];
}
