using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Hata kaydının başındaki bilgisayar bilgisi: sürüm, sistem, işlemci, bellek, ekran kartı, ekran. Kişisel bilgi içermez.</summary>
public static class Machine
{
    public static IEnumerable<string> Describe()
    {
        const double gb = 1024.0 * 1024 * 1024;
        string game = OS.HasFeature("template") ? OS.IsDebugBuild() ? "deneme paketi" : "paket" : "proje klasöründen";
        yield return $"Oyun         {Packs.Version} ({game}), ağ düzeni {Net.Version}";
        yield return $"Sistem       {OS.GetName()} {OS.GetVersionAlias()}, {Engine.GetArchitectureName()}";
        yield return $"Motor        Godot {Engine.GetVersionInfo()["string"].AsString()}, .NET {System.Environment.Version}, {RenderingServer.GetCurrentRenderingMethod()} / {RenderingServer.GetCurrentRenderingDriverName()}";
        yield return $"İşlemci      {OS.GetProcessorName().Trim()}, {OS.GetProcessorCount()} iş parçacığı";
        Godot.Collections.Dictionary memory = OS.GetMemoryInfo();
        yield return $"Bellek       {Size(memory["physical"].AsInt64() / gb)} GB, boşta {Size(memory["free"].AsInt64() / gb)} GB";
        string card = RenderingServer.GetVideoAdapterName();
        yield return $"Ekran kartı  {(card.Length > 0 ? $"{card} ({RenderingServer.GetVideoAdapterApiVersion()})" : "açılmadı (penceresiz)")}";
        foreach (string driver in Drivers()) yield return $"Sürücü       {driver}";
        if (DisplayServer.GetName() != "headless")
            for (int i = 0; i < DisplayServer.GetScreenCount(); i++)
                yield return $"Ekran {i + 1}      {DisplayServer.ScreenGetSize(i).X}×{DisplayServer.ScreenGetSize(i).Y}, {DisplayServer.ScreenGetRefreshRate(i):0} Hz{(i == DisplayServer.WindowGetCurrentScreen() ? ", oyun burada" : "")}";
    }

    private static string Size(double value) => value.ToString("0.0", CultureInfo.InvariantCulture);

    /// <summary>Windows'ta kurulu ekran kartı sürücüleri. Kayıt defterinden okunur; Godot'nun sorgusu açılışı saniyelerce bekletebilir.</summary>
    private static string[] Drivers()
    {
        if (!OperatingSystem.IsWindows()) return [];
        try
        {
            using Microsoft.Win32.RegistryKey? all = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
            if (all is null) return [];
            var found = new List<string>();
            foreach (string name in all.GetSubKeyNames().Where(n => n.All(char.IsAsciiDigit)))
            {
                if (!OperatingSystem.IsWindows()) break;
                using Microsoft.Win32.RegistryKey? one = all.OpenSubKey(name);
                if (one?.GetValue("DriverDesc") is string card && one.GetValue("DriverVersion") is string version) found.Add($"{card}: {version} ({one.GetValue("DriverDate")})");
            }
            return [.. found.Distinct()];
        }
        catch (Exception) { return []; } // Okuma izni yoksa sürücü yazılmaz.
    }
}
