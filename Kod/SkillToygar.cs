using Godot;

namespace Estergon;

/// <summary>
/// TOYGAR: SEKİŞ, SESSİZ AYAK, KANAT. Fırlama, askeri yürüten bilgisayarda hareketin yerine geçer ve her adımda çarpışmayla ilerler; oda
/// sahibi konuğunkinde yalnız kuralları, kilitleri ve süreyi tutar. KANAT sürerken T yine basılır, her basış bir fırlamadır.
/// </summary>
public sealed class SkillToygar : SkillSet
{
    /// <summary>Önü bundan kısa bir yolda kapalıysa fırlanmaz, hak da gitmez (m).</summary>
    private const float Least = 0.5f;
    /// <summary>Bot en az bu kadar açık yola fırlar (m).</summary>
    private const float BotRoom = 3.5f;

    public override bool Ready => true;
    public override bool Repeats(SkillSlot slot) => slot == SkillSlot.Power;

    public override Refusal? CanStart(Soldier me, SkillSlot slot)
    {
        SkillState skill = me.Skill;
        bool dash = slot == SkillSlot.One || slot == SkillSlot.Power && skill.Again(slot, me.Remote ? SkillTable.Slack : 0f);
        if (!dash) return null;
        if (skill.Slowed) return Refusal.Locked;
        if (slot == SkillSlot.Power && skill.Windup <= 0f && skill.Dashes <= 0) return Refusal.Empty;
        if (skill.DashRest > (me.Remote ? SkillTable.Slack : 0f)) return Refusal.Resting;
        if (me.Remote) return null; // Ayağı yerde mi, önü açık mı: konuğun kendi bilgisayarı bakar.
        if (skill.AirDashed && !me.IsOnFloor()) return Refusal.Locked;
        return Room(me, WayOf(me), Least) < Least ? Refusal.Nowhere : null;
    }

    public override void Start(Soldier me, SkillSlot slot)
    {
        if (slot == SkillSlot.One) Leap(me);
        else if (slot == SkillSlot.Power) me.Skill.Dashes = SkillTable.Kanat.Dashes;
    }

    public override void Repeat(Soldier me, SkillSlot slot)
    {
        me.Skill.Dashes = Mathf.Max(0, me.Skill.Dashes - 1);
        Leap(me);
    }

    public override void End(Soldier me, SkillSlot slot, bool cut)
    {
        switch (slot)
        {
            case SkillSlot.One when cut: me.Skill.DashLeft = 0f; break;
            case SkillSlot.Two: me.Skill.BladeLock = Mathf.Max(me.Skill.BladeLock, SkillTable.SessizAyak.BladeAfter); break;
            case SkillSlot.Power: me.Skill.Dashes = 0; break;
        }
    }

    /// <summary>Saldıran ve vurulan yine duyulur.</summary>
    public override void Attacked(Soldier me) => Hurt(me);

    public override void Hurt(Soldier me)
    {
        if (me.Skill.Active(SkillSlot.Two)) me.Skill.Finish(SkillSlot.Two, cut: true);
    }

    public override bool Quiet(Soldier me) => me.Skill.Active(SkillSlot.Two);
    public override bool MayStab(Soldier me) => !me.Skill.Active(SkillSlot.Two);
    public override bool Barred(Soldier me, WeaponKind? kind) => kind is { } held && Arsenal.Of(held).Melee && me.Skill.Active(SkillSlot.Two);
    public override bool Dashing(Soldier me) => me.Skill.DashLeft > 0f;

    // ---------------------------------------------------------------- Fırlama

    /// <summary>Basılan yön; tuşa basılmıyorsa bakılan yön.</summary>
    private static Vector3 WayOf(Soldier me)
    {
        Vector2 move = me.Cmd.Move.LengthSquared() > 0.01f ? me.Cmd.Move.Normalized() : new Vector2(0f, -1f);
        return new Basis(Vector3.Up, me.Cmd.Yaw) * new Vector3(move.X, 0f, move.Y);
    }

    private static void Leap(Soldier me)
    {
        SkillState skill = me.Skill;
        skill.ShotLock = Mathf.Max(skill.ShotLock, SkillTable.Sekis.ShotLock);
        skill.BombLock = Mathf.Max(skill.BombLock, SkillTable.Sekis.BombLock);
        skill.BladeLock = Mathf.Max(skill.BladeLock, SkillTable.Sekis.BladeLock);
        skill.DashLeft = SkillTable.Sekis.Dash;
        skill.DashRest = SkillTable.Kanat.Gap;
        if (me.Remote)
        {
            skill.Match!.GrantDash(me);
            return;
        }
        bool grounded = me.IsOnFloor();
        me.BreakSlide();
        skill.AirDashed = !grounded;
        skill.DashRoom = grounded ? SkillTable.Sekis.Ground : SkillTable.Sekis.Air;
        skill.DashPace = skill.DashRoom / SkillTable.Sekis.Dash;
        skill.DashWay = WayOf(me);
    }

    public override bool MoveOverride(Soldier me, ref Vector3 horizontal, float dt)
    {
        SkillState skill = me.Skill;
        if (me.IsOnFloor()) skill.AirDashed = false;
        if (skill.DashPace <= 0f) return false;
        float step = Mathf.Min(skill.DashPace * dt, skill.DashRoom);
        if (skill.DashLeft <= 0f || skill.Slowed || !Footing(me, me.GlobalPosition + skill.DashWay * step)) step = 0f; // Kesildi ya da ilerisi boşluk
        horizontal = skill.DashWay * (step / dt);
        skill.DashRoom -= step;
        skill.DashLeft = step <= 0f || skill.DashRoom < 0.001f ? 0f : skill.DashLeft - dt;
        return true;
    }

    /// <summary>Adımdan sonra: duvara ya da askere dayanan durur, yokuş yukarı savurmaz, yolu biten kendi hızına iner.</summary>
    public override void Moved(Soldier me, float rise)
    {
        SkillState skill = me.Skill;
        if (skill.DashPace <= 0f) return;
        Vector3 speed = me.Velocity;
        speed.Y = Mathf.Min(speed.Y, Mathf.Max(rise, 0f));
        float along = speed.Dot(skill.DashWay);
        bool blocked = along < skill.DashPace * 0.4f;
        for (int i = 0; i < me.GetSlideCollisionCount() && !blocked; i++) blocked = me.GetSlideCollision(i).GetCollider() is Soldier;
        if (blocked || skill.DashLeft <= 0f)
        {
            skill.DashLeft = skill.DashRoom = skill.DashPace = 0f;
            Vector3 after = skill.DashWay * Mathf.Clamp(along, 0f, me.FullPace);
            (speed.X, speed.Z) = (after.X, after.Z);
        }
        me.Velocity = speed;
    }

    /// <summary>Bu noktanın altında 4 metre içinde zemin var mı ve nokta haritanın içinde mi?</summary>
    private static bool Footing(Soldier me, Vector3 at)
    {
        Match match = me.Skill.Match!;
        return Mathf.Abs(at.X) < match.Map.HalfX - Soldier.Radius && Mathf.Abs(at.Z) < match.Map.HalfZ - Soldier.Radius
            && match.Grenades.Trace(at + Vector3.Up, at + Vector3.Down * SkillTable.Sekis.Floor, out _, out _);
    }

    /// <summary>Bu yöne ne kadar yol açık: duvara, boşluğa ya da haritanın kenarına dek (m).</summary>
    private static float Room(Soldier me, Vector3 way, float length)
    {
        Vector3 chest = me.GlobalPosition + Vector3.Up * Soldier.CrouchHeight * 0.6f;
        if (me.Skill.Match!.Grenades.Trace(chest, chest + way * (length + Soldier.Radius), out Vector3 wall, out _)) length = Mathf.Max(0f, chest.DistanceTo(wall) - Soldier.Radius);
        for (float gone = Mathf.Min(1f, length); gone > 0f; gone = Mathf.Min(gone + 1f, length))
        {
            if (!Footing(me, me.GlobalPosition + way * gone)) return gone - 1f;
            if (gone >= length) break;
        }
        return length;
    }

    // ---------------------------------------------------------------- Bot

    /// <summary>
    /// E: vurulup canı azalınca yana ya da sipere. R: bölgeye ya da kaybettiği rakibe dolanırken. T: iki düşman yakındayken; sürerken yana fırlar.
    /// </summary>
    public override bool BotWants(in BotSense bot, SkillSlot slot)
    {
        Soldier me = bot.Me;
        switch (slot)
        {
            case SkillSlot.One: return Pressed(me) && Escape(bot) is not null;
            case SkillSlot.Two:
                bool going = bot.Objective is { } zone ? !zone.Safe(me.Team) && zone.Center.DistanceTo(me.GlobalPosition) is > 8f and < 30f : bot.Target is not null || bot.Unseen > 3f;
                return !bot.Sees && going && me.HorizontalSpeed > Soldier.SilentSpeed;
            default:
                if (me.Skill.Active(SkillSlot.Power)) return Flight(bot) is not null;
                if (!bot.Sees) return false;
                int near = 0;
                foreach (Soldier other in bot.Match.Soldiers) if (bot.Match.Notices(me, other, 20f) || BotController.Hears(bot.Match, me, other, 20f)) near++;
                return near >= 2;
        }
    }

    /// <summary>Fırlayacağı yöne basar. Yol aramak ışın ister: yalnız gerçekten fırlayacağı anda bakar.</summary>
    public override void BotAim(in BotSense bot, SkillSlot slot, ref SoldierCommand cmd)
    {
        Vector3? found = slot == SkillSlot.One ? Pressed(bot.Me) ? Escape(bot) : null : slot == SkillSlot.Power && bot.Me.Skill.Active(SkillSlot.Power) ? Flight(bot) : null;
        if (found is not { } way) return;
        Vector3 local = way.Rotated(Vector3.Up, -cmd.Yaw);
        cmd.Move = new Vector2(local.X, local.Z);
    }

    /// <summary>Az önce vuruldu ve canı azaldı.</summary>
    private static bool Pressed(Soldier me) => me.Health < 60f && me.SinceDamage < 1f;

    /// <summary>
    /// KANAT'ta: rakip görüşteyken yana, siper bulursa oraya; uzaktaysa çapraz öne de. Gözden yitirince koştuğu yöne fırlar: kovalar ya da bölgesine varır.
    /// </summary>
    private static Vector3? Flight(in BotSense bot)
    {
        Soldier me = bot.Me;
        if (me.Skill.Dashes <= 0 || me.Skill.DashRest > 0f) return null; // Işın atmadan önce
        if (bot.Sees) return bot.Distance > 2.5f ? Escape(bot, bold: bot.Distance > 9f) : null;
        Vector3 way = new(me.Velocity.X, 0f, me.Velocity.Z);
        if (bot.Unseen < 0.4f || way.Length() < 4f || bot.Target is null && bot.Match.Zones.Count > 0 && bot.Objective?.Safe(me.Team) != false) return null;
        way = way.Normalized();
        return Room(me, way, SkillTable.Sekis.Ground) >= SkillTable.Sekis.Ground ? way : null;
    }

    /// <summary>Yana ve geriye beş yönden, yolu açık olanların en iyisi: sonunda rakibin göremediği yer yeğlenir. bold: çapraz öne de fırlar.</summary>
    private static Vector3? Escape(in BotSense bot, bool bold = false)
    {
        Soldier me = bot.Me;
        Vector3 threat = bot.Target is { } rival ? rival.GlobalPosition - me.GlobalPosition : new Basis(Vector3.Up, me.Cmd.Yaw) * Vector3.Forward;
        threat.Y = 0f;
        if (threat.LengthSquared() < 0.01f) return null;
        threat = threat.Normalized();
        float length = me.IsOnFloor() ? SkillTable.Sekis.Ground : SkillTable.Sekis.Air, best = 0f;
        Vector3? found = null;
        bool left = (Engine.GetPhysicsFrames() / 120 + (ulong)me.Id) % 2 == 0; // Hep aynı yana kaçmasın.
        foreach (float angle in (System.ReadOnlySpan<float>)[90f, -90f, 135f, -135f, 180f, 50f, -50f])
        {
            if (Mathf.Abs(angle) < 90f && !bold) continue;
            Vector3 way = threat.Rotated(Vector3.Up, Mathf.DegToRad(angle));
            float room = Room(me, way, length);
            if (room < Mathf.Min(BotRoom, length)) continue;
            float worth = room + (angle > 0f == left ? 0.5f : 0f);
            if (bot.Target is { } eyes && bot.Match.Grenades.Trace(eyes.EyePosition, me.ChestPosition + way * room, out _, out _)) worth += 4f;
            if (worth > best) (best, found) = (worth, way);
        }
        return found;
    }
}

public partial class Soldier
{
    /// <summary>Elindeki silahla, sessiz ilerlemeden varabildiği hız.</summary>
    public float FullPace => Pace((Crouching ? CrouchSpeed : RunSpeed) * Weapon.Spec.Mobility);

    /// <summary>Fırlama kaymayı keser.</summary>
    public void BreakSlide()
    {
        if (Sliding) StopSlide();
    }
}
