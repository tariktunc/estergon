using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Silah seçme ekranı: maçın her anında B ile açılır, ölünce kendiliğinden gelir ve sağında öneriler olur.
/// Solda türler, yanında yalnız seçili türün kartları durur (silah azken ana silahlar tek türdür); üstüne gelinenin kısa açıklaması başlığın yanında yazar.
/// Kartların altındaki desenler, açık türün yuvasındaki silaha (ana silah ya da tabanca) giydirilir.
/// Fareyle ya da ok ve Enter ile seçilir. Fareyi serbest bırakmak ve geri almak Main'in işidir (Toggled).
/// </summary>
public partial class GunPicker : PanelContainer
{
    private const int Columns = 5, Gap = 6;
    private const float Wide = 126f, Wider = 200f, Tall = 135f, Row = 36f, List = 176f, Side = 200f, TipTall = 78f, SkinTall = 62f;
    /// <summary>Kartların yeri iki satırdır; daha çok kartı olan tür kaydırılır.</summary>
    private const float Height = Tall * 2f + Gap;

    /// <summary>Bir kart: silah ve görünüşü (silahta desen, bıçakta biçim).</summary>
    public readonly record struct Item(WeaponKind Kind, byte Look);

    /// <summary>Soldaki bir satır: başlığı ve kartlarını gösterdiği türler.</summary>
    private readonly record struct Page(string Title, params GunClass[] Types);

    private static readonly Page[] Classes =
    [
        new("TÜFEK", GunClass.Rifle), new("KESKİN NİŞANCI", GunClass.Sniper), new("HAFİF MAKİNELİ", GunClass.Smg), new("POMPALI", GunClass.Shotgun),
        new("MAKİNELİ", GunClass.Lmg), new("TABANCA", GunClass.Pistol), new("BIÇAK", GunClass.Knife),
    ];
    /// <summary>Silah azken ana silahların tek satırı.</summary>
    private static readonly Page Mains = new("ANA SİLAH", GunClass.Rifle, GunClass.Smg, GunClass.Sniper, GunClass.Shotgun, GunClass.Lmg);

    private Button[] _groups = [], _cards = [];
    private Page[] _pages = Classes;
    private int _columns = Columns;
    private readonly List<(Button Card, RifleIcon Icon, Label Reason)> _advice = [];
    private List<GunTip> _tips = [];
    private ScrollContainer _scroll = null!;
    private Control _advised = null!;
    private Label _note = null!, _about = null!;
    private Control _dress = null!;
    private SkinRow _skins = null!;
    private Shown<bool> _now;

    /// <summary>Kartları gösterilen silahlar ve bıçaklar.</summary>
    public IReadOnlyList<Item> Items { get; init; } = [.. Arsenal.Mains.Concat(Arsenal.Pistols).Select(w => new Item(w.Kind, 0)), .. Looks.Knives.Select(k => new Item(WeaponKind.Knife, (byte)k))];
    public bool Open { get; private set; }
    /// <summary>Kartları görünen tür.</summary>
    public GunClass Group { get; private set; }
    public IReadOnlyList<GunTip> Tips => _tips;
    /// <summary>Bütün kartlar, Items sırasıyla; yalnız seçili türünkiler görünür.</summary>
    public IReadOnlyList<Button> Cards => _cards;
    /// <summary>Soldaki düğmeler, yukarıdan aşağıya.</summary>
    public IReadOnlyList<Button> Tabs => _groups;
    public event Action<bool>? Toggled;
    public event Action<WeaponKind, byte>? Picked;

    /// <summary>Desenlerin düğmeleri, GunSkin sırasıyla.</summary>
    public IReadOnlyList<Button> Skins => _skins.Buttons;

    /// <summary>Türün düğmesi; tek seçeneği olduğu için gösterilmeyen türde null.</summary>
    public Button? TabOf(GunClass type) => PageOf(type) is >= 0 and var at ? _groups[at] : null;

    private int PageOf(GunClass type) => Array.FindIndex(_pages, p => p.Types.Contains(type));

    public Button CardOf(WeaponKind kind, byte look = 0) => _cards[Items.ToList().IndexOf(new Item(kind, look))];

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Ui.Box(Ui.Surface with { A = 0.88f }, 16, radius: Ui.Round));
        SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
        GrowHorizontal = GrowDirection.Both;
        GrowVertical = GrowDirection.Begin;
        OffsetTop = OffsetBottom = -HudLook.Edge - Vitals.Tall - 8f; // Can ve mermi panosunun üstü
        Visible = false;

        // Altıya kadar ana silah tek satırda toplanır, tek bıçak varsa türü görünmez; yenileri açıldıkça türler ayrılır.
        int Choices(HeldSlot slot) => Items.Count(x => Arsenal.Of(x.Kind).Slot == slot);
        bool few = Choices(HeldSlot.Main) <= 6;
        if (few) (_pages, _columns) = ([Mains, .. Classes.Where(p => p.Types[0] == GunClass.Pistol || (p.Types[0] == GunClass.Knife && Choices(HeldSlot.Knife) > 1))], 3);
        float wide = few ? Wider : Wide;

        VBoxContainer all = Ui.Column(8);
        AddChild(all);
        HBoxContainer title = Ui.Row(18);
        title.AddChild(Ui.Text(Words.Of("SİLAH SEÇ"), 24, font: Ui.Bold));
        title.AddChild(_about = Ui.Text("", 20, HudLook.Dim));
        _about.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.AddChild(_note = Ui.Text(Words.Of("YENİDEN DOĞUNCA"), 20, Palette.Muted));
        all.AddChild(title);

        HBoxContainer line = Ui.Row(14);
        all.AddChild(line);
        VBoxContainer groups = Ui.Column(4);
        groups.Visible = _pages.Length > 1;
        line.AddChild(groups);
        _groups = Take(Ui.Choice([.. _pages.Select(p => Words.Of(p.Title))], 0, i => Turn(_pages[i].Types[0])));
        foreach (Button group in _groups)
        {
            Shape(group, new Vector2(List, Row), 12f, 2f, 2f);
            group.Alignment = HorizontalAlignment.Left;
            groups.AddChild(group);
        }

        _scroll = new ScrollContainer { FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(wide * _columns + Gap * (_columns - 1), Height) };
        line.AddChild(_scroll);
        var grid = new GridContainer { Columns = _columns };
        foreach (string side in new[] { "h_separation", "v_separation" }) grid.AddThemeConstantOverride(side, Gap);
        _scroll.AddChild(grid);
        _cards = Take(Ui.Choice([.. Items.Select(x => Looks.Title(x.Kind, x.Look))], -1, i => Choose(Items[i].Kind == WeaponKind.Knife ? Items[i] : Dressed(Items[i].Kind))));
        for (int i = 0; i < _cards.Length; i++)
        {
            Item item = Items[i];
            _cards[i].ButtonGroup = null; // Ana silah, tabanca ve bıçak aynı anda seçilidir.
            Fill(_cards[i], item, wide);
            Explain(_cards[i], () => item);
            grid.AddChild(_cards[i]);
        }

        HBoxContainer dress = Ui.Row(14);
        all.AddChild(_dress = dress);
        Label heading = Ui.Text(Words.Of("DESEN"), 20, font: Ui.Semi);
        heading.CustomMinimumSize = new Vector2(List, 0f);
        dress.AddChild(heading);
        dress.AddChild(_skins = new SkinRow(new Vector2((_scroll.CustomMinimumSize.X - Gap * (GunSkins.Count - 1)) / GunSkins.Count, SkinTall), Gap, 18, look => Choose(new Item(Worn.Kind, look))));
        foreach (Button skin in Skins)
        {
            byte look = (byte)skin.GetIndex();
            skin.FocusNext = skin.FocusPrevious = ".";
            skin.MouseEntered += () => _about.Text = About(look);
            skin.FocusEntered += () => _about.Text = About(look);
            skin.MouseExited += DescribeChosen;
        }

        VBoxContainer advised = Ui.Column(Gap);
        line.AddChild(_advised = advised);
        advised.AddChild(Ui.Text(Words.Of("ÖNERİLEN"), 18, Palette.Accent, font: Ui.Semi));
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            Button card = Take(Ui.Choice([""], -1, _ => Choose(Dressed(_tips[index].Kind))))[0];
            card.ToggleMode = false;
            card.ButtonGroup = null;
            Explain(card, () => Dressed(_tips[index].Kind));
            (RifleIcon icon, Label reason) = Tip(card);
            _advice.Add((card, icon, reason));
            advised.AddChild(card);
        }
        for (int i = 0; i < _groups.Length; i++)
        {
            GunClass type = _pages[i].Types[0];
            _groups[i].FocusEntered += () => Turn(type);
        }
        Advise([]);
    }

    /// <summary>Şu an seçili ana silahın kartı.</summary>
    private int Index => Mathf.Max(0, Items.ToList().FindIndex(x => x.Kind == GameSettings.Weapon));

    /// <summary>Açık türün yuvasında seçili silah ve deseni.</summary>
    private (WeaponKind Kind, byte Look) Worn => GameSettings.Gear.In(Group switch { GunClass.Pistol => HeldSlot.Pistol, GunClass.Knife => HeldSlot.Knife, _ => HeldSlot.Main });

    /// <summary>Silah, yuvasının seçili deseniyle: silah değişince desen kalır.</summary>
    private static Item Dressed(WeaponKind kind) => new(kind, GameSettings.Gear.In(Arsenal.Of(kind).Slot).Look);

    private static GunClass ClassOf(Item item) => Arsenal.Of(item.Kind).Class;

    /// <summary>Hazır satırın düğmelerini alır; satırın kendisi kullanılmaz.</summary>
    private static Button[] Take(HBoxContainer row)
    {
        Button[] buttons = [.. row.GetChildren().OfType<Button>()];
        foreach (Button button in buttons) row.RemoveChild(button);
        row.Free();
        return buttons;
    }

    private static void Shape(Button card, Vector2 size, float left, float top, float bottom)
    {
        card.CustomMinimumSize = size;
        card.SizeFlagsHorizontal = SizeFlags.Fill;
        card.FocusNext = card.FocusPrevious = "."; // Tab skor tablosunundur.
        card.AddThemeFontSizeOverride("font_size", 20);
        foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed" })
        {
            StyleBox box = card.GetThemeStylebox(state);
            (box.ContentMarginLeft, box.ContentMarginRight, box.ContentMarginTop, box.ContentMarginBottom) = (left, 4f, top, bottom);
        }
    }

    /// <summary>Silah kartının içi: ortada siluet, altta ad; yerli silahın köşesinde işareti.</summary>
    private static void Fill(Button card, Item item, float wide)
    {
        Shape(card, new Vector2(wide, Tall), 4f, 96f, 6f);
        var icon = new RifleIcon(item.Kind, 108f, tall: 44f, look: item.Look);
        card.AddChild(icon);
        icon.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop);
        (icon.OffsetTop, icon.OffsetBottom) = (42f, 86f);
        if (!Arsenal.Of(item.Kind).Native) return;
        Label mark = Ui.Text(Words.Of("YERLİ"), 18, Palette.Accent, font: Ui.Semi);
        card.AddChild(mark);
        mark.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        (mark.OffsetLeft, mark.OffsetTop) = (10f, 5f);
    }

    /// <summary>Öneri kartının içi: üstte siluet ve ad, altta nedeni.</summary>
    private static (RifleIcon Icon, Label Reason) Tip(Button card)
    {
        Shape(card, new Vector2(Side, TipTall), 92f, 6f, 34f);
        card.Alignment = HorizontalAlignment.Left;
        var icon = new RifleIcon(WeaponKind.Carbine, 70f, tall: 26f);
        card.AddChild(icon);
        icon.Position = new Vector2(12f, 11f);
        Label reason = Ui.Text("", 18, Palette.Accent);
        card.AddChild(reason);
        reason.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        (reason.OffsetLeft, reason.OffsetTop, reason.OffsetBottom) = (12f, -34f, -8f);
        return (icon, reason);
    }

    /// <summary>Fareyle ya da okla üstüne gelinen silahın açıklaması başlığın yanında yazar; ayrılınca bu türde seçili olanınki döner.</summary>
    private void Explain(Button card, Func<Item> item)
    {
        card.MouseEntered += () => Describe(item());
        card.FocusEntered += () => Describe(item());
        card.MouseExited += DescribeChosen;
    }

    private void Describe(Item item) =>
        _about.Text = $"{Looks.Title(item.Kind, item.Look)} · {Words.Of(item.Kind == WeaponKind.Knife ? "Yalnız görünüşü değişir" : Arsenal.Of(item.Kind).Hint)}";

    private string About(byte look) => $"{Arsenal.Of(Worn.Kind).Name} · {GunSkins.Title(look)}";

    private void DescribeChosen()
    {
        int at = Array.FindIndex(_cards, c => c.Visible && c.ButtonPressed);
        if (at >= 0) Describe(Items[at]);
        else _about.Text = "";
    }

    private void Choose(Item item)
    {
        Picked?.Invoke(item.Kind, item.Look);
        Mark();
    }

    /// <summary>Seçili ana silah, tabanca ve bıçak işaretlenir (öneriden seçilmiş de olabilir).</summary>
    private void Mark()
    {
        Loadout gear = GameSettings.Gear;
        for (int i = 0; i < _cards.Length; i++) _cards[i].SetPressedNoSignal(gear.In(Arsenal.Of(Items[i].Kind).Slot).Kind == Items[i].Kind && (Items[i].Kind != WeaponKind.Knife || gear.Blade == Items[i].Look));
        _skins.Mark(Worn.Look);
        DescribeChosen();
    }

    /// <summary>Bir türün kartlarını gösterir; ana silahlar tek satırdaysa hepsini.</summary>
    private void Turn(GunClass type)
    {
        Group = type;
        int page = PageOf(type);
        for (int i = 0; i < _groups.Length; i++) _groups[i].SetPressedNoSignal(i == page);
        for (int i = 0; i < _cards.Length; i++) _cards[i].Visible = _pages[page].Types.Contains(ClassOf(Items[i]));
        _scroll.ScrollVertical = 0;
        _dress.Visible = type != GunClass.Knife;
        _skins.Mark(Worn.Look);
        Link();
        DescribeChosen();
    }

    /// <summary>Oklar: solda türler, ortada kartlar ve altlarında desenler, sağda öneriler. Kenardaki ok ekrandan çıkmaz.</summary>
    private void Link()
    {
        Button[] cards = [.. _cards.Where(c => c.Visible)], tips = [.. _advice.Select(a => a.Card).Where(c => c.Visible)];
        if (cards.Length == 0) return;
        Button group = _groups[PageOf(Group)], chosen = cards.FirstOrDefault(c => c.ButtonPressed) ?? cards[0];
        static void Near(Button at, Button left, Button right, Button up, Button down) =>
            (at.FocusNeighborLeft, at.FocusNeighborRight, at.FocusNeighborTop, at.FocusNeighborBottom) = (at.GetPathTo(left), at.GetPathTo(right), at.GetPathTo(up), at.GetPathTo(down));
        for (int i = 0; i < _groups.Length; i++) Near(_groups[i], _groups[i], chosen, _groups[Math.Max(0, i - 1)], _groups[Math.Min(_groups.Length - 1, i + 1)]);
        for (int i = 0; i < cards.Length; i++)
        {
            int row = i / _columns, last = (cards.Length - 1) / _columns;
            bool ends = i % _columns == _columns - 1 || i == cards.Length - 1;
            Near(cards[i], i % _columns > 0 ? cards[i - 1] : _groups.Length > 1 ? group : cards[i], !ends ? cards[i + 1] : tips.Length > 0 ? tips[Math.Min(row, tips.Length - 1)] : cards[i],
                cards[row > 0 ? i - _columns : i], row < last ? cards[Math.Min(i + _columns, cards.Length - 1)] : _dress.Visible ? Skins[Math.Min(i % _columns, Skins.Count - 1)] : cards[i]);
        }
        int under = (cards.Length - 1) / _columns * _columns; // Son satırın ilk kartı
        for (int i = 0; i < Skins.Count; i++)
            Near(Skins[i], i > 0 ? Skins[i - 1] : _groups.Length > 1 ? group : Skins[i], Skins[Math.Min(i + 1, Skins.Count - 1)], cards[Math.Min(under + Math.Min(i, _columns - 1), cards.Length - 1)], Skins[i]);
        for (int i = 0; i < tips.Length; i++) Near(tips[i], cards[Math.Min(_columns, cards.Length) - 1], tips[i], tips[Math.Max(0, i - 1)], tips[Math.Min(tips.Length - 1, i + 1)]);
    }

    /// <summary>Sağdaki öneriler; yoksa başlığıyla birlikte görünmez.</summary>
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
        Turn(Group);
    }

    /// <summary>Açılınca eldeki ana silahın türü görünür.</summary>
    public void Toggle(bool open)
    {
        if (open == Open) return;
        Open = open;
        Mark();
        Turn(ClassOf(Items[Index]));
        Toggled?.Invoke(open);
    }

    /// <summary>now: seçilen silah hemen ele gelir; yoksa sonraki doğuşta.</summary>
    public void Display(bool show, bool now)
    {
        Visible = Open && show;
        if (_now.Changed(now)) _note.Text = Words.Of(now ? "HEMEN ELİNDE" : "YENİDEN DOĞUNCA");
        // Duraklatma menüsü açıkken odak onundur.
        if (Visible && GetViewport().GuiGetFocusOwner() is null) (_cards.FirstOrDefault(c => c.Visible && c.ButtonPressed) ?? _cards.First(c => c.Visible)).GrabFocus();
    }
}
