using System.Collections.Generic;
using Godot;

namespace Estergon;

/// <summary>Kapmaca bölgelerinin sahadaki görüntüsü: yerde ışıklı halka, ortada inip çıkan bayrak.</summary>
public partial class ZoneFlags(IReadOnlyList<Zone> zones) : Node3D
{
    private const float PoleHeight = 6.2f, FlagWide = 1.9f, FlagTall = 1.15f;
    private static readonly Color Neutral = new(0.82f, 0.82f, 0.78f);

    private sealed class Post
    {
        public Node3D Flag = null!;
        public ShaderMaterial Cloth = null!, Ring = null!;
        public Color Color = Neutral;
        public float Height;
        public Shown<Color> ClothShown, RingShown;
        public Shown<bool> AlarmShown;
    }

    private static readonly StringName Tint = "tint", Alarm = "alarm";

    private readonly List<Post> _posts = [];

    public ZoneFlags() : this([]) { }

    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        var metal = new StandardMaterial3D { AlbedoColor = new Color("8d8a82"), Metallic = 0.7f, Roughness = 0.45f };
        var stone = new StandardMaterial3D { AlbedoColor = new Color("8b8479"), Roughness = 0.95f };
        var clothShader = new Shader { Code = ClothCode };
        var ringShader = new Shader { Code = RingCode };
        foreach (Zone zone in zones)
        {
            var root = new Node3D { Position = zone.Center, Name = $"Bolge{zone.Letter}" };
            AddChild(root);
            root.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.028f, BottomRadius = 0.042f, Height = PoleHeight, RadialSegments = 10, Material = metal }, Position = Vector3.Up * PoleHeight * 0.5f });
            root.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.065f, Height = 0.13f, RadialSegments = 10, Rings = 5, Material = metal }, Position = Vector3.Up * (PoleHeight + 0.04f) });
            root.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.22f, BottomRadius = 0.30f, Height = 0.22f, RadialSegments = 8, Material = stone }, Position = Vector3.Up * 0.1f });

            var post = new Post { Cloth = new ShaderMaterial { Shader = clothShader }, Ring = new ShaderMaterial { Shader = ringShader } };
            post.Cloth.SetShaderParameter("letter", Letter(zone.Letter));
            post.Flag = new MeshInstance3D
            {
                Mesh = new PlaneMesh { Size = new Vector2(FlagWide, FlagTall), SubdivideWidth = 18, SubdivideDepth = 4, Orientation = PlaneMesh.OrientationEnum.Z, Material = post.Cloth, CenterOffset = new Vector3(FlagWide * 0.5f + 0.04f, 0f, 0f) },
                RotationDegrees = new Vector3(0f, 28f, 0f), ExtraCullMargin = 1f,
            };
            root.AddChild(post.Flag);
            // Halka yere serilir; yerin engebesi ve molozlar için biraz yukarıdadır.
            AddChild(new MeshInstance3D
            {
                Mesh = Band(zone.Radius), MaterialOverride = post.Ring, Position = zone.Center + Vector3.Up * 0.05f,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
            _posts.Add(post);
            Paint(post, zone, 1f);
        }
    }

    public override void _Process(double delta)
    {
        for (int i = 0; i < _posts.Count; i++) Paint(_posts[i], zones[i], 1f - Mathf.Exp(-6f * (float)delta));
    }

    private static void Paint(Post post, Zone zone, float blend)
    {
        Color color = zone.Owner is { } owner ? Palette.Of(owner) : Neutral;
        post.Color = post.Color.Lerp(color, blend);
        // Bayrağın rengi kimin çektiğini, yüksekliği ne kadar çekildiğini gösterir.
        Color cloth = Mathf.Abs(zone.Progress) < 0.03f ? Neutral : Palette.Of(zone.Progress > 0f ? Team.Blue : Team.Red);
        post.Height = Mathf.Lerp(post.Height, Mathf.Lerp(1.5f, PoleHeight - FlagTall * 0.5f - 0.1f, zone.Owner is null && zone.Progress == 0f ? 0.4f : Mathf.Abs(zone.Progress)), blend);
        post.Flag.Position = Vector3.Up * post.Height;
        if (post.ClothShown.Changed(cloth)) post.Cloth.SetShaderParameter(Tint, cloth);
        if (post.RingShown.Changed(post.Color)) post.Ring.SetShaderParameter(Tint, post.Color);
        if (post.AlarmShown.Changed(zone.Contested)) post.Ring.SetShaderParameter(Alarm, zone.Contested ? 1f : 0f);
    }

    /// <summary>Halkanın yere serilen kısmı ile kenarından yükselen ışık perdesi.</summary>
    private static ArrayMesh Band(float radius)
    {
        const int parts = 96;
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        void Strip(float r0, float y0, float v0, float r1, float y1, float v1)
        {
            for (int i = 0; i < parts; i++)
            {
                float a = Mathf.Tau * i / parts, b = Mathf.Tau * (i + 1) / parts;
                Vector3 P(float angle, float r, float y) => new(Mathf.Cos(angle) * r, y, Mathf.Sin(angle) * r);
                (Vector3 At, Vector2 Uv)[] quad = [(P(a, r0, y0), new(a, v0)), (P(b, r0, y0), new(b, v0)), (P(b, r1, y1), new(b, v1)), (P(a, r0, y0), new(a, v0)), (P(b, r1, y1), new(b, v1)), (P(a, r1, y1), new(a, v1))];
                foreach ((Vector3 at, Vector2 uv) in quad)
                {
                    tool.SetUV(uv);
                    tool.AddVertex(at);
                }
            }
        }
        Strip(radius - 0.55f, 0f, 0f, radius, 0f, 1f);
        Strip(radius, 0f, 1f, radius, 0.75f, 2f);
        return tool.Commit();
    }

    private static ImageTexture Letter(string letter)
    {
        // Bayraktaki harf 5x7'lik basit bir kalıptan büyütülür.
        string[] rows = letter switch
        {
            "A" => ["01110", "10001", "10001", "11111", "10001", "10001", "10001"],
            "B" => ["11110", "10001", "10001", "11110", "10001", "10001", "11110"],
            _ => ["01111", "10000", "10000", "10000", "10000", "10000", "01111"],
        };
        var small = Image.CreateEmpty(9, 9, false, Image.Format.Rf);
        for (int y = 0; y < 7; y++)
        for (int x = 0; x < 5; x++) small.SetPixel(x + 2, y + 1, rows[y][x] == '1' ? Colors.White : Colors.Black);
        small.Resize(144, 144, Image.Interpolation.Cubic);
        return ImageTexture.CreateFromImage(small);
    }

    private const string ClothCode = """
        shader_type spatial;
        render_mode cull_disabled, diffuse_burley;
        uniform vec4 tint : source_color = vec4(1.0);
        uniform sampler2D letter : hint_default_black, filter_linear;
        void vertex() {
            float far = UV.x;
            float t = TIME * 3.4 + NODE_POSITION_WORLD.x;
            float wave = sin(t - far * 5.5) * 0.16 + sin(t * 1.7 - far * 9.0 + UV.y * 2.0) * 0.05;
            VERTEX.z += wave * far;
            VERTEX.y -= far * far * 0.10;
            NORMAL = normalize(NORMAL + vec3(cos(t - far * 5.5) * 0.55 * far, 0.0, 0.0));
        }
        void fragment() {
            vec2 p = vec2((UV.x - 0.5) * 1.65 + 0.5, UV.y);
            if (!FRONT_FACING) p.x = 1.0 - p.x;
            float ink = p.x > 0.0 && p.x < 1.0 ? smoothstep(0.42, 0.58, texture(letter, p).r) : 0.0;
            float hem = smoothstep(0.035, 0.05, min(min(UV.y, 1.0 - UV.y), 1.0 - UV.x));
            vec3 base = tint.rgb * mix(0.16, 0.30, hem);
            ALBEDO = mix(base, vec3(0.50, 0.49, 0.46), ink);
            ROUGHNESS = 0.9;
            BACKLIGHT = base * 0.35;
            SPECULAR = 0.1;
        }
        """;

    private const string RingCode = """
        shader_type spatial;
        render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled, blend_mix;
        uniform vec4 tint : source_color = vec4(1.0);
        uniform float alarm = 0.0;
        void fragment() {
            float v = UV.y;
            float ground = v <= 1.0 ? smoothstep(0.0, 0.75, v) * 0.45 + smoothstep(0.80, 0.90, v) * 0.45 : 0.0;
            float veil = v > 1.0 ? pow(2.0 - v, 2.2) * 0.30 : 0.0;
            float pulse = 1.0 - alarm * 0.45 * (0.5 + 0.5 * sin(TIME * 9.0));
            ALBEDO = tint.rgb * 1.5;
            ALPHA = clamp((ground + veil) * pulse, 0.0, 1.0);
        }
        """;
}
