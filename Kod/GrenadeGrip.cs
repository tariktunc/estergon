using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Bombanın eldeki yeri ve onu saran parmaklar. Silahın kabzasını tutan elden çıkar: bomba avuca değene kadar dışarı alınır, sonra her parmak
/// yüzeye değene kadar açılır ya da kapanır. Eller ya da bomba değişince kendiliğinden uyar.
/// </summary>
public sealed class GrenadeGrip
{
    private const int Slices = 72;
    private const float Step = 0.002f, Sunk = 0.0006f, Pressed = 0.008f, Thick = 0.013f; // Dilim yüksekliği; parmağın yüzeyde, avucun maşanın üstünde ezilebileceği kadar; parmağın yarı kalınlığı

    /// <summary>Kemiklerin üstündeki eldiven noktaları. Bükülen boğumda deri iki kemiğin arasında çizilir; nokta bağlı olduğu bütün kemikleri taşır.</summary>
    public sealed class Glove
    {
        private const float Grain = 0.004f; // Bu aralıkta bir nokta yeter.

        /// <summary>At: noktanın o kemiğin uzayındaki yeri.</summary>
        public readonly record struct Pull(int Bone, Vector3 At, float Weight);

        private readonly Dictionary<int, Dictionary<Vector3I, Pull[]>> _points = []; // En çok bağlı olduğu kemiğe göre

        public Glove(Skeleton3D bones, IEnumerable<MeshInstance3D> arms)
        {
            foreach (MeshInstance3D arm in arms)
            {
                (int Bone, Transform3D Bind)[] binds = [.. Enumerable.Range(0, arm.Skin.GetBindCount()).Select(b => (bones.FindBone(arm.Skin.GetBindName(b)), arm.Skin.GetBindPose(b)))];
                for (int s = 0; s < arm.Mesh.GetSurfaceCount(); s++) Read(arm.Mesh.SurfaceGetArrays(s), binds);
            }

            void Read(Godot.Collections.Array data, (int Bone, Transform3D Bind)[] binds)
            {
                Vector3[] points = data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                int[] joints = data[(int)Mesh.ArrayType.Bones].AsInt32Array();
                float[] weights = data[(int)Mesh.ArrayType.Weights].AsFloat32Array();
                int each = joints.Length / points.Length;
                for (int i = 0; i < points.Length; i++)
                {
                    Pull[] pulls = [.. Enumerable.Range(i * each, each).Where(k => weights[k] > 0f).Select(k => new Pull(binds[joints[k]].Bone, binds[joints[k]].Bind * points[i], weights[k]))];
                    if (pulls.Length == 0) continue;
                    Pull most = pulls.MaxBy(pull => pull.Weight);
                    if (!_points.TryGetValue(most.Bone, out Dictionary<Vector3I, Pull[]>? set)) _points[most.Bone] = set = [];
                    set.TryAdd((Vector3I)(most.At / Grain).Round(), pulls);
                }
            }
        }

        public IEnumerable<Pull[]> On(int bone) => _points.TryGetValue(bone, out Dictionary<Vector3I, Pull[]>? set) ? set.Values : [];
    }

    /// <summary>Parmağın derisindeki nokta: Still parmağın dışındaki kemiklerden gelen, kalanı üç boğumla dönen payı.</summary>
    private readonly record struct Spot(Vector3 Still, Vector3 A, Vector3 B, Vector3 C, float First, float Second, float Third)
    {
        public Vector3 On(Transform3D[] poses) => Still + poses[0].Basis * A + poses[0].Origin * First + poses[1].Basis * B + poses[1].Origin * Second + poses[2].Basis * C + poses[2].Origin * Third;
    }

    private readonly float[,] _wide; // Bombanın yarıçapı: yükseklik ve yön dilimleri
    private readonly float _low;
    private readonly List<(int Bone, Transform3D Pose)> _fingers = [];

    /// <summary>Bombanın gövde uzayındaki yeri.</summary>
    public Transform3D Place { get; private set; }

    /// <summary>pose: kemiğin silahı tutarkenki duruşu; palm: bombanın aşağı yukarı yeri.</summary>
    public GrenadeGrip(Skeleton3D bones, Glove glove, Func<int, Transform3D> pose, ArrayMesh bomb, Vector3 palm)
    {
        Aabb box = bomb.GetAabb();
        _low = box.Position.Y;
        _wide = Measure(bomb, (int)(box.Size.Y / Step) + 1);
        Place = new Transform3D(new Basis(Vector3.Right, -0.25f) * new Basis(Vector3.Up, -1.3f), palm); // Maşa başparmağın altında, halka solda

        // Avuç: bomba, avucun baktığı yöne doğru elin içinden çıkar.
        Vector3 At(string bone) => pose(bones.FindBone($"DEF-{bone}_R")).Origin;
        Vector3 away = (At("f_middle_01") - At("hand")).Cross(At("f_index_01") - At("f_pinky_01")).Normalized();
        if (away.Dot(At("f_middle_03") - At("f_middle_01")) < 0f) away = -away;
        Vector3[] hand = [.. Enumerable.Range(0, bones.GetBoneCount()).Where(b => bones.GetBoneName(b) is var name && name.EndsWith("_R") && (name.Contains("palm") || name.Contains("hand"))).SelectMany(glove.On).Select(pulls => Drawn(pulls, _ => true))];
        Vector3[] roots = [At("f_index_01"), At("f_middle_01"), At("f_ring_01"), At("f_pinky_01")]; // Bükülerek kurtulamayan boğum dipleri
        for (int i = 0; i < 40 && (Gaps(hand).Min() < -Pressed || Gaps(roots).Min() < Thick); i++) Place = Place.Translated(away * 0.001f);

        // Parmaklar: dördü birlikte kapanır, sonra her biri kendi yerini bulur.
        Finger thumb = Read("thumb");
        Finger[] four = [.. new[] { "f_index", "f_middle", "f_ring", "f_pinky" }.Select(Read)];
        (float, float) all = Best((0f, 0f), 60f, 10f, v => four.Sum(finger => Cost(finger, v)));
        foreach (Finger finger in four) Settle(finger, all);
        Settle(thumb, Best((0f, 0f), 36f, 12f, v => Cost(thumb, v)));

        Finger Read(string name)
        {
            int[] chain = [.. Enumerable.Range(1, 3).Select(k => bones.FindBone($"DEF-{name}_0{k}_R"))];
            Transform3D[] old = [.. chain.Select(pose)];
            Vector3 hinge = old[1].Basis.X.Normalized();
            return new Finger(chain, old, [.. chain.Select(bone => glove.On(bone).Select(Skin).ToArray())], hinge * Mathf.Sign(old[0].Basis.Y.Cross(old[1].Basis.Y).Dot(hinge)));

            Spot Skin(Glove.Pull[] pulls)
            {
                (Vector3 At, float Weight) Of(int bone) => pulls.Where(pull => pull.Bone == bone).Aggregate((At: Vector3.Zero, Weight: 0f), (sum, pull) => (sum.At + pull.At * pull.Weight, sum.Weight + pull.Weight));
                var (a, b, c) = (Of(chain[0]), Of(chain[1]), Of(chain[2]));
                return new Spot(Drawn(pulls, bone => !chain.Contains(bone)), a.At, b.At, c.At, a.Weight, b.Weight, c.Weight);
            }
        }

        Vector3 Drawn(Glove.Pull[] pulls, Func<int, bool> chosen) => pulls.Where(pull => chosen(pull.Bone)).Aggregate(Vector3.Zero, (sum, pull) => sum + pose(pull.Bone) * pull.At * pull.Weight);

        void Settle(Finger finger, (float, float) best)
        {
            foreach (float step in new[] { 12f, 6f, 3f, 1f }) best = Best(best, 2f * step, step, v => Cost(finger, v));
            _fingers.AddRange(finger.Chain.Zip(Bent(finger, best)));
        }

        float Cost(Finger finger, (float First, float Others) bend)
        {
            float cost = 0.012f * (Mathf.Abs(bend.First) + Mathf.Abs(bend.Others)), weight = 30f; // Boğum uca yaklaştıkça değmesi daha önemli.
            if (finger != thumb) cost += 0.03f * Mathf.Max(bend.Others - bend.First, 0f); // Dibi açık, ucu kapalı parmak pençe gibi durur; el böyle kavramaz.
            Transform3D[] poses = Bent(finger, bend);
            for (int k = 0; k < 3; k++, weight += 45f)
            {
                float[] gaps = Gaps([.. finger.Skin[k].Select(spot => spot.On(poses))]);
                if (gaps.Length > 0) cost += gaps.Average(gap => Mathf.Max(-Sunk - gap, 0f)) * 3000f + Mathf.Max(-Sunk - gaps.Min(), 0f) * 400f + Mathf.Max(gaps.Min(), 0f) * weight; // Tek nokta bile derine girmesin.
            }
            return cost;
        }
    }

    /// <summary>Bir parmağın üç boğumu: silahı tutarkenki duruşları, üstlerindeki noktalar ve büküldüğü eksen.</summary>
    private sealed record Finger(int[] Chain, Transform3D[] Old, Spot[][] Skin, Vector3 Hinge);

    /// <summary>Parmağın ilk boğumu First, ötekiler Others derece daha kapanır.</summary>
    private static Transform3D[] Bent(Finger finger, (float First, float Others) bend)
    {
        var made = new Transform3D[3];
        Vector3 root = finger.Old[0].Origin;
        float total = 0f;
        for (int k = 0; k < 3; k++)
        {
            total += Mathf.DegToRad(k switch { 0 => bend.First, 1 => bend.Others, _ => bend.Others * 0.8f });
            var turn = new Basis(finger.Hinge, total);
            made[k] = new Transform3D(turn * finger.Old[k].Basis, root);
            if (k < 2) root += turn * (finger.Old[k + 1].Origin - finger.Old[k].Origin);
        }
        return made;
    }

    /// <summary>Parmakları bombanın üstüne koyar.</summary>
    public void Apply(Skeleton3D bones)
    {
        foreach ((int bone, Transform3D pose) in _fingers)
        {
            bones.SetBonePosePosition(bone, pose.Origin);
            bones.SetBonePoseRotation(bone, pose.Basis.GetRotationQuaternion());
        }
    }

    /// <summary>Çevredeki açılardan en ucuzu.</summary>
    private static (float, float) Best((float First, float Others) around, float reach, float step, Func<(float, float), float> cost)
    {
        List<(float, float)> tries = [];
        for (float a = -reach; a <= reach; a += step)
        for (float b = -reach; b <= reach; b += step)
            tries.Add((around.First + a, around.Others + b));
        return tries.MinBy(cost);
    }

    /// <summary>Noktaların bombanın yüzeyine uzaklığı; içeride eksi.</summary>
    private float[] Gaps(Vector3[] points)
    {
        Transform3D into = Place.AffineInverse();
        int last = _wide.GetLength(0) - 1;
        var gaps = new float[points.Length];
        for (int i = 0; i < gaps.Length; i++)
        {
            Vector3 p = into * points[i];
            int row = Mathf.FloorToInt((p.Y - _low) / Step), slice = Slice(p);
            float beyond = Mathf.Max(_low - p.Y, p.Y - _low - (last + 1) * Step);
            row = Math.Clamp(row, 0, last);
            float gap = new Vector2(p.X, p.Z).Length() - _wide[row, slice];
            float slope = (_wide[Math.Min(row + 1, last), slice] - _wide[Math.Max(row - 1, 0), slice]) / (2f * Step); // Eğimli yüzeyde en yakın yer yatayda değildir.
            gaps[i] = beyond > 0f ? new Vector2(beyond, Mathf.Max(gap, 0f)).Length() : gap / Mathf.Sqrt(1f + slope * slope);
        }
        return gaps;
    }

    private static int Slice(Vector3 p) => Mathf.PosMod(Mathf.FloorToInt(Mathf.Atan2(p.Z, p.X) / Mathf.Tau * Slices), Slices);

    /// <summary>Bombanın en dış yüzeyi: her yükseklikte ve yönde eksenden uzaklığı.</summary>
    private float[,] Measure(ArrayMesh bomb, int rows)
    {
        var wide = new float[rows, Slices];
        Vector3[] corners = bomb.GetFaces();
        for (int i = 0; i < corners.Length; i += 3)
        {
            (Vector3 a, Vector3 b, Vector3 c) = (corners[i], corners[i + 1] - corners[i], corners[i + 2] - corners[i]);
            int n = Math.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Max(b.Length(), c.Length()), b.DistanceTo(c)) / (Step * 0.7f)));
            for (int j = 0; j <= n; j++)
            for (int k = 0; k <= n - j; k++)
            {
                Vector3 p = a + b * j / n + c * k / n;
                ref float most = ref wide[Math.Clamp(Mathf.FloorToInt((p.Y - _low) / Step), 0, rows - 1), Slice(p)];
                most = Mathf.Max(most, new Vector2(p.X, p.Z).Length());
            }
        }
        return wide;
    }
}
