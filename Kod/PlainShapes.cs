using Godot;

namespace Estergon;

/// <summary>Modeli olmayan iki kapalı silahın silueti: hiçbir modelden çıkarılmadı, elle çizilmiş sade bir tüfek ve pompalıdır. Ölçüsü ve yönü WeaponShapes ile aynıdır.</summary>
public static class PlainShapes
{
    private static readonly Vector2[] Rifle =
    [
        new(0f, 10f), new(20f, 8f), new(30f, 8f), new(30f, 5f), new(50f, 5f), new(50f, 8f), new(76f, 8f), new(76f, 9.5f),
        new(100f, 9.5f), new(100f, 11.5f), new(76f, 11.5f), new(76f, 14f), new(56f, 14f), new(58f, 27f), new(50f, 28f), new(47f, 15f),
        new(38f, 15f), new(35f, 26f), new(29f, 26f), new(31f, 15f), new(22f, 14f), new(2f, 21f), new(0f, 21f),
    ];

    private static readonly Vector2[] Shotgun =
    [
        new(0f, 9f), new(24f, 5f), new(48f, 5f), new(48f, 6f), new(100f, 6f), new(100f, 8.5f), new(94f, 8.5f), new(94f, 11f),
        new(80f, 11f), new(80f, 13.5f), new(56f, 13.5f), new(56f, 11f), new(48f, 11f), new(46f, 12.5f), new(34f, 12.5f), new(30f, 21f),
        new(24f, 21f), new(25f, 12f), new(3f, 20f), new(0f, 20f),
    ];

    /// <summary>Burada olmayan silahta boş.</summary>
    public static Vector2[]? Of(WeaponKind kind) => kind switch { WeaponKind.Kaplan => Rifle, WeaponKind.Sesper => Shotgun, _ => null };
}
