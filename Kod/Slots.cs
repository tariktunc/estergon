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
    public Weapon Blade { get; } = new(WeaponKind.Knife);

    /// <summary>Eldeki silah. Bomba eldeyken ana silahtır, ama ateş etmez ve nişan almaz.</summary>
    public Weapon Weapon => In(Held);
    /// <summary>Yuvadaki silah.</summary>
    public Weapon In(HeldSlot slot) => slot switch { HeldSlot.Pistol => Sidearm, HeldSlot.Knife => Blade, _ => Main };

    private bool Aiming => Cmd.Aim && Held != HeldSlot.Bomb && !Weapon.Spec.Melee;

    /// <summary>Bu silah askerin üstünde mi? Konuğun bildirdiği atışı denetlemek için.</summary>
    public bool Carries(WeaponKind kind) => kind switch
    {
        WeaponKind.Cutter => MayCut,
        WeaponKind.Knife => true, // Keski çıkınca da kınındadır.
        _ => In(Arsenal.Of(kind).Slot).Kind == kind,
    };

    /// <summary>Doğmadan önce seçilen ana silah, tabanca ve bıçak yuvalarına konur.</summary>
    public void Arm(Loadout gear)
    {
        for (var slot = HeldSlot.Main; slot <= HeldSlot.Knife; slot++) In(slot).Equip(gear.In(slot).Kind, gear.In(slot).Look);
    }

    /// <summary>Seçilen bir silahı dolu olarak yuvasına koyar ve ele alır; zaten oradaysa bir şey değişmez.</summary>
    public bool Give(WeaponKind kind, byte look)
    {
        HeldSlot slot = Arsenal.Of(kind).Slot;
        if (kind == WeaponKind.Knife && Blade.Kind == WeaponKind.Cutter) // Kınındaki değişir, keski elde kalır.
        {
            _sheathed = look;
            return false;
        }
        if ((In(slot).Kind, In(slot).Look) == (kind, look)) return false;
        In(slot).Equip(kind, look);
        Switch(slot);
        return true;
    }

    /// <summary>Ana silahı içindeki mermilerle değiştirir ve ele alır (yerden alınan silah).</summary>
    public void TakeMain(WeaponKind kind, int magazine, int reserve, byte look = 0)
    {
        Main.Equip(kind, look);
        Main.Load(magazine, reserve);
        Switch(HeldSlot.Main);
    }

    /// <summary>Başka bilgisayardaki askerin elindekini gösterir; öbür yuvalarındaki elinde olmasa da akılda kalır.</summary>
    public void Show(WeaponKind kind, byte look)
    {
        HeldSlot slot = Arsenal.Of(kind).Slot;
        if (kind == WeaponKind.Cutter) Unsheathe(look);
        else if (slot != HeldSlot.Knife) Sheathe();
        if ((In(slot).Kind, In(slot).Look) != (kind, look)) In(slot).Equip(kind, look);
        Hold(slot);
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
        foreach (Weapon weapon in new[] { Main, Sidearm, Blade }) weapon.Refill();
        Belt.Refill();
        (Held, Previous) = (HeldSlot.Main, HeldSlot.Pistol);
    }
}
