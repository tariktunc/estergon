using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Ana silahı seçme ekranı: maçın her anında B ile açılır, ölünce kendiliğinden gelir ve üstünde öneriler olur.
/// Fareyle ya da ok ve Enter ile seçilir. Fareyi serbest bırakmak ve geri almak Main'in işidir (Toggled).
/// </summary>
public partial class GunPicker : PanelContainer
{
    private const float Wide = 168f, Tall = 84f; // Üç sütun, takım listesi ile can göstergesinin arasına sığar.

    private Button[] _cards = [];
    private readonly List<(Button Card, RifleIcon Icon, Label Reason)> _advice = [];
    private List<GunTip> _tips = [];
    private Control _advised = null!;
    private Label _note = null!;
    private Shown<bool> _now;

    /// <summary>Kartları gösterilen silahlar.</summary>
    public IReadOnlyList<WeaponSpec> Guns { get; init; } = Arsenal.Mains;
    public bool Open { get; private set; }
    public IReadOnlyList<GunTip> Tips => _tips;
    /// <summary>Bütün silahların kartları, Guns sırasıyla.</summary>
    public IReadOnlyList<Button> Cards => _cards;
    public event Action<bool>? Toggled;
    public event Action<WeaponKind>? Picked;

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Ui.Box(Ui.Surface with { A = 0.86f }, 16, radius: Ui.Round));
        SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
        GrowHorizontal = GrowDirection.Both;
        GrowVertical = GrowDirection.Begin;
        OffsetTop = OffsetBottom = -HudLook.Edge;
        Visible = false;

        VBoxContainer all = Ui.Column(5);
        AddChild(all);
        HBoxContainer title = Ui.Row(10);
        Label name = Ui.Text(Words.Of("SİLAH SEÇ"), 24, font: Ui.Bold);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.AddChild(name);
        title.AddChild(_note = Ui.Text(Words.Of("YENİDEN DOĞUNCA"), 20, Palette.Muted));
        all.AddChild(title);

        VBoxContainer advised = Ui.Column(5);
        _advised = advised;
        advised.AddChild(Ui.Text(Words.Of("ÖNERİLEN"), 18, Palette.Accent, font: Ui.Semi));
        HBoxContainer first = Ui.Row(5);
        advised.AddChild(first);
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            Button card = Take(Ui.Choice([""], -1, _ => Choose(_tips[index].Kind)))[0];
            card.ToggleMode = false;
            card.ButtonGroup = null;
            first.AddChild(card);
            (RifleIcon icon, Label reason) = Fill(card, WeaponKind.Carbine, "", Palette.Accent);
            _advice.Add((card, icon, reason));
        }
        all.AddChild(advised);

        // Üçten çok silah iki satıra bölünür.
        var grid = new GridContainer { Columns = Guns.Count <= 3 ? Guns.Count : Mathf.Max(3, (Guns.Count + 1) / 2) };
        grid.AddThemeConstantOverride("h_separation", 5);
        grid.AddThemeConstantOverride("v_separation", 5);
        all.AddChild(grid);
        _cards = Take(Ui.Choice([.. Guns.Select(w => w.Name)], Index, i => Choose(Guns[i].Kind)));
        for (int i = 0; i < _cards.Length; i++)
        {
            grid.AddChild(_cards[i]);
            Fill(_cards[i], Guns[i].Kind, Words.Of(Guns[i].Hint), Palette.Muted);
        }
        Advise([]);
    }

    private int Index => Mathf.Max(0, Guns.ToList().FindIndex(w => w.Kind == GameSettings.Weapon));

    /// <summary>Hazır satırın düğmelerini alır; satırın kendisi kullanılmaz.</summary>
    private static Button[] Take(HBoxContainer row)
    {
        Button[] buttons = [.. row.GetChildren().OfType<Button>()];
        foreach (Button button in buttons) row.RemoveChild(button);
        row.Free();
        return buttons;
    }

    /// <summary>Kartın içi: üstte siluet, ortada ad, altta kısa yazı.</summary>
    private static (RifleIcon Icon, Label Line) Fill(Button card, WeaponKind kind, string text, Color color)
    {
        card.CustomMinimumSize = new Vector2(Wide, Tall);
        card.FocusNext = card.FocusPrevious = "."; // Tab skor tablosunundur.
        foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed" })
        {
            StyleBox box = card.GetThemeStylebox(state);
            (box.ContentMarginTop, box.ContentMarginBottom) = (34f, 22f);
        }
        var icon = new RifleIcon(kind, 104f, tall: 28f);
        card.AddChild(icon);
        icon.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop);
        (icon.OffsetTop, icon.OffsetBottom) = (7f, 35f);
        Label line = Ui.Text(text, 16, color, HorizontalAlignment.Center);
        card.AddChild(line);
        line.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        (line.OffsetTop, line.OffsetBottom) = (-27f, -5f);
        return (icon, line);
    }

    private void Choose(WeaponKind kind)
    {
        Picked?.Invoke(kind);
        Mark();
    }

    /// <summary>Seçili silahın kartı işaretlenir (öneriden seçilmiş de olabilir).</summary>
    private void Mark()
    {
        for (int i = 0; i < _cards.Length; i++) _cards[i].SetPressedNoSignal(i == Index);
    }

    /// <summary>Üstteki öneriler; boşsa satır görünmez.</summary>
    public void Advise(List<GunTip> tips)
    {
        _tips = tips;
        _advised.Visible = tips.Count > 0;
        for (int i = 0; i < _advice.Count; i++)
        {
            (Button card, RifleIcon icon, Label reason) = _advice[i];
            card.Visible = i < tips.Count;
            if (!card.Visible) continue;
            (card.Text, icon.Kind, reason.Text) = (Arsenal.Of(tips[i].Kind).Name, tips[i].Kind, tips[i].Reason);
        }
    }

    public void Toggle(bool open)
    {
        if (open == Open) return;
        Open = open;
        Mark();
        Toggled?.Invoke(open);
    }

    /// <summary>now: seçilen silah hemen ele gelir; yoksa sonraki doğuşta.</summary>
    public void Display(bool show, bool now)
    {
        Visible = Open && show;
        if (_now.Changed(now)) _note.Text = Words.Of(now ? "HEMEN ELİNDE" : "YENİDEN DOĞUNCA");
        // Duraklatma menüsü açıkken odak onundur.
        if (Visible && GetViewport().GuiGetFocusOwner() is null) _cards[Index].GrabFocus();
    }
}
