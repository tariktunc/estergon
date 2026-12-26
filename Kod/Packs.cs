using System;
using System.Security.Cryptography;
using Godot;

namespace KasabaCephesi;

/// <summary>
/// Büyük varlık paketleri (varlik_*.pck): harita, dokular, askerler. Oyunun kendi paketinden ayrı dururlar ki yalnız kod
/// değişen bir güncellemede yeniden inmesinler. Gereken paketlerin listesini Yayin/hazirla.py oyunun paketine yazar;
/// projeden çalışırken liste yoktur, varlıklar zaten yerindedir.
/// </summary>
public static class Packs
{
    /// <summary>Paketin adı ve içindekiler dizininin SHA-256 özeti.</summary>
    private const string List = "res://paketler.json";

    /// <summary>Oyunun sürümü; tek kaynağı project.godot dosyasıdır.</summary>
    public static string Version => ProjectSettings.GetSetting("application/config/version").AsString();

    /// <summary>Paketleri açar. Biri eksik, yarım ya da başka sürümden kalmaysa oyuncuya gösterilecek iletiyi döner.</summary>
    public static string? Load()
    {
        if (!FileAccess.FileExists(List)) return null;
        foreach ((Variant name, Variant stamp) in Json.ParseString(FileAccess.GetFileAsString(List)).AsGodotDictionary())
        {
            string path = GameFolder.Files.PathJoin(name.AsString());
            if (Stamp(path) != stamp.AsString() || !ProjectSettings.LoadResourcePack(path))
                return Broken(name.AsString());
        }
        return null;
    }

    public static string Broken(string name) => Words.Problem("Oyun dosyası eksik ya da bozuk: {0}. Oyunu yeniden indirin; zip'ten çıkan dosyaları birbirinden ayırmayın.", name);

    /// <summary>Dizin paketin sonundadır ve her dosyanın özetini içerir: yarım kalmış ya da eski paket hemen anlaşılır.</summary>
    private static string Stamp(string path)
    {
        using FileAccess file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        if (file is null || file.GetLength() < 40) return "";
        file.Seek(32);
        ulong start = file.Get64(), length = file.GetLength();
        if (start >= length) return "";
        file.Seek(start);
        return Convert.ToHexStringLower(SHA256.HashData(file.GetBuffer((long)(length - start))));
    }
}
