using System;
using System.Collections.Generic;
using Godot;

namespace Estergon;

/// <summary>
/// TOLGA ile YAMAN'ın görüntüleri: rakibin durağan görüntüsü 16, gürültü halkası 16, dalga 4, bakış dilimi 4, çıngırak ve hoparlör 8'er, toz 2.
/// Hepsi maç kurulurken açılır. Görüntü ve halka yalnız Match.SeenShown ile gelir: bu ekrana yollanmayan hiçbir yer çizilmez. Durduğu yerde
/// kalır, askeri izlemez, süresi dolunca söner.
/// </summary>
public partial class SkillEffects
{
    private const int SmallCount = 8, WaveCount = 4, DustCount = 2;
    private const float WaveTime = 1.4f, SectorTime = 0.65f, ThrowTime = 0.35f;
    private static readonly Color Orange = new("ff8a1f"), Dawn = new("ffb13d"), Noise = new("7fe3ff");

    private struct Sight { public MeshInstance3D Node; public BaseMaterial3D Look; public float Left, Time; public double Until; }
    private struct Sweep { public MeshInstance3D Node; public StandardMaterial3D Look; public float Age, Reach; }

    private readonly Sight[] _images = new Sight[Match.MostSeen], _noises = new Sight[Match.MostSeen];
    private readonly Sweep[] _waves = new Sweep[WaveCount], _sectors = new Sweep[WaveCount];
    private readonly Prop[] _bells = new Prop[SmallCount], _speakers = new Prop[SmallCount];
    private readonly CpuParticles3D[] _dust = new CpuParticles3D[DustCount];
    private readonly List<(Soldier From, SkillKind Kind, float In)> _due = []; // Hazırlıktan sonra gelecek dalgalar ve davul
    private int _image, _noise, _wave, _sector, _dusty;
    private float _ear;

    /// <summary>Test ölçümü: görünen görüntü, gürültü halkası, çıngırak ve hoparlör sayısı.</summary>
    public int Images => Count(_images);
    public int Noises => Count(_noises);
    public int Bells => Array.FindAll(_bells, p => p.Of is not null).Length;
    public int Speakers => Array.FindAll(_speakers, p => p.Of is not null).Length;

    private static int Count(Sight[] pool) => Array.FindAll(pool, s => s.Left > 0f).Length;

    private void BuildMarks()
    {
        Mesh figure = Figure();
        var hoop = new QuadMesh { Size = Vector2.One * 2f };
        ImageTexture circle = Circle();
        for (int i = 0; i < Match.MostSeen; i++)
        {
            // Üst üste gelen kol ve gövde bir kez boyansın diye her nokta işaretlenir (stencil); duvarın ardında da görünür.
            StandardMaterial3D body = Through(5);
            (body.StencilMode, body.StencilFlags, body.StencilCompare, body.StencilReference) =
                (BaseMaterial3D.StencilModeEnum.Custom, (int)(BaseMaterial3D.StencilFlagsEnum.Read | BaseMaterial3D.StencilFlagsEnum.Write), BaseMaterial3D.StencilCompareEnum.NotEqual, 1);
            AddChild((_images[i] = new Sight { Look = body, Node = Hidden(figure, body) }).Node);
            StandardMaterial3D ring = Through(6);
            (ring.AlbedoTexture, ring.BillboardMode, ring.BillboardKeepScale) = (circle, BaseMaterial3D.BillboardModeEnum.Enabled, true);
            AddChild((_noises[i] = new Sight { Look = ring, Node = Hidden(hoop, ring) }).Node);
            _images[i].Node.IgnoreOcclusionCulling = _noises[i].Node.IgnoreOcclusionCulling = true;
        }
        Mesh band = Band(), slice = Slice();
        for (int i = 0; i < WaveCount; i++)
        {
            StandardMaterial3D wave = Flat(), sector = Flat();
            wave.VertexColorUseAsAlbedo = sector.VertexColorUseAsAlbedo = true;
            AddChild((_waves[i] = new Sweep { Look = wave, Node = Hidden(band, wave) }).Node);
            AddChild((_sectors[i] = new Sweep { Look = sector, Node = Hidden(slice, sector) }).Node);
        }
        Mesh bell = BellMesh(), speaker = SpeakerMesh();
        for (int i = 0; i < SmallCount; i++)
        {
            foreach ((Prop[] pool, Mesh mesh) in new[] { (_bells, bell), (_speakers, speaker) })
            {
                var node = new MeshInstance3D { Mesh = mesh, Visible = false };
                AddChild(node);
                pool[i] = new Prop { Node = node };
            }
        }
        var fade = new Gradient();
        fade.SetColor(0, new Color(0.86f, 0.78f, 0.64f, 0.9f));
        fade.SetColor(1, new Color(0.86f, 0.78f, 0.64f, 0f));
        var grow = new Curve { MaxValue = 3f };
        grow.AddPoint(new Vector2(0f, 0.6f));
        grow.AddPoint(new Vector2(1f, 2.2f));
        var puff = new QuadMesh
        {
            Size = Vector2.One * 1.1f,
            Material = new StandardMaterial3D
            {
                AlbedoTexture = Surfaces.Puff, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, VertexColorUseAsAlbedo = true,
            },
        };
        for (int i = 0; i < DustCount; i++)
            AddChild(_dust[i] = new CpuParticles3D
            {
                Amount = 72, Lifetime = 0.9f, OneShot = true, Explosiveness = 1f, Emitting = false, LocalCoords = false, Mesh = puff, Direction = Vector3.Forward, Spread = 180f, Flatness = 1f,
                InitialVelocityMin = 11f, InitialVelocityMax = 19f, DampingMin = 6f, DampingMax = 12f, Gravity = new Vector3(0f, 0.5f, 0f), ColorRamp = fade, ScaleAmountCurve = grow,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        _match.SeenShown += ShowSeen;
    }

    private static StandardMaterial3D Through(int priority)
    {
        StandardMaterial3D look = Flat();
        (look.NoDepthTest, look.RenderPriority) = (true, priority);
        return look;
    }

    // ---------------------------------------------------------------- Görülenler

    private void ShowSeen(SkillKind kind, Vector3[] places, float[] yaws, float time)
    {
        bool noise = kind == SkillKind.Kulak;
        if (noise && _match.LocalSoldier?.Skill.Active(SkillSlot.Two) != true) return; // Yoldayken ateş etti: dinleme bitti.
        for (int i = 0; i < places.Length; i++)
        {
            ref Sight sight = ref noise ? ref _noises[_noise = (_noise + 1) % Match.MostSeen] : ref _images[_image = (_image + 1) % Match.MostSeen]; // Yenisi en eskisinin yerine
            sight.Left = sight.Time = time;
            sight.Until = _match.RateTime + time;
            sight.Look.AlbedoColor = noise ? Noise : Orange;
            sight.Node.Transform = new Transform3D(new Basis(Vector3.Up, yaws[i]), places[i]);
            sight.Node.Visible = true;
        }
    }

    /// <summary>Ömür maç saatinden sayılır: takılan bir kare, içinde beliren işaretin süresini yemez.</summary>
    private void StepSights()
    {
        double now = _match.RateTime;
        bool listening = _match.LocalSoldier is { } me && me.Skill.Active(SkillSlot.Two);
        for (int i = 0; i < Match.MostSeen; i++)
        {
            ref Sight image = ref _images[i];
            if (image.Left > 0f)
            {
                image.Left = (float)(image.Until - now);
                image.Node.Visible = image.Left > 0f;
                image.Look.AlbedoColor = Orange with { A = 0.72f * Mathf.Clamp(image.Left / 0.4f, 0f, 1f) };
            }
            ref Sight noise = ref _noises[i];
            if (noise.Left <= 0f) continue;
            noise.Left = listening ? (float)(noise.Until - now) : 0f;
            noise.Node.Visible = noise.Left > 0f;
            float t = 1f - Mathf.Clamp(noise.Left / noise.Time, 0f, 1f);
            noise.Node.Scale = Vector3.One * Mathf.Lerp(0.3f, 1.1f, 1f - (1f - t) * (1f - t));
            noise.Look.AlbedoColor = Noise with { A = 1f - t * t };
        }
    }

    // ---------------------------------------------------------------- Yapanın çevresinde

    /// <summary>Başlangıç gösterileri: bakış dilimi, hazırlık halkası, ardından gelecek dalgalar.</summary>
    private void AnnounceMarks(SkillEvent e, Color color)
    {
        Vector3 at = e.Soldier.GlobalPosition;
        switch (e.Skill.Kind)
        {
            case SkillKind.DortGoz when e.Age < 0.5f:
                Begin(_sectors, ref _sector, at + Vector3.Up * 0.35f, e.Soldier.IsLocal ? e.Soldier.Skill.Aim.X : e.Soldier.Cmd.Yaw, SkillTable.DortGoz.Reach, color);
                Ring(at, 0.4f, 2f, 0.5f, color, 0.9f);
                break;
            case SkillKind.TanVakti:
                // Süren T'ye sonradan girenin yaşı dalgaların başından sayılır; yeni başlayanınki sıfırdır ve önünde hazırlık vardır.
                float ahead = e.Age > 0f ? -e.Age : SkillTable.Windup;
                for (int i = 0; i < SkillTable.TanVakti.Waves; i++) if (ahead + i * SkillTable.TanVakti.Every is >= 0f and var wait) _due.Add((e.Soldier, e.Skill.Kind, wait));
                if (e.Age <= 0f) Ring(at, 6f, 0.6f, SkillTable.Windup, color);
                break;
            case SkillKind.Gumburtu when e.Age < SkillTable.Windup:
                _due.Add((e.Soldier, e.Skill.Kind, SkillTable.Windup - e.Age));
                Ring(at, SkillTable.Gumburtu.Reach, 0.6f, SkillTable.Windup, color); // Ulaşacağı yer hazırlıkta görünür.
                break;
        }
    }

    private static void Begin(Sweep[] pool, ref int next, Vector3 at, float yaw, float reach, Color color)
    {
        ref Sweep sweep = ref pool[next = (next + 1) % pool.Length];
        (sweep.Age, sweep.Reach) = (0f, reach);
        sweep.Look.AlbedoColor = color;
        sweep.Node.Transform = new Transform3D(new Basis(Vector3.Up, yaw) * Basis.FromScale(new Vector3(0.5f, 1f, 0.5f)), at);
        sweep.Node.Visible = true;
    }

    private void Arrive(Soldier from, SkillKind kind)
    {
        bool ours = _match.LocalSoldier is not { } me || !_match.Hostile(me, from);
        Color color = Sided(ours);
        Vector3 at = from.GlobalPosition;
        if (kind == SkillKind.TanVakti)
        {
            Begin(_waves, ref _wave, at + Vector3.Up * 0.05f, 0f, SkillTable.TanVakti.Reach, ours ? Dawn : Dawn.Lerp(color, 0.7f));
            return;
        }
        Ring(at, 0.5f, SkillTable.Gumburtu.Reach, 0.45f, color, 0.95f);
        Ring(at, 0.3f, SkillTable.Gumburtu.Reach * 0.6f, 0.6f, Dawn, 0.7f);
        CpuParticles3D dust = _dust[_dusty = (_dusty + 1) % DustCount];
        dust.GlobalPosition = at + Vector3.Up * 0.3f;
        dust.Restart();
    }

    private void StepMarks(float dt)
    {
        StepSights();
        for (int i = _due.Count - 1; i >= 0; i--)
        {
            (Soldier from, SkillKind kind, float left) = _due[i];
            _due[i] = (from, kind, left - dt);
            if (left - dt > 0f && from.Alive) continue;
            _due.RemoveAt(i);
            if (from.Alive && !_match.Over) Arrive(from, kind); // Ölenin kalan dalgaları gelmez.
        }
        Spread(_waves, WaveTime, 0.5f, dt);
        Spread(_sectors, SectorTime, 0.55f, dt);
        if ((_ear -= dt) <= 0f) // Dinleyenin ayağında küçük halkalar
        {
            _ear = 0.5f;
            foreach (Soldier s in _match.Soldiers)
                if (s is { IsLocal: false, Alive: true } && s.Skill.Kit.Who == CharacterKind.Yaman && s.Skill.Active(SkillSlot.Two)) Ring(s.GlobalPosition, 2.4f, 0.5f, 0.5f, Sided(_match.LocalSoldier is not { } me || !_match.Hostile(me, s)), 0.8f);
        }
        foreach (Prop prop in _bells) Swing(prop, dt);
        foreach (Prop prop in _speakers) Swing(prop, dt);
    }

    private static void Spread(Sweep[] pool, float time, float strong, float dt)
    {
        foreach (ref Sweep sweep in pool.AsSpan())
        {
            if (!sweep.Node.Visible) continue;
            sweep.Age += dt;
            float t = Mathf.Clamp(sweep.Age / time, 0f, 1f), far = Mathf.Lerp(0.5f, sweep.Reach, t); // Düz hızla: yanından geçişi görülür.
            sweep.Node.Visible = t < 1f;
            sweep.Node.Scale = new Vector3(far, 1f, far);
            sweep.Look.AlbedoColor = sweep.Look.AlbedoColor with { A = strong * (1f - t * t) };
        }
    }

    // ---------------------------------------------------------------- Çıngırak ve hoparlör

    private void Drop(SkillObject thing)
    {
        Prop prop = Free(thing.Kind == SkillKind.Cingirak ? _bells : _speakers);
        (prop.Of, prop.Left, prop.Pulse) = (thing, 0f, 0f);
        prop.Node.Transform = new Transform3D(new Basis(Vector3.Up, thing.Yaw), thing.Place);
        prop.Node.Visible = true;
    }

    private void LiftSmall(SkillObject thing, bool broken)
    {
        foreach (Prop[] pool in new[] { _bells, _speakers })
            foreach (Prop prop in pool)
            {
                if (prop.Of != thing) continue;
                (prop.Of, prop.Left, prop.Pulse) = (null, thing.Spent ? 1.1f : broken ? 0.1f : 0.3f, thing.Spent ? 1f : 0f);
                if (broken) Ring(thing.Place, 0.2f, 1.3f, 0.3f, new Color("fff2d8"), 0.9f);
                if (!thing.Spent) continue;
                Ring(thing.Place, 0.3f, thing.Shape.Reach, 0.5f, Tone(thing), 0.9f);
                Ring(thing.Place, 0.3f, thing.Shape.Reach * 0.6f, 0.8f, Dawn, 0.8f);
            }
    }

    private void Swing(Prop prop, float dt)
    {
        if (prop.Of is { } thing)
        {
            float t = Mathf.Clamp(thing.Age / ThrowTime, 0f, 1f);
            bool thrown = t < 1f && thing.Kind == SkillKind.Yanki && thing.Owner.Alive && thing.Owner.ChestPosition.DistanceTo(thing.Place) < SkillTable.Yanki.Reach + 6f;
            prop.Node.Position = thrown ? thing.Owner.ChestPosition.Lerp(thing.Place, t) + Vector3.Up * Mathf.Sin(t * Mathf.Pi) * 0.8f : thing.Place;
            if (thing.Kind == SkillKind.Yanki) prop.Node.Scale = Vector3.One * (1f + 0.04f * Mathf.Sin(thing.Age * 40f)); // Titrer.
            if ((prop.Pulse -= dt) > 0f || thrown) return;
            prop.Pulse = thing.Kind == SkillKind.Yanki ? 0.6f : PulseEvery;
            Ring(thing.Place, 0.25f, 1f, 0.6f, Tone(thing), 0.5f);
            return;
        }
        if (prop.Left <= 0f) return;
        prop.Left -= dt;
        prop.Node.Visible = prop.Left > 0f;
        if (prop.Pulse > 0f) prop.Node.Rotation = prop.Node.Rotation with { Z = 0.35f * Mathf.Sin(prop.Left * 38f) * prop.Left }; // Çalarken sallanır.
        else prop.Node.Position += Vector3.Down * dt * 1.6f;
    }

    // ---------------------------------------------------------------- Biçimler

    /// <summary>Koşan asker: düz boyanacağı için yalnız dış çizgisi önemlidir. Yüzü -Z'ye bakar, ayağı yerdedir.</summary>
    private static ArrayMesh Figure()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        void Limb(Vector3 from, Vector3 to, float thick)
        {
            Vector3 way = to - from;
            Basis turn = Basis.LookingAt(way, Mathf.Abs(way.Normalized().Y) > 0.99f ? Vector3.Right : Vector3.Up) * new Basis(Vector3.Right, Mathf.Pi * 0.5f);
            tool.AppendFrom(new CapsuleMesh { Radius = thick, Height = way.Length() + thick * 2f, RadialSegments = 10, Rings = 3 }, 0, new Transform3D(turn, (from + to) * 0.5f));
        }
        void Pair(Vector3 a, Vector3 b, float thick, Vector3 c, float thin)
        {
            Limb(a, b, thick);
            Limb(b, c, thin);
        }
        tool.AppendFrom(new SphereMesh { Radius = 0.135f, Height = 0.29f, RadialSegments = 14, Rings = 8 }, 0, new Transform3D(Basis.Identity, new Vector3(0f, 1.65f, -0.12f)));
        Limb(new Vector3(0f, 1.02f, 0.02f), new Vector3(0f, 1.32f, -0.05f), 0.17f);
        Limb(new Vector3(-0.13f, 1.40f, -0.06f), new Vector3(0.13f, 1.40f, -0.06f), 0.105f);
        Pair(new Vector3(-0.1f, 0.94f, 0f), new Vector3(-0.11f, 0.54f, -0.24f), 0.09f, new Vector3(-0.11f, 0.10f, -0.10f), 0.062f);
        Pair(new Vector3(0.1f, 0.94f, 0f), new Vector3(0.11f, 0.52f, 0.10f), 0.09f, new Vector3(0.11f, 0.30f, 0.48f), 0.062f);
        Limb(new Vector3(-0.11f, 0.05f, -0.10f), new Vector3(-0.11f, 0.05f, -0.24f), 0.05f);
        Pair(new Vector3(0.23f, 1.38f, -0.05f), new Vector3(0.30f, 1.14f, -0.12f), 0.06f, new Vector3(0.10f, 1.16f, -0.36f), 0.048f);
        Pair(new Vector3(-0.23f, 1.38f, -0.05f), new Vector3(-0.24f, 1.16f, -0.24f), 0.06f, new Vector3(-0.02f, 1.20f, -0.52f), 0.048f);
        tool.AppendFrom(new BoxMesh { Size = new Vector3(0.05f, 0.09f, 0.78f) }, 0, new Transform3D(new Basis(Vector3.Up, 0.25f), new Vector3(0.02f, 1.22f, -0.46f)));
        ArrayMesh one = tool.Commit();
        var big = new SurfaceTool();
        big.Begin(Mesh.PrimitiveType.Triangles);
        big.AppendFrom(one, 0, new Transform3D(Basis.FromScale(Vector3.One * Soldier.Scale), Vector3.Zero));
        return big.Commit();
    }

    /// <summary>Yumuşak kenarlı halka resmi.</summary>
    private static ImageTexture Circle()
    {
        const int side = 128;
        var image = Image.CreateEmpty(side, side, false, Image.Format.Rgba8);
        for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                float far = new Vector2(x + 0.5f - side * 0.5f, y + 0.5f - side * 0.5f).Length() / (side * 0.5f);
                float edge = 1f - Mathf.Clamp(Mathf.Abs(far - 0.84f) / 0.12f, 0f, 1f), core = 1f - Mathf.Clamp((far - 0.10f) / 0.08f, 0f, 1f);
                image.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp(Mathf.Max(edge * 1.5f, core), 0f, 1f)));
            }
        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>Işık dalgası: yarıçapı 1 m, dibi parlak, yukarı doğru sönen dik kuşak.</summary>
    private static ArrayMesh Band()
    {
        const int parts = 72;
        const float tall = 2.6f;
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        void At(int k, float y)
        {
            tool.SetColor(new Color(1f, 1f, 1f, y > 0f ? 0f : 1f));
            tool.AddVertex(new Vector3(Mathf.Cos(k * Mathf.Tau / parts), y, Mathf.Sin(k * Mathf.Tau / parts)));
        }
        for (int i = 0; i < parts; i++)
        {
            At(i, 0f); At(i, tall); At(i + 1, tall);
            At(i, 0f); At(i + 1, tall); At(i + 1, 0f);
        }
        return tool.Commit();
    }

    /// <summary>DÖRT GÖZ'ün baktığı dilim: -Z yönünde, yarıçapı 1 m, ucuna doğru koyulaşır.</summary>
    private static ArrayMesh Slice()
    {
        const int parts = 20;
        float half = Mathf.DegToRad(SkillTable.DortGoz.Angle * 0.5f);
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        void At(int k, float far)
        {
            float turn = Mathf.Lerp(-half, half, k / (float)parts);
            tool.SetColor(new Color(1f, 1f, 1f, 0.4f + 0.6f * far * far));
            tool.AddVertex(new Vector3(Mathf.Sin(turn), 0f, -Mathf.Cos(turn)) * far);
        }
        foreach ((float low, float high) in new[] { (0f, 0.6f), (0.6f, 1f) })
            for (int i = 0; i < parts; i++)
            {
                At(i, low); At(i, high); At(i + 1, high);
                At(i, low); At(i + 1, high); At(i + 1, low);
            }
        return tool.Commit();
    }

    private static void Part(ArrayMesh mesh, StandardMaterial3D look, params (Mesh Shape, Transform3D At)[] shapes)
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        foreach ((Mesh shape, Transform3D at) in shapes) tool.AppendFrom(shape, 0, at);
        tool.SetMaterial(look);
        tool.Commit(mesh);
    }

    private static CylinderMesh Tube(float low, float high, float tall, int sides = 20) => new() { BottomRadius = low, TopRadius = high, Height = tall, RadialSegments = sides, Rings = 0 };
    private static Transform3D Set(float x, float y, float z, float turnX = 0f, float turnZ = 0f) => new(Basis.FromEuler(new Vector3(turnX, 0f, turnZ)), new Vector3(x, y, z));

    /// <summary>Çıngırak: çelik kemere asılı pirinç çan; boyu 0,5 m.</summary>
    private static ArrayMesh BellMesh()
    {
        var mesh = new ArrayMesh();
        Part(mesh, new StandardMaterial3D { AlbedoColor = new Color("5b6b78"), Metallic = 0.6f, Roughness = 0.35f },
            (Tube(0.17f, 0.16f, 0.025f), Set(0f, 0.013f, 0f)), (Tube(0.012f, 0.012f, 0.46f, 10), Set(-0.14f, 0.25f, 0f)), (Tube(0.012f, 0.012f, 0.46f, 10), Set(0.14f, 0.25f, 0f)), (Tube(0.012f, 0.012f, 0.30f, 10), Set(0f, 0.48f, 0f, 0f, Mathf.Pi / 2f)));
        Part(mesh, new StandardMaterial3D { AlbedoColor = new Color("f0bd4c"), Metallic = 0.55f, Roughness = 0.25f, EmissionEnabled = true, Emission = new Color("a8701c"), EmissionEnergyMultiplier = 0.35f },
            (Tube(0.115f, 0.095f, 0.05f), Set(0f, 0.20f, 0f)), (Tube(0.095f, 0.065f, 0.13f), Set(0f, 0.29f, 0f)), (new SphereMesh { Radius = 0.065f, Height = 0.09f, RadialSegments = 16, Rings = 6 }, Set(0f, 0.355f, 0f)),
            (new SphereMesh { Radius = 0.03f, Height = 0.06f, RadialSegments = 12, Rings = 6 }, Set(0f, 0.155f, 0f)), (new TorusMesh { InnerRadius = 0.018f, OuterRadius = 0.03f, Rings = 14, RingSegments = 8 }, Set(0f, 0.43f, 0f, Mathf.Pi / 2f)));
        return mesh;
    }

    /// <summary>YANKI'nin hoparlörü: üç ayak üstünde iki yanı açık küçük kutu; boyu 0,45 m.</summary>
    private static ArrayMesh SpeakerMesh()
    {
        var mesh = new ArrayMesh();
        const float side = Mathf.Pi / 2f;
        Part(mesh, new StandardMaterial3D { AlbedoColor = new Color("2c3a47"), Metallic = 0.3f, Roughness = 0.45f },
            (new BoxMesh { Size = new Vector3(0.26f, 0.32f, 0.20f) }, Set(0f, 0.26f, 0f)), (Tube(0.014f, 0.014f, 0.14f, 8), Set(-0.11f, 0.06f, 0.06f, 0.25f, -0.25f)), (Tube(0.014f, 0.014f, 0.14f, 8), Set(0.11f, 0.06f, 0.06f, 0.25f, 0.25f)), (Tube(0.014f, 0.014f, 0.14f, 8), Set(0f, 0.06f, -0.08f, -0.3f)));
        Part(mesh, new StandardMaterial3D { AlbedoColor = new Color("cfd8df"), Metallic = 0.7f, Roughness = 0.25f },
            (new TorusMesh { InnerRadius = 0.078f, OuterRadius = 0.098f, Rings = 22, RingSegments = 8 }, Set(0f, 0.22f, 0.10f, side)), (new TorusMesh { InnerRadius = 0.078f, OuterRadius = 0.098f, Rings = 22, RingSegments = 8 }, Set(0f, 0.22f, -0.10f, side)),
            (new TorusMesh { InnerRadius = 0.05f, OuterRadius = 0.068f, Rings = 18, RingSegments = 8 }, Set(0f, 0.43f, 0f, side)));
        Part(mesh, new StandardMaterial3D { AlbedoColor = new Color("ff9a3c"), Roughness = 0.5f, EmissionEnabled = true, Emission = new Color("ff7a1e"), EmissionEnergyMultiplier = 0.8f },
            (Tube(0.035f, 0.075f, 0.03f), Set(0f, 0.22f, 0.105f, side)), (Tube(0.075f, 0.035f, 0.03f), Set(0f, 0.22f, -0.105f, side)), (new SphereMesh { Radius = 0.022f, Height = 0.044f, RadialSegments = 12, Rings = 6 }, Set(0.08f, 0.36f, 0.10f)));
        return mesh;
    }
}
