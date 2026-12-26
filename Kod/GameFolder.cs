using Godot;

namespace KasabaCephesi;

/// <summary>Oyunla gelen yan dosyaların (epic.cfg, varlik_*.pck) klasörü.</summary>
public static class GameFolder
{
    /// <summary>Windows'ta .exe'nin yanı. Mac'te program Estergon.app/Contents/MacOS içindedir, yan dosyalar Contents/Resources'tadır.</summary>
    public static string Files => FilesFor(OS.GetExecutablePath());

    public static string FilesFor(string program)
    {
        string folder = program.GetBaseDir();
        return folder.EndsWith(".app/Contents/MacOS") ? folder.GetBaseDir().PathJoin("Resources") : folder;
    }
}
