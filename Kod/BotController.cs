using Godot;

namespace Estergon;

/// <summary>
/// Bot beyni. Görür, duyar, tepki süresi kadar bekler, nişanını yavaşça oturtur ve kısa seriler atar.
/// Duvar arkasını bilmez: hedefi yalnızca görüş hattı açıkken takip eder.
/// Kapmacada takımca paylaşarak bölgelere gider, bölge alınana kadar içinde kalır.
/// Nereye gideceğini BotTactics söyler: takım haritaya oradan dağılır. Huyu (BotCharacter) seviyenin sayılarını kendine göre çeker.
/// </summary>
public partial class BotController : Node
{
    /// <summary>Hatalar derecedir; NearMiss metredir, yakında da ıskalatır (derece yakında birkaç santim eder). CloseChance: mermisi bitince tabancaya ya da bıçağa sarılma olasılığı.</summary>
    private readonly record struct Skill(float Reaction, float BaseError, float FirstError, float NearMiss, float TurnSpeed, float BurstPause, float HeadChance, float CloseChance);

    /// <summary>En az ve en çok farkındalıktaki görüş uzaklığı, görüş yarı açısı (derece), atış ve ayak sesi uzaklığı, fark etme gecikmesi (sn).</summary>
    private static readonly (Vector2 Sight, Vector2 Angle, Vector2 Shots, Vector2 Steps, Vector2 Notice) Senses = (new(52f, 68f), new(48f, 70f), new(18f, 38f), new(5f, 15f), new(0.42f, 0f));

    private readonly RandomNumberGenerator _rng = new();
    private readonly WorldRay _ray = new();
    private Match _match = null!;
    private Soldier _soldier = null!;
    private Skill _skill;

    private Soldier? _target;
    private bool _aimHead;
    private float _visibleFor, _lostFor;
    private Vector3 _lastSeen;
    private Vector2 _error, _errorGoal;
    private float _errorTimer;
    private int _burstLeft;
    private float _burstPause;
    private float _think;

    private Vector3[] _path = [];
    private int _pathIndex;
    private Vector3 _goal;
    private float _repath, _wait;
    private bool _investigating;
    private Vector3? _watch;
    private Zone? _kept; // Nöbet kararı verilmiş bölge

    private BotTactics _tactics = null!;
    private Vector3[] _stops = []; // Uğranacak yerler; sonuncusu hedeftir
    private int _stop;
    private Vector3 _pathGoal;
    private Team _team; // Planın yapıldığı takım
    private bool _press; // Uzaktaki rakibe ateş ederken ilerliyor
    private float _heard; // Yeni bir sesin peşine gidebilmek için kalan süre
    private float _roomTimer;
    private bool _roomRight, _roomLeft; // Yanlarda açılacak yer var mı
    private Difficulty _level;
    private float _noticing; // Görüş alanındaki rakibin fark edilmeyi beklediği süre
    private Vector3 _glimpse; // Fark etmeye başladığı rakibin yeri
    private float _listen, _slideRest;
    private bool _slide;
    private bool _clear; // Önü düz ve uzun: burada kayabilir
    private Vector3? _ahead; // Varınca gözleyeceği yer

    private float _holdLeft; // Kendi bölgesinde nöbet süresi

    private float _strafe, _strafeTimer;
    private float _stuckTimer;
    private Vector3 _stuckFrom;
    private float _jumpFor;
    private float _apart; // Kümeden saptıktan sonra yeniden sapmadan geçecek süre
    private float _yaw, _pitch;

    /// <summary>Kapmacada gittiği ya da tuttuğu bölge.</summary>
    public Zone? Objective { get; private set; }
    public Soldier Soldier => _soldier;
    /// <summary>Üsten çıkarken kullandığı yol (BotRoutes.Lanes sırası); yolda değilse -1.</summary>
    public int Lane { get; private set; } = -1;
    public int LastLane { get; private set; } = -1;
    /// <summary>Varacağı yer; takım buna bakarak dağılır.</summary>
    public Vector3 Destination => _investigating || _stops.Length == 0 ? _goal : _stops[^1];

    /// <summary>Huyu; maç boyunca değişmez.</summary>
    public BotCharacter Character { get; private set; } = null!;

    /// <summary>Daha kendi üssünün önünde.</summary>
    private bool Behind => !_match.Settings.Solo && _match.Map.Advance(_team, _soldier.GlobalPosition) < 0.33f;

    /// <summary>Hedef bölgenin içinde ve bölge henüz tam bizim değil.</summary>
    private bool Capturing => Objective is { } zone && !zone.Safe(_soldier.Team) && zone.Contains(_soldier.GlobalPosition);

    /// <summary>Denemeler: aynı numaralı bot her maçta aynı zarları atar; ayrı ayrı sayılacak denemelerde zarı değişir.</summary>
    public void Reseed(ulong seed) => _rng.Seed = seed;

    public void Setup(Match match, Soldier soldier, Difficulty difficulty)
    {
        _match = match;
        _soldier = soldier;
        _rng.Seed = (ulong)(31337 + soldier.Id * 6151);
        _tactics = match.Tactics;
        _team = soldier.Team;
        Character = _tactics.CharacterOf(soldier);
        Level = difficulty;
        _think = _rng.Randf() * 0.15f;
    }

    public string Doing => _target is not null ? "savas" : _wait > 0f ? "bekle" : _investigating ? "ara" : "git";

    /// <summary>Botun seviyesi; maç sürerken de değişebilir.</summary>
    public Difficulty Level
    {
        get => _level;
        set
        {
            _level = value;
            Skill common = value switch
            {
                Difficulty.Easy => new Skill(0.95f, 3.3f, 9f, 0.65f, 3.0f, 0.95f, 0.02f, 0.3f),
                Difficulty.Hard => new Skill(0.22f, 0.55f, 2.4f, 0f, 10f, 0.2f, 0.3f, 1f),
                _ => new Skill(0.6f, 1.45f, 5.2f, 0.5f, 5.6f, 0.45f, 0.10f, 0.7f),
            };
            _nerve = value switch { Difficulty.Easy => (0.15f, 25f), Difficulty.Hard => (0.65f, 8f), _ => (0.45f, 14f) };
            _skill = common with
            {
                Reaction = common.Reaction * Character.Reaction, BaseError = common.BaseError * Character.Aim, FirstError = common.FirstError * Character.Aim,
                NearMiss = common.NearMiss * Character.Aim, TurnSpeed = common.TurnSpeed * Mathf.Lerp(0.88f, 1.18f, Character.Moves), HeadChance = common.HeadChance / Character.Aim,
            };
        }
    }

    public override void _Ready()
    {
        ProcessPhysicsPriority = -1;
        _match.ShotFired += OnShotHeard;
        _match.Damaged += OnDamaged;
        _tactics.Join(this);
    }

    public override void _ExitTree()
    {
        _match.ShotFired -= OnShotHeard;
        _match.Damaged -= OnDamaged;
        _tactics.Leave(this);
    }

    private WeaponKind? _lastGun;

    /// <summary>Her doğuşta silah seçer: huyunun sevdiği ya da herhangi biri (BotGuns), ama bir öncekini değil. Tabancası ve bıçağı da rastgeledir.</summary>
    public Loadout PickGear()
    {
        WeaponKind kind = BotGuns.Pick(Character.Style, _lastGun, _rng);
        _lastGun = kind;
        return new Loadout(kind, Skin(), BotGuns.PickPistol(_rng), Skin(), (byte)Looks.Knives[_rng.RandiRange(0, Looks.Knives.Count - 1)]);
    }

    /// <summary>Üç silahtan biri desenlidir.</summary>
    private byte Skin() => (byte)Mathf.Max(0, _rng.RandiRange(2 - 2 * GunSkins.Count, GunSkins.Count - 1));

    public void OnSpawn(float yaw)
    {
        _yaw = yaw;
        _pitch = 0f;
        _target = null;
        _path = [];
        _investigating = false;
        _wait = _rng.Randf() * 0.15f; // Doğunca oyalanmaz.
        _stuckFrom = _soldier.GlobalPosition;
        _stuckTimer = 0f;
        Reconsider();
    }

    /// <summary>Elindeki işi bırakıp yeni bir plan yapar: doğunca ve takımı değişince.</summary>
    public void Reconsider()
    {
        _team = _soldier.Team;
        _target = null;
        _investigating = _press = false;
        _holdLeft = _heard = _noticing = 0f;
        _watch = null;
        _kept = null;
        Objective = null;
        ForgetBombs();
        Take(_tactics.Next(this, fresh: true));
    }

    private void Take(BotPlan plan)
    {
        (_stops, _stop, Lane, Objective) = (plan.Stops, 0, plan.Lane, plan.Objective);
        if (Lane >= 0) LastLane = Lane;
        _goal = _stops[0];
        _ahead = plan.Watch;
        _path = [];
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_soldier.Alive || _match.Frozen) return;
        float dt = (float)delta;
        if (_team != _soldier.Team) Reconsider(); // Maç içinde takım değiştirdi.

        _heard -= dt;
        _think -= dt;
        if (_think <= 0f)
        {
            _think = 0.12f;
            LookForTarget();
            ThinkBombs(0.12f);
            if (Skills.On) BreakTea();
            Listen();
            if (Skills.On) HearEcho();
        }

        var cmd = new SoldierCommand();
        if (!Dazed(dt, ref cmd) && !Lobbing(dt, ref cmd) && !LookingAway(dt))
        {
            // Üsteyken uzaktaki rakiple atışmaz, yoluna koşar.
            if (_target is { } rival && !(rival.GlobalPosition.DistanceTo(_soldier.GlobalPosition) > 22f && _tactics.AtHome(_soldier))) Fight(dt, ref cmd);
            else if (_target is not null || !Shun(dt, ref cmd)) Travel(dt, ref cmd);
        }
        AvoidFire(ref cmd);

        _jumpFor -= dt;
        cmd.Jump = _jumpFor > 0f;
        cmd.Yaw = _yaw;
        cmd.Pitch = _pitch;
        KeepCutter(ref cmd);
        if (Skills.On) Sneak(dt, ref cmd);
        if (Skills.On) ThinkSkills(dt, ref cmd);
        _soldier.Cmd = cmd;
    }

    // ---------------------------------------------------------------- Algı

    private void LookForTarget()
    {
        if (_target is { Alive: false }) _target = null;
        if (_match.Grenades.Blinded(_soldier)) return;

        Soldier? best = null;
        float bestScore = float.MaxValue;
        foreach (Soldier other in _match.Soldiers)
        {
            if (!other.Alive || !_match.Hostile(_soldier, other)) continue;
            float distance = _soldier.EyePosition.DistanceTo(other.ChestPosition);
            if (distance > Sense(Senses.Sight) || !InView(other, distance)) continue;
            float score = other == _target ? distance * 0.6f : distance; // Hedefi boş yere değiştirme.
            if (other.Protected) score += 60f; // Yeni doğanı ancak başka hedef yoksa gözler.
            else if (Skills.On && other.Cutting && distance < CutterFear) score -= 30f; // Üstüne gelen keski her hedeften önce gelir.
            if (score >= bestScore || !CanSee(other)) continue; // Işın pahalıdır, en son bakılır.
            bestScore = score;
            best = other;
        }

        if (best is null)
        {
            _noticing = Mathf.Max(0f, _noticing - 0.12f);
            if (_target is null) return;
            _lostFor += 0.12f;
            _visibleFor = 0f;
            if (_lostFor < 0.9f) return;
            _tactics.Report(_soldier, _lastSeen, 2f);
            Investigate(_lastSeen);
            _target = null;
            FlushOut(_lastSeen);
            return;
        }

        if (best != _target)
        {
            // Farkındalığı düşük bot, görüş alanındaki rakibi hemen ayırt edemez; dibindekini herkes görür.
            _glimpse = best.GlobalPosition;
            if (_target is null && (_noticing += 0.12f) < Sense(Senses.Notice) && best.GlobalPosition.DistanceTo(_soldier.GlobalPosition) > 7f) return;
            _target = best;
            _visibleFor = 0f;
            _aimHead = _rng.Randf() < _skill.HeadChance;
            _burstLeft = 0;
            _burstPause = 0f;
            _error = RandomError(_skill.FirstError);
        }
        _lostFor = 0f;
        _lastSeen = best.GlobalPosition;
    }

    private bool InView(Soldier other, float distance)
    {
        if (other == _target || distance < 3.5f) return true;
        // Kesme sesi yerini ele verir; keskiyle koşan da avını arar, önünden geçip gitmez.
        if (Skills.On && (other.Cutting && distance < CutterHum || _soldier.Cutting && distance < CutterPrey)) return true;
        Vector3 to = other.ChestPosition - _soldier.EyePosition;
        float angle = Mathf.Abs(Mathf.AngleDifference(_yaw, YawTo(to)));
        return angle < Mathf.DegToRad(Sense(Senses.Angle));
    }

    private float Sense(Vector2 range) => Mathf.Lerp(range.X, range.Y, Character.Awareness);

    /// <summary>
    /// Saniyede iki kez: yakında koşan rakibin ayak sesini duyar, yerini kabaca kestirip takıma bildirir.
    /// Eğilen, sessiz ilerleyen, nişan alarak ağır yürüyen ya da duran duyulmaz. Bu arada baktığı yerleri de aranmış sayar.
    /// </summary>
    private void Listen()
    {
        _listen -= 0.12f;
        if (_listen > 0f) return;
        _listen = 0.5f;
        _tactics.Look(_soldier, _yaw);
        if (_target is not null) return;
        if (_tactics.Spare(this)) PickGoal(); // Bölge o yoldayken alındı; işi olan yere gider.
        _apart -= 0.5f;
        if (_wait <= 0f && _apart <= 0f && !Capturing && _tactics.Trailing(this) is > 0 and int near) StepAside(near);
        foreach (Soldier other in _match.Soldiers)
        {
            if (!other.Alive || !_match.Hostile(_soldier, other) || !Loud(other)) continue;
            float distance = other.GlobalPosition.DistanceTo(_soldier.GlobalPosition);
            if (distance > Sense(Senses.Steps) || _rng.Randf() > 0.5f) continue;
            _tactics.Report(_soldier, other.GlobalPosition, 2f + distance * 0.3f);
            Curious(other.GlobalPosition, distance);
            return;
        }
    }

    /// <summary>Sesin geldiği yere gider ya da bakar. Yeri kestirmesi farkındalığına bağlıdır; acemi bazen bambaşka yere bakar.</summary>
    private void Curious(Vector3 source, float distance)
    {
        if (_heard > 0f || _tactics.AtHome(_soldier)) return; // Her sese koşan takım tek yere yığılır.
        _heard = _rng.RandfRange(3f, 7f);
        Vector3 way = source - _soldier.GlobalPosition;
        float doubt = 1f - Character.Awareness;
        if (_rng.Randf() < doubt * 0.35f) way = way.Rotated(Vector3.Up, _rng.RandfRange(1f, 2.4f) * (_rng.Randf() < 0.5f ? -1f : 1f));
        Vector3 guess = _tactics.Routes.Beside(_soldier.GlobalPosition + way, 1f + distance * 0.3f * doubt, _rng);
        if (Objective is null && _rng.Randf() < 0.3f + 0.5f * Character.Courage) Investigate(guess);
        else _watch = guess; // Görevini bırakmaz, o yana bakar.
    }

    /// <summary>
    /// Kümenin ya da peş peşe yürüyen iki kişinin en gerisindeki bot başka bir yere sapar. Bölgeye gidiyorsa durup arayı açar;
    /// yanında iki kişi daha varsa bölgeyi onlara bırakır.
    /// </summary>
    private void StepAside(int near)
    {
        _apart = 3f;
        if (Objective is { } zone && (near < 2 || Character.Is(BotStyle.Holder) || _match.BotsHeadingTo(zone, this, _team) == 0))
        {
            _wait = _rng.RandfRange(1f, 1.8f); // Bu sırada etrafı kollar.
            return;
        }
        _investigating = false;
        Take(_tactics.Elsewhere(this));
    }

    private bool CanSee(Soldier other) => ClearLine(other.ChestPosition) || ClearLine(other.EyePosition);

    private bool ClearLine(Vector3 point)
    {
        if (_match.Grenades.Smoky(_soldier.EyePosition, point)) return false;
        _tactics.Rays++;
        return !_ray.Blocked(_soldier, _soldier.EyePosition, point);
    }

    private void OnShotHeard(ShotInfo shot)
    {
        if (Arsenal.Of(shot.Kind).Melee || !_soldier.Alive || _target is not null || !_match.Hostile(_soldier, shot.Shooter)) return;
        float distance = shot.From.DistanceTo(_soldier.GlobalPosition);
        if (distance > Sense(Senses.Shots) * Arsenal.Of(shot.Kind).Carry || _rng.Randf() > 0.25f) return;
        if (_heard <= 0f) _tactics.Report(_soldier, shot.From, 3f + distance * 0.2f);
        Curious(shot.From, distance);
    }

    private void OnDamaged(DamageInfo info)
    {
        if (info.Victim != _soldier || info.Fatal || _target is not null || info.Attacker == _soldier || info.Cause != DamageCause.Weapon) return;
        // Vurulunca o yöne döner; tepki süresi yine işler.
        _yaw = Mathf.LerpAngle(_yaw, YawTo(info.Attacker.GlobalPosition - _soldier.GlobalPosition), Mathf.Lerp(0.35f, 0.7f, Character.Awareness));
        Investigate(_tactics.Routes.Beside(info.Attacker.GlobalPosition, 4f, _rng)); // Yönü bilir, tam yerini bilmez.
        _think = Mathf.Min(_think, 0.05f);
    }

    // ---------------------------------------------------------------- Çatışma

    private void Fight(float dt, ref SoldierCommand cmd)
    {
        Soldier target = _target!;
        bool visible = _lostFor <= 0f;
        if (visible && !target.Protected) _visibleFor += dt; // Doğuş koruması biterken nişan hazır olmasın.

        Vector3 point = visible ? (_aimHead ? target.EyePosition : target.ChestPosition) : _lastSeen + Vector3.Up * 1.2f * Soldier.Scale;
        Vector3 to = point - _soldier.EyePosition;
        float distance = to.Length();

        // Hata, takip süresi uzadıkça tabana iner; hızlı hedefte büyür.
        float settle = Mathf.Exp(-_visibleFor * 1.7f);
        float size = Mathf.Lerp(_skill.BaseError, _skill.FirstError, settle) + Mathf.RadToDeg(_skill.NearMiss / Mathf.Max(distance, 4f));
        size *= (1f + target.HorizontalSpeed * 0.06f) * Soldier.Scale; // Hedef büyüdükçe hata da büyür: isabet oranı aynı kalır.
        if (distance <= 9f) size += 1.2f; // Yakında nişan almadan atar; silah sapmadığı için payı elden gelir.
        if (_soldier.Weapon.Spec.Class == GunClass.Sniper) size *= 0.6f; // Dürbünle nişan daha oturaklıdır.
        _errorTimer -= dt;
        if (_errorTimer <= 0f)
        {
            _errorTimer = _rng.RandfRange(0.15f, 0.4f);
            _errorGoal = RandomError(size);
        }
        _error = _error.Lerp(_errorGoal, 1f - Mathf.Exp(-6f * dt));

        float wantedYaw = YawTo(to) + Mathf.DegToRad(_error.X);
        float wantedPitch = PitchTo(to) + Mathf.DegToRad(_error.Y);
        TurnTowards(wantedYaw, wantedPitch, _skill.TurnSpeed, dt);

        cmd.Aim = distance > 9f;
        cmd.Slot = CloseSlot(distance);
        WeaponSpec gun = _soldier.Weapon.Spec;
        cmd.Reload = !visible && _soldier.Weapon.Magazine < gun.MagazineSize * 0.4f;

        float slack = Mathf.DegToRad(gun.Melee ? 14f : 3f);
        bool onTarget = Mathf.Abs(Mathf.AngleDifference(_yaw, wantedYaw)) < slack && Mathf.Abs(_pitch - wantedPitch) < slack && (!gun.Melee || distance < (_soldier.Cutting ? _soldier.CutReach : Knife.Reach));
        _burstPause -= dt;
        // Sinsi, kendisini görmeyen rakibe hemen ateş etmez; önce nişanı oturtur.
        bool unseen = Character.Stealth > 0.5f && distance > 8f && Mathf.Abs(Mathf.AngleDifference(target.Cmd.Yaw, YawTo(_soldier.GlobalPosition - target.GlobalPosition))) > 1.2f;
        if (visible && _visibleFor > _skill.Reaction + (unseen ? 0.6f * Character.Stealth : 0f) && onTarget && _burstPause <= 0f && !target.Protected)
        {
            if (_burstLeft <= 0) _burstLeft = BotGuns.Burst(gun, distance, _rng);
            // Keskin nişancı, dürbüne tam oturmadan ateş etmez.
            cmd.Fire = (gun.Class != GunClass.Sniper || distance < 6f || _soldier.AimAmount > 0.95f) && !BotGuns.Holds(_soldier.Weapon, distance);
        }

        // Yana kay, yakındaysa geri çekil, uzaktaysa yaklaş.
        _strafeTimer -= dt;
        if (_strafeTimer <= 0f)
        {
            // Çevik sık ve sürekli yer değiştirir, ağır olan çoğu zaman durup nişan alır.
            float moves = Character.Moves;
            _strafeTimer = _rng.RandfRange(0.5f, 1.4f) * Mathf.Lerp(1.3f, 0.6f, moves);
            _strafe = _rng.Randf() > Mathf.Lerp(0.3f, 1f, moves) ? 0f : _strafe != 0f ? -_strafe : _rng.Randf() < 0.5f ? -1f : 1f;
            _press = !Hurt && _rng.Randf() < (Behind ? 0.9f : Mathf.Lerp(0.45f, 0.95f, Character.Courage));
            _slide = _strafe != 0f && _slideRest <= 0f && distance is > 4f and < 26f && _rng.Randf() < (moves - 0.4f) * 0.7f;
        }
        (float near, float far) = BotGuns.Room(gun);
        float forward = Hurt ? 0.7f : distance > far ? -0.7f : distance < near ? 0.6f : 0f;
        cmd.Move = SafeMove(new Vector2(_strafe, forward));
        if (_slide) (cmd.Slide, _slide, _slideRest) = (cmd.Move != Vector2.Zero, false, _rng.RandfRange(4f, 9f));
        cmd.Crouch = distance > 22f && _strafe == 0f;
        // Rakibin doğuş yerinde kaldıysa (takımı değişti ya da oraya sürüklendi) ateş ederken de oradan çıkar.
        if (visible && _tactics.OffLimits(_team, _soldier.GlobalPosition) && !_tactics.OffLimits(_team, _goal)) cmd.Crouch = MoveAlongPath(_goal, dt, ref cmd, faceMovement: false);
        else if (visible && _press && !Capturing && Press(distance, dt, ref cmd)) cmd.Crouch = false;
        if (!visible && !Capturing) MoveAlongPath(_tactics.Chase(this, _lastSeen, _goal), dt, ref cmd, faceMovement: false);
        MindCutter(target, distance, visible, dt, ref cmd);
    }

    /// <summary>Yaralı ve cesareti az: çatışırken geri çekilir.</summary>
    private bool Hurt => _soldier.Health < 40f && Character.Courage < 0.55f;

    /// <summary>
    /// Uzaktaki rakibe karşı yerine çakılmaz, ateş ederek ilerler: bölgesine ya da rakibe doğru.
    /// Silahın etkili uzaklığına girince ya da rakip üssüne dayanınca durur; o zaman false döner.
    /// </summary>
    private bool Press(float distance, float dt, ref SoldierCommand cmd)
    {
        WeaponSpec gun = _soldier.Weapon.Spec;
        if (distance < Mathf.Clamp(gun.FalloffStart * 0.6f, 6f, 26f) || (gun.Class == GunClass.Sniper && _burstPause <= 0f)) return false;
        bool behind = Behind;
        Vector3 goal = Objective is not null || behind ? _goal : _tactics.Chase(this, _lastSeen, _goal);
        if (_tactics.OffLimits(_team, goal) || _tactics.OffLimits(_team, _soldier.GlobalPosition)) return false;
        Vector2 still = cmd.Move;
        if (!MoveAlongPath(goal, dt, ref cmd, faceMovement: false) && (cmd.Move.Y < 0.3f || behind))
        {
            if (behind && _burstPause > 0f) cmd.Aim = false; // İki seri arasında nişanı indirip koşar adım gider.
            return true;
        }
        cmd.Move = still; // Yol geriye götürüyor.
        return false;
    }

    /// <summary>Match, bu botun mermisi çıktığında çağırır.</summary>
    public void OnFired()
    {
        if (--_burstLeft <= 0) _burstPause = _skill.BurstPause * _rng.RandfRange(0.7f, 1.4f);
    }

    /// <summary>Çatışırken duvara ya da boşluğa doğru yürümesin.</summary>
    private Vector2 SafeMove(Vector2 move)
    {
        if (move == Vector2.Zero) return move;
        Vector3 world = new Basis(Vector3.Up, _yaw) * new Vector3(move.X, 0f, move.Y).Normalized();
        if (Capturing && !Objective!.Contains(_soldier.GlobalPosition + world * 1.2f)) return Vector2.Zero; // Bölgeden taşma.
        if (Skills.On && _match.FoamAt(_soldier, _soldier.GlobalPosition + world * 0.9f) is not null && _match.FoamAt(_soldier, _soldier.GlobalPosition) is null)
        {
            _strafe = -_strafe; // Çatışırken köpüğe kaymaz.
            return Vector2.Zero;
        }
        Vector3 ahead = _soldier.GlobalPosition + Vector3.Up * 0.5f + world * 1.1f;
        _tactics.Rays += 2;
        if (!_ray.Blocked(_soldier, _soldier.GlobalPosition + Vector3.Up * 0.5f, ahead) && _ray.Blocked(_soldier, ahead, ahead + Vector3.Down * 1.3f)) return move;
        _strafe = -_strafe;
        return Vector2.Zero;
    }

    // ---------------------------------------------------------------- Dolaşma

    private void Travel(float dt, ref SoldierCommand cmd)
    {
        // Çatışırken geçtiği durağa geri dönmez.
        while (!_investigating && _stop + 1 < _stops.Length && _soldier.GlobalPosition.DistanceTo(_stops[_stop + 1]) < _soldier.GlobalPosition.DistanceTo(_stops[_stop])) _goal = _stops[++_stop];
        cmd.Reload = _soldier.Weapon.Magazine < _soldier.Weapon.Spec.MagazineSize * 0.6f;
        if (_holdLeft > 0f) _holdLeft -= dt;
        _slideRest -= dt;
        if (_wait > 0f)
        {
            _wait -= dt;
            if (_watch is { } spot) TurnTowards(YawTo(spot - _soldier.GlobalPosition), 0f, 4.5f, dt);
            else _yaw += Mathf.Sin(_wait * 2.1f) * 0.7f * dt; // Beklerken etrafı tarar.
            cmd.Crouch = (Objective is not null || Character.Stealth > 0.5f) && _wait > 0.6f;
            return;
        }

        if (!MoveAlongPath(_goal, dt, ref cmd, faceMovement: true))
        {
            // Sinsi, rakibin yakında olduğunu sanıyorsa eğilip sessizce yaklaşır.
            if (Character.Stealth > 0.5f && !Behind && _tactics.ClueNear(_soldier, 13f)) cmd.Crouch = true;
            else if (_clear && !Behind && _slideRest <= 0f && !_soldier.Reloading && Character.Moves > 0.5f)
            {
                cmd.Slide = _rng.Randf() < (Character.Moves - 0.4f) * 0.8f; // Çevik, koşarken ara sıra kayar.
                _slideRest = _rng.RandfRange(4f, 9f);
            }
            return;
        }
        _watch = null;
        if (!_investigating && _stop + 1 < _stops.Length)
        {
            _goal = _stops[++_stop]; // Ara durakta beklemez.
            return;
        }
        _wait = _investigating ? _rng.RandfRange(0.4f, 1.2f) : Pause();
        if (_investigating && _stops.Length > 0)
        {
            _investigating = false;
            _goal = _stops[_stop]; // Baktı, işine döner.
            return;
        }
        Vector3? ahead = _ahead;
        PickGoal();
        _watch = ahead;
    }

    /// <summary>Vardığı yerde bekleme: keskin uzun hattı gözler, avcı durmaz, acemi oyalanır.</summary>
    private float Pause() => Character.Style switch
    {
        BotStyle.Sharp when _ahead is not null => _rng.RandfRange(2f, 4.5f),
        BotStyle.Hunter or BotStyle.Agile => _rng.RandfRange(0f, 0.6f),
        BotStyle.Rookie => _rng.RandfRange(0.6f, 2.4f),
        _ => _rng.RandfRange(0.3f, 1.5f),
    };

    /// <summary>Sıradaki iş. Alınmakta olan bölgeden çıkılmaz; yeni alınanda bazen kısa bir nöbet tutulur.</summary>
    private void PickGoal()
    {
        if (Objective is { } held && held.Contains(_soldier.GlobalPosition))
        {
            bool stay = Capturing || _holdLeft > 0f;
            bool keeper = Character.Is(BotStyle.Holder);
            if (!stay && held != _kept && _rng.Randf() < (keeper ? 0.9f : 0.25f) && _match.BotsHeadingTo(held, this, _team) == 0)
            {
                _kept = held;
                _holdLeft = keeper ? _rng.RandfRange(10f, 18f) : _rng.RandfRange(4f, 9f);
                stay = true;
            }
            if (stay)
            {
                Take(new BotPlan([SpotIn(held)], -1, held));
                return;
            }
        }
        Take(_tactics.Next(this, fresh: false));
        if (Objective is { } next && !next.Safe(_team)) _kept = null;
    }

    /// <summary>Bölgenin içinde yürünebilen rastgele bir nokta; denenenlerden arkadaşlara en uzağı, takım bölgeye yayılsın diye.</summary>
    public Vector3 SpotIn(Zone zone)
    {
        Vector3 best = zone.Spots[0];
        float most = -1f;
        for (int attempt = 0; attempt < 6; attempt++)
        {
            Vector3 middle = zone.Spots[_rng.RandiRange(0, zone.Spots.Count - 1)];
            Vector3 way = Vector3.Forward.Rotated(Vector3.Up, _rng.Randf() * Mathf.Tau) * Mathf.Sqrt(_rng.Randf()) * (zone.Radius - 1.6f);
            Vector3 spot = NavigationServer3D.MapGetClosestPoint(_match.Map.NavigationMap, middle + way);
            if (!zone.Contains(spot) || Mathf.Abs(spot.Y - middle.Y) >= 0.7f) continue;
            float free = _tactics.Elbow(this, spot);
            if (free > most) (most, best) = (free, spot);
            if (free > 8f) break;
        }
        return best;
    }

    private void Investigate(Vector3 position)
    {
        if (Capturing)
        {
            _watch = position; // Bölgeyi bırakmaz, tehlikeye döner.
            _wait = Mathf.Max(_wait, _rng.RandfRange(0.5f, 1.2f));
            return;
        }
        if (!_tactics.MayChase(this, position)) return; // Orada yeterince arkadaş var ya da rakibin doğuş yeri.
        _goal = position;
        _investigating = true;
        _wait = 0f;
        _path = [];
    }

    /// <summary>Hedefe yürür; varınca (ya da yol yoksa) true döner.</summary>
    private bool MoveAlongPath(Vector3 goal, float dt, ref SoldierCommand cmd, bool faceMovement)
    {
        _clear = false;
        _repath -= dt;
        // Harita değişmez; bulunan yol, bot ondan sapmadıkça geçerlidir.
        if (_pathIndex > 0 && _pathIndex < _path.Length && Aside(_path[_pathIndex - 1], _path[_pathIndex]) > 1.6f) _repath = Mathf.Min(_repath, 0.3f);
        if (_path.Length == 0 || _repath <= 0f || goal.DistanceTo(_pathGoal) > (_target is null ? 2f : 5f))
        {
            if (_tactics.MayPath())
            {
                _repath = (_target is null ? 5f : 1.8f) + _rng.Randf();
                _pathGoal = goal;
                _path = NavigationServer3D.MapGetPath(_match.Map.NavigationMap, _soldier.GlobalPosition, goal, true);
                _pathIndex = 1;
                if (_path.Length < 2) return true;
            }
            else if (_path.Length == 0) return false; // Sıra başkasında; bir iki kare sonra arar.
        }

        if (Skills.On) RoundFoam();
        while (_pathIndex < _path.Length && Flat(_path[_pathIndex] - _soldier.GlobalPosition).Length() < 0.45f) _pathIndex++;
        if (_pathIndex >= _path.Length || StepPast()) return true;

        Vector3 to = Flat(_path[_pathIndex] - _soldier.GlobalPosition);
        float pace = 1f;
        Vector3 heading = (to.Normalized() + Separation(to, dt, ref pace)).Normalized();
        // Gözüne bir şey ilişince yürürken oraya bakar; yoksa tam fark edecekken dönüp rakibe sırtını verirdi.
        if (faceMovement) TurnTowards(YawTo(_noticing > 0f && _target is null ? _glimpse - _soldier.GlobalPosition : to), 0f, 4.5f, dt);

        Vector3 local = heading.Rotated(Vector3.Up, -_yaw);
        cmd.Move = new Vector2(local.X, local.Z) * pace;
        bool straight = _pathIndex >= _path.Length - 1 || to.Length() > 4f;
        _clear = faceMovement && straight && local.Z < -0.8f && (_stop + 1 < _stops.Length || Flat(goal - _soldier.GlobalPosition).Length() > 14f);

        CheckStuck(dt);
        return false;
    }

    /// <summary>
    /// Yanındakilerden açılma. Dibindekini iter; birkaç metre içindeki arkadaşından yana kayar, önündekine yetişince
    /// yavaşlar, karşıdan gelenle sağdan geçer. Yanda yer yoksa (dar geçit) yana kaymaz, sırayla geçilir.
    /// Yolun ortasında duranın yanından dolanır: başında olmayan oyuncu yolu kapatmasın.
    /// </summary>
    private Vector3 Separation(Vector3 to, float dt, ref float pace)
    {
        const float near = 1.4f, wide = 5f, trail = 8f;
        Vector3 push = Vector3.Zero, around = Vector3.Zero, way = to.Normalized(), right = way.Cross(Vector3.Up);
        float aside = 0f;
        bool home = _tactics.AtHome(_soldier);
        foreach (Soldier other in _match.Soldiers)
        {
            if (other == _soldier || !other.Alive) continue;
            Vector3 away = Flat(_soldier.GlobalPosition - other.GlobalPosition);
            float distance = away.Length();
            if (distance is <= 0.01f or >= trail || Mathf.Abs(other.GlobalPosition.Y - _soldier.GlobalPosition.Y) > 1.5f) continue;
            float across = away.Dot(right);
            if (distance < Around && away.Dot(way) < 0f && Mathf.Abs(across) < 0.95f * Soldier.Scale && to.Length() > distance && Standing(other))
            {
                if (_passing != other)
                {
                    // Yanı bir kez seçer: her adımda yeniden sorsaydı kare sınırında bir sağa bir sola döner, yerinde kalırdı.
                    bool Open(float s, float ahead) => _tactics.Routes.Open(other.GlobalPosition + right * s * 0.9f + way * ahead);
                    bool Beside(float s) => Open(s, -0.9f) && Open(s, 0f) && Open(s, 0.9f);
                    float side = across < 0f ? -1f : 1f;
                    if (!Beside(side)) side = Beside(-side) ? -side : Room(right * side) ? side : Room(right * -side) ? -side : 0f; // Dar yerde kendi yanındaki boşluk yeter.
                    (_passing, _passSide) = (other, side);
                }
                if (_passSide != 0f)
                {
                    around = right * _passSide * Mathf.Lerp(2.4f, 0.8f, distance / Around);
                    continue;
                }
            }
            if (distance < near) push += away / distance * (near - distance) * 0.8f;
            if (_match.Hostile(_soldier, other)) continue;
            float pull = 1f - distance / wide, along = Flat(other.Velocity).Dot(way);
            // Önünde aynı yöne giden arkadaşının dibinde yürümez, arayı açar; üssünden çıkarken yavaşlamaz.
            if (along > 1f && !home && away.Dot(way) < -0.6f * distance) pace = Mathf.Min(pace, Mathf.Lerp(0.55f, 1f, distance / trail));
            if (distance >= wide) continue;
            bool meeting = along < -1f;
            aside += (meeting || Mathf.Abs(across) < 0.2f && _soldier.Id > other.Id ? 1f : Mathf.Abs(across) < 0.2f ? -1f : Mathf.Sign(across)) * pull;
        }
        if (around == Vector3.Zero) _passing = null;
        else return push + around; // Yanından geçerken başka bir yana çekilmez.
        if (aside == 0f) return push;
        _roomTimer -= dt;
        if (_roomTimer <= 0f)
        {
            _roomTimer = 0.13f;
            (_roomRight, _roomLeft) = (Room(right), Room(-right));
        }
        if (aside > 0f ? !_roomRight : !_roomLeft) return push;
        return push + right * Mathf.Clamp(aside, -1f, 1f) * 0.55f * Mathf.Min(1f, to.Length() / 2.5f);
    }

    /// <summary>
    /// Yolun, önünde duran askerin bastığı durağına varılmaz: o durak atlanır. Son durağıysa dibine gelince varmış sayılır, true döner.
    /// </summary>
    private bool StepPast()
    {
        foreach (Soldier other in _match.Soldiers)
        {
            if (other == _soldier || !other.Alive || !Standing(other)) continue;
            Vector3 there = Flat(other.GlobalPosition);
            if (there.DistanceTo(Flat(_soldier.GlobalPosition)) > Around || Mathf.Abs(other.GlobalPosition.Y - _soldier.GlobalPosition.Y) > 1.5f) continue;
            while (there.DistanceTo(Flat(_path[_pathIndex])) < 0.95f * Soldier.Scale)
            {
                if (_pathIndex == _path.Length - 1) return there.DistanceTo(Flat(_soldier.GlobalPosition)) < 1.2f * Soldier.Scale;
                _pathIndex++;
            }
        }
        return false;
    }

    private static bool Standing(Soldier other) => Flat(other.Velocity).Length() < 0.6f;

    /// <summary>Önünde duran askerin yanından dolanmaya bu kadar kala başlar (m).</summary>
    private const float Around = 1.8f;
    private Soldier? _passing; // Yanından dolandığı, duran asker
    private float _passSide;

    /// <summary>Yanda durulacak yer var mı? Haritanın karelerinden okunur, ışın atılmaz.</summary>
    private bool Room(Vector3 side) => _tactics.Routes.Open(_soldier.GlobalPosition + side * 0.9f);

    /// <summary>Yolun bu parçasından ne kadar uzakta (metre).</summary>
    private float Aside(Vector3 from, Vector3 to)
    {
        Vector3 here = Flat(_soldier.GlobalPosition);
        return here.DistanceTo(Geometry3D.GetClosestPointToSegment(here, Flat(from), Flat(to)));
    }

    private void CheckStuck(float dt)
    {
        _stuckTimer += dt;
        if (_stuckTimer < 1.4f) return;
        float moved = Flat(_soldier.GlobalPosition - _stuckFrom).Length();
        _stuckTimer = 0f;
        _stuckFrom = _soldier.GlobalPosition;
        if (moved > 0.7f) return;
        _match.StuckCount++;
        _jumpFor = 0.1f;
        if (_rng.Randf() < 0.7f) _passSide = -_passSide; // Seçtiği yan kapalıysa öbüründen dener; karşılıklı duran iki bot aynı anda aynı yana dönmesin.
        _investigating = false;
        PickGoal();
    }

    // ---------------------------------------------------------------- Yardımcılar

    private void TurnTowards(float yaw, float pitch, float speed, float dt)
    {
        float blend = 1f - Mathf.Exp(-speed * 1.6f * dt);
        float limit = speed * 1.25f * dt; // radyan
        _yaw = Mathf.Wrap(_yaw + Mathf.Clamp(Mathf.AngleDifference(_yaw, yaw) * blend, -limit, limit), -Mathf.Pi, Mathf.Pi);
        _pitch = Mathf.Clamp(_pitch + Mathf.Clamp((pitch - _pitch) * blend, -limit, limit), -1.4f, 1.4f);
    }

    private Vector2 RandomError(float degrees)
    {
        float angle = _rng.Randf() * Mathf.Tau;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.7f) * degrees * _rng.RandfRange(0.35f, 1f);
    }

    private static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);
    private static float YawTo(Vector3 v) => Mathf.Atan2(-v.X, -v.Z);
    private static float PitchTo(Vector3 v) => Mathf.Atan2(v.Y, new Vector2(v.X, v.Z).Length());
}
