using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Maçın ilk karelerinde, daha görünmemiş her şeyi (mermi izi, toz, kovan, namlu alevi, silahlar, askerler) göze görünmeyecek kadar küçük
/// bir kez çizer; ekran kartı onların programlarını ilk atışta ya da ilk ölümde değil, geri sayımda hazırlar. Maçın düğümlerinden kendi toplar:
/// yeni eklenen etkiler için bir şey yazmak gerekmez.
/// </summary>
public partial class Warmup : Node3D
{
    /// <summary>Maçta görünecek her şey (isinma seçeneği); değilse yalnız desenli ve boru dürbünlü silahların programları.</summary>
    public bool Whole { get; init; }

    private const int Frames = 12;
    private int _left = Frames;

    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        foreach (MeshInstance3D sample in GunModel.Samples()) AddChild(sample);
        if (!Whole) return;
        var seen = new HashSet<(Mesh, Material?, bool, uint)>();
        foreach (GeometryInstance3D part in GetParent().FindChildren("*", "GeometryInstance3D", true, false).Cast<GeometryInstance3D>())
        {
            Mesh? mesh = part switch { MeshInstance3D m => m.Mesh, CpuParticles3D p => p.Mesh, MultiMeshInstance3D m => m.Multimesh?.Mesh, _ => null };
            bool many = part is not MeshInstance3D;
            if (mesh is null || !seen.Add((mesh, part.MaterialOverride, many, part.Layers))) continue;
            float size = Mathf.Max(mesh.GetAabb().Size.Length(), 0.001f);
            GeometryInstance3D copy = many ? new MultiMeshInstance3D { Multimesh = One(mesh, part as MultiMeshInstance3D) } : Copy(mesh, (MeshInstance3D)part);
            (copy.MaterialOverride, copy.Layers, copy.CastShadow) = (part.MaterialOverride, part.Layers, part.CastShadow);
            copy.Scale = Vector3.One * (0.0004f / size); // Bir metre uzakta bir noktadan küçük
            AddChild(copy);
        }
    }

    /// <summary>Parçacıklar kartta çoğaltılmış ağ olarak çizilir; aynı düzende tek kopya.</summary>
    private static MultiMesh One(Mesh mesh, MultiMeshInstance3D? like)
    {
        var one = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = like?.Multimesh.UseColors ?? true, UseCustomData = like?.Multimesh.UseCustomData ?? true, Mesh = mesh, InstanceCount = 1 };
        one.SetInstanceTransform(0, Transform3D.Identity);
        return one;
    }

    private static MeshInstance3D Copy(Mesh mesh, MeshInstance3D part)
    {
        var copy = new MeshInstance3D { Mesh = mesh };
        for (int i = 0; i < part.GetSurfaceOverrideMaterialCount(); i++) copy.SetSurfaceOverrideMaterial(i, part.GetSurfaceOverrideMaterial(i));
        return copy;
    }

    public override void _Process(double delta)
    {
        if (GetViewport().GetCamera3D() is not { } camera) return;
        GlobalTransform = new Transform3D(Basis.Identity, camera.GlobalPosition - camera.GlobalBasis.Z);
        if (--_left < 0) QueueFree();
    }
}
