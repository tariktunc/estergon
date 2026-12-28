using System;
using Godot;

namespace Estergon;

/// <summary>
/// TOROS: 2045'te bir dağ geçidinde hızlı tren garı. Yalnız iki uzun yol vardır; aralarında duran beyaz tren onları ayırır.
/// Kuzeyde peronlardan geçen A yolu, güneyde çarşının yanından geçen B yolu; ikisi yalnız trenin iki ucundaki geçitte birleşir.
/// Mavi üs batıda, kırmızı üs doğudadır. Haritanın iki yarısı birbirinin aynasıdır, güneş tam güneyden gelir: iki takımın yolu ve ışığı aynıdır.
/// Yapılar, siperler ve pişmiş yumuşak ışık sehir.scn ile carpisma.scn içindedir (Kaynak/toros); burada yalnız tanım, hedefler ve doğuşlar var.
/// </summary>
public partial class TownMap
{
    public static readonly MapPlan Toros = new()
    {
        Id = "toros", Name = Names.Toros, Hint = "Dağ geçidinde hızlı tren garı", HalfX = 56f, HalfZ = 27f,
        Bases = [(new(-49f, 0f, 0f), 10f, -90f), (new(49f, 0f, 0f), 10f, 90f)],
        Zones = [new(Names.TorosZones[0], new(0f, 1f, -16.2f), 6.5f), new(Names.TorosZones[1], new(0f, 0f, 13.4f), 6f)],
        Build = map => map.BuildToros(),
        Top = 3.6f, // En yüksek siper A bölgesindeki büfe (3,5 m); trenin üstü 4,6 m, damlar 5,4 m ve üstünde
        View = (new(31f, 4.2f, -5f), new(0f, 2f, -14f)),
        Ambient = 1.0f,
        Sun = (180f, 50f), // Kaynak/toros/arac/Isik.csx içindeki güneş; pişmiş gölgeler bununla aynı yöne düşer
    };

    private void BuildToros()
    {
        Ground(Footing.Metal, // birimler, dolaplar, büfe; bataryalar, metal kapaklı kutular; şarj babaları, bilgi ekranları
            "Siper1206", "Siper1207", "Siper1226", "Siper1227", "Siper1232", "Siper1198", "Siper1199", "Siper1210", "Siper1211", "Siper1218", "Siper1219", "Siper1230",
            "Siper1202", "Siper1203", "Siper1212", "Siper1213", "Siper1216", "Siper1217", "Siper1233", "Siper1208", "Siper1209", "Siper1214", "Siper1215", "Siper1231",
            "Siper1224", "Siper1225", "Esya1300", "Esya1301", "Esya1302", "Esya1303");
        Ground(Footing.Sand, // saksılar ve çiçeklikler: toprak ile çakıl
            "Siper1200", "Siper1201", "Siper1220", "Siper1221", "Siper1228", "Siper1229",
            "Yatak1277", "Yatak1279", "Yatak1280", "Yatak1282", "Yatak1284", "Yatak1285", "Yatak1286", "Yatak1287", "Yatak1289", "Yatak1291", "Yatak1292", "Yatak1294", "Yatak1296", "Yatak1297", "Yatak1298", "Yatak1299");
        Ground(Footing.Wood, "Siper1204", "Siper1205", "Siper1222", "Siper1223"); // peron oturakları
        // Üsler iki sıra; ilk sekizi iki sıraya dönüşümlü dağılır, küçük takımlar da yan yana doğmaz.
        for (int i = 0; i < 16; i++)
        {
            var spot = new Vector3((i % 2 == 0) == (i < 8) ? 49.6f : 52.6f, 0.05f, -7.7f + i % 8 * 2.2f);
            _spawns[1].Add(spot);
            _spawns[0].Add(spot with { X = -spot.X });
        }
        foreach ((float x, float y, float z) in (ReadOnlySpan<(float, float, float)>)
        [
            (47f, 0f, -3f), (45.5f, 0f, -17f), (47f, .2f, -23.6f), (39f, .1f, -21.6f), (31f, .2f, -22f), (31f, 0f, -15.5f), (31.5f, 0f, -6f), // A yolunun dışı
            (25f, 0f, -4.6f), (18.5f, 0f, -11.8f), (8f, 1f, -10f), (6f, 1f, -17f), (9.5f, 1f, -16.2f), (8f, 1f, -4.4f), // peron ve A
            (46f, .67f, 17f), (47.5f, 1f, 22f), (38f, .48f, 15f), (37f, 1f, 23.6f), (36f, 0f, 8f), (30.5f, 0f, 5f), (25f, 0f, 7.6f), // B yolunun dışı
            (18f, 0f, 10.5f), (19.5f, 0f, 17f), (17.5f, 0f, 20.5f), (8.6f, 0f, 17.5f), (5f, 0f, 22f), (6.2f, 0f, 12.6f), // çarşı yanı ve B
            (22.2f, 0f, 0f), // geçit
        ])
        {
            HotSpots.Add(new Vector3(x, y + .05f, z));
            HotSpots.Add(new Vector3(-x, y + .05f, z));
        }
        foreach (Vector3 middle in new Vector3[] { new(0f, 1.05f, -16.2f), new(2.4f, 1.05f, -20f), new(-2.4f, 1.05f, -20f), new(0f, 1.05f, -5.3f), new(0f, .05f, 13.4f) }) HotSpots.Add(middle);
    }
}
