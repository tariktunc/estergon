using Godot;

namespace Estergon;

/// <summary>Botun yetenek kararında bildikleri. Sees: hedef şu an görüş hattında. Unseen: hiçbir rakibi görmediği süre.</summary>
public readonly record struct BotSense(Match Match, Soldier Me, Soldier? Target, bool Sees, float Distance, float Unseen, Difficulty Level, Zone? Objective)
{
    /// <summary>Takımının bildiği, en çok age saniyelik ve reach metre içindeki en taze ipucu. Yeri kesin değildir.</summary>
    public Vector3? Clue(float reach, float age) => Match.Tactics.Freshest(Me, reach, age);

    /// <summary>Gözünden noktaya bakış açıları.</summary>
    public (float Yaw, float Pitch) Towards(Vector3 at)
    {
        Vector3 way = at - Me.EyePosition;
        return (Mathf.Atan2(-way.X, -way.Z), Mathf.Clamp(Mathf.Atan2(way.Y, new Vector2(way.X, way.Z).Length()), -1.5f, 1.5f));
    }
}

/// <summary>
/// Bir karakterin üç yeteneğinin davranışı. Her karakter kendi dosyasında bundan türer; burada olmayan ortak iş SkillState ve
/// SkillRules'tadır. Nesne tektir, durum tutmaz: her şey askerin Skill'indedir. İşlevler hem oda sahibinde hem kendi askerini önceden
/// gösteren konukta çağrılır; can, kalkan ve başka askere etki yalnız Match.Authority iken verilir.
/// </summary>
public abstract class SkillSet
{
    /// <summary>Yapımı bitti mi? Bitmemişse hücreleri görünmez, yük dolmaz, tuşları bir şey yapmaz; kalıcı etkenleri yine geçerlidir.</summary>
    public virtual bool Ready => false;
    /// <summary>E ve R kor yakar (ALPAGUT).</summary>
    public virtual bool Burns => false;
    /// <summary>T sürerken E ve R kilitlidir.</summary>
    public virtual bool PowerLocks => false;

    /// <summary>Ortak kurallar geçti; karakterin kendi şartı uymuyorsa neden.</summary>
    public virtual Refusal? CanStart(Soldier me, SkillSlot slot) => null;
    /// <summary>Etkinin süresi (sn); 0 ise bir anda olur.</summary>
    public virtual float Length(Soldier me, SkillSlot slot) => me.Skill.Kit[slot]?.Time ?? 0f;
    public virtual void Start(Soldier me, SkillSlot slot) { }
    public virtual void Tick(Soldier me, SkillSlot slot, float dt) { }
    /// <summary>cut: süresi dolmadan kesildi (ölüm, hasar, ret).</summary>
    public virtual void End(Soldier me, SkillSlot slot, bool cut) { }

    /// <summary>Etki sürerken aynı tuş yine basılır mı (KANAT)? Basılınca CanStart sorulur, Repeat çağrılır; başlangıç gösterisi yinelenmez.</summary>
    public virtual bool Repeats(SkillSlot slot) => false;
    public virtual void Repeat(Soldier me, SkillSlot slot) { }

    /// <summary>Süren etkinin hız çarpanı; kalıcı etken Kit'tedir.</summary>
    public virtual float Speed(Soldier me) => 1f;
    /// <summary>Süren etkinin yerdeki hız sınırı (m/sn); altındaki hıza dokunmaz.</summary>
    public virtual float Ceiling(Soldier me) => float.PositiveInfinity;
    /// <summary>Süren etkinin yerdeki hız tavanı (m/sn).</summary>
    public virtual float Cap(Soldier me) => SkillTable.TopSpeed;
    /// <summary>Yatay hızı kendisi belirliyorsa (fırlama) değiştirir ve true döner; hız tavanı uygulanmaz.</summary>
    public virtual bool MoveOverride(Soldier me, ref Vector3 horizontal, float dt) => false;
    /// <summary>Asker bu adımda yürütüldükten sonra. rise: adımdan önceki düşey hızı.</summary>
    public virtual void Moved(Soldier me, float rise) { }
    /// <summary>Süren etkinin alınan ve silahla verilen hasara çarpanı.</summary>
    public virtual float Taken(Soldier me) => 1f;
    public virtual float Dealt(Soldier me) => 1f;
    /// <summary>Önden gelen mermiden kalan pay; 1: savurma yok.</summary>
    public virtual float Parry(Soldier me) => 1f;

    /// <summary>Yeteneği yaparken silahın inik görüneceği süre (sn). Yalnız görünüştür; ateşi kesen ShotLock'tur.</summary>
    public virtual float Lowers(SkillSlot slot) => 0f;
    public virtual bool MayFire(Soldier me) => true;
    public virtual bool MayStab(Soldier me) => true;
    public virtual bool MayThrow(Soldier me) => true;
    /// <summary>Oda sahibinde: konuğun bildirdiği bu saldırı (boş: bomba) etkinin kuralına aykırı mı? Yolda geçen süre kadar pay bırakılmalı.</summary>
    public virtual bool Barred(Soldier me, WeaponKind? kind) => false;
    /// <summary>Adımı, sıçrayışı ve inişi duyulmaz. Her bilgisayarda sorulur: yalnız Skill.Active'e bakmalı.</summary>
    public virtual bool Quiet(Soldier me) => false;
    /// <summary>Durum baytındaki işaretler.</summary>
    public virtual bool Healing(Soldier me) => false;
    public virtual bool Dashing(Soldier me) => false;

    /// <summary>Gerçek can kaybından sonra.</summary>
    public virtual void Hurt(Soldier me) { }
    /// <summary>Kabul edilen atış, vuruş ya da bomba.</summary>
    public virtual void Attacked(Soldier me) { }
    /// <summary>Oda sahibinde: birini düşürdü.</summary>
    public virtual void Killed(Soldier me, Soldier victim) { }
    /// <summary>Silahıyla ateş etti; bıçak ve bomba sayılmaz (KULAK).</summary>
    public virtual void Fired(Soldier me) { }

    /// <summary>Bot bu yeteneği şimdi kullanmak ister mi? Sıklığı ve zar ortak kapıdadır (SkillBots.cs).</summary>
    public virtual bool BotWants(in BotSense bot, SkillSlot slot) => false;

    /// <summary>Bot bu yeteneği şimdi kullanıyor: gideceği ya da bakacağı yönü komuta yazar.</summary>
    public virtual void BotAim(in BotSense bot, SkillSlot slot, ref SoldierCommand cmd) { }

    private sealed class Nothing : SkillSet;

    public static readonly SkillSet None = new Nothing();
    private static readonly SkillSet Ceri = new SkillCeri(), Tolga = new SkillTolga(), Yaman = new SkillYaman(), Tunga = new SkillTunga(),
        Barlas = new SkillBarlas(), Toygar = new SkillToygar(), Alpagut = new SkillAlpagut();

    public static SkillSet Of(Kit kit) => kit.Empty ? None : kit.Who switch
    {
        CharacterKind.Ceri => Ceri,
        CharacterKind.Tolga => Tolga,
        CharacterKind.Yaman => Yaman,
        CharacterKind.Tunga => Tunga,
        CharacterKind.Barlas => Barlas,
        CharacterKind.Toygar => Toygar,
        CharacterKind.Alpagut => Alpagut,
        _ => None,
    };
}
