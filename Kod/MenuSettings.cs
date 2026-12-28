using System;
using Godot;

namespace Estergon;

/// <summary>
/// Ayar ekranı: solda bölümler, sağda seçili bölümün satırları. Ana menüden de maçtaki Esc menüsünden de aynı ekran açılır.
/// CROSSHAIR bölümü MenuCrosshair.cs'te, BAKIM bölümü MenuCare.cs'tedir.
/// </summary>
public partial class Menu
{
    /// <summary>Sağdaki bölümün ölçüsü; bölüm değişince çerçeve kıpırdamaz. 1600×900'lük en küçük ekrana sığar.</summary>
    private const float PageWide = 1100f, PageTall = 690f;
    /// <summary>Satırların sağındaki denetimlerin ortak eni.</summary>
    private const float ControlWide = 500f;

    /// <summary>Ekran yeniden açılınca son bakılan bölüm gelir.</summary>
    private int _section;
    private VBoxContainer _page = null!;

    /// <summary>pause: maçtan açıldıysa Esc menüsüne dönüş. Odada bot seviyesini oda sahibi belirler, o yüzden orada görünmez.</summary>
    private void ShowSettings(Action? pause = null, bool online = false)
    {
        Control root = Open(pause is null ? "ayarlar" : null, pause is null ? 0.2f : 0.5f);
        Action back = _back = pause ?? (() => ShowMain());
        void Again() => ShowSettings(pause, online);
        if (pause is null) TopBar(root, 2);

        PanelContainer panel = Ui.Panel(28, new Color(0.03f, 0.04f, 0.05f, 0.97f));
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        panel.GrowHorizontal = GrowDirection.Both;
        panel.GrowVertical = GrowDirection.Both;
        if (pause is null) panel.OffsetTop = panel.OffsetBottom = 37f; // Üst çubuğun altında kalan yerin ortası
        root.AddChild(panel);
        HBoxContainer whole = Ui.Row(28);
        panel.AddChild(whole);

        VBoxContainer side = Ui.Column(8);
        side.CustomMinimumSize = new Vector2(220f, 0f);
        whole.AddChild(side);
        side.AddChild(Ui.Text(Words.Of("AYARLAR"), 46));
        side.AddChild(Ui.Gap(4f));
        whole.AddChild(new ColorRect { Color = new Color(1f, 1f, 1f, 0.08f), CustomMinimumSize = new Vector2(2f, 0f), MouseFilter = MouseFilterEnum.Ignore });
        _page = Ui.Column(8);
        _page.CustomMinimumSize = new Vector2(PageWide, PageTall);
        whole.AddChild(_page);

        (string Name, Action Fill)[] sections =
        [
            (Words.Of("OYUN"), () => FillGame(online, Again)), (Words.Of("GÖRÜNTÜ"), FillScreen), (Words.Of("SES"), FillSound),
            (Words.Of("CROSSHAIR"), FillCrosshair), (Words.Of("FARE VE TUŞLAR"), FillKeys), (Words.Of("BAKIM"), () => FillCare(pause is not null, Again)),
        ];
        var buttons = new Button[sections.Length];
        void Turn(int index)
        {
            _section = index;
            foreach (Node old in _page.GetChildren())
            {
                _page.RemoveChild(old);
                old.QueueFree();
            }
            sections[index].Fill();
            buttons[index].SetPressedNoSignal(true);
            buttons[index].GrabFocus();
        }
        var group = new ButtonGroup();
        for (int i = 0; i < sections.Length; i++)
        {
            int index = i;
            Button button = buttons[i] = Ui.Button(sections[i].Name, 22, () => Turn(index));
            button.CustomMinimumSize = new Vector2(0f, 52f);
            button.Alignment = HorizontalAlignment.Left;
            (button.ToggleMode, button.ButtonGroup) = (true, group);
            foreach (string state in new[] { "pressed", "hover_pressed" }) button.AddThemeStyleboxOverride(state, Ui.Box(Ui.Chosen, 14, Palette.Accent, 2));
            side.AddChild(button);
        }
        side.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        Button leave = Ui.Button(Words.Of("GERİ"), 22, back);
        leave.CustomMinimumSize = new Vector2(0f, 52f);
        side.AddChild(leave);
        Turn(_section);
    }

    /// <summary>Bölümün başlığı, sağında varsa kısa bir yazı.</summary>
    private Label PageTitle(string title, string hint = "")
    {
        Label note = Ui.Text(hint, 19, Palette.Muted);
        HBoxContainer row = Heading(title, 34, note);
        row.GetChild<Label>(0).AddThemeColorOverride("font_color", Palette.Text);
        _page.AddChild(row);
        return note;
    }

    /// <summary>Satırda seçilen ya da kaydırılan değer hemen kaydedilir.</summary>
    private void Pick(string title, string hint, string[] options, int selected, Action<int> changed) =>
        _page.AddChild(Ui.Options(title, options, selected, ControlWide, i => { changed(i); GameSettings.Save(); }, hint));

    private void Slide(string title, string hint, float min, float max, float step, float value, Func<float, string> format, Action<float> changed) =>
        _page.AddChild(Ui.Slider(title, min, max, step, value, ControlWide, format, v => { changed(v); GameSettings.Save(); }, hint));

    private void FillGame(bool online, Action again)
    {
        PageTitle(Words.Of("OYUN"));
        Pick(Words.Title, Words.Of("Menüdeki ve oyundaki bütün yazılar"), Words.Languages, (int)GameSettings.Language, i =>
        {
            if (GameSettings.Language == (Language)i) return;
            GameSettings.Language = (Language)i;
            LanguageChanged?.Invoke();
            Callable.From(() =>
            {
                again();
                ButtonNamed(Words.Languages[i])?.GrabFocus();
            }).CallDeferred();
        });
        Slide(Words.Of("GÖRÜŞ AÇISI"), Words.Of("Büyüdükçe çevreni daha geniş görürsün"), GameSettings.MinFov, GameSettings.MaxFov, 1f, GameSettings.Fov, v => $"{v:0}°", v => GameSettings.Fov = v);
        if (!online) Pick(Words.Of("BOT SEVİYESİ"), Words.Of("Tek başına oynarken karşındakilerin gücü"), Words.Each(Levels), (int)GameSettings.Difficulty, i => { GameSettings.Difficulty = (Difficulty)i; DifficultyChanged?.Invoke(); });
    }

    /// <summary>KARE SINIRI'ndaki EKRAN ekranın yenileme hızıdır. Mac'te çözünürlüğü TownLight ayarlar, netlik satırı yoktur.</summary>
    private void FillScreen()
    {
        PageTitle(Words.Of("GÖRÜNTÜ"));
        Pick(Words.Of("EKRAN"), Words.Of("Oyun bütün ekranı kaplar ya da pencerede durur"), [Words.Of("TAM EKRAN"), Words.Of("PENCERE")], GameSettings.Fullscreen ? 0 : 1, i => { GameSettings.Fullscreen = i == 0; GameSettings.ApplyWindow(); });
        Pick(Words.Of("KALİTE"), Words.Of("Oyun takılıyorsa düşür"), [Words.Of("DÜŞÜK"), Words.Of("ORTA"), Words.Of("YÜKSEK")], (int)GameSettings.Quality, i => TownLight.Quality = GameSettings.Quality = (Quality)i);
        if (RenderScale.Available) Pick(Words.Of("NETLİK"), Words.Of("Hızlı daha akıcı, tam daha keskin görünür"), [Words.Of("HIZLI"), Words.Of("DENGELİ"), Words.Of("TAM")], (int)GameSettings.Sharpness, i => { GameSettings.Sharpness = (Sharpness)i; RenderScale.Apply(); });
        Pick(Words.Of("KARE SINIRI"), Words.Of("Saniyede en çok kaç kare çizilsin"), [Words.Of("EKRAN"), "60", "120", "144", Words.Of("YOK")], (int)GameSettings.FrameLimit, i => GameSettings.FrameLimit = (FrameLimit)i);
        Pick(Words.Of("FPS GÖSTER"), Words.Of("Sağ üst köşede anlık hız yazar"), [Words.Of("KAPALI"), Words.Of("AÇIK")], GameSettings.ShowFps ? 1 : 0, i => GameSettings.ShowFps = i == 1);
    }

    private void FillSound()
    {
        PageTitle(Words.Of("SES"));
        Slide(Words.Of("SES DÜZEYİ"), Words.Of("Oyundaki bütün sesler ve müzik"), 0f, 1f, 0.01f, GameSettings.Volume, v => $"%{v * 100f:0}", v => GameSettings.Volume = v);
    }

    private void FillKeys()
    {
        PageTitle(Words.Of("FARE VE TUŞLAR"));
        Slide(Words.Of("FARE HASSASİYETİ"), Words.Of("Büyüdükçe fare görüşünü daha hızlı döndürür"), GameSettings.MinSensitivity, GameSettings.MaxSensitivity, 0.05f, GameSettings.Sensitivity, v => v.ToString("0.00"), v => GameSettings.Sensitivity = v);
        _page.AddChild(Ui.Gap(8f));
        HBoxContainer both = Ui.Row(28);
        _page.AddChild(both);
        (string Key, string What)[] keys =
        [
            ("W A S D", Words.Of("Hareket")), ("SHIFT", Words.Of("Sessiz ilerle")), (OS.HasFeature("macos") ? "OPTION" : "CTRL", Words.Of("Eğil")), ("C", Words.Of("Kay")), (Words.Of("BOŞLUK"), Words.Of("Zıpla")),
            (Words.Of("SOL TIK"), Words.Of("Ateş")), (Words.Of("SAĞ TIK"), Words.Of("Nişan")), (Skills.ReloadKey, Words.Of("Şarjör")), ("G", Words.Of("Bomba at")), (Skills.TakeKey, Words.Of("Yerden silah al")),
            .. Skills.On ? new[] { (Skills.OneKey, Words.Of("Birinci yetenek")), (Skills.TwoKey, Words.Of("İkinci yetenek")), (Skills.PowerKey, Words.Of("Güçlü yetenek")) } : [],
            ("1", Words.Of("Ana silah")), ("2", Words.Of("Tabanca")), ("3", Words.Of("Bıçak")), ("4", Words.Of("Bomba")), ("Q", Words.Of("Önceki silah")),
            ("B", Words.Of("Silah seç")), ("TAB", Words.Of("Skor tablosu")), ("M", Words.Of("Büyük harita")), (TeamSwitch.KeyName, Words.Of("Takım değiştir")), ("ESC", Words.Of("Menü")),
        ];
        int first = (keys.Length + 1) / 2;
        for (int half = 0; half < 2; half++)
        {
            VBoxContainer list = Ui.Column(keys.Length > 20 ? 1 : 8); // Yeteneklerle uzayan liste de sayfaya sığar.
            list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            both.AddChild(list);
            foreach ((string key, string what) in half == 0 ? keys[..first] : keys[first..])
            {
                HBoxContainer line = Ui.Row(12);
                line.CustomMinimumSize = new Vector2(0f, 38f);
                var place = new HBoxContainer { CustomMinimumSize = new Vector2(110f, 0f), Alignment = BoxContainer.AlignmentMode.End, MouseFilter = MouseFilterEnum.Ignore };
                PanelContainer cap = Ui.Cap(Ui.Text(key, 19, HudLook.Ink, HorizontalAlignment.Center, Ui.Bold));
                cap.CustomMinimumSize = new Vector2(38f, 0f);
                place.AddChild(cap);
                line.AddChild(place);
                line.AddChild(Ui.Text(what, 21));
                list.AddChild(line);
            }
        }
    }
}
