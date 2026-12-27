using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Desen örnekleri yan yana: her düğmede desenin resmi, altında adı. Seçme ekranı ve menü kullanır.</summary>
public partial class SkinRow : HBoxContainer
{
    private const float Caption = 28f;

    /// <summary>GunSkin sırasıyla.</summary>
    public IReadOnlyList<Button> Buttons { get; }

    /// <summary>size: bir düğmenin boyu. font: adların yazı boyu.</summary>
    public SkinRow(Vector2 size, int gap, int font, Action<byte> picked)
    {
        AddThemeConstantOverride("separation", gap);
        HBoxContainer made = Ui.Choice([.. Enumerable.Range(0, GunSkins.Count).Select(i => GunSkins.Title((byte)i))], -1, i => picked((byte)i));
        Buttons = [.. made.GetChildren().OfType<Button>()];
        foreach (Button button in Buttons)
        {
            made.RemoveChild(button);
            AddChild(button);
            button.CustomMinimumSize = size;
            button.AddThemeFontSizeOverride("font_size", font);
            foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed" })
            {
                StyleBox box = button.GetThemeStylebox(state);
                (box.ContentMarginLeft, box.ContentMarginRight, box.ContentMarginTop, box.ContentMarginBottom) = (4f, 4f, size.Y - Caption, 2f);
            }
            var picture = new RoundPicture { Texture = GunSkins.Sample((byte)button.GetIndex()), Radius = 6f };
            button.AddChild(picture);
            picture.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            (picture.OffsetLeft, picture.OffsetTop, picture.OffsetRight, picture.OffsetBottom) = (6f, 6f, -6f, -Caption);
        }
        made.Free();
    }

    /// <summary>Seçili deseni işaretler.</summary>
    public void Mark(byte look)
    {
        for (int i = 0; i < Buttons.Count; i++) Buttons[i].SetPressedNoSignal(i == look);
    }
}
