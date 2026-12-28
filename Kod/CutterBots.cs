using Godot;

namespace Estergon;

/// <summary>Botların ışın keskisine karşı ve keskiyle davranışı.</summary>
public partial class BotController
{
    /// <summary>Açık alanda bu kadar uzaktaki rakibe keskiyle koşulmaz (m).</summary>
    private const float CutterOpen = 12f;
    /// <summary>Üstüne gelen keskiden bu kadar yakında çekilinir (m).</summary>
    private const float CutterFear = 8f;

    private bool _leaveCutter;
    private Soldier? _fears; // Hakkında karar verdiği keskili rakip
    private bool _flees;

    /// <summary>Ayak sesi duyulacak gibi mi yürüyor? Yavaşlatılan koşamaz ama gürültülü yürür; SESSİZ AYAK hiç duyulmaz.</summary>
    private static bool Loud(Soldier other) => !other.Crouching && !other.Silent && !other.Hushed && other.HorizontalSpeed >= (other.Skill.Slowed ? 2.5f : 5.6f);

    /// <summary>Koşan ayak sesinden bildiği en yakın düşman: eğilen, sessiz ilerleyen ya da yavaş yürüyen duyulmaz.</summary>
    public static Soldier? Footsteps(Match match, Soldier me, float near, float far)
    {
        Soldier? found = null;
        foreach (Soldier other in match.Soldiers)
        {
            if (!other.Alive || other.Protected || !match.Hostile(me, other) || !Loud(other)) continue;
            float distance = other.GlobalPosition.DistanceTo(me.GlobalPosition);
            if (distance <= near || distance >= far) continue;
            (found, far) = (other, distance);
        }
        return found;
    }

    /// <summary>Keski yolda da elinde kalır; görünürde kimse yoksa duyduğu ayak sesine gider.</summary>
    private void KeepCutter(ref SoldierCommand cmd)
    {
        if (_soldier.Cutting && !_leaveCutter)
        {
            cmd.Slot = HeldSlot.Knife;
            if (_target is null && Footsteps(_match, _soldier, 0f, CutterOpen) is { } heard && _goal.DistanceTo(heard.GlobalPosition) > 2.5f && !_tactics.OffLimits(_team, heard.GlobalPosition))
                Investigate(heard.GlobalPosition);
        }
        _leaveCutter = false;
    }

    /// <summary>Çatışma yürüyüşünün üstüne yazar: elinde keski varsa rakibin üstüne gider, rakibinde varsa ateş ederek uzaklaşır.</summary>
    private void MindCutter(Soldier target, float distance, bool visible, float dt, ref SoldierCommand cmd)
    {
        if (_soldier.Cutting)
        {
            (cmd.Aim, cmd.Crouch) = (false, false);
            if (visible && distance > CutterOpen && !_soldier.Skill.Active(SkillSlot.Power))
            {
                _leaveCutter = true; // Mermi yiyerek koşmaz: silahına döner.
                cmd.Slot = HeldSlot.Main;
                return;
            }
            Vector3 place = visible ? target.GlobalPosition : _lastSeen;
            if (_tactics.OffLimits(_team, place)) return;
            float reach = _soldier.CutReach;
            if (visible && distance < 5f) cmd.Move = SafeMove(new Vector2(_strafe * 0.3f, distance > reach * 0.6f ? -1f : 0f));
            else MoveAlongPath(place, dt, ref cmd, faceMovement: false);
            return;
        }

        if (!target.Cutting)
        {
            _fears = null;
            return;
        }
        if (distance > CutterFear || !visible) return;
        if (_fears != target) (_fears, _flees) = (target, _rng.Randf() < _level switch { Difficulty.Easy => 0.40f, Difficulty.Hard => 0.90f, _ => 0.70f });
        if (!_flees) return;
        cmd.Aim = cmd.Crouch = false; // Nişan alan yavaşlar.
        float side = _strafe != 0f ? _strafe : 1f;
        cmd.Move = SafeMove(new Vector2(_strafe * 0.4f, 1f));
        if (cmd.Move == Vector2.Zero) cmd.Move = SafeMove(new Vector2(side, 0.6f)); // Arkası kapalıysa çapraz kaçar.
        if (cmd.Move == Vector2.Zero) cmd.Move = SafeMove(new Vector2(-side, 0.6f));
    }
}
