using Godot;

namespace Estergon;

/// <summary>Bomba simgeleri: düz çizimler, boyları verilen kutuya göre.</summary>
public partial class GrenadeIcon : Control
{
    private GrenadeKind _kind;
    private readonly Color _color;

    public GrenadeIcon() : this(GrenadeKind.Frag, 24f, Palette.Text) { }

    public GrenadeIcon(GrenadeKind kind, float size, Color color)
    {
        (_kind, _color) = (kind, color);
        CustomMinimumSize = Vector2.One * size;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public GrenadeKind Kind
    {
        set
        {
            if (_kind == value) return;
            _kind = value;
            QueueRedraw();
        }
    }

    public override void _Draw() => Paint(this, _kind, Size * 0.5f, CustomMinimumSize.X, _color, HudLook.Ink);

    public static void Paint(CanvasItem on, GrenadeKind kind, Vector2 center, float size, Color color, Color hole)
    {
        Vector2 At(float x, float y) => center + new Vector2(x, y) * size;
        void Block(float x, float y, float wide, float tall, Color with) => on.DrawRect(new Rect2(At(x, y), new Vector2(wide, tall) * size), with);
        switch (kind)
        {
            case GrenadeKind.Frag:
                on.DrawCircle(At(-0.04f, 0.13f), size * 0.31f, color, antialiased: true);
                Block(-0.13f, -0.32f, 0.18f, 0.18f, color);
                on.DrawPolyline([At(-0.15f, -0.36f), At(0.12f, -0.36f), At(0.34f, -0.12f), At(0.34f, 0.10f)], color, size * 0.075f, true);
                on.DrawArc(At(-0.24f, -0.27f), size * 0.10f, 0f, Mathf.Tau, 16, color, size * 0.045f, true);
                break;
            case GrenadeKind.Flash:
                Block(-0.19f, -0.18f, 0.34f, 0.08f, color);
                Block(-0.16f, -0.08f, 0.28f, 0.44f, color);
                Block(-0.19f, 0.38f, 0.34f, 0.08f, color);
                Block(-0.10f, -0.36f, 0.16f, 0.16f, color);
                on.DrawPolyline([At(-0.12f, -0.40f), At(0.10f, -0.40f), At(0.26f, -0.20f), At(0.26f, 0.12f)], color, size * 0.07f, true);
                foreach (float y in new[] { 0.02f, 0.16f, 0.28f }) on.DrawCircle(At(-0.02f, y), size * 0.045f, hole, antialiased: true);
                break;
            case GrenadeKind.Fire:
                on.DrawColoredPolygon([At(0.02f, -0.48f), At(0.15f, -0.24f), At(0.23f, -0.30f), At(0.34f, 0.02f), At(0.30f, 0.27f), At(0.14f, 0.45f), At(-0.12f, 0.45f), At(-0.29f, 0.28f), At(-0.33f, 0.06f), At(-0.22f, -0.12f), At(-0.13f, -0.02f)], color);
                on.DrawColoredPolygon([At(0.03f, -0.02f), At(0.16f, 0.20f), At(0.12f, 0.36f), At(0f, 0.42f), At(-0.12f, 0.36f), At(-0.15f, 0.22f)], hole);
                break;
            default:
                on.DrawCircle(At(-0.20f, 0.16f), size * 0.17f, color, antialiased: true);
                on.DrawCircle(At(0.01f, 0f), size * 0.24f, color, antialiased: true);
                on.DrawCircle(At(0.23f, 0.13f), size * 0.18f, color, antialiased: true);
                Block(-0.24f, 0.14f, 0.50f, 0.19f, color);
                on.DrawLine(At(-0.30f, 0.43f), At(0.20f, 0.43f), color, size * 0.065f);
                break;
        }
    }
}

/// <summary>Can panosunun üstünde dört bomba: seçili olan belirgin, biten sönük. Solda ele alma, sağda atma tuşu.</summary>
public partial class GrenadeStrip : Control
{
    private const float Wide = Vitals.Wide, Tall = 44f, Under = Vitals.Tall + 10f, Cell = 46f, Gap = 6f, First = 32f;

    private Soldier _me = null!;
    private Label _name = null!, _take = null!, _throw = null!;
    private Shown<(int, GrenadeKind, HeldSlot, bool)> _picture;

    public void Setup(Soldier me) => _me = me;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
        OffsetLeft = -HudLook.Edge - Wide;
        OffsetRight = -HudLook.Edge;
        OffsetTop = -HudLook.Edge - Under - Tall;
        OffsetBottom = -HudLook.Edge - Under;
        AddChild(_take = Ui.Text("4", 19, null, HorizontalAlignment.Center, Ui.Bold));
        AddChild(_throw = Ui.Text("G", 19, null, HorizontalAlignment.Center, Ui.Bold));
        AddChild(_name = HudLook.Soft(Ui.Text("", 21, null, HorizontalAlignment.Right), 4));
        HudLook.OnLine(_take, 0f, Tall * 0.5f + 7f, 22f);
        HudLook.OnLine(_throw, Wide - 22f, Tall * 0.5f + 7f, 22f);
        HudLook.OnLine(_name, Wide - 200f, -10f, 200f);
    }

    public static string NameOf(GrenadeKind kind) => kind switch
    {
        GrenadeKind.Frag => Words.Of("EL BOMBASI"),
        GrenadeKind.Flash => Words.Of("FLAŞ"),
        GrenadeKind.Fire => Words.Of("YANICI"),
        _ => Words.Of("SİS"),
    };

    public override void _Process(double delta)
    {
        int left = 0;
        for (int i = 0; i < GrenadeRules.Kinds; i++) left |= _me.Belt.Of((GrenadeKind)i) << i;
        if (!_picture.Changed((left, _me.Belt.Selected, _me.Held, _me.Alive))) return;
        _name.Text = _me.Alive && _me.Held == HeldSlot.Bomb ? NameOf(_me.Belt.Selected) : "";
        Modulate = new Color(1f, 1f, 1f, _me.Alive ? 1f : 0.45f);
        _take.Visible = _throw.Visible = left != 0;
        QueueRedraw();
    }

    public override void _Draw()
    {
        bool held = _me.Held == HeldSlot.Bomb;
        for (int i = 0; i < GrenadeRules.Kinds; i++)
        {
            var kind = (GrenadeKind)i;
            bool have = _me.Belt.Of(kind) > 0, on = have && kind == _me.Belt.Selected;
            var box = new Rect2(First + i * (Cell + Gap), 0f, Cell, Tall);
            Ui.Fill(this, box, on && held ? Ui.Chosen : HudLook.Dark with { A = have ? HudLook.Dark.A : 0.4f });
            if (on) Ui.Edge(this, box, held ? Palette.Accent : Palette.Text with { A = 0.75f });
            GrenadeIcon.Paint(this, kind, box.GetCenter(), 31f, on ? Palette.Text : new Color(1f, 1f, 1f, have ? 0.62f : 0.13f), have ? HudLook.Ink : new Color(0f, 0f, 0f, 0f));
        }
        if (!_take.Visible) return;
        foreach (float left in new[] { 0f, Wide - 22f }) Ui.Fill(this, new Rect2(left, Tall * 0.5f - 12f, 22f, 24f), HudLook.Dark, Ui.Tiny); // Tuşların zemini
    }
}

/// <summary>Flaşın beyazı ve sisin içinde kalan gözün önündeki perde. Göstergelerin altında kalır.</summary>
public partial class Veil : ColorRect
{
    private Match _match = null!;
    private Shown<Color> _shown;

    public void Setup(Match match) => _match = match;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        Color = Colors.Transparent;
    }

    /// <summary>Beyazın gücü: körlüğün ilk yarısında tam, sonra yavaşça açılır.</summary>
    public static float White(float left, float total) => left <= 0f ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp(left / (total * 0.55f), 0f, 1f));

    public override void _Process(double delta)
    {
        if (!IsInstanceValid(_match) || !_match.IsInsideTree() || _match.LocalSoldier is not { } me) return;
        (float left, float total) = _match.Grenades.BlindOf(me);
        float white = White(left, total);
        // Kamera duman öbeklerinin içindeyken onlar görünmez olur; boşluğu bu perde kapatır.
        float fog = GetViewport().GetCamera3D() is { } camera ? Mathf.SmoothStep(0f, 0.45f, _match.Grenades.Fog(camera.GlobalPosition)) * 0.88f : 0f;
        Color wanted = new Color(0.66f, 0.66f, 0.64f, fog).Blend(new Color(1f, 1f, 1f, white));
        if (_shown.Changed(wanted)) Color = wanted;
    }
}
