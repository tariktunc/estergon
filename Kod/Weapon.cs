using System;
using System.Collections.Generic;
using Godot;

namespace KasabaCephesi;

public enum WeaponKind : byte { Carbine, Smg, Sniper }

/// <summary>Bir silahın bütün sayıları. Oynanış dengesi yalnızca Arsenal'daki üç tanımdan ayarlanır.</summary>
public sealed record WeaponSpec
{
    public required WeaponKind Kind { get; init; }
    public required string Name { get; init; }
    public required string Hint { get; init; }

    public required int MagazineSize { get; init; }
    public required int StartReserve { get; init; }
    /// <summary>İki mermi arasındaki süre (saniye).</summary>
    public required float FireInterval { get; init; }
    public required float ReloadTime { get; init; }

    public required float NearDamage { get; init; }
    public required float FarDamage { get; init; }
    public required float FalloffStart { get; init; }
    public required float FalloffEnd { get; init; }
    public required float HeadMultiplier { get; init; }

    /// <summary>Sapma (derece): kalçadan, koşarken eklenen, nişanda koşarken eklenen ve mermi başına artış.</summary>
    public required float HipSpread { get; init; }
    public required float MoveSpread { get; init; }
    public required float AimMoveSpread { get; init; }
    public required float Bloom { get; init; }

    /// <summary>Nişan alma süresi (saniye) ve nişanda görüş açısının çarpanı (küçük: daha çok yaklaşır).</summary>
    public required float AimTime { get; init; }
    public required float AimZoom { get; init; }
    /// <summary>Taşıyanın hız çarpanı.</summary>
    public required float Mobility { get; init; }
    /// <summary>Mermi başına yukarı geri tepme (derece).</summary>
    public required float Recoil { get; init; }

    /// <summary>Atış sesinin inceliği ve gürlüğü (dB); küçük değer daha tok ses verir.</summary>
    public required (float Pitch, float Volume) Sound { get; init; }

    public float Damage(float distance, bool headshot)
    {
        float t = Mathf.Clamp((distance - FalloffStart) / (FalloffEnd - FalloffStart), 0f, 1f);
        float damage = Mathf.Lerp(NearDamage, FarDamage, t);
        return headshot ? damage * HeadMultiplier : damage;
    }
}

/// <summary>Oyundaki üç silah. Sıraları 1-2-3 tuşlarının ve ağ paketlerinin sırasıdır.</summary>
public static class Arsenal
{
    public static readonly IReadOnlyList<WeaponSpec> All =
    [
        new WeaponSpec
        {
            Kind = WeaponKind.Carbine, Name = Names.Carbine, Hint = "Karabina, dengeli",
            MagazineSize = 30, StartReserve = 120, FireInterval = 60f / 650f, ReloadTime = 2.1f,
            NearDamage = 26f, FarDamage = 17f, FalloffStart = 28f, FalloffEnd = 70f, HeadMultiplier = 2f,
            HipSpread = 1.9f, MoveSpread = 1.6f, AimMoveSpread = 0.55f, Bloom = 0.45f,
            AimTime = 0.18f, AimZoom = 0.66f, Mobility = 1f, Recoil = 0.47f, Sound = (1f, 0f),
        },
        new WeaponSpec
        {
            Kind = WeaponKind.Smg, Name = Names.Smg, Hint = "Makineli, yakında güçlü",
            MagazineSize = 32, StartReserve = 160, FireInterval = 60f / 900f, ReloadTime = 1.8f,
            NearDamage = 21f, FarDamage = 11f, FalloffStart = 14f, FalloffEnd = 40f, HeadMultiplier = 1.8f,
            HipSpread = 1.5f, MoveSpread = 0.9f, AimMoveSpread = 0.45f, Bloom = 0.30f,
            AimTime = 0.14f, AimZoom = 0.74f, Mobility = 1.08f, Recoil = 0.34f, Sound = (1.32f, -2f),
        },
        new WeaponSpec
        {
            Kind = WeaponKind.Sniper, Name = Names.Sniper, Hint = "Nişancı, uzakta tek atış",
            MagazineSize = 5, StartReserve = 25, FireInterval = 1.35f, ReloadTime = 2.9f,
            NearDamage = 80f, FarDamage = 70f, FalloffStart = 40f, FalloffEnd = 90f, HeadMultiplier = 2.5f,
            HipSpread = 4.5f, MoveSpread = 2.4f, AimMoveSpread = 1.6f, Bloom = 0.8f,
            AimTime = 0.27f, AimZoom = 0.24f, Mobility = 0.93f, Recoil = 2.4f, Sound = (0.62f, 4f),
        },
    ];

    public static WeaponSpec Of(WeaponKind kind) => All[Math.Clamp((int)kind, 0, All.Count - 1)];
}

/// <summary>Bir askerin elindeki silah: şarjör, ateş hızı, dağılma.</summary>
public sealed class Weapon
{
    public const float Range = 250f;
    /// <summary>Silah değiştirince ateş edilemeyen süre.</summary>
    public const float SwapTime = 0.7f;

    private float _cooldown;
    private float _sinceShot; // Son atıştan beri geçen süre
    private float _bloom; // Son atışın açtığı, sonraki mermiye işleyen dağılma (derece)
    private float _swapLeft;

    public WeaponSpec Spec { get; private set; } = Arsenal.Of(WeaponKind.Carbine);
    public WeaponKind Kind => Spec.Kind;
    public int Magazine { get; private set; }
    public int Reserve { get; private set; }
    public float ReloadLeft { get; private set; }
    public bool Reloading => ReloadLeft > 0f;
    /// <summary>Şarjör değişiminin ne kadarı bitti (0-1).</summary>
    public float ReloadShare => Mathf.Clamp(1f - ReloadLeft / Spec.ReloadTime, 0f, 1f);
    /// <summary>Az mermi kaldı uyarısının sınırı.</summary>
    public int LowAmmo => Mathf.Max(1, Mathf.RoundToInt(Spec.MagazineSize * 0.2f));
    /// <summary>Botlarda yedek mermi bitmez.</summary>
    public bool InfiniteReserve { get; set; }

    public Weapon() => Refill();

    /// <summary>Başka bir silahı dolu olarak ele alır.</summary>
    public void Equip(WeaponKind kind)
    {
        Spec = Arsenal.Of(kind);
        Refill();
        _swapLeft = SwapTime;
    }

    public void Refill()
    {
        Magazine = Spec.MagazineSize;
        Reserve = Spec.StartReserve;
        ReloadLeft = _cooldown = _bloom = _swapLeft = 0f;
        _sinceShot = 1f;
    }

    public void AddReserve(int amount) => Reserve = Mathf.Min(Spec.StartReserve, Reserve + amount);

    /// <summary>Bir fizik karesi ilerletir; bu karede mermi çıktıysa true döner.</summary>
    public bool Tick(float dt, in SoldierCommand cmd, bool canFire)
    {
        // Alt sınır -dt: atış hızı 60 Hz'e yuvarlanmaz, artan süre sonraki mermiye taşınır.
        _cooldown = Mathf.Max(_cooldown - dt, -dt);
        // Seri atış boyunca açık kalır, tetik bırakılınca çeyrek saniyede kapanır.
        _sinceShot += dt;
        _bloom = Mathf.Clamp(Spec.Bloom - 5f * (_sinceShot - 0.1f), 0f, Spec.Bloom);
        _swapLeft = Mathf.Max(0f, _swapLeft - dt);

        if (Reloading)
        {
            ReloadLeft -= dt;
            if (ReloadLeft <= 0f) FinishReload();
            return false;
        }

        // Kurmalı tüfekte son mermiden sonra önce kol çekilir, sonra şarjör değişir.
        bool hasReserve = InfiniteReserve || Reserve > 0, settled = _cooldown <= 0f || Spec.FireInterval < 0.5f;
        if (hasReserve && settled && (Magazine == 0 || (cmd.Reload && Magazine < Spec.MagazineSize)))
        {
            ReloadLeft = Spec.ReloadTime;
            return false;
        }

        if (!cmd.Fire || !canFire || Magazine == 0 || _cooldown > 0f || _swapLeft > 0f) return false;

        Magazine--;
        _cooldown += Spec.FireInterval;
        _sinceShot = 0f;
        return true;
    }

    private void FinishReload()
    {
        ReloadLeft = 0f;
        int need = Spec.MagazineSize - Magazine;
        int take = InfiniteReserve ? need : Mathf.Min(need, Reserve);
        Magazine += take;
        if (!InfiniteReserve) Reserve -= take;
    }

    /// <summary>Merminin sapabileceği en büyük açı (derece).</summary>
    public float SpreadDegrees(float horizontalSpeed, bool onFloor, bool crouching, float aim)
    {
        float moving = Mathf.Clamp(horizontalSpeed / 5f, 0f, 1.4f);
        float hip = Spec.HipSpread + Spec.MoveSpread * moving + _bloom;
        float sights = 0.08f + Spec.AimMoveSpread * moving + _bloom * 0.18f;
        float spread = Mathf.Lerp(hip, sights, aim);
        if (crouching) spread *= 0.7f;
        if (!onFloor) spread += 3.5f;
        return spread;
    }
}
