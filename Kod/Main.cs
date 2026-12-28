using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>Uygulamanın girişi: yükleme, menü, oda ve maç arasında geçişi yönetir.</summary>
public partial class Main : Node
{
    private Menu _menu = null!;
    private CanvasLayer _ui = null!;
    private Camera3D _menuCamera = null!;
    private Hud? _hud;
    private bool _menuOpen, _quitting;

    /// <summary>Müziğin yüksekliği (dB): süren silah seslerini bastırmaz. Maçtan çıkınca kısılması bu kadar saniye sürer.</summary>
    private const float MusicVolume = -4f, MusicFade = 0.7f;
    private AudioStreamPlayer _music = null!;
    private bool _fading;

    public TownMap Map { get; private set; } = null!;
    public Match? Match { get; private set; }
    public Net Net { get; private set; } = null!;
    public Menu Menu => _menu;
    /// <summary>Şu an çalan maç sonu müziği.</summary>
    public AudioStream? Music => _music.Playing ? _music.Stream : null;

    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        GetTree().AutoAcceptQuit = false;
        GameSettings.RegisterInput();
        GameSettings.Load();
        string[] args = OS.GetCmdlineUserArgs();
        bool testing = args.Any(a => a.StartsWith("--test"));
        Tuning.Read(args);
        if (!testing) GameSettings.ApplyWindow();
        RenderScale.Attach(GetWindow());

        _music = new AudioStreamPlayer { Name = "Muzik" };
        AddChild(_music);
        Net = new Net { Name = "Ag" };
        Net.Setup(() => Match);
        AddChild(Net);
        Net.MatchStarting += OnRoomMatch;
        Net.RoomReopened += ShowRoom;
        Net.Closed += reason => { EndMatch(); OpenMenu(() => _menu.ShowMain(reason)); };
        Journal.Start(this, testing);
        if (testing) GameSettings.Map = Maps.Default = TestMap(args);

        _menuCamera = new Camera3D { Fov = 55f, Far = 400f, PhysicsInterpolationMode = Node.PhysicsInterpolationModeEnum.Off, CullMask = 0 };
        AddChild(_menuCamera);

        _ui = new CanvasLayer();
        AddChild(_ui);
        AddChild(new FpsMeter { Name = "Fps", Net = Net });
        _menu = new Menu();
        _menu.Setup(Net);
        _ui.AddChild(_menu);
        _menu.StartRequested += OnSoloMatch;
        _menu.ResumeRequested += Resume;
        _menu.LeaveRequested += async () => { ShowMenu(); await Net.LeaveAsync(); };
        _menu.QuitRequested += Quit;
        _menu.HostRequested += async internet =>
        {
            GameSettings.Save();
            string? problem = await Net.HostAsync(internet, GameSettings.NewMatch());
            if (problem is null) ShowRoom();
            else _menu.ShowHost(problem);
        };
        _menu.JoinRequested += async code =>
        {
            GameSettings.Save();
            string? problem = await Net.JoinAsync(code);
            if (problem is not null) _menu.ShowJoin(problem);
            else if (Match is null) ShowRoom(); // Maç sürüyorsa doğrudan maça girilir.
        };
        _menu.RoomStartRequested += Net.Begin;
        _menu.RoomReturnRequested += Net.ReopenRoom;
        _menu.DifficultyChanged += () => { if (Match is { Online: false } match) match.SetDifficulty(GameSettings.Difficulty); };
        _menu.LanguageChanged += TranslateHud;
        _menu.CheckRequested += () => Updater.CheckFiles(this);
        _menu.Playing = () => Match;
        EpicAccess.Warn = _menu.WarnMac;

        Opening? opening = Opening.Of(this, testing);
        _menu.ShowLoading();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        // Güncelleme önce bakılır: paketler açılınca Windows onları kilitler, bozuk paket de böylece yenisiyle düzelir.
        if (await Updater.StartAsync(this)) return; // Yeni sürüm yerine kondu, oyun yeniden açılıyor.
        if (Packs.Load() is { } problem)
        {
            GD.PrintErr(problem);
            if (testing) GetTree().Quit(1);
            else _menu.ShowBroken(problem);
            return;
        }
        await LoadAsync();

        if (testing)
        {
            _menu.HideAll();
            var tests = new Tests { Name = "Test" };
            tests.Setup(this, args);
            AddChild(tests);
            return;
        }
        if (opening is not null) await opening.EndAsync();
        _menu.ShowTitle();
        var limiter = new FrameLimiter { Name = "KareSiniri" };
        limiter.Setup(this);
        AddChild(limiter);
    }

    /// <summary>Dosyalar arka planda yüklenirken çubuk ilerler; kasaba en sonda kurulur.</summary>
    private async Task LoadAsync()
    {
        MapPlan plan = Maps.Of(GameSettings.Map);
        System.Collections.Generic.List<Resource> kept = await FetchAsync([.. plan.Files, .. Assets.Files], share => _menu.Loading(0.85f * share));
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await Opening.StillAsync();
        Assets.Load();
        Sounds.Load();
        Map = new TownMap { Name = "Kasaba", Plan = plan };
        AddChild(Map);
        System.GC.KeepAlive(kept); // Harita kurulana kadar yüklenenler bellekte kalsın.
        _menu.Loading(1f);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    /// <summary>Tek kişilikte boş yerler hep botlarla dolar.</summary>
    private static MatchSettings SoloMatch()
    {
        MatchSettings settings = GameSettings.NewMatch();
        settings.FillWithBots = true;
        return settings;
    }

    private void OpenMenu(System.Action show)
    {
        _mapTicket++; // Süren harita yüklemesi biterse maç açmasın.
        _menuCamera.MakeCurrent();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        _menuOpen = true;
        show();
    }

    public void ShowMenu()
    {
        EndMatch();
        OpenMenu(() => _menu.ShowMain());
    }

    public void ShowRoom()
    {
        EndMatch();
        OpenMenu(_menu.ShowRoom);
    }

    public Match StartMatch(MatchSettings settings, bool captureMouse = true) => Launch(settings, null, null, captureMouse);

    private Match Launch(MatchSettings settings, Slot[]? slots, Net? net, bool captureMouse = true)
    {
        Journal.Busy();
        GameSettings.Save();
        EndMatch();
        SwapMap(Maps.Of(settings.Map)); // Menüden gelen maçta harita çoktan yüklenmiştir, bir şey yapmaz.
        _menu.HideAll();
        _menuOpen = false;

        Match = new Match { Name = "Mac", ProcessMode = ProcessModeEnum.Pausable };
        Match.Setup(Map, settings, slots, net);
        AddChild(Match);
        if (DisplayServer.GetName() != "headless") Match.AddChild(new Warmup { Name = "Isinma", Whole = Tuning.On("isinma") });
        Match.Ended += OnMatchEnded;

        AddHud(ProcessModeEnum.Pausable);

        if (Match.LocalSoldier is null)
        {
            _menuCamera.CullMask = 0xFFFFF;
            _menuCamera.LookAtFromPosition(Map.Plan.View.From, Map.Plan.View.To, Vector3.Up);
            _menuCamera.MakeCurrent();
        }
        if (captureMouse && !Tests.Quiet) Input.MouseMode = Input.MouseModeEnum.Captured;
        return Match;
    }

    private void AddHud(ProcessModeEnum mode)
    {
        _hud = new Hud { ProcessMode = mode };
        _hud.Setup(Match!, Match!.Online ? Net : null);
        _hud.PickerToggled += open => { if (!_menuOpen) HoldMouse(!open); };
        _ui.AddChild(_hud);
        _ui.MoveChild(_hud, 0);
    }

    /// <summary>Fare oyundayken yakalanır; menüde ve silah seçerken serbesttir.</summary>
    private static void HoldMouse(bool hold)
    {
        if (!Tests.Quiet) Input.MouseMode = hold ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible;
    }

    private void RemoveHud()
    {
        if (_hud is null) return;
        _ui.RemoveChild(_hud);
        _hud.QueueFree();
        _hud = null;
    }

    /// <summary>Göstergeler yazılarını kurulurken alır; dil değişince baştan kurulur. Oyun duruyor olsa da iki kare işler ki sayıları dolsun.</summary>
    private async void TranslateHud()
    {
        if (Match is not { Over: false }) return;
        RemoveHud();
        AddHud(ProcessModeEnum.Always);
        Hud fresh = _hud!;
        for (int i = 0; i < 2; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (!IsInstanceValid(fresh)) return;
        fresh.ProcessMode = ProcessModeEnum.Pausable;
        fresh.Visible = !_menuOpen;
    }

    private void EndMatch()
    {
        _fading = _music.Playing;
        GetTree().Paused = false;
        _menuCamera.CullMask = 0;
        RemoveHud();
        if (Match is not null)
        {
            RemoveChild(Match); // Aynı karede yeni maç kurulabilir; adı ve kamerası boşa çıksın.
            Match.QueueFree();
            // Maçın nesneleri kare sonunda silinir. C# çöp toplayıcısı aynı anda onların sarmalayıcılarıyla uğraşırsa
            // Godot "Handle is not initialized" hatası yazar; bu yüzden çöp önceden toplatılır.
            System.GC.Collect();
            System.GC.WaitForPendingFinalizers();
        }
        Match = null;
    }

    private void OnMatchEnded()
    {
        if (_hud is not null) _hud.Visible = false;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        _menuOpen = true;
        _menu.ShowResult(Match!);
        PlayMusic(Sounds.MusicOf(Match!));
    }

    private void PlayMusic(AudioStream? music)
    {
        _fading = false;
        _music.Stop();
        if (music is null) return;
        (_music.Stream, _music.VolumeDb) = (music, MusicVolume);
        _music.Play();
    }

    public override void _Process(double delta)
    {
        if (!_fading) return;
        // Yeni maç kurulurken kare uzar; adım sınırlı ki ses birden düşmesin.
        _music.VolumeDb -= 50f / MusicFade * Mathf.Min((float)delta, 0.05f);
        if (_music.VolumeDb > MusicVolume - 50f) return;
        _music.Stop();
        _fading = false;
    }

    private void Pause()
    {
        bool online = Match!.Online;
        GetTree().Paused = !online; // Odada oyun durmaz, yalnızca menü açılır.
        Input.MouseMode = Input.MouseModeEnum.Visible;
        _menuOpen = true;
        if (_hud is not null) _hud.Visible = false; // Göstergeler menünün arkasından görünüp yazılara karışmasın.
        _menu.ShowPause(online);
    }

    private void Resume()
    {
        GameSettings.Save();
        _menu.HideAll();
        _menuOpen = false;
        if (_hud is not null) _hud.Visible = true;
        GetTree().Paused = false;
        Input.MouseMode = _hud is { Picking: true } ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!@event.IsActionPressed("ui_cancel")) return;
        if (Match is null) _menu.GoBack();
        else if (Match.Over) return;
        else if (_menuOpen)
        {
            if (!_menu.GoBack()) Resume();
        }
        else Pause();
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Odadakiler haberdar edilip kapanır; yanıt gelmese de en çok iki buçuk saniye sürer.</summary>
    public async void Quit()
    {
        if (_quitting) return;
        _quitting = true;
        await Task.WhenAny(Net.LeaveAsync(), Task.Delay(2500));
        GetTree().Quit();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest) Quit();
        // Alt+Tab yapınca oyun menüyü açar (tek kişilikte durur).
        if (what == NotificationApplicationFocusOut && Match is { Over: false } && !_menuOpen && !Tests.Quiet && (Input.MouseMode == Input.MouseModeEnum.Captured || _hud is { Picking: true })) Pause();
    }
}
