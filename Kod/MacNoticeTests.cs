using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>macOS izin uyarısının denemesi (--test=macuyari): koşulu her bilgisayarda zorlar. Epic'e bağlanmaz, girişin yerine sayaç konur.</summary>
public partial class Tests
{
    private async Task MacNotice()
    {
        const string offline = "Epic'e ulaşılamadı. İnternet bağlantınızı denetleyin.";
        string folder = _args.GetValueOrDefault("klasor", ""), file = $"{OS.GetCacheDir()}/estergon-macuyari-{System.Environment.ProcessId}.cfg";
        (string path, bool only, string version, Func<Task<bool>> warn) = (GameSettings.Path, GameSettings.ReadOnly, Packs.Version, EpicAccess.Warn);
        Menu menu = _main.Menu;
        int windows = 0, logins = 0;
        ulong pressed = 0, drawn = 0;
        string shown = "", picture = "";
        bool fails = true;

        ulong Frames() => DisplayServer.GetName() == "headless" ? Engine.GetProcessFrames() : (ulong)Engine.GetFramesDrawn(); // Penceresizde hiç çizilmez, işlenen kare sayılır.
        bool Asking() => menu.Visible && menu.Texts.Contains(Words.Of("macOS İZİN SORABİLİR"));
        bool Open(string button) => menu.ButtonNamed(Words.Of(button)) is { Disabled: false } && !_main.Net.Busy && !_main.Net.Active;
        void Version(string text) => ProjectSettings.SetSetting("application/config/version", text);
        void Restart() { GameSettings.SignedIn = "?"; GameSettings.Load(); }
        void Fresh() { System.IO.File.WriteAllText(file, "[oyuncu]\nsurum=1\nad=\"Selcan\"\nses=0.3\n"); Restart(); }
        async Task Host() { menu.ShowHost(); await Choose(menu, "İNTERNETTEN OYNA"); }
        async Task Join()
        {
            menu.ShowJoin();
            LineEdit code = menu.FindChildren("*", "LineEdit", true, false).Cast<LineEdit>().Last(e => !e.IsQueuedForDeletion());
            code.Text = "K7M2QX";
            foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.Enter, Keycode = Key.Enter, Pressed = down });
            await Seconds(0.2f);
        }
        async Task Continue() { pressed = Frames(); await Choose(menu, "DEVAM"); }

        EpicAccess.Warn = () => { windows++; return warn(); };
        EpicAccess.StandIn = async () =>
        {
            logins++;
            (shown, drawn) = (menu.Texts, Frames() - pressed);
            if (picture.Length > 0)
            {
                await Tidy(menu, picture);
                await Shoot(folder, picture);
            }
            return fails ? Words.Problem(offline) : null;
        };
        (GameSettings.Path, GameSettings.ReadOnly) = (file, false);
        try
        {
            Fresh();
            Check(EpicAccess.MacMayAsk == OS.HasFeature("macos"), "koşul yalnız macOS'ta açıktır");
            if (!EpicAccess.MacMayAsk)
            {
                await Host();
                await Join();
                fails = false;
                string? problem = await EpicAccess.SignInAsync();
                fails = true;
                Check(windows == 0 && logins == 3 && problem is null && GameSettings.SignedIn.Length == 0, $"zorlanmadan uyarı hiç çıkmaz: {logins} giriş, {windows} pencere, sürüm yazılmaz");
            }
            EpicAccess.MacMayAsk = true;
            await InBoth(async () =>
            {
                Fresh();
                (windows, logins) = (0, 0);
                Check(GameSettings.SignedIn.Length == 0 && GameSettings.PlayerName == "Selcan" && Mathf.IsEqualApprox(GameSettings.Volume, 0.3f), "eski ayar dosyası bozulmadan okunur, sürüm boş sayılır");

                await Host();
                Check(Asking() && windows == 1 && logins == 0, "oda kurarken ilk kez uyarı çıkar, giriş daha başlamaz");
                await Tidy(menu, "mac-1-uyari");
                await Shoot(folder, "mac-1-uyari");
                await Choose(menu, "VAZGEÇ");
                Check(!Asking() && Open("İNTERNETTEN OYNA") && Open("GERİ") && logins == 0, "VAZGEÇ oda kurma ekranına döner, düğmeler basılabilir, giriş yapılmaz");

                await Join();
                Check(Asking() && windows == 2 && logins == 0, "kodla katılırken de çıkar; kodu yollayan Enter uyarıyı geçmez");
                await Escape();
                Check(!Asking() && Open("KATIL") && menu.FindChildren("*", "LineEdit", true, false).Cast<LineEdit>().Any(e => e.Text == "K7M2QX" && !e.IsQueuedForDeletion()) && logins == 0, "Esc de vazgeçer, yazılan kod durur");

                await Host();
                picture = "mac-2-baglaniyor";
                await Continue();
                await Until(() => !_main.Net.Busy, 5f);
                picture = "";
                Check(logins == 1 && drawn >= 2 && shown.Contains(Words.Of("İnternete bağlanılıyor…")), $"DEVAM'dan sonra bağlanma yazısı {drawn} kare çizilir, giriş bir kez çağrılır");
                Check(Open("İNTERNETTEN OYNA") && menu.Texts.Contains(offline) && GameSettings.SignedIn.Length == 0, "giriş olmazsa ileti gösterilir, sürüm yazılmaz");

                await Join();
                Check(Asking() && windows == 4, "başarısız girişten sonra yeniden çıkar");
                await Continue();
                Check(logins == 2 && Open("KATIL"), "katılırken de giriş bir kez çağrılır");

                fails = false;
                Task<string?> entry = EpicAccess.SignInAsync();
                await Seconds(0.1f);
                await Continue();
                string? result = await entry;
                fails = true;
                Restart();
                Check(result is null && logins == 3 && GameSettings.SignedIn == version, $"başarılı girişten sonra sürüm dosyaya yazılır ({GameSettings.SignedIn})");
                await Host();
                await Join();
                Check(windows == 5 && logins == 5 && Open("KATIL"), "aynı sürümde oda kurarken de katılırken de bir daha çıkmaz");

                Version("99.0.0");
                await Host();
                Check(Asking() && windows == 6 && logins == 5, "sürüm değişince yeniden çıkar");
                await Choose(menu, "VAZGEÇ");

                Match match = _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false);
                Silence(match);
                fails = false;
                result = await EpicAccess.SignInAsync();
                fails = true;
                Check(result is null && !menu.Visible && logins == 6 && _main.Match == match, "maç sürerken pencere açılmaz");
                Version(version);
                _main.ShowMenu();
            });
        }
        finally
        {
            Version(version);
            (GameSettings.Path, GameSettings.ReadOnly) = (path, only);
            (EpicAccess.Warn, EpicAccess.StandIn, EpicAccess.MacMayAsk) = (warn, null, false);
            System.IO.File.Delete(file);
        }
    }
}
