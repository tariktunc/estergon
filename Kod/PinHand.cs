using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Pimi çeken sol el: başparmakla işaret parmağı halkayı tutar, öbürleri yumruk gibi kıvrılır. Silahı tutan elden kurulur; eller değişince kendiliğinden uyar.
/// Halkanın yeri başlangıç noktası, parmakların baktığı yön +X, elin sırtı +Y, başparmak yanı +Z'dir.
/// </summary>
public sealed class PinHand
{
    /// <summary>Parmakların el ayasına doğru bükülüşü, boğum boğum (derece).</summary>
    private static readonly float[] Fist = [62f, 92f, 58f];
    private const float Open = 16f, Thick = 0.015f; // Yaklaşırken iki parmağın açıklığı (derece); tutarken uçlarının arası

    private readonly Skeleton3D _bones;
    private readonly (int Bone, Transform3D Shut, Transform3D Wide)[] _poses;

    public PinHand(Skeleton3D bones, int[] left)
    {
        _bones = bones;
        Transform3D At(string bone) => new(new Basis(bones.GetBonePoseRotation(Id(bone))), bones.GetBonePosePosition(Id(bone)));
        int Id(string bone) => bones.FindBone($"DEF-{bone}_L");
        Vector3 wrist = At("hand").Origin, ahead = (At("f_index_01").Origin + At("f_middle_01").Origin) / 2f - wrist, palm = ahead.Cross(At("f_index_01").Origin - At("f_pinky_01").Origin);
        if (palm.Dot(At("f_middle_03").Origin - At("f_middle_01").Origin) < 0f) palm = -palm;
        (ahead, palm) = (ahead.Normalized(), (palm - ahead.Normalized() * palm.Dot(ahead.Normalized())).Normalized());
        var hinge = ahead.Cross(palm);

        Dictionary<int, Transform3D> shut = Shape(0f, out Vector3 hold), wide = Shape(Open, out _);
        Transform3D into = new Transform3D(new Basis(ahead, -palm, ahead.Cross(-palm)), hold).AffineInverse();
        _poses = [.. left.Select(bone => (bone, into * shut[bone], into * wide[bone]))];

        // Bütün kolun kemikleri; hold: başparmakla işaret parmağının ucunun arası.
        Dictionary<int, Transform3D> Shape(float open, out Vector3 hold)
        {
            Dictionary<int, Transform3D> made = left.ToDictionary(b => b, b => new Transform3D(new Basis(bones.GetBonePoseRotation(b)), bones.GetBonePosePosition(b)));
            foreach (string finger in new[] { "f_middle", "f_ring", "f_pinky" }) Curl(finger, Fist);
            // İşaret parmağı, ucu başparmağın yetiştiği uzaklığa gelene kadar bükülür; başparmak kökünden ona döner.
            Vector3 root = At("thumb_01").Origin, old = Tip("thumb") - root;
            float[] best = Enumerable.Range(0, 60).Select(k => new[] { k, 28f + k * 0.55f, 18f + k * 0.35f }).MinBy(bend =>
            {
                Curl("f_index", bend);
                return Mathf.Abs(Tip("f_index").DistanceTo(root) - old.Length() - Thick * 0.5f);
            })!;
            Curl("f_index", best);
            Vector3 tip = Tip("f_index"), target = tip + (root - tip).Normalized() * Thick;
            hold = (tip + target) / 2f;
            var turn = new Transform3D(Rig.Shortest(old, target - root), Vector3.Zero);
            foreach (int bone in Chain("thumb")) made[bone] = new Transform3D(Basis.Identity, root) * turn * new Transform3D(Basis.Identity, -root) * made[bone];
            if (open > 0f)
            {
                Curl("f_index", [best[0] - open, best[1] - open, best[2]]);
                var back = new Basis((target - root).Cross(tip - root).Normalized(), -Mathf.DegToRad(open));
                foreach (int bone in Chain("thumb")) made[bone] = new Transform3D(back * made[bone].Basis, root + back * (made[bone].Origin - root));
            }
            return made;

            int[] Chain(string finger) => [.. Enumerable.Range(1, 3).Select(k => Id($"{finger}_0{k}"))];

            Vector3 Tip(string finger)
            {
                int[] chain = Chain(finger);
                return made[chain[2]].Origin + made[chain[2]].Basis.Y.Normalized() * made[chain[1]].Origin.DistanceTo(made[chain[2]].Origin) * 0.7f;
            }

            void Curl(string finger, float[] bend)
            {
                Transform3D[] was = [At($"{finger}_01"), At($"{finger}_02"), At($"{finger}_03")];
                Vector3 joint = was[0].Origin;
                float sum = 0f;
                int[] chain = Chain(finger);
                for (int k = 0; k < 3; k++)
                {
                    Vector3 way = k < 2 ? was[k + 1].Origin - was[k].Origin : was[2].Basis.Y;
                    var turn = new Basis(hinge, Mathf.DegToRad(sum += bend[k]) - Mathf.Atan2(way.Dot(palm), way.Dot(ahead)));
                    made[chain[k]] = new Transform3D(turn * was[k].Basis, joint);
                    joint += turn * way;
                }
            }
        }
    }

    /// <summary>Eli ve kolu yerine koyar. at: halkanın iskelet uzayındaki yeri ve elin yönü; open: 1 açık, 0 halkayı tutar.</summary>
    public void Apply(Transform3D at, float open)
    {
        foreach ((int bone, Transform3D shut, Transform3D wide) in _poses)
        {
            Transform3D pose = at * shut.InterpolateWith(wide, open);
            _bones.SetBonePosePosition(bone, pose.Origin);
            _bones.SetBonePoseRotation(bone, pose.Basis.GetRotationQuaternion());
        }
    }
}
