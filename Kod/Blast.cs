using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Bir saçmanın vardığı yer.</summary>
public readonly record struct Pellet(Vector3 To, Vector3 Normal, Soldier? Victim, bool HitWorld, bool Headshot);

/// <summary>
/// Saçmalı atış. Desen sabittir (ortada bir, çevresinde üç ve dört saçma): bakılan yönü bilen her bilgisayar aynı saçmaları bulur,
/// bu yüzden ağdan atış başına tek kayıt geçer.
/// </summary>
public static class Blast
{
    public const int Count = 8;
    /// <summary>İç ve dış halkanın açısı (derece); asker boyuyla ölçeklenir ki kaç saçmanın değdiği uzaklığa göre aynı kalsın.</summary>
    private const float Inner = 1.1f * Soldier.Scale, Outer = 2.4f * Soldier.Scale;
    /// <summary>Ağdaki kayıtta bakış yönünü gösteren noktanın uzaklığı.</summary>
    public const float Reach = 40f;

    /// <summary>Saçmaların bakışa göre sapması (radyan): sağa ve yukarı.</summary>
    public static readonly Vector2[] Pattern =
    [
        Vector2.Zero,
        .. Enumerable.Range(0, 3).Select(i => Vector2.FromAngle(Mathf.DegToRad(90f + i * 120f)) * Mathf.DegToRad(Inner)),
        .. Enumerable.Range(0, 4).Select(i => Vector2.FromAngle(Mathf.DegToRad(45f + i * 90f)) * Mathf.DegToRad(Outer)),
    ];

    /// <summary>Saçmaların yolunu bulur; ilki ortadakidir.</summary>
    public static Pellet[] Trace(Soldier shooter, Vector3 from, Vector3 direction)
    {
        Basis look = Basis.LookingAt(direction, Mathf.Abs(direction.Y) > 0.999f ? Vector3.Right : Vector3.Up);
        return Array.ConvertAll(Pattern, offset => shooter.Land(from, from + (look * new Vector3(offset.X, offset.Y, -1f)).Normalized() * Weapon.Range));
    }
}

public partial class Soldier
{
    /// <summary>Tek saçmanın vardığı yer; askerler, mermide olduğu gibi ekranda göründükleri yerde aranır.</summary>
    public Pellet Land(Vector3 from, Vector3 to)
    {
        bool hit = Trace(from, ref to, out Vector3 normal, out Soldier? victim, out Vector3 feet);
        return new Pellet(to, normal, victim, hit && victim is null, victim is not null && to.Y - feet.Y > victim._height - HeadSize);
    }
}

public partial class Match
{
    /// <summary>Bir askere giren saçmalar: ilkinin yeri, sayıları ve kaçının kafaya geldiği.</summary>
    private readonly record struct Group(Soldier Victim, Vector3 Spot, int Count, int Heads)
    {
        public bool Headshot => Heads * 2 > Count;

        public float Damage(WeaponSpec gun, Vector3 from)
        {
            float distance = from.DistanceTo(Spot);
            return gun.Damage(distance, false) * (Count - Heads) + gun.Damage(distance, true) * Heads;
        }
    }

    /// <summary>Bu bilgisayarda yürütülen bir asker saçmalı silahla ateş etti. Saçmaların hasarı toplanır, isabet bir kez işlenir.</summary>
    public void ReportBlast(Soldier shooter, Vector3 from, Vector3 direction)
    {
        Shots++;
        if (_bots.TryGetValue(shooter, out BotController? bot)) bot.OnFired();
        Pellet[] pellets = Blast.Trace(shooter, from, direction);
        ShowBlast(shooter, from, pellets);
        Group[] groups =
        [
            .. pellets.Where(p => p.Victim is { } v && Hostile(v, shooter)).GroupBy(p => p.Victim!)
                .Select(g => new Group(g.Key, g.First().To, g.Count(), g.Count(p => p.Headshot))),
        ];
        if (!Authority)
        {
            foreach (Group g in groups)
                if (g.Victim.Alive) Damaged?.Invoke(new DamageInfo(shooter, g.Victim, 0f, g.Headshot, false, WeaponKind.Shotgun));
            _net!.SendBlast(from, direction, [.. groups.Select(g => g.Spot)], [.. groups.SelectMany(g => new[] { (byte)g.Victim.Id, (byte)g.Count, (byte)g.Heads })]);
            return;
        }
        QueueBlast(shooter, from, direction);
        foreach (Group g in groups) ApplyDamage(shooter, g.Victim, g.Damage(Arsenal.Of(WeaponKind.Shotgun), from), g.Headshot, WeaponKind.Shotgun);
    }

    /// <summary>Oda sahibinde: konuğun saçmalı atışını denetler, herkese gösterir, gerekiyorsa hasar verir. hits: her isabet için asker, saçma ve kafa sayısı.</summary>
    public void RemoteBlast(int peer, Vector3 from, Vector3 direction, Vector3[] spots, byte[] hits)
    {
        Soldier? shooter = SoldierOf(peer);
        if (shooter is null || Frozen) return;
        if (!shooter.Alive) { LateShots++; return; }
        WeaponSpec gun = Arsenal.Of(WeaponKind.Shotgun);
        float now = _tick / 60f, next = Mathf.Max(_shotBudget.GetValueOrDefault(shooter), now - Mathf.Min(gun.FireInterval * 8f, 0.75f));
        bool ok = shooter.Carries(gun.Kind) && next <= now + gun.FireInterval && shooter.WasNear(from + Vector3.Down * 1.3f * Soldier.Scale, 2.5f, 60)
            && direction.IsFinite() && direction.LengthSquared() > 0.5f && spots.Length <= gun.Pellets && hits.Length == spots.Length * 3;
        if (!ok) { RejectedShots++; return; }
        _shotBudget[shooter] = next + gun.FireInterval * 0.9f;

        Shots++;
        direction = direction.Normalized();
        ShowBlast(shooter, from, Blast.Trace(shooter, from, direction));
        QueueBlast(shooter, from, direction);
        int left = gun.Pellets;
        for (int i = 0; i < spots.Length; i++)
        {
            (int id, int count, int heads) = (hits[i * 3], hits[i * 3 + 1], hits[i * 3 + 2]);
            if (id >= _soldiers.Count || count < 1 || heads > count || (left -= count) < 0) { RejectedShots++; return; }
            Soldier victim = _soldiers[id];
            if (!Hostile(victim, shooter) || !victim.Alive) continue;
            // Konuk rakibi biraz geçmişten görür: orada mıydı, saçmanın yolu üstünde miydi, arada duvar var mı?
            bool fair = victim.WasNear(spots[i], Soldier.Radius + 0.74f, 45) && (spots[i] - from).AngleTo(direction) < Mathf.DegToRad(4f * Soldier.Scale) && ClearShot(from, spots[i]);
            if (!fair) { RejectedShots++; continue; }
            var group = new Group(victim, spots[i], count, heads);
            ApplyDamage(shooter, victim, group.Damage(gun, from), group.Headshot, gun.Kind);
        }
    }

    /// <summary>Ses, alev ve kovan bir kez çıkar (ortadaki saçma atışın kendisidir), öbür saçmaların yalnız izi görünür.</summary>
    private void ShowBlast(Soldier shooter, Vector3 from, Pellet[] pellets)
    {
        ShotFired?.Invoke(new ShotInfo(shooter, from, pellets[0].To, pellets[0].Normal, pellets[0].Victim, pellets[0].HitWorld, WeaponKind.Shotgun));
        Effects.Pellets(shooter, pellets);
    }

    private void QueueBlast(Soldier shooter, Vector3 from, Vector3 direction) =>
        _net?.QueueShot(new ShotInfo(shooter, from, from + direction * Blast.Reach, Vector3.Up, null, false, WeaponKind.Shotgun));
}

public partial class Net
{
    public void SendBlast(Vector3 from, Vector3 direction, Vector3[] spots, byte[] hits)
    {
        if (IsClient) RpcId(1, MethodName.SprayAsked, from, direction, spots, hits);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SprayAsked(Vector3 from, Vector3 direction, Vector3[] spots, byte[] hits)
    {
        if (IsHost) _match()?.RemoteBlast(Multiplayer.GetRemoteSenderId(), from, direction, spots, hits);
    }
}

public partial class Effects
{
    /// <summary>Ortadakinin dışındaki saçmaların izi ve deliği.</summary>
    public void Pellets(Soldier shooter, Pellet[] pellets)
    {
        Vector3 muzzle = shooter.IsLocal ? _match.Player!.View.MuzzlePosition : shooter.Model.Muzzle.GlobalPosition;
        foreach (Pellet pellet in pellets.AsSpan(1))
        {
            Tracer(muzzle, pellet.To);
            if (pellet.HitWorld) Hole(pellet.To, pellet.Normal);
        }
    }
}
