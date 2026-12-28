using Godot;

namespace Estergon;

/// <summary>
/// Yerde kalan yetenek nesneleri (semaver, çıngırak, hoparlör, köpük) ve gösterilen durağan görüntüler. İletileri hazırdır;
/// nesnelerin kendisi onları kullanan karakterlerle gelir.
/// </summary>
public partial class Match
{
    /// <summary>Konukta: numarası verilen nesne kırıldı ya da süresi doldu.</summary>
    public void ShowSkillOver(int id, bool broken) { }

    /// <summary>Konukta: görülen düşmanların o anki yerleri.</summary>
    public void ShowSeen(Vector3[] places, float[] yaws, float time) { }
}
