using System;
using System.Collections.Generic;
using Godot;

namespace KasabaCephesi;

/// <summary>Bölgenin sahibi değişti. Owner boşsa bölge yalnızca rakibin elinden çıktı (tarafsız).</summary>
public readonly record struct ZoneChange(Zone Zone, Team? Owner, Team By);

/// <summary>Haritadaki ele geçirilebilen bir bölge (A, B ya da C).</summary>
public sealed class Zone(int index, string place, Vector3 center, float radius, Vector3[] spots)
{
    private const float Tall = 8f;

    public int Index { get; } = index;
    public string Letter { get; } = ((char)('A' + index)).ToString();
    public string Place { get; } = place;
    public Vector3 Center { get; } = center;
    public float Radius { get; } = radius;
    /// <summary>Botların bölge içinde duracağı yerlerin ortaları.</summary>
    public IReadOnlyList<Vector3> Spots { get; } = spots;

    public Team? Owner { get; set; }
    /// <summary>Bayrağın durumu: +1 tümüyle mavi, 0 tarafsız, -1 tümüyle kırmızı.</summary>
    public float Progress { get; set; }
    /// <summary>İki takım da içeride; bayrak kımıldamaz.</summary>
    public bool Contested { get; set; }

    public bool Contains(Vector3 p) =>
        p.Y > Center.Y - 1.5f && p.Y < Center.Y + Tall && new Vector2(p.X - Center.X, p.Z - Center.Z).LengthSquared() < Radius * Radius;

    public static float Sign(Team team) => team == Team.Blue ? 1f : -1f;
    /// <summary>Bayrağın bu takıma göre durumu: 1 bizde, -1 rakipte.</summary>
    public float ProgressFor(Team team) => Progress * Sign(team);
    /// <summary>Bölge bu takımda ve bayrak tam tepede.</summary>
    public bool Safe(Team team) => Owner == team && !Contested && ProgressFor(team) > 0.98f;
}

/// <summary>Bölge kapmaca kuralları. Yalnızca maçın kararlarını veren bilgisayarda işler.</summary>
public sealed class Conquest(IReadOnlyList<Zone> zones)
{
    /// <summary>Tek kişinin tarafsız bölgeyi alma süresi; rakibinkini almak iki katı sürer.</summary>
    public const float CaptureTime = 5f;
    /// <summary>Her bölge sahibine bu aralıkla bir puan kazandırır.</summary>
    public const float ScoreEvery = 2f;
    private const float ReturnTime = 10f;
    private const int MostHelpers = 4;

    private float _untilScore = ScoreEvery;

    public void Step(float dt, IReadOnlyList<Soldier> soldiers, int[] score, Action<ZoneChange> changed)
    {
        foreach (Zone zone in zones) Capture(zone, dt, soldiers, changed);
        _untilScore -= dt;
        if (_untilScore > 0f) return;
        _untilScore += ScoreEvery;
        foreach (Zone zone in zones) if (zone.Owner is { } owner) score[(int)owner]++;
    }

    private static void Capture(Zone zone, float dt, IReadOnlyList<Soldier> soldiers, Action<ZoneChange> changed)
    {
        int blue = 0, red = 0;
        foreach (Soldier s in soldiers)
        {
            if (!s.Alive || !zone.Contains(s.GlobalPosition)) continue;
            if (s.Team == Team.Blue) blue++;
            else red++;
        }
        zone.Contested = blue > 0 && red > 0;
        if (zone.Contested) return;
        if (blue + red == 0)
        {
            // Boş kalan bölgede bayrak sahibine geri döner.
            zone.Progress = Mathf.MoveToward(zone.Progress, zone.Owner is { } home ? Zone.Sign(home) : 0f, dt / ReturnTime);
            return;
        }

        Team by = blue > 0 ? Team.Blue : Team.Red;
        float goal = Zone.Sign(by), speed = (1f + 0.5f * (Mathf.Min(blue + red, MostHelpers) - 1)) / CaptureTime;
        zone.Progress = Mathf.MoveToward(zone.Progress, goal, speed * dt);
        if (zone.Owner is { } owner && owner != by && zone.ProgressFor(owner) <= 0f)
        {
            zone.Owner = null;
            changed(new ZoneChange(zone, null, by));
        }
        if (zone.Owner is null && Mathf.IsEqualApprox(zone.Progress, goal))
        {
            zone.Owner = by;
            changed(new ZoneChange(zone, by, by));
        }
    }
}
