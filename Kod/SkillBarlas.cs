using Godot;

namespace Estergon;

/// <summary>
/// BARLAS: IŞIN KESKİSİ, SAVURMA, TAM GÜÇ. E ile T keskiyi ele verir (Cutter.cs) ve onu en hızlı koşan yapar. SAVURMA silah eldeyken
/// saldırıyı keser ve yavaşlatır; keski eldeyken ikisi de serbesttir, ama mermi daha az zayıflar.
/// </summary>
public sealed class SkillBarlas : SkillSet
{
    /// <summary>Oda sahibinin konuğa tanıdığı pay (sn): etkinin başındaki ve sonundaki saldırı yolda gecikmiş olabilir.</summary>
    private const float Late = 0.35f;

    public override bool Ready => true;
    public override bool PowerLocks => true;

    /// <summary>Silah elde SAVURMA: saldırı yok, hız sınırlı.</summary>
    private static bool Guarding(Soldier me) => me.Skill.Active(SkillSlot.Two) && !me.Cutting;

    public override void Start(Soldier me, SkillSlot slot)
    {
        if (slot == SkillSlot.Two) return;
        if (slot == SkillSlot.Power)
            for (var other = SkillSlot.One; other <= SkillSlot.Two; other++)
                if (me.Skill.Active(other)) me.Skill.Finish(other, cut: true);
        me.DrawCutter(slot == SkillSlot.Power ? Cutter.Long : (byte)0);
    }

    public override void End(Soldier me, SkillSlot slot, bool cut)
    {
        SkillState skill = me.Skill;
        if (slot != SkillSlot.Two) me.DropCutter(slot);
        else if (!me.Cutting) skill.ShotLock = skill.BombLock = skill.BladeLock = Mathf.Max(skill.BladeLock, SkillTable.Savurma.After);
    }

    /// <summary>Kalıcı etkenle ve elin hafifliğiyle birlikte tam Keski.Speed'e varır.</summary>
    public override float Speed(Soldier me) =>
        !me.Cutting ? 1f : (me.Skill.Active(SkillSlot.Power) ? SkillTable.TamGuc.Speed : SkillTable.Keski.Speed) / (Soldier.RunSpeed * Cutter.Spec.Mobility * me.Skill.Kit.Speed);

    public override float Ceiling(Soldier me) => Guarding(me) ? SkillTable.Savurma.Speed : float.PositiveInfinity;

    public override float Parry(Soldier me) =>
        me.Skill.Active(SkillSlot.Two) ? me.Cutting ? SkillTable.Savurma.Cutter : SkillTable.Savurma.Gun : me.Skill.Active(SkillSlot.Power) ? SkillTable.TamGuc.Parry : 1f;

    public override bool MayFire(Soldier me) => !Guarding(me);
    public override bool MayStab(Soldier me) => !Guarding(me);
    public override bool MayThrow(Soldier me) => !Guarding(me);

    public override bool Barred(Soldier me, WeaponKind? kind)
    {
        if (kind == WeaponKind.Cutter) return false; // Onun izni Soldier.MayCut'tadır.
        SkillState skill = me.Skill;
        bool Deep(SkillSlot slot) => skill.Active(slot) && skill.Age(slot) > Late && skill.Left(slot) > Late;
        return Deep(SkillSlot.Power) || Deep(SkillSlot.Two) && !me.Cutting;
    }

    /// <summary>E: düşman 3-9 m'de köşenin ardında. R: önden vurulurken, keskiyle yaklaşırken ya da silahı ateşe hazır değilken. T: düşman 15 m içinde.</summary>
    public override bool BotWants(in BotSense bot, SkillSlot slot) => slot switch
    {
        SkillSlot.One => !bot.Sees && (bot.Target is { } lost ? bot.Distance is > 3f and < 9f ? lost : null : BotController.Footsteps(bot.Match, bot.Me, 3f, 9f)) is { } prey
            && BotController.Walkable(bot.Match, bot.Me, prey.GlobalPosition, 14f),
        SkillSlot.Two => bot.Sees && bot.Me.SinceDamage < 0.7f && bot.Distance > 4f && (bot.Me.Cutting || bot.Me.Weapon.Reloading || bot.Me.Health < 45f),
        _ => bot.Target is { } rival && bot.Distance < 15f && BotController.Walkable(bot.Match, bot.Me, rival.GlobalPosition, 20f),
    };
}
