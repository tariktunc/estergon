using Godot;

namespace Estergon;

/// <summary>
/// Fişek fişek doldurma. Kayıt: silah yan yatar, altı fişek tek tek girer, silah doğrulur. Doldurma eksik fişek kadar sürer: az fişekte
/// aradaki tekrarlar atlanır, altıdan çoğunda ilki yinelenir. İçeride en az bir fişek varken tetiğe yeniden basmak yarıda keser.
/// </summary>
public sealed partial class Weapon
{
    /// <summary>Kaydın başındaki yan yatma (WeaponSpec.ShellEntry yazmayan silahta), sonundaki doğrulma ve yarıda kesince ateşe hazırlanma süresi (saniye).</summary>
    public const float ShellEntry = 0.25f, ShellExit = 0.30f, ShellBreak = 0.15f;

    /// <summary>Kayıttaki fişek sayısı, bir fişeğin süresi ve kaydın boyu (saniye).</summary>
    private const float ClipShells = 6f, ClipShell = 0.5f;
    private float ClipLength => Spec.ShellEntry + ClipShells * ClipShell + ShellExit;

    private int _shells, _loaded; // Bu doldurmada girecek ve girmiş fişekler

    private float ShellTotal => Spec.ShellEntry + _shells * Spec.ShellTime + ShellExit;
    private float ReloadTotal => Spec.ShellTime > 0f ? ShellTotal : Spec.ReloadTime;

    /// <summary>Doldurma kaydının oynatılacak yeri (0-1).</summary>
    public float ReloadClip
    {
        get
        {
            if (Spec.ShellTime <= 0f) return ReloadShare;
            float turns = (ReloadLeft - ShellExit) / Spec.ShellTime; // Girecek fişek sayısı, kesirli
            float at = ReloadLeft > ShellTotal - Spec.ShellEntry ? ShellTotal - ReloadLeft
                : turns <= 0f ? ClipLength - ReloadLeft
                : Spec.ShellEntry + (ClipShells - (turns - Mathf.Max(0f, Mathf.Ceil(turns - ClipShells)))) * ClipShell;
            return Mathf.Clamp(at / ClipLength, 0f, 1f);
        }
    }

    private void StartReload()
    {
        int need = Spec.MagazineSize - Magazine;
        (_shells, _loaded) = (InfiniteReserve ? need : Mathf.Min(need, Reserve), 0);
        ReloadLeft = ReloadTotal;
    }

    /// <summary>Bir kare doldurur; pressed: tetiğe bu karede basıldı.</summary>
    private void LoadShells(bool pressed)
    {
        int due = Mathf.Min(_shells, Mathf.FloorToInt((ShellTotal - Spec.ShellEntry - ReloadLeft) / Spec.ShellTime + 0.001f));
        for (; _loaded < due; _loaded++)
        {
            Magazine++;
            if (!InfiniteReserve) Reserve--;
        }
        if (ReloadLeft > 0f && !(pressed && Magazine > 0)) return;
        if (ReloadLeft > 0f) _swapLeft = ShellBreak;
        ReloadLeft = 0f;
    }
}

/// <summary>Diğer askerlerin fişek dolduruşu: sol el cepten fişeği alır, alttaki yuvaya sürer.</summary>
public partial class SoldierModel
{
    private float _shellPhase; // 0: yuvada, yarısı: cepte

    private Transform3D LoadShells(Transform3D gun)
    {
        float cycle = _soldier.Weapon.Spec.ShellTime;
        if (_soldier.Reloading) _shellPhase = Mathf.PosMod(_reloadTime - _soldier.Weapon.Spec.ShellEntry, cycle) / cycle;
        Transform3D grip = _model.Hold.Left.Frame, seated = _model.Hold.Magazine.Frame;
        if (_reload < 0.02f)
        {
            _magazine.Transform = Transform3D.Identity;
            return grip;
        }
        Transform3D pouch = new(seated.Basis, gun.AffineInverse() * (_rig.Global(_spine1) * _pouch));
        float away = Mathf.SmoothStep(0f, 0.45f, _shellPhase) - Mathf.SmoothStep(0.50f, 0.92f, _shellPhase);
        Transform3D hand = seated.InterpolateWith(pouch, away);
        bool carried = _soldier.Reloading && _shellPhase > 0.45f; // Giderken el boştur, fişek silahın içinde kalır.
        _magazine.Transform = carried ? hand * seated.AffineInverse() : Transform3D.Identity;
        return grip.InterpolateWith(hand, Mathf.Min(1f, _reload * 1.15f));
    }
}
