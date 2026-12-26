using System.Collections.Generic;
using System.Linq;
using Godot;

namespace KasabaCephesi;

/// <summary>Maç içi ekran: parçaları yerleştirir ve maçın açık verileriyle besler. Parçalar HudParts.cs'te.</summary>
public partial class Hud : Control
{
    private Match _match = null!;
    private Net? _net;
    private ScoreBar _blue = null!, _red = null!;
    private Label _time = null!, _link = null!;
    private KillFeed _feed = null!;
    private Notice _notice = null!;
    private KeyHint _hint = null!;
    private WeaponStrip _weapons = null!;
    private ZoneMarks _marks = null!;
    private CaptureBar? _capture;
    private ZoneNews? _news;
    private Board _board = null!;
    private TextureRect _hurt = null!;
    private PanelContainer _linkBox = null!;
    private readonly List<SquadRow> _squad = [];
    private readonly List<RankRow> _ranks = [];
    private float _rankTimer;
    private Shown<int> _timeShown;
    private Shown<bool> _hurry;
    private Shown<(int, string)> _linkShown;
    private Shown<int> _hurtShown;
    private Shown<WeaponKind> _chosen, _held;
    private string _goal = "", _nextGun = "";
    private float _hurtAlpha, _beat, _nextLeft;
    private DamageInfo? _death; // Yerel oyuncuyu son vuran

    public void Setup(Match match, Net? net = null)
    {
        _match = match;
        _net = net;
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        Theme = Ui.Theme;

        var edge = new Gradient();
        edge.SetColor(0, new Color(0.6f, 0.02f, 0f, 0f));
        edge.SetColor(1, new Color(0.6f, 0.02f, 0f, 0.9f));
        edge.SetOffset(0, 0.45f);
        _hurt = new TextureRect
        {
            Texture = new GradientTexture2D { Gradient = edge, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 1f), Width = 128, Height = 128 },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Modulate = new Color(1f, 1f, 1f, 0f), MouseFilter = MouseFilterEnum.Ignore,
        };
        _hurt.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_hurt);

        _marks = new ZoneMarks();
        _marks.Setup(_match);
        AddChild(_marks);
        var reticle = new Reticle();
        reticle.Setup(_match);
        AddChild(reticle);

        BuildScore();
        BuildLink();
        _feed = new KillFeed();
        _feed.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        _feed.OffsetLeft = HudLook.Edge;
        _feed.OffsetTop = 104f;
        AddChild(_feed);
        if (_match.LocalSoldier is { } me)
        {
            BuildLeft(me);
            var vitals = new Vitals();
            vitals.Setup(me);
            AddChild(vitals);
        }
        AddChild(_weapons = new WeaponStrip());
        AddChild(_hint = new KeyHint());
        AddChild(_notice = new Notice());
        _board = new Board();
        _board.Setup(_match);
        AddChild(_board);
        _goal = _match.Settings.Mode switch
        {
            GameMode.Conquest => Words.Of("Bölgeleri ele geçir, {0} puana ulaş", _match.Settings.ScoreLimit),
            GameMode.Deathmatch => Words.Of("Herkes rakibin! Hedef {0} öldürme", _match.Settings.ScoreLimit),
            _ => Words.Of("{0} skora ilk ulaşan takım kazanır", _match.Settings.ScoreLimit),
        };
        _chosen.Changed(GameSettings.Weapon);
        _match.Damaged += OnDamaged;
        _match.ZoneChanged += OnZone;
    }

    public override void _ExitTree()
    {
        _match.Damaged -= OnDamaged;
        _match.ZoneChanged -= OnZone;
    }

    private void BuildScore()
    {
        VBoxContainer top = Ui.Column(5);
        top.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop);
        top.GrowHorizontal = GrowDirection.Both;
        top.OffsetTop = 28f;
        AddChild(top);
        HBoxContainer row = Ui.Row(10);
        row.Alignment = BoxContainer.AlignmentMode.Center;
        top.AddChild(row);

        int limit = _match.Settings.ScoreLimit;
        _blue = new ScoreBar();
        _blue.Setup(Team.Blue, limit, _match.Settings.Solo ? Words.Of("SEN") : "");
        _red = new ScoreBar();
        _red.Setup(Team.Red, limit);
        bool zones = _match.Zones.Count > 0;
        PanelContainer clock = zones ? new PanelContainer() : Ui.Panel(10);
        clock.MouseFilter = MouseFilterEnum.Ignore;
        _time = Ui.Text("", zones ? 28 : 31, null, HorizontalAlignment.Center, Ui.Bold);
        _time.CustomMinimumSize = new Vector2(84f, 0f);
        clock.AddChild(_time);
        string mode = _match.Settings.ModeName, goal = HudLook.Goal(_match.Settings);
        if (!zones)
        {
            foreach (Control c in new Control[] { _blue, clock, _red }) row.AddChild(c);
            top.AddChild(HudLook.Soft(Ui.Text($"{mode}  –  {goal}", 24, null, HorizontalAlignment.Center)));
            return;
        }

        // Kapmaca: çubukların arasında bölge rozetleri; süre altta, tür adı ile hedefin arasında.
        row.AddChild(_blue);
        foreach (Zone zone in _match.Zones) row.AddChild(new ZoneBadge(zone, 22f));
        row.AddChild(_red);
        StyleBoxFlat box = Ui.Box(HudLook.Dark, 4);
        box.ContentMarginTop = box.ContentMarginBottom = 0f;
        clock.AddThemeStyleboxOverride("panel", box);
        HBoxContainer line = Ui.Row(14);
        line.Alignment = BoxContainer.AlignmentMode.Center;
        top.AddChild(line);
        foreach (Control c in new Control[] { HudLook.Soft(Ui.Text(mode, 24, null, HorizontalAlignment.Right)), clock, HudLook.Soft(Ui.Text(goal, 24)) })
        {
            if (c is Label) c.CustomMinimumSize = new Vector2(180f, 0f); // İki yan eş: süre tam ortada kalır.
            line.AddChild(c);
        }
        top.AddChild(_capture = new CaptureBar());
        top.AddChild(_news = new ZoneNews());
    }

    /// <summary>Sağ üst: oda sahibinde oda kodu, konukta gecikme.</summary>
    private void BuildLink()
    {
        _linkBox = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        StyleBoxFlat box = Ui.Box(HudLook.Dark, 12);
        box.ContentMarginTop = box.ContentMarginBottom = 2f;
        _linkBox.AddThemeStyleboxOverride("panel", box);
        _linkBox.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight);
        _linkBox.GrowHorizontal = GrowDirection.Begin;
        _linkBox.OffsetLeft = _linkBox.OffsetRight = -HudLook.Edge;
        _linkBox.OffsetTop = 34f;
        _linkBox.AddChild(_link = Ui.Text("", 20, Palette.Muted, HorizontalAlignment.Right));
        AddChild(_linkBox);
    }

    private void BuildLeft(Soldier me)
    {
        const float side = 214f;
        var map = new Minimap();
        map.Setup(_match);
        map.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft);
        map.OffsetLeft = HudLook.Edge;
        map.OffsetRight = HudLook.Edge + side;
        map.OffsetTop = -HudLook.Edge - side;
        map.OffsetBottom = -HudLook.Edge;
        AddChild(map);

        VBoxContainer list = Ui.Column(3);
        list.Alignment = BoxContainer.AlignmentMode.End;
        list.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft);
        list.GrowVertical = GrowDirection.Begin;
        list.OffsetLeft = HudLook.Edge + side + 26f;
        list.OffsetTop = list.OffsetBottom = -HudLook.Edge;
        AddChild(list);
        if (_match.Settings.Solo)
        {
            for (int i = 0; i < Mathf.Min(RankRow.Shown, _match.Settings.Places); i++)
            {
                var rank = new RankRow();
                list.AddChild(rank);
                _ranks.Add(rank);
            }
            return;
        }
        foreach (Soldier mate in _match.Soldiers.Where(s => s.Team == me.Team))
        {
            var row = new SquadRow();
            row.Setup(mate, mate == me);
            list.AddChild(row);
            _squad.Add(row);
        }
    }

    public override void _Process(double delta)
    {
        // Maç kapanırken askerler ağaçtan çıkmış olabilir.
        if (!Visible || !IsInstanceValid(_match) || !_match.IsInsideTree()) return;
        float dt = (float)delta;
        _blue.Display(_match.ScoreOf(Team.Blue));
        _red.Display(_match.ScoreOf(Team.Red));
        Standings(dt);
        int seconds = Mathf.Max(0, Mathf.CeilToInt(_match.TimeLeft));
        if (_timeShown.Changed(seconds)) _time.Text = $"{seconds / 60}:{seconds % 60:00}";
        if (_hurry.Changed(seconds <= 30)) _time.AddThemeColorOverride("font_color", seconds <= 30 ? HudLook.Warn : Palette.Text);
        Link();

        bool table = !_match.Over && Input.IsActionPressed("tablo");
        if (_match.LocalSoldier is { } me)
        {
            foreach (SquadRow row in _squad) row.Refresh(_match);
            bool swap = _match.CanSwapWeapon(me);
            _weapons.Display(!table && !_match.Over && (swap || !me.Alive), dt);
            if (_chosen.Changed(GameSettings.Weapon) && me.Alive && !swap) (_nextGun, _nextLeft) = (Words.Of("SONRAKİ DOĞUŞTA: {0}", Arsenal.Of(GameSettings.Weapon).Name), 2.6f);
            _nextLeft = _held.Changed(me.Weapon.Kind) || !me.Alive ? 0f : _nextLeft - dt;
            Hint(me);
            Pain(me, dt);
        }
        _marks.Covered = table;
        _capture?.Display(_match, _match.LocalSoldier, table);
        _board.Display(table, dt);
        _feed.Visible = !table;
        Announce(table);
    }

    /// <summary>Deathmatch sıralaması: ilk üç ve sen; sen de ilk üçteysen ilk dört.</summary>
    private void Standings(float dt)
    {
        _rankTimer -= dt;
        if (!_match.Settings.Solo || _rankTimer > 0f) return;
        _rankTimer = 0.2f;
        _red.Caption = _match.Rival?.DisplayName ?? "";
        List<Soldier> sorted = [.. _match.Ranked];
        int mine = sorted.FindIndex(s => s.IsLocal);
        for (int i = 0; i < _ranks.Count; i++)
        {
            int place = i == _ranks.Count - 1 && mine > i ? mine : i;
            _ranks[i].Display(place + 1, place < sorted.Count ? sorted[place] : null);
        }
    }

    private void Link()
    {
        bool online = _net is { Active: true }, host = online && _net!.IsHost;
        if (!_linkShown.Changed((host ? -1 : online ? _net!.Ping : -2, host ? _net!.RoomCode : ""))) return;
        _linkBox.Visible = online;
        _link.Text = !online ? "" : host ? Words.Of("ODA  {0}", _net!.RoomCode) : Words.Of("GECİKME  {0} ms", _net!.Ping);
    }

    private void Hint(Soldier me)
    {
        Weapon gun = me.Weapon;
        if (_nextLeft > 0f) _hint.Display("", _nextGun);
        else if (!me.Alive || _match.Over || gun.Reloading || gun.Magazine > gun.LowAmmo) _hint.Display("", "");
        else if (gun.Reserve > 0 || gun.InfiniteReserve) _hint.Display("R", Words.Of("ŞARJÖR DEĞİŞTİR"));
        else _hint.Display("", gun.Magazine > 0 ? Words.Of("SON MERMİLER") : Words.Of("MERMİ BİTTİ"));
    }

    /// <summary>Vurulunca parlayan, can düşükken hafifçe atan kırmızı çerçeve.</summary>
    private void Pain(Soldier me, float dt)
    {
        _hurtAlpha = Mathf.MoveToward(_hurtAlpha, 0f, dt * 0.9f);
        _beat = Mathf.PosMod(_beat + dt * 4.5f, Mathf.Tau);
        float low = me.Alive && me.Health <= HudLook.LowHealth ? 0.42f + 0.12f * Mathf.Sin(_beat) : 0f;
        int alpha = Mathf.RoundToInt(Mathf.Max(_hurtAlpha, low) * 255f);
        if (_hurtShown.Changed(alpha)) _hurt.Modulate = new Color(1f, 1f, 1f, alpha / 255f);
    }

    private void Announce(bool covered)
    {
        Soldier? me = _match.LocalSoldier;
        if (me is { Alive: true }) _death = null;
        if (covered || _match.Over || me is null || (me.Alive && _match.Warmup <= 0f))
        {
            _notice.Visible = false;
            return;
        }
        if (_match.Warmup > 0f)
        {
            _notice.Display(Words.Of("MAÇ BAŞLIYOR"), Mathf.CeilToInt(_match.Warmup).ToString(), _goal, "", Palette.Text);
            return;
        }
        float left = _match.RespawnLeft(me);
        string foot = left > 0f ? Words.Of("Yeniden doğuş: {0}", Mathf.CeilToInt(left)) : Words.Of("Birazdan doğacaksın");
        float share = left > 0f ? Mathf.Clamp(1f - left / _match.RespawnTime, 0f, 1f) : -1f;
        if (_death is not { } hit) _notice.Display("", Words.Of("HAZIRLAN"), "", foot, Palette.Text, share);
        else if (hit.Attacker == hit.Victim) _notice.Display("", Words.Of("DÜŞTÜN"), "", foot, HudLook.Warn, share);
        else _notice.Display("", Words.Of("VURULDUN"), Words.Of(hit.Headshot ? "{0} seni kafadan vurdu" : "{0} seni vurdu", hit.Attacker.DisplayName), foot, HudLook.Warn, share);
    }

    private void OnDamaged(DamageInfo info)
    {
        if (info.Victim.IsLocal)
        {
            _hurtAlpha = Mathf.Min(0.72f, _hurtAlpha + 0.36f);
            if (info.Fatal) _death = info;
        }
        if (info.Fatal) _feed.Add(info);
    }

    private void OnZone(ZoneChange change) => _news?.Add(change, _match.ViewTeam);

    /// <summary>Maç sonundaki tablo: iki takım yan yana; Deathmatch'te tek sıralama, sekiz kişiden sonrası yan sütunda.</summary>
    public static void FillTable(Match match, GridContainer grid, int size = 21, float wide = 200f)
    {
        foreach (Node child in grid.GetChildren())
        {
            grid.RemoveChild(child);
            child.QueueFree();
        }
        Label Cell(string text, float width, Color color, bool number = false)
        {
            Label label = Ui.Text(text, size, color, number ? HorizontalAlignment.Right : HorizontalAlignment.Left);
            label.CustomMinimumSize = new Vector2(width, 0f);
            return label;
        }
        bool zones = match.Zones.Count > 0;
        (string Title, Color Color, List<Soldier> Soldiers)[] sides = Sides(match);
        grid.Columns = sides.Length * (zones ? 5 : 4) - 1;
        for (int side = 0; side < sides.Length; side++)
        {
            if (side > 0) grid.AddChild(Cell("", 6f, Palette.Muted)); // İki sütunun arası
            grid.AddChild(Cell(sides[side].Title, wide, sides[side].Color));
            if (zones) grid.AddChild(Cell(Words.Of("BÖLGE"), 56f, Palette.Muted, true));
            grid.AddChild(Cell(Words.Of("ÖLDÜRME"), 78f, Palette.Muted, true));
            grid.AddChild(Cell(Words.Of("ÖLÜM"), 52f, Palette.Muted, true));
        }
        for (int i = 0; i < sides.Max(s => s.Soldiers.Count); i++)
        for (int side = 0; side < sides.Length; side++)
        {
            List<Soldier> column = sides[side].Soldiers;
            Soldier? soldier = i < column.Count ? column[i] : null;
            if (side > 0) grid.AddChild(Cell("", 6f, Palette.Muted));
            Color color = soldier is null ? Palette.Muted : soldier.IsLocal ? Palette.Accent.Lightened(0.25f) : soldier.Alive || match.Over ? Palette.Text : Palette.Muted.Darkened(0.25f);
            string rank = match.Settings.Solo ? $"{side * column.Count + i + 1}.  " : "";
            grid.AddChild(Cell(soldier is null ? "" : rank + soldier.DisplayName, wide, color));
            if (zones) grid.AddChild(Cell(soldier?.Captures.ToString() ?? "", 56f, color, true));
            grid.AddChild(Cell(soldier?.Kills.ToString() ?? "", 78f, color, true));
            grid.AddChild(Cell(soldier?.Deaths.ToString() ?? "", 52f, color, true));
        }
    }

    /// <summary>Tabloların sütunları: iki takım ya da Deathmatch sıralaması (sekiz kişiden sonrası ikinci sütunda).</summary>
    public static (string Title, Color Color, List<Soldier> Soldiers)[] Sides(Match match)
    {
        if (!match.Settings.Solo) return [.. new[] { Team.Blue, Team.Red }.Select(t => (Words.Of("{0} TAKIM", Palette.NameOf(t)), Palette.Of(t), match.Ranked.Where(s => s.Team == t).ToList()))];
        int places = match.Settings.Places, rows = places > 8 ? places / 2 : places;
        return [.. Enumerable.Range(0, places / rows).Select(i => ($"{i * rows + 1} – {(i + 1) * rows}", Palette.Accent, match.Ranked.Skip(i * rows).Take(rows).ToList()))];
    }
}

/// <summary>Sol alttaki mini harita: koyu zeminde ince çizgili yapılar. Oyuncunun baktığı yön hep yukarıdadır.</summary>
public partial class Minimap : Control
{
    private const float PixelsPerMeter = 3.3f, SeenFor = 1.6f;
    private const int Cells = 4; // Yapı alanlarını bulurken metre başına hücre

    private static readonly Vector2[] Arrow = [new(0f, -9f), new(6.5f, 7f), new(0f, 3.5f), new(-6.5f, 7f)];
    private static readonly Vector2[] ArrowEdge = [.. Arrow, Arrow[0]];
    private static readonly Color Road = new("24272a"), Block = new("34383b"), Cover = new("5d6163"), Outline = new("c3c6c6");

    private readonly Vector2[] _cone = new Vector2[8];
    private readonly Color[] _coneColors = new Color[8];
    private float[] _seen = [];
    private Match _match = null!;
    private Control _ground = null!, _marks = null!;
    private ImageTexture _blocks = null!;

    public void Setup(Match match) => _match = match;

    public override void _Ready()
    {
        ClipContents = true;
        MouseFilter = MouseFilterEnum.Ignore;
        _seen = new float[_match.Soldiers.Count];
        _blocks = Buildings(_match.Map);
        _ground = new Control { MouseFilter = MouseFilterEnum.Ignore };
        _ground.Draw += DrawGround;
        AddChild(_ground);
        _marks = new Control { MouseFilter = MouseFilterEnum.Ignore };
        _marks.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _marks.Draw += DrawMarks;
        AddChild(_marks);
        _match.ShotFired += OnShot;
    }

    public override void _ExitTree() => _match.ShotFired -= OnShot;

    /// <summary>Rakip yalnızca ateş edince kısa süre haritada görünür.</summary>
    private void OnShot(ShotInfo shot)
    {
        if (shot.Shooter.Id < _seen.Length) _seen[shot.Shooter.Id] = SeenFor;
    }

    /// <summary>
    /// Sokakların dışında kalan her yer yapıdır: yol ağının doğuş noktalarına bağlı kısmı, askerin duvara bıraktığı
    /// pay kadar genişletilir; lamba direği gibi küçük boşluklar kapanır. Harita değişirse kendiliğinden uyar.
    /// </summary>
    private static ImageTexture Buildings(TownMap map)
    {
        const int pad = 2, small = 2; // Yarım metre ajan payı; bir metreye kadar delikler dolar
        int w = (int)(TownMap.HalfX * 2f * Cells), h = (int)(TownMap.HalfZ * 2f * Cells);
        var walk = new bool[w * h];
        Vector3[] points = map.Walkable.GetVertices();
        for (int p = 0; p < map.Walkable.GetPolygonCount(); p++)
        {
            Vector2[] shape = [.. map.Walkable.GetPolygon(p).Select(i => (new Vector2(points[i].X, points[i].Z) + new Vector2(TownMap.HalfX, TownMap.HalfZ)) * Cells)];
            float turn = 0f;
            for (int i = 0; i < shape.Length; i++) turn += shape[i].Cross(shape[(i + 1) % shape.Length]);
            for (int y = Mathf.Max(0, (int)shape.Min(v => v.Y)); y < Mathf.Min(h, shape.Max(v => v.Y)); y++)
            for (int x = Mathf.Max(0, (int)shape.Min(v => v.X)); x < Mathf.Min(w, shape.Max(v => v.X)); x++)
            {
                bool inside = true;
                for (int i = 0; i < shape.Length && inside; i++)
                    inside = (shape[(i + 1) % shape.Length] - shape[i]).Cross(new Vector2(x + 0.5f, y + 0.5f) - shape[i]) * turn >= -0.5f * Mathf.Abs(turn);
                if (inside) walk[y * w + x] = true;
            }
        }
        var open = new bool[w * h];
        var todo = new Stack<int>();
        void Visit(int x, int y)
        {
            if (x < 0 || y < 0 || x >= w || y >= h || open[y * w + x] || !walk[y * w + x]) return;
            open[y * w + x] = true;
            todo.Push(y * w + x);
        }
        foreach (Team team in new[] { Team.Blue, Team.Red })
        foreach (Vector3 spot in map.SpawnsOf(team)) Visit((int)((spot.X + TownMap.HalfX) * Cells), (int)((spot.Z + TownMap.HalfZ) * Cells));
        while (todo.TryPop(out int i))
        {
            int x = i % w, y = i / w;
            Visit(x - 1, y);
            Visit(x + 1, y);
            Visit(x, y - 1);
            Visit(x, y + 1);
        }
        bool[] closed = Grow([.. Grow(open, w, h, pad + small).Select(o => !o)], w, h, small), edge = Grow([.. closed.Select(c => !c)], w, h, 1);
        var image = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        for (int i = 0; i < closed.Length; i++)
            if (closed[i]) image.SetPixel(i % w, i / w, edge[i] ? Outline.Lerp(Block, 0.35f) : Block);
        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>İşaretli alanı her yöne by hücre genişletir (önce satır, sonra sütun boyunca).</summary>
    private static bool[] Grow(bool[] from, int w, int h, int by)
    {
        bool[] Pass(bool[] source, int stride, int length, int lines, int lineStride)
        {
            var result = new bool[source.Length];
            for (int line = 0; line < lines; line++)
            for (int i = 0, last = -by - 1; i < length + by; i++)
            {
                if (i < length && source[line * lineStride + i * stride]) last = i;
                if (i - by >= 0 && last >= i - by * 2) result[line * lineStride + (i - by) * stride] = true;
            }
            return result;
        }
        return Pass(Pass(from, 1, w, h, w), w, h, w, 1);
    }

    public override void _Draw() => DrawRect(new Rect2(Vector2.Zero, Size), Block); // Haritanın dışı da yapıdır.

    /// <summary>Oyuncunun haritadaki yeri: ileriyi daha çok göstermek için ortanın biraz altı.</summary>
    private Vector2 Middle => new(Size.X * 0.5f, Size.Y * 0.6f);

    /// <summary>Zemin bir kez çizilir; sonra yalnızca döndürülüp kaydırılır.</summary>
    private void DrawGround()
    {
        const float k = PixelsPerMeter;
        Vector2 half = new Vector2(TownMap.HalfX, TownMap.HalfZ) * k;
        var all = new Rect2(-half, half * 2f);
        _ground.DrawRect(all, Road);
        _ground.DrawTextureRect(_blocks, all, false);
        foreach ((Vector2 center, Vector2 size, float angle, float height) in _match.Map.Footprints)
        {
            float thick = Mathf.Min(size.X, size.Y), length = Mathf.Max(size.X, size.Y);
            if (height > 4f) continue; // Açık uçları kapatan duvarlar zaten yapı sınırıdır.
            Vector2 along = (size.X >= size.Y ? Vector2.Right : Vector2.Down).Rotated(angle) * (length + 0.1f), across = along.Orthogonal().Normalized() * thick;
            if (thick < 0.22f && height > 0.7f) _ground.DrawLine((center - along) * k, (center + along) * k, Outline, 1.1f, true);
            else
            {
                Vector2[] corners = [(center - along - across) * k, (center + along - across) * k, (center + along + across) * k, (center - along + across) * k];
                if (height > 1.7f) _ground.DrawPolyline([.. corners, corners[0]], Outline, 1.1f, true);
                else _ground.DrawColoredPolygon(corners, Cover);
            }
        }
    }

    public override void _Process(double delta)
    {
        if (!_match.IsInsideTree() || _match.LocalSoldier is not { } me) return;
        for (int i = 0; i < _seen.Length; i++) _seen[i] = Mathf.Max(0f, _seen[i] - (float)delta);
        float yaw = me.Cmd.Yaw;
        Vector3 p = me.GetGlobalTransformInterpolated().Origin;
        _ground.Rotation = yaw;
        _ground.Position = Middle - (new Vector2(p.X, p.Z) * PixelsPerMeter).Rotated(yaw);
        _marks.QueueRedraw();
    }

    private void DrawMarks()
    {
        if (!_match.IsInsideTree() || _match.LocalSoldier is not { } me) return;
        Vector2 c = Middle;
        float view = Mathf.DegToRad(37f), reach = 124f;
        (_cone[0], _coneColors[0]) = (c, new Color(1f, 1f, 1f, 0.46f));
        for (int i = 1; i < _cone.Length; i++)
        {
            _cone[i] = c + Vector2.Up.Rotated(Mathf.Lerp(-view, view, (i - 1) / 6f)) * reach;
            _coneColors[i] = new Color(1f, 1f, 1f, 0.10f);
        }
        _marks.DrawPolygon(_cone, _coneColors);
        foreach (Zone zone in _match.Zones)
        {
            Vector3 way = zone.Center - me.GlobalPosition;
            Vector2 at = c + (new Vector2(way.X, way.Z) * PixelsPerMeter).Rotated(me.Cmd.Yaw);
            Color color = zone.Owner is { } owner ? Palette.Of(owner) : new Color("dcdad4");
            _marks.DrawCircle(at, zone.Radius * PixelsPerMeter, color with { A = 0.20f }, antialiased: true);
            _marks.DrawArc(at, zone.Radius * PixelsPerMeter, 0f, Mathf.Tau, 48, color with { A = 0.95f }, 1.8f, true);
            ZoneBadge.Paint(_marks, at.Clamp(Vector2.One * 14f, Size - Vector2.One * 14f), 10.5f, zone);
        }
        foreach (Soldier s in _match.Soldiers)
        {
            float glow = s.Team == me.Team ? 1f : Mathf.Min(1f, _seen[s.Id] / 0.5f);
            if (s == me || !s.Alive || glow <= 0f) continue;
            Vector3 d = s.GlobalPosition - me.GlobalPosition;
            Vector2 at = c + (new Vector2(d.X, d.Z) * PixelsPerMeter).Rotated(me.Cmd.Yaw);
            at = at.Clamp(Vector2.One * 8f, Size - Vector2.One * 8f);
            _marks.DrawCircle(at, 6.2f, new Color(0f, 0f, 0f, 0.65f * glow), antialiased: true);
            _marks.DrawCircle(at, 4.8f, Palette.Of(s.Team) with { A = glow }, antialiased: true);
            _marks.DrawCircle(at, 1.8f, new Color(1f, 1f, 1f, 0.85f * glow), antialiased: true);
        }
        if (me.Alive)
        {
            _marks.DrawSetTransform(c);
            _marks.DrawPolyline(ArrowEdge, new Color(0f, 0f, 0f, 0.7f), 4f, true);
            _marks.DrawColoredPolygon(Arrow, Palette.Text);
            _marks.DrawSetTransform(Vector2.Zero);
        }
        _marks.DrawRect(new Rect2(Vector2.Zero, Size).Grow(-0.75f), new Color(1f, 1f, 1f, 0.42f), false, 1.5f);
        Ui.Corners(_marks, Palette.Text, 16f, 2.5f, 1f);
    }
}

/// <summary>Nişangâh, isabet işareti ve hasarın geldiği yön.</summary>
public partial class Reticle : Control
{
    private static readonly Vector2[] Sides = [Vector2.Up, Vector2.Down, Vector2.Left, Vector2.Right];
    private static readonly Vector2[] Diagonals = [new(1f, 1f), new(-1f, 1f), new(1f, -1f), new(-1f, -1f)];

    private readonly Vector2[] _wedge = new Vector2[3];
    private Match _match = null!;
    private float _gap = 8f, _hit, _hitDuration = 0.16f, _damage;
    private bool _hitFatal, _hitHead;
    private Vector3 _damageFrom;
    private Shown<(float, float, float, float, float)> _picture;

    public void Setup(Match match) => _match = match;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        _match.Damaged += OnDamaged;
    }

    public override void _ExitTree() => _match.Damaged -= OnDamaged;

    private void OnDamaged(DamageInfo info)
    {
        if (info.Attacker == info.Victim) return;
        if (info.Attacker.IsLocal && (!info.Echo || info.Fatal))
        {
            _hitFatal = info.Fatal;
            _hitHead = info.Headshot;
            _hit = _hitDuration = info.Fatal ? 0.34f : 0.16f;
        }
        if (info.Victim.IsLocal && info.Attacker.IsInsideTree())
        {
            _damage = 1.2f;
            _damageFrom = info.Attacker.GlobalPosition;
        }
    }

    public override void _Process(double delta)
    {
        if (!_match.IsInsideTree() || _match.LocalSoldier is not { } me || _match.Player is not { } player) return;
        _hit = Mathf.Max(0f, _hit - (float)delta);
        _damage = me.Alive ? Mathf.Max(0f, _damage - (float)delta) : 0f;
        // Çizgi aralığı, merminin gerçekten sapabileceği açıyı gösterir.
        float spread = Mathf.DegToRad(me.Weapon.SpreadDegrees(me.HorizontalSpeed, me.IsOnFloor(), me.Crouching, me.AimAmount));
        float pixels = Mathf.Tan(spread) / Mathf.Tan(Mathf.DegToRad(player.Camera.Fov * 0.5f)) * Size.Y * 0.5f;
        _gap = Mathf.Lerp(_gap, Mathf.Max(3f, pixels), 1f - Mathf.Exp(-20f * (float)delta));
        float cross = !me.Alive || me.AimAmount >= 0.6f ? 0f : (1f - me.AimAmount / 0.6f) * (me.Sprinting ? 0.35f : 0.95f);
        if (_picture.Changed((Mathf.Snapped(_gap, 0.1f), cross, _hit, _damage, _damage > 0f ? me.Cmd.Yaw : 0f))) QueueRedraw();
    }

    public override void _Draw()
    {
        if (!_match.IsInsideTree() || _match.LocalSoldier is not { } me || _match.Over) return;
        Vector2 c = Size * 0.5f;

        if (me.Alive && me.AimAmount < 0.6f)
        {
            float alpha = (1f - me.AimAmount / 0.6f) * (me.Sprinting ? 0.35f : 0.95f);
            foreach (Vector2 d in Sides)
            {
                DrawLine(c + d * (_gap - 1f), c + d * (_gap + 12f), new Color(0f, 0f, 0f, alpha * 0.5f), 3.5f);
                DrawLine(c + d * _gap, c + d * (_gap + 11f), new Color(1f, 1f, 1f, alpha), 1.8f);
            }
            DrawCircle(c, 1.4f, new Color(1f, 1f, 1f, alpha));
        }

        if (_hit > 0f)
        {
            float t = _hit / _hitDuration, far = _hitFatal ? 19f : 14f;
            Color color = _hitFatal ? new Color("ff4a3a") : _hitHead ? Palette.Accent : Colors.White;
            foreach (Vector2 d in Diagonals)
            {
                DrawLine(c + d * 6f, c + d * (far + 1f), new Color(0f, 0f, 0f, t * 0.45f), 5f, true);
                DrawLine(c + d * 7f, c + d * far, color with { A = t }, 2.6f, true);
            }
        }

        if (_damage > 0f && me.Alive)
        {
            Vector3 local = (_damageFrom - me.GlobalPosition).Rotated(Vector3.Up, -me.Cmd.Yaw);
            float angle = Mathf.Atan2(local.Z, local.X), alpha = Mathf.Min(1f, _damage) * 0.9f;
            DrawArc(c, 118f, angle - 0.34f, angle + 0.34f, 24, new Color(0f, 0f, 0f, alpha * 0.4f), 10f, true);
            DrawArc(c, 118f, angle - 0.32f, angle + 0.32f, 24, HudLook.Warn with { A = alpha }, 6f, true);
            Vector2 way = Vector2.Right.Rotated(angle), side = way.Orthogonal();
            (_wedge[0], _wedge[1], _wedge[2]) = (c + way * 138f, c + way * 124f + side * 10f, c + way * 124f - side * 10f);
            DrawColoredPolygon(_wedge, HudLook.Warn with { A = alpha });
        }
    }
}
