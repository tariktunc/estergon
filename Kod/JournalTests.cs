using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>Hata kaydının denemesi (--test=kayit). Oyuncunun kaydına dokunmaz, geçici klasörde çalışır.</summary>
public partial class Tests
{
    private async Task Journals()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"estergon-kayit-{Guid.NewGuid():N}");
        try
        {
            Cleaning();
            Check(Journal.Current is null || _args.ContainsKey("kayit"), "testte oyuncunun kaydına yazılmaz");
            await Writing(Path.Combine(folder, "yazma"));
            Limits(Path.Combine(folder, "sinir"));
            Sessions(Path.Combine(folder, "oturum"));
            await Freezing(Path.Combine(folder, "donma"));
            await Following(Path.Combine(folder, "oyun"));
            Pacing();
            await Hitching(Path.Combine(folder, "takilma"));
            await JournalRow(Path.Combine(folder, "satir"));
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    }

    private static string ReadShared(string path)
    {
        using var file = new FileStream(path, FileMode.Open, System.IO.FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return new StreamReader(file).ReadToEnd();
    }

    private static string Read(Journal journal)
    {
        journal.Flush(false);
        return ReadShared(journal.Path);
    }

    private static int Times(string text, string part) => text.Split(part).Length - 1;

    // ---------------------------------------------------------------- Gizlilik

    private void Cleaning()
    {
        string disk = "C:"; // Bir bütün yazılırsa paket denetimi bunu gerçek bir kullanıcı klasörü sanar.
        string user = System.Environment.UserName, machine = System.Environment.MachineName, home = System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile);
        string code = Net.NewCode(); // Üretilen kod kendiliğinden gizlenir.
        Privacy.Secret("Xy9-gizli_anahtar+/=");
        Privacy.Secret("kerem-pc:7777");
        Privacy.Person("Çağla Su");
        Privacy.Person("Er417");
        Privacy.Folder("D:/Oyunlarım/Özel Klasör/Estergon", "%OYUN%");
        (string From, string Lost)[] cases =
        [
            ($"{home}\\AppData\\x.txt açılamadı", user), ($"{home.Replace('\\', '/')}/AppData/x.txt", user), ($"{disk}\\Users\\Başka Biri\\Desktop\\a.txt yok", "Başka Biri"), ("/Users/ayse.k/Library/x", "ayse.k"), ("/home/veli/x", "veli"),
            ($"sahibi {user.ToUpperInvariant()}.", user), ($"\\\\{machine}\\paylasim", machine),
            ("bağlantı 192.168.1.34:7777 koptu", "192.168.1.34"), ("(10.0.0.7)", "10.0.0.7"), ("adres 88.230.14.201, kapı 7777", "88.230"), ("[fe80::1c2d:3e4f:5a6b:7c8d]:7777", "fe80"), ("2a02:4e0:1234:5678:9abc:def0:1234:5678 yanıt vermedi", "2a02"), ("eş ::1 yok", "::1"),
            ($"KOD={code} aranıyor", code), ($"kod {code.ToLowerInvariant()}", code), ("oda K7M2QX dolu", "K7M2QX"), ("kerem-pc:7777 yanıt vermedi", "kerem"),
            ("ürün 0002a1b2c3d4e5f60718293a4b5c6d7e girdi", "0002a1b2"), ("anahtar Xy9-gizli_anahtar+/= yanlış", "gizli_anahtar"), ("dağıtım 3f2504e0-4f89-11d3-9a0c-0305e82c3301", "3f2504e0"), ("jeton eyJhbGciOi.eyJzdWIiOi.SflKxwRJ", "SflKx"),
            ("Çağla Su odaya girdi, Er417 çıktı", "Çağla"), ("ad=Er417", "Er417"), ("ileti ayse.kaya+oyun@example.com", "ayse"), ("D:\\Oyunlarım\\Özel Klasör\\Estergon\\epic.cfg", "Özel Klasör"),
            ("at Net.Host() in E:\\Gizli İş\\proje\\Kod\\Net.cs:line 12", "Gizli İş"),
        ];
        foreach ((string from, string lost) in cases)
        {
            string clean = Privacy.Clean(from);
            if (clean.Contains(lost, StringComparison.OrdinalIgnoreCase)) Check(false, $"kayıtta kişisel bilgi kaldı: {clean}");
        }
        Check(cases.Length == 26, $"{cases.Length} örnekte kullanıcı adı, bilgisayar adı, IP, oda kodu, Epic kimliği, anahtar, oyuncu adı ve e-posta silinir");
        Check(Privacy.Clean("Çağla Su, Er417'yi vurdu; Çağla Su kazandı") is var people && Times(people, "oyuncu ") == 3 && !people.Contains("Er417"), $"oyuncular numarayla geçer: {people}");
        string[] kept = ["Sürüm 0.4.1 → 0.5.0 bulundu", "(res://Kod/Net.cs:12)", "Estergon.Match.Respawn(Soldier soldier) satır 330", "TALAS YURDU ALINDI, DEATHMATCH, ORTA", "23:14:05 kare 16 ms", "D3D12: device removed 0x887a0005", "PhysicsRayQueryParameters3D.Create", "nesne 4611686018427", "Godot::Node::add_child", "Version=10.0.0.0"];
        foreach (string text in kept) if (Privacy.Clean(text) != text) Check(false, $"gereksiz silindi: {text} → {Privacy.Clean(text)}");
        Check(Privacy.Clean("AMD Ryzen 9 7945HX, sürücü 31.0.101.2", hardware: true) == "AMD Ryzen 9 7945HX, sürücü 31.0.101.2", "sürüm, saat, yöntem ve donanım adları olduğu gibi kalır");
    }

    // ---------------------------------------------------------------- Hatalar ve yineleme

    private async Task Writing(string folder)
    {
        OS.RemoveLogger(_errors); // Buradaki hatalar bilerek çıkarılır.
        using var journal = new Journal(folder, Machine.Describe());
        byte[] raw = new byte[3];
        using (var file = new FileStream(journal.Path, FileMode.Open, System.IO.FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) file.ReadExactly(raw);
        string head = Read(journal);
        Check(Path.GetFileName(journal.Path) == "estergon-kayit.txt" && raw is [0xEF, 0xBB, 0xBF], "kayıt .txt dosyasıdır ve Not Defteri'nin Türkçeyi tanıdığı imzayla başlar");
        Check(new[] { "Oyun  ", Packs.Version, "Sistem  ", "İşlemci  ", "Bellek  ", "Ekran kartı  ", "Motor  " }.All(head.Contains), "başında sürüm, sistem, işlemci, bellek ve ekran kartı yazar");
        GD.Print(string.Join("\n", head.Split("\r\n").Select(l => "    " + l)));

        GD.PushError("denemede hata: kapı açılmadı");
        GD.PushWarning("denemede uyarı");
        GetNodeOrNull("/root/Ana")!.GetNode("olmayan/dugum"); // Motorun kendi hatası
        var thrower = new Thrower();
        AddChild(thrower);
        await Ticks(4);
        thrower.QueueFree();
        _ = Task.Run(() => GD.PushError("arka plandan hata"));
        await Seconds(0.2f);
        LoseTask();
        for (int i = 0; i < 5 && !Read(journal).Contains("Arka plan işinde hata"); i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            await Seconds(0.1f);
        }
        for (int i = 0; i < 250; i++) GD.PushError($"yinelenen hata, nesne {i}");
        journal.WriteRepeats();
        string text = Read(journal);
        journal.WriteRepeats();
        Check(Read(journal).Length == text.Length, "sayısı artmayan hata yeniden yazılmaz");
        Check(text.Contains("HATA    denemede hata: kapı açılmadı") && text.Contains("UYARI   denemede uyarı"), "GD.PushError ve uyarılar yazılır");
        Check(text.Contains("olmayan/dugum"), "motorun hataları yazılır");
        Check(text.Contains("bilerek atıldı") && text.Contains(nameof(Thrower.Deep)), "yakalanmayan C# hatası yığınıyla yazılır");
        Check(text.Contains("arka plandan hata"), "başka iş parçacığındaki hata yazılır");
        Check(text.Contains("Arka plan işinde hata") && text.Contains("görev düştü"), "beklenmeyen Task hatası yazılır");
        Check(Times(text, "yinelenen hata") == 4 && text.Contains("·  10. kez") && text.Contains("·  100. kez") && text.Contains("toplam 250 kez"), $"250 kez yinelenen hata 4 satırdır, sayısı yazar ({Times(text, "yinelenen hata")})");
        Check(text.Contains(nameof(Writing)) && text.Contains(") (Kod\\JournalTests.cs:") | text.Contains("(Kod/JournalTests.cs:"), "hatanın geldiği yöntem ve satır yazar, derleyenin klasörü yazmaz");
        new JournalLogger(journal)._LogError("f", "x.cpp", 7, "", "paketteki yığınsız hata", false, 0, []);
        Check(Read(journal).Split("paketteki yığınsız hata")[1].Contains($"{nameof(Estergon)}.{nameof(Tests)}."), "Godot yığın vermezse C# yığını eklenir");
        GD.Print(string.Join("\n", text[head.Length..].Split("\r\n").Take(45).Select(l => "    " + l)));

        // Ana iş parçacığının payı: satır sıraya konur, temizleme ve yazma beklenmez.
        long began = Stopwatch.GetTimestamp();
        for (int i = 0; i < 2000; i++) journal.Add("OLAY", $"hız denemesi {i} 192.168.1.2");
        double each = Stopwatch.GetElapsedTime(began).TotalMicroseconds / 2000;
        Check(each < 50, $"bir satır ana döngüyü {each:0.0} µs tutar");
        OS.AddLogger(_errors);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void LoseTask() => Task.Run(() => throw new InvalidOperationException("görev düştü")).ContinueWith(_ => { }, TaskContinuationOptions.ExecuteSynchronously).Wait();

    // ---------------------------------------------------------------- Dosya düzeni

    private void Limits(string folder)
    {
        using var journal = new Journal(folder, ["Sürüm deneme"], maxSize: 64 * 1024);
        long most = 0;
        for (int i = 0; i < 4000; i++)
        {
            journal.Add("OLAY", $"satır {i} {new string('x', 80)}");
            if (i % 100 != 0) continue;
            journal.Flush(false);
            most = Math.Max(most, new FileInfo(journal.Path).Length);
        }
        string text = Read(journal);
        Check(most is > 30_000 and <= 64 * 1024, $"dosya sınırını aşmaz (en çok {most} bayt, sınır {64 * 1024})");
        Check(text.Contains("ESTERGON HATA KAYDI") && text.Contains("eski satırlar silindi") && text.Contains("satır 3999 ") && !text.Contains("satır 1000 "), "dolunca başı ve sonu kalır, ortası silinir");
        Check(Times(text, "eski satırlar silindi") == 1, "silindi notu bir kez yazar");
        string copy = journal.Text(8000);
        Check(copy.Length <= 8000 && copy.Contains("ESTERGON HATA KAYDI") && copy.Contains("satır 3999 "), $"uzun kaydın kopyasında başı ve son bölümü vardır ({copy.Length} harf)");
        for (int i = 0; i < 20_000; i++) journal.Add("OLAY", "sel");
        Check(Read(journal) is var flood && flood.Contains("çok hızlı geldiği için atlandı") && new FileInfo(journal.Path).Length <= 64 * 1024, "satır seli belleği ve dosyayı şişirmez");
    }

    private void Sessions(string folder)
    {
        for (int i = 1; i <= 7; i++)
        {
            using var journal = new Journal(folder, ["Sürüm deneme"]);
            journal.Add("OLAY", $"oturum {i}");
            if (journal.Unclean) Check(false, "düzgün kapanan oturum için uyarı çıktı");
        }
        string[] files = [.. Directory.GetFiles(folder).Select(f => Path.GetFileName(f)!).Order()];
        Check(files.SequenceEqual(["estergon-kayit-1.txt", "estergon-kayit-2.txt", "estergon-kayit-3.txt", "estergon-kayit-4.txt", "estergon-kayit.txt"]), $"son oturum ve önceki dördü kalır: {string.Join(" ", files)}");
        Check(ReadShared(Path.Combine(folder, "estergon-kayit.txt")).Contains("oturum 7") && ReadShared(Path.Combine(folder, "estergon-kayit-4.txt")).Contains("oturum 3"), "en eskisi silinir, sıraları doğrudur");

        var crashed = new Journal(folder, ["Sürüm deneme"]);
        crashed.Add("OLAY", "çökmeden önceki son olay");
        crashed.Close(clean: false);
        using (var next = new Journal(folder, ["Sürüm deneme"]))
        {
            string text = Read(next);
            Check(next.Unclean && text.Contains("ÖNCEKİ OTURUM DÜZGÜN KAPANMADI") && text.Contains("  | ") && text.Contains("çökmeden önceki son olay"), "düzgün kapanmayan oturum sonraki kaydın başında, son satırlarıyla yazar");

            using var second = new Journal(folder, ["Sürüm deneme"]);
            second.Add("OLAY", "ikinci pencere");
            Check(second.Path != next.Path && !Read(next).Contains("ikinci pencere") && Read(second).Contains("ikinci pencere"), "ikinci pencere ayrı dosyaya yazar");
        }
        using var last = new Journal(folder, ["Sürüm deneme"]);
        Check(!last.Unclean && !Read(last).Contains("DÜZGÜN KAPANMADI"), "ondan sonraki temiz oturumda uyarı yoktur");
    }

    // ---------------------------------------------------------------- Donma

    private async Task Freezing(string folder)
    {
        string text;
        using (var journal = new Journal(folder, ["Sürüm deneme"]))
        {
            using var watch = new FreezeWatch(journal) { State = "Ekran: deneme, oyuncu (1.0, 2.0, 3.0)" };
            journal.Add("OLAY", "donmadan önceki olay");
            async Task Alive(float seconds)
            {
                for (long began = Stopwatch.GetTimestamp(); Stopwatch.GetElapsedTime(began).TotalSeconds < seconds;)
                {
                    watch.Beat("kare");
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                }
            }
            await Alive(1f);
            watch.Loading = true;
            StuckInDrill(5.8);
            watch.Loading = false;
            await Alive(1f);
            Check(watch.Freezes == 0, "yükleme ekranında uzun bekleme donma sayılmaz");
            watch.Busy();
            StuckInDrill(5.8);
            await Alive(1f);
            Check(watch.Freezes == 0, "maç kurulurken uzun bekleme donma sayılmaz");
            StuckInDrill(3.5);
            await Alive(1f);
            Check(watch.Freezes == 0, "3,5 saniyelik takılma donma sayılmaz");

            // Beşinci saniyede yazılır; ana döngü hâlâ donukken diskte olmalı.
            var early = Task.Run(async () =>
            {
                for (int i = 0; i < 100 && !ReadShared(journal.Path).Contains("Ana iş parçacığının yığını"); i++) await Task.Delay(100);
                return (ReadShared(journal.Path), Stopwatch.GetTimestamp());
            });
            StuckInDrill(8);
            long free = Stopwatch.GetTimestamp();
            (string during, long seen) = await early;
            Check(seen < free && during.Contains("  DONDU") && !during.Contains("  SÜRDÜ"), "6 saniyeden uzun donma, oyun daha donukken diske yazılır");
            await Alive(1f);
            text = Read(journal);
            Check(watch.Freezes == 1 && text.Contains("donmadan önceki olay") && text.Contains("oyuncu (1.0, 2.0, 3.0)") && text.Contains("Son adım: kare"), "donma satırında son durum, son adım ve son olaylar var");
            Check(text.Contains(nameof(StuckInDrill)), "donan ana iş parçacığının yığını yazılır");
            Check(System.Text.RegularExpressions.Regex.IsMatch(text, @"SÜRDÜ\s+Oyun [78]\.\d sn sonra sürdü"), "düzelince kaç saniye sürdüğü yazılır");
            GD.Print(string.Join("\n", text.Split("\r\n").SkipWhile(l => !l.Contains("  DONDU")).Take(40).Select(l => "    " + l)));
            journal.Add("DONDU", "Oyun 5 sn'dir yanıt vermiyor");
            journal.Close(clean: false);
        }
        using var next = new Journal(folder, ["Sürüm deneme"]);
        Check(Read(next).Contains("oyun donmuştu ve o hâlde kapatıldı"), "donukken kapatılan oyun sonraki açılışta öyle yazar");
    }

    /// <summary>Ana döngüyü bilerek bekletir; adı donma yığınında aranır.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void StuckInDrill(double seconds)
    {
        long began = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(began).TotalSeconds < seconds) Thread.SpinWait(200);
    }

    // ---------------------------------------------------------------- Oyunun içinde

    /// <summary>Menü, oda ve maç geçişleri kayda düşer; kayıtta oyuncu adı, adres ve kod yoktur.</summary>
    private async Task Following(string folder)
    {
        if (Journal.Current is not null) return; // --kayit ile oyunun kendisi yazıyor.
        GameSettings.PlayerName = "Gülşen K";
        var journal = new Journal(folder, Machine.Describe());
        JournalPulse pulse = JournalPulse.Create(journal, _main);
        _main.AddChild(pulse);
        _main.ShowMenu();
        await Seconds(0.2f);
        Check(await _main.Net.HostAsync(false, new MatchSettings { TeamSize = 1 }) is null, "oda kuruldu");
        string address = _main.Net.RoomCode;
        _main.ShowRoom();
        await Seconds(0.3f);
        _main.Net.Begin();
        await Until(() => !_main.Match!.Frozen, 5f);
        await Seconds(1f);
        _main.Match!.ApplyDamage(_main.Match.LocalSoldier!, _main.Match.Soldiers[1], 999f, false);
        await _main.Net.LeaveAsync();
        _main.ShowMenu();
        _main.Menu.ShowJoin(Words.Problem("Bu adreste açık bir oda bulunamadı."));
        GD.Print($"{GameSettings.PlayerName} {address} adresinden çıktı");
        await Seconds(0.3f);
        _main.RemoveChild(pulse);
        pulse.QueueFree();
        string text = ReadShared(journal.Path);
        string[] steps = ["Ekran: ana menü", "Oda kuruldu (aynı ağ)", "Ekran: oda", "Odada 1 oyuncu", "Maç kuruldu: ", "1 oyuncu + 1 bot", "Ekran: oyun", "Maç yarıda bırakıldı", "Odadan çıkıldı", "Ekran: odaya katıl", "Ekrandaki ileti: Bu adreste açık bir oda bulunamadı.", "FPS, en uzun kare", "Görüntü ", Journal.Ending];
        foreach (string step in steps) if (!text.Contains(step)) Check(false, $"kayıtta yok: {step}");
        Check(steps.All(text.Contains), $"{steps.Length} adım kayıtta: menü, oda, maç, ileti, hız özeti, ayarlar, kapanış");
        Check(text.Contains("oyuncu ") && !text.Contains("Gülşen") && !text.Contains(address) && !text.Contains(System.Environment.UserName, StringComparison.OrdinalIgnoreCase), "kayıtta oyuncu adı, oda adresi ve kullanıcı adı yok");
        Check(Journal.Current is null && JournalPulse.Current is null, "oyun kapanınca kayıt da kapanır");
        GD.Print(string.Join("\n", text.Split("\r\n").Take(60).Select(l => "    " + l)));
    }

    // ---------------------------------------------------------------- Takılma ve maç özeti

    /// <summary>Özetin hesabı, bilinen kare süreleriyle; ölçmenin kareye maliyeti.</summary>
    private void Pacing()
    {
        var lines = new System.Collections.Generic.List<string>();
        var meter = new FrameMeter((kind, text) => lines.Add($"{kind} {text}"));
        meter.MatchBegan();
        for (int i = 0; i < 980; i++) meter.FrameEnded(0.010, true, () => "");
        for (int i = 0; i < 20; i++) meter.FrameEnded(i % 2 == 0 ? 0.040 : 0.240, true, () => "yer");
        for (int i = 0; i < 50; i++) meter.FrameEnded(0.9, false, () => "");
        meter.MatchEnded("HARİTA");
        meter.MatchEnded("HARİTA");
        // Ortalama 1000 / 12,6 sn; en uzun 10 kare 240 ms'dir.
        Check(lines.Count(l => l.StartsWith("TAKILMA")) == 1 && lines.Count(l => l.StartsWith("ÖZET")) == 1, $"ardı ardına takılmalar tek satır, maç tek özet ({lines.Count} satır)");
        Check(lines[^1].Contains("ortalama 79 FPS, en kötü %1 4 FPS (240 ms), 50 ms üstü 10 kare") && lines[^1].Contains("en uzun kare 240 ms") && lines[^1].Contains("1000 kare"), $"özet doğru hesaplanır, sayılmayan kareler girmez: {lines[^1]}");
        // Penceresiz denemede çizim ve paket olmaz; işaretleri elle verilir.
        foreach ((string part, Action mark) in new (string, Action)[] { ("çizim", meter.DrawBegan), ("bekleme", meter.DrawEnded), ("ağ", meter.Packet) })
        {
            lines.Clear();
            meter.MatchBegan();
            meter.FrameEnded(0.01, true, () => "");
            meter.PhysicsStep();
            mark();
            StuckInDrill(0.06);
            meter.FrameEnded(0.06, true, () => "yer");
            Check(lines.Count == 1 && lines[0].Contains($"en çok {part}:"), $"{part} payı ayrılır");
        }
        meter.MatchBegan();
        const int rounds = 20_000;
        long began = Stopwatch.GetTimestamp(), before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < rounds; i++)
        {
            meter.PhysicsStep();
            meter.Packet();
            meter.FrameEnded(0.016, true, () => "");
            meter.CodeEnded();
            meter.DrawBegan();
            meter.DrawEnded();
        }
        double each = Stopwatch.GetElapsedTime(began).TotalMicroseconds / rounds;
        long bytes = (GC.GetAllocatedBytesForCurrentThread() - before) / rounds;
        Check(each < 50 && bytes < 100, $"ölçmek kareyi {each:0.0} µs tutar, kare başına {bytes} bayt çöp bırakır");
    }

    /// <summary>Satırdaki düğüm sayısı; "sonda" istenirse özetin son sayaçlarından.</summary>
    private static int Counted(string line, string what)
    {
        if (what.StartsWith("sonda")) line = line.Split("sonda ")[^1];
        return int.Parse(line.Split(", düğüm ")[1].Split(',')[0]);
    }

    /// <summary>Gerçek maçta bilerek takılınca nedeni doğru yazılır, satır yağmaz, maç bırakılınca özet çıkar.</summary>
    private async Task Hitching(string folder)
    {
        if (Journal.Current is not null) return;
        var journal = new Journal(folder, ["Sürüm deneme"]);
        JournalPulse pulse = JournalPulse.Create(journal, _main);
        _main.AddChild(pulse);
        var stall = new Staller();
        AddChild(stall);
        _main.StartMatch(new MatchSettings { TeamSize = 2 });
        await Seconds(1.5f);
        stall.Frame = 0.12;
        await Seconds(0.5f);
        stall.Frame = 0.09;
        await Seconds(0.5f);
        string early = Read(journal);
        await Seconds(5f);
        stall.Step = 0.15;
        await Seconds(0.5f);
        GetTree().Paused = true;
        stall.Frame = 0.4;
        await Seconds(0.6f);
        GetTree().Paused = false;
        await Seconds(0.2f);
        _main.ShowMenu();
        await Seconds(0.3f);
        _main.RemoveChild(pulse);
        pulse.QueueFree();
        stall.QueueFree();
        string text = ReadShared(journal.Path);
        string[] lines = [.. text.Split("\r\n").Where(l => l.Contains("  TAKILMA") || l.Contains("  ÖZET") || l.Contains("  DURUM"))];
        GD.Print(string.Join("\n", lines.Select(l => "    " + l)));
        string[] slow = [.. lines.Where(l => l.Contains("  TAKILMA"))];
        Check(Times(early, "  TAKILMA") == 1, $"5 saniyede tek takılma satırı ({Times(early, "  TAKILMA")})");
        Check(slow.Any(l => l.Contains("en çok kod")) && slow.Any(l => l.Contains("en çok fizik")), "takılmanın payı doğru: düğüm kodu ve fizik adımı ayrılır");
        Check(slow.Any(l => l.Contains("takılma daha")), "yazılmayan takılmalar sonraki satırda sayılır");
        string[] parts = ["FPS (maç ortalaması", "çöp ", "derlenen pipeline ", _main.Map.Plan.Name, "1 oyuncu + 3 bot", "tek başına", "nesne ", "düğüm ", "kaynak "];
        Check(slow.All(l => parts.All(l.Contains)), "satırda FPS, çöp, pipeline, harita, oyuncular ve nesne sayaçları var");
        string end = lines.FirstOrDefault(l => l.Contains("  ÖZET")) ?? "";
        Check(Times(text, "  ÖZET") == 1 && end.Contains("en kötü %1") && end.Contains("50 ms üstü") && end.Contains("başta nesne ") && end.Contains("sonda nesne ") && !end.Contains("en uzun kare 4") && Counted(end, "sonda düğüm") > Counted(text.Split("  DURUM")[^1], "düğüm") + 100, "maç bırakılınca tek özet yazılır, duraklatılmış oyun sayılmaz");
        Check(lines.Any(l => l.Contains("  DURUM") && l.Contains("nesne ") && l.Contains("derlenen pipeline ")), "hız özetinde de sayaçlar var");
    }

    /// <summary>Ayarlardaki satır: iki dilde ve iki ekranda sığar; üç satır daha eklenirse de sığar.</summary>
    private async Task JournalRow(string folder)
    {
        using var journal = new Journal(folder, ["Sürüm deneme"]);
        Journal.Current = journal;
        // Penceresiz denemede ekran karedir (1600×1600); oyundaki en alçak ekran 1600×900'dür.
        Window window = GetTree().Root;
        Window.ContentScaleAspectEnum before = window.ContentScaleAspect;
        window.ContentScaleAspect = Window.ContentScaleAspectEnum.Keep;
        const float row = 70f; // Bir ayar satırı ve aralığı
        void Fits(Menu menu, string name)
        {
            Inside(menu, name);
            Rect2 screen = menu.GetViewportRect();
            float tallest = 0f;
            foreach (PanelContainer panel in menu.FindChildren("*", "PanelContainer", true, false).Cast<PanelContainer>().Where(p => p.IsVisibleInTree() && !p.IsQueuedForDeletion()))
            {
                tallest = Mathf.Max(tallest, panel.Size.Y);
                if (!screen.Encloses(panel.GetGlobalRect())) Check(false, $"{name}: panel ekrandan taşıyor {panel.GetGlobalRect()}");
            }
            Check(screen.Size.Y == 900f && tallest + 2 * row < 900f - 2 * 74f, $"{name}: en uzun panel {tallest:0} birim, 900 birimlik ekrana üç yeni satırla da sığar");
        }
        await InBoth(async () =>
        {
            Menu menu = _main.Menu;
            menu.ShowMain();
            menu.ButtonNamed(Words.Of("AYARLAR"))!.EmitSignal(BaseButton.SignalName.Pressed);
            await Seconds(0.2f);
            Check(menu.Texts.Contains(Words.Of("HATA KAYDI")) && menu.ButtonNamed(Words.Of("GÖSTER")) is not null && menu.ButtonNamed(Words.Of("KOPYALA")) is not null, "ayarlarda hata kaydı satırı var");
            Check(menu.ButtonNamed(Words.Of("GÖSTER")) is { Disabled: false }, "kayıt varken düğmeler basılabilir");
            Fits(menu, "kayit-ayarlar");
            menu.ShowPause(false);
            await Seconds(0.2f);
            Check(menu.Texts.Contains(Words.Of("HATA KAYDI")), "duraklatma menüsünde de var");
            Fits(menu, "kayit-durakla");
        });
        GameSettings.Language = Language.Turkish;
        window.ContentScaleAspect = before;
    }
}

/// <summary>Deneme: ana döngüyü bir kez, karede ya da fizik adımında bekletir (sn).</summary>
public partial class Staller : Node
{
    public double Frame, Step;

    public override void _Ready() => ProcessMode = ProcessModeEnum.Always;
    public override void _Process(double delta) => Hold(ref Frame);
    public override void _PhysicsProcess(double delta) => Hold(ref Step);

    private static void Hold(ref double seconds)
    {
        long began = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(began).TotalSeconds < seconds) Thread.SpinWait(200);
        seconds = 0;
    }
}

/// <summary>Deneme: kare adımında yakalanmayan bir hata atar.</summary>
public partial class Thrower : Node
{
    private bool _done;

    public override void _Process(double delta)
    {
        if (_done) return;
        _done = true;
        Deep();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    [DoesNotReturn]
    public static void Deep() => throw new InvalidOperationException("bilerek atıldı");
}
