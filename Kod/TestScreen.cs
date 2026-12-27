using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Denetimin ekran boyu: --ekran=1280x720. Penceresiz çalışan motor --resolution seçeneğini dinlemez ve kare bir ekran açar;
/// bu yüzden taşma ve sığma denetimleri boyu buradan alır.
/// </summary>
public partial class Tests
{
    public override void _EnterTree()
    {
        if (OS.GetCmdlineUserArgs().LastOrDefault(a => a.StartsWith("--ekran=")) is not { } arg) return;
        int[] size = [.. arg["--ekran=".Length..].Split('x').Select(int.Parse)];
        GetTree().Root.Size = new Vector2I(size[0], size[1]);
        GD.Print($"ekran: {size[0]}x{size[1]}, görünen {GetViewport().GetVisibleRect().Size}");
    }
}
