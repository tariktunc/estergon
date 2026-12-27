using System;
using System.Collections.Generic;
using Godot;

namespace Estergon;

/// <summary>Resimli harita seçimi: tek başına oynarken, oda kurarken ve odanın içinde ekranın ilk bölümüdür.</summary>
public partial class Menu
{
    private const int CardSpace = 10;
    /// <summary>Test: harita kartlarını bulur.</summary>
    public static readonly StringName MapGroup = "harita_karti";
    /// <summary>Harita kartları olan formların eni: dört kart geniş, altı kart da tek sırada durur.</summary>
    private static float MapForm => Maps.All.Length > 4 ? 1240f : 960f;

    /// <summary>Haritanın göz hizasından resmi (Varliklar/ekran/harita_(Id).webp, --test=kartresmi üretir); yoksa kart düz renk kalır.</summary>
    private static Texture2D? MapArt(MapPlan plan) =>
        $"res://Varliklar/ekran/harita_{plan.Id}.webp" is var path && ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;

    /// <summary>
    /// Harita kartları: resim, altında ad ve tek satır tanıtım; seçilenin çerçevesi vurgu renginde. width bölümün eni, room içine
    /// sığacak kart sayısı. enabled kapalıyken (odanın konuğu) seçim yalnız görünür.
    /// </summary>
    private static void AddMaps(VBoxContainer column, int size, float width, int room, int selected, Action<int> changed, bool enabled = true)
    {
        selected = Maps.Clamp(selected);
        column.AddChild(Ui.Text(Words.Of("HARİTA"), size, Palette.Muted));
        room = Mathf.Max(room, Maps.All.Length);
        float card = Mathf.Floor((width - CardSpace * (room - 1)) / room);
        HBoxContainer row = Ui.Row(CardSpace);
        column.AddChild(row);
        var group = new ButtonGroup();
        for (int i = 0; i < Maps.All.Length; i++)
        {
            int index = i;
            Button button = MapCard(Maps.All[i], card, Mathf.Round(card * 0.5f), size - 2, enabled, i == selected);
            button.ButtonGroup = group;
            button.SetPressedNoSignal(i == selected);
            button.Pressed += () => changed(index);
            row.AddChild(button);
        }
        column.AddChild(Ui.Gap(4f));
    }

    private static Button MapCard(MapPlan plan, float width, float tall, int size, bool enabled, bool chosen)
    {
        var card = new Button
        {
            ToggleMode = true, CustomMinimumSize = new Vector2(width, tall + size * 2.9f),
            MouseDefaultCursorShape = enabled ? CursorShape.PointingHand : CursorShape.Arrow,
            MouseFilter = enabled ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore, FocusMode = enabled ? FocusModeEnum.All : FocusModeEnum.None,
            Modulate = enabled || chosen ? Colors.White : new Color(1f, 1f, 1f, 0.4f),
        };
        CardLook(card);
        card.AddToGroup(MapGroup);
        VBoxContainer inside = Ui.Column(-1);
        inside.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (inside.OffsetLeft, inside.OffsetTop, inside.OffsetRight, inside.OffsetBottom) = (6f, 6f, -6f, -4f);
        card.AddChild(inside);
        inside.AddChild(new RoundPicture { Texture = MapArt(plan), CustomMinimumSize = new Vector2(0f, tall - 10f) });
        foreach (Label line in new[] { Ui.Text(plan.Name, size + 5, font: Ui.Bold), Ui.Text(Words.Of(plan.Hint), size, Palette.Muted) })
        {
            line.HorizontalAlignment = HorizontalAlignment.Center;
            line.SizeFlagsVertical = SizeFlags.ExpandFill;
            inside.AddChild(line);
        }
        return card;
    }

    /// <summary>Resimli kartın zemini; seçilenin çerçevesi vurgu rengindedir.</summary>
    private static void CardLook(Button card)
    {
        StyleBoxFlat on = Ui.Box(Ui.Chosen, 0, Palette.Accent, 3, 14);
        foreach ((string state, StyleBox look) in new Dictionary<string, StyleBox>
        {
            ["normal"] = Ui.Box(Ui.Raised, 0, radius: 14), ["hover"] = Ui.Box(new Color(1f, 1f, 1f, 0.15f), 0, radius: 14),
            ["pressed"] = on, ["hover_pressed"] = on, ["focus"] = new StyleBoxEmpty(),
        }) card.AddThemeStyleboxOverride(state, look);
    }
}
