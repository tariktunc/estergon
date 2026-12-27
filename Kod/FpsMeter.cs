using Godot;

namespace Estergon;

/// <summary>
/// Ekranın sağ üst köşesindeki FPS sayacı. Ayarlardan açılır; menüde de maçta da görünür. Odaya katılan oyuncu
/// gecikmeyi ve kaybolan paketleri de görür: takılma çizimden mi ağdan mı geliyor, buradan anlaşılır.
/// </summary>
public partial class FpsMeter : CanvasLayer
{
    private Label _text = null!;
    private double _wait;

    public Net? Net { get; set; }

    /// <summary>Göstergede yazan: "144 FPS  32 ms  %0"; ağdan oynanmıyorsa yalnız FPS.</summary>
    public string Line(int fps) => Net is { IsClient: true } net ? $"{fps} FPS  {net.Ping} ms  %{net.LossPercent}" : $"{fps} FPS";

    public override void _Ready()
    {
        Layer = 40;
        ProcessMode = ProcessModeEnum.Always;
        _text = Ui.Text("", 18, Colors.White, HorizontalAlignment.Right, Ui.Bold);
        _text.AddThemeConstantOverride("outline_size", 5);
        _text.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.8f));
        _text.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        _text.GrowHorizontal = Control.GrowDirection.Begin;
        _text.OffsetRight = _text.OffsetLeft = -10f;
        _text.OffsetTop = 5f;
        AddChild(_text);
    }

    public override void _Process(double delta)
    {
        Visible = GameSettings.ShowFps;
        _wait -= delta;
        if (!Visible || _wait > 0) return;
        _wait = 0.25;
        int fps = (int)Engine.GetFramesPerSecond();
        _text.Text = Line(fps);
        _text.SelfModulate = fps >= 60 ? new Color("8fe08a") : fps >= 30 ? new Color("f2c94c") : new Color("f0685a");
    }
}
