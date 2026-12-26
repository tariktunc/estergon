using System;
using Godot;

namespace KasabaCephesi;

public enum ButtonLook { Normal, Primary, Blue, Quiet }

/// <summary>Arayüzün ortak dili: dar kalın yazı, yarı saydam koyu paneller, ince köşe parantezleri, turuncu vurgu.</summary>
public static class Ui
{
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
            _theme.SetStylebox("slider", "HSlider", Bar(new Color(1f, 1f, 1f, 0.16f)));
            _theme.SetStylebox("grabber_area", "HSlider", Bar(Palette.Accent));
            _theme.SetStylebox("grabber_area_highlight", "HSlider", Bar(Palette.Accent.Lightened(0.2f)));
            foreach (string name in new[] { "grabber", "grabber_highlight" }) _theme.SetIcon(name, "HSlider", Knob());
            return _theme;
        }
    }

    private static StyleBoxFlat Bar(Color color) => new() { BgColor = color, ContentMarginTop = 2.5f, ContentMarginBottom = 2.5f };

    private static ImageTexture Knob()
    {
        var image = Image.CreateEmpty(10, 26, false, Image.Format.Rgba8);
        image.FillRect(new Rect2I(1, 1, 8, 24), Palette.Text);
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
        label.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.75f));
        label.AddThemeConstantOverride("shadow_offset_x", size);
        label.AddThemeConstantOverride("shadow_offset_y", size);
        label.AddThemeConstantOverride("shadow_outline_size", size * 2);
        return label;
    }

    public static StyleBoxFlat Box(Color color, int margin = 14, Color? border = null, int width = 1)
    {
        var box = new StyleBoxFlat
        {
            BgColor = color,
            ContentMarginLeft = margin, ContentMarginRight = margin, ContentMarginTop = margin * 0.55f, ContentMarginBottom = margin * 0.55f,
        };
        if (border is { } line)
        {
            box.BorderColor = line;
            box.SetBorderWidthAll(width);
        }
        return box;
    }

    /// <summary>Yalnız sol kenarı renkli satır kutusu (olay satırları, takım listesi).</summary>
    public static PanelContainer Strip(Color edge, float alpha = 0.5f, int margin = 10)
    {
        StyleBoxFlat box = Box(new Color(0.02f, 0.03f, 0.04f, alpha), margin);
        box.BorderColor = edge;
        box.BorderWidthLeft = 3;
        box.ContentMarginTop = box.ContentMarginBottom = 2f;
        var panel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel", box);
        return panel;
    }

    /// <summary>Köşe parantezli yarı saydam panel.</summary>
    public static PanelContainer Panel(int margin = 14, Color? fill = null, Color? corner = null)
    {
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", Box(fill ?? Palette.Panel, margin, Palette.Line));
        panel.Draw += () => Corners(panel, corner ?? Palette.Text, 16f);
        return panel;
    }

    public static void Corners(Control on, Color color, float length, float width = 2f, float inset = 0f)
    {
        Vector2 s = on.Size;
        foreach (float x in new[] { 0f, 1f })
        foreach (float y in new[] { 0f, 1f })
        {
            var p = new Vector2(Mathf.Lerp(inset, s.X - inset, x), Mathf.Lerp(inset, s.Y - inset, y));
            float dx = x < 0.5f ? length : -length, dy = y < 0.5f ? length : -length;
            on.DrawLine(p, p + new Vector2(dx, 0f), color, width);
            on.DrawLine(p, p + new Vector2(0f, dy), color, width);
        }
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
        (Color fill, Color border, Color ink) = look switch
        {
            ButtonLook.Primary => (Palette.Accent, Palette.Accent.Lightened(0.35f), new Color("1b1106")),
            ButtonLook.Blue => (new Color("1d5f9e"), new Color("6cc4ff"), Palette.Text),
            ButtonLook.Quiet => (new Color(0f, 0f, 0f, 0f), new Color(1f, 1f, 1f, 0f), Palette.Muted),
            _ => (new Color(0.06f, 0.075f, 0.09f, 0.82f), new Color(1f, 1f, 1f, 0.24f), Palette.Text),
        };
        bool plain = look is ButtonLook.Normal or ButtonLook.Quiet;
        StyleBoxFlat normal = Box(fill, 14, border), hover = Box(plain ? new Color(0.20f, 0.12f, 0.05f, 0.88f) : fill.Lightened(0.14f), 14, plain ? Palette.Accent : Colors.White, plain ? 1 : 2);
        if (!plain)
        {
            normal.ShadowColor = hover.ShadowColor = fill with { A = 0.35f };
            normal.ShadowSize = 8;
            hover.ShadowSize = 14;
        }
        button.AddThemeStyleboxOverride("normal", normal);
        button.AddThemeStyleboxOverride("hover", hover);
        button.AddThemeStyleboxOverride("pressed", Box(fill.Darkened(0.2f), 14, Palette.Accent, 2));
        button.AddThemeStyleboxOverride("focus", Box(Colors.Transparent, 14, plain ? Palette.Accent : Colors.White, 2));
        button.AddThemeStyleboxOverride("disabled", Box(new Color(0.06f, 0.07f, 0.08f, 0.6f), 14, new Color(1f, 1f, 1f, 0.1f)));
        foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
            button.AddThemeColorOverride(state, plain && state != "font_color" ? Palette.Text : ink);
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
            StyleBoxFlat on = Box(new Color(0.42f, 0.22f, 0.05f, 0.92f), 14, Palette.Accent, 2);
            on.ShadowColor = Palette.Accent with { A = 0.3f };
            on.ShadowSize = 7;
            foreach (string state in new[] { "pressed", "hover_pressed" }) button.AddThemeStyleboxOverride(state, on);
            button.Pressed += () => changed(index);
            row.AddChild(button);
        }
        return row;
    }

    /// <summary>Kaydırıcıyla aynı görünüşte, birkaç seçenekli ayar satırı.</summary>
    public static Control Options(string title, string[] options, int selected, Action<int> changed)
    {
        var frame = new PanelContainer();
        frame.AddThemeStyleboxOverride("panel", Box(new Color(0.04f, 0.05f, 0.06f, 0.6f), 16, new Color(1f, 1f, 1f, 0.12f)));
        HBoxContainer row = Row(16);
        Label name = Text(title, 21);
        name.CustomMinimumSize = new Vector2(190f, 0f);
        row.AddChild(name);
        row.AddChild(Choice(options, selected, changed));
        frame.AddChild(row);
        return frame;
    }

    public static Control Slider(string title, float min, float max, float step, float value, Func<float, string> format, Action<float> changed)
    {
        var frame = new PanelContainer();
        frame.AddThemeStyleboxOverride("panel", Box(new Color(0.04f, 0.05f, 0.06f, 0.6f), 16, new Color(1f, 1f, 1f, 0.12f)));
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 40f) };
        row.AddThemeConstantOverride("separation", 16);
        frame.AddChild(row);
        Label name = Text(title, 21);
        name.CustomMinimumSize = new Vector2(190f, 0f);
        Label number = Text(format(value), 22, Palette.Accent, HorizontalAlignment.Right);
        number.CustomMinimumSize = new Vector2(62f, 0f);
        var slider = new HSlider
        {
            MinValue = min, MaxValue = max, Step = step, Value = value,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            CustomMinimumSize = new Vector2(200f, 26f),
        };
        slider.ValueChanged += v =>
        {
            number.Text = format((float)v);
            changed((float)v);
        };
        row.AddChild(name);
        row.AddChild(slider);
        row.AddChild(number);
        return frame;
    }

    public static LineEdit Input(string text, string hint, int size, int limit, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        var edit = new LineEdit { Text = text, PlaceholderText = hint, MaxLength = limit, Alignment = align, CustomMinimumSize = new Vector2(0f, size * 1.9f), SelectAllOnFocus = true, ContextMenuEnabled = true };
        edit.AddThemeFontOverride("font", Bold);
        edit.AddThemeFontSizeOverride("font_size", size);
        edit.AddThemeColorOverride("font_color", Palette.Text);
        edit.AddThemeColorOverride("font_placeholder_color", new Color(1f, 1f, 1f, 0.28f));
        edit.AddThemeColorOverride("caret_color", Palette.Accent);
        edit.AddThemeStyleboxOverride("normal", Box(new Color(0.02f, 0.025f, 0.03f, 0.85f), 16, new Color(1f, 1f, 1f, 0.28f)));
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
