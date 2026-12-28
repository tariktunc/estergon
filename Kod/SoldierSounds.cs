using System;
using System.Collections.Generic;
using Godot;

namespace Estergon;

/// <summary>Basılan zemin; sıra Sounds.Steps ile aynıdır.</summary>
public enum Footing : byte { Stone, Sand, Wood, Metal }

/// <summary>
/// Askerlerin hareket ve silah sesleri. Kendi sesin düz, başkalarınınki askerin yerinden ve yönlü gelir. Zıplama, iniş, silah değiştirme ve
/// şarjör askerin durumundan anlaşılır; ağdan gelen askerlerde de aynı yol işler, ayrı paket gerekmez.
/// </summary>
public partial class Effects
{
    /// <summary>Çarpışma kutusunda zeminin türünü tutan bilgi; olmayan yer taştır.</summary>
    public static readonly StringName FootingKey = "zemin";

    private const float Gravity = 13f; // Soldier ile aynı

    /// <summary>Bir askerin en son duyulan hâli.</summary>
    private sealed class Heard
    {
        public bool Alive, Jumped, Reloading, Empty;
        public float Age, Ground, Peak, Air, Reload, SinceLanding = 1f;
        public int Take, Rounds;
        public WeaponKind? Kind; // Eldeki silah; bomba eldeyken boş.
    }

    private readonly Dictionary<Soldier, Heard> _heard = [];

    /// <summary>Bir askerden ses çıktı (testler dinler).</summary>
    public event Action<Soldier, AudioStream>? Sounded;

    private Heard HeardOf(Soldier soldier)
    {
        if (!_heard.TryGetValue(soldier, out Heard? heard)) _heard[soldier] = heard = new Heard();
        return heard;
    }

    public override void _PhysicsProcess(double delta)
    {
        foreach (Soldier soldier in _match.Soldiers) Watch(soldier, HeardOf(soldier), (float)delta);
    }

    private void Watch(Soldier soldier, Heard was, float dt)
    {
        if (!soldier.Alive)
        {
            was.Alive = false;
            return;
        }
        float height = soldier.GlobalPosition.Y;
        if (!was.Alive || soldier.Age < was.Age) // Yeni doğdu
        {
            (was.Alive, was.Jumped, was.Reloading, was.Kind) = (true, false, false, InHand(soldier));
            (was.Ground, was.Peak, was.Air, was.SinceLanding, was.Age) = (height, height, 0f, 1f, soldier.Age);
            if (soldier.IsLocal) Drawn(soldier);
            return;
        }
        was.Age = soldier.Age;
        was.SinceLanding += dt;

        if (soldier.Grounded)
        {
            if (was.Air > 0.15f && was.Peak - height > 0.3f)
            {
                was.SinceLanding = 0f;
                Landed(soldier, Mathf.Sqrt(2f * Gravity * (was.Peak - height)));
            }
            (was.Ground, was.Peak, was.Air, was.Jumped) = (height, height, 0f, false);
        }
        else
        {
            was.Air += dt;
            was.Peak = Mathf.Max(was.Peak, height);
            if (!was.Jumped && was.Air < 0.25f && height - was.Ground > Mathf.Max(0.05f, was.Air * 2.5f)) // Kenardan düşen yükselmez.
            {
                was.Jumped = true;
                Body(soldier, Sounds.Jump, -21f, -8f, 10f, 30f);
            }
        }

        if (InHand(soldier) is var kind && kind != was.Kind)
        {
            was.Kind = kind;
            if (kind is not null) Drawn(soldier);
        }
        Reload(soldier, was, dt);
    }

    private static WeaponKind? InHand(Soldier soldier) => soldier.Held == HeldSlot.Bomb ? null : soldier.Weapon.Kind;

    private void Drawn(Soldier soldier)
    {
        if (soldier.Weapon.Kind == WeaponKind.Cutter) return; // Yeteneğin kendi sesi vardır.
        if (soldier.Slaps && soldier.Weapon.Spec.Melee) From(soldier, Sounds.SlapSwing, -20f, -14f, 4f, 20f); // Kınından çıkan bir şey yok: yalnız elin kalkışı.
        else From(soldier, Sounds.DrawOf(soldier.Weapon.Kind), -9f, -3f, 4f, 20f);
    }

    /// <summary>Şarjörün çıktığı ve takıldığı anlarda çalar; anlar elin hareketine uyar.</summary>
    private void Reload(Soldier soldier, Heard was, float dt)
    {
        bool now = soldier.Reloading;
        if (now && !was.Reloading) (was.Reload, was.Empty) = (0f, soldier.IsLocal && soldier.Weapon.Magazine == 0);
        was.Reloading = now;
        WeaponSpec gun = soldier.Weapon.Spec;
        if (gun.ShellTime > 0f)
        {
            Shells(soldier, was, gun, now, dt);
            return;
        }
        if (!now) return;
        float before = was.Reload, share = was.Reload += dt / gun.ReloadTime;
        bool At(float moment) => before < moment && share >= moment;
        WeaponKind kind = gun.Kind, moves = NativeModels.MovesOf(kind); // Anlar, silahın doldurma kaydına göredir.
        // Çıkarma, takma ve kurma kolu: ReloadTime'ın payı olarak. Başkalarının eli SoldierModel'deki hareketi yapar.
        (float pulled, float seated, float cocked) = !soldier.IsLocal ? (0.22f, 0.74f, moves == WeaponKind.Sniper ? 0.8f : 9f) : moves switch
        {
            WeaponKind.Carbine => (0.34f, 0.53f, was.Empty ? 0.68f : 9f),
            WeaponKind.Smg => was.Empty ? (0.08f, 0.42f, 0.6f) : (0.14f, 0.5f, 9f),
            WeaponKind.Sniper => (0.19f, 0.39f, 0.72f),
            WeaponKind.Rifle => (0.19f, 0.53f, 0.73f),
            WeaponKind.Lmg => (0.34f, 0.5f, 0.86f),
            _ => (0.2f, 0.6f, 9f),
        };
        if (At(pulled)) From(soldier, Sounds.MagazineOutOf(kind), -9f, -3f, 4f, 20f);
        if (At(seated)) From(soldier, Sounds.MagazineInOf(kind), -8f, -2f, 4f, 22f);
        if (At(cocked)) From(soldier, Sounds.DrawOf(kind), -11f, -4f, 4f, 20f);
        // Makineli tüfeğin kapağı açılır, kaldırılır ve şerit takılınca kapanır.
        if (moves == WeaponKind.Lmg && soldier.IsLocal && (At(0.08f) || At(0.25f) || At(0.69f))) From(soldier, Sounds.Lid, -9f, -3f, 4f, 20f);
    }

    /// <summary>Fişek fişek doldurma: başta silah açılır, sonra her fişek ayrı duyulur. Kendi fişeklerin mermi sayısından, başkalarınınki süreden bilinir.</summary>
    private void Shells(Soldier soldier, Heard was, WeaponSpec gun, bool now, float dt)
    {
        int had = was.Rounds;
        was.Rounds = soldier.Weapon.Magazine;
        float before = was.Reload;
        if (now)
        {
            was.Reload += dt;
            if (before <= 0f) From(soldier, Sounds.MagazineOutOf(gun.Kind), -9f, -3f, 4f, 20f);
        }
        static int In(float time, WeaponSpec gun) => Mathf.FloorToInt((time - Weapon.ShellEntry) / gun.ShellTime);
        bool shell = soldier.IsLocal ? was.Rounds == had + 1 : now && In(was.Reload, gun) > Mathf.Max(0, In(before, gun));
        if (shell) From(soldier, Sounds.ShellIn, -9f, -3f, 4f, 20f);
    }

    /// <summary>
    /// Asker bir adım attı. Kendi adımın atışından en az 20 dB kısık, arka planda kalır; rakibinki yakında kulağı doldurmaz, uzaktan yönü seçilir.
    /// Eğilenin ve sessiz ilerleyenin adımını yalnız kendisi, çok hafif duyar.
    /// </summary>
    /// <param name="pace">Adımın duyulan bölümündeki hız, 0: sessiz adım. Verilmezse askerin o anki hâline bakılır.</param>
    public void Footstep(Soldier soldier, float? pace = null)
    {
        float loud = pace ?? soldier.HorizontalSpeed;
        bool hushed = soldier.Hushed || (pace is null ? soldier.Crouching || soldier.Silent : loud <= 0f);
        if (hushed && !soldier.IsLocal) return;
        Heard was = HeardOf(soldier);
        if (was.SinceLanding < 0.15f) return; // İniş sesi adımı da içerir.
        AudioStream[] takes = Sounds.Steps[(int)Under(soldier)];
        was.Take = (was.Take + GD.RandRange(1, takes.Length - 1)) % takes.Length; // Aynı kayıt art arda çalmaz.
        bool slow = loud < Soldier.RunSpeed * 0.75f;
        (float own, float volume, float unit, float reach) =
            hushed ? (-29f, 0f, 0f, 0f) : slow ? (-24.5f, -12f, 10f, 24f) : (-18.5f, -5f, 14f, 55f);
        From(soldier, takes[was.Take], own, volume, unit, reach);
    }

    /// <summary>Asker yerde kaymaya başladı.</summary>
    public void Slide(Soldier soldier) => Body(soldier, Sounds.Slide, -20f, -7f, 12f, 38f);

    /// <summary>Yere iniş; hızlı düşen daha gür ve uzaktan duyulur.</summary>
    private void Landed(Soldier soldier, float speed)
    {
        float hard = Mathf.Clamp((speed - 2.5f) / 6f, 0f, 1f);
        Body(soldier, Under(soldier) == Footing.Sand ? Sounds.LandSand : Sounds.Land, Mathf.Lerp(-25f, -18.5f, hard), Mathf.Lerp(-13f, -4f, hard), 12f, Mathf.Lerp(28f, 50f, hard));
    }

    /// <summary>Bedenin yere değişi: sessiz ayağın sesini yalnız kendisi duyar.</summary>
    private void Body(Soldier soldier, AudioStream stream, float own, float volume, float unit, float reach)
    {
        if (soldier.IsLocal || !soldier.Hushed) From(soldier, stream, own, volume, unit, reach);
    }

    /// <summary>Askerden çıkan ses: kendininki düz, başkasınınki yerinden ve yönlü.</summary>
    private void From(Soldier soldier, AudioStream stream, float own, float volume, float unit, float reach)
    {
        Sounded?.Invoke(soldier, stream);
        if (soldier.IsLocal) Flat(stream, own, (float)GD.RandRange(0.95, 1.05));
        else Voice(stream, soldier.GlobalPosition + Vector3.Up, volume, unit, reach: reach, top: volume);
    }

    private readonly PhysicsRayQueryParameters3D _ray = new() { CollisionMask = Layers.World };

    /// <summary>Askerin ayağının altındaki zemin.</summary>
    private Footing Under(Soldier soldier) => Under(soldier.GlobalPosition);

    private Footing Under(Vector3 at)
    {
        (_ray.From, _ray.To) = (at + Vector3.Up * 0.3f, at + Vector3.Down * 0.5f);
        using Godot.Collections.Dictionary hit = GetWorld3D().DirectSpaceState.IntersectRay(_ray);
        if (hit.Count == 0 || hit["collider"].AsGodotObject() is not CollisionObject3D body) return Footing.Stone;
        GodotObject part = body.ShapeOwnerGetOwner(body.ShapeFindOwner(hit["shape"].AsInt32()));
        return part.HasMeta(FootingKey) ? (Footing)part.GetMeta(FootingKey).AsInt32() : Footing.Stone;
    }
}
