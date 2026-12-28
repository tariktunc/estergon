using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Maç içi ekran: parçaları yerleştirir ve maçın açık verileriyle besler. Parçalar HudParts.cs'te.</summary>
public partial class Hud : Control
{
    private Match _match = null!;
    private Net? _net;
    private ScoreBar _blue = null!, _red = null!;
    private Label _time = null!, _link = null!;
    private KillFeed _feed = null!;
    private AssistNote _assist = null!;
    private Notice _notice = null!;
    private KeyHint _hint = null!;
    private WeaponList? _weapons;
    private GunPicker _picker = null!;
    private ZoneMarks _marks = null!;
    private CaptureBar? _capture;
    private ZoneNews? _news;
    private Board _board = null!;
    private BigMap? _map;
    private TextureRect _hurt = null!;
    private PanelContainer _linkBox = null!;
    private Control _corners = null!;
    private Minimap _mini = null!;
    private readonly List<RankRow> _ranks = [];
    private float _rankTimer;
    private bool _mapOpen;
    private Shown<int> _timeShown;
    private Shown<bool> _hurry;
    private Shown<(int, string)> _linkShown;
    private Shown<int> _hurtShown;
    private Shown<WeaponKind> _held;
    private Loadout _chosen;
    private Shown<bool> _born;
    private string _goal = "", _nextGun = "";
    private float _hurtAlpha, _beat, _nextLeft;
    private float _tipLeft = 9f; // Maçın ilk doğuşunda B ipucunun kalan süresi
    private DamageInfo? _death; // Yerel oyuncuyu son vuran

    /// <summary>Silah seçme ekranı açık mı? Açıkken fare serbesttir.</summary>
    public bool Picking => _picker.Open;
    public event System.Action<bool>? PickerToggled;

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
        var veil = new Veil();
        veil.Setup(_match);
        AddChild(veil);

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
        _corners = new Control { MouseFilter = MouseFilterEnum.Ignore };
        _corners.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_corners);
        Resized += FitCorners;
        FitCorners();
        BuildLink();
        _feed = new KillFeed();
        _feed.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight);
        _feed.GrowHorizontal = GrowDirection.Begin;
        _feed.OffsetLeft = _feed.OffsetRight = -HudLook.Edge;
        _feed.OffsetTop = 68f; // Oda kodunun ve takım simgelerinin altı
        _corners.AddChild(_feed);
        if (_match.LocalSoldier is { } me)
        {
            BuildMap();
            var vitals = new Vitals();
            vitals.Setup(me);
            AddChild(vitals);
            BuildSkills(me);
            _weapons = new WeaponList();
            _weapons.Setup(me);
            _corners.AddChild(_weapons);
            _map = new BigMap();
            _map.Setup(_match, _mini);
            AddChild(_map);
        }
        AddChild(_picker = new GunPicker());
        _picker.Toggled += open => PickerToggled?.Invoke(open);
        _picker.Picked += Pick;
        AddChild(_hint = new KeyHint());
        AddChild(_assist = new AssistNote());
        AddChild(_notice = new Notice());
        _board = new Board();
        _board.Setup(_match);
        AddChild(_board);
        _goal = _match.Settings.Mode switch
        {
            GameMode.Conquest when _match.Settings.KillsScore => Words.Of("Bölge tut, rakibi vur, {0} puana ulaş", _match.Settings.ScoreLimit),
            GameMode.Conquest => Words.Of("Bölgeleri ele geçir, {0} puana ulaş", _match.Settings.ScoreLimit),
            GameMode.Deathmatch => Words.Of("Herkes rakibin! Hedef {0} öldürme", _match.Settings.ScoreLimit),
            _ => Words.Of("{0} skora ilk ulaşan takım kazanır", _match.Settings.ScoreLimit),
        };
        _chosen = GameSettings.Gear;
        _match.Damaged += OnDamaged;
        _match.Assisted += OnAssisted;
        _match.ZoneChanged += OnZone;
        _match.SwitchAnswered += OnSwitchAnswer;
    }

    public override void _ExitTree()
    {
        _match.Damaged -= OnDamaged;
        _match.Assisted -= OnAssisted;
        _match.ZoneChanged -= OnZone;
        _match.SwitchAnswered -= OnSwitchAnswer;
        DropSkills();
    }

    /// <summary>Seçilen silah doğuş bölgesinde hemen, sahada ya da ölüyken bir sonraki doğuşta gelir.</summary>
    private void Pick(WeaponKind kind, byte look)
    {
        _match.ChooseWeapon(kind, look);
        if (_match.LocalSoldier is { Alive: true }) _picker.Toggle(false);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible || _match.Over || _match.LocalSoldier is null) return;
        if (@event.IsActionPressed("sec")) _picker.Toggle(!Picking);
        else if (@event.IsActionPressed("ui_cancel") && Picking) _picker.Toggle(false);
        else return;
        GetViewport().SetInputAsHandled();
    }

    private void FitCorners() => (_corners.OffsetLeft, _corners.OffsetRight) = (HudLook.Inset(Size.X), -HudLook.Inset(Size.X));

    private void BuildScore()
    {
        VBoxContainer top = Ui.Column(5);
        top.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop);
        top.GrowHorizontal = GrowDirection.Both;
        top.OffsetTop = HudLook.Edge;
        AddChild(top);
        HBoxContainer row = Ui.Row(10), all = Ui.Row(8);
        row.Alignment = all.Alignment = BoxContainer.AlignmentMode.Center;
        top.AddChild(all);
        TeamStrip Strip(Team team)
        {
            var strip = new TeamStrip();
            strip.Setup(_match, team);
            return strip;
        }
        if (!_match.Settings.Solo) all.AddChild(Strip(Team.Blue));
        all.AddChild(row);
        if (!_match.Settings.Solo) all.AddChild(Strip(Team.Red));

        int limit = _match.Settings.ScoreLimit;
        _blue = new ScoreBar();
        _blue.Setup(Team.Blue, limit, _match.Settings.Solo);
        _red = new ScoreBar();
        _red.Setup(Team.Red, limit, _match.Settings.Solo);
        if (_match.Settings.Solo) _blue.Caption = Words.Of("SEN");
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
            top.AddChild(HudLook.Soft(Ui.Text($"{mode}  –  {goal}", 20, null, HorizontalAlignment.Center)));
            return;
        }

        // Kapmaca: skorların arasında bölge rozetleri; süre altta, tür adı ile hedefin arasında.
        row.AddChild(_blue);
        foreach (Zone zone in _match.Zones) row.AddChild(new ZoneBadge(zone, 22f));
        row.AddChild(_red);
        StyleBoxFlat box = Ui.Box(HudLook.Dark, 4);
        box.ContentMarginTop = box.ContentMarginBottom = 0f;
        clock.AddThemeStyleboxOverride("panel", box);
        HBoxContainer line = Ui.Row(14);
        line.Alignment = BoxContainer.AlignmentMode.Center;
        top.AddChild(line);
        foreach (Control c in new Control[] { HudLook.Soft(Ui.Text(mode, 20, null, HorizontalAlignment.Right)), clock, HudLook.Soft(Ui.Text(goal, 20)) })
        {
            if (c is Label) c.CustomMinimumSize = new Vector2(180f, 0f); // İki yan eş: süre tam ortada kalır.
            line.AddChild(c);
        }
        top.AddChild(_capture = new CaptureBar());
        top.AddChild(_news = new ZoneNews());
    }

    /// <summary>Sağ üst, olay akışının üstü: oda sahibinde oda kodu, konukta gecikme.</summary>
    private void BuildLink()
    {
        _linkBox = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        StyleBoxFlat box = Ui.Box(HudLook.Dark, 12);
        box.ContentMarginTop = box.ContentMarginBottom = 2f;
        _linkBox.AddThemeStyleboxOverride("panel", box);
        _linkBox.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight);
        _linkBox.GrowHorizontal = GrowDirection.Begin;
        _linkBox.OffsetLeft = _linkBox.OffsetRight = -HudLook.Edge;
        _linkBox.OffsetTop = 30f; // Köşedeki kare hızının altı
        _linkBox.AddChild(_link = Ui.Text("", 20, Palette.Muted, HorizontalAlignment.Right));
        _corners.AddChild(_linkBox);
    }

    /// <summary>Sol üst: mini harita; Deathmatch'te altında sıralama.</summary>
    private void BuildMap()
    {
        const float frame = 6f;
        var card = new Panel { MouseFilter = MouseFilterEnum.Ignore }; // Yumuşak köşeli çerçeve
        card.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Surface with { A = 0.94f }, 0, radius: 16));
        (card.Position, card.Size) = (Vector2.One * HudLook.Edge, Vector2.One * Minimap.Side);
        _corners.AddChild(card);
        _mini = new Minimap();
        _mini.Setup(_match);
        (_mini.Position, _mini.Size) = (Vector2.One * (HudLook.Edge + frame), Vector2.One * (Minimap.Side - frame * 2f));
        _corners.AddChild(_mini);
        if (!_match.Settings.Solo) return;

        VBoxContainer list = Ui.Column(3);
        list.Position = new Vector2(HudLook.Edge, HudLook.Edge + Minimap.Side + 8f);
        list.CustomMinimumSize = new Vector2(Minimap.Side, 0f);
        _corners.AddChild(list);
        for (int i = 0; i < Mathf.Min(RankRow.Shown, _match.Settings.Places); i++)
        {
            var rank = new RankRow();
            list.AddChild(rank);
            _ranks.Add(rank);
        }
    }

    private static readonly StringName TableKey = "tablo", MapKey = "harita"; // Her karede sorulur.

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
        StepSides(dt);

        bool table = !_match.Over && Input.IsActionPressed(TableKey);
        if (Input.IsActionJustPressed(MapKey))
        {
            // Silah seçme ekranı açılınca harita ona yer verir; o sırada tuş haritayı öne alır.
            _mapOpen = !_mapOpen || Picking;
            if (_mapOpen) _picker.Toggle(false);
        }
        if (_match.LocalSoldier is { } me)
        {
            bool swap = _match.CanSwapWeapon(me);
            _weapons!.Display(dt);
            if (_born.Changed(me.Alive))
            {
                _picker.Advise(me.Alive ? [] : _match.Advice.Tips());
                _picker.Toggle(!me.Alive && !_match.Over);
            }
            _picker.Display(!table && !_match.Over, swap);
            StepSkills(me, dt);
            _tipLeft = Picking ? 0f : _firstLeft > 0f && me.Skill.Usable ? _tipLeft : _tipLeft - dt;
            for (var slot = HeldSlot.Main; slot <= HeldSlot.Knife; slot++)
                if (GameSettings.Gear.In(slot) is var next && next != _chosen.In(slot) && me.Alive && !swap) (_nextGun, _nextLeft) = (Words.Of("SONRAKİ DOĞUŞTA: {0}", Looks.Title(next.Kind, next.Look)), 2.6f);
            _chosen = GameSettings.Gear;
            _nextLeft = _held.Changed(me.Weapon.Kind) || !me.Alive ? 0f : _nextLeft - dt;
            Pain(me, dt);
        }
        bool map = _mapOpen && !Picking && !table && !_match.Over, covered = table || map;
        if (_match.LocalSoldier is { } player) Hint(player, map);
        _map?.Display(map);
        _marks.Covered = covered;
        _capture?.Display(_match, _match.LocalSoldier, covered);
        if (_news is { } news) news.Covered = covered;
        _board.Display(table, dt);
        _feed.Visible = _assist.Visible = !covered;
        Announce(covered);
    }

    /// <summary>Deathmatch sıralaması: ilk üç ve sen; sen de ilk üçteysen ilk dört.</summary>
    private void Standings(float dt)
    {
        _rankTimer -= dt;
        if (!_match.Settings.Solo || _rankTimer > 0f) return;
        _rankTimer = 0.2f;
        _red.Caption = _match.Rival?.DisplayName ?? "";
        _red.Bot = _match.Rival is { IsBot: true };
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

    private void Hint(Soldier me, bool map)
    {
        Weapon gun = me.Weapon;
        bool full = gun.Spec.Melee || me.Held == HeldSlot.Bomb || gun.Magazine > gun.LowAmmo;
        _hint.Rise(HudLook.Edge + Vitals.Tall + 12f + (Picking ? _picker.Size.Y + 8f : 0f)); // Silah seçme ekranı açıkken onun üstünde durur.
        if (map) _hint.Display("", ""); // Harita ipucunun yerini kaplar.
        else if (_sideLeft > 0f) _hint.Display(_sideKey, _sideNews);
        else if (Picking) _hint.Display("", "");
        else if (_nextLeft > 0f) _hint.Display("", _nextGun);
        else if (_match.Drops.Target is { } drop) _hint.Display(Skills.TakeKey, Words.Of("{0} AL", Arsenal.Of(drop.Gun.Kind).Name));
        else if (!me.Alive || _match.Over) _hint.Display("", "");
        else if (SkillHint(me, full && !gun.Reloading)) { } // Doldurma tuşu değişti: mermi azalınca onun ipucu önce gelir.
        else if (gun.Reloading) _hint.Display("", Words.Of("ŞARJÖR DEĞİŞİYOR"));
        else if (full && _tipLeft > 0f) _hint.Display("B", Words.Of("SİLAH SEÇ"));
        else if (full) _hint.Display("", "");
        else if (gun.Reserve > 0 || gun.InfiniteReserve) _hint.Display(Skills.ReloadKey, Words.Of("ŞARJÖR DEĞİŞTİR"));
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
        if (_match.Waiting)
        {
            _notice.Display(Words.Of("MAÇ BAŞLIYOR"), Words.Of("BEKLE"), _goal, Words.Of("Harita arkadaşlarında yükleniyor"), Palette.Text);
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
        else if (hit.Cause != DamageCause.Weapon) _notice.Display("", Words.Of("VURULDUN"), hit.Attacker == hit.Victim ? Words.Of("Kendi bombana yakalandın") : hit.Cause == DamageCause.Fire ? Words.Of("{0} seni yaktı", hit.Attacker.DisplayName) : Words.Of("{0} seni bombayla vurdu", hit.Attacker.DisplayName), foot, HudLook.Warn, share);
        else if (hit.Attacker == hit.Victim) _notice.Display("", Words.Of("DÜŞTÜN"), "", foot, HudLook.Warn, share);
        else _notice.Display("", Words.Of("VURULDUN"), Words.Of(hit.Headshot ? "{0} seni kafadan vurdu" : "{0} seni vurdu", hit.Attacker.DisplayName), foot, HudLook.Warn, share, hit.Attacker.IsBot);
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

    private void OnAssisted(AssistInfo info)
    {
        _feed.Assist(info);
        if (info.Helpers.Any(h => h.IsLocal)) _assist.Add(info.Victim);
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
        grid.Columns = sides.Length * (zones ? 6 : 5) - 1;
        for (int side = 0; side < sides.Length; side++)
        {
            if (side > 0) grid.AddChild(Cell("", 6f, Palette.Muted)); // İki sütunun arası
            grid.AddChild(Cell(sides[side].Title, wide, sides[side].Color));
            if (zones) grid.AddChild(Cell(Words.Of("BÖLGE"), 56f, Palette.Muted, true));
            grid.AddChild(Cell(Words.Of("ÖLDÜRME"), 78f, Palette.Muted, true));
            grid.AddChild(Cell(Words.Of("ASİST"), 66f, Palette.Muted, true));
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
            if (soldier is { IsBot: true })
            {
                // Sıra, rozet ve ad aynı hücrede; uzun ad kalan yere sığar.
                HBoxContainer cell = Ui.Row((int)BotTag.Gap);
                cell.CustomMinimumSize = new Vector2(wide, 0f);
                if (rank.Length > 0) cell.AddChild(Cell(rank.Trim(), 0f, color));
                BotTag.Add(cell, soldier, size);
                cell.AddChild(Cell(soldier.DisplayName, 0f, color));
                grid.AddChild(cell);
            }
            else grid.AddChild(Cell(soldier is null ? "" : rank + soldier.DisplayName, wide, color));
            if (zones) grid.AddChild(Cell(soldier?.Captures.ToString() ?? "", 56f, color, true));
            grid.AddChild(Cell(soldier?.Kills.ToString() ?? "", 78f, color, true));
            grid.AddChild(Cell(soldier?.Assists.ToString() ?? "", 66f, color, true));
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

/// <summary>Sol üstteki mini harita: koyu zeminde açık renk yollar. Oyuncunun baktığı yön hep yukarıdadır.</summary>
public partial class Minimap : Control
{
    /// <summary>Çerçevesiyle birlikte kenarı.</summary>
    public const float Side = 217f;
    private const float PixelsPerMeter = 3.3f, SeenFor = 1.6f;
    private const int Cells = 4; // Yapı alanlarını bulurken metre başına hücre

    public static readonly Vector2[] Arrow = [new(0f, -9f), new(6.5f, 7f), new(0f, 3.5f), new(-6.5f, 7f)];
    public static readonly Vector2[] ArrowEdge = [.. Arrow, Arrow[0]];
    private static readonly Color Road = new("47525d"), Block = Ui.Surface, Cover = new("7c8893"), Outline = new("93a0ab");

    private readonly Vector2[] _cone = new Vector2[8];
    private readonly Color[] _coneColors = new Color[8];
    private float[] _seen = [];
    private Match _match = null!;
    private Node2D _ground = null!; // Control olsaydı her kaydırmada yuvarlama farkını boyut değişimi sayıp zemini baştan çizerdi.
    private Control _marks = null!;
    private ImageTexture _blocks = null!;

    public void Setup(Match match) => _match = match;

    /// <summary>
    /// Yeteneğin bıraktığı durağan harita izi: TAN VAKTİ'nin gördüğü yer ya da YANKI'nin sahtesi. Askeri izlemez. From: izi yenileyen hoparlör.
    /// </summary>
    private struct Trace { public Vector3 Place; public float Yaw, Left; public double Until; public Team Side; public SkillObject? From; }
    private readonly List<Trace> _traces = [];
    private const float FakeEvery = 1f, FakeTime = 1.2f;

    /// <summary>İki haritanın da çizdiği izler: yer, yön, takım ve belirginlik.</summary>
    public IEnumerable<(Vector3 Place, float Yaw, Team Side, float Glow)> Traces => _traces.Select(t => (t.Place, t.Yaw, t.Side, Mathf.Min(1f, t.Left / 0.5f)));

    private void OnSeen(SkillKind kind, Vector3[] places, float[] yaws, float time)
    {
        if (kind != SkillKind.TanVakti || _match.LocalSoldier is not { } me) return;
        for (int i = 0; i < places.Length; i++) _traces.Add(new Trace { Place = places[i], Yaw = yaws[i], Left = time, Until = _match.RateTime + time, Side = _match.Settings.Solo ? Team.Red : 1 - me.Team });
    }

    /// <summary>İzler söner. Rakibin hoparlörü saniyede bir yeni bir iz bırakır; ateş eden bir askerinki gibi görünür.</summary>
    private void StepTraces(Soldier me)
    {
        for (int i = _traces.Count - 1; i >= 0; i--)
        {
            Trace trace = _traces[i];
            trace.Left = (float)(trace.Until - _match.RateTime);
            if (trace.Left <= 0f) _traces.RemoveAt(i);
            else _traces[i] = trace;
        }
        if (_match.Objects.Count == 0) return;
        foreach (SkillObject thing in _match.Objects)
        {
            if (thing.Kind != SkillKind.Yanki || _match.Ours(thing, me)) continue;
            int old = _traces.FindIndex(t => t.From == thing);
            if (thing.Age < 0.3f || old >= 0 && _traces[old].Left > FakeTime - FakeEvery) continue;
            if (old >= 0) _traces.RemoveAt(old);
            float turn = Mathf.Floor(thing.Age) * 2.4f + thing.Id;
            _traces.Add(new Trace { Place = thing.Place + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * 0.8f, Yaw = turn, Left = FakeTime, Until = _match.RateTime + FakeTime, Side = _match.Settings.Solo ? Team.Red : thing.Side, From = thing });
        }
    }

    /// <summary>Askerin haritadaki belirginliği: takım arkadaşı hep 1, rakip yalnız ateş edince kısa süre.</summary>
    public float Glow(Soldier soldier, Team mine) => soldier.Team == mine ? 1f : Mathf.Min(1f, _seen[soldier.Id] / 0.5f);

    public override void _Ready()
    {
        ClipContents = true;
        MouseFilter = MouseFilterEnum.Ignore;
        _seen = new float[_match.Soldiers.Count];
        _blocks = Buildings(_match.Map);
        _ground = new Node2D();
        _ground.Draw += () => PaintGround(_ground, PixelsPerMeter);
        AddChild(_ground);
        _marks = new Control { MouseFilter = MouseFilterEnum.Ignore };
        _marks.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _marks.Draw += DrawMarks;
        AddChild(_marks);
        _match.ShotFired += OnShot;
        _match.SeenShown += OnSeen;
    }

    public override void _ExitTree()
    {
        _match.ShotFired -= OnShot;
        _match.SeenShown -= OnSeen;
    }

    /// <summary>Rakip yalnızca ateş edince kısa süre haritada görünür; bıçak ve susturuculu silah onu ele vermez.</summary>
    private void OnShot(ShotInfo shot)
    {
        if (Arsenal.Of(shot.Kind) is { Melee: false, Carry: >= 1f } && shot.Shooter.Id < _seen.Length) _seen[shot.Shooter.Id] = SeenFor;
    }

    /// <summary>
    /// Sokakların dışında kalan her yer yapıdır: yol ağının doğuş noktalarına bağlı kısmı, askerin duvara bıraktığı
    /// pay kadar genişletilir; lamba direği gibi küçük boşluklar kapanır. Harita değişirse kendiliğinden uyar.
    /// </summary>
    private static ImageTexture Buildings(TownMap map)
    {
        const int pad = 2, small = 2; // Yarım metre ajan payı; bir metreye kadar delikler dolar
        int w = (int)(map.HalfX * 2f * Cells), h = (int)(map.HalfZ * 2f * Cells);
        var walk = new bool[w * h];
        Vector3[] points = map.Walkable.GetVertices();
        for (int p = 0; p < map.Walkable.GetPolygonCount(); p++)
        {
            Vector2[] shape = [.. map.Walkable.GetPolygon(p).Select(i => (new Vector2(points[i].X, points[i].Z) + new Vector2(map.HalfX, map.HalfZ)) * Cells)];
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
        foreach (Vector3 spot in map.SpawnsOf(team)) Visit((int)((spot.X + map.HalfX) * Cells), (int)((spot.Z + map.HalfZ) * Cells));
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
    public void PaintGround(CanvasItem on, float k)
    {
        Vector2 half = new Vector2(_match.Map.HalfX, _match.Map.HalfZ) * k;
        var all = new Rect2(-half, half * 2f);
        on.DrawRect(all, Road);
        on.DrawTextureRect(_blocks, all, false);
        foreach ((Vector2 center, Vector2 size, float angle, float height) in _match.Map.Footprints)
        {
            float thick = Mathf.Min(size.X, size.Y), length = Mathf.Max(size.X, size.Y);
            if (height > 4f) continue; // Açık uçları kapatan duvarlar zaten yapı sınırıdır.
            Vector2 along = (size.X >= size.Y ? Vector2.Right : Vector2.Down).Rotated(angle) * (length + 0.1f), across = along.Orthogonal().Normalized() * thick;
            if (thick < 0.22f && height > 0.7f) on.DrawLine((center - along) * k, (center + along) * k, Outline, 1.1f, true);
            else
            {
                Vector2[] corners = [(center - along - across) * k, (center + along - across) * k, (center + along + across) * k, (center - along + across) * k];
                if (height > 1.7f) on.DrawPolyline([.. corners, corners[0]], Outline, 1.1f, true);
                else on.DrawColoredPolygon(corners, Cover);
            }
        }
    }

    public override void _Process(double delta)
    {
        if (!_match.IsInsideTree() || _match.LocalSoldier is not { } me) return;
        for (int i = 0; i < _seen.Length; i++) _seen[i] = Mathf.Max(0f, _seen[i] - (float)delta);
        StepTraces(me);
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
            float glow = Glow(s, me.Team);
            if (s == me || !s.Alive || glow <= 0f) continue;
            Vector3 d = s.GlobalPosition - me.GlobalPosition;
            Vector2 at = c + (new Vector2(d.X, d.Z) * PixelsPerMeter).Rotated(me.Cmd.Yaw);
            at = at.Clamp(Vector2.One * 8f, Size - Vector2.One * 8f);
            Ui.Mark(_marks, at, 6.6f, s.Team, new Color(0f, 0f, 0f, 0.65f * glow));
            Ui.Mark(_marks, at, 5f, s.Team, Palette.Of(s.Team) with { A = glow });
        }
        foreach ((Vector3 place, _, Team side, float glow) in Traces)
        {
            Vector3 d = place - me.GlobalPosition;
            Vector2 at = (c + (new Vector2(d.X, d.Z) * PixelsPerMeter).Rotated(me.Cmd.Yaw)).Clamp(Vector2.One * 8f, Size - Vector2.One * 8f);
            Ui.Mark(_marks, at, 6.6f, side, new Color(0f, 0f, 0f, 0.65f * glow));
            Ui.Mark(_marks, at, 5f, side, Palette.Of(side) with { A = glow });
        }
        if (me.Alive)
        {
            _marks.DrawSetTransform(c);
            _marks.DrawPolyline(ArrowEdge, new Color(0f, 0f, 0f, 0.7f), 4f, true);
            _marks.DrawColoredPolygon(Arrow, Palette.Text);
            _marks.DrawSetTransform(Vector2.Zero);
        }
        Ui.Fill(_marks, new Rect2(Size.X - 27f, 7f, 20f, 21f), HudLook.Dark with { A = 0.85f }, Ui.Tiny);
        _marks.DrawString(Ui.Bold, new Vector2(Size.X - 27f, 24f), "M", HorizontalAlignment.Center, 20f, 18, Palette.Text); // Büyük haritanın tuşu
    }
}

/// <summary>Nişangâh, isabet işareti ve hasarın geldiği yön.</summary>
public partial class Reticle : Control
{
    private static readonly Vector2[] Diagonals = [new(1f, 1f), new(-1f, 1f), new(1f, -1f), new(-1f, -1f)];

    private readonly Vector2[] _wedge = new Vector2[3];
    private readonly CrosshairOpening _open = new();
    private Match _match = null!;
    private float _hit, _hitDuration = 0.16f, _damage;
    private bool _hitFatal, _hitHead, _hitSoaked;
    private Vector3 _damageFrom;
    private Shown<(float, float, float, float, float, int, float)> _picture;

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
            _hitSoaked = info.Soaked > 0f;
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
        _open.Update(me, player.Camera.Fov, (float)delta);
        if (_picture.Changed((Open, CrossOf(me), _hit, _damage, _damage > 0f ? me.Cmd.Yaw : 0f, CrosshairSettings.Version, Crosshair.UnitOf(GetViewport())))) QueueRedraw();
    }

    private float Open => CrosshairSettings.Current.Moves ? _open.Now : 0f;

    /// <summary>Nişangâhın görünürlüğü: nişan alınca kaybolur.</summary>
    private static float CrossOf(Soldier me) => !me.Alive || me.AimAmount >= 0.6f ? 0f : 1f - me.AimAmount / 0.6f;

    public override void _Draw()
    {
        if (!_match.IsInsideTree() || _match.LocalSoldier is not { } me || _match.Over) return;
        Vector2 c = Size * 0.5f;

        if (CrossOf(me) is > 0f and var cross) Crosshair.Draw(this, c, CrosshairSettings.Current, cross, Open);

        if (_hit > 0f)
        {
            float t = _hit / _hitDuration, far = _hitFatal ? 19f : 14f;
            Color color = _hitFatal ? new Color("ff4a3a") : _hitSoaked ? new Color("9fb4c4") : _hitHead ? Palette.Accent : Colors.White;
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
