using System;
using System.Collections.Generic;
using Godot;

namespace Estergon;

/// <summary>Bir yetenek başladı. Age: başlayalı geçen süre (geç giren konukta).</summary>
public readonly record struct SkillEvent(Soldier Soldier, SkillSlot Slot, SkillSpec Skill, float Age);

/// <summary>Yeteneklerin maç tarafı: istek ve denetimi, T yükü, korumanın bitişi ve hasarın yetenekle ilgili basamakları.</summary>
public partial class Match
{
    private readonly int[] _skillUses = new int[Enum.GetValues<SkillKind>().Length];

    /// <summary>Bir asker yetenek kullandı; her bilgisayarda bir kez gelir.</summary>
    public event Action<SkillEvent>? SkillStarted;
    /// <summary>Bu ekrandaki oyuncunun bastığı yetenek şu an olmuyor.</summary>
    public event Action<SkillSlot, Refusal>? SkillDenied;

    /// <summary>Test ölçümü: oda sahibinin kabul ettiği kullanımlar (SkillKind sırasıyla).</summary>
    public IReadOnlyList<int> SkillUses => _skillUses;

    /// <summary>Her fizik adımında: bu bilgisayarın yürüttüğü askerlerin tuşları ve hesapladığı etkiler.</summary>
    private void StepSkills(float dt)
    {
        if (!Skills.On || Frozen) return;
        foreach (Soldier soldier in _soldiers)
        {
            if (!soldier.Active) continue;
            if (!soldier.Remote && soldier.Alive) ReadKeys(soldier);
            if (Authority || soldier.IsLocal) soldier.Skill.Step(dt);
        }
        StepObjects(dt);
    }

    /// <summary>Basılı tutulan tuş bir kez sayılır; aynı adımda basılanlardan ilk sıradaki geçer.</summary>
    private void ReadKeys(Soldier soldier)
    {
        SoldierCommand cmd = soldier.Cmd;
        byte now = (byte)((cmd.Skill1 ? 1 : 0) | (cmd.Skill2 ? 2 : 0) | (cmd.Skill3 ? 4 : 0));
        int fresh = now & ~soldier.Skill.Pressed;
        soldier.Skill.Pressed = now;
        for (int i = 0; i < SkillState.Slots && soldier.Skill.Usable; i++)
        {
            if ((fresh & 1 << i) == 0) continue;
            UseSkill(soldier, (SkillSlot)i, new Vector2(cmd.Yaw, cmd.Pitch));
            return;
        }
    }

    /// <summary>Bu bilgisayarda yürütülen asker bir yetenek istedi. Konuk etkisini hemen gösterir, kararı oda sahibi verir.</summary>
    private void UseSkill(Soldier soldier, SkillSlot slot, Vector2 aim)
    {
        SkillState skill = soldier.Skill;
        if (!Authority && skill.Waiting) return; // Önceki isteğin yanıtı yolda.
        if (skill.Judge(slot, aim) is { } reason)
        {
            if (soldier.IsLocal) SkillDenied?.Invoke(slot, reason);
            return;
        }
        if (Authority) Accept(soldier, slot, aim);
        else
        {
            _net!.AskSkill(skill.NextRequest(), soldier.Life, slot, aim);
            Begin(soldier, slot, aim);
        }
    }

    private void Accept(Soldier soldier, SkillSlot slot, Vector2 aim)
    {
        SkillSpec spec = soldier.Skill.Kit[slot]!;
        _skillUses[(int)spec.Kind]++;
        Begin(soldier, slot, aim);
        _net?.SendSkill(soldier, slot, 0f);
    }

    private void Begin(Soldier soldier, SkillSlot slot, Vector2 aim)
    {
        soldier.Skill.Aim = aim;
        soldier.Skill.Begin(slot);
        soldier.Skill.Lower(slot, 0f);
        var e = new SkillEvent(soldier, slot, soldier.Skill.Kit[slot]!, 0f);
        NoteLook(e);
        SkillStarted?.Invoke(e);
    }

    /// <summary>Oda sahibinde: konuğun isteği. Yinelenen istek sessizce geçilir, ötekilerin hepsi yanıt alır.</summary>
    public void RemoteSkill(int peer, int request, int life, int slot, float yaw, float pitch)
    {
        if (!Authority || !Skills.On || SoldierOf(peer) is not { } soldier || request <= soldier.Skill.Asked) return;
        soldier.Skill.Asked = request;
        var aim = new Vector2(Mathf.Wrap(yaw, -Mathf.Pi, Mathf.Pi), Mathf.Clamp(pitch, -1.5f, 1.5f));
        Refusal? reason = slot is < 0 or >= SkillState.Slots || !float.IsFinite(yaw) || !float.IsFinite(pitch) ? Refusal.Malformed
            : !soldier.Alive || life != soldier.Life ? Refusal.Stale
            : soldier.Skill.Judge((SkillSlot)slot, aim, SkillTable.Slack);
        if (reason is { } no)
        {
            Refuse(no);
            _net!.RefuseSkill(peer, request, slot, no);
            return;
        }
        soldier.Skill.Accepted = request;
        Accept(soldier, (SkillSlot)slot, aim);
    }

    /// <summary>Konukta: istek geri çevrildi, kullanım geri gelir.</summary>
    public void ShowSkillRefused(int request, int slot, Refusal reason)
    {
        if (LocalSoldier is not { } me || slot is < 0 or >= SkillState.Slots) return;
        me.Skill.Refused(request, (SkillSlot)slot);
        SkillDenied?.Invoke((SkillSlot)slot, reason);
    }

    /// <summary>Konukta: başkası yetenek kullandı; kendininki basıldığı an gösterilmişti.</summary>
    public void ShowSkill(int soldierId, int kind, float age)
    {
        if (soldierId < 0 || soldierId >= _soldiers.Count || kind is < 0 or > byte.MaxValue || SkillTable.Of((SkillKind)kind) is not { } spec || !float.IsFinite(age)) return;
        Soldier soldier = _soldiers[soldierId];
        if (soldier.IsLocal) return;
        for (var slot = SkillSlot.One; slot <= SkillSlot.Power; slot++)
        {
            if (soldier.Skill.Kit[slot] != spec) continue;
            soldier.Skill.Lower(slot, Mathf.Max(0f, age));
            var e = new SkillEvent(soldier, slot, spec, Mathf.Max(0f, age));
            NoteLook(e);
            SkillStarted?.Invoke(e);
        }
    }

    /// <summary>Sonradan giren konuğa süren etkiler; bekleme, yük ve kalkan zaten her pakettedir.</summary>
    private void DescribeSkills(int peer)
    {
        if (!Skills.On) return;
        foreach (Soldier s in _soldiers)
            for (var slot = SkillSlot.One; s.Alive && slot <= SkillSlot.Power; slot++)
                if (s.Skill.Active(slot)) _net!.SendSkill(s, slot, s.Skill.Age(slot), peer);
        DescribeObjects(peer);
    }

    // ---------------------------------------------------------------- Hasar

    /// <summary>
    /// Hasarın yetenekli yolu. Sıra: düşme ve tokat dokunulmadan geçer; etkenler (silahın ve kurbanın), önden savurma, kalkan.
    /// Dönen: cana giden hasar. soaked: kalkanın emdiği.
    /// </summary>
    private static float Weigh(Soldier attacker, Soldier victim, float amount, WeaponKind kind, DamageCause cause, out float soaked)
    {
        soaked = 0f;
        if (attacker == victim && amount >= 999f) return amount;
        bool gun = cause == DamageCause.Weapon && !Arsenal.Of(kind).Melee;
        if (SkillTable.SlapPierces && cause == DamageCause.Weapon && Slap.Did(attacker, kind)) return victim.Health;

        amount *= Factor(attacker, victim, gun);
        if (gun && InFront(victim, attacker.GlobalPosition)) amount *= victim.Skill.Set.Parry(victim);
        soaked = victim.Skill.Soak(amount);
        return amount - soaked;
    }

    /// <summary>Hasar etkeni: kurbanınki, mermi ve saçmada silahı tutanınkiyle çarpılır.</summary>
    public static float Factor(Soldier attacker, Soldier victim, bool gun)
    {
        float factor = victim.Skill.Kit.Taken * victim.Skill.Set.Taken(victim);
        if (gun) factor *= attacker.Skill.Kit.Dealt * attacker.Skill.Set.Dealt(attacker);
        return Mathf.Clamp(factor, SkillTable.LeastFactor, SkillTable.MostFactor);
    }

    /// <summary>Nokta, askerin baktığı yönün savurma yayı içinde mi?</summary>
    private static bool InFront(Soldier soldier, Vector3 place)
    {
        Vector3 way = place - soldier.GlobalPosition;
        return Mathf.Abs(Mathf.AngleDifference(soldier.Cmd.Yaw, Mathf.Atan2(-way.X, -way.Z))) <= Mathf.DegToRad(SkillTable.ParryArc);
    }

    /// <summary>Oda sahibinde: düşürenin yükü, koru ve karakterinin kazancı.</summary>
    private static void RewardKill(Soldier attacker, Soldier victim)
    {
        if (!Skills.On || attacker == victim) return;
        attacker.Skill.AddCharge(SkillTable.PerKill);
        attacker.Skill.AddEmber();
        if (attacker.Alive) attacker.Skill.Set.Killed(attacker, victim);
    }

    private static void RewardAssist(Soldier helper)
    {
        if (!Skills.On) return;
        helper.Skill.AddCharge(SkillTable.PerAssist);
        helper.Skill.AddEmber();
    }

    /// <summary>Maç bitti: süren hiçbir etki kalmaz.</summary>
    private void ClearSkills()
    {
        foreach (Soldier soldier in _soldiers) soldier.Skill.Reset();
        ClearObjects();
    }

    // ---------------------------------------------------------------- Hız sayacı

    /// <summary>Test ölçümü ve günlük: konuğun bildirdiği hızın tavanı belirgin aştığı yarım saniyeler. Yalnız sayılır, ceza yok.</summary>
    public int FastSteps { get; private set; }
    private const float FastLimit = 12.5f; // Fırlama (20 m/sn, 0,25 sn) yarım saniyede bu ortalamayı aşmaz.
    private readonly Dictionary<Soldier, (double Time, Vector3 Place, byte Life)> _paced = [];

    private void WatchPace(Soldier soldier, double time, Vector3 place)
    {
        if (!Skills.On) return;
        if (!_paced.TryGetValue(soldier, out var was) || was.Life != soldier.Life || time < was.Time || time - was.Time > 1.5)
        {
            _paced[soldier] = (time, place, soldier.Life);
            return;
        }
        double gone = time - was.Time;
        if (gone < 0.5) return;
        _paced[soldier] = (time, place, soldier.Life);
        float speed = new Vector2(place.X - was.Place.X, place.Z - was.Place.Z).Length() / (float)gone;
        if (speed <= FastLimit) return;
        if (FastSteps++ == 0) Journal.Note($"Konuk hız tavanını aştı: {speed:0.0} m/sn");
    }
}
