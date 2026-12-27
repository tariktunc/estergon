using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Takım değiştirme isteğinin yanıtı. Closed: bu maçta ya da şu an hiç yok.</summary>
public enum SwitchAnswer : byte { Done, Full, Unbalanced, Wait, Closed }

/// <summary>
/// Maç sürerken takım değiştirme. Askerin numarası ve skoru aynı kalır; yalnız takımı, karşı takımdaki bir botla
/// (ya da boş yerle) değiş tokuş edilir. Böylece iki takım da hep aynı büyüklüktedir.
/// </summary>
public static class TeamSwitch
{
    /// <summary>Bir oyuncu bu kadar saniyede bir takım değiştirebilir.</summary>
    public const float Rest = 15f;
    /// <summary>Klavyedeki tuşu (GameSettings'te "takim").</summary>
    public const string KeyName = "L";

    public static Team Other(Team team) => team == Team.Blue ? Team.Red : Team.Blue;

    /// <summary>
    /// Yalnız yerlere bakan karar. Karşı takım, oyuncu geçince onun şimdiki takımından kalabalık olamaz:
    /// aradaki fark büyümez, botlara karşı tek başına oynayan da takım değiştirebilir.
    /// </summary>
    public static SwitchAnswer Judge(IReadOnlyList<Slot> slots, int peer)
    {
        int humans = 0, facing = 0, places = 0;
        Team? own = null;
        foreach (Slot s in slots) if (s.Kind == SlotKind.Player && s.Peer == peer) own = s.Team;
        if (own is not { } mine) return SwitchAnswer.Closed;
        foreach (Slot s in slots)
        {
            if (s.Kind == SlotKind.Player) { if (s.Team == mine) humans++; else facing++; }
            else if (s.Team != mine) places++;
        }
        return places == 0 ? SwitchAnswer.Full : facing + 1 > humans ? SwitchAnswer.Unbalanced : SwitchAnswer.Done;
    }

    /// <summary>Geri çevirmenin oyuncuya görünen nedeni; geçiş açıksa boştur.</summary>
    public static string Why(SwitchAnswer answer, int seconds) => answer switch
    {
        SwitchAnswer.Full => Words.Of("TAKIM DOLU"),
        SwitchAnswer.Unbalanced => Words.Of("TAKIMLAR DENGESİZ OLUR"),
        SwitchAnswer.Wait => Words.Of("{0} SN BEKLE", seconds),
        _ => "",
    };

    /// <summary>Esc menüsündeki düğme. Şu an olmuyorsa söner ve nedenini yazar; istek gidince done çağrılır.</summary>
    public static Button MenuButton(Match match, Action done)
    {
        Button button = Ui.Button(Words.Of("TAKIM DEĞİŞTİR"), 23, () => { if (match.AskSwitch() == SwitchAnswer.Done) done(); });
        void Refresh()
        {
            if (!GodotObject.IsInstanceValid(match) || !match.IsInsideTree()) return;
            (SwitchAnswer answer, int seconds) = match.MySwitch;
            string why = Why(answer, seconds), text = Words.Of("TAKIM DEĞİŞTİR") + (why.Length > 0 ? $"  ·  {why}" : "");
            button.Disabled = answer != SwitchAnswer.Done;
            if (button.Text != text) button.Text = text;
        }
        var timer = new Timer { WaitTime = 0.25, Autostart = true };
        timer.Timeout += Refresh;
        button.AddChild(timer);
        Refresh();
        return button;
    }
}

public partial class Match
{
    private readonly Dictionary<int, int> _switched = []; // Oyuncunun son takım değiştirdiği adım

    /// <summary>Bu ekrandaki oyuncunun takım isteğinin sonucu; beklemesi gerekiyorsa kaç saniye.</summary>
    public event Action<SwitchAnswer, int>? SwitchAnswered;
    /// <summary>Bir askerin takımı değişti.</summary>
    public event Action? SidesChanged;

    /// <summary>Takım değiştirme bu oyun türünde ve bu ekranda var mı?</summary>
    public bool CanChangeSides => !Settings.Solo && LocalSoldier is not null;

    private int Me => _net is { Active: true } ? _net.MyPeer : 1;

    /// <summary>Bu ekrandaki oyuncu şu an takım değiştirebilir mi?</summary>
    public (SwitchAnswer Answer, int Seconds) MySwitch => LocalSoldier is null ? (SwitchAnswer.Closed, 0) : SwitchFor(Me);

    private (SwitchAnswer Answer, int Seconds) SwitchFor(int peer)
    {
        if (Settings.Solo || Over) return (SwitchAnswer.Closed, 0);
        SwitchAnswer answer = TeamSwitch.Judge(_slots, peer);
        if (answer != SwitchAnswer.Done || !_switched.TryGetValue(peer, out int at)) return (answer, 0);
        float left = TeamSwitch.Rest - (_tick - at) / 60f;
        return left > 0f ? (SwitchAnswer.Wait, Mathf.CeilToInt(left)) : (answer, 0);
    }

    /// <summary>L tuşu ve menüdeki düğme. Konukta yalnız istek gider, kararı oda sahibi verir.</summary>
    public SwitchAnswer AskSwitch()
    {
        (SwitchAnswer answer, int seconds) = MySwitch;
        if (answer != SwitchAnswer.Done) ShowAnswer(answer, seconds);
        else if (Authority) SwitchTeam(Me);
        else _net!.AskSide();
        return answer;
    }

    /// <summary>Kararı veren bilgisayarda: oyuncu karşı takımdaki bir botla (ya da boş yerle) yer değiştirir.</summary>
    public (SwitchAnswer Answer, int Seconds) SwitchTeam(int peer)
    {
        (SwitchAnswer answer, int seconds) = SwitchFor(peer);
        if (!Authority || answer != SwitchAnswer.Done || SoldierOf(peer) is not { } soldier) return (answer, seconds);
        Slot mover = _slots[soldier.Id];
        // Boş yer varsa o alınır; botlardan ölü olan, sonra skoru en az olan geçer ki oyun en az bozulsun.
        Slot partner = _slots.Where(s => s.Team != mover.Team && s.Kind != SlotKind.Player)
            .OrderByDescending(s => s.Kind == SlotKind.Empty).ThenBy(s => _soldiers[s.Id].Alive).ThenBy(s => _soldiers[s.Id].Points).First();
        TakeSide(mover with { Team = partner.Team });
        TakeSide(partner with { Team = mover.Team });
        _net?.KeepSide(peer, partner.Team);
        return (answer, 0);
    }

    /// <summary>Askerin takımını değiştirir: düşer ve yeni üssünde doğar. Ölüm sayılmaz, skoru kalır.</summary>
    private void TakeSide(Slot slot)
    {
        _slots[slot.Id] = slot;
        Soldier soldier = _soldiers[slot.Id];
        soldier.Team = slot.Team;
        foreach ((int peer, int at) in _switched) if (_tick - at > TeamSwitch.Rest * 60f) _switched.Remove(peer); // Süresi dolanlar birikmesin.
        if (slot.Kind == SlotKind.Player) _switched[slot.Peer] = _tick;
        int assists = soldier.Assists;
        ForgetAssists(soldier); // Eski takımıyla verdiği hasar yeni takımına asist yazmaz.
        soldier.Assists = assists;
        if (soldier.Alive) soldier.Die(soldier.GlobalPosition);
        Drops.Forget(soldier);
        if (soldier.Active && Warmup <= 0f) _respawns.TryAdd(soldier, RespawnTime); // Zaten ölüyse sayacı baştan başlamaz.
        _net?.SendSlot(slot);
        if (Authority && Warmup > 0f) Respawn(soldier);
        SidesChanged?.Invoke();
        if (soldier.IsLocal) ShowAnswer(SwitchAnswer.Done, 0);
    }

    /// <summary>Konukta: yerin yalnız takımı değiştiyse skor sıfırlanmaz.</summary>
    private bool ShowSide(Slot slot)
    {
        if (Settings.Solo || _slots[slot.Id] with { Team = slot.Team } != slot) return false;
        TakeSide(slot);
        return true;
    }

    public void ShowAnswer(SwitchAnswer answer, int seconds)
    {
        if (answer != SwitchAnswer.Closed) SwitchAnswered?.Invoke(answer, seconds);
    }
}

public partial class Net
{
    /// <summary>Konuk: takımımı değiştirmek istiyorum.</summary>
    public void AskSide()
    {
        if (IsClient) RpcId(1, MethodName.SideAsked);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SideAsked()
    {
        if (!IsHost || _match() is not { } match) return;
        int peer = Multiplayer.GetRemoteSenderId();
        // Kabul edilince yanıt gerekmez: yeni yerler herkese gider.
        (SwitchAnswer answer, int seconds) = match.SwitchTeam(peer);
        if (answer != SwitchAnswer.Done) RpcId(peer, MethodName.SideRefused, (int)answer, seconds);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SideRefused(int answer, int seconds) => _match()?.ShowAnswer((SwitchAnswer)Mathf.Clamp(answer, 0, (int)SwitchAnswer.Closed), seconds);

    /// <summary>Maçta değişen takım odada ve bir sonraki maçta da geçerlidir.</summary>
    public void KeepSide(int peer, Team team)
    {
        int i = _members.FindIndex(m => m.Peer == peer);
        if (!IsHost || i < 0 || _members[i].Team == team) return;
        _members[i] = _members[i] with { Team = team };
        SendRoom();
    }
}

public partial class Soldier
{
    /// <summary>Gövdeyi yeni takımın giysisiyle baştan kurar. Doğarken çağrılır; düşen beden eski renginde kalır.</summary>
    private void Dress()
    {
        RemoveChild(Model);
        Model.QueueFree();
        Model = new SoldierModel();
        Model.Setup(this);
        AddChild(Model);
    }
}

public partial class ViewModel
{
    private Team? _worn;

    /// <summary>Ekrandaki kolların kumaşı ve eldiveni takımın renginde olur.</summary>
    public void Wear(Team team)
    {
        if (_worn == team) return;
        // İlk doğuşta öbür takımın kumaşı da yüklenir (malzemeler bellekte kalır); maç ortasında geçerken takılma olmaz.
        if (_worn is null) GunModel.Dress(_guns[0].Scene, TeamSwitch.Other(team));
        _worn = team;
        foreach (Gun gun in _guns) GunModel.Dress(gun.Scene, team);
        _bomb.Wear(team);
    }
}

public partial class Hud
{
    private VBoxContainer? _squadList;
    private bool _squadStale;
    private string _sideNews = "", _sideKey = "";
    private float _sideLeft;

    private void WatchSides()
    {
        _match.SidesChanged += OnSides;
        _match.SwitchAnswered += OnSwitchAnswer;
    }

    private void LeaveSides()
    {
        _match.SidesChanged -= OnSides;
        _match.SwitchAnswered -= OnSwitchAnswer;
    }

    private void OnSides() => _squadStale = true; // İki asker art arda değişir; liste bir kez kurulur.

    private void OnSwitchAnswer(SwitchAnswer answer, int seconds)
    {
        bool done = answer == SwitchAnswer.Done;
        _sideKey = done ? "" : TeamSwitch.KeyName;
        _sideNews = done ? Words.Of("{0} TAKIMA GEÇTİN", Palette.NameOf(_match.ViewTeam)) : TeamSwitch.Why(answer, seconds);
        _sideLeft = 3f;
    }

    /// <summary>Takım tuşu, yanıtın süresi ve takım listesinin yenilenmesi.</summary>
    private void StepSides(float dt)
    {
        // Menü açıkken tuş çalışmaz; orada düğmesi var. Silah seçme ekranında (ölünce kendiliğinden açılır) fare serbesttir, tuş çalışır.
        if (Input.IsActionJustPressed("takim") && (Tests.Quiet || Picking || Input.MouseMode == Input.MouseModeEnum.Captured)) _match.AskSwitch();
        _sideLeft = Mathf.Max(0f, _sideLeft - dt);
        if (_squadStale && _match.LocalSoldier is { } me) FillSquad(me);
        _squadStale = false;
    }

    /// <summary>Sol alttaki takım listesi.</summary>
    private void FillSquad(Soldier me)
    {
        if (_squadList is not { } list) return;
        foreach (SquadRow old in _squad)
        {
            list.RemoveChild(old);
            old.QueueFree();
        }
        _squad.Clear();
        foreach (Soldier mate in _match.Soldiers.Where(s => s.Team == me.Team))
        {
            var row = new SquadRow();
            row.Setup(mate, mate == me);
            list.AddChild(row);
            _squad.Add(row);
        }
    }
}

/// <summary>Skor tablosunun altındaki satır: takım değiştirme tuşu, şu an olmuyorsa nedeni.</summary>
public partial class SwitchHint : HBoxContainer
{
    private Match _match = null!;
    private Label _why = null!;
    private Shown<(SwitchAnswer, int)> _shown;

    public void Setup(Match match) => _match = match;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Alignment = AlignmentMode.End;
        AddThemeConstantOverride("separation", 10);
        AddChild(_why = Ui.Text("", 20, HudLook.Warn));
        AddChild(Ui.Cap(Ui.Text(TeamSwitch.KeyName, 19, HudLook.Ink, HorizontalAlignment.Center, Ui.Bold)));
        AddChild(Ui.Text(Words.Of("TAKIM DEĞİŞTİR"), 20, Palette.Muted));
        VisibilityChanged += () => SetProcess(IsVisibleInTree()); // Tablo kapalıyken işlemez.
        SetProcess(IsVisibleInTree());
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree() || !_match.IsInsideTree()) return;
        (SwitchAnswer answer, int seconds) = _match.MySwitch;
        if (_shown.Changed((answer, seconds))) _why.Text = TeamSwitch.Why(answer, seconds);
    }
}
