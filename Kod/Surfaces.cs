using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>Patlamaların ve bombaların bütün haritalarda kullandığı, kodla üretilen lekeler ve duman öbeği.</summary>
public static class Surfaces
{
    /// <summary>Çıkartma lekeler: is, su akıntısı, yağ. Askerlere değil yalnızca StainLayer'daki haritaya düşer.</summary>
    public static Texture2D[] Stains { get; private set; } = null!;
    public const uint StainLayer = 1u << 1;

    /// <summary>Duman ve toz öbeklerinin kenarı dağınık yumuşak dokusu.</summary>
    public static Texture2D Puff { get; private set; } = null!;

    /// <summary>Dokuları bir kez hazırlar; harita değişince yenisi üretilmez.</summary>
    public static void Build()
    {
        if (Puff is not null) return;

        Image puff = null!;
        var stains = new Image[3];
        Parallel.Invoke(() => puff = PuffImage(), () => stains[0] = StainImage(0), () => stains[1] = StainImage(1), () => stains[2] = StainImage(2));
        Stains = [.. stains.Select(ImageTexture.CreateFromImage)];
        Puff = ImageTexture.CreateFromImage(puff);
    }

    // ---------------------------------------------------------------- Kodla üretilen haritalar

    /// <summary>Kendini tekrar eden değer gürültüsü (0…1).</summary>
    private static float Noise(float x, float y, int period, int seed)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        float H(int a, int b)
        {
            uint h = (uint)(((a % period + period) % period) * 374761393 + ((b % period + period) % period) * 668265263 + seed * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }
        float top = H(xi, yi) + (H(xi + 1, yi) - H(xi, yi)) * fx, bottom = H(xi, yi + 1) + (H(xi + 1, yi + 1) - H(xi, yi + 1)) * fx;
        return top + (bottom - top) * fy;
    }

    private static float Fractal(float u, float v, int period, int octaves, int seed, float gain = 0.5f)
    {
        float sum = 0f, weight = 1f, total = 0f;
        for (int o = 0; o < octaves; o++)
        {
            sum += Noise(u * period, v * period, period, seed + o * 17) * weight;
            total += weight;
            weight *= gain;
            period *= 2;
        }
        return sum / total;
    }

    private static Image PuffImage()
    {
        const int size = 128;
        var data = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
            float d = MathF.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f;
            float cloud = Fractal(u, v, 4, 5, 41, 0.6f);
            float alpha = Mathf.Clamp((1f - d - (1f - cloud) * 0.55f) * 2.6f, 0f, 1f) * Mathf.Clamp((1f - d) * 4f, 0f, 1f);
            // Üstten ışık alan, altı koyu öbek
            float light = Mathf.Clamp(0.62f + (0.5f - v) * 0.55f + (cloud - 0.5f) * 1.1f, 0.25f, 1f);
            int at = (y * size + x) * 4;
            data[at] = data[at + 1] = data[at + 2] = (byte)(light * 255f);
            data[at + 3] = (byte)(alpha * 255f);
        }
        return Finish(size, data);
    }

    /// <summary>0: alttan üste doğru dağılan is, 1: yukarıdan inen su izleri, 2: ortası koyu yağ lekesi. Doku üstü duvarın üstüdür.</summary>
    private static Image StainImage(int kind)
    {
        const int size = 256;
        var data = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (x + 0.5f) / size, v = (y + 0.5f) / size, side = Mathf.Abs(u - 0.5f) * 2f;
            float cloud = Fractal(u, v, 5, 5, 23 + kind, 0.6f), fine = Fractal(u, v, 24, 3, 57, 0.6f), alpha;
            if (kind == 0)
            {
                float wide = Mathf.Lerp(0.95f, 0.55f, v); // Yukarı çıktıkça genişler
                alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((wide - side + (cloud - 0.5f) * 0.9f) * 2.2f, 0f, 1f)) * Mathf.SmoothStep(0.02f, 0.75f, v + (cloud - 0.5f) * 0.3f) * Mathf.Clamp((1f - v) * 14f, 0f, 1f);
            }
            else if (kind == 1)
            {
                float run = Fractal(u, 0.3f, 18, 3, 91, 0.7f), length = 0.35f + 0.9f * Fractal(u, 0.7f, 14, 2, 13);
                alpha = Mathf.SmoothStep(0.46f, 0.72f, run) * Mathf.Clamp((length - v) * 2.4f, 0f, 1f) * Mathf.Clamp((1f - side) * 5f, 0f, 1f) * Mathf.Clamp(v * 30f, 0f, 1f) * (0.6f + 0.6f * fine);
            }
            else
            {
                float d = new Vector2(u - 0.5f, v - 0.5f).Length() * 2f;
                alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((0.72f - d + (cloud - 0.5f) * 1.3f) * 2.4f, 0f, 1f)) * Mathf.Clamp((1f - d) * 6f, 0f, 1f) * 0.75f;
            }
            float tone = 0.7f + 0.6f * fine;
            (float r, float g, float b) = kind == 1 ? (0.27f, 0.19f, 0.12f) : (0.085f, 0.072f, 0.062f);
            int at = (y * size + x) * 4;
            data[at] = (byte)(r * tone * 255f);
            data[at + 1] = (byte)(g * tone * 255f);
            data[at + 2] = (byte)(b * tone * 255f);
            data[at + 3] = (byte)(Mathf.Clamp(alpha, 0f, 1f) * 255f);
        }
        return Finish(size, data);
    }

    private static Image Finish(int size, byte[] data)
    {
        Image image = Image.CreateFromData(size, size, false, Image.Format.Rgba8, data);
        image.GenerateMipmaps();
        return image;
    }
}
