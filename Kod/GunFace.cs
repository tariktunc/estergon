using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Bir silahın yandan ölçüsü: boyanın nerede bittiği ve işaretin iki yanda nereye oturduğu. Modelden bulunur, silah başına sayı yazılmaz.
/// Top: gövdenin üst çizgisi, üstündekiler nişangâhtır. Axis: namlunun yüksekliği. Nose: önünde yalnız namlunun kaldığı yer (z). Half: gövdenin yarı eni. Middle: desenin ortasının yüksekliği.
/// Left, Right: ay yıldızın karesi (x: ileri yön z, y: yükseklik, z: kenarı; yer yoksa 0). Hepsi silahın uzayında, metre.
/// </summary>
public sealed record GunFace(float Top, float Axis, float Nose, float Half, float Middle, Vector3 Left, Vector3 Right)
{
    private const float Cell = 0.0025f;
    /// <summary>Gövde, silahın boyunun en az bu kadarında görünen yüksekliklerdir; nişangâh daha kısadır.</summary>
    private const float Long = 0.4f;
    /// <summary>İşaretin karesindeki eni ve boyu (Kaynak/silah/desen/uret.py, isaret).</summary>
    private const float MarkWide = 0.96f, MarkTall = 0.72f;
    /// <summary>İşaretin altındaki yüzey: en çok bu kadar engebeli olur (standart sapma), üstünde bundan yüksek çıkıntı bulunmaz (m).</summary>
    private const float Flat = 0.0012f, Bump = 0.0025f;
    /// <summary>Düzlüğün kabzaya yakınlığa göre ağırlığı.</summary>
    private const float Smooth = 4f;
    /// <summary>Tutan elin altında kalan yer, namlu ekseninin bu kadar altında başlar: kabza, tabancada sürgünün altı (m).</summary>
    private const float Hidden = 0.065f, HiddenPistol = 0.015f;

    /// <summary>Boyanmayan namlunun yarıçapı: gövdenin içinde ve önünde (m).</summary>
    public const float Barrel = 0.0125f, Bare = 0.022f;
    /// <summary>İşaretin en büyük kenarı: m ve silahın boyuna oranı.</summary>
    private const float Largest = 0.08f, Share = 0.22f;

    /// <summary>spots, order: üçgenler, silahın uzayında. grip: kabzayı tutan elin yeri.</summary>
    public static GunFace Measure(IReadOnlyList<Vector3> spots, IReadOnlyList<int> order, Vector3 grip, bool pistol)
    {
        Vector3 low = spots[0], high = spots[0];
        foreach (Vector3 p in spots) (low, high) = (low.Min(p), high.Max(p));
        int wide = Mathf.CeilToInt((high.Z - low.Z) / Cell) + 1, tall = Mathf.CeilToInt((high.Y - low.Y) / Cell) + 1;
        float[][] depth = [new float[wide * tall], new float[wide * tall]]; // Her gözde yüzeyin ortadan uzaklığı: solda, sağda
        foreach (float[] side in depth) Array.Fill(side, float.NegativeInfinity);
        for (int i = 0; i < order.Count; i += 3)
        {
            Vector3 a = spots[order[i]], b = spots[order[i + 1]], c = spots[order[i + 2]];
            (Vector2 p, Vector2 q, Vector2 r) = (At(a), At(b), At(c));
            float area = (q - p).Cross(r - p);
            if (Mathf.Abs(area) < 1e-4f) continue;
            Vector2 first = p.Min(q).Min(r), last = p.Max(q).Max(r);
            for (int y = Mathf.Max(0, Mathf.FloorToInt(first.Y)); y <= Mathf.Min(tall - 1, Mathf.CeilToInt(last.Y)); y++)
            for (int z = Mathf.Max(0, Mathf.FloorToInt(first.X)); z <= Mathf.Min(wide - 1, Mathf.CeilToInt(last.X)); z++)
            {
                var at = new Vector2(z, y);
                float u = (r - q).Cross(at - q) / area, v = (p - r).Cross(at - r) / area;
                if (u < 0f || v < 0f || u + v > 1f) continue;
                float x = u * a.X + v * b.X + (1f - u - v) * c.X;
                int cell = y * wide + z;
                (depth[0][cell], depth[1][cell]) = (Mathf.Max(depth[0][cell], -x), Mathf.Max(depth[1][cell], x));
            }
        }

        int top = tall - 1;
        while (top > 0 && Enumerable.Range(0, wide).Count(z => depth[0][top * wide + z] > float.NegativeInfinity) < wide * Long) top--;
        float limit = low.Y + top * Cell;
        int[] tip = [.. Enumerable.Range(0, tall).Where(y => Enumerable.Range(0, 3).Any(z => Covered(z, y)))]; // Silahın en önü namlunun ağzıdır.
        int nose = 0, bore = (tip[0] + tip[^1]) / 2, reach = Mathf.RoundToInt(Bare / Cell);
        while (nose < wide && !(Covered(nose, bore + reach) || Covered(nose, bore - reach))) nose++;
        float axis = low.Y + (tip[0] + tip[^1]) * 0.5f * Cell, front = low.Z + nose * Cell, largest = Mathf.Min(Largest, (high.Z - low.Z) * Share);
        bool Plain(Vector3 p) => p.Z < front || p.Y < axis - (pistol ? HiddenPistol : Hidden);
        // Tabancada kabzaya yakın yer sürgünün tutma tırtıklarıdır; orada sürgünün ortasına yakın olan seçilir.
        Vector3 near = pistol ? grip with { Z = (low.Z + high.Z) * 0.5f } : grip;
        // İşaret önce gövdede, kabzanın önünde aranır; sığmazsa her yerde.
        (Vector3 Spot, float Depth)[] marks = [.. depth.Select(side => Place(side, wide, tall, low, limit, largest, near, p => p.Z > grip.Z || Plain(p)) is { Spot.Z: > 0f } found ? found : Place(side, wide, tall, low, limit, largest, near, Plain))];
        Vector3 seen = marks[0].Spot.Z > 0f ? marks[0].Spot : marks[1].Spot;
        return seen.Z > 0f ? new GunFace(limit, axis, front, marks[0].Spot.Z > 0f ? marks[0].Depth : marks[1].Depth, seen.Y, marks[0].Spot, marks[1].Spot) : new GunFace(limit, axis, front, 0.015f, limit - 0.03f, default, default);

        bool Covered(int z, int y) => y >= 0 && y < tall && depth[0][y * wide + z] > float.NegativeInfinity;
        Vector2 At(Vector3 p) => new Vector2(p.Z - low.Z, p.Y - low.Y) / Cell;
    }

    /// <summary>Bir yanda işaretin sığdığı en büyük düz yer; aynı büyüklükte olanların en düzü, kabzaya yakın olanı.</summary>
    private static (Vector3 Spot, float Depth) Place(float[] side, int wide, int tall, Vector3 low, float top, float largest, Vector3 grip, Func<Vector3, bool> bare)
    {
        // Toplam tabloları: bir dikdörtgendeki göz sayısı, derinlik toplamı ve karelerinin toplamı dört okumayla bulunur.
        var sums = new Vector3[(wide + 1) * (tall + 1)];
        for (int y = 0; y < tall; y++)
        for (int z = 0; z < wide; z++)
        {
            float d = side[y * wide + z];
            var spot = new Vector3(d, low.Y + y * Cell, low.Z + z * Cell);
            bool usable = d > 0.004f && spot.Y < top && !bare(spot);
            sums[(y + 1) * (wide + 1) + z + 1] = (usable ? new Vector3(1f, d, d * d * 100f) : Vector3.Zero) + sums[y * (wide + 1) + z + 1] + sums[(y + 1) * (wide + 1) + z] - sums[y * (wide + 1) + z];
        }
        for (float size = largest; size > 0.026f; size -= 0.004f)
        {
            int w = Mathf.CeilToInt(size * MarkWide / Cell), h = Mathf.CeilToInt(size * MarkTall / Cell);
            (float Score, Vector3 Spot, float Depth) best = (float.MaxValue, default, 0f);
            for (int y = 0; y + h <= tall; y++)
            for (int z = 0; z + w <= wide; z++)
            {
                Vector3 sum = sums[(y + h) * (wide + 1) + z + w] - sums[y * (wide + 1) + z + w] - sums[(y + h) * (wide + 1) + z] + sums[y * (wide + 1) + z];
                if (sum.X < w * h - 0.5f) continue;
                float mean = sum.Y / sum.X, rough = Mathf.Sqrt(Mathf.Max(0f, sum.Z / 100f / sum.X - mean * mean));
                var spot = new Vector3(low.Z + (z + (w - 1) * 0.5f) * Cell, low.Y + (y + (h - 1) * 0.5f) * Cell, size);
                float score = rough * Smooth + 0.004f * new Vector2(spot.X - grip.Z, spot.Y - grip.Y).Length();
                if (rough < Flat && score < best.Score && Highest(y, z, w, h) < mean + Bump) best = (score, spot, mean);
            }
            if (best.Score < float.MaxValue) return (best.Spot, best.Depth);
        }
        return default;

        float Highest(int y, int z, int w, int h) => Enumerable.Range(y, h).Max(row => side.AsSpan(row * wide + z, w).ToArray().Max());
    }
}
