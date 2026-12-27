using System.Collections.Generic;
using Godot;

namespace Estergon;

/// <summary>
/// Bıçağın biçimlerinin modelleri. Askerin tutuşu, savuruşu ve ekrandaki yeri hepsinde klasiğinkidir; parmaklar dosyada her birinin
/// kabzasına ayrı oturur. Dosyaları Kaynak/bicak/uret.py üretir, ucun yerini de o yazdırır. Tokatta bıçak yoktur, dosyası yalnız koldur.
/// </summary>
public static class KnifeModels
{
    private static readonly Dictionary<KnifeLook, GunModel> Made = new()
    {
        [KnifeLook.Kelebek] = Blade("kelebek", new(0.002f, 0.079f, -0.048f)),
        [KnifeLook.Pala] = Blade("pala", new(-0.002f, 0.170f, -0.101f)),
        [KnifeLook.Caki] = Blade("caki", new(-0.001f, 0.069f, -0.044f)),
        [KnifeLook.Tokat] = new() { Kind = WeaponKind.Knife, Name = Slap.Name, Muzzle = Slap.Tip, Port = Vector3.Zero, Kick = 0f, Hold = Slap.Hold },
    };

    /// <summary>Biçimin modeli; modeli daha gelmemiş olan klasik bıçakla görünür.</summary>
    public static GunModel Of(KnifeLook look) => Made.GetValueOrDefault(look, GunModel.Of(WeaponKind.Knife));

    /// <summary>Klasiğin dışındakiler (o, GunModel.All içindedir).</summary>
    public static IEnumerable<GunModel> All => Made.Values;

    private static GunModel Blade(string name, Vector3 tip) => new()
    {
        Kind = WeaponKind.Knife, Name = name, Light = true, Muzzle = tip, Port = Vector3.Zero, Kick = 0f, Hold = GunModel.Of(WeaponKind.Knife).Hold,
    };
}
