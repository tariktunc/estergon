using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Estergon;

/// <summary>Oyuncuya gösterilecek güncelleme sorunu; iletisi Words.Problem'den gelir.</summary>
public sealed class UpdateException(string message, bool folder = false) : Exception(message)
{
    /// <summary>Oyun klasörüne yazılamıyor: tek çare indirme sayfası.</summary>
    public bool Folder { get; } = folder;
}

/// <summary>
/// Güncellemenin diskteki işi. Dosyalar önce oyun klasöründeki guncelleme/ altına iner ve denetlenir; hepsi hazır olunca
/// ad değiştirilerek yerlerine geçer, eskileri guncelleme/eski altında durur. Windows çalışan programın dosyasını sildirmez
/// ama adını değiştirtir; bu yüzden ayrı bir kurulum programı ya da yönetici izni gerekmez.
/// </summary>
public sealed class UpdateStore(string root, bool bundle = false)
{
    public const string Folder = "guncelleme";
    private const int Tries = 5;

    /// <summary>Yerine konacakların listesi. Dosya durdukça iş bitmemiştir: elektrik kesilse bile sonraki açılışta sürer.</summary>
    private sealed record Plan(string Version, string Backup, string[] Files, string[] Removed);

    private readonly string _work = Path.Combine(root, bundle ? ".estergon-" + Folder : Folder);
    private long[] _got = [];

    public string Root => root;

    /// <summary>macOS: oyun tek tek dosya değil, bütün bir uygulama paketidir (.app); indirme de doğrulama da buna göre yapılır.</summary>
    public bool Bundle => bundle;

    /// <summary>İnen bayt; önceki denemeden kalan da sayılır.</summary>
    public long Got => _got.Sum();
    /// <summary>İnecek toplam bayt.</summary>
    public long Total { get; private set; }

    private string PlanFile => Path.Combine(_work, "hazir.json");
    private string DoneFile => Path.Combine(_work, "uygulandi.txt");
    private string Target(string path) => Path.Combine(root, path);
    private string Fresh(string path) => Path.Combine(_work, "yeni", path);
    private string Old(Plan plan, string path) => Path.Combine(_work, "eski", plan.Backup, path);

    /// <summary>Çalışan oyunun klasörü. macOS'ta uygulama paketinin (.app) durduğu yer.</summary>
    public static UpdateStore OfGame()
    {
        string folder = Path.GetDirectoryName(Path.GetFullPath(Godot.OS.GetExecutablePath()))!;
        int app = folder.IndexOf(".app/", StringComparison.Ordinal);
        return app < 0 ? new UpdateStore(folder, Godot.OS.HasFeature("macos")) : new UpdateStore(Path.GetDirectoryName(folder[..(app + 4)])!, true) { _bundle = Path.GetFileName(folder[..(app + 4)]) };
    }

    private string _bundle = "";

    // ---------------------------------------------------------------- İndirme

    /// <summary>Değişen dosyaları indirip denetler, sonra yerine konacaklar listesini yazar. Sorun çıkarsa UpdateException atar; oyunun dosyalarına dokunulmamıştır.</summary>
    public async Task PrepareAsync(Release release, ReleaseSource source, CancellationToken stop)
    {
        Total = 0;
        _got = [];
        // macOS, indirildiği yerde açılan uygulamayı salt okunur geçici bir klasörden çalıştırır (AppTranslocation).
        if (bundle && root.Replace('\\', '/').Contains("/AppTranslocation")) throw Unwritable();
        try
        {
            Directory.CreateDirectory(Path.Combine(_work, "inen"));
            File.WriteAllText(Path.Combine(_work, "deneme"), "");
            File.Delete(Path.Combine(_work, "deneme"));
        }
        catch (Exception e) when (e is UnauthorizedAccessException or IOException)
        {
            throw Unwritable();
        }
        try
        {
            File.Delete(PlanFile);
            ReleaseFile[] changed = [.. release.Files.Where(f => bundle || !Same(Target(f.Path), f))];
            ReleaseFile[] wanted = [.. changed.Where(f => !Same(Fresh(f.Path), f))];
            _got = new long[wanted.Length];
            Total = wanted.Sum(f => f.Download);
            await Parallel.ForEachAsync(wanted.Index(), new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = stop },
                async (item, token) => await GetAsync(item.Item, item.Index, source, token));

            string[] files = bundle ? [await UnpackBundleAsync(changed[0], stop)] : [.. changed.Select(f => f.Path)];
            var plan = new Plan(release.Version.ToString(), Guid.NewGuid().ToString("N")[..8], files, [.. release.Removed.Where(p => File.Exists(Target(p)))]);
            string draft = PlanFile + ".taslak";
            await using (FileStream to = File.Create(draft))
            {
                await JsonSerializer.SerializeAsync(to, plan, cancellationToken: stop);
                to.Flush(true);
            }
            File.Move(draft, PlanFile, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Godot.GD.Print($"Güncelleme diske yazılamadı: {e.Message}");
            throw new UpdateException(Words.Problem("Güncelleme dosyaları yazılamadı. Diskte yeterli yer olduğunu denetle."));
        }
    }

    private UpdateException Unwritable() => new(bundle
        ? Words.Problem("Oyun klasörüne yazılamıyor. Oyunu Uygulamalar klasörüne taşı ya da yeni sürümü indirme sayfasından al.")
        : Words.Problem("Oyun klasörüne yazılamıyor. Yeni sürümü indirme sayfasından al ya da oyunu Belgeler gibi bir klasöre taşı."), folder: true);

    private static bool Same(string path, ReleaseFile file)
    {
        if (!File.Exists(path) || new FileInfo(path).Length != file.Size) return false;
        try
        {
            using var from = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 20);
            return Convert.ToHexStringLower(SHA256.HashData(from)) == file.Sha;
        }
        catch (IOException) { return false; } // Diskte okunamayan dosya bozuk sayılır, yenisi iner.
    }

    /// <summary>İnerken kullanılan ad. Yolu da içerir: aynı içerikli iki dosya birlikte inerken birbirinin dosyasını kilitlemesin.</summary>
    private static string Draft(ReleaseFile file) => Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes($"{file.Sha} {file.Path}")));

    private async Task GetAsync(ReleaseFile file, int index, ReleaseSource source, CancellationToken stop)
    {
        string part = Path.Combine(_work, "inen", Draft(file) + (file.Gzip ? ".gz" : ".parca"));
        for (int broken = 0, idle = 0; ;)
        {
            long before = File.Exists(part) ? new FileInfo(part).Length : 0;
            try
            {
                await source.DownloadAsync(file, part, got => _got[index] = got, stop);
                if (await UnpackAsync(file, part, stop)) return;
                Godot.GD.Print($"Güncelleme: {file.Path} bozuk indi, atıldı ({broken + 1}. deneme)");
                if (++broken == 3) throw new UpdateException(Words.Problem("İndirilen dosya bozuk çıktı, kullanılmadı. Biraz sonra yeniden dene."));
            }
            catch (HttpRequestException e)
            {
                Godot.GD.Print($"Güncelleme: {file.Path} inerken kesildi: {e.Message}");
                bool moved = File.Exists(part) && new FileInfo(part).Length > before;
                idle = moved ? 0 : idle + 1;
                if (idle == Tries) throw new UpdateException(Words.Problem("Güncelleme indirilemedi. İnternetini denetle; inen bölüm kaybolmaz, kaldığı yerden sürer."));
                await Task.Delay(TimeSpan.FromSeconds(Math.Min(8, 1 << idle)), stop);
            }
        }
    }

    /// <summary>İnen dosyayı açar. Boyutu ve sha256'sı tutuyorsa guncelleme/yeni altına koyar, tutmuyorsa inen bölümü siler ve false döner.</summary>
    private async Task<bool> UnpackAsync(ReleaseFile file, string part, CancellationToken stop)
    {
        string draft = Path.Combine(_work, "inen", Draft(file) + ".acik");
        bool good = false;
        await using (FileStream to = File.Create(draft))
        await using (Stream raw = File.OpenRead(part), from = file.Gzip ? new GZipStream(raw, CompressionMode.Decompress) : raw)
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[1 << 20];
            long size = 0;
            try
            {
                for (int read; size <= file.Size && (read = await from.ReadAsync(buffer, stop)) > 0; size += read)
                {
                    hash.AppendData(buffer, 0, read);
                    await to.WriteAsync(buffer.AsMemory(0, read), stop);
                }
                good = size == file.Size && Convert.ToHexStringLower(hash.GetHashAndReset()) == file.Sha;
            }
            catch (InvalidDataException) { } // Bozuk gzip
            if (good) to.Flush(true);
        }
        File.Delete(part);
        if (!good) File.Delete(draft);
        else
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Fresh(file.Path))!);
            File.Move(draft, Fresh(file.Path), true);
        }
        return good;
    }

    /// <summary>macOS: zip'i açar, içindeki uygulama paketini çalışanın adıyla hazırlar. ditto, izinleri ve bağları korur.</summary>
    private async Task<string> UnpackBundleAsync(ReleaseFile zip, CancellationToken stop)
    {
        string open = Path.Combine(_work, "acilan"), ready = Fresh(_bundle);
        if (Directory.Exists(open)) Directory.Delete(open, true);
        if (Directory.Exists(ready)) Directory.Delete(ready, true);
        int code = await Task.Run(() => Godot.OS.Execute("/usr/bin/ditto", ["-x", "-k", Fresh(zip.Path), open]), stop);
        string? app = code == 0 ? Directory.GetDirectories(open, "*.app", SearchOption.AllDirectories).MinBy(d => d.Length) : null;
        if (app is null) throw new UpdateException(Words.Problem("İndirilen dosya bozuk çıktı, kullanılmadı. Biraz sonra yeniden dene."));
        Directory.Move(app, ready);
        return _bundle;
    }

    // ---------------------------------------------------------------- Yerine koyma

    /// <summary>İnmiş ve denetlenmiş ama henüz yerine konmamış (ya da yarıda kalmış) güncelleme var mı?</summary>
    public bool Pending => File.Exists(PlanFile);

    /// <summary>Oyun az önce güncellenip kendini yeniden mi açtı? Eski dosyalar, yeni sürüm yüklenince silinene kadar durur.</summary>
    public bool JustApplied => Directory.Exists(Path.Combine(_work, "eski"));

    /// <summary>Bu sürüm az önce yerine kondu ama oyun hâlâ eskisini gösteriyorsa paket yanlış hazırlanmıştır; aynı şeyi sonsuza dek kurmayalım.</summary>
    public bool AlreadyApplied(Version version) => File.Exists(DoneFile) && File.ReadAllText(DoneFile) == version.ToString();

    /// <summary>
    /// Hazır dosyaları yerlerine koyar: ya hepsi ya hiçbiri. Her adım tek bir ad değiştirmedir; biri olmazsa öncekiler geri alınır.
    /// Yarıda kesilmişse kaldığı yerden sürdürür: yeni/ altında duran dosya henüz konmamış demektir.
    /// </summary>
    public void Apply()
    {
        Plan plan;
        try { plan = JsonSerializer.Deserialize<Plan>(File.ReadAllText(PlanFile))!; }
        catch (JsonException) { DropPlan(); return; }
        try
        {
            foreach (string path in plan.Files.OrderBy(p => p.EndsWith(".exe"))) // Program en son.
            {
                if (!Exists(Fresh(path))) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(Target(path))!);
                Directory.CreateDirectory(Path.GetDirectoryName(Old(plan, path))!);
                // Replace arada dosyasız an bırakmaz: elektrik kesilse bile ya eskisi ya yenisi yerindedir.
                if (File.Exists(Target(path))) Insist(() => File.Replace(Fresh(path), Target(path), Old(plan, path), true));
                else
                {
                    if (Directory.Exists(Target(path))) Move(Target(path), Old(plan, path));
                    Insist(() => Move(Fresh(path), Target(path)));
                }
            }
            foreach (string path in plan.Removed.Where(p => File.Exists(Target(p))))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Old(plan, path))!);
                Insist(() => Move(Target(path), Old(plan, path)));
            }
            File.WriteAllText(DoneFile, plan.Version);
            File.Delete(PlanFile);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Godot.GD.Print($"Güncelleme yerine konamadı, geri alınıyor: {e.Message}");
            Undo(plan);
            // macOS "Uygulama Yönetimi" koruması uygulamanın değiştirilmesini engelleyebilir; oyuncu elle indirir.
            if (bundle) throw new UpdateException(Words.Problem("macOS oyunun değiştirilmesine izin vermedi, eski sürüm korundu. Yeni sürümü indirme sayfasından al."), folder: true);
            throw new UpdateException(Words.Problem("Güncelleme yerine konamadı, eski sürüm korundu. Bir virüs programı dosyaları tutuyor olabilir."));
        }
    }

    /// <summary>Virüs programı yeni inen dosyayı birkaç an tutabilir; hemen vazgeçilmez.</summary>
    private static void Insist(Action step)
    {
        for (int i = 0; ; i++)
            try { step(); return; }
            catch (Exception e) when (i < 10 && e is IOException or UnauthorizedAccessException) { Thread.Sleep(200); }
    }

    /// <summary>Eski dosyaları geri koyar. Yenileri yeni/ altına döner; sonraki denemede yeniden inmez.</summary>
    private void Undo(Plan plan)
    {
        foreach (string path in plan.Files.Concat(plan.Removed))
            try
            {
                if (Exists(Target(path)) && !Exists(Fresh(path)) && plan.Files.Contains(path)) Move(Target(path), Fresh(path));
                if (Exists(Old(plan, path)) && !Exists(Target(path))) Move(Old(plan, path), Target(path));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Godot.GD.PushError($"{path} geri konamadı: {e.Message}"); }
    }

    public void DropPlan() => File.Delete(PlanFile);

    /// <summary>
    /// Yeni sürüm açılıp çalışınca eski dosyaları siler; keep verilirse inmekte olanlar kalır.
    /// Silinemeyen (ör. eski program daha kapanmadı) sonraki açılışa kalır.
    /// </summary>
    public void Clean(bool keep)
    {
        if (!bundle && !Pending) OldNames.Sweep(root);
        if (Pending || !Directory.Exists(_work)) return;
        string gone = keep ? Path.Combine(_work, "eski") : _work;
        try { if (Directory.Exists(gone)) Directory.Delete(gone, true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Godot.GD.Print($"Eski dosyalar şimdilik duruyor: {e.Message}"); }
    }

    private static bool Exists(string path) => File.Exists(path) || Directory.Exists(path);

    private static void Move(string from, string to)
    {
        if (File.Exists(from)) File.Move(from, to);
        else Directory.Move(from, to);
    }
}
