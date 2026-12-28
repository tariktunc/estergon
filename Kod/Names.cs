namespace Estergon;

/// <summary>
/// Oyundaki bütün özel adlar; iki dilde de aynıdır. Eski Türk tarihinden, ama bugün de herkesin bildiği adlar seçilir.
/// Dosya, depo ve sayfa adları da oyunun adını taşır: burası tek başına yetmez.
/// </summary>
public static class Names
{
    /// <summary>Tuna kıyısındaki Osmanlı kalesi. Alındı, kaybedildi, geri alındı; türküsü hâlâ söylenir. Alt yazı Beckett'in sözüdür.</summary>
    public const string Game = "ESTERGON", Motto = "YİNE DENE. YİNE YENİL. DAHA İYİ YENİL.";

    /// <summary>Orta Asya'nın uçsuz düzlüğü.</summary>
    public const string Bozkir = "BOZKIR";

    /// <summary>BOZKIR'ın iki bölgesi: İpek Yolu üstündeki iki eski Türk kenti.</summary>
    public static readonly string[] BozkirZones = ["TALAS", "TURFAN"];

    /// <summary>İki boğazın arasındaki iç deniz; bölgeleri o denizin iki adası.</summary>
    public const string Marmara = "MARMARA";
    public static readonly string[] MarmaraZones = ["AVŞA", "BURGAZ"];

    /// <summary>Akdeniz'i bozkırdan ayıran sıradağ; bölgeleri o dağın ünlü geçidi ile ırmağı.</summary>
    public const string Toros = "TOROS";
    public static readonly string[] TorosZones = ["GÜLEK", "GÖKSU"];

    /// <summary>Gök: mavi. Kızıl: kırmızı.</summary>
    public const string Blue = "GÖK", Red = "KIZIL";

    /// <summary>Kurt, pars, doğan ve doğanın küçüğü atmaca. Bıçağın özel adı yoktur, karşılığı sözlüktedir.</summary>
    public const string Carbine = "BOZKURT", Smg = "PARS", Sniper = "DOĞAN", Pistol = "ATMACA";

    /// <summary>Selçuklu'nun kartalı ve aslanı; Fatih'in İstanbul önündeki büyük topu.</summary>
    public const string Rifle = "KARTAL", Shotgun = "ARSLAN", Lmg = "ŞAHİ";

    /// <summary>Tüfekler, avcılardan ve bozkırın kuşlarından: kaplan, şahin, baykuş, çakal, turna, vaşak ve doğanın hızlı akrabası laçin.</summary>
    public const string Kaplan = "KAPLAN", Sahin = "ŞAHİN", Baykus = "BAYKUŞ", Cakal = "ÇAKAL", Turna = "TURNA", Vasak = "VAŞAK", Lacin = "LAÇİN";

    /// <summary>Keskin nişancılar: gökten inen iki ad (Yıldırım, Bayezid'in de sanıdır) ve Osmanlı'nın iki atlı askeri.</summary>
    public const string Simsek = "ŞİMŞEK", Yildirim = "YILDIRIM", Akinci = "AKINCI", Sipahi = "SİPAHİ";

    /// <summary>Pompalılar, vuran üç alet: kale kapısını kıran koçbaşı, gürz ve topuz. Balyemez, Osmanlı'nın uzun menzilli kale topudur.</summary>
    public const string Kocbasi = "KOÇBAŞI", Gurz = "GÜRZ", Topuz = "TOPUZ", Balyemez = "BALYEMEZ";

    /// <summary>Yerli silahlar: Türk askeri, sel gibi yağan fırtına, üç vuran alet (şeşper, altı dilimli gürzdür), tazı, vaşağın bozkırdaki kulağı kara akrabası, beyaz doğan ve kerkenez.</summary>
    public const string Mehmetcik = "MEHMETÇİK", Tufan = "TUFAN", Tokmak = "TOKMAK", Balta = "BALTA", Sesper = "ŞEŞPER",
        Tazi = "TAZI", Karakulak = "KARAKULAK", Sahbaz = "ŞAHBAZ", Kerkenez = "KERKENEZ";

    /// <summary>Hafif makineliler: küçük, çabuk ve görünmeyenler; üçü rüzgâr (kasırga, poyraz, lodos).</summary>
    public const string Ari = "ARI", Cevik = "ÇEVİK", Golge = "GÖLGE", Kasirga = "KASIRGA", Poyraz = "POYRAZ", Lodos = "LODOS";

    /// <summary>
    /// Tabancalar: Osmanlı'nın büyük kuşatma topu balaban, çavuş, kuzgun, demir ve altı fişekli toplunun günlük adı;
    /// küçük kuşlar (serçe, kırlangıç), silahın eski adı pusat, sıçrayan çekirge ve çift taşınan ikizler.
    /// </summary>
    public const string Balaban = "BALABAN", Cavus = "ÇAVUŞ", Kuzgun = "KUZGUN", Demir = "DEMİR", Altipatlar = "ALTIPATLAR",
        Serce = "SERÇE", Pusat = "PUSAT", Kirlangic = "KIRLANGIÇ", Cekirge = "ÇEKİRGE", Ikizler = "İKİZLER";

    /// <summary>Karakterlerin yetenekleri, E, R ve T sırasıyla: ÇERİ, TOLGA, YAMAN, TUNGA, BARLAS, TOYGAR, ALPAGUT.</summary>
    public const string Sargi = "SARGI", Duduk = "DÜDÜK", Semaver = "SEMAVER", DortGoz = "DÖRT GÖZ", Cingirak = "ÇINGIRAK", TanVakti = "TAN VAKTİ",
        Yanki = "YANKI", Kulak = "KULAK", Gumburtu = "GÜMBÜRTÜ", OmuzZirhi = "OMUZ ZIRHI", Kopuk = "KÖPÜK", Kale = "KALE",
        Keski = "IŞIN KESKİSİ", Savurma = "SAVURMA", TamGuc = "TAM GÜÇ", Sekis = "SEKİŞ", SessizAyak = "SESSİZ AYAK", Kanat = "KANAT",
        Onarim = "ONARIM", Kizisma = "KIZIŞMA", Harlama = "HARLAMA";

    /// <summary>Kağanlar, beyler, bilgeler ve yaygın Türk adları.</summary>
    public static readonly string[] Bots =
    [
        "Bumin", "İstemi", "Bilge", "Kültigin", "Tonyukuk", "Kürşad", "Mete", "Attila",
        "Tuğrul", "Çağrı", "Ertuğrul", "Oğuz", "Batu", "Baybars", "Timur", "Sungur",
    ];
}
