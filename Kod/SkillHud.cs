using System;
using System.Collections.Generic;
using Godot;

namespace Estergon;

/// <summary>
/// Can panosunun solundaki üç yetenek hücresi: simge, köşede tuş, çevrede bekleme halkası. Süren yetenek vurgu renginde azalır, T alttan dolar,
/// kor E hücresinin, kalan fırlamalar T hücresinin alt kenarında noktadır.
/// </summary>
public partial class SkillBar : Control
{
    public const float Cell = 60f, Gap = 8f, Wide = Cell * 3f + Gap * 2f;

    private Match _match = null!;
    private Soldier _me = null!;
    private readonly float[] _rest = new float[2]; // Süren beklemenin başındaki uzunluk
    private readonly float[] _denied = new float[SkillState.Slots];
    private Shown<(SkillKind, bool, int, int, int, int, int, int)> _picture;
    private bool _full = true;

    public void Setup(Match match, Soldier me) => (_match, _me) = (match, me);

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
        (OffsetLeft, OffsetRight, OffsetTop, OffsetBottom) = (-383f, -383f + Wide, -HudLook.Edge - Cell, -HudLook.Edge);
        Visible = false;
        _match.SkillDenied += OnDenied;
    }

    public override void _ExitTree() => _match.SkillDenied -= OnDenied;

    /// <summary>Bir hücrenin ekrandaki alanı.</summary>
    public Rect2 AreaOf(int index) => new(GlobalPosition + new Vector2(index * (Cell + Gap), 0f), Vector2.One * Cell);

    private void OnDenied(SkillSlot slot, Refusal reason)
    {
        _denied[(int)slot] = 0.25f;
        _match.Effects.SkillDenied();
    }

    public override void _Process(double delta)
    {
        SkillState skill = _me.Skill;
        Visible = skill.Usable && !_match.Over;
        if (!Visible) return;
        if (skill.PowerReady && !_full && _me.Alive) _match.Effects.SkillCharged();
        _full = skill.PowerReady;
        int denied = 0;
        for (int i = 0; i < _denied.Length; i++)
        {
            _denied[i] = Mathf.Max(0f, _denied[i] - (float)delta);
            if (_denied[i] > 0f) denied |= 1 << i;
        }
        for (int i = 0; i < 2; i++)
        {
            float rest = skill.Rest((SkillSlot)i);
            _rest[i] = rest <= 0f ? 0f : Mathf.Max(_rest[i], rest);
        }
        int locks = (skill.Mute > 0f ? 1 : 0) | (skill.Active(SkillSlot.Power) && skill.Set.PowerLocks ? 2 : 0) | (_me.Alive ? 0 : 4) | (skill.Windup > 0f ? 8 : 0) | denied << 4;
        if (_picture.Changed((skill.Kit[SkillSlot.One]!.Kind, _full, Ring(SkillSlot.One), Ring(SkillSlot.Two), Ring(SkillSlot.Power), Mathf.FloorToInt(skill.Charge), skill.Embers | skill.Dashes << 4, locks))) QueueRedraw();
    }

    /// <summary>Hücrenin halkası yüzde birlerle; süren etkide eksi.</summary>
    private int Ring(SkillSlot slot)
    {
        SkillState skill = _me.Skill;
        if (skill.Active(slot)) return -1 - Mathf.CeilToInt(skill.Share(slot) * 100f);
        if (slot == SkillSlot.Power) return Mathf.CeilToInt(skill.Windup / SkillTable.Windup * 100f);
        float all = _rest[(int)slot];
        return all <= 0f ? 0 : Mathf.CeilToInt(skill.Rest(slot) / all * 100f);
    }

    public override void _Draw()
    {
        SkillState skill = _me.Skill;
        if (!skill.Usable) return;
        for (int i = 0; i < SkillState.Slots; i++)
        {
            var slot = (SkillSlot)i;
            var area = new Rect2(i * (Cell + Gap), 0f, Cell, Cell);
            Vector2 middle = area.GetCenter() + new Vector2(4f, 0f);
            bool active = skill.Active(slot), power = slot == SkillSlot.Power, locked = !_me.Alive || skill.Mute > 0f || !power && skill.Active(SkillSlot.Power) && skill.Set.PowerLocks;
            int ring = Ring(slot);
            bool ready = !locked && !active && (power ? _full && skill.Windup <= 0f : ring == 0 && (!skill.Set.Burns || skill.Embers > 0));

            Ui.Fill(this, area, HudLook.Dark, Ui.Round);
            if (power && !active && skill.Charge >= 1f)
            {
                float tall = Mathf.Max(6f, Cell * skill.Charge / SkillTable.Full);
                Ui.Fill(this, new Rect2(area.Position.X, Cell - tall, Cell, tall), Palette.Accent with { A = _full ? 0.38f : 0.22f }, Mathf.Min(Ui.Round, (int)(tall * 0.5f)));
            }
            Color color = _denied[i] > 0f ? HudLook.Warn : active ? Palette.Accent : ready ? Palette.Text : HudLook.Dim with { A = 0.5f };
            SkillIcon.Draw(this, middle, skill.Kit[slot]!.Kind, color, 0.9f);
            float share = active ? skill.Share(slot) : ring / 100f;
            if (share > 0f)
            {
                DrawArc(middle, 20f, 0f, Mathf.Tau, 40, new Color(1f, 1f, 1f, 0.14f), 3f, true);
                DrawArc(middle, 20f, -Mathf.Pi * 0.5f, -Mathf.Pi * 0.5f + Mathf.Tau * share, 40, active || power ? Palette.Accent : HudLook.Dim, 3f, true);
            }
            if (ready && power || active) Ui.Edge(this, area, Palette.Accent, Ui.Round);
            DrawString(Ui.Bold, area.Position + new Vector2(8f, 18f), Skills.KeyOf(slot), HorizontalAlignment.Left, -1f, 18, ready || active ? Palette.Text : HudLook.Dim);
            bool dashes = power && active && skill.Set.Repeats(slot); // KANAT'ta kalan fırlamalar
            if (!dashes && (slot != SkillSlot.One || !skill.Set.Burns)) continue;
            (int full, int most) = dashes ? (skill.Dashes, SkillTable.Kanat.Dashes) : (skill.Embers, SkillTable.Kor.Most);
            for (int k = 0; k < most; k++)
            {
                var at = new Vector2(area.GetCenter().X + (k - 1) * 11f, Cell - 7f);
                DrawCircle(at, 4.2f, HudLook.Ink, antialiased: true);
                DrawCircle(at, 3f, k < full ? Palette.Accent : new Color(1f, 1f, 1f, 0.22f), antialiased: true);
            }
        }
    }
}

/// <summary>Yeteneklerin kodla çizilen simgeleri; 28 birimlik kareye sığar. Karakter ekranı da bunları kullanır.</summary>
public static class SkillIcon
{
    public static void Draw(CanvasItem on, Vector2 c, SkillKind kind, Color color, float size = 1f)
    {
        float thick = 2.6f * size;
        Vector2 P(float x, float y) => c + new Vector2(x, y) * size;
        void Line(params float[] xy)
        {
            var points = new Vector2[xy.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = P(xy[i * 2], xy[i * 2 + 1]);
            on.DrawPolyline(points, color, thick, true);
        }
        void Shape(params float[] xy)
        {
            var points = new Vector2[xy.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = P(xy[i * 2], xy[i * 2 + 1]);
            on.DrawColoredPolygon(points, color);
        }
        void Arc(float x, float y, float r, float from, float to) => on.DrawArc(P(x, y), r * size, Mathf.DegToRad(from), Mathf.DegToRad(to), 24, color, thick, true);
        void Dot(float x, float y, float r) => on.DrawCircle(P(x, y), r * size, color, antialiased: true);

        switch (kind)
        {
            case SkillKind.Sargi: Line(-11, 5, -5, 11, 11, -5, 5, -11, -11, 5); Line(-3, 3, 3, -3); break; // Bant
            case SkillKind.Duduk: Arc(4, 3, 7, 0, 360); Line(4, -4, -12, -4, -12, 1, -3, 1); Line(6, -9, 8, -13); break;
            case SkillKind.Semaver: Line(-7, -5, 7, -5, 5, 8, -5, 8, -7, -5); Line(-8, 12, 8, 12); Line(-3, -9, 3, -9); Line(0, -9, 0, -13); Line(7, 0, 12, 0); break;
            case SkillKind.DortGoz: foreach ((float x, float y) in new[] { (-6f, -5f), (6f, -5f), (-6f, 6f), (6f, 6f) }) Arc(x, y, 4, 0, 360); break;
            case SkillKind.Cingirak: Line(-9, 7, -6, 3, -6, -3, -3, -8, 3, -8, 6, -3, 6, 3, 9, 7, -9, 7); Dot(0, 11, 2.4f); Line(0, -8, 0, -12); break;
            case SkillKind.TanVakti: Arc(0, 6, 6, 180, 360); Line(-13, 6, 13, 6); Line(0, -6, 0, -11); Line(-8, -2, -12, -6); Line(8, -2, 12, -6); break;
            case SkillKind.Yanki: Dot(-8, 0, 3); Arc(-8, 0, 9, -45, 45); Arc(-8, 0, 15, -45, 45); Arc(-8, 0, 21, -40, 40); break;
            case SkillKind.Kulak: Arc(0, -3, 8, 170, 380); Line(8, 0, 3, 6, 2, 11, -3, 11); Arc(0, -3, 3, 180, 360); break;
            case SkillKind.Gumburtu: Arc(0, -6, 3, 0, 360); Line(-10, -5, -10, 6); Line(10, -5, 10, 6); Line(-10, -5, 0, -9, 10, -5, 0, -1, -10, -5); Line(-10, 6, 0, 10, 10, 6); break;
            case SkillKind.OmuzZirhi: Line(-7, -2, -7, 6, 0, 12, 7, 6, 7, -2); Line(-4, -10, 0, -6, 4, -10); Shape(-5, -11, -13, -7, -14, 1, -7, 0); Shape(5, -11, 13, -7, 14, 1, 7, 0); break; // Omuzluklu göğüs zırhı
            case SkillKind.Kopuk: Arc(-6, 4, 5, 0, 360); Arc(5, 5, 6, 0, 360); Arc(0, -6, 5, 0, 360); break;
            case SkillKind.Kale: Line(-11, 11, -11, -9, -5, -9, -5, -4, -3, -4, -3, -9, 3, -9, 3, -4, 5, -4, 5, -9, 11, -9, 11, 11, -11, 11); break;
            case SkillKind.Keski: Shape(-10, 12, -6, 12, 12, -8, 9, -12); Line(-12, 6, -4, 13); break;
            case SkillKind.Savurma: Arc(-14, 0, 14, -62, 62); Line(13, 8, 3, 1, 10, -10); Line(4, -9, 10, -10, 12, -4); break; // Perdeden seken mermi
            case SkillKind.TamGuc: Shape(-9, 12, -5, 12, 7, -10, 4, -13); Line(8, 2, 13, 0); Line(6, 8, 11, 10); Line(-6, -3, -11, -6); break;
            case SkillKind.Sekis: Line(-12, 0, 5, 0); Line(1, -8, 9, 0, 1, 8); Line(-12, -6, -5, -6); Line(-12, 6, -5, 6); break;
            case SkillKind.SessizAyak: Line(-6, -11, -6, 3, 9, 6, 9, 10, -9, 10, -9, -11, -6, -11); Line(-13, -8, 13, 13); break;
            case SkillKind.Kanat: Line(-12, 8, 12, -9, 5, 6, -2, 3, -5, 11, -12, 8); break;
            case SkillKind.Onarim: Arc(5, -5, 6, -20, 290); Line(1, -1, -10, 10); Line(-4, 9, -10, 10, -9, 4); break; // Anahtar
            case SkillKind.Kizisma: Flame(1f); break;
            case SkillKind.Harlama: Flame(1.15f); Line(-11, -4, -13, 2, -11, 8); Line(11, -4, 13, 2, 11, 8); break;
        }

        void Flame(float k)
        {
            Line(0, 11 * k, -6 * k, 8 * k, -7 * k, 1 * k, -3 * k, -4 * k, -1 * k, -12 * k, 5 * k, -5 * k, 7 * k, 2 * k, 5 * k, 8 * k, 0, 11 * k);
            Shape(0, 8 * k, -3 * k, 5 * k, 0, -1 * k, 3 * k, 5 * k);
        }
    }
}

/// <summary>Yetenek hücrelerinin üstündeki tek söz: oyuncunun başına gelen (görüldü, yavaşladı, yeteneği sustu).</summary>
public partial class SkillWord : PanelContainer
{
    private Label _text = null!;
    private Shown<string> _shown;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", Ui.Box(HudLook.Dark, 12));
        SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
        GrowHorizontal = GrowDirection.Both;
        GrowVertical = GrowDirection.Begin;
        OffsetLeft = OffsetRight = -383f + SkillBar.Wide * 0.5f;
        OffsetTop = OffsetBottom = -HudLook.Edge - SkillBar.Cell - 12f;
        AddChild(_text = Ui.Text("", 23, HudLook.Warn, HorizontalAlignment.Center, Ui.Bold));
        Visible = false;
    }

    public void Display(Soldier me, bool hidden)
    {
        SkillState skill = me.Skill;
        string word = hidden || !me.Alive ? "" : skill.Mute > 0f ? Words.Of(SkillTable.Muted) : skill.Slowed ? Words.Of(SkillTable.Slowed) : skill.Seen > 0f ? Words.Of(SkillTable.Seen) : "";
        if (!_shown.Changed(word)) return;
        Visible = word.Length > 0;
        _text.Text = word;
    }
}

public partial class Hud
{
    private const float FirstTime = 6f, CounterTime = 4f;
    private static readonly int[] _countered = new int[Enum.GetValues<SkillKind>().Length]; // Bu oturumda kaç kez gösterildi
    private SkillWord? _word;
    private float _firstLeft = FirstTime, _counterLeft;
    private string _counter = "";

    /// <summary>Denemeler: karşılık ipuçları yeniden sayılsın.</summary>
    public static void ForgetCounters() => Array.Clear(_countered);

    private void BuildSkills(Soldier me)
    {
        if (!Skills.On) return;
        var bar = new SkillBar();
        bar.Setup(_match, me);
        AddChild(bar);
        AddChild(_word = new SkillWord());
        var streaks = new DashStreaks();
        streaks.Setup(me);
        AddChild(streaks);
        _match.SkillStarted += OnSkill;
    }

    private void DropSkills()
    {
        if (_word is not null) _match.SkillStarted -= OnSkill;
    }

    /// <summary>Yakındaki düşman güçlü yeteneğini açtı: ilk birkaç kez ne yapılacağı yazar.</summary>
    private void OnSkill(SkillEvent e)
    {
        if (e.Slot != SkillSlot.Power || e.Age > 1f || e.Skill.Counter.Length == 0 || _match.LocalSoldier is not { Alive: true } me || !_match.Hostile(me, e.Soldier)) return;
        if (me.GlobalPosition.DistanceTo(e.Soldier.GlobalPosition) > SkillTable.CounterRange || ++_countered[(int)e.Skill.Kind] > SkillTable.CounterTimes) return;
        (_counter, _counterLeft) = (Words.Of(e.Skill.Counter), CounterTime);
    }

    /// <summary>true: ipucu yerini yetenek yazısı aldı. calm: silahın söyleyeceği bir şey yok.</summary>
    private bool SkillHint(Soldier me, bool calm)
    {
        if (_counterLeft > 0f) _hint.Display("", _counter);
        else if (calm && _firstLeft > 0f && me.Skill.Usable) _hint.Display("", Words.Of(SkillTable.FirstLife));
        else return false;
        return true;
    }

    private void StepSkills(Soldier me, float dt)
    {
        _counterLeft = me.Alive ? _counterLeft - dt : 0f;
        if (me.Skill.Usable && me.Alive && !Picking) _firstLeft -= dt;
        _word?.Display(me, Picking);
    }
}
