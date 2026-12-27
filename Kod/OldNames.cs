using System;
using System.IO;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Oyunun eski adları (Windows). Adı değişen dosyaların eskileri yeni sürümün ilk açılışında silinir.
/// Yalnız bilinen adlara bakılır, oyuncunun klasöre koyduğu dosyalara dokunulmaz.
/// </summary>
public static class OldNames
{
    private const string Program = "Estergon.exe", Data = "data_Estergon_windows_x86_64", OldData = "data_KasabaCephesi_windows_x86_64";
    private static readonly string[] Files = ["KokBori.exe", "KokBori.pck", "KokBori.console.exe", "KasabaCephesi.exe", "KasabaCephesi.pck", "KasabaCephesi.console.exe"];

    /// <summary>Klasör yeni adlarla tamsa eski adlı dosyaları siler. Silinemeyen sonraki açılışa kalır.</summary>
    public static void Sweep(string root)
    {
        if (!File.Exists(Path.Combine(root, Program)) || !Directory.Exists(Path.Combine(root, Data))) return;
        string old = Path.Combine(root, OldData);
        try
        {
            foreach (string name in Files) File.Delete(Path.Combine(root, name));
            if (!Directory.Exists(old)) return;
            foreach (string file in Directory.GetFiles(old).Where(f => Path.GetExtension(f) is ".dll" or ".json" || Path.GetFileName(f) == "createdump.exe")) File.Delete(file);
            if (!Directory.EnumerateFileSystemEntries(old).Any()) Directory.Delete(old);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { GD.Print($"Eski adlı dosyalar şimdilik duruyor: {e.Message}"); }
    }
}
