/// <summary>Resim noktaları. Göz, bulunduğu zeminden 2,0 m yukarıdadır.</summary>
static class Bakislar
{
    // Ölçek askerleri: x, z, zemin kotu, yön, bordo
    public static readonly (float X, float Z, float Y, float Yon, bool Bordo)[] Asker = [(-4.6f, 2.6f, 0, 300, false), (7.4f, -5.6f, 0, 30, true), (22.2f, 6.2f, 2.12f, 180, true), (29.2f, 9.4f, 3, 180, true), (14.2f, -26.4f, 3, 90, true), (-10.4f, 25.6f, 0, 270, false), (0.6f, 26.4f, 1, 250, true), (-12.2f, -25.6f, 0, 240, false), (-4.0f, -28.4f, 0, 250, false), (-27.2f, -6.8f, 0, 0, false)];
    public static readonly Bakis[] Hepsi =
    [
        new("ust", new(0, 90, 0.4f), default, 73f, Ust: true),
        new("genel", new(30, 66, 74), new(0.5f, -2.5f, 0.5f), 41f, Model: true),
        new("orta", new(-12.6f, 4.0f, -4.4f), new(8, 1.4f, -0.4f), 66f),
        new("rampa", new(22.9f, 5.0f, -0.6f), new(21.6f, 1.9f, 14), 66f),
        new("teras", new(27.0f, 5.0f, 2.2f), new(28.9f, 4.3f, 22), 66f),
        new("mahalle", new(21.6f, 5.0f, -27.3f), new(2, 3.4f, -27.0f), 66f),
        new("sahil", new(-16.4f, 2.0f, 28.2f), new(0, 2.2f, 29.4f), 68f),
        new("a", new(-2.5f, 3.0f, 29.6f), new(9.5f, 2.6f, 23), 66f),
        new("b", new(-11.6f, 2.0f, -28.4f), new(-0.5f, 2.6f, -24.6f), 66f),
        new("carsi", new(-26.2f, 2.0f, 4.6f), new(-27.2f, 2.4f, -16), 66f),
        new("baglanti", new(7.9f, 2.0f, 2.2f), new(5.4f, 2.4f, 16), 66f),
        new("kisayol", new(-8.6f, 3.2f, -8.3f), new(-9.2f, 2.0f, -20), 68f),
    ];
}
