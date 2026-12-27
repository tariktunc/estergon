using Godot;

namespace Estergon;

/// <summary>
/// "Arada duvar var mı?" sorusu. Botlar bunu saniyede binlerce kez sorar; uzay sorgusu her yanıtta bir sözlük nesnesi
/// ürettiği için ışın düğümü kullanılır: yanıtı nesne ayırmadan verir, çöp birikip oyunu durdurmaz. Yalnız fizik adımında kullanılır.
/// </summary>
public sealed class WorldRay
{
    private RayCast3D? _ray;

    public bool Blocked(Node3D asker, Vector3 from, Vector3 to)
    {
        if (_ray is null)
        {
            _ray = new RayCast3D { Enabled = false, TopLevel = true, CollisionMask = Layers.World, PhysicsInterpolationMode = Node.PhysicsInterpolationModeEnum.Off };
            asker.AddChild(_ray); // Askerle birlikte silinir.
        }
        _ray.Position = from;
        _ray.TargetPosition = to - from;
        _ray.ForceRaycastUpdate();
        return _ray.IsColliding();
    }
}
