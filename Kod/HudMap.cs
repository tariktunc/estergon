using Godot;

namespace Estergon;

/// <summary>M tuşuyla açılan büyük harita: kuzey hep yukarıdadır. Takım arkadaşları adlarıyla, rakipler yalnız ateş edince kısa süre görünür.</summary>
public partial class BigMap : Control
{
    private const float Title = 46f, Foot = 36f; // Panonun haritanın üstünde ve altında kalan yeri

    private Match _match = null!;
    private Minimap _mini = null!;
    private Control _ground = null!, _marks = null!;
    private float _scale;

    public void Setup(Match match, Minimap mini)
    {
        _match = match;
        _mini = mini;
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        AddChild(_ground = new Control { MouseFilter = MouseFilterEnum.Ignore, Modulate = new Color(1f, 1f, 1f, 0.93f) });
        _ground.Draw += () => _mini.PaintGround(_ground, _scale);
        AddChild(_marks = new Control { MouseFilter = MouseFilterEnum.Ignore });
        _marks.Draw += DrawMarks;
        Resized += Fit;
        Fit();
    }

    /// <summary>Harita, skor ile can panosunun arasına sığan en büyük ölçekte çizilir; adı ile tuş ipucu panonun içindedir.</summary>
    private void Fit()
    {
        const float above = HudLook.Edge + 94f + Title, below = HudLook.Edge + Vitals.Tall + 10f + Foot;
        _scale = Mathf.Max(1f, Mathf.Min((Size.X - 540f) / (_match.Map.HalfX * 2f), (Size.Y - above - below) / (_match.Map.HalfZ * 2f)));
        _ground.Position = _marks.Position = new Vector2(Size.X, Size.Y + above - below) * 0.5f;
        _ground.QueueRedraw();
        QueueRedraw();
    }

    public void Display(bool open)
    {
        Visible = open;
        if (open) _marks.QueueRedraw();
    }

    /// <summary>Karartma ve haritanın altındaki yumuşak köşeli pano; yalnız ekranın boyu değişince çizilir.</summary>
    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0f, 0f, 0f, 0.42f));
        Ui.Fill(this, Pano, Ui.Surface with { A = 0.94f }, Ui.Round);
    }

    private Rect2 Pano => new Rect2(_ground.Position - Half, Half * 2f).GrowIndividual(12f, Title, 12f, Foot);

    private Vector2 Half => new Vector2(_match.Map.HalfX, _match.Map.HalfZ) * _scale;

    private Vector2 At(Vector3 p) => new Vector2(p.X, p.Z) * _scale;

    private void Write(Vector2 at, string text, int size, Color color, float width = 260f)
    {
        Vector2 left = at - new Vector2(width * 0.5f, 0f);
        _marks.DrawStringOutline(Ui.Semi, left, text, HorizontalAlignment.Center, width, size, 5, new Color(0f, 0f, 0f, 0.85f));
        _marks.DrawString(Ui.Semi, left, text, HorizontalAlignment.Center, width, size, color);
    }

    private void DrawMarks()
    {
        if (!_match.IsInsideTree() || _match.LocalSoldier is not { } me) return;
        Vector2 half = Half;
        Write(new Vector2(0f, -half.Y - 13f), _match.Map.Plan.Name, 28, Palette.Text);
        Write(new Vector2(0f, half.Y + 24f), $"M   {Words.Of("KAPAT")}", 20, Palette.Muted);

        if (!_match.Settings.Solo)
        {
            // Üsler kuzey ile güneydeyse ad haritanın ortasına, doğu ile batıdaysa üssün kendi üstüne yazılır.
            var bases = _match.Map.Plan.Bases;
            bool sides = Mathf.Abs(bases[0].Center.Z - bases[1].Center.Z) < 5f;
            foreach (Team team in new[] { Team.Blue, Team.Red })
                Write(sides ? At(bases[(int)team].Center) : At(_match.Map.SpawnsOf(team)[0]) with { X = 0f }, Palette.NameOf(team), 24, HudLook.Name(team));
        }
        foreach (Zone zone in _match.Zones)
        {
            Vector2 at = At(zone.Center);
            Color color = zone.Owner is { } owner ? Palette.Of(owner) : new Color("dcdad4");
            _marks.DrawCircle(at, zone.Radius * _scale, color with { A = 0.18f }, antialiased: true);
            _marks.DrawArc(at, zone.Radius * _scale, 0f, Mathf.Tau, 64, color with { A = 0.95f }, 2f, true);
            ZoneBadge.Paint(_marks, at, 17f, zone);
            Write(at + Vector2.Down * 36f, zone.Place, 18, Palette.Text);
        }
        foreach (Soldier s in _match.Soldiers)
        {
            float glow = _mini.Glow(s, me.Team);
            if (s == me || !s.Alive || glow <= 0f) continue;
            Arrow(At(s.GlobalPosition), s.Cmd.Yaw, 0.95f, Palette.Of(s.Team) with { A = glow });
            if (s.Team != me.Team || _match.Settings.Solo) continue;
            Vector2 name = At(s.GlobalPosition) + Vector2.Up * 13f;
            if (s.IsBot) name.X += BotTag.PaintBefore(_marks, name, s.DisplayName, Ui.Semi, 18);
            Write(name, s.DisplayName, 18, HudLook.Name(s.Team));
        }
        foreach ((Vector3 place, float yaw, Team side, float glow) in _mini.Traces) Arrow(At(place), yaw, 0.95f, Palette.Of(side) with { A = glow });
        if (me.Alive) Arrow(At(me.GlobalPosition), me.Cmd.Yaw, 1.5f, Palette.Accent);
    }

    /// <summary>Askerin yeri ve baktığı yön.</summary>
    private void Arrow(Vector2 at, float yaw, float size, Color color)
    {
        _marks.DrawSetTransform(at, -yaw, Vector2.One * size);
        _marks.DrawPolyline(Minimap.ArrowEdge, new Color(0f, 0f, 0f, 0.8f * color.A), 4f, true);
        _marks.DrawColoredPolygon(Minimap.Arrow, color);
        _marks.DrawSetTransform(Vector2.Zero);
    }
}
