using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Önerilen silah ve kartta yazan nedeni.</summary>
public readonly record struct GunTip(WeaponKind Kind, string Reason);

/// <summary>Ölünce gösterilen öneriler: seni öldüren silah, öldüğün uzaklığa uygun silah ve bu maçta en çok işine yarayan silah.</summary>
public sealed class GunAdvice
{
    /// <summary>Yakın ve uzak sayılan sınırlar (metre).</summary>
    public const float Near = 12f, Far = 30f;

    private readonly Dictionary<WeaponKind, int> _kills = []; // Yerel oyuncunun bu maçta ana silahlarıyla öldürdükleri
    private WeaponKind? _killer;
    private float _distance = -1f;

    public void Note(DamageInfo info)
    {
        if (!info.Fatal) return;
        if (info.Victim.IsLocal)
        {
            bool shot = info.Attacker != info.Victim && info.Cause == DamageCause.Weapon; // Düşerek ya da bombayla ölünce ne vuran silah vardır ne uzaklık.
            _killer = shot && Arsenal.Of(info.Kind).Main ? info.Kind : null;
            _distance = shot ? info.Attacker.GlobalPosition.DistanceTo(info.Victim.GlobalPosition) : -1f;
        }
        else if (info.Attacker.IsLocal && info.Cause == DamageCause.Weapon && Arsenal.Of(info.Kind).Main) _kills[info.Kind] = _kills.GetValueOrDefault(info.Kind) + 1;
    }

    /// <summary>En çok üç öneri; aynı silah ikinci kez yazılmaz, hepsi seçilebilen silahlardır.</summary>
    public List<GunTip> Tips()
    {
        var tips = new List<GunTip>();
        void Add(WeaponKind kind, string reason)
        {
            if (tips.All(t => t.Kind != kind)) tips.Add(new GunTip(kind, reason));
        }
        if (_killer is { } killer) Add(killer, Words.Of("SENİ BU VURDU"));
        if (_distance >= 0f) Add(Suited(_distance), Words.Of(_distance >= Far ? "UZAK MESAFE" : _distance < Near ? "YAKIN MESAFE" : "ORTA MESAFE"));
        if (_kills.Count > 0) Add(_kills.MaxBy(k => k.Value).Key, Words.Of("EN ÇOK İŞİNE YARAYAN"));
        return tips;
    }

    /// <summary>Uzakta tek mermisi en ağır olan; yakında ve ortada gövdeden en çabuk öldüren dürbünsüz silah, eşitse saniyede en çok hasar veren.</summary>
    public static WeaponKind Suited(float distance)
    {
        if (distance >= Far) return Arsenal.Mains.MaxBy(w => w.Damage(distance, false))!.Kind;
        float Shot(WeaponSpec gun) => gun.Damage(distance, false) * gun.Pellets * (gun.Pellets > 1 && distance > 7f ? 0.5f : 1f); // Uzaklaşınca saçmaların yarısı boşa gider.
        return Arsenal.Mains.Where(w => w.AimZoom > 0.5f)
            .OrderBy(w => (Mathf.CeilToInt(Soldier.MaxHealth / Shot(w)) - 1) * w.FireInterval)
            .ThenByDescending(w => Shot(w) / w.FireInterval * w.Mobility).First().Kind;
    }
}

public partial class Match
{
    private readonly Dictionary<int, WeaponKind> _choices = []; // Oda sahibinde: konukların seçtiği ana silahlar

    /// <summary>Yerel oyuncuya ölünce verilen öneriler.</summary>
    public GunAdvice Advice { get; } = new();
    /// <summary>Tanınmadığı ya da ana silah olmadığı için geri çevrilen seçimler.</summary>
    public int RejectedChoices { get; private set; }

    /// <summary>Oda sahibinde: konuk ana silahını seçti. Şimdi değiştirebiliyorsa hemen, yoksa sonraki doğuşunda eline gelir.</summary>
    public bool RemoteChoice(int peer, int kind)
    {
        if (!Authority || SoldierOf(peer) is not { } soldier) return false;
        if (kind < 0 || kind >= Arsenal.All.Count || !Arsenal.All[kind].Main)
        {
            RejectedChoices++;
            return false;
        }
        foreach (int gone in _choices.Keys.Where(p => SoldierOf(p) is null).ToList()) _choices.Remove(gone); // Odadan ayrılanlar birikmesin.
        _choices[peer] = (WeaponKind)kind;
        if (soldier.Main.Kind != (WeaponKind)kind && CanSwapWeapon(soldier)) GiveMain(soldier, (WeaponKind)kind);
        return true;
    }

    /// <summary>Konuğun seçtiği ana silah; henüz bildirmediyse elindeki.</summary>
    public WeaponKind ChoiceOf(Soldier soldier) => _choices.TryGetValue(_slots[soldier.Id].Peer, out WeaponKind kind) ? kind : soldier.Main.Kind;

    private static void GiveMain(Soldier soldier, WeaponKind kind) => soldier.TakeMain(kind, Arsenal.Of(kind).MagazineSize, Arsenal.Of(kind).StartReserve);
}
