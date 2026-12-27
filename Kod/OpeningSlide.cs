using Godot;

namespace Estergon;

/// <summary>
/// Açılıştaki tek logo ya da resim (Opening.Slides): ortada, kırpılmadan ve değiştirilmeden durur. Resmin çevresinde kenarının renkleri sürer; kenarda
/// resimle aynıdır, uzaklaştıkça bulanır ve kararır, böylece resmin bittiği yerde çizgi görünmez.
/// </summary>
public partial class OpeningSlide(Slide slide) : CanvasLayer
{
    private readonly Control _view = slide.Logo ? new CenterContainer() : new ColorRect();
    private float _strength;

    /// <summary>Görünürlük, 0–1.</summary>
    public float Strength
    {
        get => _strength;
        set => _view.Modulate = Colors.White with { A = Mathf.SmoothStep(0f, 1f, _strength = Mathf.Clamp(value, 0f, 1f)) };
    }

    public override void _Ready()
    {
        Layer = 30; // Menünün üstünde, güncelleme penceresinin altında.
        Strength = 0f;
        _view.MouseFilter = Control.MouseFilterEnum.Ignore;
        _view.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(_view);
        if (slide.Logo) _view.AddChild(Logos.Alone(slide));
        else Picture();
    }

    private void Picture()
    {
        Texture2D art = Ui.Art(slide.Art);
        // Bulanıklık küçültülmüş kopyalardan okunur; ekran resimleri küçük kopyasız içe aktarıldığı için burada üretilir.
        if (art.GetImage() is { } image && !image.IsEmpty() && image.GenerateMipmaps() == Error.Ok) art = ImageTexture.CreateFromImage(image);
        var look = new ShaderMaterial { Shader = new Shader { Code = Code } };
        look.SetShaderParameter("art", art);
        look.SetShaderParameter("tall", slide.Tall);
        _view.Material = look;
        _view.Resized += () => look.SetShaderParameter("box", _view.Size);
        look.SetShaderParameter("box", _view.Size);
    }

    private const string Code = """
        shader_type canvas_item;
        uniform sampler2D art : filter_linear_mipmap, repeat_disable;
        uniform vec2 box = vec2(1600.0, 900.0);
        uniform float tall = 1.0;

        // COLOR.a yazılmaz: belirme ve sönme (Modulate) onunla gelir.
        void fragment() {
            vec2 size = vec2(textureSize(art, 0));
            // Resmin tamamı sığar: p, resmin içinde 0–1, dışında onu aşar. away: resme uzaklık, ekran boyu cinsinden.
            vec2 shown = size * min(box.x / size.x, box.y / size.y) * tall;
            vec2 p = (UV - 0.5) * box / shown + 0.5;
            vec2 past = max(max(-p, p - 1.0), 0.0);
            float away = length(past * shown) / box.y;
            if (away <= 0.0) {
                COLOR.rgb = textureLod(art, p, 0.0).rgb;
            } else {
                // Yalnız kenardaki dar şerit yansır: içerideki eşyalar ikinci kez seçilmesin.
                vec2 mirrored = abs(clamp(p, 0.0, 1.0) - min(past * 0.3, 1.0));
                float radius = 0.1 * smoothstep(0.0, 0.07, away);
                float lod = log2(max(radius * size.y * 0.3, 1.0));
                vec3 sum = vec3(0.0);
                for (int i = 0; i < 24; i++) {
                    float angle = float(i) * 2.399963;
                    vec2 step_to = vec2(cos(angle), sin(angle)) * sqrt((float(i) + 0.5) / 24.0) * radius;
                    vec2 at = mirrored + step_to * size.y / size;
                    sum += textureLod(art, 1.0 - abs(1.0 - abs(at)), lod).rgb;
                }
                COLOR.rgb = sum / 24.0 * mix(1.0, 0.1, smoothstep(-0.12, 0.42, away) * smoothstep(0.0, 0.05, away));
            }
        }
        """;
}
