using Godot;

namespace Estergon;

/// <summary>Yerel oyuncunun klavye/fare girişini askere aktarır ve kamerayı yönetir.</summary>
public partial class PlayerController : Node3D
{
    /// <summary>Hassasiyet 1 iken farenin bir adımı 0,022 derece döndürür: nişancı oyunlarının çoğundaki ölçü, oyuncu bildiği sayıyı yazar.</summary>
    public const float RadiansPerPixel = 0.022f * Mathf.Pi / 180f;
    private const float PitchLimit = 1.5f;

    private Soldier _soldier = null!;
    private Match _match = null!;
    private ViewModel _view = null!;
    private Soldier? _killer;
    private float _yaw, _pitch;
    private float _tilt;
    private float _eye = Soldier.StandHeight - Soldier.EyeDrop;
    private HeldSlot _slot, _asked, _seen; // İstenen yuva, askere en son iletilen istek ve en son görülen eldeki yuva
    private bool _skill1, _skill2, _skill3; // Bu adımda basılan yetenek tuşları
    private bool _next; // Bomba eldeyken yeniden 4: sıradaki tür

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
        _tilt = 0f;
        _eye = Soldier.StandHeight - Soldier.EyeDrop;
        _pulledUntil = 0;
        _killer = null;
        _slot = _asked = _seen = HeldSlot.Main;
        _next = _skill1 = _skill2 = _skill3 = false;
        _view.Visible = true;
        _view.Wear(_soldier.Team);
        _view.Draw();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Listening) return;
        for (int i = 0; i < 3; i++)
            if (@event.IsActionPressed($"silah{i + 1}")) _slot = (HeldSlot)i;
        if (@event.IsActionPressed("silah4") && _soldier.Belt.Any)
        {
            _next = _soldier.Held == HeldSlot.Bomb;
            _slot = HeldSlot.Bomb;
        }
        if (@event.IsActionPressed("onceki")) _slot = _soldier.Previous;
        if (@event.IsActionPressed("silah_ileri")) _slot = Next(1);
        if (@event.IsActionPressed("silah_geri")) _slot = Next(-1);
        if (@event.IsActionPressed("al")) _match.Drops.Take();
        if (Skills.On)
        {
            _skill1 |= @event.IsActionPressed("yetenek1");
            _skill2 |= @event.IsActionPressed("yetenek2");
            _skill3 |= @event.IsActionPressed("yetenek3");
        }
        if (!_soldier.Alive || @event is not InputEventMouseMotion motion) return;

        float zoom = Camera.Fov / GameSettings.CameraFov; // Nişan alırken hassasiyet görüş açısıyla azalır.
        float scale = RadiansPerPixel * GameSettings.Sensitivity * zoom;
        _yaw = Mathf.Wrap(_yaw - motion.ScreenRelative.X * scale, -Mathf.Pi, Mathf.Pi);
        _pitch = Mathf.Clamp(_pitch - motion.ScreenRelative.Y * scale, -PitchLimit, PitchLimit);
    }

    /// <summary>Tekerlekle sıradaki yuva; bomba yoksa atlanır.</summary>
    private HeldSlot Next(int step)
    {
        int count = _soldier.Belt.Any ? 4 : 3;
        return (HeldSlot)Mathf.PosMod(Mathf.Min((int)_slot, count - 1) + step, count);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_soldier.Alive)
        {
            _slot = HeldSlot.Main;
            _skill1 = _skill2 = _skill3 = false;
            return;
        }

        if (Scripted is { } scripted)
        {
            _yaw = scripted.Yaw;
            _pitch = scripted.Pitch;
            _soldier.Cmd = scripted;
            return;
        }

        // Eldekini oyun değiştirdiyse (doğuş, yerden alınan silah, biten bomba) istek de ona uyar.
        if (_soldier.Held != _seen && _soldier.Held != _asked) _slot = _soldier.Held;
        _seen = _soldier.Held;
        _asked = _slot;
        bool active = Listening;
        _soldier.Cmd = new SoldierCommand
        {
            Move = active ? Input.GetVector("sol", "sag", "ileri", "geri") : Vector2.Zero,
            Yaw = _yaw,
            Pitch = _pitch,
            Jump = active && Down("zipla"),
            Silent = active && Input.IsActionPressed("sessiz"),
            Crouch = active && Input.IsActionPressed("egil"),
            Slide = active && Input.IsActionJustPressed("kay"),
            Fire = active && Pulling,
            Aim = active && Input.IsActionPressed("nisan"),
            Reload = active && Down("sarjor"),
            Throw = active && Down("bomba_at"),
            Slot = _slot,
            NextBomb = _next,
            Skill1 = _skill1,
            Skill2 = _skill2,
            Skill3 = _skill3,
        };
        _next = _skill1 = _skill2 = _skill3 = false;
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

        _eye = Mathf.Lerp(_eye, _soldier.EyeHeight, 1f - Mathf.Exp(-22f * dt));
        _tilt = Mathf.Lerp(_tilt, _soldier.Sliding ? 0.055f : 0f, 1f - Mathf.Exp(-12f * dt)); // Kayarken baş hafifçe yana yatar.
        Camera.GlobalTransform = new Transform3D(Basis.FromEuler(new Vector3(_pitch, _yaw, _tilt) + _match.Grenades.Effects.Shake), body + Vector3.Up * _eye);

        float wide = GameSettings.CameraFov, fov = Mathf.Lerp(wide, wide * _soldier.Weapon.Spec.AimZoom, _soldier.AimAmount);
        if (_soldier.Skill.Dash) fov += 9f;
        else if (_soldier.Sliding) fov += 5f;
        Camera.Fov = Mathf.Lerp(Camera.Fov, fov, 1f - Mathf.Exp(-16f * dt));
        FireDue();
    }

    private void DeathCamera(Vector3 body, float dt)
    {
        _view.Visible = false;
        Vector3 wanted = body + new Vector3(0f, 2.6f * Soldier.Scale, 0f);
        Vector3 position = Camera.GlobalPosition.Lerp(wanted, 1f - Mathf.Exp(-4f * dt));
        Camera.GlobalPosition = position;
        Camera.Fov = GameSettings.CameraFov;

        if (_killer is null || _killer == _soldier) return;
        Vector3 toKiller = _killer.GetGlobalTransformInterpolated().Origin + Vector3.Up * 1.2f * Soldier.Scale - position;
        if (toKiller.Length() < 0.5f || Mathf.Abs(toKiller.Normalized().Y) > 0.98f) return;
        Camera.Quaternion = Camera.Quaternion.Normalized().Slerp(Basis.LookingAt(toKiller).GetRotationQuaternion(), 1f - Mathf.Exp(-5f * dt));
    }

    private void OnShot(ShotInfo shot)
    {
        if (shot.Shooter != _soldier) return;
        _pulledUntil = 0;
        _view.Kick(shot.Victim is not null || shot.HitWorld); // Yalnız eldeki silah sarsılır; nişan yerinden oynamaz.
    }

    private void OnDamaged(DamageInfo info)
    {
        if (info.Victim == _soldier && info.Fatal) _killer = info.Attacker;
    }
}
