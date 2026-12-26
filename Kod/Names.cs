namespace KasabaCephesi;

/// <summary>
/// Oyundaki bütün özel adlar; iki dilde de aynıdır. Eski Türk tarihinden, ama bugün de herkesin bildiği adlar seçilir.
/// Oyunun adını değiştirmek için First ile Second, project.godot ve export_presets.cfg yeter.
/// </summary>
public static class Names
{
    /// <summary>Kök böri: gök kurt. Kurt başı, Göktürk sancağının simgesiydi.</summary>
    public const string First = "KÖK", Second = "BÖRİ", Game = First + " " + Second;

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
