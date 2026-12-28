using System.Collections.Generic;
using System.Linq;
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
        bool flying = skill.Dashes > 0; // KANAT'ta hakkı kaldıkça başka yetenek düşünmez: onun beklemesi kanadın süresini yerdi.
        for (int i = SkillState.Slots - 1; i >= (flying ? (int)SkillSlot.Power : 0); i--) // Önce güçlü olan
        {
            var slot = (SkillSlot)i;
            SoldierCommand look = cmd with { Yaw = _yaw, Pitch = _pitch }, was = _soldier.Cmd;
            skill.Set.BotAim(sense, slot, ref look);
            _soldier.Cmd = look; // Fırlamanın önü, geçen adımda yürüdüğü yöne değil şimdi basacağı yöne bakılarak sorulur.
            bool may = skill.Judge(slot, new Vector2(look.Yaw, look.Pitch)) is null;
            _soldier.Cmd = was;
            if (!may || !skill.Set.BotWants(sense, slot)) continue;
            // Süren etkiyi yinelemek yeni bir karar değildir: KANAT açılır açılmaz ve sonra her aranın bitiminde yine düşünür.
            _skillGate = !skill.Set.Repeats(slot) ? SkillGap : skill.Active(slot) ? SkillTable.Kanat.Gap + 0.1f : SkillTable.Windup + 0.3f;
            if (_rng.Randf() >= _level switch { Difficulty.Easy => 0.25f, Difficulty.Hard => 0.80f, _ => 0.55f })
            {
                if (flying) _skillGate = 0.4f; // Kanat sekiz saniye açık: kaçırdığı an için bir ara daha beklemez.
                return;
            }
            (cmd.Yaw, cmd.Pitch, cmd.Move) = (look.Yaw, look.Pitch, look.Move); // Yalnız bu adımda oraya bakar.
            if (look.Yaw != _yaw || look.Pitch != _pitch) cmd.Fire = false;
            (cmd.Skill1, cmd.Skill2, cmd.Skill3) = (i == 0, i == 1, i == 2);
            return;
        }
    }

    // ---------------------------------------------------------------- Gözcülük ve kulak

    private float _sneakFor, _wasSeen;
    private int _echo; // Kanıp kanmayacağına karar verdiği son YANKI

    /// <summary>Rakibi şu an kendi gözüyle görüyor mu? Yetenek kararında yalnız bunlar sayılır.</summary>
    public bool Notices(Soldier other, float reach)
    {
        float distance = other.GlobalPosition.DistanceTo(_soldier.GlobalPosition);
        return other.Alive && distance <= reach && _match.Hostile(_soldier, other) && !_match.Grenades.Blinded(_soldier) && InView(other, distance) && CanSee(other);
    }

    /// <summary>
    /// Yetenekle öğrenilen yerler bot için yalnız ipucudur: o yana bakar ya da gider, görmeden ateş etmez. share: takımın öbür botları da bilir.
    /// </summary>
    public void Learn(Vector3[] places, bool share)
    {
        Vector3 nearest = places[0], here = _soldier.GlobalPosition;
        foreach (Vector3 place in places)
        {
            if (share) _tactics.Report(_soldier, place, 2f);
            if (place.DistanceTo(here) < nearest.DistanceTo(here)) nearest = place;
        }
        if (_target is null && nearest.DistanceTo(here) < 30f) Curious(nearest, nearest.DistanceTo(here));
    }

    /// <summary>Rakibin hoparlörünü adım sanabilir: kolay bot çoğu kez, zor bot az. Her hoparlör için bir kez karar verir.</summary>
    private void HearEcho()
    {
        foreach (SkillObject thing in _match.Objects)
        {
            if (thing.Kind != SkillKind.Yanki || thing.Id <= _echo || _match.Ours(thing, _soldier)) continue;
            float distance = thing.Place.DistanceTo(_soldier.GlobalPosition);
            if (distance > Sense(Senses.Steps)) continue;
            _echo = thing.Id;
            if (_target is not null || _rng.Randf() >= _level switch { Difficulty.Easy => 0.70f, Difficulty.Hard => 0.20f, _ => 0.45f }) return;
            _tactics.Report(_soldier, thing.Place, 2f + distance * 0.3f);
            Curious(thing.Place, distance);
            return;
        }
    }

    /// <summary>GÖRÜLDÜN: orta ve zor bot bazen bir süre sessiz yürür, sonraki dalgaya yakalanmaz.</summary>
    private void Sneak(float dt, ref SoldierCommand cmd)
    {
        float seen = _soldier.Skill.Seen;
        if (seen > _wasSeen + 0.1f && _rng.Randf() < _level switch { Difficulty.Easy => 0f, Difficulty.Hard => 0.60f, _ => 0.30f }) _sneakFor = 3.5f;
        _wasSeen = seen;
        _sneakFor -= dt;
        if (_sneakFor > 0f && _target is null) (cmd.Silent, cmd.Slide) = (true, false);
    }

    // ---------------------------------------------------------------- Yerdeki nesneler

    /// <summary>Köpüğün kıyısından bu kadar açık geçer; dolanmak yolu en çok bu kadar uzatabilir (m). İçinden yürümek de bir o kadar zaman alır.</summary>
    private const float FoamRoom = 0.9f, FoamDetour = 9f;
    private SkillObject? _tea; // Kırmayı düşündüğü son semaver
    private (Vector3[] Path, int Last) _judged = ([], 0);

    /// <summary>
    /// Yolu rakibin köpüğünden geçiyorsa bir yanından dolanan yolu alır. Dolanmak çok uzunsa ya da geçit kapalıysa köpüğün içinden yürür.
    /// Karar yol ve köpük başına bir kez verilir.
    /// </summary>
    private void RoundFoam()
    {
        if (_match.Objects.Count == 0 || _path == _judged.Path && _match.Objects[^1].Id == _judged.Last || !_tactics.MayPath()) return;
        _judged = (_path, _match.Objects[^1].Id);
        Vector3 here = _soldier.GlobalPosition;
        if (_match.FoamAt(_soldier, here) is not null) return;
        Vector3[] rest = [here, .. _path.Skip(_pathIndex)];
        if (Wet(rest, 14f) is not { } foam) return;
        int rejoin = _pathIndex;
        bool met = false;
        for (Vector3 from = here; rejoin < _path.Length; from = _path[rejoin++]) // Köpükten sonraki ilk kuru durak
        {
            met |= Wet([from, _path[rejoin]], 100f) == foam;
            if (met && !foam.Covers(_path[rejoin], 2f, 0.4f)) break;
        }
        if (rejoin >= _path.Length) return; // Hedefi köpüğün içinde.
        // İki yandan da: köpüğe teğet gelir, kıyısını yay boyunca izler, teğet ayrılır.
        float edge = foam.Shape.Reach + FoamRoom, best = Length([here, .. _path[_pathIndex..(rejoin + 1)]]) + FoamDetour;
        Vector3 inward = Flat(here - foam.Place), outward = Flat(_path[rejoin] - foam.Place);
        float start = Mathf.Atan2(inward.Z, inward.X), enter = Mathf.Acos(Mathf.Min(1f, edge / inward.Length())), leave = Mathf.Acos(Mathf.Min(1f, edge / outward.Length()));
        Rid map = _match.Map.NavigationMap;
        Vector3[]? round = null;
        foreach (float turn in new[] { 1f, -1f })
        {
            float sweep = Mathf.PosMod(turn * (Mathf.Atan2(outward.Z, outward.X) - start), Mathf.Tau), first = Mathf.Min(enter, sweep / 2f), last = Mathf.Max(first, sweep - leave);
            int steps = Mathf.CeilToInt((last - first) / 0.6f);
            List<Vector3> path = [here];
            for (int i = 0; i <= steps + 1; i++)
            {
                float at = start + turn * Mathf.Lerp(first, last, steps == 0 ? 0f : Mathf.Min(1f, i / (float)steps));
                Vector3 next = i > steps ? _path[rejoin] : NavigationServer3D.MapGetClosestPoint(map, foam.Place + new Vector3(Mathf.Cos(at), 0f, Mathf.Sin(at)) * edge);
                path.AddRange(NavigationServer3D.MapGetPath(map, path[^1], next, true).Skip(1));
            }
            Vector3[] whole = [.. path];
            if (whole.Length < 2 || Length(whole) is var length && length >= best || Wet(whole, 100f) is not null) continue;
            (best, round) = (length, whole);
        }
        if (round is null) return;
        _path = [.. round, .. _path.Skip(rejoin + 1)];
        _pathIndex = 1;
        _judged.Path = _path;
    }

    /// <summary>Yolun ilk reach metresinde değdiği ilk rakip köpüğü.</summary>
    private SkillObject? Wet(Vector3[] path, float reach)
    {
        const float step = 0.5f;
        for (int i = 1; i < path.Length && reach > 0f; i++)
        {
            float length = path[i - 1].DistanceTo(path[i]);
            for (float along = 0f; along <= length && along <= reach; along += step)
                if (_match.FoamAt(_soldier, path[i - 1].Lerp(path[i], length > 0f ? along / length : 0f)) is { } foam) return foam;
            reach -= length;
        }
        return null;
    }

    private static float Length(Vector3[] path)
    {
        float sum = 0f;
        for (int i = 1; i < path.Length; i++) sum += path[i - 1].DistanceTo(path[i]);
        return sum;
    }

    /// <summary>Rakibin semaverini görünce, parça bombası varsa bazen ona atmayı aklına koyar.</summary>
    private void BreakTea()
    {
        if (_match.Objects.Count == 0 || _flushFor > 0f || _soldier.Belt.Of(GrenadeKind.Frag) == 0) return;
        foreach (SkillObject thing in _match.Objects)
        {
            if (thing.Kind != SkillKind.Semaver || thing == _tea || _match.Ours(thing, _soldier)) continue;
            if (Flat(thing.Place - _soldier.GlobalPosition).Length() > LobFar - 2f || !ClearLine(thing.Place + Vector3.Up * thing.Shape.Tall)) continue;
            _tea = thing;
            if (_rng.Randf() < _nerve.Chance * 1.4f) Mean(GrenadeKind.Frag, thing.Place, 6f);
            return;
        }
    }
}
