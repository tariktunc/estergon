using System.Collections.Generic;
using Godot;

namespace KasabaCephesi;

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
    public const float Edge = 44f;
    public const int LowHealth = 30;

    public static readonly Color Dark = new(0.045f, 0.05f, 0.055f, 0.66f);
    public static readonly Color Warn = new("ff5a4a");
    public static readonly Color Cyan = new("47d2fd");
    public static readonly Color Ink = new("15181b");
    private static GradientTexture2D? _fade;

    /// <summary>Üstünde beyaz yazı okunan dolu takım rengi.</summary>
    public static Color Fill(Team team) => team == Team.Blue ? new Color("2b63e6") : new Color("c9333d");
    /// <summary>Koyu zeminde okunan takım rengi.</summary>
    public static Color Name(Team team) => Palette.Of(team).Lightened(0.28f);

    /// <summary>Soldan sağa eriyen beyaz geçiş.</summary>
    public static Texture2D Fade
    {
        get
        {
            if (_fade is not null) return _fade;
            var gradient = new Gradient();
            gradient.SetColor(0, Colors.White);
            gradient.SetColor(1, new Color(1f, 1f, 1f, 0f));
            gradient.SetOffset(0, 0.58f);
            return _fade = new GradientTexture2D { Gradient = gradient, Width = 256, Height = 4 };
        }
    }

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

/// <summary>Bir silahın yandan silueti: kutusuna oranı bozulmadan sığar ve ortalanır. Namlu sağa bakar; flip ile sola.</summary>
public partial class RifleIcon : Control
{
    private readonly bool _flip;
    private readonly Color _color;
    private Vector2[] _points = [], _edge = [];
    private WeaponKind _kind;

    public RifleIcon() : this(WeaponKind.Carbine, 78f) { }

    /// <summary>Gösterilen silah; değişince resim yenilenir.</summary>
    public WeaponKind Kind
    {
        get => _kind;
        set
        {
            if (_kind == value && _points.Length > 0) return;
            _kind = value;
            Vector2[] shape = WeaponShapes.Of(value);
            Vector2 low = shape[0], high = shape[0], box = CustomMinimumSize;
            foreach (Vector2 p in shape) (low, high) = (low.Min(p), high.Max(p));
            float scale = Mathf.Min(box.X / (high.X - low.X), box.Y / (high.Y - low.Y));
            _points = System.Array.ConvertAll(shape, p => box * 0.5f + (p - (low + high) * 0.5f) * new Vector2(_flip ? -scale : scale, scale));
            _edge = [.. _points, _points[0]];
            QueueRedraw();
        }
    }

    public RifleIcon(WeaponKind kind, float width, Color? color = null, bool flip = false, float tall = 0f)
    {
        (_flip, _color) = (flip, color ?? Palette.Text);
        CustomMinimumSize = new Vector2(width, tall > 0f ? tall : width * 0.38f);
        Kind = kind;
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
        on.DrawRect(new Rect2(At(-0.21f, 0.12f), new Vector2(0.42f, 0.32f) * size), color);
        on.DrawCircle(At(-0.16f, -0.04f), size * 0.105f, hole, antialiased: true);
        on.DrawCircle(At(0.16f, -0.04f), size * 0.105f, hole, antialiased: true);
        on.DrawLine(At(-0.07f, 0.26f), At(-0.07f, 0.44f), hole, size * 0.055f);
        on.DrawLine(At(0.07f, 0.26f), At(0.07f, 0.44f), hole, size * 0.055f);
    }
}

/// <summary>Bir takımın dolu skor çubuğu: sayı ortaya bakan uçta, dolgu ortadan dışa doğru büyür.</summary>
public partial class ScoreBar : Control
{
    private const float Cell = 60f;

    private Team _team;
    private int _limit;
    private Label _number = null!, _caption = null!;
    private Shown<int> _score;
    private Shown<string> _name;
    private float _target, _share;

    /// <summary>Çubuğun dış ucundaki ad (Deathmatch'te kimin skoru olduğu).</summary>
    public string Caption
    {
        set { if (_name.Changed(value)) HudLook.Fit(_caption, value, 170f); }
    }

    public void Setup(Team team, int limit, string caption = "")
    {
        _team = team;
        _limit = Mathf.Max(1, limit);
        CustomMinimumSize = new Vector2(270f, 36f);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
        bool blue = team == Team.Blue;
        _number = Ui.Text("0", 31, Colors.White, blue ? HorizontalAlignment.Right : HorizontalAlignment.Left, Ui.Bold);
        _number.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _number.OffsetLeft = 14f;
        _number.OffsetRight = -14f;
        AddChild(_number);
        _caption = HudLook.Soft(Ui.Text("", 21, Colors.White, blue ? HorizontalAlignment.Left : HorizontalAlignment.Right, Ui.Bold), 4);
        _caption.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _caption.OffsetLeft = 12f;
        _caption.OffsetRight = -12f;
        AddChild(_caption);
        Caption = caption;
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
        Color fill = HudLook.Fill(_team);
        float width = Cell + (Size.X - Cell) * _share, x = _team == Team.Blue ? Size.X - width : 0f;
        DrawRect(new Rect2(Vector2.Zero, Size), HudLook.Dark);
        DrawRect(new Rect2(x, 0f, width, Size.Y), fill);
        DrawRect(new Rect2(x, 0f, width, 2f), fill.Lightened(0.25f));
    }
}

/// <summary>Sağ alttaki tek blok: can, şarjör, yedek, silah adı ve silah kartı.</summary>
public partial class Vitals : Control
{
    // Birinci şahıs silahı ekranın %50-80'inde durur; blok onun sağında kalacak kadar dardır.
    private const float Wide = 272f, Tall = 184f, Left = 34f, Line = 122f, Card = 108f;

    private Soldier _me = null!;
    private Label _title = null!, _health = null!, _ammo = null!, _reserve = null!, _name = null!;
    private RifleIcon _gun = null!;
    private GradientTexture2D _shade = null!;
    private Shown<int> _healthShown, _ammoShown, _reserveShown;
    private Shown<bool> _low, _dry, _alive;
    private Shown<(WeaponKind, bool)> _nameShown;
    private Shown<(WeaponKind, int, int, int)> _picture;
    private float _reload = -1f;

    public void Setup(Soldier me) => _me = me;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
        OffsetLeft = -HudLook.Edge - Wide;
        OffsetRight = -HudLook.Edge;
        OffsetTop = -HudLook.Edge - Tall;
        OffsetBottom = -HudLook.Edge;

        // Parlak zeminde yazı okunsun diye arkada kenarsız bir gölge.
        var dim = new Gradient();
        dim.SetColor(0, new Color(0.02f, 0.025f, 0.03f, 0.74f));
        dim.SetColor(1, new Color(0.02f, 0.025f, 0.03f, 0f));
        dim.AddPoint(0.5f, new Color(0.02f, 0.025f, 0.03f, 0.52f));
        _shade = new GradientTexture2D { Gradient = dim, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.62f, 0.5f), FillTo = new Vector2(0.12f, 0.5f), Width = 128, Height = 128 };

        Label Put(string text, int size, Color color, Font font, float right, float baseline, float width, HorizontalAlignment align = HorizontalAlignment.Right)
        {
            Label label = HudLook.Soft(Ui.Text(text, size, color, align, font), 4);
            AddChild(label);
            HudLook.OnLine(label, right - width, baseline, width);
            return label;
        }
        _title = Put(Words.Of("CAN"), 21, HudLook.Cyan, Ui.Semi, Wide, 16f, 200f);
        _health = Put("", 36, Palette.Text, Ui.Semi, Left + 90f, 84f, 60f, HorizontalAlignment.Left);
        _ammo = Put("", 66, Colors.White, Ui.Bold, Wide - 76f, 88f, 80f);
        _reserve = Put("", 36, Palette.Muted, Ui.Semi, Wide, 88f, 90f);
        _name = Put("", 23, Palette.Text, Ui.Semi, Wide, 114f, 200f);

        AddChild(_gun = new RifleIcon(_me.Weapon.Kind, 90f, HudLook.Ink, flip: true, tall: 43f));
        _gun.Position = new Vector2(9f, Line + 14f);
    }

    public override void _Process(double delta)
    {
        int health = Mathf.CeilToInt(_me.Health), ammo = _me.Weapon.Magazine;
        bool low = _me.Alive && health <= HudLook.LowHealth, busy = _me.Alive && _me.Weapon.Reloading;
        if (_healthShown.Changed(health)) _health.Text = health.ToString();
        if (_ammoShown.Changed(ammo)) _ammo.Text = ammo.ToString();
        if (_reserveShown.Changed(_me.Weapon.Reserve)) _reserve.Text = $"/ {_me.Weapon.Reserve}";
        if (_low.Changed(low))
        {
            _title.Text = low ? Words.Of("CAN DÜŞÜK") : Words.Of("CAN");
            _title.AddThemeColorOverride("font_color", low ? HudLook.Warn : HudLook.Cyan);
            _health.AddThemeColorOverride("font_color", low ? HudLook.Warn : Palette.Text);
        }
        if (_alive.Changed(_me.Alive)) Modulate = new Color(1f, 1f, 1f, _me.Alive ? 1f : 0.45f);
        if (_dry.Changed(ammo <= _me.Weapon.LowAmmo)) _ammo.AddThemeColorOverride("font_color", ammo <= _me.Weapon.LowAmmo ? HudLook.Warn : Colors.White);
        if (_nameShown.Changed((_me.Weapon.Kind, busy)))
        {
            _name.Text = busy ? Words.Of("ŞARJÖR DEĞİŞİYOR") : _me.Weapon.Spec.Name;
            _name.AddThemeColorOverride("font_color", busy ? Palette.Accent : Palette.Text);
            _gun.Kind = _me.Weapon.Kind;
        }
        _reload = busy ? _me.Weapon.ReloadShare : -1f;
        if (_picture.Changed((_me.Weapon.Kind, _me.Alive ? health : -1, ammo, busy ? Mathf.FloorToInt(_reload * _me.Weapon.Spec.MagazineSize) : -1))) QueueRedraw();
    }

    public override void _Draw()
    {
        DrawTextureRect(_shade, new Rect2(-90f, -74f, Wide + 90f + HudLook.Edge, Tall + 74f + HudLook.Edge), false);

        // Can çubuğu
        bool low = _me.Alive && _me.Health <= HudLook.LowHealth;
        float share = Mathf.Clamp(_me.Health / Soldier.MaxHealth, 0f, 1f);
        Color life = low ? HudLook.Warn : HudLook.Cyan;
        var bar = new Rect2(Left, 26f, Wide - Left, 8f);
        DrawRect(bar, new Color(0f, 0f, 0f, 0.45f));
        DrawRect(new Rect2(bar.Position - Vector2.One * 3f, new Vector2(bar.Size.X * share + 6f, bar.Size.Y + 6f)), life with { A = 0.16f });
        DrawRect(new Rect2(bar.Position, new Vector2(bar.Size.X * share, bar.Size.Y)), life);
        DrawRect(bar, life with { A = 0.55f }, false, 1f);

        // Artı işareti ve bölme çizgisi
        Color ink = low ? HudLook.Warn : Palette.Text;
        DrawRect(new Rect2(Left + 7f, 61f, 7f, 21f), ink);
        DrawRect(new Rect2(Left, 68f, 21f, 7f), ink);
        DrawRect(new Rect2(Wide - 147f, 53f, 1.5f, 36f), new Color(1f, 1f, 1f, 0.35f));

        // Silah kartı: solda tüfek, sağda şarjördeki her mermi için bir çizgi
        DrawRect(new Rect2(0f, Line, Wide, 4f), Palette.Text);
        DrawRect(new Rect2(0f, Line + 9f, Card, 53f), new Color("e8e5de"));
        DrawRect(new Rect2(Card + 5f, Line + 9f, Wide - Card - 5f, 53f), HudLook.Dark);
        bool busy = _reload >= 0f;
        int full = busy ? Mathf.FloorToInt(_reload * _me.Weapon.Spec.MagazineSize) : _me.Weapon.Magazine;
        Color round = busy ? Palette.Accent : full <= _me.Weapon.LowAmmo ? HudLook.Warn : Palette.Text;
        int size = _me.Weapon.Spec.MagazineSize;
        float step = 141f / size, thick = Mathf.Min(step * 0.6f, 11f);
        for (int i = 0; i < size; i++)
            DrawRect(new Rect2(Card + 14.5f + i * step + (step - thick) * 0.5f, Line + 24f, thick, 23f), i < full ? round : new Color(1f, 1f, 1f, 0.15f));
    }
}

/// <summary>Takım listesinin bir satırı: durum simgesi, ad, canı eksikse ince can çizgisi, ölüyse doğuş sayacı.</summary>
public partial class SquadRow : Control
{
    private static readonly Vector2[] Hex = MakeHex(11f);

    private Soldier _mate = null!;
    private bool _me;
    private Label _name = null!, _note = null!;
    private Shown<string> _nameShown;
    private Shown<int> _noteShown;
    private Shown<(bool, int)> _state;

    private static Vector2[] MakeHex(float radius)
    {
        var points = new Vector2[7];
        for (int i = 0; i < 7; i++) points[i] = Vector2.Up.Rotated(i * Mathf.Pi / 3f) * radius;
        return points;
    }

    public void Setup(Soldier mate, bool me)
    {
        _mate = mate;
        _me = me;
        CustomMinimumSize = new Vector2(232f, 30f);
        MouseFilter = MouseFilterEnum.Ignore;
        HBoxContainer row = Ui.Row(6);
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        row.OffsetLeft = 40f;
        row.OffsetRight = -10f;
        AddChild(row);
        _name = Ui.Text("", 21);
        _name.ClipText = true;
        _name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _note = Ui.Text("", 19, me ? Palette.Accent : Palette.Muted, HorizontalAlignment.Right, Ui.Bold);
        row.AddChild(_name);
        row.AddChild(_note);
    }

    public void Refresh(Match match)
    {
        Visible = _mate.Active;
        if (!_mate.Active) return;
        bool alive = _mate.Alive;
        if (_nameShown.Changed(_mate.DisplayName)) _name.Text = _mate.DisplayName;
        // 0: yaşıyor, artı sayı: yeniden doğuşa kalan saniye
        int wait = alive ? 0 : Mathf.CeilToInt(match.RespawnLeft(_mate));
        if (_noteShown.Changed(wait)) _note.Text = wait > 0 ? wait.ToString() : _me ? Words.Of("SEN") : "";
        if (!_state.Changed((alive, Mathf.CeilToInt(_mate.Health)))) return;
        _name.AddThemeColorOverride("font_color", !alive ? Palette.Muted.Darkened(0.2f) : _me ? Palette.Accent.Lightened(0.35f) : Palette.Text);
        QueueRedraw();
    }

    public override void _Draw()
    {
        bool alive = _mate.Alive;
        Color color = _me ? Palette.Accent : HudLook.Name(_mate.Team), edge = alive ? color : new Color(0.42f, 0.44f, 0.46f);
        DrawRect(new Rect2(Vector2.Zero, Size), alive ? HudLook.Dark : HudLook.Dark with { A = 0.5f });
        if (_me) DrawTextureRect(HudLook.Fade, new Rect2(Vector2.Zero, Size), false, Palette.Accent with { A = 0.16f });
        DrawRect(new Rect2(0f, 0f, 4f, Size.Y), edge);

        var c = new Vector2(22f, Size.Y * 0.5f);
        DrawSetTransform(c);
        if (!alive) SkullIcon.Paint(this, Vector2.Zero, 20f, new Color(0.62f, 0.64f, 0.66f), HudLook.Ink);
        else
        {
            DrawColoredPolygon(Hex[..6], edge);
            DrawPolyline(Hex, edge, 1f, true);
            DrawCircle(new Vector2(0f, -3f), 3.4f, HudLook.Ink, antialiased: true);
            DrawColoredPolygon([new(-5.6f, 6f), new(-4.6f, 2.6f), new(-2.4f, 1.4f), new(2.4f, 1.4f), new(4.6f, 2.6f), new(5.6f, 6f)], HudLook.Ink);
        }
        DrawSetTransform(Vector2.Zero);

        float share = _mate.Health / Soldier.MaxHealth;
        if (!alive || share >= 1f) return;
        DrawRect(new Rect2(4f, Size.Y - 3f, Size.X - 4f, 3f), new Color(0f, 0f, 0f, 0.5f));
        DrawRect(new Rect2(4f, Size.Y - 3f, (Size.X - 4f) * Mathf.Max(0f, share), 3f), _mate.Health <= HudLook.LowHealth ? HudLook.Warn : color);
    }
}

/// <summary>Deathmatch sıralamasının bir satırı: sıra, ad, öldürme sayısı.</summary>
public partial class RankRow : Control
{
    /// <summary>Ekranda görünen satır sayısı.</summary>
    public const int Shown = 4;

    private Label _rank = null!, _name = null!, _kills = null!;
    private Shown<(int, string, int, bool)> _state;
    private bool _me;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(232f, 30f);
        MouseFilter = MouseFilterEnum.Ignore;
        HBoxContainer row = Ui.Row(8);
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        row.OffsetLeft = 12f;
        row.OffsetRight = -12f;
        AddChild(row);
        _rank = Ui.Text("", 20, Palette.Muted, HorizontalAlignment.Right, Ui.Bold);
        _rank.CustomMinimumSize = new Vector2(24f, 0f);
        _name = Ui.Text("", 21);
        _name.ClipText = true;
        _name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _kills = Ui.Text("", 22, null, HorizontalAlignment.Right, Ui.Bold);
        foreach (Label label in new[] { _rank, _name, _kills }) row.AddChild(label);
    }

    public void Display(int rank, Soldier? soldier)
    {
        Visible = soldier is not null;
        if (soldier is null || !_state.Changed((rank, soldier.DisplayName, soldier.Kills, soldier.IsLocal))) return;
        _me = soldier.IsLocal;
        (_rank.Text, _name.Text, _kills.Text) = ($"{rank}.", soldier.DisplayName, soldier.Kills.ToString());
        foreach (Label label in new[] { _name, _kills }) label.AddThemeColorOverride("font_color", _me ? Palette.Accent.Lightened(0.35f) : Palette.Text);
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), HudLook.Dark);
        if (_me) DrawTextureRect(HudLook.Fade, new Rect2(Vector2.Zero, Size), false, Palette.Accent with { A = 0.16f });
        DrawRect(new Rect2(0f, 0f, 4f, Size.Y), _me ? Palette.Accent : Palette.Red);
    }
}

/// <summary>Sol üstteki olay akışı: kim kimi vurdu. Satırlar baştan kurulur, sırayla yeniden kullanılır.</summary>
public partial class KillFeed : VBoxContainer
{
    private const int Rows = 6;
    private const float Stay = 6f, FadeTime = 0.5f, NameWidth = 150f;

    private sealed class Row
    {
        public PanelContainer Box = null!;
        public Label Attacker = null!, Victim = null!, Fell = null!;
        public RifleIcon Gun = null!;
        public SkullIcon Head = null!;
        public Color Edge;
        public bool Mine;
        public float Left;
    }

    private readonly List<Row> _rows = [];

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 2);
        for (int i = 0; i < Rows; i++) _rows.Add(Build());
    }

    private Row Build()
    {
        var row = new Row { Box = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, Visible = false, CustomMinimumSize = new Vector2(350f, 30f), SizeFlagsHorizontal = SizeFlags.ShrinkBegin } };
        row.Box.AddThemeStyleboxOverride("panel", new StyleBoxEmpty { ContentMarginLeft = 16f, ContentMarginRight = 90f });
        row.Box.Draw += () =>
        {
            Vector2 s = row.Box.Size;
            row.Box.DrawTextureRect(HudLook.Fade, new Rect2(Vector2.Zero, s), false, row.Mine ? new Color(0.17f, 0.09f, 0.03f, 0.86f) : HudLook.Dark with { A = 0.74f });
            row.Box.DrawRect(new Rect2(0f, 0f, 4f, s.Y), row.Edge);
        };
        HBoxContainer line = Ui.Row(10);
        row.Box.AddChild(line);
        line.AddChild(row.Attacker = HudLook.Soft(Ui.Text("", 21), 3));
        line.AddChild(row.Gun = new RifleIcon(WeaponKind.Carbine, 56f));
        line.AddChild(row.Head = new SkullIcon(21f, Palette.Accent));
        line.AddChild(row.Victim = HudLook.Soft(Ui.Text("", 21), 3));
        line.AddChild(row.Fell = Ui.Text(Words.Of("düştü"), 21, Palette.Muted));
        AddChild(row.Box);
        return row;
    }

    public void Add(DamageInfo info)
    {
        Row row = _rows[0];
        _rows.RemoveAt(0);
        _rows.Add(row);
        MoveChild(row.Box, Rows - 1);

        bool alone = info.Attacker == info.Victim; // Haritadan düşen
        Write(row.Attacker, info.Attacker);
        Write(row.Victim, info.Victim);
        row.Attacker.Visible = row.Gun.Visible = !alone;
        row.Gun.Kind = info.Attacker.Weapon.Kind;
        row.Head.Visible = info.Headshot && !alone;
        row.Fell.Visible = alone;
        row.Mine = info.Attacker.IsLocal || info.Victim.IsLocal;
        row.Edge = row.Mine ? Palette.Accent : Palette.Of(info.Attacker.Team);
        row.Left = Stay;
        row.Box.Modulate = Colors.White;
        row.Box.Visible = true;
        row.Box.QueueRedraw();
    }

    private static void Write(Label label, Soldier soldier)
    {
        HudLook.Fit(label, soldier.DisplayName, NameWidth);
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

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", Ui.Box(new Color(0.035f, 0.045f, 0.055f, 0.66f), 34, new Color(1f, 1f, 1f, 0.12f)));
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
            var line = new Rect2(0f, 8f, _bar.Size.X, 5f);
            _bar.DrawRect(line, new Color(1f, 1f, 1f, 0.16f));
            _bar.DrawRect(line with { Size = new Vector2(line.Size.X * _share, line.Size.Y) }, Palette.Accent);
        };
        _foot = Ui.Text("", 22, Palette.Muted, HorizontalAlignment.Center);
        foreach (Control part in new Control[] { _top, _big, _sub, _bar, _foot }) box.AddChild(part);
    }

    public override void _Draw() => Ui.Corners(this, Palette.Text, 18f);

    /// <summary>share: çubuğun doluluğu, eksi ise çubuk yok.</summary>
    public void Display(string top, string big, string sub, string foot, Color color, float share = -1f)
    {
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

/// <summary>Alt ortadaki kısa uyarı: tuş kapağı ve ne işe yaradığı.</summary>
public partial class KeyHint : PanelContainer
{
    private PanelContainer _cap = null!;
    private Label _key = null!, _text = null!;
    private Shown<(string, string)> _shown;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", Ui.Box(HudLook.Dark, 12, new Color(1f, 1f, 1f, 0.12f)));
        SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
        GrowHorizontal = GrowDirection.Both;
        GrowVertical = GrowDirection.Begin;
        OffsetTop = OffsetBottom = -150f;
        HBoxContainer row = Ui.Row(10);
        AddChild(row);
        _cap = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        StyleBoxFlat box = Ui.Box(Palette.Text, 9);
        box.ContentMarginTop = box.ContentMarginBottom = 0f;
        box.SetCornerRadiusAll(3);
        _cap.AddThemeStyleboxOverride("panel", box);
        _cap.AddChild(_key = Ui.Text("", 21, HudLook.Ink, HorizontalAlignment.Center, Ui.Bold));
        row.AddChild(_cap);
        row.AddChild(_text = Ui.Text("", 23, Palette.Accent, font: Ui.Bold));
        Visible = false;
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

/// <summary>
/// Alt ortadaki üç silah kartı. Yalnız silahın değiştirilebildiği ya da beklendiği anlarda görünür:
/// maç öncesinde, ölüyken ve kendi doğuş bölgesinde.
/// </summary>
public partial class WeaponStrip : HBoxContainer
{
    private const float Wide = 176f, Tall = 98f;

    private readonly List<Control> _cards = [];
    private Shown<WeaponKind> _chosen;
    private float _glow;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 8);
        SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
        GrowHorizontal = GrowDirection.Both;
        GrowVertical = GrowDirection.Begin;
        OffsetTop = OffsetBottom = -HudLook.Edge;
        Visible = false;
        foreach (WeaponSpec gun in Arsenal.All) AddChild(Build(gun));
    }

    private Control Build(WeaponSpec gun)
    {
        var card = new Control { CustomMinimumSize = new Vector2(Wide, Tall), MouseFilter = MouseFilterEnum.Ignore };
        Label name = Ui.Text(gun.Name, 21, font: Ui.Bold), hint = Ui.Text(Words.Of(gun.Hint), 17, new Color("c4c8cb"), HorizontalAlignment.Center);
        Label key = Ui.Text(((int)gun.Kind + 1).ToString(), 19, HudLook.Ink, HorizontalAlignment.Center, Ui.Bold);
        var icon = new RifleIcon(gun.Kind, 112f, tall: 36f);
        foreach (Control part in new Control[] { name, hint, key, icon }) card.AddChild(part);
        HudLook.OnLine(name, 10f, 22f, 130f);
        HudLook.OnLine(hint, 0f, 90f, Wide);
        HudLook.OnLine(key, Wide - 29f, 21.5f, 20f);
        icon.Position = new Vector2((Wide - 112f) * 0.5f, 37f);
        card.Draw += () =>
        {
            bool on = GameSettings.Weapon == gun.Kind;
            var all = new Rect2(Vector2.Zero, card.Size);
            card.DrawRect(all, on ? new Color(0.30f, 0.16f, 0.05f, 0.90f) : new Color(0.045f, 0.05f, 0.055f, 0.76f));
            card.DrawRect(new Rect2(0f, 30f, all.Size.X, 2f), on ? Palette.Accent : new Color(1f, 1f, 1f, 0.38f));
            card.DrawRect(all, on ? Palette.Accent : new Color(1f, 1f, 1f, 0.16f), false, on ? 2f : 1f);
            card.DrawRect(new Rect2(Wide - 29f, 5f, 20f, 20f), on ? Palette.Accent : Palette.Text);
        };
        _cards.Add(card);
        return card;
    }

    public void Display(bool show, float delta)
    {
        float glow = Mathf.MoveToward(_glow, show ? 1f : 0f, delta * 6f);
        if (glow != _glow)
        {
            Visible = glow > 0f;
            Modulate = new Color(1f, 1f, 1f, _glow = glow);
        }
        if (Visible && _chosen.Changed(GameSettings.Weapon)) foreach (Control card in _cards) card.QueueRedraw();
    }
}

/// <summary>Tab ile açılan skor tablosu. Satırlar bir kez kurulur, sonra yalnızca yazıları değişir.</summary>
public partial class Board : PanelContainer
{
    private const float Wide = 420f, Every = 0.25f;

    private sealed class Row
    {
        public Control Box = null!;
        public Label Rank = null!, Name = null!, Captures = null!, Kills = null!, Deaths = null!;
        public Shown<(string, int, int, int, bool, bool)> State;
        public Color Edge;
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
        AddThemeStyleboxOverride("panel", Ui.Box(new Color(0.03f, 0.04f, 0.05f, 0.88f), 28, Palette.Line));
        SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        GrowHorizontal = GrowVertical = GrowDirection.Both;
        OffsetTop = OffsetBottom = -72f;
        Visible = false;

        VBoxContainer all = Ui.Column(10);
        AddChild(all);
        HBoxContainer title = Ui.Row(10);
        Label name = Ui.Text(Words.Of("SKOR TABLOSU"), 25, Palette.Accent, font: Ui.Bold);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.AddChild(name);
        title.AddChild(Ui.Text($"{_match.Settings.ModeName}  –  {HudLook.Goal(_match.Settings)}", 21, Palette.Muted));
        all.AddChild(title);

        HBoxContainer sides = Ui.Row(24);
        all.AddChild(sides);
        (string Title, Color Color, List<Soldier> Soldiers)[] columns = Hud.Sides(_match);
        int rows = _match.Settings.Places / columns.Length;
        for (int i = 0; i < columns.Length; i++) sides.AddChild(BuildSide(i, columns[i].Title, rows));
    }

    public override void _Draw() => Ui.Corners(this, Palette.Text, 20f);

    private VBoxContainer BuildSide(int index, string title, int rows)
    {
        VBoxContainer side = Ui.Column(3);
        var head = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(Wide, 42f) };
        StyleBoxFlat box = Ui.Box(Solo ? new Color("9c5410") : HudLook.Fill((Team)index), 14);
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
        (titles.Name.Text, titles.Captures.Text, titles.Kills.Text, titles.Deaths.Text) = (Words.Of("OYUNCU"), Words.Of("BÖLGE"), Words.Of("ÖLDÜRME"), Words.Of("ÖLÜM"));
        foreach (Label label in new[] { titles.Name, titles.Captures, titles.Kills, titles.Deaths }) label.AddThemeColorOverride("font_color", Palette.Muted);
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
        row.Name = Cell(48f, zones ? 204f : 256f, HorizontalAlignment.Left);
        row.Captures = Cell(204f, 256f, HorizontalAlignment.Right);
        row.Captures.Visible = zones;
        row.Kills = Cell(256f, 340f, HorizontalAlignment.Right);
        row.Deaths = Cell(340f, Wide - 14f, HorizontalAlignment.Right);
        if (!title) row.Box.Draw += () =>
        {
            var all = new Rect2(Vector2.Zero, row.Box.Size);
            row.Box.DrawRect(all, row.Me ? new Color(0.36f, 0.19f, 0.05f, 0.75f) : new Color(1f, 1f, 1f, row.Used ? 0.055f : 0.02f));
            if (!row.Used) return;
            row.Box.DrawRect(all with { Size = new Vector2(3f, all.Size.Y) }, row.Me ? Palette.Accent : row.Edge);
            if (!row.Alive) SkullIcon.Paint(row.Box, new Vector2(24f, all.Size.Y * 0.5f), 19f, Palette.Muted.Darkened(0.15f), HudLook.Ink);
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
            if (!row.State.Changed((s?.DisplayName ?? "", s?.Captures ?? -1, s?.Kills ?? -1, s?.Deaths ?? -1, s?.Alive ?? false, s?.IsLocal ?? false))) continue;
            (row.Used, row.Alive, row.Me) = (s is not null, s?.Alive ?? false, s?.IsLocal ?? false);
            row.Edge = s is null ? Palette.Muted : Palette.Of(s.Team);
            row.Rank.Text = row.Alive ? ((Solo ? side * _rows[0].Count : 0) + i + 1).ToString() : "";
            row.Name.Text = s?.DisplayName ?? "";
            row.Captures.Text = s?.Captures.ToString() ?? "";
            row.Kills.Text = s?.Kills.ToString() ?? "";
            row.Deaths.Text = s?.Deaths.ToString() ?? "";
            Color color = !row.Alive ? Palette.Muted.Darkened(0.15f) : row.Me ? Palette.Accent.Lightened(0.4f) : Palette.Text;
            foreach (Label label in new[] { row.Name, row.Captures, row.Kills, row.Deaths }) label.AddThemeColorOverride("font_color", color);
            row.Rank.AddThemeColorOverride("font_color", Palette.Muted);
            row.Box.QueueRedraw();
        }
    }
}
