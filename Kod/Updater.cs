using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Oyunun kendini güncellemesi. Açılışta, menüden önce yeni sürüme bakar; varsa indirip yerine koyar ve oyunu yeniden açar.
/// Oyun açıkken de ara sıra bakar: maçta ve odada yalnız haber verir, maç bitince ya da menüdeyken kapatılamayan pencereyi açar.
/// Hiçbir sorun oyunu kilitlemez: internet yoksa ya da bir şey ters giderse eldeki sürümle oynanır.
/// </summary>
public partial class Updater : CanvasLayer
{
    /// <summary>Açılışta sunucu bu sürede yanıt vermezse beklenmez (sn).</summary>
    private const double StartPatience = 4;
    /// <summary>Oyun açıkken iki bakış arası (sn).</summary>
    private const double Every = 300;
    private const double NewsTime = 12;

    private Main _main = null!;
    private ReleaseSource _source = null!;
    private UpdateStore _store = null!;
    private readonly CancellationTokenSource _stop = new();

    private Release? _release;
    private bool _looking, _working, _told, _postponed, _repeated, _upToDate, _cleaned;
    private double _next, _newsUntil;
    private string? _news;

    private Control _root = null!;
    private Control? _screen;
    private Button? _first;
    private PanelContainer? _corner;
    private ProgressBar? _bar;
    private Label? _status, _percent;
    private double _speed, _speedTime;
    private long _speedGot;

    /// <summary>Çalışan oyunun sürümü (project.godot). Yazılmamışsa en eski sayılır.</summary>
    public static Version Current { get; } = Version.TryParse(ProjectSettings.GetSetting("application/config/version").AsString(), out Version? version) ? version : new Version(0, 0, 0);

    private Version _version = Current;

    /// <summary>Test: yeniden başlatmanın yerine geçer.</summary>
    public Action? Relaunch { get; set; }

    /// <summary>Zorunlu güncelleme penceresi açık mı?</summary>
    public bool Asking { get; private set; }

    public bool Working => _working;
    public UpdateStore Store => _store;
    public Control Root => _root;

    private static double Now => Time.GetTicksMsec() / 1000.0;

    /// <summary>Maçta, odada ya da odaya girerken oyuncu rahatsız edilmez; sonuç ekranı maçtan sayılmaz.</summary>
    private bool Inside => _main.Match is { } match ? !match.Over : _main.Net.Active || _main.Net.Busy;

    /// <summary>
    /// Main'in tek çağrısı, yüklemeden önce. true dönerse oyun yeniden başlıyordur, yükleme sürmesin.
    /// Yükleme bozuk bir sürüm çıkarsa bile düzeltilmişi inebilsin diye her şeyden önce bakılır.
    /// </summary>
    public static async Task<bool> StartAsync(Main main)
    {
        // Godot'tan açılınca ve testlerde güncelleme yoktur; yalnız paketlenmiş oyun kendini yeniler.
        if (!OS.HasFeature("template") || OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--test"))) return false;
        try
        {
            GD.Print($"Sürüm {Current}");
            Updater updater = Create(main, SourceOf(OS.GetCmdlineUserArgs()), UpdateStore.OfGame(), Current);
            updater.Recheck(OS.GetCmdlineUserArgs());
            return await updater.BeginAsync();
        }
        catch (Exception e)
        {
            GD.PushError($"Güncelleme çalışmadı: {e}");
            return false;
        }
    }

    public static Updater Create(Main main, ReleaseSource source, UpdateStore store, Version version)
    {
        var updater = new Updater { Name = "Guncelleme", Layer = 50, _main = main, _source = source, _store = store, _version = version, _next = Now + Every };
        main.AddChild(updater);
        return updater;
    }

    /// <summary>--guncelleme=http://127.0.0.1:… yalnız denemede kullanılır; başka adres yok sayılır.</summary>
    public static ReleaseSource SourceOf(string[] args)
    {
        const string key = "--guncelleme=";
        return args.FirstOrDefault(a => a.StartsWith(key)) is { } given && ReleaseSource.Local(given[key.Length..]) is { } local ? local : ReleaseSource.Official;
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _root = new Control { Theme = Ui.Theme, MouseFilter = Control.MouseFilterEnum.Ignore };
        _root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(_root);
        // Sürüm farkı yüzünden oda kapanmış olabilir; oyuncu beş dakika beklemesin.
        _main.Net.Closed += LookSoon;
    }

    public override void _ExitTree()
    {
        _main.Net.Closed -= LookSoon;
        _stop.Cancel();
    }

    private void LookSoon(string reason) => _next = 0;

    // ---------------------------------------------------------------- Akış

    private async Task<bool> BeginAsync()
    {
        _main.Menu.ShowLoading();
        if (_store.Pending)
        {
            // Önceki açılışta yerine konamayan ya da yarıda kesilen güncelleme.
            try
            {
                await AloneAsync();
                await Task.Run(_store.Apply);
                Restart();
                return true;
            }
            catch (OperationCanceledException) { return true; } // Oyun kapanıyor.
            catch (Exception e)
            {
                GD.Print($"Bekleyen güncelleme bırakıldı: {e.Message}");
                _store.DropPlan();
                Close();
            }
        }
        if (!await LookAsync(StartPatience)) _news = Words.Of("Yeni sürüme bakılamadı, oyun eldeki sürümle açıldı.");
        return _release is not null && await UpdateAsync(_release);
    }

    /// <summary>Yeni sürüm var mı? Bakılamadıysa false; o zaman önceki bilgi geçerli kalır.</summary>
    public async Task<bool> LookAsync(double patience)
    {
        _looking = true;
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
            limit.CancelAfter(TimeSpan.FromSeconds(patience));
            Release? found = await FetchAsync(limit.Token);
            _repeated = found is not null && found.Version > _version && _store.AlreadyApplied(found.Version);
            if (_repeated) GD.Print($"Sürüm {found!.Version} kurulmuştu ama oyun {_version} görünüyor; yeniden kurulmuyor.");
            if (found is null || found.Version <= _version || _repeated) _release = null;
            else
            {
                if (found.Version != _release?.Version)
                {
                    _told = false;
                    Journal.Note($"Yeni sürüm bulundu: {_version} → {found.Version}{(found.Required ? " (zorunlu)" : "")}");
                }
                _release = found;
            }
            _upToDate = _release is null && !_repeated;
            _postponed = false;
            return true;
        }
        catch (Exception e)
        {
            GD.Print($"Yeni sürüme bakılamadı: {e.GetType().Name}: {e.Message}");
            return false;
        }
        finally
        {
            _looking = false;
            _next = Now + Every;
        }
    }

    /// <summary>Yayındaki sürümün dosya listesi; bu sistem için paket yoksa null.</summary>
    private Task<Release?> FetchAsync(CancellationToken stop)
    {
        string platform = _store.Bundle ? "macos" : "windows";
        // Ad çözme ve ilk bağlantı ana akışı bekletebilir, oyun takılmasın diye arka planda.
        return Task.Run(async () => Release.Parse(await _source.InfoAsync(stop), platform, _source), stop).WaitAsync(stop);
    }

    public override void _Process(double delta)
    {
        if (Checking) { ShowCheck(); return; }
        double now = Now;
        if (_working) ShowProgress(now);
        if (_main.Map is null || _working || Opening.Active) return;
        if (!_cleaned)
        {
            // Bu sürüm açılıp yüklendi; eski dosyalara gerek kalmadı. Yarım inenler, işe yaramayacağı kesinleşmeden silinmez.
            _cleaned = true;
            bool keep = !_upToDate;
            _cleaning = Task.Run(() => _store.Clean(keep));
            if (_recheck) { _ = CheckAsync(); return; }
        }
        if (now > _next && !_looking) _ = LookAsync(15);

        bool ask = _release is { Required: true } && !_postponed && !Inside;
        if (ask != Asking)
        {
            Asking = ask;
            _newsUntil = 0;
            if (ask) Ask(_release!);
            else Close();
        }
        if (_release is { } release && !_told && !ask && !_postponed)
        {
            _told = true;
            _news = release.Required ? Words.Of("Yeni sürüm çıktı, maç bitince güncellenecek.") : Words.Of("Yeni sürüm çıktı, oyunu yeniden açınca güncellenecek.");
        }
        ShowNews(now);
    }

    /// <summary>İndirir, yerine koyar, yeniden başlatır. false: olmadı, oyuncu bu sürümle oynamayı seçti.</summary>
    private async Task<bool> UpdateAsync(Release release)
    {
        _working = true;
        Asking = false;
        _corner?.QueueFree();
        _corner = null;
        try
        {
            while (true)
            {
                ShowWork(release);
                try
                {
                    await AloneAsync();
                    Journal.Note($"Güncelleme indiriliyor: {release.Version}");
                    await Task.Run(() => _store.PrepareAsync(release, _source, _stop.Token), _stop.Token);
                    Journal.Note("Güncelleme indi, yerine konuyor");
                    await AloneAsync();
                    _bar = null;
                    _status!.Text = Words.Of("Dosyalar yerine konuyor, oyun yeniden açılacak…");
                    _percent!.Text = "";
                    for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    await Task.Run(_store.Apply);
                    Restart();
                    return true;
                }
                catch (OperationCanceledException) { return true; } // Oyun kapanıyor.
                catch (Exception e)
                {
                    GD.Print($"Güncelleme olmadı: {e.GetType().Name}: {e.Message.Replace('\n', ' ')}");
                    var problem = e as UpdateException ?? new UpdateException(Words.Problem("Güncelleme yapılamadı, eski sürüm korundu."));
                    if (!await FailedAsync(release, problem))
                    {
                        _postponed = true;
                        Close();
                        return false;
                    }
                }
            }
        }
        finally { _working = false; }
    }

    /// <summary>Öteki pencerenin dosyaları altından çekilmesin: oyunun başka kopyası açıksa kapanması beklenir.</summary>
    private async Task AloneAsync()
    {
        for (int i = 0; await Task.Run(OtherOpen, _stop.Token); i++)
        {
            if (i == 4)
            {
                if (_status is null) ShowWork(_release);
                _status!.Text = Words.Of("Oyunun öteki penceresi açık. Onu kapatınca güncelleme sürer.");
            }
            await Task.Delay(500, _stop.Token);
        }
        if (_status is not null) _status.Text = Words.Of("Dosyalar denetleniyor…");
    }

    private bool OtherOpen()
    {
        if (Relaunch is not null) return false;
        using Process me = Process.GetCurrentProcess();
        string? path = me.MainModule?.FileName;
        return Process.GetProcessesByName(me.ProcessName).Any(p =>
        {
            try { return p.Id != me.Id && p.MainModule?.FileName == path; }
            catch (Exception) { return false; } // Kapanmakta olan ya da bakılamayan süreç
        });
    }

    /// <summary>Oyun kapanırken Godot onu aynı komut satırıyla yeniden açar.</summary>
    private void Restart()
    {
        if (Relaunch is not null) Relaunch();
        else
        {
            GD.Print("Güncelleme tamam, oyun yeniden açılıyor.");
            // macOS'ta .NET komut satırını boş görür; oyunun kendi seçenekleri ("--" sonrası) Godot'dan alınır.
            string[] given = !OS.HasFeature("macos") ? [.. System.Environment.GetCommandLineArgs().Skip(1)] : OS.GetCmdlineUserArgs() is { Length: > 0 } own ? ["--", .. own] : [];
            OS.SetRestartOnExit(true, RestartArgs(given));
            GetTree().Quit();
        }
    }

    private async void Accept()
    {
        if (_working || _release is not { } release) return;
        _working = true;
        Asking = false;
        await Task.WhenAny(_main.Net.LeaveAsync(), Task.Delay(2500));
        _main.ShowMenu();
        await UpdateAsync(release);
    }

    // ---------------------------------------------------------------- Ekranlar

    /// <summary>Zorunlu güncelleme penceresi: yalnız iki düğme, kapatılamaz.</summary>
    private void Ask(Release release)
    {
        if (_main.Menu.AnyKey) _main.Menu.ShowMain(); // Başlıktaki "bir tuşa bas", düğmeye ilk basışı yutmasın.
        VBoxContainer column = Window(0.55f, null);
        column.AddChild(Ui.Text(Words.Of("YENİ SÜRÜM ÇIKTI"), 52, Palette.Accent, HorizontalAlignment.Center));
        AddRelease(column, release, HorizontalAlignment.Center);
        column.AddChild(Ui.Gap(4f));
        column.AddChild(Ui.Text(Words.Of("Oynamayı sürdürmek için oyunu güncelle."), 24, null, HorizontalAlignment.Center));
        column.AddChild(Ui.Gap(8f));
        Buttons(column, (Words.Of("GÜNCELLE"), Accept), (Words.Of("OYUNDAN ÇIK"), _main.Quit));
    }

    private void ShowWork(Release? release)
    {
        VBoxContainer column = Window(0.45f, "yukleme");
        column.AddChild(Ui.Text(_repairing ? Words.Of("ONARILIYOR") : Words.Of("GÜNCELLENİYOR"), 52, Palette.Accent));
        if (release is not null && !_repairing) AddRelease(column, release, HorizontalAlignment.Left);
        column.AddChild(Ui.Gap(10f));
        HBoxContainer line = Ui.Row(12);
        _status = Ui.Text(Words.Of("Dosyalar denetleniyor…"), 22);
        _status.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        line.AddChild(_status);
        line.AddChild(_percent = Ui.Text("", 30, null, HorizontalAlignment.Right));
        column.AddChild(line);
        _bar = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(0f, 8f), Step = 0.01 };
        _bar.AddThemeStyleboxOverride("background", Ui.Box(new Color(1f, 1f, 1f, 0.15f), 0));
        _bar.AddThemeStyleboxOverride("fill", Ui.Box(Palette.Accent, 0));
        column.AddChild(_bar);
        (_speed, _speedTime, _speedGot) = (0, 0, 0);
    }

    /// <summary>İnen, toplam ve hız. Hız son saniyelerin ortalamasıdır; önceki denemeden kalan bölüm hıza sayılmaz.</summary>
    private void ShowProgress(double now)
    {
        if (_bar is null || !IsInstanceValid(_bar) || _store.Total == 0) return;
        long got = Math.Min(_store.Got, _store.Total), total = _store.Total;
        if (_speedTime == 0) (_speedTime, _speedGot) = (now + 0.25, got);
        else if (now - _speedTime >= 0.5)
        {
            double latest = Math.Max(0, got - _speedGot) / (now - _speedTime);
            _speed = _speed == 0 ? latest : Mathf.Lerp(_speed, latest, 0.35);
            (_speedTime, _speedGot) = (now, got);
        }
        const double mb = 1024 * 1024;
        _bar.Value = 100.0 * got / total;
        _percent!.Text = $"%{Math.Floor(100.0 * got / total):0}";
        _status!.Text = Words.Of("{0} / {1} MB  ·  {2} MB/sn", (got / mb).ToString("0.0"), (total / mb).ToString("0.0"), (_speed / mb).ToString("0.0"));
    }

    /// <summary>Sorunu anlatır, seçimi bekler. true: yeniden dene, false: bu sürümle oyna.</summary>
    private Task<bool> FailedAsync(Release release, UpdateException problem)
    {
        var choice = new TaskCompletionSource<bool>();
        _bar = null;
        VBoxContainer column = Window(0.45f, "yukleme");
        column.AddChild(Ui.Text(Words.Of("GÜNCELLENEMEDİ"), 52, Palette.Accent));
        AddRelease(column, release, HorizontalAlignment.Left, notes: false);
        column.AddChild(Ui.Gap(6f));
        string[] parts = problem.Message.Split('\n', 2);
        for (int i = 0; i < parts.Length; i++)
        {
            Label text = Ui.Text(parts[i], i == 0 ? 25 : 22, i == 0 ? new Color("ff8f7d") : Palette.Text);
            text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            if (i == 1) text.AddToGroup(Menu.PlainGroup);
            column.AddChild(text);
        }
        column.AddChild(Ui.Gap(10f));
        (string, Action) retry = problem.Folder ? (Words.Of("İNDİRME SAYFASI"), () => OS.ShellOpen(ReleaseSource.Page)) : (Words.Of("YENİDEN DENE"), () => choice.TrySetResult(true));
        Buttons(column, retry, (Words.Of("BU SÜRÜMLE OYNA"), () => choice.TrySetResult(false)), (Words.Of("OYUNDAN ÇIK"), _main.Quit));
        return choice.Task;
    }

    private void AddRelease(VBoxContainer column, Release release, HorizontalAlignment align, bool notes = true)
    {
        column.AddChild(Ui.Text(Words.Of("Sürüm {0}  ·  sendeki {1}", release.Version, _version), 24, Palette.Muted, align));
        if (!notes || release.Notes.Length == 0) return;
        column.AddChild(Ui.Gap(4f));
        foreach (string note in release.Notes.Take(5))
        {
            Label line = Ui.Text(note.Length > 140 ? note[..139] + "…" : note, 21, Palette.Text);
            line.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            line.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            line.AddToGroup(Menu.PlainGroup); // Sürüm notu dışarıdan gelir, sözlükte olmaz.
            PanelContainer strip = Ui.Strip(Palette.Accent, 0.35f, 12);
            strip.AddChild(line);
            column.AddChild(strip);
        }
    }

    /// <summary>Ortadaki panel; arkadaki ekrana fare de klavye de geçmez.</summary>
    private VBoxContainer Window(float dark, string? picture)
    {
        Close();
        _screen = new Control { MouseFilter = Control.MouseFilterEnum.Stop };
        _screen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _root.AddChild(_screen);
        if (picture is not null)
        {
            TextureRect image = Ui.Picture(picture);
            image.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _screen.AddChild(image);
        }
        var veil = new ColorRect { Color = new Color(0.01f, 0.015f, 0.02f, dark), MouseFilter = Control.MouseFilterEnum.Ignore };
        veil.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _screen.AddChild(veil);
        PanelContainer panel = Ui.Panel(38, new Color(0.03f, 0.04f, 0.05f, 0.94f), Palette.Accent);
        panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        panel.GrowHorizontal = Control.GrowDirection.Both;
        panel.GrowVertical = Control.GrowDirection.Both;
        _screen.AddChild(panel);
        VBoxContainer column = Ui.Column(8);
        column.CustomMinimumSize = new Vector2(760f, 0f);
        panel.AddChild(column);
        return column;
    }

    /// <summary>Yan yana düğmeler; odak yalnız aralarında gezer, arkadaki menüye kaçmaz.</summary>
    private void Buttons(VBoxContainer column, params (string Text, Action Go)[] items)
    {
        HBoxContainer row = Ui.Row(14);
        column.AddChild(row);
        Button[] all = [.. items.Select((item, i) => Ui.Button(item.Text, 26, item.Go, i == 0 ? ButtonLook.Primary : ButtonLook.Normal))];
        foreach (Button button in all)
        {
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(button);
        }
        for (int i = 0; i < all.Length; i++)
        {
            NodePath before = all[(i + all.Length - 1) % all.Length].GetPath(), after = all[(i + 1) % all.Length].GetPath(), self = all[i].GetPath();
            (all[i].FocusPrevious, all[i].FocusNeighborLeft, all[i].FocusNext, all[i].FocusNeighborRight, all[i].FocusNeighborTop, all[i].FocusNeighborBottom) = (before, before, after, after, self, self);
        }
        _first = all[0];
        _first.GrabFocus();
    }

    private void Close()
    {
        _screen?.QueueFree();
        _screen = null;
        _first = null;
        _bar = null;
        _status = _percent = null;
    }

    /// <summary>Sağ üst köşedeki küçük bilgi; birkaç saniye durur, oyunu bölmez.</summary>
    private void ShowNews(double now)
    {
        if (_news is not null)
        {
            _corner?.QueueFree();
            _corner = Ui.Panel(16, new Color(0.03f, 0.04f, 0.05f, 0.9f), Palette.Accent);
            _corner.MouseFilter = Control.MouseFilterEnum.Ignore;
            _corner.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
            _corner.GrowHorizontal = Control.GrowDirection.Begin;
            _corner.OffsetLeft = _corner.OffsetRight = -34f;
            _corner.OffsetTop = 88f;
            _corner.AddChild(Ui.Text(_news, 21));
            _root.AddChild(_corner);
            _news = null;
            _newsUntil = now + NewsTime;
        }
        else if (_corner is not null && now > _newsUntil)
        {
            _corner.QueueFree();
            _corner = null;
        }
    }

    public override void _Input(InputEvent @event)
    {
        // Arkadaki menü yeni ekran açıp odağı almış olabilir; tuş yine pencereye gitsin.
        if (_first is not null && @event is InputEventKey && GetViewport().GuiGetFocusOwner() is var owner && (owner is null || !_screen!.IsAncestorOf(owner))) _first.GrabFocus();
    }

    /// <summary>Pencere açıkken Esc arkadaki menüyü geri götürmesin.</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (_screen is not null) GetViewport().SetInputAsHandled();
    }
}
