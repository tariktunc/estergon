using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading.Tasks;
using EOSG;
using Godot;
using GDictionary = Godot.Collections.Dictionary;

namespace Estergon;

/// <summary>
/// Oda ve maç bağlantısı. Sunucu yoktur: odayı kuran bilgisayar maçı yönetir, diğerleri ona bağlanır.
/// İnternette Epic Online Services (oda kodu, modem ayarı gerekmez), aynı ağda doğrudan adres kullanılır.
/// Bütün mesajlar bu düğümden geçer; yolu her bilgisayarda aynıdır (/root/Ana/Ag).
/// </summary>
public partial class Net : Node
{
    /// <summary>Paket düzeni, paketteki bir bilginin anlamı ya da harita değişince artır: farklı sürümler birbirine bağlanamaz.</summary>
    public static int Version { get; set; } = 14;
    public const int MaxPlayers = 16;
    public const int DefaultPort = 7777;
    private const string CodeKey = "KOD", Bucket = "kasaba-cephesi";
    private const string CodeLetters = "ABCDEFGHJKMNPQRSTUVWXYZ23456789"; // Karışan 0/O, 1/I/L yok.

    public sealed record Member(int Peer, string Name, Team Team);

    private readonly List<Member> _members = [];
    private readonly HashSet<int> _ready = [];
    /// <summary>Haritayı yükleyen konuklar; maç onları en çok MaxLoading saniye bekler.</summary>
    private readonly HashSet<int> _loading = [];
    /// <summary>Oda sahibinden önce hazır olan konuklar ve seçtikleri silah.</summary>
    private readonly Dictionary<int, byte[]> _early = [];
    private double _loadingSince;
    private const double MaxLoading = 45.0;
    private int _session;
    private readonly Dictionary<int, StreamClock> _clocks = [];
    private readonly List<Snapshot.Shot> _shots = [];
    private Func<Match?> _match = () => null;
    private float _pingTimer, _silence;
    private Task _leaving = Task.CompletedTask;
    private bool _farewell;

    /// <summary>Konuk, oda sahibinden bu kadar saniye ses gelmezse bağlantıyı kopmuş sayar.</summary>
    private const float MaxSilence = 10f;

    /// <summary>Oda kodu bulunamazsa bu kadar saniye boyunca yeniden aranır.</summary>
    private const double SearchTime = 5.0;

    public event Action? RoomChanged;
    public event Action<string>? Closed;
    public event Action<MatchSettings, Slot[]>? MatchStarting;
    public event Action? RoomReopened;

    public static double Now => Time.GetTicksUsec() / 1e6;

    public bool Active { get; private set; }
    public bool IsClient => Active && !HMultiplayer.IsHost();
    public bool IsHost => Active && HMultiplayer.IsHost();
    public int MyPeer => Active ? Multiplayer.GetUniqueId() : 1;
    public bool Busy { get; private set; }
    public string RoomCode { get; private set; } = "";
    /// <summary>Bu bilgisayarın internet odası kodu. Oyun açılınca bir kez üretilir; oyuncu istemedikçe değişmez.</summary>
    private string _ownCode = "";
    public bool OverInternet { get; private set; }
    public MatchSettings Settings { get; private set; } = new();
    public IReadOnlyList<Member> Members => _members;
    public StreamClock HostClock { get; private set; } = new();
    /// <summary>Oda sahibine gidiş-dönüş süresi (ms); konukta ölçülür.</summary>
    public int Ping { get; private set; }

    /// <summary>Test: oda sahibinden en son haber alınalı geçen süre.</summary>
    public float Silence => _silence;

    /// <summary>Test: son katılmada oda kaçıncı aramada bulundu?</summary>
    public int Searches { get; private set; }

    /// <summary>Test: yollanan en büyük maç paketi.</summary>
    public int LargestPacket { get; private set; }

    public StreamClock ClockOf(int peer) => _clocks.TryGetValue(peer, out var clock) ? clock : _clocks[peer] = new StreamClock();

    public void Setup(Func<Match?> match) => _match = match;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        // Konuklar birbirine mesaj yollamaz; Godot'nun aralarındaki aktarımı kapatılır (bağlantı yokken değiştirilebilir).
        Multiplayer.MultiplayerPeer = null;
        if (Multiplayer is SceneMultiplayer scene) scene.ServerRelay = false;
        Multiplayer.MultiplayerPeer = new OfflineMultiplayerPeer();
        Multiplayer.PeerConnected += KeepAll;
        HMultiplayer.PeerLeft += OnPeerLeft;
        HMultiplayer.Ended += OnEnded;
    }

    public override void _ExitTree()
    {
        Multiplayer.PeerConnected -= KeepAll;
        HMultiplayer.PeerLeft -= OnPeerLeft;
        HMultiplayer.Ended -= OnEnded;
    }

    /// <summary>
    /// Aynı ağda ENet'in kısması kapatılır. Gecikme sıfıra yakınken ENet birkaç milisaniyelik oynamayı tıkanıklık sanıp
    /// durum paketlerinin çoğunu yollamadan atıyor, askerler sıçrıyordu. Ayar karşı tarafa da gider; internet odası ENet kullanmaz.
    /// Harita kurulurken donan bilgisayarı da ENet yavaş ağ sanır ve kaybolan iletiyi (doğuş, hasar) saniyeler sonra yineler;
    /// sık yoklama gerçek gecikmeyi iki tarafa da çabuk öğretir.
    /// </summary>
    private void KeepAll(long peer)
    {
        if (Multiplayer.MultiplayerPeer is not ENetMultiplayerPeer enet || enet.GetPeer((int)peer) is not { } link) return;
        link.PingInterval(50);
        if (Multiplayer.IsServer()) link.ThrottleConfigure(5000, 2, 0); // İlk ikisi ENet'in kendi değeri; 0: hiç yavaşlama.
    }

    // ---------------------------------------------------------------- Oda

    /// <summary>Oda kurar. Sorun çıkarsa oyuncuya gösterilecek açıklamayı döner, yoksa null.</summary>
    public async Task<string?> HostAsync(bool internet, MatchSettings settings)
    {
        if (Busy || Active) return Words.Problem("Zaten bir işlem sürüyor.");
        Busy = true;
        try
        {
            await _leaving;
            OverInternet = internet;
            Settings = settings;
            HMultiplayer.DisplayName = GameSettings.PlayerName;
            if (internet)
            {
                if (await EpicAccess.SignInAsync() is { } problem) return problem;
                HMultiplayer.Transport = HMultiplayer.TransportEnum.Eos;
                if (_ownCode.Length == 0) _ownCode = NewCode();
                RoomCode = _ownCode;
                var options = new GDictionary
                {
                    ["max_players"] = MaxPlayers, ["bucket_id"] = Bucket,
                    ["attributes"] = new GDictionary { [CodeKey] = RoomCode },
                };
                if (!await HMultiplayer.HostAsync(options)) return Explain("Oda kurulamadı");
            }
            else
            {
                HMultiplayer.Transport = HMultiplayer.TransportEnum.Enet;
                int port = DefaultPort;
                bool opened = false;
                for (; port < DefaultPort + 5 && !opened; port++)
                    opened = await HMultiplayer.HostAsync(new GDictionary { ["max_players"] = MaxPlayers + 1, ["port"] = port });
                if (!opened) return Explain("Oda kurulamadı");
                port--;
                RoomCode = LocalAddress() + (port == DefaultPort ? "" : $":{port}");
            }
            Active = true;
            _members.Clear();
            _members.Add(new Member(1, GameSettings.PlayerName, Team.Blue));
            RoomChanged?.Invoke();
            return null;
        }
        catch (Exception e)
        {
            GD.PushError(e.ToString());
            return Words.Problem("Oda kurulurken beklenmeyen bir sorun oldu.");
        }
        finally { Busy = false; }
    }

    /// <summary>Oda sahibi isteyince kodu değiştirir; içeridekiler odada kalır, eski kodla artık girilemez.</summary>
    public async Task<bool> RenewCodeAsync()
    {
        if (Busy || !IsHost || !OverInternet || HMultiplayer.Lobby is not { } lobby) return false;
        Busy = true;
        try
        {
            string code = NewCode();
            if (!lobby.SetAttribute(CodeKey, code) || !await lobby.UpdateAsync()) return false;
            _ownCode = code;
            if (!IsHost) return false; // Beklerken oda kapandı; yeni kod bir sonraki odada geçerli.
            RoomCode = code;
            SendRoom();
            return true;
        }
        catch (Exception e)
        {
            GD.PushError(e.ToString());
            return false;
        }
        finally { Busy = false; }
    }

    /// <summary>Oda koduyla (internet) ya da adresle (aynı ağ) katılır.</summary>
    public async Task<string?> JoinAsync(string target)
    {
        if (Busy || Active) return Words.Problem("Zaten bir işlem sürüyor.");
        target = target.Trim();
        if (target.Length == 0) return Words.Problem("Önce oda kodunu yaz.");
        Privacy.Secret(target);
        Privacy.Secret(CleanCode(target));
        Busy = true;
        try
        {
            await _leaving;
            HostClock = new StreamClock();
            HMultiplayer.DisplayName = GameSettings.PlayerName;
            OverInternet = !IsAddress(target);
            if (OverInternet)
            {
                string code = CleanCode(target);
                if (code.Length != 6) return Words.Problem("Oda kodu 6 harf ve rakamdan oluşur.");
                if (await EpicAccess.SignInAsync() is { } problem) return problem;
                HMultiplayer.Transport = HMultiplayer.TransportEnum.Eos;
                // Yeni açılan oda Epic'in aramasına birkaç saniye geç düşebilir; bulunamadı demeden önce yeniden aranır.
                IReadOnlyList<HLobby> found = [];
                double began = Now;
                for (Searches = 1; ; Searches++)
                {
                    found = await HLobbies.SearchByAttributeAsync(new GDictionary { [CodeKey] = code });
                    if (found.Count > 0 || Now - began > SearchTime || HLobbies.LastResult is not (Result.Success or Result.NotFound)) break;
                    await ToSignal(GetTree().CreateTimer(1.5), SceneTreeTimer.SignalName.Timeout);
                }
                // Eklenti hatada da boş liste döner; asıl neden ayrıca sorulur ki oyuncu kodu yanlış sanmasın.
                if (found.Count == 0 && HLobbies.LastResult is not (Result.Success or Result.NotFound)) return Explain("Oda aranamadı", HLobbies.LastResult);
                if (found.Count == 0) return Words.Problem("Bu kodla açık bir oda bulunamadı. Kodu ve odanın açık olduğunu denetleyin.");
                // Aynı kodla yeniden kurulan odanın kapanmış hâli aramada bir süre daha görünebilir; açık olanı bulunana dek denenir.
                bool joined = false;
                foreach (HLobby lobby in found.Take(3))
                    if (joined = await HMultiplayer.JoinAsync(lobby.Native)) break;
                if (!joined) return Explain("Odaya bağlanılamadı");
                RoomCode = code;
            }
            else
            {
                HMultiplayer.Transport = HMultiplayer.TransportEnum.Enet;
                if (!target.Contains(':')) target += $":{DefaultPort}";
                if (!await HMultiplayer.JoinAsync(target)) return Words.Problem("Bu adreste açık bir oda bulunamadı.");
                RoomCode = target;
            }
            Active = true;
            _members.Clear();
            RpcId(1, MethodName.Hello, Version, GameSettings.PlayerName);
            SendLook();
            ExpectRoom();
            return null;
        }
        catch (Exception e)
        {
            GD.PushError(e.ToString());
            return Words.Problem("Bağlanırken beklenmeyen bir sorun oldu.");
        }
        finally { Busy = false; }
    }

    /// <summary>Odadan ayrılır; ekran beklemesin diye çağıran sonucu beklemek zorunda değildir.</summary>
    public Task LeaveAsync() => Leave(true);

    private Task Leave(bool farewell) => Active ? _leaving = LeaveNow(farewell) : _leaving;

    private async Task LeaveNow(bool farewell)
    {
        // Bağlantı katmanının "kapandı" paketi tektir ve yolda kaybolabilir; karşı taraf donmuş maçta kalmasın
        // diye önce yerine ulaştığı bilinen bir veda yollanır.
        bool host = IsHost;
        _farewell = false;
        if (farewell && !host) RpcId(1, MethodName.Bye);
        if (farewell && host) foreach (int peer in Multiplayer.GetPeers()) RpcId(peer, MethodName.Refuse, HostClosed);
        Reset();
        for (int i = 0; farewell && i < 30 && HMultiplayer.IsActive() && (host ? Multiplayer.GetPeers().Length > 0 : !_farewell); i++)
            await ToSignal(GetTree().CreateTimer(0.05), SceneTreeTimer.SignalName.Timeout);
        if (HMultiplayer.IsActive()) await HMultiplayer.LeaveAsync();
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Bye()
    {
        int peer = Multiplayer.GetRemoteSenderId();
        RpcId(peer, MethodName.ByeHeard);
        OnPeerLeft(peer);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ByeHeard() => _farewell = true;

    private const string OldGame = "Oyun sürümleri farklı. İki taraf da oyunu kapatıp açsın, yeni sürüm kendiliğinden iner.";
    private const string HostClosed = "Oda sahibi odayı kapattı.", LinkLost = "Odayla bağlantı koptu.";

    private void Reset()
    {
        Active = false;
        _silence = 0f;
        _members.Clear();
        _ready.Clear();
        _loading.Clear();
        _early.Clear();
        _looks.Clear();
        _clocks.Clear();
        _shots.Clear();
        StreamEnds();
        Ping = 0;
    }

    public static string NewCode()
    {
        byte[] random = System.Security.Cryptography.RandomNumberGenerator.GetBytes(6);
        string code = string.Concat(random.Select(b => CodeLetters[b % CodeLetters.Length]));
        Privacy.Secret(code);
        return code;
    }

    public static string CleanCode(string text) => string.Concat(text.ToUpperInvariant().Where(char.IsAsciiLetterOrDigit));
    public static bool IsAddress(string text) => text.Contains('.') || text.Contains(':') || text == "localhost";

    /// <summary>Bilgisayarın ev ağındaki adresi (aynı ağdan katılacaklar bunu yazar).</summary>
    public static string LocalAddress()
    {
        // Önce internete çıkan bağdaştırıcı: sanal makine ve VPN adresleri arkadaşın işine yaramaz.
        foreach (NetworkInterface card in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (card.OperationalStatus != OperationalStatus.Up || card.NetworkInterfaceType is not (NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211)) continue;
            IPInterfaceProperties info = card.GetIPProperties();
            if (!info.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(System.Net.IPAddress.Any))) continue;
            if (info.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork) is { } own) return own.Address.ToString();
        }
        string[] all = IP.GetLocalAddresses();
        return all.FirstOrDefault(a => a.StartsWith("192.168.")) ?? all.FirstOrDefault(a => a.StartsWith("10."))
            ?? all.FirstOrDefault(a => a.StartsWith("172.") && int.TryParse(a.Split('.')[1], out int n) && n is >= 16 and < 32) ?? "127.0.0.1";
    }

    private static string Explain(string what, Result? result = null) => (result ?? HMultiplayer.LastResult) switch
    {
        Result.NoConnection or Result.TimedOut => Words.Problem("{0}: internet bağlantısı yok ya da karşı taraf yanıt vermedi.", what),
        Result.InvalidCredentials or Result.InvalidAuth => Words.Problem("{0}: Epic bilgileri yanlış (epic.cfg).", what),
        Result.AccessDenied or Result.MissingPermissions => Words.Problem("{0}: Epic istemcisinin Lobbies ve P2P izni yok.", what),
        Result.LobbyTooManyPlayers => Words.Problem("{0}: oda dolu.", what),
        Result.NotFound => Words.Problem("{0}: oda bulunamadı.", what),
        var other => Words.Problem("{0} ({1}).", what, other),
    };

    private void OnPeerLeft(long peerId)
    {
        int peer = (int)peerId;
        if (!IsHost) return;
        _members.RemoveAll(m => m.Peer == peer);
        _ready.Remove(peer);
        _loading.Remove(peer);
        _early.Remove(peer);
        _looks.Remove(peer);
        _match()?.Unseat(peer);
        _clocks.Remove(peer);
        SendRoom();

        // Dolu maçın dışında bekleyen varsa boşalan yere geçer.
        if (_match() is not { Over: false } match) return;
        foreach (Member m in _members.Where(m => m.Peer != 1 && match.Slots.All(s => s.Peer != m.Peer)).ToList())
            if (match.Seat(m.Peer, m.Name, m.Team)) RpcId(m.Peer, MethodName.Start, PackSettings(match.Settings), PackSlots(match.Slots));
    }

    private void OnEnded(HMultiplayer.EndReason reason)
    {
        if (!Active) return; // Kendimiz ayrıldık.
        Reset();
        Closed?.Invoke(Words.Problem(reason == HMultiplayer.EndReason.HostLeft ? HostClosed : LinkLost));
    }

    // ---------------------------------------------------------------- Oda mesajları

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Hello(int version, string name)
    {
        if (!IsHost) return;
        int peer = Multiplayer.GetRemoteSenderId();
        if (version != Version || _members.Count >= MaxPlayers)
        {
            RpcId(peer, MethodName.Refuse, version != Version ? OldGame : "Oda dolu.");
            return;
        }
        if (_members.Any(m => m.Peer == peer)) return;
        name = GameSettings.CleanName(name);
        string root = name.Length > 11 ? name[..11] : name; // Aynı adlılar "Ali 2", "Ali 3" olur.
        for (int n = 2; _members.Any(m => m.Name == name); n++) name = $"{root} {n}";
        int blue = _members.Count(m => m.Team == Team.Blue);
        Team team = blue <= _members.Count - blue ? Team.Blue : Team.Red;
        _members.Add(new Member(peer, name, team));
        SendRoom();

        // Maç sürüyorsa doğrudan içeri alınır.
        if (_match() is { Over: false } match && match.Seat(peer, name, team))
            RpcId(peer, MethodName.Start, PackSettings(match.Settings), PackSlots(match.Slots));
    }

    /// <summary>Neden, ağdan bugünkü Türkçesiyle gelir; herkes kendi dilinde görür.</summary>
    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private async void Refuse(string reason)
    {
        if (!Active) return;
        // Önce ekran kapanır; Epic lobisinden çıkış saniyeler sürebilir.
        Task leave = Leave(false);
        Closed?.Invoke(Words.Problem(reason));
        await leave;
    }

    /// <summary>Oda sahibi yanıt vermezse (ör. çok farklı bir sürüm) konuk boş odada beklemez.</summary>
    private async void ExpectRoom()
    {
        int session = ++_session;
        await ToSignal(GetTree().CreateTimer(10.0), SceneTreeTimer.SignalName.Timeout);
        if (session == _session && IsClient && _members.Count == 0) Refuse("Oda yanıt vermedi. İki taraf da oyunu kapatıp açsın, yeni sürüm varsa kendiliğinden iner.");
    }

    /// <summary>Oda sahibi ayarı ya da takımı değiştirince herkese yollar.</summary>
    public void SendRoom()
    {
        if (!IsHost) return;
        var list = new Godot.Collections.Array();
        foreach (Member m in _members) list.Add(new Godot.Collections.Array { m.Peer, m.Name, (int)m.Team });
        foreach (Member m in _members) if (m.Peer != 1) RpcId(m.Peer, MethodName.Room, PackSettings(Settings), list, OverInternet ? RoomCode : "");
        RoomChanged?.Invoke();
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Room(int[] settings, Godot.Collections.Array members, string code)
    {
        if (!Active) return;
        if (Strange(settings)) return;
        if (OverInternet && CleanCode(code).Length == 6) RoomCode = CleanCode(code);
        Settings = ReadSettings(settings);
        _members.Clear();
        foreach (Variant v in members)
        {
            Godot.Collections.Array m = v.AsGodotArray();
            _members.Add(new Member(m[0].AsInt32(), m[1].AsString(), (Team)m[2].AsInt32()));
        }
        RoomChanged?.Invoke();
    }

    public void SwitchTeam()
    {
        if (!Active) return;
        if (IsHost) ChangeTeam(1);
        else RpcId(1, MethodName.AskTeam);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void AskTeam()
    {
        if (IsHost) ChangeTeam(Multiplayer.GetRemoteSenderId());
    }

    private void ChangeTeam(int peer)
    {
        int i = _members.FindIndex(m => m.Peer == peer);
        if (i < 0) return;
        _members[i] = _members[i] with { Team = _members[i].Team == Team.Blue ? Team.Red : Team.Blue };
        SendRoom();
    }

    // ---------------------------------------------------------------- Maç başlatma

    public void Begin()
    {
        if (!IsHost) return;
        int humans = Mathf.Max(_members.Count(m => m.Team == Team.Blue), _members.Count(m => m.Team == Team.Red));
        // Takım sayısı oyunculara yetmiyorsa büyütülür; kimse dışarıda kalmaz.
        if (Settings.TeamSize < humans && _members.Count > Settings.TeamSize * 2)
            Settings.TeamSize = new[] { 1, 2, 4, 6, 8 }.First(s => s * 2 >= _members.Count);
        Slot[] slots = Match.BuildSlots(Settings, _members.Select(m => (m.Peer, m.Name, m.Team)).ToList(), LookOf);
        _ready.Clear();
        _shots.Clear();
        _loading.Clear();
        _early.Clear();
        _loadingSince = Now;
        foreach (Member m in _members)
        {
            if (m.Peer == 1) continue;
            _loading.Add(m.Peer);
            RpcId(m.Peer, MethodName.Start, PackSettings(Settings), PackSlots(slots));
        }
        MatchStarting?.Invoke(Settings, slots);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Start(int[] settings, Godot.Collections.Array slots)
    {
        if (!Active) return; // Ayrılırken yolda kalan mesaj maç açmasın.
        if (Strange(settings)) return;
        StreamEnds();
        MatchStarting?.Invoke(ReadSettings(settings), ReadSlots(slots));
    }

    /// <summary>Haritası yüklenmemiş konuk var mı? Maç bu sürede başlamaz.</summary>
    public bool Waiting => IsHost && _loading.Count > 0 && Now - _loadingSince < MaxLoading;

    /// <summary>Bu bilgisayarda maç kuruldu: konuk hazır olduğunu bildirir, oda sahibi erken gelenleri içeri alır.</summary>
    public void MatchOpened()
    {
        if (!Active) return;
        if (IsClient) RpcId(1, MethodName.ClientReady, GameSettings.Gear.Pack());
        else
        {
            foreach ((int peer, byte[] gear) in _early.ToArray()) Admit(peer, gear);
            _early.Clear();
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ClientReady(byte[] gear)
    {
        if (!IsHost) return;
        int peer = Multiplayer.GetRemoteSenderId();
        _loading.Remove(peer);
        if (_match() is null) _early[peer] = gear;
        else Admit(peer, gear);
    }

    private void Admit(int peer, byte[] gear)
    {
        _ready.Add(peer);
        _match()?.Describe(peer);
        _match()?.RemoteChoice(peer, gear);
    }

    /// <summary>Oda sahibi maçtan sonra herkesi odaya geri alır.</summary>
    public void ReopenRoom()
    {
        if (!IsHost) return;
        foreach (Member m in _members) if (m.Peer != 1) RpcId(m.Peer, MethodName.BackToRoom);
        _ready.Clear();
        _loading.Clear();
        _early.Clear();
        RoomReopened?.Invoke();
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void BackToRoom()
    {
        StreamEnds();
        if (Active) RoomReopened?.Invoke();
    }

    /// <summary>Bu oyunda olmayan bir harita seçiliyse odadan çıkılır; yoksa konuk sessizce başka bir haritada doğardı.</summary>
    private bool Strange(int[] settings)
    {
        if (settings.Length > 5 && settings[5] >= 0 && settings[5] < Maps.All.Length) return false;
        Refuse(OldGame);
        return true;
    }

    private static int[] PackSettings(MatchSettings s) => [s.TeamSize, (int)s.Difficulty, s.FillWithBots ? 1 : 0, (int)s.TimeLimit, (int)s.Mode, s.Map];
    private static MatchSettings ReadSettings(int[] v) => new() { TeamSize = Mathf.Clamp(v[0], 1, 8), Difficulty = (Difficulty)Mathf.Clamp(v[1], 0, 2), FillWithBots = v[2] != 0, TimeLimit = v[3], Mode = (GameMode)Mathf.Clamp(v[4], 0, 2), Map = Maps.Clamp(v[5]) };

    private static Godot.Collections.Array PackSlots(IReadOnlyList<Slot> slots)
    {
        var list = new Godot.Collections.Array();
        foreach (Slot s in slots) list.Add(PackSlot(s));
        return list;
    }

    private static Godot.Collections.Array PackSlot(Slot s) => [s.Id, (int)s.Team, (int)s.Kind, s.Peer, s.Name, (int)s.Look];
    private static Slot ReadSlot(Godot.Collections.Array v) => new(v[0].AsInt32(), (Team)v[1].AsInt32(), (SlotKind)v[2].AsInt32(), v[3].AsInt32(), v[4].AsString(), Casting.Known(v[5].AsInt32()));
    private static Slot[] ReadSlots(Godot.Collections.Array list) => list.Select(v => ReadSlot(v.AsGodotArray())).ToArray();

    // ---------------------------------------------------------------- Maç: oda sahibinden konuklara

    public void QueueShot(ShotInfo s)
    {
        if (IsHost && _shots.Count < Snapshot.MaxShots) _shots.Add(new Snapshot.Shot((byte)s.Shooter.Id, s.From, s.To, s.Normal, s.HitWorld, s.Kind));
    }

    public void SendSnapshot(Snapshot snapshot)
    {
        snapshot.Shots.AddRange(_shots);
        _shots.Clear();
        if (_ready.Count == 0) return;
        snapshot.Order = StreamClock.Order(Engine.GetPhysicsFrames());
        byte[] data = snapshot.Write();
        LargestPacket = Mathf.Max(LargestPacket, data.Length);
        foreach (int peer in _ready) RpcId(peer, MethodName.State, data);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
    private void State(byte[] data)
    {
        if (!Active) return;
        Journal.Packet();
        _silence = 0f;
        Snapshot snapshot = Snapshot.Read(data);
        StreamCame();
        HostClock.Observe(snapshot.Time, Now, snapshot.Order);
        _match()?.ShowSnapshot(snapshot);
    }

    public void SendSpawn(Soldier s, int only = 0) => ToReady(only, MethodName.Spawn, s.Id, s.GlobalPosition, s.Cmd.Yaw, (int)s.Life);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Spawn(int id, Vector3 position, float yaw, int life) => _match()?.ShowSpawn(id, position, yaw, (byte)life);

    public void SendDamage(int attacker, int victim, float amount, bool headshot, bool fatal, float health, WeaponKind kind, DamageCause cause) =>
        ToReady(0, MethodName.Damage, attacker, victim, amount, headshot, fatal, health, (int)kind, (int)cause);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Damage(int attacker, int victim, float amount, bool headshot, bool fatal, float health, int kind, int cause) =>
        _match()?.ShowDamage(attacker, victim, amount, headshot, fatal, health, Arsenal.Known(kind), (DamageCause)cause);

    /// <summary>Öldürmeye yardım edenler; öldürmeyi bildiren hasar mesajının hemen ardından gider.</summary>
    public void SendAssists(int attacker, int victim, int[] helpers) => ToReady(0, MethodName.ShareAssists, attacker, victim, helpers);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShareAssists(int attacker, int victim, int[] helpers) => _match()?.ShowAssists(attacker, victim, helpers);

    public void SendSlot(Slot slot, int only = 0) => ToReady(only, MethodName.SlotChanged, PackSlot(slot));

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SlotChanged(Godot.Collections.Array slot) => _match()?.ShowSlot(ReadSlot(slot));

    public void SendTally(int peer, Soldier s) => ToReady(peer, MethodName.Tally, s.Id, s.Kills, s.Assists, s.Deaths, s.Captures);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Tally(int id, int kills, int assists, int deaths, int captures) => _match()?.ShowTally(id, kills, assists, deaths, captures);

    /// <summary>Bir bölge el değiştirdi (owner -1: tarafsız kaldı).</summary>
    public void SendZone(int zone, int owner, int by, int[] helpers) => ToReady(0, MethodName.ZoneTaken, zone, owner, by, helpers);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ZoneTaken(int zone, int owner, int by, int[] helpers) => _match()?.ShowZone(zone, owner, by, helpers);

    public void SendFinish(int blue, int red, int champion, int only = 0) => ToReady(only, MethodName.Finish, blue, red, champion);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Finish(int blue, int red, int champion) => _match()?.ShowFinish(blue, red, champion);

    // Yeni ileti adları alfabede "Refuse"dan sonra gelir: Godot iletileri ada göre sıralayıp numaralar,
    // böylece eski sürümle bağlanan konuk "sürümler farklı" yanıtını yine alır.

    /// <summary>Bir silah yere düştü (owner -1: konuk girmeden önce düşmüştü).</summary>
    public void SendDrop(Drop d, int owner, int only = 0) =>
        ToReady(only, MethodName.WeaponDropped, d.Id, owner, (int)d.Gun.Kind, (int)d.Gun.Look, d.Gun.Magazine, d.Gun.Reserve, d.Spot, d.Normal, d.Yaw, d.Left);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void WeaponDropped(int id, int owner, int kind, int look, int magazine, int reserve, Vector3 spot, Vector3 normal, float yaw, float left) =>
        _match()?.ShowDrop(new Drop { Id = id, Gun = Carried.Valid(kind, look, magazine, reserve), Spot = spot, Normal = normal, Yaw = yaw, Left = left }, owner);

    /// <summary>Yerdeki silahı bir asker aldı.</summary>
    public void SendTaken(int drop, int soldier, Carried gun) => ToReady(0, MethodName.WeaponTaken, drop, soldier, (int)gun.Kind, (int)gun.Look, gun.Magazine, gun.Reserve);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void WeaponTaken(int drop, int soldier, int kind, int look, int magazine, int reserve) =>
        _match()?.ShowTaken(drop, soldier, Carried.Valid(kind, look, magazine, reserve));

    private void ToReady(int only, StringName method, params Variant[] args)
    {
        if (!IsHost) return;
        foreach (int peer in _ready) if (only == 0 || only == peer) RpcId(peer, method, args);
    }

    // ---------------------------------------------------------------- Maç: konuktan oda sahibine

    public void SendMine(double time, SoldierState state, Carried gun)
    {
        if (!IsClient) return;
        var stream = new System.IO.MemoryStream(32);
        var w = new System.IO.BinaryWriter(stream);
        w.Write(time);
        w.Write(StreamClock.Order(Engine.GetPhysicsFrames()));
        state.Write(w);
        gun.Write(w);
        RpcId(1, MethodName.Mine, stream.ToArray());
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
    private void Mine(byte[] data)
    {
        if (!IsHost || data.Length != 9 + SoldierState.Size + Carried.Size) return;
        Journal.Packet();
        int peer = Multiplayer.GetRemoteSenderId();
        var r = new System.IO.BinaryReader(new System.IO.MemoryStream(data));
        double time = r.ReadDouble();
        if (!double.IsFinite(time)) return;
        ClockOf(peer).Observe(time, Now, r.ReadByte());
        _match()?.RemoteState(peer, time, SoldierState.Read(r), Carried.Read(r));
    }

    /// <summary>Yerdeki silahı ister; oda sahibi uygun bulursa WeaponTaken gelir.</summary>
    public void AskGun(int drop)
    {
        if (IsClient) RpcId(1, MethodName.WeaponWanted, drop);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void WeaponWanted(int drop)
    {
        if (IsHost) _match()?.RemoteTake(Multiplayer.GetRemoteSenderId(), drop);
    }

    public void SendShot(ShotInfo s, int victim, bool headshot)
    {
        if (IsClient) RpcId(1, MethodName.Fired, s.From, s.To, s.Normal, s.HitWorld, victim, headshot, (int)s.Kind);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Fired(Vector3 from, Vector3 to, Vector3 normal, bool hitWorld, int victim, bool headshot, int kind)
    {
        if (IsHost && from.IsFinite() && to.IsFinite() && normal.IsFinite())
            _match()?.RemoteShot(Multiplayer.GetRemoteSenderId(), from, to, normal, hitWorld, victim, headshot, Arsenal.Known(kind));
    }

    /// <summary>Konuğun seçtiği silahlar; oda sahibi tanımadığı değeri geri çevirir.</summary>
    public void SendChoice(Loadout gear)
    {
        if (IsClient) RpcId(1, MethodName.SetGun, gear.Pack());
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SetGun(byte[] gear)
    {
        if (IsHost) _match()?.RemoteChoice(Multiplayer.GetRemoteSenderId(), gear);
    }

    // ---------------------------------------------------------------- Gecikme ölçümü

    public override void _Process(double delta)
    {
        if (!IsClient) return;
        _silence += Mathf.Min((float)delta, 0.5f); // Bu bilgisayarın kendi takılması sessizlik sayılmaz.
        if (_silence > MaxSilence)
        {
            Refuse(LinkLost);
            return;
        }
        _pingTimer -= (float)delta;
        if (_pingTimer > 0f) return;
        _pingTimer = 1f;
        RpcId(1, MethodName.PingHost, Now);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
    private void PingHost(double sent)
    {
        if (IsHost) RpcId(Multiplayer.GetRemoteSenderId(), MethodName.Pong, sent);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
    private void Pong(double sent)
    {
        _silence = 0f;
        int sample = (int)((Now - sent) * 1000.0);
        Ping = Ping == 0 ? sample : (Ping * 3 + sample) / 4;
    }
}
