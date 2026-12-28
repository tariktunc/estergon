using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;

namespace Estergon;

/// <summary>Oyuncunun kalıcı ayarları (user://ayarlar.cfg) ve tuş tanımları.</summary>
public static class GameSettings
{
    /// <summary>Test: ayarların okunup yazıldığı dosya geçici bir yere alınabilir.</summary>
    public static string Path { get; set; } = "user://ayarlar.cfg";
    /// <summary>Ayar dosyasının düzeni; dosyada yazmıyorsa 0.4.1 ya da daha eskisi kaydetmiştir.</summary>
    private const int Layout = 1;

    public static Language Language = Language.Gokturk;
    /// <summary>2 iken 800 DPI fare yaklaşık 26 cm'de tam tur döndürür.</summary>
    public const float DefaultSensitivity = 2f, MinSensitivity = 0.1f, MaxSensitivity = 10f;
    public static float Sensitivity = DefaultSensitivity;
    /// <summary>Yatay görüş açısı (16:9 ekranda, derece).</summary>
    public static float Fov = 100f;
    public const float MinFov = 80f, MaxFov = 120f;
    /// <summary>Kameranın istediği dikey açı.</summary>
    public static float CameraFov => Mathf.RadToDeg(2f * Mathf.Atan(Mathf.Tan(Mathf.DegToRad(Fov) * 0.5f) * 9f / 16f));
    public static float Volume = 0.7f;
    public static bool Fullscreen = true, ShowFps;
    public static Quality Quality = Quality.Medium;
    public static FrameLimit FrameLimit = FrameLimit.Screen;
    public static Sharpness Sharpness = Sharpness.Full;
    public static GameMode Mode = GameMode.Conquest;
    /// <summary>Seçilen ana silah, tabanca ve bıçağın biçimi; ilk ikisinin desenleri.</summary>
    public static WeaponKind Weapon = Arsenal.Start(WeaponKind.Mehmetcik, WeaponKind.Carbine), Pistol = Arsenal.Start(WeaponKind.Sahbaz, WeaponKind.Pistol);
    public static KnifeLook Knife = KnifeLook.Klasik;
    public static byte WeaponSkin, PistolSkin;
    /// <summary>Oyuncunun karakteri. Modeli olmayan bir karakter yazılıysa seçim silinmez, oyunda ÇERİ görünür.</summary>
    public static CharacterKind Look = CharacterKind.Ceri;
    public static int TeamSize = 4;
    /// <summary>Seçili harita (Maps.All sırası); dosyaya adıyla yazılır.</summary>
    public static int Map = Maps.Default;
    public static Difficulty Difficulty = Difficulty.Normal;
    public static bool FillWithBots = true;
    public static string PlayerName = "";
    /// <summary>macOS'ta internete başarıyla bağlanan son sürüm; bu sürümle bir daha uyarılmaz (EpicAccess.MacMayAsk). Ayarlar sıfırlanınca o da silinir.</summary>
    public static string SignedIn = "";

    /// <summary>Oyuncunun değiştirebildiği bütün alanların oyunla gelen değerleri. Sonradan eklenen ayar da kendiliğinden buraya girer.</summary>
    private static (FieldInfo Field, object? Value)[]? _defaults;

    private static (FieldInfo Field, object? Value)[] Snapshot() =>
        [.. typeof(GameSettings).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => !f.IsLiteral && !f.IsInitOnly).Select(f => (f, f.GetValue(null)))];

    /// <summary>Ad ve dil dışındaki bütün ayarları oyunla gelen değerlerine döndürür, kaydeder ve hemen uygular.</summary>
    public static void Reset()
    {
        (string name, Language language) = (PlayerName, Language);
        foreach ((FieldInfo field, object? value) in _defaults ?? []) field.SetValue(null, value);
        (PlayerName, Language) = (name, language);
        CrosshairSettings.Reset();
        Save();
        ApplyVolume();
        ApplyWindow();
        TownLight.Quality = Quality;
        RenderScale.Apply();
    }

    public static void Load()
    {
        _defaults ??= Snapshot();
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
            // 0.4.0 ve öncesi "hassasiyet" alanını başka ölçüyle saklardı ve fazla hızlıydı; o değer alınmaz, yeni varsayılanla başlanır.
            Sensitivity = Mathf.Clamp((float)file.GetValue("oyuncu", "fare_hizi", Sensitivity), MinSensitivity, MaxSensitivity);
            // İlk sürümler dikey açıyı saklardı; oyuncunun seçtiği görünüş yeni ölçüye çevrilir.
            if (file.HasSectionKey("oyuncu", "gorus_acisi")) Fov = Mathf.Round(Mathf.RadToDeg(2f * Mathf.Atan(Mathf.Tan(Mathf.DegToRad((float)file.GetValue("oyuncu", "gorus_acisi")) * 0.5f) * 16f / 9f)));
            Fov = Mathf.Clamp((float)file.GetValue("oyuncu", "yatay_aci", Fov), MinFov, MaxFov);
            Volume = Mathf.Clamp((float)file.GetValue("oyuncu", "ses", Volume), 0f, 1f);
            Fullscreen = (bool)file.GetValue("oyuncu", "tam_ekran", Fullscreen);
            ShowFps = (bool)file.GetValue("oyuncu", "fps_goster", ShowFps);
            Quality = (Quality)Mathf.Clamp((int)file.GetValue("oyuncu", "goruntu", (int)Quality), 0, 2);
            // Eski sürümler YÜKSEK'i oyuncu seçmeden de yazardı; bir kez ORTA'ya alınır, sonra seçilen YÜKSEK kalır.
            if (Quality == Quality.High && !file.HasSectionKey("oyuncu", "surum")) Quality = Quality.Medium;
            FrameLimit = (FrameLimit)Mathf.Clamp((int)file.GetValue("oyuncu", "kare_siniri", (int)FrameLimit), 0, 4);
            Sharpness = (Sharpness)Mathf.Clamp((int)file.GetValue("oyuncu", "netlik", (int)Sharpness), 0, 2);
            LoadGear(file);
            int look = (int)file.GetValue("oyuncu", "karakter", (int)Look);
            Look = look >= 0 && look < Characters.All.Length ? (CharacterKind)look : CharacterKind.Ceri;
            Mode = (GameMode)Mathf.Clamp((int)file.GetValue("mac", "tur", (int)Mode), 0, 2);
            Map = Maps.Find((string)file.GetValue("mac", "harita", ""));
            TeamSize = (int)file.GetValue("mac", "takim", TeamSize);
            FillWithBots = (bool)file.GetValue("mac", "bot", FillWithBots);
            PlayerName = (string)file.GetValue("oyuncu", "ad", "");
            SignedIn = (string)file.GetValue("oyuncu", "internet_surumu", "");
            Difficulty = (Difficulty)Mathf.Clamp((int)file.GetValue("mac", "zorluk", (int)Difficulty), 0, 2);
            CrosshairSettings.Load(file);
        }
        PlayerName = CleanName(PlayerName);
        ApplyVolume();
        TownLight.Quality = Quality;
    }

    /// <summary>Seçilen silahların tümü.</summary>
    public static Loadout Gear
    {
        get => new(Weapon, WeaponSkin, Pistol, PistolSkin, (byte)Knife);
        set => (Weapon, WeaponSkin, Pistol, PistolSkin, Knife) = (value.Main, value.MainLook, value.Pistol, value.PistolLook, (KnifeLook)value.Blade);
    }

    /// <summary>Dosyadaki silahlar. Eski dosyada yalnız ana silah vardır; seçilemeyen silahın yerine oyunla gelen kalır.</summary>
    private static void LoadGear(ConfigFile file)
    {
        WeaponKind Chosen(string key, WeaponKind start, IReadOnlyList<WeaponSpec> among)
        {
            int kind = (int)file.GetValue("oyuncu", key, (int)start);
            return among.Any(w => (int)w.Kind == kind) ? (WeaponKind)kind : start;
        }
        (Weapon, Pistol) = (Chosen("silah", Weapon, Arsenal.Mains), Chosen("tabanca", Pistol, Arsenal.Pistols));
        WeaponSkin = Looks.Valid(Weapon, (int)file.GetValue("oyuncu", "silah_desen", 0));
        PistolSkin = Looks.Valid(Pistol, (int)file.GetValue("oyuncu", "tabanca_desen", 0));
        Knife = (KnifeLook)Looks.Valid(WeaponKind.Knife, (int)file.GetValue("oyuncu", "bicak", 0));
    }

    /// <summary>Menüde son seçilenlerle maç ayarı.</summary>
    public static MatchSettings NewMatch() => new() { Mode = Mode, Map = Map, TeamSize = TeamSize, Difficulty = Difficulty, FillWithBots = FillWithBots };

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
        file.SetValue("oyuncu", "surum", Layout);
        file.SetValue("oyuncu", "dil", (int)Language);
        file.SetValue("oyuncu", "fare_hizi", Sensitivity);
        file.SetValue("oyuncu", "yatay_aci", Fov);
        file.SetValue("oyuncu", "ses", Volume);
        file.SetValue("oyuncu", "tam_ekran", Fullscreen);
        file.SetValue("oyuncu", "fps_goster", ShowFps);
        file.SetValue("oyuncu", "goruntu", (int)Quality);
        file.SetValue("oyuncu", "kare_siniri", (int)FrameLimit);
        file.SetValue("oyuncu", "netlik", (int)Sharpness);
        file.SetValue("oyuncu", "ad", PlayerName);
        file.SetValue("oyuncu", "internet_surumu", SignedIn);
        file.SetValue("oyuncu", "silah", (int)Weapon);
        file.SetValue("oyuncu", "silah_desen", (int)WeaponSkin);
        file.SetValue("oyuncu", "tabanca", (int)Pistol);
        file.SetValue("oyuncu", "tabanca_desen", (int)PistolSkin);
        file.SetValue("oyuncu", "bicak", (int)Knife);
        file.SetValue("oyuncu", "karakter", (int)Look);
        file.SetValue("mac", "tur", (int)Mode);
        file.SetValue("mac", "harita", Maps.Of(Map).Id);
        file.SetValue("mac", "bot", FillWithBots);
        file.SetValue("mac", "takim", TeamSize);
        file.SetValue("mac", "zorluk", (int)Difficulty);
        CrosshairSettings.Save(file);
        file.Save(Path);
        ApplyVolume();
    }

    public static void ApplyVolume() => AudioServer.SetBusVolumeDb(0, Volume <= 0.001f ? -80f : Mathf.LinearToDb(Volume));

    /// <summary>Oyunu bütün ekrana yayar ya da pencereye alır.</summary>
    public static void ApplyWindow()
    {
        if (DisplayServer.GetName() == "headless") return;
        var windowed = OS.HasFeature("macos") ? DisplayServer.WindowMode.Maximized : DisplayServer.WindowMode.Windowed;
        DisplayServer.WindowSetMode(Fullscreen ? DisplayServer.WindowMode.Fullscreen : windowed);
    }

    public static void RegisterInput()
    {
        Key("ileri", Godot.Key.W);
        Key("geri", Godot.Key.S);
        Key("sol", Godot.Key.A);
        Key("sag", Godot.Key.D);
        Key("zipla", Godot.Key.Space);
        Key("sessiz", Godot.Key.Shift);
        // Mac'te Ctrl ile sol tık sağ tık sayılır, Ctrl+Boşluk da klavye dilini değiştirir; orada Ctrl yerine Option (Alt) eğilir.
        Key("egil", OS.HasFeature("macos") ? Godot.Key.Alt : Godot.Key.Ctrl);
        Key("kay", Godot.Key.C);
        Key("sarjor", Skills.On ? Godot.Key.V : Godot.Key.R);
        Key("tablo", Godot.Key.Tab);
        Key("harita", Godot.Key.M);
        Key("al", Skills.On ? Godot.Key.F : Godot.Key.E);
        // Yetenekler kapalıyken tuşları boştadır: E alır, R doldurur.
        Key("yetenek1", Skills.On ? [Godot.Key.E] : []);
        Key("yetenek2", Skills.On ? [Godot.Key.R] : []);
        Key("yetenek3", Skills.On ? [Godot.Key.T] : []);
        Key("takim", Godot.Key.L);
        Key("silah1", Godot.Key.Key1, Godot.Key.Kp1);
        Key("silah2", Godot.Key.Key2, Godot.Key.Kp2);
        Key("silah3", Godot.Key.Key3, Godot.Key.Kp3);
        Key("silah4", Godot.Key.Key4, Godot.Key.Kp4);
        Key("onceki", Godot.Key.Q);
        Key("sec", Godot.Key.B);
        Mouse("silah_ileri", MouseButton.WheelDown);
        Mouse("silah_geri", MouseButton.WheelUp);
        Key("bomba_at", Godot.Key.G);
        Mouse("ates", MouseButton.Left);
        Mouse("nisan", MouseButton.Right);
    }

    private static void Key(string action, params Key[] keys)
    {
        if (InputMap.HasAction(action)) InputMap.ActionEraseEvents(action);
        else InputMap.AddAction(action);
        foreach (Key key in keys) InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = key });
    }

    private static void Mouse(string action, MouseButton button)
    {
        if (InputMap.HasAction(action)) InputMap.ActionEraseEvents(action);
        else InputMap.AddAction(action);
        InputMap.ActionAddEvent(action, new InputEventMouseButton { ButtonIndex = button });
    }
}
