namespace Estergon;

/// <summary>
/// Oyundaki bütün özel adlar; iki dilde de aynıdır. Eski Türk tarihinden, ama bugün de herkesin bildiği adlar seçilir.
/// Dosya, depo ve sayfa adları da oyunun adını taşır: burası tek başına yetmez.
/// </summary>
public static class Names
{
    /// <summary>Tuna kıyısındaki Osmanlı kalesi. Alındı, kaybedildi, geri alındı; türküsü hâlâ söylenir.</summary>
    public const string Game = "ESTERGON", Motto = "AL. TUT. GERİ AL.";

    /// <summary>Orta Asya'nın uçsuz düzlüğü.</summary>
    public const string Bozkir = "BOZKIR";

    /// <summary>BOZKIR'ın iki bölgesi: İpek Yolu üstündeki iki eski Türk kenti.</summary>
    public static readonly string[] BozkirZones = ["TALAS", "TURFAN"];

    /// <summary>İki boğazın arasındaki iç deniz; bölgeleri o denizin iki adası.</summary>
    public const string Marmara = "MARMARA";
    public static readonly string[] MarmaraZones = ["AVŞA", "BURGAZ"];

    /// <summary>Gök: mavi. Kızıl: kırmızı.</summary>
    public const string Blue = "GÖK", Red = "KIZIL";

    /// <summary>Kurt, pars, doğan ve doğanın küçüğü atmaca. Bıçağın özel adı yoktur, karşılığı sözlüktedir.</summary>
    public const string Carbine = "BOZKURT", Smg = "PARS", Sniper = "DOĞAN", Pistol = "ATMACA";

    /// <summary>Selçuklu'nun kartalı ve aslanı; Fatih'in İstanbul önündeki büyük topu.</summary>
    public const string Rifle = "KARTAL", Shotgun = "ARSLAN", Lmg = "ŞAHİ";

    /// <summary>Kağanlar, beyler, bilgeler ve yaygın Türk adları.</summary>
    public static readonly string[] Bots =
    [
        "Bumin", "İstemi", "Bilge", "Kültigin", "Tonyukuk", "Kürşad", "Mete", "Attila",
        "Tuğrul", "Çağrı", "Ertuğrul", "Oğuz", "Batu", "Baybars", "Timur", "Sungur",
    ];
}
