using System;
using System.Collections.Generic;
using Godot;

namespace Estergon;

/// <summary>Başkalarının da gördüğü yetenek durumu: ağda askerin canından sonraki bayt.</summary>
[Flags]
public enum SkillBits : byte { None = 0, One = 1, Two = 2, Power = 4, Slow = 8, Shield = 16, Fast = 32, Heal = 64, Dash = 128 }

public partial class Soldier
{
    /// <summary>Doğarken giydiği karakter: hayat boyu geçerlidir. Look ise hayatın ortasında değişebilir.</summary>
    public CharacterKind Born { get; set; }
    public SkillState Skill { get; }

    public Soldier() => Skill = new SkillState(this);

    /// <summary>Son can kaybından beri geçen saniye.</summary>
    public float SinceDamage => _sinceDamage;

    /// <summary>Yeteneği adımını susturuyor. Adım, baştan sona böyle atıldıysa susar (Footsteps).</summary>
    public bool Hushed => Skills.On && Skill.Set.Quiet(this);

    /// <summary>Saldıranın doğuş koruması biter. attack: atış, vuruş ya da bomba; yetenek kullanmak saldırı sayılmaz.</summary>
    public void EndProtection(bool attack = true)
    {
        if (!Skills.On) return;
        if (SkillTable.AttackEndsProtection) _protection = 0f;
        if (attack) Skill.Set.Attacked(this);
    }

    /// <summary>Oda sahibinde: can dolar; başkalarının verdiği hasarın payı küçülür. Yetenekler yalnız bu yolla iyileştirir.</summary>
    public void Heal(float amount)
    {
        if (Alive && amount > 0f && Health < MaxHealth) Health = Wounds.Heal(Health, Mathf.Min(MaxHealth, Health + amount));
    }

    /// <summary>Silahın verdiği hızdan (m/sn) karakterin ve süren etkilerin bıraktığı hız.</summary>
    private float Pace(float speed)
    {
        if (!Skills.On) return speed;
        speed = Mathf.Min(speed * Skill.Speed, Skill.Set.Cap(this));
        return Mathf.Min(speed, Skill.Ceiling);
    }

    /// <summary>Eldeki silah bu adımda kullanılabilir mi? Hem fizik adımında hem iki adım arasındaki tıklamada sorulur.</summary>
    private bool MayUse => !Skills.On || (Weapon.Spec.Melee ? Skill.MayStab : Skill.MayFire);
}

/// <summary>
/// Bir askerin yetenekleri: bekleme, T yükü, kor, kalkan ve süren etkiler. Asıl hesabı oda sahibi tutar. Konuk kendi askerininkini önceden
/// gösterir ve gelen paketlerle düzeltir; öbür askerlerin yalnız Bits baytını bilir.
/// Etkiler fizik adımıyla, beklemeler Match.RateTime saatiyle işler: donan bilgisayarda bekleme uzamaz.
/// </summary>
public sealed class SkillState(Soldier soldier)
{
    public const int Slots = 3;
    /// <summary>Sahibine giden özel kaydın boyu (bayt) ve bekleme adımı (sn).</summary>
    public const int PrivateSize = 6;
    private const float RestStep = 0.2f;

    private readonly double[] _ready = new double[2];
    private readonly float[] _left = new float[Slots], _span = new float[Slots];
    private readonly bool[] _confirmed = new bool[Slots];
    private bool _fresh = true; // Daha hiç doğmadı ya da her şeyi sıfırlandı.

    public Kit Kit { get; private set; } = SkillTable.Plain;
    public SkillSet Set { get; private set; } = SkillSet.None;
    /// <summary>Bu karakterin yetenekleri kullanılabilir mi?</summary>
    public bool Usable => Skills.On && Set.Ready;

    /// <summary>T yükü (0-100).</summary>
    public float Charge { get; private set; }
    /// <summary>T'nin hazırlığından kalan süre.</summary>
    public float Windup { get; private set; }
    /// <summary>ALPAGUT'un koru ve hiç kor yokken birinin gelmesine kalan süre.</summary>
    public int Embers { get; private set; }
    private float _emberIn;
    public float Shield { get; private set; }
    private float _shieldLeft;
    /// <summary>Fırlama hakkı (KANAT).</summary>
    public int Dashes { get; set; }
    /// <summary>Fırlama: kalan süresi ve yolu, hızı (0: fırlamıyor), yönü, sonrakine kalan süre; havadaki tek hakkı kullanıldı mı?</summary>
    public float DashLeft, DashRoom, DashPace, DashRest;
    public Vector3 DashWay;
    public bool AirDashed;
    /// <summary>Kalan süreler: yavaş, yetenekleri susmuş, görülmüş, arkadaşının hızlandırması.</summary>
    public float Slow, Mute, Seen, Sped;
    private float _spedBy = 1f;
    private float _mending, _mendRate;
    private ulong _mendStep;
    private double _lowered;
    private readonly Dictionary<SkillKind, double> _turns = []; // Sırayla kullanma sınırı: yeniden alabileceği an
    /// <summary>Saldırı kilitlerinden kalan süre: silah, bomba, bıçak ve tokat.</summary>
    public float ShotLock, BombLock, BladeLock;
    /// <summary>Karakter dosyasının kendi sayacı (iyileşen can, fırlama süresi...). Her başlangıçta sıfırlanır.</summary>
    public float Progress;

    /// <summary>Ağdan gelen durum baytı; yalnız bu bilgisayarın hesaplamadığı askerlerde kullanılır.</summary>
    public SkillBits Shown;
    /// <summary>Bu bilgisayar askerin etkilerini kendisi mi yürütüyor?</summary>
    private bool Own => Match is { Authority: true } || soldier.IsLocal;
    public Match? Match { get; set; }
    /// <summary>Yeteneğin kullanıldığı andaki bakış (X: yatay, Y: dikey açı); yere ya da öne atılanlar bunu okur.</summary>
    public Vector2 Aim { get; set; }

    // Konuk: yollanan son istek ve yanıtı beklenen istek (0: yok). Oda sahibi: gelen ve kabul edilen son istek.
    private int _sent, _waiting;
    private bool _again; // Son istek, süren etkinin yeniden basılmasıydı.
    private float _waitLeft; // Yanıt hiç gelmezse oda sahibinin sayılarına dönülür.
    public int Asked { get; set; }
    public int Accepted { get; set; }
    public bool Waiting => _waiting != 0;
    public byte Pressed; // Önceki adımda basılı yetenek tuşları

    private double Now => Match?.RateTime ?? 0.0;

    // ---------------------------------------------------------------- Sorular

    public bool Active(SkillSlot slot) => Own ? _left[(int)slot] > 0f : ((int)Shown & 1 << (int)slot) != 0;
    public float Left(SkillSlot slot) => _left[(int)slot];
    /// <summary>Süren etkinin kalan payı (1'den 0'a).</summary>
    public float Share(SkillSlot slot) => _span[(int)slot] > 0f ? Mathf.Clamp(_left[(int)slot] / _span[(int)slot], 0f, 1f) : 0f;
    /// <summary>Etki başlayalı geçen süre.</summary>
    public float Age(SkillSlot slot) => _span[(int)slot] - _left[(int)slot];
    public bool Slowed => Own ? Slow > 0f : (Shown & SkillBits.Slow) != 0;
    /// <summary>Yavaşlatılanın ya da perde savuranın geçemeyeceği hız (m/sn). Curbed: böyle bir sınır var; kayma biter, zıplayış hızı korumaz.</summary>
    public float Ceiling => Mathf.Min(Slowed ? SkillTable.SlowSpeed : float.PositiveInfinity, Set.Ceiling(soldier));
    public bool Curbed => Ceiling < float.PositiveInfinity;
    public bool Shielded => Own ? Shield > 0f : (Shown & SkillBits.Shield) != 0;
    /// <summary>Şu an fırlıyor. Her bilgisayarda sorulur.</summary>
    public bool Dash => Own ? DashLeft > 0f : (Shown & SkillBits.Dash) != 0;
    /// <summary>Hızlandırılmış ya da iyileşiyor (arkadaşının sargısı ve semaver de sayılır).</summary>
    public bool Fast => Own ? Sped > 0f : (Shown & SkillBits.Fast) != 0;
    public bool Mending => Match is { Authority: true } ? _mending > 0f || Set.Healing(soldier) : (Shown & SkillBits.Heal) != 0;
    /// <summary>Yeteneği yaparken silahı inik; her bilgisayarda kendi saatiyle.</summary>
    public bool Lowered => Skills.On && soldier.Alive && Now < _lowered;
    public bool PowerReady => Charge >= SkillTable.Full;

    /// <summary>E ya da R'nin kullanılmasına kalan süre; koru olmayan karakterde yeni korun gelişi de sayılır.</summary>
    public float Rest(SkillSlot slot)
    {
        if (slot == SkillSlot.Power) return 0f;
        float rest = (float)Math.Max(0.0, _ready[(int)slot] - Now);
        return Set.Burns && Embers == 0 ? Mathf.Max(rest, _emberIn) : rest;
    }

    public float Speed => Kit.Speed * Mathf.Max(Set.Speed(soldier), Sped > 0f ? _spedBy : 1f);
    public bool MayFire => ShotLock <= 0f && Set.MayFire(soldier);
    public bool MayStab => BladeLock <= 0f && Set.MayStab(soldier);
    public bool MayThrow => BombLock <= 0f && Set.MayThrow(soldier);

    /// <summary>Tuş, süren etkiyi mi yineliyor? slack: konuğun hazırlığı oda sahibininkinden biraz önce biter.</summary>
    public bool Again(SkillSlot slot, float slack = 0f) =>
        Set.Repeats(slot) && (_left[(int)slot] > 0f || slot == SkillSlot.Power && Windup > 0f && Windup <= slack);

    /// <summary>Oda sahibinde: konuğun bildirdiği vuruş, atış ya da bomba kilitli sürede mi? Yolun payı düşülür.</summary>
    public bool BarsBlade => BladeLock > SkillTable.Slack;
    public bool BarsShot => ShotLock > SkillTable.Slack;
    public bool BarsBomb => BombLock > SkillTable.Slack;

    /// <summary>Aynı soru, bakılan yönle: yere atılan yetenek yerini Aim'den bulur (CanStart). Reddedilen istek süren etkinin yönünü bozmaz.</summary>
    public Refusal? Judge(SkillSlot slot, Vector2 aim, float slack = 0f)
    {
        Vector2 was = Aim;
        Aim = aim;
        Refusal? reason = Judge(slot, slack);
        if (reason is not null) Aim = was;
        return reason;
    }

    /// <summary>Şu an bu yetenek neden kullanılamaz? Kullanılabiliyorsa boştur. slack: konuğun saati biraz ileride olabilir.</summary>
    public Refusal? Judge(SkillSlot slot, float slack = 0f)
    {
        if (!Usable || Kit[slot] is null || Match is not { Frozen: false } || !soldier.Alive || Mute > 0f) return Refusal.Locked;
        bool again = Again(slot, slack);
        if (Windup > 0f && !again) return Refusal.Locked;
        if (!soldier.Remote && soldier.Held == HeldSlot.Bomb) return Refusal.Locked;
        if (again) return Set.CanStart(soldier, slot);
        if (slot != SkillSlot.Power && Active(SkillSlot.Power) && Set.PowerLocks) return Refusal.Locked;
        if (_left[(int)slot] > slack) return Refusal.Resting;
        if (slot == SkillSlot.Power)
        {
            if (Charge < SkillTable.Full) return Refusal.Empty;
        }
        else
        {
            if (Set.Burns && Embers == 0) return Refusal.Empty;
            if (_ready[(int)slot] > Now + slack) return Refusal.Resting;
        }
        return Set.CanStart(soldier, slot);
    }

    // ---------------------------------------------------------------- Akış

    /// <summary>Doğuş: karakter kopyalanır. Karakteri değişen E ve R'yi tam beklemeyle, T yükünü yarıya inmiş bulur.</summary>
    public void Enlist(bool keep)
    {
        Kit kit = SkillTable.Of(soldier.Born);
        bool changed = kit != Kit;
        Kit = kit;
        Set = SkillSet.Of(kit);
        ClearBody();
        _waiting = 0;
        Pressed = 0;
        if (_fresh || changed && !keep)
        {
            Array.Clear(_ready);
            Charge = 0f;
            Embers = SkillTable.Kor.Start;
        }
        else if (changed)
        {
            for (int i = 0; i < 2; i++) _ready[i] = Now + (kit[(SkillSlot)i]?.Rest ?? 0f);
            Charge *= 0.5f;
            Embers = SkillTable.Kor.Start;
        }
        _fresh = false;
    }

    /// <summary>Takım ya da yer değişti: hiçbir şey kalmaz.</summary>
    public void Reset()
    {
        ClearBody();
        Array.Clear(_ready);
        _turns.Clear();
        Charge = _emberIn = 0f;
        Embers = SkillTable.Kor.Start;
        _waiting = 0;
        _fresh = true;
    }

    /// <summary>Yere başka biri oturdu: onun istekleri birden başlar.</summary>
    public void ForgetRequests() => (Asked, Accepted, _sent, _waiting) = (0, 0, 0, 0);

    /// <summary>Bedendeki bütün etkiler ve süren T biter; beklemeler, yük ve en çok bir kor kalır.</summary>
    public void Die()
    {
        for (int i = 0; i < Slots; i++) if (_left[i] > 0f) Finish((SkillSlot)i, cut: true);
        ClearBody();
        Embers = Mathf.Min(Embers, SkillTable.Kor.AfterDeath);
    }

    private void ClearBody()
    {
        Array.Clear(_left);
        Array.Clear(_span);
        Array.Clear(_confirmed);
        Windup = Shield = _shieldLeft = Slow = Mute = Seen = Sped = ShotLock = BombLock = BladeLock = Progress = _mending = DashLeft = DashRoom = DashPace = DashRest = 0f;
        _lowered = 0.0;
        Dashes = 0;
        AirDashed = false;
        Shown = SkillBits.None;
    }

    /// <summary>Kabul edilen (ya da konukta önceden gösterilen) kullanım. T önce hazırlanır, yükü hazırlığın sonunda gider.</summary>
    public void Begin(SkillSlot slot)
    {
        soldier.EndProtection(attack: false);
        soldier.Weapon.StopReload();
        if (_again = Again(slot, soldier.Remote ? SkillTable.Slack : 0f))
        {
            if (Windup > 0f)
            {
                Windup = 0f;
                Launch(slot);
            }
            Set.Repeat(soldier, slot);
            return;
        }
        if (slot == SkillSlot.Power)
        {
            Windup = SkillTable.Windup;
            return;
        }
        if (Set.Burns)
        {
            Embers = Mathf.Max(0, Embers - 1);
            _ready[0] = _ready[1] = Now + SkillTable.Kor.Gap;
            if (Embers == 0) _emberIn = SkillTable.Kor.Return;
        }
        Launch(slot);
    }

    private void Launch(SkillSlot slot)
    {
        int i = (int)slot;
        if (_left[i] > 0f) Finish(slot, cut: true);
        if (slot == SkillSlot.Power) Charge = 0f;
        Progress = 0f;
        _confirmed[i] = false;
        _left[i] = _span[i] = Set.Length(soldier, slot);
        Set.Start(soldier, slot);
        if (_span[i] <= 0f) Finish(slot, cut: false);
    }

    /// <summary>Etkiyi bitirir; bekleme şimdi başlar.</summary>
    public void Finish(SkillSlot slot, bool cut)
    {
        int i = (int)slot;
        _left[i] = 0f;
        if (i < 2 && !Set.Burns) _ready[i] = Now + (Kit[slot]?.Rest ?? 0f);
        Set.End(soldier, slot, cut);
    }

    public void Step(float dt)
    {
        if (_waiting != 0 && (_waitLeft -= dt) <= 0f) _waiting = 0;
        if (Set.Burns && Embers == 0 && (_emberIn -= dt) <= 0f && Match is { Authority: true }) Embers = 1;
        if (!soldier.Alive) return;
        Slow = Mathf.Max(0f, Slow - dt);
        Mute = Mathf.Max(0f, Mute - dt);
        Seen = Mathf.Max(0f, Seen - dt);
        Sped = Mathf.Max(0f, Sped - dt);
        _mending = Mathf.Max(0f, _mending - dt);
        ShotLock = Mathf.Max(0f, ShotLock - dt);
        BombLock = Mathf.Max(0f, BombLock - dt);
        BladeLock = Mathf.Max(0f, BladeLock - dt);
        DashRest = Mathf.Max(0f, DashRest - dt);
        if (soldier.Remote) DashLeft = Mathf.Max(0f, DashLeft - dt); // Bu bilgisayarın yürüttüğünde fırlamayı hareket adımı sayar.
        if (_shieldLeft > 0f && (_shieldLeft -= dt) <= 0f) Shield = 0f;
        if (Windup > 0f && (Windup -= dt) <= 0f)
        {
            Windup = 0f;
            Launch(SkillSlot.Power);
        }
        for (int i = 0; i < Slots; i++)
        {
            if (_left[i] <= 0f) continue;
            float step = Mathf.Min(dt, _left[i]);
            Set.Tick(soldier, (SkillSlot)i, step);
            if (_left[i] > 0f && (_left[i] -= dt) <= 0f) Finish((SkillSlot)i, cut: false);
        }
        if (Match is { Authority: true }) AddCharge(SkillTable.PerSecond * dt);
    }

    // ---------------------------------------------------------------- Kazanılanlar

    /// <summary>Oda sahibinde: T yükü artar. Kendi T'si sürerken ya da hazırlanırken gelmez.</summary>
    public void AddCharge(float amount)
    {
        if (Usable && _left[2] <= 0f && Windup <= 0f) Charge = Mathf.Min(SkillTable.Full, Charge + amount);
    }

    public void AddEmber()
    {
        if (Set.Burns) Embers = Mathf.Min(Embers + 1, soldier.Alive ? SkillTable.Kor.Most : SkillTable.Kor.AfterDeath);
    }

    /// <summary>Kalkan toplanmaz: büyük olan geçerlidir. Elindeki daha büyükse false.</summary>
    public bool GiveShield(float amount, float seconds)
    {
        if (amount < Shield) return false;
        (Shield, _shieldLeft) = (amount, seconds);
        return true;
    }

    /// <summary>Oda sahibinde: bu adımda saniyede rate can. Aynı adımdaki iyileştirmeler toplanmaz, güçlüsü geçerlidir.</summary>
    public void Mend(float rate, float dt)
    {
        ulong step = Engine.GetPhysicsFrames();
        if (step != _mendStep) (_mendStep, _mendRate) = (step, 0f);
        if (rate <= _mendRate || soldier.Health >= Soldier.MaxHealth) return;
        soldier.Heal((rate - _mendRate) * dt);
        (_mendRate, _mending) = (rate, 0.2f);
    }

    /// <summary>Sırayla kullanma sınırı: bu etkiyi arkadaşından şimdi alabilir mi? Took, aldığını ve ne zaman yeniden alabileceğini yazar.</summary>
    public bool MayTake(SkillKind kind) => _turns.GetValueOrDefault(kind) <= Now;
    public void Took(SkillKind kind, float rest) => _turns[kind] = Now + rest;

    /// <summary>Yeteneği yaparken silah iner. age: gösterinin başlayalı geçen süresi.</summary>
    public void Lower(SkillSlot slot, float age) => _lowered = Now + Set.Lowers(slot) - age;

    /// <summary>Kalkanın emdiği hasar.</summary>
    public float Soak(float amount)
    {
        float soaked = Mathf.Min(Shield, amount);
        Shield -= soaked;
        return soaked;
    }

    /// <summary>Arkadaşı hızlandırdı (DÜDÜK).</summary>
    public void SpeedUp(float factor, float seconds) => (Sped, _spedBy) = (Mathf.Max(Sped, seconds), factor);

    /// <summary>Gerçek can kaybı: iyileşme durur.</summary>
    public void Hurt() => Set.Hurt(soldier);

    // ---------------------------------------------------------------- Ağ

    /// <summary>Herkese giden durum baytı.</summary>
    public SkillBits Bits
    {
        get
        {
            if (!Skills.On || !soldier.Alive) return SkillBits.None;
            SkillBits bits = SkillBits.None;
            for (int i = 0; i < Slots; i++) if (_left[i] > 0f) bits |= (SkillBits)(1 << i);
            if (Slow > 0f) bits |= SkillBits.Slow;
            if (Shield > 0f) bits |= SkillBits.Shield;
            if (Sped > 0f) bits |= SkillBits.Fast;
            if (Mending) bits |= SkillBits.Heal;
            if (Set.Dashing(soldier)) bits |= SkillBits.Dash;
            return bits;
        }
    }

    /// <summary>
    /// Yalnız sahibine giden altı bayt: E ve R'nin beklemesi (süren etkide kalan süreyle birlikte), T yükü, kalkan, kor ve fırlama,
    /// kilitler ve kabul edilen son isteğin numarası.
    /// </summary>
    public void Pack(Span<byte> to)
    {
        for (int i = 0; i < 2; i++)
        {
            float rest = Rest((SkillSlot)i);
            if (_left[i] > 0f && !Set.Burns) rest = _left[i] + (Kit[(SkillSlot)i]?.Rest ?? 0f);
            to[i] = (byte)Mathf.Clamp(Mathf.CeilToInt(rest / RestStep - 0.01f), 0, 255);
        }
        to[2] = (byte)Mathf.FloorToInt(Charge);
        to[3] = (byte)Mathf.Clamp(Mathf.CeilToInt(Shield), 0, 255);
        to[4] = (byte)(Embers & 15 | (Dashes & 15) << 4);
        int locks = (Slow > 0f ? 1 : 0) | (Mute > 0f ? 2 : 0) | (Seen > 0f ? 4 : 0) | (Sped > 0f ? 8 : 0);
        to[5] = (byte)(locks | (Accepted & 15) << 4);
    }

    /// <summary>Konuk: yeni istek numarası; yanıtı gelene kadar paketlerdeki eski sayılara bakılmaz.</summary>
    public int NextRequest()
    {
        _waitLeft = 2f;
        return _waiting = ++_sent;
    }

    /// <summary>Konuk: oda sahibi geri çevirdi. Etki biter; bekleme, yük ve kor sonraki pakette yerine gelir.</summary>
    public void Refused(int request, SkillSlot slot)
    {
        if (_waiting == request) _waiting = 0;
        if (_again)
        {
            DashLeft = 0f; // Yalnız bu fırlama durur, süren etki kalır.
            return;
        }
        if (slot == SkillSlot.Power) Windup = 0f;
        _lowered = 0.0;
        if (_left[(int)slot] > 0f) Finish(slot, cut: true);
    }

    /// <summary>Konukta, kendi askerim: oda sahibinin hesabı. Süren etkiyi yalnız bitirir, yeniden başlatmaz.</summary>
    public void Adopt(SkillBits bits, ReadOnlySpan<byte> own)
    {
        if (own.Length < PrivateSize || !Skills.On) return;
        int locks = own[5] & 15;
        Shield = own[3];
        _shieldLeft = 0f;
        // Kalan süreleri oda sahibi bilir; işaret geldikçe sürer, kesilince hemen biter.
        Slow = (locks & 1) != 0 ? Mathf.Max(Slow, 0.25f) : 0f;
        Mute = (locks & 2) != 0 ? Mathf.Max(Mute, 0.25f) : 0f;
        Seen = (locks & 4) != 0 ? Mathf.Max(Seen, 0.25f) : 0f;
        if ((locks & 8) == 0) Sped = _waiting != 0 ? Sped : 0f; // Kendi düdüğünün yanıtı yoldayken kesilmez.
        else if (Sped < 0.25f) SpeedUp(SkillTable.Duduk.Speed, 0.25f);
        if (_waiting != 0 && own[5] >> 4 == (_waiting & 15)) _waiting = 0;
        if (_waiting != 0) return;
        for (int i = 0; i < Slots; i++)
        {
            bool on = ((int)bits & 1 << i) != 0;
            if (_left[i] > 0f && _confirmed[i] && !on) Finish((SkillSlot)i, cut: true);
            _confirmed[i] |= on;
        }
        Embers = own[4] & 15;
        bool settled = _left[2] <= 0f || _confirmed[2]; // T burada açıldı ama oda sahibinde daha hazırlanıyorsa onun sayıları eskidir.
        if (settled) Dashes = own[4] >> 4;
        if (settled && Windup <= 0f) Charge = own[2];
        for (int i = 0; i < 2; i++)
        {
            double at = Now + own[i] * RestStep;
            if (_left[i] <= 0f && Math.Abs(_ready[i] - at) > RestStep * 1.5 || own[i] == 0 && _left[i] <= 0f) _ready[i] = own[i] == 0 ? 0.0 : at;
        }
    }

    /// <summary>Denemeler: sayaçları doğrudan kurar.</summary>
    public void Fill(float? charge = null, int? embers = null, bool rested = false)
    {
        if (charge is { } c) Charge = c;
        if (embers is { } e) (Embers, _emberIn) = (e, SkillTable.Kor.Return);
        if (rested) Array.Clear(_ready);
    }
}
