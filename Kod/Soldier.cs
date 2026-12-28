using Godot;

namespace Estergon;

/// <summary>
/// Oyuncu ve botların ortak gövdesi: hareket, can, silah ve isabet hesabı.
/// Asker ya bu bilgisayarda yürütülür ya da (Remote) ağdan gelen durumla oynatılır.
/// </summary>
public partial class Soldier : CharacterBody3D
{
    public const float MaxHealth = 100f;
    /// <summary>Askerin 1,8 m'lik insana göre büyüklüğü: gövde, göz, kafa bölgesi, zıplama ve adım buna bağlıdır; hızlar değildir.</summary>
    public new const float Scale = 1.2f;
    public const float Radius = 0.36f * Scale;
    public const float StandHeight = 1.8f * Scale, CrouchHeight = 1.25f * Scale;
    /// <summary>Başın tepesinden göze ve kafa vuruşu sayılan bölgenin altına inen pay (m).</summary>
    public const float EyeDrop = 0.17f * Scale, HeadSize = 0.32f * Scale;
    /// <summary>Tuşa basmadan her yöne RunSpeed ile gidilir; Shift basılıyken SilentSpeed ile, adımı duyulmadan.</summary>
    public const float RunSpeed = 7.8f, SilentSpeed = 5.6f, AimSpeed = 3.3f, CrouchSpeed = 2.8f;

    /// <summary>Kayma: süresi (sn), ilk hızı (m/sn) ve bittikten sonra yeniden kayabilmek için beklenecek süre (sn).</summary>
    public const float SlideTime = 0.75f, SlideSpeed = 9.6f, SlideRest = 3f;

    // İkisi birlikte büyür: zıplama askerin boyuyla aynı oranda yükselir, havada kalma süresi değişmez.
    private const float Gravity = 13f * Scale, JumpVelocity = 5.0f * Scale;
    private const float GroundAccel = 48f, AirAccel = 9f;
    private const float RegenDelay = 5f, RegenRate = 18f, SpawnProtection = 1.5f, SoloProtection = 2.5f;
    private const int HistoryLength = 60;
    /// <summary>Yere indikten sonra nişanın yeniden oturma süresi (saniye).</summary>
    private const float SettleTime = 0.5f;

    private readonly CapsuleShape3D _capsule = new() { Radius = Radius, Height = StandHeight };
    private readonly PhysicsShapeQueryParameters3D _headroom = new() { Shape = new SphereShape3D { Radius = Radius - 0.03f }, CollisionMask = Layers.World };
    private readonly RandomNumberGenerator _rng = new();
    private readonly Vector3[] _history = new Vector3[HistoryLength];
    private int _historyIndex;
    private CollisionShape3D _collider = null!;
    private Match _match = null!;
    private float _height = StandHeight;
    private float _sinceDamage = 99f;
    private float _protection;
    private float _stepDistance, _stepLoud, _stepPace; // Bu adımda gidilen yol, onun duyulan bölümü ve o bölümdeki en yüksek hız
    private byte _remoteFlags;
    private float _slideLeft, _slideRest, _slideAsked;
    private Vector3 _slideWay;

    public SoldierCommand Cmd;

    public int Id { get; private set; }
    public Team Team { get; set; }
    /// <summary>Seçilen karakter: gövdesi kurulurken okunur. Yetenekleri doğduğu karakterindir (Born).</summary>
    public CharacterKind Look { get; set; } = CharacterKind.Ceri;
    /// <summary>Ortam ışığını haritanın yoklama noktalarından alır (MapPlan.Probes).</summary>
    public bool Probed => _match is { Map.Plan.Probes: true };
    public string DisplayName { get; set; } = "";
    /// <summary>Yeri bot oynuyor. Konuklarda da doğrudur; adın göründüğü yerlerde BotTag rozetini açar.</summary>
    public bool IsBot { get; set; }
    public bool IsLocal { get; private set; }
    /// <summary>Yeri boş olan (kimsenin oynamadığı) asker sahnede görünmez.</summary>
    public bool Active { get; set; } = true;
    public SoldierModel Model { get; private set; } = null!;

    /// <summary>Hareketi başka bilgisayardan geliyor.</summary>
    public bool Remote { get; set; }
    public StateBuffer Buffer { get; } = new();
    public StreamClock? Clock { get; set; }
    public byte Life { get; private set; }

    public float Health { get; private set; } = MaxHealth;
    public bool Alive { get; private set; }
    public int Kills { get; set; }
    public int Deaths { get; set; }
    /// <summary>Ele geçirilmesine katıldığı bölge sayısı.</summary>
    public int Captures { get; set; }
    /// <summary>Başkasının öldürdüğü rakibe yeterince hasar verme sayısı.</summary>
    public int Assists { get; set; }
    /// <summary>Bu yaşamında aldığı hasar kimden?</summary>
    public Wounds Wounds { get; } = new();
    /// <summary>Skor tablosundaki sıra: bir bölge iki öldürmeye, bir öldürme iki asiste denktir.</summary>
    public int Points => Kills * 2 + Assists + Captures * 4;

    /// <summary>Zıplamanın nişanı bozması: havada 1, indikten sonra SettleTime içinde 0.</summary>
    public float Unsteady { get; private set; }
    /// <summary>0: kalçadan, 1: tam nişan.</summary>
    public float AimAmount { get; private set; }
    public bool Crouching => _height < (StandHeight + CrouchHeight) * 0.5f;
    /// <summary>Shift'e basıp yavaşladı: adımını başkası duymaz. Zıplaması, inişi ve silahı yine duyulur.</summary>
    public bool Silent { get; private set; }
    public bool Sliding { get; private set; }
    /// <summary>Şu an atılacak merminin sapabileceği açı (derece).</summary>
    public float Spread => Weapon.SpreadDegrees(Unsteady, AimAmount);
    public bool Grounded => Remote ? (_remoteFlags & SoldierState.GroundBit) != 0 : IsOnFloor();
    public bool Reloading => Remote ? (_remoteFlags & SoldierState.ReloadBit) != 0 : Weapon.Reloading;
    public float EyeHeight => _height - EyeDrop;
    public Vector3 EyePosition => GlobalPosition + Vector3.Up * EyeHeight;
    public Vector3 ChestPosition => GlobalPosition + Vector3.Up * (_height * 0.68f);
    public float HorizontalSpeed => new Vector2(Velocity.X, Velocity.Z).Length();
    public bool Protected => _protection > 0f;
    /// <summary>Doğduğundan beri geçen saniye.</summary>
    public float Age { get; private set; }

    public void Setup(Match match, int id, Team team, string name, bool isLocal)
    {
        _match = match;
        Id = id;
        Team = team;
        DisplayName = name;
        IsLocal = isLocal;
        Skill.Match = match;
        Name = $"Asker{id}";
        Main.InfiniteReserve = Sidearm.InfiniteReserve = !isLocal;
        _rng.Seed = (ulong)(7919 + id * 104729);
    }

    public override void _Ready()
    {
        CollisionLayer = Layers.Soldiers;
        CollisionMask = Layers.World | Layers.Soldiers;
        FloorMaxAngle = Mathf.DegToRad(48f);
        FloorSnapLength = 0.35f * Scale;

        _collider = new CollisionShape3D { Shape = _capsule, Position = Vector3.Up * StandHeight * 0.5f, Disabled = true };
        AddChild(_collider);

        Model = new SoldierModel();
        Model.Setup(this);
        AddChild(Model);
    }

    public void Spawn(Vector3 position, float yaw)
    {
        GlobalPosition = position;
        Velocity = Vector3.Zero;
        Cmd = new SoldierCommand { Yaw = yaw };
        SetHeight(StandHeight);
        Health = MaxHealth;
        Skill.Enlist(keep: _match.Warmup <= 0f);
        Wounds.Clear();
        AimAmount = Unsteady = _slideLeft = _slideRest = _slideAsked = _stepDistance = _stepLoud = _stepPace = 0f;
        Silent = Sliding = false;
        _sinceDamage = 99f;
        _protection = _match.Settings.Solo ? SoloProtection : SpawnProtection;
        Age = 0f;
        _remoteFlags = SoldierState.GroundBit;
        Rearm();
        Alive = true;
        Life = (byte)((Life + 1) & 7);
        Buffer.Clear();
        ResetHop();
        _due = 0;
        System.Array.Fill(_history, position);
        _collider.SetDeferred(CollisionShape3D.PropertyName.Disabled, false);
        if (Model.Side != Team || Model.Look != Look) Dress();
        Model.OnSpawn();
        ResetPhysicsInterpolation();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!Alive) return;
        float dt = (float)delta;
        _protection = Mathf.Max(0f, _protection - dt);
        Age += dt;
        _sinceDamage += dt;
        if (_match.Authority && _sinceDamage > RegenDelay) Health = Wounds.Heal(Health, Mathf.Min(MaxHealth, Health + RegenRate * dt));
        _history[_historyIndex = (_historyIndex + 1) % HistoryLength] = GlobalPosition;

        if (Remote)
        {
            Follow(dt);
            Belt.Tick(dt, false);
            return;
        }

        if (_match.Frozen) Cmd = new SoldierCommand { Yaw = Cmd.Yaw, Pitch = Cmd.Pitch, Slot = Cmd.Slot };
        bool bomb = HoldBomb(dt);
        Move(dt);

        AimAmount = Mathf.MoveToward(AimAmount, Aiming && !Weapon.Reloading ? 1f : 0f, dt / Weapon.Spec.AimTime);
        if (bomb) Weapon.Rest(dt);
        else if (Weapon.Tick(dt, Cmd, MayUse))
        {
            if (Weapon.Spec.Melee) Stab();
            else Fire();
        }

        if (GlobalPosition.Y < -20f) _match.ApplyDamage(this, this, 999f, false);
    }

    private void Move(float dt)
    {
        Vector3 velocity = Velocity;
        bool grounded = IsOnFloor();
        Slide(dt, grounded);
        UpdateCrouch(dt, Cmd.Crouch || Sliding);

        bool hop = Hop(dt, grounded);
        if (!grounded) velocity.Y -= Gravity * dt;
        else if (hop) velocity.Y = JumpVelocity;

        Vector2 input = Cmd.Move.LimitLength(1f);
        float speed = Pace((Crouching ? CrouchSpeed : Aiming ? AimSpeed : Cmd.Silent ? SilentSpeed : RunSpeed) * Weapon.Spec.Mobility);
        Vector3 wish = new Basis(Vector3.Up, Cmd.Yaw) * new Vector3(input.X, 0f, input.Y) * speed;
        var horizontal = new Vector3(velocity.X, 0f, velocity.Z);
        horizontal = Sliding ? _slideWay * SlidePace() : Glide(horizontal, wish, grounded && !hop, dt);
        if (Skills.On) Skill.Set.MoveOverride(this, ref horizontal, dt);

        Velocity = new Vector3(horizontal.X, velocity.Y, horizontal.Z);
        MoveAndSlide();
        if (Skills.On) Skill.Set.Moved(this, velocity.Y);
        Unsteady = IsOnFloor() ? Mathf.MoveToward(Unsteady, 0f, dt / SettleTime) : Mathf.MoveToward(Unsteady, 1f, dt * 12f);
        if (Sliding && HorizontalSpeed < 1.5f) StopSlide(); // Duvara dayandı.
        Silent = Cmd.Silent && !Sliding && HorizontalSpeed < Pace(SilentSpeed * Weapon.Spec.Mobility) + 0.3f; // Koşarken basan, yavaşlayana dek duyulur.
        Footsteps(dt);
    }

    /// <summary>Kaymayı başlatır ve bitirir. Tuşa havadayken basılırsa yere iner inmez kayar; sessiz ilerlerken kayılmaz.</summary>
    private void Slide(float dt, bool grounded)
    {
        _slideAsked = Cmd.Slide ? 0.25f : _slideAsked - dt;
        if (Sliding)
        {
            _slideLeft -= dt;
            if (_slideLeft <= 0f || !grounded || Skill.Curbed) StopSlide();
            return;
        }
        _slideRest = Mathf.Max(0f, _slideRest - dt);
        if (_slideAsked <= 0f || _slideRest > 0f || !grounded || Crouching || Cmd.Silent || Skill.Curbed || Skill.Dash || Cmd.Move.LengthSquared() < 0.1f) return;
        _slideWay = (new Basis(Vector3.Up, Cmd.Yaw) * new Vector3(Cmd.Move.X, 0f, Cmd.Move.Y)).Normalized();
        _slideLeft = SlideTime;
        _slideAsked = 0f;
        Sliding = true;
        _match.Effects.Slide(this);
    }

    private void StopSlide()
    {
        Sliding = false;
        _slideRest = SlideRest;
    }

    /// <summary>Hız önce korunur, sonra çömelik yürüyüşe doğru düşer.</summary>
    private float SlidePace()
    {
        float gone = 1f - Mathf.Max(0f, _slideLeft) / SlideTime;
        return Mathf.Lerp(SlideSpeed, CrouchSpeed, gone * gone) * Weapon.Spec.Mobility;
    }

    /// <summary>
    /// Adım, ancak baştan sona sessiz ya da eğik atıldıysa susar: Shift'e kısa kısa basan duyulur. Durunca ses hesabı baştan başlar.
    /// Baştaki ve sondaki ufak pay (QuietSlack), eğilirken ya da Shift'ten önce atılan ilk santimler içindir.
    /// </summary>
    private void Footsteps(float dt)
    {
        const float QuietSlack = 0.25f * Scale;
        if (!Grounded || Skill.Dash) return; // Fırlayan adım atmaz.
        float speed = HorizontalSpeed;
        if (speed < 1f)
        {
            _stepLoud = _stepPace = 0f;
            return;
        }
        _stepDistance += speed * dt;
        if (!Silent && !Crouching && !Hushed) (_stepLoud, _stepPace) = (_stepLoud + speed * dt, Mathf.Max(_stepPace, speed));
        float pace = _stepLoud > QuietSlack ? _stepPace : 0f;
        if (_stepDistance < (pace >= RunSpeed * 0.75f ? 2.1f : pace <= 0f && (Silent || Hushed) ? 1.7f : 1.25f) * Scale) return; // Modelin adım boylarına yakın
        _stepDistance = _stepLoud = _stepPace = 0f;
        if (!Sliding) _match.Effects.Footstep(this, pace);
    }

    private void UpdateCrouch(float dt, bool crouch)
    {
        float target = crouch ? CrouchHeight : StandHeight;
        if (target > _height && !Remote && CeilingBlocked()) return;
        if (!Mathf.IsEqualApprox(target, _height)) SetHeight(Mathf.MoveToward(_height, target, 4.5f * Scale * dt));
    }

    /// <summary>Ayağa kalkınca baş bir yere değer mi? Bütün gövdenin genişliğine bakılır: yarısı tavanın altında kalan da kalkamaz.</summary>
    private bool CeilingBlocked()
    {
        _headroom.Transform = new Transform3D(Basis.Identity, GlobalPosition + Vector3.Up * (_height - Radius));
        _headroom.Motion = Vector3.Up * (StandHeight - _height + 0.05f);
        return GetWorld3D().DirectSpaceState.CastMotion(_headroom)[0] < 1f;
    }

    private void SetHeight(float height)
    {
        _height = height;
        _capsule.Height = height;
        _collider.Position = Vector3.Up * height * 0.5f;
    }

    private void Shoot(Vector3 from, float yaw, float pitch)
    {
        LastAim = new Vector2(yaw, pitch);
        float spread = Mathf.DegToRad(Spread);
        float angle = _rng.Randf() * Mathf.Tau;
        float amount = spread * Mathf.Sqrt(_rng.Randf());
        Basis look = Basis.FromEuler(new Vector3(pitch, yaw, 0f));
        Vector3 direction = (look * new Vector3(Mathf.Cos(angle) * amount, Mathf.Sin(angle) * amount, -1f)).Normalized();

        if (Weapon.Spec.Pellets > 1)
        {
            _match.ReportBlast(this, Weapon.Spec, from, direction);
            return;
        }
        Vector3 to = from + direction * Weapon.Range;
        bool hit = Trace(from, ref to, out Vector3 normal, out Soldier? victim, out Vector3 feet);
        bool headshot = victim is not null && to.Y - feet.Y > victim._height - HeadSize;
        _match.ReportShot(new ShotInfo(this, from, to, normal, victim, hit && victim is null, Weapon.Kind), headshot);
    }

    /// <summary>Bu yükseklikteki isabet kalçanın altına mı geldi?</summary>
    public bool IsLeg(Vector3 hit) => hit.Y - GlobalPosition.Y < _height * 0.45f;

    /// <summary>Hasarı uygular. Yalnızca Match çağırır; öldüyse true döner.</summary>
    public bool TakeDamage(float amount, Vector3 from)
    {
        if (!Alive || _protection > 0f) return false;
        _sinceDamage = 0f;
        Health -= amount;
        if (Health > 0f) return false;
        Die(from);
        return true;
    }

    public void Die(Vector3 from)
    {
        FireDue(EyePosition, Cmd.Yaw, Cmd.Pitch); // Aynı adımda çıkan son mermi kaybolmasın.
        Health = 0f;
        Alive = false;
        AimAmount = 0f;
        Silent = Sliding = false;
        Skill.Die();
        Velocity = Vector3.Zero;
        if (Held == HeldSlot.Bomb) Switch(HeldSlot.Main);
        Belt.PutAway();
        _collider.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);
        Model.OnDeath(from);
    }

    // ---------------------------------------------------------------- Ağ

    /// <summary>Host'tan gelen can bilgisi (konuk ekranlarında).</summary>
    public void SetHealth(float health) => Health = health;

    /// <summary>Doğuş sayacını oda sahibininkiyle eşler.</summary>
    public void AdoptLife(byte life) => Life = life;

    public SoldierState Capture()
    {
        byte flags = 0;
        if (Crouching || Sliding) flags |= SoldierState.CrouchBit;
        if (Sliding || (Silent && !Crouching)) flags |= SoldierState.SilentBit; // Eğilmeyle birlikte: kayıyor.
        if (AimAmount > 0.5f || Aiming) flags |= SoldierState.AimBit;
        if (Reloading) flags |= SoldierState.ReloadBit;
        if (Grounded) flags |= SoldierState.GroundBit;
        return new SoldierState { Position = GlobalPosition, Velocity = new Vector2(Velocity.X, Velocity.Z), Yaw = Cmd.Yaw, Pitch = Cmd.Pitch, Flags = flags, Life = Life, Weapon = Weapon.Kind, Look = Weapon.Look };
    }

    private void Follow(float dt)
    {
        if (Buffer.Empty || Clock is null) return;
        SoldierState s = Buffer.Sample(_match.RenderTime(Clock));
        bool jump = GlobalPosition.DistanceSquaredTo(s.Position) > 1f; // Koşan asker bir adımda en çok 15 cm ilerler.
        GlobalPosition = s.Position;
        if (jump) ResetPhysicsInterpolation(); // Büyük düzeltmede asker aradan kayarak değil, doğrudan yeni yerinde görünür.
        Velocity = new Vector3(s.Velocity.X, 0f, s.Velocity.Y);
        Cmd.Yaw = s.Yaw;
        Cmd.Pitch = s.Pitch;
        _remoteFlags = s.Flags;
        bool low = s.Has(SoldierState.CrouchBit), silent = s.Has(SoldierState.SilentBit);
        if (low && silent && !Sliding) _match.Effects.Slide(this);
        (Sliding, Silent) = (low && silent, silent && !low);
        AimAmount = Mathf.MoveToward(AimAmount, s.Has(SoldierState.AimBit) ? 1f : 0f, dt / Weapon.Spec.AimTime);
        UpdateCrouch(dt, low);
        Footsteps(dt);
    }

    /// <summary>
    /// Atış ya da bomba bu askerin elinden çıkmış olabilir mi? Gösterilen yeri gecikmelidir ve fırlayan bir anda uzaklaşır: konuğun en son
    /// bildirdiği yer de sayılır.
    /// </summary>
    public bool Fits(Vector3 from)
    {
        const float reach = 2.5f;
        Vector3 feet = from + Vector3.Down * 1.3f * Scale;
        return WasNear(feet, reach, 60) || Skills.On && Remote && !Buffer.Empty && Within(feet - Buffer.Newest.Position, reach);
    }

    private static bool Within(Vector3 offset, float radius) => offset.Y is > -0.6f * Scale and < 2.4f * Scale && new Vector2(offset.X, offset.Z).Length() < radius;

    /// <summary>Son bir saniye içinde bu noktanın yakınında mıydı? Gecikmeli atışları doğrulamak için.</summary>
    public bool WasNear(Vector3 point, float radius, int ticks)
    {
        for (int i = 0; i < Mathf.Min(ticks, HistoryLength); i++)
        {
            Vector3 offset = point - _history[Mathf.PosMod(_historyIndex - i, HistoryLength)];
            if (Within(offset, radius)) return true;
        }
        return false;
    }
}
