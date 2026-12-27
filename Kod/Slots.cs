using Godot;

namespace Estergon;

/// <summary>
/// Askerin yuvaları: ana silah, tabanca, bıçak ve bomba. Her silahın şarjörü ve yedeği kendinindir, yuva değişince korunur.
/// </summary>
public partial class Soldier
{
    /// <summary>Şu an eldeki yuva ve ondan önceki (Q ona döner).</summary>
    public HeldSlot Held { get; private set; }
    public HeldSlot Previous { get; private set; } = HeldSlot.Pistol;
    private HeldSlot _before; // Bomba ele alınmadan önceki Previous

    public Weapon Main { get; } = new();
    public Weapon Sidearm { get; } = new(WeaponKind.Pistol);
    private readonly Weapon _blade = new(WeaponKind.Knife);

    /// <summary>Eldeki silah. Bomba eldeyken ana silahtır, ama ateş etmez ve nişan almaz.</summary>
    public Weapon Weapon => In(Held);
    /// <summary>Yuvadaki silah.</summary>
    public Weapon In(HeldSlot slot) => slot switch { HeldSlot.Pistol => Sidearm, HeldSlot.Knife => _blade, _ => Main };

    private bool Aiming => Cmd.Aim && Held != HeldSlot.Bomb && !Weapon.Spec.Melee;

    /// <summary>Bu silah askerin üstünde mi? Konuğun bildirdiği atışı denetlemek için.</summary>
    public bool Carries(WeaponKind kind) => kind is WeaponKind.Pistol or WeaponKind.Knife || kind == Main.Kind;

    /// <summary>Ana silahı içindeki mermilerle değiştirir ve ele alır (yerden alınan ya da üste seçilen silah).</summary>
    public void TakeMain(WeaponKind kind, int magazine, int reserve)
    {
        Main.Equip(kind);
        Main.Load(magazine, reserve);
        Switch(HeldSlot.Main);
    }

    /// <summary>Başka bilgisayardaki askerin elindekini gösterir; ana silahı elinde olmasa da akılda kalır.</summary>
    public void Show(WeaponKind kind)
    {
        if (Arsenal.Of(kind).Main && Main.Kind != kind) Main.Equip(kind);
        Hold(kind switch { WeaponKind.Pistol => HeldSlot.Pistol, WeaponKind.Knife => HeldSlot.Knife, _ => HeldSlot.Main });
    }

    private void Hold(HeldSlot slot)
    {
        if (slot != Held) Switch(slot);
    }

    private void Switch(HeldSlot slot)
    {
        if (Held == HeldSlot.Bomb && slot != Held)
        {
            Belt.PutAway();
            if (slot == Previous) Previous = _before; // Bomba araya girmemiş sayılır: Q yine ondan önceki silaha döner.
            Held = slot;
        }
        else if (slot != Held)
        {
            if (slot == HeldSlot.Bomb) _before = Previous;
            (Previous, Held) = (Held, slot);
        }
        Weapon.Draw();
        AimAmount = 0f;
    }

    /// <summary>Doğunca her silah dolar ve ana silah ele gelir.</summary>
    private void Rearm()
    {
        foreach (Weapon weapon in new[] { Main, Sidearm, _blade }) weapon.Refill();
        Belt.Refill();
        (Held, Previous) = (HeldSlot.Main, HeldSlot.Pistol);
    }
}
