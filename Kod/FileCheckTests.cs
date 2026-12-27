using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>Dosya doğrulama, ayarları sıfırlama, eski ayar dosyasından geçiş ve kare sınırı (--test=dogrula). Yalnız bu bilgisayardaki küçük sunucuyu kullanır.</summary>
public partial class Tests
{
    private async Task Checking()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"estergon-dogrula-{Guid.NewGuid():N}");
        using var server = new TinyServer();
        try
        {
            await Compare(server, folder);
            Leftovers(folder);
            Limits();
            await Preferences(folder);
            await InBoth(() => CheckScreens(server, folder));
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    }

    /// <summary>Klasöre yayındaki sürümün aynısını kurar.</summary>
    private static async Task<(ReleaseSource Source, UpdateStore Store, Release Release)> Install(TinyServer server, string folder)
    {
        (ReleaseSource source, UpdateStore store) = Publish(server, folder);
        foreach (string old in OldGame.Keys) File.Delete(Path.Combine(folder, old));
        foreach ((string path, byte[] bytes) in NewGame)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(folder, path))!);
            File.WriteAllBytes(Path.Combine(folder, path), bytes);
        }
        Release release = Release.Parse(await source.InfoAsync(default), "windows", source)!;
        server.Asked.Clear();
        return (source, store, release);
    }

    /// <summary>Aynı boyda ama içinde tek bit farklı dosya: yalnız SHA-256 yakalar.</summary>
    private static void Spoil(string folder, string path)
    {
        byte[] bytes = File.ReadAllBytes(Path.Combine(folder, path));
        bytes[bytes.Length / 2] ^= 1;
        File.WriteAllBytes(Path.Combine(folder, path), bytes);
    }

    // ---------------------------------------------------------------- Karşılaştırma ve onarma

    private async Task Compare(TinyServer server, string folder)
    {
        (ReleaseSource source, UpdateStore store, Release release) = await Install(server, folder);
        string[] Bad(out FileCheck check)
        {
            check = new FileCheck(folder, release.Files);
            return [.. check.Run(default).Select(f => f.Path).Order(StringComparer.Ordinal)];
        }
        Check(Bad(out FileCheck whole).Length == 0 && whole.Done == whole.Total && whole.Total == NewGame.Sum(f => f.Value.Length), "sağlam klasörde bozuk dosya çıkmaz, bütün baytlara bakılır");
        File.WriteAllText(Path.Combine(folder, "oyuncunun-notu.txt"), "bu dosya listede yok");
        using (new FileStream(Path.Combine(folder, "yeni/harita.pck"), FileMode.Open, System.IO.FileAccess.Read, FileShare.Read))
            Check(Bad(out _).Length == 0, "oyunun açık tuttuğu dosya da okunur, listede olmayan dosyaya karışılmaz");

        Spoil(folder, "Estergon.exe");
        File.Delete(Path.Combine(folder, "yeni/harita.pck"));
        File.AppendAllText(Path.Combine(folder, "ayni.dll"), "x");
        string[] bad = Bad(out FileCheck part);
        Check(bad.SequenceEqual(["Estergon.exe", "ayni.dll", "yeni/harita.pck"]) && part.Done == part.Total, $"tek biti değişen, eksik ve boyu farklı dosyalar bulunur: {string.Join(", ", bad)}");

        await store.PrepareAsync(release, source, default);
        Check(server.Asked.Count == 3 && !server.Asked.Any(a => a.Path.Contains("kod")), "yalnız bozuk ve eksik dosyalar iner");
        store.Apply();
        Check(Holds(folder, NewGame) && Bad(out _).Length == 0 && File.Exists(Path.Combine(folder, "oyuncunun-notu.txt")), "onarınca klasör sağlam, oyuncunun kendi dosyası yerinde");

        // Yarım kalan indirme
        (source, store, release) = await Install(server, folder);
        Spoil(folder, "yeni/harita.pck");
        byte[] before = File.ReadAllBytes(Path.Combine(folder, "yeni/harita.pck"));
        (server.CutAfter, server.Cuts) = (200_000, int.MaxValue);
        using (var closing = new CancellationTokenSource(1200))
            try { await store.PrepareAsync(release, source, closing.Token); Check(false, "indirme yarıda kalmalıydı"); }
            catch (OperationCanceledException) { }
        Check(!store.Pending && File.ReadAllBytes(Path.Combine(folder, "yeni/harita.pck")).AsSpan().SequenceEqual(before) && Bad(out _).SequenceEqual(["yeni/harita.pck"]), "yarım kalan indirme oyunun dosyalarına dokunmaz");
        server.Cuts = 0;
        server.Asked.Clear();
        store = new UpdateStore(folder);
        await store.PrepareAsync(release, source, default);
        store.Apply();
        Check(Holds(folder, NewGame) && server.Asked.Any(a => a.From > 0), "sonraki denemede kaldığı yerden sürer ve onarılır");

        // İptal: büyük bir iş ortasında kesilir
        File.WriteAllBytes(Path.Combine(folder, "buyuk.bin"), Noise(32 << 20, 11));
        ReleaseFile big = release.Files[0] with { Path = "buyuk.bin", Size = 32 << 20 };
        var slow = new FileCheck(folder, [.. Enumerable.Repeat(big, 200)]);
        using var cancel = new CancellationTokenSource();
        Task<ReleaseFile[]> work = Task.Run(() => slow.Run(cancel.Token));
        int frames = 0;
        for (; slow.Done < 64 << 20 && frames < 6000; frames++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        long asked = System.Diagnostics.Stopwatch.GetTimestamp();
        cancel.Cancel();
        bool stopped = false;
        try { await work; }
        catch (OperationCanceledException) { stopped = true; }
        Check(stopped && slow.Done < slow.Total && System.Diagnostics.Stopwatch.GetElapsedTime(asked).TotalSeconds < 1.0, $"doğrulama sürerken oyun kare çizer ({frames} kare), iptal hemen işler (%{100.0 * slow.Done / slow.Total:0})");
        File.Delete(Path.Combine(folder, "buyuk.bin"));
    }

    // ---------------------------------------------------------------- Eski sürümlerden kalanlar

    private void Leftovers(string folder)
    {
        string outside = folder + "-disari", game = Path.Combine(folder, "oyun");
        string Put(string path)
        {
            string full = Path.Combine(game, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, path);
            return full;
        }
        bool Has(string path) => File.Exists(Path.Combine(game, path));
        if (Directory.Exists(game)) Directory.Delete(game, true);
        const string data = "data_Estergon_windows_x86_64";
        string[] listed = ["Estergon.exe", "Estergon.pck", $"{data}/Estergon.dll", "varlik_harita.pck", "yazilar/oku.txt"];
        string[] old = ["KokBori.exe", "KokBori.pck", "KokBori.console.exe", "KasabaCephesi.exe", "kasabacephesi.PCK", "data_KokBori_windows_x86_64/KokBori.dll", "data_KokBori_windows_x86_64/tr/kaynak.dll",
            "data_KasabaCephesi_windows_x86_64/KasabaCephesi.dll", $"{data}/KasabaCephesi.dll", $"{data}/eski/x.dll", "varlik_eski.pck", "guncelleme/eski/1a2b/Estergon.exe", "guncelleme/uygulandi.txt", "silinen/bilgi.txt"];
        // Oyuncunun kendi dosyaları ve korunanlar; adları oyununkine benzeyenler de var.
        string[] mine = ["tez.docx", "KokBori.mp4", "KasabaCephesi notlarım.txt", "KasabaCephesi.csproj", "varlik_listem.txt", "Belgeler/KokBori.exe", "data_benim/x.dll", "data_KokBori yedek/x.txt", "yazilar/siirim.txt",
            "epic.cfg", "unins000.exe", "unins000.dat", "ayarlar.cfg", $"{data}/estergon-kayit.txt", "data_KokBori_windows_x86_64/godot.log"];
        foreach (string path in listed.Concat(old).Concat(mine)) Put(path);
        File.SetAttributes(Path.Combine(game, "KokBori.pck"), FileAttributes.ReadOnly);
        Directory.CreateDirectory(outside);
        try
        {
            string stranger = Path.Combine(outside, "belge.txt");
            File.WriteAllText(stranger, "oyuncunun dosyası");
            bool linked = OperatingSystem.IsWindows() && new[] { "data_KokBori_windows_x86_64/bag", "data_KokBori_bag", "bagli" }.All(link => OS.Execute("cmd.exe", ["/c", "mklink", "/J", Path.Combine(game, link).Replace('/', '\\'), outside]) == 0);
            Check(linked || !OperatingSystem.IsWindows(), "deneme için klasör bağları kuruldu");

            ReleaseFile File_(string path) => new(path, 1, "", new Uri("http://127.0.0.1/"), 1, false);
            string[] removed = ["silinen/bilgi.txt", "epic.cfg", "../" + Path.GetFileName(outside) + "/belge.txt", "bagli/belge.txt", "hic-yok.txt", "Estergon.pck"];
            FolderSweep Sweep(params string[] active) => new(game, new Release(Second, true, [], [.. listed.Select(File_)], removed), [.. active.Select(p => Path.Combine(game, p))]);

            Check(Sweep().Find().Order(StringComparer.OrdinalIgnoreCase).SequenceEqual(old.Order(StringComparer.OrdinalIgnoreCase)), $"yalnız oyundan kalanlar bulunur: {string.Join(", ", Sweep().Find())}");
            Check(!Sweep("KokBori.exe", $"{data}/KasabaCephesi.dll").Find().Any(p => p is "KokBori.exe" or $"{data}/KasabaCephesi.dll"), "çalışan program ve yüklü kitaplık silinmez");

            bool canceled = false;
            try { Sweep().Run(new CancellationToken(true)); }
            catch (OperationCanceledException) { canceled = true; }
            Check(canceled && old.All(Has), "iptal edilince silinmez");

            string[] gone, left;
            using (new FileStream(Path.Combine(game, "KokBori.exe"), FileMode.Open, System.IO.FileAccess.Read, FileShare.Read))
                (gone, left) = Sweep().Run(default);
            if (OperatingSystem.IsWindows()) Check(left.SequenceEqual(["KokBori.exe"]) && gone.Length == old.Length - 1, $"başka programın açık tuttuğu dosya atlanır, gerisi silinir ({gone.Length} silindi, {left.Length} kaldı)");
            (gone, left) = Sweep().Run(default);
            Check(left.Length == 0 && !old.Any(Has), "sonraki denemede o da silinir");
            string[] lost = [.. listed.Concat(mine).Where(p => !Has(p))];
            Check(lost.Length == 0, $"oyunun dosyalarına, oyuncunun dosyalarına, epic.cfg'ye, kaldırma programına ve kayıtlara dokunulmaz {string.Join(", ", lost)}");
            Check(File.Exists(stranger) && (!linked || Has("bagli/belge.txt")), "\"..\" ve klasör bağıyla dışarı çıkılmaz");
            Check(!Directory.Exists(Path.Combine(game, "data_KasabaCephesi_windows_x86_64")) && !Directory.Exists(Path.Combine(game, $"{data}/eski")) && !Directory.Exists(Path.Combine(game, "guncelleme")) && !Directory.Exists(Path.Combine(game, "silinen")), "boş kalan klasörler de gider");

            Put("guncelleme/hazir.json");
            Put("guncelleme/yeni/Estergon.exe");
            Check(Sweep().Find().Length == 0, "yerine konmayı bekleyen güncellemeye karışılmaz");
        }
        finally
        {
            // Bağlar önce tek başına kaldırılır ki gösterdikleri klasörün içi silinmesin.
            foreach (string link in new[] { "data_KokBori_windows_x86_64/bag", "data_KokBori_bag", "bagli" })
                if (Directory.Exists(Path.Combine(game, link))) Directory.Delete(Path.Combine(game, link));
            Directory.Delete(game, true);
            Directory.Delete(outside, true);
        }
    }

    // ---------------------------------------------------------------- Kare sınırı ve netlik

    private void Limits()
    {
        Check(FrameLimiter.CapFor(FrameLimit.Screen, true, false, false) == 0 && FrameLimiter.SyncFor(FrameLimit.Screen, 144f), "varsayılan: maçta ekranın yenileme hızı (dikey eşleme)");
        Check(FrameLimiter.CapFor(FrameLimit.Unlimited, true, true, false) == 60 && FrameLimiter.CapFor(FrameLimit.Unlimited, false, false, false) == 30, "menüde 60, arka planda 30 kare; sınırsız seçiliyken de");
        Check(FrameLimiter.CapFor(FrameLimit.Fps144, false, false, true) == 60, "odadaki maç arka planda 60 karede kalır");
        Check(FrameLimiter.CapFor(FrameLimit.Fps120, true, false, false) == 120 && FrameLimiter.SyncFor(FrameLimit.Fps120, 144f) && !FrameLimiter.SyncFor(FrameLimit.Fps144, 60f) && FrameLimiter.SyncFor(FrameLimit.Fps144, 143.9f) && !FrameLimiter.SyncFor(FrameLimit.Unlimited, 60f), "ekrandan hızlı sınırda dikey eşleme kapanır");
        Check(FrameLimiter.SyncFor(FrameLimit.Fps60, -1f) && !FrameLimiter.SyncFor(FrameLimit.Fps144, -1f), "ekranın hızı bilinmiyorsa 60 sayılır");
        float Rows(Sharpness sharpness, int height) => Mathf.Round(RenderScale.ShareFor(sharpness, height) * height);
        Check(Rows(Sharpness.Balanced, 1440) == 1080f && Rows(Sharpness.Balanced, 1080) == 1080f && Rows(Sharpness.Balanced, 720) == 720f, "DENGELİ en çok 1080 satır çizer, 1080p ve altında tam çözünürlüktür");
        Check(Rows(Sharpness.Full, 2160) == 2160f && Rows(Sharpness.Fast, 1080) == 724f && Rows(Sharpness.Fast, 2160) == 800f && Rows(Sharpness.Fast, 500) == 500f, "TAM hiç küçültmez, HIZLI 600–800 satır çizer");
        Check(Mathf.Round(RenderScale.ShareFor(Sharpness.Balanced, 1080, Quality.Low) * 1080f) == 832f && RenderScale.ShareFor(Sharpness.Full, 1080, Quality.Low) == 1f, "DÜŞÜK görüntüde DENGELİ 832 satıra iner, TAM yine tamdır");
    }

    // ---------------------------------------------------------------- Ayarlar

    private async Task Preferences(string folder)
    {
        string path = GameSettings.Path, mine = Path.Combine(folder, "ayar-deneme.cfg");
        FieldInfo[] fields = [.. typeof(GameSettings).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => !f.IsLiteral && !f.IsInitOnly)];
        void Old(string text) { File.WriteAllText(mine, text); GameSettings.Load(); }
        (GameSettings.Path, GameSettings.ReadOnly) = (mine.Replace('\\', '/'), false);
        try
        {
            // 0.4.1 ve öncesinin dosyası: "surum" satırı yok
            Old("[oyuncu]\nad=\"Bamsı\"\ngoruntu=2\nses=0.3\n");
            Check(GameSettings.Quality == Quality.Medium && TownLight.Quality == Quality.Medium && Mathf.IsEqualApprox(GameSettings.Volume, 0.3f) && GameSettings.PlayerName == "Bamsı", "eski dosyadaki YÜKSEK bir kez ORTA olur, öbür ayarlar kalır");
            TownLight.Quality = GameSettings.Quality = Quality.High;
            GameSettings.Save();
            GameSettings.Quality = Quality.Low;
            GameSettings.Load();
            Check(GameSettings.Quality == Quality.High, "oyuncu sonradan YÜKSEK seçerse dokunulmaz");
            Old("[oyuncu]\ngoruntu=0\nhassasiyet=0.7\n");
            Check(GameSettings.Quality == Quality.Low, "eski dosyadaki DÜŞÜK olduğu gibi kalır");
            Check(GameSettings.Sensitivity == GameSettings.DefaultSensitivity, "eski ölçüyle yazılmış fare hassasiyeti alınmaz");
            Old("[mac]\nharita=\"marmara\"\n");
            bool kept = Maps.Of(GameSettings.Map).Id == "marmara";
            Old("[mac]\nharita=\"otuken\"\n");
            Check(kept && Maps.Of(GameSettings.Map).Id == "bozkir", "kaldırılan haritanın adı yazılı dosyada BOZKIR seçilir");

            // Eski dosyada yalnız ana silah vardır; seçilemeyen silah ve bozuk sayı yerine oyunla gelen konur.
            GameSettings.Reset();
            Loadout stock = GameSettings.Gear;
            bool native = Arsenal.Shown(WeaponKind.Mehmetcik), side = Arsenal.Shown(WeaponKind.Sahbaz);
            Check(stock == new Loadout(native ? WeaponKind.Mehmetcik : WeaponKind.Carbine, 0, side ? WeaponKind.Sahbaz : WeaponKind.Pistol, 0, (byte)KnifeLook.Klasik), $"oyunla gelen silahlar: {Arsenal.Of(stock.Main).Name}, {Arsenal.Of(stock.Pistol).Name} ve klasik bıçak");
            Old("[oyuncu]\nsurum=1\nsilah=5\n");
            Check(GameSettings.Gear == stock with { Main = WeaponKind.Rifle }, "eski dosyadaki ana silah kalır, tabanca ve bıçak oyunla gelendir");
            var mixed = new Loadout(Arsenal.Mains[^1].Kind, 0, Arsenal.Pistols[^1].Kind, 0, (byte)Looks.Knives[^1]);
            GameSettings.Gear = mixed;
            GameSettings.Save();
            GameSettings.Gear = stock;
            GameSettings.Load();
            Check(GameSettings.Gear == mixed, "ana silah, tabanca ve bıçak dosyaya yazılıp geri okunur");
            GameSettings.Gear = stock;
            Old($"[oyuncu]\nsurum=1\nsilah={(int)WeaponKind.Kaplan}\nsilah_desen=9\ntabanca={(int)WeaponKind.Carbine}\ntabanca_desen=-4\nbicak=250\n");
            bool safe = GameSettings.Gear == stock;
            Old("[oyuncu]\nsurum=1\nsilah=-7\ntabanca=4000\nbicak=\"pala\"\n");
            Check(safe && GameSettings.Gear == stock, $"gizli silah, yanlış yuva ve bozuk sayı seçilmez ({GameSettings.Gear})");

            // Sıfırlama: bütün alanlar başka değere çekilir
            GameSettings.Reset();
            object?[] first = [.. fields.Select(f => f.GetValue(null))];
            Check(GameSettings.Quality == Quality.Medium && GameSettings.FrameLimit == FrameLimit.Screen && GameSettings.Sharpness == Sharpness.Full && GameSettings.Fullscreen && !GameSettings.ShowFps && GameSettings.Fov == 100f && GameSettings.Sensitivity == GameSettings.DefaultSensitivity, "oyunla gelen ayarlar: orta görüntü, ekran hızında kare, tam netlik");
            Language language = GameSettings.Language;
            foreach (FieldInfo field in fields.Where(f => f.Name != nameof(GameSettings.Language)))
                field.SetValue(null, field.GetValue(null) switch
                {
                    bool b => !b,
                    float f => f * 0.9f,
                    int i => i == 1 ? 2 : 1,
                    byte b => (byte)(b + 1),
                    string => "Selcan",
                    Enum e => Enum.GetValues(field.FieldType).Cast<object>().First(v => !v.Equals(e)),
                    var other => other,
                });
            Check(fields.Select((f, i) => f.Name == nameof(GameSettings.Language) || !Equals(f.GetValue(null), first[i])).All(x => x), $"{fields.Length} ayarın hepsi değiştirildi");
            GameSettings.Save();

            _main.ShowMenu();
            async Task Press(string text)
            {
                Button? button = _main.Menu.ButtonNamed(Words.Of(text));
                Check(button is not null, $"\"{Words.Of(text)}\" düğmesi var");
                button?.EmitSignal(BaseButton.SignalName.Pressed);
                await Seconds(0.15f);
            }
            await Press("AYARLAR");
            await Press("BAKIM");
            await Press("AYARLARI SIFIRLA");
            Check(_main.Menu.Texts.Contains(Words.Of("BÜTÜN AYARLAR SIFIRLANSIN MI?")), "sıfırlamadan önce sorulur");
            await Press("VAZGEÇ");
            Check(GameSettings.PlayerName == "Selcan" && GameSettings.Quality != Quality.Medium && _main.Menu.Texts.Contains(Words.Of("BÜTÜN AYARLAR")), "vazgeçince hiçbir şey değişmez, aynı bölüme dönülür");
            await Press("AYARLARI SIFIRLA");
            await Press("SIFIRLA");
            string[] left = [.. fields.Where((f, i) => f.Name is not (nameof(GameSettings.PlayerName) or nameof(GameSettings.Language)) && !Equals(f.GetValue(null), first[i])).Select(f => f.Name)];
            Check(left.Length == 0 && TownLight.Quality == Quality.Medium, $"bütün ayarlar oyunla gelen değerine döner {string.Join(", ", left)}");
            Check(GameSettings.PlayerName == "Selcan" && GameSettings.Language == language, "ad ve dil korunur");
            await Press("GÖRÜNTÜ");
            Check(_main.Menu.ButtonNamed(Words.Of("ORTA")) is { ButtonPressed: true } && _main.Menu.FindChildren("*", "Button", true, false).Cast<Button>().Count(b => b.ButtonPressed && b.Text == Words.Of("EKRAN") && b.IsVisibleInTree()) == 1, "ayar ekranı yeni değerleri gösterir");
            GameSettings.Quality = Quality.High;
            GameSettings.Load();
            Check(GameSettings.Quality == Quality.Medium && GameSettings.PlayerName == "Selcan", "sıfırlanan ayarlar dosyaya da yazılır");
            await SettingsWork(fields);
        }
        finally { (GameSettings.Path, GameSettings.ReadOnly) = (path, true); }
    }

    // ---------------------------------------------------------------- Oyunun içinde

    private async Task CheckScreens(TinyServer server, string folder)
    {
        string pictures = _args.GetValueOrDefault("klasor", "");
        _main.ShowMenu();
        // Godot'tan açılan oyunda güncelleyici yoktur: düğme zararsızdır.
        _main.Menu.ButtonNamed(Words.Of("AYARLAR"))!.EmitSignal(BaseButton.SignalName.Pressed);
        await Seconds(0.2f);
        await Choose(_main.Menu, "BAKIM");
        await Tidy(_main.Menu, "d0-ayarlar");
        await Shoot(pictures, "d0-ayarlar");
        _main.Menu.ButtonNamed(Words.Of("DOSYALARI DOĞRULA"))!.EmitSignal(BaseButton.SignalName.Pressed);
        await Seconds(0.2f);
        Check(_main.Menu.Texts.Contains("Dosya doğrulama yalnız indirilen oyunda çalışır.") && _main.GetNodeOrNull("Guncelleme") is null, "Godot'tan açılan oyunda yalnız ileti çıkar");
        Inside(_main.Menu, "d1-gelistirme");

        bool relaunched = false;
        async Task<Updater> Begin(Version version, Action? spoil = null)
        {
            (ReleaseSource source, UpdateStore store, _) = await Install(server, folder);
            spoil?.Invoke();
            Updater updater = Updater.Create(_main, source, store, version);
            relaunched = false;
            updater.Relaunch = () => relaunched = true;
            return updater;
        }
        async Task Look(Updater updater, string name, string text)
        {
            await Until(() => Shown(updater).Contains(text), 20f);
            await Seconds(0.15f);
            Check(Shown(updater).Contains(text), $"{name}: \"{text}\"");
            Inside(updater.Root, name);
            await Shoot(pictures, name);
        }
        async Task End(Updater updater)
        {
            updater.QueueFree();
            await Ticks(3);
        }

        string Summary(int count, int repaired, int gone) => Words.Of("{0} dosya denetlendi, {1} onarıldı, {2} eski dosya silindi.", count, repaired, gone);
        void Add(params string[] paths)
        {
            foreach (string path in paths)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(folder, path))!);
                File.WriteAllText(Path.Combine(folder, path), path);
            }
        }

        // Sağlam ama eski dosyalar ve oyuncunun bir dosyası var; düğmeden başlar
        Updater updater = await Begin(Second, () => Add("KokBori.exe", "data_KokBori_windows_x86_64/KokBori.dll", "varlik_eski.pck", "tatil.jpg"));
        _main.Menu.ShowMain();
        _main.Menu.ButtonNamed(Words.Of("AYARLAR"))!.EmitSignal(BaseButton.SignalName.Pressed);
        await Seconds(0.1f);
        await Choose(_main.Menu, "BAKIM");
        _main.Menu.ButtonNamed(Words.Of("DOSYALARI DOĞRULA"))!.EmitSignal(BaseButton.SignalName.Pressed);
        await Look(updater, "d2-saglam", Words.Of("BÜTÜN DOSYALAR SAĞLAM"));
        Check(Shown(updater).Contains(Summary(NewGame.Count, 0, 3)), $"sonuç yazar: \"{Summary(NewGame.Count, 0, 3)}\"");
        Check(server.Asked.All(a => a.Path == "/surum.json") && Holds(folder, NewGame), "sağlamken hiçbir dosya inmez");
        Check(!File.Exists(Path.Combine(folder, "KokBori.exe")) && !Directory.Exists(Path.Combine(folder, "data_KokBori_windows_x86_64")) && !File.Exists(Path.Combine(folder, "varlik_eski.pck")) && File.Exists(Path.Combine(folder, "tatil.jpg")), "eski dosyalar gider, oyuncunun dosyası kalır");
        await Click(updater, "TAMAM");
        Check(!updater.Checking && Shown(updater).Length == 0 && _main.Menu.Texts.Contains(Words.Of("OYUN DOSYALARI")), "pencere kapanınca ayarlar yerinde");
        await End(updater);

        // Bozuk ve eksik: onarılır
        updater = await Begin(Second, () => { Spoil(folder, "Estergon.exe"); File.Delete(Path.Combine(folder, "yeni/harita.pck")); Add("KasabaCephesi.exe", "tatil.jpg"); });
        _ = updater.CheckAsync();
        await Look(updater, "d3-bozuk", Words.Of("BOZUK DOSYA VAR"));
        Check(Shown(updater).Contains("Estergon.exe") && Shown(updater).Contains("yeni/harita.pck") && !relaunched && server.Asked.Count == 1, "bozuk dosyaların adı yazar, sormadan indirilmez");
        server.Delay = 0.02;
        await Click(updater, "ONAR");
        await Look(updater, "d4-onariliyor", Words.Of("ONARILIYOR"));
        await Until(() => relaunched, 20f);
        Check(relaunched && Holds(folder, NewGame) && !updater.Checking, "yalnız bozuklar iner, yerine konur, oyun yeniden açılır");
        Check(File.Exists(Path.Combine(folder, "KasabaCephesi.exe")), "onarım bitmeden eski dosya silinmez");
        string[] again = updater.RestartArgs(["--guncelleme=x", "--dogrula=7"]);
        Check(again.SequenceEqual(["--guncelleme=x", "--", "--dogrula=2"]), $"yeniden açılınca doğrulama sürer: {string.Join(" ", again)}");
        await End(updater);

        // Oyun yeniden açıldı: kendiliğinden bir kez daha doğrulanır
        updater = Updater.Create(_main, Publish(server, folder + "-bos").Source, new UpdateStore(folder), Second);
        Directory.Delete(folder + "-bos", true);
        updater.Recheck(again);
        await Until(() => Shown(updater).Contains(Words.Of("BÜTÜN DOSYALAR SAĞLAM")), 20f);
        Check(Shown(updater).Contains(Summary(NewGame.Count, 2, 1)) && !File.Exists(Path.Combine(folder, "KasabaCephesi.exe")) && File.Exists(Path.Combine(folder, "tatil.jpg")), $"onarımdan sonra: \"{Summary(NewGame.Count, 2, 1)}\"");
        Check(updater.RestartArgs(again).SequenceEqual(["--guncelleme=x", "--"]), "sonraki açılışta yinelenmez");
        await Click(updater, "TAMAM");
        await End(updater);

        // Onarırken internet kesilir: oyun olduğu gibi kalır, eski dosyalar da silinmez
        updater = await Begin(Second, () => { Spoil(folder, "yeni/harita.pck"); Add("KokBori.exe"); });
        byte[] half = File.ReadAllBytes(Path.Combine(folder, "yeni/harita.pck"));
        _ = updater.CheckAsync();
        await Until(() => Shown(updater).Contains(Words.Of("BOZUK DOSYA VAR")), 20f);
        server.Files.TryRemove("/yeni_harita.pck", out _);
        await Click(updater, "ONAR");
        await Until(() => Shown(updater).Contains(Words.Of("GÜNCELLENEMEDİ")), 60f);
        Check(Shown(updater).Contains("İnternetini denetle") && !relaunched && File.Exists(Path.Combine(folder, "KokBori.exe")) && File.ReadAllBytes(Path.Combine(folder, "yeni/harita.pck")).AsSpan().SequenceEqual(half), "onarırken internet kesilirse ileti çıkar, hiçbir dosya değişmez ve silinmez");
        await Click(updater, "BU SÜRÜMLE OYNA");
        Check(updater.RestartArgs([]).Length == 0, "yarım kalan onarım sonraki açılışa taşınmaz");
        await End(updater);

        // Onarırken internet gider: oyun olduğu gibi kalır
        updater = await Begin(Second, () => Spoil(folder, "Estergon.exe"));
        byte[] broken = File.ReadAllBytes(Path.Combine(folder, "Estergon.exe"));
        _ = updater.CheckAsync();
        await Until(() => Shown(updater).Contains(Words.Of("BOZUK DOSYA VAR")), 20f);
        server.Files["/Estergon.exe"] = Noise(90_000, 77); // İnen dosya da bozuk
        await Click(updater, "ONAR");
        await Look(updater, "d5-onarilamadi", Words.Of("GÜNCELLENEMEDİ"));
        Check(!relaunched && File.ReadAllBytes(Path.Combine(folder, "Estergon.exe")).AsSpan().SequenceEqual(broken), "inen dosya da bozuksa eldekine dokunulmaz");
        await Click(updater, "BU SÜRÜMLE OYNA");
        Check(!updater.Working && !updater.Checking, "oyuna dönülür");
        await End(updater);

        // İnternet yok, sonra gelir
        updater = await Begin(Second);
        server.Files.TryRemove("/surum.json", out byte[]? info);
        _ = updater.CheckAsync();
        await Look(updater, "d6-internet-yok", "İnternetini denetle");
        server.Files["/surum.json"] = info!;
        await Click(updater, "YENİDEN DENE");
        await Until(() => Shown(updater).Contains(Words.Of("BÜTÜN DOSYALAR SAĞLAM")), 20f);
        Check(Shown(updater).Contains(Words.Of("BÜTÜN DOSYALAR SAĞLAM")), "internet gelince yeniden denenir");
        await Click(updater, "TAMAM");

        // İptal: sunucu susarken
        server.Hang = true;
        _ = updater.CheckAsync();
        await Look(updater, "d7-bakiliyor", Words.Of("DOSYALAR DOĞRULANIYOR"));
        Check(updater.Checking, "yanıt beklenirken pencere açık");
        await Click(updater, "VAZGEÇ");
        await Seconds(0.2f);
        Check(!updater.Checking && Shown(updater).Length == 0, "VAZGEÇ pencereyi kapatır");
        server.Hang = false;
        await End(updater);

        // Kurulu sürüm yayındakinden eski
        updater = await Begin(First, () => Spoil(folder, "Estergon.exe"));
        _ = updater.CheckAsync();
        await Look(updater, "d8-eski", Words.Of("YENİ SÜRÜM ÇIKTI"));
        await Click(updater, "GÜNCELLE");
        await Until(() => relaunched, 20f);
        Check(relaunched && Holds(folder, NewGame), "eski sürümde güncelleme yolu açılır");
        await End(updater);

        // Yayındakinden yeni
        updater = await Begin(new Version(9, 0, 0));
        _ = updater.CheckAsync();
        await Look(updater, "d9-yeni", "dosya listesi yayında yok");
        await Click(updater, "KAPAT");
        Check(!updater.Checking && !relaunched, "yayında olmayan sürümde hiçbir dosyaya dokunulmaz");
        await End(updater);
    }
}
