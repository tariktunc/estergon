using System;
using Godot;

namespace Estergon;

/// <summary>Ayarların BAKIM bölümü: seyrek kullanılan dosya doğrulama, hata kaydı ve sıfırlama.</summary>
public partial class Menu
{
    /// <summary>Oyuncu dosyaların doğrulanmasını istedi.</summary>
    public event Action? CheckRequested;

    private void FillCare(bool inMatch, Action again)
    {
        PageTitle(Words.Of("BAKIM"));
        Button check = Ui.Button(Words.Of("DOSYALARI DOĞRULA"), 21, () => CheckRequested?.Invoke());
        check.Disabled = inMatch; // Onarım oyunu yeniden açar.
        CareRow(Words.Of("OYUN DOSYALARI"), inMatch ? Words.Of("Maçtan çıkınca doğrulanabilir") : Words.Of("Bozuk ya da eksik dosyaları bulur ve onarır"), check);

        // İkisi de önce sıradaki satırları diske yazar.
        Button show = Ui.Button(Words.Of("GÖSTER"), 21, () =>
        {
            if (Journal.Current is not { } journal) return;
            journal.Flush(true);
            OS.ShellShowInFileManager(journal.Path);
        }), copy = null!;
        copy = Ui.Button(Words.Of("KOPYALA"), 21, () =>
        {
            if (Journal.Current is not { } journal) return;
            DisplayServer.ClipboardSet(journal.Text());
            copy.Text = Words.Of("KOPYALANDI");
        });
        show.Disabled = copy.Disabled = Journal.Current is null; // Klasöre yazılamadıysa kayıt yoktur.
        CareRow(Words.Of("HATA KAYDI"), Words.Of("Oyun donar ya da kapanırsa bunu gönder"), show, copy);
        CareRow(Words.Of("BÜTÜN AYARLAR"), Words.Of("Her şey oyunla gelen hâline döner"), Ui.Button(Words.Of("AYARLARI SIFIRLA"), 21, () => ShowReset(inMatch, again)));
    }

    private void CareRow(string title, string hint, params Button[] buttons)
    {
        HBoxContainer row = Ui.Row(8);
        foreach (Button button in buttons)
        {
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            row.AddChild(button);
        }
        _page.AddChild(Ui.Setting(title, row, ControlWide, hint));
    }

    /// <summary>Sıfırlamadan önce sorar; Esc vazgeçer.</summary>
    private void ShowReset(bool inMatch, Action again)
    {
        Control root = Open(inMatch ? null : "ayarlar", 0.6f);
        _back = again;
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
            again();
        }), no = Ui.Button(Words.Of("VAZGEÇ"), 26, again, ButtonLook.Primary);
        foreach (Button button in new[] { no, yes })
        {
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            row.AddChild(button);
        }
        no.GrabFocus(); // Yanlışlıkla Enter'a basınca ayarlar gitmesin.
    }
}
