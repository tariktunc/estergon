using System;
using System.Collections.Generic;
using System.Linq;

namespace Estergon;

/// <summary>Bıçağın biçimi; sıra ağdaki sayıdır, yenisi sona eklenir. Yalnız görünüştür, sayıları aynıdır; bir tek tokadın kuralı ayrıdır (Slap).</summary>
public enum KnifeLook : byte { Klasik, Kelebek, Pala, Caki, Sungu, Tokat }

/// <summary>Silahların görünüş baytı: bıçakta biçimi, ötekilerde deseni. Çizimi olmayan değer 0 (düz) sayılır.</summary>
public static class Looks
{
    /// <summary>Modeli gelen yeni bıçak biçimleri; buraya yazılan seçilebilir olur.</summary>
    private static readonly KnifeLook[] Ready = [KnifeLook.Kelebek, KnifeLook.Pala, KnifeLook.Caki, KnifeLook.Tokat];

    /// <summary>Seçilebilen bıçaklar. Denemede `--acik`: süngü dışında hepsi.</summary>
    public static readonly IReadOnlyList<KnifeLook> Knives =
        [KnifeLook.Klasik, .. Arsenal.Preview ? [KnifeLook.Kelebek, KnifeLook.Pala, KnifeLook.Caki, KnifeLook.Tokat] : Ready];

    public static byte Valid(WeaponKind kind, int look) => kind == WeaponKind.Cutter ? (byte)(look == Cutter.Long ? look : 0) :
        (Arsenal.Of(kind).Melee ? look is >= 0 and <= byte.MaxValue && Knives.Contains((KnifeLook)look) : look >= 0 && look < GunSkins.Count) ? (byte)look : (byte)0;

    /// <summary>Ekranda görünen ad: bıçakta biçiminin adı.</summary>
    public static string Title(WeaponKind kind, byte look) => kind != WeaponKind.Knife ? Arsenal.Of(kind).Name : (KnifeLook)look switch
    {
        KnifeLook.Kelebek => Words.Of("KELEBEK"),
        KnifeLook.Pala => Words.Of("PALA"),
        KnifeLook.Caki => Words.Of("ÇAKI"),
        KnifeLook.Sungu => Words.Of("SÜNGÜ"),
        KnifeLook.Tokat => Words.Of("TOKAT"),
        _ => Words.Of("KLASİK"),
    };

    /// <summary>Seçme ekranında adın yanında yazan kısa açıklama.</summary>
    public static string Hint(WeaponKind kind, byte look) => kind != WeaponKind.Knife ? Words.Of(Arsenal.Of(kind).Hint)
        : (KnifeLook)look == KnifeLook.Tokat ? Words.Of("Osmanlı tokadı, tek vuruşta öldürür") : Words.Of("Yalnız görünüşü değişir");

    /// <summary>Silahın deseni; bıçağın deseni yoktur.</summary>
    public static byte Skin(Weapon weapon) => weapon.Spec.Melee ? (byte)0 : weapon.Look;

    /// <summary>Askerin elindeki ve yerdeki model; bıçakta biçimine göre ayrılır.</summary>
    public static GunModel Model(WeaponKind kind, byte look) => kind == WeaponKind.Cutter ? Cutter.ModelOf(look) : Arsenal.Of(kind).Melee ? KnifeModels.Of((KnifeLook)look) : GunModel.Of(kind);
}

/// <summary>
/// Oyuncunun seçtikleri: ana silah, tabanca ve bıçağın biçimi. Konuk bunu maça girerken ve her seçiminde oda sahibine beş bayt olarak yollar.
/// </summary>
public readonly record struct Loadout(WeaponKind Main, byte MainLook, WeaponKind Pistol, byte PistolLook, byte Blade)
{
    public const int Size = 5;

    public byte[] Pack() => [(byte)Main, MainLook, (byte)Pistol, PistolLook, Blade];

    /// <summary>
    /// Ağdan gelen seçim; yanlış yuvadaki ya da tanınmayan silah varsa hiçbiri alınmaz, tanınmayan görünüş düz sayılır.
    /// Bu oyunda gizli olan silah kabul edilir: aynı ağ sürümündeki yeni oyunda açılmış olabilir, sayıları ikisinde de aynıdır.
    /// </summary>
    public static Loadout? Read(byte[] data)
    {
        if (data.Length != Size) return null;
        (WeaponKind main, WeaponKind pistol) = ((WeaponKind)data[0], (WeaponKind)data[2]);
        if (Arsenal.All.All(w => w.Kind != main || !w.Main) || Arsenal.All.All(w => w.Kind != pistol || w.Class != GunClass.Pistol)) return null;
        return new Loadout(main, Looks.Valid(main, data[1]), pistol, Looks.Valid(pistol, data[3]), Looks.Valid(WeaponKind.Knife, data[4]));
    }

    /// <summary>Bir yuvası değişmiş seçim. look: silahta desen, bıçakta biçim.</summary>
    public Loadout With(WeaponKind kind, byte look) => Arsenal.Of(kind).Slot switch
    {
        HeldSlot.Pistol => this with { Pistol = kind, PistolLook = look },
        HeldSlot.Knife => this with { Blade = look },
        _ => this with { Main = kind, MainLook = look },
    };

    public (WeaponKind Kind, byte Look) In(HeldSlot slot) => slot switch
    {
        HeldSlot.Pistol => (Pistol, PistolLook),
        HeldSlot.Knife => (WeaponKind.Knife, Blade),
        _ => (Main, MainLook),
    };
}
