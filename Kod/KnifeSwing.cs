using Godot;

namespace Estergon;

/// <summary>
/// Bıçağın savruluşu: el, bıçağıyla birlikte ekranın sağından soluna, sonra solundan sağına geçer. Yol gözün uzayındadır;
/// bilek ön kolun doğal yönünden ayrılmadığı için kol ekrana hep sağ alttan girer.
/// </summary>
public static class KnifeSwing
{
    /// <summary>Bir savruluşun süresi (saniye).</summary>
    public const float Time = 0.45f;

    /// <summary>
    /// At: savruluşun neresinde (0-1). Move: duruştan sağa, yukarı, ileri kayma (santimetre). Turn: sola, yukarı dönüş ve yatış (derece).
    /// Sharp: el buraya hızlanarak gelir ve birden durur (vuruş); ötekilere yumuşakça varır.
    /// </summary>
    public readonly record struct Key(float At, Vector3 Move, Vector3 Turn, bool Sharp = false);

    private static readonly Key[] FromRight =
    [
        new(0f, Vector3.Zero, Vector3.Zero), new(0.16f, new(5f, 8f, 2f), new(-8f, 20f, -20f)),
        new(0.42f, new(-22f, 0f, 14f), new(58f, -4f, 35f)), new(0.56f, new(-24f, -3f, 12f), new(66f, -8f, 38f)), new(1f, Vector3.Zero, Vector3.Zero),
    ];
    private static readonly Key[] FromLeft =
    [
        new(0f, Vector3.Zero, Vector3.Zero), new(0.16f, new(-20f, 5f, 6f), new(62f, 10f, -10f)),
        new(0.42f, new(8f, 4f, 14f), new(8f, 6f, -40f)), new(0.56f, new(10f, 1f, 12f), new(2f, 4f, -42f)), new(1f, Vector3.Zero, Vector3.Zero),
    ];

    /// <summary>Kalça duruşunun üstüne binen hareket. share: geçen süre (0-1), hand: bileğin gözün uzayındaki yeri.</summary>
    public static Transform3D At(float share, bool fromRight, Vector3 hand) => Along(fromRight ? FromRight : FromLeft, share, hand);

    /// <summary>Anahtarların arasındaki yer.</summary>
    public static Transform3D Along(Key[] keys, float share, Vector3 hand)
    {
        int next = 1;
        while (next < keys.Length - 1 && keys[next].At < share) next++;
        (Key a, Key b) = (keys[next - 1], keys[next]);
        float part = b.Sharp ? Mathf.Pow(Mathf.Clamp((share - a.At) / (b.At - a.At), 0f, 1f), 1.6f) : Mathf.SmoothStep(a.At, b.At, share);
        Vector3 move = a.Move.Lerp(b.Move, part) * new Vector3(0.01f, 0.01f, -0.01f), turn = a.Turn.Lerp(b.Turn, part) * (Mathf.Pi / 180f);
        return new Transform3D(Basis.FromEuler(new Vector3(turn.Y, turn.X, turn.Z)), hand + move) * new Transform3D(Basis.Identity, -hand);
    }
}
