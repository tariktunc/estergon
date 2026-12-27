using System;
using Godot;

namespace Estergon;

public enum ButtonLook { Normal, Primary, Blue, Quiet }

/// <summary>
/// Arayüzün ortak dili, yıl 2045: koyu gri-mavi sakin yüzeyler, yumuşak köşe, bol boşluk, tek vurgu rengi (Palette.Accent).
/// Köşe parantezi, parıltı ve kalın çerçeve yoktur; renk yalnız seçili olanda, asıl düğmede ve takımlarda kullanılır.
/// </summary>
public static class Ui
{
    /// <summary>Köşe yarıçapları: pano, düğme ile satır, küçük parça.</summary>
    public const int Round = 18, Soft = 10, Tiny = 6;

    /// <summary>Bütün panoların zemini; saydamlığını kullanan yer seçer.</summary>
    public static readonly Color Surface = new("151c23");
    /// <summary>Panonun içindeki satır ve düğmelerin zemini.</summary>
    public static readonly Color Raised = new(1f, 1f, 1f, 0.07f);
    /// <summary>Seçili kartın, düğmenin ve oyuncunun kendi satırının zemini.</summary>
    public static readonly Color Chosen = Surface.Lerp(Palette.Accent, 0.24f) with { A = 0.94f };

    private static readonly StyleBoxFlat Brush = new(), Pen = new() { DrawCenter = false };
    private static FontFile? _medium, _semi, _bold;
    private static Theme? _theme;

    public static FontFile Medium => _medium ??= GD.Load<FontFile>("res://Varliklar/yazi/BarlowCondensed-Medium.ttf");
    public static FontFile Semi => _semi ??= GD.Load<FontFile>("res://Varliklar/yazi/BarlowCondensed-SemiBold.ttf");
    public static FontFile Bold => _bold ??= GD.Load<FontFile>("res://Varliklar/yazi/BarlowCondensed-Bold.ttf");

    public static Theme Theme
    {
        get
        {
            if (_theme is not null) return _theme;
            _theme = new Theme { DefaultFont = Semi, DefaultFontSize = 22 };
            _theme.SetStylebox("slider", "HSlider", Bar(new Color(1f, 1f, 1f, 0.14f)));
            _theme.SetStylebox("grabber_area", "HSlider", Bar(Palette.Accent));
            _theme.SetStylebox("grabber_area_highlight", "HSlider", Bar(Palette.Accent.Lightened(0.2f)));
            foreach (string name in new[] { "grabber", "grabber_highlight" }) _theme.SetIcon(name, "HSlider", Knob());
            return _theme;
        }
    }

    private static StyleBoxFlat Bar(Color color)
    {
        StyleBoxFlat bar = Box(color, 0);
        bar.ContentMarginTop = bar.ContentMarginBottom = 3f;
        return bar;
    }

    /// <summary>Kaydırıcının yuvarlak topuzu; bir kez boyanır.</summary>
    private static ImageTexture Knob()
    {
        const int size = 22;
        var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float far = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).Length();
            image.SetPixel(x, y, Palette.Text with { A = Mathf.Clamp(size * 0.5f - far, 0f, 1f) });
        }
        return ImageTexture.CreateFromImage(image);
    }

    public static Label Text(string text, int size, Color? color = null, HorizontalAlignment align = HorizontalAlignment.Left, Font? font = null)
    {
        var label = new Label { Text = text, HorizontalAlignment = align, VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontOverride("font", font ?? (size >= 30 ? Bold : Semi));
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color ?? Palette.Text);
        return label;
    }

    /// <summary>Görüntü üstünde okunaklı kalması için gölgeli yazı.</summary>
    public static Label Shadowed(Label label, int size = 2)
    {
        label.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.55f));
        label.AddThemeConstantOverride("shadow_offset_x", size);
        label.AddThemeConstantOverride("shadow_offset_y", size);
        label.AddThemeConstantOverride("shadow_outline_size", size * 2);
        return label;
    }

    /// <summary>Yumuşak köşeli düz kutu. İnce çubuklarda köşe kendiliğinden yarım daireye iner.</summary>
    public static StyleBoxFlat Box(Color color, int margin = 14, Color? border = null, int width = 1, int radius = Soft)
    {
        var box = new StyleBoxFlat
        {
            BgColor = color,
            ContentMarginLeft = margin, ContentMarginRight = margin, ContentMarginTop = margin * 0.55f, ContentMarginBottom = margin * 0.55f,
        };
        box.SetCornerRadiusAll(radius);
        if (border is { } line)
        {
            box.BorderColor = line;
            box.SetBorderWidthAll(width);
        }
        return box;
    }

    /// <summary>_Draw içinde yumuşak köşeli dolu alan. Tek fırça paylaşılır, her çizimde yeni nesne açılmaz.</summary>
    public static void Fill(CanvasItem on, Rect2 area, Color color, int radius = Soft)
    {
        Brush.BgColor = color;
        Brush.SetCornerRadiusAll(radius);
        on.DrawStyleBox(Brush, area);
    }

    /// <summary>_Draw içinde yumuşak köşeli çerçeve.</summary>
    public static void Edge(CanvasItem on, Rect2 area, Color color, int radius = Soft, int width = 2)
    {
        Pen.BorderColor = color;
        Pen.SetBorderWidthAll(width);
        Pen.SetCornerRadiusAll(radius);
        on.DrawStyleBox(Pen, area);
    }

    /// <summary>Takım işareti: mavi daire, kırmızı baklava. Rengi ayırt edemeyen de takımı biçiminden tanır.</summary>
    public static void Mark(CanvasItem on, Vector2 center, float radius, Team team, Color color)
    {
        if (team == Team.Blue)
        {
            on.DrawCircle(center, radius, color, antialiased: true);
            return;
        }
        on.DrawSetTransform(center, Mathf.Pi * 0.25f);
        Fill(on, new Rect2(Vector2.One * -radius * 0.95f, Vector2.One * radius * 1.9f), color, 2);
        on.DrawSetTransform(Vector2.Zero);
    }

    /// <summary>Kısa satır (oda listesi, sonuçlar): solunda küçük renkli nokta.</summary>
    public static PanelContainer Strip(Color dot, float alpha = 0.5f, int margin = 10)
    {
        StyleBoxFlat box = Box(Raised with { A = alpha * 0.14f }, margin);
        box.ContentMarginLeft = margin + 14f;
        box.ContentMarginTop = box.ContentMarginBottom = 2f;
        var panel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel", box);
        panel.Draw += () => panel.DrawCircle(new Vector2(margin + 3f, panel.Size.Y * 0.5f), 4f, dot, antialiased: true);
        return panel;
    }

    /// <summary>Tuş kapağı: "B", "TAB" gibi.</summary>
    public static PanelContainer Cap(Label key)
    {
        StyleBoxFlat box = Box(Palette.Text, 9, radius: Tiny);
        box.ContentMarginTop = box.ContentMarginBottom = 0f;
        var cap = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        cap.AddThemeStyleboxOverride("panel", box);
        cap.AddChild(key);
        return cap;
    }

    /// <summary>Yumuşak köşeli pano. Zemin rengi hep aynıdır, fill yalnız saydamlığı söyler; edge verilirse ince bir çerçeve onu öne çıkarır.</summary>
    public static PanelContainer Panel(int margin = 14, Color? fill = null, Color? edge = null)
    {
        StyleBoxFlat box = Box(Surface with { A = fill?.A ?? 0.8f }, margin, edge is { } line ? line with { A = 0.55f } : null, radius: Round);
        box.ContentMarginTop = box.ContentMarginBottom = margin * 0.65f;
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", box);
        return panel;
    }

    public static Button Button(string text, int size, Action pressed, ButtonLook look = ButtonLook.Normal)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(0f, size * 2.05f), MouseDefaultCursorShape = Control.CursorShape.PointingHand };
        button.AddThemeFontOverride("font", Bold);
        button.AddThemeFontSizeOverride("font_size", size);
        Style(button, look);
        button.Pressed += pressed;
        return button;
    }

    private static void Style(Button button, ButtonLook look)
    {
        // Asıl düğme vurgu rengiyle dolu, ötekiler zeminden biraz açık. Blue eski ekranlardan kalan addır, asıl düğmeyle aynıdır.
        bool main = look is ButtonLook.Primary or ButtonLook.Blue;
        Color fill = main ? Palette.Accent : look == ButtonLook.Quiet ? Colors.Transparent : Raised, ink = main ? new Color("1b1408") : look == ButtonLook.Quiet ? Palette.Muted : Palette.Text;
        button.AddThemeStyleboxOverride("normal", Box(fill));
        button.AddThemeStyleboxOverride("hover", Box(main ? fill.Lightened(0.18f) : new Color(1f, 1f, 1f, 0.15f)));
        button.AddThemeStyleboxOverride("pressed", Box(main ? fill.Darkened(0.15f) : new Color(1f, 1f, 1f, 0.22f)));
        button.AddThemeStyleboxOverride("focus", Box(Colors.Transparent, 14, main ? Palette.Text : Palette.Accent, 2));
        button.AddThemeStyleboxOverride("disabled", Box(new Color(1f, 1f, 1f, 0.03f)));
        foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
            button.AddThemeColorOverride(state, main || state == "font_color" ? ink : Palette.Text);
        button.AddThemeColorOverride("font_disabled_color", Palette.Muted.Darkened(0.35f));
    }

    /// <summary>Yan yana, yalnızca biri seçili olabilen düğmeler.</summary>
    public static HBoxContainer Choice(string[] options, int selected, Action<int> changed, bool enabled = true)
    {
        var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("separation", 5);
        var group = new ButtonGroup();
        for (int i = 0; i < options.Length; i++)
        {
            int index = i;
            var button = new Button
            {
                Text = options[i], ToggleMode = true, ButtonGroup = group, ButtonPressed = i == selected, Disabled = !enabled && i != selected,
                CustomMinimumSize = new Vector2(0f, 42f), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                MouseFilter = enabled ? Control.MouseFilterEnum.Stop : Control.MouseFilterEnum.Ignore,
                FocusMode = enabled ? Control.FocusModeEnum.All : Control.FocusModeEnum.None,
            };
            button.AddThemeFontSizeOverride("font_size", 21);
            Style(button, ButtonLook.Normal);
            StyleBoxFlat on = Box(Chosen, 14, Palette.Accent, 2);
            foreach (string state in new[] { "pressed", "hover_pressed" }) button.AddThemeStyleboxOverride(state, on);
            button.Pressed += () => changed(index);
            row.AddChild(button);
        }
        return row;
    }

    /// <summary>Ayar satırının en az yüksekliği.</summary>
    private const float SettingTall = 54f;

    /// <summary>Ayar satırı: solda ad ve varsa altında kısa açıklama, sağda hep aynı enle duran denetim (wide).</summary>
    public static PanelContainer Setting(string title, Control control, float wide, string hint = "")
    {
        var frame = new PanelContainer { CustomMinimumSize = new Vector2(0f, hint.Length > 0 ? SettingTall + 14f : SettingTall) };
        StyleBoxFlat box = Box(new Color(1f, 1f, 1f, 0.045f), 16);
        box.ContentMarginTop = box.ContentMarginBottom = 5f;
        frame.AddThemeStyleboxOverride("panel", box);
        HBoxContainer row = Row(16);
        frame.AddChild(row);
        VBoxContainer words = Column(0);
        words.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        words.Alignment = BoxContainer.AlignmentMode.Center;
        words.AddChild(Text(title, 21));
        if (hint.Length > 0) words.AddChild(Text(hint, 17, Palette.Muted));
        row.AddChild(words);
        control.CustomMinimumSize = new Vector2(wide, 42f);
        control.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        control.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(control);
        return frame;
    }

    /// <summary>Birkaç seçenekli ayar satırı.</summary>
    public static Control Options(string title, string[] options, int selected, float wide, Action<int> changed, string hint = "") =>
        Setting(title, Choice(options, selected, changed), wide, hint);

    /// <summary>Kaydırıcılı ayar satırı; değeri sağında yazar.</summary>
    public static Control Slider(string title, float min, float max, float step, float value, float wide, Func<float, string> format, Action<float> changed, string hint = "")
    {
        HBoxContainer row = Row(16);
        Label number = Text(format(value), 22, null, HorizontalAlignment.Right);
        number.CustomMinimumSize = new Vector2(54f, 0f);
        row.AddChild(Track(min, max, step, value, v =>
        {
            number.Text = format(v);
            changed(v);
        }));
        row.AddChild(number);
        return Setting(title, row, wide, hint);
    }

    /// <summary>Yazısız kaydırıcı. Renk verilirse dolu yanı o renktedir.</summary>
    public static HSlider Track(float min, float max, float step, float value, Action<float> changed, Color? color = null)
    {
        var slider = new HSlider
        {
            MinValue = min, MaxValue = max, Step = step, Value = value,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(0f, 26f),
        };
        if (color is { } fill) foreach (string part in new[] { "grabber_area", "grabber_area_highlight" }) slider.AddThemeStyleboxOverride(part, Bar(fill));
        slider.ValueChanged += v => changed((float)v);
        return slider;
    }

    public static LineEdit Input(string text, string hint, int size, int limit, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        var edit = new LineEdit { Text = text, PlaceholderText = hint, MaxLength = limit, Alignment = align, CustomMinimumSize = new Vector2(0f, size * 1.9f), SelectAllOnFocus = true, ContextMenuEnabled = true };
        edit.AddThemeFontOverride("font", Bold);
        edit.AddThemeFontSizeOverride("font_size", size);
        edit.AddThemeColorOverride("font_color", Palette.Text);
        edit.AddThemeColorOverride("font_placeholder_color", new Color(1f, 1f, 1f, 0.28f));
        edit.AddThemeColorOverride("caret_color", Palette.Accent);
        edit.AddThemeStyleboxOverride("normal", Box(new Color(0f, 0f, 0f, 0.28f), 16, new Color(1f, 1f, 1f, 0.12f)));
        edit.AddThemeStyleboxOverride("focus", Box(Colors.Transparent, 16, Palette.Accent, 2));
        return edit;
    }

    public static Control Gap(float height) => new() { CustomMinimumSize = new Vector2(0f, height), MouseFilter = Control.MouseFilterEnum.Ignore };

    public static Texture2D Art(string name) => GD.Load<Texture2D>($"res://Varliklar/ekran/{name}.webp");

    public static TextureRect Picture(string name) => new()
    {
        Texture = Art(name),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    public static VBoxContainer Column(int separation)
    {
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", separation);
        return column;
    }

    public static HBoxContainer Row(int separation)
    {
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", separation);
        return row;
    }
}
