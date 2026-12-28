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

    private float _slide, _air, _airTime, _drop, _rise, _height, _landed = 9f, _landing, _burst;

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
        _slide = _air = _airTime = _rise = _landing = _burst = 0f;
        _landed = 9f;
        _height = _soldier.GlobalPosition.Y;
    }

    /// <summary>Kayma ve sıçramanın bu karedeki ağırlıkları. Düşey hız yerinden bulunur: ağdan gelen askerin hızında yoktur.</summary>
    private void FollowMoves(float dt)
    {
        _slide = Mathf.Lerp(_slide, _soldier.Sliding ? 1f : 0f, 1f - Mathf.Exp((_soldier.Sliding ? -17f : -9f) * dt));
        _burst = Mathf.Lerp(_burst, _soldier.Skill.Dash ? 1f : 0f, 1f - Mathf.Exp((_soldier.Skill.Dash ? -30f : -10f) * dt));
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

    /// <summary>Kayarken, fırlarken ve havadayken adımlar durur; gövde koşunun salınımına uymaz.</summary>
    private float Striding => 1f - Mathf.Max(Mathf.Max(_slide, 0.85f * _air), 0.9f * _burst);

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

    private readonly Vector3[][] _sole = new Vector3[2][]; // Tabanın köşeleri: ikisi burunda (parmak kemiğinin uzayında), ikisi topukta (ayak kemiğinin uzayında), ikisi parmak kökünde (parmak kemiğinin uzayında)

    private void MeasureSoles()
    {
        for (int i = 0; i < 2; i++)
        {
            Transform3D toe = _rig.GlobalRest(_toe[i]), foot = _rig.GlobalRest(_foot[i]);
            Vector3 On(Transform3D bone, float side, float along) => bone.AffineInverse() * new Vector3(bone.Origin.X + side, 0f, along);
            _sole[i] = [On(toe, -0.06f, 0.195f), On(toe, 0.06f, 0.195f), On(foot, -0.05f, -0.115f), On(foot, 0.05f, -0.115f), On(toe, -0.06f, toe.Origin.Z), On(toe, 0.06f, toe.Origin.Z)];
        }
    }

    /// <summary>Ayağın yere batan kısmı: yürürken sıfırdır; kayarken ve adımın ortasında yere inerken ayak bu kadar kaldırılır.</summary>
    private float Sunk(int i)
    {
        Transform3D foot = _plant[i], toe = foot * _rig.Local[_toe[i]];
        float low = Mathf.Min(Mathf.Min((toe * _sole[i][0]).Y, (toe * _sole[i][1]).Y), Mathf.Min((foot * _sole[i][2]).Y, (foot * _sole[i][3]).Y));
        low = Mathf.Min(low, Mathf.Min((toe * _sole[i][4]).Y, (toe * _sole[i][5]).Y)); // Parmaklar yukarı bükülünce en alçak yer parmak köküdür.
        return Mathf.Max(0f, -0.012f - low);
    }

    /// <summary>Eğilerek yürürken yere inen diz, kalın dizlik gömülmesin diye biraz dışa açılır; kalça ve ayak yerinde kalır.</summary>
    private void OpenKnee(int i)
    {
        const float clear = 0.085f;
        Vector3 hip = _rig.Global(_thigh[i]).Origin, knee = _rig.Global(_calf[i]).Origin;
        if (knee.Y >= clear || _slide > 0.5f) return;
        // Diz, kalçadan bileğe giden eksenin çevresinde bir çember çizer; istenen yüksekliğe çemberin dış yanında çıkar.
        Vector3 axis = (_plant[i].Origin - hip).Normalized(), middle = hip + axis * (knee - hip).Dot(axis), rise = (Vector3.Up - axis * axis.Y).Normalized(), side = axis.Cross(rise);
        if (side.X * (i == 0 ? 1f : -1f) < 0f) side = -side;
        float reach = knee.DistanceTo(middle), up = Mathf.Clamp((clear - middle.Y) / (reach * rise.Y), -1f, 0f);
        _rig.Pull(_thigh[i], _calf[i], _foot[i], _plant[i].Origin, rise * up + side * Mathf.Sqrt(1f - up * up), 1f);
    }

    /// <summary>Kalçanın yeri: kayarken yere iner ve gidilen yöne bakar.</summary>
    private Transform3D Seat(Transform3D root, Basis hips) =>
        _slide < 0.005f ? root : new Transform3D(root.Basis.Orthonormalized().Slerp(hips * new Basis(Vector3.Right, -0.35f), _slide), root.Origin.Lerp(hips * SlideSeat, _slide));

    /// <summary>Gövdenin öne eğimi: kayarken hafif geriye yaslanır, öne fırlarken öne yatar, geriye fırlarken geri; yere inerken öne kapanır.</summary>
    private float LeanOf(float lean) => Mathf.Lerp(lean + 0.10f * _air * (1f - _drop) + 0.16f * Bounce + 0.34f * _burst * (_speed > 0.1f ? _pace.Y / _speed : 0f), -0.17f, _slide);

    // ---------------------------------------------------------------- Dik duruş

    private int _leftArm;
    private float _armLength, _short, _long; // Sol kolun uzanabildiği yer; dipçiğin omuza varmayan boyu; kundağı uzak silahta gövdenin fazladan yan dönüşü
    private float _rest = 1f; // Silah dinlenirken namlusu biraz aşağıdadır; ateş edince doğrulur

    /// <summary>Kalça ve göğsün "dik" sayılan yönlerini bir kez bulur. Nişan kaydında göğüs öne kapanmıştır; ortalaması dikeye getirilir.</summary>
    private void MeasureStance()
    {
        _hipTop = _rig.GlobalRest(_pelvis).Basis.Transposed() * Vector3.Up;
        _chestTop = _rig.GlobalRest(_spine2).Basis.Transposed() * Vector3.Up;
        _leftArm = _rig.Bone("L UpperArm");
        Vector3 Joint(string bone) => _rig.GlobalRest(_rig.Bone(bone)).Origin;
        _armLength = 0.985f * (Joint("L UpperArm").DistanceTo(Joint("L Forearm")) + Joint("L Forearm").DistanceTo(Joint("L Hand")));
        Vector3 top = Vector3.Zero;
        foreach (Quaternion[] turn in Moves.Of(Move.Stand).Turn) top += turn[0] * turn[1] * turn[2] * turn[3] * _chestTop;
        _square = Rig.Shortest(top.Normalized(), Vector3.Up).GetRotationQuaternion();
    }

    /// <summary>Göğsün öne eğimi (radyan): hazırda 3, nişanda 5, giderken 7 derece.</summary>
    private float Lean
    {
        get
        {
            float going = Mathf.SmoothStep(0.2f, 1.2f, _speed), ahead = _speed > 0.05f ? 0.5f + 0.5f * _pace.Y / _speed : 0.5f; // Geri giderken gövde yatmaz
            float up = Mathf.Lerp(0.05f, 0.08f, _aim) + going * ahead * Mathf.Lerp(0.07f, 0.03f, _aim);
            return LeanOf(Mathf.Lerp(up, 0.13f + going * (0.05f + 0.06f * ahead), _crouch));
        }
    }

    /// <summary>Kemiğin tepesini öne "lean" kadar eğer; yana salınımı ve kendi ekseninde dönüşü kalır. keep: kaydın öne arkaya salınımından kalan pay.</summary>
    private static Basis Tip(Basis bone, Vector3 top, float lean, float keep)
    {
        Vector3 now = (bone * top).Normalized(), want = new(now.X, 0f, Mathf.Lerp(Mathf.Sin(lean), now.Z, keep));
        want.Y = Mathf.Sqrt(Mathf.Max(0.01f, 1f - want.LengthSquared()));
        return Rig.Shortest(now, want.Normalized()) * bone;
    }

    /// <summary>Gövde kalçadan eğilir: leğen, göğsün eğiminin çoğunu alır. Kalça eklemleri yerinde kaldığı için bacaklar değişmez.</summary>
    private Transform3D Hinge(Transform3D pelvis, Quaternion extra)
    {
        Vector3 joints = (_rig.Rest(_thigh[0]).Origin + _rig.Rest(_thigh[1]).Origin) / 2f, at = pelvis * joints;
        Basis turned = new Basis(extra) * Tip(pelvis.Basis, _hipTop, 0.85f * Lean, Mathf.Lerp(0.12f, 0.6f, _air));
        return new Transform3D(turned, at - turned * joints);
    }

    /// <summary>Kalçanın yüksekliği: adımın iniş çıkışı yarıya, tam hızda beşte bire iner; baş giderken sallanmaz. Eğilince diz yere yaklaşır; kalça hiç inip çıkmaz ki diz batmasın.</summary>
    private float Steady(float height) => Mathf.Lerp(_pose.Level, height, Mathf.Lerp(0.5f, 0.2f, Mathf.SmoothStep(2.8f, 3.8f, _speed)) * (1f - _crouch)) - 0.044f * _crouch * (1f - _slide);

    /// <summary>Eğilen kaydın gövdesi öne yatıktı; dikleşince ağırlığı geride kalır, asker bu kadar öne alınır.</summary>
    private Vector3 Ahead => new(0f, 0f, 0.075f * _crouch * (1f - _slide));

    /// <summary>Sol kol yetişmiyorsa silah gövdeye çekilir; dipçiği kısa olan daha çok.</summary>
    private void Draw(ref Transform3D gun)
    {
        Vector3 reach = gun * _model.Hold.Left.Wrist - _rig.Global(_leftArm).Origin, back = gun.Basis.Z;
        float over = reach.LengthSquared() - _armLength * _armLength, along = reach.Dot(back);
        if (over > 0f) gun.Origin += back * Mathf.Min(-along - Mathf.Sqrt(Mathf.Max(0f, along * along - over)), 0.05f + _short);
    }
}
