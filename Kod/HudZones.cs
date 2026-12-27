using System;
using System.Collections.Generic;
using Godot;

namespace Estergon;

/// <summary>Bölge rozeti: harf, sahibinin rengi ve çevresinde bayrağın ne kadar çekildiğini gösteren yay.</summary>
public partial class ZoneBadge : Control
{
    private static readonly Color Neutral = new("dcdad4");

    private Shown<(Zone, Team?, int, int)> _picture;

    /// <summary>Gösterilen bölge (ilerleme çubuğunda oyuncunun yerine göre değişir).</summary>
    public Zone? Zone;

    public ZoneBadge() : this(null, 22f) { }

    public ZoneBadge(Zone? zone, float radius)
    {
        Zone = zone;
        CustomMinimumSize = Vector2.One * radius * 2f;
        Size = CustomMinimumSize;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Process(double delta)
    {
        if (Zone is null || !IsVisibleInTree()) return;
        // Çekişmede rozet yanıp söner; yalnız o zaman sürekli çizilir.
        int beat = Zone.Contested ? (int)(Time.GetTicksMsec() / 33) : -1;
        if (_picture.Changed((Zone, Zone.Owner, Mathf.RoundToInt(Zone.Progress * 90f), beat))) QueueRedraw();
    }

    public override void _Draw()
    {
        if (Zone is not null) Paint(this, Size * 0.5f, Size.X * 0.5f, Zone);
    }

    public static void Paint(CanvasItem on, Vector2 c, float r, Zone zone)
    {
        float beat = zone.Contested ? 0.5f + 0.5f * Mathf.Sin(Time.GetTicksMsec() * 0.011f) : 0f, share = Mathf.Abs(zone.Progress);
        Color body = zone.Owner is { } owner ? HudLook.Fill(owner) : new Color("7b7c7c");
        Color ring = share < 0.02f ? Neutral : HudLook.Fill(zone.Progress > 0f ? Team.Blue : Team.Red).Lightened(0.12f);
        if (share < 0.02f) share = zone.Owner is null ? 1f : 0f;
        on.DrawCircle(c, r, new Color("33363a").Lerp(Palette.Accent, beat), antialiased: true);
        on.DrawCircle(c, r * 0.93f, body.Darkened(0.68f), antialiased: true);
        if (share > 0f) on.DrawArc(c, r * 0.83f, -Mathf.Pi * 0.5f, -Mathf.Pi * 0.5f + Mathf.Tau * share, 48, ring.Lerp(Colors.White, beat * 0.6f), r * 0.19f, true);
        on.DrawCircle(c, r * 0.70f, body.Darkened(zone.Owner is null ? 0.38f : 0.34f).Lerp(Palette.Accent, beat * 0.45f), antialiased: true);
        int size = Mathf.RoundToInt(r * 1.12f);
        on.DrawString(Ui.Bold, new Vector2(c.X - r, c.Y + size * 0.35f), zone.Letter, HorizontalAlignment.Center, r * 2f, size, Colors.White);
    }
}

/// <summary>
/// Bölgelerin görüntü üstündeki işaretleri: rozet ve uzaklık. Duvar arkasından da görünür, bakış dışındaysa
/// yanda durur; nişangâha yaklaşınca ve nişan alınca solar, bölgenin içindeyken kaybolur.
/// </summary>
public partial class ZoneMarks : Control
{
    private const float Radius = 20f, SideGap = 66f, Lift = 50f, Roof = 150f, NoticeRoof = 362f, Floor = 240f, Stack = 66f;
    private const float SideRoof = HudLook.Edge + Minimap.Side + Radius + 10f;

    private sealed class Mark
    {
        public Zone Zone = null!;
        public Vector3 Top;
        public Control Box = null!;
        public Label Far = null!;
        public Shown<int> Meters, Alpha, Pointing;
        public float Glow;
        public Vector2 At;
        public int Side;
    }

    private readonly List<Mark> _marks = [];
    private Match _match = null!;

    /// <summary>Skor tablosu açıkken işaretler gizlenir.</summary>
    public bool Covered;

    public void Setup(Match match) => _match = match;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        ProcessPriority = 10; // Kamera o karede yerine oturduktan sonra.
        foreach (Zone zone in _match.Zones)
        {
            // İşaret bayrağın tepesinde durur.
            var mark = new Mark { Zone = zone, Top = zone.Center + Vector3.Up * 6.2f, Box = new Control { MouseFilter = MouseFilterEnum.Ignore, Visible = false } };
            mark.Box.AddChild(new ZoneBadge(zone, Radius) { Position = -Vector2.One * Radius });
            mark.Far = HudLook.Soft(Ui.Text("", 19, null, HorizontalAlignment.Center), 5);
            mark.Far.Position = new Vector2(-40f, Radius - 1f);
            mark.Far.Size = new Vector2(80f, 24f);
            mark.Box.AddChild(mark.Far);
            mark.Box.Draw += () =>
            {
                if (mark.Side == 0) return;
                Vector2 tip = new(mark.Side * (Radius + 15f), 0f), back = new(mark.Side * (Radius + 5f), 8f);
                mark.Box.DrawColoredPolygon([tip, back, back with { Y = -8f }], new Color(1f, 1f, 1f, 0.92f));
            };
            AddChild(mark.Box);
            _marks.Add(mark);
        }
    }

    public override void _Process(double delta)
    {
        if (!_match.IsInsideTree() || _match.LocalSoldier is not { } me || _match.Player is not { } player) return;
        Camera3D camera = player.Camera;
        Transform3D eye = camera.GlobalTransform;
        Vector2 middle = Size * 0.5f;
        float focal = middle.Y / Mathf.Tan(Mathf.DegToRad(camera.Fov * 0.5f));
        // Dürbünde işaret neredeyse silinir; hedef arayan göz dağılmasın.
        float calm = Mathf.Lerp(1f, me.Weapon.Spec.AimZoom < 0.4f ? 0.28f : 0.5f, me.AimAmount);
        for (int i = 0; i < _marks.Count; i++)
        {
            Mark mark = _marks[i];
            bool shown = me.Alive && !_match.Over && !Covered && !mark.Zone.Contains(me.GlobalPosition);
            mark.Glow = Mathf.MoveToward(mark.Glow, shown ? 1f : 0f, (float)delta * 6f);
            mark.At = Place(mark.Top * eye, focal, out mark.Side);
            if (mark.Side != 0) Unstack(i);
            float near = _match.Frozen ? 1f : Mathf.SmoothStep(45f, 190f, mark.At.DistanceTo(middle));
            int alpha = Mathf.RoundToInt(mark.Glow * calm * Mathf.Lerp(0.16f, 0.95f, near) * 100f);
            if (mark.Alpha.Changed(alpha))
            {
                mark.Box.Visible = alpha > 0;
                mark.Box.Modulate = new Color(1f, 1f, 1f, alpha / 100f);
            }
            if (alpha == 0) continue;
            mark.Box.Position = mark.At;
            Vector3 way = mark.Zone.Center - me.GlobalPosition;
            int meters = Mathf.RoundToInt(new Vector2(way.X, way.Z).Length());
            if (mark.Meters.Changed(meters)) mark.Far.Text = $"{meters} m";
            if (mark.Pointing.Changed(mark.Side)) mark.Box.QueueRedraw();
        }
    }

    /// <summary>Kameraya göre verilen noktanın ekrandaki yeri; görüş dışındaysa yakın olduğu yan kenar (side: -1 sol, 1 sağ).</summary>
    private Vector2 Place(Vector3 p, float focal, out int side)
    {
        Vector2 half = Size * 0.5f, at = new Vector2(p.X, -p.Y) * (focal / Mathf.Max(0.01f, Mathf.Abs(p.Z)));
        float reach = half.X - SideGap;
        side = p.Z < 0f && Mathf.Abs(at.X) <= reach ? 0 : p.X < 0f ? -1 : 1;
        if (side != 0) at = new Vector2(side * reach, at.Y * reach / Mathf.Max(1f, Mathf.Abs(at.X)));
        // Solda mini haritanın, sağda olay akışının, maç öncesinde duyurunun altından; altta silah listesi ile panonun üstünden geçer.
        float edge = half.X - Mathf.Abs(at.X) - HudLook.Inset(Size.X), wide = at.X < 0f || _match.Frozen ? 285f : 570f;
        float roof = Mathf.Lerp(SideRoof, _match.Frozen ? NoticeRoof : Roof, Mathf.SmoothStep(wide, wide + 110f, edge));
        return half + at with { Y = Mathf.Clamp(at.Y - Lift, roof - half.Y, half.Y - Floor) };
    }

    /// <summary>Aynı kenara düşen işaretler üst üste binmez, alt alta sıralanır.</summary>
    private void Unstack(int index)
    {
        Mark mark = _marks[index];
        Span<float> taken = stackalloc float[index];
        int count = 0;
        for (int i = 0; i < index; i++)
            if (_marks[i].Side == mark.Side) taken[count++] = _marks[i].At.Y;
        mark.At.Y = Below(mark.At.Y, taken[..count]);
    }

    /// <summary>
    /// Dolu yerlere değmeyen ilk yükseklik. Yarım piksellik pay şarttır: 66'lık aralık yuvarlanınca 65,9999 olabiliyor,
    /// pay yokken işaret sonsuza dek aynı yere kaydırılıyor ve oyun donuyordu. Tur sayısı da bu yüzden sınırlıdır.
    /// </summary>
    public static float Below(float y, ReadOnlySpan<float> taken)
    {
        bool moved = true;
        for (int turn = 0; turn <= taken.Length && moved; turn++)
        {
            moved = false;
            foreach (float other in taken)
            {
                if (Mathf.Abs(other - y) >= Stack - 0.5f) continue;
                y = other + Stack;
                moved = true;
            }
        }
        return y;
    }
}

/// <summary>Oyuncu bir bölgenin içindeyken üst ortada duran ilerleme çubuğu.</summary>
public partial class CaptureBar : Control
{
    private const float Wide = 420f, Tall = 56f, Left = 62f;

    private Zone? _zone;
    private ZoneBadge _badge = null!;
    private Label _title = null!, _note = null!;
    private Shown<(Zone, Team?, bool, int)> _shown;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(Wide, Tall);
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        AddChild(_badge = new ZoneBadge(null, 21f) { Position = new Vector2(10f, 7f) });
        AddChild(_title = Ui.Text("", 25, font: Ui.Bold));
        AddChild(_note = Ui.Text("", 21, Palette.Muted, HorizontalAlignment.Right));
        HudLook.OnLine(_title, Left, 28f, 260f);
        HudLook.OnLine(_note, Wide - 14f - 180f, 28f, 180f);
    }

    public void Display(Match match, Soldier? me, bool covered)
    {
        Zone? zone = null;
        if (me is { Alive: true } && !covered && !match.Frozen)
            foreach (Zone z in match.Zones)
                if (z.Contains(me.GlobalPosition)) zone = z;
        Visible = zone is not null;
        if (zone is null) return;
        _badge.Zone = _zone = zone;
        int percent = Mathf.FloorToInt(Mathf.Abs(zone.Progress) * 100f);
        if (!_shown.Changed((zone, zone.Owner, zone.Contested, percent))) return;
        bool ours = zone.Owner == me!.Team, theirs = zone.Owner is not null && !ours;
        (_title.Text, _note.Text) = zone.Contested ? (Words.Of("ÇEKİŞME"), Words.Of("RAKİP İÇERİDE"))
            : theirs ? (Words.Of("RAKİP BÖLGESİ"), Words.Of("BAYRAK İNİYOR"))
            : ours ? (Words.Of("{0} BÖLGESİ KORUNUYOR", zone.Letter), zone.Place)
            : (Words.Of("{0} BÖLGESİ ALINIYOR", zone.Letter), $"%{percent}");
        _title.AddThemeColorOverride("font_color", zone.Contested ? Palette.Accent.Lightened(0.2f) : HudLook.Name(theirs ? zone.Owner!.Value : me.Team));
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_zone is null) return;
        Ui.Fill(this, new Rect2(Vector2.Zero, Size), Ui.Surface with { A = 0.78f }, 14);
        if (_zone.Contested) Ui.Edge(this, new Rect2(Vector2.Zero, Size), Palette.Accent, 14);
        var bar = new Rect2(Left, 38f, Wide - Left - 14f, 8f);
        Color color = HudLook.Fill(_zone.Progress > 0f ? Team.Blue : Team.Red).Lightened(0.12f);
        Ui.Fill(this, bar, new Color(1f, 1f, 1f, 0.16f), 4);
        if (_zone.Progress != 0f) Ui.Fill(this, bar with { Size = new Vector2(Mathf.Max(8f, bar.Size.X * Mathf.Abs(_zone.Progress)), bar.Size.Y) }, color, 4);
    }
}

/// <summary>Bölge haberleri: üst ortada kısa süre görünen, yazısı kadar geniş kutu. Arka arkaya gelenler sırayla gösterilir.</summary>
public partial class ZoneNews : Control
{
    private const float Wide = 560f, Tall = 46f, Stay = 2.6f, FadeTime = 0.25f;

    private readonly List<(ZoneChange Change, Team Mine)> _queue = [];
    private Label _text = null!;
    private float _left;

    /// <summary>Skor tablosu ya da büyük harita açıkken haber gizlenir; ikisi de bölgelerin son hâlini gösterir.</summary>
    public bool Covered;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(Wide, Tall);
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        AddChild(_text = HudLook.Soft(Ui.Text("", 29, null, HorizontalAlignment.Center, Ui.Bold), 5));
        _text.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    /// <summary>Aynı bölgenin henüz gösterilmemiş eski haberi düşer; sırada en çok üç haber bekler.</summary>
    public void Add(ZoneChange change, Team mine)
    {
        _queue.RemoveAll(q => q.Change.Zone == change.Zone);
        _queue.Add((change, mine));
    }

    public override void _Process(double delta)
    {
        // Bekleyen varsa sıradaki daha çabuk gelir.
        _left -= (float)delta * (_queue.Count > 0 ? 1.8f : 1f);
        if (_left <= 0f && _queue.Count > 0)
        {
            (ZoneChange change, Team mine) = _queue[0];
            _queue.RemoveAt(0);
            _left = Stay;
            _text.Text = Words.Of(change.Owner == mine ? "{0} BÖLGESİ ALINDI"
                : change.Owner is not null ? "RAKİP {0} BÖLGESİNİ ALDI"
                : change.By == mine ? "{0} BÖLGESİ TARAFSIZ KALDI"
                : "{0} BÖLGESİ KAYBEDİLDİ", change.Zone.Letter);
            _text.AddThemeColorOverride("font_color", Palette.Of(change.By).Lightened(0.45f));
            QueueRedraw();
        }
        Visible = _left > 0f && !Covered;
        if (Visible) Modulate = new Color(1f, 1f, 1f, Mathf.Min(1f, Mathf.Min(_left, Stay - _left + 0.05f) / FadeTime));
    }

    public override void _Draw()
    {
        float wide = _text.GetMinimumSize().X + 52f;
        Ui.Fill(this, new Rect2((Size.X - wide) * 0.5f, 0f, wide, Size.Y), Ui.Surface with { A = 0.78f }, 14);
    }
}
