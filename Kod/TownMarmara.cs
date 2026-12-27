using System;
using Godot;

namespace Estergon;

/// <summary>
/// MARMARA: 2045'te deniz kıyısında beyaz bir mahalle, 70 x 70 m. Mavi üs batıda deniz düzeyinde, kırmızı üs doğuda 3 m yukarıdadır.
/// A bölgesi güneyde kıyıda, B bölgesi kuzeydeki avludadır; ORTA MEYDAN ikisini bağlar, bütün yolların üstü açıktır.
/// Yapıları, siperleri ve çarpışmayı Kaynak/marmara/arac kurar; burada yalnız tanım, hedefler ve doğuş yerleri vardır.
/// Yerlerin yüksekliğini Kaynak/marmara/yer.py modelden ölçer.
/// </summary>
public partial class TownMap
{
    /// <summary>Kırmızı üssün, terasın ve mahalle yolunun yüksekliği; A kıyısı 1 m, seyir terası 2 m yukarıdadır.</summary>
    private const float Hill = 3f;

    public static readonly MapPlan Marmara = new()
    {
        Id = "marmara", Name = Names.Marmara, Hint = "Deniz kıyısında yeni mahalle", HalfX = 34f, HalfZ = 34f,
        Bases = [(new(-26.5f, 0f, 11.1f), 8f, 0f), (new(25.3f, Hill, -10.3f), 8f, 180f)],
        Zones = [new(Names.MarmaraZones[0], new(5.8f, 1f, 24.4f), 5.5f, 0.9f), new(Names.MarmaraZones[1], new(-6.8f, 0f, -24.4f), 5f)],
        Build = map => map.BuildMarmara(), Top = 4f,
        View = (new(-12.6f, 4f, -4.4f), new(8f, 1.4f, -0.4f)), Ambient = 1f, Sun = (137f, 50f),
    };

    private void BuildMarmara()
    {
        Ground(Footing.Wood, "Siper21", "Siper22", "Siper26", "Siper425", "Siper454", // parapetlerin üstü, servis arabası, alçak set
            "Siper430", "Siper460", "Siper539", "Siper540", "Siper541", "Siper543"); // oturaklar, banklar, ağaç yuvalarının halkası
        Ground(Footing.Metal, "Siper426", "Siper432", "Siper433", "Siper434", "Siper436", "Siper438", "Siper439", "Siper440", "Duvar441", "Siper455", // taşıma kasaları
            "Siper482", "Siper483", "Duvar453", "Siper533"); // otomobil, dağıtım aracı, durağın oturağı
        Ground(Footing.Sand, "Siper419", "Siper545"); // ağaç saksısı, sahildeki çimli çiçeklik
        for (int i = 0; i < 16; i++)
        {
            _spawns[0].Add(new Vector3(-29.8f + i % 4 * 2.2f, 0.05f, 6.9f + i / 4 * 2.8f));
            _spawns[1].Add(new Vector3(21.4f + i % 4 * 2.6f, Hill + 0.05f, -14.2f + i / 4 * 2.6f));
        }
        foreach ((float x, float y, float z) in (ReadOnlySpan<(float, float, float)>)
        [
            (-27.0f, 0.00f, 5.0f), (-28.4f, 0.00f, -4.0f), (-28.3f, 0.00f, -10.0f), (-26.8f, 0.00f, -17.5f), (-21.6f, 0.00f, -22.6f), (-13.8f, 0.00f, -23.6f),
            (-24.4f, 0.00f, 14.0f), (-27.4f, 0.00f, 18.6f), (-24.4f, 0.00f, 23.0f), (-15.5f, 0.00f, 26.4f), (-9.0f, 0.00f, 28.6f), (-3.0f, 0.99f, 26.4f),
            (-24.0f, 0.29f, -2.8f), (-17.0f, 2.00f, -3.2f), (-13.8f, 2.00f, -0.0f), (-10.6f, 0.00f, 2.6f), (-6.0f, 0.00f, 1.0f), (-3.4f, 0.00f, -4.6f),
            (4.6f, 0.00f, 1.4f), (6.0f, 0.00f, -5.0f), (1.4f, 0.00f, 3.4f), (6.8f, 0.00f, 5.4f), (7.1f, 0.00f, 11.0f), (7.0f, 1.00f, 17.6f),
            (6.6f, 1.00f, 22.4f), (13.2f, 1.00f, 23.0f), (2.2f, 1.00f, 29.2f), (9.0f, 1.00f, 30.6f), (16.0f, 1.48f, 30.0f), (21.6f, 3.00f, 30.6f),
            (28.4f, 3.00f, 27.0f), (28.6f, 3.00f, 20.6f), (28.2f, 3.00f, 12.0f), (28.0f, 3.00f, 3.0f), (22.0f, 3.00f, -1.0f), (22.6f, 2.31f, 5.0f),
            (22.4f, 1.24f, 11.5f), (19.6f, 1.00f, 17.6f), (-8.6f, 1.20f, -10.2f), (-9.6f, 1.19f, -14.0f), (-8.8f, 0.00f, -18.6f), (-3.0f, 1.20f, -9.0f),
            (2.4f, 0.96f, -9.3f), (-10.4f, 0.00f, -28.0f), (-3.0f, 0.00f, -27.6f), (-11.2f, 0.00f, -21.6f), (-3.6f, 0.00f, -22.0f), (3.6f, 3.00f, -29.3f),
            (10.0f, 3.00f, -26.6f), (18.6f, 3.00f, -27.0f), (26.4f, 3.00f, -19.6f), (22.4f, 3.00f, -17.0f), (14.6f, 1.97f, -13.0f), (14.4f, 0.04f, -5.6f),
            (10.0f, 0.00f, -3.8f), (25.6f, 3.00f, -14.0f), (22.0f, 3.00f, -7.0f), (30.0f, 3.00f, -3.6f),
        ]) HotSpots.Add(new Vector3(x, y, z));
    }
}
