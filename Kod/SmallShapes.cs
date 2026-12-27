using Godot;

namespace Estergon;

/// <summary>Sonradan gelen silahların yandan siluetleri; ölçüsü ve yönü WeaponShapes ile aynıdır. Kaynak/silah/golge.py yazar.</summary>
public static class SmallShapes
{
    public static readonly Vector2[] Tazi =
    [
        new(100f, 7.5f), new(84.9f, 8f), new(84.7f, 5.9f), new(79.4f, 4.5f), new(78.2f, 2.9f), new(77.3f, 2.8f), new(77.3f, 0f), new(76.1f, 0f),
        new(75.6f, 4.9f), new(41.7f, 4.9f), new(40f, 2.8f), new(40f, 1f), new(39.2f, 0.3f), new(38.7f, 2.8f), new(37.9f, 3.2f), new(37.4f, 4.9f),
        new(30.4f, 4.5f), new(30.4f, 5f), new(29.6f, 5f), new(29.6f, 6.8f), new(1.7f, 7f), new(0f, 8.2f), new(0f, 10.6f), new(1.7f, 11.7f),
        new(25.4f, 11.7f), new(25.2f, 13.5f), new(26.1f, 14.4f), new(27.8f, 14.1f), new(27.9f, 15.1f), new(31f, 15.7f), new(31.9f, 17.1f), new(31.6f, 19.9f),
        new(26.9f, 27.2f), new(25.6f, 32f), new(28f, 33.5f), new(31.5f, 34.5f), new(33.4f, 34.3f), new(33.4f, 30.9f), new(34.6f, 29.9f), new(34.8f, 28f),
        new(36.2f, 26.5f), new(37.4f, 22.9f), new(43.2f, 23.7f), new(43.2f, 23.1f), new(39.3f, 21.6f), new(38.9f, 19.9f), new(39.6f, 18.5f), new(40.8f, 18f),
        new(40.8f, 20.2f), new(42f, 22f), new(41.3f, 19.8f), new(42.4f, 17.8f), new(45.9f, 18f), new(47.1f, 19.4f), new(47f, 21.3f), new(45.9f, 22.4f),
        new(43.4f, 23f), new(43.6f, 23.6f), new(48.4f, 23.1f), new(48.4f, 43.1f), new(54.2f, 43.1f), new(54.2f, 21.5f), new(55.2f, 21.3f), new(54.9f, 15.5f),
        new(56.8f, 13.2f), new(58.6f, 14.3f), new(80.9f, 14.3f), new(84.7f, 12.9f), new(84.9f, 10.7f), new(100f, 11.2f),
    ];

    public static readonly Vector2[] Karakulak =
    [
        new(0.2f, 24.1f), new(1.8f, 27.6f), new(4.2f, 28f), new(3.1f, 18.5f), new(6f, 17.6f), new(6f, 14.5f), new(3f, 13.5f), new(4.1f, 11.2f),
        new(6.3f, 11.2f), new(7.5f, 12.3f), new(6.2f, 14.5f), new(6.4f, 18.5f), new(4.5f, 23.2f), new(4.7f, 28f), new(6.6f, 26.1f), new(5.9f, 23.2f),
        new(10.2f, 11.8f), new(13.9f, 11.8f), new(13.9f, 10.5f), new(30f, 10.5f), new(30.3f, 12.4f), new(33.1f, 12.4f), new(33.7f, 14.1f), new(35.6f, 14.1f),
        new(36.1f, 15.4f), new(39.4f, 15.4f), new(41.8f, 17.2f), new(41.1f, 20.8f), new(35.9f, 28.1f), new(34.6f, 31.6f), new(43f, 34.5f), new(42.5f, 32f),
        new(44.8f, 26.9f), new(46.1f, 26.3f), new(46.5f, 23.4f), new(51.8f, 22.9f), new(48.3f, 21.6f), new(49.3f, 18f), new(50.7f, 17.6f), new(52f, 22.4f),
        new(52f, 17.9f), new(56.5f, 17.6f), new(57.1f, 18.9f), new(54.9f, 22.9f), new(57.7f, 21f), new(60.9f, 22f), new(61.6f, 19.7f), new(63.5f, 19.7f),
        new(66.2f, 31.5f), new(70.3f, 42f), new(74.9f, 39.5f), new(70.4f, 27.9f), new(68.9f, 19.5f), new(69.6f, 19f), new(69.1f, 15.5f), new(70.8f, 14.4f),
        new(74.1f, 14.5f), new(75.2f, 13.5f), new(87.1f, 13.5f), new(87.1f, 8.5f), new(82.7f, 8.5f), new(82.7f, 7.7f), new(87.5f, 7.8f), new(87.5f, 13.5f),
        new(90f, 13.2f), new(90f, 10.9f), new(100f, 11.2f), new(100f, 8.2f), new(90f, 8.6f), new(90f, 7f), new(88f, 3.9f), new(83.7f, 0f),
        new(81.1f, 0f), new(80.1f, 3.8f), new(79f, 4.3f), new(51f, 4.3f), new(48.9f, 0f), new(46.5f, 0f), new(42.9f, 3.8f), new(37.2f, 4.7f),
        new(36.4f, 6.9f), new(33.8f, 6.4f), new(32.4f, 7.3f), new(32.4f, 6.3f), new(30.9f, 6.3f), new(30f, 8.9f), new(13.9f, 8.9f), new(5.3f, 7.4f),
        new(0f, 7.5f),
    ];

    public static readonly Vector2[] Sahbaz =
    [
        new(100f, 10.9f), new(80.6f, 10.9f), new(80.2f, 8.6f), new(76.8f, 8.5f), new(76.2f, 10.9f), new(53.3f, 11.2f), new(62f, 6.8f), new(48.9f, 9f),
        new(47.7f, 0f), new(44.2f, 0f), new(37.2f, 6f), new(33.4f, 6f), new(31.6f, 10.9f), new(11.4f, 11f), new(3.4f, 8.4f), new(1.5f, 23.6f),
        new(7.5f, 26.3f), new(9.3f, 31.4f), new(1.8f, 50.6f), new(1f, 65.3f), new(2.5f, 66.4f), new(0f, 74.7f), new(14.3f, 78.3f), new(18.1f, 65.3f),
        new(27.4f, 65.3f), new(27.4f, 63f), new(20.7f, 60.4f), new(26.6f, 38.7f), new(28.7f, 37.2f), new(38.1f, 38f), new(31.6f, 35.4f), new(30.9f, 29.1f),
        new(35.1f, 30.6f), new(38.5f, 38f), new(47.5f, 38.4f), new(47.5f, 36.6f), new(39.8f, 36.6f), new(41.3f, 34.6f), new(38.2f, 28.8f), new(39.2f, 25.7f),
        new(46.2f, 25.7f), new(48.2f, 27.4f), new(47.9f, 38.4f), new(50.7f, 36.2f), new(50.9f, 28.9f), new(53.6f, 25.7f), new(59.3f, 27f), new(59.4f, 28.8f),
        new(61.7f, 27.2f), new(64f, 28.8f), new(66.3f, 27.2f), new(68.6f, 28.8f), new(70.9f, 27.2f), new(73.2f, 28.8f), new(75.5f, 27.2f), new(84.6f, 28.8f),
        new(84.7f, 27f), new(92.1f, 27f), new(92.1f, 25.7f), new(87.4f, 25.6f), new(88.2f, 22.5f), new(93.6f, 22.5f), new(92.5f, 27f), new(95.2f, 27f),
        new(95.2f, 21.9f), new(86.4f, 21.8f), new(86f, 12.8f), new(87f, 20.5f), new(90.5f, 20.5f), new(89.9f, 12.8f), new(90.9f, 20.5f), new(94.3f, 20.5f),
        new(93.2f, 15.3f), new(95f, 12.9f), new(95.6f, 27f), new(97.9f, 27f), new(100f, 23f), new(100f, 15.5f), new(98.4f, 15.3f),
    ];

    public static readonly Vector2[] Balaban =
    [
        new(0f, 20.4f), new(11f, 20.5f), new(15.1f, 24.8f), new(15f, 29.5f), new(8.7f, 46.6f), new(8.8f, 53.7f), new(13.9f, 55.2f), new(14f, 57f),
        new(34f, 57f), new(32.7f, 49.9f), new(35.8f, 33.2f), new(38.1f, 31.4f), new(49.5f, 31.9f), new(49.5f, 30.6f), new(42.6f, 30.6f), new(40.9f, 25.5f),
        new(42.1f, 20.4f), new(47.2f, 20.5f), new(50.3f, 23f), new(51f, 29.1f), new(49.9f, 31.9f), new(52.9f, 31.4f), new(52.9f, 24.9f), new(56.5f, 20f),
        new(58.3f, 20f), new(58.3f, 21.1f), new(60.2f, 21.1f), new(60.3f, 20f), new(62f, 20f), new(62f, 21.1f), new(64f, 21.1f), new(64.1f, 20f),
        new(65.8f, 20f), new(65.8f, 21.1f), new(67.8f, 21.1f), new(67.8f, 20f), new(69.6f, 20f), new(69.6f, 21.1f), new(71.6f, 21.1f), new(71.6f, 20f),
        new(73.3f, 20f), new(73.4f, 21.1f), new(75.2f, 21.1f), new(75.3f, 20f), new(77f, 20f), new(77.1f, 21.1f), new(79f, 21.1f), new(79f, 20f),
        new(80.8f, 20f), new(80.8f, 21.1f), new(82.8f, 21.1f), new(82.8f, 20f), new(84.5f, 20f), new(84.6f, 21.1f), new(86.5f, 21.1f), new(86.5f, 20f),
        new(88.3f, 20f), new(88.3f, 21.1f), new(90.3f, 21.1f), new(90.3f, 20f), new(93.9f, 21.1f), new(93.9f, 18.5f), new(97.5f, 18.5f), new(100f, 13.7f),
        new(100f, 2.6f), new(98.1f, 2.6f), new(97.9f, 0f), new(96f, 0f), new(93.2f, 3.1f), new(89.2f, 3.3f), new(89.1f, 4.1f), new(87.4f, 3.3f),
        new(85.3f, 4.1f), new(62.4f, 3.3f), new(60.7f, 4.1f), new(56.5f, 2.6f), new(28.5f, 2.2f), new(26.9f, 3.4f), new(22.9f, 3.7f), new(20.6f, 0f),
        new(18.6f, 0f), new(18.6f, 3.6f), new(14.8f, 6.4f), new(8.1f, 6.5f), new(10.8f, 11.7f), new(9.9f, 14.8f), new(0f, 18.1f),
    ];

    public static readonly Vector2[] Cavus =
    [
        new(0f, 70.4f), new(2.3f, 70.4f), new(2.4f, 71.8f), new(30.3f, 71.8f), new(30.3f, 70.4f), new(31.1f, 69.9f), new(30.1f, 67.5f), new(30.1f, 65.1f),
        new(37.6f, 37.7f), new(39.1f, 37.7f), new(43.9f, 40.2f), new(46.3f, 40.8f), new(64.8f, 41f), new(64.8f, 39.1f), new(48.1f, 39.1f), new(44.4f, 38.3f),
        new(42.6f, 37.5f), new(40.8f, 35.5f), new(40.3f, 34.3f), new(40.3f, 32.8f), new(42.8f, 27.2f), new(44.4f, 27.2f), new(45.1f, 28.4f), new(48.7f, 31.6f),
        new(52.2f, 36.6f), new(53.3f, 37.1f), new(56.8f, 37.3f), new(57.7f, 36.5f), new(54.9f, 35f), new(53.7f, 33.3f), new(53.2f, 30.7f), new(53.1f, 26.3f),
        new(66.4f, 26f), new(67.3f, 27f), new(68f, 28.7f), new(68.1f, 37f), new(66.6f, 38.5f), new(65.1f, 39.1f), new(65.2f, 41f), new(70.4f, 40.7f),
        new(70.8f, 39.9f), new(70.4f, 37.1f), new(70.4f, 27.6f), new(70.8f, 25.7f), new(72.3f, 24f), new(73.9f, 23.1f), new(76.7f, 22.5f), new(92.3f, 22.4f),
        new(92.5f, 20.5f), new(98.5f, 20.5f), new(98.5f, 12.5f), new(100f, 12.5f), new(100f, 4.4f), new(98.5f, 4.3f), new(98.5f, 2f), new(97f, 2f),
        new(96.6f, 0f), new(91.6f, 0f), new(91.6f, 0.8f), new(90.9f, 2f), new(62.4f, 2f), new(62.3f, 2.7f), new(47.9f, 2.7f), new(47.8f, 2f),
        new(17.5f, 2f), new(17.5f, 0f), new(14.5f, 0f), new(13.8f, 2f), new(10.5f, 2.1f), new(9f, 7.3f), new(7.4f, 7.3f), new(6f, 7.9f),
        new(2.9f, 7.5f), new(1.8f, 8.6f), new(2.3f, 10f), new(7f, 12.5f), new(7.3f, 14.4f), new(5.5f, 17.6f), new(4.1f, 19.1f), new(1.1f, 20.1f),
        new(1.1f, 21.2f), new(6f, 23.8f), new(8.5f, 26.3f), new(11.2f, 31.3f), new(11.4f, 34.4f), new(11.1f, 35.7f), new(2.5f, 53.4f), new(0.8f, 59.8f),
        new(0f, 59.9f),
    ];

    public static readonly Vector2[] Kuzgun =
    [
        new(2f, 70.1f), new(8.5f, 70.3f), new(8.6f, 72f), new(31.8f, 72f), new(31.8f, 68f), new(35.8f, 47.3f), new(37.4f, 42.6f), new(39.4f, 41.5f),
        new(55.1f, 42f), new(55.1f, 39.2f), new(48.5f, 39.1f), new(39.8f, 36.8f), new(38.2f, 34.4f), new(39.8f, 27.7f), new(41.1f, 26.8f), new(44.4f, 26.4f),
        new(46.1f, 27.7f), new(49.6f, 35.7f), new(51.6f, 37.4f), new(55.9f, 37.5f), new(56.3f, 36.5f), new(53.4f, 35f), new(51.3f, 32.4f), new(50.6f, 30.1f),
        new(51.1f, 26f), new(61.5f, 26f), new(63f, 27f), new(64.6f, 29.7f), new(64.3f, 36.6f), new(60.7f, 38.7f), new(55.4f, 39.1f), new(55.5f, 42f),
        new(66.8f, 41f), new(67.4f, 39.4f), new(66.6f, 38.2f), new(67.2f, 29.8f), new(69f, 26.8f), new(74f, 26.8f), new(74.5f, 25.8f), new(76.5f, 25.8f),
        new(76.9f, 26.8f), new(79.7f, 26.8f), new(80.1f, 25.8f), new(82f, 25.8f), new(82.4f, 26.8f), new(85f, 26.8f), new(85.4f, 25.8f), new(87.5f, 25.8f),
        new(87.9f, 26.8f), new(90.5f, 26.8f), new(90.9f, 25.8f), new(93f, 25.8f), new(93.4f, 26.8f), new(96.4f, 26.8f), new(98f, 19.9f), new(98.5f, 19.6f),
        new(98.1f, 12.6f), new(100f, 12.4f), new(100f, 5.2f), new(95.9f, 5f), new(94.9f, 2f), new(93.7f, 1f), new(92.2f, 0.8f), new(92.2f, 0f),
        new(88.2f, 0f), new(87.8f, 2.1f), new(61.9f, 2.1f), new(61.9f, 3.6f), new(45.4f, 2.6f), new(45.3f, 2.1f), new(17.1f, 2.1f), new(13.4f, 0.8f),
        new(13.4f, 0f), new(10.2f, 0f), new(9.9f, 2.3f), new(8.5f, 4.5f), new(7.1f, 8.9f), new(6.5f, 12.9f), new(2.2f, 13.6f), new(2.5f, 16.4f),
        new(6.5f, 17.3f), new(6.5f, 18.8f), new(3.6f, 20.6f), new(0f, 21.3f), new(0f, 22.7f), new(9.1f, 27f), new(11f, 30.3f), new(10.6f, 34.3f),
        new(6.9f, 44.5f), new(4.6f, 54.6f),
    ];

    public static readonly Vector2[] Demir =
    [
        new(1.4f, 63.4f), new(2.9f, 65f), new(6.7f, 65f), new(6.8f, 66.1f), new(28.3f, 66.1f), new(28.3f, 65f), new(26.3f, 64.8f), new(26.4f, 58.4f),
        new(33.9f, 37.1f), new(36.3f, 35.6f), new(38.1f, 35.6f), new(43.8f, 37.3f), new(48.2f, 37.6f), new(48.2f, 35.6f), new(44.3f, 35.4f), new(42.6f, 34.8f),
        new(39.6f, 31.8f), new(39.1f, 30f), new(39.4f, 27.1f), new(42.8f, 23.3f), new(45.4f, 23f), new(47.2f, 25.1f), new(47.2f, 28.6f), new(48.7f, 31.2f),
        new(50.5f, 32.7f), new(52.8f, 33.2f), new(52.8f, 34.7f), new(48.5f, 35.5f), new(48.9f, 37.5f), new(54.4f, 36.4f), new(54.4f, 33.9f), new(53.2f, 33.9f),
        new(53.2f, 32.7f), new(50.5f, 31.8f), new(48.8f, 29.7f), new(48.5f, 26.1f), new(49.8f, 22.8f), new(54.6f, 22.2f), new(57.1f, 23.2f), new(58.6f, 25.8f),
        new(58.8f, 28.8f), new(57.7f, 31.5f), new(54.7f, 33.8f), new(54.8f, 36.3f), new(61.3f, 34f), new(61.5f, 24.3f), new(62.1f, 23.1f), new(64.5f, 21.2f),
        new(80.2f, 20.9f), new(80.2f, 19.7f), new(81.9f, 18.8f), new(98.3f, 18.5f), new(98.5f, 11.7f), new(98.9f, 11f), new(100f, 11f), new(100f, 4.8f),
        new(98.9f, 4.7f), new(97.3f, 2f), new(93.9f, 1.8f), new(93.5f, 3f), new(22.2f, 2.8f), new(21.6f, 0f), new(19.3f, 0f), new(18.6f, 2.8f),
        new(14.5f, 2.8f), new(13.7f, 3.6f), new(9.6f, 3.6f), new(8.3f, 5.3f), new(8.3f, 6.6f), new(10.9f, 9.8f), new(11f, 13f), new(9.4f, 16.8f),
        new(7.8f, 17.9f), new(6.1f, 18.3f), new(0f, 17.8f), new(0f, 18.9f), new(3.3f, 20.6f), new(8.5f, 21.6f), new(11.4f, 23.9f), new(11.4f, 7.5f),
        new(10.2f, 7.5f), new(9.6f, 6.9f), new(9.5f, 5.3f), new(10.3f, 4.5f), new(11.8f, 4.6f), new(11.7f, 24.4f), new(12.3f, 27.8f), new(6.2f, 41.2f),
        new(2f, 54f), new(1.2f, 57.9f),
    ];

    public static readonly Vector2[] Altipatlar =
    [
        new(98.6f, 15f), new(94.4f, 11.2f), new(89.4f, 11.1f), new(88.9f, 13.2f), new(80.9f, 14.6f), new(75.7f, 11f), new(72.9f, 11f), new(72.8f, 12.1f),
        new(69.1f, 11f), new(69f, 12.1f), new(67.4f, 12.1f), new(66.8f, 0f), new(62.7f, 0f), new(61.9f, 2f), new(60.7f, 0.7f), new(60.7f, 4f),
        new(58.5f, 7f), new(50f, 6.1f), new(50f, 12.1f), new(42.5f, 11f), new(41f, 14.2f), new(31.3f, 13f), new(30.8f, 11.7f), new(29.5f, 17.9f),
        new(27.7f, 17.9f), new(26.2f, 19.9f), new(20f, 18.1f), new(23.9f, 20.9f), new(24.6f, 23.3f), new(14.3f, 28.1f), new(13.8f, 34.4f), new(6.3f, 47.6f),
        new(0f, 68.3f), new(5.2f, 70.6f), new(13.7f, 70.6f), new(19.4f, 68f), new(20.4f, 64.9f), new(23.1f, 63.1f), new(21.8f, 58.5f), new(23.9f, 55.5f),
        new(22.4f, 52.5f), new(23.7f, 48.7f), new(32.3f, 47.8f), new(34.5f, 49.8f), new(38.9f, 50.5f), new(38.9f, 49.2f), new(35.1f, 48.7f), new(33.2f, 46.5f),
        new(32.8f, 42.3f), new(34.4f, 39.5f), new(37.6f, 40.2f), new(37.7f, 44.5f), new(41.9f, 47.5f), new(41.8f, 48.7f), new(39.1f, 49.2f), new(39.3f, 50.4f),
        new(44.7f, 49f), new(44.7f, 47.5f), new(39.9f, 43.9f), new(42.1f, 37.7f), new(47.4f, 39.9f), new(47.8f, 44.1f), new(45.1f, 48.8f), new(47.4f, 47.2f),
        new(50.2f, 39.7f), new(52.8f, 38.6f), new(52.8f, 33.1f), new(51.1f, 33f), new(51.1f, 26.9f), new(52.6f, 25.9f), new(52.6f, 23.7f), new(51.4f, 23.7f),
        new(51.2f, 21.5f), new(53.4f, 21.7f), new(53.2f, 38.6f), new(58.8f, 38.5f), new(58.8f, 32.2f), new(60.8f, 27.9f), new(76.1f, 27.8f), new(76.3f, 31.1f),
        new(83.5f, 32.2f), new(83.5f, 26f), new(80.1f, 26f), new(80.8f, 24.7f), new(84.3f, 24.7f), new(83.9f, 32.2f), new(100f, 31.9f), new(100f, 27.5f),
        new(98.3f, 27.2f),
    ];

    public static readonly Vector2[] Ari =
    [
        new(100f, 6f), new(98.4f, 6f), new(98.4f, 5.6f), new(94.5f, 6f), new(92.7f, 2.8f), new(90.5f, 1f), new(87.8f, 2.3f), new(58.7f, 2.6f),
        new(55.6f, 2.5f), new(53.4f, 0f), new(52.5f, 0f), new(52.5f, 1.8f), new(47.6f, 2f), new(47.5f, 7.7f), new(43f, 7.7f), new(42.9f, 9f),
        new(0f, 8.8f), new(0f, 10.1f), new(0.5f, 10.3f), new(0f, 11.3f), new(0.5f, 12f), new(0f, 13.2f), new(0.5f, 14.2f), new(0f, 15.4f),
        new(0.5f, 16.3f), new(0f, 17.5f), new(0.5f, 18.3f), new(0f, 19.4f), new(0.5f, 20.3f), new(0f, 21.4f), new(0.5f, 22.2f), new(0f, 23.3f),
        new(0.5f, 24.1f), new(0f, 25.2f), new(0.5f, 26f), new(0f, 30.5f), new(2.6f, 30.8f), new(5f, 21.2f), new(4f, 17.3f), new(7.3f, 13f),
        new(8.7f, 12.2f), new(15.7f, 11.6f), new(44.5f, 11.6f), new(45f, 13.6f), new(59.9f, 13.8f), new(60.4f, 18.2f), new(58.7f, 25.1f), new(58.7f, 32.1f),
        new(61f, 32.2f), new(61f, 46.1f), new(67.6f, 46.4f), new(67.6f, 32.2f), new(68.5f, 32.1f), new(68.5f, 25.5f), new(70.4f, 18.3f), new(77.1f, 18.7f),
        new(77.1f, 18.2f), new(73.6f, 18.2f), new(71.4f, 17.3f), new(71f, 15.8f), new(71.8f, 13.1f), new(73.3f, 13f), new(73.4f, 15.6f), new(74.7f, 17.3f),
        new(75.2f, 16.5f), new(74.7f, 14.4f), new(75.3f, 13f), new(78.8f, 13.3f), new(79.7f, 14.4f), new(79.6f, 15.5f), new(77.3f, 18.1f), new(77.5f, 18.7f),
        new(81f, 15.2f), new(84.2f, 14.8f), new(85f, 16.9f), new(85.2f, 22.9f), new(86.9f, 31.6f), new(92.5f, 30.8f), new(92.9f, 30.3f), new(91.1f, 21.8f),
        new(89.2f, 16.7f), new(88.9f, 14.2f), new(89.4f, 13.6f), new(96.2f, 12.3f), new(95.8f, 10.9f), new(96.4f, 10.4f), new(97.8f, 10.4f), new(97.9f, 10.8f),
        new(100f, 10.4f),
    ];

    public static readonly Vector2[] Cevik =
    [
        new(100f, 16.4f), new(88.9f, 16.7f), new(87.6f, 11.8f), new(83.2f, 10.2f), new(59.6f, 10.7f), new(60.5f, 9.7f), new(60.5f, 5.3f), new(57.9f, 5.1f),
        new(57.6f, 4.3f), new(60.7f, 4.7f), new(60.9f, 9.7f), new(62.8f, 8.8f), new(62.7f, 6.2f), new(59.9f, 4f), new(57.5f, 3.9f), new(56.7f, 0f),
        new(50.3f, 0f), new(50.4f, 2.7f), new(48.5f, 6f), new(47.9f, 10.6f), new(41.8f, 9.8f), new(40.2f, 11.1f), new(37.2f, 10.6f), new(37.2f, 13.3f),
        new(38.3f, 13.3f), new(38.3f, 14.3f), new(0f, 13.5f), new(0f, 29.7f), new(1.9f, 29.7f), new(3.1f, 28.3f), new(4.3f, 16.2f), new(37.9f, 16.2f),
        new(38.3f, 22.1f), new(52.4f, 22.1f), new(53.3f, 23f), new(53.2f, 35.1f), new(54.6f, 35.6f), new(57.5f, 49.7f), new(64.5f, 48.1f), new(61.5f, 36.3f),
        new(61.1f, 25.5f), new(67.5f, 24.9f), new(62.8f, 24.3f), new(61.5f, 21.9f), new(65.2f, 23.7f), new(63.8f, 20.6f), new(69.2f, 20.6f), new(67.9f, 24.9f),
        new(70.2f, 20.3f), new(72.6f, 20.3f), new(72.6f, 12.8f), new(70.6f, 12.8f), new(70.4f, 12f), new(73.2f, 12.1f), new(73f, 20.3f), new(77.2f, 20.3f),
        new(77.2f, 12.8f), new(74.9f, 12.1f), new(77.7f, 12f), new(77.6f, 20.3f), new(80.5f, 20.3f), new(80.3f, 29.6f), new(81.1f, 30f), new(80.1f, 30.3f),
        new(80.1f, 33.1f), new(81.1f, 33.4f), new(81.1f, 34.8f), new(83.7f, 35.8f), new(84.8f, 35.1f), new(85.4f, 21f), new(88.3f, 20.3f), new(89.8f, 22f),
        new(89.6f, 19.1f), new(100f, 19.3f),
    ];

    public static readonly Vector2[] Golge =
    [
        new(100f, 6.7f), new(81.5f, 6.6f), new(81.3f, 0f), new(79.4f, 0f), new(79.3f, 4.2f), new(64.7f, 4f), new(64.2f, 3.7f), new(48.7f, 3.6f),
        new(48.6f, 3.4f), new(38.7f, 3.6f), new(38.6f, 2.9f), new(39.2f, 1.6f), new(37.3f, 1f), new(37.2f, 1.5f), new(36.2f, 1.6f), new(35.3f, 2.3f),
        new(35f, 3.6f), new(31f, 3.6f), new(24.3f, 7.2f), new(19.6f, 7.7f), new(1.1f, 8.1f), new(0f, 8.8f), new(1f, 21f), new(1.4f, 21.7f),
        new(2f, 21.9f), new(3.4f, 21.7f), new(26.1f, 13.3f), new(28.3f, 13.1f), new(31f, 13.7f), new(35.7f, 13.8f), new(36.8f, 14.9f), new(36.9f, 15.7f),
        new(31f, 25.6f), new(37.7f, 28.7f), new(38.5f, 27.5f), new(37.9f, 27f), new(37.8f, 26.3f), new(40.8f, 20.8f), new(41.7f, 20.6f), new(43.5f, 21.2f),
        new(47.4f, 21.2f), new(47.4f, 20.6f), new(43.1f, 20.6f), new(41.3f, 19.4f), new(42.7f, 16.1f), new(43.6f, 16.2f), new(43.8f, 19f), new(44.4f, 19.8f),
        new(45.2f, 20.2f), new(44.6f, 18f), new(45.4f, 16.3f), new(49.3f, 16.1f), new(49.4f, 17.3f), new(48.4f, 19.9f), new(47.7f, 20.6f), new(47.8f, 21.1f),
        new(48.9f, 20.2f), new(50.2f, 16.9f), new(51.1f, 16.1f), new(52f, 16.2f), new(51.4f, 18.4f), new(52.3f, 16.2f), new(53f, 16.2f), new(54.5f, 22.4f),
        new(56f, 26.7f), new(58f, 31.2f), new(60f, 34.5f), new(63.2f, 32.4f), new(59.8f, 25.7f), new(58.3f, 21.6f), new(56.8f, 15f), new(57f, 14.4f),
        new(56.5f, 10.7f), new(57.7f, 10.7f), new(57.7f, 12.5f), new(81.5f, 12.5f), new(81.5f, 11.6f), new(100f, 11.5f),
    ];

    /// <summary>Burada olmayan silahta boş.</summary>
    public static Vector2[]? Of(WeaponKind kind) => kind switch
    {
        WeaponKind.Tazi => Tazi, WeaponKind.Karakulak => Karakulak, WeaponKind.Sahbaz => Sahbaz, WeaponKind.Balaban => Balaban, WeaponKind.Cavus => Cavus,
        WeaponKind.Kuzgun => Kuzgun, WeaponKind.Demir => Demir, WeaponKind.Altipatlar => Altipatlar, WeaponKind.Ari => Ari, WeaponKind.Cevik => Cevik,
        WeaponKind.Golge => Golge,
        _ => null,
    };
}
