using System;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Karakter seçimi: solda kartlar, sağda seçilen askerin iki takımın giysisiyle dönen canlı görünüşü; yetenekler açıksa hikâyesi ve üç yeteneği. Ana menüden, odadan ve maçtaki Esc menüsünden açılır.</summary>
public partial class Menu
{
    private const int CharacterColumns = 3;
    private const float CharacterCard = 172f, StageWide = 800f;

    /// <summary>back: maçtan ya da odadan açıldıysa oraya dönüş. playing: maç sürüyor, arkada oyun görünür.</summary>
    public void ShowCharacters(Action? back = null, bool playing = false)
    {
        Control root = Open(playing ? null : back is null ? "asker" : "lobi", playing ? 0.5f : 0.35f);
        if (back is null) TopBar(root, 1);
        Action leave = _back = back ?? (() => ShowMain());

        PanelContainer panel = Ui.Panel(28, new Color(0.03f, 0.04f, 0.05f, 0.97f));
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        panel.GrowHorizontal = GrowDirection.Both;
        panel.GrowVertical = GrowDirection.Both;
        if (back is null) panel.OffsetTop = panel.OffsetBottom = 37f; // Üst çubuğun altında kalan yerin ortası
        root.AddChild(panel);
        HBoxContainer whole = Ui.Row(28);
        panel.AddChild(whole);

        VBoxContainer side = Ui.Column(8);
        side.CustomMinimumSize = new Vector2(CharacterCard * CharacterColumns + CardSpace * (CharacterColumns - 1), 0f);
        whole.AddChild(side);
        side.AddChild(Ui.Text(Words.Of("KARAKTER"), 46));
        side.AddChild(Ui.Text(Words.Of(playing ? Skills.On ? SkillTable.LookLater : "Yeni görünüşün sonraki doğuşta gelir" : Skills.On ? SkillTable.Look : "Yalnız görünüştür, gücün değişmez"), 20, Palette.Muted));
        side.AddChild(Ui.Gap(2f));
        var grid = new GridContainer { Columns = CharacterColumns };
        foreach (string way in new[] { "h_separation", "v_separation" }) grid.AddThemeConstantOverride(way, CardSpace);
        side.AddChild(grid);
        side.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        Button exit = Ui.Button(Words.Of("GERİ"), 22, leave);
        exit.CustomMinimumSize = new Vector2(0f, 52f);
        side.AddChild(exit);
        whole.AddChild(new ColorRect { Color = new Color(1f, 1f, 1f, 0.08f), CustomMinimumSize = new Vector2(2f, 0f), MouseFilter = MouseFilterEnum.Ignore });

        VBoxContainer show = Ui.Column(4);
        whole.AddChild(show);
        Characters.Look worn = Characters.Of(GameSettings.Look);
        Label name = Ui.Text(worn.Name, 46, null, HorizontalAlignment.Center);
        var stage = new CharacterStage { First = worn.Kind, CustomMinimumSize = new Vector2(StageWide, Skills.On ? 340f : 560f), SizeFlagsVertical = SizeFlags.ExpandFill };
        HBoxContainer teams = Ui.Row(0);
        CharacterSheet? sheet = Skills.On ? new CharacterSheet(show, name, stage, teams) : null;
        if (sheet is null) foreach (Control part in new Control[] { name, stage, teams }) show.AddChild(part);
        sheet?.Show(worn.Kind);
        foreach (Team team in new[] { Team.Blue, Team.Red })
        {
            Label label = Ui.Text(Words.Of("{0} TAKIM", Palette.NameOf(team)), 25, Palette.Of(team), HorizontalAlignment.Center, Ui.Bold);
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            teams.AddChild(label);
        }

        Team mine = Playing()?.LocalSoldier?.Team ?? Team.Blue;
        var group = new ButtonGroup();
        foreach (Characters.Look look in Characters.All.Where(c => c.Ready))
        {
            Button card = CharacterButton(look, mine, look == worn);
            card.ButtonGroup = group;
            card.Pressed += () =>
            {
                if (GameSettings.Look == look.Kind) return;
                GameSettings.Look = look.Kind;
                GameSettings.Save();
                if (Playing() is { } match) match.AskLook();
                else _net.SendLook();
                name.Text = look.Name;
                stage.Show(look.Kind);
                sheet?.Show(look.Kind);
            };
            grid.AddChild(card);
            if (look == worn) card.GrabFocus();
        }
    }

    /// <summary>Karakterin kartı: portre ve ad. Portre dosyası (Varliklar/ekran/karakter) yoksa askerin kendisi çizilir.</summary>
    private static Button CharacterButton(Characters.Look look, Team team, bool chosen)
    {
        var card = new Button { ToggleMode = true, ButtonPressed = chosen, CustomMinimumSize = new Vector2(CharacterCard, CharacterCard + 8f), MouseDefaultCursorShape = CursorShape.PointingHand };
        CardLook(card);
        VBoxContainer inside = Ui.Column(-1);
        inside.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (inside.OffsetLeft, inside.OffsetTop, inside.OffsetRight, inside.OffsetBottom) = (6f, 6f, -6f, -4f);
        card.AddChild(inside);
        string path = $"res://Varliklar/ekran/karakter/{look.File}{(team == Team.Red ? "_kirmizi" : "")}.webp";
        var picture = new RoundPicture { Texture = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null, Rise = 0f, SizeFlagsVertical = SizeFlags.ExpandFill };
        inside.AddChild(picture);
        if (picture.Texture is null)
        {
            var live = new CharacterStage { First = look.Kind, Portrait = team };
            live.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            picture.AddChild(live);
        }
        inside.AddChild(Ui.Text(look.Name, 22, null, HorizontalAlignment.Center, Ui.Bold));

        // Klavyeyle gezerken bulunulan kart; seçilenin kendi çerçevesi vurgu rengindedir.
        var frame = new Control { MouseFilter = MouseFilterEnum.Ignore };
        frame.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        frame.Draw += () => { if (card.HasFocus() && !card.ButtonPressed) Ui.Edge(frame, new Rect2(Vector2.Zero, frame.Size), Palette.Text, 14, 2); };
        card.AddChild(frame);
        foreach (StringName signal in new[] { Control.SignalName.FocusEntered, Control.SignalName.FocusExited, BaseButton.SignalName.Pressed }) card.Connect(signal, Callable.From(frame.QueueRedraw));
        return card;
    }
}

/// <summary>
/// Yetenekler açıkken karakter ekranının sağ yanı: ad ve HİKÂYESİ düğmesi, sahne (ya da onun yerine açılan hikâye), kısa hikâye ve üç yetenek
/// satırı. Yapımı bitmemiş karakterin satırları görünmez, yerini sahne alır.
/// </summary>
public sealed class CharacterSheet
{
    /// <summary>Denemeler: yapımı bitmemiş karakterlerin satırları da görünür.</summary>
    public static bool Everyone { get; set; }

    private const float StoryWide = 150f; // Düğmenin eni; ad ortada kalsın diye solda da bu kadar boşluk durur.

    private readonly Label _short = Ui.Text("", 23, null, HorizontalAlignment.Center), _story = Ui.Text("", 25);
    private readonly Button _open;
    private readonly PanelContainer _page = Ui.Panel(30, new Color(0f, 0f, 0f, 0.35f));
    private readonly VBoxContainer _scene = Ui.Column(4), _lines = Ui.Column(6);
    private readonly SkillLine[] _skills = [new(SkillSlot.One), new(SkillSlot.Two), new(SkillSlot.Power)];

    public CharacterSheet(VBoxContainer show, Label name, CharacterStage stage, HBoxContainer teams)
    {
        HBoxContainer head = Ui.Row(0);
        show.AddChild(head);
        head.AddChild(new Control { CustomMinimumSize = new Vector2(StoryWide, 0f), MouseFilter = Control.MouseFilterEnum.Ignore });
        name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        head.AddChild(name);
        _open = Ui.Button(Words.Of(SkillTable.StoryButton), 21, () => Turn(_open!.ButtonPressed));
        _open.ToggleMode = true;
        _open.CustomMinimumSize = new Vector2(StoryWide, 44f);
        _open.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        foreach (string state in new[] { "pressed", "hover_pressed" }) _open.AddThemeStyleboxOverride(state, Ui.Box(Ui.Chosen, 14, Palette.Accent, 2));
        head.AddChild(_open);

        // Hikâye ile sahne aynı yerde durur, biri görünürken öteki gizlidir: çerçeve kıpırdamaz.
        var place = new MarginContainer { CustomMinimumSize = stage.CustomMinimumSize, SizeFlagsVertical = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        show.AddChild(place);
        show.AddChild(Ui.Gap(2f));
        place.AddChild(_scene);
        _scene.AddChild(stage);
        _scene.AddChild(teams);
        _story.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _story.AddThemeConstantOverride("line_spacing", 5);
        _page.AddChild(_story);
        place.AddChild(_page);

        show.AddChild(_short);
        show.AddChild(Ui.Gap(2f));
        show.AddChild(_lines);
        foreach (SkillLine line in _skills) _lines.AddChild(line);
        Turn(false);
    }

    private void Turn(bool story) => (_scene.Visible, _page.Visible) = (!story, story);

    public void Show(CharacterKind kind)
    {
        Kit kit = SkillTable.Of(kind);
        _short.Visible = _open.Visible = !kit.Empty;
        _lines.Visible = !kit.Empty && (Everyone || SkillSet.Of(kit).Ready);
        if (kit.Empty)
        {
            _open.ButtonPressed = false;
            Turn(false);
            return;
        }
        _short.Text = Words.Of(kit.Short);
        _story.Text = Words.Of(kit.Story);
        foreach (SkillLine line in _skills) line.Show(kit);
    }
}

/// <summary>Karakter ekranındaki yetenek satırı: simge, tuş, ad ve ne yaptığı.</summary>
public partial class SkillLine : PanelContainer
{
    private const float Tall = 52f;

    private readonly SkillSlot _slot;
    private readonly Control _icon = new() { CustomMinimumSize = new Vector2(38f, 0f), MouseFilter = MouseFilterEnum.Ignore };
    private readonly Label _name = Ui.Text("", 23, null, HorizontalAlignment.Left, Ui.Bold), _text = Ui.Text("", 22, Palette.Text with { A = 0.85f });
    private SkillKind _kind;

    public SkillLine(SkillSlot slot)
    {
        _slot = slot;
        CustomMinimumSize = new Vector2(0f, Tall);
        MouseFilter = MouseFilterEnum.Ignore;
        StyleBoxFlat box = Ui.Box(Ui.Raised with { A = 0.045f }, 16);
        box.ContentMarginTop = box.ContentMarginBottom = 4f;
        AddThemeStyleboxOverride("panel", box);
        HBoxContainer row = Ui.Row(14);
        AddChild(row);
        row.AddChild(_icon);
        _icon.Draw += () => SkillIcon.Draw(_icon, _icon.Size * 0.5f, _kind, Palette.Text);
        PanelContainer cap = Ui.Cap(Ui.Text(Skills.KeyOf(slot), 21, HudLook.Ink, HorizontalAlignment.Center, Ui.Bold));
        cap.CustomMinimumSize = new Vector2(32f, 0f);
        row.AddChild(cap);
        _name.CustomMinimumSize = new Vector2(130f, 0f);
        row.AddChild(_name);
        row.AddChild(_text);
    }

    public void Show(Kit kit)
    {
        SkillSpec skill = kit[_slot]!;
        (_kind, _name.Text, _text.Text) = (skill.Kind, skill.Name, Words.Of(skill.Text));
        _icon.QueueRedraw();
    }
}

/// <summary>Askerlerin menüdeki canlı görünüşü: oyunun dünyasından ayrı, kendi ışığı olan küçük bir sahne.</summary>
public partial class CharacterStage : TextureRect
{
    private const float Pace = 0.45f; // Dönüş hızı (radyan/sn)
    private const float Back = 0.21f; // Asker dönme ekseninin bu kadar gerisinde durur: silahı sahneden taşmaz (m).
    private const int Settle = 12; // Portrenin çizildiği kare sayısı

    private readonly SubViewport _view = Studio();
    private readonly Camera3D _camera = new();
    private readonly Node3D[] _spots = [new(), new()];
    private float _turn = -0.35f;
    private int _still;

    /// <summary>Verilirse yalnız bu takımın askeri, omuzdan yukarısı ve kıpırdamadan görünür.</summary>
    public Team? Portrait { get; init; }
    /// <summary>Açılışta görünen karakter.</summary>
    public CharacterKind First { get; init; }
    /// <summary>Sahnedeki askerler.</summary>
    public Soldier[] Shown { get; private set; } = [];

    public CharacterStage()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ExpandMode = ExpandModeEnum.IgnoreSize;
        StretchMode = StretchModeEnum.Scale;
    }

    /// <summary>Menüdeki canlı görünüşlerin sahnesi ve ışığı.</summary>
    public static SubViewport Studio()
    {
        var view = new SubViewport { OwnWorld3D = true, TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
        var air = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.ClearColor, AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color("c9d4e2"), AmbientLightEnergy = 0.75f,
            TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.1f,
        };
        view.AddChild(new WorldEnvironment { Environment = air });
        // Önden sıcak ana ışık, arkadan iki yanı ayıran soğuk ışık.
        foreach ((Vector3 turn, string color, float energy, bool shadow) in new[] { (new Vector3(-38f, 32f, 0f), "ffe9cf", 2.6f, true), (new Vector3(-20f, 205f, 0f), "cfe0ff", 1.8f, false), (new Vector3(-12f, 140f, 0f), "cfe0ff", 1.1f, false) })
            view.AddChild(new DirectionalLight3D { RotationDegrees = turn, LightColor = new Color(color), LightEnergy = energy, ShadowEnabled = shadow, DirectionalShadowMaxDistance = 12f });
        return view;
    }

    /// <summary>Resim, ekranın kendi noktalarıyla çizilir: büyük ekranda bulanmaz. Boyu değiştiyse true döner.</summary>
    public static bool Fit(Control place, SubViewport view)
    {
        Vector2 size = place.Size * place.GetViewport().GetStretchTransform().Scale;
        var dots = new Vector2I(Mathf.Max(2, Mathf.CeilToInt(size.X)), Mathf.Max(2, Mathf.CeilToInt(size.Y)));
        if (view.Size == dots) return false;
        view.Size = dots;
        return true;
    }

    public override void _Ready()
    {
        AddChild(_view);
        Texture = _view.GetTexture();
        _view.AddChild(_camera);
        float high = Soldier.StandHeight;
        _camera.Fov = Portrait is null ? 24f : 17f;
        if (Portrait is null) _camera.LookAtFromPosition(new Vector3(0f, high * 0.62f, high * 3.02f), new Vector3(0f, high * 0.485f, 0f), Vector3.Up);
        else _camera.LookAtFromPosition(new Vector3(-0.07f, high * 0.90f, high * 1.05f), new Vector3(-0.07f, high * 0.865f, 0f), Vector3.Up);
        foreach (Node3D spot in _spots) _view.AddChild(spot);
        for (int i = 0; i < 2 && Portrait is null; i++)
        {
            Stand(_spots[i], 0.55f, 0.05f, 0f, new Color("161c23"), false);
            Stand(_spots[i], 0.57f, 0.018f, -0.03f, Palette.Of((Team)i), true);
        }
        Show(First);
    }

    /// <summary>Askerin bastığı yuvarlak; kenarı takımın renginde parlar.</summary>
    private static void Stand(Node3D spot, float radius, float tall, float top, Color color, bool glow) => spot.AddChild(new MeshInstance3D
    {
        Mesh = new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = tall, RadialSegments = 96 }, Position = new Vector3(0f, top - tall * 0.5f, 0f),
        MaterialOverride = new StandardMaterial3D { AlbedoColor = color, Roughness = 0.8f, ShadingMode = glow ? BaseMaterial3D.ShadingModeEnum.Unshaded : BaseMaterial3D.ShadingModeEnum.PerPixel },
    });

    public void Show(CharacterKind look)
    {
        foreach (Soldier old in Shown) old.QueueFree();
        Shown = Portrait is { } team ? [Soldier.Mannequin(_spots[0], team, look)] : [Soldier.Mannequin(_spots[0], Team.Blue, look), Soldier.Mannequin(_spots[1], Team.Red, look)];
        Turn();
    }

    /// <summary>Askerin yüzü -Z yönüne bakar, kamera +Z'dedir.</summary>
    private void Turn()
    {
        var facing = new Basis(Vector3.Up, Mathf.Pi + (Portrait is null ? _turn : -0.1f));
        foreach (Soldier soldier in Shown) soldier.Transform = new Transform3D(facing, Portrait is null ? facing * new Vector3(0f, 0f, Back) : Vector3.Zero);
    }

    public override void _Process(double delta)
    {
        if (Fit(this, _view)) _still = 0;
        if (Portrait is not null)
        {
            // Portre kıpırdamaz: duruşu oturunca bir daha çizilmez.
            _view.RenderTargetUpdateMode = _still < Settle ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
            if (++_still == Settle) Shown[0].Model.ProcessMode = ProcessModeEnum.Disabled;
            return;
        }
        // Her asker kendi yarısının ortasında, takımının adının üstünde durur.
        float half = Mathf.Tan(Mathf.DegToRad(_camera.Fov * 0.5f)) * _camera.Position.Z * _view.Size.X / _view.Size.Y;
        for (int i = 0; i < 2; i++) _spots[i].Position = new Vector3((i - 0.5f) * half, 0f, 0f);
        _turn += Pace * (float)delta;
        Turn();
    }
}
