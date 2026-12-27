namespace Estergon;

public partial class Soldier
{
    /// <summary>Taşıdığı bıçağın biçimi.</summary>
    public KnifeLook KnifeLook
    {
        get => (KnifeLook)Blade.Look;
        set => Blade.Equip(WeaponKind.Knife, (byte)value);
    }

    /// <summary>Elindeki silahın modeli.</summary>
    public GunModel InHand => Looks.Model(Weapon.Kind, Weapon.Look);
}
