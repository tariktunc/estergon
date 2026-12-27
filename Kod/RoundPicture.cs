using Godot;

namespace Estergon;

/// <summary>
/// Köşeleri yumuşak resim: kutusunu oranı bozulmadan doldurur, taşanı kırpar. Shade verilirse altına yazı için koyu geçiş konur.
/// Yalnız boyu değişince çizilir; gölgelendirici ya da kırpma katmanı kullanmaz.
/// </summary>
public partial class RoundPicture : Control
{
    private const int Turn = 6; // Köşe başına parça

    public Texture2D? Texture { get; init; }
    /// <summary>Alttaki koyuluk, 0-1.</summary>
    public float Shade { get; init; }
    public float Radius { get; init; } = Ui.Soft;
    /// <summary>Yüksek resim kırpılırken kalan yer: 0 üstü, 0,5 ortası.</summary>
    public float Rise { get; init; } = 0.5f;

    public RoundPicture() => MouseFilter = MouseFilterEnum.Ignore;

    /// <summary>Köşeleri yuvarlatılmış dikdörtgenin çevresi.</summary>
    private static Vector2[] Shape(Rect2 area, float radius)
    {
        var points = new Vector2[4 * (Turn + 1)];
        Vector2[] middles = [area.Position + Vector2.One * radius, new(area.End.X - radius, area.Position.Y + radius), area.End - Vector2.One * radius, new(area.Position.X + radius, area.End.Y - radius)];
        for (int corner = 0; corner < 4; corner++)
        for (int i = 0; i <= Turn; i++)
            points[corner * (Turn + 1) + i] = middles[corner] + Vector2.Left.Rotated((corner + i / (float)Turn) * Mathf.Pi * 0.5f) * radius;
        return points;
    }

    public override void _Draw()
    {
        var all = new Rect2(Vector2.Zero, Size);
        if (Texture is null || Size.X < Radius * 2f || Size.Y < Radius * 2f)
        {
            Ui.Fill(this, all, Ui.Raised, Mathf.RoundToInt(Radius));
            return;
        }
        Vector2[] shape = Shape(all, Radius);
        Vector2 art = Texture.GetSize(), shown = Size / Mathf.Max(Size.X / art.X, Size.Y / art.Y), from = (art - shown) * new Vector2(0.5f, Rise);
        DrawColoredPolygon(shape, Colors.White, System.Array.ConvertAll(shape, p => (from + p / Size * shown) / art), Texture);
        if (Shade <= 0f) return;
        // Renk yükseklikle düz değiştiği için geçiş, parçaların bölünüşünden etkilenmez.
        float top = Size.Y * 0.12f;
        Vector2[] low = Shape(new Rect2(0f, top, Size.X, Size.Y - top), Radius);
        DrawPolygon(low, System.Array.ConvertAll(low, p => Ui.Surface with { A = Shade * Mathf.Clamp((p.Y - top - Radius) / (Size.Y - top - Radius), 0f, 1f) }));
    }
}
