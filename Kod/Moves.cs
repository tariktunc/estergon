using System;
using System.IO;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Hareket kayıtlarının sırası. Kaynak/asker/paket.py aynı sırayla yazar; yönlüler önden sola doğru 45 derece arayladır.</summary>
public enum Move
{
    Stand = 0, Walk = 1, Run = 9, Sprint = 17, Crouch = 18, CrouchWalk = 19, Air = 27, Land = 28, Die = 29, Fire = 32, Reload = 33, Hurt = 34, Count = 36,
}

/// <summary>Askerin bir andaki pozu: kalçanın yeri ve kemiklerin ebeveyne göre dönüşü (Moves.Bones sırasıyla).</summary>
public sealed class Pose
{
    public Vector3 Root;
    /// <summary>Kalçanın adımlar boyunca ortalama yüksekliği.</summary>
    public float Level;
    public readonly Quaternion[] Turn = new Quaternion[Moves.Bones.Length];
    /// <summary>Şimdiye kadar katılan ağırlıkların toplamı.</summary>
    public float Total { get; private set; }

    public void Clear() => Total = 0f;

    /// <summary>Kaydın o anını ağırlığı kadar katar; sıra önemli değildir, ağırlıkların toplamı 1 olmak zorunda değildir.</summary>
    public void Mix(Clip clip, float at, float weight)
    {
        if (weight < 0.002f) return;
        Total += weight;
        float part = weight / Total;
        clip.Find(at, out int a, out int b, out float mix);
        Vector3 root = clip.Root[a].Lerp(clip.Root[b], mix);
        Root = part >= 1f ? root : Root.Lerp(root, part);
        float level = clip.Loop ? clip.Level : root.Y;
        Level = part >= 1f ? level : Mathf.Lerp(Level, level, part);
        Quaternion[] from = clip.Turn[a], to = clip.Turn[b];
        for (int i = 0; i < Turn.Length; i++)
        {
            Quaternion turn = Blend(from[i], to[i], mix);
            Turn[i] = part >= 1f ? turn : Blend(Turn[i], turn, part);
        }
    }

    /// <summary>İki dönüşün kısa yoldan karışımı.</summary>
    public static Quaternion Blend(Quaternion a, Quaternion b, float t)
    {
        float s = a.Dot(b) < 0f ? -t : t, k = 1f - t;
        return new Quaternion(a.X * k + b.X * s, a.Y * k + b.Y * s, a.Z * k + b.Z * s, a.W * k + b.W * s).Normalized();
    }
}

/// <summary>Bir hareket kaydı. Döngülülerde sol ayağın en önde olduğu an başta durur; karışınca adımlar uyuşur.</summary>
public sealed class Clip
{
    public required Vector3[] Root { get; init; }
    public required Quaternion[][] Turn { get; init; }
    public required bool Loop { get; init; }
    public required float Length { get; init; }
    /// <summary>Bir adım döngüsünde alınan yol (m, iskelet ölçeğinde).</summary>
    public required float Stride { get; init; }
    public float Speed => Stride / Length;
    /// <summary>Kalçanın ortalama yüksekliği.</summary>
    public required float Level { get; init; }
    /// <summary>Ölüm kayıtlarında gövdenin düştüğü yön.</summary>
    public Vector3 Falls { get; set; }

    /// <summary>at: döngüde tur, ötekilerde 0-1 arası.</summary>
    public void Find(float at, out int a, out int b, out float mix)
    {
        int count = Turn.Length;
        at = Loop ? (at - Mathf.Floor(at)) * count : Mathf.Clamp(at, 0f, 1f) * (count - 1);
        a = Mathf.Min((int)at, count - 1);
        b = Loop ? (a + 1) % count : Mathf.Min(a + 1, count - 1);
        mix = at - a;
    }
}

/// <summary>Duruşun üstüne binen kısa hareket (ateş, şarjör, vurulma): duruştan farklar.</summary>
public sealed class Nudge
{
    public readonly record struct Frame(Vector3 Hips, Vector3 Gun, Quaternion HipTurn, Quaternion Chest, Quaternion Head, Quaternion GunTurn);

    public required Frame[] Frames { get; init; }
    public required float Length { get; init; }

    public Frame At(float share)
    {
        float at = Mathf.Clamp(share, 0f, 1f) * (Frames.Length - 1);
        int i = Mathf.Min((int)at, Frames.Length - 2);
        (Frame a, Frame b, float t) = (Frames[i], Frames[i + 1], at - i);
        return new Frame(a.Hips.Lerp(b.Hips, t), a.Gun.Lerp(b.Gun, t), Pose.Blend(a.HipTurn, b.HipTurn, t), Pose.Blend(a.Chest, b.Chest, t), Pose.Blend(a.Head, b.Head, t), Pose.Blend(a.GunTurn, b.GunTurn, t));
    }
}

/// <summary>
/// Askerlerin bütün hareket kayıtları. Oyun paketinde hareket.ehr vardır; açık depoda bulunmaz (kaydın lisansı ham dosyayı
/// paylaşmaya izin vermez), o zaman aynı düzendeki CC0 kayıtlar (hareket_acik.ehr) kullanılır.
/// </summary>
public static class Moves
{
    public const string File = "res://Varliklar/asker/hareket.ehr", OpenFile = "res://Varliklar/asker/hareket_acik.ehr";

    /// <summary>Kayıtlarda bulunan kemikler, dosyadaki sırayla.</summary>
    public static readonly string[] Bones =
    [
        "Pelvis", "Spine", "Spine1", "Spine2", "Neck", "Head", "L Clavicle", "L UpperArm", "L Forearm", "L Hand", "R Clavicle", "R UpperArm", "R Forearm", "R Hand",
        "L Thigh", "L Calf", "L Foot", "L Toe0", "R Thigh", "R Calf", "R Foot", "R Toe0",
    ];

    private static Clip[] _clips = [];
    private static Nudge[] _nudges = [];

    public static bool Loaded => _clips.Length > 0;
    /// <summary>Özel kayıtlar mı yüklendi, yoksa açık olanlar mı?</summary>
    public static bool Full { get; private set; }

    public static Clip Of(Move move, int index = 0) => _clips[(int)move + index];
    public static Nudge Extra(Move move, int index = 0) => _nudges[(int)move - (int)Move.Fire + index];

    public static void Load(Rig rig, bool open = false)
    {
        Full = !open && Godot.FileAccess.FileExists(File);
        using var data = new BinaryReader(new MemoryStream(Godot.FileAccess.GetFileAsBytes(Full ? File : OpenFile)));
        if (data.ReadUInt32() != 0x31524845 || data.ReadInt32() != (int)Move.Count || data.ReadInt32() != Bones.Length) throw new InvalidDataException("Hareket dosyası bu sürümün değil.");
        Vector3 Place() => new(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
        Quaternion Turn() => new Quaternion(data.ReadInt16(), data.ReadInt16(), data.ReadInt16(), data.ReadInt16()).Normalized();

        var clips = new Clip[(int)Move.Fire];
        var nudges = new Nudge[(int)Move.Count - (int)Move.Fire];
        for (int n = 0; n < (int)Move.Count; n++)
        {
            int kind = data.ReadInt32(), count = data.ReadInt32();
            float length = data.ReadSingle(), stride = data.ReadSingle();
            if (kind == 2)
            {
                var frames = new Nudge.Frame[count];
                for (int f = 0; f < count; f++) frames[f] = new Nudge.Frame(Place(), Place(), Turn(), Turn(), Turn(), Turn());
                nudges[n - clips.Length] = new Nudge { Frames = frames, Length = length };
                continue;
            }
            var root = new Vector3[count];
            var turn = new Quaternion[count][];
            for (int f = 0; f < count; f++)
            {
                root[f] = Place();
                turn[f] = new Quaternion[Bones.Length];
                for (int b = 0; b < Bones.Length; b++) turn[f][b] = Turn();
            }
            clips[n] = new Clip { Root = root, Turn = turn, Loop = kind == 1, Length = length, Stride = stride, Level = root.Average(r => r.Y) };
        }

        // Ölürken başın gittiği yön: vurulma yönüne en uygun kayıt buna göre seçilir.
        int head = rig.Bone("Head");
        for (int n = (int)Move.Die; n < (int)Move.Fire; n++)
        {
            Vector3 Head(int frame)
            {
                for (int b = 0; b < Bones.Length; b++) rig.Local[rig.Bone(Bones[b])] = new Transform3D(new Basis(clips[n].Turn[frame][b]), b == 0 ? clips[n].Root[frame] : rig.Rest(rig.Bone(Bones[b])).Origin);
                rig.Begin();
                return rig.Global(head).Origin;
            }
            clips[n].Falls = ((Head(clips[n].Turn.Length - 1) - Head(0)) with { Y = 0f }).Normalized();
        }
        (_clips, _nudges) = (clips, nudges);
    }
}
