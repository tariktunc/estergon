using System.Collections.Generic;
using Godot;

namespace Estergon;

/// <summary>
/// Kalça duruşu: silahın, bıçağın ve bombanın ekranda nerede durduğu. Hepsi tek tablodadır; model ya da hareket kaydı değişse de
/// ucu ekranda aynı yere, tutulan yeri göze aynı uzaklığa düşer. Nişan alırken bu duruş söner, kayıttaki nişan çizgisi kalır.
/// </summary>
public static class HipPose
{
    /// <summary>
    /// X, Y: ucun (namlu, bıçak ucu, bombanın tepesi) ekrandaki yeri, sol üstten yüzde.
    /// Right, Down, Ahead: tutulan yerin göze göre yeri (santimetre). Roll: ucun ekseninde sola yatış (derece).
    /// </summary>
    private readonly record struct Goal(float X, float Y, float Right, float Down, float Ahead, float Roll = 0f);

    private static readonly Dictionary<WeaponKind, Goal> Goals = new()
    {
        [WeaponKind.Carbine] = new(63f, 66f, 9f, 8f, 13f),
        [WeaponKind.Smg] = new(64f, 64f, 10f, 6.5f, 18f),
        [WeaponKind.Rifle] = new(62f, 65f, 9f, 6.5f, 13f),
        [WeaponKind.Lmg] = new(63f, 61.5f, 17.5f, 9.9f, 28.5f),
        [WeaponKind.Sniper] = new(59f, 62f, 17.8f, 11.7f, 28.5f),
        [WeaponKind.Shotgun] = new(60f, 66f, 9f, 6.5f, 13f),
        [WeaponKind.Pistol] = new(58f, 63f, 6.5f, 6f, 20f),
        [WeaponKind.Kaplan] = new(62f, 65f, 9f, 6.5f, 13f),
        [WeaponKind.Sahin] = new(63f, 66f, 9f, 8f, 13f),
        [WeaponKind.Baykus] = new(63f, 66f, 9f, 8f, 13f),
        [WeaponKind.Cakal] = new(63f, 66f, 9f, 8f, 13f),
        [WeaponKind.Turna] = new(63f, 66f, 9f, 8f, 13f),
        [WeaponKind.Vasak] = new(63f, 66f, 9f, 8f, 13f),
        [WeaponKind.Lacin] = new(63f, 66f, 9f, 8f, 13f),
        [WeaponKind.Simsek] = new(59f, 62f, 17.8f, 11.7f, 28.5f),
        [WeaponKind.Yildirim] = new(59f, 62f, 17.8f, 11.7f, 28.5f),
        [WeaponKind.Akinci] = new(63f, 66f, 9f, 8f, 13f),
        [WeaponKind.Sipahi] = new(63f, 66f, 9f, 8f, 13f),
        [WeaponKind.Kocbasi] = new(60f, 66f, 9f, 6.5f, 13f),
        [WeaponKind.Gurz] = new(60f, 66f, 9f, 6.5f, 13f),
        [WeaponKind.Topuz] = new(60f, 66f, 9f, 6.5f, 13f),
        [WeaponKind.Balyemez] = new(63f, 61.5f, 17.5f, 9.9f, 28.5f),
        [WeaponKind.Tazi] = new(63f, 66f, 9f, 8f, 13f),
        [WeaponKind.Karakulak] = new(63f, 66f, 9f, 8f, 13f),
        [WeaponKind.Sahbaz] = new(58f, 63f, 6.5f, 6f, 20f),
        [WeaponKind.Balaban] = new(58f, 63f, 6.5f, 6f, 20f),
        [WeaponKind.Cavus] = new(58f, 63f, 6.5f, 6f, 20f),
        [WeaponKind.Kuzgun] = new(58f, 63f, 6.5f, 6f, 20f),
        [WeaponKind.Demir] = new(58f, 63f, 6.5f, 6f, 20f),
        [WeaponKind.Altipatlar] = new(58f, 63f, 6.5f, 6f, 20f),
        [WeaponKind.Ari] = new(64f, 64f, 10f, 6.5f, 18f),
        [WeaponKind.Cevik] = new(64f, 64f, 10f, 6.5f, 18f),
        [WeaponKind.Golge] = new(63f, 66f, 9f, 8f, 13f),
        [WeaponKind.Knife] = new(54f, 63f, 14.9f, 7.8f, 28f, 30f),
    };
    private static readonly Goal Bomb = new(69f, 68f, 11.4f, 12.6f, 40f, -45f);

    /// <summary>Silah kabzasının üstünden, namlu yüksekliğinden tutulur; bıçak bileğinden. idle: gövdenin duruş kaydındaki yeri.</summary>
    public static Transform3D Of(GunModel gun, Transform3D idle)
    {
        Vector3 wrist = gun.Wrist;
        return Of(Goals.TryGetValue(gun.Kind, out Goal own) ? own : Goals[StandIns.Of(gun.Kind)], gun.HipFov, gun.Kind == WeaponKind.Knife ? wrist : wrist with { X = gun.Muzzle.X, Y = gun.Muzzle.Y }, gun.Muzzle, idle);
    }

    /// <summary>palm: avucun içi, bombanın durduğu yer.</summary>
    public static Transform3D OfBomb(Vector3 palm, float fov, Transform3D idle) => Of(Bomb, fov, palm, palm + Vector3.Up * 0.065f, idle);

    /// <summary>Kayıttaki duruşu hedefe taşıyan hareket. hold, tip: tutulan yer ve uç, gövdenin uzayında.</summary>
    private static Transform3D Of(Goal goal, float fov, Vector3 hold, Vector3 tip, Transform3D idle)
    {
        float tan = Mathf.Tan(Mathf.DegToRad(fov * 0.5f));
        Vector3 ray = new Vector3((goal.X / 50f - 1f) * tan * 16f / 9f, (1f - goal.Y / 50f) * tan, -1f).Normalized();
        Vector3 place = new Vector3(goal.Right, -goal.Down, -goal.Ahead) * 0.01f, way = tip - hold;
        // Uç, ekrandaki hedefinden geçen ışının üstünde, tutulan yerden silahın boyu kadar ötededir.
        float near = ray.Dot(place), reach = near + Mathf.Sqrt(Mathf.Max(0f, near * near - place.LengthSquared() + way.LengthSquared()));
        Vector3 aimed = (ray * reach - place).Normalized();
        Basis turn = new Basis(aimed, Mathf.DegToRad(-goal.Roll)) * Rig.Frame(aimed, Vector3.Right) * Rig.Frame(way, Vector3.Right).Transposed();
        return new Transform3D(turn, place) * new Transform3D(Basis.Identity, -hold) * idle.AffineInverse();
    }
}
