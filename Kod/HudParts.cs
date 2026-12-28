using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Son gösterilen değer: değişmediyse yazıya ve çizime dokunulmaz.</summary>
public struct Shown<T>
{
    private T _value;
    private bool _any;

    public bool Changed(T value)
    {
        if (_any && EqualityComparer<T>.Default.Equals(_value, value)) return false;
        _value = value;
        return _any = true;
    }
}

/// <summary>Maç içi göstergelerin ortak ölçüleri, renkleri ve küçük yardımcıları.</summary>
public static class HudLook
{
    /// <summary>Göstergelerin ekran kenarına uzaklığı.</summary>
    public const float Edge = 20f;
    public const int LowHealth = 30;

    /// <summary>Oyun içi zemin: beyaz duvarın önünde de yazı okunur, arkası yine seçilir.</summary>
    public static readonly Color Dark = Ui.Surface with { A = 0.8f };
    /// <summary>Panodaki ikinci derece yazı; Palette.Muted'dan açık, çünkü altındaki zemin saydamdır.</summary>
    public static readonly Color Dim = new("c6cbd0");
    public static readonly Color Warn = new("ff6657");
    public static readonly Color Ink = new("151c23");

    /// <summary>Üstünde beyaz yazı okunan dolu takım rengi.</summary>
    public static Color Fill(Team team) => team == Team.Blue ? new Color("2b63e6") : new Color("c9333d");
    /// <summary>Koyu zeminde okunan takım rengi.</summary>
    public static Color Name(Team team) => Palette.Of(team).Lightened(0.28f);

    /// <summary>Çok geniş ekranda köşelerin içeri çekildiği pay: ortadaki 16:9 alanın en çok 200 birim dışına açılırlar.</summary>
    public static float Inset(float width) => Mathf.Max(0f, (width - 1600f) * 0.5f - 200f);

    /// <summary>Kazanmak için gereken skor, oyun türünün diliyle.</summary>
    public static string Goal(MatchSettings s) => Words.Of(s.Mode switch { GameMode.Conquest => "HEDEF {0} PUAN", GameMode.Deathmatch => "HEDEF {0} ÖLDÜRME", _ => "HEDEF {0}" }, s.ScoreLimit);

    /// <summary>Doğrudan görüntü üstünde duran yazıya yumuşak koyu hale.</summary>
    public static Label Soft(Label label, int size = 6)
    {
        label.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.85f));
        label.AddThemeConstantOverride("outline_size", size);
        return label;
    }

    /// <summary>Uzun adları üç nokta ile keser; yer kaplaması metne göre, en çok max.</summary>
    public static void Fit(Label label, string text, float max)
    {
        label.Text = text;
        label.ClipText = true;
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        float width = label.GetThemeFont("font").GetStringSize(text, HorizontalAlignment.Left, -1f, label.GetThemeFontSize("font_size")).X;
        label.CustomMinimumSize = new Vector2(Mathf.Min(max, Mathf.Ceil(width) + 2f), 0f);
    }

    /// <summary>Yazıyı taban çizgisine göre yerleştirir; farklı boylar aynı satıra otursun.</summary>
    public static void OnLine(Label label, float x, float baseline, float width)
    {
        int size = label.GetThemeFontSize("font_size");
        Font font = label.GetThemeFont("font");
        label.VerticalAlignment = VerticalAlignment.Top;
        label.Position = new Vector2(x, baseline - font.GetAscent(size));
        label.Size = new Vector2(width, font.GetHeight(size));
    }
}

/// <summary>Bir silahın yandan silueti: kutusuna oranı bozulmadan sığar ve ortalanır (right: sağa yaslanır). Namlu sağa bakar; flip ile sola.</summary>
public partial class RifleIcon : Control
{
    private readonly bool _flip, _right;
    private readonly Color _color;
    private Vector2[] _points = [], _edge = [];
    private WeaponKind _kind;
    private byte _look;

    public RifleIcon() : this(WeaponKind.Carbine, 78f) { }

    /// <summary>Gösterilen silah; değişince resim yenilenir.</summary>
    public WeaponKind Kind
    {
        get => _kind;
        set => Show(value);
    }

    /// <summary>look: bıçakta biçimi.</summary>
    public void Show(WeaponKind kind, byte look = 0)
    {
        if ((_kind, _look) == (kind, look) && _points.Length > 0) return;
        Vector2[] shape = WeaponShapes.Of(_kind = kind, _look = look);
        Vector2 low = shape[0], high = shape[0], box = CustomMinimumSize;
        foreach (Vector2 p in shape) (low, high) = (low.Min(p), high.Max(p));
        float scale = Mathf.Min(box.X / (high.X - low.X), box.Y / (high.Y - low.Y));
        Vector2 middle = _right ? new Vector2(box.X - (high.X - low.X) * scale * 0.5f, box.Y * 0.5f) : box * 0.5f;
        _points = System.Array.ConvertAll(shape, p => middle + (p - (low + high) * 0.5f) * new Vector2(_flip ? -scale : scale, scale));
        _edge = [.. _points, _points[0]];
        QueueRedraw();
    }

    public RifleIcon(WeaponKind kind, float width, Color? color = null, bool flip = false, float tall = 0f, bool right = false, byte look = 0)
    {
        (_flip, _right, _color) = (flip, right, color ?? Palette.Text);
        CustomMinimumSize = new Vector2(width, tall > 0f ? tall : width * 0.38f);
        Show(kind, look);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        DrawColoredPolygon(_points, _color);
        DrawPolyline(_edge, _color, 0.7f, true); // Kenarları yumuşatır.
    }
}

/// <summary>Kurukafa: kafadan vuruş ve ölü asker.</summary>
public partial class SkullIcon : Control
{
    private readonly Color _color;

    public SkullIcon() : this(18f, Palette.Accent) { }

    public SkullIcon(float size, Color color)
    {
        _color = color;
        CustomMinimumSize = new Vector2(size, size);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw() => Paint(this, Size * 0.5f, CustomMinimumSize.X, _color, HudLook.Ink);

    public static void Paint(CanvasItem on, Vector2 center, float size, Color color, Color hole)
    {
        Vector2 At(float x, float y) => center + new Vector2(x, y) * size;
        on.DrawCircle(At(0f, -0.09f), size * 0.38f, color, antialiased: true);
        Ui.Fill(on, new Rect2(At(-0.21f, 0.08f), new Vector2(0.42f, 0.36f) * size), color, Mathf.CeilToInt(size * 0.12f));
        on.DrawCircle(At(-0.16f, -0.04f), size * 0.105f, hole, antialiased: true);
        on.DrawCircle(At(0.16f, -0.04f), size * 0.105f, hole, antialiased: true);
        on.DrawLine(At(-0.07f, 0.26f), At(-0.07f, 0.44f), hole, size * 0.055f);
        on.DrawLine(At(0.07f, 0.26f), At(0.07f, 0.44f), hole, size * 0.055f);
    }
}

/// <summary>
/// Bir yanın skoru, takım renginde. Takımlı türlerde dar kutudur, hedefe kalan altındaki ince çizgide görünür.
/// Deathmatch'te adlı geniş çubuktur: sayı ortaya bakan uçta durur, dolgu ortadan dışa doğru büyür.
/// </summary>
public partial class ScoreBar : Control
{
    private const float Cell = 60f;

    private Team _team;
    private int _limit;
    private bool _wide, _isBot;
    private Label _number = null!, _caption = null!;
    private Shown<int> _score;
    private Shown<string> _name;
    private Shown<bool> _bot;
    private float _target, _share;

    /// <summary>Geniş çubuğun dış ucundaki ad (kimin skoru olduğu).</summary>
    public string Caption
    {
        set
        {
            if (!_name.Changed(value)) return;
            HudLook.Fit(_caption, value, 170f);
            QueueRedraw();
        }
    }

    /// <summary>Çubukta adı yazan bir bot mu?</summary>
    public bool Bot
    {
        set
        {
            if (!_bot.Changed(value)) return;
            _isBot = value;
            QueueRedraw();
        }
    }

    public void Setup(Team team, int limit, bool wide)
    {
        (_team, _limit, _wide) = (team, Mathf.Max(1, limit), wide);
        CustomMinimumSize = new Vector2(wide ? 270f : 74f, 36f);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
        bool blue = team == Team.Blue;
        _number = Ui.Text("0", 31, Colors.White, !wide ? HorizontalAlignment.Center : blue ? HorizontalAlignment.Right : HorizontalAlignment.Left, Ui.Bold);
        _number.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (_number.OffsetLeft, _number.OffsetRight) = wide ? (14f, -14f) : (0f, 0f);
        if (!wide) (_number.OffsetTop, _number.OffsetBottom) = (-5f, -5f); // Altındaki çizgi rakama değmesin.
        AddChild(_number);
        _caption = HudLook.Soft(Ui.Text("", 21, Colors.White, blue ? HorizontalAlignment.Left : HorizontalAlignment.Right, Ui.Bold), 4);
        _caption.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _caption.OffsetLeft = 12f;
        _caption.OffsetRight = -12f;
        AddChild(_caption);
    }

    public void Display(int score)
    {
        if (!_score.Changed(score)) return;
        _number.Text = score.ToString();
        _target = Mathf.Clamp(score / (float)_limit, 0f, 1f);
    }

    public override void _Process(double delta)
    {
        if (_share == _target) return;
        _share = Mathf.MoveToward(_share, _target, (float)delta * 0.5f);
        QueueRedraw();
    }

    public override void _Draw()
    {
        // Verilen genişlikteki dolgu ortaya yaslıdır.
        Rect2 Filled(Rect2 area, float width) => new(_team == Team.Blue ? area.End.X - width : area.Position.X, area.Position.Y, width, area.Size.Y);
        var all = new Rect2(Vector2.Zero, Size);
        Color fill = HudLook.Fill(_team);
        if (_wide)
        {
            Ui.Fill(this, all, HudLook.Dark);
            Ui.Fill(this, Filled(all, Cell + (Size.X - Cell) * _share), fill);
            if (_isBot) BotTag.Paint(this, new Vector2(Size.X - 12f - _caption.CustomMinimumSize.X - BotTag.Gap - BotTag.Measure(21).X * 0.5f, Size.Y * 0.5f), 21);
            return;
        }
        Ui.Fill(this, all, fill);
        var line = new Rect2(9f, Size.Y - 6f, Size.X - 18f, 3f);
        Ui.Fill(this, line, new Color(0f, 0f, 0f, 0.35f), 1);
        if (_share > 0f) Ui.Fill(this, Filled(line, Mathf.Max(3f, line.Size.X * _share)), Colors.White, 1);
    }
}

/// <summary>
/// Skorun yanındaki takım: her oyuncu için küçük bir simge, ölünün yerinde soluk kurukafa. Can çizgisi yalnız takım
/// arkadaşlarındadır; rakibin canı gösterilmez. Sen skora en yakın, turuncu çerçeveli yerdesin. Adlar skor tablosunda.
/// </summary>
public partial class TeamStrip : Control
{
    private const float Cell = 28f, Gap = 3f, Tall = 36f;

    private readonly List<Soldier> _side = [];
    private Shown<(Soldier?, bool, int)>[] _places = [];
    private Match _match = null!;
    private Team _team;

    /// <summary>Yer sayısı iki takımda aynıdır: kişi eksik de olsa skor tam ortada kalır.</summary>
    public void Setup(Match match, Team team)
    {
        (_match, _team) = (match, team);
        _places = new Shown<(Soldier?, bool, int)>[match.Settings.TeamSize];
        CustomMinimumSize = new Vector2(_places.Length * (Cell + Gap) - Gap, Tall);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Process(double delta)
    {
        _side.Clear();
        foreach (Soldier s in _match.Soldiers)
            if (s.Active && s.Team == _team) _side.Insert(s.IsLocal ? 0 : _side.Count, s);
        bool news = false, ours = _team == _match.ViewTeam;
        for (int i = 0; i < _places.Length; i++)
        {
            Soldier? s = i < _side.Count ? _side[i] : null;
            news |= _places[i].Changed((s, s is { Alive: true }, ours && s is not null ? Mathf.CeilToInt(s.Health) : 0));
        }
        if (news) QueueRedraw();
    }

    public override void _Draw()
    {
        for (int i = 0; i < Mathf.Min(_side.Count, _places.Length); i++)
        {
            Soldier s = _side[i];
            float left = i * (Cell + Gap);
            var box = new Rect2(_team == Team.Blue ? Size.X - left - Cell : left, 0f, Cell, Size.Y);
            Ui.Fill(this, box, s.IsLocal ? Ui.Chosen with { A = 0.86f } : HudLook.Dark with { A = s.Alive ? HudLook.Dark.A : 0.55f }, Ui.Tiny);
            if (s.IsLocal) Ui.Edge(this, box, Palette.Accent, Ui.Tiny);
            Vector2 c = box.Position + new Vector2(Cell * 0.5f, 15f);
            if (!s.Alive)
            {
                SkullIcon.Paint(this, c + Vector2.Down * 3f, 18f, new Color(0.62f, 0.64f, 0.66f), HudLook.Ink);
                continue;
            }
            Color color = HudLook.Name(_team);
            DrawCircle(c + Vector2.Up * 4.5f, 4.6f, color, antialiased: true); // Baş ve omuzlar
            Ui.Fill(this, new Rect2(c + new Vector2(-8f, 1.5f), new Vector2(16f, 9f)), color, 5);
            if (_team != _match.ViewTeam) continue;
            var bar = new Rect2(box.Position + new Vector2(4f, Size.Y - 7f), new Vector2(Cell - 8f, 3f));
            DrawRect(bar, new Color(1f, 1f, 1f, 0.2f));
            DrawRect(bar with { Size = new Vector2(bar.Size.X * Mathf.Clamp(s.Health / Soldier.MaxHealth, 0f, 1f), bar.Size.Y) }, s.Health <= HudLook.LowHealth ? HudLook.Warn : Palette.Text);
        }
    }
}

/// <summary>Alt ortadaki ince pano: solda can, sağda mermi; altlarındaki çizgiler canın ve şarjörün kalanıdır. Bıçakta ve bombada sağı boştur. Silahın adı ve simgesi sağdaki listededir.</summary>
public partial class Vitals : Control
{
    public const float Wide = 350f, Tall = 60f;
    private const float Pad = 18f, Half = 144f, Right = Wide - Pad - Half; // Half: iki yanın çizgi boyu

    private Soldier _me = null!;
    private Label _health = null!, _ammo = null!, _reserve = null!;
    private Shown<int> _healthShown, _ammoShown, _reserveShown;
    private Shown<bool> _low, _alive;
    private Shown<Color> _ammoColor;
    private Shown<(WeaponKind, bool, int, int, int, int)> _picture;
    private float _reload = -1f;

    public void Setup(Soldier me) => _me = me;

    /// <summary>Bıçağın ve bombanın mermisi yok.</summary>
    private bool Plain => _me.Held == HeldSlot.Bomb || _me.Weapon.Spec.Melee;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
        (OffsetLeft, OffsetRight, OffsetTop, OffsetBottom) = (-Wide * 0.5f, Wide * 0.5f, -HudLook.Edge - Tall, -HudLook.Edge);

        Label Put(int size, Color color, Font font, float left, float width, HorizontalAlignment align = HorizontalAlignment.Left)
        {
            Label label = Ui.Text("", size, color, align, font);
            AddChild(label);
            HudLook.OnLine(label, left, 41f, width);
            return label;
        }
        _health = Put(40, Palette.Text, Ui.Bold, Pad + 24f, 80f);
        _ammo = Put(44, Colors.White, Ui.Bold, Right, 84f, HorizontalAlignment.Right);
        _reserve = Put(25, HudLook.Dim, Ui.Semi, Right + 90f, Half - 90f);
    }

    public override void _Process(double delta)
    {
        bool plain = Plain;
        int health = Mathf.CeilToInt(_me.Health), ammo = plain ? -1 : _me.Weapon.Magazine, reserve = plain ? -1 : _me.Weapon.Reserve;
        bool low = _me.Alive && health <= HudLook.LowHealth, busy = _me.Alive && _me.Weapon.Reloading;
        if (_healthShown.Changed(health)) _health.Text = health.ToString();
        if (_ammoShown.Changed(ammo)) _ammo.Text = plain ? "" : ammo.ToString();
        if (_reserveShown.Changed(reserve)) _reserve.Text = plain ? "" : $"/ {reserve}";
        if (_low.Changed(low)) _health.AddThemeColorOverride("font_color", low ? HudLook.Warn : Palette.Text);
        if (_alive.Changed(_me.Alive)) Modulate = new Color(1f, 1f, 1f, _me.Alive ? 1f : 0.45f);
        Color color = !plain && ammo <= _me.Weapon.LowAmmo ? HudLook.Warn : Colors.White;
        if (_ammoColor.Changed(color)) _ammo.AddThemeColorOverride("font_color", color);
        _reload = busy ? _me.Weapon.ReloadShare : -1f;
        if (_picture.Changed((_me.Weapon.Kind, plain, _me.Alive ? health : -1, ammo, busy ? Mathf.FloorToInt(_reload * _me.Weapon.Spec.MagazineSize) : -1, Mathf.CeilToInt(_me.Skill.Shield)))) QueueRedraw();
    }

    public override void _Draw()
    {
        Ui.Fill(this, new Rect2(Vector2.Zero, Size), HudLook.Dark, Ui.Round);

        Color life = _me.Alive && _me.Health <= HudLook.LowHealth ? HudLook.Warn : Palette.Text;
        Gauge(Pad, _me.Health / Soldier.MaxHealth, life);
        if (_me.Skill.Shield > 0f) Ui.Fill(this, new Rect2(Pad, 54f, Mathf.Max(3f, Half * Mathf.Min(1f, _me.Skill.Shield / Soldier.MaxHealth)), 3f), new Color("9fd8ff"), 1); // Kalkan: can çizgisinin altında
        Ui.Fill(this, new Rect2(Pad + 6f, 18f, 5f, 17f), life, 2); // Artı işareti
        Ui.Fill(this, new Rect2(Pad, 24f, 17f, 5f), life, 2);
        if (Plain) return;

        // Şarjörde kalan; doldururken vurgu renginde dolar.
        bool busy = _reload >= 0f;
        int size = _me.Weapon.Spec.MagazineSize, full = busy ? Mathf.FloorToInt(_reload * size) : _me.Weapon.Magazine;
        Gauge(Right, full / Mathf.Max(1f, size), busy ? Palette.Accent : full <= _me.Weapon.LowAmmo ? HudLook.Warn : Palette.Text);
    }

    /// <summary>Panonun altındaki yuvarlak uçlu ince çizgi.</summary>
    private void Gauge(float left, float share, Color color)
    {
        var bar = new Rect2(left, 48f, Half, 4f);
        Ui.Fill(this, bar, new Color(1f, 1f, 1f, 0.16f), 2);
        share = Mathf.Clamp(share, 0f, 1f);
        if (share > 0f) Ui.Fill(this, bar with { Size = new Vector2(Mathf.Max(bar.Size.Y, bar.Size.X * share), bar.Size.Y) }, color, 2);
    }
}

/// <summary>Deathmatch sıralamasının bir satırı: sıra, ad, öldürme sayısı.</summary>
public partial class RankRow : Control
{
    /// <summary>Ekranda görünen satır sayısı.</summary>
    public const int Shown = 4;

    private Label _rank = null!, _name = null!, _kills = null!;
    private Shown<(int, string, int, bool)> _state;
    private BotTag _bot = null!;
    private bool _me;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(0f, 27f);
        MouseFilter = MouseFilterEnum.Ignore;
        HBoxContainer row = Ui.Row(7);
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        row.OffsetLeft = 6f;
        row.OffsetRight = -10f;
        AddChild(row);
        _rank = Ui.Text("", 18, Palette.Muted, HorizontalAlignment.Right, Ui.Bold);
        _rank.CustomMinimumSize = new Vector2(22f, 0f);
        _name = Ui.Text("", 19);
        _name.ClipText = true;
        _name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _kills = Ui.Text("", 20, null, HorizontalAlignment.Right, Ui.Bold);
        foreach (Control part in new Control[] { _rank, _bot = new BotTag(19), _name, _kills }) row.AddChild(part);
    }

    public void Display(int rank, Soldier? soldier)
    {
        Visible = soldier is not null;
        _bot.Visible = soldier is { IsBot: true };
        if (soldier is null || !_state.Changed((rank, soldier.DisplayName, soldier.Kills, soldier.IsLocal))) return;
        _me = soldier.IsLocal;
        (_rank.Text, _name.Text, _kills.Text) = ($"{rank}.", soldier.DisplayName, soldier.Kills.ToString());
        foreach (Label label in new[] { _name, _kills }) label.AddThemeColorOverride("font_color", _me ? Palette.Accent.Lightened(0.35f) : Palette.Text);
        QueueRedraw();
    }

    public override void _Draw()
    {
        Ui.Fill(this, new Rect2(Vector2.Zero, Size), _me ? Ui.Chosen with { A = 0.78f } : HudLook.Dark);
    }
}

/// <summary>Sağ üstteki olay akışı: kim kimi vurdu. Satırlar sağa yaslıdır; baştan kurulur, sırayla yeniden kullanılır.</summary>
public partial class KillFeed : VBoxContainer
{
    private const int Rows = 5, Letters = 19;
    private const float Stay = 6f, FadeTime = 0.5f, NameWidth = 140f; // En uzun satır üst ortadaki yazılara değmez.

    /// <summary>Yardım edenin yazı boyu ve rozetiyle birlikte eni: akıştaki en dar ad.</summary>
    public const int Small = 18;
    public const float HelperWidth = 116f, Space = 8f;

    private sealed class Row
    {
        public PanelContainer Box = null!;
        public Label Attacker = null!, Victim = null!, Fell = null!, Plus = null!, Helper = null!;
        public BotTag AttackerBot = null!, VictimBot = null!, HelperBot = null!;
        public Soldier? Dead;
        public RifleIcon Gun = null!;
        public GrenadeIcon Bomb = null!;
        public SkullIcon Head = null!;
        public bool Mine;
        public float Left;
    }

    private readonly List<Row> _rows = [];

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 3);
        for (int i = 0; i < Rows; i++) _rows.Add(Build());
    }

    private Row Build()
    {
        var row = new Row { Box = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, Visible = false, CustomMinimumSize = new Vector2(0f, 28f), SizeFlagsHorizontal = SizeFlags.ShrinkEnd } };
        row.Box.AddThemeStyleboxOverride("panel", new StyleBoxEmpty { ContentMarginLeft = 11f, ContentMarginRight = 11f });
        row.Box.Draw += () => Ui.Fill(row.Box, new Rect2(Vector2.Zero, row.Box.Size), row.Mine ? Ui.Chosen with { A = 0.86f } : HudLook.Dark);
        HBoxContainer line = Ui.Row((int)Space);
        row.Box.AddChild(line);
        line.AddChild(row.AttackerBot = new BotTag(Letters));
        line.AddChild(row.Attacker = HudLook.Soft(Ui.Text("", Letters), 3));
        line.AddChild(row.Plus = Ui.Text("+", Small, Palette.Muted));
        line.AddChild(row.HelperBot = new BotTag(Small));
        line.AddChild(row.Helper = HudLook.Soft(Ui.Text("", Small), 3));
        line.AddChild(row.Gun = new RifleIcon(WeaponKind.Carbine, 52f));
        line.AddChild(row.Bomb = new GrenadeIcon(GrenadeKind.Frag, 22f, Palette.Text));
        line.AddChild(row.Head = new SkullIcon(19f, Palette.Accent));
        line.AddChild(row.VictimBot = new BotTag(Letters));
        line.AddChild(row.Victim = HudLook.Soft(Ui.Text("", Letters), 3));
        line.AddChild(row.Fell = Ui.Text(Words.Of("düştü"), Letters, Palette.Muted));
        AddChild(row.Box);
        return row;
    }

    public void Add(DamageInfo info)
    {
        Row row = _rows[0];
        _rows.RemoveAt(0);
        _rows.Add(row);
        MoveChild(row.Box, Rows - 1);

        bool own = info.Attacker == info.Victim, bomb = info.Cause != DamageCause.Weapon, alone = own && !bomb; // Haritadan düşen
        Write(row.Attacker, info.Attacker);
        Write(row.Victim, info.Victim);
        row.AttackerBot.Visible = info.Attacker.IsBot && !own;
        row.VictimBot.Visible = info.Victim.IsBot;
        row.Attacker.Visible = !own; // Kendi bombasına yakalananın yalnız simgesi ve adı görünür.
        row.Gun.Visible = !own && !bomb;
        row.Bomb.Visible = bomb;
        row.Bomb.Kind = info.Cause == DamageCause.Fire ? GrenadeKind.Fire : GrenadeKind.Frag;
        row.Plus.Visible = row.Helper.Visible = row.HelperBot.Visible = false;
        row.Dead = info.Victim;
        row.Gun.Show(info.Kind, Slap.Did(info.Attacker, info.Kind) ? (byte)KnifeLook.Tokat : (byte)0);
        row.Head.Visible = info.Headshot && !own;
        row.Fell.Visible = alone;
        row.Mine = info.Attacker.IsLocal || info.Victim.IsLocal;
        row.Left = Stay;
        row.Box.Modulate = Colors.White;
        row.Box.Visible = true;
        row.Box.QueueRedraw();
    }

    /// <summary>Yardım edeni az önce yazılan öldürme satırına ekler. İki kişiyse biri görünür: varsa oyuncunun kendisi, yoksa çok vuran.</summary>
    public void Assist(AssistInfo info)
    {
        if (_rows.FindLast(r => r.Left > 0f && r.Dead == info.Victim) is not { } row) return;
        Soldier helper = info.Helpers.FirstOrDefault(h => h.IsLocal) ?? info.Helpers[0];
        HudLook.Fit(row.Helper, helper.DisplayName, HelperWidth - BotTag.Room(helper, Small, Space));
        row.Helper.AddThemeColorOverride("font_color", HudLook.Name(helper.Team));
        row.Plus.Visible = row.Helper.Visible = true;
        row.HelperBot.Visible = helper.IsBot;
        if (!helper.IsLocal) return;
        row.Mine = true;
        row.Box.QueueRedraw();
    }

    private static void Write(Label label, Soldier soldier)
    {
        HudLook.Fit(label, soldier.DisplayName, NameWidth - BotTag.Room(soldier, Letters, Space)); // Rozet satırı uzatmaz.
        label.AddThemeColorOverride("font_color", HudLook.Name(soldier.Team));
    }

    public override void _Process(double delta)
    {
        foreach (Row row in _rows)
        {
            if (row.Left <= 0f) continue;
            row.Left -= (float)delta;
            if (row.Left < FadeTime) row.Box.Modulate = new Color(1f, 1f, 1f, Mathf.Max(0f, row.Left / FadeTime));
            if (row.Left <= 0f) row.Box.Visible = false;
        }
    }
}

/// <summary>Ortadaki duyuru: maç öncesi geri sayım ve yeniden doğuş sayacı.</summary>
public partial class Notice : PanelContainer
{
    private Label _top = null!, _big = null!, _sub = null!, _foot = null!;
    private Control _bar = null!;
    private float _share = -1f;
    private Shown<(string, string, string, string, Color)> _shown;
    private BotTag _bot = null!;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", Ui.Box(Ui.Surface with { A = 0.78f }, 34, radius: Ui.Round));
        SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        GrowHorizontal = GrowDirection.Both;
        OffsetTop = OffsetBottom = -285f;
        CustomMinimumSize = new Vector2(400f, 0f);
        Visible = false;

        VBoxContainer box = Ui.Column(2);
        AddChild(box);
        _top = Ui.Text("", 24, Palette.Accent, HorizontalAlignment.Center, Ui.Bold);
        _big = Ui.Text("", 60, null, HorizontalAlignment.Center, Ui.Bold);
        _sub = Ui.Text("", 24, null, HorizontalAlignment.Center);
        _bar = new Control { CustomMinimumSize = new Vector2(330f, 16f), SizeFlagsHorizontal = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
        _bar.Draw += () =>
        {
            var line = new Rect2(0f, 8f, _bar.Size.X, 6f);
            Ui.Fill(_bar, line, new Color(1f, 1f, 1f, 0.16f), 3);
            Ui.Fill(_bar, line with { Size = new Vector2(Mathf.Max(6f, line.Size.X * _share), line.Size.Y) }, Palette.Accent, 3);
        };
        _foot = Ui.Text("", 22, Palette.Muted, HorizontalAlignment.Center);
        HBoxContainer line = Ui.Row((int)BotTag.Gap); // Seni vuran bir botsa adının önünde rozeti olur.
        line.Alignment = BoxContainer.AlignmentMode.Center;
        line.AddChild(_bot = new BotTag(24));
        line.AddChild(_sub);
        foreach (Control part in new Control[] { _top, _big, line, _bar, _foot }) box.AddChild(part);
    }

    /// <summary>share: çubuğun doluluğu, eksi ise çubuk yok.</summary>
    public void Display(string top, string big, string sub, string foot, Color color, float share = -1f, bool bot = false)
    {
        _bot.Visible = bot;
        if (_shown.Changed((top, big, sub, foot, color)))
        {
            (_top.Text, _big.Text, _sub.Text, _foot.Text) = (top, big, sub, foot);
            _big.AddThemeColorOverride("font_color", color);
            foreach (Label label in new[] { _top, _big, _sub, _foot }) label.Visible = label.Text.Length > 0;
        }
        _bar.Visible = share >= 0f;
        if (share >= 0f && !Mathf.IsEqualApprox(share, _share))
        {
            _share = share;
            _bar.QueueRedraw();
        }
        Visible = true;
    }
}

/// <summary>Can ve mermi panosunun üstündeki kısa uyarı: tuş kapağı ve ne işe yaradığı.</summary>
public partial class KeyHint : PanelContainer
{
    private PanelContainer _cap = null!;
    private Label _key = null!, _text = null!;
    private Shown<(string, string)> _shown;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", Ui.Box(HudLook.Dark, 14));
        SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
        GrowHorizontal = GrowDirection.Both;
        GrowVertical = GrowDirection.Begin;
        HBoxContainer row = Ui.Row(10);
        AddChild(row);
        row.AddChild(_cap = Ui.Cap(_key = Ui.Text("", 21, HudLook.Ink, HorizontalAlignment.Center, Ui.Bold)));
        row.AddChild(_text = Ui.Text("", 23, font: Ui.Bold));
        Visible = false;
    }

    /// <summary>Ekranın altından yüksekliği.</summary>
    public void Rise(float height)
    {
        if (OffsetBottom != -height) OffsetTop = OffsetBottom = -height;
    }

    public void Display(string key, string text)
    {
        if (!_shown.Changed((key, text))) return;
        Visible = text.Length > 0;
        _cap.Visible = key.Length > 0;
        _key.Text = key;
        _text.Text = text;
    }
}

/// <summary>Tab ile açılan skor tablosu. Satırlar bir kez kurulur, sonra yalnızca yazıları değişir.</summary>
public partial class Board : PanelContainer
{
    private const float Wide = 515f, Every = 0.25f; // İki sütun mini haritaya değmez.

    private sealed class Row
    {
        public Control Box = null!;
        public Label Rank = null!, Name = null!, Captures = null!, Kills = null!, Assists = null!, Deaths = null!;
        public BotTag Bot = null!;
        public Shown<(string, int, int, int, int, bool, bool)> State;
        public bool Alive, Me, Used;
    }

    private readonly List<Row>[] _rows = [[], []];
    private readonly Label[] _score = new Label[2];
    private bool Solo => _match.Settings.Solo;
    private Match _match = null!;
    private float _timer;

    public void Setup(Match match) => _match = match;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", Ui.Box(Ui.Surface with { A = 0.92f }, 28, radius: Ui.Round));
        SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        GrowHorizontal = GrowVertical = GrowDirection.Both;
        OffsetTop = OffsetBottom = -72f;
        Visible = false;

        VBoxContainer all = Ui.Column(10);
        AddChild(all);
        HBoxContainer title = Ui.Row(10);
        Label name = Ui.Text(Words.Of("SKOR TABLOSU"), 25, font: Ui.Bold);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.AddChild(name);
        title.AddChild(Ui.Text($"{_match.Settings.ModeName}  –  {HudLook.Goal(_match.Settings)}", 21, Palette.Muted));
        all.AddChild(title);

        HBoxContainer sides = Ui.Row(24);
        all.AddChild(sides);
        (string Title, Color Color, List<Soldier> Soldiers)[] columns = Hud.Sides(_match);
        int rows = _match.Settings.Places / columns.Length;
        for (int i = 0; i < columns.Length; i++) sides.AddChild(BuildSide(i, columns[i].Title, rows));
        if (!_match.CanChangeSides) return;
        var change = new SwitchHint();
        change.Setup(_match);
        all.AddChild(change);
    }

    private VBoxContainer BuildSide(int index, string title, int rows)
    {
        VBoxContainer side = Ui.Column(3);
        var head = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(Wide, 42f) };
        StyleBoxFlat box = Ui.Box(Solo ? new Color(1f, 1f, 1f, 0.12f) : HudLook.Fill((Team)index), 14);
        box.ContentMarginTop = box.ContentMarginBottom = 0f;
        head.AddThemeStyleboxOverride("panel", box);
        HBoxContainer inside = Ui.Row(10);
        Label name = Ui.Text(title, 25, Colors.White, font: Ui.Bold);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        inside.AddChild(name);
        inside.AddChild(_score[index] = Ui.Text("", 32, Colors.White, HorizontalAlignment.Right, Ui.Bold));
        head.AddChild(inside);
        side.AddChild(head);

        Row titles = BuildRow(26f, 18, true);
        (titles.Name.Text, titles.Captures.Text, titles.Kills.Text, titles.Assists.Text, titles.Deaths.Text) = (Words.Of("OYUNCU"), Words.Of("BÖLGE"), Words.Of("ÖLDÜRME"), Words.Of("ASİST"), Words.Of("ÖLÜM"));
        foreach (Label label in new[] { titles.Name, titles.Captures, titles.Kills, titles.Assists, titles.Deaths }) label.AddThemeColorOverride("font_color", Palette.Muted);
        side.AddChild(titles.Box);
        for (int i = 0; i < rows; i++)
        {
            Row row = BuildRow(33f, 22, false);
            _rows[index].Add(row);
            side.AddChild(row.Box);
        }
        return side;
    }

    private Row BuildRow(float height, int size, bool title)
    {
        var row = new Row { Box = new Control { CustomMinimumSize = new Vector2(Wide, height), MouseFilter = MouseFilterEnum.Ignore } };
        Label Cell(float left, float right, HorizontalAlignment align)
        {
            Label label = Ui.Text("", size, null, align);
            label.ClipText = true;
            label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            label.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            label.OffsetLeft = left;
            label.OffsetRight = right - Wide;
            row.Box.AddChild(label);
            return label;
        }
        row.Rank = Cell(10f, 38f, HorizontalAlignment.Center);
        bool zones = _match.Zones.Count > 0;
        row.Name = Cell(48f, zones ? 229f : 281f, HorizontalAlignment.Left);
        row.Box.AddChild(row.Bot = new BotTag(size) { Visible = false });
        row.Captures = Cell(229f, 281f, HorizontalAlignment.Right);
        row.Captures.Visible = zones;
        row.Kills = Cell(281f, 365f, HorizontalAlignment.Right);
        row.Assists = Cell(365f, 437f, HorizontalAlignment.Right);
        row.Deaths = Cell(437f, Wide - 14f, HorizontalAlignment.Right);
        if (!title) row.Box.Draw += () =>
        {
            var all = new Rect2(Vector2.Zero, row.Box.Size);
            Ui.Fill(row.Box, all, row.Me ? Ui.Chosen : new Color(1f, 1f, 1f, row.Used ? 0.055f : 0.02f), Ui.Tiny);
            if (row.Used && !row.Alive) SkullIcon.Paint(row.Box, new Vector2(24f, all.Size.Y * 0.5f), 19f, Palette.Muted.Darkened(0.15f), HudLook.Ink);
        };
        return row;
    }

    /// <summary>Tuş basılıyken her karede çağrılır; yazılar saniyede birkaç kez yenilenir.</summary>
    public void Display(bool show, float delta)
    {
        _timer -= delta;
        if (show && (!Visible || _timer <= 0f))
        {
            _timer = Every;
            (string Title, Color Color, List<Soldier> Soldiers)[] sides = Hud.Sides(_match);
            for (int i = 0; i < sides.Length; i++) Fill(i, sides[i].Soldiers);
        }
        Visible = show;
    }

    private void Fill(int side, List<Soldier> sorted)
    {
        if (!Solo) _score[side].Text = _match.ScoreOf((Team)side).ToString();
        for (int i = 0; i < _rows[side].Count; i++)
        {
            Row row = _rows[side][i];
            Soldier? s = i < sorted.Count ? sorted[i] : null;
            row.Bot.Beside(row.Name, s, 48f);
            if (!row.State.Changed((s?.DisplayName ?? "", s?.Captures ?? -1, s?.Kills ?? -1, s?.Assists ?? -1, s?.Deaths ?? -1, s?.Alive ?? false, s?.IsLocal ?? false))) continue;
            (row.Used, row.Alive, row.Me) = (s is not null, s?.Alive ?? false, s?.IsLocal ?? false);
            row.Rank.Text = row.Alive ? ((Solo ? side * _rows[0].Count : 0) + i + 1).ToString() : "";
            row.Name.Text = s?.DisplayName ?? "";
            row.Captures.Text = s?.Captures.ToString() ?? "";
            row.Kills.Text = s?.Kills.ToString() ?? "";
            row.Assists.Text = s?.Assists.ToString() ?? "";
            row.Deaths.Text = s?.Deaths.ToString() ?? "";
            Color color = !row.Alive ? Palette.Muted.Darkened(0.15f) : row.Me ? Palette.Accent.Lightened(0.4f) : Palette.Text;
            foreach (Label label in new[] { row.Name, row.Captures, row.Kills, row.Assists, row.Deaths }) label.AddThemeColorOverride("font_color", color);
            row.Rank.AddThemeColorOverride("font_color", Palette.Muted);
            row.Box.QueueRedraw();
        }
    }
}
