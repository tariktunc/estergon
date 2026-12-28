using Godot;

namespace Estergon;

public enum Team { Blue = 0, Red = 1 }

public enum Difficulty { Easy, Normal, Hard }

/// <summary>Takım savaşı, bölge kapmaca ve herkesin tek başına olduğu Deathmatch.</summary>
public enum GameMode { TeamBattle, Conquest, Deathmatch }

/// <summary>Askerin üstündeki yuvalar; sıraları 1-2-3-4 tuşlarınındır.</summary>
public enum HeldSlot : byte { Main, Pistol, Knife, Bomb }

/// <summary>Hasarı ne verdi: elindeki silah, patlama ya da ateş.</summary>
public enum DamageCause : byte { Weapon, Blast, Fire }

/// <summary>
/// Bir askerin tek bir fizik karesindeki isteği. Oyuncu da bot da yalnızca bunu doldurur.
/// </summary>
public struct SoldierCommand
{
    public Vector2 Move;   // X: sağ(+)/sol(-), Y: geri(+)/ileri(-)
    public float Yaw;
    public float Pitch;
    public bool Jump, Crouch, Slide, Fire, Aim, Reload;
    /// <summary>Sessiz ilerleme: yavaşlar, adımı duyulmaz.</summary>
    public bool Silent;
    /// <summary>Seçili bombayı hızlı atma tuşu: basılıyken hazırlanır, bırakınca atılır.</summary>
    public bool Throw;
    /// <summary>Elinde olmasını istediği yuva.</summary>
    public HeldSlot Slot;
    /// <summary>Bomba eldeyken sıradaki türe geç.</summary>
    public bool NextBomb;
    /// <summary>Karakterin yetenekleri: E, R ve T. Basılı kalan bir kez sayılır.</summary>
    public bool Skill1, Skill2, Skill3;
}

public readonly record struct ShotInfo(Soldier Shooter, Vector3 From, Vector3 To, Vector3 Normal, Soldier? Victim, bool HitWorld, WeaponKind Kind);

/// <summary>Kind: vuran silah; bombada saldıranın o an elindekidir, asıl neden Cause'dadır. Amount: cana giden, Soaked: kalkanın emdiği hasar. Echo: bu isabetin işareti atışı yapan ekranda zaten gösterildi, yalnızca sonucu geldi.</summary>
public readonly record struct DamageInfo(Soldier Attacker, Soldier Victim, float Amount, bool Headshot, bool Fatal, WeaponKind Kind, bool Echo = false, DamageCause Cause = DamageCause.Weapon, float Soaked = 0f);

public enum SlotKind : byte { Bot, Player, Empty }

/// <summary>Maçtaki bir asker yeri: kim oynuyor? Peer, ağdaki oyuncunun numarasıdır (oda sahibi 1).</summary>
public readonly record struct Slot(int Id, Team Team, SlotKind Kind, int Peer, string Name, CharacterKind Look = CharacterKind.Ceri);

public sealed class MatchSettings
{
    public GameMode Mode = GameMode.TeamBattle;
    /// <summary>Maps.All içindeki sıra.</summary>
    public int Map = Maps.Default;
    public int TeamSize = 4;
    public Difficulty Difficulty = Difficulty.Normal;
    public bool AllBots;
    public bool FillWithBots = true;
    public float TimeLimit = 600f;
    /// <summary>Botların huy dağıtımının tohumu; 0 her maçta başka dağıtır. Ağda gitmez, huyları oda sahibi bilir.</summary>
    public ulong BotSeed;

    /// <summary>Takım yok: herkes herkesin rakibi.</summary>
    public bool Solo => Mode == GameMode.Deathmatch;
    /// <summary>Maçtaki asker sayısı.</summary>
    public int Places => TeamSize * 2;

    /// <summary>Kapmacada bölge puanı (iki bölgede öldürmeler de eklenir), takım savaşında takımın, Deathmatch'te tek kişinin öldürme sayısı. Ağda tek bayt gider: en çok 255.</summary>
    public int ScoreLimit => Mode switch
    {
        GameMode.Conquest => 200,
        GameMode.Deathmatch => TeamSize switch { 1 => 10, 2 => 15, 4 => 25, _ => 30 },
        _ => TeamSize switch { 1 => 10, 2 => 15, 4 => 30, 6 => 40, _ => 50 },
    };
    /// <summary>
    /// Öldürme takıma puan getirir mi? Takım savaşında ve iki bölgeli kapmacada: iki bölge varken her takım birini tutar,
    /// bölge puanları başa baş gider; maçı çatışmayı kazanan alır. Üç bölgede çoğunluk zaten bir takımdadır.
    /// </summary>
    public bool KillsScore => Mode == GameMode.TeamBattle || (Mode == GameMode.Conquest && Maps.Of(Map).Zones.Length == 2);
    public string ModeName => Mode switch { GameMode.Conquest => Words.Of("BÖLGE KAPMACA"), GameMode.Deathmatch => Words.Of("DEATHMATCH"), _ => Words.Of("TAKIM SAVAŞI") };
}

public static class Palette
{
    public static readonly Color Blue = new("3fa9f5");
    public static readonly Color Red = new("f0483e");
    public static readonly Color Accent = new("ffb24d");
    public static readonly Color Green = new("7ed957");
    public static readonly Color Text = new("f2f0ea");
    public static readonly Color Muted = new("a7adb3");

    public static Color Of(Team t) => t == Team.Blue ? Blue : Red;
    public static string NameOf(Team t) => t == Team.Blue ? Names.Blue : Names.Red;
}

public static class Layers
{
    public const uint World = 1;
    public const uint Soldiers = 2;
}
