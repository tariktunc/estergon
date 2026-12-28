using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;

namespace Estergon;

/// <summary>El bombası, flaş, yanıcı ve sis. Sıraları ağ paketlerinin sırasıdır.</summary>
public enum GrenadeKind : byte { Frag, Flash, Fire, Smoke }

/// <summary>Dört bombanın bütün sayıları. Oynanış dengesi yalnızca buradan ayarlanır.</summary>
public static class GrenadeRules
{
    public const int Kinds = 4;
    /// <summary>Aynı anda havada ya da yerde bekleyen en çok bomba; ayrıca en çok bu kadarın yarısı ateş, yarısı sis olur.</summary>
    public const int Most = 16;

    /// <summary>Atış hızı (m/sn) ve bakılan yönün üstüne eklenen eğim (radyan).</summary>
    public const float Speed = 16f, Lift = 0.14f;
    /// <summary>Koşan askerin hızından bombaya geçen pay.</summary>
    public const float Carry = 0.3f;

    public const float BlastDamage = 110f, BlastRadius = 7f;
    public const float BlindShortest = 0.5f, BlindLongest = 3.5f, BlindRange = 32f;
    public const float FireRadius = 3f, FireTime = 6f, FireDamage = 28f, FireBeat = 0.25f, FireSpread = 6f;
    public const float SmokeRadius = 4f, SmokeTime = 12f, SmokeOpen = 0.6f, SmokeFade = 2f, SmokeLift = 1.5f;
    /// <summary>Sisin görüşü kesen payı; dışındaki ince kenarından iki taraf da birbirini görür.</summary>
    public const float SmokeCore = 0.8f;

    /// <summary>Elden çıktıktan sonra açılma süresi. Yanıcı yere değince beklemeden kırılır.</summary>
    public static float Fuse(GrenadeKind kind) => kind switch { GrenadeKind.Frag => 2.5f, GrenadeKind.Flash => 1.6f, GrenadeKind.Fire => 2f, _ => 1.5f };

    /// <summary>Patlamanın bu uzaklıktaki hasarı: merkezde tam, sınırda sıfır.</summary>
    public static float Blast(float distance) => BlastDamage * Mathf.Clamp(1f - distance / BlastRadius, 0f, 1f);

    /// <summary>Flaşın kör ettiği süre. facing: bakış yönü ile flaş yönü arasındaki açının kosinüsü.</summary>
    public static float Blind(float distance, float facing)
    {
        float seen = facing >= 0.5f ? 1f : facing > -0.2f ? Mathf.Lerp(0.45f, 1f, (facing + 0.2f) / 0.7f) : 0.2f;
        float strength = seen * Mathf.Clamp(1f - (distance - 4f) / (BlindRange - 4f), 0f, 1f);
        return strength < 0.04f ? 0f : Mathf.Lerp(BlindShortest, BlindLongest, strength);
    }

    /// <summary>Çizginin küre içinde kalan uzunluğu.</summary>
    public static float Inside(Vector3 center, float radius, Vector3 from, Vector3 to)
    {
        Vector3 along = to - from, out0 = center - from;
        float length = along.Length();
        if (length < 0.001f) return 0f;
        float t = out0.Dot(along / length), off = out0.LengthSquared() - t * t;
        if (off >= radius * radius) return 0f;
        float half = Mathf.Sqrt(radius * radius - Mathf.Max(0f, off));
        return Mathf.Max(0f, Mathf.Min(length, t + half) - Mathf.Max(0f, t - half));
    }
}

/// <summary>Bir askerin bombaları: her türden kaç tane kaldığı, seçili tür ve elde hazırlanışı.</summary>
public sealed class GrenadeBelt
{
    /// <summary>Boşta, ele alınıyor, elde bekliyor, pimi çekiliyor, atılmayı bekliyor, savruluyor.</summary>
    public enum Step : byte { None, Raise, Hold, Pin, Ready, Swing }

    public const float RaiseTime = 0.3f, PinTime = 0.22f, SwingTime = 0.25f;
    /// <summary>Bomba elden çıktıktan sonra ateş edilemeyen süre.</summary>
    public const float Lock = 0.6f;

    private readonly int[] _left = new int[GrenadeRules.Kinds];

    public GrenadeKind Selected { get; private set; }
    public Step Now { get; private set; }
    /// <summary>Bu adımda geçen süre.</summary>
    public float Time { get; private set; }

    public GrenadeBelt() => Refill();

    public int Of(GrenadeKind kind) => _left[(int)kind];
    public bool Any => _left.Any(n => n > 0);

    /// <summary>Her doğuşta her türden bir tane.</summary>
    public void Refill()
    {
        Array.Fill(_left, 1);
        Selected = GrenadeKind.Frag;
        PutAway();
    }

    public void Set(int[] left)
    {
        for (int i = 0; i < Mathf.Min(left.Length, _left.Length); i++) _left[i] = Mathf.Clamp(left[i], 0, 1);
    }

    public int[] Counts => [.. _left];

    public void Select(GrenadeKind kind)
    {
        if (Of(kind) > 0 && Now < Step.Pin) Selected = kind;
    }

    /// <summary>Sıradaki kalan türe geçer. Pimi çekilmiş bomba değiştirilemez.</summary>
    public void Next()
    {
        if (Now < Step.Pin) Selected = Following;
    }

    /// <summary>Seçiliden sonra kalan ilk tür; başkası yoksa seçilinin kendisi.</summary>
    private GrenadeKind Following
    {
        get
        {
            for (int i = 1; i < GrenadeRules.Kinds; i++)
                if ((GrenadeKind)(((int)Selected + i) % GrenadeRules.Kinds) is var next && Of(next) > 0) return next;
            return Selected;
        }
    }

    /// <summary>Atma tuşuyla gelecek tür: seçili olan, o bittiyse sıradaki kalan.</summary>
    public GrenadeKind Coming => Of(Selected) > 0 ? Selected : Following;

    /// <summary>Bir tane eksiltir; kalmamışsa false döner.</summary>
    public bool Use(GrenadeKind kind)
    {
        if (Of(kind) == 0) return false;
        _left[(int)kind]--;
        return true;
    }

    /// <summary>Bombayı ele alır; quick: beklemeden pimi çeker.</summary>
    public void Take(bool quick)
    {
        if (Of(Selected) == 0) Next();
        Go(quick ? Step.Pin : Step.Raise);
    }

    public void PutAway() => Go(Step.None);

    /// <summary>Kolun savruluşunu başlatır (başkasının attığı bomba için de).</summary>
    public void Swing() => Go(Step.Swing);

    /// <summary>Bir fizik karesi ilerletir; bomba bu karede elden çıktıysa true döner. trigger: atma tuşu basılı.</summary>
    public bool Tick(float dt, bool trigger)
    {
        if (Now == Step.None) return false;
        Time += dt;
        switch (Now)
        {
            case Step.Raise when Time >= RaiseTime: Go(Step.Hold); break;
            case Step.Hold when trigger: Go(Step.Pin); break;
            case Step.Pin when Time >= PinTime: Go(Step.Ready); break;
            case Step.Ready when !trigger: Go(Step.Swing); return true;
            case Step.Swing when Time >= SwingTime: Go(Step.None); break;
        }
        return false;
    }

    private void Go(Step step) => (Now, Time) = (step, 0f);
}

/// <summary>
/// Havadaki bombanın hareketi. Aynı başlangıçtan her bilgisayarda aynı yolu izler:
/// sabit adım, ışınla bulunan duvarlar, adım başına sınırlı sayıda sekme.
/// </summary>
public struct GrenadeFlight(Vector3 position, Vector3 velocity)
{
    public const float Size = 0.045f;
    private const float Gravity = 9.8f, Bounce = 0.42f, Slide = 0.70f, Friction = 6f;
    private const int MostHits = 3;

    public Vector3 Position = position, Velocity = velocity;
    /// <summary>Yere en az bir kez değdi; durdu.</summary>
    public bool Landed, Resting;

    /// <summary>Bir adım ilerletir; çarptıysa çarpma hızını döner.</summary>
    public float Step(Grenades world, float dt)
    {
        if (Resting) return 0f;
        Velocity.Y -= Gravity * dt;
        float left = dt, knock = 0f;
        for (int i = 0; i < MostHits && left > 0.0001f; i++)
        {
            float speed = Velocity.Length(), length = speed * left;
            if (length < 0.0001f) break;
            Vector3 way = Velocity / speed;
            if (!world.Trace(Position, Position + way * (length + Size), out Vector3 point, out Vector3 normal) || Velocity.Dot(normal) >= 0f)
            {
                Position += way * length;
                break;
            }
            float free = Mathf.Max(0f, Position.DistanceTo(point) - Size);
            Position += way * free + normal * 0.002f;
            left -= Mathf.Min(left, free / speed);
            knock = Mathf.Max(knock, Hit(normal, dt));
        }
        // Yere alçak açıyla yaklaşan bomba zemine gömülmesin.
        if (!Resting && Velocity.Y <= 0f && world.Trace(Position + Vector3.Up * Size, Position + Vector3.Down * Size, out Vector3 floor, out Vector3 up) && up.Y > 0.7f)
        {
            Position.Y = floor.Y + Size + 0.001f;
            knock = Mathf.Max(knock, Hit(up, dt));
        }
        KeepInside(world.Half);
        return knock;
    }

    /// <summary>Hızı yüzeyden yansıtır; yerde yavaşlayan bomba yuvarlanıp durur.</summary>
    private float Hit(Vector3 normal, float dt)
    {
        float into = -Velocity.Dot(normal);
        if (into <= 0f) return 0f;
        Vector3 along = Velocity + normal * into;
        bool floor = normal.Y > 0.7f;
        Landed |= floor;
        if (!floor || into > 1.1f) Velocity = along * Slide + normal * into * Bounce;
        else
        {
            Velocity = along.MoveToward(Vector3.Zero, Friction * dt);
            Resting = Velocity.Length() < 0.2f;
        }
        return into;
    }

    /// <summary>Haritalardaki en alçak zeminin hemen altı: MARMARA'nın deniz tabanı -0,6 metrededir, suya düşen bomba dibe iner.</summary>
    public const float Deepest = -0.7f;

    /// <summary>Damların üstünden geçse de haritanın sınırını aşamaz, altına düşemez.</summary>
    private void KeepInside(Vector2 half)
    {
        float x = half.X - 0.3f, z = half.Y - 0.3f;
        if (Mathf.Abs(Position.X) > x) (Position.X, Velocity.X) = (Mathf.Clamp(Position.X, -x, x), -Mathf.Sign(Position.X) * Mathf.Abs(Velocity.X) * Bounce);
        if (Mathf.Abs(Position.Z) > z) (Position.Z, Velocity.Z) = (Mathf.Clamp(Position.Z, -z, z), -Mathf.Sign(Position.Z) * Mathf.Abs(Velocity.Z) * Bounce);
        if (Position.Y >= Deepest) return;
        Position.Y = Size;
        Landed = Resting = true;
    }
}

/// <summary>
/// Maçtaki bombalar: uçuş, patlama, ateş ve sis alanları, körlük. Kararları oda sahibi verir;
/// konuk ekranları yörüngeyi aynı başlangıçtan oynatır, sonucu gelen mesajla gösterir.
/// </summary>
public partial class Grenades : Node3D
{
    private sealed class Lob
    {
        /// <summary>Oda sahibinin verdiği numara; konuğun onay bekleyen bombasında eksidir.</summary>
        public int Id;
        public int Token;
        public Soldier Owner = null!;
        /// <summary>Atıldığı andaki takım: atan sonradan takım değiştirse de bomba kime işleyecekse ona işler.</summary>
        public Team Side;
        public GrenadeKind Kind;
        public GrenadeFlight Flight;
        public float Age;
        public int Body;
    }

    /// <summary>Yerde süren etki: ateş ya da sis.</summary>
    private sealed class Area
    {
        public GrenadeKind Kind;
        public Soldier Owner = null!;
        public Team Side;
        public Vector3 Center;
        /// <summary>Ateşin yandığı yer noktaları.</summary>
        public Vector3[] Spots = [];
        public float Age, Beat;
        public int Look;

        public float Life => Kind == GrenadeKind.Fire ? GrenadeRules.FireTime : GrenadeRules.SmokeTime;
        public float SmokeSize => Age < Life - GrenadeRules.SmokeFade * 0.4f ? GrenadeRules.SmokeRadius * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, Age / GrenadeRules.SmokeOpen)) : 0f;

        public bool Burns(Vector3 point, float margin)
        {
            if (Kind != GrenadeKind.Fire || point.DistanceTo(Center) > GrenadeRules.FireRadius + margin + 1f) return false;
            foreach (Vector3 spot in Spots)
            {
                float x = point.X - spot.X, z = point.Z - spot.Z, up = point.Y - spot.Y;
                if (x * x + z * z < margin * margin && up is > -0.6f and < 1f && spot.DistanceTo(Center) <= Age * GrenadeRules.FireSpread) return true;
            }
            return false;
        }
    }

    /// <summary>Alevlerin yerdeki aralığı; asker bir aleve bu kadar yakınsa yanar.</summary>
    private const float SpotGap = 0.55f, Touch = 0.5f;

    private readonly List<Lob> _lobs = [];
    private readonly List<Area> _areas = [];
    private readonly PhysicsRayQueryParameters3D _ray = new() { CollisionMask = Layers.World };
    private (float Left, float Total)[] _blind = [];
    private double[] _next = [];
    private Match _match = null!;
    private Net? _net;
    private int _id, _token, _body;
    private static bool _prepared;

    /// <summary>Bir bomba açıldı (testler ve göstergeler için).</summary>
    public event Action<GrenadeKind, Soldier, Vector3>? Burst;

    public GrenadeEffects Effects { get; private set; } = null!;
    /// <summary>Haritanın yarı eni ve yarı boyu.</summary>
    public Vector2 Half => new(_match.Map.HalfX, _match.Map.HalfZ);
    public int Flying => _lobs.Count;
    public bool Full => _lobs.Count >= GrenadeRules.Most;
    public int Fires => _areas.Count(a => a.Kind == GrenadeKind.Fire);
    public int Smokes => _areas.Count(a => a.Kind == GrenadeKind.Smoke);

    /// <summary>Test ölçümleri: atılan bomba sayısı ve oda sahibinin geri çevirdiği istekler.</summary>
    public int Thrown { get; private set; }
    public int Rejected { get; private set; }

    public void Setup(Match match, Net? net) => (_match, _net) = (match, net);

    public override void _Ready()
    {
        _blind = new (float, float)[_match.Slots.Count];
        _next = new double[_match.Slots.Count];
        Effects = new GrenadeEffects();
        Effects.Setup(_match);
        AddChild(Effects);
        Prepare();
    }

    /// <summary>İlk atışta takılma olmasın: bombanın kodu maç yüklenirken derlenir.</summary>
    private static void Prepare()
    {
        if (_prepared) return;
        _prepared = true;
        const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        foreach (Type type in new[] { typeof(Grenades), typeof(Area), typeof(GrenadeEffects), typeof(GrenadeFlight), typeof(GrenadeBelt), typeof(GrenadeRules) })
        foreach (MethodInfo method in type.GetMethods(all))
            if (!method.IsAbstract && !method.ContainsGenericParameters) RuntimeHelpers.PrepareMethod(method.MethodHandle);
    }

    // ---------------------------------------------------------------- Sorular

    /// <summary>Haritada ışın: duvara değdiyse yerini ve yüzünü verir.</summary>
    public bool Trace(Vector3 from, Vector3 to, out Vector3 point, out Vector3 normal)
    {
        (_ray.From, _ray.To) = (from, to);
        using Godot.Collections.Dictionary hit = GetWorld3D().DirectSpaceState.IntersectRay(_ray); // Hemen bırakılır, çöp birikmez.
        bool any = hit.Count > 0;
        (point, normal) = any ? (hit["position"].AsVector3(), hit["normal"].AsVector3()) : (to, Vector3.Up);
        return any;
    }

    private bool Clear(Vector3 from, Vector3 to) => !Trace(from, to, out _, out _);

    /// <summary>İki nokta arasında görüşü kesecek kadar sis var mı? Dip dibe duranlar birbirini seçer.</summary>
    public bool Smoky(Vector3 from, Vector3 to)
    {
        float inside = 0f;
        foreach (Area area in _areas)
            if (area.Kind == GrenadeKind.Smoke) inside += GrenadeRules.Inside(area.Center, area.SmokeSize * GrenadeRules.SmokeCore, from, to);
        return inside > 1.5f;
    }

    /// <summary>Bu nokta sisin ne kadar içinde (0: dışında, 1: ortasında)?</summary>
    public float Fog(Vector3 point)
    {
        float most = 0f;
        foreach (Area area in _areas)
        {
            if (area.Kind != GrenadeKind.Smoke) continue;
            float size = area.SmokeSize;
            if (size > 0.5f) most = Mathf.Max(most, 1f - point.DistanceTo(area.Center) / size);
        }
        return most;
    }

    /// <summary>Burada alev var mı?</summary>
    public bool Burning(Vector3 point, float margin = Touch)
    {
        foreach (Area area in _areas) if (area.Burns(point, margin)) return true;
        return false;
    }

    public bool Blinded(Soldier soldier) => _blind[soldier.Id].Left > 0f;

    /// <summary>Körlüğün kalan saniyesi ve bütünü.</summary>
    public (float Left, float Total) BlindOf(Soldier soldier) => _blind[soldier.Id];

    /// <summary>Askerin elinden çıkacak bombanın yeri ve hızı.</summary>
    public (Vector3 From, Vector3 Velocity) Aim(Soldier soldier) => Aim(soldier, soldier.Cmd.Yaw, soldier.Cmd.Pitch);

    public (Vector3 From, Vector3 Velocity) Aim(Soldier soldier, float yaw, float pitch)
    {
        Basis look = Basis.FromEuler(new Vector3(Mathf.Min(pitch + GrenadeRules.Lift, 1.5f), yaw, 0f));
        Vector3 eye = soldier.EyePosition, reach = (-look.Z * 0.35f + look.X * 0.12f + Vector3.Down * 0.08f) * Soldier.Scale;
        Vector3 way = reach.Normalized();
        // Duvara dayanmışken bomba duvarın öbür yanında belirmesin.
        Vector3 from = Trace(eye, eye + reach + way * 0.1f, out Vector3 wall, out _) ? eye + way * Mathf.Max(0f, eye.DistanceTo(wall) - 0.1f) : eye + reach;
        var pace = new Vector3(soldier.Velocity.X, 0f, soldier.Velocity.Z);
        if (Skills.On) pace = pace.LimitLength(SkillTable.TopSpeed); // Fırlayanın atışı oda sahibinin kabul ettiği hızı aşmasın.
        return (from, -look.Z * GrenadeRules.Speed + pace * GrenadeRules.Carry);
    }

    /// <summary>Bu atış nerede açılır? Botlar atmadan önce bakar; adımlar iki kat uzundur.</summary>
    public Vector3 Predict(GrenadeKind kind, Vector3 from, Vector3 velocity)
    {
        var flight = new GrenadeFlight(from, velocity);
        const float dt = 1f / 30f;
        int steps = Mathf.CeilToInt(GrenadeRules.Fuse(kind) / dt);
        for (int i = 0; i < steps && !flight.Resting && !(kind == GrenadeKind.Fire && flight.Landed); i++) flight.Step(this, dt);
        return flight.Position;
    }

    // ---------------------------------------------------------------- Atış

    /// <summary>Bu bilgisayarda yürütülen asker seçili bombasını attı.</summary>
    public void Throw(Soldier soldier)
    {
        GrenadeKind kind = soldier.Belt.Selected;
        if (_match.Frozen || Full || !soldier.Belt.Use(kind)) return;
        (Vector3 from, Vector3 velocity) = Aim(soldier);
        if (_match.Authority)
        {
            Launch(soldier, kind, from, velocity);
            return;
        }
        soldier.EndProtection();
        // Konuk beklemeden görür; numarasını ve sonucunu oda sahibi verir.
        _token++;
        Add(-_token, _token, soldier, kind, from, velocity, 0f);
        _net!.SendThrow((int)kind, _token, from, velocity);
    }

    /// <summary>Oda sahibinde: bombayı uçurur ve herkese duyurur.</summary>
    public void Launch(Soldier owner, GrenadeKind kind, Vector3 from, Vector3 velocity, int token = 0)
    {
        if (!_match.Authority || Full) return;
        Thrown++;
        owner.EndProtection();
        Add(++_id, token, owner, kind, from, velocity, 0f);
        _net?.SendGrenade(_id, owner.Id, (int)kind, from, velocity, 0f, token);
    }

    /// <summary>Oda sahibinde: konuğun atma isteğini denetler.</summary>
    public void RemoteThrow(int peer, int kind, int token, Vector3 from, Vector3 velocity)
    {
        if (_match.SoldierOf(peer) is not { } owner) return;
        float speed = velocity.Length();
        bool ok = !_match.Frozen && owner.Alive && !Full && kind is >= 0 and < GrenadeRules.Kinds
            && _match.RateTime >= _next[owner.Id]
            && speed is > GrenadeRules.Speed - 3f and < GrenadeRules.Speed + 3f
            && Mathf.Abs(from.X) < Half.X && Mathf.Abs(from.Z) < Half.Y
            && owner.Fits(from) && !owner.Skill.BarsBomb && !owner.Skill.Set.Barred(owner, null)
            && owner.Belt.Use((GrenadeKind)kind);
        if (!ok)
        {
            Rejected++;
            _net!.SendThrowRefused(peer, token, owner.Belt.Counts);
            return;
        }
        // Paketler sıkışık gelebilir: süre biraz kısa tutulur.
        _next[owner.Id] = _match.RateTime + GrenadeBelt.Lock * 0.6f;
        Launch(owner, (GrenadeKind)kind, from, velocity, token);
    }

    private void Add(int id, int token, Soldier owner, GrenadeKind kind, Vector3 from, Vector3 velocity, float age)
    {
        if (Full) Remove(_lobs[0]);
        _body = (_body + 1) % GrenadeRules.Most;
        var lob = new Lob { Id = id, Token = token, Owner = owner, Side = owner.Team, Kind = kind, Flight = new GrenadeFlight(from, velocity), Age = age, Body = _body };
        _lobs.Add(lob);
        Effects.Throw(lob.Body, kind, from, velocity, owner);
        if (owner.Belt.Now != GrenadeBelt.Step.Swing) owner.Belt.Swing(); // Uzaktaki askerin kolu da savrulur.
    }

    private void Remove(Lob lob)
    {
        _lobs.Remove(lob);
        Effects.Hide(lob.Body);
    }

    // ---------------------------------------------------------------- Uçuş ve etkiler

    public override void _PhysicsProcess(double delta)
    {
        if (_match.Over) return;
        float dt = (float)delta;
        foreach (Soldier soldier in _match.Soldiers)
        {
            ref var blind = ref _blind[soldier.Id];
            blind.Left = soldier.Alive ? Mathf.Max(0f, blind.Left - dt) : 0f;
        }
        for (int i = _lobs.Count - 1; i >= 0; i--) if (i < _lobs.Count) Fly(_lobs[i], dt);
        for (int i = _areas.Count - 1; i >= 0; i--) if (i < _areas.Count) Last(_areas[i], dt);
    }

    private void Fly(Lob lob, float dt)
    {
        lob.Age += dt;
        bool broken = lob.Kind == GrenadeKind.Fire && lob.Flight.Landed;
        float knock = broken ? 0f : lob.Flight.Step(this, dt);
        Effects.Move(lob.Body, lob.Flight, dt, knock);
        float fuse = GrenadeRules.Fuse(lob.Kind);
        if (lob.Age < fuse && !(lob.Kind == GrenadeKind.Fire && lob.Flight.Landed)) return;
        if (_match.Authority) Detonate(lob);
        else if (lob.Age > fuse + 3f) Remove(lob); // Oda sahibinden haber gelmedi.
    }

    private void Detonate(Lob lob)
    {
        Vector3 at = lob.Flight.Position;
        Remove(lob);
        // Ateş ve sis havada kalmaz, altındaki yere iner.
        bool ground = Trace(at + Vector3.Up * 0.05f, at + Vector3.Down * 22f, out Vector3 floor, out _);
        if (lob.Kind == GrenadeKind.Fire && !ground) return;
        if (lob.Kind == GrenadeKind.Fire) at = floor;
        if (lob.Kind == GrenadeKind.Smoke) at = (ground ? floor : at) + Vector3.Up * GrenadeRules.SmokeLift;

        (int[] ids, float[] times) = lob.Kind == GrenadeKind.Flash ? Dazzle(at) : ([], []);
        _net?.SendBurst(lob.Id, (int)lob.Kind, lob.Owner.Id, at, 0f, ids, times);
        Show(lob.Kind, lob.Owner, lob.Side, at, 0f, ids, times);
        if (lob.Kind == GrenadeKind.Frag) Blast(lob.Owner, lob.Side, at);
    }

    /// <summary>Kendine ve rakibe işler, takım arkadaşına işlemez.</summary>
    private bool Hurts(Soldier owner, Team side, Soldier other) => owner == other || _match.Settings.Solo || side != other.Team;

    private void Blast(Soldier owner, Team side, Vector3 at)
    {
        at += Vector3.Up * 0.12f; // Yerdeki pürüz ışınları kesmesin.
        foreach (Soldier soldier in _match.Soldiers)
        {
            if (!soldier.Alive || !Hurts(owner, side, soldier)) continue;
            Vector3 feet = soldier.GlobalPosition + Vector3.Up * 0.25f * Soldier.Scale, near = Geometry3D.GetClosestPointToSegment(at, feet, soldier.EyePosition);
            float damage = GrenadeRules.Blast(Mathf.Max(0f, at.DistanceTo(near) - Soldier.Radius));
            if (damage < 1f || !(Clear(at, soldier.ChestPosition) || Clear(at, soldier.EyePosition) || Clear(at, feet))) continue;
            _match.ApplyDamage(owner, soldier, damage, false, cause: DamageCause.Blast, side: side);
        }
        _match.BlastObjects(owner, side, at);
    }

    private (int[] Ids, float[] Times) Dazzle(Vector3 at)
    {
        List<int> ids = [];
        List<float> times = [];
        foreach (Soldier soldier in _match.Soldiers)
        {
            if (!soldier.Alive || soldier.Protected) continue;
            Vector3 eye = soldier.EyePosition, to = at + Vector3.Up * 0.1f - eye;
            Vector3 look = -Basis.FromEuler(new Vector3(soldier.Cmd.Pitch, soldier.Cmd.Yaw, 0f)).Z;
            float time = GrenadeRules.Blind(to.Length(), look.Dot(to.Normalized()));
            if (time <= 0f || !Clear(eye + to, eye) || Smoky(eye, eye + to)) continue;
            ids.Add(soldier.Id);
            times.Add(time);
        }
        return ([.. ids], [.. times]);
    }

    /// <summary>Açılan bombanın sonucu bütün ekranlarda aynı yoldan gösterilir.</summary>
    private void Show(GrenadeKind kind, Soldier owner, Team side, Vector3 at, float age, int[] ids, float[] times)
    {
        for (int i = 0; i < Mathf.Min(ids.Length, times.Length); i++)
        {
            if (ids[i] < 0 || ids[i] >= _blind.Length || times[i] <= _blind[ids[i]].Left) continue;
            _blind[ids[i]] = (times[i], times[i]);
            Soldier dazzled = _match.Soldiers[ids[i]];
            if (dazzled.IsLocal) Effects.Ring(times[i]);
            // Bot bu adımın tetiğini kör olmadan önce çekti; körken mermisi çıkmasın.
            if (_match.HasBot(dazzled)) dazzled.Cmd = dazzled.Cmd with { Fire = false };
        }
        if (kind == GrenadeKind.Frag) Effects.Blast(at);
        else if (kind == GrenadeKind.Flash) Effects.Pop(at);
        else
        {
            // En eskisi yerini yenisine bırakır.
            if (_areas.Count(a => a.Kind == kind) >= GrenadeRules.Most / 2) End(_areas.First(a => a.Kind == kind));
            int look = 0;
            while (look < GrenadeRules.Most / 2 - 1 && _areas.Any(a => a.Kind == kind && a.Look == look)) look++;
            var area = new Area { Kind = kind, Owner = owner, Side = side, Center = at, Age = age, Beat = GrenadeRules.FireBeat, Look = look };
            if (kind == GrenadeKind.Fire) area.Spots = Spread(at);
            _areas.Add(area);
            if (kind == GrenadeKind.Fire) Effects.Burn(look, at, area.Spots, age);
            else Effects.Smoke(look, at, age, this);
        }
        Burst?.Invoke(kind, owner, at);
    }

    /// <summary>Ateşin tuttuğu yer: ortadan görünen ve altında zemin olan noktalar. Duvarın arkasına geçmez.</summary>
    private Vector3[] Spread(Vector3 center)
    {
        const int reach = (int)(GrenadeRules.FireRadius / SpotGap);
        List<Vector3> spots = [center];
        Vector3 from = center + Vector3.Up * 0.45f;
        for (int x = -reach; x <= reach; x++)
        for (int z = -reach; z <= reach; z++)
        {
            Vector3 to = from + new Vector3(x, 0f, z) * SpotGap;
            if ((x == 0 && z == 0) || to.DistanceTo(from) > GrenadeRules.FireRadius || !Clear(from, to)) continue;
            if (Trace(to, to + Vector3.Down * 1.1f, out Vector3 floor, out Vector3 normal) && normal.Y > 0.6f) spots.Add(floor);
        }
        return [.. spots];
    }

    private void Last(Area area, float dt)
    {
        area.Age += dt;
        if (area.Age >= area.Life)
        {
            End(area);
            return;
        }
        if (area.Kind != GrenadeKind.Fire || !_match.Authority) return;
        area.Beat -= dt;
        if (area.Beat > 0f) return;
        area.Beat += GrenadeRules.FireBeat;
        foreach (Soldier soldier in _match.Soldiers)
            if (soldier.Alive && Hurts(area.Owner, area.Side, soldier) && area.Burns(soldier.GlobalPosition, Touch))
                _match.ApplyDamage(area.Owner, soldier, GrenadeRules.FireDamage * GrenadeRules.FireBeat, false, cause: DamageCause.Fire, side: area.Side);
    }

    private void End(Area area)
    {
        _areas.Remove(area);
        if (area.Kind == GrenadeKind.Fire) Effects.Quench(area.Look);
        else Effects.Clear(area.Look);
    }

    // ---------------------------------------------------------------- Ağ

    /// <summary>Yeni gelen konuğa havadaki bombaları, ateşleri ve sisleri anlatır.</summary>
    public void Describe(int peer)
    {
        foreach (Lob lob in _lobs) _net!.SendGrenade(lob.Id, lob.Owner.Id, (int)lob.Kind, lob.Flight.Position, lob.Flight.Velocity, lob.Age, 0, peer);
        foreach (Area area in _areas) _net!.SendBurst(0, (int)area.Kind, area.Owner.Id, area.Center, area.Age, [], [], peer);
    }

    public void ShowGrenade(int id, int ownerId, int kind, Vector3 from, Vector3 velocity, float age, int token)
    {
        if (_match.Over || ownerId < 0 || ownerId >= _match.Soldiers.Count) return;
        Soldier owner = _match.Soldiers[ownerId];
        if (owner.IsLocal && token > 0 && _lobs.Find(l => l.Token == token && l.Id < 0) is { } mine)
        {
            mine.Id = id; // Zaten uçuyor, yalnız numarası geldi.
            return;
        }
        if (!owner.IsLocal) owner.Belt.Use((GrenadeKind)kind);
        Add(id, 0, owner, (GrenadeKind)kind, from, velocity, age);
    }

    public void ShowBurst(int id, int kind, int ownerId, Vector3 at, float age, int[] ids, float[] times)
    {
        if (_match.Over || ownerId < 0 || ownerId >= _match.Soldiers.Count) return;
        if (id > 0 && _lobs.Find(l => l.Id == id) is { } lob) Remove(lob);
        Show((GrenadeKind)kind, _match.Soldiers[ownerId], _match.Soldiers[ownerId].Team, at, age, ids, times);
    }

    /// <summary>Oda sahibi atışı kabul etmedi: bomba geri döner.</summary>
    public void ShowRefused(int token, int[] left)
    {
        if (_lobs.Find(l => l.Token == token && l.Id < 0) is { } lob) Remove(lob);
        _match.LocalSoldier?.Belt.Set(left);
    }
}
