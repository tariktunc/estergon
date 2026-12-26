using Godot;

namespace KasabaCephesi;

/// <summary>Yerel oyuncunun klavye/fare girişini askere aktarır ve kamerayı yönetir.</summary>
public partial class PlayerController : Node3D
{
    private const float RadiansPerPixel = 0.0022f;
    private const float PitchLimit = 1.5f;

    private readonly RandomNumberGenerator _rng = new();
    private Soldier _soldier = null!;
    private Match _match = null!;
    private ViewModel _view = null!;
    private Soldier? _killer;
    private float _yaw, _pitch;
    private float _recoilDebt;
    private float _eye = Soldier.StandHeight - 0.17f;

    public Camera3D Camera { get; private set; } = null!;
    public ViewModel View => _view;

    /// <summary>Testler girişi buradan sürer; null ise gerçek klavye ve fare okunur.</summary>
    public SoldierCommand? Scripted;

    public void Setup(Match match, Soldier soldier)
    {
        _match = match;
        _soldier = soldier;
    }

    public override void _Ready()
    {
        ProcessPhysicsPriority = -1; // Komut, asker hareket etmeden önce hazır olsun.
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        TopLevel = true;

        Camera = new Camera3D { Fov = GameSettings.CameraFov, Near = 0.02f, Far = 400f };
        AddChild(Camera);
        Camera.MakeCurrent();

        _view = new ViewModel();
        _view.Setup(_soldier);
        Camera.AddChild(_view);

        _match.ShotFired += OnShot;
        _match.Damaged += OnDamaged;
    }

    public override void _ExitTree()
    {
        _match.ShotFired -= OnShot;
        _match.Damaged -= OnDamaged;
    }

    public void OnSpawn(float yaw)
    {
        _yaw = yaw;
        _pitch = 0f;
        _recoilDebt = 0f;
        _killer = null;
        _view.Visible = true;
        _view.Draw();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Input.MouseMode != Input.MouseModeEnum.Captured) return;
        for (int i = 0; i < Arsenal.All.Count; i++)
            if (@event.IsActionPressed($"silah{i + 1}")) _match.ChooseWeapon((WeaponKind)i);
        if (!_soldier.Alive || @event is not InputEventMouseMotion motion) return;

        float zoom = Camera.Fov / GameSettings.CameraFov; // Nişan alırken hassasiyet görüş açısıyla azalır.
        float scale = RadiansPerPixel * GameSettings.Sensitivity * zoom;
        _yaw = Mathf.Wrap(_yaw - motion.ScreenRelative.X * scale, -Mathf.Pi, Mathf.Pi);
        _pitch = Mathf.Clamp(_pitch - motion.ScreenRelative.Y * scale, -PitchLimit, PitchLimit);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_soldier.Alive) return;

        if (Scripted is { } scripted)
        {
            _yaw = scripted.Yaw;
            _pitch = scripted.Pitch;
            _soldier.Cmd = scripted;
            return;
        }

        bool active = Input.MouseMode == Input.MouseModeEnum.Captured;
        _soldier.Cmd = new SoldierCommand
        {
            Move = active ? Input.GetVector("sol", "sag", "ileri", "geri") : Vector2.Zero,
            Yaw = _yaw,
            Pitch = _pitch,
            Jump = active && Input.IsActionPressed("zipla"),
            Sprint = active && Input.IsActionPressed("kos"),
            Crouch = active && Input.IsActionPressed("egil"),
            Fire = active && Input.IsActionPressed("ates"),
            Aim = active && Input.IsActionPressed("nisan"),
            Reload = active && Input.IsActionPressed("sarjor"),
        };
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        Vector3 body = _soldier.GetGlobalTransformInterpolated().Origin;

        if (!_soldier.Alive)
        {
            DeathCamera(body, dt);
            return;
        }

        // Geri tepmenin yarısı kendiliğinden toparlanır, kalanını oyuncu fareyle düzeltir.
        float recover = Mathf.Min(_recoilDebt, Mathf.DegToRad(7f) * dt);
        if (!_soldier.Cmd.Fire)
        {
            _recoilDebt -= recover;
            _pitch = Mathf.Max(-PitchLimit, _pitch - recover);
        }

        _eye = Mathf.Lerp(_eye, _soldier.EyeHeight, 1f - Mathf.Exp(-22f * dt));
        Camera.GlobalTransform = new Transform3D(Basis.FromEuler(new Vector3(_pitch, _yaw, 0f)), body + Vector3.Up * _eye);

        float wide = GameSettings.CameraFov, fov = Mathf.Lerp(wide, wide * _soldier.Weapon.Spec.AimZoom, _soldier.AimAmount);
        if (_soldier.Sprinting) fov += 5f;
        Camera.Fov = Mathf.Lerp(Camera.Fov, fov, 1f - Mathf.Exp(-16f * dt));
    }

    private void DeathCamera(Vector3 body, float dt)
    {
        _view.Visible = false;
        Vector3 wanted = body + new Vector3(0f, 2.6f, 0f);
        Vector3 position = Camera.GlobalPosition.Lerp(wanted, 1f - Mathf.Exp(-4f * dt));
        Camera.GlobalPosition = position;
        Camera.Fov = GameSettings.CameraFov;

        if (_killer is null || _killer == _soldier) return;
        Vector3 toKiller = _killer.GetGlobalTransformInterpolated().Origin + Vector3.Up * 1.2f - position;
        if (toKiller.Length() < 0.5f || Mathf.Abs(toKiller.Normalized().Y) > 0.98f) return;
        Camera.Quaternion = Camera.Quaternion.Normalized().Slerp(Basis.LookingAt(toKiller).GetRotationQuaternion(), 1f - Mathf.Exp(-5f * dt));
    }

    private void OnShot(ShotInfo shot)
    {
        if (shot.Shooter != _soldier) return;
        _view.Kick();
        float steady = _soldier.Crouching ? 0.75f : 1f;
        float recoil = _soldier.Weapon.Spec.Recoil;
        float up = Mathf.DegToRad(_rng.RandfRange(0.8f, 1.2f) * recoil) * steady;
        _pitch = Mathf.Min(PitchLimit, _pitch + up);
        _recoilDebt = Mathf.Min(_recoilDebt + up * 0.5f, Mathf.DegToRad(6f));
        _yaw += Mathf.DegToRad(_rng.RandfRange(-0.51f, 0.60f) * recoil) * steady;
    }

    private void OnDamaged(DamageInfo info)
    {
        if (info.Victim == _soldier && info.Fatal) _killer = info.Attacker;
    }
}
