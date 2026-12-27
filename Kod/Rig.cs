using System;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// İskelet üzerinde çalışan küçük yardımcı: kemikleri model uzayında döndürür ve iki kemikli
/// uzuvları (kol, bacak) istenen noktaya uzatır. Asker modeli de birinci şahıs kolları da kullanır.
/// </summary>
public sealed class Rig
{
    public readonly Skeleton3D Skeleton;
    private readonly int[] _parent;
    private readonly Transform3D[] _rest;
    private readonly Transform3D[] _globalRest;
    private readonly Transform3D[] _global;
    private readonly bool[] _dirty;

    public Rig(Skeleton3D skeleton)
    {
        Skeleton = skeleton;
        int count = skeleton.GetBoneCount();
        _parent = new int[count];
        _rest = new Transform3D[count];
        _globalRest = new Transform3D[count];
        _global = new Transform3D[count];
        _dirty = new bool[count];
        for (int i = 0; i < count; i++)
        {
            _parent[i] = skeleton.GetBoneParent(i);
            _rest[i] = skeleton.GetBoneRest(i);
            _globalRest[i] = skeleton.GetBoneGlobalRest(i);
        }
        Local = (Transform3D[])_rest.Clone();
        Begin();
    }

    /// <summary>Kemiklerin ebeveyne göre pozu. Değiştirdikten sonra Begin ile zincir yeniden kurulur.</summary>
    public Transform3D[] Local { get; }

    public int Bone(string name)
    {
        int index = Skeleton.FindBone("Bip01 " + name);
        return index >= 0 ? index : throw new InvalidOperationException($"Kemik yok: {name}");
    }

    public Transform3D Rest(int bone) => _rest[bone];
    public Transform3D GlobalRest(int bone) => _globalRest[bone];
    public Transform3D Global(int bone) => _global[bone];

    /// <summary>Ağın çizildiği pozda kemiğin ebeveynine göre yönü: bu açıdayken kumaş hiç burulmaz.</summary>
    public Basis Natural(int parent, int bone)
    {
        Skin skin = Skeleton.GetChildren().OfType<MeshInstance3D>().First().Skin;
        Basis Bind(int b) => skin.GetBindPose(Enumerable.Range(0, skin.GetBindCount()).First(i => skin.GetBindName(i) == Skeleton.GetBoneName(b))).Basis;
        return (Bind(parent) * Bind(bone).Inverse()).Orthonormalized();
    }

    /// <summary>Yerel pozlardan model uzayındaki dönüşümleri hesaplar (ebeveyn her zaman önce gelir).</summary>
    public void Begin()
    {
        for (int i = 0; i < _global.Length; i++)
            _global[i] = _parent[i] < 0 ? Local[i] : _global[_parent[i]] * Local[i];
    }

    /// <summary>Kemiği model uzayında verilen yöne koyar ve altındaki bütün kemikleri taşır.</summary>
    public void SetGlobal(int bone, Transform3D value)
    {
        Transform3D parent = _parent[bone] < 0 ? Transform3D.Identity : _global[_parent[bone]];
        Local[bone] = parent.AffineInverse() * value;
        _global[bone] = value;
        Array.Clear(_dirty);
        _dirty[bone] = true;
        for (int i = bone + 1; i < _global.Length; i++)
        {
            if (_parent[i] < 0 || !_dirty[_parent[i]]) continue;
            _dirty[i] = true;
            _global[i] = _global[_parent[i]] * Local[i];
        }
    }

    public void Rotate(int bone, Basis modelRotation)
    {
        Transform3D g = _global[bone];
        SetGlobal(bone, new Transform3D(modelRotation * g.Basis, g.Origin));
    }

    /// <summary>
    /// İki kemikli uzuv: üst kemik ve orta kemik, uç kemiği hedefe getirecek şekilde döner.
    /// Eklem (dirsek/diz) "pole" yönüne doğru bükülür.
    /// </summary>
    public void Reach(int upper, int middle, int end, Vector3 target, Vector3 pole)
    {
        Vector3 root = _global[upper].Origin;
        float a = _globalRest[upper].Origin.DistanceTo(_globalRest[middle].Origin);
        float b = _globalRest[middle].Origin.DistanceTo(_globalRest[end].Origin);
        Vector3 to = target - root;
        float distance = Mathf.Clamp(to.Length(), Mathf.Abs(a - b) + 0.01f, (a + b) * 0.998f);
        Vector3 direction = to.Normalized();
        Vector3 side = (pole - direction * pole.Dot(direction)).Normalized();
        float along = (a * a - b * b + distance * distance) / (2f * distance);
        float out_ = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
        Vector3 joint = root + direction * along + side * out_;

        Vector3 u = _globalRest[upper].Origin, m = _globalRest[middle].Origin, e = _globalRest[end].Origin;
        Vector3 line = (e - u).Normalized();
        Vector3 restSide = m - u;
        restSide = (restSide - line * restSide.Dot(line)).Normalized();
        Place(upper, m - u, restSide, joint - root, side);
        Place(middle, e - m, restSide, root + direction * distance - joint, side);
    }

    /// <summary>
    /// Kayıttan gelen uzvun ucunu hedefe taşır: üst ve orta kemik en kısa yoldan döner, kaydın kendi ekseni çevresindeki dönüşü korunur.
    /// Eklem şimdiki yönünde bükülür; pole verilirse ağırlığı kadar oraya bakar.
    /// </summary>
    public void Pull(int upper, int middle, int end, Vector3 target, Vector3 pole, float weight)
    {
        Vector3 root = _global[upper].Origin, knee = _global[middle].Origin - root, shin = _global[end].Origin - _global[middle].Origin;
        float a = knee.Length(), b = shin.Length();
        Vector3 to = target - root, direction = to.Normalized();
        float distance = Mathf.Clamp(to.Length(), Mathf.Abs(a - b) + 0.01f, (a + b) * 0.998f);
        Vector3 side = knee - direction * knee.Dot(direction), wish = pole - direction * pole.Dot(direction);
        side = (side.Normalized() * (1f - weight) * Mathf.Min(1f, side.Length() * 25f) + wish.Normalized() * Mathf.Max(weight, 0.12f)).Normalized();
        float along = (a * a - b * b + distance * distance) / (2f * distance);
        Vector3 joint = direction * along + side * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
        Rotate(upper, Shortest(knee, joint));
        Rotate(middle, Shortest(_global[end].Origin - _global[middle].Origin, direction * distance - joint));
    }

    /// <summary>Bir yönü öbürüne en kısa yoldan çeviren dönüş.</summary>
    public static Basis Shortest(Vector3 from, Vector3 to)
    {
        Vector3 axis = from.Cross(to);
        float sine = axis.Length();
        return sine < 1e-7f ? Basis.Identity : new Basis(axis / sine, Mathf.Atan2(sine, from.Dot(to)));
    }

    /// <summary>Kemiği, dinlenme pozundaki yön ve bükülme tarafı istenenlere denk gelecek şekilde döndürür.</summary>
    private void Place(int bone, Vector3 restDirection, Vector3 restSide, Vector3 direction, Vector3 side)
    {
        Basis turn = Frame(direction, side) * Frame(restDirection, restSide).Transposed();
        SetGlobal(bone, new Transform3D(turn * _globalRest[bone].Basis, _global[bone].Origin));
    }

    /// <summary>İlk ekseni "forward", ikinci ekseni "side" tarafına bakan dik eksen takımı.</summary>
    public static Basis Frame(Vector3 forward, Vector3 side)
    {
        forward = forward.Normalized();
        Vector3 normal = forward.Cross(side).Normalized();
        return new Basis(forward, normal.Cross(forward), normal);
    }

    /// <summary>Hesaplanan pozu ekrana verir.</summary>
    public void Apply(ReadOnlySpan<int> bones)
    {
        foreach (int bone in bones) Skeleton.SetBonePoseRotation(bone, Local[bone].Basis.GetRotationQuaternion());
        Skeleton.SetBonePosePosition(0, Local[0].Origin);
    }
}
