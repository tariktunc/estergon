using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Botların silahları seçişi ve kullanışı: hangisini ne sıklıkta alır, bir basışta kaç mermi atar, hangi uzaklıkta durur.</summary>
public static class BotGuns
{
    /// <summary>Türlerin payı (yüzde).</summary>
    private static readonly (GunClass Class, float Share)[] Classes =
        [(GunClass.Rifle, 44f), (GunClass.Smg, 21f), (GunClass.Sniper, 12f), (GunClass.Shotgun, 14f), (GunClass.Lmg, 9f)];

    /// <summary>Türü içinde az seçilenler; yazmayanın ağırlığı 1'dir.</summary>
    private static readonly Dictionary<WeaponKind, float> Rare = new() { [WeaponKind.Yildirim] = 0.7f, [WeaponKind.Akinci] = 0.5f, [WeaponKind.Sipahi] = 0.5f, [WeaponKind.Topuz] = 0.7f, [WeaponKind.Tufan] = 0.7f };

    /// <summary>Huyların sevdiği silahlar: keskin nişancı tüfeği, çevik hafif ve hızlı olanı, sinsi sessiz ya da dengeli olanı taşır.</summary>
    private static readonly WeaponKind[] Sharp = [WeaponKind.Sniper, WeaponKind.Sniper, WeaponKind.Simsek, WeaponKind.Simsek, WeaponKind.Yildirim, WeaponKind.Lacin],
        Agile = [WeaponKind.Smg, WeaponKind.Tazi, WeaponKind.Ari, WeaponKind.Cevik, WeaponKind.Cakal, WeaponKind.Turna, WeaponKind.Gurz],
        Sneaky = [WeaponKind.Baykus, WeaponKind.Baykus, WeaponKind.Golge, WeaponKind.Golge, WeaponKind.Carbine];

    /// <summary>Doğan botun silahı. last: önceki yaşamındaki silahı; aynısı arka arkaya gelmez.</summary>
    public static WeaponKind Pick(BotStyle style, WeaponKind? last, RandomNumberGenerator random)
    {
        while (true)
            if (Any(style, random) is var kind && kind != last) return kind;
    }

    /// <summary>Yan silahı: sık sık yerli ŞAHBAZ, yoksa herhangi biri.</summary>
    public static WeaponKind PickPistol(RandomNumberGenerator random) =>
        random.Randf() < 0.3f && Arsenal.Shown(WeaponKind.Sahbaz) ? WeaponKind.Sahbaz : Arsenal.Pistols[random.RandiRange(0, Arsenal.Pistols.Count - 1)].Kind;

    private static WeaponKind Any(BotStyle style, RandomNumberGenerator random)
    {
        (WeaponKind[] liked, float often) = style switch
        {
            BotStyle.Sharp => (Sharp, 0.5f),
            BotStyle.Agile => (Agile, 0.55f),
            BotStyle.Sneaky => (Sneaky, 0.6f),
            _ => ([], 0f),
        };
        liked = [.. liked.Where(Arsenal.Shown)]; // Her huyun sevdiklerinde eski silahlardan biri var: hiç boşalmaz.
        if (random.Randf() < often) return liked[random.RandiRange(0, liked.Length - 1)];
        GunClass wanted = Draw(Classes, random);
        return Draw([.. Arsenal.Mains.Where(w => w.Class == wanted).Select(w => (w.Kind, Rare.GetValueOrDefault(w.Kind, 1f)))], random);
    }

    /// <summary>Ağırlığına göre birini çeker.</summary>
    private static T Draw<T>((T Item, float Weight)[] all, RandomNumberGenerator random)
    {
        float left = random.Randf() * all.Sum(x => x.Weight);
        foreach ((T item, float weight) in all)
            if ((left -= weight) < 0f) return item;
        return all[^1].Item;
    }

    /// <summary>Bir basışta atacağı mermi sayısı.</summary>
    public static int Burst(WeaponSpec gun, float distance, RandomNumberGenerator random) => gun.Class switch
    {
        GunClass.Sniper => 1,
        GunClass.Shotgun => random.RandiRange(1, 2),
        GunClass.Lmg => distance > 30f ? random.RandiRange(4, 7) : random.RandiRange(7, 14),
        GunClass.Pistol when gun.FireInterval > 0.3f => random.RandiRange(1, 2),
        _ when gun.Kind is WeaponKind.Rifle or WeaponKind.Kaplan or WeaponKind.Vasak or WeaponKind.Mehmetcik => distance > 30f ? random.RandiRange(1, 3) : random.RandiRange(2, 4), // Sert tüfek az mermiyle öldürür.
        _ => distance > 30f ? random.RandiRange(2, 4) : random.RandiRange(4, 8),
    };

    /// <summary>Pompalıyla uzağa atmaz; doldururken iki fişek girince yeniden ateşe döner.</summary>
    public static bool Holds(Weapon gun, float distance) => gun.Spec.Class == GunClass.Shotgun && (distance > gun.Spec.FalloffEnd + 6f || (gun.Reloading && gun.Magazine < 2));

    /// <summary>Çatışırken durmak istediği uzaklık: yakına düşerse geri çekilir, uzağına düşerse yaklaşır.</summary>
    public static (float Near, float Far) Room(WeaponSpec gun) => gun.Class switch
    {
        GunClass.Smg => (3f, 13f),
        GunClass.Sniper => (16f, 60f),
        GunClass.Shotgun => (0f, gun.FalloffStart + 2f),
        GunClass.Lmg => (7f, 38f),
        _ when gun.Kind == WeaponKind.Cutter => (0f, gun.FalloffStart * 0.6f),
        _ when gun.Melee => (0f, 0.9f * Soldier.Scale),
        _ when gun.Kind is WeaponKind.Rifle or WeaponKind.Vasak or WeaponKind.Lacin or WeaponKind.Mehmetcik => (12f, 45f),
        _ when gun.Kind is WeaponKind.Turna or WeaponKind.Cakal => (4f, 26f),
        _ => (5f, 34f),
    };
}
