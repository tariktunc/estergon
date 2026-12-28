using System.Collections.Generic;
using Godot;

namespace Estergon;

/// <summary>
/// Yeteneklerin bedendeki görüntüsü. Hepsi maç kurulurken açılan havuzlardır; ışık ve saydam kubbe yoktur. Süren etki her karede askerin
/// durumundan okunur, bu yüzden sonradan giren konuk da görür.
/// </summary>
public partial class SkillEffects : Node3D
{
    private const int FlameCount = 16;

    private Match _match = null!;
    private readonly Dictionary<Soldier, MeshInstance3D> _embers = [];
    private readonly (CpuParticles3D Node, Soldier? On, Look Look)[] _flames = new (CpuParticles3D, Soldier?, Look)[FlameCount];
    private readonly Dictionary<Soldier, float> _warming = []; // T'sine hazırlananlar
    private Gradient _fire = null!, _care = null!, _swift = null!;
    private StandardMaterial3D _calm = null!, _hot = null!, _blaze = null!;

    private enum Look { None, Mend, Heat, Blaze, Care, Swift }

    public void Setup(Match match) => _match = match;

    /// <summary>Test ölçümü: şu an tüten asker sayısı.</summary>
    public int Burning
    {
        get
        {
            int count = 0;
            foreach (var flame in _flames) if (flame.On is not null) count++;
            return count;
        }
    }

    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        ProcessPriority = 1; // Askerlerin o karedeki duruşundan sonra.
        static StandardMaterial3D Glow(Color color, float energy) => new()
        {
            AlbedoColor = color, EmissionEnabled = true, Emission = color, EmissionEnergyMultiplier = energy, Roughness = 0.6f,
        };
        _calm = Glow(new Color("7a3413"), 0.5f);
        _hot = Glow(new Color("ff8a2b"), 2.2f);
        _blaze = Glow(new Color("ffd07a"), 4f);

        var soft = new Gradient();
        soft.SetColor(0, Colors.White);
        soft.SetColor(1, new Color(1f, 1f, 1f, 0f));
        var fade = new Gradient();
        fade.SetColor(0, new Color(1f, 0.86f, 0.5f, 0.9f));
        fade.SetColor(1, new Color(0.9f, 0.2f, 0.03f, 0f));
        _fire = fade;
        (_care, _swift) = (new Gradient(), new Gradient());
        _care.SetColor(0, new Color(0.22f, 0.95f, 0.35f, 1f));
        _care.SetColor(1, new Color(0.15f, 0.8f, 0.3f, 0f));
        _swift.SetColor(0, new Color(1f, 0.92f, 0.7f, 0.6f));
        _swift.SetColor(1, new Color(1f, 0.7f, 0.3f, 0f));
        var shrink = new Curve();
        shrink.AddPoint(new Vector2(0f, 1f));
        shrink.AddPoint(new Vector2(1f, 0.15f));
        var quad = new QuadMesh
        {
            Size = new Vector2(0.11f, 0.2f),
            Material = new StandardMaterial3D
            {
                AlbedoTexture = new GradientTexture2D { Gradient = soft, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(0.5f, 0f), Width = 32, Height = 32 },
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, VertexColorUseAsAlbedo = true,
            },
        };
        for (int i = 0; i < FlameCount; i++)
        {
            _flames[i].Node = new CpuParticles3D
            {
                Amount = 30, Lifetime = 0.45f, Emitting = false, LocalCoords = false, Mesh = quad, Direction = Vector3.Up, ColorRamp = fade, ScaleAmountCurve = shrink,
                EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(_flames[i].Node);
        }

        BuildThings();

        // Ocak, ALPAGUT'un göğsünde hep yanar; karakter doğuşta değiştiği için her askerin birer tanesi hazırdır.
        var ember = new SphereMesh { Radius = 0.036f * Soldier.Scale, Height = 0.040f * Soldier.Scale, RadialSegments = 12, Rings = 6 };
        foreach (Soldier soldier in _match.Soldiers)
        {
            if (soldier.IsLocal) continue; // Kendi göğsünü görmezsin.
            var mesh = new MeshInstance3D { Mesh = ember, MaterialOverride = _calm, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(mesh);
            _embers[soldier] = mesh;
        }
        BuildCutter();
        BuildTrails();
    }

    /// <summary>Yeteneğin başlangıç gösterisi. T'nin hazırlığı durum baytında olmadığı için süresi burada tutulur.</summary>
    public void Show(SkillEvent e)
    {
        Announce(e);
        if (e.Slot == SkillSlot.Power && e.Age < SkillTable.Windup) _warming[e.Soldier] = SkillTable.Windup - e.Age + 0.15f; // Durum baytı biraz sonra gelir.
    }

    private Look LookOf(Soldier soldier)
    {
        SkillState skill = soldier.Skill;
        if (!soldier.Alive) return Look.None;
        if (skill.Kit.Who == CharacterKind.Alpagut && skill.Usable)
        {
            if (skill.Active(SkillSlot.Power)) return Look.Blaze;
            if (skill.Active(SkillSlot.Two) || _warming.ContainsKey(soldier)) return Look.Heat;
            if (skill.Active(SkillSlot.One)) return Look.Mend;
        }
        return skill.Mending ? Look.Care : skill.Fast ? Look.Swift : Look.None; // Arkadaşının verdiği can ve hız herkeste görünür.
    }

    public override void _Process(double delta)
    {
        if (!_match.IsInsideTree()) return;
        StepThings((float)delta);
        foreach (Soldier soldier in _match.Soldiers)
        {
            if (_warming.TryGetValue(soldier, out float left))
            {
                if (left <= delta || !soldier.Alive) _warming.Remove(soldier);
                else _warming[soldier] = left - (float)delta;
            }
            StepCutter(soldier);
            if (!_embers.TryGetValue(soldier, out MeshInstance3D? ember)) continue;
            Look look = LookOf(soldier);
            bool own = soldier.Alive && soldier.Active && soldier.Skill.Usable && soldier.Skill.Kit.Who == CharacterKind.Alpagut;
            if (ember.Visible != own) ember.Visible = own;
            if (own)
            {
                ember.GlobalPosition = soldier.Model.ChestFront;
                Material wear = look switch { Look.Blaze => _blaze, Look.None => _calm, _ => _hot };
                if (ember.MaterialOverride != wear) ember.MaterialOverride = wear;
            }
            Burn(soldier, look);
        }
        StepTrails((float)delta);
    }

    /// <summary>Askerin üstündeki kıvılcım ya da alev: etki başlayınca boş olanı alır, bitince bırakır. Hepsi doluysa yenisi görünmez.</summary>
    private void Burn(Soldier soldier, Look look)
    {
        int mine = -1, free = -1;
        for (int i = 0; i < FlameCount; i++)
        {
            if (_flames[i].On == soldier) mine = i;
            else if (_flames[i].On is null && free < 0) free = i;
        }
        if (look == Look.None)
        {
            if (mine < 0) return;
            _flames[mine].Node.Emitting = false;
            _flames[mine].On = null;
            return;
        }
        if (mine < 0)
        {
            if (free < 0) return;
            mine = free;
            _flames[mine].On = soldier;
            _flames[mine].Look = Look.None;
        }
        CpuParticles3D node = _flames[mine].Node;
        node.GlobalPosition = look == Look.Mend ? soldier.Model.ChestFront : look == Look.Swift ? soldier.GlobalPosition + Vector3.Up * 0.25f : look == Look.Care ? soldier.GlobalPosition + Vector3.Up * 0.9f : soldier.Model.ChestFront + Vector3.Up * 0.05f;
        if (_flames[mine].Look == look) return;
        _flames[mine].Look = look;
        (float radius, float speed, float gravity, float size, float life) = look switch
        {
            Look.Mend => (0.05f, 1.6f, -6f, 0.32f, 0.35f), // Kaynak kıvılcımı düşer.
            Look.Heat => (0.16f, 0.9f, 1.5f, 0.75f, 0.42f),
            Look.Care => (0.45f, 0.7f, 0.8f, 0.7f, 0.9f),
            Look.Swift => (0.22f, 0.4f, 0.3f, 0.8f, 0.5f), // Ayağının ardında kalan iz
            _ => (0.2f, 1.1f, 2.2f, 1.25f, 0.42f), // Alev yükselir.
        };
        (node.EmissionSphereRadius, node.InitialVelocityMin, node.InitialVelocityMax, node.Spread) = (radius, speed * 0.5f, speed, look == Look.Mend ? 75f : 25f);
        (node.Gravity, node.ScaleAmountMin, node.ScaleAmountMax, node.Lifetime) = (new Vector3(0f, gravity, 0f), size * 0.6f, size, life);
        node.ColorRamp = look switch { Look.Care => _care, Look.Swift => _swift, _ => _fire };
        node.Emitting = true;
    }
}

public partial class SoldierModel
{
    /// <summary>Göğsün önü (dünyada): yetenek ışıkları ve kıvılcımları burada durur.</summary>
    public Vector3 ChestFront => GlobalTransform * Flip * (_rig.Global(_spine2).Origin + new Vector3(0f, 0.04f, 0.17f));
}
