using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Estergon;

/// <summary>
/// Hata kaydından kişisel bilgiyi siler: bilgisayardaki kullanıcı ve bilgisayar adı, IP adresi, oda kodu, Epic kimlikleri, oyuncu adları.
/// Bilinen gizli değerler Secret ile öğretilir; kalanı biçiminden tanınır. Kayda giden her satır buradan geçer.
/// </summary>
public static partial class Privacy
{
    private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private const int MostKnown = 300;

    private static readonly object _gate = new();
    private static readonly HashSet<string> _taught = new(StringComparer.OrdinalIgnoreCase);
    private static volatile (Regex Find, string Label)[] _known = [];
    private static volatile (Regex Find, string Label)[] _folders = [];
    private static int _people;

    static Privacy()
    {
        Teach(Environment.UserName, "%KULLANICI%", 3);
        Teach(System.IO.Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)), "%KULLANICI%", 3);
        Teach(Environment.MachineName, "%BİLGİSAYAR%", 3);
    }

    /// <summary>Oda kodu, Epic bilgisi gibi hiçbir zaman yazılmayacak değer. Yalnız bellekte tutulur.</summary>
    public static void Secret(string value) => Teach(value, "%GİZLİ%", 4);

    /// <summary>Oyuncu adı kayıtta "oyuncu 1" diye geçer; aynı ad hep aynı numaradır.</summary>
    public static void Person(string name)
    {
        lock (_gate) if (Teach(name, $"oyuncu {_people + 1}", 2)) _people++;
    }

    /// <summary>Uzun klasör yolu yerine kısa ad: hem okunur hem içindeki kişisel klasör adları görünmez.</summary>
    public static void Folder(string path, string label)
    {
        path = path.Trim().TrimEnd('/', '\\');
        if (path.Length < 4) return;
        string pattern = string.Join(@"[\\/]+", path.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries).Select(Regex.Escape));
        lock (_gate)
            // Uzun yol önce denenir: oyunun klasörü, kullanıcı klasörünün içinde olabilir.
            _folders = [.. _folders.Append((new Regex((path[0] == '/' ? "/" : "") + pattern + @"(?![\w-])", Loose), label)).OrderByDescending(f => f.Item1.ToString().Length)];
    }

    private static bool Teach(string? value, string label, int least)
    {
        value = value?.Trim() ?? "";
        if (value.Length < least) return false;
        lock (_gate)
        {
            if (_known.Length >= MostKnown || !_taught.Add(value)) return false;
            _known = [.. _known.Append((new Regex($@"(?<!\w){Regex.Escape(value)}(?!\w)", Loose), label)).OrderByDescending(k => k.Item1.ToString().Length)];
            return true;
        }
    }

    /// <summary>Metnin kişisel bilgisiz hâli. hardware: işlemci adı ve sürücü sürümü oda koduna ve IP'ye benzer (7945HX, 31.0.101.2); o satırlarda ikisi aranmaz.</summary>
    public static string Clean(string text, bool hardware = false)
    {
        text = Source().Replace(text, "$1");
        foreach ((Regex find, string label) in _folders) text = find.Replace(text, label);
        text = UserFolder().Replace(text, "$1%KULLANICI%");
        text = Mail().Replace(text, "%E-POSTA%");
        foreach ((Regex find, string label) in _known) text = find.Replace(text, label);
        text = Token().Replace(text, "%KİMLİK%");
        text = Guid().Replace(text, "%KİMLİK%");
        text = LongHex().Replace(text, m => m.Value.Any(char.IsDigit) ? "%KİMLİK%" : m.Value);
        if (hardware) return text;
        text = RoomCode().Replace(text, "%ODA KODU%");
        text = Ip4().Replace(text, "%IP%");
        return Ip6().Replace(text, m => m.Value.Any(char.IsDigit) ? "%IP%" : m.Value);
    }

    /// <summary>Yığındaki kaynak dosyanın yolu derlendiği bilgisayarı gösterir; yalnız dosya adı kalır.</summary>
    [GeneratedRegex(@"(?:(?<!\w)[A-Z]:|(?<!res:)/)[^\r\n():*?""<>|]*[\\/](Kod[\\/]\w+\.cs)", Loose)]
    private static partial Regex Source();

    [GeneratedRegex(@"([\\/](?:Users|home|Kullanıcılar)[\\/]+)[^\\/""'<>|:*?\r\n]+", Loose)]
    private static partial Regex UserFolder();

    [GeneratedRegex(@"[\w.+-]+@[\w-]+(?:\.[\w-]+)+", Loose)]
    private static partial Regex Mail();

    [GeneratedRegex(@"\beyJ[\w-]+\.[\w-]+(?:\.[\w-]*)?")]
    private static partial Regex Token();

    [GeneratedRegex(@"\b[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}\b", Loose)]
    private static partial Regex Guid();

    [GeneratedRegex(@"(?<![0-9a-z])[0-9a-f]{16,}(?![0-9a-z])", Loose)]
    private static partial Regex LongHex();

    /// <summary>Net.NewCode biçimi: altı büyük harf ve rakam. Rakamsız kod düz sözcükten ayırt edilemez, onu Secret siler.</summary>
    [GeneratedRegex(@"(?<!\w)(?=[A-Z]*\d)(?=\d*[A-Z])[A-HJKMNP-Z2-9]{6}(?!\w)")]
    private static partial Regex RoomCode();

    [GeneratedRegex(@"(?<![\w.]|Version=)(?:\d{1,3}\.){3}\d{1,3}(?::\d{1,5})?(?![\w]|\.\d)")]
    private static partial Regex Ip4();

    [GeneratedRegex(@"(?<![\w:])(?:(?:[0-9a-f]{1,4}:){7}[0-9a-f]{1,4}|(?:[0-9a-f]{1,4}:){1,7}:(?:[0-9a-f]{1,4}(?::[0-9a-f]{1,4}){0,6})?|::[0-9a-f]{1,4}(?::[0-9a-f]{1,4}){0,6})(?![\w:])", Loose)]
    private static partial Regex Ip6();
}
