using Godot;

namespace Estergon;

/// <summary>TOLGA: DÖRT GÖZ, ÇINGIRAK, TAN VAKTİ. Kimin görüldüğü ve görüntünün kime gittiği SkillSight'tadır; burada yalnız zamanı ve yeri var.</summary>
public sealed class SkillTolga : SkillSet
{
    public override bool Ready => true;

    public override Refusal? CanStart(Soldier me, SkillSlot slot) => slot switch
    {
        SkillSlot.One when !me.Skill.Match!.MayLook(me, me.Remote ? SkillTable.Slack : 0f) => Refusal.Resting,
        SkillSlot.Two when !Spot(me, out _) => Refusal.Nowhere,
        _ => null,
    };

    private static bool Spot(Soldier me, out Vector3 place)
    {
        Match match = me.Skill.Match!;
        return match.FeetPlace(me, 0.7f, out place) && !match.NearEnemySpawn(me, place);
    }

    public override void Start(Soldier me, SkillSlot slot)
    {
        Match match = me.Skill.Match!;
        if (slot == SkillSlot.Two && match.Authority && Spot(me, out Vector3 place)) match.Put(me, SkillKind.Cingirak, place, me.Cmd.Yaw);
        if (slot == SkillSlot.Power) match.SendWave(me);
    }

    /// <summary>TAN VAKTİ'nin ara dalgaları: Every saniyenin katı bu adımda geçildiyse.</summary>
    public override void Tick(Soldier me, SkillSlot slot, float dt)
    {
        if (slot != SkillSlot.Power) return;
        const float every = SkillTable.TanVakti.Every;
        float age = me.Skill.Age(slot);
        int wave = Mathf.FloorToInt((age + dt) / every);
        if (wave > Mathf.FloorToInt(age / every) && wave < SkillTable.TanVakti.Waves - 1) me.Skill.Match!.SendWave(me);
    }

    /// <summary>DÖRT GÖZ hazırlığının, TAN VAKTİ süresinin sonunda bakar. Ölünce ikisi de olmaz.</summary>
    public override void End(Soldier me, SkillSlot slot, bool cut)
    {
        if (cut || !me.Alive) return;
        if (slot == SkillSlot.One) me.Skill.Match!.LookAhead(me);
        if (slot == SkillSlot.Power) me.Skill.Match!.SendWave(me);
    }

    public override float Lowers(SkillSlot slot) => slot switch { SkillSlot.One => SkillTable.DortGoz.Delay, SkillSlot.Two => 0.45f, _ => SkillTable.Windup };

    /// <summary>DÖRT GÖZ, gireceği bölgeye; bölgesiz kipte taze ipucunun olduğu yere.</summary>
    public override void BotAim(in BotSense bot, SkillSlot slot, ref SoldierCommand cmd)
    {
        if (slot != SkillSlot.One || (bot.Objective?.Center ?? bot.Clue(25f, 6f)) is not { } at) return;
        (cmd.Yaw, cmd.Pitch) = bot.Towards(at + Vector3.Up);
    }

    /// <summary>E: bölgeye girmeden. R: alınmış bölgede. T: saldırıda. Bölgesiz kipte ipucuna ve uzun süredir görmediğine bakar.</summary>
    public override bool BotWants(in BotSense bot, SkillSlot slot)
    {
        if (bot.Sees) return false;
        Soldier me = bot.Me;
        Zone? goal = bot.Objective;
        float far = goal?.Center.DistanceTo(me.GlobalPosition) ?? float.PositiveInfinity;
        switch (slot)
        {
            case SkillSlot.One:
                return goal is not null ? !goal.Safe(me.Team) && far > goal.Radius + 1f && far < goal.Radius + 14f : bot.Unseen > 1f && bot.Clue(25f, 6f) is not null;
            case SkillSlot.Two:
                foreach (Zone zone in bot.Match.Zones) if (zone.Owner == me.Team && zone.Contains(me.GlobalPosition)) return true;
                return bot.Match.Zones.Count == 0 && bot.Unseen > 5f && me.HorizontalSpeed < 1f;
            default:
                return goal is not null ? goal.Owner != me.Team && far < 32f : bot.Unseen > 1f && bot.Clue(40f, 6f) is not null;
        }
    }
}
