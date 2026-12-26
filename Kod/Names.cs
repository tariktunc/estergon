namespace KasabaCephesi;

/// <summary>
/// Oyundaki bütün özel adlar; iki dilde de aynıdır. Eski Türk tarihinden, ama bugün de herkesin bildiği adlar seçilir.
/// Dosya, depo ve sayfa adları da oyunun adını taşır: burası tek başına yetmez.
/// </summary>
public static class Names
{
    /// <summary>Tuna kıyısındaki Osmanlı kalesi. Alındı, kaybedildi, geri alındı; türküsü hâlâ söylenir.</summary>
    public const string Game = "ESTERGON", Motto = "AL. TUT. GERİ AL.";

    /// <summary>Göktürk kağanlığının kutlu yurdu.</summary>
    public const string Map = "ÖTÜKEN";

    /// <summary>A, B, C: Orta Asya'nın iki ırmağı ve sıradağları.</summary>
    public static readonly string[] Zones = ["ORHUN", "ALTAY", "SELENGE"];

    /// <summary>Gök: mavi. Kızıl: kırmızı.</summary>
    public const string Blue = "GÖK", Red = "KIZIL";

    /// <summary>Kurt, pars ve doğan.</summary>
    public const string Carbine = "BOZKURT", Smg = "PARS", Sniper = "DOĞAN";

    /// <summary>Kağanlar, beyler, bilgeler ve yaygın Türk adları.</summary>
    public static readonly string[] Bots =
    [
        "Bumin", "İstemi", "Bilge", "Kültigin", "Tonyukuk", "Kürşad", "Mete", "Attila",
        "Tuğrul", "Çağrı", "Ertuğrul", "Oğuz", "Batu", "Baybars", "Timur", "Sungur",
    ];
}
