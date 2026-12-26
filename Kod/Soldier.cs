using Godot;

namespace KasabaCephesi;

/// <summary>
/// Oyuncu ve botların ortak gövdesi: hareket, can, silah ve isabet hesabı.
/// Asker ya bu bilgisayarda yürütülür ya da (Remote) ağdan gelen durumla oynatılır.
/// </summary>
public partial class Soldier : CharacterBody3D
{
    public const float MaxHealth = 100f;
    public const float Radius = 0.36f;
    public const float StandHeight = 1.8f, CrouchHeight = 1.25f;
    public const float RunSpeed = 4.8f, SprintSpeed = 7.0f, AimSpeed = 2.9f, CrouchSpeed = 2.5f;

    private const float Gravity = 13f, JumpVelocity = 5.0f;
    private const float GroundAccel = 48f, AirAccel = 9f;
    private const float RegenDelay = 5f, RegenRate = 18f, SpawnProtection = 1.5f, SoloProtection = 2.5f;
    private const int HistoryLength = 60;

    private readonly CapsuleShape3D _capsule = new() { Radius = Radius, Height = StandHeight };
    private readonly RandomNumberGenerator _rng = new();
    private readonly Vector3[] _history = new Vector3[HistoryLength];
    private int _historyIndex;
    private CollisionShape3D _collider = null!;
    private Match _match = null!;
    private float _height = StandHeight;
    private float _sinceDamage = 99f;
    private float _protection;
    private float _stepDistance;
    private byte _remoteFlags;

    public SoldierCommand Cmd;

    public int Id { get; private set; }
    public Team Team { get; private set; }
    public string DisplayName { get; set; } = "";
    public bool IsLocal { get; private set; }
    /// <summary>Yeri boş olan (kimsenin oynamadığı) asker sahnede görünmez.</summary>
    public bool Active { get; set; } = true;
    public Weapon Weapon { get; } = new();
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
    /// <summary>Skor tablosundaki sıra: bir bölge iki öldürmeye denktir.</summary>
    public int Points => Kills + Captures * 2;

    /// <summary>0: kalçadan, 1: tam nişan.</summary>
    public float AimAmount { get; private set; }
    public bool Crouching => _height < (StandHeight + CrouchHeight) * 0.5f;
    public bool Sprinting { get; private set; }
    public bool Grounded => Remote ? (_remoteFlags & SoldierState.GroundBit) != 0 : IsOnFloor();
    public bool Reloading => Remote ? (_remoteFlags & SoldierState.ReloadBit) != 0 : Weapon.Reloading;
    public float EyeHeight => _height - 0.17f;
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
        Name = $"Asker{id}";
        Weapon.InfiniteReserve = !isLocal;
        _rng.Seed = (ulong)(7919 + id * 104729);
    }

    public override void _Ready()
    {
        CollisionLayer = Layers.Soldiers;
        CollisionMask = Layers.World | Layers.Soldiers;
        FloorMaxAngle = Mathf.DegToRad(48f);
        FloorSnapLength = 0.35f;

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
        AimAmount = 0f;
        Sprinting = false;
        _sinceDamage = 99f;
        _protection = _match.Settings.Solo ? SoloProtection : SpawnProtection;
        Age = 0f;
        _remoteFlags = SoldierState.GroundBit;
        Weapon.Refill();
        Alive = true;
        Life = (byte)((Life + 1) & 7);
        Buffer.Clear();
        System.Array.Fill(_history, position);
        _collider.SetDeferred(CollisionShape3D.PropertyName.Disabled, false);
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
        if (_match.Authority && _sinceDamage > RegenDelay) Health = Mathf.Min(MaxHealth, Health + RegenRate * dt);
        _history[_historyIndex = (_historyIndex + 1) % HistoryLength] = GlobalPosition;

        if (Remote)
        {
            Follow(dt);
            return;
        }

        if (_match.Frozen) Cmd = new SoldierCommand { Yaw = Cmd.Yaw, Pitch = Cmd.Pitch };
        Move(dt);

        AimAmount = Mathf.MoveToward(AimAmount, Cmd.Aim && !Weapon.Reloading && !Sprinting ? 1f : 0f, dt / Weapon.Spec.AimTime);
        if (Weapon.Tick(dt, Cmd, !Sprinting)) Fire();

        if (GlobalPosition.Y < -20f) _match.ApplyDamage(this, this, 999f, false);
    }

    private void Move(float dt)
    {
        UpdateCrouch(dt, Cmd.Crouch);

        Vector3 velocity = Velocity;
        bool grounded = IsOnFloor();
        if (!grounded) velocity.Y -= Gravity * dt;
        else if (Cmd.Jump && !Crouching) velocity.Y = JumpVelocity;

        Vector2 input = Cmd.Move.LimitLength(1f);
        Sprinting = Cmd.Sprint && input.Y < -0.5f && !Cmd.Aim && !Cmd.Fire && !Crouching && !Weapon.Reloading;

        float speed = (Crouching ? CrouchSpeed : Cmd.Aim ? AimSpeed : Sprinting ? SprintSpeed : RunSpeed) * Weapon.Spec.Mobility;
        Vector3 wish = new Basis(Vector3.Up, Cmd.Yaw) * new Vector3(input.X, 0f, input.Y) * speed;
        var horizontal = new Vector3(velocity.X, 0f, velocity.Z);
        horizontal = horizontal.MoveToward(wish, (grounded ? GroundAccel : AirAccel) * dt);

        Velocity = new Vector3(horizontal.X, velocity.Y, horizontal.Z);
        MoveAndSlide();
        Footsteps(dt);
    }

    private void Footsteps(float dt)
    {
        if (!Grounded || HorizontalSpeed < 1f) return;
        _stepDistance += HorizontalSpeed * dt;
        if (_stepDistance < (Sprinting ? 2.5f : 2.0f)) return;
        _stepDistance = 0f;
        if (!Crouching) _match.Effects.Footstep(this);
    }

    private void UpdateCrouch(float dt, bool crouch)
    {
        float target = crouch ? CrouchHeight : StandHeight;
        if (target > _height && !Remote && CeilingBlocked()) return;
        if (!Mathf.IsEqualApprox(target, _height)) SetHeight(Mathf.MoveToward(_height, target, 4.5f * dt));
    }

    private bool CeilingBlocked()
    {
        Vector3 from = GlobalPosition + Vector3.Up * (_height - 0.1f);
        var query = PhysicsRayQueryParameters3D.Create(from, GlobalPosition + Vector3.Up * (StandHeight + 0.05f), Layers.World);
        return GetWorld3D().DirectSpaceState.IntersectRay(query).Count > 0;
    }

    private void SetHeight(float height)
    {
        _height = height;
        _capsule.Height = height;
        _collider.Position = Vector3.Up * height * 0.5f;
    }

    private void Fire()
    {
        float spread = Mathf.DegToRad(Weapon.SpreadDegrees(HorizontalSpeed, IsOnFloor(), Crouching, AimAmount));
        float angle = _rng.Randf() * Mathf.Tau;
        float amount = spread * Mathf.Sqrt(_rng.Randf());
        Basis look = Basis.FromEuler(new Vector3(Cmd.Pitch, Cmd.Yaw, 0f));
        Vector3 direction = (look * new Vector3(Mathf.Cos(angle) * amount, Mathf.Sin(angle) * amount, -1f)).Normalized();

        Vector3 from = EyePosition;
        Vector3 to = from + direction * Weapon.Range;
        var query = PhysicsRayQueryParameters3D.Create(from, to, Layers.World | Layers.Soldiers, [GetRid()]);
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);

        Soldier? victim = null;
        Vector3 normal = Vector3.Up;
        if (hit.Count > 0)
        {
            to = hit["position"].AsVector3();
            normal = hit["normal"].AsVector3();
            victim = hit["collider"].AsGodotObject() as Soldier;
        }

        bool headshot = victim is not null && to.Y - victim.GlobalPosition.Y > victim._height - 0.32f;
        _match.ReportShot(new ShotInfo(this, from, to, normal, victim, hit.Count > 0 && victim is null), headshot);
    }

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
        Health = 0f;
        Alive = false;
        AimAmount = 0f;
        Sprinting = false;
        Velocity = Vector3.Zero;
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
        if (Crouching) flags |= SoldierState.CrouchBit;
        if (Sprinting) flags |= SoldierState.SprintBit;
        if (AimAmount > 0.5f || Cmd.Aim) flags |= SoldierState.AimBit;
        if (Reloading) flags |= SoldierState.ReloadBit;
        if (Grounded) flags |= SoldierState.GroundBit;
        return new SoldierState { Position = GlobalPosition, Velocity = new Vector2(Velocity.X, Velocity.Z), Yaw = Cmd.Yaw, Pitch = Cmd.Pitch, Flags = flags, Life = Life, Weapon = Weapon.Kind };
    }

    private void Follow(float dt)
    {
        if (Buffer.Empty || Clock is null) return;
        SoldierState s = Buffer.Sample(_match.RenderTime(Clock));
        GlobalPosition = s.Position;
        Velocity = new Vector3(s.Velocity.X, 0f, s.Velocity.Y);
        Cmd.Yaw = s.Yaw;
        Cmd.Pitch = s.Pitch;
        _remoteFlags = s.Flags;
        Sprinting = s.Has(SoldierState.SprintBit);
        AimAmount = Mathf.MoveToward(AimAmount, s.Has(SoldierState.AimBit) ? 1f : 0f, dt / Weapon.Spec.AimTime);
        UpdateCrouch(dt, s.Has(SoldierState.CrouchBit));
        Footsteps(dt);
    }

    /// <summary>Son bir saniye içinde bu noktanın yakınında mıydı? Gecikmeli atışları doğrulamak için.</summary>
    public bool WasNear(Vector3 point, float radius, int ticks)
    {
        for (int i = 0; i < Mathf.Min(ticks, HistoryLength); i++)
        {
            Vector3 offset = point - _history[Mathf.PosMod(_historyIndex - i, HistoryLength)];
            if (offset.Y is > -0.6f and < 2.4f && new Vector2(offset.X, offset.Z).Length() < radius) return true;
        }
        return false;
    }
}
