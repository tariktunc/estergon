using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>Sözlük ve iki dilin denemesi (--test=dil). Ekrandaki sözlüksüz yazıyı bütün görünüm testleri de arar.</summary>
public partial class Tests
{
    private string _suffix = ""; // İki dilde koşan testlerde resim adının sonu

    /// <summary>Görünüm denemesini iki dilde koşar; bugünkü Türkçenin resimleri "-tr" ile biter.</summary>
    private async Task InBoth(Func<Task> look)
    {
        foreach (Language language in new[] { Language.Gokturk, Language.Turkish })
        {
            GameSettings.Language = language;
            _suffix = language == Language.Turkish ? "-tr" : "";
            GD.Print($"--- {Words.Languages[(int)language]}");
            await look();
        }
    }

    private async Task Tongues()
    {
        string saved = FileAccess.GetFileAsString("user://ayarlar.cfg");
        string[] problems = Entries();
        await InBoth(() => Corners(problems));
        await Switching();
        GameSettings.Language = Language.Gokturk;
        _suffix = "";
        await Screens();
        await HudStates();
        await AloneLook();
        Check(FileAccess.GetFileAsString("user://ayarlar.cfg") == saved, "oyuncunun ayar dosyası değişmedi");
    }

    // ---------------------------------------------------------------- Sözlük

    /// <summary>Kaynak kodla sözlüğü karşılaştırır; koddaki hata iletilerini döner.</summary>
    private string[] Entries()
    {
        string folder = ProjectSettings.GlobalizePath("res://Kod");
        string code = string.Join("\n", System.IO.Directory.GetFiles(folder, "*.cs").Where(f => !f.EndsWith("Tests.cs") && !f.EndsWith("Words.cs")).Select(System.IO.File.ReadAllText));
        string[] Asked(string how) => [.. Regex.Matches(code, $"Words\\.{how}\\(\\s*\"((?:[^\"\\\\]|\\\\.)*)\"").Select(m => m.Groups[1].Value).Distinct()];
        string[] problems = [.. Asked("Problem"), .. Regex.Matches(code, "Refuse\\w*, .*?\"([^\"]+\\.)\"(?: : \"([^\"]+)\")?").SelectMany(m => m.Groups.Values.Skip(1)).Select(g => g.Value).Where(v => v.Length > 0)];
        foreach (string key in Asked("Of").Concat(problems)) if (!Words.All.ContainsKey(key)) Check(false, $"sözlükte yok: \"{key}\"");
        foreach (string key in Words.All.Keys) if (!code.Contains($"\"{key.Replace("\"", "\\\"")}\"")) Check(false, $"sözlükte var, oyunda yok: \"{key}\"");

        static HashSet<string> Holes(string text) => [.. Regex.Matches(text, @"\{\d\}").Select(m => m.Value)];
        foreach ((string key, string old) in Words.All) if (old.Length == 0 || !Holes(old).IsSubsetOf(Holes(key))) Check(false, $"karşılığın kalıbı yanlış: \"{key}\"");
        string all = string.Concat(Words.All.SelectMany(w => new[] { w.Key, w.Value }).Concat(Words.Languages).Concat(ProperNames()).Append(Words.Title));
        foreach ((string face, FontFile font) in new[] { ("Medium", Ui.Medium), ("Semi", Ui.Semi), ("Bold", Ui.Bold) })
        {
            string lost = string.Concat(all.Distinct().Where(c => !font.HasChar(c)));
            Check(lost.Length == 0, $"{face} yazı tipinde bütün harfler var {lost}");
        }
        Check(Names.Bots.Distinct().Count() == 16 && Names.Bots.All(n => n.Length <= 14), "on altı ayrı bot adı");
        Check(Words.All.Count > 150 && problems.Length > 15, $"sözlük: {Words.All.Count} yazı, {problems.Length} hata iletisi");
        return problems;
    }

    private static IEnumerable<string> ProperNames() =>
        [Names.Game, Names.Motto, .. Maps.All.Select(m => m.Name), Names.Blue, Names.Red, .. Arsenal.All.Where(w => !w.Melee).Select(w => w.Name), .. Maps.All.SelectMany(m => m.Zones).Select(z => z.Name), .. Names.Bots, .. Estergon.Characters.All.Select(c => c.Name), .. SkillTable.Kits.SelectMany(k => k.Skills).Select(s => s.Name)];

    private static readonly string[] Keys = ["W A S D", "SHIFT", "CTRL", "OPTION", "R", "G", "Q", "E", "F", "V", "T", "TAB", "M", TeamSwitch.KeyName, "ESC", "A", "B", "C", "K7M2QX"];

    private static readonly Regex[] Shapes =
        [.. Words.All.Values.Distinct().OrderByDescending(v => v.Length).Select(v => new Regex("^" + Regex.Replace(Regex.Escape(v), @"\\\{\d}", "(.+)") + "$"))];

    /// <summary>Öz Türkçe kipte ekranda sözlükten, sayılardan, tuşlardan ve adlardan başka yazı var mı?</summary>
    private void Translated(Control root, string name)
    {
        HashSet<string> free = [.. ProperNames(), .. Keys, Words.Title, .. Words.Languages, GameSettings.PlayerName, _main.Net.RoomCode, "UnexpectedError"];
        if (_main.Match is { } match) free.UnionWith(match.Soldiers.Select(s => s.DisplayName));
        free.UnionWith(_main.Net.Members.Select(m => m.Name));

        bool Known(string text)
        {
            text = text.Trim();
            if (!text.Any(char.IsLetter) || free.Contains(text) || Regex.IsMatch(text, @"^\d+ (m|V \d+)$")) return true;
            if (Regex.Match(text, @"^\d+\.\s+(.+)$") is { Success: true } ranked && free.Contains(ranked.Groups[1].Value)) return true;
            if (Shapes.Any(s => s.Match(text) is { Success: true } m && m.Groups.Values.Skip(1).All(g => Known(g.Value)))) return true;
            string[] parts = text.Split([" · ", " – "], StringSplitOptions.None);
            return parts.Length > 1 && parts.All(Known);
        }
        IEnumerable<string> shown = root.FindChildren("*", "Control", true, false).Cast<Control>()
            .Where(c => c.IsVisibleInTree() && !c.IsQueuedForDeletion() && !c.IsInGroup(Menu.PlainGroup))
            .Select(c => c switch { Label l => l.Text, Button b => b.Text, LineEdit e => e.PlaceholderText, _ => "" });
        foreach (string text in shown.Distinct()) if (!Known(text)) Check(false, $"{name}: \"{text}\" sözlükten gelmiyor");
    }

    // ---------------------------------------------------------------- Ekranlar

    /// <summary>Öteki görünüm testlerinin uğramadığı hâller: hata iletileri, duraklatma, mermi ve can uyarıları, berabere.</summary>
    private async Task Corners(string[] problems)
    {
        string folder = _args.GetValueOrDefault("klasor", "");
        Menu menu = _main.Menu;
        bool old = GameSettings.Language == Language.Gokturk;
        async Task Look(Control root, string name, params string[] words)
        {
            await Seconds(0.2f);
            string shown = string.Join(" | ", root.FindChildren("*", "Label", true, false).Cast<Label>().Where(l => l.IsVisibleInTree() && !l.IsQueuedForDeletion()).Select(l => l.Text));
            foreach (string word in words) Check(shown.Contains(word), $"{name}: \"{word}\" ekranda");
            Inside(root, name);
            await Shoot(folder, name);
        }

        int plain = 0;
        foreach (string problem in problems)
        {
            string text = Words.Problem(problem, "Odaya bağlanılamadı", "UnexpectedError");
            string[] lines = text.Split('\n');
            if (lines.Length == (old ? 2 : 1) && lines[^1].Contains(problem.Split('{')[0])) plain++;
            foreach (Action show in new Action[] { () => menu.ShowJoin(text), () => menu.ShowHost(text), () => menu.ShowMain(text) })
            {
                show();
                await Ticks(2);
                if (!lines.All(menu.Texts.Contains)) Check(false, $"ileti ekranda yok: \"{text}\"");
                Inside(menu, "ileti");
            }
        }
        Check(plain == problems.Length, $"{plain} hata iletisinin hepsinde bugünkü Türkçe açıklama var");
        await Look(menu, "l1-ileti");
        menu.ShowHost(Words.Problem("{0}: internet bağlantısı yok ya da karşı taraf yanıt vermedi.", "Oda kurulamadı"));
        await Look(menu, "l2-oda-kurulamadi");
        menu.ShowMain();
        await Choose(menu, "KARAKTER");
        await Look(menu, "l17-karakter", Words.Of("KARAKTER"), Words.Of(Skills.On ? SkillTable.Look : "Yalnız görünüştür, gücün değişmez"));

        // Duraklatma: tek başına ve odada
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false);
        Silence(match);
        Soldier me = match.LocalSoldier!, foe = match.Soldiers[1];
        Hud Screen() => _main.GetChildren().OfType<CanvasLayer>().SelectMany(l => l.GetChildren()).OfType<Hud>().Single();
        await Look(Screen(), "l3-mac-oncesi", Words.Of("MAÇ BAŞLIYOR"), Words.Of("{0} skora ilk ulaşan takım kazanır", match.Settings.ScoreLimit));
        menu.ShowPause(false);
        await Look(menu, "l4-durakla", Words.Of("DURAKLATILDI"));
        menu.ShowPause(true);
        await Look(menu, "l5-odada-menu", Words.Of("Maç sürüyor, askerin savunmasız"));
        await Choose(menu, "KARAKTER");
        await Look(menu, "l18-macta-karakter", Words.Of(Skills.On ? SkillTable.LookLater : "Yeni görünüşün sonraki doğuşta gelir"));
        menu.HideAll();
        await Until(() => !match.Frozen, 5f);

        // Mermi, şarjör ve can uyarıları
        match.Teleport(me, Open, 0f);
        match.Player!.Scripted = new SoldierCommand { Fire = true };
        await Until(() => me.Weapon.Magazine <= me.Weapon.LowAmmo, 6f);
        match.Player.Scripted = default;
        await Look(Screen(), "l6-az-mermi", Words.Of("ŞARJÖR DEĞİŞTİR"));
        match.Player.Scripted = new SoldierCommand { Fire = true };
        await Until(() => me.Weapon.Reloading, 6f);
        match.ApplyDamage(foe, me, 80f, false);
        await Look(Screen(), "l7-sarjor-ve-can", Words.Of("ŞARJÖR DEĞİŞİYOR"));
        me.Weapon.Refill();
        me.Weapon.AddReserve(-me.Weapon.Reserve);
        await Until(() => me.Weapon.Magazine <= 3, 6f);
        match.Player.Scripted = default;
        await Look(Screen(), "l8-son-mermi", Words.Of("SON MERMİLER"));
        match.Player.Scripted = new SoldierCommand { Fire = true };
        await Until(() => me.Weapon.Magazine == 0, 3f);
        await Look(Screen(), "l9-mermi-yok", Words.Of("MERMİ BİTTİ"));
        match.Player.Scripted = default;
        match.ApplyDamage(me, me, 999f, false);
        await Look(Screen(), "l10-dustun", Words.Of("DÜŞTÜN"), Words.Of("düştü"));
        await Until(() => me.Alive, 6f);
        await Drawn(); // Ekran doğuşu görsün: kare hızı düşükse aynı karede yeniden ölüyordu.
        me.Die(me.GlobalPosition);
        await Look(Screen(), "l11-hazirlan", Words.Of("HAZIRLAN"));

        // Maç sonunun kalan hâlleri
        foreach ((GameMode mode, string word, string name) in new[] { (GameMode.TeamBattle, "BERABERE", "l12-berabere"), (GameMode.Deathmatch, "En iyiler eşit kaldı", "l13-esit") })
        {
            match = _main.StartMatch(new MatchSettings { Mode = mode, TeamSize = 1, TimeLimit = 0.5f }, captureMouse: false);
            Silence(match);
            await Until(() => match.Over, 8f);
            await Look(menu, name, Words.Of(word));
        }
        match = _main.StartMatch(new MatchSettings { TeamSize = 1, TimeLimit = 3f }, captureMouse: false);
        Silence(match);
        await Until(() => match.LocalSoldier is { Alive: true, Protected: false } && !match.Frozen, 6f);
        match.ApplyDamage(match.Soldiers[1], match.LocalSoldier!, 999f, false);
        await Until(() => match.Over, 8f);
        await Look(menu, "l14-yenilgi", Words.Of("YENİLGİ"));

        // Oda: Deathmatch, boş kalan yerler, kopyala
        GameSettings.Mode = GameMode.Conquest;
        _main.ShowMenu();
        Check(await _main.Net.HostAsync(false, GameSettings.NewMatch()) is null, "oda kuruldu");
        _main.ShowRoom();
        foreach (string key in new[] { "DEATHMATCH", "BOŞ KALSIN", "ZOR", "KOPYALA" })
        {
            await Seconds(0.15f);
            Button button = menu.ButtonNamed(Words.Of(key))!;
            button.ButtonPressed = true;
            if (key != "KOPYALA") button.EmitSignal(BaseButton.SignalName.Pressed); // Oyuncunun panosuna dokunulmaz.
        }
        await Look(menu, "l15-oda-dm", Words.Of("OYUNCULAR"), Words.Of("{0} boş yer", _main.Net.Settings.Places - 1));
        menu.ShowPause(true);
        await Look(menu, "l16-kurucu-menu", Words.Of("Maç sürüyor  ·  Oda: {0}", _main.Net.RoomCode));
        await _main.Net.LeaveAsync();
        _main.ShowMenu();
    }

    /// <summary>Dil ayarı ekranı hemen çevirir; maçta göstergeler de yenilenir.</summary>
    private async Task Switching()
    {
        Menu menu = _main.Menu;
        async Task Choose(Language language)
        {
            Button button = menu.ButtonNamed(Words.Languages[(int)language])!;
            button.ButtonPressed = true;
            button.EmitSignal(BaseButton.SignalName.Pressed);
            await Seconds(0.2f);
        }
        GameSettings.Language = Language.Gokturk;
        menu.ShowMain();
        menu.ButtonNamed(Words.Of("AYARLAR"))!.EmitSignal(BaseButton.SignalName.Pressed);
        await Seconds(0.2f);
        await this.Choose(menu, "OYUN");
        await Choose(Language.Turkish);
        Check(menu.Texts.Contains("BOT SEVİYESİ") && !menu.Texts.Contains("BOT GÜCÜ"), "ayarlarda TÜRKÇE seçilince ekran hemen Türkçe olur");
        await Choose(Language.Gokturk);
        Check(menu.Texts.Contains("BOT GÜCÜ") && !menu.Texts.Contains("BOT SEVİYESİ"), "ÖZ TÜRKÇE seçilince hemen geri döner");
        Inside(menu, "dil-ayarlar");

        Match match = _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false);
        Silence(match);
        await Until(() => !match.Frozen, 5f);
        GetTree().Paused = true;
        menu.ShowPause(false);
        await this.Choose(menu, "AYARLAR");
        await Choose(Language.Turkish);
        menu.GoBack();
        Hud hud = _main.GetChildren().OfType<CanvasLayer>().SelectMany(l => l.GetChildren()).OfType<Hud>().Single();
        string[] shown = [.. hud.FindChildren("*", "Label", true, false).Cast<Label>().Where(l => l.IsVisibleInTree()).Select(l => l.Text)];
        Check(menu.Texts.Contains("DURAKLATILDI") && shown.Contains($"TAKIM SAVAŞI  –  HEDEF {match.Settings.ScoreLimit}") && shown.Contains("100"), "duraklatınca göstergeler de çevrilir, sayıları dolu kalır");
        Check(hud.ProcessMode == ProcessModeEnum.Pausable, "çevrilen göstergeler oyunla birlikte durur");
        GetTree().Paused = false;
        _main.ShowMenu();
    }
}
