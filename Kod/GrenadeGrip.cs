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

    /// <summary>Kemiklerin üstündeki eldiven noktaları, kemiğin kendi uzayında.</summary>
    public sealed class Glove
    {
        private const float Grain = 0.004f; // Bu aralıkta bir nokta yeter.
        private readonly Dictionary<int, HashSet<Vector3I>> _points = [];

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
                for (int i = 0; i < joints.Length; i++)
                {
                    if (weights[i] < 0.6f) continue;
                    (int bone, Transform3D bind) = binds[joints[i]];
                    if (!_points.TryGetValue(bone, out HashSet<Vector3I>? set)) _points[bone] = set = [];
                    set.Add((Vector3I)(bind * points[i / (joints.Length / points.Length)] / Grain).Round());
                }
            }
        }

        public Vector3[] On(int bone) => _points.TryGetValue(bone, out HashSet<Vector3I>? set) ? [.. set.Select(p => (Vector3)p * Grain)] : [];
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
        Vector3[] hand = [.. Enumerable.Range(0, bones.GetBoneCount()).Where(b => bones.GetBoneName(b) is var name && name.EndsWith("_R") && (name.Contains("palm") || name.Contains("hand"))).SelectMany(bone => glove.On(bone).Select(p => pose(bone) * p))];
        Vector3[] roots = [At("f_index_01"), At("f_middle_01"), At("f_ring_01"), At("f_pinky_01")]; // Bükülerek kurtulamayan boğum dipleri
        for (int i = 0; i < 40 && (Gaps(hand, Transform3D.Identity).Min() < -Pressed || Gaps(roots, Transform3D.Identity).Min() < Thick); i++) Place = Place.Translated(away * 0.001f);

        // Parmaklar: dördü birlikte kapanır, sonra her biri birkaç derece kendi yerini bulur.
        Finger[] four = [.. new[] { "f_index", "f_middle", "f_ring", "f_pinky" }.Select(Read)];
        (float, float) all = Best((0f, 0f), 60f, 10f, v => four.Sum(finger => Cost(finger, v)));
        foreach (Finger finger in four) Settle(finger, all);
        Finger thumb = Read("thumb");
        Settle(thumb, Best((0f, 0f), 36f, 12f, v => Cost(thumb, v)));

        Finger Read(string name)
        {
            int[] chain = [.. Enumerable.Range(1, 3).Select(k => bones.FindBone($"DEF-{name}_0{k}_R"))];
            Transform3D[] old = [.. chain.Select(pose)];
            Vector3 hinge = old[1].Basis.X.Normalized();
            return new Finger(chain, old, [.. chain.Select(glove.On)], hinge * Mathf.Sign(old[0].Basis.Y.Cross(old[1].Basis.Y).Dot(hinge)));
        }

        void Settle(Finger finger, (float, float) best)
        {
            foreach (float step in new[] { 6f, 3f, 1f }) best = Best(best, step, step, v => Cost(finger, v));
            _fingers.AddRange(finger.Chain.Zip(Bent(finger, best)));
        }

        float Cost(Finger finger, (float First, float Others) bend)
        {
            float cost = 0.012f * (Mathf.Abs(bend.First) + Mathf.Abs(bend.Others)), weight = 30f; // Boğum uca yaklaştıkça değmesi daha önemli.
            Transform3D[] poses = Bent(finger, bend);
            for (int k = 0; k < 3; k++, weight += 45f)
            {
                float[] gaps = Gaps(finger.Skin[k], poses[k]);
                if (gaps.Length > 0) cost += gaps.Average(gap => Mathf.Max(-Sunk - gap, 0f)) * 3000f + Mathf.Max(gaps.Min(), 0f) * weight;
            }
            return cost;
        }
    }

    /// <summary>Bir parmağın üç boğumu: silahı tutarkenki duruşları, üstlerindeki noktalar ve büküldüğü eksen.</summary>
    private sealed record Finger(int[] Chain, Transform3D[] Old, Vector3[][] Skin, Vector3 Hinge);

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
    private float[] Gaps(Vector3[] points, Transform3D pose)
    {
        Transform3D into = Place.AffineInverse() * pose;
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
