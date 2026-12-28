using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Üslerin duvarındaki tablolar, doğan askerin önünde. Yalnız görüntüdür: çarpışması, gölgesi ve kendi ışığı yoktur; mermiyi, botları,
/// yol ağını ve mini haritayı etkilemez. Yeni tablo Walls'a bir satırdır; yerini --test=tablo denetler (PaintingTests.cs).
/// </summary>
public partial class TownMap
{
    /// <summary>Resimler ve duvarın pişmiş ışığını kaç katıyla aldıkları: ilki koyudur, gölgede de okunsun.</summary>
    private static readonly (string File, float Lift)[] Pictures = [("res://Varliklar/tablo/tablo.jpg", 1.8f), ("res://Varliklar/tablo/tablo2.jpg", 1.2f)];
    /// <summary>Harita kurulmadan önce arka planda yüklenirler (MapPlan.Files).</summary>
    public static IEnumerable<string> PaintingFiles => Pictures.Select(p => p.File);

    /// <summary>Resmin eni (m); boyu resmin kendi oranından gelir.</summary>
    private const float PaintingWide = 1.2f;
    /// <summary>Çerçevenin eni (m).</summary>
    private const float FrameWide = 0.05f;
    /// <summary>Bundan uzakta çizilmez; haritanın ince ayrıntılarıyla aynı sınır.</summary>
    private const float PaintingFar = 45f;

    /// <summary>
    /// Harita, üs, resim, ortasının duvardaki yeri, baktığı yön (derece; 0: +Z, 90: +X) ve o duvara pişmiş ışık (köşelerdeki CUSTOM0'dan ölçüldü).
    /// </summary>
    private static readonly (string Map, Team Base, int Picture, Vector3 Place, float Yaw, Vector3 Light)[] Walls =
    [
        ("bozkir", Team.Blue, 0, new(3.45f, 1.95f, -26.41f), 180f, new(0.32f, 0.35f, 0.46f)), // karşıdaki ahşap kaplama
        ("bozkir", Team.Blue, 1, new(10.15f, 1.95f, -26.41f), 180f, new(0.36f, 0.37f, 0.48f)), // onun solundaki ahşap kaplama
        ("bozkir", Team.Red, 0, new(-2f, 2.95f, 22.98f), 0f, new(0.55f, 0.51f, 0.59f)), // karşıdaki kum sıva
        ("bozkir", Team.Red, 1, new(-5.58f, 2.95f, 23.917f), 20.43f, new(0.45f, 0.42f, 0.52f)), // solundaki ahşap kaplama
        ("marmara", Team.Blue, 0, new(-22.67f, 1.95f, 4.06f), 0f, new(0.31f, 0.32f, 0.35f)), // karşıdaki ahşap kaplama
        ("marmara", Team.Blue, 1, new(-30.6f, 1.95f, 2.46f), 90f, new(0.44f, 0.43f, 0.42f)), // sokağın karşı yanındaki sıva
        ("marmara", Team.Red, 0, new(32.5f, 4.95f, -5.18f), -90f, new(0.31f, 0.32f, 0.32f)), // soldaki dükkânın yanındaki ahşap kaplama
        ("toros", Team.Blue, 0, new(-42.5f, 1.95f, -2.4f), -90f, new(0.72f, 0.66f, 0.69f)), // karşıdaki gar duvarı
        ("toros", Team.Blue, 1, new(-42.5f, 1.95f, 3.6f), -90f, new(0.52f, 0.5f, 0.58f)), // yanındaki kum sıva
        ("toros", Team.Red, 0, new(42.5f, 1.95f, -2.4f), 90f, new(0.75f, 0.67f, 0.69f)), // karşıdaki gar duvarı
        ("toros", Team.Red, 1, new(42.5f, 1.95f, 3.6f), 90f, new(0.48f, 0.46f, 0.55f)), // yanındaki kum sıva
    ];

    /// <summary>Bu haritada asılı tablolar ve kimin üssünde oldukları.</summary>
    public List<(Team Base, MeshInstance3D Node)> Paintings { get; } = [];

    private void HangPaintings()
    {
        var frame = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 0.55f, MetallicSpecular = 0.35f };
        foreach ((string map, Team team, int picture, Vector3 place, float yaw, Vector3 light) in Walls)
        {
            if (map != Plan.Id) continue;
            var texture = GD.Load<Texture2D>(Pictures[picture].File);
            Vector3 glow = light * Pictures[picture].Lift;
            var painting = new MeshInstance3D
            {
                Name = $"Tablo{Paintings.Count + 1}", Mesh = PaintingMesh(new Vector2(1f, (float)texture.GetHeight() / texture.GetWidth()) * PaintingWide),
                Position = place, RotationDegrees = new Vector3(0f, yaw, 0f),
                Layers = 2, // Haritanın katmanı: askerlere düşen yan ışıklar duvarı da tabloyu da aydınlatmaz.
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled, VisibilityRangeEnd = PaintingFar,
            };
            painting.Mesh.SurfaceSetMaterial(0, new StandardMaterial3D
            {
                AlbedoTexture = texture, Roughness = 0.9f, MetallicSpecular = 0.2f, // Mat vernik: güneşte parlayıp resmi örtmesin
                TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic, TextureRepeat = false,
                // Duvarlar gibi aydınlanır: güneş oyundan, gök ve seken ışık duvara pişmiş olandan; ortam ışığı ikisini bir daha katmasın.
                DisableAmbientLight = true, EmissionEnabled = true, EmissionTexture = texture, EmissionOperator = BaseMaterial3D.EmissionOperatorEnum.Multiply,
                Emission = new Color(glow.X, glow.Y, glow.Z).LinearToSrgb(),
            });
            painting.Mesh.SurfaceSetMaterial(1, frame);
            AddChild(painting);
            Paintings.Add((team, painting));
        }
    }

    /// <summary>Resim (0. yüzey) ve çerçevesi (1. yüzey). Arkası Z = 0'da duvara dayanır, önü +Z'ye bakar.</summary>
    private static ArrayMesh PaintingMesh(Vector2 size)
    {
        const float sunk = 0.02f; // Resmin duvardan uzaklığı: çerçevenin ağzından içeride, duvarla titreşmeyecek kadar önde
        Vector2 half = size * 0.5f;
        var picture = new SurfaceTool();
        picture.Begin(Mesh.PrimitiveType.Triangles);
        picture.SetNormal(Vector3.Back);
        foreach ((float x, float y) in new[] { (-1f, 1f), (1f, 1f), (1f, -1f), (-1f, 1f), (1f, -1f), (-1f, -1f) })
        {
            picture.SetUV(new Vector2(x + 1f, 1f - y) * 0.5f);
            picture.AddVertex(new Vector3(x * half.X, y * half.Y, sunk));
        }

        // Çerçevenin kesiti: resmin kenarından uzaklık, duvardan çıkıntı ve o parçanın rengi. İçteki ince pah yaldızlıdır, arkası duvara 5 mm girer.
        Color wood = new("4d3321"), gilt = new("b08a45");
        (float Out, float Deep, Color Paint)[] cut = [(0f, sunk, gilt), (0.010f, 0.034f, wood), (0.018f, 0.045f, wood), (0.042f, 0.045f, wood), (FrameWide, 0.036f, wood), (FrameWide, -0.005f, wood)];
        var frame = new SurfaceTool();
        frame.Begin(Mesh.PrimitiveType.Triangles);
        Vector3 Corner(int i, (float Out, float Deep, Color) p) => new((i is 1 or 2 ? 1f : -1f) * (half.X + p.Out), (i < 2 ? 1f : -1f) * (half.Y + p.Out), p.Deep);
        for (int side = 0; side < 4; side++)
        for (int i = 0; i + 1 < cut.Length; i++)
        {
            int next = (side + 1) % 4;
            Vector3 a = Corner(side, cut[i]), b = Corner(side, cut[i + 1]), c = Corner(next, cut[i + 1]), d = Corner(next, cut[i]);
            frame.SetNormal((c - a).Cross(b - a).Normalized());
            frame.SetColor(cut[i].Paint);
            foreach (Vector3 v in new[] { a, b, c, a, c, d }) frame.AddVertex(v);
        }
        return frame.Commit(picture.Commit());
    }
}
