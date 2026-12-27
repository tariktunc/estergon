using System;
using Godot;

namespace Estergon;

/// <summary>Ayarların hız ve bakım bölümü: kare sınırı, netlik, dosya doğrulama ve sıfırlama.</summary>
public partial class Menu
{
    /// <summary>Oyuncu dosyaların doğrulanmasını istedi.</summary>
    public event Action? CheckRequested;

    /// <summary>EKRAN: ekranın yenileme hızı. Mac'te çözünürlüğü TownLight ayarlar, netlik satırı yoktur.</summary>
    private static void AddPace(VBoxContainer column)
    {
        Control limit = Ui.Options(Words.Of("KARE SINIRI"), [Words.Of("EKRAN"), "60", "120", "144", Words.Of("YOK")], (int)GameSettings.FrameLimit, i => { GameSettings.FrameLimit = (FrameLimit)i; GameSettings.Save(); });
        // Beş seçenek dar sütuna da sığsın diye düğmelerin yan boşluğu azaltılır.
        foreach (Node button in limit.FindChildren("*", "Button", true, false))
            foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed", "focus", "disabled" })
            {
                var box = (StyleBox)((Button)button).GetThemeStylebox(state).Duplicate();
                box.ContentMarginLeft = box.ContentMarginRight = 5f;
                ((Button)button).AddThemeStyleboxOverride(state, box);
            }
        column.AddChild(limit);
        if (RenderScale.Available)
            column.AddChild(Ui.Options(Words.Of("NETLİK"), [Words.Of("HIZLI"), Words.Of("DENGELİ"), Words.Of("TAM")], (int)GameSettings.Sharpness, i => { GameSettings.Sharpness = (Sharpness)i; GameSettings.Save(); RenderScale.Apply(); }));
    }

    /// <summary>Verilen düğmenin yanına dosya denetimiyle ayar sıfırlamayı koyar.</summary>
    private HBoxContainer CareRow(Button first)
    {
        HBoxContainer row = Ui.Row(14);
        foreach (Button button in new[] { first, Ui.Button(Words.Of("DOSYALARI DOĞRULA"), 21, () => CheckRequested?.Invoke()), Ui.Button(Words.Of("AYARLARI SIFIRLA"), 21, ShowReset) })
        {
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            row.AddChild(button);
        }
        return row;
    }

    /// <summary>Sıfırlamadan önce sorar; Esc vazgeçer.</summary>
    private void ShowReset()
    {
        Control root = Open("ayarlar", 0.6f);
        _back = ShowSettings;
        PanelContainer panel = Ui.Panel(38, new Color(0.03f, 0.04f, 0.05f, 0.94f), Palette.Accent);
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        panel.GrowHorizontal = GrowDirection.Both;
        panel.GrowVertical = GrowDirection.Both;
        root.AddChild(panel);
        VBoxContainer column = Ui.Column(12);
        panel.AddChild(column);
        column.AddChild(Ui.Text(Words.Of("BÜTÜN AYARLAR SIFIRLANSIN MI?"), 46, Palette.Accent));
        column.AddChild(Ui.Text(Words.Of("Bütün ayarlar oyunla gelen hâline döner. Adın ve dilin değişmez."), 24));
        column.AddChild(Ui.Gap(8f));
        HBoxContainer row = Ui.Row(14);
        column.AddChild(row);
        Button yes = Ui.Button(Words.Of("SIFIRLA"), 26, () =>
        {
            GameSettings.Reset();
            DifficultyChanged?.Invoke();
            ShowSettings();
        }), no = Ui.Button(Words.Of("VAZGEÇ"), 26, ShowSettings, ButtonLook.Primary);
        foreach (Button button in new[] { no, yes })
        {
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            row.AddChild(button);
        }
        no.GrabFocus(); // Yanlışlıkla Enter'a basınca ayarlar gitmesin.
    }
}
