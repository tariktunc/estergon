using Godot;

namespace Estergon;

/// <summary>
/// Haritaların askere göre ölçüleri. Hepsi Soldier.Scale'den çıkar ve hiçbiri tek bir haritaya bağlı değildir:
/// yeni harita kapısını, geçidini ve siperini buradan alır, yol ağını buradaki boyla kurar. --test=olcek bunlara uyulduğuna bakar.
/// </summary>
public static class Measures
{
    /// <summary>Askerin geçtiği her kapı, kemer ve tünel en az bu kadar yüksek ve geniştir (m).</summary>
    public const float DoorHeight = Soldier.StandHeight + 0.3f, DoorWidth = Soldier.Radius * 2f + 0.6f;

    /// <summary>İki siper ya da siper ile duvar arasında geçilebilen en dar aralık (m).</summary>
    public const float Gap = Soldier.Radius * 2f + 0.25f;

    /// <summary>Siperler 1,8 m'lik askere göre çizilmiştir; kurulurken yere bastıkları noktadan bu kadar büyür.</summary>
    public const float Cover = Soldier.Scale;

    /// <summary>Eğilen askeri, başı dışında ayakta duranı ve ayakta duranı bütünüyle örten siperin boyu (m).</summary>
    public const float LowCover = 0.9f * Cover, HighCover = 1.25f * Cover, FullCover = 1.75f * Cover;

    /// <summary>Yol ağının askeri (m). Boy, ağın 0,125 m'lik katlarına yukarı yuvarlanır.</summary>
    public const float WalkRadius = 0.5f, WalkHeight = 2.25f;
}
