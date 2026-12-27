using System;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Yükleme, başlık, ana menü, oda, ayarlar, duraklatma ve maç sonu ekranları.</summary>
public partial class Menu : Control
{
    private static readonly int[] Sizes = [1, 2, 4, 6, 8];
    private static readonly string[] Levels = ["KOLAY", "ORTA", "ZOR"];
    private static readonly string[] LevelHints = ["Seni geç fark eder, çok ıskalar", "Dengeli rakip", "Hemen fark eder, az ıskalar"];
    private static readonly GameMode[] Modes = [GameMode.Conquest, GameMode.TeamBattle, GameMode.Deathmatch];
    private static string[] ModeNames => Array.ConvertAll(Modes, m => new MatchSettings { Mode = m }.ModeName);
    private static readonly string[] ModeHints = ["Bölge tutan takım puan toplar", "Rakibi vuran takım puan toplar", "Takım yok, herkes tek başına"];

    /// <summary>Oyun türünün tek satırlık kuralı; iki bölgeli haritada öldürme de puan getirir.</summary>
    private static string HintOf(GameMode mode, int map) => mode == GameMode.Conquest && new MatchSettings { Mode = mode, Map = map }.KillsScore
        ? Words.Of("Bölge tutan da rakibi vuran da puan toplar") : Words.Of(ModeHints[Array.IndexOf(Modes, mode)]);

    public event Action? StartRequested;
    public event Action? ResumeRequested;
    public event Action? LeaveRequested;
    public event Action? QuitRequested;
    public event Action<bool>? HostRequested;
    public event Action<string>? JoinRequested;
    public event Action? RoomStartRequested;
    public event Action? RoomReturnRequested;
    /// <summary>Tek kişilikte botların seviyesi ayarlardan değişti.</summary>
    public event Action? DifficultyChanged;
    public event Action? LanguageChanged;
    /// <summary>Süren maç; duraklatma ekranındaki takım düğmesi bunu kullanır.</summary>
    public Func<Match?> Playing { get; set; } = () => null;

    private Control? _screen;
    private Net _net = null!;
    private Action? _refresh;
    private ProgressBar? _progress;
    private Label? _percent;
    private Action? _back;
    private string _lastCode = "";

    public void Setup(Net net)
    {
        _net = net;
        net.RoomChanged += () => _refresh?.Invoke();
    }

    public override void _Ready()
    {
        Theme = Ui.Theme;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    public void HideAll()
    {
        Journal.Screen("oyun");
        _screen?.QueueFree();
        _screen = null;
        _refresh = null;
        _back = null;
        Visible = false;
    }

    /// <summary>Esc: bir önceki ekrana döner. Dönecek yer yoksa false.</summary>
    public bool GoBack()
    {
        if (_back is null) return false;
        _back();
        return true;
    }

    // ---------------------------------------------------------------- Yükleme ve başlık

    /// <summary>plan verilmezse son seçilen harita yükleniyordur.</summary>
    public void ShowLoading(MapPlan? plan = null)
    {
        Control root = Open("yukleme", 0.15f);
        VBoxContainer head = Corner(root, LayoutPreset.TopLeft, 0);
        head.AddChild(Ui.Shadowed(Ui.Text(GameSettings.NewMatch().ModeName, 34, Palette.Accent)));
        head.AddChild(Ui.Shadowed(Ui.Text(Names.Game, 92), 3));
        PanelContainer tag = Ui.Panel(16);
        tag.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        tag.AddChild(Ui.Text(Words.Of("{0}  ·  2–16 ASKER", (plan ?? Maps.Of(GameSettings.Map)).Name), 22));
        head.AddChild(tag);

        VBoxContainer foot = Ui.Column(6);
        foot.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        foot.GrowVertical = GrowDirection.Begin;
        foot.OffsetLeft = 60f;
        foot.OffsetRight = -60f;
        foot.OffsetBottom = -44f;
        root.AddChild(foot);
        HBoxContainer line = Ui.Row(10);
        Label tip = Ui.Shadowed(Ui.Text(Words.Of("İpucu: Eğilerek ya da durarak ateş edersen mermi daha az sapar."), 23, Palette.Text));
        tip.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _percent = Ui.Shadowed(Ui.Text("%0", 34, null, HorizontalAlignment.Right));
        line.AddChild(tip);
        line.AddChild(_percent);
        foot.AddChild(line);
        _progress = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(0f, 6f), Step = 0.1f };
        _progress.AddThemeStyleboxOverride("background", Ui.Box(new Color(1f, 1f, 1f, 0.15f), 0));
        _progress.AddThemeStyleboxOverride("fill", Ui.Box(Palette.Accent, 0));
        foot.AddChild(_progress);
    }

    public void Loading(float share)
    {
        if (_progress is null || !IsInstanceValid(_progress)) return;
        _progress.Value = share * 100f;
        _percent!.Text = $"%{share * 100f:0}";
    }

    /// <summary>Oyunun dosyaları eksik ya da bozuk: oyun açılamaz, neden ve çıkış düğmesi gösterilir.</summary>
    public void ShowBroken(string problem)
    {
        Control root = Open("yukleme", 0.6f);
        PanelContainer panel = Ui.Panel(36, new Color(0.03f, 0.04f, 0.05f, 0.9f), Palette.Accent);
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        panel.GrowHorizontal = GrowDirection.Both;
        panel.GrowVertical = GrowDirection.Both;
        root.AddChild(panel);
        VBoxContainer column = Ui.Column(22);
        panel.AddChild(column);
        VBoxContainer message = Message(problem, 28, Palette.Text);
        message.CustomMinimumSize = new Vector2(760f, 0f);
        foreach (Label label in message.GetChildren().Cast<Label>()) label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        column.AddChild(message);
        Button check = Ui.Button(Words.Of("DOSYALARI DOĞRULA"), 28, () => CheckRequested?.Invoke(), ButtonLook.Primary);
        column.AddChild(check);
        column.AddChild(Ui.Button(Words.Of("ÇIKIŞ"), 24, () => QuitRequested?.Invoke()));
        check.GrabFocus();
    }

    public void ShowTitle()
    {
        Control root = Open("baslik", 0f);
        VBoxContainer head = Ui.Column(-20);
        head.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterLeft);
        head.GrowVertical = GrowDirection.Both;
        head.OffsetLeft = 116f;
        head.AddChild(Ui.Shadowed(Ui.Text(Names.Game, 200), 4));
        head.AddChild(Ui.Shadowed(Ui.Text(Names.Motto, 56, Palette.Accent), 3));
        root.AddChild(head);

        PanelContainer press = Ui.Panel(30, new Color(0f, 0f, 0f, 0.35f));
        press.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
        press.GrowHorizontal = GrowDirection.Both;
        press.GrowVertical = GrowDirection.Begin;
        press.OffsetBottom = -86f;
        press.AddChild(Ui.Text(Words.Of("BAŞLAMAK İÇİN BİR TUŞA BAS"), 30, null, HorizontalAlignment.Center));
        root.AddChild(press);
        Tween pulse = press.CreateTween().SetLoops();
        pulse.TweenProperty(press, "modulate:a", 0.45f, 0.9).SetTrans(Tween.TransitionType.Sine);
        pulse.TweenProperty(press, "modulate:a", 1f, 0.9).SetTrans(Tween.TransitionType.Sine);
        AnyKey = true;
    }

    /// <summary>Başlık ekranında herhangi bir tuş menüyü açar.</summary>
    public bool AnyKey { get; private set; }

    public override void _Input(InputEvent @event)
    {
        if (!AnyKey || !Visible) return;
        if (@event is not (InputEventKey { Pressed: true } or InputEventMouseButton { Pressed: true })) return;
        AnyKey = false;
        GetViewport().SetInputAsHandled();
        ShowMain();
    }

    // ---------------------------------------------------------------- Ana menü

    public void ShowMain(string? notice = null)
    {
        Control root = Open("menu", 0.2f);
        TopBar(root, 0);

        VBoxContainer foot = Ui.Column(0);
        foot.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft);
        foot.GrowVertical = GrowDirection.Begin;
        foot.OffsetLeft = 66f;
        foot.OffsetBottom = -46f;
        root.AddChild(foot);
        foot.AddChild(Ui.Shadowed(Ui.Text(Names.Game, 74), 3));
        foot.AddChild(Ui.Shadowed(Ui.Text($"{Maps.Of(GameSettings.Map).Name} · {GameSettings.NewMatch().ModeName}", 28)));
        foot.AddChild(Ui.Gap(22f));
        HBoxContainer cards = Ui.Row(18);
        foot.AddChild(cards);
        Button first = Card(Words.Of("BOTLARA KARŞI"), Words.Of("Tek başına, hemen başla"), Ui.Art("kart_bot"), ShowSolo);
        cards.AddChild(first);
        cards.AddChild(Card(Words.Of("ODA KUR"), Words.Of("Arkadaşlarını kodla çağır"), Ui.Art("kart_oda"), () => ShowHost()));
        cards.AddChild(Card(Words.Of("ODAYA KATIL"), Words.Of("Arkadaşının kodunu yaz"), Ui.Art("harita"), () => ShowJoin()));
        first.GrabFocus();
        Label version = Ui.Shadowed(Ui.Text(Words.Of("SÜRÜM {0}", Packs.Version), 18, Palette.Muted));
        version.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
        version.GrowHorizontal = GrowDirection.Begin;
        version.GrowVertical = GrowDirection.Begin;
        version.OffsetRight = -58f;
        version.OffsetBottom = -40f;
        root.AddChild(version);
        if (notice is not null) Notice(root, notice);
    }

    private void TopBar(Control root, int selected)
    {
        var bar = new ColorRect { Color = Ui.Surface with { A = 0.62f }, CustomMinimumSize = new Vector2(0f, 74f) };
        bar.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        bar.OffsetBottom = 74f;
        root.AddChild(bar);
        HBoxContainer tabs = Ui.Row(8);
        tabs.SetAnchorsAndOffsetsPreset(LayoutPreset.LeftWide);
        tabs.OffsetLeft = 58f;
        bar.AddChild(tabs);
        (string Name, Action Go)[] items = [(Words.Of("ANA MENÜ"), () => ShowMain()), (Words.Of("AYARLAR"), ShowSettings), (Words.Of("ÇIKIŞ"), () => QuitRequested?.Invoke())];
        for (int i = 0; i < items.Length; i++)
        {
            Button tab = Ui.Button(items[i].Name, 25, items[i].Go, ButtonLook.Quiet);
            tab.CustomMinimumSize = new Vector2(124f, 0f);
            tab.FocusMode = FocusModeEnum.None;
            if (i == selected)
            {
                tab.AddThemeColorOverride("font_color", Palette.Text);
                tab.Draw += () => Ui.Fill(tab, new Rect2(tab.Size.X * 0.5f - 18f, tab.Size.Y - 12f, 36f, 4f), Palette.Accent, 2);
            }
            tabs.AddChild(tab);
        }

        HBoxContainer who = Ui.Row(12);
        who.SetAnchorsAndOffsetsPreset(LayoutPreset.RightWide);
        who.GrowHorizontal = GrowDirection.Begin;
        who.OffsetRight = -58f;
        bar.AddChild(who);
        who.AddChild(Ui.Text(Words.Of("ADIN"), 21, Palette.Muted));
        LineEdit name = Ui.Input(GameSettings.PlayerName, Words.Of("Adın"), 23, 14);
        name.CustomMinimumSize = new Vector2(210f, 44f);
        name.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        void Keep() { GameSettings.PlayerName = GameSettings.CleanName(name.Text); GameSettings.Save(); }
        name.TextChanged += _ => Keep();
        name.TextSubmitted += _ => name.ReleaseFocus();
        who.AddChild(name);
    }

    private static Button Card(string title, string text, Texture2D picture, Action pressed)
    {
        var card = new Button { CustomMinimumSize = new Vector2(330f, 212f), ClipContents = true, MouseDefaultCursorShape = CursorShape.PointingHand };
        foreach (string state in new[] { "normal", "hover", "pressed", "focus" }) card.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        var image = new RoundPicture { Texture = picture, Shade = 0.95f, Radius = Ui.Round };
        image.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        card.AddChild(image);
        VBoxContainer words = Ui.Column(-3);
        words.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft);
        words.GrowVertical = GrowDirection.Begin;
        words.OffsetLeft = 22f;
        words.OffsetBottom = -16f;
        words.AddChild(Ui.Text(title, 33));
        words.AddChild(Ui.Text(text, 20, Palette.Muted));
        card.AddChild(words);
        var frame = new Control { MouseFilter = MouseFilterEnum.Ignore };
        frame.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        frame.Draw += () =>
        {
            if (card.IsHovered() || card.HasFocus()) Ui.Edge(frame, new Rect2(Vector2.Zero, frame.Size).Grow(3f), Palette.Accent, Ui.Round + 3, 3);
        };
        card.AddChild(frame);
        foreach (StringName signal in new[] { Control.SignalName.MouseEntered, Control.SignalName.MouseExited, Control.SignalName.FocusEntered, Control.SignalName.FocusExited })
            card.Connect(signal, Callable.From(frame.QueueRedraw));
        card.ClipContents = false;
        card.Pressed += pressed;
        return card;
    }

    public void ShowSolo()
    {
        VBoxContainer column = Form("asker", Words.Of("BOTLARA KARŞI"), Words.Of("Oyunu ve rakiplerini seç, boş yerleri botlar doldurur."), () => ShowMain(), MapForm);
        Label hint = Ui.Text(HintOf(GameSettings.Mode, GameSettings.Map), 20);
        AddMaps(column, 20, MapForm, 4, GameSettings.Map, i =>
        {
            GameSettings.Map = i;
            hint.Text = HintOf(GameSettings.Mode, i);
        });
        VBoxContainer sizes = Ui.Column(8);
        void ShowSizes()
        {
            foreach (Node old in sizes.GetChildren()) { sizes.RemoveChild(old); old.QueueFree(); }
            AddSizes(sizes, 20, GameSettings.Mode, GameSettings.TeamSize, n => GameSettings.TeamSize = n);
        }
        column.AddChild(Heading(Words.Of("OYUN TÜRÜ"), 20, hint));
        column.AddChild(Ui.Choice(ModeNames, Array.IndexOf(Modes, GameSettings.Mode), i =>
        {
            GameSettings.Mode = Modes[i];
            hint.Text = HintOf(Modes[i], GameSettings.Map);
            ShowSizes();
        }));
        column.AddChild(sizes);
        ShowSizes();
        AddLevels(column, 20, GameSettings.Difficulty, d => GameSettings.Difficulty = d);
        column.AddChild(Ui.Gap(12f));
        Button play = Ui.Button(Words.Of("OYNA"), 32, () => StartRequested?.Invoke(), ButtonLook.Primary);
        column.AddChild(play);
        play.GrabFocus();
    }

    /// <summary>Takım büyüklüğü; Deathmatch'te toplam kişi sayısı.</summary>
    private static void AddSizes(VBoxContainer column, int size, GameMode mode, int selected, Action<int> changed, bool enabled = true)
    {
        bool solo = mode == GameMode.Deathmatch;
        column.AddChild(Ui.Text(solo ? Words.Of("KİŞİ SAYISI") : Words.Of("TAKIM BÜYÜKLÜĞÜ"), size, Palette.Muted));
        column.AddChild(Ui.Choice(Array.ConvertAll(Sizes, n => solo ? Words.Of("{0} KİŞİ", n * 2) : $"{n} V {n}"), Mathf.Max(0, Array.IndexOf(Sizes, selected)), i => changed(Sizes[i]), enabled));
    }

    /// <summary>Botların seviyesi: kolay, orta, zor; yanında ne anlama geldiği.</summary>
    private static void AddLevels(VBoxContainer column, int size, Difficulty selected, Action<Difficulty> changed, bool enabled = true)
    {
        Label hint = Ui.Text(Words.Of(LevelHints[(int)selected]), size);
        column.AddChild(Heading(Words.Of("BOT SEVİYESİ"), size, hint));
        column.AddChild(Ui.Choice(Words.Each(Levels), (int)selected, i =>
        {
            hint.Text = Words.Of(LevelHints[i]);
            changed((Difficulty)i);
        }, enabled));
    }

    /// <summary>Solda başlık, sağda seçileni anlatan kısa yazı.</summary>
    private static HBoxContainer Heading(string title, int size, Label hint)
    {
        HBoxContainer row = Ui.Row(10);
        Label name = Ui.Text(title, size, Palette.Muted);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(name);
        row.AddChild(hint);
        return row;
    }

    // ---------------------------------------------------------------- Oda kurma ve katılma

    public void ShowHost(string? problem = null)
    {
        VBoxContainer column = Form("garaj", Words.Of("ODA KUR"), Words.Of("Odayı kuran bilgisayar maçı yönetir; oda kapanırsa maç biter."), () => ShowMain(), MapForm);
        VBoxContainer status = Status(problem);
        AddMaps(column, 20, MapForm, 4, GameSettings.Map, i => GameSettings.Map = i);
        column.AddChild(Ui.Gap(8f));
        Button Option(string title, string text, bool internet, ButtonLook look)
        {
            Button button = Ui.Button(title, 28, () =>
            {
                Busy(column, status, Words.Of("Oda kuruluyor…"));
                HostRequested?.Invoke(internet);
            }, look);
            column.AddChild(button);
            Label note = Ui.Text(text, 20, Palette.Muted);
            note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            column.AddChild(note);
            column.AddChild(Ui.Gap(8f));
            return button;
        }
        bool epic = EpicAccess.Configured;
        Button online = Option(Words.Of("İNTERNETTEN OYNA"), epic
            ? Words.Of("Sana bir oda kodu verilir. Arkadaşın başka şehirde de olsa kodu yazıp katılır; modem ayarı gerekmez.")
            : Words.Of("Epic bilgileri henüz girilmedi (epic.cfg). Doldurulunca bu seçenek çalışır."), true, epic ? ButtonLook.Primary : ButtonLook.Normal);
        online.Disabled = !epic;
        Button lan = Option(Words.Of("AYNI EV / AYNI AĞ"), Words.Of("Aynı modeme bağlı bilgisayarlar için. Kod yerine bu bilgisayarın adresi kullanılır."), false, epic ? ButtonLook.Normal : ButtonLook.Primary);
        column.AddChild(status);
        (epic ? online : lan).GrabFocus();
    }

    public void ShowJoin(string? problem = null)
    {
        VBoxContainer column = Form("harita", Words.Of("ODAYA KATIL"), Words.Of("Arkadaşının ekranındaki oda kodunu yaz."), () => ShowMain());
        LineEdit code = Ui.Input(_lastCode, "K7M2QX", 58, 40, HorizontalAlignment.Center);
        column.AddChild(code);
        column.AddChild(Ui.Text(Words.Of("Aynı ağdaysanız kod yerine 192.168… ile başlayan adresi yaz."), 20, Palette.Muted, HorizontalAlignment.Center));
        column.AddChild(Ui.Gap(8f));
        VBoxContainer status = Status(problem);
        void Go()
        {
            _lastCode = code.Text.Trim();
            Busy(column, status, Words.Of("Odaya bağlanılıyor…"));
            JoinRequested?.Invoke(_lastCode);
        }
        column.AddChild(Ui.Button(Words.Of("KATIL"), 32, Go, ButtonLook.Primary));
        column.AddChild(status);
        code.TextSubmitted += _ => Go();
        code.GrabFocus();
    }

    private static VBoxContainer Status(string? problem)
    {
        VBoxContainer status = Message(problem ?? "", 22, new Color("ff8f7d"));
        status.CustomMinimumSize = new Vector2(0f, 58f);
        foreach (Label label in status.GetChildren().Cast<Label>()) label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return status;
    }

    /// <summary>Words.Problem iletisi: başlık ve varsa altında küçük bugünkü Türkçe açıklama.</summary>
    private static VBoxContainer Message(string text, int size, Color color)
    {
        VBoxContainer box = Ui.Column(0);
        box.Alignment = BoxContainer.AlignmentMode.Center;
        string[] parts = text.Split('\n', 2);
        if (text.Length > 0) Journal.Note($"Ekrandaki ileti: {parts[^1]}");
        box.AddChild(Ui.Text(parts[0], size, color, HorizontalAlignment.Center));
        if (parts.Length == 1) return box;
        Label plain = Ui.Text(parts[1], size - 3, Palette.Text, HorizontalAlignment.Center);
        plain.AddToGroup(PlainGroup);
        box.AddChild(plain);
        return box;
    }

    /// <summary>Öz Türkçe kipte bilerek bugünkü Türkçe kalan yazılar.</summary>
    public const string PlainGroup = "bugunku";

    private void Busy(VBoxContainer column, VBoxContainer status, string text)
    {
        _back = null;
        // GERİ de kapanır: yarıda kalan bağlantı, sonradan açılan bir maçın üstüne gelmesin.
        foreach (Button b in column.GetParent().FindChildren("*", "Button", true, false).Cast<Button>()) b.Disabled = true;
        foreach (LineEdit e in column.FindChildren("*", "LineEdit", true, false).Cast<LineEdit>()) e.Editable = false;
        foreach (Label old in status.GetChildren().Cast<Label>()) old.Visible = false;
        status.AddChild(Ui.Text(text, 22, Palette.Accent, HorizontalAlignment.Center));
    }

    public void ShowRoom()
    {
        Control root = Open("lobi", 0f);
        _back = null;
        VBoxContainer head = Corner(root, LayoutPreset.TopLeft, -6);
        head.AddChild(Ui.Shadowed(Ui.Text(Words.Of("ODA"), 34, Palette.Accent)));
        Label mode = Ui.Shadowed(Ui.Text("", 70), 3);
        head.AddChild(mode);

        VBoxContainer whole = Ui.Column(18);
        whole.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        whole.GrowVertical = GrowDirection.Begin;
        whole.OffsetLeft = 58f;
        whole.OffsetRight = -58f;
        whole.OffsetBottom = -44f;
        root.AddChild(whole);
        PanelContainer map = Ui.Panel(20, new Color(0.03f, 0.04f, 0.05f, 0.84f));
        whole.AddChild(map);
        VBoxContainer places = Ui.Column(6); // Harita kartları
        map.AddChild(places);
        HBoxContainer foot = Ui.Row(26);
        whole.AddChild(foot);

        PanelContainer people = Ui.Panel(20, new Color(0.03f, 0.04f, 0.05f, 0.84f));
        people.SizeFlagsVertical = SizeFlags.ShrinkEnd;
        foot.AddChild(people);
        HBoxContainer teams = Ui.Row(30);
        VBoxContainer peopleColumn = Ui.Column(10);
        peopleColumn.AddChild(teams);
        people.AddChild(peopleColumn);

        PanelContainer rules = Ui.Panel(20, new Color(0.03f, 0.04f, 0.05f, 0.84f));
        rules.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        rules.SizeFlagsVertical = SizeFlags.ShrinkEnd;
        foot.AddChild(rules);

        PanelContainer entry = Ui.Panel(24, new Color(0.03f, 0.04f, 0.05f, 0.84f), Palette.Accent);
        entry.SizeFlagsVertical = SizeFlags.ShrinkEnd;
        foot.AddChild(entry);
        VBoxContainer side = Ui.Column(8);
        side.CustomMinimumSize = new Vector2(330f, 0f);
        entry.AddChild(side);
        side.AddChild(Ui.Text(_net.OverInternet ? Words.Of("ODA KODU") : Words.Of("ODA ADRESİ"), 21, Palette.Muted, HorizontalAlignment.Center));
        Label code = Ui.Text("", _net.OverInternet ? 64 : 42, Palette.Accent, HorizontalAlignment.Center);
        side.AddChild(code);
        Button copy = null!;
        copy = Ui.Button(Words.Of("KOPYALA"), 22, () =>
        {
            DisplayServer.ClipboardSet(_net.RoomCode);
            copy.Text = Words.Of("KOPYALANDI");
        });
        side.AddChild(copy);
        if (_net.IsHost && _net.OverInternet)
        {
            Button renew = null!;
            renew = Ui.Button(Words.Of("KODU YENİLE"), 19, async () =>
            {
                renew.Disabled = true;
                bool done = await _net.RenewCodeAsync();
                if (!IsInstanceValid(renew)) return; // Bu sırada ekran değişti.
                renew.Disabled = false;
                renew.Text = done ? Words.Of("KODU YENİLE") : Words.Of("OLMADI, YENİDEN DENE");
                if (done) copy.Text = Words.Of("KOPYALA");
            }, ButtonLook.Quiet);
            side.AddChild(renew);
        }
        side.AddChild(Ui.Gap(4f));
        Button? start = _net.IsHost ? Ui.Button(Words.Of("BAŞLAT"), 32, () => RoomStartRequested?.Invoke(), ButtonLook.Primary) : null;
        side.AddChild(start ?? (Control)Ui.Text(Words.Of("Oda sahibi başlatınca maç açılır"), 21, Palette.Muted, HorizontalAlignment.Center)); // Yalnız gösterilecek olan kurulur; öteki bellekte kalırdı.
        side.AddChild(Ui.Button(Words.Of("ODADAN ÇIK"), 21, () => LeaveRequested?.Invoke(), ButtonLook.Quiet));

        VBoxContainer? options = null;
        Button? switchTeam = null;
        void Refresh()
        {
            if (!_net.Active) return;
            code.Text = _net.RoomCode;
            mode.Text = _net.Settings.ModeName;
            foreach (Node old in teams.GetChildren()) { teams.RemoveChild(old); old.QueueFree(); }
            bool solo = _net.Settings.Solo;
            if (switchTeam is not null) switchTeam.Visible = !solo;
            foreach (Team team in solo ? [Team.Blue] : new[] { Team.Blue, Team.Red })
            {
                VBoxContainer list = Ui.Column(4);
                list.CustomMinimumSize = new Vector2(solo ? 458f : 214f, 130f);
                var members = _net.Members.Where(m => solo || m.Team == team).ToList();
                list.AddChild(solo ? Ui.Text(Words.Of("OYUNCULAR"), 25, Palette.Accent, font: Ui.Bold) : Ui.Text(Words.Of("{0} TAKIM", Palette.NameOf(team)), 25, Palette.Of(team), font: Ui.Bold));
                foreach (Net.Member m in members)
                {
                    PanelContainer row = Ui.Strip(m.Peer == _net.MyPeer ? Palette.Accent : solo ? Palette.Muted : Palette.Of(m.Team), 0.5f);
                    HBoxContainer inside = Ui.Row(8);
                    Label name = Ui.Text(m.Name, 21);
                    name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                    inside.AddChild(name);
                    if (m.Peer == 1) inside.AddChild(Ui.Text(Words.Of("KURUCU"), 16, Palette.Accent));
                    row.AddChild(inside);
                    list.AddChild(row);
                }
                int empty = Mathf.Max(0, (solo ? _net.Settings.Places : _net.Settings.TeamSize) - members.Count);
                if (empty > 0) list.AddChild(Ui.Text(_net.Settings.FillWithBots ? Words.Of("+ {0} bot", empty) : Words.Of("{0} boş yer", empty), 19, Palette.Muted));
                teams.AddChild(list);
            }

            options?.QueueFree();
            options = Ui.Column(6);
            rules.AddChild(options);
            bool mine = _net.IsHost;
            MatchSettings s = _net.Settings;
            void Set(Action change) { change(); GameSettings.Mode = s.Mode; GameSettings.Map = s.Map; GameSettings.TeamSize = s.TeamSize; GameSettings.Difficulty = s.Difficulty; GameSettings.FillWithBots = s.FillWithBots; GameSettings.Save(); Callable.From(_net.SendRoom).CallDeferred(); }
            int kind = Array.IndexOf(Modes, s.Mode);
            foreach (Node old in places.GetChildren()) { places.RemoveChild(old); old.QueueFree(); }
            AddMaps(places, 18, 1444f, 6, s.Map, i => Set(() => s.Map = i), mine);
            options.AddChild(Heading(Words.Of("OYUN TÜRÜ"), 18, Ui.Text(HintOf(s.Mode, s.Map), 18)));
            options.AddChild(Ui.Choice(ModeNames, kind, i => Set(() => s.Mode = Modes[i]), mine));
            AddSizes(options, 18, s.Mode, s.TeamSize, n => Set(() => s.TeamSize = n), mine);
            options.AddChild(Ui.Text(Words.Of("BOŞ YERLER"), 18, Palette.Muted));
            options.AddChild(Ui.Choice([Words.Of("BOTLAR DOLDURSUN"), Words.Of("BOŞ KALSIN")], s.FillWithBots ? 0 : 1, i => Set(() => s.FillWithBots = i == 0), mine));
            AddLevels(options, 18, s.Difficulty, d => Set(() => s.Difficulty = d), mine);
        }
        peopleColumn.AddChild(switchTeam = Ui.Button(Words.Of("TAKIM DEĞİŞTİR"), 22, _net.SwitchTeam));
        _refresh = Refresh;
        Refresh();
        start?.GrabFocus();
    }

    // ---------------------------------------------------------------- Ayarlar ve duraklatma

    private void ShowSettings()
    {
        Control root = Open("ayarlar", 0.2f);
        _back = () => ShowMain();
        TopBar(root, 1);
        HBoxContainer row = Ui.Row(26);
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        row.GrowHorizontal = GrowDirection.Both;
        row.GrowVertical = GrowDirection.Both;
        root.AddChild(row);
        PanelContainer panel = Ui.Panel(30);
        VBoxContainer column = Ui.Column(10);
        column.CustomMinimumSize = new Vector2(680f, 0f);
        panel.AddChild(column);
        column.AddChild(Ui.Text(Words.Of("AYARLAR"), 46));
        column.AddChild(Ui.Gap(6f));
        column.AddChild(TwoColumns(rows =>
        {
            AddSettings(rows, bots: true, ShowSettings);
            AddPace(rows);
        }));
        column.AddChild(CareRow(CrosshairButton(ShowSettings)));
        row.AddChild(panel);
        PanelContainer keys = Ui.Panel(30);
        VBoxContainer list = Ui.Column(1);
        list.CustomMinimumSize = new Vector2(300f, 0f);
        keys.AddChild(list);
        list.AddChild(Ui.Text(Words.Of("TUŞLAR"), 30));
        foreach ((string key, string what) in new[] { ("W A S D", Words.Of("Hareket")), ("SHIFT", Words.Of("Koş")), (OS.HasFeature("macos") ? "OPTION" : "CTRL", Words.Of("Eğil")), ("C", Words.Of("Kay")), (Words.Of("BOŞLUK"), Words.Of("Zıpla")), (Words.Of("SOL TIK"), Words.Of("Ateş")), (Words.Of("SAĞ TIK"), Words.Of("Nişan")), ("R", Words.Of("Şarjör")), ("1", Words.Of("Ana silah")), ("2", Words.Of("Tabanca")), ("3", Words.Of("Bıçak")), ("4", Words.Of("Bomba")), ("G", Words.Of("Bomba at")), ("Q", Words.Of("Önceki silah")), ("E", Words.Of("Yerden silah al")), ("B", Words.Of("Silah seç")), ("TAB", Words.Of("Skor tablosu")), ("M", Words.Of("Büyük harita")), (TeamSwitch.KeyName, Words.Of("Takım değiştir")), ("ESC", Words.Of("Menü")) })
        {
            HBoxContainer line = Ui.Row(10);
            Label left = Ui.Text(key, 18);
            left.CustomMinimumSize = new Vector2(116f, 0f);
            line.AddChild(left);
            line.AddChild(Ui.Text(what, 18, Palette.Muted));
            list.AddChild(line);
        }
        row.AddChild(keys);
    }

    /// <summary>Ayar satırları. Odada bot seviyesini oda sahibi belirler; o yüzden orada görünmez.</summary>
    private void AddSettings(VBoxContainer column, bool bots, Action reopen)
    {
        column.AddChild(Ui.Options(Words.Title, Words.Languages, (int)GameSettings.Language, i =>
        {
            if (GameSettings.Language == (Language)i) return;
            GameSettings.Language = (Language)i;
            GameSettings.Save();
            LanguageChanged?.Invoke();
            Callable.From(() =>
            {
                reopen();
                ButtonNamed(Words.Languages[i])?.GrabFocus();
            }).CallDeferred();
        }));
        column.AddChild(Ui.Slider(Words.Of("FARE HASSASİYETİ"), GameSettings.MinSensitivity, GameSettings.MaxSensitivity, 0.05f, GameSettings.Sensitivity, v => v.ToString("0.00"), v => { GameSettings.Sensitivity = v; GameSettings.Save(); }));
        column.AddChild(Ui.Slider(Words.Of("GÖRÜŞ AÇISI"), GameSettings.MinFov, GameSettings.MaxFov, 1f, GameSettings.Fov, v => $"{v:0}°", v => { GameSettings.Fov = v; GameSettings.Save(); }));
        column.AddChild(Ui.Slider(Words.Of("SES"), 0f, 1f, 0.01f, GameSettings.Volume, v => $"%{v * 100f:0}", v => { GameSettings.Volume = v; GameSettings.Save(); }));
        column.AddChild(Ui.Options(Words.Of("GÖRÜNTÜ"), [Words.Of("DÜŞÜK"), Words.Of("ORTA"), Words.Of("YÜKSEK")], (int)GameSettings.Quality, i => { TownLight.Quality = GameSettings.Quality = (Quality)i; GameSettings.Save(); }));
        column.AddChild(Ui.Options(Words.Of("EKRAN"), [Words.Of("TAM EKRAN"), Words.Of("PENCERE")], GameSettings.Fullscreen ? 0 : 1, i => { GameSettings.Fullscreen = i == 0; GameSettings.Save(); GameSettings.ApplyWindow(); }));
        column.AddChild(Ui.Options(Words.Of("FPS GÖSTER"), [Words.Of("KAPALI"), Words.Of("AÇIK")], GameSettings.ShowFps ? 1 : 0, i => { GameSettings.ShowFps = i == 1; GameSettings.Save(); }));
        if (bots) column.AddChild(Ui.Options(Words.Of("BOT SEVİYESİ"), Words.Each(Levels), (int)GameSettings.Difficulty, i => { GameSettings.Difficulty = (Difficulty)i; GameSettings.Save(); DifficultyChanged?.Invoke(); }));
    }

    public void ShowPause(bool online)
    {
        Control root = Open(null, 0.5f);
        PanelContainer panel = Ui.Panel(34, new Color(0.03f, 0.04f, 0.05f, 0.88f));
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        panel.GrowHorizontal = GrowDirection.Both;
        panel.GrowVertical = GrowDirection.Both;
        root.AddChild(panel);
        VBoxContainer column = Ui.Column(9);
        column.CustomMinimumSize = new Vector2(580f, 0f);
        panel.AddChild(column);
        column.AddChild(Ui.Text(online ? Words.Of("MENÜ") : Words.Of("DURAKLATILDI"), 46, null, HorizontalAlignment.Center));
        if (online) column.AddChild(Ui.Text(_net.IsHost ? Words.Of("Maç sürüyor  ·  Oda: {0}", _net.RoomCode) : Words.Of("Maç sürüyor, askerin savunmasız"), 21, Palette.Accent, HorizontalAlignment.Center));
        column.AddChild(Ui.Gap(4f));
        Button resume = Ui.Button(Words.Of("DEVAM ET"), 30, () => ResumeRequested?.Invoke(), ButtonLook.Primary);
        column.AddChild(BesideCrosshair(resume, () => ShowPause(online)));
        if (Playing() is { CanChangeSides: true, Over: false } match) column.AddChild(TeamSwitch.MenuButton(match, () => ResumeRequested?.Invoke()));
        column.AddChild(Ui.Gap(4f));
        column.AddChild(TwoColumns(rows => AddSettings(rows, bots: !online, () => ShowPause(online))));
        column.AddChild(Ui.Gap(4f));
        column.AddChild(Ui.Button(online ? Words.Of("ODADAN ÇIK") : Words.Of("ANA MENÜYE DÖN"), 23, () => LeaveRequested?.Invoke()));
        resume.GrabFocus();
    }

    // ---------------------------------------------------------------- Maç sonu

    public void ShowResult(Match match)
    {
        Control root = Open("sonuc", 0.08f);
        _back = null;
        bool? won = match.Won;
        bool solo = match.Settings.Solo;
        Color color = won switch { true => Palette.Accent, false => Palette.Red, _ => Palette.Text };

        PanelContainer ribbon = Ui.Panel(70, new Color(0.02f, 0.025f, 0.03f, 0.86f), color);
        ribbon.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop);
        ribbon.GrowHorizontal = GrowDirection.Both;
        ribbon.OffsetTop = 34f;
        VBoxContainer words = Ui.Column(-12);
        string verdict = won switch { true => Words.Of("ZAFER"), false => Words.Of("YENİLGİ"), _ => Words.Of("BERABERE") };
        if (solo && won == false && match.LocalSoldier is { } loser) verdict = Words.Of("{0}. OLDUN", match.RankOf(loser));
        words.AddChild(Ui.Text(verdict, 88, color, HorizontalAlignment.Center));
        HBoxContainer score = Ui.Row(18);
        score.Alignment = BoxContainer.AlignmentMode.Center;
        if (solo && match.Champion is { IsBot: true } bot)
        {
            score.AddChild(Ui.Text(Words.Of("KAZANAN: {0}", bot.DisplayName), 32));
            BotTag.Add(score, bot, 32);
            score.AddChild(Ui.Text($"·  {Words.Of("{0} öldürme", bot.Kills)}", 32));
        }
        else if (solo) score.AddChild(Ui.Text(match.Champion is { } first ? $"{Words.Of("KAZANAN: {0}", first.DisplayName)}  ·  {Words.Of("{0} öldürme", first.Kills)}" : Words.Of("En iyiler eşit kaldı"), 32));
        else
        {
            score.AddChild(Ui.Text(match.ScoreOf(Team.Blue).ToString(), 48, Palette.Blue));
            score.AddChild(Ui.Text("–", 40, Palette.Muted));
            score.AddChild(Ui.Text(match.ScoreOf(Team.Red).ToString(), 48, Palette.Red));
        }
        words.AddChild(score);
        words.CustomMinimumSize = new Vector2(470f, 0f);
        ribbon.AddChild(words);
        root.AddChild(ribbon);

        PanelContainer panel = Ui.Panel(24, new Color(0.03f, 0.04f, 0.05f, 0.9f));
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft);
        panel.GrowVertical = GrowDirection.Begin;
        panel.OffsetLeft = 48f;
        panel.OffsetBottom = -44f;
        VBoxContainer board = Ui.Column(10);
        board.CustomMinimumSize = new Vector2(0f, 346f);
        panel.AddChild(board);
        bool zones = match.Zones.Count > 0;
        if (match.Ranked.FirstOrDefault() is { } best)
        {
            HBoxContainer mvp = Ui.Row(12);
            mvp.AddChild(Ui.Text(Words.Of("MAÇIN EN İYİSİ"), 24, Palette.Accent, font: Ui.Bold));
            BotTag.Add(mvp, best, 24);
            mvp.AddChild(Ui.Text($"{best.DisplayName}{(zones ? $"  ·  {Words.Of("{0} bölge", best.Captures)}" : "")}  ·  {Words.Of("{0} öldürme", best.Kills)}", 24, Palette.Of(best.Team).Lightened(0.2f)));
            board.AddChild(mvp);
        }
        var grid = new GridContainer();
        grid.AddThemeConstantOverride("h_separation", 14);
        grid.AddThemeConstantOverride("v_separation", 5);
        Hud.FillTable(match, grid, 21, 168f);
        board.AddChild(grid);
        root.AddChild(panel);

        PanelContainer side = Ui.Panel(24, new Color(0.03f, 0.04f, 0.05f, 0.9f));
        side.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
        side.GrowVertical = GrowDirection.Begin;
        side.GrowHorizontal = GrowDirection.Begin;
        side.OffsetRight = -48f;
        side.OffsetBottom = -44f;
        VBoxContainer column = Ui.Column(9);
        column.CustomMinimumSize = new Vector2(320f, 650f);
        side.AddChild(column);
        if (match.LocalSoldier is { } me)
        {
            column.AddChild(Ui.Text(Words.Of("SENİN MAÇIN"), 26, font: Ui.Bold));
            foreach ((string what, string value) in new[] { (Words.Of("Bölge"), zones ? me.Captures.ToString() : ""), (Words.Of("Öldürme"), me.Kills.ToString()), (Words.Of("Asist"), me.Assists.ToString()), (Words.Of("Ölüm"), me.Deaths.ToString()), (Words.Of("Oran"), (me.Kills / (float)Mathf.Max(1, me.Deaths)).ToString("0.0")) })
            {
                if (value.Length == 0) continue;
                HBoxContainer line = Ui.Row(8);
                Label left = Ui.Text(what, 22, Palette.Muted);
                left.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                line.AddChild(left);
                line.AddChild(Ui.Text(value, 24));
                column.AddChild(line);
            }
            column.AddChild(Ui.Gap(14f));
        }
        HBoxContainer bests = Ui.Row(8);
        Label title = Ui.Text(Words.Of("EN İYİLER"), 26, font: Ui.Bold);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        bests.AddChild(title);
        bests.AddChild(Ui.Text(Words.Of("PUAN"), 20, Palette.Muted));
        column.AddChild(bests);
        foreach (Soldier top in match.Ranked.Take(5))
        {
            PanelContainer strip = Ui.Strip(Palette.Of(top.Team), 0.5f);
            HBoxContainer line = Ui.Row(8);
            Label left = Ui.Text(top.DisplayName, 22, top.IsLocal ? Palette.Accent.Lightened(0.25f) : Palette.Text);
            left.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            BotTag.Add(line, top, 22);
            line.AddChild(left);
            line.AddChild(Ui.Text(top.Points.ToString(), 24));
            strip.AddChild(line);
            column.AddChild(strip);
        }
        column.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
        Button? focus = null;
        if (!match.Online)
        {
            column.AddChild(focus = Ui.Button(Words.Of("YENİ MAÇ"), 32, () => StartRequested?.Invoke(), ButtonLook.Blue));
            column.AddChild(Ui.Button(Words.Of("ANA MENÜ"), 23, () => LeaveRequested?.Invoke()));
        }
        else if (match.Authority)
        {
            column.AddChild(focus = Ui.Button(Words.Of("YENİ MAÇ"), 32, () => RoomStartRequested?.Invoke(), ButtonLook.Blue));
            column.AddChild(Ui.Button(Words.Of("ODAYA DÖN"), 23, () => RoomReturnRequested?.Invoke()));
            column.AddChild(Ui.Button(Words.Of("ODAYI KAPAT"), 21, () => LeaveRequested?.Invoke(), ButtonLook.Quiet));
        }
        else
        {
            column.AddChild(Ui.Text(Words.Of("Oda sahibi yeni maçı başlatacak"), 21, Palette.Muted, HorizontalAlignment.Center));
            column.AddChild(focus = Ui.Button(Words.Of("ODADAN ÇIK"), 23, () => LeaveRequested?.Invoke()));
        }
        root.AddChild(side);
        focus?.GrabFocus();
    }

    // ---------------------------------------------------------------- Ortak

    private Control Open(string? picture, float dark)
    {
        Journal.Screen(picture ?? "duraklatma");
        Visible = true;
        AnyKey = false;
        _refresh = null;
        _back = null;
        _screen?.QueueFree();
        var root = new Control { MouseFilter = MouseFilterEnum.Stop };
        root.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(root);
        _screen = root;
        if (picture is not null)
        {
            TextureRect image = Ui.Picture(picture);
            image.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            root.AddChild(image);
        }
        if (dark > 0f)
        {
            var veil = new ColorRect { Color = new Color(0.01f, 0.015f, 0.02f, dark), MouseFilter = MouseFilterEnum.Ignore };
            veil.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            root.AddChild(veil);
        }
        return root;
    }

    /// <summary>Solda tek panelden oluşan form ekranı; altında geri düğmesi.</summary>
    private VBoxContainer Form(string picture, string title, string text, Action back, float width = 620f)
    {
        Control root = Open(picture, 0.35f);
        _back = back;
        PanelContainer panel = Ui.Panel(36, new Color(0.03f, 0.04f, 0.05f, 0.86f));
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterLeft);
        panel.GrowVertical = GrowDirection.Both;
        panel.OffsetLeft = 90f;
        root.AddChild(panel);
        VBoxContainer outer = Ui.Column(10);
        outer.CustomMinimumSize = new Vector2(width, 0f);
        panel.AddChild(outer);
        outer.AddChild(Ui.Text(title, 58));
        Label sub = Ui.Text(text, 23, Palette.Muted);
        sub.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        outer.AddChild(sub);
        outer.AddChild(Ui.Gap(12f));
        VBoxContainer column = Ui.Column(8);
        outer.AddChild(column);
        outer.AddChild(Ui.Button(Words.Of("GERİ"), 22, back, ButtonLook.Quiet));
        return column;
    }

    private VBoxContainer Corner(Control root, LayoutPreset preset, int separation)
    {
        VBoxContainer column = Ui.Column(separation);
        column.SetAnchorsAndOffsetsPreset(preset);
        column.OffsetLeft = 60f;
        column.OffsetTop = 38f;
        root.AddChild(column);
        return column;
    }

    private void Notice(Control root, string text)
    {
        PanelContainer panel = Ui.Panel(24, new Color(0.05f, 0.03f, 0.02f, 0.92f), Palette.Accent);
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop);
        panel.GrowHorizontal = GrowDirection.Both;
        panel.OffsetTop = 104f;
        panel.AddChild(Message(text, 25, Palette.Text));
        root.AddChild(panel);
    }

    /// <summary>Test: ekrandaki yazılar.</summary>
    public string Texts => string.Join(" | ", FindChildren("*", "Label", true, false).Cast<Label>().Where(l => !l.IsQueuedForDeletion() && l.IsVisibleInTree()).Select(l => l.Text));
    public Button? ButtonNamed(string text) => FindChildren("*", "Button", true, false).Cast<Button>().LastOrDefault(b => b.Text == text && b.IsVisibleInTree());
}
