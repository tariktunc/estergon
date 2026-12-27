using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Ekran kartını hafifleten seçenekler. Her biri tek başına açılıp kapanır ki kazancı tek tek ölçülsün (Kod/SpeedTests.cs):
///   -- --akici=ssao,basamak      yalnız bunlar          -- --akici=hepsi      bütünü
/// Hiçbiri verilmezse görüntü eskisi gibidir. Ölçümle doğrulanan seçeneğin adı <see cref="Kept"/> listesine yazılır; oyun hep onunla açılır.
/// </summary>
public static class Tuning
{
    public static readonly (string Name, string What)[] All =
    [
        ("basamak", "güneş gölgesi en çok 2 basamak (Düşük: 1), menzili Orta 80 m, Düşük 50 m"),
        ("govde", "gölgeyi ayrıntılı parçalar değil, birleşmiş sade gövdeler düşürür; küçük eşyanın gölgesi yok"),
        ("ssao", "köşe karartması yalnız Yüksek ayarda"),
        ("ssil", "ekrandan seken ışık kapalı"),
        ("parlama", "parlak yerlerin ışıması kapalı"),
        ("yanisik", "askerleri belli eden iki yan ışık kapalı"),
        ("msaa", "kenar yumuşatma bir kademe düşer: Yüksek 4x yerine 2x, Orta 2x yerine SMAA"),
        ("fxaa", "MSAA varken ayrıca FXAA yapılmaz (görüntü keskinleşir)"),
        ("lod", "uzaktaki parça daha erken sadeleşir"),
        ("uzaklik", "küçük parçalar ekranda birkaç nokta kaldığı uzaklıktan sonra çizilmez"),
        ("ortucu", "duvarın arkasında kalan çizilmez"),
        ("birlestir", "ışık haritasına girmeyen ufak parçalar 16 metrelik karelerde tek ağ olur"),
        ("decal", "duvar ve yer işaretleri 45 metreden sonra çizilmez"),
        ("doku", "4096'lık asker dokuları 2048'e iner"),
        ("isinma", "atış, isabet ve ölüm görüntüleri maç başındaki geri sayımda bir kez çizilir"),
    ];

    /// <summary>Ölçümle kazancı doğrulanıp kalıcı olanlar.</summary>
    private static readonly string[] Kept = ["ssao", "parlama", "fxaa"]; // 27.12.2026, 3440x1440 Orta: ekran kartı yükü %45 → %30, 176 W → 97 W

    private static HashSet<string> _on = [.. Kept];

    /// <summary>Açık seçenekler; harita ve ışık bunu kendi uygular.</summary>
    public static event Action? Changed;

    public static bool On(string name) => _on.Contains(name);

    /// <summary>Komut satırındaki --akici=... değerini okur; tanımadığı adı bildirir.</summary>
    public static void Read(string[] args)
    {
        if (args.LastOrDefault(a => a.StartsWith("--akici=")) is { } given) Set(given["--akici=".Length..].Split(',', StringSplitOptions.RemoveEmptyEntries));
    }

    public static void Set(IEnumerable<string> names)
    {
        string[] wanted = [.. names];
        foreach (string name in wanted.Where(n => n != "hepsi" && All.All(o => o.Name != n))) GD.PrintErr($"--akici: bilinmeyen seçenek \"{name}\"");
        _on = [.. Kept, .. wanted.Contains("hepsi") ? All.Select(o => o.Name) : wanted];
        Changed?.Invoke();
    }
}
