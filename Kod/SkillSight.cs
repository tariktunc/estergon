using System;
using System.Collections.Generic;
using Godot;

namespace Estergon;

public partial class Soldier
{
    /// <summary>Son atışın anı (Match.RateTime) ve çıktığı yer. Bıçak ve bomba atış sayılmaz.</summary>
    public double FiredAt { get; set; } = double.NegativeInfinity;
    public Vector3 FiredFrom { get; set; }
}

/// <summary>
/// Gözcülük ve kulak: kimin görüleceğine yalnız oda sahibi karar verir; o anki yerler, yalnız görmeye hakkı olana gider ve orada durur.
/// Kimin olduğu yollanmaz. Ortak kural (gözcü kuralı): Shift'le yürüyen, eğilen, duran ve SESSİZ AYAK'taki görünmez.
/// </summary>
public partial class Match
{
    /// <summary>Ateş eden bu kadar süre görülebilir (sn).</summary>
    private const double ShotShows = 1.0;
    /// <summary>Bir iletide en çok bu kadar yer; görüntü havuzu da bu boydadır.</summary>
    public const int MostSeen = 16;

    private readonly double[] _teamLook = [double.NegativeInfinity, double.NegativeInfinity]; // DÖRT GÖZ'ün takım sınırı
    private readonly List<Soldier> _found = [];

    /// <summary>Bu ekrandaki oyuncuya gösterilen durağan yerler; KULAK'ta gürültünün yeri, ötekilerde rakibin görüntüsü.</summary>
    public event Action<SkillKind, Vector3[], float[], float>? SeenShown;

    /// <summary>Test ölçümü: oda sahibinin yolladığı her görülme iletisi (alan, yetenek, sayı) ve bu bilgisayara gelenler, çizilsin çizilmesin.</summary>
    public event Action<int, SkillKind, int>? SeenSent;
    public List<(SkillKind Kind, Vector3[] Places)> SeenGot { get; } = [];

    /// <summary>Yürüyüşü duyuluyor. Hız eşiği yoktur: yavaşlatılanın yürüyüşü de gürültüdür.</summary>
    public static bool Noisy(Soldier s) => s.Alive && !s.Hushed && (s.Sliding || !s.Silent && !s.Crouching) && s.HorizontalSpeed > 1f;

    /// <summary>Gözcüye yakalanır: gürültüyle yürüyor ya da az önce ateş etti.</summary>
    public bool Loud(Soldier s) => s.Alive && !s.Hushed && (Noisy(s) || RateTime - s.FiredAt < ShotShows);

    /// <summary>Her atışta, her bilgisayarda bir kez.</summary>
    private void NoteShot(ShotInfo shot)
    {
        if (!Skills.On || Arsenal.Of(shot.Kind).Melee) return;
        (shot.Shooter.FiredAt, shot.Shooter.FiredFrom) = (RateTime, shot.From);
        if (Authority || shot.Shooter.IsLocal) shot.Shooter.Skill.Set.Fired(shot.Shooter);
    }

    // ---------------------------------------------------------------- Kim, nerede

    /// <summary>DÖRT GÖZ: takımın sırası geldi mi? Er Meydanı'nda oyuncunun kendi beklemesi yeter.</summary>
    public bool MayLook(Soldier me, float slack = 0f) => Settings.Solo || _teamLook[(int)me.Team] <= RateTime + slack;

    private void NoteLook(SkillEvent e)
    {
        if (e.Skill.Kind == SkillKind.DortGoz) _teamLook[(int)e.Soldier.Team] = RateTime - e.Age + SkillTable.DortGoz.TeamRest;
    }

    /// <summary>DÖRT GÖZ: baktığı koninin içindeki gürültücü rakipler, duvar ardında da.</summary>
    public void LookAhead(Soldier me)
    {
        if (!Authority) return;
        Vector3 eye = me.EyePosition, way = -Basis.FromEuler(new Vector3(me.Skill.Aim.Y, me.Skill.Aim.X, 0f)).Z;
        Search(me, SkillTable.DortGoz.Reach, s => (s.ChestPosition - eye).AngleTo(way) <= Mathf.DegToRad(SkillTable.DortGoz.Angle * 0.5f));
        Reveal(me, me.Team, SkillKind.DortGoz, SkillTable.DortGoz.Shown);
    }

    /// <summary>TAN VAKTİ: çevredeki gürültücü rakipler.</summary>
    public void SendWave(Soldier me)
    {
        if (!Authority) return;
        Search(me, SkillTable.TanVakti.Reach, _ => true);
        Reveal(me, me.Team, SkillKind.TanVakti, SkillTable.TanVakti.Shown);
    }

    private void Search(Soldier me, float reach, Func<Soldier, bool> fits)
    {
        _found.Clear();
        foreach (Soldier s in _soldiers)
            if (Hostile(me, s) && Loud(s) && s.ChestPosition.DistanceTo(me.EyePosition) <= reach && fits(s)) _found.Add(s);
    }

    /// <summary>ÇINGIRAK: açık görüşte gürültüyle yaklaşan rakip var mı? Bir kez çalar, çaldıranı gösterir ve susar.</summary>
    private void Guard(SkillObject bell)
    {
        if (!Authority) return;
        _found.Clear();
        Vector3 top = bell.Place + Vector3.Up * bell.Shape.Tall;
        foreach (Soldier s in _soldiers)
            if (!Ours(bell, s) && Loud(s) && s.GlobalPosition.DistanceTo(bell.Place) <= bell.Shape.Reach && Reaches(top, s)) _found.Add(s);
        if (_found.Count == 0) return;
        Reveal(bell.Owner, bell.Side, SkillKind.Cingirak, SkillTable.Cingirak.Shown);
        bell.Spent = true;
        EndObject(bell, broken: false);
    }

    /// <summary>Noktadan askerin göğsüne ya da başına giden yol açık mı? Dumanı saymaz.</summary>
    private bool Reaches(Vector3 from, Soldier to) => !Grenades.Trace(from, to.ChestPosition, out _, out _) || !Grenades.Trace(from, to.EyePosition, out _, out _);

    /// <summary>KULAK: bu anda çevredeki gürültülerin yeri. Yalnız dinleyene gider, kim olduğu ve baktığı yön yollanmaz.</summary>
    public void ListenAround(Soldier me, float since, float time)
    {
        if (!Authority) return;
        var places = new List<Vector3>();
        foreach (Soldier s in _soldiers)
        {
            if (!Hostile(me, s) || !s.Alive || s.Hushed) continue;
            Vector3? at = RateTime - s.FiredAt < since ? s.FiredFrom : Noisy(s) ? s.GlobalPosition + Vector3.Up * 0.9f : null;
            if (at is { } place && place.DistanceTo(me.EyePosition) <= SkillTable.Kulak.Reach && places.Count < MostSeen) places.Add(place);
        }
        if (places.Count > 0) Deliver(me, me.Team, SkillKind.Kulak, [.. places], new float[places.Count], time);
    }

    /// <summary>GÜMBÜRTÜ: davulu duvarsız duyan yakın rakipler yavaşlar ve yetenek başlatamaz.</summary>
    public void Drum(Soldier me)
    {
        if (!Authority) return;
        foreach (Soldier s in _soldiers)
        {
            if (!Hostile(me, s) || !s.Alive || s.Protected || s.ChestPosition.DistanceTo(me.ChestPosition) > SkillTable.Gumburtu.Reach || !Reaches(me.ChestPosition, s)) continue;
            s.Skill.Slow = Mathf.Max(s.Skill.Slow, SkillTable.Gumburtu.Slow);
            s.Skill.Mute = Mathf.Max(s.Skill.Mute, SkillTable.Gumburtu.Slow);
        }
    }

    /// <summary>Bot bu rakibi kendi gözüyle görüyor mu?</summary>
    public bool Notices(Soldier me, Soldier other, float reach) => _bots.TryGetValue(me, out BotController? bot) && bot.Notices(other, reach);

    // ---------------------------------------------------------------- Kime gider

    /// <summary>Bulunanların o anki yerleri takıma gider; görülenlerin ekranında GÖRÜLDÜN yazar.</summary>
    private void Reveal(Soldier by, Team side, SkillKind kind, float time)
    {
        if (_found.Count == 0) return;
        int count = Mathf.Min(_found.Count, MostSeen);
        var places = new Vector3[count];
        var yaws = new float[count];
        for (int i = 0; i < count; i++)
        {
            (places[i], yaws[i]) = (_found[i].GlobalPosition, _found[i].Cmd.Yaw);
            _found[i].Skill.Seen = Mathf.Max(_found[i].Skill.Seen, time);
        }
        Deliver(by, side, kind, places, yaws, time);
    }

    /// <summary>Yerler yalnız hakkı olana gider: KULAK'ta ve Er Meydanı'nda kullanana, ötekilerde takımına.</summary>
    private void Deliver(Soldier by, Team side, SkillKind kind, Vector3[] places, float[] yaws, float time)
    {
        bool alone = Settings.Solo || kind == SkillKind.Kulak, told = false;
        foreach (Soldier s in _soldiers)
        {
            if (!s.Active || (alone ? s != by : s.Team != side)) continue;
            if (s.IsLocal) SeenShown?.Invoke(kind, places, yaws, time);
            else if (_bots.TryGetValue(s, out BotController? bot))
            {
                if (!s.Alive) continue;
                bot.Learn(places, share: kind != SkillKind.Kulak && !told);
                told = true;
            }
            else if (_net is { } net && _slots[s.Id] is { Kind: SlotKind.Player } slot)
            {
                net.SendSeen(slot.Peer, kind, places, yaws, time);
                SeenSent?.Invoke(slot.Peer, kind, places.Length);
            }
        }
    }

    /// <summary>Konukta: oda sahibinin bu oyuncuya gösterdiği yerler.</summary>
    public void ShowSeen(int kind, Vector3[] places, float[] yaws, float time)
    {
        if (SeenGot.Count < 256) SeenGot.Add(((SkillKind)kind, places));
        if (Over || !Skills.On || (SkillKind)kind is not (SkillKind.DortGoz or SkillKind.Cingirak or SkillKind.TanVakti or SkillKind.Kulak)) return;
        if (places.Length is 0 or > MostSeen || places.Length != yaws.Length || !Array.TrueForAll(places, p => p.IsFinite()) || !Array.TrueForAll(yaws, float.IsFinite) || !(time is > 0f and <= 5f)) return;
        SeenShown?.Invoke((SkillKind)kind, places, yaws, time);
    }
}
