using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Kim hangi karakterle görünüyor? Oyuncununki ayarlardadır; botlarınkini maç kurulurken oda sahibi dağıtır.
/// Karakter yerle (Slot) birlikte gider: herkes, maça sonradan giren de, aynı askeri aynı görünüşle görür.
/// </summary>
public static class Casting
{
    /// <summary>Modeli girmiş, seçilebilen karakterler.</summary>
    public static IEnumerable<CharacterKind> Ready => Characters.All.Where(c => c.Ready).Select(c => c.Kind);

    /// <summary>Ağdan gelen sayı; tanınmıyorsa ÇERİ.</summary>
    public static CharacterKind Known(int number) => Characters.Of(number is >= 0 and <= byte.MaxValue ? (CharacterKind)number : CharacterKind.Ceri).Kind;

    /// <summary>Oyuncular seçtiğini giyer, botlara rastgele dağıtılır. İki takım sırayla çeker, biri ötekinin artığına kalmaz.</summary>
    public static Slot[] Deal(Slot[] slots, Func<int, CharacterKind> chosen)
    {
        Slot[] dealt = Once(slots, chosen);
        for (int i = 0; i < 20 && Doubled(dealt); i++) dealt = Once(slots, chosen); // Son çekenlere kendi takımındakinden başkası kalmamış olabilir.
        return dealt;
    }

    /// <summary>Bir takımda bütün karakterler görülmeden iki bot aynısını mı giydi?</summary>
    private static bool Doubled(Slot[] slots) => slots.GroupBy(s => s.Team).Any(team =>
        team.Select(s => s.Look).Distinct().Count() < Ready.Count() && team.Where(s => s.Kind != SlotKind.Player).GroupBy(s => s.Look).Any(same => same.Count() > 1));

    private static Slot[] Once(Slot[] slots, Func<int, CharacterKind> chosen)
    {
        var done = new List<Slot>();
        foreach (Slot slot in slots.Where(s => s.Kind == SlotKind.Player)) done.Add(slot with { Look = chosen(slot.Peer) });
        foreach (Slot slot in slots.Where(s => s.Kind != SlotKind.Player).OrderBy(s => s.Id % (slots.Length / 2))) done.Add(slot with { Look = Draw(done, slot.Team) });
        return [.. done.OrderBy(s => s.Id)];
    }

    /// <summary>
    /// Bir botun karakteri: önce botlarda en az görülen (hepsi çıkmadan hiçbiri yinelenmez), sonra kendi takımında ve oyuncularda en az görülen.
    /// </summary>
    public static CharacterKind Draw(IReadOnlyCollection<Slot> others, Team team)
    {
        int Count(CharacterKind look, Func<Slot, bool> among) => others.Count(s => s.Look == look && among(s));
        return Ready.OrderBy(k => Count(k, s => s.Kind != SlotKind.Player)).ThenBy(k => Count(k, s => s.Team == team)).ThenBy(k => Count(k, s => s.Kind == SlotKind.Player))
            .ThenBy(_ => GD.Randi()).First();
    }
}

public partial class Match
{
    /// <summary>Bu ekrandaki oyuncu karakterini değiştirdi (GameSettings.Look). Konukta istek gider; görünüş sonraki doğuşta gelir.</summary>
    public void AskLook()
    {
        if (Authority) SetLook(Me);
        else _net!.SendLook();
    }

    /// <summary>Kararı veren bilgisayarda: oyuncunun yeni karakteri herkese gider. fresh: haritayı daha yükleyen konuk, kimse eskisini görmeden giyer.</summary>
    public void SetLook(int peer, bool fresh = false)
    {
        if (!Authority || SoldierOf(peer) is not { } soldier) return;
        Slot slot = _slots[soldier.Id] with { Look = LookOf(peer) };
        if (!ShowLook(slot)) return;
        _net?.SendSlot(slot);
        if (!fresh || !soldier.Alive || Over) return;
        soldier.Skill.Reset(); // Karakter değiştirmiş sayılmaz.
        Respawn(soldier);
    }

    private CharacterKind LookOf(int peer) => _net?.LookOf(peer) ?? Characters.Of(GameSettings.Look).Kind;

    /// <summary>Yeri yeni alanın karakteri: oyuncunun seçtiği, ayrılanın yerine geçen botun çektiği.</summary>
    private Slot Cast(Slot slot) => slot with { Look = slot.Kind == SlotKind.Player ? LookOf(slot.Peer) : Casting.Draw([.. _slots.Where(s => s.Id != slot.Id)], slot.Team) };

    /// <summary>Yerin yalnız karakteri değiştiyse skor ve asker olduğu gibi kalır.</summary>
    private bool ShowLook(Slot slot)
    {
        if (_slots[slot.Id] == slot || _slots[slot.Id] with { Look = slot.Look } != slot) return false;
        _slots[slot.Id] = slot;
        _soldiers[slot.Id].Look = slot.Look;
        return true;
    }
}

public partial class Net
{
    private readonly Dictionary<int, CharacterKind> _looks = []; // Oda sahibinde: konukların seçtiği karakterler

    /// <summary>Oda sahibinde: oyuncunun seçtiği karakter; henüz bildirmediyse ÇERİ.</summary>
    public CharacterKind LookOf(int peer) => peer == 1 ? Characters.Of(GameSettings.Look).Kind : _looks.GetValueOrDefault(peer);

    /// <summary>Konuk: seçtiğim karakter. Odaya girerken ve seçim değişince gider; değeri tek bayta sığar.</summary>
    public void SendLook()
    {
        if (IsClient) RpcId(1, MethodName.SetLook, (int)GameSettings.Look);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SetLook(int look)
    {
        int peer = Multiplayer.GetRemoteSenderId();
        if (!IsHost || _members.All(m => m.Peer != peer)) return;
        _looks[peer] = Casting.Known(look);
        _match()?.SetLook(peer, fresh: !_ready.Contains(peer));
    }
}

public partial class Soldier
{
    /// <summary>Karakter ekranındaki asker: maçı yoktur, durduğu yerde nefes alır.</summary>
    public static Soldier Mannequin(Node parent, Team team, CharacterKind look)
    {
        var soldier = new Soldier { Team = team, Look = look, Alive = true, Remote = true, _remoteFlags = SoldierState.GroundBit, ProcessMode = ProcessModeEnum.Disabled, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
        parent.AddChild(soldier);
        soldier.Model.ProcessMode = ProcessModeEnum.Always;
        soldier.Model.OnSpawn();
        return soldier;
    }
}
