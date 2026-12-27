using System;
using Godot;

namespace Estergon;

/// <summary>Ayarlardaki HATA KAYDI satırı ve ayar satırlarının iki sütuna dizilmesi.</summary>
public partial class Menu
{
    /// <summary>
    /// Ayar satırlarını kurar, sonuna HATA KAYDI'nı ekler ve iki sütuna böler: on beş satıra kadar ekrana sığar.
    /// Pencere küçülünce bütün arayüz onunla küçülür, yani ekrana sığan her pencereye sığar.
    /// </summary>
    private static HBoxContainer TwoColumns(Action<VBoxContainer> fill)
    {
        VBoxContainer rows = Ui.Column(10);
        fill(rows);
        AddJournal(rows);
        HBoxContainer both = Ui.Row(14);
        VBoxContainer left = Ui.Column(10), right = Ui.Column(10);
        foreach (VBoxContainer side in new[] { left, right })
        {
            side.CustomMinimumSize = new Vector2(500f, 0f);
            side.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            both.AddChild(side);
        }
        Godot.Collections.Array<Node> all = rows.GetChildren();
        for (int i = 0; i < all.Count; i++)
        {
            rows.RemoveChild(all[i]);
            (i < (all.Count + 1) / 2 ? left : right).AddChild(all[i]);
        }
        rows.Free();
        return both;
    }

    /// <summary>GÖSTER dosyayı klasöründe seçili açar, KOPYALA yazıyı panoya alır. İkisi de önce sıradaki satırları diske yazar.</summary>
    private static void AddJournal(VBoxContainer column)
    {
        PanelContainer frame = Ui.Field();
        HBoxContainer row = Ui.Row(5);
        frame.AddChild(row);
        Label name = Ui.Text(Words.Of("HATA KAYDI"), 21);
        name.CustomMinimumSize = new Vector2(201f, 0f);
        row.AddChild(name);
        Button copy = null!;
        Button show = Ui.Button(Words.Of("GÖSTER"), 21, () =>
        {
            if (Journal.Current is not { } journal) return;
            journal.Flush(true);
            OS.ShellShowInFileManager(journal.Path);
        });
        copy = Ui.Button(Words.Of("KOPYALA"), 21, () =>
        {
            if (Journal.Current is not { } journal) return;
            DisplayServer.ClipboardSet(journal.Text());
            copy.Text = Words.Of("KOPYALANDI");
        });
        foreach (Button button in new[] { show, copy })
        {
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.Disabled = Journal.Current is null; // Klasöre yazılamadıysa kayıt yoktur.
            row.AddChild(button);
        }
        column.AddChild(frame);
    }
}
