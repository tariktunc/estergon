using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Askerin kayma duruşu ile kayma, sıçrama ve yere inmenin ağırlıkları. Kollar ve silah SoldierModel'de olduğu gibi kalır,
/// bu yüzden silahın tutuluşu bozulmaz. Bütün yerler iskelet uzayındadır (+Z ileri).
/// </summary>
public partial class SoldierModel
{
    /// <summary>Kısa basamaklarda bacaklar toplanmasın: asker bu kadar süre yere değmezse havada sayılır (sn).</summary>
    private const float Airborne = 0.09f;

    // Kayma: sol bacak önde uzanır, topuğu yere sürter; sağ bacak altında kıvrılır. Kalça yere yakındır.
    private static readonly Vector3 SlideSeat = new(-0.02f, 0.27f, -0.10f);
    private static readonly Transform3D SlideLead = new(new Basis(Vector3.Right, -0.62f), new Vector3(0.12f, 0.115f, 0.70f));
    private static readonly Transform3D SlideTuck = new(Lying(new Vector3(0.93f, -0.12f, 0.22f), new Vector3(-0.15f, 0.45f, 1f)), new Vector3(-0.02f, 0.10f, 0.05f));
    private static readonly Vector3 SlideLeadKnee = new(0.20f, 1f, 0.35f), SlideTuckKnee = new(-1f, 0.18f, 0.75f);

    private float _slide, _air, _airTime, _drop, _rise, _height, _landed = 9f, _landing;

    /// <summary>Yanı üstüne yatan ayak: parmakların ve ayak sırtının baktığı yönler.</summary>
    private static Basis Lying(Vector3 toes, Vector3 top)
    {
        toes = toes.Normalized();
        Vector3 right = top.Cross(toes).Normalized();
        return new Basis(right, toes.Cross(right), toes);
    }

    /// <summary>
    /// Uzaktaki askerin sade ağı bu orana göre erken gelir (1: Godot'nun kendi ayarı). Ağın kendisi değişmez;
    /// 0,5'te 6 m'den sonra dörtte bir, 25 m'den sonra dokuzda bir üçgen çizilir.
    /// </summary>
    private static float Detail => TownLight.Quality switch { Quality.High => 0.7f, Quality.Medium => 0.5f, _ => 0.3f };

    private void Simplify()
    {
        foreach (GeometryInstance3D mesh in FindChildren("*", "MeshInstance3D", true, false).Cast<GeometryInstance3D>()) mesh.LodBias = Detail;
    }

    private void ResetMoves()
    {
        Simplify(); // Görüntü kalitesi maç içinde değişmiş olabilir.
        _slide = _air = _airTime = _rise = _landing = 0f;
        _landed = 9f;
        _height = _soldier.GlobalPosition.Y;
    }

    /// <summary>Kayma ve sıçramanın bu karedeki ağırlıkları. Düşey hız yerinden bulunur: ağdan gelen askerin hızında yoktur.</summary>
    private void FollowMoves(float dt)
    {
        _slide = Mathf.Lerp(_slide, _soldier.Sliding ? 1f : 0f, 1f - Mathf.Exp((_soldier.Sliding ? -17f : -9f) * dt));
        float height = _soldier.GetGlobalTransformInterpolated().Origin.Y;
        if (dt > 0f) _rise = Mathf.Lerp(_rise, Mathf.Clamp((height - _height) / dt, -12f, 12f), 1f - Mathf.Exp(-25f * dt));
        _height = height;

        if (!_soldier.Grounded) _airTime += dt;
        else
        {
            if (_airTime > 0.2f) (_landed, _landing) = (0f, Mathf.Clamp(0.35f - _rise * 0.11f, 0.35f, 1f));
            _airTime = 0f;
        }
        bool flying = _airTime > Airborne;
        _air = Mathf.Lerp(_air, flying ? 1f : 0f, 1f - Mathf.Exp((flying ? -14f : -22f) * dt));
        _drop = Mathf.SmoothStep(1.2f, -2.2f, _rise);
        _landed += dt;
    }

    /// <summary>Yere inince dizler kısa süre yaylanır: 0,08 sn'de en derine iner, yarım saniyede açılır.</summary>
    private float Bounce => _landed > 0.8f ? 0f : _landing * (_landed / 0.08f) * Mathf.Exp(1f - _landed / 0.08f);

    /// <summary>Kayarken ve havadayken adımlar durur; gövde koşunun salınımına uymaz.</summary>
    private float Striding => 1f - Mathf.Max(_slide, 0.85f * _air);

    /// <summary>Ayakların yerini ve dizlerin yönünü kayma duruşuna çeker (kaymanın kaydı yoktur, duruşu hesaplanır).</summary>
    private void PlaceFeet(Basis hips)
    {
        if (_slide < 0.005f) return;
        for (int i = 0; i < 2; i++)
        {
            Transform3D pose = i == 0 ? SlideLead : SlideTuck;
            _plant[i] = _plant[i].InterpolateWith(new Transform3D(hips * pose.Basis * _rig.GlobalRest(_foot[i]).Basis, hips * pose.Origin), _slide);
            _knee[i] = _knee[i].Lerp(hips * (i == 0 ? SlideLeadKnee : SlideTuckKnee), _slide);
        }
    }

    /// <summary>Kalçanın yeri: kayarken yere iner ve gidilen yöne bakar.</summary>
    private Transform3D Seat(Transform3D root, Basis hips) =>
        _slide < 0.005f ? root : new Transform3D(root.Basis.Orthonormalized().Slerp(hips * new Basis(Vector3.Right, -0.35f), _slide), root.Origin.Lerp(hips * SlideSeat, _slide));

    /// <summary>Gövdenin öne eğimi: kayarken hafif geriye yaslanır, yere inerken öne kapanır.</summary>
    private float LeanOf(float lean) => Mathf.Lerp(lean + 0.10f * _air * (1f - _drop) + 0.16f * Bounce, -0.17f, _slide);
}
