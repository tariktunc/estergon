namespace Estergon;

/// <summary>
/// ALPAGUT: ONARIM, KIZIŞMA, HARLAMA. E ile R beklemez, kor yakar; HARLAMA koru harcamaz, taşınan her kor onu uzatır.
/// Kor sayısı ve aralığı SkillState'tedir.
/// </summary>
public sealed class SkillAlpagut : SkillSet
{
    public override bool Ready => true;
    public override bool Burns => true;
    public override bool PowerLocks => true;

    private static bool Hot(Soldier me) => me.Skill.Active(SkillSlot.Two) || me.Skill.Active(SkillSlot.Power);

    public override float Length(Soldier me, SkillSlot slot) =>
        base.Length(me, slot) + (slot == SkillSlot.Power ? me.Skill.Embers * SkillTable.Harlama.PerEmber : 0f);

    public override void Start(Soldier me, SkillSlot slot)
    {
        if (slot == SkillSlot.Power && me.Skill.Match!.Authority) me.Skill.GiveShield(SkillTable.Harlama.Shield, Length(me, slot));
    }

    public override void Tick(Soldier me, SkillSlot slot, float dt)
    {
        if (slot == SkillSlot.One && me.Skill.Match!.Authority) me.Heal(SkillTable.Onarim.Heal / me.Skill.Kit[slot]!.Time * dt);
    }

    public override float Speed(Soldier me) => Hot(me) ? SkillTable.Kizisma.Speed : 1f;
    public override float Dealt(Soldier me) => Hot(me) ? SkillTable.Kizisma.Damage : 1f;
    public override bool Healing(Soldier me) => me.Skill.Active(SkillSlot.One);

    /// <summary>Vurulunca onarım durur.</summary>
    public override void Hurt(Soldier me)
    {
        if (me.Skill.Active(SkillSlot.One)) me.Skill.Finish(SkillSlot.One, cut: true);
    }

    public override void Killed(Soldier me, Soldier victim)
    {
        if (me.Skill.Active(SkillSlot.Power)) me.Heal(SkillTable.Harlama.PerKill);
    }

    /// <summary>E: yaralı ve görülmüyor. R: düşman görüşte, canı yerinde. T: düşman yakın. Orta ve zor bot bir koru onarıma saklar.</summary>
    public override bool BotWants(in BotSense bot, SkillSlot slot) => slot switch
    {
        SkillSlot.One => bot.Me.Health < 55f && !bot.Sees && bot.Unseen > 1f,
        SkillSlot.Two => bot.Sees && bot.Me.Health > 60f && (bot.Level == Difficulty.Easy || bot.Me.Skill.Embers > 1),
        _ => bot.Target is not null && bot.Distance < 25f,
    };
}
