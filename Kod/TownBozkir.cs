using System;
using Godot;

namespace Estergon;

/// <summary>
/// BOZKIR: 2045'te bozkırın ortasında bir güneş yerleşkesi. İki bölge vardır: doğuda beyaz ENERJİ terası (A), batıda kum renkli avlu (B).
/// Mavi üs kuzeyde, kırmızı üs güneydedir; ikisinden de her bölgeye eşit yol gider. Kırmızıdan UZUN, KISA, ORTA ve DAR SOKAK,
/// maviden ARKA A ile ARKA B çıkar; ORTA'nın çift kapısının ardındaki ARKA GEÇİT de A'ya varır. Bütün yollar üstü açıktır.
/// Yapılar, siperler ve pişmiş yumuşak ışık sehir.scn ile carpisma.scn içindedir (Kaynak/bozkir); burada yalnız tanım, hedefler ve doğuşlar var.
/// </summary>
public partial class TownMap
{
    public static readonly MapPlan Bozkir = new()
    {
        Id = "bozkir", Name = Names.Bozkir, Hint = "Bozkırda güneş yerleşkesi", HalfX = 35f, HalfZ = 37f,
        Bases = [(new(4.7f, 0f, -31.4f), 10f, 180f), (new(1.1f, 1f, 31.2f), 10f, 0f)],
        Zones = [new(Names.BozkirZones[0], new(25f, 2f, -2.2f), 7f), new(Names.BozkirZones[1], new(-26.6f, 0f, -.4f), 6f)],
        Build = map => map.BuildBozkir(),
        Top = 3.9f, // En yüksek basılan yer A sekisindeki saksının üstü; damlar 4,7 m ve üstünde
        View = (new(1.6f, 3.4f, 22.6f), new(6.4f, 2.2f, 2f)),
        Ambient = 1.0f,
        Sun = (231.1f, 49.1f), // Kaynak/bozkir/arac/Isik.csx içindeki güneş; pişmiş gölgeler bununla aynı yöne düşer
    };

    private void BuildBozkir()
    {
        Ground(Footing.Metal,
            "Siper1204", "Siper1214", "Siper1209", "Siper1210", "Siper1212", "Siper1223", "Siper1238", // elektrik dolapları, kulübe, donanım sandıkları
            "Siper1205", "Siper1217", "Siper1219", "Siper1221", "Siper1222", "Siper1227", "Siper1232", "Siper1235", // enerji birimleri ve dolaplar
            "Siper1206", "Siper1226", "Siper1207", "Siper1208", "Siper1236", "Siper1237", "Esya1315", "Esya1316", // araçlar, şarj babaları, bilgi ekranları
            "Siper1213", "Siper1215", "Siper1216", "Siper1224", "Siper1225", "Siper1230", "Siper1231", "Siper1233", "Siper1234", "Siper1239", "Siper1240"); // metal kapaklı kutular ve bataryalar
        Ground(Footing.Sand, "Siper1220", "Siper1228", // saksılar ve çiçeklikler: toprak ile çakıl
            "Yatak1300", "Yatak1302", "Yatak1303", "Yatak1305", "Yatak1306", "Yatak1307", "Yatak1309", "Yatak1310", "Yatak1312", "Yatak1313", "Yatak1314");
        Ground(Footing.Wood, "Siper1218", "Esya1317", "Esya1318"); // kablo makarası ve banklar
        // Sıralar oyunun yol ağında ölçülerek seçildi: iki üsten A'ya da B'ye de yol farkı %5'in altında, kırmızılar duvarlarının arkasında.
        for (int i = 0; i < 16; i++)
        {
            _spawns[0].Add(new Vector3(-3.8f + i % 8 * 2f, 0.05f, i < 8 ? -32f : -34f));
            _spawns[1].Add(i < 12 ? new Vector3(-6f + i % 3 * 2f, 1.05f, 26f + i / 3 * 2f) : new Vector3((i - 12) * 2f, 1.05f, 28f));
        }
        foreach ((float x, float y, float z) in (ReadOnlySpan<(float, float, float)>)
        [
            (16.6f, 1f, 24.4f), (24f, 1f, 25f), (30.4f, 1f, 20.6f), (29.6f, 1f, 11f), (30.6f, 2f, 3f), // UZUN
            (8.4f, 1f, 15f), (9.6f, 1f, 7.4f), (14.9f, 2f, 3.2f), // KISA
            (2.6f, 1f, 20f), (3.2f, .65f, 9f), (2.6f, .15f, 1.4f), (3.4f, 0f, -4f), (-3.4f, 0f, -8.4f), // ORTA
            (-21.4f, 1f, 27f), (-21.4f, 1f, 19f), (-26.8f, 1f, 13.4f), (-10f, 1f, 15.6f), // DAR SOKAK ve kolu
            (22f, 2f, .6f), (21f, 2f, -8.6f), (29.6f, 2f, -6.6f), // A
            (-29.6f, 0f, 3f), (-21.4f, 0f, 1.4f), (-25f, .6f, -8.4f), (-30f, .6f, -7.4f), // B
            (18.4f, 0f, -29.6f), (19f, .4f, -19f), (25f, 0f, -16.4f), // ARKA A ve kenarın altı
            (-6.8f, 0f, -28f), (-7f, 0f, -18f), (-10.4f, 0f, -.6f), (11f, .4f, -6.6f), // ARKA B, arka avlu ve ARKA GEÇİT
        ]) HotSpots.Add(new Vector3(x, y, z));
    }
}
