using System;
using System.Collections.Generic;
using System.IO;
using Godot;

namespace Estergon;

/// <summary>Bir askerin ağdan giden anlık durumu.</summary>
public struct SoldierState
{
    public const int Size = 15; // Write ile yazılan bayt sayısı
    public const byte CrouchBit = 1, SilentBit = 2, AimBit = 4, ReloadBit = 8, GroundBit = 16;
    private const float PositionScale = 256f; // 4 mm hassasiyet, ±128 m

    public Vector3 Position;
    public Vector2 Velocity;
    public float Yaw, Pitch;
    public byte Flags;
    public WeaponKind Weapon;
    public byte Look; // Eldeki silahın deseni, bıçağın biçimi
    public byte Life; // Kaçıncı doğuş: ölmeden önceki geç kalmış paketleri ayıklar.

    public void Write(BinaryWriter w)
    {
        w.Write((short)Mathf.Clamp(Mathf.RoundToInt(Position.X * PositionScale), -32767, 32767));
        w.Write((short)Mathf.Clamp(Mathf.RoundToInt(Position.Y * PositionScale), -32767, 32767));
        w.Write((short)Mathf.Clamp(Mathf.RoundToInt(Position.Z * PositionScale), -32767, 32767));
        w.Write((sbyte)Mathf.Clamp(Mathf.RoundToInt(Velocity.X * 12f), -127, 127));
        w.Write((sbyte)Mathf.Clamp(Mathf.RoundToInt(Velocity.Y * 12f), -127, 127));
        w.Write((ushort)(Mathf.PosMod(Yaw, Mathf.Tau) / Mathf.Tau * 65535f));
        w.Write((short)(Mathf.Clamp(Pitch, -1.6f, 1.6f) / 1.6f * 32767f));
        w.Write((byte)(Flags | (Life & 7) << 5));
        w.Write((byte)Weapon);
        w.Write(Look);
    }

    public static SoldierState Read(BinaryReader r)
    {
        var s = new SoldierState
        {
            Position = new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) / PositionScale,
            Velocity = new Vector2(r.ReadSByte(), r.ReadSByte()) / 12f,
            Yaw = Mathf.Wrap(r.ReadUInt16() / 65535f * Mathf.Tau, -Mathf.Pi, Mathf.Pi),
            Pitch = r.ReadInt16() / 32767f * 1.6f,
        };
        byte bits = r.ReadByte();
        s.Flags = (byte)(bits & 31);
        s.Life = (byte)(bits >> 5);
        s.Weapon = Arsenal.Of((WeaponKind)r.ReadByte()).Kind; // Tanınmayan değer en yakın silaha çekilir.
        s.Look = Looks.Valid(s.Weapon, r.ReadByte());
        return s;
    }

    public readonly bool Has(byte bit) => (Flags & bit) != 0;
}

/// <summary>
/// Karşı tarafın saatini izler. Paketler düzensiz gelse de askerler biraz geçmişten,
/// pürüzsüz oynatılır; gecikme payı ölçülen düzensizliğe göre kendini ayarlar.
/// </summary>
public sealed class StreamClock
{
    private double _offset, _render;
    private double _jitter = 0.012;
    private bool _started;
    private int _order;

    /// <summary>Paketin sıra baytı: yollandığı fizik adımı. Kaybolan paketler buradan sayılır.</summary>
    public static byte Order(ulong tick) => (byte)(tick & 127);

    /// <summary>Kaybolan paketlerin payı (0-1).</summary>
    public double Loss { get; private set; }

    public double Delay => Math.Clamp(0.055 + _jitter * 2.5, 0.075, 0.28);

    public void Observe(double remote, double local, byte order)
    {
        Count(order);
        double sample = local - remote;
        if (!_started || Math.Abs(sample - _offset) > 1.5)
        {
            _started = true;
            _offset = sample;
            _render = remote - Delay;
            return;
        }
        _jitter += (Math.Abs(sample - _offset) - _jitter) * 0.05;
        _offset += (sample - _offset) * (sample < _offset ? 0.2 : 0.01);
    }

    /// <summary>Paketler iki adımda bir gelir; aradaki boşluk kayıptır. Karşı tarafın takılması kayıp sayılmaz: adımları da durmuştur.</summary>
    private void Count(byte order)
    {
        int gap = _started ? (order - _order) & 127 : 2;
        if (gap is 0 or > 64) // Kayıp sanılan paket sırasını şaşırıp sonradan geldi.
        {
            Loss = Math.Max(0.0, Loss - 0.01);
            return;
        }
        _order = order;
        int steps = Math.Clamp(gap / 2, 1, 10);
        Loss += (steps - 1.0 - Loss * steps) * 0.01;
    }

    /// <summary>Oynatma zamanını ilerletir. Sapma sıçramayla değil, hafif hızlanıp yavaşlayarak kapanır.</summary>
    public double Advance(double local, double dt)
    {
        if (!_started) return 0;
        return _render = Glide(_render, local - _offset - Delay, dt);
    }

    /// <summary>Saati bir adım ilerletir ve istenene yaklaştırır; çok sapmışsa doğrudan ona geçer.</summary>
    public static double Glide(double time, double wanted, double dt)
    {
        double error = wanted - time - dt;
        return Math.Abs(error) > 0.4 ? wanted : time + dt + Math.Clamp(error * 0.1, -dt * 0.2, dt * 0.2);
    }
}

/// <summary>
/// Giden paketlere yazılan zaman, her fizik adımında bir kez ilerler. Kare uzayınca birikmiş adımlar aynı anda koşar;
/// gerçek saat yazılsaydı asker karşı ekranda önce yavaşlar, sonra sıçrardı.
/// </summary>
public sealed class StepClock
{
    public double Time { get; private set; } = double.NegativeInfinity;

    public void Step(double now, double dt) => Time = StreamClock.Glide(Time, now, dt);
}

/// <summary>Bir askerin gelen durumları; istenen andaki konum iki durum arasından hesaplanır.</summary>
public sealed class StateBuffer
{
    private readonly List<(double Time, SoldierState State)> _states = [];

    public bool Empty => _states.Count == 0;
    /// <summary>En son bildirilen durum; boşken sorulmaz.</summary>
    public SoldierState Newest => _states[^1].State;
    public void Clear() => _states.Clear();

    public void Add(double time, SoldierState state)
    {
        int at = _states.Count;
        while (at > 0 && _states[at - 1].Time >= time) at--;
        if (at < _states.Count && (at == 0 || _states[at].Time == time)) return; // Oynatılan andan eski ya da yinelenen paket
        _states.Insert(at, (time, state)); // Sırasını şaşıran paket yerine konur.
        if (_states.Count > 40) _states.RemoveAt(0);
    }

    public SoldierState Sample(double time)
    {
        int last = _states.Count - 1;
        if (time >= _states[last].Time)
        {
            // Paket gelmediyse kısa süre aynı hızla devam eder, sonra bekler.
            SoldierState s = _states[last].State;
            float ahead = (float)Math.Min(time - _states[last].Time, 0.12);
            s.Position += new Vector3(s.Velocity.X, 0f, s.Velocity.Y) * ahead;
            return s;
        }
        for (int i = last - 1; i >= 0; i--)
        {
            if (_states[i].Time > time) continue;
            (double t0, SoldierState a) = _states[i];
            (double t1, SoldierState b) = _states[i + 1];
            if (i > 0) _states.RemoveRange(0, i);
            float t = (float)((time - t0) / (t1 - t0));
            SoldierState s = t < 0.5f ? a : b;
            s.Position = a.Position.Lerp(b.Position, t);
            s.Velocity = a.Velocity.Lerp(b.Velocity, t);
            s.Yaw = Mathf.LerpAngle(a.Yaw, b.Yaw, t);
            s.Pitch = Mathf.Lerp(a.Pitch, b.Pitch, t);
            return s;
        }
        return _states[0].State;
    }
}

/// <summary>Oda sahibinin herkese saniyede 30 kez yolladığı paket.</summary>
public sealed class Snapshot
{
    public const int MaxShots = 32;

    public readonly record struct Entry(byte Id, bool Alive, byte Health, SoldierState State, byte Skill = 0);
    public readonly record struct Shot(byte Shooter, Vector3 From, Vector3 To, Vector3 Normal, bool HitWorld, WeaponKind Kind);
    /// <summary>Bir bölgenin durumu; Progress +1 mavi, -1 kırmızı.</summary>
    public readonly record struct Area(Team? Owner, bool Contested, float Progress);

    public double Time;
    public byte Order; // StreamClock.Order
    public float TimeLeft, Warmup;
    public int Blue, Red;
    public readonly List<Area> Areas = [];
    public readonly List<Entry> Soldiers = [];
    public readonly List<Shot> Shots = [];
    /// <summary>Yalnız bu konuğa giden son altı bayt (SkillState.Pack); ortak pakette yoktur.</summary>
    public byte[]? Own;

    public byte[] Write()
    {
        var stream = new MemoryStream(512);
        var w = new BinaryWriter(stream);
        w.Write(Time);
        w.Write(Order);
        w.Write((ushort)Mathf.Clamp(TimeLeft * 10f, 0f, 65535f));
        w.Write((byte)Mathf.Clamp(Warmup * 50f, 0f, 255f));
        w.Write((byte)Blue);
        w.Write((byte)Red);
        w.Write((byte)Areas.Count);
        foreach (Area a in Areas)
        {
            w.Write((byte)((a.Owner is { } owner ? (int)owner + 1 : 0) | (a.Contested ? 4 : 0)));
            w.Write((sbyte)Mathf.RoundToInt(Mathf.Clamp(a.Progress, -1f, 1f) * 100f));
        }
        w.Write((byte)Soldiers.Count);
        foreach (Entry e in Soldiers)
        {
            w.Write((byte)(e.Id | (e.Alive ? 128 : 0)));
            if (!e.Alive)
            {
                w.Write(e.State.Life);
                continue;
            }
            w.Write(e.Health);
            w.Write(e.Skill);
            e.State.Write(w);
        }
        int count = Math.Min(Shots.Count, MaxShots);
        w.Write((byte)count);
        for (int i = 0; i < count; i++) WriteShot(w, Shots[i]);
        return stream.ToArray();
    }

    public static Snapshot Read(byte[] data)
    {
        var r = new BinaryReader(new MemoryStream(data));
        var s = new Snapshot { Time = r.ReadDouble(), Order = r.ReadByte(), TimeLeft = r.ReadUInt16() / 10f, Warmup = r.ReadByte() / 50f, Blue = r.ReadByte(), Red = r.ReadByte() };
        int areas = r.ReadByte();
        for (int i = 0; i < areas; i++)
        {
            byte head = r.ReadByte();
            s.Areas.Add(new Area((head & 3) switch { 1 => Team.Blue, 2 => Team.Red, _ => null }, (head & 4) != 0, r.ReadSByte() / 100f));
        }
        int soldiers = r.ReadByte();
        for (int i = 0; i < soldiers; i++)
        {
            byte head = r.ReadByte();
            bool alive = head >= 128;
            if (alive)
            {
                (byte health, byte skill) = (r.ReadByte(), r.ReadByte());
                s.Soldiers.Add(new Entry((byte)(head & 127), true, health, SoldierState.Read(r), skill));
            }
            else s.Soldiers.Add( new Entry(head, false, 0, new SoldierState { Life = r.ReadByte() }));
        }
        int shots = r.ReadByte();
        for (int i = 0; i < shots; i++) s.Shots.Add(ReadShot(r));
        if (r.ReadBytes(SkillState.PrivateSize) is { Length: SkillState.PrivateSize } own) s.Own = own;
        return s;
    }

    private static void WriteShot(BinaryWriter w, Shot s)
    {
        w.Write((byte)((s.Shooter & 15) | (s.HitWorld ? 128 : 0))); // En çok 16 asker
        w.Write((byte)s.Kind);
        WritePoint(w, s.From);
        WritePoint(w, s.To);
        // Yön iki sayıya iner: sekizyüzlünün yüzüne izdüşer, alt yarısı köşelere katlanır.
        Vector3 n = s.Normal / Mathf.Max(1e-6f, Mathf.Abs(s.Normal.X) + Mathf.Abs(s.Normal.Y) + Mathf.Abs(s.Normal.Z));
        Vector2 flat = n.Y >= 0f ? new Vector2(n.X, n.Z) : Fold(new Vector2(n.X, n.Z));
        w.Write((sbyte)Mathf.RoundToInt(flat.X * 127f));
        w.Write((sbyte)Mathf.RoundToInt(flat.Y * 127f));
    }

    private static Vector2 Fold(Vector2 p) => new((1f - Mathf.Abs(p.Y)) * (p.X < 0f ? -1f : 1f), (1f - Mathf.Abs(p.X)) * (p.Y < 0f ? -1f : 1f));

    private static Shot ReadShot(BinaryReader r)
    {
        byte head = r.ReadByte();
        WeaponKind kind = Arsenal.Known(r.ReadByte());
        Vector3 from = ReadPoint(r), to = ReadPoint(r);
        Vector2 flat = new Vector2(r.ReadSByte(), r.ReadSByte()) / 127f;
        float up = 1f - Mathf.Abs(flat.X) - Mathf.Abs(flat.Y);
        if (up < 0f) flat = Fold(flat);
        return new Shot((byte)(head & 15), from, to, new Vector3(flat.X, up, flat.Y).Normalized(), head >= 128, kind);
    }

    private static void WritePoint(BinaryWriter w, Vector3 p)
    {
        for (int i = 0; i < 3; i++) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(p[i] * 100f), -32767, 32767));
    }

    private static Vector3 ReadPoint(BinaryReader r) => new(r.ReadInt16() / 100f, r.ReadInt16() / 100f, r.ReadInt16() / 100f);
}
