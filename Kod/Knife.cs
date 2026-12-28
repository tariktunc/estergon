using System.Collections.Generic;
using Godot;

namespace Estergon;

/// <summary>Herkesin yanında taşıdığı bıçak: yakındaki rakibe savrulur, arkadan tek vuruşta öldürür. Bıçağın yerine seçilen tokat (Slap) aynı menzille ve hızla, her yandan öldürür.</summary>
public static class Knife
{
    /// <summary>Gözden başlayan menzil (metre).</summary>
    public const float Reach = 1.8f * Soldier.Scale;
    /// <summary>Kurbanın arkasında tek vuruşun geçerli olduğu yay (derece).</summary>
    public const float BackArc = 100f;
    /// <summary>Oda sahibinin konuğa tanıdığı pay: gecikme yüzünden yay ve menzil biraz geniş tutulur.</summary>
    public const float LagArc = 40f, LagReach = 0.5f * Soldier.Scale;

    public static readonly WeaponSpec Spec = new()
    {
        Kind = WeaponKind.Knife, Class = GunClass.Knife, Name = "BIÇAK", Melee = true,
        MagazineSize = 0, StartReserve = 0, FireInterval = 0.5f, ReloadTime = 1f, DrawTime = 0.3f,
        NearDamage = 55f, FarDamage = 55f, FalloffStart = Reach, FalloffEnd = Reach + 1f, HeadMultiplier = 2f, // Çarpan arkadan vuruşundur: 110 hasar
        AimTime = 0.15f, AimZoom = 1f, Mobility = 1.1f, Sound = (1f, 0f),
    };

    /// <summary>Savuruşun aradığı yönler: sağa ve aşağıya açı (derece). Ortadaki önce gelir.</summary>
    public static readonly (float Side, float Down)[] Fan = [(0f, 0f), (9f, 0f), (-9f, 0f), (0f, 15f), (18f, 0f), (-18f, 0f), (11f, 15f), (-11f, 15f), (0f, 32f)];

    /// <summary>Saldıran, kurbanın arkasında mı?</summary>
    public static bool Behind(Vector3 from, Soldier victim, float slack = 0f)
    {
        var way = new Vector2(victim.GlobalPosition.X - from.X, victim.GlobalPosition.Z - from.Z);
        var facing = new Vector2(-Mathf.Sin(victim.Cmd.Yaw), -Mathf.Cos(victim.Cmd.Yaw));
        return Mathf.Abs(facing.AngleTo(way)) < Mathf.DegToRad((BackArc + slack) * 0.5f);
    }

    /// <summary>Tek vuruşta öldüren isabet: tokatta hepsi, bıçakta arkadan gelen.</summary>
    public static bool Deadly(Soldier shooter, Vector3 from, Soldier victim, float slack = 0f) => shooter.Slaps || Behind(from, victim, slack);

    /// <summary>Oda sahibinin menzil denetimi; ateşli silahlarda uzaklığa bakılmaz.</summary>
    public static bool Reaches(Soldier shooter, WeaponSpec gun, Vector3 from, Vector3 to) =>
        !gun.Melee || from.DistanceTo(to) < (gun.Kind == WeaponKind.Cutter ? shooter.CutReach : Reach) + LagReach;
}

public partial class Soldier
{
    /// <summary>
    /// Bıçak savuruşu: birkaç ışınlık yelpazedeki ilk rakibi bulur. Işınlar duvarda durduğu için arkasındakine değmez.
    /// </summary>
    private void Stab()
    {
        Vector3 from = EyePosition, to = from, normal = Vector3.Up;
        PhysicsDirectSpaceState3D space = GetWorld3D().DirectSpaceState;
        Soldier? victim = null;
        bool wall = false, cuts = Cutting;
        float reach = cuts ? CutReach : Knife.Reach;
        for (int i = 0; i < Knife.Fan.Length && victim is null; i++)
        {
            (float side, float down) = Knife.Fan[i];
            float pitch = Mathf.Max(Cmd.Pitch - Mathf.DegToRad(down), -1.5f);
            Vector3 end = from - Basis.FromEuler(new Vector3(pitch, Cmd.Yaw - Mathf.DegToRad(side), 0f)).Z * reach;
            var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(from, end, Layers.World | Layers.Soldiers, [GetRid()]));
            var found = hit.Count > 0 ? hit["collider"].AsGodotObject() as Soldier : null;
            if (found is not null && _match.Hostile(this, found)) victim = found;
            else if (i > 0) continue; // Boşa giden savuruşun izi ortadaki ışındır.
            to = hit.Count > 0 ? hit["position"].AsVector3() : end;
            normal = hit.Count > 0 ? hit["normal"].AsVector3() : Vector3.Up;
            wall = hit.Count > 0 && found is null;
        }
        _match.ReportShot(new ShotInfo(this, from, to, normal, victim, wall, Blade.Kind), victim is not null && !cuts && Knife.Deadly(this, from, victim));
    }
}

public partial class SoldierModel
{
    private const float SlashTime = 0.36f;
    private float _slash = 10f;

    /// <summary>Öbür askerlerin savuruşu: bıçak öne yatar, sağ yukarıdan sola yay çizer. Sol el yerinde kalır.</summary>
    private Transform3D Slash()
    {
        if (_model.Kind == WeaponKind.Cutter) return Cutter.Sweep(_slash / Cutter.SweepTime, FromRight, _model.Hold);
        if (_model.Name == Slap.Name) return Slap.Reach(_slash / Slap.Time, FromRight);
        float t = _slash / SlashTime;
        if (t >= 1f) return Transform3D.Identity;
        float reach = Mathf.Sin(t * Mathf.Pi), sweep = Mathf.SmoothStep(0f, 0.55f, t) * (1f - Mathf.SmoothStep(0.65f, 1f, t));
        float raise = Mathf.Sin(Mathf.Min(1f, t * 2.5f) * Mathf.Pi);
        return new Transform3D(new Basis(Vector3.Up, 1.0f * sweep - 0.4f * raise) * new Basis(Vector3.Right, -0.8f * reach), new Vector3(0.08f * raise - 0.16f * sweep, 0.10f * raise, -0.16f * reach));
    }
}

public partial class BotController
{
    private bool? _close; // Ana silahı ateşe hazır değilken ötekilere sarılacak mı? Her bitişte bir kez karar verir.

    /// <summary>Çatışmada istenen yuva: ana silahın mermisi bitmişse yakındaki rakibe tabanca, dibindekine bıçak.</summary>
    private HeldSlot CloseSlot(float distance)
    {
        if (_soldier.Cutting) return HeldSlot.Knife;
        Weapon main = _soldier.Main;
        if (main.Magazine > 0 && !main.Reloading)
        {
            _close = null;
            return HeldSlot.Main;
        }
        _close ??= _rng.Randf() < _skill.CloseChance;
        if (_close == false) return HeldSlot.Main;
        if (distance < (_soldier.Held == HeldSlot.Knife ? 3f : 2.2f) * Soldier.Scale) return HeldSlot.Knife;
        return distance < 16f && _soldier.Sidearm.Magazine > 0 ? HeldSlot.Pistol : HeldSlot.Main;
    }
}

public partial class Effects
{
    /// <summary>Bıçak savruldu: iz, kovan, alev ve delik yok; duvara değerse tınlar ve biraz toz kalkar.</summary>
    private void Slash(ShotInfo shot)
    {
        shot.Shooter.Model.Fire();
        if (shot.Shooter.Slaps)
        {
            Swat(shot);
            return;
        }
        if (shot.Shooter.IsLocal) Flat(Sounds.KnifeSwing, -8f, (float)GD.RandRange(0.94, 1.06));
        else Voice(Sounds.KnifeSwing, shot.From, -4f, 2.5f);
        if (!shot.HitWorld) return;
        Voice(Sounds.KnifeWall, shot.To, -5f, 3f);
        Dust(shot);
    }

    private void Dust(ShotInfo shot)
    {
        CpuParticles3D dust = _dust[_dustIndex = (_dustIndex + 1) % DustCount];
        dust.GlobalPosition = shot.To + shot.Normal * 0.03f;
        dust.Direction = shot.Normal;
        dust.Restart();
    }

    /// <summary>Bıçağın ete saplanması; vurulan yerden duyulur.</summary>
    private void Cut(DamageInfo info)
    {
        if (info.Kind != WeaponKind.Knife || info.Cause != DamageCause.Weapon || info.Attacker.IsLocal && info.Echo) return;
        if (info.Attacker.Slaps) Voice(Sounds.SlapHit, info.Victim.ChestPosition, 2f, 7f, top: 1f); // Şaklaması bıçaktan çok uzağa gider.
        else Voice(Sounds.KnifeHit, info.Victim.ChestPosition, -2f, 3f);
    }
}
