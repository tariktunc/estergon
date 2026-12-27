using Godot;

namespace Estergon;

/// <summary>Üç boyutlu görüntünün çizildiği çözünürlük: hızlı, dengeli ya da ekranın tamamı.</summary>
public enum Sharpness { Fast, Balanced, Full }

/// <summary>
/// Geniş ekranlar 1080p'nin iki üç katı nokta ister (3440×1440: 2,4 katı) ve ekran kartının yükü bununla büyür. Üç boyutlu görüntü
/// en çok belirli sayıda satırla çizilip FSR ile büyütülür; yazılar ve göstergeler ekranın kendi çözünürlüğünde kalır.
/// macOS'ta bunu TownLight.Fit yapar, burası karışmaz.
/// </summary>
public static class RenderScale
{
    private static Window? _window;

    public static bool Available => !OS.HasFeature("macos");

    public static void Attach(Window window)
    {
        if (!Available) return;
        _window = window;
        window.SizeChanged += Apply;
        Apply();
    }

    /// <summary>Işık kurulurken ya da GÖRÜNTÜ değişince ölçek başka bir değere çekildiyse geri koyar.</summary>
    public static void Keep()
    {
        if (_window is not null && !Mathf.IsEqualApprox(_window.Scaling3DScale, ShareFor(GameSettings.Sharpness, _window.Size.Y, TownLight.Quality))) Apply();
    }

    public static void Apply()
    {
        if (_window is null) return;
        float share = ShareFor(GameSettings.Sharpness, _window.Size.Y, TownLight.Quality);
        _window.Scaling3DScale = share;
        _window.Scaling3DMode = share < 1f ? Viewport.Scaling3DModeEnum.Fsr : Viewport.Scaling3DModeEnum.Bilinear;
    }

    /// <summary>Ekranın satırlarının ne kadarı çizilir (0-1). Küçük pencere bulanıklaşmasın diye alttan da sınırlıdır.</summary>
    public static float ShareFor(Sharpness sharpness, int height, Quality quality = Quality.Medium)
    {
        float rows = sharpness switch
        {
            Sharpness.Fast => Mathf.Clamp(height * 0.67f, 600f, 800f),
            Sharpness.Balanced => quality == Quality.Low ? Mathf.Clamp(height * 0.77f, 720f, 832f) : 1080f,
            _ => height,
        };
        return Mathf.Min(1f, rows / Mathf.Max(1, height));
    }
}
