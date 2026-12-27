using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Kapmaca bölgesinin haritadaki yeri. Spread, botların durduğu noktaların ortadan uzaklık çarpanıdır.</summary>
public readonly record struct ZonePlan(string Name, Vector3 Center, float Radius, float Spread = 1f);

/// <summary>
/// Bir haritanın tanımı: adı, klasörü, ölçüleri, üsleri, bölgeleri ve ışığı. Görüntü ile çarpışma Varliklar/(Id)/ altındaki
/// sehir.scn, carpisma.scn ve varsa isik.lmbake dosyalarından gelir; Build hedefleri ve doğuş yerlerini kurar.
/// </summary>
public sealed record MapPlan
{
    /// <summary>Klasörün, kayıttaki seçimin ve kart resminin adı (Varliklar/ekran/harita_(Id).webp).</summary>
    public required string Id { get; init; }
    public required string Name { get; init; }
    /// <summary>Seçim kartının altındaki kısa tanıtım; Words sözlüğünde karşılığı bulunur.</summary>
    public required string Hint { get; init; }
    /// <summary>Oynanan alanın yarı eni ve yarı boyu (m). Mini harita, yol ağı ve denetimler bunu kullanır; ikisi de 128'den küçük olmalı (NetData).</summary>
    public required float HalfX { get; init; }
    public required float HalfZ { get; init; }
    /// <summary>Üslerin ortası, silah değiştirilebilen yarıçapı ve doğan askerin baktığı yön (derece): mavi, kırmızı.</summary>
    public required (Vector3 Center, float Radius, float Yaw)[] Bases { get; init; }
    /// <summary>A, B, C sırasıyla; iki ya da üç bölge. İki bölgeli haritada öldürme de puan getirir (MatchSettings.KillsScore).</summary>
    public required ZonePlan[] Zones { get; init; }
    public required Action<TownMap> Build { get; init; }
    /// <summary>Basılabilen en yüksek yer (m). Yol ağı buraya kadar pişer; denetim daha yukarısını "çatıya çıktı" sayar.</summary>
    public float Top { get; init; } = 3.5f;
    /// <summary>İzleyenin gördüğü yer: kamera ve baktığı nokta.</summary>
    public required (Vector3 From, Vector3 To) View { get; init; }
    /// <summary>Gökten gelen ortam ışığı. Işığı pişmemiş haritada duvarlar da bunu alır, o yüzden orada daha kısıktır.</summary>
    public float Ambient { get; init; } = 1.6f;

    /// <summary>Güneşin haritadaki yönü (0 kuzey, 90 doğu) ve ufuktan yüksekliği, derece. Boşsa gökyüzü resmindeki güneş.</summary>
    public (float Azimuth, float Height)? Sun { get; init; }
    /// <summary>Askerler ortam ışığını gökten değil, isik.lmbake içindeki yoklama noktalarından alır (kapalı haritalar).</summary>
    public bool Probes { get; init; }

    public string Folder => $"res://Varliklar/{Id}/";
    /// <summary>Sekmiş ışık pişmiş mi?</summary>
    public bool Baked => ResourceLoader.Exists(Folder + "isik.lmbake");
    /// <summary>Harita kurulmadan önce arka planda yüklenecek dosyalar.</summary>
    public IEnumerable<string> Files => new[] { "sehir.scn", "carpisma.scn", "isik.lmbake" }.Where(f => f != "isik.lmbake" || Baked).Select(f => Folder + f).Concat(TownMap.PaintingFiles);
}

/// <summary>Oyundaki haritalar. Sıra ağda gider: araya harita girerse ya da sıra değişirse Net.Version artmalı.</summary>
public static class Maps
{
    /// <summary>Yeni harita buraya, sona eklenir; menü, oda ve denetimler listeyi kendileri okur (HARITA_EKLEME.md).</summary>
    public static MapPlan[] All { get; set; } = [TownMap.Bozkir, TownMap.Marmara, TownMap.Toros];

    /// <summary>Ayarda belirtilmeyince oynanan harita. Testler --harita=1 ile değiştirir.</summary>
    public static int Default { get; set; }

    public static int Clamp(int index) => index >= 0 && index < All.Length ? index : 0;
    public static MapPlan Of(int index) => All[Clamp(index)];
    /// <summary>Kayıttaki addan sıra; tanınmayan ad, örneğin artık olmayan bir harita, ilk haritadır (BOZKIR).</summary>
    public static int Find(string id) => Clamp(Array.FindIndex(All, m => m.Id == id));
}
