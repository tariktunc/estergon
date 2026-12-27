using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Ayarların CROSSHAIR bölümü: solda hazır seçenekler, oyundan görüntüler üstünde önizleme ve kod; sağda elle ayar. Her resim maçtakiyle aynı boydadır.</summary>
public partial class Menu
{
    private static readonly int[] Swatches = [0xFFFFFF, 0x00FF00, 0xFFFF00, 0x00FFFF, 0xFF5AD2, 0xFF8C1E, 0xFF0000];
    private const float CrosshairWide = 392f;

    /// <summary>Test: önizlemeler ve küçük kutular.</summary>
    public static readonly StringName CrosshairGroup = "nisangah_onizleme";

    private readonly List<CrosshairView> _previews = [];
    private CrosshairView _ownPicture = null!;
    private Button _ownTile = null!;
    private Label _crosshairStatus = null!;
    private VBoxContainer _crosshairRows = null!;

    private void FillCrosshair()
    {
        _previews.Clear();
        PageTitle(Words.Of("CROSSHAIR"), Words.Of("Değiştirdiğin her şey ELLE olarak saklanır"));
        HBoxContainer both = Ui.Row(20);
        both.SizeFlagsVertical = SizeFlags.ExpandFill;
        _page.AddChild(both);

        VBoxContainer left = Ui.Column(8);
        left.CustomMinimumSize = new Vector2(502f, 0f); // Beş eş kutu
        both.AddChild(left);
        left.AddChild(Tiles());
        foreach (string ground in new[] { "nisangah_aydinlik", "nisangah_golge" })
        {
            var picture = new RoundPicture { Texture = Ui.Art(ground), SizeFlagsVertical = SizeFlags.ExpandFill };
            var view = new CrosshairView();
            picture.AddChild(view);
            view.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            _previews.Add(view);
            left.AddChild(picture);
        }
        HBoxContainer code = Ui.Row(8);
        foreach (Button button in new[] { Ui.Button(Words.Of("KODU KOPYALA"), 21, CopyCrosshair), Ui.Button(Words.Of("KODU YAPIŞTIR"), 21, () => PasteCrosshair(DisplayServer.ClipboardGet())) })
        {
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            code.AddChild(button);
        }
        left.AddChild(code);
        left.AddChild(_crosshairStatus = Ui.Text("", 19, Palette.Muted, HorizontalAlignment.Center));
        SayCrosshair(Words.Of("Kodu gönder, arkadaşın aynısını kullansın"), Palette.Muted);

        _crosshairRows = Ui.Column(8);
        _crosshairRows.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        both.AddChild(_crosshairRows);
        FillCrosshairRows();
        ShowCrosshairLook();
    }

    // ---------------------------------------------------------------- Hazır seçenekler

    /// <summary>Küçük resimli ızgara; son kutu oyuncunun kendi yaptığıdır.</summary>
    private GridContainer Tiles()
    {
        IReadOnlyList<CrosshairPreset> presets = CrosshairSettings.Presets;
        string[] keys = [.. presets.Select(p => p.Key), CrosshairSettings.Own];
        HBoxContainer made = Ui.Choice([.. presets.Select(p => Words.Of(p.Name)), Words.Of("ELLE")], Array.IndexOf(keys, CrosshairSettings.Chosen), i =>
        {
            CrosshairSettings.Choose(keys[i]);
            GameSettings.Save();
            ShowCrosshairLook();
            FillCrosshairRows();
        });
        var grid = new GridContainer { Columns = 5 };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        foreach (Button tile in made.GetChildren().Cast<Button>())
        {
            made.RemoveChild(tile);
            tile.CustomMinimumSize = new Vector2(93f, 92f);
            tile.AddThemeFontSizeOverride("font_size", 15);
            foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed" })
            {
                StyleBox box = tile.GetThemeStylebox(state);
                box.ContentMarginLeft = box.ContentMarginRight = 2f;
                box.ContentMarginTop = 66f; // Yazı resmin altında.
                box.ContentMarginBottom = 4f;
            }
            int index = grid.GetChildCount();
            var picture = new CrosshairView { Ground = new Color("5a646c") };
            tile.AddChild(picture);
            picture.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
            (picture.OffsetLeft, picture.OffsetTop, picture.OffsetRight, picture.OffsetBottom) = (6f, 6f, -6f, 66f);
            grid.AddChild(tile);
            if (index < presets.Count) picture.Show(presets[index].Style);
            else (_ownTile, _ownPicture) = (tile, picture);
        }
        made.Free();
        return grid;
    }

    /// <summary>Önizlemeleri ve ELLE kutusunu seçili nişangâha göre yeniler.</summary>
    private void ShowCrosshairLook()
    {
        foreach (CrosshairView view in _previews) view.Show(CrosshairSettings.Current, pulse: true);
        _ownPicture.Show(CrosshairSettings.Custom);
        if (CrosshairSettings.Chosen == CrosshairSettings.Own) _ownTile.ButtonPressed = true;
    }

    private void EditCrosshair(Func<CrosshairStyle, CrosshairStyle> change)
    {
        CrosshairSettings.Edit(change(CrosshairSettings.Current));
        GameSettings.Save();
        ShowCrosshairLook();
    }

    // ---------------------------------------------------------------- Kod

    private void CopyCrosshair()
    {
        DisplayServer.ClipboardSet(CrosshairCode.Write(CrosshairSettings.Current));
        SayCrosshair(Words.Of("KOD KOPYALANDI"), Palette.Accent);
    }

    /// <summary>Kod tanınırsa ELLE olarak alınır; tanınmazsa hiçbir şey değişmez.</summary>
    public void PasteCrosshair(string text)
    {
        if (!CrosshairCode.TryRead(text, out CrosshairStyle style))
        {
            SayCrosshair(Words.Of("KOD TANINMADI"), new Color("ff8f7d"));
            return;
        }
        EditCrosshair(_ => style);
        FillCrosshairRows();
        SayCrosshair(Words.Of("KOD ALINDI"), Palette.Accent);
    }

    private void SayCrosshair(string text, Color color)
    {
        _crosshairStatus.Text = text;
        _crosshairStatus.AddThemeColorOverride("font_color", color);
    }

    // ---------------------------------------------------------------- Elle ayar

    private void FillCrosshairRows()
    {
        foreach (Node old in _crosshairRows.GetChildren())
        {
            _crosshairRows.RemoveChild(old);
            old.QueueFree();
        }
        CrosshairStyle now = CrosshairSettings.Current;
        void Choice(string title, string[] options, int selected, Func<CrosshairStyle, int, CrosshairStyle> change) =>
            _crosshairRows.AddChild(Ui.Options(title, options, selected, CrosshairWide, i => EditCrosshair(s => change(s, i))));
        void Measure(string title, (int Min, int Max) range, int value, Func<CrosshairStyle, int, CrosshairStyle> change, int step = 1, string unit = "") =>
            _crosshairRows.AddChild(Ui.Slider(title, range.Min, range.Max, step, value, CrosshairWide, v => $"{unit}{v:0}", v => EditCrosshair(s => change(s, Mathf.RoundToInt(v)))));
        string[] onOff = [Words.Of("KAPALI"), Words.Of("AÇIK")];

        Choice(Words.Of("STİL"), [Words.Of("SABİT"), Words.Of("HAREKETLE AÇILAN")], now.Moves ? 1 : 0, (s, i) => s with { Moves = i == 1 });
        Measure(Words.Of("UZUNLUK"), CrosshairLimits.Length, now.Length, (s, v) => s with { Length = v });
        Measure(Words.Of("KALINLIK"), CrosshairLimits.Thick, now.Thick, (s, v) => s with { Thick = v });
        Measure(Words.Of("BOŞLUK"), CrosshairLimits.Gap, now.Gap, (s, v) => s with { Gap = v });
        Choice(Words.Of("ORTA NOKTA"), onOff, now.Dot ? 1 : 0, (s, i) => s with { Dot = i == 1 });
        Choice(Words.Of("T BİÇİMİ"), onOff, now.Tee ? 1 : 0, (s, i) => s with { Tee = i == 1 });
        Choice(Words.Of("DIŞ ÇİZGİ"), [Words.Of("KAPALI"), "1", "2", "3"], now.Outline, (s, i) => s with { Outline = i });
        ColorRows(now.Rgb);
        Measure(Words.Of("GÖRÜNÜRLÜK"), CrosshairLimits.Alpha, now.Alpha, (s, v) => s with { Alpha = v }, 5, "%");
    }

    /// <summary>Hazır renkler ve altında aynı rengi karıştıran kırmızı, yeşil, mavi kaydırıcıları; ikisi birbirini izler.</summary>
    private void ColorRows(int rgb)
    {
        HBoxContainer spots = Ui.Row(6), mix = Ui.Row(14);
        var group = new ButtonGroup { AllowUnpress = true };
        Button[] buttons = [];
        HSlider[] sliders = [];
        buttons = Array.ConvertAll(Swatches, color =>
        {
            Button button = Ui.Button("", 20, () => Paint(color));
            (button.ToggleMode, button.ButtonGroup, button.SizeFlagsHorizontal) = (true, group, SizeFlags.ExpandFill);
            foreach (string state in new[] { "pressed", "hover_pressed" }) button.AddThemeStyleboxOverride(state, Ui.Box(Ui.Chosen, 14, Palette.Accent, 2));
            var spot = new Panel { MouseFilter = MouseFilterEnum.Ignore };
            spot.AddThemeStyleboxOverride("panel", Ui.Box(CrosshairStyle.ColorOf(color), 0, radius: Ui.Tiny));
            button.AddChild(spot);
            spot.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 8);
            spots.AddChild(button);
            return button;
        });
        sliders = Array.ConvertAll([(16, "ff5a4d"), (8, "5fd35f"), (0, "4d9bff")], ((int Shift, string Look) part) =>
        {
            HSlider slider = Ui.Track(0f, 255f, 1f, rgb >> part.Shift & 255, v => Paint(CrosshairSettings.Current.Rgb & ~(255 << part.Shift) | Mathf.RoundToInt(v) << part.Shift), new Color(part.Look));
            mix.AddChild(slider);
            return slider;
        });
        _crosshairRows.AddChild(Ui.Setting(Words.Of("RENK"), spots, CrosshairWide));
        _crosshairRows.AddChild(Ui.Setting(Words.Of("KENDİ RENGİN"), mix, CrosshairWide));
        Follow(rgb);

        void Paint(int color)
        {
            EditCrosshair(s => s with { Rgb = color });
            Follow(color);
        }
        void Follow(int color)
        {
            for (int i = 0; i < buttons.Length; i++) buttons[i].SetPressedNoSignal(Swatches[i] == color);
            for (int i = 0; i < sliders.Length; i++) sliders[i].SetValueNoSignal(color >> 16 - 8 * i & 255);
        }
    }
}

/// <summary>Maçtakiyle aynı çizimden, aynı boyda çıkan nişangâh.</summary>
public partial class CrosshairView : Control
{
    private const float PulseTime = 0.9f;
    private CrosshairStyle? _style;
    private float _pulse;

    /// <summary>Zemin; verilmezse arkasındaki resim görünür.</summary>
    public Color? Ground { get; init; }

    public override void _Ready()
    {
        AddToGroup(Menu.CrosshairGroup);
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
        SetProcess(_pulse > 0f);
    }

    /// <summary>pulse: hareketle açılan nişangâh nasıl açıldığını bir kez gösterir.</summary>
    public void Show(CrosshairStyle style, bool pulse = false)
    {
        if (style == _style) return;
        _style = style;
        if (pulse && style.Moves) SetProcess((_pulse = PulseTime) > 0f);
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        _pulse = Mathf.Max(0f, _pulse - (float)delta);
        if (_pulse == 0f) SetProcess(false);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (Ground is { } ground) Ui.Fill(this, new Rect2(Vector2.Zero, Size), ground, Ui.Tiny);
        if (_style is not null) Crosshair.Draw(this, Size * 0.5f, _style, 1f, Mathf.Sin(_pulse / PulseTime * Mathf.Pi) * CrosshairOpening.Most * 0.6f);
    }
}
