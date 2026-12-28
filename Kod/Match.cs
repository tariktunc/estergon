using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Oda sahibi konuğun atışını neden geri çevirdi: çok sık, atan orada değil, silahı taşımıyor, bıçak uzakta, hedef orada değildi,
/// arada duvar var, bildirimin kendisi tutarsız. Sonrakiler yetenek içindir: beklemesi bitmedi, yükü ya da koru yok, şu an kilitli,
/// önceki hayattan kalma, gösterilen yerde zemin yok.
/// </summary>
public enum Refusal { Rate, Place, Unarmed, Reach, Target, Wall, Malformed, Resting, Empty, Locked, Stale, Nowhere }

/// <summary>
/// Bir maçın kuralları: takımlar, hasar, skor, yeniden doğuş ve süre.
/// Kararları yalnızca Authority olan verir (tek kişilikte bu bilgisayar, odada oda sahibi);
/// konuklar kendi askerini yürütür, geri kalanını gelen paketlerden oynatır.
/// </summary>
public partial class Match : Node3D
{
    public const float RespawnDelay = 4f, SoloRespawnDelay = 3f;
    private const float WarmupTime = 3f;
    /// <summary>Haritayı yükleyen konuk varken geri sayım burada bekler.</summary>
    private const float WaitAt = 2f;
    /// <summary>Deathmatch'te üs yoktur: silah, doğduktan sonra bu kadar saniye değiştirilebilir.</summary>
    private const float SwapTime = 10f;

    private double _newest = double.NegativeInfinity;
    private readonly List<Soldier> _soldiers = [];
    private readonly Dictionary<Soldier, BotController> _bots = [];
    private readonly Dictionary<Soldier, float> _respawns = [];
    private readonly Dictionary<Soldier, double> _shotBudget = [];
    private readonly Dictionary<StreamClock, (ulong Tick, double Time)> _render = [];
    private readonly StepClock _sending = new(); // Giden paketlere yazılan zaman
    private readonly int[] _score = new int[2];
    private Vector3[] _openSpawns = [];
    private readonly Dictionary<Soldier, Vector3> _lastSpawns = [];
    /// <summary>Deathmatch doğuş yerlerinin sayısı.</summary>
    public int OpenSpawnCount => _openSpawns.Length;
    private Zone[] _zones = [];
    private Conquest? _conquest;
    private readonly RandomNumberGenerator _rng = new();
    private Slot[] _slots = [];
    private Net? _net;
    private int _tick;
    private readonly double _began = Net.Now;
    private readonly int[] _refused = new int[Enum.GetValues<Refusal>().Length];

    public event Action<ShotInfo>? ShotFired;
    public event Action<DamageInfo>? Damaged;
    public event Action<ZoneChange>? ZoneChanged;
    public event Action? Ended;

    public MatchSettings Settings { get; private set; } = null!;
    public TownMap Map { get; private set; } = null!;
    public Effects Effects { get; private set; } = null!;
    /// <summary>Yerdeki silahlar.</summary>
    public Drops Drops { get; private set; } = null!;
    public Grenades Grenades { get; private set; } = null!;
    public IReadOnlyList<Soldier> Soldiers => _soldiers;
    public IReadOnlyList<Slot> Slots => _slots;
    /// <summary>Haritanın iki ya da üç bölgesi (A, B, C); yalnız kapmacada doludur.</summary>
    public IReadOnlyList<Zone> Zones => _zones;
    public Soldier? LocalSoldier { get; private set; }
    public PlayerController? Player { get; private set; }

    /// <summary>Kararları bu bilgisayar mı veriyor?</summary>
    public bool Authority => _net is not { IsClient: true };
    public bool Online => _net is { Active: true };

    public float TimeLeft { get; private set; }
    public float Warmup { get; private set; } = WarmupTime;
    public bool Over { get; private set; }
    public bool Frozen => Over || Warmup > 0f;
    /// <summary>Geri sayım, haritası yüklenen konukları bekliyor.</summary>
    public bool Waiting => Warmup > 0f && Warmup <= WaitAt && _net is { Waiting: true };
    public Team? Winner { get; private set; }
    /// <summary>Deathmatch'i kazanan; tam eşitlikte boştur.</summary>
    public Soldier? Champion { get; private set; }
    /// <summary>Bu bilgisayardaki oyuncu kazandı mı? Beraberlikte boştur.</summary>
    public bool? Won => Settings.Solo ? Champion is null ? null : Champion == LocalSoldier : Winner is { } team ? team == ViewTeam : null;
    public Team ViewTeam => LocalSoldier?.Team ?? Team.Blue;

    /// <summary>Test ölçümleri.</summary>
    public int StuckCount { get; set; }
    public int Shots { get; private set; }
    public int Hits { get; private set; }
    public int Headshots { get; private set; }
    public int RejectedShots => _refused.Take((int)Refusal.Resting).Sum();
    public IReadOnlyList<int> Refused => _refused;

    /// <summary>Ateş eden, mermisi yoldayken vurulmuştu; bu atışlar olağandır ve sayılmaz.</summary>
    public int LateShots { get; private set; }

    /// <summary>Takımın skoru. Deathmatch'te mavi taraf ekran sahibini, kırmızı taraf en iyi rakibi gösterir.</summary>
    public int ScoreOf(Team team) => !Settings.Solo ? _score[(int)team] : (team == Team.Blue ? LocalSoldier : Rival)?.Kills ?? 0;
    /// <summary>Deathmatch'te ekran sahibi dışında en çok öldüren: sınıra en yakın rakip.</summary>
    public Soldier? Rival
    {
        get
        {
            // Gösterge her karede sorar; sıralama kurulmadan bulunur. Öldürme eşitse sıralamada önde olan.
            Soldier? best = null;
            foreach (Soldier s in _soldiers)
                if (s.Active && !s.IsLocal && (best is null || (s.Kills, Standing(s)).CompareTo((best.Kills, Standing(best))) > 0)) best = s;
            return best;
        }
    }
    /// <summary>En iyiden başlayarak oynayan bütün askerler.</summary>
    public IEnumerable<Soldier> Ranked => _soldiers.Where(s => s.Active).OrderByDescending(Standing);
    public int RankOf(Soldier soldier) => 1 + _soldiers.Count(s => s.Active && Standing(s).CompareTo(Standing(soldier)) > 0);
    /// <summary>Biri ötekine ateş edebilir mi?</summary>
    public bool Hostile(Soldier a, Soldier b) => a != b && (Settings.Solo || a.Team != b.Team);
    public float RespawnTime => Settings.Solo ? SoloRespawnDelay : RespawnDelay;
    public float RespawnLeft(Soldier soldier) => _respawns.GetValueOrDefault(soldier);

    public void Setup(TownMap map, MatchSettings settings, Slot[]? slots = null, Net? net = null)
    {
        Map = map;
        Settings = settings;
        TimeLeft = settings.TimeLimit;
        if (settings.Mode == GameMode.Conquest)
        {
            _zones = map.CreateZones();
            _conquest = new Conquest(_zones);
        }
        _net = net;
        _rng.Randomize();
        _slots = slots ?? BuildSlots(settings, settings.AllBots ? [] : [(1, GameSettings.PlayerName, Team.Blue)]);
    }

    /// <summary>Oyuncuları takımlarına yerleştirir, kalan yerleri botlarla ya da boş bırakır.</summary>
    public static Slot[] BuildSlots(MatchSettings settings, IReadOnlyList<(int Peer, string Name, Team Team)> players, Func<int, CharacterKind>? look = null)
    {
        int size = settings.TeamSize, shift = (int)(GD.Randi() % (uint)Names.Bots.Length);
        var slots = new Slot[size * 2];
        for (int i = 0; i < slots.Length; i++)
        {
            Team team = i < size ? Team.Blue : Team.Red;
            slots[i] = new Slot(i, team, settings.FillWithBots ? SlotKind.Bot : SlotKind.Empty, 0, Names.Bots[(shift + i) % Names.Bots.Length]);
        }
        foreach ((int peer, string name, Team team) in players)
        {
            int free = Array.FindIndex(slots, s => s.Team == team && s.Kind != SlotKind.Player);
            if (free < 0) free = Array.FindIndex(slots, s => s.Kind != SlotKind.Player);
            if (free >= 0) slots[free] = slots[free] with { Kind = SlotKind.Player, Peer = peer, Name = name };
        }
        return Casting.Deal(slots, look ?? (_ => Characters.Of(GameSettings.Look).Kind));
    }

    public override void _Ready()
    {
        Effects = new Effects();
        Effects.Setup(this);
        AddChild(Effects);
        Drops = new Drops { Name = "Yerdekiler" };
        Drops.Setup(this, _net);
        AddChild(Drops);
        Grenades = new Grenades { Name = "Bombalar" };
        Grenades.Setup(this, _net);
        AddChild(Grenades);

        int me = _net is { Active: true } ? _net.MyPeer : 1;
        foreach (Slot slot in _slots)
        {
            bool local = slot.Kind == SlotKind.Player && slot.Peer == me;
            var soldier = new Soldier();
            // Deathmatch'te takım yalnız görünüştür: her ekranda kendin mavi, bütün rakipler kırmızı.
            soldier.Setup(this, slot.Id, !Settings.Solo ? slot.Team : local ? Team.Blue : Team.Red, slot.Name, local);
            soldier.Look = slot.Look;
            AddChild(soldier);
            _soldiers.Add(soldier);
            if (local)
            {
                LocalSoldier = soldier;
                Player = new PlayerController();
                Player.Setup(this, soldier);
                soldier.AddChild(Player);
            }
            Drive(soldier, slot);
        }
        if (Authority) _ = Tactics; // Botsuz başlayan maçta ayrılanın yerine bot gelirse yollar maç ortasında hesaplanmasın.
        if (_zones.Length > 0) AddChild(new ZoneFlags(_zones) { Name = "Bayraklar" });
        if (Settings.Solo) _openSpawns = OpenSpawns.Find(Map);
        Damaged += Advice.Note;
        Effects.BuildSkills();
        if (Authority) foreach (Soldier soldier in _soldiers) Respawn(soldier);
    }

    /// <summary>Botların seviyesini maç sürerken değiştirir.</summary>
    public void SetDifficulty(Difficulty difficulty)
    {
        Settings.Difficulty = difficulty;
        foreach (BotController bot in _bots.Values) bot.Level = difficulty;
    }

    /// <summary>Askeri kimin yürüteceğini kurar: bot, bu bilgisayardaki oyuncu ya da ağdaki oyuncu.</summary>
    private void Drive(Soldier soldier, Slot slot)
    {
        soldier.DisplayName = slot.Name;
        soldier.IsBot = slot.Kind == SlotKind.Bot;
        soldier.Look = slot.Look;
        if (!Settings.Solo) soldier.Team = slot.Team;
        soldier.Active = slot.Kind != SlotKind.Empty;
        soldier.Remote = !soldier.IsLocal && (!Authority || slot.Kind == SlotKind.Player);
        soldier.Clock = !soldier.Remote ? null : Authority ? _net!.ClockOf(slot.Peer) : _net!.HostClock;
        soldier.Buffer.Clear();

        if (_bots.Remove(soldier, out BotController? old)) old.QueueFree();
        if (!Authority || slot.Kind != SlotKind.Bot) return;
        var bot = new BotController();
        bot.Setup(this, soldier, Settings.Difficulty);
        soldier.AddChild(bot);
        _bots[soldier] = bot;
    }

    public override void _PhysicsProcess(double delta)
    {
        _tick++;
        _sending.Step(Net.Now, delta);
        if (!Over) StepSkills((float)delta);
        if (_net is { Active: true } && _tick % 2 == 0) SendState();
        if (Over || !Authority) return;

        float dt = (float)delta;
        if (Warmup > 0f)
        {
            Warmup = Mathf.Max(_net is { Waiting: true } ? Mathf.Min(Warmup, WaitAt) : 0f, Warmup - dt);
            return;
        }

        TimeLeft -= dt;
        foreach (Soldier soldier in _soldiers)
        {
            if (!_respawns.TryGetValue(soldier, out float left)) continue;
            if (left - dt > 0f) _respawns[soldier] = left - dt;
            else Respawn(soldier);
        }

        _conquest?.Step(dt, _soldiers, _score, OnZone);
        int top = Settings.Solo ? _soldiers.Max(s => s.Kills) : Mathf.Max(_score[0], _score[1]);
        if (TimeLeft <= 0f || top >= Settings.ScoreLimit) Finish();
    }

    public override void _Process(double delta)
    {
        // Konuk ekranında geri sayımlar paketler arasında akıcı ilerler.
        if (Authority || Over) return;
        if (Warmup > 0f) Warmup = double.IsNegativeInfinity(_newest) ? Warmup : Mathf.Max(0f, Warmup - (float)delta); // Oda sahibi haritayı yüklerken sayım başlamaz.
        else TimeLeft -= (float)delta;
        foreach (Soldier soldier in _soldiers)
            if (_respawns.TryGetValue(soldier, out float left)) _respawns[soldier] = Mathf.Max(0f, left - (float)delta);
    }

    // ---------------------------------------------------------------- Atış ve hasar

    /// <summary>Bu bilgisayarda yürütülen bir asker ateş etti.</summary>
    public void ReportShot(ShotInfo shot, bool headshot)
    {
        Shots++;
        shot.Shooter.EndProtection();
        if (_bots.TryGetValue(shot.Shooter, out BotController? bot)) bot.OnFired();
        ShowShot(shot);
        bool enemy = shot.Victim is { } v && Hostile(v, shot.Shooter);

        if (!Authority)
        {
            // İsabet işareti beklemeden görünür; hasara oda sahibi karar verir.
            if (enemy && shot.Victim!.Alive) Damaged?.Invoke(new DamageInfo(shot.Shooter, shot.Victim, 0f, headshot && shot.Kind != WeaponKind.Knife, false, shot.Kind, Soaked: shot.Victim.Skill.Shielded ? 1f : 0f));
            _net!.SendShot(shot, enemy ? shot.Victim!.Id : -1, headshot);
            return;
        }
        _net?.QueueShot(shot);
        if (enemy) ApplyDamage(shot.Shooter, shot.Victim!, shot.Shooter.Harm(Arsenal.Of(shot.Kind), shot.From.DistanceTo(shot.To), headshot, shot.Victim!.IsLeg(shot.To)), headshot, shot.Kind);
    }

    /// <summary>
    /// Konuğun atış ve bomba sıklığı bu saatle (sn) denetlenir. Uzun karede en çok 8 fizik adımı koşar, artan süre kaybolur; konuk ise
    /// gerçek saatle ateş eder. Yalnız adımlar sayılsaydı donan oda sahibi geçerli atışı geri çevirirdi. Hızlandırılmış denemede adımlar öndedir.
    /// </summary>
    public double RateTime => Math.Max(_tick / 60.0, Net.Now - _began);

    /// <summary>Atış her bilgisayarda buradan geçer: yolundaki yetenek nesnelerine de değer.</summary>
    private void ShowShot(ShotInfo shot)
    {
        NoteShot(shot);
        ShotFired?.Invoke(shot);
        HitObjects(shot.Shooter, shot.From, shot.To, shot.Kind);
    }

    private void Refuse(Refusal reason) => _refused[(int)reason]++;

    /// <summary>Oda sahibinde: konuktan gelen atışı denetler, herkese gösterir, gerekiyorsa hasar verir. Bıçakta headshot arkadan vuruş demektir.</summary>
    public void RemoteShot(int peer, Vector3 from, Vector3 to, Vector3 normal, bool hitWorld, int victimId, bool headshot, WeaponKind kind)
    {
        Soldier? shooter = SoldierOf(peer);
        if (shooter is null || Frozen) return;
        if (!shooter.Alive) { LateShots++; return; }
        Soldier? victim = victimId >= 0 && victimId < _soldiers.Count ? _soldiers[victimId] : null;

        // Atış hızı denetimi: paketler toplu gelebildiği için küçük bir birikime izin verilir.
        WeaponSpec gun = Arsenal.Of(kind);
        double now = RateTime, next = Math.Max(_shotBudget.GetValueOrDefault(shooter), now - Mathf.Min(gun.FireInterval * 8f, 0.75f));
        if (next > now + gun.FireInterval) { Refuse(Refusal.Rate); return; }
        if (!shooter.Fits(from)) { Refuse(Refusal.Place); return; }
        if (!shooter.Carries(gun.Kind)) { Refuse(Refusal.Unarmed); return; }
        if ((gun.Melee ? shooter.Skill.BarsBlade : shooter.Skill.BarsShot) || shooter.Skill.Set.Barred(shooter, gun.Kind)) { Refuse(Refusal.Locked); return; }
        if (!Knife.Reaches(shooter, gun, from, to)) { Refuse(Refusal.Reach); return; }
        _shotBudget[shooter] = next + gun.FireInterval * 0.9f;

        Shots++;
        shooter.EndProtection();
        var shot = new ShotInfo(shooter, from, to, normal, victim, hitWorld, gun.Kind);
        ShowShot(shot);
        _net?.QueueShot(shot);
        if (victim is null || !Hostile(victim, shooter) || !victim.Alive) return;

        // Konuk rakibi biraz geçmişten görür; rakip yakın geçmişte orada mıydı ve arada duvar var mı?
        if (!victim.WasNear(to, Soldier.Radius + 0.74f, 45)) { Refuse(Refusal.Target); return; }
        if (!ClearShot(from, to)) { Refuse(Refusal.Wall); return; }
        if (gun.Kind == WeaponKind.Cutter) headshot = false;
        else if (gun.Melee) headshot = shooter.Slaps || headshot && Knife.Behind(from, victim, Knife.LagArc); // Tokat her yandan öldürür; konuğun elinde ne olduğunu oda sahibi bilir.
        ApplyDamage(shooter, victim, shooter.Harm(gun, from.DistanceTo(to), headshot, victim.IsLeg(to)), headshot, gun.Kind);
    }

    private readonly PhysicsRayQueryParameters3D _ray = new() { CollisionMask = Layers.World };

    /// <summary>Deathmatch doğuşunda bir seferde yüzlerce kez sorulur; soru yeniden kullanılır, yanıt hemen bırakılır.</summary>
    private bool ClearShot(Vector3 from, Vector3 to)
    {
        (_ray.From, _ray.To) = (from, to);
        using Godot.Collections.Dictionary hit = GetWorld3D().DirectSpaceState.IntersectRay(_ray);
        return hit.Count == 0 || hit["position"].AsVector3().DistanceTo(to) < 0.6f;
    }

    /// <summary>kind: vuran silah; verilmezse saldıranın elindekidir. cause: silah mı, patlama ya da ateş mi?</summary>
    /// <summary>side: bombanın atıldığı andaki takım; atan sonradan takım değiştirdiyse sayı eski takımına yazılır.</summary>
    public void ApplyDamage(Soldier attacker, Soldier victim, float amount, bool headshot, WeaponKind? kind = null, DamageCause cause = DamageCause.Weapon, Team? side = null)
    {
        if (!Authority || Over || !victim.Alive || victim.Protected) return;
        WeaponKind with = kind ?? attacker.Weapon.Kind;
        float soaked = 0f;
        if (Skills.On) amount = Weigh(attacker, victim, amount, with, cause, out soaked);
        if (amount > 0f || soaked <= 0f) victim.Wounds.Add(attacker, Mathf.Min(amount, victim.Health));
        headshot &= with != WeaponKind.Knife; // Arkadan bıçaklamanın kafayla ilgisi yok.
        bool fatal = (amount > 0f || soaked <= 0f) && victim.TakeDamage(amount, cause == DamageCause.Weapon ? Slap.Push(attacker, victim, with) : attacker.GlobalPosition);
        if (Skills.On && amount > 0f && victim.Alive) victim.Skill.Hurt();
        if (cause == DamageCause.Weapon) Hits++;
        if (headshot) Headshots++;
        if (fatal) Count(attacker, victim, side ?? attacker.Team);
        Damaged?.Invoke(new DamageInfo(attacker, victim, amount, headshot, fatal, with, Cause: cause, Soaked: soaked));
        _net?.SendDamage(attacker.Id, victim.Id, amount, headshot, fatal, victim.Health, with, cause, soaked);
        if (fatal) CountAssists(attacker, victim, side ?? attacker.Team);
        if (fatal) Drops.Leave(victim);
    }

    private void Count(Soldier attacker, Soldier victim, Team side)
    {
        victim.Deaths++;
        _respawns[victim] = RespawnTime;
        if (attacker == victim) return;
        attacker.Kills++;
        Weapon gun = attacker.Weapon.Spec.Melee ? attacker.Main : attacker.Weapon; // Bıçakla vuran, ana silahına mermi alır.
        gun.AddReserve(gun.Spec.MagazineSize);
        if (Authority) RewardKill(attacker, victim);
        if (Authority && Settings.KillsScore) _score[(int)side]++;
    }

    // ---------------------------------------------------------------- Bölgeler

    private void OnZone(ZoneChange change)
    {
        int[] helpers = change.Owner is null ? [] : [.. _soldiers.Where(s => s.Alive && s.Team == change.By && change.Zone.Contains(s.GlobalPosition)).Select(s => s.Id)];
        foreach (int id in helpers)
        {
            _soldiers[id].Captures++;
            _soldiers[id].Skill.AddCharge(SkillTable.PerZone);
        }
        _net?.SendZone(change.Zone.Index, change.Owner is { } owner ? (int)owner : -1, (int)change.By, helpers);
        ZoneChanged?.Invoke(change);
    }

    /// <summary>Botların haritaya dağılımı; maç kurulurken hazırlanır.</summary>
    public BotTactics Tactics => _tactics ??= new BotTactics(this);
    private BotTactics? _tactics;

    /// <summary>Bu bölgeye yönelmiş takım arkadaşı bot sayısı (soran hariç).</summary>
    public int BotsHeadingTo(Zone zone, BotController asking, Team team)
    {
        int count = 0;
        foreach ((Soldier soldier, BotController bot) in _bots)
            if (bot != asking && soldier.Team == team && soldier.Alive && bot.Objective == zone) count++;
        return count;
    }

    // ---------------------------------------------------------------- Silah seçimi

    /// <summary>Asker silahını hemen değiştirebilir mi? Kendi doğuş bölgesinde; Deathmatch'te doğduktan hemen sonra.</summary>
    public bool CanSwapWeapon(Soldier soldier) => soldier.Alive && !Over && (Warmup > 0f || (Settings.Solo ? soldier.Age < SwapTime : Map.AtBase(soldier.Team, soldier.GlobalPosition)));

    /// <summary>Oyuncunun seçimi: doğuş bölgesinde hemen, sahada bir sonraki doğuşta geçerli olur. look: silahta desen, bıçakta biçim.</summary>
    public void ChooseWeapon(WeaponKind kind, byte look = 0)
    {
        if (!Arsenal.Shown(kind) || Loadout.Read(GameSettings.Gear.With(kind, look).Pack()) is not { } gear) return;
        GameSettings.Gear = gear;
        _net?.SendChoice(gear);
        if (LocalSoldier is { } me && CanSwapWeapon(me)) me.Give(kind, gear.In(Arsenal.Of(kind).Slot).Look);
    }

    // ---------------------------------------------------------------- Doğuş

    private void Respawn(Soldier soldier)
    {
        _respawns.Remove(soldier);
        if (!soldier.Active) return;
        Vector3 spot = Settings.Solo ? PickOpenSpawn(soldier) : PickSpawn(soldier);
        Place(soldier, spot, Settings.Solo ? YawInto(spot) : Map.SpawnYaw(soldier.Team));
        _net?.SendSpawn(soldier);
    }

    /// <summary>Test: askeri verilen yerde yeniden doğurur (ağda herkese bildirilir).</summary>
    public void Teleport(Soldier soldier, Vector3 spot, float yaw)
    {
        _respawns.Remove(soldier);
        Place(soldier, spot, yaw);
        _net?.SendSpawn(soldier);
    }

    /// <summary>Askeri bu bilgisayardaki bir bot mu yönetiyor?</summary>
    public bool HasBot(Soldier soldier) => _bots.ContainsKey(soldier);

    private void Place(Soldier soldier, Vector3 spot, float yaw, CharacterKind? born = null)
    {
        soldier.Born = born ?? soldier.Look;
        bool driven = _bots.TryGetValue(soldier, out BotController? bot);
        if (driven) soldier.Arm(bot!.PickGear());
        else if (soldier.IsLocal) soldier.Arm(GameSettings.Gear);
        else if (Authority) soldier.Arm(ChoiceOf(soldier));
        soldier.Spawn(spot, yaw);
        if (driven) bot!.OnSpawn(yaw);
        else if (soldier.IsLocal) Player?.OnSpawn(yaw);
    }

    /// <summary>
    /// Kendi bölgesinde, rakiplerden uzak ve boş bir nokta seçer. Yetenekler açıkken, 20 metresinde ya da görüş hattında rakip olan nokta elenir;
    /// hepsi elenirse yalnız puana bakılır.
    /// </summary>
    private Vector3 PickSpawn(Soldier soldier)
    {
        IReadOnlyList<Vector3> spots = Map.SpawnsOf(soldier.Team);
        if (Skills.On && spots.Where(p => !Watched(soldier, p)).ToArray() is { Length: > 0 } calm) spots = calm;
        Vector3 best = spots[0];
        float bestScore = float.MinValue;
        foreach (Vector3 spot in spots)
        {
            float score = _rng.Randf() * 14f;
            foreach (Soldier other in _soldiers)
            {
                if (other == soldier || !other.Alive) continue;
                float distance = other.GlobalPosition.DistanceTo(spot);
                if (distance < 1.5f * Soldier.Scale) score -= 1000f;
                else if (other.Team != soldier.Team) score -= Mathf.Max(0f, 30f - distance) * 2f;
            }
            if (score <= bestScore) continue;
            bestScore = score;
            best = spot;
        }
        return best;
    }

    /// <summary>Bu doğuş noktası dolu mu, bir rakip çok mu yakın ya da orayı görebiliyor mu? Baktığı yön sayılmaz, dönmesi bir an sürer.</summary>
    private bool Watched(Soldier soldier, Vector3 spot)
    {
        foreach (Soldier other in _soldiers)
            if (other != soldier && other.Alive && (other.GlobalPosition.DistanceTo(spot) is var far && far < 1.5f * Soldier.Scale || Hostile(soldier, other) && (far < SkillTable.SpawnCalm || ClearShot(other.EyePosition, spot + Vector3.Up * 1.4f * Soldier.Scale)))) return true;
        return false;
    }

    /// <summary>
    /// Deathmatch: rakiplerin uzağında kalan ve görülmeyen yerlerden rastgele biri; son doğduğu yerin çevresi seçilmez.
    /// Harita o an çok kalabalıksa en az kötü yer alınır.
    /// </summary>
    private Vector3 PickOpenSpawn(Soldier soldier)
    {
        var safe = new List<Vector3>();
        bool again = _lastSpawns.TryGetValue(soldier, out Vector3 last);
        Vector3 best = _openSpawns[0];
        float bestScore = float.MinValue;
        foreach (Vector3 spot in _openSpawns)
        {
            float score = _rng.Randf() * 12f, nearest = 45f, seen = 0f;
            foreach (Soldier other in _soldiers)
            {
                if (other == soldier || !other.Alive) continue;
                float distance = other.GlobalPosition.DistanceTo(spot);
                nearest = Mathf.Min(nearest, distance);
                // Bir rakibin baktığı yer en kötüsüdür; arkası dönük ya da uzaktaysa zararı azdır.
                if (distance > 60f || !ClearShot(other.EyePosition, spot + Vector3.Up * 1.4f * Soldier.Scale)) continue;
                bool facing = Mathf.Abs(Mathf.AngleDifference(other.Cmd.Yaw, Mathf.Atan2(other.GlobalPosition.X - spot.X, other.GlobalPosition.Z - spot.Z))) < 1.25f;
                seen += (70f - distance) * (facing ? 1f : 0.35f);
            }
            if (seen <= 0f && nearest >= 12f && (!again || spot.DistanceTo(last) > 18f)) safe.Add(spot);
            score += nearest - seen - (nearest < 2f ? 10000f : nearest < 8f ? (8f - nearest) * 40f : 0f);
            if (score <= bestScore) continue;
            bestScore = score;
            best = spot;
        }
        if (safe.Count > 0) best = safe[_rng.RandiRange(0, safe.Count - 1)];
        return _lastSpawns[soldier] = best;
    }

    /// <summary>Doğan askeri duvara değil, haritanın ortasına giden yola baktırır.</summary>
    private float YawInto(Vector3 spot)
    {
        Vector3 goal = Map.HotSpots.MaxBy(p => Mathf.Min(p.DistanceTo(spot), 30f) + _rng.Randf());
        float left = 5f;
        Vector3 from = spot;
        foreach (Vector3 next in NavigationServer3D.MapGetPath(Map.NavigationMap, spot, goal, true))
        {
            left -= from.DistanceTo(next);
            from = next;
            if (left <= 0f) break;
        }
        Vector3 way = from - spot;
        return OpenYaw(spot, new Vector2(way.X, way.Z).Length() < 0.5f ? _rng.Randf() * Mathf.Tau : Mathf.Atan2(-way.X, -way.Z));
    }

    /// <summary>İstenen yönün önü duvarsa ona en yakın açık yön. Yol hemen köşeden dönüyorsa asker duvara bakarak doğmasın.</summary>
    private float OpenYaw(Vector3 spot, float yaw)
    {
        const float clear = 4f;
        Vector3 eye = spot + Vector3.Up * 1.6f * Soldier.Scale;
        float best = yaw, longest = 0f;
        for (int i = 0; i < 16; i++)
        {
            float turned = yaw + (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * Mathf.Tau / 16f;
            var ray = PhysicsRayQueryParameters3D.Create(eye, eye + new Basis(Vector3.Up, turned) * Vector3.Forward * clear, Layers.World);
            Godot.Collections.Dictionary hit = Map.GetWorld3D().DirectSpaceState.IntersectRay(ray);
            float free = hit.Count == 0 ? clear : eye.DistanceTo((Vector3)hit["position"]);
            if (free <= longest + 0.05f) continue;
            (best, longest) = (turned, free);
            if (free >= clear) break;
        }
        return best;
    }

    private void Finish()
    {
        // Deathmatch'te kişisel puan eşitse az ölen kazanır; o da eşitse berabere.
        Soldier? champion = Settings.Solo && Ranked.FirstOrDefault() is { } first && _soldiers.Count(s => s.Active && RankOf(s) == 1) == 1 ? first : null;
        _net?.SendFinish(_score[0], _score[1], champion?.Id ?? -1);
        End(champion);
    }

    private void End(Soldier? champion)
    {
        Over = true;
        ClearSkills();
        Champion = champion;
        Winner = Settings.Solo || _score[0] == _score[1] ? null : _score[0] > _score[1] ? Team.Blue : Team.Red;
        Ended?.Invoke();
    }

    // ---------------------------------------------------------------- Ağ: ortak

    /// <summary>Bir saatin bu fizik karesindeki oynatma zamanı (aynı karede hep aynı değer).</summary>
    public double RenderTime(StreamClock clock)
    {
        ulong tick = Engine.GetPhysicsFrames();
        if (_render.TryGetValue(clock, out var ready) && ready.Tick == tick) return ready.Time;
        double time = clock.Advance(Net.Now, GetPhysicsProcessDeltaTime());
        _render[clock] = (tick, time);
        return time;
    }

    public Soldier? SoldierOf(int peer)
    {
        int i = Array.FindIndex(_slots, s => s.Kind == SlotKind.Player && s.Peer == peer);
        return i < 0 ? null : _soldiers[i];
    }

    private void SendState()
    {
        if (!Authority)
        {
            if (LocalSoldier is { Alive: true } me) _net!.SendMine(_sending.Time, me.Capture(), Drops.Mine(me));
            return;
        }
        var snapshot = new Snapshot { Time = _sending.Time, TimeLeft = TimeLeft, Warmup = Warmup, Blue = _score[0], Red = _score[1] };
        foreach (Zone z in _zones) snapshot.Areas.Add(new Snapshot.Area(z.Owner, z.Contested, z.Progress));
        foreach (Soldier s in _soldiers)
            snapshot.Soldiers.Add(new Snapshot.Entry((byte)s.Id, s.Alive, (byte)Mathf.Clamp(Mathf.CeilToInt(s.Health), 0, 255), s.Alive ? s.Capture() : new SoldierState { Life = s.Life }, (byte)s.Skill.Bits));
        _net!.SendSnapshot(snapshot);
    }

    // ---------------------------------------------------------------- Ağ: oda sahibi

    /// <summary>Konuğun yolladığı kendi asker durumu.</summary>
    public void RemoteState(int peer, double time, SoldierState state, Carried gun)
    {
        if (SoldierOf(peer) is not { Alive: true } soldier || state.Life != soldier.Life) return;
        soldier.ShowClaimed(state.Weapon, state.Look, time);
        soldier.Buffer.Add(time, state);
        WatchPace(soldier, time, state.Position);
        Drops.Report(soldier, time, state.Position, gun);
    }

    /// <summary>Konuk yerdeki bir silahı istiyor.</summary>
    public void RemoteTake(int peer, int drop)
    {
        if (SoldierOf(peer) is { } soldier) Drops.Give(soldier, drop);
    }

    /// <summary>Maç sürerken gelen oyuncu bir botun yerini alır.</summary>
    public bool Seat(int peer, string name, Team wanted)
    {
        int size = Settings.TeamSize;
        int Humans(Team t) => _slots.Count(s => s.Team == t && s.Kind == SlotKind.Player);
        if (Humans(wanted) >= size) wanted = wanted == Team.Blue ? Team.Red : Team.Blue;
        int i = Array.FindIndex(_slots, s => s.Team == wanted && s.Kind != SlotKind.Player);
        if (i < 0) return false;
        Change(_slots[i] with { Kind = SlotKind.Player, Peer = peer, Name = name });
        return true;
    }

    /// <summary>Ayrılan oyuncunun yerine bot geçer (ya da yer boşalır).</summary>
    public void Unseat(int peer)
    {
        if (!Authority || SoldierOf(peer) is not { } soldier) return;
        Change(_slots[soldier.Id] with { Kind = Settings.FillWithBots ? SlotKind.Bot : SlotKind.Empty, Peer = 0, Name = Names.Bots[soldier.Id % Names.Bots.Length] });
    }

    private void Change(Slot slot)
    {
        _slots[slot.Id] = slot = Cast(slot);
        Soldier soldier = _soldiers[slot.Id];
        soldier.Kills = soldier.Deaths = soldier.Captures = 0;
        ForgetAssists(soldier);
        if (soldier.Alive) soldier.Die(soldier.GlobalPosition);
        soldier.Skill.Reset();
        soldier.Skill.ForgetRequests();
        Drive(soldier, slot);
        Drops.Forget(soldier);
        ForgetObjects(soldier);
        _net?.SendSlot(slot);
        if (!Over) Respawn(soldier);
    }

    /// <summary>Yeni bağlanan konuğa o anki durumu anlatır.</summary>
    public void Describe(int peer)
    {
        // Yerler önce gider: konuk haritayı yüklerken biri girmiş ya da çıkmış olabilir.
        foreach (Slot slot in _slots) _net!.SendSlot(slot, peer);
        foreach (Soldier s in _soldiers) _net!.SendTally(peer, s);
        foreach (Soldier s in _soldiers) if (s.Alive) _net!.SendSpawn(s, peer);
        Drops.Describe(peer);
        Grenades.Describe(peer);
        DescribeSkills(peer);
        if (Over) _net!.SendFinish(_score[0], _score[1], Champion?.Id ?? -1, peer);
    }

    // ---------------------------------------------------------------- Ağ: konuk

    public void ShowSnapshot(Snapshot snapshot)
    {
        if (Over) return;
        // Paketler sırasız gelebilir: eskisi süreyi, skoru ve canı geri almasın.
        bool fresh = snapshot.Time > _newest;
        if (fresh)
        {
            _newest = snapshot.Time;
            TimeLeft = snapshot.TimeLeft;
            Warmup = snapshot.Warmup;
            _score[0] = snapshot.Blue;
            _score[1] = snapshot.Red;
            for (int i = 0; i < Mathf.Min(_zones.Length, snapshot.Areas.Count); i++)
                (_zones[i].Owner, _zones[i].Contested, _zones[i].Progress) = (snapshot.Areas[i].Owner, snapshot.Areas[i].Contested, snapshot.Areas[i].Progress);
        }
        foreach (Snapshot.Entry e in snapshot.Soldiers)
        {
            if (e.Id >= _soldiers.Count) continue;
            Soldier soldier = _soldiers[e.Id];
            if (fresh && soldier.IsLocal && snapshot.Own is { } own && e.State.Life == soldier.Life) soldier.Skill.Adopt((SkillBits)e.Skill, own);
            if (!soldier.Alive || e.State.Life != soldier.Life) continue;
            if (!e.Alive)
            {
                // Ölüm mesajı yolda kaybolup gecikse de rakip ayakta kalmasın; kimin vurduğu mesajla gelir.
                if (fresh && !soldier.IsLocal) soldier.Die(soldier.GlobalPosition);
                continue;
            }
            if (fresh) soldier.SetHealth(e.Health);
            if (fresh) soldier.Skill.Shown = (SkillBits)e.Skill;
            if (!soldier.Remote) continue;
            if (fresh) soldier.Show(e.State.Weapon, e.State.Look);
            soldier.Buffer.Add(snapshot.Time, e.State);
        }
        foreach (Snapshot.Shot s in snapshot.Shots)
        {
            if (s.Shooter >= _soldiers.Count || _soldiers[s.Shooter].IsLocal) continue;
            Soldier shooter = _soldiers[s.Shooter];
            if (Arsenal.Of(s.Kind) is { Pellets: > 1 } gun) ShowBlast(shooter, gun.Kind, s.From, Blast.Trace(shooter, gun, s.From, (s.To - s.From).Normalized()));
            else ShowShot(new ShotInfo(shooter, s.From, s.To, s.Normal, null, s.HitWorld, s.Kind));
        }
    }

    public void ShowSpawn(int id, Vector3 position, float yaw, byte life, CharacterKind born)
    {
        if (id >= _soldiers.Count) return;
        Soldier soldier = _soldiers[id];
        _respawns.Remove(soldier);
        Place(soldier, position, yaw, born);
        soldier.AdoptLife(life);
    }

    public void ShowDamage(int attackerId, int victimId, float amount, bool headshot, bool fatal, float health, WeaponKind kind, DamageCause cause, float soaked)
    {
        if (attackerId >= _soldiers.Count || victimId >= _soldiers.Count) return;
        Soldier attacker = _soldiers[attackerId], victim = _soldiers[victimId];
        victim.SetHealth(health);
        if (fatal)
        {
            if (victim.Alive) victim.Die(cause == DamageCause.Weapon ? Slap.Push(attacker, victim, kind) : attacker.GlobalPosition);
            Count(attacker, victim, attacker.Team);
        }
        else if (victim.IsLocal && amount > 0f) victim.Skill.Hurt();
        Damaged?.Invoke(new DamageInfo(attacker, victim, amount, headshot, fatal, kind, Echo: cause == DamageCause.Weapon, cause, soaked)); // Bombanın isabetini atan da şimdi öğrenir.
    }

    public void ShowDrop(Drop drop, int owner) => Drops.Show(drop, owner >= 0 && owner < _soldiers.Count ? _soldiers[owner] : null);

    public void ShowTaken(int drop, int soldier, Carried gun)
    {
        if (soldier >= 0 && soldier < _soldiers.Count) Drops.ShowTaken(drop, _soldiers[soldier], gun);
    }

    public void ShowSlot(Slot slot)
    {
        if (slot.Id >= _slots.Length || _slots[slot.Id] == slot || ShowSide(slot) || ShowLook(slot)) return;
        _slots[slot.Id] = slot;
        Soldier soldier = _soldiers[slot.Id];
        soldier.Kills = soldier.Deaths = soldier.Captures = 0;
        ForgetAssists(soldier);
        if (soldier.Alive) soldier.Die(soldier.GlobalPosition);
        soldier.Skill.Reset();
        Drive(soldier, slot);
    }

    public void ShowTally(int id, int kills, int assists, int deaths, int captures)
    {
        if (id < 0 || id >= _soldiers.Count) return;
        (_soldiers[id].Kills, _soldiers[id].Assists, _soldiers[id].Deaths, _soldiers[id].Captures) = (kills, assists, deaths, captures);
    }

    public void ShowZone(int index, int owner, int by, int[] helpers)
    {
        if (index < 0 || index >= _zones.Length || Over) return;
        Zone zone = _zones[index];
        zone.Owner = owner < 0 ? null : (Team)owner;
        foreach (int id in helpers) if (id >= 0 && id < _soldiers.Count) _soldiers[id].Captures++;
        ZoneChanged?.Invoke(new ZoneChange(zone, zone.Owner, (Team)by));
    }

    public void ShowFinish(int blue, int red, int champion)
    {
        if (Over) return;
        _score[0] = blue;
        _score[1] = red;
        End(champion >= 0 && champion < _soldiers.Count ? _soldiers[champion] : null);
    }
}
