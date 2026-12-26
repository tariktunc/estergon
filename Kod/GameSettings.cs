using System.Linq;
using Godot;

namespace KasabaCephesi;

/// <summary>Oyuncunun kalıcı ayarları (user://ayarlar.cfg) ve tuş tanımları.</summary>
public static class GameSettings
{
    private const string Path = "user://ayarlar.cfg";

    public static Language Language = Language.Gokturk;
    public static float Sensitivity = 1.0f;
    /// <summary>Yatay görüş açısı (16:9 ekranda, derece).</summary>
    public static float Fov = 100f;
    public const float MinFov = 80f, MaxFov = 120f;
    /// <summary>Kameranın istediği dikey açı.</summary>
    public static float CameraFov => Mathf.RadToDeg(2f * Mathf.Atan(Mathf.Tan(Mathf.DegToRad(Fov) * 0.5f) * 9f / 16f));
    public static float Volume = 0.7f;
    /// <summary>Mac'lerin çoğunda ekran kartı tümleşiktir; orada orta ayarla başlanır.</summary>
    public static Quality Quality = OS.HasFeature("macos") ? Quality.Medium : Quality.High;
    public static GameMode Mode = GameMode.Conquest;
    public static WeaponKind Weapon = WeaponKind.Carbine;
    public static int TeamSize = 4;
    public static Difficulty Difficulty = Difficulty.Normal;
    public static bool FillWithBots = true;
    public static string PlayerName = "";

    public static void Load()
    {
        var file = new ConfigFile();
        // Oyunun eski adlarıyla kaydedilmiş ayarlar kaybolmasın; en yenisi alınır.
        foreach (string name in new[] { "Kök Böri", "KokBori", "Kasaba Cephesi" })
        {
            string old = OS.GetUserDataDir().GetBaseDir().PathJoin($"{name}/ayarlar.cfg");
            if (!FileAccess.FileExists(Path) && FileAccess.FileExists(old)) DirAccess.CopyAbsolute(old, ProjectSettings.GlobalizePath(Path));
        }
        if (file.Load(Path) == Error.Ok)
        {
            Language = (Language)Mathf.Clamp((int)file.GetValue("oyuncu", "dil", (int)Language), 0, 1);
            Sensitivity = Mathf.Clamp((float)file.GetValue("oyuncu", "hassasiyet", Sensitivity), 0.1f, 4f);
            // İlk sürümler dikey açıyı saklardı; oyuncunun seçtiği görünüş yeni ölçüye çevrilir.
            if (file.HasSectionKey("oyuncu", "gorus_acisi")) Fov = Mathf.Round(Mathf.RadToDeg(2f * Mathf.Atan(Mathf.Tan(Mathf.DegToRad((float)file.GetValue("oyuncu", "gorus_acisi")) * 0.5f) * 16f / 9f)));
            Fov = Mathf.Clamp((float)file.GetValue("oyuncu", "yatay_aci", Fov), MinFov, MaxFov);
            Volume = Mathf.Clamp((float)file.GetValue("oyuncu", "ses", Volume), 0f, 1f);
            Quality = (Quality)Mathf.Clamp((int)file.GetValue("oyuncu", "goruntu", (int)Quality), 0, 2);
            Weapon = (WeaponKind)Mathf.Clamp((int)file.GetValue("oyuncu", "silah", (int)Weapon), 0, Arsenal.All.Count - 1);
            Mode = (GameMode)Mathf.Clamp((int)file.GetValue("mac", "tur", (int)Mode), 0, 2);
            TeamSize = (int)file.GetValue("mac", "takim", TeamSize);
            FillWithBots = (bool)file.GetValue("mac", "bot", FillWithBots);
            PlayerName = (string)file.GetValue("oyuncu", "ad", "");
            Difficulty = (Difficulty)Mathf.Clamp((int)file.GetValue("mac", "zorluk", (int)Difficulty), 0, 2);
        }
        PlayerName = CleanName(PlayerName);
        ApplyVolume();
        TownLight.Quality = Quality;
    }

    /// <summary>Menüde son seçilenlerle maç ayarı.</summary>
    public static MatchSettings NewMatch() => new() { Mode = Mode, TeamSize = TeamSize, Difficulty = Difficulty, FillWithBots = FillWithBots };

    /// <summary>Ekranda taşmayan, boş olmayan bir ad verir.</summary>
    public static string CleanName(string name)
    {
        name = new string([.. name.Where(c => !char.IsControl(c))]).Trim();
        if (name.Length == 0) name = Words.Of("Oyuncu{0}", GD.RandRange(100, 999));
        return name.Length > 14 ? name[..14] : name;
    }

    /// <summary>Testler oyuncunun ayar dosyasına dokunmaz.</summary>
    public static bool ReadOnly { get; set; }

    public static void Save()
    {
        if (ReadOnly) return;
        var file = new ConfigFile();
        file.SetValue("oyuncu", "dil", (int)Language);
        file.SetValue("oyuncu", "hassasiyet", Sensitivity);
        file.SetValue("oyuncu", "yatay_aci", Fov);
        file.SetValue("oyuncu", "ses", Volume);
        file.SetValue("oyuncu", "goruntu", (int)Quality);
        file.SetValue("oyuncu", "ad", PlayerName);
        file.SetValue("oyuncu", "silah", (int)Weapon);
        file.SetValue("mac", "tur", (int)Mode);
        file.SetValue("mac", "bot", FillWithBots);
        file.SetValue("mac", "takim", TeamSize);
        file.SetValue("mac", "zorluk", (int)Difficulty);
        file.Save(Path);
        ApplyVolume();
    }

    public static void ApplyVolume() => AudioServer.SetBusVolumeDb(0, Volume <= 0.001f ? -80f : Mathf.LinearToDb(Volume));

    public static void RegisterInput()
    {
        Key("ileri", Godot.Key.W);
        Key("geri", Godot.Key.S);
        Key("sol", Godot.Key.A);
        Key("sag", Godot.Key.D);
        Key("zipla", Godot.Key.Space);
        Key("kos", Godot.Key.Shift);
        // Mac'te Ctrl ile sol tık sağ tık sayılır, Ctrl+Boşluk da klavye dilini değiştirir; orada Ctrl yerine Option (Alt) eğilir.
        Key("egil", OS.HasFeature("macos") ? Godot.Key.Alt : Godot.Key.Ctrl, Godot.Key.C);
        Key("sarjor", Godot.Key.R);
        Key("tablo", Godot.Key.Tab);
        Key("silah1", Godot.Key.Key1, Godot.Key.Kp1);
        Key("silah2", Godot.Key.Key2, Godot.Key.Kp2);
        Key("silah3", Godot.Key.Key3, Godot.Key.Kp3);
        Mouse("ates", MouseButton.Left);
        Mouse("nisan", MouseButton.Right);
    }

    private static void Key(string action, params Key[] keys)
    {
        if (!InputMap.HasAction(action)) InputMap.AddAction(action);
        foreach (Key key in keys) InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = key });
    }

    private static void Mouse(string action, MouseButton button)
    {
        if (!InputMap.HasAction(action)) InputMap.AddAction(action);
        InputMap.ActionAddEvent(action, new InputEventMouseButton { ButtonIndex = button });
    }
}
