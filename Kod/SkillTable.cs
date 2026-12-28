using System.Collections.Generic;

namespace Estergon;

/// <summary>Yeteneğin tuşu: E, R ve güçlü olan T. Sırası ağdaki sayıdır.</summary>
public enum SkillSlot : byte { One, Two, Power }

/// <summary>Bütün yetenekler. Sırası ağdaki sayıdır: yenisi sona eklenir.</summary>
public enum SkillKind : byte
{
    None, Sargi, Duduk, Semaver, DortGoz, Cingirak, TanVakti, Yanki, Kulak, Gumburtu, OmuzZirhi, Kopuk, Kale,
    Keski, Savurma, TamGuc, Sekis, SessizAyak, Kanat, Onarim, Kizisma, Harlama,
}

/// <summary>Karakter yeteneklerinin tek anahtarı ve ona bağlı tuşlar.</summary>
public static class Skills
{
    /// <summary>Kapalıyken oyun yeteneksiz hâliyle birebir aynıdır: E alır, R doldurur, bütün etkenler 1,00'dir. Yayına açılırken yalnız bu satır değişir (ve Net.Version bir artar).</summary>
    public static bool On { get; private set; } = false;

    /// <summary>Denemeler: anahtarı çevirir, tuşları yeniden dağıtır. Maç kurulmadan önce çağrılır.</summary>
    public static void Turn(bool on)
    {
        On = on;
        GameSettings.RegisterInput();
    }

    /// <summary>Tuşların ekranda yazan adları.</summary>
    public const string OneKey = "E", TwoKey = "R", PowerKey = "T";
    public static string TakeKey => On ? "F" : "E";
    public static string ReloadKey => On ? "V" : "R";
    public static string KeyOf(SkillSlot slot) => slot switch { SkillSlot.One => OneKey, SkillSlot.Two => TwoKey, _ => PowerKey };
}

/// <summary>Bir yetenek: adı, karttaki cümlesi, süresi, beklemesi (sn, etki bitince başlar) ve başlarken duyulduğu uzaklık (m).</summary>
/// <param name="Counter">T'lerde: yakındaki düşman bunu açınca ekrana gelen karşılık ipucu.</param>
public sealed record SkillSpec(SkillKind Kind, string Name, string Text, float Time, float Rest, float Heard, string Counter = "");

/// <summary>Bir karakterin yetenek takımı: kalıcı etkenleri, üç yeteneği ve hikâyesi.</summary>
/// <param name="Speed">Hızının çarpanı.</param>
/// <param name="Taken">Aldığı hasarın çarpanı.</param>
/// <param name="Dealt">Silahının verdiği hasarın çarpanı.</param>
public sealed record Kit(CharacterKind Who, float Speed, float Taken, float Dealt, SkillSpec[] Skills, string Short, string Story)
{
    public SkillSpec? this[SkillSlot slot] => (int)slot < Skills.Length ? Skills[(int)slot] : null;
    public bool Empty => Skills.Length == 0;
}

/// <summary>Yeteneklerin bütün sayıları ve yazıları. Denge yalnız buradan ayarlanır: önce bekleme, sonra süre, sonra miktar; kalıcı etkenler en son.</summary>
public static class SkillTable
{
    // ---------------------------------------------------------------- Oyun sahibinin kararları: her biri tek sabit

    /// <summary>Tokat her kalkanı geçer.</summary>
    public const bool SlapPierces = true;
    /// <summary>Işın keskisi kalkansız rakibi tek vuruşta düşürür; false ise CutterWeakDamage ve CutterWeakRest geçerlidir.</summary>
    public const bool CutterKills = true;
    public const float CutterWeakDamage = 55f, CutterWeakRest = 0.40f;
    /// <summary>Saldıranın doğuş koruması biter.</summary>
    public const bool AttackEndsProtection = true;

    // ---------------------------------------------------------------- Ortak kurallar

    /// <summary>T yükü: dolu hâli ve kaynakları (saniye başına, düşürme, yardım, bölge alma).</summary>
    public const float Full = 100f, PerSecond = 0.7f, PerKill = 10f, PerAssist = 6f, PerZone = 12f;
    /// <summary>T'nin hazırlığı (sn); yük bunun sonunda harcanır.</summary>
    public const float Windup = 0.8f;
    /// <summary>T'nin sesi bu kadar uzağa gider (m).</summary>
    public const float PowerHeard = 65f;
    /// <summary>Silah etkeni ile kurban etkeninin çarpımı bu aralıkta kalır.</summary>
    public const float LeastFactor = 0.92f, MostFactor = 1.20f;
    /// <summary>Hız tavanı (m/sn): yerde, sekerken ve yavaşlatılınca.</summary>
    public const float TopSpeed = 9.4f, TopHop = 10.2f, SlowSpeed = 3.4f;
    /// <summary>Önden savurmanın tuttuğu yay: bakışın iki yanında bu kadar derece.</summary>
    public const float ParryArc = 55f;
    /// <summary>Konuğun beklemesi oda sahibininkinden bu kadar erken bitmiş görünebilir (sn).</summary>
    public const float Slack = 0.25f;
    /// <summary>Yetenek yerinin altında en çok bu kadar aşağıda zemin aranır (m).</summary>
    public const float GroundDepth = 14f;
    /// <summary>Çıngırak ve köpük, düşman doğuş noktasına bundan yakın konamaz (m).</summary>
    public const float SpawnGap = 12f;
    /// <summary>Takımlı türde, bu kadar yakınında rakip olan doğuş noktası seçilmez (m).</summary>
    public const float SpawnCalm = 20f;
    /// <summary>Düşmanın T'si bu kadar yakındayken ilk CounterTimes kez karşılık ipucu çıkar (m).</summary>
    public const float CounterRange = 25f;
    public const int CounterTimes = 3;

    // ---------------------------------------------------------------- Yeteneklerin sayıları

    public static class Sargi { public const float Self = 25f, Friend = 20f, Reach = 5f, Lowered = 0.6f; }
    public static class Duduk { public const float Reach = 10f, Speed = 1.12f, FriendRest = 12f; }
    public static class Semaver { public const float Reach = 6f, PerSecond = 20f, Hurt = 0.75f, Health = 150f, BlastBreaks = 4f; }
    public static class DortGoz { public const float Delay = 0.4f, Reach = 28f, Angle = 70f, Shown = 2f, TeamRest = 8f; }
    public static class Cingirak { public const float Reach = 6f, Shown = 2f, Tick = 8f, Ring = 40f; }
    public static class TanVakti { public const float Reach = 45f, Every = 2.5f, Shown = 1.5f; public const int Waves = 3; }
    public static class Yanki { public const float Reach = 15f; }
    public static class Kulak { public const float Reach = 20f, Speed = 5.6f; }
    public static class Gumburtu { public const float Reach = 14f, Slow = 3f; }
    public static class OmuzZirhi { public const float Shield = 20f, NoFire = 0.4f; }
    public static class Kopuk { public const float Reach = 16f, Radius = 3.5f, Height = 1.3f; }
    public static class Kale { public const float Self = 40f, Friend = 15f, Reach = 8f, FriendRest = 20f; }
    public static class Keski { public const float Draw = 0.6f, Damage = 110f, Reach = 2.5f, Every = 0.55f, Speed = 9.4f, Grace = 0.4f; }
    public static class Savurma { public const float Gun = 0.4f, Cutter = 0.6f, Speed = 4.6f, After = 0.2f; }
    public static class TamGuc { public const float Damage = 150f, Reach = 2.9f, Every = 0.55f, Speed = 9.4f, Parry = 0.6f; }
    /// <summary>Fırlama: süresi, yerde ve havada yolu; saldırı kilitleri fırlamanın başından sayılır.</summary>
    public static class Sekis { public const float Dash = 0.25f, Ground = 5f, Air = 3f, ShotLock = 0.30f, BombLock = 0.45f, BladeLock = 1.0f, Floor = 4f; }
    public static class SessizAyak { public const float BladeAfter = 0.5f; }
    public static class Kanat { public const float Gap = 1f; public const int Dashes = 3; }
    public static class Onarim { public const float Heal = 35f; }
    public static class Kizisma { public const float Damage = 1.15f, Speed = 1.08f; }
    public static class Harlama { public const float PerEmber = 2f, Shield = 20f, PerKill = 40f; }
    /// <summary>ALPAGUT'un koru: başta, en çok ve ölünce kalan sayısı; hiç yokken birinin gelme süresi ve iki kullanımın arası (sn).</summary>
    public static class Kor { public const int Start = 1, Most = 3, AfterDeath = 1; public const float Return = 25f, Gap = 6f; }

    // ---------------------------------------------------------------- Yazılar

    public const string Look = "Her karakterin üç yeteneği var", LookLater = "Yeni karakterin sonraki doğuşta gelir", StoryButton = "HİKÂYESİ";
    /// <summary>Yükleme ekranında ve menüde dönen satır.</summary>
    public const string Legend = "Yedi Gece'de yirmi altı kişiyi kurtaranlar her yıl talimde buluşur. Düşen kalkar, yine dener.";
    /// <summary>İlk hayatın ipucu ve kurbana yazılanlar.</summary>
    public const string FirstLife = "E ve R yeteneklerin. T doldukça açılır.", Seen = "GÖRÜLDÜN", Slowed = "YAVAŞLADIN", Muted = "YETENEĞİN SUSTU";

    /// <summary>Yeteneği olmayan asker: anahtar kapalıyken herkes, açıkken modeli kapalı karakterler.</summary>
    public static readonly Kit Plain = new(CharacterKind.Ceri, 1f, 1f, 1f, [], "", "");

    public static readonly IReadOnlyList<Kit> Kits =
    [
        new(CharacterKind.Ceri, 1f, 1f, 1f,
        [
            new(SkillKind.Sargi, Names.Sargi, "Yaranı sararsın, yakındaki arkadaşın da iyileşir.", 2f, 20f, 20f),
            new(SkillKind.Duduk, Names.Duduk, "Çevrendekilerle birlikte kısa süre hızlanırsın.", 4f, 26f, 45f),
            new(SkillKind.Semaver, Names.Semaver, "Semaverin yanında sen de arkadaşların da iyileşirsiniz.", 10f, 0f, PowerHeard, "Semaveri vur, kırılsın."),
        ],
            "Karanlıkta çay taşıyan çocuk, şimdi ekibin en çok çağrılanı.",
            "Ekibin en yenisi, yirmi iki yaşında. Yedi Gece'de on altısındaydı; karanlıkta bekleyenlere çay taşıdı, yolunu şaşıranları annesinin eski düdüğüyle topladı. Yara sarmayı Tunga'dan öğrendi, ilk sargıyı da kendi parmağına sardı. Nermin Usta'nın yamalı semaveri artık ona emanet; tütmeye başladı mı herkes başına gelir, dargınlar bile. Onu acemi sananlar çok. Oysa ekipte adı en çok çağrılan odur, üstelik yalnız çay için değil. Cebinde hep fazladan bir sargı taşır."),
        new(CharacterKind.Tolga, 0.97f, 1f, 1f,
        [
            new(SkillKind.DortGoz, Names.DortGoz, "Duvar ardında koşan ya da ateş eden rakibi takımına gösterir.", DortGoz.Delay, 24f, 40f),
            new(SkillKind.Cingirak, Names.Cingirak, "Yere bıraktığın çıngırak, gürültüyle yaklaşan rakibi gösterir.", 30f, 28f, 20f),
            new(SkillKind.TanVakti, Names.TanVakti, "Üç dalga, koşan ya da ateş eden rakibi takımına gösterir.", 5f, 0f, PowerHeard, "Dur ya da sessiz yürü, dalga seni göstermez."),
        ],
            "Karanlığa bakmayı bir elektrik direğinin tepesinde öğrendi.",
            "Elektrik hattı ustasıydı. Yedi Gece'de bütün şehir kararınca direğin tepesinde kaldı ve karanlığa bakmayı orada öğrendi. Dört gözlü başlığını eski kameralardan kendi yaptı. Tünelin havalandırmasından el sallayan çocuğu ilk o gördü; kapı oynarsa duyulsun diye koluna küçük bir çıngırak astı. Sekizinci sabah ışıkları yakan da oydu. O sabaha tan vakti der. Çayı şekersiz içer, sebebini soranı uzun uzun süzer. Evinde hâlâ bir fener açık uyur."),
        new(CharacterKind.Yaman, 1f, 1f, 1f,
        [
            new(SkillKind.Yanki, Names.Yanki, "Olmadığın yerden ses gelir.", 5f, 22f, 20f),
            new(SkillKind.Kulak, Names.Kulak, "Gürültünün yerini görürsün, ateş edince biter.", 3f, 20f, 25f),
            new(SkillKind.Gumburtu, Names.Gumburtu, "Çevrendeki rakip yavaşlar, yetenek kullanamaz.", 0f, 0f, PowerHeard, "Davul başladı, duvar arkasına geç."),
        ],
            "Düğün davulcusuydu; tünelin kapısını kulağıyla buldu.",
            "Eskiden düğünlerde davul çalar, ses düzeni kurardı. Bir akşam sesi öyle açtı ki komşu köyün tavukları üç gün yumurtlamadı. Yedi Gece'de kulağını tünelin borusuna dayadı, içeriden gelen tıkırtıyı saydı ve doğru kapıyı o buldu. Bekleyenler sıkılmasın diye deliğe bir hoparlör indirip düğün havası çaldı. Davula vurunca yer titrer, konuşan susar. Yalnız Toygar'ı hiç duyamaz, buna da çok bozulur. Kulaklığını uyurken bile çıkarmaz."),
        new(CharacterKind.Tunga, 0.94f, 0.97f, 0.97f,
        [
            new(SkillKind.OmuzZirhi, Names.OmuzZirhi, "Kısa süre ek zırh taşırsın.", 5f, 20f, 25f),
            new(SkillKind.Kopuk, Names.Kopuk, "Köpüğe giren rakip koşamaz.", 7f, 26f, 30f),
            new(SkillKind.Kale, Names.Kale, "Kısa süre sana büyük, yakın arkadaşlarına küçük kalkan verir.", 8f, 0f, PowerHeard, "Kalkan bitene dek uzak dur."),
        ],
            "Otuz yıllık itfaiyeci; ağır kapıyı omzuyla tuttu.",
            "Otuz yıllık itfaiyeci. Yedi Gece'de tünelde bir pano tutuşunca içeri ilk giren, dışarı son çıkan oydu. Ateşi köpükle boğdu; köpük dize kadar çıktı, Toygar dışında herkes yürüyerek geçti. Ağır kapı kapanmaya başlayınca omzunu altına verdi, küçük Toygar'ı da sırtında taşıdı. Kapılardan yan geçer, sandalyelere temkinli oturur. Maskesini niye çıkarmadığını soranlara \"Çeri'nin çayını koklamamak için\" der. Çeri yine de bardağını doldurur, o da soğuyunca gizlice içer."),
        new(CharacterKind.Barlas, 1.05f, 1.04f, 1.04f,
        [
            new(SkillKind.Keski, Names.Keski, "Işın keskisini çeker, hızlanır, kalkansızı tek vuruşta düşürürsün.", 8f, 22f, 35f),
            new(SkillKind.Savurma, Names.Savurma, "Kıvılcım perdesi önden gelen mermiyi zayıflatır.", 1.2f, 16f, 30f),
            new(SkillKind.TamGuc, Names.TamGuc, "Işın uzar, önden gelen mermi zayıflar.", 9f, 0f, PowerHeard, "Uzak dur, yandan vur."),
        ],
            "Metal kesmek için yapıldı, şakaları yarım saniye geç anlar.",
            "Nermin Usta'nın ikinci robotu. Ağabeyi Alpagut'tan artan parçalarla yapıldı, bu yüzden hafif ve tez canlıdır. İşi metal kesmekti; kolundaki ışın çeliği tereyağı gibi böler. Yedi Gece'de tünelin kapısını o kesti, yağan kıvılcımları perde gibi savurup arkasındakileri korudu. Kapı direnince bütün gücünü verdi, içerisi gündüz gibi oldu. Sonra iki gün şarjda yattı. Şaka anlamaya çalışır; güleceği yeri hep yarım saniye geç bulur."),
        new(CharacterKind.Toygar, 1.03f, 1.04f, 1.04f,
        [
            new(SkillKind.Sekis, Names.Sekis, "Yürüdüğün yöne fırlarsın.", Sekis.Dash, 12f, 35f),
            new(SkillKind.SessizAyak, Names.SessizAyak, "Koşarken kısa süre duyulmazsın; bıçak ve tokat kullanamazsın.", 3f, 20f, 12f),
            new(SkillKind.Kanat, Names.Kanat, "Açınca T'ye her basışta fırlarsın, en çok üç kez.", 8f, 0f, PowerHeard, "Işık izinin sonuna nişan al."),
        ],
            "Tünelden sırtta çıktı, o gün bugündür yerinde durmaz.",
            "Adı bir tarla kuşunun adıdır. Yedi Gece'de on beşindeydi ve tünelde kalan yirmi altı kişiden biriydi. Dar havalandırmaya tırmandı, dışarıya el salladı; ötekiler içeridekilerin iyi olduğunu böyle anladı. Tunga onu sırtında çıkardı, ama o gün bugündür kimse onu taşıyamaz, çünkü yerinde durmaz. Belindeki iki küçük iticiyi Nermin Usta yaptı. Bir yere vardığında çoktan başka yere gitmiş olur. Resim çektirirken de hep bulanık çıkar."),
        new(CharacterKind.Alpagut, 1f, 1f, 1f,
        [
            new(SkillKind.Onarim, Names.Onarim, "Göğsündeki koru yakar, iyileşirsin; rakip düşürdükçe kor gelir.", 2.5f, 0f, 25f),
            new(SkillKind.Kizisma, Names.Kizisma, "Bir kor yakar, hızlanır ve sert vurursun.", 4f, 0f, 30f),
            new(SkillKind.Harlama, Names.Harlama, "Kızışır, rakip düşürdükçe iyileşirsin; baştaki kor süreyi uzatır.", 10f, 0f, PowerHeard, "Harlayanın karşısına tek başına çıkma."),
        ],
            "Eskimez, yalnız parça değiştirir.",
            "Nermin Usta'nın ilk robotu. Yedi Gece'de durmadan kar küreyip tünelin yolunu açtı; bozulan her parçasının yerine hurdadan yenisini taktı. Başı bir su pompasından, sol dizi bir çamaşır makinesinden kalmadır. Göğsünde küçük bir ocak yanar: iş gördükçe kızarır, durdukça söner. Kardeşi Barlas'la giysilerini her akşam kendi ütüler. \"Ben eskimem,\" der, \"yalnız parça değiştiririm.\" Dizi arada bir sıkmaya geçer, o zaman herkes saygıyla bekler."),
    ];

    /// <summary>Karakterin yetenekleri; anahtar kapalıysa ya da karakter kapalıysa boş takım.</summary>
    public static Kit Of(CharacterKind who)
    {
        if (Skills.On) foreach (Kit kit in Kits) if (kit.Who == who) return kit;
        return Plain;
    }

    private static readonly Dictionary<SkillKind, SkillSpec> ByKind = Index();

    private static Dictionary<SkillKind, SkillSpec> Index()
    {
        var all = new Dictionary<SkillKind, SkillSpec>();
        foreach (Kit kit in Kits) foreach (SkillSpec skill in kit.Skills) all[skill.Kind] = skill;
        return all;
    }

    /// <summary>Yeteneğin satırı; tanınmayan sayıda boş.</summary>
    public static SkillSpec? Of(SkillKind kind) => ByKind.GetValueOrDefault(kind);
}
