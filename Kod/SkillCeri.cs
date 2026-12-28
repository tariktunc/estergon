using Godot;

namespace Estergon;

/// <summary>ÇERİ: SARGI, DÜDÜK, SEMAVER. Semaverin kendisi SkillObjects'tedir; burada yalnız konur.</summary>
public sealed class SkillCeri : SkillSet
{
    /// <summary>Semaver bu kadar öne konur ki koyanın bacağının içinde durmasın (m).</summary>
    private const float Ahead = 0.8f;

    public override bool Ready => true;

    public override Refusal? CanStart(Soldier me, SkillSlot slot) => slot switch
    {
        SkillSlot.Two when !AnyoneNeeds(me) => Refusal.Resting, // Sınıra takılan düdük harcanmaz.
        SkillSlot.Power when !me.Skill.Match!.FeetPlace(me, Ahead, out _) => Refusal.Nowhere,
        _ => null,
    };

    private static bool AnyoneNeeds(Soldier me)
    {
        if (me.Skill.MayTake(SkillKind.Duduk)) return true;
        foreach (Soldier mate in me.Skill.Match!.Mates(me, SkillTable.Duduk.Reach)) if (mate.Skill.MayTake(SkillKind.Duduk)) return true;
        return false;
    }

    public override void Start(Soldier me, SkillSlot slot)
    {
        Match match = me.Skill.Match!;
        if (slot == SkillSlot.One) me.Skill.ShotLock = Mathf.Max(me.Skill.ShotLock, SkillTable.Sargi.Lowered);
        if (slot == SkillSlot.Two)
        {
            float time = me.Skill.Kit[slot]!.Time;
            if (match.Authority) foreach (Soldier mate in match.Mates(me, SkillTable.Duduk.Reach)) Hurry(mate, time);
            Hurry(me, time); // Konukta da hemen; geri çevrilirse sonraki paket siler.
        }
        if (slot == SkillSlot.Power && match.Authority && match.FeetPlace(me, Ahead, out Vector3 place)) match.Put(me, SkillKind.Semaver, place, me.Cmd.Yaw);
    }

    private static void Hurry(Soldier soldier, float time)
    {
        if (!soldier.Skill.MayTake(SkillKind.Duduk)) return;
        soldier.Skill.SpeedUp(SkillTable.Duduk.Speed, time);
        if (soldier.Skill.Match!.Authority) soldier.Skill.Took(SkillKind.Duduk, SkillTable.Duduk.FriendRest);
    }

    public override void Tick(Soldier me, SkillSlot slot, float dt)
    {
        Match match = me.Skill.Match!;
        if (slot != SkillSlot.One || !match.Authority) return;
        float time = me.Skill.Kit[slot]!.Time;
        me.Skill.Mend(SkillTable.Sargi.Self / time, dt);
        foreach (Soldier mate in match.Mates(me, SkillTable.Sargi.Reach))
            if (mate.SinceDamage > me.Skill.Age(slot)) mate.Skill.Mend(SkillTable.Sargi.Friend / time, dt); // Sargı sürerken vurulan arkadaşınki de kesilir.
    }

    /// <summary>Vurulunca sargı biter.</summary>
    public override void Hurt(Soldier me)
    {
        if (me.Skill.Active(SkillSlot.One)) me.Skill.Finish(SkillSlot.One, cut: true);
    }

    public override bool Healing(Soldier me) => me.Skill.Active(SkillSlot.One);
    public override float Lowers(SkillSlot slot) => slot switch { SkillSlot.One => SkillTable.Sargi.Lowered, SkillSlot.Two => 0.35f, _ => SkillTable.Windup };

    /// <summary>E: yaralı ve görülmüyor. R: bölgeye giderken arkadaşı yakın. T: bölgede arkadaşı yakın, çevresinde yaralı var ya da kendisi görülmeden yaralı.</summary>
    public override bool BotWants(in BotSense bot, SkillSlot slot)
    {
        Soldier me = bot.Me;
        if (slot == SkillSlot.One) return me.Health < 60f && bot.Unseen > 1f;
        float low = slot == SkillSlot.Power ? 75f : 60f; // Semaver on saniye iyileştirir: hafif yaralıya da değer.
        int near = 0, hurt = me.Health < low ? 1 : 0;
        foreach (Soldier mate in bot.Match.Mates(me, slot == SkillSlot.Two ? SkillTable.Duduk.Reach : SkillTable.Semaver.Reach))
        {
            near++;
            if (mate.Health < low) hurt++;
        }
        bool inside = bot.Objective?.Contains(me.GlobalPosition) == true;
        if (slot == SkillSlot.Two) return near > 0 && !inside && !bot.Sees && me.HorizontalSpeed > 3f && (bot.Objective is not null || bot.Match.Zones.Count == 0);
        return inside && near > 0 || hurt > 1 || hurt > 0 && bot.Unseen > 1f;
    }
}
