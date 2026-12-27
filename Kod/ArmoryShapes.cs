using Godot;

namespace Estergon;

/// <summary>Sonradan gelen silahların yandan siluetleri; ölçüsü ve yönü WeaponShapes ile aynıdır. Kaynak/silah/golge.py yazar.</summary>
public static class ArmoryShapes
{
    public static readonly Vector2[] Kaplan =
    [
        new(35.1f, 0f), new(35.1f, 2f), new(33.9f, 3.6f), new(33.8f, 5.9f), new(32.3f, 6.6f), new(28.5f, 6.6f), new(26.9f, 8.2f), new(25.7f, 8f),
        new(25.3f, 10f), new(21.8f, 10.4f), new(18.6f, 11.4f), new(15.6f, 10.7f), new(2f, 11f), new(0.4f, 11.4f), new(0.4f, 15f), new(0f, 21.2f),
        new(2.8f, 21.4f), new(13.8f, 18.2f), new(24.2f, 15f), new(26.9f, 15f), new(27.3f, 17.5f), new(25.5f, 23.4f), new(25.8f, 24.8f), new(28.4f, 25.5f),
        new(30.1f, 25f), new(29.9f, 23.6f), new(31.7f, 17.6f), new(32.9f, 16.8f), new(32.9f, 14.6f), new(33.8f, 14.6f), new(35.1f, 17f), new(34.7f, 14.6f),
        new(38.1f, 14.4f), new(38.4f, 17.2f), new(37.9f, 17.6f), new(34.9f, 17.6f), new(35f, 18f), new(38.5f, 17.8f), new(39.8f, 17.2f), new(40.4f, 18.6f),
        new(40.9f, 16.5f), new(41.5f, 19.7f), new(43.1f, 23.4f), new(45.1f, 26.5f), new(46.9f, 28.7f), new(51.3f, 32.5f), new(54.3f, 29f), new(55.3f, 26.9f),
        new(54.1f, 26.3f), new(50.9f, 23.2f), new(49.5f, 21.2f), new(47.5f, 16.4f), new(47.5f, 13.8f), new(53.3f, 13.5f), new(55.5f, 14.2f), new(57.3f, 13.4f),
        new(70f, 13f), new(71.3f, 12.3f), new(89.1f, 12.3f), new(91.6f, 12.5f), new(91.6f, 12f), new(99.2f, 12f), new(100f, 11.3f), new(100f, 9.8f),
        new(99.2f, 9.1f), new(91.4f, 9.2f), new(91.4f, 5.2f), new(90.2f, 4.8f), new(88.7f, 9.6f), new(82.4f, 9.7f), new(80f, 8.8f), new(78.2f, 9.7f),
        new(72.2f, 9.7f), new(72.1f, 9f), new(78.5f, 9f), new(80f, 8.2f), new(79.8f, 7f), new(72.1f, 7f), new(71.1f, 6f), new(59.3f, 5.8f),
        new(55.3f, 5.2f), new(50.5f, 5.3f), new(50.8f, 6.6f), new(44.5f, 6.6f), new(44.5f, 5.9f), new(41.9f, 5.9f), new(42.5f, 3.6f), new(40.8f, 2.2f),
        new(39.3f, 2.2f), new(38.9f, 0f),
    ];

    public static readonly Vector2[] Sahin =
    [
        new(47.2f, 0.6f), new(43.1f, 1.7f), new(42.8f, 0.4f), new(40.7f, 0.4f), new(40.5f, 1.6f), new(37.8f, 1.2f), new(37.5f, 1.9f), new(34.1f, 1.8f),
        new(34.1f, 5.4f), new(37.3f, 5.3f), new(39.5f, 6.2f), new(40.8f, 5.7f), new(41.4f, 8.3f), new(32.1f, 8.4f), new(32.1f, 10.1f), new(30.8f, 10.8f),
        new(24.3f, 10.8f), new(23.5f, 10.2f), new(7.2f, 10.2f), new(7f, 9.6f), new(0f, 9.6f), new(0f, 25.5f), new(1f, 24.8f), new(7.4f, 21.9f),
        new(7.4f, 24.2f), new(12.3f, 21.4f), new(13.6f, 22.6f), new(15.2f, 21.4f), new(18.5f, 20.8f), new(18.5f, 17f), new(24.3f, 17f), new(26.3f, 14.8f),
        new(30.7f, 14.8f), new(31.1f, 18f), new(34.3f, 19.5f), new(34.3f, 21.2f), new(31.8f, 25.5f), new(26.7f, 32.8f), new(33.9f, 34.9f), new(37.3f, 28.6f),
        new(38.7f, 28.6f), new(38.3f, 27.1f), new(39.6f, 25f), new(41.8f, 24.9f), new(43.4f, 25.5f), new(46.4f, 25f), new(42.1f, 24.3f), new(40.8f, 23f),
        new(41.5f, 20.8f), new(42.6f, 20.5f), new(42.9f, 22.6f), new(44.3f, 20.5f), new(46.7f, 20.5f), new(47.9f, 22.1f), new(47.1f, 24.9f), new(48.3f, 25.1f),
        new(49.3f, 27.7f), new(49.8f, 32.9f), new(51.1f, 38.4f), new(51.1f, 40.2f), new(52.6f, 40.8f), new(60.7f, 38.5f), new(58.7f, 30.5f), new(58.1f, 22.6f),
        new(58.3f, 17.8f), new(59.9f, 16.7f), new(62.7f, 16.1f), new(63.9f, 16.6f), new(84.2f, 16.5f), new(85.5f, 14f), new(86.8f, 14.4f), new(91.4f, 14.4f),
        new(91.4f, 14f), new(100f, 14.2f), new(100f, 11.6f), new(91.4f, 11.8f), new(90.8f, 10f), new(84.7f, 10.2f), new(84.5f, 9.3f), new(65.9f, 9.1f),
        new(63.3f, 8.9f), new(62.7f, 9.7f), new(60.3f, 9.2f), new(59.7f, 8.3f), new(53.7f, 8.3f), new(51.5f, 6.2f), new(55.3f, 6.3f), new(55.3f, 1.4f),
        new(52.6f, 1.4f), new(52.3f, 0f),
    ];

    public static readonly Vector2[] Baykus =
    [
        new(37.9f, 0f), new(37.7f, 2.2f), new(36.9f, 2.9f), new(36.7f, 5.1f), new(36.9f, 6.6f), new(29.5f, 6.6f), new(28.5f, 7f), new(28.1f, 8.2f),
        new(22.1f, 8.2f), new(22.1f, 8f), new(0.8f, 8f), new(0f, 8.2f), new(0f, 13.9f), new(0.4f, 20.3f), new(2f, 24.3f), new(4.6f, 24.1f),
        new(5f, 22.8f), new(3.8f, 20f), new(3.6f, 16.5f), new(5f, 15.2f), new(18.5f, 15.2f), new(23.3f, 11.6f), new(27.7f, 11.6f), new(27.7f, 14.2f),
        new(29.7f, 16.1f), new(29.7f, 17.7f), new(27.9f, 20.8f), new(27.1f, 21.8f), new(25f, 25.5f), new(32f, 28.7f), new(31.9f, 26.9f), new(33.1f, 24.6f),
        new(34.5f, 21.1f), new(35.2f, 20f), new(38.4f, 20.8f), new(39.5f, 20.6f), new(39.3f, 19.7f), new(38.2f, 19.8f), new(36.5f, 19.1f), new(36.2f, 17.4f),
        new(37.3f, 16.2f), new(38.5f, 17.4f), new(38.5f, 19.3f), new(39.3f, 19.3f), new(39.3f, 17f), new(39.7f, 16.2f), new(41.1f, 16.2f), new(41.7f, 16.9f),
        new(41.7f, 18.9f), new(39.9f, 19.6f), new(40.1f, 20.5f), new(42.6f, 20f), new(42.9f, 23f), new(43.5f, 25.3f), new(44.3f, 29.9f), new(45.3f, 32.3f),
        new(45.1f, 33.3f), new(46.9f, 32.9f), new(51.5f, 31.5f), new(53.3f, 30.7f), new(52.7f, 29.9f), new(51.7f, 26.9f), new(51.5f, 24.8f), new(50.7f, 21.3f),
        new(50.5f, 18.6f), new(50.9f, 17.8f), new(50.9f, 14.4f), new(52.2f, 13.6f), new(56.1f, 13.6f), new(56.7f, 13.2f), new(80.2f, 13.2f), new(80.5f, 12.4f),
        new(94.7f, 12.4f), new(99.6f, 12.3f), new(100f, 11.8f), new(100f, 8.6f), new(99.6f, 8.1f), new(94.7f, 8f), new(80.5f, 8f), new(80.2f, 9.2f),
        new(80.2f, 6.6f), new(45.8f, 6.6f), new(45.5f, 5.4f), new(51.4f, 5.4f), new(51.4f, 4.6f), new(48.4f, 4.6f), new(48.4f, 3.4f), new(47.7f, 2.7f),
        new(41.8f, 2.6f), new(41.5f, 0f),
    ];

    public static readonly Vector2[] Cakal =
    [
        new(33f, 0.2f), new(33f, 3.8f), new(34.1f, 5.5f), new(32.3f, 4f), new(31.2f, 4.6f), new(30.8f, 3.4f), new(29.6f, 3.2f), new(28.8f, 4.6f),
        new(28.9f, 6.2f), new(27.6f, 7.4f), new(23.4f, 7.6f), new(23f, 8.6f), new(2.9f, 9.6f), new(0f, 9.1f), new(1.6f, 21.6f), new(2.5f, 21.6f),
        new(5.4f, 19f), new(10f, 15.4f), new(13.6f, 13.6f), new(13f, 12f), new(10.8f, 12.9f), new(8.2f, 14.6f), new(4.4f, 17.7f), new(3.4f, 11.8f),
        new(13.7f, 11.3f), new(14.2f, 13.4f), new(21f, 13.1f), new(23.6f, 13.4f), new(25.6f, 12.5f), new(28.2f, 13f), new(28.6f, 15f), new(26.2f, 23f),
        new(28.8f, 24.2f), new(30.6f, 24.4f), new(30.6f, 22.3f), new(31.4f, 19.3f), new(32.8f, 15.8f), new(34.2f, 16.2f), new(37.9f, 16.2f), new(35.6f, 15.8f),
        new(35.4f, 14.3f), new(36.2f, 13f), new(38.3f, 12.8f), new(38.4f, 16.7f), new(37.9f, 18f), new(39f, 17.7f), new(39.2f, 15.8f), new(40.6f, 16.6f),
        new(41.5f, 22f), new(41.5f, 23.8f), new(43.2f, 29f), new(50f, 27f), new(48.6f, 23.2f), new(48f, 20f), new(47.4f, 11.8f), new(52.4f, 11.3f),
        new(52.2f, 13.9f), new(57.2f, 13.2f), new(68.2f, 13f), new(68.9f, 10.7f), new(69.9f, 10.4f), new(75.2f, 10.4f), new(79f, 10.7f), new(79f, 11.9f),
        new(80.2f, 11.9f), new(80.2f, 10.4f), new(91.3f, 10.3f), new(93f, 11.4f), new(99.9f, 11.4f), new(100f, 7.6f), new(93f, 7.6f), new(91.3f, 8.6f),
        new(80.2f, 8.6f), new(77.2f, 7.8f), new(78.2f, 6.8f), new(77.4f, 4.4f), new(75.4f, 4.4f), new(75.9f, 5.9f), new(70.4f, 6f), new(70.4f, 5.2f),
        new(62f, 5.1f), new(54.4f, 5.2f), new(54.4f, 6f), new(49f, 5.7f), new(49f, 5.2f), new(42.3f, 5.4f), new(43.2f, 4.3f), new(43.2f, 2.6f),
        new(39f, 2.8f), new(36.8f, 0f),
    ];

    public static readonly Vector2[] Turna =
    [
        new(43.3f, 0.3f), new(43.3f, 4.9f), new(44f, 6.6f), new(39.2f, 6.6f), new(35.6f, 8.4f), new(35.6f, 15.9f), new(39.5f, 15.8f), new(39.5f, 12.6f),
        new(41.2f, 10.8f), new(62f, 11f), new(75f, 11.7f), new(77.6f, 14f), new(77.7f, 16.2f), new(69.6f, 16.2f), new(68.2f, 15f), new(76.2f, 15f),
        new(76.2f, 14.1f), new(65.5f, 14.1f), new(65.5f, 16.2f), new(61f, 16.2f), new(56.6f, 15.2f), new(55.2f, 13.5f), new(56.5f, 11.4f), new(54.2f, 12.6f),
        new(53.9f, 16.2f), new(39.8f, 16.2f), new(35.2f, 16.5f), new(33.2f, 15.8f), new(16.7f, 15.8f), new(16.6f, 16.6f), new(13.2f, 16.6f), new(11.3f, 14.4f),
        new(1.2f, 14.3f), new(0f, 16.5f), new(0f, 26.6f), new(1.2f, 31.7f), new(5.3f, 31.7f), new(6.8f, 30.4f), new(20f, 26.6f), new(21.6f, 25.9f),
        new(21.6f, 43.2f), new(25f, 43.4f), new(30.2f, 41.6f), new(30.2f, 29.7f), new(32.2f, 32.2f), new(34.2f, 31.9f), new(32.6f, 29.9f), new(35.1f, 25.4f),
        new(38.2f, 24f), new(42f, 24.5f), new(42.2f, 26.2f), new(39.6f, 30.1f), new(38.2f, 34.1f), new(39.5f, 37.8f), new(44.9f, 38.2f), new(47.2f, 30.6f),
        new(49.5f, 28.4f), new(49.7f, 24.6f), new(51.8f, 27.2f), new(52.1f, 24.6f), new(54.6f, 26.2f), new(55.2f, 24.6f), new(57.2f, 25.4f), new(59.2f, 24.6f),
        new(65.4f, 24.6f), new(65.4f, 25.8f), new(73.4f, 25.8f), new(72.6f, 27.4f), new(73.2f, 30f), new(71.3f, 35f), new(72f, 38.2f), new(77.2f, 38.2f),
        new(77.2f, 33.5f), new(76.4f, 25.8f), new(78.7f, 25.8f), new(81.4f, 21.4f), new(85f, 20.3f), new(91f, 20.7f), new(100f, 20.7f), new(100f, 18f),
        new(91f, 18f), new(85f, 18.4f), new(81.7f, 17.2f), new(81.4f, 10.2f), new(78.4f, 8.6f), new(78.4f, 6.6f), new(55.4f, 6.6f), new(56.6f, 3.4f),
        new(51f, 3.6f), new(48.2f, 0f),
    ];

    public static readonly Vector2[] Vasak =
    [
        new(46f, 0f), new(46f, 2f), new(44.6f, 4.2f), new(44.7f, 6.9f), new(37.6f, 6.9f), new(36.8f, 8.3f), new(34.4f, 8.3f), new(28.2f, 10.8f),
        new(22.1f, 11.6f), new(7.5f, 11.8f), new(7.8f, 14.8f), new(18.1f, 15.6f), new(18.6f, 17.8f), new(8.1f, 24f), new(4.2f, 22.2f), new(4.2f, 17.1f),
        new(4.8f, 16f), new(7.2f, 14.9f), new(6.8f, 11.8f), new(0.8f, 11.7f), new(0f, 12.4f), new(0.6f, 19.4f), new(0.6f, 23f), new(0f, 29f),
        new(1.9f, 30.3f), new(3.8f, 30.2f), new(23.3f, 18.6f), new(25.1f, 18f), new(35.4f, 17.6f), new(36.8f, 19.6f), new(36.6f, 21.2f), new(30.7f, 28.4f),
        new(32.2f, 29.4f), new(37.8f, 31.8f), new(38.8f, 30.6f), new(43.8f, 21.8f), new(43.9f, 19.3f), new(45.2f, 19.9f), new(46.3f, 22f), new(44f, 22.6f),
        new(49.9f, 22.6f), new(49.6f, 22f), new(47.1f, 22f), new(47f, 18.3f), new(50.6f, 18.3f), new(50.6f, 20.5f), new(51.5f, 20.8f), new(51.6f, 23.4f),
        new(52.3f, 23.4f), new(52.3f, 20.2f), new(52.8f, 21f), new(54f, 28.3f), new(56.4f, 37.6f), new(57.1f, 39.5f), new(65.7f, 36.6f), new(66.2f, 36f),
        new(64f, 29f), new(63f, 24.8f), new(62.2f, 18.4f), new(65.4f, 17f), new(75.6f, 16.6f), new(88.4f, 16.4f), new(90.2f, 17.1f), new(90.2f, 15f),
        new(91.3f, 14.2f), new(94.1f, 14.6f), new(100f, 14.6f), new(100f, 11.8f), new(92.5f, 12f), new(92.6f, 10.9f), new(94f, 10.9f), new(94f, 9.3f),
        new(92.5f, 9.3f), new(91.5f, 8.2f), new(91.1f, 6.4f), new(89.7f, 6.2f), new(88.9f, 5f), new(89f, 7.8f), new(70.8f, 7.8f), new(67.2f, 7.7f),
        new(65.4f, 6.9f), new(55.8f, 6.9f), new(55.2f, 6.7f), new(62.6f, 6.7f), new(62.6f, 5.7f), new(58.8f, 5.7f), new(58.8f, 3.9f), new(58f, 3.3f),
        new(51f, 3.3f), new(50.3f, 0f),
    ];

    public static readonly Vector2[] Lacin =
    [
        new(60.7f, 0f), new(60.6f, 1.6f), new(57.5f, 2.4f), new(49f, 1.8f), new(49f, 7.2f), new(57.7f, 6.6f), new(58.9f, 7.3f), new(64.9f, 7.3f),
        new(64.6f, 9.3f), new(40.8f, 9.3f), new(38.4f, 11.5f), new(3f, 11.5f), new(0f, 13.6f), new(0f, 16.6f), new(3.2f, 33.7f), new(4f, 34.4f),
        new(12f, 34.4f), new(12.8f, 33.9f), new(12.4f, 30.6f), new(15.8f, 27.9f), new(18.8f, 26.2f), new(20f, 27.1f), new(23f, 24.8f), new(24.2f, 24.6f),
        new(25f, 31.5f), new(26.1f, 35.8f), new(27.9f, 40.3f), new(37.1f, 37f), new(34.9f, 31f), new(33.9f, 25.4f), new(33.8f, 22.8f), new(35.7f, 21f),
        new(41.2f, 19.6f), new(43.5f, 19.6f), new(45.1f, 20.9f), new(45.1f, 22.6f), new(42.9f, 25.4f), new(41.5f, 29.3f), new(41.3f, 33.5f), new(41.9f, 34.3f),
        new(51.3f, 34.3f), new(52.7f, 33.8f), new(55.7f, 30.9f), new(59.3f, 26.2f), new(57.9f, 25.1f), new(52.6f, 31.5f), new(50.8f, 32.5f), new(48.7f, 32.5f),
        new(47.7f, 30.4f), new(51.3f, 23.7f), new(55.1f, 22.9f), new(54.9f, 20.5f), new(55.7f, 19.5f), new(58.5f, 19.5f), new(60.1f, 21.7f), new(58.4f, 24.4f),
        new(59.5f, 25.7f), new(63.1f, 21.5f), new(67.9f, 18.8f), new(72.9f, 18.8f), new(74.9f, 21.3f), new(77.2f, 21.3f), new(76.8f, 37.8f), new(77.6f, 39.3f),
        new(81.3f, 39.3f), new(82.4f, 37.8f), new(81.8f, 30.5f), new(81.9f, 24.3f), new(81.4f, 21.3f), new(83.8f, 21.3f), new(83.8f, 20.3f), new(89.7f, 20.3f),
        new(91.1f, 19.5f), new(91.4f, 16f), new(100f, 16f), new(100f, 12.6f), new(97.9f, 12.9f), new(89f, 12.8f), new(89f, 13.1f), new(77.6f, 12.7f),
        new(78.2f, 11f), new(76.6f, 9.3f), new(69.3f, 9.3f), new(68.7f, 6.5f), new(69.9f, 7.2f), new(75.2f, 7.6f), new(75.2f, 1.4f), new(68.7f, 2.1f),
        new(63.4f, 1.6f), new(63.3f, 0f),
    ];

    public static readonly Vector2[] Simsek =
    [
        new(45.1f, 0f), new(45.1f, 1.8f), new(39.1f, 2f), new(38.6f, 1.6f), new(32.2f, 1.6f), new(32.2f, 5.4f), new(38.6f, 5.4f), new(38.9f, 5f),
        new(47.8f, 5.2f), new(49.4f, 5.5f), new(43.7f, 5.5f), new(40.1f, 6.4f), new(34.7f, 6.6f), new(33.5f, 8.4f), new(29.7f, 9f), new(28.9f, 9.6f),
        new(25f, 10.7f), new(21f, 10.7f), new(21f, 7.6f), new(11.6f, 7.6f), new(11.4f, 10.4f), new(10.6f, 10.7f), new(10.5f, 9.2f), new(8.9f, 8.4f),
        new(1f, 8.3f), new(0f, 9.5f), new(0f, 18f), new(1f, 19.2f), new(6.4f, 19.2f), new(6.7f, 20.8f), new(9.1f, 20.8f), new(8.6f, 18.5f),
        new(12.3f, 17f), new(12.3f, 16.2f), new(10.5f, 16.8f), new(10.5f, 14.4f), new(12.6f, 14.3f), new(13f, 16.6f), new(20.2f, 14.3f), new(22.3f, 13.2f),
        new(26.5f, 13.1f), new(26.5f, 14.6f), new(23.8f, 17.4f), new(23f, 18.6f), new(22.8f, 20.3f), new(26.6f, 22.3f), new(28.5f, 18.4f), new(29.7f, 17.3f),
        new(31f, 15f), new(31.1f, 13.1f), new(36.5f, 13.1f), new(36.9f, 14.8f), new(36.1f, 15.5f), new(33.1f, 15.4f), new(32f, 16f), new(43.4f, 16f),
        new(43.4f, 16.4f), new(49.9f, 16.4f), new(51.9f, 15.2f), new(54.8f, 11.8f), new(55.6f, 11.7f), new(75f, 11.7f), new(76.6f, 10.8f), new(76.6f, 13.6f),
        new(78.7f, 14.1f), new(81f, 14.1f), new(82.2f, 13.5f), new(87.7f, 13.5f), new(87.8f, 13.8f), new(91.4f, 13.4f), new(91.4f, 12.7f), new(82.2f, 12.6f),
        new(81.1f, 12f), new(79.2f, 12f), new(79.2f, 9.3f), new(76.6f, 9.3f), new(75.8f, 8.8f), new(93.9f, 8.8f), new(100f, 8.9f), new(100f, 6.6f),
        new(93.8f, 6.8f), new(56f, 6.8f), new(54.7f, 5.8f), new(60.6f, 5.8f), new(60.6f, 1.2f), new(54.7f, 1.2f), new(51.7f, 2f), new(51.1f, 1.7f),
        new(48f, 2f), new(47.8f, 0f),
    ];

    public static readonly Vector2[] Yildirim =
    [
        new(36.9f, 0f), new(36.7f, 2.4f), new(31.1f, 2.7f), new(29.5f, 2.4f), new(24.5f, 2.5f), new(24.5f, 5.6f), new(30.8f, 5.7f), new(33.1f, 5.3f),
        new(33.1f, 6.4f), new(26.3f, 6.6f), new(23.8f, 7f), new(23.4f, 9.2f), new(17.9f, 9f), new(18.1f, 11.6f), new(20.4f, 11.8f), new(20.6f, 13.8f),
        new(18.3f, 15f), new(17f, 14.3f), new(16.8f, 13.2f), new(17.6f, 12f), new(17.3f, 9.1f), new(15f, 9.1f), new(14.5f, 7.5f), new(5.8f, 7.5f),
        new(4.8f, 8.4f), new(0.4f, 8.3f), new(0.6f, 13.3f), new(0f, 18.1f), new(1.5f, 17.6f), new(4.8f, 17.6f), new(6.2f, 17.3f), new(6.2f, 15.6f),
        new(7.2f, 15.8f), new(7.2f, 17.2f), new(6.2f, 17.5f), new(6.6f, 19.6f), new(9.1f, 19.6f), new(9.5f, 17.5f), new(8.4f, 17.2f), new(8.7f, 15.2f),
        new(12.7f, 15.2f), new(15.8f, 17.4f), new(18f, 17.6f), new(20.8f, 18.4f), new(22.8f, 18.1f), new(23f, 15.7f), new(23.6f, 14.1f), new(26.5f, 14.7f),
        new(25.5f, 12.6f), new(27.4f, 12f), new(27.7f, 14.6f), new(28.7f, 13.8f), new(29.1f, 15.8f), new(35.9f, 15.2f), new(35.8f, 13f), new(40.8f, 11.6f),
        new(54f, 11.6f), new(55.6f, 12.3f), new(58f, 12.4f), new(67.9f, 12.4f), new(68f, 13f), new(69.8f, 12.4f), new(71.5f, 12.6f), new(71.3f, 10.4f),
        new(70.3f, 10.3f), new(70.7f, 11.4f), new(58f, 11.4f), new(56.9f, 11.2f), new(56.9f, 9.4f), new(55.5f, 9f), new(67.9f, 8.8f), new(82.4f, 8.8f),
        new(84.4f, 9.5f), new(100f, 9.5f), new(100f, 6.2f), new(84.4f, 6.2f), new(82.4f, 7.2f), new(74.9f, 7f), new(45.3f, 7f), new(45.3f, 6.4f),
        new(41.8f, 6.4f), new(41.7f, 5.2f), new(47.6f, 6f), new(53.9f, 6.1f), new(53.9f, 2f), new(47.6f, 2f), new(45.5f, 2.4f), new(40.1f, 2.6f),
        new(39.1f, 2.4f), new(39.3f, 0.4f),
    ];

    public static readonly Vector2[] Akinci =
    [
        new(48.7f, 0f), new(48.3f, 0.5f), new(48.4f, 3.4f), new(47.9f, 3.8f), new(40.7f, 3.8f), new(38.6f, 3.3f), new(31.5f, 3.4f), new(31.5f, 7.6f),
        new(38.6f, 7.6f), new(40.6f, 7.2f), new(43.5f, 7.2f), new(43.5f, 8.9f), new(22f, 8.9f), new(21.6f, 10.3f), new(19.2f, 10.4f), new(18.2f, 14.7f),
        new(16.4f, 14.3f), new(17.8f, 13f), new(18.5f, 10.4f), new(7.9f, 10.4f), new(3.6f, 10.7f), new(3.6f, 12.6f), new(2.1f, 11.8f), new(0f, 12f),
        new(0.6f, 16f), new(0.6f, 23.3f), new(0.4f, 26.5f), new(2.4f, 26.1f), new(3.5f, 25.2f), new(3.6f, 22.2f), new(12.8f, 22.2f), new(13.2f, 19.6f),
        new(15.4f, 17.8f), new(25.9f, 17.8f), new(26.7f, 18.6f), new(26.7f, 19.8f), new(22.2f, 26.3f), new(22.2f, 26.9f), new(26.5f, 28.3f), new(27.5f, 28.1f),
        new(27.5f, 27f), new(28.7f, 24.5f), new(29.7f, 24.2f), new(29.5f, 22.7f), new(30.5f, 21.8f), new(35.4f, 21.8f), new(32.9f, 21.4f), new(32.3f, 20f),
        new(32.7f, 18.8f), new(35.1f, 18.7f), new(36.1f, 19.4f), new(35.5f, 21.2f), new(36.5f, 21.8f), new(36.5f, 23.5f), new(37.1f, 24f), new(43.9f, 24f),
        new(43.9f, 20.5f), new(44.6f, 20.3f), new(44.3f, 17.2f), new(46.3f, 16f), new(46.9f, 16.2f), new(77.8f, 16.2f), new(78f, 14.4f), new(93.7f, 14.4f),
        new(93.8f, 14.7f), new(100f, 14.7f), new(100f, 12.4f), new(93.8f, 12.4f), new(93.7f, 12.6f), new(77.9f, 12.6f), new(77.8f, 8.9f), new(68.7f, 8.9f),
        new(68.7f, 10.3f), new(73.5f, 10.3f), new(73.5f, 12f), new(67.9f, 12f), new(68.1f, 9f), new(67.6f, 8.9f), new(55.9f, 8.9f), new(55.2f, 8.8f),
        new(55.2f, 7.2f), new(63.3f, 8f), new(64.6f, 8.3f), new(71.9f, 8.3f), new(71.9f, 2.7f), new(64.6f, 2.7f), new(55.3f, 3.8f), new(51.7f, 3.3f),
        new(51.9f, 0.5f), new(51.5f, 0f),
    ];

    public static readonly Vector2[] Sipahi =
    [
        new(36.9f, 0f), new(36.5f, 1f), new(26.7f, 0.5f), new(26.7f, 4.3f), new(32.5f, 4f), new(32.5f, 4.8f), new(34.8f, 5.2f), new(34.9f, 6.3f),
        new(33.1f, 5.1f), new(30.5f, 6.5f), new(26.9f, 6.5f), new(25.1f, 7.3f), new(23.4f, 9.3f), new(18.8f, 10.3f), new(12.8f, 10.3f), new(8.4f, 10f),
        new(1.8f, 10f), new(0.2f, 10.6f), new(0.6f, 17f), new(0f, 21.8f), new(0.7f, 23f), new(3.8f, 22.6f), new(7.6f, 21.4f), new(14.3f, 18.6f),
        new(18.2f, 17.6f), new(22.6f, 15.8f), new(25.5f, 15f), new(31.1f, 15f), new(32.4f, 17.1f), new(32.3f, 18.7f), new(29.7f, 22.6f), new(28.9f, 24.6f),
        new(29.5f, 26.2f), new(32.3f, 27.9f), new(34.1f, 28.3f), new(34.3f, 26.2f), new(36.5f, 23.1f), new(37.9f, 17.6f), new(38.7f, 17.6f), new(39.2f, 22.1f),
        new(40.5f, 22.1f), new(39.9f, 19f), new(40.7f, 17.6f), new(43.3f, 17.6f), new(42.8f, 20.4f), new(41.1f, 22f), new(43.1f, 21.5f), new(44.1f, 17.6f),
        new(45.1f, 19.2f), new(46.5f, 17.5f), new(47.3f, 26.9f), new(47.2f, 29f), new(54.3f, 27.7f), new(53.5f, 19.1f), new(53.5f, 14.6f), new(57.6f, 14.2f),
        new(64.3f, 14f), new(85.9f, 12.6f), new(86f, 11.8f), new(89.2f, 11.2f), new(94.7f, 11.2f), new(94.9f, 11.6f), new(100f, 11.6f), new(100f, 9.2f),
        new(94.9f, 9.1f), new(94f, 9.6f), new(87.7f, 9.3f), new(88.4f, 7.6f), new(87.4f, 7f), new(86.9f, 4f), new(85.6f, 4.1f), new(85.8f, 7f),
        new(78.7f, 6.8f), new(60.4f, 6.7f), new(60.5f, 5f), new(59.5f, 4.7f), new(59.3f, 6.7f), new(52.2f, 6.4f), new(42.3f, 6.4f), new(42.7f, 4f),
        new(40.9f, 4.9f), new(36.2f, 4.9f), new(35.2f, 4f), new(42.7f, 3.8f), new(43.4f, 4.8f), new(46.3f, 4.2f), new(46.3f, 0.6f), new(43.7f, 1f),
        new(39.4f, 1f), new(39.1f, 0f),
    ];

    public static readonly Vector2[] Kocbasi =
    [
        new(45.3f, 0f), new(45.3f, 2.4f), new(44.1f, 3.8f), new(43.9f, 6f), new(39.9f, 6f), new(38.8f, 5f), new(37.9f, 5f), new(36.7f, 6.9f),
        new(34.8f, 7f), new(31f, 8.4f), new(29.2f, 9.4f), new(28.1f, 10.4f), new(25f, 11.4f), new(20.9f, 12.4f), new(19.4f, 13f), new(18.1f, 12.8f),
        new(22.2f, 10.6f), new(22.3f, 9.8f), new(15.8f, 9.8f), new(11.9f, 10.3f), new(9f, 10.4f), new(6.8f, 10.8f), new(3.3f, 11f), new(0.6f, 11.4f),
        new(0f, 12f), new(0.4f, 17.5f), new(0.8f, 20.2f), new(1f, 23f), new(2.1f, 23.3f), new(2.9f, 22.8f), new(6.3f, 21.6f), new(8.1f, 20f),
        new(12.2f, 18f), new(14.4f, 17.4f), new(14.6f, 16.8f), new(16.2f, 16.5f), new(21.9f, 14.4f), new(25.6f, 13.4f), new(25.2f, 14.6f), new(27.6f, 14.6f),
        new(28.1f, 15.1f), new(27.7f, 16.4f), new(25.5f, 21.8f), new(25.5f, 22.7f), new(27.9f, 23.4f), new(31.3f, 24f), new(31.5f, 23f), new(31.1f, 21.8f),
        new(32.8f, 17.6f), new(33.5f, 15.4f), new(35.8f, 16.1f), new(35.2f, 14f), new(35.8f, 13f), new(37.3f, 13f), new(38.9f, 14f), new(38.5f, 15.4f),
        new(36.4f, 15.8f), new(36.3f, 16.2f), new(38f, 16.2f), new(38.9f, 15.8f), new(40.7f, 14f), new(42.4f, 13f), new(48.3f, 13f), new(50.9f, 13.4f),
        new(60.4f, 13.4f), new(60.4f, 14.1f), new(62.1f, 14.4f), new(67.5f, 14.5f), new(78.6f, 14.5f), new(79.4f, 13.5f), new(82.7f, 13.6f), new(82.8f, 13.2f),
        new(96f, 13.2f), new(96f, 10.4f), new(86.8f, 10.4f), new(86.9f, 10f), new(100f, 10f), new(100f, 7.6f), new(97.3f, 7.6f), new(95.7f, 5.7f),
        new(94.2f, 5.4f), new(93f, 7.6f), new(63.7f, 7.6f), new(62.3f, 7.4f), new(58.3f, 7.4f), new(53.5f, 7f), new(53.7f, 4.2f), new(51.7f, 2.5f),
        new(49.9f, 2.1f), new(49.7f, 0f),
    ];

    public static readonly Vector2[] Gurz =
    [
        new(35.9f, 0f), new(34.5f, 1.4f), new(32.1f, 2.9f), new(31.3f, 3f), new(27.7f, 4.2f), new(25f, 4.4f), new(22.8f, 4.8f), new(19.8f, 5f),
        new(9f, 6.4f), new(4f, 6.8f), new(0f, 7.5f), new(0.4f, 12.8f), new(0.8f, 15.4f), new(1f, 19f), new(1.4f, 19.7f), new(6.4f, 17.8f),
        new(8.9f, 16.6f), new(13f, 15f), new(14f, 14.4f), new(19.6f, 12.2f), new(22f, 11f), new(26.6f, 9.2f), new(27.6f, 9.3f), new(28.5f, 10.3f),
        new(28.3f, 11.4f), new(26.3f, 15.2f), new(25.9f, 17.1f), new(26.7f, 17.4f), new(29.3f, 17.6f), new(31.1f, 18.2f), new(32f, 18.2f), new(31.5f, 17.2f),
        new(31.5f, 16f), new(33.5f, 10.9f), new(35.3f, 10f), new(35.9f, 10.4f), new(38.2f, 10.3f), new(36.3f, 10f), new(35.9f, 8.6f), new(36.8f, 7.6f),
        new(38.5f, 7.6f), new(39.4f, 8.6f), new(39f, 10.1f), new(39.9f, 9.7f), new(40.7f, 8.6f), new(41.9f, 7.8f), new(43.9f, 7.4f), new(49.1f, 7.4f),
        new(53.9f, 7.8f), new(55.7f, 8.2f), new(71.7f, 8.2f), new(75f, 8f), new(75.2f, 7.6f), new(76.8f, 7.6f), new(76.9f, 8.7f), new(77.4f, 8.7f),
        new(77.7f, 7.4f), new(81.7f, 7.5f), new(87.7f, 7.5f), new(90f, 7.4f), new(90f, 4.8f), new(87.7f, 4.7f), new(81.7f, 4.7f), new(77.7f, 4.8f),
        new(77.4f, 4.2f), new(94.3f, 4.2f), new(95.9f, 4.8f), new(90.5f, 4.8f), new(90.5f, 7.4f), new(96f, 7.4f), new(96f, 7.8f), new(98.8f, 7.8f),
        new(100f, 7f), new(100f, 5.6f), new(98.5f, 4.2f), new(100f, 4.2f), new(100f, 1.9f), new(98.4f, 1.9f), new(97f, 0.4f), new(95.5f, 0.3f),
        new(94.6f, 1.9f), new(86.8f, 1.9f), new(86.7f, 2f), new(62.9f, 2f), new(55.6f, 1.8f), new(54.5f, 1.6f), new(54.3f, 0.8f), new(38.2f, 0.8f),
        new(36.8f, 0f),
    ];

    public static readonly Vector2[] Topuz =
    [
        new(43.4f, 0f), new(43.4f, 0.7f), new(37.9f, 0.7f), new(32.3f, 2.5f), new(29.5f, 3.2f), new(27.9f, 3.1f), new(26.4f, 2.6f), new(25.7f, 3f),
        new(25.7f, 5.3f), new(24f, 5.9f), new(21.3f, 6.1f), new(20.8f, 6.7f), new(19.1f, 7.3f), new(18.6f, 7.9f), new(14.2f, 9.7f), new(10f, 11.9f),
        new(7f, 14.1f), new(4.4f, 16.9f), new(3f, 19f), new(1.4f, 22.3f), new(0.4f, 25.2f), new(0f, 27.6f), new(0.6f, 28f), new(4.7f, 28.6f),
        new(8.7f, 29.4f), new(9f, 28.4f), new(11f, 24.2f), new(12f, 22.7f), new(14.4f, 20f), new(15.8f, 18.7f), new(20.2f, 16.3f), new(21f, 16.3f),
        new(22.8f, 15.3f), new(25.3f, 14.5f), new(26.9f, 14.7f), new(28.5f, 16.3f), new(30.3f, 17.7f), new(32.7f, 18.7f), new(33.4f, 18.3f), new(30.5f, 17.1f),
        new(29.3f, 15.5f), new(29.3f, 13.6f), new(31.9f, 13.3f), new(30.6f, 14.5f), new(30.3f, 16.1f), new(31.1f, 16.9f), new(31.1f, 15.7f), new(32.1f, 14.5f),
        new(34.8f, 13.7f), new(34.3f, 15f), new(34.3f, 16.5f), new(34.9f, 17.9f), new(35.6f, 18.1f), new(35.1f, 16.7f), new(35.5f, 14.5f), new(36.5f, 13.3f),
        new(38.1f, 12.5f), new(39.9f, 12.5f), new(40.7f, 14.5f), new(40.7f, 15.7f), new(39.7f, 17.2f), new(38.4f, 17.9f), new(35.7f, 18.7f), new(34f, 18.3f),
        new(33.9f, 18.9f), new(36.9f, 18.9f), new(40.1f, 17.7f), new(41.1f, 16.3f), new(41.2f, 14.3f), new(43.3f, 12.7f), new(45.3f, 12.1f), new(51f, 11.9f),
        new(53.7f, 11.5f), new(67.3f, 10.7f), new(67.9f, 10.5f), new(72.7f, 10.3f), new(75.6f, 10f), new(81.2f, 9.7f), new(84.6f, 9.3f), new(86.6f, 9.3f),
        new(92.3f, 8.9f), new(95.9f, 8.5f), new(97.7f, 8.8f), new(98.4f, 6f), new(100f, 6f), new(100f, 0.7f), new(98.2f, 0.1f), new(97.6f, 0.7f),
        new(69.3f, 0.7f), new(69.3f, 0f),
    ];

    public static readonly Vector2[] Balyemez =
    [
        new(23.8f, 0.7f), new(24f, 4.4f), new(30.5f, 4.4f), new(31.5f, 6.9f), new(28.1f, 6.7f), new(24.3f, 5.3f), new(22.6f, 5.8f), new(20.4f, 10.3f),
        new(16.8f, 9.1f), new(16.3f, 10.3f), new(18.2f, 11.5f), new(18f, 12.8f), new(3.8f, 11.5f), new(2.4f, 9.5f), new(0f, 12f), new(1.3f, 15.7f),
        new(1.8f, 25.4f), new(4.9f, 26.5f), new(6.7f, 24.7f), new(9.4f, 23.7f), new(9.6f, 25f), new(13.8f, 22.3f), new(18f, 23.5f), new(18f, 19.4f),
        new(18.8f, 21.7f), new(21.4f, 20.5f), new(26.4f, 20.7f), new(28.7f, 22.3f), new(28.7f, 23.5f), new(25.1f, 29.6f), new(24.7f, 31.8f), new(31.8f, 33.5f),
        new(31.9f, 31.1f), new(35.5f, 21.1f), new(37f, 24.7f), new(38.4f, 24.5f), new(37.3f, 22.3f), new(39.5f, 21.1f), new(41.7f, 22.2f), new(41.9f, 19.2f),
        new(43.9f, 18.4f), new(43.2f, 20.9f), new(43.5f, 26.1f), new(45f, 27.5f), new(48.5f, 27.6f), new(49.8f, 26.7f), new(50.1f, 20.5f), new(49.4f, 18.4f),
        new(53.7f, 18.4f), new(53.7f, 20.1f), new(70.7f, 20.1f), new(70.7f, 18.4f), new(72.5f, 18.4f), new(72.7f, 19.9f), new(74.6f, 20.7f), new(75.8f, 18.4f),
        new(78.9f, 18.4f), new(80f, 20f), new(81.4f, 18.7f), new(81.1f, 23.5f), new(81.8f, 21.8f), new(83.9f, 23.5f), new(84f, 18.1f), new(85.5f, 17.5f),
        new(91.6f, 17.9f), new(91.6f, 14.3f), new(88.2f, 15.1f), new(88.6f, 13.9f), new(100f, 13.9f), new(100f, 11.2f), new(94f, 11.5f), new(88.6f, 11.2f),
        new(88.5f, 5.5f), new(87f, 5.5f), new(86f, 10.7f), new(77.2f, 9.5f), new(77.2f, 8.7f), new(58.9f, 8.7f), new(58.5f, 12.5f), new(57.3f, 12.5f),
        new(58.4f, 8.5f), new(53.7f, 8.3f), new(52.3f, 8.9f), new(49.8f, 6.9f), new(42.5f, 6.9f), new(42.7f, 5f), new(45.1f, 4.9f), new(45.1f, 0f),
        new(42.5f, 0.3f), new(36.2f, 0.3f),
    ];

    /// <summary>Burada olmayan silahta boş.</summary>
    public static Vector2[]? Of(WeaponKind kind) => kind switch
    {
        WeaponKind.Kaplan => Kaplan, WeaponKind.Sahin => Sahin, WeaponKind.Baykus => Baykus, WeaponKind.Cakal => Cakal, WeaponKind.Turna => Turna,
        WeaponKind.Vasak => Vasak, WeaponKind.Lacin => Lacin, WeaponKind.Simsek => Simsek, WeaponKind.Yildirim => Yildirim, WeaponKind.Akinci => Akinci,
        WeaponKind.Sipahi => Sipahi, WeaponKind.Kocbasi => Kocbasi, WeaponKind.Gurz => Gurz, WeaponKind.Topuz => Topuz, WeaponKind.Balyemez => Balyemez,
        _ => null,
    };
}
