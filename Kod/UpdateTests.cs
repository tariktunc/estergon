using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Kendini güncellemenin denemesi (--test=guncelleme). Bu bilgisayarda küçük bir sunucu ve geçici bir "oyun klasörü" kurar.
/// Paketlenmiş oyunda --guncelleme=http://127.0.0.1:… ile birlikte verilirse gerçeğini dener: maç oynar, bitince kendini günceller.
/// </summary>
public partial class Tests
{
    private static readonly Version First = new(0, 3, 0), Second = new(0, 4, 0);

    private async Task Updating()
    {
        if (OS.HasFeature("template") && _args.ContainsKey("guncelleme"))
        {
            await RealUpdate();
            return;
        }
        string folder = Path.Combine(Path.GetTempPath(), $"estergon-deneme-{Guid.NewGuid():N}");
        using var server = new TinyServer();
        try
        {
            Manifests(server);
            await Storage(server, folder);
            await Looking(server, folder);
            await InBoth(() => UpdateScreens(server, folder));
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    }

    // ---------------------------------------------------------------- surum.json

    private void Manifests(TinyServer server)
    {
        const string repo = "https://github.com/tariktunc/estergon/releases/download/v0.4.0/", sha = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
        string Json(string path = "Estergon.pck", string url = repo + "p", string hash = sha, string version = "0.4.0", string gone = "eski.dll", string pack = "gzip", string size = "10") =>
            $$$$"""{"surum":"{{{{version}}}}","tarih":"2026-12-26","zorunlu":true,"notlar":["Yeni harita"],"platformlar":{"windows":{"zip":{"url":"{{{{repo}}}}z.zip","boyut":1,"sha256":"{{{{sha}}}}"},"dosyalar":[{"yol":"{{{{path}}}}","boyut":{{{{size}}}},"sha256":"{{{{hash}}}}","url":"{{{{url}}}}","indirme":5,"sikistirma":"{{{{pack}}}}"}],"silinecek":["{{{{gone}}}}"]},"macos":{"zip":{"url":"{{{{repo}}}}m.zip","boyut":7,"sha256":"{{{{sha}}}}"},"dosyalar":[],"silinecek":[]}}}""";
        Release? Read(string json, string platform = "windows") => Release.Parse(json, platform, ReleaseSource.Official);
        bool Refused(string json) { try { Read(json); return false; } catch (Exception) { return true; } }

        Release release = Read(Json())!;
        Check(release is { Required: true, Files.Length: 1, Removed.Length: 1 } && release.Version == Second && release.Files[0] is { Size: 10, Download: 5, Gzip: true }, "sözleşmedeki surum.json okunur");
        Check(Read(Json(), "macos")!.Files is [{ Size: 7, Path: "Estergon.zip" }], "macOS'ta bütün paket (zip) seçilir");
        Check(Read(Json(), "linux") is null, "bu sistem için paket yoksa güncelleme de yok");

        string[] paths = ["../Estergon.pck", "a/../../b", "..", ".", "a/./b", "/etc/x", "//sunucu/x", "C:/x", "C:x", "a\\\\b", "..\\\\x", "a//b", "a/", "", "a:gizli", "con", "a/NUL.txt", "x.", "x ", "x../y", "guncelleme/hazir.json", "Guncelleme/x"];
        string[] loose = [.. paths.Where(p => !Refused(Json(path: p)) || !Refused(Json(gone: p)))];
        Check(loose.Length == 0, $"klasör dışına çıkan {paths.Length} yol reddedilir {string.Join(" ", loose)}");
        Check(!Refused(Json(path: "data_Estergon_windows_x86_64/System.IO.dll")), "alt klasördeki düz yol kabul edilir");

        string[] urls = ["http://github.com/tariktunc/estergon/releases/download/v1/p", "https://github.com/baskasi/estergon/releases/download/v1/p", "https://example.com/p", "https://github.com@example.com/tariktunc/estergon/releases/download/p",
            "https://github.com.example.com/tariktunc/estergon/releases/download/p", repo + "../../../../../baskasi/x/releases/download/v1/p", repo + "%2e%2e/%2e%2e/p", "file:///C:/x", "http://127.0.0.1/p", "https://tariktunc.github.io/baska/p", "p"];
        loose = [.. urls.Where(u => !Refused(Json(url: u)))];
        Check(loose.Length == 0, $"oyunun deposu ve sitesi dışındaki {urls.Length} adres reddedilir {string.Join(" ", loose)}");
        Check(!Refused(Json(url: ReleaseSource.Page + "p")), "oyunun sitesi kabul edilir");
        Check(Refused(Json(hash: "123")) && Refused(Json(version: "0.4")) && Refused(Json(version: "yeni")) && Refused(Json(pack: "rar")) && Refused(Json(pack: "yok")) && Refused(Json(size: "-1")) && Refused(Json(gone: "ESTERGON.PCK")) && Refused("{}") && Refused("<html>") && Refused(""), "bozuk surum.json bütünüyle reddedilir");

        string[] fakes = ["http://localhost:1/s", "http://127.0.0.1.example.com/s", "http://127.0.0.1@example.com/s", "https://127.0.0.1/s", "http://192.168.1.2/s", "http://example.com/s", ""];
        Check(fakes.All(f => ReleaseSource.Local(f) is null) && ReleaseSource.Local(server.Url + "surum.json") is not null, "deneme adresi yalnız 127.0.0.1 olabilir");
        Check(Updater.SourceOf(["--guncelleme=http://example.com/surum.json"]) == ReleaseSource.Official, "başka adres verilirse oyunun kendi sitesine bakılır");
    }

    // ---------------------------------------------------------------- İndirme ve yerine koyma

    private static byte[] Noise(int size, int seed)
    {
        var bytes = new byte[size];
        new Random(seed).NextBytes(bytes);
        return bytes;
    }

    private static readonly Dictionary<string, byte[]> OldGame = new()
    {
        ["ayni.dll"] = Noise(50_000, 1), ["Estergon.exe"] = Noise(80_000, 2), ["veri/kod.dll"] = Noise(30_000, 3), ["gitti.txt"] = Noise(100, 4),
    };

    private static readonly Dictionary<string, byte[]> NewGame = new()
    {
        ["ayni.dll"] = OldGame["ayni.dll"], ["Estergon.exe"] = Noise(90_000, 5), ["veri/kod.dll"] = Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("yeni kod ", 40_000))), ["yeni/harita.pck"] = Noise(700_000, 6),
    };

    /// <summary>Klasörü eski oyunla doldurur, sunucuya yeni sürümü koyar.</summary>
    private static (ReleaseSource Source, UpdateStore Store) Publish(TinyServer server, string folder, bool required = true, Version? version = null, Dictionary<string, byte[]>? extra = null)
    {
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        foreach ((string path, byte[] bytes) in OldGame)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(folder, path))!);
            File.WriteAllBytes(Path.Combine(folder, path), bytes);
        }
        server.Reset();
        var files = NewGame.Concat(extra ?? []).Select(f =>
        {
            bool gzip = f.Key.EndsWith(".dll");
            byte[] sent = f.Value;
            if (gzip)
            {
                using var packed = new MemoryStream();
                using (var to = new GZipStream(packed, CompressionLevel.Fastest)) to.Write(f.Value);
                sent = packed.ToArray();
            }
            string name = f.Key.Replace('/', '_');
            server.Files["/" + name] = sent;
            return new { yol = f.Key, boyut = f.Value.Length, sha256 = Convert.ToHexString(SHA256.HashData(f.Value)), url = server.Url + name, indirme = sent.Length, sikistirma = gzip ? "gzip" : "yok" };
        }).ToArray();
        object part = new { zip = files[0], dosyalar = files, silinecek = new[] { "gitti.txt", "zaten-yok.txt" } };
        var all = new { surum = (version ?? Second).ToString(), tarih = "2026-12-26", zorunlu = required, notlar = new[] { "Yeni harita: BOZKIR", "Göktürk müzikleri, kazanınca ve kaybedince ayrı ezgi", "Botlar artık merdivende takılmıyor; köşeleri daha dikkatli dönüyor, uzaktan ateş açarken daha gerçekçi ıskalıyor." }, platformlar = new { windows = part, macos = part } };
        server.Files["/surum.json"] = JsonSerializer.SerializeToUtf8Bytes(all);
        return (ReleaseSource.Local(server.Url + "surum.json")!, new UpdateStore(folder));
    }

    private static bool Holds(string folder, Dictionary<string, byte[]> game) =>
        game.All(f => File.Exists(Path.Combine(folder, f.Key)) && File.ReadAllBytes(Path.Combine(folder, f.Key)).AsSpan().SequenceEqual(f.Value)) && File.Exists(Path.Combine(folder, "gitti.txt")) == game.ContainsKey("gitti.txt");

    /// <summary>Yolu yerinden oynatılamaz yapar. Windows'ta dosyayı açık tutmak yeter; macOS açık dosyanın adını değiştirtir, orada Finder'ın "Kilitli" işareti (uchg) konur.</summary>
    private sealed class HeldFile : IDisposable
    {
        private readonly FileStream? _open;
        private readonly string _path;

        public HeldFile(string path, FileShare share)
        {
            _path = path;
            if (OS.HasFeature("macos")) OS.Execute("/usr/bin/chflags", ["uchg", path]);
            else _open = new FileStream(path, FileMode.Open, System.IO.FileAccess.Read, share);
        }

        public void Dispose()
        {
            if (_open is null) OS.Execute("/usr/bin/chflags", ["-R", "nouchg", Path.GetDirectoryName(_path)!]); // İşaret yedeğe de geçer.
            else _open.Dispose();
        }
    }

    private static async Task<string> Fail(Func<Task> work)
    {
        try { await work(); return ""; }
        catch (UpdateException e) { return e.Message; }
    }

    private async Task Storage(TinyServer server, string folder)
    {
        async Task<Release> Get(ReleaseSource source) => Release.Parse(await source.InfoAsync(default), "windows", source)!;

        (ReleaseSource source, UpdateStore store) = Publish(server, folder);
        Release release = await Get(source);
        await store.PrepareAsync(release, source, default);
        Check(Holds(folder, OldGame) && store.Pending && store.Got == store.Total && store.Total > 700_000, "indirme bitene dek oyunun dosyalarına dokunulmaz");
        Check(!server.Asked.Any(a => a.Path.Contains("ayni")) && server.Asked.Count == 4, "yalnız değişen dosyalar iner");
        store.Apply();
        Check(Holds(folder, NewGame) && !store.Pending, "yeni dosyalar yerine konur, kalkan dosya gider");
        string[] kept = [.. Directory.GetFiles(Path.Combine(folder, UpdateStore.Folder, "eski"), "*", SearchOption.AllDirectories).Select(Path.GetFileName).Order(StringComparer.Ordinal)!];
        Check(kept.SequenceEqual(["Estergon.exe", "gitti.txt", "kod.dll"]), $"eski dosyalar yedekte durur: {string.Join(", ", kept)}");
        Check(store.AlreadyApplied(Second) && !store.AlreadyApplied(First), "kurulan sürüm not edilir");
        store.Clean(keep: false);
        Check(!Directory.Exists(Path.Combine(folder, UpdateStore.Folder)), "yeni sürüm açılınca yedek silinir");

        // Aynı içerikli iki dosya birlikte iner
        var twins = new Dictionary<string, byte[]> { ["veri/ikiz-1.dll"] = Noise(900_000, 7), ["veri/ikiz-2.dll"] = Noise(900_000, 7) };
        (source, store) = Publish(server, folder, extra: twins);
        string twinProblem = await Fail(async () => await store.PrepareAsync(await Get(source), source, default));
        if (store.Pending) store.Apply();
        Check(twinProblem == "" && Holds(folder, NewGame) && twins.All(t => File.ReadAllBytes(Path.Combine(folder, t.Key)).AsSpan().SequenceEqual(t.Value)), $"aynı içerikli iki dosya birbirini kilitlemez {twinProblem}");
        store.Clean(keep: false);

        // Oyunun eski adlarından kalanlar
        string named = Path.Combine(folder, "adlar"), oldData = Path.Combine(named, "data_KasabaCephesi_windows_x86_64");
        Directory.CreateDirectory(oldData);
        foreach (string name in new[] { "Estergon.exe", "KokBori.exe", "KokBori.pck", "not.txt" }) File.WriteAllText(Path.Combine(named, name), "x");
        foreach (string name in new[] { "KasabaCephesi.dll", "KasabaCephesi.deps.json", "createdump.exe", "benim.txt" }) File.WriteAllText(Path.Combine(oldData, name), "x");
        OldNames.Sweep(named);
        Check(File.Exists(Path.Combine(named, "KokBori.exe")), "yeni adlı dosyalar yokken eski adlılara dokunulmaz");
        Directory.CreateDirectory(Path.Combine(named, "data_Estergon_windows_x86_64"));
        OldNames.Sweep(named);
        string[] rest = [.. Directory.GetFiles(named, "*", SearchOption.AllDirectories).Select(Path.GetFileName).Order(StringComparer.Ordinal)!];
        Check(rest.SequenceEqual(["Estergon.exe", "benim.txt", "not.txt"]), $"eski adlı dosyalar silinir, oyuncununkiler kalır: {string.Join(", ", rest)}");
        File.Delete(Path.Combine(oldData, "benim.txt"));
        OldNames.Sweep(named);
        Check(!Directory.Exists(oldData), "boş kalan eski klasör silinir");
        Directory.Delete(named, true);

        // Kesilen indirme
        (source, store) = Publish(server, folder);
        server.CutAfter = 200_000;
        server.Cuts = 3;
        await store.PrepareAsync(await Get(source), source, default);
        store.Apply();
        long[] resumed = [.. server.Asked.Where(a => a.Path.Contains("harita") && a.From > 0).Select(a => a.From)];
        Check(Holds(folder, NewGame) && resumed.Length >= 2 && resumed.Order().SequenceEqual(resumed), $"kesilen indirme kaldığı yerden sürer (devam: {string.Join(", ", resumed)}. bayt)");

        // Oyun kapanıp açılınca da kaldığı yerden
        (source, store) = Publish(server, folder);
        server.CutAfter = 200_000;
        server.Cuts = int.MaxValue;
        using (var closing = new System.Threading.CancellationTokenSource(1200))
            try { await store.PrepareAsync(await Get(source), source, closing.Token); Check(false, "indirme yarıda kesilmeliydi"); }
            catch (OperationCanceledException) { }
        server.Cuts = 0;
        server.Asked.Clear();
        store = new UpdateStore(folder);
        await store.PrepareAsync(await Get(source), source, default);
        store.Apply();
        Check(Holds(folder, NewGame) && server.Asked.Any(a => a.From > 0), "oyun kapatılıp açılınca indirme baştan başlamaz");

        // Range bilmeyen sunucu
        (source, store) = Publish(server, folder);
        (server.CutAfter, server.Cuts, server.NoRange) = (200_000, 1, true);
        await store.PrepareAsync(await Get(source), source, default);
        store.Apply();
        Check(Holds(folder, NewGame), "sunucu kaldığı yerden yollamayı bilmiyorsa baştan iner");

        // Bozuk dosya
        (source, store) = Publish(server, folder);
        byte[] good = server.Files["/yeni_harita.pck"], bad = [.. good];
        bad[^1] ^= 1;
        server.Files["/yeni_harita.pck"] = bad;
        string problem = await Fail(async () => await store.PrepareAsync(await Get(source), source, default));
        Check(problem.Contains("bozuk") && Holds(folder, OldGame) && !store.Pending && server.Asked.Count(a => a.Path.Contains("harita")) == 3, $"sha256 tutmayan dosya üç kez denenir, kullanılmaz: \"{problem}\"");
        server.Files["/yeni_harita.pck"] = good;
        server.Asked.Clear();
        await store.PrepareAsync(await Get(source), source, default);
        Check(store.Pending && server.Asked.Count(a => a.Path != "/surum.json") <= 1, "sağlam inenler yeniden inmez");

        // Ya hep ya hiç: tutulan dosya
        using (new HeldFile(Path.Combine(folder, "Estergon.exe"), FileShare.None))
            problem = await Fail(() => { store.Apply(); return Task.CompletedTask; });
        Check(problem.Contains("yerine konamadı") && Holds(folder, OldGame) && store.Pending, $"tek dosya bile konamazsa hepsi geri alınır: \"{problem}\"");
        store = new UpdateStore(folder);
        store.Apply();
        Check(Holds(folder, NewGame), "sonraki açılışta yeniden inmeden yerine konur");

        // Elektrik kesilmiş gibi: ilk dosya konmuş, gerisi kalmış
        (source, store) = Publish(server, folder);
        await store.PrepareAsync(await Get(source), source, default);
        string fresh = Path.Combine(folder, UpdateStore.Folder, "yeni");
        File.Move(Path.Combine(fresh, "veri/kod.dll"), Path.Combine(folder, "veri/kod.dll"), true);
        store = new UpdateStore(folder);
        Check(store.Pending, "yarıda kalan güncelleme açılışta fark edilir");
        store.Apply();
        Check(Holds(folder, NewGame), "yarıda kalan güncelleme tamamlanır");

        // Yazılamayan klasör
        (source, store) = Publish(server, folder);
        File.WriteAllText(Path.Combine(folder, UpdateStore.Folder), "klasör açılmasın");
        try { await store.PrepareAsync(await Get(source), source, default); Check(false, "yazılamayan klasör fark edilmeliydi"); }
        catch (UpdateException e) { Check(e.Folder && Holds(folder, OldGame), $"klasöre yazılamıyorsa indirme sayfası önerilir: \"{e.Message}\""); }

        // macOS: uygulama paketi bütün olarak değişir (zip'i açan ditto burada denenemez)
        (source, store) = Publish(server, folder);
        try { await new UpdateStore(Path.Combine(folder, "AppTranslocation", "x"), true).PrepareAsync(await Get(source), source, default); Check(false, "geçici macOS klasörü fark edilmeliydi"); }
        catch (UpdateException e) { Check(e.Folder && e.Message.Contains("Uygulamalar"), $"macOS geçici klasörden çalıştırıyorsa: \"{e.Message}\""); }
        string work = Path.Combine(folder, ".estergon-guncelleme"), app = Path.Combine(folder, "Estergon.app"), inside = Path.Combine("Contents", "MacOS", "oyun");
        foreach ((string at, string text) in new[] { (app, "eski"), (Path.Combine(work, "yeni", "Estergon.app"), "yeni") })
        {
            Directory.CreateDirectory(Path.Combine(at, "Contents", "MacOS"));
            File.WriteAllText(Path.Combine(at, inside), text);
        }
        File.WriteAllText(Path.Combine(work, "hazir.json"), """{"Version":"0.4.0","Backup":"b","Files":["Estergon.app"],"Removed":[]}""");
        store = new UpdateStore(folder, true);
        using (new HeldFile(OS.HasFeature("macos") ? app : Path.Combine(app, inside), FileShare.Read)) // Windows'ta içindeki açık dosya klasörü tutar.
            try { store.Apply(); Check(false, "engellenen paket fark edilmeliydi"); }
            catch (UpdateException e) { Check(e.Folder && File.ReadAllText(Path.Combine(app, inside)) == "eski", $"paket değiştirilemezse eskisi kalır, indirme sayfası önerilir: \"{e.Message}\""); }
        store.Apply();
        Check(File.ReadAllText(Path.Combine(app, inside)) == "yeni" && File.ReadAllText(Path.Combine(work, "eski", "b", "Estergon.app", inside)) == "eski", "uygulama paketi bütün olarak değişir, eskisi yedekte durur");

        // İndirme sırasında sunucu kapanır
        (source, store) = Publish(server, folder);
        release = await Get(source);
        server.Files.Clear();
        double began = Net.Now;
        problem = await Fail(() => store.PrepareAsync(release, source, default));
        Check(problem.Contains("indirilemedi") && Holds(folder, OldGame), $"sunucu yoksa {Net.Now - began:0} sn deneyip vazgeçer: \"{problem}\"");
    }

    // ---------------------------------------------------------------- Oyunun içinde

    private async Task Looking(TinyServer server, string folder)
    {
        (ReleaseSource source, UpdateStore store) = Publish(server, folder);
        _main.ShowMenu();
        Updater updater = Updater.Create(_main, source, store, First);
        bool relaunched = false;
        updater.Relaunch = () => relaunched = true;
        async Task Look(bool expected, string name)
        {
            double began = Net.Now;
            bool ok = await updater.LookAsync(1.5);
            await Seconds(0.1f);
            Check(ok == expected && !updater.Asking && Net.Now - began < 2.5, $"{name}, oyun sürer ({Net.Now - began:0.0} sn)");
        }
        byte[] info = server.Files["/surum.json"];
        server.Files.TryRemove("/surum.json", out _);
        await Look(false, "surum.json yoksa güncelleme aranmaz");
        server.Files["/surum.json"] = Encoding.UTF8.GetBytes("<html>Bakım var</html>");
        await Look(false, "surum.json bozuksa yok sayılır");
        server.Files["/surum.json"] = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(info).Replace("yeni/harita.pck", "../harita.pck"));
        await Look(false, "içinde \"..\" olan surum.json yok sayılır");
        server.Files["/surum.json"] = info;
        server.Hang = true;
        await Look(false, "sunucu yanıt vermezse beklenmez");
        server.Hang = false;
        foreach (Version version in new[] { First, new Version(0, 2, 9) })
        {
            server.Files["/surum.json"] = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(info).Replace("0.4.0", version.ToString()));
            await Look(true, $"{version} yeni sürüm sayılmaz");
        }

        // Yeni sürüm çıktı: maçta yalnız haber
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false);
        Silence(match);
        server.Files["/surum.json"] = info;
        await updater.LookAsync(2);
        await Seconds(0.2f);
        Check(!updater.Asking && Shown(updater).Contains("maç bitince"), $"maçta yalnız köşede haber çıkar: \"{Shown(updater)}\"");
        Check(_main.Match == match && !match.Over, "maç kesilmez");
        _main.ShowMenu();
        await Seconds(0.2f);
        Check(updater.Asking, "menüye dönünce zorunlu pencere açılır");

        // Pencere kapatılamaz
        var cancel = new InputEventAction { Action = "ui_cancel", Pressed = true };
        Input.ParseInputEvent(cancel);
        await Seconds(0.2f);
        string[] buttons = [.. updater.Root.FindChildren("*", "Button", true, false).Cast<Button>().Select(b => b.Text)];
        Check(updater.Asking && buttons.SequenceEqual(["GÜNCELLE", "OYUNDAN ÇIK"]), $"pencere Esc ile kapanmaz, düğmeleri: {string.Join(", ", buttons)}");
        for (int i = 0; i < 5; i++)
        {
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.Tab, PhysicalKeycode = Key.Tab, Pressed = true });
            await Ticks(3);
        }
        Check(updater.Root.IsAncestorOf(GetViewport().GuiGetFocusOwner()), "Tab ile arkadaki menüye geçilmez");

        // Olmazsa oyun kilitlenmez
        ConcurrentDictionary<string, byte[]> files = new(server.Files);
        foreach (string key in files.Keys) if (key != "/surum.json") server.Files.TryRemove(key, out _);
        await Click(updater, "GÜNCELLE");
        await Until(() => Shown(updater).Contains("GÜNCELLENEMEDİ"), 60f);
        Check(Shown(updater).Contains("indirilemedi") && Holds(folder, OldGame), "indirilemezse nedeni yazar");
        await Click(updater, "BU SÜRÜMLE OYNA");
        Check(!updater.Working && !updater.Asking && updater.Root.FindChildren("*", "Button", true, false).Count == 0 && _main.Menu.ButtonNamed("AYARLAR") is not null, "eldeki sürümle oynanabilir");
        await updater.LookAsync(2);
        await Seconds(0.2f);
        Check(updater.Asking, "sonraki bakışta pencere yeniden açılır");

        // Odada bölünmez, maç bitince açılır, güncelleme odadan çıkar
        updater.QueueFree();
        (source, store) = Publish(server, folder);
        updater = Updater.Create(_main, source, store, First);
        updater.Relaunch = () => relaunched = true;
        Check(await _main.Net.HostAsync(false, GameSettings.NewMatch()) is null, "oda kuruldu");
        _main.ShowRoom();
        await updater.LookAsync(2);
        await Seconds(0.2f);
        Check(!updater.Asking && Shown(updater).Contains("Yeni sürüm"), "odada beklerken de yalnız haber çıkar");
        _main.Net.Settings.TeamSize = 1;
        _main.Net.Settings.TimeLimit = 1f;
        _main.Net.Begin();
        await Until(() => _main.Match is { Over: true }, 15f);
        await Seconds(0.2f);
        Check(updater.Asking && _main.Menu.Visible, "maç bitip sonuç görülünce pencere açılır");
        await Click(updater, "GÜNCELLE");
        await Until(() => relaunched, 20f);
        Check(relaunched && Holds(folder, NewGame) && !_main.Net.Active && _main.Match is null, "odadan çıkılır, güncellenir, oyun yeniden başlatılır");
        updater.QueueFree();

        // Zorunlu olmayan sürüm
        (source, store) = Publish(server, folder, required: false);
        updater = Updater.Create(_main, source, store, First);
        await updater.LookAsync(2);
        await Seconds(0.2f);
        Check(!updater.Asking && Shown(updater).Contains("yeniden açınca"), "zorunlu olmayan sürüm yalnız haber verir, sonraki açılışta iner");
        updater.QueueFree();

        // Kurulduğu hâlde sürümü eski görünen paket sonsuz döngüye sokmaz
        (source, store) = Publish(server, folder);
        await store.PrepareAsync(Release.Parse(await source.InfoAsync(default), "windows", source)!, source, default);
        store.Apply();
        updater = Updater.Create(_main, source, store, First);
        updater.Relaunch = () => { };
        await updater.LookAsync(2);
        await Seconds(0.2f);
        Check(!updater.Asking, "yanlış numaralı paket tekrar tekrar kurulmaz");
        updater.QueueFree();
        await Ticks(2);
    }

    private static string Shown(Updater updater) => string.Join(" | ", updater.Root.FindChildren("*", "Label", true, false).Cast<Label>().Where(l => l.IsVisibleInTree() && !l.IsQueuedForDeletion()).Select(l => l.Text));

    private async Task Click(Updater updater, string text)
    {
        Button? button = updater.Root.FindChildren("*", "Button", true, false).Cast<Button>().LastOrDefault(b => b.Text == Words.Of(text) && !b.IsQueuedForDeletion());
        Check(button is not null, $"\"{Words.Of(text)}\" düğmesi var");
        button?.EmitSignal(BaseButton.SignalName.Pressed);
        await Seconds(0.2f);
    }

    /// <summary>Güncelleme ekranlarının görünüşü; --klasor verilirse resimleri de çeker.</summary>
    private async Task UpdateScreens(TinyServer server, string folder)
    {
        string pictures = _args.GetValueOrDefault("klasor", "");
        _main.ShowMenu();
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 2, TimeLimit = 6f }, captureMouse: false);
        (ReleaseSource source, UpdateStore store) = Publish(server, folder);
        Updater updater = Updater.Create(_main, source, store, First);
        bool relaunched = false;
        updater.Relaunch = () => relaunched = true;
        async Task Look(string name)
        {
            await Seconds(0.3f);
            Inside(updater.Root, name);
            await Shoot(pictures, name);
        }
        await updater.LookAsync(2);
        await Look("g1-macta-haber");
        await Until(() => match.Over, 20f);
        await Look("g2-mac-sonu");
        _main.ShowMenu();
        await Look("g3-pencere");
        server.Delay = 0.05;
        await Click(updater, "GÜNCELLE");
        await Until(() => store.Got > store.Total / 3 && store.Total > 0, 20f);
        await Seconds(0.8f);
        await Look("g4-iniyor");
        server.Files["/yeni_harita.pck"] = Noise(700_000, 9);
        server.Delay = 0;
        await Until(() => relaunched || Shown(updater).Contains(Words.Of("GÜNCELLENEMEDİ")), 30f);
        updater.QueueFree();

        foreach ((string name, Action<UpdateStore> spoil, string wait) in new (string, Action<UpdateStore>, string)[]
        {
            ("g5-bozuk", _ => server.Files["/yeni_harita.pck"] = Noise(700_000, 9), "bozuk"),
            ("g6-yazilamaz", s => File.WriteAllText(Path.Combine(s.Root, UpdateStore.Folder), ""), "yazılamıyor"),
        })
        {
            (source, store) = Publish(server, folder);
            spoil(store);
            updater = Updater.Create(_main, source, store, First);
            updater.Relaunch = () => { };
            await updater.LookAsync(2);
            await Seconds(0.2f);
            await Click(updater, "GÜNCELLE");
            await Until(() => Shown(updater).Contains(wait), 20f);
            Check(Shown(updater).Contains(wait), $"{name}: sorun yazılır");
            await Look(name);
            updater.QueueFree();
            await Ticks(2);
        }
    }

    // ---------------------------------------------------------------- Paketlenmiş oyunda gerçeği

    /// <summary>Maç oynarken yeni sürüme bakar, maç bitince günceller. Yeniden açılan oyun aynı komutla gelir ve güncel olduğunu söyler.</summary>
    private async Task RealUpdate()
    {
        GD.Print($"Çalışan sürüm: {Updater.Current}");
        Updater updater = Updater.Create(_main, Updater.SourceOf(OS.GetCmdlineUserArgs()), UpdateStore.OfGame(), Updater.Current);
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 4, TimeLimit = 8f }, captureMouse: false);
        await Until(() => !match.Frozen, 8f);
        Check(await updater.LookAsync(4), "sunucuya bakıldı");
        await Seconds(0.3f);
        if (Shown(updater).Length == 0)
        {
            await Until(() => match.Over, 30f);
            await Seconds(1f);
            Check(!updater.Asking, "oyun güncel, pencere açılmaz");
            return;
        }
        Check(!updater.Asking && !match.Over, $"maç sürerken haber: \"{Shown(updater)}\"");
        await Until(() => match.Over, 30f);
        await Seconds(0.3f);
        Check(updater.Asking, "maç bitince pencere açıldı");
        await Click(updater, "GÜNCELLE");
        for (int i = 0; i < 600; i++)
        {
            await Seconds(1f);
            if (Shown(updater).Contains("GÜNCELLENEMEDİ")) break;
        }
        Check(false, $"oyun yeniden açılmadı: {Shown(updater)}");
    }

    /// <summary>127.0.0.1'de tek işi dosya vermek olan sunucu; bağlantıyı kesmeyi, susmayı ve yavaşlamayı da bilir.</summary>
    private sealed class TinyServer : IDisposable
    {
        public readonly ConcurrentDictionary<string, byte[]> Files = new();
        private readonly List<(string Path, long From)> _asked = [];
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

        /// <summary>Bu kadar bayttan sonra bağlantı kesilir (Cuts kez).</summary>
        public int CutAfter, Cuts;
        public bool NoRange, Hang;
        /// <summary>Her 16 KB'tan sonra beklenen süre (sn).</summary>
        public double Delay;

        public List<(string Path, long From)> Asked { get { lock (_asked) return _asked; } }
        public string Url { get; }

        public TinyServer()
        {
            _listener.Start();
            Url = $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/";
            _ = Task.Run(async () => { while (true) _ = Serve(await _listener.AcceptTcpClientAsync()); });
        }

        public void Reset()
        {
            Files.Clear();
            lock (_asked) _asked.Clear();
            (CutAfter, Cuts, NoRange, Hang, Delay) = (0, 0, false, false, 0);
        }

        public void Dispose() => _listener.Stop();

        private async Task Serve(TcpClient client)
        {
            using TcpClient open = client;
            try
            {
                NetworkStream stream = client.GetStream();
                var buffer = new byte[8192];
                string head = "";
                while (!head.Contains("\r\n\r\n"))
                {
                    int read = await stream.ReadAsync(buffer);
                    if (read == 0) return;
                    head += Encoding.ASCII.GetString(buffer, 0, read);
                }
                if (Hang) { await Task.Delay(5000); return; }
                string path = head.Split(' ')[1];
                System.Text.RegularExpressions.Match range = Regex.Match(head, @"Range: bytes=(\d+)-", RegexOptions.IgnoreCase);
                long from = range.Success && !NoRange ? long.Parse(range.Groups[1].Value) : 0;
                lock (_asked) _asked.Add((path, from));
                if (!Files.TryGetValue(path, out byte[]? body))
                {
                    await stream.WriteAsync(Encoding.ASCII.GetBytes("HTTP/1.1 404 Yok\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"));
                    return;
                }
                string status = from > 0 ? $"206 Partial Content\r\nContent-Range: bytes {from}-{body.Length - 1}/{body.Length}" : "200 OK";
                await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\nContent-Length: {body.Length - from}\r\nConnection: close\r\n\r\n"));
                int sent = 0;
                for (long at = from; at < body.Length; at += 16384)
                {
                    int size = (int)Math.Min(16384, body.Length - at);
                    await stream.WriteAsync(body.AsMemory((int)at, size));
                    sent += size;
                    if (CutAfter > 0 && sent >= CutAfter && Cuts > 0) { Cuts--; await stream.FlushAsync(); return; }
                    if (Delay > 0) await Task.Delay(TimeSpan.FromSeconds(Delay));
                }
            }
            catch (Exception e) when (e is IOException or SocketException or ObjectDisposedException) { }
        }
    }
}
