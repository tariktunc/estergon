using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace KasabaCephesi;

public enum Language { Gokturk, Turkish }

/// <summary>
/// Oyuncunun gördüğü bütün yazılar. Kodda bugünkü Türkçesi yazılır, öz Türkçe kipte buradaki karşılığı görünür.
/// Yeni bir yazı eklerken karşılığını da buraya ekle; unutulursa testler hata verir. Özel adlar Names.cs'tedir.
/// </summary>
public static class Words
{
    /// <summary>Dil ayarının satırı iki dilde de aynıdır.</summary>
    public const string Title = "DİL";
    public static readonly string[] Languages = ["ÖZ TÜRKÇE", "TÜRKÇE"];

    private static readonly HashSet<string> _missing = [];

    /// <summary>Yazının seçili dildeki hâli; {0}, {1} yerine verilen değerler geçer.</summary>
    public static string Of(string turkish, params object[] values)
    {
        if (!All.TryGetValue(turkish, out string? old) && _missing.Add(turkish)) GD.PushError($"Sözlükte yok: \"{turkish}\"");
        string text = GameSettings.Language == Language.Turkish ? turkish : old ?? turkish;
        return values.Length == 0 ? text : string.Format(text, values);
    }

    public static string[] Each(string[] turkish) => Array.ConvertAll(turkish, t => Of(t));

    /// <summary>
    /// Hata iletisi. Öz Türkçe kipte ilk satır kısa başlık, ikincisi bugünkü Türkçe açıklamadır;
    /// oyuncu sorunu çözebilsin. Karşı bilgisayardan gelen tanınmayan ileti olduğu gibi kalır.
    /// </summary>
    public static string Problem(string turkish, params object[] values)
    {
        string plain = values.Length == 0 ? turkish : string.Format(turkish, values);
        if (GameSettings.Language == Language.Turkish || !All.TryGetValue(turkish, out string? old)) return plain;
        object[] inside = [.. values.Select(v => v is string s && All.TryGetValue(s, out string? known) ? known : v)];
        return (inside.Length == 0 ? old : string.Format(old, inside)) + "\n" + plain;
    }

    /// <summary>Bugünkü Türkçe ve öz Türkçesi: Türkçe kökenli, eski havası olan ama herkesin anladığı sözcükler. Aynı kavram hep aynı sözcüktür: takım alay, bölge yurt, rakip düşman, oda otağ, maç savaş, puan sayı, silah pusat, mermi kurşun.</summary>
    public static readonly IReadOnlyDictionary<string, string> All = new Dictionary<string, string>
    {
        // Oyun türleri, silahlar, bot seviyeleri
        ["BÖLGE KAPMACA"] = "YURT KAPMACA",
        ["DEATHMATCH"] = "ER MEYDANI",
        ["TAKIM SAVAŞI"] = "ALAY SAVAŞI",
        ["Bölge tutan takım puan toplar"] = "Yurt tutan alay sayı toplar",
        ["Rakibi vuran takım puan toplar"] = "Düşmanı vuran alay sayı toplar",
        ["Takım yok, herkes tek başına"] = "Alay yok, her er tek başına",
        ["Karabina, dengeli"] = "Her uzaklıkta dengeli",
        ["Makineli, yakında güçlü"] = "Hızlı, yakında güçlü",
        ["Nişancı, uzakta tek atış"] = "Uzakta tek atış yeter",
        ["KOLAY"] = "KOLAY",
        ["ORTA"] = "ORTA",
        ["ZOR"] = "ÇETİN",
        ["Seni geç fark eder, çok ıskalar"] = "Seni geç görür, çok ıskalar",
        ["Dengeli rakip"] = "Sana denk",
        ["Hemen fark eder, az ıskalar"] = "Hemen görür, az ıskalar",

        // Yükleme, başlık, ana menü
        ["{0}  ·  2–16 ASKER"] = "{0}  ·  2–16 ER",
        ["İpucu: Eğilerek ya da durarak ateş edersen mermi daha az sapar."] = "Öğüt: Eğilerek ya da durarak atarsan kurşun daha az sapar.",
        ["BAŞLAMAK İÇİN BİR TUŞA BAS"] = "SAVAŞA GİRMEK İÇİN BİR TUŞA BAS",
        ["BOTLARA KARŞI"] = "BOTLARA KARŞI",
        ["Tek başına, hemen başla"] = "Tek başına, hemen başla",
        ["ODA KUR"] = "OTAĞ KUR",
        ["Arkadaşlarını kodla çağır"] = "Arkadaşlarını kodla çağır",
        ["ODAYA KATIL"] = "OTAĞA KATIL",
        ["Arkadaşının kodunu yaz"] = "Arkadaşının kodunu yaz",
        ["ANA MENÜ"] = "BAŞLANGIÇ",
        ["AYARLAR"] = "AYARLAR",
        ["ÇIKIŞ"] = "ÇIKIŞ",
        ["ADIN"] = "ADIN",
        ["Adın"] = "Adın",
        ["Oyuncu{0}"] = "Er{0}",
        ["GERİ"] = "GERİ",

        // Botlara karşı
        ["Oyunu ve rakiplerini seç, boş yerleri botlar doldurur."] = "Oyunu ve karşındakileri seç, boş yerleri botlar doldurur.",
        ["OYUN TÜRÜ"] = "OYUN TÜRÜ",
        ["KİŞİ SAYISI"] = "KİŞİ SAYISI",
        ["TAKIM BÜYÜKLÜĞÜ"] = "ALAY BÜYÜKLÜĞÜ",
        ["{0} KİŞİ"] = "{0} KİŞİ",
        ["BOT SEVİYESİ"] = "BOT GÜCÜ",
        ["SİLAHIN"] = "PUSATIN",
        ["OYNA"] = "OYNA",

        // Oda kurma ve katılma
        ["Odayı kuran bilgisayar maçı yönetir; oda kapanırsa maç biter."] = "Otağı kuran bilgisayar savaşı yönetir; otağ kapanırsa savaş biter.",
        ["Oda kuruluyor…"] = "Otağ kuruluyor…",
        ["İNTERNETTEN OYNA"] = "İNTERNETTEN OYNA",
        ["Sana bir oda kodu verilir. Arkadaşın başka şehirde de olsa kodu yazıp katılır; modem ayarı gerekmez."] = "Sana bir otağ kodu verilir. Arkadaşın çok uzakta da olsa kodu yazıp katılır; başka ayar gerekmez.",
        ["Epic bilgileri henüz girilmedi (epic.cfg). Doldurulunca bu seçenek çalışır."] = "Epic bilgileri daha girilmedi (epic.cfg). Doldurulunca bu seçenek açılır.",
        ["AYNI EV / AYNI AĞ"] = "AYNI EV / AYNI AĞ",
        ["Aynı modeme bağlı bilgisayarlar için. Kod yerine bu bilgisayarın adresi kullanılır."] = "Aynı evdeki bilgisayarlar için. Kod yerine otağın adresi yazılır.",
        ["Arkadaşının ekranındaki oda kodunu yaz."] = "Arkadaşının ekranındaki otağ kodunu yaz.",
        ["Aynı ağdaysanız kod yerine 192.168… ile başlayan adresi yaz."] = "Aynı evdeyseniz kod yerine 192.168… ile başlayan adresi yaz.",
        ["Odaya bağlanılıyor…"] = "Otağa giriliyor…",
        ["KATIL"] = "KATIL",

        // Oda
        ["ODA"] = "OTAĞ",
        ["ODA KODU"] = "OTAĞ KODU",
        ["ODA ADRESİ"] = "OTAĞ ADRESİ",
        ["KOPYALA"] = "KOPYALA",
        ["KOPYALANDI"] = "KOPYALANDI",
        ["BAŞLAT"] = "BAŞLAT",
        ["Oda sahibi başlatınca maç açılır"] = "Otağ beyi başlatınca savaş açılır",
        ["ODADAN ÇIK"] = "OTAĞDAN ÇIK",
        ["OYUNCULAR"] = "ERLER",
        ["{0} TAKIM"] = "{0} ALAY",
        ["KURUCU"] = "OTAĞ BEYİ",
        ["+ {0} bot"] = "+ {0} bot",
        ["{0} boş yer"] = "{0} boş yer",
        ["BOŞ YERLER"] = "BOŞ YERLER",
        ["BOTLAR DOLDURSUN"] = "BOTLAR DOLDURSUN",
        ["BOŞ KALSIN"] = "BOŞ KALSIN",
        ["TAKIM DEĞİŞTİR"] = "ALAY DEĞİŞTİR",

        // Ayarlar ve duraklatma
        ["TUŞLAR"] = "TUŞLAR",
        ["Hareket"] = "Yürü",
        ["Koş"] = "Koş",
        ["Eğil"] = "Eğil",
        ["BOŞLUK"] = "BOŞLUK",
        ["Zıpla"] = "Sıçra",
        ["SOL TIK"] = "SOL TIK",
        ["Ateş"] = "Atış",
        ["SAĞ TIK"] = "SAĞ TIK",
        ["Nişan"] = "Nişan",
        ["Şarjör"] = "Doldur",
        ["Silah seç"] = "Pusat seç",
        ["Skor tablosu"] = "Sayı durumu",
        ["Menü"] = "Seçenekler",
        ["FARE HASSASİYETİ"] = "FARE DUYARLILIĞI",
        ["GÖRÜŞ AÇISI"] = "GÖRÜŞ AÇISI",
        ["SES"] = "SES",
        ["GÖRÜNTÜ"] = "GÖRÜNTÜ",
        ["DÜŞÜK"] = "DÜŞÜK",
        ["YÜKSEK"] = "YÜKSEK",
        ["MENÜ"] = "SEÇENEKLER",
        ["DURAKLATILDI"] = "SAVAŞ DURDU",
        ["Maç sürüyor  ·  Oda: {0}"] = "Savaş sürüyor  ·  Otağ: {0}",
        ["Maç sürüyor, askerin savunmasız"] = "Savaş sürüyor, korumasızsın",
        ["DEVAM ET"] = "SÜRDÜR",
        ["ANA MENÜYE DÖN"] = "BAŞLANGICA DÖN",

        // Maç sonu
        ["ZAFER"] = "UTKU",
        ["YENİLGİ"] = "YENİLGİ",
        ["BERABERE"] = "DENK BİTTİ",
        ["{0}. OLDUN"] = "{0}. OLDUN",
        ["KAZANAN: {0}"] = "KAZANAN: {0}",
        ["En iyiler eşit kaldı"] = "Yiğitler başa baş kaldı",
        ["MAÇIN EN İYİSİ"] = "SAVAŞIN YİĞİDİ",
        ["{0} bölge"] = "{0} yurt",
        ["{0} öldürme"] = "{0} öldürme",
        ["SENİN MAÇIN"] = "SENİN SAVAŞIN",
        ["Bölge"] = "Yurt",
        ["Öldürme"] = "Öldürme",
        ["Ölüm"] = "Ölüm",
        ["Oran"] = "Oran",
        ["EN İYİLER"] = "YİĞİTLER",
        ["PUAN"] = "SAYI",
        ["YENİ MAÇ"] = "YENİ SAVAŞ",
        ["ODAYA DÖN"] = "OTAĞA DÖN",
        ["ODAYI KAPAT"] = "OTAĞI KAPAT",
        ["Oda sahibi yeni maçı başlatacak"] = "Otağ beyi yeni savaşı başlatacak",

        // Maç içi göstergeler
        ["HEDEF {0}"] = "{0} SAYI GEREK",
        ["HEDEF {0} PUAN"] = "{0} SAYI GEREK",
        ["HEDEF {0} ÖLDÜRME"] = "{0} ÖLDÜRME GEREK",
        ["Bölgeleri ele geçir, {0} puana ulaş"] = "Yurtları ele geçir, {0} sayıya ulaş",
        ["Herkes rakibin! Hedef {0} öldürme"] = "Önüne çıkan düşmandır! {0} öldürme gerek",
        ["{0} skora ilk ulaşan takım kazanır"] = "{0} sayıya ilk ulaşan alay kazanır",
        ["SEN"] = "SEN",
        ["SONRAKİ DOĞUŞTA: {0}"] = "DİRİLİNCE: {0}",
        ["ODA  {0}"] = "OTAĞ  {0}",
        ["GECİKME  {0} ms"] = "GECİKME  {0} ms",
        ["ŞARJÖR DEĞİŞTİR"] = "KURŞUN DOLDUR",
        ["SON MERMİLER"] = "SON KURŞUNLAR",
        ["MERMİ BİTTİ"] = "KURŞUN BİTTİ",
        ["MAÇ BAŞLIYOR"] = "SAVAŞ BAŞLIYOR",
        ["Yeniden doğuş: {0}"] = "Diriliş: {0}",
        ["Birazdan doğacaksın"] = "Birazdan dirileceksin",
        ["HAZIRLAN"] = "HAZIRLAN",
        ["DÜŞTÜN"] = "DÜŞTÜN",
        ["VURULDUN"] = "VURULDUN",
        ["{0} seni vurdu"] = "{0} seni vurdu",
        ["{0} seni kafadan vurdu"] = "{0} seni başından vurdu",
        ["düştü"] = "düştü",
        ["CAN"] = "SAĞLIK",
        ["CAN DÜŞÜK"] = "SAĞLIK AZ",
        ["ŞARJÖR DEĞİŞİYOR"] = "DOLDURULUYOR",
        ["SKOR TABLOSU"] = "SAYI DURUMU",
        ["OYUNCU"] = "ER",
        ["BÖLGE"] = "YURT",
        ["ÖLDÜRME"] = "ÖLDÜRME",
        ["ÖLÜM"] = "ÖLÜM",

        // Bölgeler
        ["ÇEKİŞME"] = "ÇEKİŞME",
        ["RAKİP İÇERİDE"] = "DÜŞMAN İÇERİDE",
        ["RAKİP BÖLGESİ"] = "DÜŞMAN YURDU",
        ["BAYRAK İNİYOR"] = "BAYRAK İNİYOR",
        ["{0} BÖLGESİ KORUNUYOR"] = "{0} YURDU KORUNUYOR",
        ["{0} BÖLGESİ ALINIYOR"] = "{0} YURDU ALINIYOR",
        ["{0} BÖLGESİ ALINDI"] = "{0} YURDU ALINDI",
        ["RAKİP {0} BÖLGESİNİ ALDI"] = "DÜŞMAN {0} YURDUNU ALDI",
        ["{0} BÖLGESİ TARAFSIZ KALDI"] = "{0} YURDU BOŞ KALDI",
        ["{0} BÖLGESİ KAYBEDİLDİ"] = "{0} YURDU ELDEN GİTTİ",

        // Hata başlıkları (altlarında bugünkü Türkçesi de görünür)
        ["Zaten bir işlem sürüyor."] = "Önceki iş bitmedi",
        ["Oda kurulamadı"] = "Otağ kurulamadı",
        ["Oda kurulurken beklenmeyen bir sorun oldu."] = "Otağ kurulamadı",
        ["Önce oda kodunu yaz."] = "Önce otağ kodunu yaz",
        ["Oda kodu 6 harf ve rakamdan oluşur."] = "Otağ kodu eksik ya da yanlış",
        ["Oda aranamadı"] = "Otağ aranamadı",
        ["Bu kodla açık bir oda bulunamadı. Kodu ve odanın açık olduğunu denetleyin."] = "Bu kodla açık otağ yok",
        ["Odaya bağlanılamadı"] = "Otağa girilemedi",
        ["Bu adreste açık bir oda bulunamadı."] = "Bu adreste açık otağ yok",
        ["Bağlanırken beklenmeyen bir sorun oldu."] = "Otağa girilemedi",
        ["Oda sahibi odayı kapattı."] = "Otağ beyi otağı kapattı",
        ["Odayla bağlantı koptu."] = "Otağla bağ koptu",
        ["{0}: internet bağlantısı yok ya da karşı taraf yanıt vermedi."] = "{0}: bağlantı yok",
        ["{0}: Epic bilgileri yanlış (epic.cfg)."] = "{0}: Epic bilgileri yanlış",
        ["{0}: Epic istemcisinin Lobbies ve P2P izni yok."] = "{0}: Epic izin vermedi",
        ["{0}: oda dolu."] = "{0}: otağ dolu",
        ["{0}: oda bulunamadı."] = "{0}: otağ bulunamadı",
        ["{0} ({1})."] = "{0} ({1})",
        ["Oyun sürümleri farklı. İki taraf da oyunu kapatıp açsın, yeni sürüm kendiliğinden iner."] = "Oyun sürümleri farklı",
        ["Oda dolu."] = "Otağ dolu",
        ["Oda yanıt vermedi. İki taraf da oyunu kapatıp açsın, yeni sürüm varsa kendiliğinden iner."] = "Otağ yanıt vermedi",
        ["İnternetten oynamak için Epic bilgileri henüz girilmemiş (epic.cfg)."] = "Epic bilgileri daha girilmedi",
        ["Epic bağlantısı kurulamadı ({0}). epic.cfg içindeki bilgileri düzeltip oyunu yeniden açın."] = "Epic bağlantısı kurulamadı",
        ["Epic'e ulaşılamadı. İnternet bağlantınızı denetleyin."] = "Epic'e ulaşılamadı",
        ["Epic girişi yapılamadı ({0}). epic.cfg içindeki bilgileri düzeltip oyunu yeniden açın."] = "Epic girişi yapılamadı",
        ["SÜRÜM {0}"] = "SÜRÜM {0}",
        ["Oyun dosyası eksik ya da bozuk: {0}. Oyunu yeniden indirin; zip'ten çıkan dosyaları birbirinden ayırmayın."] = "Oyun dosyası eksik",

        // Güncelleme
        ["YENİ SÜRÜM ÇIKTI"] = "YENİ SÜRÜM ÇIKTI",
        ["Sürüm {0}  ·  sendeki {1}"] = "Sürüm {0}  ·  sendeki {1}",
        ["Oynamayı sürdürmek için oyunu güncelle."] = "Oynamayı sürdürmek için oyunu yenile.",
        ["GÜNCELLE"] = "YENİLE",
        ["OYUNDAN ÇIK"] = "OYUNDAN ÇIK",
        ["GÜNCELLENİYOR"] = "YENİLENİYOR",
        ["Dosyalar denetleniyor…"] = "Dosyalara bakılıyor…",
        ["{0} / {1} MB  ·  {2} MB/sn"] = "{0} / {1} MB  ·  {2} MB/sn",
        ["Dosyalar yerine konuyor, oyun yeniden açılacak…"] = "Dosyalar yerine konuyor, oyun yeniden açılacak…",
        ["Oyunun öteki penceresi açık. Onu kapatınca güncelleme sürer."] = "Oyunun öteki penceresi açık. Onu kapatınca yenileme sürer.",
        ["GÜNCELLENEMEDİ"] = "YENİLENEMEDİ",
        ["YENİDEN DENE"] = "YENİDEN DENE",
        ["BU SÜRÜMLE OYNA"] = "BU SÜRÜMLE OYNA",
        ["İNDİRME SAYFASI"] = "İNDİRME SAYFASI",
        ["Yeni sürüm çıktı, maç bitince güncellenecek."] = "Yeni sürüm çıktı, savaş bitince yenilenecek.",
        ["Yeni sürüm çıktı, oyunu yeniden açınca güncellenecek."] = "Yeni sürüm çıktı, oyunu yeniden açınca yenilenecek.",
        ["Yeni sürüme bakılamadı, oyun eldeki sürümle açıldı."] = "Yeni sürüme bakılamadı, oyun eldeki sürümle açıldı.",
        ["Güncelleme indirilemedi. İnternetini denetle; inen bölüm kaybolmaz, kaldığı yerden sürer."] = "Yenileme indirilemedi",
        ["İndirilen dosya bozuk çıktı, kullanılmadı. Biraz sonra yeniden dene."] = "İndirilen dosya bozuk çıktı",
        ["Güncelleme dosyaları yazılamadı. Diskte yeterli yer olduğunu denetle."] = "Dosyalar yazılamadı",
        ["Oyun klasörüne yazılamıyor. Yeni sürümü indirme sayfasından al ya da oyunu Belgeler gibi bir klasöre taşı."] = "Klasöre yazma izni yok",
        ["Oyun klasörüne yazılamıyor. Oyunu Uygulamalar klasörüne taşı ya da yeni sürümü indirme sayfasından al."] = "Klasöre yazma izni yok",
        ["macOS oyunun değiştirilmesine izin vermedi, eski sürüm korundu. Yeni sürümü indirme sayfasından al."] = "macOS izin vermedi",
        ["Güncelleme yerine konamadı, eski sürüm korundu. Bir virüs programı dosyaları tutuyor olabilir."] = "Yenileme yerine konamadı",
        ["Güncelleme yapılamadı, eski sürüm korundu."] = "Yenileme yapılamadı",
    };
}
