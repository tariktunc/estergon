namespace Estergon;

/// <summary>Oyuncunun seçtiği asker görünüşü. Sırası ağdaki ve ayarlardaki sayıdır: yenisi sona eklenir.</summary>
public enum CharacterKind : byte { Ceri, Tolga, Yaman, Tunga, Barlas, Toygar, Cakir, Alpagut, Demirkan }

/// <summary>Karakterlerin ekrandaki adları ve dosyaları. Boy, can ve vuruş kutuları hepsinde aynıdır; yetenekler açıksa (Skills.On) hız, hasar ve yetenekler SkillTable.cs'tedir.</summary>
public static class Characters
{
    /// <param name="File">Varliklar/asker içindeki adı.</param>
    /// <param name="Ready">Modeli henüz girmemiş karakter listede görünmez, botlara da verilmez.</param>
    public readonly record struct Look(CharacterKind Kind, string Name, string File, bool Ready);

    // ÇAKIR ve DEMİRKAN kapalı: dosyaları klasörde olsa da listeye ve pakete girmez (export_presets.cfg).
    public static readonly Look[] All =
    [
        new(CharacterKind.Ceri, "ÇERİ", "asker", true),
        new(CharacterKind.Tolga, "TOLGA", "tolga", true),
        new(CharacterKind.Yaman, "YAMAN", "yaman", true),
        new(CharacterKind.Tunga, "TUNGA", "tunga", true),
        new(CharacterKind.Barlas, "BARLAS", "barlas", true),
        new(CharacterKind.Toygar, "TOYGAR", "toygar", true),
        new(CharacterKind.Cakir, "ÇAKIR", "cakir", false),
        new(CharacterKind.Alpagut, "ALPAGUT", "alpagut", true),
        new(CharacterKind.Demirkan, "DEMİRKAN", "demirkan", false),
    ];

    /// <summary>Tanınmayan ya da modeli olmayan karakterin yerine ÇERİ gelir.</summary>
    public static Look Of(CharacterKind kind) => (int)kind < All.Length && All[(int)kind].Ready ? All[(int)kind] : All[0];
}
