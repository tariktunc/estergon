using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>Ayar ekranının denemesi: bölümler düzenli mi, her satır çalışıp kaydediliyor mu?</summary>
public partial class Tests
{
    /// <summary>Bölümün adı ve resminin adı.</summary>
    private static readonly (string Name, string File)[] Sections = [("OYUN", "oyun"), ("GÖRÜNTÜ", "goruntu"), ("SES", "ses"), ("CROSSHAIR", "crosshair"), ("FARE VE TUŞLAR", "tuslar"), ("BAKIM", "bakim")];

    private static IEnumerable<T> Seen<T>(Node root) where T : Control =>
        root.FindChildren("*", typeof(T).Name, true, false).OfType<T>().Where(c => c.IsVisibleInTree() && !c.IsQueuedForDeletion());

    /// <summary>Yazılar sığar; hiçbir parça ekrandan ya da çerçevesinden taşmaz, başka parçanın üstüne binmez. En büyük çerçeveyi döner.</summary>
    private async Task<Rect2> Tidy(Menu menu, string name)
    {
        await Ticks(3);
        Inside(menu, name);
        Rect2 screen = menu.GetViewportRect(), frame = Seen<PanelContainer>(menu).Select(p => p.GetGlobalRect()).MaxBy(r => r.Area);
        if (!screen.Encloses(frame)) Check(false, $"{name}: çerçeve ekrandan taşıyor {frame}");
        Control[] parts = [.. Seen<Button>(menu), .. Seen<HSlider>(menu), .. Seen<Label>(menu), .. Seen<RoundPicture>(menu)];
        Control[] inside = [.. parts.Where(p => frame.Intersects(p.GetGlobalRect()))];
        foreach (Control part in inside) if (!frame.Grow(0.5f).Encloses(part.GetGlobalRect())) Check(false, $"{name}: {Title(part)} çerçeveden taşıyor {part.GetGlobalRect()}");
        for (int i = 0; i < inside.Length; i++)
            for (int j = i + 1; j < inside.Length; j++)
                if (!inside[i].IsAncestorOf(inside[j]) && !inside[j].IsAncestorOf(inside[i]) && inside[i].GetGlobalRect().Grow(-0.5f).Intersects(inside[j].GetGlobalRect().Grow(-0.5f)))
                    Check(false, $"{name}: {Title(inside[i])} ile {Title(inside[j])} üst üste");
        return frame;

        static string Title(Control part) => part switch { Button b => $"\"{b.Text}\" düğmesi", Label l => $"\"{l.Text}\"", _ => part.GetClass() };
    }

    /// <summary>Ayarlar açıkken bütün bölümleri gezer, resimlerini çeker. Bölüm değişince çerçeve kıpırdamaz.</summary>
    private async Task SettingsTour(string folder, string prefix)
    {
        Menu menu = _main.Menu;
        var frames = new List<Rect2>();
        foreach ((string section, string file) in Sections)
        {
            await Choose(menu, section);
            string name = $"{prefix}-{file}";
            frames.Add(await Tidy(menu, name));
            await Shoot(folder, name);
        }
        Check(frames.All(f => f.IsEqualApprox(frames[0])), $"{prefix}: {frames.Count} bölüm aynı çerçevede durur ({frames[0].Size.X:0}×{frames[0].Size.Y:0})");
    }

    /// <summary>Her satır yalnız bir ayarı değiştirir, değişiklik dosyaya yazılır. Ayar dosyası geçici yerdeyken çağrılır.</summary>
    private async Task SettingsWork(FieldInfo[] fields)
    {
        Menu menu = _main.Menu;
        Language language = GameSettings.Language;
        object?[] Now() => [.. fields.Select(f => f.GetValue(null))];
        PanelContainer[] Rows() => [.. Seen<PanelContainer>(menu).Where(p => !Seen<PanelContainer>(p).Any() && (Seen<HSlider>(p).Any() || Seen<Button>(p).Any()))];
        _main.ShowMenu();
        await Choose(menu, "AYARLAR");
        var done = new List<string>();
        foreach (string section in new[] { "OYUN", "GÖRÜNTÜ", "SES", "FARE VE TUŞLAR" })
        {
            await Choose(menu, section);
            int count = Rows().Length;
            for (int i = 0; i < count; i++)
            {
                PanelContainer row = Rows()[i]; // Dil değişince satırlar yeniden kurulur.
                object?[] before = Now();
                if (Seen<HSlider>(row).FirstOrDefault() is { } slider) slider.Value = slider.Value < slider.MaxValue ? slider.MaxValue : slider.MinValue;
                else
                {
                    Button other = Seen<Button>(row).First(b => !b.ButtonPressed);
                    if (DisplayServer.GetName() != "headless" && other.Text == Words.Of("TAM EKRAN")) continue; // Oyuncunun ekranı kaplanmasın.
                    other.ButtonPressed = true;
                    other.EmitSignal(BaseButton.SignalName.Pressed);
                }
                await Seconds(0.15f);
                object?[] after = Now();
                string[] changed = [.. fields.Where((_, k) => !Equals(before[k], after[k])).Select(f => f.Name)];
                foreach (FieldInfo field in fields) field.SetValue(null, before[System.Array.IndexOf(fields, field)]);
                GameSettings.Load();
                if (changed.Length != 1 || !Now().SequenceEqual(after)) Check(false, $"{section}, {i + 1}. satır: değişen {string.Join(", ", changed)}, dosyada {(Now().SequenceEqual(after) ? "var" : "yok")}");
                done.AddRange(changed);
            }
        }
        int expected = RenderScale.Available ? 10 : 9;
        Check(done.Distinct().Count() == expected, $"ayar ekranından {done.Count} ayar değişir ve kaydedilir: {string.Join(", ", done)}");
        GameSettings.Language = language;
        GameSettings.Reset();
    }
}
