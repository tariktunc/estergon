using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Godot;

namespace Estergon;

/// <summary>
/// Hata kaydının oyundaki gözü: ekran, oda ve maç geçişlerini, 30 saniyede bir hız özetini yazar, donma nöbetçisine kalp atışı verir.
/// Oyunun öteki dosyalarına çağrı eklememek için durumu kendisi izler; bir karede yalnız birkaç karşılaştırma yapar.
/// </summary>
public partial class JournalPulse : Node
{
    /// <summary>İki hız özeti arası ve son durumun yenilenmesi (sn).</summary>
    private const double Every = 30, Refresh = 0.5;
    /// <summary>Bundan uzun kare ayrıca yazılır (sn); beş saniyeden uzununu nöbetçi yazar.</summary>
    private const double Hitch = 1.0;

    private static readonly Dictionary<string, string> Screens = new()
    {
        ["yukleme"] = "yükleme", ["baslik"] = "başlık", ["menu"] = "ana menü", ["asker"] = "botlara karşı", ["garaj"] = "oda kur", ["harita"] = "odaya katıl",
        ["lobi"] = "oda", ["ayarlar"] = "ayarlar", ["sonuc"] = "maç sonu", ["duraklatma"] = "duraklatma", ["oyun"] = "oyun",
    };

    private Journal _journal = null!;
    private Main _main = null!;
    private string _screen = "açılış", _settings = "", _code = "";
    private Match? _match;
    private bool _over, _online, _quiet;
    private int _members, _frames, _slow;
    private double _span, _worst, _refresh;
    private long _last;
    private ulong _started;
    private bool _away;

    public static JournalPulse? Current { get; private set; }
    public FreezeWatch Watch { get; private set; } = null!;
    /// <summary>Karelerin süresini paylarına ayıran ölçer.</summary>
    public FrameMeter Meter { get; private set; } = null!;

    public static JournalPulse Create(Journal journal, Main main)
    {
        var watch = new FreezeWatch(journal) { Loading = true };
        Journal.Current = journal;
        return Current = new JournalPulse { Name = "Kayit", _journal = journal, _main = main, Watch = watch, Meter = new FrameMeter((kind, text) => journal.Add(kind, text)) };
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        ProcessPriority = ProcessPhysicsPriority = int.MinValue; // Karenin en başında: donarsa hangi adımda donduğu belli olur.
        _main.Net.Closed += OnClosed;
        RenderingServer.FramePreDraw += Meter.DrawBegan;
        RenderingServer.FramePostDraw += Meter.DrawEnded;
        AddChild(new FrameCloser(Meter) { Name = "KareSonu" });
        _last = Stopwatch.GetTimestamp();
        _journal.Add("AYAR", _settings = Settings());
        if (_journal.Unclean) _journal.Add("OLAY", "Önceki oturum düzgün kapanmamış (ayrıntı dosyanın başında)");
    }

    public override void _ExitTree()
    {
        _main.Net.Closed -= OnClosed;
        RenderingServer.FramePreDraw -= Meter.DrawBegan;
        RenderingServer.FramePostDraw -= Meter.DrawEnded;
        if (Current == this) Current = null;
        Watch.Dispose();
        Meter.MatchEnded(MapName);
        WritePace();
        _journal.Dispose();
    }

    private void OnClosed(string reason) => _journal.Add("OLAY", $"Oda kapandı: {reason.Split('\n')[^1]}");

    public void ShowScreen(string name)
    {
        name = Screens.GetValueOrDefault(name, name);
        Watch.Loading = name == "yükleme";
        if (name == _screen) return;
        _screen = name;
        _journal.Add("OLAY", $"Ekran: {name}");
    }

    public override void _Notification(int what)
    {
        if (what != NotificationApplicationFocusOut && what != NotificationApplicationFocusIn) return;
        _away = what == NotificationApplicationFocusOut;
        _journal?.Add("OLAY", _away ? "Pencere arkada kaldı" : "Pencere öne geldi");
    }

    public override void _PhysicsProcess(double delta)
    {
        Watch.Beat("fizik adımı");
        Meter.PhysicsStep();
    }

    public override void _Process(double delta)
    {
        Watch.Beat("kare");
        long now = Stopwatch.GetTimestamp();
        double frame = Stopwatch.GetElapsedTime(_last, now).TotalSeconds;
        _last = now;
        bool playing = _match is { Over: false } && _match == _main.Match;
        Meter.FrameEnded(frame, playing && !Watch.Expected && frame < FreezeWatch.Patience && !GetTree().Paused, Where);
        LookNet();
        LookMatch();
        if (frame >= Hitch)
        {
            // Uzun kareler hız özetini bozmasın; yüklemede ve uykudan dönünce zaten beklenir. Maçtakini kare ölçeri yazar.
            if (!playing && !Watch.Expected && frame < FreezeWatch.Patience) _journal.Add("TAKILDI", $"Tek kare {Number(frame, 1)} sn sürdü ({_screen})");
        }
        else
        {
            _frames++;
            _span += frame;
            _worst = Math.Max(_worst, frame);
            if (frame > 0.05) _slow++;
        }
        if ((_refresh += frame) < Refresh) return;
        _refresh = 0;
        Watch.State = Describe();
        if (playing) Meter.KeepObjects();
        if (_span < Every) return;
        WritePace();
    }

    // ---------------------------------------------------------------- Oda ve maç

    private void LookNet()
    {
        Net net = _main.Net;
        if (net.Active != _online)
        {
            _online = net.Active;
            _members = _online ? _members : 0;
            _quiet = false;
            if (_online)
            {
                Privacy.Person(GameSettings.PlayerName);
                _journal.Add("OLAY", $"{(net.IsHost ? "Oda kuruldu" : "Odaya bağlanıldı")} ({(net.OverInternet ? "internet, Epic" : "aynı ağ")})");
            }
            else _journal.Add("OLAY", "Odadan çıkıldı");
        }
        if (!_online) return;
        if (net.RoomCode != _code) Privacy.Secret(_code = net.RoomCode); // Oda sahibi kodu yenileyebilir.
        if (net.Members.Count != _members)
        {
            _members = net.Members.Count;
            foreach (Net.Member member in net.Members) Privacy.Person(member.Name);
            _journal.Add("OLAY", $"Odada {_members} oyuncu");
        }
        if (_quiet == net.Silence > (_quiet ? 1f : 3f)) return;
        _quiet = !_quiet;
        _journal.Add("OLAY", _quiet ? "Oda sahibinden 3 sn'dir ses yok" : $"Oda sahibinden yeniden ses geldi (gecikme {net.Ping} ms)");
    }

    private void LookMatch()
    {
        Match? match = _main.Match;
        if (match != _match)
        {
            if (_match is not null && !_over)
            {
                _journal.Add("OLAY", "Maç yarıda bırakıldı");
                Meter.MatchEnded(MapName);
            }
            (_match, _over, _started) = (match, false, Time.GetTicksMsec());
            if (match is null) return;
            MatchSettings s = match.Settings;
            int people = match.Slots.Count(slot => slot.Kind == SlotKind.Player), bots = match.Slots.Count(slot => slot.Kind == SlotKind.Bot);
            _journal.Add("OLAY", $"Maç kuruldu: {s.ModeName}, harita {MapName}, {people} oyuncu + {bots} bot ({s.Difficulty}), {(!match.Online ? "tek başına" : match.Authority ? "oda sahibi" : "konuk")}, silah {Arsenal.Of(GameSettings.Weapon).Name}");
            Meter.MatchBegan();
        }
        if (match is not { Over: true } || _over) return;
        _over = true;
        _journal.Add("OLAY", $"Maç bitti: {match.ScoreOf(Team.Blue)}–{match.ScoreOf(Team.Red)}, {match.Won switch { true => "kazandı", false => "kaybetti", _ => "berabere" }}, {Clock((Time.GetTicksMsec() - _started) / 1000.0)} sürdü");
        Meter.MatchEnded(MapName);
    }

    /// <summary>Oynanan harita; oyun açılırken henüz kurulmamışsa seçili olan.</summary>
    private static string MapName => Current?._main.Map?.Plan.Name ?? Maps.Of(GameSettings.Map).Name;

    /// <summary>Takılma satırında: harita, oyuncular ve ağ durumu.</summary>
    private string Where()
    {
        if (_match is not { } match || !IsInstanceValid(match)) return _screen;
        int people = match.Slots.Count(slot => slot.Kind == SlotKind.Player), bots = match.Slots.Count(slot => slot.Kind == SlotKind.Bot);
        string link = !match.Online ? "tek başına" : match.Authority ? "oda sahibi" : $"ping {_main.Net.Ping} ms, son paket {_main.Net.Silence * 1000:0} ms önce";
        return $"{MapName}, {people} oyuncu + {bots} bot, {link}{(_away ? ", pencere arkada" : "")}";
    }

    /// <summary>Donma satırında görünen son durum.</summary>
    private string Describe()
    {
        string text = $"Ekran: {_screen}";
        if (_match is not { } match || !IsInstanceValid(match)) return text;
        text += $"  ·  {match.Settings.ModeName}, {Clock((Time.GetTicksMsec() - _started) / 1000.0)} oynandı, kalan {Clock(match.TimeLeft)}, {match.Soldiers.Count(s => s.Active && s.Alive)}/{match.Soldiers.Count(s => s.Active)} asker ayakta";
        if (match.LocalSoldier is { } me && me.IsInsideTree()) text += $", oyuncu {Place(me.GlobalPosition)}{(me.Alive ? "" : " (ölü)")}";
        return text;
    }

    // ---------------------------------------------------------------- Hız özeti ve ayarlar

    private void WritePace()
    {
        const double mb = 1024 * 1024;
        if (_frames > 0 && _span > 0)
        {
            string text = $"{_frames / _span:0} FPS, en uzun kare {_worst * 1000:0} ms, 50 ms üstü {_slow} kare  ·  bellek {System.Environment.WorkingSet / mb:0} MB (C# {GC.GetTotalMemory(false) / mb:0} MB, çöp {GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)})";
            double video = Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / mb;
            if (video > 0) text += $"  ·  ekran belleği {video:0} MB";
            text += $"  ·  son satırdan beri {Meter.Pace()}";
            if (_online && !_main.Net.IsHost) text += $"  ·  gecikme {_main.Net.Ping} ms";
            _journal.Add("DURUM", $"{text}  ·  {Describe()}");
        }
        (_frames, _slow, _span, _worst) = (0, 0, 0, 0);
        string settings = Settings();
        if (settings != _settings) _journal.Add("AYAR", _settings = settings);
        _journal.WriteRepeats();
    }

    /// <summary>Oyuncu adı dışındaki ayarlar.</summary>
    private static string Settings()
    {
        bool shown = DisplayServer.GetName() != "headless";
        string text = $"Görüntü {GameSettings.Quality}, harita {MapName}, {(GameSettings.Fullscreen ? "tam ekran" : "pencere")}, görüş açısı {GameSettings.Fov:0}, fare {Number(GameSettings.Sensitivity, 2)}, ses %{GameSettings.Volume * 100:0}, dil {GameSettings.Language}, kare sınırı {(Engine.MaxFps == 0 ? "yok" : Engine.MaxFps)}";
        return shown ? $"{text}, dikey eşleme {DisplayServer.WindowGetVsyncMode()}, pencere {DisplayServer.WindowGetSize().X}×{DisplayServer.WindowGetSize().Y}" : text;
    }

    private static string Number(double value, int digits) => value.ToString("F" + digits, CultureInfo.InvariantCulture);
    private static string Clock(double seconds) => $"{(int)Math.Max(0, seconds) / 60}:{(int)Math.Max(0, seconds) % 60:00}";
    private static string Place(Vector3 at) => $"({Number(at.X, 1)}, {Number(at.Y, 1)}, {Number(at.Z, 1)})";
}

/// <summary>
/// Donma nöbetçisi: ayrı iş parçacığı, ana döngünün atışını izler. Beş saniye atış gelmezse son durumu ve ana iş parçacığının
/// yığınını yazar. Süreyi kendi uyanık kaldığı zamanla ölçer: bilgisayar uyursa ya da program durdurulursa sayaç işlemez.
/// </summary>
public sealed partial class FreezeWatch : IDisposable
{
    /// <summary>Oyunda, maç kurulurken ve yükleme ekranında bu kadar sessizlik beklenir (sn).</summary>
    public const double Patience = 5, BusyPatience = 30, LoadingPatience = 60;
    private const int Step = 250;
    /// <summary>Uykudan dönünce ekran kartı ve disk uyanana dek tanınan ek süre (sn).</summary>
    private const double Waking = 10;

    private readonly Journal _journal;
    private readonly ManualResetEvent _stop = new(false);
    private readonly Thread _thread;
    private readonly ulong _main = StackProbe.ThisThread();
    private long _beats;
    private int _busy;
    private volatile string _step = "açılış", _state = "";
    private volatile bool _loading, _awoke;

    /// <summary>Test: kaç donma yazıldı?</summary>
    public int Freezes { get; private set; }

    /// <summary>Yükleme ekranı açık: dosya okumak uzun sürebilir.</summary>
    public bool Loading { get => _loading; set => _loading = value; }
    /// <summary>Donunca yazılacak son durum; ana döngü ara sıra yeniler.</summary>
    public string State { get => _state; set => _state = value; }
    /// <summary>Şu sıra uzun kare olağan mı?</summary>
    public bool Expected => _loading || _awoke || Volatile.Read(ref _busy) > 0;

    /// <summary>Ana iş parçacığında kurulur; izlenecek yığın onunkidir.</summary>
    public FreezeWatch(Journal journal)
    {
        _journal = journal;
        _thread = new Thread(Run) { Name = "Donma nöbetçisi", IsBackground = true, Priority = ThreadPriority.AboveNormal };
        _thread.Start();
    }

    public void Dispose()
    {
        _stop.Set();
        _thread.Join(2000);
    }

    /// <summary>Ana döngü yaşıyor. step: şu an başlayan adım.</summary>
    public void Beat(string step)
    {
        _step = step;
        Interlocked.Increment(ref _beats);
        if (step == "kare" && Volatile.Read(ref _busy) > 0) Interlocked.Decrement(ref _busy);
    }

    /// <summary>Ağır bir iş başlıyor; bitip birkaç kare geçene dek sabırlı olunur.</summary>
    public void Busy() => Volatile.Write(ref _busy, 5);

    private void Run()
    {
        long seen = -1;
        double silent = 0, told = 0;
        bool frozen = false;
        long last = Stopwatch.GetTimestamp();
        while (!_stop.WaitOne(Step))
        {
            long now = Stopwatch.GetTimestamp(), beats = Volatile.Read(ref _beats);
            double gap = Stopwatch.GetElapsedTime(last, now).TotalSeconds;
            last = now;
            if (gap > 3)
            {
                // Nöbetçinin kendisi de uyumuş: donan oyun değil, bütün bilgisayar ya da program.
                _journal.Add("OLAY", $"Bilgisayar uyudu ya da program durduruldu ({gap:0} sn)");
                _awoke = true;
                if (!frozen) silent = -Waking;
                gap = 0;
            }
            if (beats != seen)
            {
                if (frozen) _journal.Add(Journal.Resumed, $"Oyun {silent.ToString("0.0", CultureInfo.InvariantCulture)} sn sonra sürdü", urgent: true);
                if (seen >= 0 && silent >= 0 && silent < 1) _awoke = false;
                (seen, silent, frozen) = (beats, 0, false);
                continue;
            }
            if (frozen)
            {
                silent += gap;
                if (silent - told < 10) continue;
                told = silent;
                _journal.Add(Journal.Froze, $"Hâlâ yanıt yok ({silent:0} sn)");
                _journal.Flush(true);
                continue;
            }
            // Pencere sürüklenirken ya da pencere menüsü açıkken Windows ana döngüyü bekletir.
            if (Debugger.IsAttached || StackProbe.HeldByWindow(_main)) silent = Math.Min(silent, 0);
            else silent += gap;
            if (silent < (_loading ? LoadingPatience : Volatile.Read(ref _busy) > 0 ? BusyPatience : Patience)) continue;
            (frozen, told) = (true, silent);
            Freezes++;
            Tell(silent);
        }
    }

    private void Tell(double silent)
    {
        string[] recent = _journal.Recent;
        // Önce eldeki bilgi diske: yığın alınırken oyun kapatılabilir.
        _journal.Add(Journal.Froze, $"Oyun {silent:0} sn'dir yanıt vermiyor\nSon durum: {_state}\nSon adım: {_step}\nSon olaylar:{string.Concat(recent.Select(r => "\n  " + r))}");
        _journal.Flush(true);
        string stack;
        try { stack = StackProbe.Take(_main); }
        catch (Exception e) { stack = $"alınamadı ({e.GetType().Name}: {e.Message})"; }
        _journal.Add(Journal.Froze, $"Ana iş parçacığının yığını: {stack}");
        _journal.Flush(true);
    }
}
