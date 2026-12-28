using Godot;

namespace Estergon;

/// <summary>
/// Sağ altta taşınan silahlar: 1 ana silah, 2 tabanca, 3 bıçak, 4 bombalar. Hiç kaybolmaz.
/// Eldeki satır geniş, adlı ve turuncu çerçevelidir. Eldeki değişince hepsi parlar, sonra ötekiler yarı saydama iner.
/// </summary>
public partial class WeaponList : Control
{
    private const float Wide = 226f, Narrow = 158f, Line = 36f, Gap = 3f, Pad = 10f;
    private const float Icon = 92f, Cell = 26f, Cells = Wide - Pad - 12f - Cell * GrenadeRules.Kinds; // Cells: bomba hücrelerinin solu
    private const float Tall = Line * 4f + Gap * 3f, Stay = 3f, Calm = 0.55f;
    private const int Letter = 18; // 1280x720'de 14 piksel

    /// <summary>Zemin ile içindekiler ayrı söner: beyaz duvarın önünde sönük simgenin arkası koyu kalsın.</summary>
    private sealed class Row
    {
        public HeldSlot Slot;
        public Control Back = null!, Front = null!;
        public Label Name = null!;
        public RifleIcon? Gun;
    }

    private readonly Row[] _rows = new Row[4];
    private Soldier _me = null!;
    private Shown<(HeldSlot, HeldSlot, WeaponKind, WeaponKind, (WeaponKind, byte), int, GrenadeKind, bool, bool, bool)> _state;
    private float _glow, _left;

    public void Setup(Soldier me) => _me = me;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
        OffsetLeft = -HudLook.Edge - Wide;
        OffsetRight = -HudLook.Edge;
        OffsetTop = -HudLook.Edge - Tall;
        OffsetBottom = -HudLook.Edge;
        for (int i = 0; i < _rows.Length; i++) _rows[i] = Build((HeldSlot)i);
    }

    private Row Build(HeldSlot slot)
    {
        var row = new Row
        {
            Slot = slot,
            Back = new Control { Position = new Vector2(0f, (int)slot * (Line + Gap)), Size = new Vector2(Wide, Line), MouseFilter = MouseFilterEnum.Ignore },
            Front = new Control { Size = new Vector2(Wide, Line), MouseFilter = MouseFilterEnum.Ignore },
            Name = Ui.Text("", Letter, Colors.White, font: Ui.Semi),
        };
        row.Back.Draw += () => PaintBack(row);
        row.Front.Draw += () => PaintFront(row);
        row.Front.AddChild(row.Name);
        HudLook.OnLine(row.Name, Pad + 12f, Line * 0.5f + 6f, 76f);
        if (slot != HeldSlot.Bomb)
        {
            float wide = slot == HeldSlot.Main ? Icon : Icon * 0.8f; // Bıçak tüfek kadar uzun görünmesin.
            row.Front.AddChild(row.Gun = new RifleIcon(_me.In(slot).Kind, wide, Colors.White, flip: true, tall: 26f, right: true));
            row.Gun.Position = new Vector2(Wide - Pad - wide, 5f);
        }
        row.Back.AddChild(row.Front);
        AddChild(row.Back);
        return row;
    }

    public void Display(float delta)
    {
        int bombs = 0;
        for (int i = 0; i < GrenadeRules.Kinds; i++) bombs |= _me.Belt.Of((GrenadeKind)i) << i;
        bool news = _state.Changed((_me.Held, _me.Previous, _me.Main.Kind, _me.Sidearm.Kind, (_me.Blade.Kind, _me.Blade.Look), bombs, _me.Belt.Selected, _me.Main.Empty, _me.Sidearm.Empty, _me.Alive));
        if (news) Refresh();
        _left = news ? Stay : _left - delta;
        float glow = _left > 0f ? 1f : Mathf.MoveToward(_glow, 0f, delta * 1.6f);
        if (glow == _glow && !news) return;
        _glow = glow;
        foreach (Row row in _rows)
        {
            float share = row.Slot == _me.Held ? 1f : glow;
            row.Back.SelfModulate = new Color(1f, 1f, 1f, Mathf.Lerp(0.9f, 1f, share));
            row.Front.Modulate = new Color(1f, 1f, 1f, Mathf.Lerp(Calm, 1f, share));
        }
    }

    private void Refresh()
    {
        Modulate = new Color(1f, 1f, 1f, _me.Alive ? 1f : 0.45f);
        foreach (Row row in _rows)
        {
            row.Name.Visible = row.Slot == _me.Held;
            Weapon weapon = _me.In(row.Slot);
            row.Name.Text = row.Gun is null ? NameOf(_me.Belt.Selected) : _me.Slaps && weapon.Kind == WeaponKind.Knife ? Looks.Title(weapon.Kind, weapon.Look) : weapon.Spec.Title;
            if (row.Gun is { } gun)
            {
                gun.Show(weapon.Kind, weapon.Look);
                gun.Modulate = weapon.Empty ? HudLook.Warn : Palette.Text;
            }
            row.Back.QueueRedraw();
            row.Front.QueueRedraw();
        }
    }

    private static string NameOf(GrenadeKind kind) => kind switch
    {
        GrenadeKind.Frag => Words.Of("EL BOMBASI"),
        GrenadeKind.Flash => Words.Of("FLAŞ"),
        GrenadeKind.Fire => Words.Of("YANICI"),
        _ => Words.Of("SİS"),
    };

    /// <summary>Satırın solu: eldeki satır adına yer açmak için sola uzar.</summary>
    private float Left(Row row) => row.Slot == _me.Held ? 0f : Wide - Narrow;

    private void PaintBack(Row row)
    {
        var all = new Rect2(Left(row), 0f, Wide - Left(row), Line);
        Ui.Fill(row.Back, all, row.Slot == _me.Held ? Ui.Chosen : HudLook.Dark);
        if (row.Slot == _me.Held) Ui.Edge(row.Back, all, Palette.Accent);
    }

    private void PaintFront(Row row)
    {
        bool bomb = row.Slot == HeldSlot.Bomb, held = row.Slot == _me.Held;
        Color key = bomb && !_me.Belt.Any ? Palette.Text with { A = 0.2f } : held ? Palette.Accent : Palette.Text;
        Write(row.Front, Left(row) + Pad, ((int)row.Slot + 1).ToString(), key);
        if (row.Slot == _me.Previous && !held)
        {
            Ui.Fill(row.Front, new Rect2(Left(row) + Pad + 15f, Line * 0.5f - 9f, 17f, 18f), new Color(1f, 1f, 1f, 0.16f), 4);
            Write(row.Front, Left(row) + Pad + 19f, "Q", Palette.Text);
        }
        if (!bomb) return;

        for (int i = 0; i < GrenadeRules.Kinds; i++)
        {
            var kind = (GrenadeKind)i;
            bool have = _me.Belt.Of(kind) > 0, next = have && kind == _me.Belt.Coming;
            var box = new Rect2(Cells + i * Cell, 4f, Cell, Line - 8f);
            if (next) Ui.Fill(row.Front, box, held ? Palette.Accent : new Color(1f, 1f, 1f, 0.2f), Ui.Tiny);
            Color color = next && held ? HudLook.Ink : Palette.Text with { A = next ? 1f : have ? 0.7f : 0.14f };
            GrenadeIcon.Paint(row.Front, kind, box.GetCenter(), 23f, color, !have ? Colors.Transparent : next && held ? Palette.Accent : HudLook.Ink);
        }
        Write(row.Front, Wide - Pad - 8f, "G", key);
    }

    private static void Write(Control on, float left, string text, Color color) =>
        on.DrawString(Ui.Bold, new Vector2(left, Line * 0.5f + 6f), text, HorizontalAlignment.Left, -1f, Letter, color);
}
