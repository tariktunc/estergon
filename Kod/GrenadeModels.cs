using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Bombaların modelleri. El bombası ile yanıcı dosyadan gelir (Kaynak/bicak/uret.py), flaş ile sis kodla kurulur: gövde torna gibi
/// bir kesitin döndürülmesiyle, maşa ve halka ince parçalarla. Orta nokta gövdenin ortası, yukarı +Y, maşa +X yanındadır.
/// </summary>
public static class GrenadeModels
{
    private const int Sides = 28;
    private const string Folder = "res://Varliklar/silah/", Far = "_uzak";

    /// <summary>Dosyadan gelenler: gövde ile elde çekilen pim ayrı parçadır. Yenisi bir satırla eklenir, kodla kurulanı silinir.</summary>
    private static readonly Dictionary<GrenadeKind, string> Names = new() { [GrenadeKind.Frag] = "elbombasi", [GrenadeKind.Fire] = "yanici" };

    private static readonly ArrayMesh?[] _world = new ArrayMesh?[GrenadeRules.Kinds], _hand = new ArrayMesh?[GrenadeRules.Kinds], _pins = new ArrayMesh?[GrenadeRules.Kinds];
    private static readonly Dictionary<string, StandardMaterial3D> _looks = [];

    /// <summary>Açılışta arka planda yüklenecek dosyalar.</summary>
    public static IEnumerable<string> Files => Names.Values.SelectMany(name => new[] { name, name + Far }).SelectMany(name => new[] { ".glb", "_renk.jpg", "_normal.jpg", "_arm.jpg" }, (name, end) => Folder + name + end);

    /// <summary>Dünyada görünen bomba; bir kez kurulur.</summary>
    public static ArrayMesh Of(GrenadeKind kind) => _world[(int)kind] ??= Names.TryGetValue(kind, out string? name) ? Read(name + Far, "govde", near: false) : Build(kind, near: false);

    /// <summary>Eldeki bomba: silah gibi kendi görüş açısıyla çizilir.</summary>
    public static ArrayMesh InHand(GrenadeKind kind) => _hand[(int)kind] ??= Names.TryGetValue(kind, out string? name) ? Read(name, "govde", near: true) : Build(kind, near: true);

    /// <summary>Eldeki bombadan çekilen pim ve halkası.</summary>
    public static ArrayMesh PinOf(GrenadeKind kind) => _pins[(int)kind] ??= Names.TryGetValue(kind, out string? name) ? Read(name, "pim", near: true) : Build(kind, near: true, pin: true);

    private static ArrayMesh Read(string name, string part, bool near)
    {
        var scene = GD.Load<PackedScene>($"{Folder}{name}.glb").Instantiate<Node3D>();
        var mesh = (ArrayMesh)((MeshInstance3D)scene.FindChild(part, true, false)).Mesh;
        scene.Free();
        if (!_looks.TryGetValue(name, out StandardMaterial3D? look)) _looks[name] = look = near ? GunModel.Near(name, GunModel.Build(name)) : GunModel.Build(name);
        mesh.SurfaceSetMaterial(0, look);
        return mesh;
    }

    /// <summary>Eldekinin pimi ayrı ağdır: pin yalnız onu verir.</summary>
    private static ArrayMesh Build(GrenadeKind kind, bool near, bool pin = false)
    {
        var parts = new Dictionary<string, SurfaceTool>();
        SurfaceTool In(string look)
        {
            if (parts.TryGetValue(look, out SurfaceTool? tool)) return tool;
            (parts[look] = tool = new SurfaceTool()).Begin(Mesh.PrimitiveType.Triangles);
            return tool;
        }
        switch (kind)
        {
            case GrenadeKind.Flash:
                Lathe(In("koyu"), [(0f, -0.050f), (0.019f, -0.050f), (0.0205f, -0.0485f), (0.0205f, -0.041f), (0.0175f, -0.040f), (0.0175f, 0.034f), (0.0205f, 0.035f), (0.0205f, 0.0425f), (0.019f, 0.044f), (0.012f, 0.045f), (0.0115f, 0.049f)]);
                // Gövdedeki delik sıraları
                for (int row = 0; row < 3; row++)
                for (int i = 0; i < 6; i++)
                {
                    var turn = new Basis(Vector3.Up, Mathf.Tau * (i + row * 0.5f) / 6f);
                    Disc(In("siyah"), new Transform3D(turn * new Basis(Vector3.Right, Mathf.Pi * 0.5f), turn * new Vector3(0f, -0.026f + row * 0.023f, 0.0178f)), 0.0055f);
                }
                Lathe(In("beyaz"), [(0.0178f, 0.0285f), (0.0180f, 0.0286f), (0.0180f, 0.0325f), (0.0178f, 0.0326f)]);
                Fuze(In("celik"), In("koyu"), In("pim"), 0.048f, 0.076f, 0.021f);
                break;
            case GrenadeKind.Smoke:
                Lathe(In("zeytin"), [(0f, -0.060f), (0.027f, -0.060f), (0.029f, -0.0585f), (0.029f, -0.056f), (0.028f, -0.055f), (0.028f, 0.045f), (0.029f, 0.046f), (0.029f, 0.049f), (0.027f, 0.0505f), (0.013f, 0.052f), (0.012f, 0.056f)]);
                Lathe(In("beyaz"), [(0.0281f, -0.010f), (0.0284f, -0.0098f), (0.0284f, 0.0095f), (0.0281f, 0.0097f)]);
                for (int i = 0; i < 4; i++)
                    Disc(In("siyah"), new Transform3D(Basis.Identity, new Basis(Vector3.Up, Mathf.Tau * (i + 0.5f) / 4f) * new Vector3(0f, 0.0518f, 0.019f)), 0.0032f);
                Fuze(In("celik"), In("zeytin"), In("pim"), 0.055f, 0.083f, 0.030f);
                break;
        }
        var mesh = new ArrayMesh();
        foreach ((string look, SurfaceTool tool) in parts.Where(part => !near || part.Key == "pim" == pin))
        {
            tool.Commit(mesh);
            mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, Look(look, near));
        }
        return mesh;
    }

    /// <summary>Tapa, gövde boyunca inen maşa, pim ve halka. from: gövdenin üstü, top: tapanın tepesi, wide: maşanın gövdeden uzaklığı.</summary>
    private static void Fuze(SurfaceTool steel, SurfaceTool paint, SurfaceTool pin, float from, float top, float wide)
    {
        float tall = top - from;
        Lathe(steel, [(0.0115f, from), (0.0118f, from + 0.002f), (0.0095f, from + 0.003f), (0.0095f, from + tall * 0.55f), (0.0082f, from + tall * 0.6f), (0.0082f, top - 0.002f), (0.0070f, top), (0f, top + 0.0004f)]);
        // Maşa: tepeden çıkar, kıvrılıp gövdeye paralel iner.
        Vector3[] bend = [new(-0.009f, top + 0.0012f, 0f), new(0.012f, top + 0.0016f, 0f), new(0.019f, top - 0.002f, 0f), new(wide + 0.0045f, from - 0.004f, 0f), new(wide + 0.0055f, from - 0.030f, 0f), new(wide + 0.0035f, from - 0.052f, 0f)];
        for (int i = 0; i + 1 < bend.Length; i++) Strap(paint, bend[i], bend[i + 1], i == 0 ? 0.0135f : 0.0115f, 0.0014f);
        // Pim ve halkası
        Strap(pin, new Vector3(0f, from + tall * 0.72f, -0.0125f), new Vector3(0f, from + tall * 0.72f, 0.0125f), 0.0018f, 0.0018f);
        Ring(pin, new Transform3D(new Basis(Vector3.Up, 0.35f) * new Basis(Vector3.Right, 0.2f), new Vector3(0.002f, from + tall * 0.72f - 0.0125f, 0.0145f)), 0.0125f, 0.0009f);
    }

    // ---------------------------------------------------------------- Parçalar

    /// <summary>Kesiti (yarıçap, yükseklik) Y ekseninde döndürür. Noktalar alttan üste gider.</summary>
    private static void Lathe(SurfaceTool on, (float Radius, float Height)[] cut)
    {
        for (int i = 0; i + 1 < cut.Length; i++)
        {
            (float r0, float y0) = cut[i];
            (float r1, float y1) = cut[i + 1];
            // Yakın açılı komşularla yumuşar, keskin köşede kırılır.
            Vector2 flat = Out(i), low = Soft(flat, i - 1), high = Soft(flat, i + 1);
            for (int s = 0; s < Sides; s++)
            {
                float a = Mathf.Tau * s / Sides, b = Mathf.Tau * (s + 1) / Sides;
                Quad(on, (At(r0, y0, a), Turned(low, a)), (At(r1, y1, a), Turned(high, a)), (At(r1, y1, b), Turned(high, b)), (At(r0, y0, b), Turned(low, b)));
            }
        }

        Vector2 Out(int i)
        {
            var along = new Vector2(cut[i + 1].Radius - cut[i].Radius, cut[i + 1].Height - cut[i].Height);
            return along.LengthSquared() < 1e-12f ? Vector2.Right : new Vector2(along.Y, -along.X).Normalized();
        }
        Vector2 Soft(Vector2 mine, int other)
        {
            if (other < 0 || other + 1 >= cut.Length) return mine;
            Vector2 theirs = Out(other);
            return mine.Dot(theirs) > 0.6f ? (mine + theirs).Normalized() : mine;
        }
        static Vector3 At(float r, float y, float a) => new(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
        static Vector3 Turned(Vector2 n, float a) => new(Mathf.Cos(a) * n.X, n.Y, Mathf.Sin(a) * n.X);
    }

    private static void Disc(SurfaceTool on, Transform3D place, float radius)
    {
        Vector3 up = place.Basis.Y.Normalized();
        for (int i = 0; i < 12; i++)
        {
            float a = Mathf.Tau * i / 12f, b = Mathf.Tau * (i + 1) / 12f;
            Triangle(on, (place.Origin, up), (place * new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius), up), (place * new Vector3(Mathf.Cos(b) * radius, 0f, Mathf.Sin(b) * radius), up));
        }
    }

    /// <summary>İki nokta arasında yassı çubuk.</summary>
    private static void Strap(SurfaceTool on, Vector3 from, Vector3 to, float width, float thick)
    {
        Vector3 along = to - from, side = Mathf.Abs(along.Normalized().Z) > 0.9f ? Vector3.Right : Vector3.Back;
        var frame = new Basis(along.Cross(side).Normalized(), along.Normalized(), side);
        Box(on, new Transform3D(frame, (from + to) * 0.5f), new Vector3(thick, along.Length() + thick, width));
    }

    private static void Box(SurfaceTool on, Transform3D place, Vector3 size)
    {
        foreach (Vector3 n in new[] { Vector3.Right, Vector3.Left, Vector3.Up, Vector3.Down, Vector3.Back, Vector3.Forward })
        {
            Vector3 u = Mathf.Abs(n.Y) > 0.5f ? Vector3.Right : Vector3.Up, v = n.Cross(u), normal = (place.Basis * n).Normalized();
            (Vector3, Vector3) P(float a, float b) => (place * ((n + u * a + v * b) * 0.5f * size), normal);
            Quad(on, P(-1f, -1f), P(1f, -1f), P(1f, 1f), P(-1f, 1f));
        }
    }

    private static void Ring(SurfaceTool on, Transform3D place, float radius, float thick)
    {
        const int around = 20, tube = 6;
        (Vector3, Vector3) P(int i, int j)
        {
            float a = Mathf.Tau * i / around, b = Mathf.Tau * j / tube;
            Vector3 way = new(Mathf.Cos(a), Mathf.Sin(a), 0f), n = way * Mathf.Cos(b) + Vector3.Back * Mathf.Sin(b);
            return (place * (way * radius + n * thick), place.Basis * n);
        }
        for (int i = 0; i < around; i++)
        for (int j = 0; j < tube; j++)
            Quad(on, P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1));
    }

    private static void Quad(SurfaceTool on, (Vector3, Vector3) a, (Vector3, Vector3) b, (Vector3, Vector3) c, (Vector3, Vector3) d)
    {
        Triangle(on, a, b, c);
        Triangle(on, a, c, d);
    }

    /// <summary>Köşelerin sırasını normale göre düzeltir: her parça dışından görünür.</summary>
    private static void Triangle(SurfaceTool on, (Vector3 P, Vector3 N) a, (Vector3 P, Vector3 N) b, (Vector3 P, Vector3 N) c)
    {
        Vector3 face = (b.P - a.P).Cross(c.P - a.P);
        if (face.LengthSquared() < 1e-18f) return;
        if (face.Dot(a.N + b.N + c.N) > 0f) (b, c) = (c, b); // Godot'da ön yüz saat yönündedir.
        foreach ((Vector3 p, Vector3 n) in new[] { a, b, c })
        {
            on.SetNormal(n);
            on.AddVertex(p);
        }
    }

    // ---------------------------------------------------------------- Malzemeler

    private static StandardMaterial3D Look(string name, bool near)
    {
        string key = near ? name + "_el" : name;
        if (_looks.TryGetValue(key, out StandardMaterial3D? made)) return made;
        (string color, float metal, float rough) = name switch
        {
            "zeytin" => ("4a4f33", 0.15f, 0.62f),
            "celik" or "pim" => ("8d8f8c", 0.9f, 0.38f),
            "koyu" => ("33363a", 0.55f, 0.5f),
            "siyah" => ("0c0c0d", 0f, 0.95f),
            _ => ("c9c8c0", 0f, 0.6f),
        };
        var look = new StandardMaterial3D { AlbedoColor = new Color(color), Metallic = metal, Roughness = rough };
        return _looks[key] = near ? GunModel.Near(key, look) : look;
    }
}
