using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;

namespace Estergon;

/// <summary>
/// Oyun klasöründe eski sürümlerden kalan dosyaları bulup siler. Yalnız oyunun kendisinin koyduğu bilinenlere bakar: sürümün
/// "silinecek" listesi, oyunun eski adını taşıyanlar, data_… ve guncelleme klasörlerinde listede olmayanlar, eski varlik_*.pck.
/// Oyuncu zip'i Masaüstü'ne açmış olabilir; bunların dışındaki hiçbir dosyaya dokunulmaz, bağlantıların içine girilmez.
/// </summary>
public sealed class FolderSweep(string root, Release release, IEnumerable<string> active)
{
    private const RegexOptions Free = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    /// <summary>Oyunun eski adları. Uzantı da aranır: oyuncunun "KokBori.mp4" kaydı oyunun dosyası değildir.</summary>
    private static readonly Regex OldFile = new(@"^(KokBori|KasabaCephesi)(\.console\.exe|\.exe|\.pck|\.dll|\.pdb|\.deps\.json|\.runtimeconfig\.json)\z", Free);
    private static readonly Regex Pack = new(@"^varlik_[a-z0-9_]+\.pck\z", Free);
    private static readonly Regex OwnFolder = new(@"^data_(KokBori|KasabaCephesi|Estergon)_[a-z0-9_]+\z", Free);
    /// <summary>Nerede durursa dursun silinmez: bağlantı bilgileri, kaldırma programı, ayarlar ve hata kayıtları.</summary>
    private static readonly Regex Kept = new(@"^(epic\.cfg|unins.*|ayarlar.*|.*kayit.*|.*\.log)\z", Free);

    private static readonly EnumerationOptions Everything = new() { AttributesToSkip = 0, IgnoreInaccessible = true };

    private readonly string _root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
    private readonly HashSet<string> _listed = [.. release.Files.Select(f => f.Path.ToUpperInvariant())];
    private readonly HashSet<string> _active = [.. active.Select(p => Path.GetFullPath(p).ToUpperInvariant())];

    /// <summary>Çalışan oyunun açık tuttuğu dosyalar: program, paketi ve yüklenmiş kitaplıklar.</summary>
    public static string[] Active()
    {
        string program = Godot.OS.GetExecutablePath();
        List<string> open = [program, Path.ChangeExtension(program, ".pck")];
        open.AddRange(AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic).Select(a => a.Location));
        try
        {
            using var self = Process.GetCurrentProcess();
            open.AddRange(self.Modules.Cast<ProcessModule>().Select(m => m.FileName));
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException) { } // Windows açık dosyayı zaten sildirmez.
        return [.. open.Where(p => p.Length > 0)];
    }

    /// <summary>Silinecek dosyalar, oyun klasörüne göre.</summary>
    public string[] Find()
    {
        var found = new SortedSet<string>(release.Removed, StringComparer.OrdinalIgnoreCase);
        foreach (FileSystemInfo entry in new DirectoryInfo(_root).EnumerateFileSystemInfos("*", Everything))
            if (entry is FileInfo && (OldFile.IsMatch(entry.Name) || Pack.IsMatch(entry.Name))) found.Add(entry.Name);
        foreach (DirectoryInfo folder in Folders()) Collect(folder, folder.Name, found);
        return [.. found.Where(Removable)];
    }

    /// <summary>Dosyaları ve boş kalan klasörleri siler. Silinemeyenler (ör. açık olanlar) ayrıca döner.</summary>
    public (string[] Gone, string[] Left) Run(CancellationToken stop)
    {
        List<string> gone = [], left = [];
        try
        {
            foreach (string path in Find())
            {
                stop.ThrowIfCancellationRequested();
                string full = Path.Combine(_root, path);
                try
                {
                    File.SetAttributes(full, FileAttributes.Normal); // Salt okunur dosya silinmez.
                    File.Delete(full);
                    gone.Add(path);
                    for (string up = Path.GetDirectoryName(full)!; up.Length > _root.Length && Prune(up); up = Path.GetDirectoryName(up)!) { }
                }
                catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) { }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { left.Add(path); }
            }
            foreach (DirectoryInfo folder in Folders()) PruneAll(folder);
        }
        finally
        {
            if (gone.Count > 0) Godot.GD.Print($"Silinen eski dosyalar: {string.Join(", ", gone)}");
            if (left.Count > 0) Godot.GD.Print($"Silinemeyen eski dosyalar: {string.Join(", ", left)}");
        }
        return ([.. gone], [.. left]);
    }

    /// <summary>İçinde yalnız oyunun dosyaları duran klasörler. Bugünkü veri klasörünün adı listeden bulunur.</summary>
    private DirectoryInfo[] Folders()
    {
        bool busy = File.Exists(Path.Combine(_root, UpdateStore.Folder, "hazir.json")); // Yerine konmayı bekleyen güncelleme var.
        HashSet<string> listed = [.. release.Files.Select(f => f.Path.Split('/')).Where(p => p.Length > 1 && p[0].StartsWith("data_")).Select(p => p[0].ToUpperInvariant())];
        return [.. new DirectoryInfo(_root).EnumerateDirectories("*", Everything).Where(d => !Link(d)
            && (OwnFolder.IsMatch(d.Name) || listed.Contains(d.Name.ToUpperInvariant()) || !busy && d.Name.Equals(UpdateStore.Folder, StringComparison.OrdinalIgnoreCase)))];
    }

    private static void Collect(DirectoryInfo folder, string path, SortedSet<string> found)
    {
        foreach (FileSystemInfo entry in folder.EnumerateFileSystemInfos("*", Everything))
        {
            if (Link(entry)) continue;
            if (entry is DirectoryInfo inner) Collect(inner, $"{path}/{entry.Name}", found);
            else found.Add($"{path}/{entry.Name}");
        }
    }

    /// <summary>Son denetim, kaynağı ne olursa olsun her yol buradan geçer: listede değil, korunmuyor, açık değil, klasörün içinde ve bağlantısız.</summary>
    private bool Removable(string path)
    {
        string full = Path.GetFullPath(Path.Combine(_root, path));
        if (_listed.Contains(path.ToUpperInvariant()) || Kept.IsMatch(Path.GetFileName(full)) || _active.Contains(full.ToUpperInvariant())) return false;
        if (path.Split('/').Contains("..") || !full.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !File.Exists(full)) return false;
        for (string up = full; up.Length > _root.Length; up = Path.GetDirectoryName(up)!)
            if (Link(new FileInfo(up))) return false;
        return true;
    }

    /// <summary>Simgesel bağ ya da klasör bağı (junction): gösterdiği yer oyunun klasörü olmayabilir.</summary>
    private static bool Link(FileSystemInfo entry) => entry.Attributes.HasFlag(FileAttributes.ReparsePoint);

    private static void PruneAll(DirectoryInfo folder)
    {
        foreach (DirectoryInfo inner in folder.GetDirectories("*", Everything).Where(d => !Link(d))) PruneAll(inner);
        Prune(folder.FullName);
    }

    private static bool Prune(string folder)
    {
        try
        {
            if (Directory.EnumerateFileSystemEntries(folder).Any()) return false;
            Directory.Delete(folder);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }
}
