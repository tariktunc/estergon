using Godot;

namespace Estergon;

/// <summary>Keskin nişancı dürbününün ekranı kaplayan görüntüsü. Artının ortası her zaman ekranın, yani merminin tam ortasıdır.</summary>
public partial class Scope : CanvasLayer
{
    private readonly ShaderMaterial _look = new() { Shader = new Shader { Code = Code } };
    private static readonly StringName Open = "open", Shift = "shift";
    private Vector2 _shift;
    private Shown<float> _openShown;
    private Shown<Vector2> _shiftShown;

    public override void _Ready()
    {
        Layer = -1; // Göstergelerin altında, sahnenin üstünde.
        Visible = false;
        var full = new ColorRect { Material = _look, MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(full);
        full.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }

    /// <summary>open: 0 kapalı, 1 tam nişan. shift: silahın göze göre kayması; kenardaki gölge o yana yürür.</summary>
    public void Look(float open, Vector2 shift)
    {
        Visible = open > 0f;
        _shift = shift.LimitLength(0.16f);
        if (_openShown.Changed(open)) _look.SetShaderParameter(Open, open);
        if (Visible && _shiftShown.Changed(_shift)) _look.SetShaderParameter(Shift, new Vector2(_shift.X, -_shift.Y)); // Kapalıyken görünmez.
    }

    public void Close() => Look(0f, Vector2.Zero);

    /// <summary>Oyun durunca (menü) dürbün kalkar, sürünce geri gelir.</summary>
    public override void _Notification(int what)
    {
        if (what == NotificationPaused) Visible = false;
        else if (what == NotificationUnpaused) Visible = (float)_look.GetShaderParameter(Open) > 0f;
    }

    private const string Code = """
        shader_type canvas_item;
        render_mode unshaded;
        uniform float open = 0.0;
        uniform vec2 shift = vec2(0.0);
        uniform sampler2D screen : hint_screen_texture, filter_linear;

        // Yarı genişliği w olan çizginin yumuşak kenarlı doluluğu.
        float line(float d, float w, float px) { return 1.0 - smoothstep(w - px * 0.6, w + px * 0.6, abs(d)); }

        void fragment() {
            float px = SCREEN_PIXEL_SIZE.y;
            vec2 p = (SCREEN_UV - 0.5) * vec2(SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x, 1.0); // Ekran yüksekliği = 1
            float size = 0.445 * mix(0.55, 1.0, open);
            vec2 q = p - shift * 0.22;
            float r = length(q) / size;

            // Cam: kenara doğru hafif bükülme ve renk ayrışması, ortası hiç oynamaz.
            float bend = 0.035 * pow(clamp(r, 0.0, 1.0), 4.0);
            vec2 uv = SCREEN_UV - (SCREEN_UV - 0.5) * bend;
            vec2 split = (SCREEN_UV - 0.5) * bend * 0.10;
            vec3 view = vec3(texture(screen, uv + split).r, texture(screen, uv).g, texture(screen, uv - split).b);
            view *= vec3(0.97, 1.0, 0.985);

            // Göz bebeği gölgesi: dürbün gözün önünden kayınca bir yandan karanlık girer.
            float pupil = length(p + shift * 0.9) / size;
            view *= 1.0 - smoothstep(0.80, 1.03, pupil) * 0.97;
            view *= 1.0 - 0.35 * smoothstep(0.55, 1.0, r);

            // Artı: ortada ince, kenarda kalın; dört yanda uzaklık çentikleri.
            vec2 a = abs(p);
            float far = max(a.x, a.y) / size, off = min(a.x, a.y);
            float thin = max(px * 0.55, 0.0006);
            float mark = line(off, far > 0.56 ? thin * 4.5 : thin, px) * step(0.016, far);
            float along = max(a.x, a.y);
            float tick = abs(mod(along / 0.045 + 0.5, 1.0) - 0.5) * 0.045;
            mark = max(mark, line(tick, thin, px) * (1.0 - step(0.0065, off)) * step(0.03, along) * step(far, 0.55));
            view = mix(view, vec3(0.008), mark * 0.92);
            float dot_mark = 1.0 - smoothstep(px * 1.2, px * 2.2, length(p));
            view = mix(view, vec3(0.95, 0.10, 0.05), dot_mark);

            // Dürbünün gövdesi: siyah, camın çevresinde ince ışık alan halka.
            float edge = smoothstep(1.0 - 2.0 * px / size, 1.0 + 2.0 * px / size, r);
            float rim = smoothstep(1.0, 1.02, r) * (1.0 - smoothstep(1.02, 1.10, r));
            vec3 tube = vec3(0.004) + vec3(0.050, 0.052, 0.056) * rim * (0.45 - 0.55 * q.y / max(length(q), 0.001));
            view = mix(view, tube, edge);

            COLOR = vec4(mix(texture(screen, SCREEN_UV).rgb, view, smoothstep(0.0, 0.7, open)), 1.0);
        }
        """;
}
