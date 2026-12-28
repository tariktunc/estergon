using Godot;

namespace Estergon;

/// <summary>YAMAN: YANKI, KULAK, GÜMBÜRTÜ. Hoparlörün sesi her ekranda kendi yaşından çalar (SkillMarkSounds); burada yalnız atılır.</summary>
public sealed class SkillYaman : SkillSet
{
    /// <summary>KULAK bu arayla dinler, halka en çok bu kadar kalır (sn).</summary>
    private const float Every = 0.5f, Mark = 0.9f;

    public override bool Ready => true;

    public override Refusal? CanStart(Soldier me, SkillSlot slot) =>
        slot == SkillSlot.One && !me.Skill.Match!.FindPlace(me, me.Skill.Aim, SkillTable.Yanki.Reach, out _) ? Refusal.Nowhere : null;

    public override void Start(Soldier me, SkillSlot slot)
    {
        Match match = me.Skill.Match!;
        switch (slot)
        {
            case SkillSlot.One:
                if (match.Authority && match.FindPlace(me, me.Skill.Aim, SkillTable.Yanki.Reach, out Vector3 place)) match.Put(me, SkillKind.Yanki, place, me.Skill.Aim.X);
                break;
            case SkillSlot.Two:
                match.ListenAround(me, Every, Mark);
                break;
            default:
                match.Drum(me);
                break;
        }
    }

    public override void Tick(Soldier me, SkillSlot slot, float dt)
    {
        if (slot != SkillSlot.Two) return;
        float age = me.Skill.Age(slot), left = me.Skill.Left(slot) - dt;
        if (left > 0.05f && Mathf.FloorToInt((age + dt) / Every) > Mathf.FloorToInt(age / Every)) me.Skill.Match!.ListenAround(me, Every, Mathf.Min(Mark, left)); // İşaret, dinlemeden uzun yaşamaz.
    }

    /// <summary>Ateş edince dinleme hemen biter.</summary>
    public override void Fired(Soldier me)
    {
        if (me.Skill.Active(SkillSlot.Two)) me.Skill.Finish(SkillSlot.Two, cut: true);
    }

    public override float Cap(Soldier me) => me.Skill.Active(SkillSlot.Two) ? SkillTable.Kulak.Speed : SkillTable.TopSpeed;

    public override float Lowers(SkillSlot slot) => slot switch { SkillSlot.One => 0.35f, SkillSlot.Two => 0f, _ => SkillTable.Windup };

    /// <summary>YANKI, gideceği yolun yanına: rakip onu orada sansın.</summary>
    public override void BotAim(in BotSense bot, SkillSlot slot, ref SoldierCommand cmd)
    {
        if (slot != SkillSlot.One || (bot.Objective?.Center ?? bot.Clue(30f, 8f)) is not { } at) return;
        (cmd.Yaw, cmd.Pitch) = (bot.Towards(at).Yaw + (bot.Me.Id % 2 == 0 ? 0.7f : -0.7f), -0.05f);
    }

    /// <summary>E: bölgeye ya da ipucuna yaklaşırken. R: haber dört saniyeden yeniyse, köşeden önce. T: gördüğü iki rakip 13 metrede; bölgesinde ya da yanında arkadaşı varken, Er Meydanı'nda dibindeyken bir; vurulurken ve tek rakip kendisine bakarken çalmaz.</summary>
    public override bool BotWants(in BotSense bot, SkillSlot slot)
    {
        Soldier me = bot.Me;
        switch (slot)
        {
            case SkillSlot.One:
                float far = bot.Objective?.Center.DistanceTo(me.GlobalPosition) ?? float.PositiveInfinity;
                return !bot.Sees && (bot.Objective is { } goal ? !goal.Safe(me.Team) && far is > 9f and < 30f : bot.Unseen > 1f && bot.Clue(30f, 8f) is not null);
            case SkillSlot.Two:
                return !bot.Sees && bot.Clue(SkillTable.Kulak.Reach, 4f) is not null;
            default:
                if (me.SinceDamage < 1f) return false; // Hazırlıkta silahı iner: vurulurken davul çalan düşer.
                int close = 0;
                bool home = false;
                foreach (Zone zone in bot.Match.Zones) home |= zone.Contains(me.GlobalPosition);
                foreach (Soldier s in bot.Match.Soldiers) if (bot.Match.Notices(me, s, SkillTable.Gumburtu.Reach - 1f)) close++;
                if (close == 1 && !home) foreach (Soldier _ in bot.Match.Mates(me, SkillTable.Gumburtu.Reach)) home = true; // Yavaşlayanı ikisi birden vurur.
                if (bot.Match.Settings.Mode == GameMode.Deathmatch && bot.Distance < 9f) home = true; // Arkadaşı yok; yakındaki tek rakibe de vurur.
                // Tek rakip kendisine bakıyorsa silahını indirmez.
                if (close == 1 && bot.Target is { } rival && Mathf.Abs(Mathf.AngleDifference(rival.Cmd.Yaw, bot.Towards(rival.GlobalPosition).Yaw + Mathf.Pi)) < 0.6f) return false;
                return close >= (home ? 1 : 2);
        }
    }
}
