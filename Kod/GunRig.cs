using System.Collections.Generic;
using System.Linq;
using Godot;

namespace KasabaCephesi;

/// <summary>
/// Eldeki silahın ve kolların hareketi: adlı kayıtları örnekler, karıştırır ve sahneye yazar.
/// Silahın gövdesi gözün uzayındadır (ileri -Z); bütün parçalar ve kemikler gövdeye bağlı olduğundan eller silahtan ayrılmaz.
/// </summary>
public sealed class GunRig
{
    private readonly Dictionary<string, (Animation Clip, int[] Places, int[] Turns)> _clips = [];
    private readonly List<(Node3D Node, int Bone)> _joints = [];
    private readonly Vector3[] _places;
    private readonly Quaternion[] _turns;
    private readonly int _body;

    public GunRig(Node3D scene)
    {
        var player = scene.FindChildren("*", "AnimationPlayer", true, false).Cast<AnimationPlayer>().First();
        Node root = player.GetNode(player.RootNode);
        Animation first = player.GetAnimation(player.GetAnimationList()[0]);
        NodePath[] paths = Enumerable.Range(0, first.GetTrackCount()).Where(i => first.TrackGetType(i) == Animation.TrackType.Position3D).Select(first.TrackGetPath).ToArray();
        foreach (NodePath path in paths)
        {
            Node node = root.GetNode(new NodePath(path.GetConcatenatedNames()));
            _joints.Add(((Node3D)node, node is Skeleton3D skeleton ? skeleton.FindBone(path.GetConcatenatedSubNames()) : -1));
        }
        foreach (string name in player.GetAnimationList())
        {
            Animation clip = player.GetAnimation(name);
            int[] Find(Animation.TrackType type) => paths.Select(path => clip.FindTrack(path, type)).ToArray();
            _clips[name] = (clip, Find(Animation.TrackType.Position3D), Find(Animation.TrackType.Rotation3D));
        }
        _places = new Vector3[paths.Length];
        _turns = new Quaternion[paths.Length];
        _body = _joints.FindIndex(joint => joint.Node.Name == "govde");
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
}
