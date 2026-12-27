using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>Oyunun dosyalarını sürümün listesiyle karşılaştırır: boyut ve SHA-256. Hiçbir dosyayı değiştirmez.</summary>
public sealed class FileCheck(string root, ReleaseFile[] files)
{
    private long _done;

    /// <summary>Bakılan ve bakılacak bayt.</summary>
    public long Done => Interlocked.Read(ref _done);
    public long Total { get; } = Math.Max(1, files.Sum(f => f.Size));

    /// <summary>Eksik ya da bozuk dosyalar. Tek iş parçacığıyla sırayla okur ki bilgisayar kasılmasın.</summary>
    public ReleaseFile[] Run(CancellationToken stop)
    {
        var bad = new List<ReleaseFile>();
        var buffer = new byte[1 << 20];
        foreach (ReleaseFile file in files)
        {
            long before = Done;
            if (!Good(file, buffer, stop)) bad.Add(file);
            Interlocked.Exchange(ref _done, before + file.Size); // Eksik dosyada da çubuk ilerler.
        }
        return [.. bad];
    }

    private bool Good(ReleaseFile file, byte[] buffer, CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        string path = Path.Combine(root, file.Path);
        try
        {
            if (!File.Exists(path) || new FileInfo(path).Length != file.Size) return false;
            // Oyun bu dosyaları açık tutuyor olabilir; paylaşarak okunur.
            using var from = new FileStream(path, FileMode.Open, System.IO.FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1, FileOptions.SequentialScan);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            for (int read; (read = from.Read(buffer)) > 0; Interlocked.Add(ref _done, read))
            {
                stop.ThrowIfCancellationRequested();
                hash.AppendData(buffer, 0, read);
            }
            return Convert.ToHexStringLower(hash.GetHashAndReset()) == file.Sha;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; } // Okunamayan dosya da bozuktur.
    }
}

/// <summary>
/// Ayarlardaki DOSYALARI DOĞRULA: kurulu sürümün yayındaki listesiyle klasörü karşılaştırır, bozulanları güncellemenin yolundan
/// indirip yerine koyar, oyun yeniden açılınca bir kez daha doğrular. Hepsi inip denetlenmeden oyunun dosyalarına dokunulmaz.
/// Eski sürümlerden kalanlar en son, bütün dosyalar sağlamken silinir (FolderSweep). Sonuçlar GD.Print ile hata kaydına da geçer.
/// </summary>
public partial class Updater
{
    private const double CheckPatience = 15;
    private const string CheckedKey = "--dogrula=";

    private bool _repairing, _recheck;
    /// <summary>Yeniden açılınca doğrulama sürecekse o ana dek onarılan dosya sayısı.</summary>
    private int? _repaired;
    private Task _cleaning = Task.CompletedTask;
    private Control? _pressed;
    private FileCheck? _check;
    private CancellationTokenSource? _cancel;

    /// <summary>Doğrulama penceresi açık mı? Bu sırada güncelleme penceresi araya girmez.</summary>
    public bool Checking { get; private set; }

    /// <summary>Düğmenin tek çağrısı. Godot'tan açılan oyunda güncelleyici yoktur; klasöre bakılmaz, yalnız ileti çıkar.</summary>
    public static void CheckFiles(Main main)
    {
        if (main.GetNodeOrNull<Updater>("Guncelleme") is { } updater) _ = updater.CheckAsync();
        else if (main.Map is not null) main.Menu.ShowMain(Words.Problem("Dosya doğrulama yalnız indirilen oyunda çalışır."));
    }

    /// <summary>Oyun, onarımdan sonra kendini --dogrula=onarılan ile yeniden açtıysa menü gelince doğrulama kaldığı yerden sürer.</summary>
    public void Recheck(string[] args)
    {
        if (args.FirstOrDefault(a => a.StartsWith(CheckedKey)) is not { } given || !int.TryParse(given[CheckedKey.Length..], out int repaired)) return;
        (_recheck, _repaired) = (true, Math.Clamp(repaired, 0, 9999));
    }

    /// <summary>Yeniden açılışın komut satırı: oyununki aynen kalır, sürecek doğrulama eklenir, öncekinden kalan atılır.</summary>
    public string[] RestartArgs(string[] args)
    {
        string[] kept = [.. args.Where(a => !a.StartsWith(CheckedKey))];
        if (_repaired is not { } repaired) return kept;
        return [.. kept, .. kept.Contains("--") || kept.Contains("++") ? Array.Empty<string>() : ["--"], CheckedKey + repaired];
    }

    public async Task CheckAsync()
    {
        if (_working || Checking || Asking) return;
        Checking = true;
        _pressed = GetViewport().GuiGetFocusOwner();
        int repaired = _repaired ?? 0;
        (_recheck, _repaired) = (false, null);
        _corner?.QueueFree();
        _corner = null;
        using var cancel = _cancel = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
        try
        {
            CheckScreen();
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel.Token);
            limit.CancelAfter(TimeSpan.FromSeconds(CheckPatience));
            Release? found;
            try { found = await FetchAsync(limit.Token); }
            catch (Exception e) when (!cancel.IsCancellationRequested)
            {
                GD.Print($"Dosya listesi alınamadı: {e.GetType().Name}: {e.Message}");
                CheckProblem(Words.Problem("Dosya listesi alınamadı. İnternetini denetle, sonra yeniden dene."));
                return;
            }
            if (found is not null && found.Version > _version) CheckOld(found);
            else if (found is null || found.Version < _version) CheckProblem(Words.Problem("Bu sürümün dosya listesi yayında yok, dosyalar doğrulanamadı."), again: false);
            else
            {
                _check = new FileCheck(_store.Root, found.Files);
                FileCheck check = _check;
                ReleaseFile[] bad = await Task.Run(() => OS.HasFeature("macos") ? CheckBundle(found.Files) : check.Run(cancel.Token), cancel.Token);
                if (bad.Length > 0)
                {
                    GD.Print($"Dosya doğrulama: {found.Files.Length} dosya denetlendi, {bad.Length} bozuk ya da eksik: {string.Join(", ", bad.Take(20).Select(f => f.Path))}");
                    CheckBad(found, bad);
                    return;
                }
                await _cleaning;
                await Task.Run(() => _store.Clean(keep: false)); // Güncellemenin kendi artıkları sayıya girmesin.
                (string[] gone, string[] left) = OS.HasFeature("macos") ? ([], []) : await Task.Run(() => new FolderSweep(_store.Root, found, FolderSweep.Active()).Run(cancel.Token), cancel.Token);
                GD.Print($"Dosya doğrulama: {found.Files.Length} dosya denetlendi, {repaired} onarıldı, {gone.Length} eski dosya silindi, {left.Length} silinemedi");
                CheckGood(found.Files.Length, repaired, gone.Length, left.Length);
            }
        }
        catch (OperationCanceledException) { if (!_stop.IsCancellationRequested) CheckClose(); }
        catch (Exception e)
        {
            GD.Print($"Dosya doğrulama yarıda kaldı: {e}");
            CheckProblem(Words.Problem("Dosyalara bakılırken sorun çıktı. Oyunu kapatıp aç, sonra yeniden dene."));
        }
        finally { (_cancel, _check) = (null, null); }
    }

    /// <summary>macOS'ta liste tek zip'ten oluşur; paketin içini kendi imzası korur. Bozuksa zip bütün olarak yeniden iner.</summary>
    private static ReleaseFile[] CheckBundle(ReleaseFile[] zip)
    {
        string program = OS.GetExecutablePath();
        int app = program.IndexOf(".app/", StringComparison.Ordinal);
        return app >= 0 && OS.Execute("/usr/bin/codesign", ["--verify", "--deep", "--strict", program[..(app + 4)]]) == 0 ? [] : zip;
    }

    private void CheckClose()
    {
        Checking = false;
        _next = 0; // Bu sırada yeni sürüm çıktıysa hemen görülsün.
        Close();
        if (IsInstanceValid(_pressed) && _pressed!.IsVisibleInTree()) _pressed.GrabFocus();
    }

    /// <summary>Bozuk dosyalar güncellemenin yolundan iner; oyun yeniden açılırken yerlerine konur.</summary>
    private async void Repair(Release release, int count)
    {
        if (_working) return;
        bool postponed = _postponed;
        Checking = false;
        (_repairing, _repaired) = (true, count);
        try
        {
            if (!await UpdateAsync(release)) (_repaired, _postponed) = (null, postponed); // Olmadı; sonraki sürüm yine sorulsun.
        }
        finally { _repairing = false; }
    }

    // ---------------------------------------------------------------- Ekranlar

    private VBoxContainer CheckWindow(string title)
    {
        VBoxContainer column = Window(0.6f, null);
        column.AddChild(Ui.Text(title, 46, Palette.Accent));
        return column;
    }

    private static Label Paragraph(string text, int size = 23, Color? color = null)
    {
        Label label = Ui.Text(text, size, color);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return label;
    }

    private void CheckScreen()
    {
        VBoxContainer column = CheckWindow(Words.Of("DOSYALAR DOĞRULANIYOR"));
        HBoxContainer line = Ui.Row(12);
        _status = Paragraph(Words.Of("Dosyalar denetleniyor…"), 22);
        _status.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        line.AddChild(_status);
        line.AddChild(_percent = Ui.Text("%0", 30, null, HorizontalAlignment.Right));
        column.AddChild(line);
        _bar = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(0f, 8f), Step = 0.01 };
        _bar.AddThemeStyleboxOverride("background", Ui.Box(new Color(1f, 1f, 1f, 0.15f), 0));
        _bar.AddThemeStyleboxOverride("fill", Ui.Box(Palette.Accent, 0));
        column.AddChild(_bar);
        column.AddChild(Ui.Gap(10f));
        Buttons(column, (Words.Of("VAZGEÇ"), () => _cancel?.Cancel()));
    }

    private void ShowCheck()
    {
        if (_check is not { } check || _bar is null || !IsInstanceValid(_bar)) return;
        double share = 100.0 * check.Done / check.Total;
        _bar.Value = share;
        _percent!.Text = $"%{Math.Floor(share):0}";
    }

    private void CheckGood(int count, int repaired, int gone, int left)
    {
        VBoxContainer column = CheckWindow(Words.Of("BÜTÜN DOSYALAR SAĞLAM"));
        column.AddChild(Paragraph(Words.Of("{0} dosya denetlendi, {1} onarıldı, {2} eski dosya silindi.", count, repaired, gone)));
        if (left > 0) column.AddChild(Paragraph(Words.Of("{0} eski dosya silinemedi. Oyunu kapatıp aç, sonra yeniden dene.", left), 21, Palette.Muted));
        column.AddChild(Ui.Gap(10f));
        Buttons(column, (Words.Of("TAMAM"), CheckClose));
    }

    private void CheckBad(Release release, ReleaseFile[] bad)
    {
        VBoxContainer column = CheckWindow(Words.Of("BOZUK DOSYA VAR"));
        column.AddChild(Paragraph(Words.Of("{0} dosya bozuk ya da eksik. Yalnız bunlar iner ({1} MB), sonra oyun yeniden açılır.", bad.Length, (bad.Sum(f => f.Download) / 1048576.0).ToString("0.0"))));
        Label names = Paragraph(string.Join("\n", bad.Take(5).Select(f => f.Path)) + (bad.Length > 5 ? "\n…" : ""), 19, Palette.Muted);
        names.AddToGroup(Menu.PlainGroup);
        column.AddChild(names);
        column.AddChild(Ui.Gap(10f));
        Buttons(column, (Words.Of("ONAR"), () => Repair(release, bad.Length)), (Words.Of("KAPAT"), CheckClose));
    }

    /// <summary>Kurulu sürüm eski: tek tek onarmak yerine yeni sürüm kurulur, bozuk dosyalar da böylece yenilenir.</summary>
    private void CheckOld(Release release)
    {
        VBoxContainer column = CheckWindow(Words.Of("YENİ SÜRÜM ÇIKTI"));
        AddRelease(column, release, HorizontalAlignment.Left, notes: false);
        column.AddChild(Paragraph(Words.Of("Oyunu güncelleyince bozuk dosyalar da yenilenir.")));
        column.AddChild(Ui.Gap(10f));
        Buttons(column, (Words.Of("GÜNCELLE"), () => { Checking = false; _release = release; _repaired = 0; Accept(); }), (Words.Of("KAPAT"), CheckClose));
    }

    private void CheckProblem(string problem, bool again = true)
    {
        VBoxContainer column = CheckWindow(Words.Of("DOĞRULANAMADI"));
        string[] parts = problem.Split('\n', 2);
        column.AddChild(Paragraph(parts[0], 25, new Color("ff8f7d")));
        if (parts.Length > 1)
        {
            Label plain = Paragraph(parts[1], 22);
            plain.AddToGroup(Menu.PlainGroup);
            column.AddChild(plain);
        }
        column.AddChild(Ui.Gap(10f));
        (string, Action) close = (Words.Of("KAPAT"), CheckClose);
        if (again) Buttons(column, (Words.Of("YENİDEN DENE"), () => { Checking = false; _ = CheckAsync(); }), close);
        else Buttons(column, close);
    }
}
