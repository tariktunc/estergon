using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Eldeki silahın ve kolların hareketi: adlı kayıtları örnekler, karıştırır ve sahneye yazar.
/// Silahın gövdesi gözün uzayındadır (ileri -Z); bütün parçalar ve kemikler gövdeye bağlı olduğundan eller silahtan ayrılmaz.
/// </summary>
public sealed class GunRig
{
    /// <summary>Dosyanın kayıtlarında ve iskeletinde aranıp bulunanlar. Aynı dosya yeniden kurulurken aranmaz: silah ele alınınca kare uzamaz.</summary>
    private sealed record Plan(Dictionary<string, (Animation Clip, int[] Places, int[] Turns)> Clips, (NodePath Node, int Bone)[] Joints, Arm[] Arms);
    private static readonly Dictionary<string, Plan> Plans = [];

    private readonly Dictionary<string, (Animation Clip, int[] Places, int[] Turns)> _clips;
    private readonly List<(Node3D Node, int Bone)> _joints = [];
    private readonly Vector3[] _places;
    private readonly Quaternion[] _turns;
    private readonly int _body;
    private readonly List<Arm> _arms = [];

    /// <summary>Bir kolun iskeletteki kemikleri: hepsi, üst kol, ön kol ve bilek. Side: sağda 1, solda -1.</summary>
    private sealed record Arm(Skeleton3D Skeleton, int[] All, int[] Upper, int[] Lower, int Hand, float Side);

    /// <summary>Tek elle tutulan (bıçak): sol kol hiç görünmez.</summary>
    public bool OneHanded { get; init; }

    /// <summary>İskeletin o yandaki (L, R) bütün kemikleri.</summary>
    public static int[] Side(Skeleton3D bones, string side) =>
        [.. Enumerable.Range(0, bones.GetBoneCount()).Where(i => bones.GetBoneName(i) is var name && (name.EndsWith($"_{side}") || name.Contains($"_{side}_")))];

    public GunRig(Node3D scene)
    {
        var player = scene.FindChildren("*", "AnimationPlayer", true, false).Cast<AnimationPlayer>().First();
        Node root = player.GetNode(player.RootNode);
        Skeleton3D[] skeletons = [.. scene.FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>()];
        if (!Plans.TryGetValue(scene.SceneFilePath, out Plan? plan)) Plans[scene.SceneFilePath] = plan = Read(player, root, skeletons);
        _clips = plan.Clips;
        foreach ((NodePath node, int bone) in plan.Joints) _joints.Add((root.GetNode<Node3D>(node), bone));
        _places = new Vector3[_joints.Count];
        _turns = new Quaternion[_joints.Count];
        _body = _joints.FindIndex(joint => joint.Node.Name == "govde");
        for (int i = 0; i < plan.Arms.Length; i++) _arms.Add(plan.Arms[i] with { Skeleton = skeletons[i / 2] });
    }

    private static Plan Read(AnimationPlayer player, Node root, Skeleton3D[] skeletons)
    {
        Animation first = player.GetAnimation(player.GetAnimationList()[0]);
        NodePath[] paths = Enumerable.Range(0, first.GetTrackCount()).Where(i => first.TrackGetType(i) == Animation.TrackType.Position3D).Select(first.TrackGetPath).ToArray();
        var joints = new List<(NodePath, int)>();
        foreach (NodePath path in paths)
        {
            var place = new NodePath(path.GetConcatenatedNames());
            joints.Add((place, root.GetNode(place) is Skeleton3D skeleton ? skeleton.FindBone(path.GetConcatenatedSubNames()) : -1));
        }
        var clips = new Dictionary<string, (Animation, int[], int[])>();
        foreach (string name in player.GetAnimationList())
        {
            Animation clip = player.GetAnimation(name);
            int[] Find(Animation.TrackType type) => paths.Select(path => clip.FindTrack(path, type)).ToArray();
            clips[name] = (clip, Find(Animation.TrackType.Position3D), Find(Animation.TrackType.Rotation3D));
        }
        var arms = new List<Arm>();
        foreach (Skeleton3D bones in skeletons)
        foreach ((string side, float sign) in new[] { ("R", 1f), ("L", -1f) })
        {
            int[] Pair(string bone) => [bones.FindBone($"DEF-{bone}_{side}"), bones.FindBone($"DEF-{bone}_{side}_001")];
            arms.Add(new Arm(bones, Side(bones, side), Pair("upper_arm"), Pair("forearm"), bones.FindBone($"DEF-hand_{side}"), sign));
        }
        return new Plan(clips, [.. joints], [.. arms.Select(arm => arm with { Skeleton = null! })]);
    }

    public Node3D Body => _joints[_body].Node;

    public float Length(string clip) => (float)_clips[clip].Clip.Length;

    /// <summary>Kaydın o anını eldeki duruşa verilen ağırlıkla katar (1: tamamen onun yerine geçer).</summary>
    public void Mix(string clip, float time, float weight = 1f, bool body = true)
    {
        if (weight <= 0f) return;
        (Animation source, int[] places, int[] turns) = _clips[clip];
        for (int i = 0; i < _places.Length; i++)
        {
            if (!body && i == _body) continue;
            Vector3 place = source.PositionTrackInterpolate(places[i], time);
            Quaternion turn = source.RotationTrackInterpolate(turns[i], time).Normalized();
            _places[i] = weight < 1f ? _places[i].Lerp(place, weight) : place;
            _turns[i] = weight < 1f ? _turns[i].Slerp(turn, weight).Normalized() : turn;
        }
    }

    /// <summary>Kaydın gövdeye verdiği sarsıntıyı duruşun üstüne ekler; parçalar ve parmaklar kayıttaki gibi oynar.</summary>
    public void Shake(string clip, float time, float share)
    {
        Mix(clip, time, body: false);
        (Animation source, int[] places, int[] turns) = _clips[clip];
        Transform3D At(float t) => new(new Basis(source.RotationTrackInterpolate(turns[_body], t)), source.PositionTrackInterpolate(places[_body], t));
        Transform3D body = new Transform3D(new Basis(_turns[_body]), _places[_body]) * Transform3D.Identity.InterpolateWith(At(0f).AffineInverse() * At(time), share);
        (_places[_body], _turns[_body]) = (body.Origin, body.Basis.GetRotationQuaternion());
    }

    public void Apply()
    {
        for (int i = 0; i < _places.Length; i++)
        {
            (Node3D node, int bone) = _joints[i];
            if (node is Skeleton3D skeleton)
            {
                skeleton.SetBonePosePosition(bone, _places[i]);
                skeleton.SetBonePoseRotation(bone, _turns[i]);
            }
            else node.Transform = new Transform3D(new Basis(_turns[i]), _places[i]);
        }
    }

    /// <summary>Sağ omzun göze göre yeri ve kolun en çok ne kadar uzandığı (1: dümdüz). Uzaktaki silaha omuz da biraz uzanır.</summary>
    private static readonly Vector3 Shoulder = new(0.19f, -0.30f, 0.08f);
    private const float Stretch = 0.90f;

    /// <summary>
    /// Eller silahta kalır, omuzlar gözün altındaki yerine konur, dirsekler aşağı ve dışa bükülür: silah nereye taşınırsa taşınsın
    /// kol uzanmış görünmez, kesik ucu ekrana girmez. eye: göz uzayını taşıyan düğüm.
    /// </summary>
    public void Reach(Node3D eye)
    {
        foreach ((Skeleton3D bones, int[] all, int[] upper, int[] lower, int hand, float side) in _arms)
        {
            Transform3D view = eye.GlobalTransform.AffineInverse() * bones.GlobalTransform, back = view.AffineInverse();
            if (OneHanded && side < 0f)
            {
                foreach (int bone in all) bones.SetBonePosePosition(bone, back * new Vector3(0f, -2f, 1f));
                continue;
            }
            Vector3 At(int bone) => view * bones.GetBonePosePosition(bone);
            Vector3 oldShoulder = At(upper[0]), oldElbow = At(lower[0]), wrist = At(hand);
            float a = oldElbow.DistanceTo(wrist), b = oldShoulder.DistanceTo(oldElbow);
            Vector3 line = new Vector3(Shoulder.X * side, Shoulder.Y, Shoulder.Z) - wrist;
            float most = (a + b) * Stretch, flat = line.X * line.X + line.Y * line.Y;
            line.Z = Mathf.Min(line.Z, Mathf.Sqrt(Mathf.Max(0f, most * most - flat))); // Öne uzanır, alçakta kalır.
            float far = Mathf.Clamp(line.Length(), Mathf.Abs(a - b) + 0.01f, most), along = (a * a - b * b + far * far) / (2f * far);
            line = line.Normalized();
            Vector3 shoulder = wrist + line * far, down = side > 0f ? new(1f, -0.8f, 0.2f) : new(-0.5f, -1f, 0.3f);
            Vector3 elbow = wrist + line * along + (down - line * down.Dot(line)).Normalized() * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            Turn(upper, oldShoulder, oldElbow, shoulder, elbow);
            Turn(lower, oldElbow, wrist, elbow, wrist);

            void Turn(int[] pair, Vector3 oldStart, Vector3 oldEnd, Vector3 start, Vector3 end)
            {
                var turn = new Transform3D(Rig.Shortest(oldEnd - oldStart, end - start), Vector3.Zero);
                Transform3D move = back * new Transform3D(Basis.Identity, start) * turn * new Transform3D(Basis.Identity, -oldStart) * view;
                foreach (int bone in pair)
                {
                    bones.SetBonePosePosition(bone, move * bones.GetBonePosePosition(bone));
                    bones.SetBonePoseRotation(bone, (move.Basis.GetRotationQuaternion() * bones.GetBonePoseRotation(bone)).Normalized());
                }
            }
        }
    }
}
