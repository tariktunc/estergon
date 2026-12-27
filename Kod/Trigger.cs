using Godot;

namespace Estergon;

/// <summary>
/// Adım arası girdi. Fizik saniyede 60 adım atar; tuşlar yalnız adımda yoklansaydı atış 17 ms'ye kadar gecikir,
/// iki adım arasında basılıp bırakılan tuş kaybolurdu. Silah hazırsa mermi, tıklamanın işlendiği karede,
/// oyuncunun o an gördüğü yerden ve baktığı yöne çıkar.
/// </summary>
public partial class PlayerController
{
    /// <summary>Silah hazır değilken basılıp bırakılan tetik bu kadar adım unutulmaz (0,1 sn).</summary>
    private const ulong PressMemory = 6;
    /// <summary>Pompalının doldurmasını kesen kısa basış, silah ateşe hazır olana kadar unutulmaz.</summary>
    private const ulong BreakMemory = 12;

    private static readonly StringName Trigger = "ates";
    private ulong _pulledUntil;

    /// <summary>Testler: pencere yokken fare yakalanamaz, tuşlar yine de dinlensin.</summary>
    public static bool AlwaysListen { get; set; }
    private static bool Listening => AlwaysListen || Input.MouseMode == Input.MouseModeEnum.Captured;

    /// <summary>Askeri gerçek klavye ve fare mi yürütüyor? Değilse mermiler fizik adımında çıkar.</summary>
    public bool Live => Scripted is null && IsPhysicsProcessing();

    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouseMotion || !@event.IsActionPressed(Trigger)) return;
        if (!Live || !Listening || !_soldier.Alive) return;
        if (!_soldier.FireNow(Camera.GlobalPosition, _yaw, _pitch)) _pulledUntil = Engine.GetPhysicsFrames() + (_soldier.Weapon.Spec.ShellTime > 0f ? BreakMemory : PressMemory);
    }

    /// <summary>Tuş basılı mı? İki adım arasında basılıp bırakılmışsa da bir adım basılı sayılır.</summary>
    private static bool Down(StringName action) => Input.IsActionPressed(action) || Input.IsActionJustPressed(action);

    /// <summary>Tetik basılı mı ya da az önce, silah hazır değilken basıldı mı?</summary>
    private bool Pulling => Input.IsActionPressed(Trigger) || Engine.GetPhysicsFrames() <= _pulledUntil;

    public void ForgetPress() => _pulledUntil = 0;

    /// <summary>Basılı tutulan tetiğin bu karedeki mermileri; kamera yerine konduktan sonra çıkar.</summary>
    private void FireDue() => _soldier.FireDue(Camera.GlobalPosition, _yaw, _pitch);

    /// <summary>Testler: bakışı okur ve kurar.</summary>
    public float Yaw => _yaw;
    public float Pitch => _pitch;
    public void Look(float yaw, float pitch) => (_yaw, _pitch) = (yaw, pitch);
}

public partial class Soldier
{
    private readonly PhysicsRayQueryParameters3D _ray = new() { CollisionMask = Layers.World };
    private int _due;

    /// <summary>Test: son merminin çıktığı andaki bakış (sapmasız; X: yatay, Y: dikey açı).</summary>
    public Vector2 LastAim { get; private set; }

    /// <summary>Fizik adımında çıkan mermi. Oyuncununki aynı karede, ekran kurulurken atılır (FireDue).</summary>
    private void Fire()
    {
        if (IsLocal && _match.Player is { Live: true } player)
        {
            _due++;
            player.ForgetPress(); // Aynı karede birkaç adım atılırsa tek basış iki mermi çıkarmasın.
        }
        else Shoot(EyePosition, Cmd.Yaw, Cmd.Pitch);
    }

    public void FireDue(Vector3 eye, float yaw, float pitch)
    {
        for (; _due > 0; _due--) Shoot(eye, yaw, pitch);
    }

    /// <summary>Tetiğe iki adım arasında basıldı. Silah hazırsa mermi hemen çıkar; değilse false döner.</summary>
    public bool FireNow(Vector3 eye, float yaw, float pitch)
    {
        float since = (float)(Engine.GetPhysicsInterpolationFraction() * GetPhysicsProcessDeltaTime());
        if (!Alive || _match.Frozen || Held == HeldSlot.Bomb || !Weapon.Pull(since)) return false;
        Sprinting = false;
        (Cmd.Yaw, Cmd.Pitch) = (yaw, pitch);
        if (Weapon.Spec.Melee) Stab();
        else Shoot(eye, yaw, pitch);
        return true;
    }

    /// <summary>
    /// Merminin ilk değdiği yer. Duvarlar fizikten sorulur, askerler ekranda göründükleri (adımlar arası yumuşatılmış)
    /// yerde aranır: nişan alınan ile vurulan aynıdır. Fizik adımı içinde bu, askerin gerçek yeridir.
    /// </summary>
    private bool Trace(Vector3 from, ref Vector3 to, out Vector3 normal, out Soldier? victim, out Vector3 feet)
    {
        (_ray.From, _ray.To) = (from, to);
        using Godot.Collections.Dictionary wall = GetWorld3D().DirectSpaceState.IntersectRay(_ray);
        bool hit = wall.Count > 0;
        normal = hit ? wall["normal"].AsVector3() : Vector3.Up;
        if (hit) to = wall["position"].AsVector3();

        (victim, feet) = (null, default);
        Vector3 way = (to - from).Normalized();
        float nearest = from.DistanceTo(to);
        for (int i = 0; i < _match.Soldiers.Count; i++)
        {
            Soldier other = _match.Soldiers[i];
            if (other == this || !other.Alive) continue;
            Vector3 place = other.GetGlobalTransformInterpolated().Origin;
            float distance = Touch(from, way, place, other._height);
            if (distance >= nearest) continue;
            (nearest, victim, feet) = (distance, other, place);
        }
        if (victim is null) return hit;
        to = from + way * nearest;
        normal = (to - (feet + Vector3.Up * Mathf.Clamp(to.Y - feet.Y, Radius, victim._height - Radius))).Normalized();
        return true;
    }

    /// <summary>Test: bu göz ve bakış, askere şu anki yerinde değiyor mu?</summary>
    public bool Meets(Vector3 eye, float yaw, float pitch) =>
        Touch(eye, Basis.FromEuler(new Vector3(pitch, yaw, 0f)) * Vector3.Forward, GetGlobalTransformInterpolated().Origin, _height) < Weapon.Range;

    /// <summary>Işının, ayakları verilen yerde duran askerin kapsülüne girdiği uzaklık; değmiyorsa sonsuz.</summary>
    private static float Touch(Vector3 from, Vector3 way, Vector3 feet, float height)
    {
        Vector3 offset = from - feet;
        float a = way.X * way.X + way.Z * way.Z, b = offset.X * way.X + offset.Z * way.Z;
        float c = offset.X * offset.X + offset.Z * offset.Z - Radius * Radius, root = b * b - a * c;
        if (root < 0f || (c > 0f && b > 0f)) return float.PositiveInfinity;
        float side = a > 1e-8f ? (-b - Mathf.Sqrt(root)) / a : 0f, y = offset.Y + way.Y * side;
        if (a > 1e-8f && y >= Radius && y <= height - Radius) return side > 0f ? side : float.PositiveInfinity;

        // Gövdenin düz yanına değmedi: baş ya da ayak ucundaki yarım küre.
        bool top = a > 1e-8f ? y > height - Radius : way.Y < 0f;
        offset.Y -= top ? height - Radius : Radius;
        float along = offset.Dot(way), rest = along * along - offset.LengthSquared() + Radius * Radius;
        return rest >= 0f && along < 0f ? -along - Mathf.Sqrt(rest) : float.PositiveInfinity;
    }
}
