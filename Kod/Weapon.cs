using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Silahlar. Sıra ağdaki sayıdır: yeni silah sona eklenir, araya girmez.</summary>
public enum WeaponKind : byte
{
    Carbine, Smg, Sniper, Pistol, Knife, Rifle, Shotgun, Lmg,
    Kaplan, Sahin, Baykus, Cakal, Turna, Vasak, Lacin, Simsek, Yildirim, Akinci, Sipahi, Kocbasi, Gurz, Topuz, Balyemez,
    Mehmetcik, Tufan, Tokmak, Balta, Sesper, Tazi, Karakulak, Sahbaz, Balaban, Cavus, Kuzgun, Demir, Altipatlar, Ari, Cevik, Golge,
    Kerkenez, Serce, Pusat, Kirlangic, Cekirge, Ikizler, Kasirga, Poyraz, Lodos,
    Cutter,
}

/// <summary>Silahın türü: seçme ekranındaki grubu ve botların onu nasıl kullandığı. Pistol'den öncekiler ana silahtır.</summary>
public enum GunClass : byte { Rifle, Sniper, Smg, Shotgun, Lmg, Pistol, Knife }

/// <summary>
/// Bir silahın bütün sayıları. Oynanış dengesi yalnızca Arsenal'daki tanımlardan ayarlanır
/// (bıçağınki Knife.cs'te, ışın keskisininki Cutter.cs'te, ağır silahlarınki HeavyGuns.cs'te, sonradan gelenlerinki Armory.cs ile SmallArms.cs'te).
/// </summary>
public sealed record WeaponSpec
{
    public required WeaponKind Kind { get; init; }
    public required GunClass Class { get; init; }
    public required string Name { get; init; }
    /// <summary>Türkiye'de üretilen bir silah: grubunun başında durur ve kartında işareti vardır.</summary>
    public bool Native { get; init; }
    /// <summary>Seçme ekranındaki kısa açıklama; bıçakta yoktur.</summary>
    public string Hint { get; init; } = "";
    /// <summary>Ekranda görünen ad: bıçağın özel adı olmadığı için seçili dile çevrilir.</summary>
    public string Title => Kind == WeaponKind.Knife ? Words.Of(Name) : Name;

    public required int MagazineSize { get; init; }
    public required int StartReserve { get; init; }
    /// <summary>İki mermi arasındaki süre (saniye).</summary>
    public required float FireInterval { get; init; }
    /// <summary>Yarı otomatikte tetik basılı kalınca iki atış arası; tek tek basınca sınır FireInterval'dır.</summary>
    public float HoldInterval { get; init; }
    public required float ReloadTime { get; init; }
    /// <summary>Fişek fişek doldurulan silahta bir fişeğin girme süresi (saniye); şarjörlüde 0.</summary>
    public float ShellTime { get; init; }
    /// <summary>İlk fişekten önceki açılış (saniye): tüfekte yan yatma, toplu tabancada topun açılıp kovanların dökülmesi. Kayıttaki süreyle aynıdır.</summary>
    public float ShellEntry { get; init; } = Weapon.ShellEntry;
    /// <summary>Bir atışta çıkan saçma sayısı; hasar tek saçmanındır.</summary>
    public int Pellets { get; init; } = 1;
    /// <summary>Saçma deseninin genişliği (1: Blast.Pattern'deki açılar).</summary>
    public float Spray { get; init; } = 1f;
    /// <summary>Ele alınca ateş edilemeyen süre.</summary>
    public float DrawTime { get; init; } = Weapon.SwapTime;
    /// <summary>Yakın dövüş silahı: mermisi, şarjörü ve nişanı yoktur.</summary>
    public bool Melee { get; init; }
    /// <summary>Ana silah yuvasında taşınır, ölünce yere düşer.</summary>
    public bool Main => Class < GunClass.Pistol;
    /// <summary>Taşındığı yuva.</summary>
    public HeldSlot Slot => Class switch { GunClass.Pistol => HeldSlot.Pistol, GunClass.Knife => HeldSlot.Knife, _ => HeldSlot.Main };

    public required float NearDamage { get; init; }
    public required float FarDamage { get; init; }
    public required float FalloffStart { get; init; }
    public required float FalloffEnd { get; init; }
    public required float HeadMultiplier { get; init; }
    /// <summary>Bacağa gelen merminin hasar çarpanı.</summary>
    public float LegMultiplier { get; init; } = 1f;

    /// <summary>Nişan almadan atılınca sapma (derece). Yalnız dürbünlüde vardır: dürbünsüz uzağa vurulamasın.</summary>
    public float HipSpread { get; init; }

    /// <summary>Nişan alma süresi (saniye) ve nişanda görüş açısının çarpanı (küçük: daha çok yaklaşır).</summary>
    public required float AimTime { get; init; }
    public required float AimZoom { get; init; }
    /// <summary>Taşıyanın hız çarpanı.</summary>
    public required float Mobility { get; init; }

    /// <summary>Atış sesinin inceliği ve gürlüğü (dB); küçük değer daha tok ses verir.</summary>
    public required (float Pitch, float Volume) Sound { get; init; }
    /// <summary>Kendi kaydı olmayan silah, seslerini bu silahtan ödünç alır; Sound ile ondan ayrılır.</summary>
    public WeaponKind? Voice { get; init; }
    /// <summary>Atışın duyulduğu uzaklığın çarpanı; susturuculuda küçüktür, botlar da o kadar yakından duyar.</summary>
    public float Carry { get; init; } = 1f;

    public float Damage(float distance, bool headshot, bool leg = false)
    {
        float t = Mathf.Clamp((distance - FalloffStart) / (FalloffEnd - FalloffStart), 0f, 1f);
        float damage = Mathf.Lerp(NearDamage, FarDamage, t);
        return headshot ? damage * HeadMultiplier : leg ? damage * LegMultiplier : damage;
    }
}

/// <summary>Oyundaki silahlar. All, WeaponKind sırasındadır (ağdaki sayı da budur); yeni silah sona eklenir.</summary>
public static class Arsenal
{
    public static readonly IReadOnlyList<WeaponSpec> All =
    [
        new WeaponSpec
        {
            Kind = WeaponKind.Carbine, Class = GunClass.Rifle, Name = Names.Carbine, Hint = "Karabina, dengeli",
            MagazineSize = 30, StartReserve = 120, FireInterval = 60f / 650f, ReloadTime = 2.1f,
            NearDamage = 26f, FarDamage = 17f, FalloffStart = 28f, FalloffEnd = 70f, HeadMultiplier = 2f,
            AimTime = 0.18f, AimZoom = 0.66f, Mobility = 1f, Sound = (1f, 0f),
        },
        new WeaponSpec
        {
            Kind = WeaponKind.Smg, Class = GunClass.Smg, Name = Names.Smg, Hint = "Makineli, yakında güçlü",
            MagazineSize = 32, StartReserve = 160, FireInterval = 60f / 900f, ReloadTime = 1.8f,
            NearDamage = 21f, FarDamage = 11f, FalloffStart = 14f, FalloffEnd = 40f, HeadMultiplier = 1.8f,
            AimTime = 0.14f, AimZoom = 0.74f, Mobility = 1.08f, Sound = (1f, 0f),
        },
        new WeaponSpec
        {
            Kind = WeaponKind.Sniper, Class = GunClass.Sniper, Name = Names.Sniper, Hint = "Nişancı, uzakta tek atış",
            MagazineSize = 5, StartReserve = 25, FireInterval = 1.35f, ReloadTime = 2.9f,
            NearDamage = 110f, FarDamage = 104f, FalloffStart = 40f, FalloffEnd = 90f, HeadMultiplier = 2.5f, LegMultiplier = 0.55f, // Gövde ve kafa tek, bacak iki mermi
            HipSpread = 3f,
            AimTime = 0.27f, AimZoom = 0.24f, Mobility = 0.93f, Sound = (1f, 1f),
        },
        new WeaponSpec // Herkesin yanında taşıdığı yarı otomatik tabanca
        {
            Kind = WeaponKind.Pistol, Class = GunClass.Pistol, Name = Names.Pistol, Hint = "Dengeli, on beş mermi",
            MagazineSize = 15, StartReserve = 45, FireInterval = 1f / 6.5f, HoldInterval = 0.2f, ReloadTime = 1.5f, DrawTime = 0.45f,
            NearDamage = 30f, FarDamage = 16f, FalloffStart = 12f, FalloffEnd = 40f, HeadMultiplier = 2.5f,
            AimTime = 0.13f, AimZoom = 0.84f, Mobility = 1.06f, Sound = (1f, 0f),
        },
        Knife.Spec,
        HeavyGuns.Rifle,
        HeavyGuns.Shotgun,
        HeavyGuns.Lmg,
        .. Armory.All.Concat(SmallArms.All).OrderBy(w => w.Kind),
        Cutter.Spec,
    ];

    /// <summary>
    /// Modeli ve el duruşu hazır olan yeni silahlar. Buraya yazılan her yerde birden açılır: seçme ekranı, öneriler, botlar, varsayılan silah
    /// ve kayıtlı seçim. Yazılmayan ya da modeli pakette olmayan oyuncuya görünmez; listesi daha uzun bir oyundan gelen konuğun elinde yine de çalışır (Loadout.Read).
    /// </summary>
    private static readonly WeaponKind[] Ready =
    [
        WeaponKind.Mehmetcik,
        WeaponKind.Kuzgun, WeaponKind.Balaban, WeaponKind.Demir, WeaponKind.Cevik, WeaponKind.Sahbaz,
        WeaponKind.Altipatlar, WeaponKind.Tazi, WeaponKind.Ari, WeaponKind.Tokmak, WeaponKind.Balta,
        WeaponKind.Karakulak, WeaponKind.Golge, WeaponKind.Cavus, WeaponKind.Tufan,
        WeaponKind.Baykus, WeaponKind.Vasak, WeaponKind.Kocbasi, WeaponKind.Cakal,
        WeaponKind.Sahin, WeaponKind.Turna, WeaponKind.Lacin, WeaponKind.Simsek, WeaponKind.Yildirim,
        WeaponKind.Akinci, WeaponKind.Sipahi, WeaponKind.Gurz, WeaponKind.Topuz, WeaponKind.Balyemez,
    ];

    /// <summary>Denemelerde `--acik`: ısmarlanan bütün modeller gelmiş gibi, yalnız sonraya kalanlar (KAPLAN, KERKENEZ ve sonrası) gizlidir.</summary>
    public static readonly bool Preview = OS.GetCmdlineUserArgs() is var args && args.Contains("--acik") && args.Any(a => a.StartsWith("--test"));

    /// <summary>Seçilebilen ana silahlar ve tabancalar, yerliler başta; seçme ekranı, öneriler ve botlar bu listelerden okur.</summary>
    public static readonly IReadOnlyList<WeaponSpec> Mains = Offer(w => w.Main), Pistols = Offer(w => w.Class == GunClass.Pistol);

    private static WeaponSpec[] Offer(Func<WeaponSpec, bool> fits) => [.. All.Where(w => fits(w) && Shown(w.Kind)).OrderBy(w => !w.Native)];

    /// <summary>Bu silah seçilebilir mi?</summary>
    public static bool Shown(WeaponKind kind) =>
        kind < WeaponKind.Kaplan || (Ready.Contains(kind) && StandIns.Of(kind) == kind) || (Preview && kind < WeaponKind.Kerkenez && kind != WeaponKind.Kaplan);

    /// <summary>Oyunla gelen silah: yerlisi açıldıysa o, yoksa eskisi.</summary>
    public static WeaponKind Start(WeaponKind native, WeaponKind old) => Shown(native) ? native : old;

    public static WeaponSpec Of(WeaponKind kind) => All[(int)Known((int)kind)];

    /// <summary>Ağdan gelen sayının silahı; tanınmayan sayı BOZKURT sayılır (son sıradaki, izinle ele alınan keskidir).</summary>
    public static WeaponKind Known(int kind) => kind >= 0 && kind < All.Count ? (WeaponKind)kind : WeaponKind.Carbine;

    /// <summary>Ana silahın Mains içindeki yeri; seçilemeyen ilkini gösterir.</summary>
    public static int MainIndex(WeaponKind kind) => Math.Max(0, Mains.ToList().FindIndex(w => w.Kind == kind));
}

/// <summary>Bir askerin taşıdığı silah: şarjör, ateş hızı, sapma.</summary>
public sealed partial class Weapon
{
    public const float Range = 250f;
    /// <summary>Ana silahı ele alınca ateş edilemeyen süre.</summary>
    public const float SwapTime = 0.7f;

    private float _cooldown;
    private float _swapLeft;
    private float _sinceShot = 99f;
    private bool _held; // Tetik son mermiden beri hiç bırakılmadı.
    private bool _down; // Tetik önceki adımda da basılı mıydı?

    public WeaponSpec Spec { get; private set; } = Arsenal.Of(WeaponKind.Carbine);
    public WeaponKind Kind => Spec.Kind;
    /// <summary>Görünüşü: bıçakta biçimi (KnifeLook), ötekilerde deseni. Sayıları değiştirmez, ağda bir bayttır.</summary>
    public byte Look { get; private set; }
    public int Magazine { get; private set; }
    public int Reserve { get; private set; }
    public float ReloadLeft { get; private set; }
    public bool Reloading => ReloadLeft > 0f;
    /// <summary>Mermi az önce mi çıktı; nişangâh bununla kısa süre açılır, isabeti etkilemez.</summary>
    public bool JustFired => _cooldown > Spec.FireInterval - 0.1f && _cooldown > 0f;
    /// <summary>Şarjör değişiminin ne kadarı bitti (0-1).</summary>
    public float ReloadShare => Mathf.Clamp(1f - ReloadLeft / ReloadTotal, 0f, 1f);
    /// <summary>Az mermi kaldı uyarısının sınırı.</summary>
    public int LowAmmo => Mathf.Max(1, Mathf.RoundToInt(Spec.MagazineSize * 0.2f));
    /// <summary>Botlarda yedek mermi bitmez.</summary>
    public bool InfiniteReserve { get; set; }
    /// <summary>Şarjörü de yedeği de bitti.</summary>
    public bool Empty => !Spec.Melee && Magazine == 0 && Reserve == 0 && !InfiniteReserve;

    public Weapon(WeaponKind kind = WeaponKind.Carbine)
    {
        Spec = Arsenal.Of(kind);
        Refill();
    }

    /// <summary>Başka bir silahı dolu olarak ele alır.</summary>
    public void Equip(WeaponKind kind, byte look = 0)
    {
        (Spec, Look) = (Arsenal.Of(kind), look);
        Refill();
        _swapLeft = Spec.DrawTime;
    }

    /// <summary>Yuvadan ele alınır: mermileri olduğu gibidir, yarım kalan şarjör değişimi baştan başlar.</summary>
    public void Draw() => Draw(Spec.DrawTime);

    /// <summary>Ele alınır ve verilen süre dolunca ateşe hazır olur.</summary>
    public void Draw(float seconds)
    {
        ReloadLeft = 0f;
        _swapLeft = seconds;
    }

    /// <summary>Yalnız görünüşü değişir; elde kalır, süreleri işler.</summary>
    public void Restyle(byte look) => Look = look;

    /// <summary>Yetenek yarım kalan doldurmayı bozar.</summary>
    public void StopReload() => ReloadLeft = 0f;

    public void Refill()
    {
        Magazine = Spec.MagazineSize;
        Reserve = Spec.StartReserve;
        ReloadLeft = _cooldown = _swapLeft = 0f;
    }

    /// <summary>Şarjörü ve yedeği verilen sayılara getirir (yerden alınan silah dolu olmayabilir).</summary>
    public void Load(int magazine, int reserve) => (Magazine, Reserve) = (Mathf.Clamp(magazine, 0, Spec.MagazineSize), Mathf.Clamp(reserve, 0, Spec.StartReserve));

    public void AddReserve(int amount) => Reserve = Mathf.Min(Spec.StartReserve, Reserve + amount);

    /// <summary>Bir fizik karesi ilerletir; bu karede mermi çıktıysa true döner.</summary>
    public bool Tick(float dt, in SoldierCommand cmd, bool canFire)
    {
        // Alt sınır -dt: atış hızı 60 Hz'e yuvarlanmaz, artan süre sonraki mermiye taşınır.
        _cooldown = Mathf.Max(_cooldown - dt, -dt);
        _swapLeft = Mathf.Max(0f, _swapLeft - dt);
        _sinceShot += dt;
        _held &= cmd.Fire;
        bool pressed = cmd.Fire && !_down;
        _down = cmd.Fire;

        if (Reloading)
        {
            ReloadLeft -= dt;
            if (Spec.ShellTime > 0f) LoadShells(pressed);
            else if (ReloadLeft <= 0f) FinishReload();
            return false;
        }

        // Kurmalı tüfekte son mermiden sonra önce kol çekilir, sonra şarjör değişir.
        bool hasReserve = InfiniteReserve || Reserve > 0, settled = _cooldown <= 0f || Spec.FireInterval < 0.5f;
        if (!Spec.Melee && hasReserve && settled && (Magazine == 0 || (cmd.Reload && Magazine < Spec.MagazineSize)))
        {
            StartReload();
            return false;
        }

        if (!cmd.Fire || !canFire || (Magazine == 0 && !Spec.Melee) || _cooldown > 0f || _swapLeft > 0f) return false;
        if (_held && _sinceShot < Spec.HoldInterval - 0.001f) return false;

        if (!Spec.Melee) Magazine--;
        _cooldown += Spec.FireInterval;
        _sinceShot = 0f;
        _held = true;
        return true;
    }

    /// <summary>Silah elde değilken: süreler işler, yarım kalan şarjör değişimi bozulur.</summary>
    public void Rest(float dt)
    {
        _cooldown = Mathf.Max(_cooldown - dt, 0f);
        _sinceShot += dt;
        _swapLeft = Mathf.Max(0f, _swapLeft - dt);
        ReloadLeft = 0f;
    }

    /// <summary>
    /// İki fizik adımı arasında basılan tetik: silah hazırsa mermi hemen çıkar. since: son adımdan beri geçen süre;
    /// sonraki adımda bir kez daha düşüleceği için bekleme süresine eklenir, atış hızı değişmez.
    /// </summary>
    public bool Pull(float since)
    {
        _held = _down = false; // Yeni basış
        if (_cooldown > since || _swapLeft > since) return false;
        _cooldown = _swapLeft = 0f;
        if (!Tick(0f, new SoldierCommand { Fire = true }, true)) return false;
        _cooldown = Spec.FireInterval + since;
        _sinceShot = -since;
        return true;
    }

    private void FinishReload()
    {
        ReloadLeft = 0f;
        int need = Spec.MagazineSize - Magazine;
        int take = InfiniteReserve ? need : Mathf.Min(need, Reserve);
        Magazine += take;
        if (!InfiniteReserve) Reserve -= take;
    }

    /// <summary>
    /// Merminin sapabileceği en büyük açı (derece). Mermi nişan alınan yere gider; yalnız zıplama ve dürbünsüz tüfek saptırır.
    /// unsteady: havada 1, yere indikten sonra hızla 0'a iner.
    /// </summary>
    public float SpreadDegrees(float unsteady, float aim) => Spec.HipSpread * (1f - aim) + 4.8f * unsteady;
}
