using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Nişangâh ekranı: solda hazır seçenekler, ortada önizleme ve kod, sağda elle ayar.</summary>
public partial class Menu
{
    private static readonly int[] Swatches = [0xFFFFFF, 0x00FF00, 0xB4FF00, 0xFFFF00, 0x00FFFF, 0xFF5AD2, 0xFF0000];
    /// <summary>Önizleme zeminleri: açık duvar, koyu gölge, gökyüzü.</summary>
    public static readonly Color[] CrosshairGrounds = [new("d8ccb4"), new("23262a"), new("8db7dc")];
    private static readonly Color Dim = new(1f, 1f, 1f, 0.4f);

    private int _crosshairTab;
    private readonly List<CrosshairView> _previews = [];
    private CrosshairView _ownPicture = null!;
    private Button _ownTile = null!;
    private Label _crosshairName = null!, _crosshairStatus = null!;
    private VBoxContainer _crosshairRows = null!;

    /// <summary>Ayarların içindeki düğme; ana menüden de duraklatmadan da aynı ekran açılır, GERİ geldiği yere döner.</summary>
    private Button CrosshairButton(Action back) => Ui.Button(Words.Of("NİŞANGÂH"), 21, () => ShowCrosshair(back));

    /// <summary>Duraklatma menüsü ekranı boydan boya doldurur; düğme DEVAM ET'in yanına konur.</summary>
    private HBoxContainer BesideCrosshair(Button resume, Action back)
    {
        HBoxContainer row = Ui.Row(10);
        resume.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(resume);
        Button button = CrosshairButton(back);
        button.CustomMinimumSize = new Vector2(170f, 0f);
        row.AddChild(button);
        return row;
    }

    private void ShowCrosshair(Action back)
    {
        bool fromMain = back == ShowSettings;
        Control root = Open(fromMain ? "ayarlar" : null, fromMain ? 0.35f : 0.55f);
        void Return()
        {
            back();
            ButtonNamed(Words.Of("NİŞANGÂH"))?.GrabFocus();
        }
        _back = Return;
        _previews.Clear();

        HBoxContainer body = Ui.Row(16);
        body.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        body.GrowHorizontal = GrowDirection.Both;
        body.GrowVertical = GrowDirection.Both;
        root.AddChild(body);
        var fill = new Color(0.03f, 0.04f, 0.05f, 0.9f);

        PanelContainer left = Ui.Panel(20, fill);
        body.AddChild(left);
        VBoxContainer ready = Ui.Column(10);
        left.AddChild(ready);
        ready.AddChild(Ui.Text(Words.Of("NİŞANGÂH"), 46));
        ready.AddChild(Ui.Text(Words.Of("HAZIR SEÇENEKLER"), 21, Palette.Muted));
        ready.AddChild(Tiles());

        PanelContainer center = Ui.Panel(20, fill);
        body.AddChild(center);
        VBoxContainer look = Ui.Column(8);
        look.CustomMinimumSize = new Vector2(360f, 0f);
        center.AddChild(look);
        look.AddChild(_crosshairName = Ui.Text("", 30, null, HorizontalAlignment.Center));
        HBoxContainer titles = Ui.Row(0);
        foreach ((string title, float width) in new[] { (Words.Of("YAKINDAN"), 236f), (Words.Of("GERÇEK BOY"), 124f) })
        {
            Label label = Ui.Text(title, 17, Palette.Muted, HorizontalAlignment.Center);
            label.CustomMinimumSize = new Vector2(width, 0f);
            titles.AddChild(label);
        }
        look.AddChild(titles);
        foreach (Color ground in CrosshairGrounds)
        {
            HBoxContainer strip = Ui.Row(8);
            foreach ((int zoom, float width) in new[] { (4, 232f), (1, 120f) })
            {
                var view = new CrosshairView { Ground = ground, Zoom = zoom, CustomMinimumSize = new Vector2(width, 186f) };
                _previews.Add(view);
                strip.AddChild(view);
            }
            look.AddChild(strip);
        }
        look.AddChild(Ui.Gap(2f));
        HBoxContainer code = Ui.Row(8);
        foreach (Button button in new[] { Ui.Button(Words.Of("KODU KOPYALA"), 21, CopyCrosshair), Ui.Button(Words.Of("KODU YAPIŞTIR"), 21, () => PasteCrosshair(DisplayServer.ClipboardGet())) })
        {
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            code.AddChild(button);
        }
        look.AddChild(code);
        look.AddChild(_crosshairStatus = Ui.Text("", 20, Palette.Accent, HorizontalAlignment.Center));
        Button leave = Ui.Button(Words.Of("GERİ"), 24, Return);
        look.AddChild(leave);

        PanelContainer right = Ui.Panel(20, fill);
        body.AddChild(right);
        VBoxContainer hand = Ui.Column(8);
        hand.CustomMinimumSize = new Vector2(530f, 720f);
        right.AddChild(hand);
        hand.AddChild(Ui.Text(Words.Of("ELLE AYAR"), 30));
        hand.AddChild(Ui.Text(Words.Of("Bir değeri değiştirirsen ELLE olarak saklanır."), 19, Palette.Muted));
        hand.AddChild(Ui.Choice([Words.Of("RENK"), Words.Of("ORTA"), Words.Of("KOLLAR"), Words.Of("DIŞ KOLLAR")], _crosshairTab, i => { _crosshairTab = i; FillCrosshairRows(); }));
        _crosshairRows = Ui.Column(6);
        hand.AddChild(_crosshairRows);
        FillCrosshairRows();
        ShowCrosshairLook();
        leave.GrabFocus();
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
            _crosshairStatus.Text = "";
            ShowCrosshairLook();
            FillCrosshairRows();
        });
        var grid = new GridContainer { Columns = 4 };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        foreach (Button tile in made.GetChildren().Cast<Button>())
        {
            made.RemoveChild(tile);
            tile.CustomMinimumSize = new Vector2(112f, 133f);
            tile.AddThemeFontSizeOverride("font_size", 16);
            foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed" })
            {
                StyleBox box = tile.GetThemeStylebox(state);
                box.ContentMarginLeft = box.ContentMarginRight = 3f;
                box.ContentMarginTop = 101f; // Yazı resmin altında.
            }
            int index = grid.GetChildCount();
            var picture = new CrosshairView { Ground = new Color("5a646c"), Zoom = 2 };
            tile.AddChild(picture);
            picture.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
            (picture.OffsetLeft, picture.OffsetTop, picture.OffsetRight, picture.OffsetBottom) = (6f, 6f, -6f, 103f);
            grid.AddChild(tile);
            if (index < presets.Count) picture.Show(presets[index].Style);
            else (_ownTile, _ownPicture) = (tile, picture);
        }
        made.Free();
        return grid;
    }

    /// <summary>Önizlemeleri, adı ve ELLE kutusunu seçili nişangâha göre yeniler.</summary>
    private void ShowCrosshairLook()
    {
        foreach (CrosshairView view in _previews) view.Show(CrosshairSettings.Current);
        _ownPicture.Show(CrosshairSettings.Custom);
        CrosshairPreset? preset = CrosshairSettings.Presets.FirstOrDefault(p => p.Key == CrosshairSettings.Chosen);
        _crosshairName.Text = Words.Of(preset?.Name ?? "ELLE");
        if (preset is null) _ownTile.ButtonPressed = true;
    }

    private void EditCrosshair(Func<CrosshairStyle, CrosshairStyle> change)
    {
        CrosshairSettings.Edit(change(CrosshairSettings.Current));
        GameSettings.Save();
        _crosshairStatus.Text = "";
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
        switch (_crosshairTab)
        {
            case 0: ColorRows(now); break;
            case 1: MiddleRows(now); break;
            case 2: ArmRows(now.Inner, s => s.Inner, (s, arms) => s with { Inner = arms }, now.Tee); break;
            default: ArmRows(now.Outer, s => s.Outer, (s, arms) => s with { Outer = arms }, null); break;
        }
    }

    private Control Measure(string title, (int Min, int Max) range, int value, Func<CrosshairStyle, int, CrosshairStyle> change, bool percent = false)
    {
        Control row = Ui.Slider(title, range.Min, range.Max, percent ? 5f : 1f, value, v => percent ? $"%{v:0}" : $"{v:0}", v => EditCrosshair(s => change(s, Mathf.RoundToInt(v))));
        _crosshairRows.AddChild(row);
        return row;
    }

    /// <summary>Aç/kapa satırı; kapalıyken ona bağlı satırlar soluk görünür.</summary>
    private void Switch(string title, bool on, Func<CrosshairStyle, bool, CrosshairStyle> change, Func<Control[]>? depends = null, string off = "KAPALI", string yes = "AÇIK")
    {
        Control[] rows = [];
        _crosshairRows.AddChild(Ui.Options(title, [Words.Of(off), Words.Of(yes)], on ? 1 : 0, i =>
        {
            EditCrosshair(s => change(s, i == 1));
            foreach (Control row in rows) row.Modulate = i == 1 ? Colors.White : Dim;
        }));
        rows = depends?.Invoke() ?? [];
        foreach (Control row in rows) row.Modulate = on ? Colors.White : Dim;
    }

    private void ColorRows(CrosshairStyle now)
    {
        HBoxContainer row = Ui.Row(6);
        _crosshairRows.AddChild(row);
        var group = new ButtonGroup();
        VBoxContainer mix = Ui.Column(6);
        int chosen = Array.IndexOf(Swatches, now.Rgb);
        static Panel Swatch(Color color)
        {
            var spot = new Panel { MouseFilter = MouseFilterEnum.Ignore };
            spot.AddThemeStyleboxOverride("panel", Ui.Box(color, 0, radius: Ui.Tiny));
            return spot;
        }
        void Add(Control swatch, Button button, bool on)
        {
            (button.ToggleMode, button.ButtonGroup, button.ButtonPressed) = (true, group, on);
            foreach (string state in new[] { "pressed", "hover_pressed" }) button.AddThemeStyleboxOverride(state, Ui.Box(Ui.Chosen, 14, Palette.Accent, 2));
            if (swatch != button)
            {
                button.AddChild(swatch);
                swatch.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 7);
            }
            row.AddChild(button);
        }
        for (int i = 0; i < Swatches.Length; i++)
        {
            int rgb = Swatches[i];
            Button button = Ui.Button("", 21, () =>
            {
                mix.Visible = false;
                EditCrosshair(s => s with { Rgb = rgb });
            });
            button.CustomMinimumSize = new Vector2(48f, 46f);
            Add(Swatch(CrosshairStyle.ColorOf(rgb)), button, i == chosen);
        }
        void Mix()
        {
            foreach (Node old in mix.GetChildren())
            {
                mix.RemoveChild(old);
                old.QueueFree();
            }
            foreach ((string title, int shift) in new[] { (Words.Of("KIRMIZI"), 16), (Words.Of("YEŞİL"), 8), (Words.Of("MAVİ"), 0) })
                mix.AddChild(Ui.Slider(title, 0f, 255f, 1f, CrosshairSettings.Current.Rgb >> shift & 255, v => $"{v:0}", v => EditCrosshair(s => s with { Rgb = s.Rgb & ~(255 << shift) | Mathf.RoundToInt(v) << shift })));
            mix.Visible = true;
        }
        Button own = Ui.Button(Words.Of("KENDİ RENGİM"), 19, Mix);
        own.CustomMinimumSize = new Vector2(0f, 46f);
        own.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Add(own, own, chosen < 0);

        _crosshairRows.AddChild(mix);
        mix.Visible = false;
        if (chosen < 0) Mix();

        Measure(Words.Of("GÖRÜNÜRLÜK"), CrosshairLimits.Whole, now.Alpha, (s, v) => s with { Alpha = v }, percent: true);
        Switch(Words.Of("DIŞ ÇİZGİ"), now.Outline, (s, on) => s with { Outline = on }, () =>
        [
            Measure(Words.Of("ÇİZGİ KALINLIĞI"), CrosshairLimits.Outline, now.OutlineThick, (s, v) => s with { OutlineThick = v }),
            Measure(Words.Of("ÇİZGİ GÖRÜNÜRLÜĞÜ"), CrosshairLimits.Part, now.OutlineAlpha, (s, v) => s with { OutlineAlpha = v }, percent: true),
        ]);
    }

    private void MiddleRows(CrosshairStyle now)
    {
        Switch(Words.Of("ORTA NOKTA"), now.Dot, (s, on) => s with { Dot = on }, () =>
        [
            Measure(Words.Of("NOKTA BOYU"), CrosshairLimits.Dot, now.DotSize, (s, v) => s with { DotSize = v }),
            Shape(),
            Measure(Words.Of("NOKTA GÖRÜNÜRLÜĞÜ"), CrosshairLimits.Part, now.DotAlpha, (s, v) => s with { DotAlpha = v }, percent: true),
        ]);
        _crosshairRows.AddChild(Ui.Gap(6f));
        Switch(Words.Of("ÇEMBER"), now.Ring, (s, on) => s with { Ring = on }, () =>
        [
            Measure(Words.Of("YARIÇAP"), CrosshairLimits.Radius, now.RingRadius, (s, v) => s with { RingRadius = v }),
            Measure(Words.Of("KALINLIK"), CrosshairLimits.RingThick, now.RingThick, (s, v) => s with { RingThick = v }),
        ]);

        Control Shape()
        {
            Switch(Words.Of("NOKTA BİÇİMİ"), now.DotRound, (s, on) => s with { DotRound = on }, null, "KARE", "YUVARLAK");
            return _crosshairRows.GetChild<Control>(-1);
        }
    }

    /// <summary>İç ve dış kolların satırları aynıdır; T biçimi yalnız iç kolların sayfasında durur ama ikisine de işler.</summary>
    private void ArmRows(CrosshairArms now, Func<CrosshairStyle, CrosshairArms> of, Func<CrosshairStyle, CrosshairArms, CrosshairStyle> put, bool? tee)
    {
        Control Part(string title, (int Min, int Max) range, int value, Func<CrosshairArms, int, CrosshairArms> change, bool percent = false) =>
            Measure(title, range, value, (s, v) => put(s, change(of(s), v)), percent);
        Control Toggle(string title, bool on, Func<CrosshairStyle, bool, CrosshairStyle> change)
        {
            Switch(title, on, change);
            return _crosshairRows.GetChild<Control>(-1);
        }
        void Pulse(bool on)
        {
            if (on) foreach (CrosshairView view in _previews) view.Pulse();
        }
        Switch(tee is null ? Words.Of("DIŞ KOLLAR") : Words.Of("KOLLAR"), now.On, (s, on) => put(s, of(s) with { On = on }), () =>
        [
            Part(Words.Of("YATAY UZUNLUK"), CrosshairLimits.Length, now.Across, (a, v) => a with { Across = v }),
            Part(Words.Of("DİKEY UZUNLUK"), CrosshairLimits.Length, now.Down, (a, v) => a with { Down = v }),
            Part(Words.Of("KALINLIK"), CrosshairLimits.Thick, now.Thick, (a, v) => a with { Thick = v }),
            Part(Words.Of("ORTA BOŞLUK"), CrosshairLimits.Gap, now.Gap, (a, v) => a with { Gap = v }),
            Part(Words.Of("KOL GÖRÜNÜRLÜĞÜ"), CrosshairLimits.Part, now.Alpha, (a, v) => a with { Alpha = v }, percent: true),
            Toggle(Words.Of("HAREKETTE AÇILSIN"), now.Moves, (s, on) => { Pulse(on); return put(s, of(s) with { Moves = on }); }),
            Toggle(Words.Of("ATEŞTE AÇILSIN"), now.Fires, (s, on) => { Pulse(on); return put(s, of(s) with { Fires = on }); }),
            .. tee is { } without ? new[] { Toggle(Words.Of("T BİÇİMİ"), without, (s, on) => s with { Tee = on }) } : [],
        ]);
    }
}

/// <summary>Düz zemin üstünde maçtakiyle aynı çizimden çıkan nişangâh.</summary>
public partial class CrosshairView : Control
{
    private const float PulseTime = 0.9f;
    private CrosshairStyle? _style;
    private float _pulse;

    /// <summary>Ekranda duran daire ve çember resimleri.</summary>
    public List<ImageTexture> Pictures { get; } = [];

    public Color Ground { get; init; }
    /// <summary>En çok kaç kat büyütülür; sığmayan nişangâh daha az büyür.</summary>
    public int Zoom { get; init; } = 1;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
        TextureFilter = TextureFilterEnum.Nearest; // Büyütünce noktalar bulanmasın.
        SetProcess(false);
    }

    public void Show(CrosshairStyle style)
    {
        if (style == _style) return;
        _style = style;
        QueueRedraw();
    }

    /// <summary>Kolların nasıl açıldığını bir kez gösterir.</summary>
    public void Pulse()
    {
        _pulse = PulseTime;
        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        _pulse = Mathf.Max(0f, _pulse - (float)delta);
        if (_pulse == 0f) SetProcess(false);
        QueueRedraw();
    }

    public override void _Draw()
    {
        Ui.Fill(this, new Rect2(Vector2.Zero, Size), Ground, Ui.Tiny);
        if (_style is null) return;
        float unit = Crosshair.UnitOf(GetViewport()), room = Mathf.Min(Size.X, Size.Y) * 0.5f * GetViewport().GetFinalTransform().Scale.Y - 3f;
        int zoom = Mathf.Clamp(Mathf.FloorToInt(room / Mathf.Max(1, Crosshair.Reach(_style, unit))), 1, Zoom);
        float open = _pulse > 0f ? Mathf.Sin(_pulse / PulseTime * Mathf.Pi) * CrosshairOpening.Most * 0.7f : 0f;
        Crosshair.Draw(this, Pictures, Size * 0.5f, _style, 1f, open, open, zoom);
    }
}
