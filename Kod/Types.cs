using Godot;

namespace KasabaCephesi;

public enum Team { Blue = 0, Red = 1 }

public enum Difficulty { Easy, Normal, Hard }

/// <summary>Takım savaşı, bölge kapmaca ve herkesin tek başına olduğu Deathmatch.</summary>
public enum GameMode { TeamBattle, Conquest, Deathmatch }

/// <summary>
/// Bir askerin tek bir fizik karesindeki isteği. Oyuncu da bot da yalnızca bunu doldurur.
/// </summary>
public struct SoldierCommand
{
    public Vector2 Move;   // X: sağ(+)/sol(-), Y: geri(+)/ileri(-)
    public float Yaw;
    public float Pitch;
    public bool Jump, Sprint, Crouch, Fire, Aim, Reload;
}

public readonly record struct ShotInfo(Soldier Shooter, Vector3 From, Vector3 To, Vector3 Normal, Soldier? Victim, bool HitWorld);

/// <summary>Echo: bu isabetin işareti atışı yapan ekranda zaten gösterildi, yalnızca sonucu geldi.</summary>
public readonly record struct DamageInfo(Soldier Attacker, Soldier Victim, float Amount, bool Headshot, bool Fatal, bool Echo = false);

public enum SlotKind : byte { Bot, Player, Empty }

/// <summary>Maçtaki bir asker yeri: kim oynuyor? Peer, ağdaki oyuncunun numarasıdır (oda sahibi 1).</summary>
public readonly record struct Slot(int Id, Team Team, SlotKind Kind, int Peer, string Name);

public sealed class MatchSettings
{
    public GameMode Mode = GameMode.TeamBattle;
    public int TeamSize = 4;
    public Difficulty Difficulty = Difficulty.Normal;
    public bool AllBots;
    public bool FillWithBots = true;
    public float TimeLimit = 600f;

    /// <summary>Takım yok: herkes herkesin rakibi.</summary>
    public bool Solo => Mode == GameMode.Deathmatch;
    /// <summary>Maçtaki asker sayısı.</summary>
    public int Places => TeamSize * 2;

    /// <summary>Kapmacada bölge puanı, takım savaşında takımın, Deathmatch'te tek kişinin öldürme sayısı. Ağda tek bayt gider: en çok 255.</summary>
    public int ScoreLimit => Mode switch
    {
        GameMode.Conquest => 200,
        GameMode.Deathmatch => TeamSize switch { 1 => 10, 2 => 15, 4 => 25, _ => 30 },
        _ => TeamSize switch { 1 => 10, 2 => 15, 4 => 30, 6 => 40, _ => 50 },
    };
    public string ModeName => Mode switch { GameMode.Conquest => Words.Of("BÖLGE KAPMACA"), GameMode.Deathmatch => Words.Of("DEATHMATCH"), _ => Words.Of("TAKIM SAVAŞI") };
}

public static class Palette
{
    public static readonly Color Blue = new("3fa9f5");
    public static readonly Color Red = new("f0483e");
    public static readonly Color Accent = new("f28c28");
    public static readonly Color Green = new("7ed957");
    public static readonly Color Panel = new(0.035f, 0.045f, 0.055f, 0.72f);
    public static readonly Color Line = new(1f, 1f, 1f, 0.22f);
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
