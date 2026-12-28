using Godot;

namespace Estergon;

/// <summary>
/// Botların yetenek kapısı: en çok dört saniyede bir karar, uygun anı kullanma payı seviyeye göre. Uygun an sorusunu karakterin kendi dosyası
/// yanıtlar (SkillSet.BotWants); bot da oyuncu gibi komutla ister, kuralları Match denetler.
/// </summary>
public partial class BotController
{
    private const float SkillGap = 4f;
    private float _skillGate, _unseen;

    private void ThinkSkills(float dt, ref SoldierCommand cmd)
    {
        SkillState skill = _soldier.Skill;
        if (!skill.Usable) return;
        bool sees = _target is not null && _lostFor <= 0f;
        _unseen = sees ? 0f : _unseen + dt;
        _skillGate -= dt;
        if (_skillGate > 0f || _soldier.Held == HeldSlot.Bomb) return;
        float distance = _target is { } rival ? rival.GlobalPosition.DistanceTo(_soldier.GlobalPosition) : float.PositiveInfinity;
        var sense = new BotSense(_match, _soldier, _target, sees, distance, _unseen, _level, Objective);
        for (int i = SkillState.Slots - 1; i >= 0; i--) // Önce güçlü olan
        {
            var slot = (SkillSlot)i;
            if (skill.Judge(slot) is not null || !skill.Set.BotWants(sense, slot)) continue;
            // Süren etkiyi yinelemek yeni bir karar değildir: KANAT açılır açılmaz ve sonra her aranın bitiminde yine düşünür.
            _skillGate = !skill.Set.Repeats(slot) ? SkillGap : skill.Active(slot) ? SkillTable.Kanat.Gap + 0.1f : SkillTable.Windup + 0.3f;
            if (_rng.Randf() >= _level switch { Difficulty.Easy => 0.25f, Difficulty.Hard => 0.80f, _ => 0.55f }) return;
            skill.Set.BotAim(sense, slot, ref cmd);
            (cmd.Skill1, cmd.Skill2, cmd.Skill3) = (i == 0, i == 1, i == 2);
            return;
        }
    }
}
