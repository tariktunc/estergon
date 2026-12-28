using Godot;

namespace Estergon;

/// <summary>TUNGA: OMUZ ZIRHI, KÖPÜK, KALE. Köpüğün yavaşlatması SkillObjects'tedir; burada yalnız atılır.</summary>
public sealed class SkillTunga : SkillSet
{
    public override bool Ready => true;

    public override Refusal? CanStart(Soldier me, SkillSlot slot) => slot == SkillSlot.Two && !Spot(me, out _) ? Refusal.Nowhere : null;

    private static bool Spot(Soldier me, out Vector3 place)
    {
        Match match = me.Skill.Match!;
        return match.FindPlace(me, me.Skill.Aim, SkillTable.Kopuk.Reach, out place) && !match.NearEnemySpawn(me, place);
    }

    public override void Start(Soldier me, SkillSlot slot)
    {
        Match match = me.Skill.Match!;
        if (slot == SkillSlot.One) me.Skill.ShotLock = Mathf.Max(me.Skill.ShotLock, SkillTable.OmuzZirhi.NoFire);
        if (!match.Authority) return;
        float time = me.Skill.Kit[slot]!.Time;
        switch (slot)
        {
            case SkillSlot.One:
                me.Skill.GiveShield(SkillTable.OmuzZirhi.Shield, time);
                break;
            case SkillSlot.Two:
                if (Spot(me, out Vector3 place)) match.Put(me, SkillKind.Kopuk, place, me.Skill.Aim.X);
                break;
            default:
                me.Skill.GiveShield(SkillTable.Kale.Self, time);
                foreach (Soldier mate in match.Mates(me, SkillTable.Kale.Reach))
                    if (mate.Skill.MayTake(SkillKind.Kale) && mate.Skill.GiveShield(SkillTable.Kale.Friend, time)) mate.Skill.Took(SkillKind.Kale, SkillTable.Kale.FriendRest);
                break;
        }
    }

    public override float Lowers(SkillSlot slot) => slot switch { SkillSlot.One => SkillTable.OmuzZirhi.NoFire, SkillSlot.Two => 0.35f, _ => SkillTable.Windup };

    /// <summary>Köpük rakibin ayağına, görmüyorsa gireceği bölgenin ortasına.</summary>
    public override void BotAim(in BotSense bot, SkillSlot slot, ref SoldierCommand cmd)
    {
        if (slot != SkillSlot.Two) return;
        Vector3? at = bot.Sees ? bot.Target!.GlobalPosition : bot.Objective is { } zone ? zone.Center : null;
        if (at is not { } spot) return;
        Vector3 way = spot - bot.Me.EyePosition;
        (cmd.Yaw, cmd.Pitch) = (Mathf.Atan2(-way.X, -way.Z), Mathf.Clamp(Mathf.Atan2(way.Y, new Vector2(way.X, way.Z).Length()), -1.5f, 1.5f));
    }

    /// <summary>E: yaralıyken görüşte rakip var ya da çekişmeli bölgeye giriyor. R: rakip köpüğün menzilinde ya da bölge çekişmeli. T: çatışmada, yanında arkadaşı varken ya da rakip yakınken; bölge çekişmeliyse iki arkadaşıyla.</summary>
    public override bool BotWants(in BotSense bot, SkillSlot slot)
    {
        Soldier me = bot.Me;
        float far = bot.Objective is { } zone ? zone.Center.DistanceTo(me.GlobalPosition) : float.PositiveInfinity;
        switch (slot)
        {
            case SkillSlot.One:
                return bot.Sees && me.Health < 80f || bot.Objective is { Contested: true } && far < bot.Objective.Radius + 5f;
            case SkillSlot.Two:
                return bot.Sees ? bot.Distance is > 5f and < SkillTable.Kopuk.Reach - 2f : bot.Objective is { Contested: true } && far is > 5f and < SkillTable.Kopuk.Reach - 1f;
            default:
                int near = 0;
                foreach (Soldier _ in bot.Match.Mates(me, SkillTable.Kale.Reach)) near++;
                if (bot.Sees) return near >= 1 || bot.Distance < 15f; // En büyük kalkan kendisininkidir: yalnızken de açar.
                return near >= 2 && (bot.Objective is { Contested: true } && far < bot.Objective.Radius + 5f || bot.Clue(20f, 3f) is not null);
        }
    }
}
