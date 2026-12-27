using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Denetimlerin haritadaki yerleri. Kurallar ve silahlar hangi haritada denenirse denensin aynı düzene kurulur: düz bir şerit, uzun bir yol,
/// bir siper ve bir basamak. Yeni harita eklenince buraya onun yerleri de yazılır.
/// </summary>
public sealed record TestPlace
{
    /// <summary>+X yönünde boş, düz şeridin başı: BOZKIR'da 25 m boyunda ve 5 m eninde, MARMARA ile TOROS'ta 23 m ve 4 m.</summary>
    public required Vector3 Open { get; init; }
    /// <summary>Askerlerin duruş ve hareket ölçüldüğü yer: iki yanında 2 m, önünde 5 m boşluk.</summary>
    public required Vector3 Stage { get; init; }
    /// <summary>Üslerin dışında, +Z yönünde en az 15 m açık yolun başı.</summary>
    public required Vector3 Field { get; init; }
    /// <summary>1,2 m'lik siperin iki yanı: ardında durulan yer, yakından ve uzaktan bakan rakip.</summary>
    public required (Vector3 Behind, Vector3 Near, Vector3 Far) Cover { get; init; }
    /// <summary>Basamağa doğru yürünen yer ve yön.</summary>
    public required (Vector3 From, float Yaw) Step { get; init; }
    /// <summary>İki ucu birbirini gören, 40 m'den uzun açıklık.</summary>
    public required (Vector3 From, Vector3 To) Street { get; init; }
    /// <summary>Siperler: yeri, 1,8 m'lik askere göre boyu, bastığı zemin.</summary>
    public required (string Name, float X, float Z, float Height, float Ground)[] Covers { get; init; }
    /// <summary>Basılan yüzeylerden örnekler: adı, yeri (Y: yüzeyin kotu) ve görünen malzemesine göre türü.</summary>
    public required (string Name, float X, float Y, float Z, Footing Kind)[] Grounds { get; init; }
}

public partial class Tests
{
    private static readonly Dictionary<string, TestPlace> PlaceOf = new()
    {
        ["bozkir"] = new()
        {
            Open = new(-2.2f, 0.05f, -32.5f), Stage = new(0.8f, 0.05f, -32.5f), Field = new(-6.5f, 0.05f, -21f),
            Cover = (new(-7f, 0.05f, -2f), new(-7f, 0.05f, -5.6f), new(-7f, 0.05f, -10.4f)),
            Step = (new(-30.4f, 0.05f, -2.4f), 0f),
            Street = (new(-31.4f, 0.05f, 3.9f), new(6.1f, 0.05f, -10.4f)),
            Covers =
            [
                ("donanım sandığı", -7f, -3.2f, 1f, 0f), ("donanım sandığı", 23f, 21.6f, 1f, 1f), ("donanım sandığı", 27f, 10.6f, 1f, 1f), ("sandık", -28.5f, -0.4f, 1f, 0f),
                ("sandık", -18f, 2.6f, 1f, 0f), ("sandık", -23.5f, 14.1f, 1f, 1f), ("alçak siper", 14.4f, 5.4f, 1f, 2f), ("sandık", 27.2f, 3.5f, 1f, 2f), ("yüksek siper", -13.4f, -7.9f, 1.25f, 0f),
            ],
            Grounds =
            [
                ("döşeme", -2.2f, 0f, -32.5f, Footing.Stone), ("asfalt", 3.6f, 1f, 18.6f, Footing.Stone), ("B sekisi", -25.2f, 0.6f, -8.45f, Footing.Stone), ("alçak duvar", 30.9f, 2.2f, 23.15f, Footing.Stone),
                ("donanım sandığı", 22.95f, 2.2f, 21.6f, Footing.Metal), ("tırmanma kutusu", 5.95f, 1.44f, 2.6f, Footing.Metal), ("batarya", 8.3f, 2.2f, 2.3f, Footing.Metal),
                ("şarj babası", -18f, 1.2f, 2.6f, Footing.Metal), ("servis aracı", 32.3f, 2.55f, 13.6f, Footing.Metal), ("avlu dolabı", -8.5f, 2.2f, -3.7f, Footing.Metal),
                ("A saksısı", 31.4f, 3.8f, -10.2f, Footing.Sand), ("çiçeklik", 17f, 2.26f, -9.6f, Footing.Sand), ("çiçeklik", -9f, 0.26f, -24.4f, Footing.Sand),
                ("kablo makarası", 28.2f, 3.1f, -4.1f, Footing.Wood), ("bank", 5.8f, 0.54f, -27f, Footing.Wood), ("bank", -8.6f, 0.54f, 1.6f, Footing.Wood),
            ],
        },
        ["marmara"] = new()
        {
            Open = new(-12f, 0.05f, -6.2f), Stage = new(-9f, 0.05f, -5.2f), Field = new(-26.6f, 0.05f, 0f),
            Cover = (new(15.4f, 0.05f, 1.7f), new(15.4f, 0.05f, -1.9f), new(15.4f, 0.05f, -5f)),
            Step = (new(-27f, 0.05f, -3f), -Mathf.Pi / 2f),
            Street = (new(30.4f, 3.05f, -11.1f), new(26.1f, 3.05f, 30.6f)),
            Covers =
            [
                ("sandık", -0.1f, -22.6f, 1f, 0f), ("sandık", 3.4f, -4.8f, 1f, 0f), ("sandık", 9.2f, -1.8f, 1f, 0f), ("sandık", 15.2f, 0.5f, 1f, 0f),
                ("sandık", 3.1f, 32f, 1f, 1f), ("sandık", 10.8f, 26.8f, 1f, 1f), ("sandık", 16.4f, 16.8f, 1f, 1f),
            ],
            Grounds =
            [
                ("döşeme", -12f, 0f, -6.2f, Footing.Stone), ("kırmızı üs", 25.3f, 3f, -10.3f, Footing.Stone), ("rampa", 22.4f, 1.24f, 11.5f, Footing.Stone), ("A bölgesi", 5.8f, 1f, 24.4f, Footing.Stone),
                ("parapet", -13.32f, 3.2f, -4.45f, Footing.Wood), ("servis arabası", 15.25f, 1.2f, 0.5f, Footing.Wood), ("alçak set", -0.15f, 1.2f, -22.6f, Footing.Wood), ("bank", -15.4f, 2.54f, 0.9f, Footing.Wood),
                ("kasa", 9.2f, 1.2f, -1.75f, Footing.Metal), ("kasa", 3.1f, 2.2f, 32f, Footing.Metal), ("basamaklı yığın", 17.57f, 1.62f, 17.14f, Footing.Metal), ("yüksek kutular", 0.25f, 3.8f, 22.11f, Footing.Metal),
                ("otomobil", -29.3f, 1.5f, 0.1f, Footing.Metal), ("dağıtım aracı", -2.75f, 2.64f, -18.95f, Footing.Metal),
                ("ağaç saksısı", 3.4f, 1.2f, -4.8f, Footing.Sand), ("sahil çiçekliği", -13.2f, 0.45f, 32.2f, Footing.Sand),
            ],
        },
        ["toros"] = new()
        {
            Open = new(-11.2f, 0.05f, 13.2f), Stage = new(-8.2f, 0.05f, 13.2f), Field = new(31.9f, 0.05f, -21.2f),
            Cover = (new(7.6f, 1.05f, -5.85f), new(7.6f, 1.05f, -9.6f), new(7.6f, 1.05f, -14.4f)),
            Step = (new(44.8f, 0.05f, -18.5f), 0f),
            Street = (new(34.4f, 0.05f, -6.1f), new(-3.8f, 1.05f, -19.4f)),
            Covers =
            [
                ("batarya", 7.6f, -7.2f, 1f, 1f), ("batarya", -7.6f, -7.2f, 1f, 1f), ("kutu", 3.4f, -20.6f, 1f, 1f), ("kutu", -3.4f, -2.9f, 1f, 1f), ("peron oturağı", 30.2f, -2.8f, 1f, 0f), ("dönüş bataryası", -33.7f, -9.6f, 1f, 0f),
                ("batarya", 0f, 10.2f, 1f, 0f), ("çıkış bataryası", 44.2f, 24.3f, 1f, 1f), ("şarj babası", 25.6f, 9.6f, 1f, 0f), ("peron oturağı", -35.6f, 2.8f, 1f, 0f),
            ],
            Grounds =
            [
                ("B bölgesi", -11.2f, 0f, 13.2f, Footing.Stone), ("A bölgesi", 0f, 1f, -17.4f, Footing.Stone), ("kuzey peronu", 44.8f, 0.2f, -23f, Footing.Stone), ("kırmızı üs", 49.6f, 0f, -3.3f, Footing.Stone),
                ("kutu", 3.4f, 2.2f, -20.6f, Footing.Metal), ("A bataryası", 7.6f, 2.2f, -7.2f, Footing.Metal), ("B bataryası", 0f, 1.2f, 10.2f, Footing.Metal), ("şarj babası", 25.6f, 1.2f, 9.6f, Footing.Metal), ("peron dolabı", -21.6f, 2.2f, -7.6f, Footing.Metal),
                ("dış yol saksısı", 39.2f, 1.4f, -24.8f, Footing.Sand), ("B saksısı", -7.6f, 1.2f, 22.6f, Footing.Sand), ("çarşı çiçekliği", 5f, 0.26f, 8.95f, Footing.Sand),
                ("peron oturağı", 30.2f, 1.2f, -2.8f, Footing.Wood), ("peron oturağı", -35.6f, 1.2f, 2.8f, Footing.Wood),
            ],
        },
    };

    private static TestPlace Place => PlaceOf[Maps.Of(Maps.Default).Id];
    private static Vector3 Open => Place.Open;
    private static Vector3 Field => Place.Field;

    /// <summary>Ölçü ve resim noktaları: ad, göz, bakılan yer. İki üsten ve bölgelerden çıkar, her haritada kendiliğinden bulunur.</summary>
    private static (string Name, Vector3 Eye, Vector3 Look)[] Views(TownMap map)
    {
        Zone[] zones = map.CreateZones();
        Vector3 up = Vector3.Up * 1.65f, blue = map.SpawnsOf(Team.Blue)[0] + up, red = map.SpawnsOf(Team.Red)[0] + up, a = zones[0].Spots[0] + up, b = zones[^1].Spots[0] + up;
        return
        [
            ("mavi us", blue, a), ("kirmizi us", red, b), ("A bolgesi", a, zones[0].Center + Vector3.Up), ("B bolgesi", b, zones[^1].Center + Vector3.Up),
            ("uzun yol", Field + up, Field + new Vector3(0f, 1.6f, 15f)), ("serit", Open + up, Open + new Vector3(20f, 1.6f, 0f)),
        ];
    }
}
