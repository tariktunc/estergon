using Godot;

namespace Estergon;

/// <summary>Botların ışın keskisine karşı ve keskiyle davranışı.</summary>
public partial class BotController
{
    /// <summary>Açık alanda bu kadar uzaktaki rakibe keskiyle koşulmaz (m).</summary>
    private const float CutterOpen = 12f;
    /// <summary>Üstüne gelen keskiden bu kadar yakında çekilinir (m).</summary>
    private const float CutterFear = 8f;
    /// <summary>Arkasındaki keskiyi sesinden fark ettiği uzaklık; keskilinin, bakmadığı yanda da fark ettiği av (m).</summary>
    private const float CutterHum = 6.5f, CutterPrey = 9f;
    /// <summary>Keskiyle ayak sesine bu kadar, taze ipucuna bu kadar uzaktan gidilir (m): 9,4 m/sn ile iki saniyelik yol.</summary>
    private const float CutterHears = 15f, CutterClue = 20f;
    /// <summary>KALE'deki rakibe bu kadar yaklaşılmaz (m).</summary>
    private const float FortFear = 14f;
    private Soldier? _fort; // Hakkında karar verdiği KALE
    private bool _yields;

    private bool _leaveCutter;
    private Soldier? _fears; // Hakkında karar verdiği keskili rakip
    private bool _flees;
    private Soldier? _hums; // Görmeden, sesinden bildiği keskili
    private bool _shuns;

    /// <summary>Ayak sesi duyulacak gibi mi yürüyor? Yavaşlatılan koşamaz ama gürültülü yürür; SESSİZ AYAK hiç duyulmaz.</summary>
    private static bool Loud(Soldier other) => !other.Crouching && !other.Silent && !other.Hushed && other.HorizontalSpeed >= (other.Skill.Slowed ? 2.5f : 5.6f);

    /// <summary>Bu düşmanın yerini kulağıyla biliyor: koşuyor ya da az önce ateş etti.</summary>
    public static bool Hears(Match match, Soldier me, Soldier other, float reach) =>
        other.Alive && match.Hostile(me, other) && other.GlobalPosition.DistanceTo(me.GlobalPosition) < reach && (Loud(other) || match.Loud(other));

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
            Vector3? prey = _target is not null ? null : Footsteps(_match, _soldier, 0f, CutterHears)?.GlobalPosition ?? _tactics.Freshest(_soldier, CutterClue, 5f);
            // Etki sekiz saniyedir: bölge nöbetini de, kalabalık olmasın diye başkasına bırakmayı da beklemez.
            if (prey is { } place && _goal.DistanceTo(place) > 2.5f && !_tactics.OffLimits(_team, place) && place.DistanceTo(_soldier.GlobalPosition) > 2f)
                (_goal, _investigating, _wait, _path) = (place, true, 0f, []);
        }
        _leaveCutter = false;
    }

    /// <summary>Yeri bu kadar yürüyüşten yakın mı (m)? Duvarın ardındaki rakip kuş uçuşu yakın, yoldan uzak olabilir.</summary>
    public static bool Walkable(Match match, Soldier me, Vector3 place, float most)
    {
        if ((Engine.GetPhysicsFrames() + (ulong)me.Id) % 12 != 0 || !match.Tactics.MayPath()) return false; // Saniyede on kez sorar: yol aramak pahalıdır.
        Vector3[] path = NavigationServer3D.MapGetPath(match.Map.NavigationMap, me.GlobalPosition, place, true);
        return path.Length > 1 && path[^1].DistanceTo(place) < 2f && Length(path) < most;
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
            if (visible && Skills.On) MindFort(target, distance, ref cmd);
            return;
        }
        if (distance > CutterFear || !visible || !Flees(target)) return;
        BackOff(ref cmd);
    }

    /// <summary>Bu keskiliden kaçacak mı? Her keski için bir kez karar verir.</summary>
    private bool Flees(Soldier carrier)
    {
        if (_fears != carrier) (_fears, _flees) = (carrier, _rng.Randf() < _level switch { Difficulty.Easy => 0.40f, Difficulty.Hard => 0.90f, _ => 0.70f });
        return _flees;
    }

    /// <summary>
    /// Rakip KALE'deyken orta ve zor bot, kalkan bitene ya da kırılana dek ateş ederek açılır. Kalkanı TUNGA'dan alan arkadaşı da sayılır.
    /// Bölge alırken yerini bırakmaz (SafeMove).
    /// </summary>
    private void MindFort(Soldier target, float distance, ref SoldierCommand cmd)
    {
        Soldier? fort = target.Skill.Shielded ? FortOf(target) : null;
        if (fort is null)
        {
            if (_fort is { } old && !InFort(old)) _fort = null;
            return;
        }
        if (_fort != fort) (_fort, _yields) = (fort, _rng.Randf() < _level switch { Difficulty.Easy => 0f, Difficulty.Hard => 0.70f, _ => 0.40f });
        if (_yields && distance < FortFear) BackOff(ref cmd);
    }

    private static bool InFort(Soldier s) => s.Alive && s.Skill.Active(SkillSlot.Power) && s.Skill.Kit[SkillSlot.Power]?.Kind == SkillKind.Kale;

    private Soldier? FortOf(Soldier target)
    {
        if (InFort(target)) return target;
        foreach (Soldier s in _match.Soldiers)
            if (s != target && InFort(s) && _match.Friendly(s, target) && s.GlobalPosition.DistanceTo(target.GlobalPosition) <= SkillTable.Kale.Reach) return s;
        return null;
    }

    /// <summary>
    /// Kimseyi görmüyorken yakınında kesme sesi duyan bot, sesin üstüne gitmez: o yana döner ve geri çekilir. Keskili görününce iş MindCutter'ındır.
    /// </summary>
    private bool Shun(float dt, ref SoldierCommand cmd)
    {
        if (!Skills.On || _soldier.Cutting) return false;
        Soldier? carrier = null;
        float near = CutterFear;
        foreach (Soldier s in _match.Soldiers)
        {
            if (!s.Alive || !s.Cutting || !_match.Hostile(_soldier, s) || Mathf.Abs(s.GlobalPosition.Y - _soldier.GlobalPosition.Y) > 2.5f) continue;
            float distance = s.GlobalPosition.DistanceTo(_soldier.GlobalPosition);
            if (distance < near) (carrier, near) = (s, distance);
        }
        if (carrier is null)
        {
            _hums = null;
            return false;
        }
        // Yalnız sesinden bildiğinden, gördüğü kadar sık kaçmaz.
        if (_hums != carrier) (_hums, _shuns) = (carrier, _rng.Randf() < _level switch { Difficulty.Easy => 0.20f, Difficulty.Hard => 0.45f, _ => 0.35f });
        if (!_shuns) return false;
        Vector3 to = Flat(carrier.GlobalPosition - _soldier.GlobalPosition);
        TurnTowards(YawTo(to), 0f, 4.5f, dt);
        cmd.Slot = CloseSlot(near);
        Vector3 away = -to.Normalized();
        foreach (float turn in (System.ReadOnlySpan<float>)[0f, 0.9f, -0.9f])
        {
            Vector3 local = away.Rotated(Vector3.Up, turn - _yaw);
            if ((cmd.Move = SafeMove(new Vector2(local.X, local.Z))) != Vector2.Zero) break;
        }
        (_stuckTimer, _stuckFrom) = (0f, _soldier.GlobalPosition); // Bekliyor, takılmış değil.
        return true;
    }

    /// <summary>Yüzü rakibe dönük, ateş ederek geri çekilir; arkası kapalıysa çapraz.</summary>
    private void BackOff(ref SoldierCommand cmd)
    {
        cmd.Aim = cmd.Crouch = false; // Nişan alan yavaşlar.
        float side = _strafe != 0f ? _strafe : 1f;
        cmd.Move = SafeMove(new Vector2(_strafe * 0.4f, 1f));
        if (cmd.Move == Vector2.Zero) cmd.Move = SafeMove(new Vector2(side, 0.6f)); // Arkası kapalıysa çapraz kaçar.
        if (cmd.Move == Vector2.Zero) cmd.Move = SafeMove(new Vector2(-side, 0.6f));
    }
}
