using System;
using System.Collections.Generic;
using Godot;

namespace Estergon;

/// <summary>Silah desenleri: seçili ana silah ve tabanca canlı döner, altlarında desen örnekleri durur. Ana menüden ve maçtaki Esc menüsünden açılır.</summary>
public partial class Menu
{
    private const float GunWide = 760f, GunTall = 440f;

    /// <summary>back: maçtan açıldıysa oraya dönüş; arkada oyun görünür.</summary>
    private void ShowGuns(Action? back = null)
    {
        bool playing = back is not null;
        Control root = Open(playing ? null : "asker", playing ? 0.5f : 0.35f);
        if (!playing) TopBar(root, 2);
        Action leave = _back = back ?? (() => ShowMain());

        PanelContainer panel = Ui.Panel(28, new Color(0.03f, 0.04f, 0.05f, 0.97f));
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        panel.GrowHorizontal = GrowDirection.Both;
        panel.GrowVertical = GrowDirection.Both;
        if (!playing) panel.OffsetTop = panel.OffsetBottom = 37f; // Üst çubuğun altında kalan yerin ortası
        root.AddChild(panel);
        VBoxContainer all = Ui.Column(8);
        panel.AddChild(all);
        all.AddChild(Ui.Text(Words.Of("SİLAH DESENİ"), 46));
        all.AddChild(Ui.Text(playing ? Words.Of("Yeni görünüşün sonraki doğuşta gelir") : Words.Of("Yalnız görünüştür, gücün değişmez"), 20, Palette.Muted));
        HBoxContainer both = Ui.Row(28);
        all.AddChild(both);
        both.AddChild(GunSide(HeldSlot.Main, "ANA SİLAH", out Button first));
        both.AddChild(new ColorRect { Color = new Color(1f, 1f, 1f, 0.08f), CustomMinimumSize = new Vector2(2f, 0f), MouseFilter = MouseFilterEnum.Ignore });
        both.AddChild(GunSide(HeldSlot.Pistol, "TABANCA", out _));
        all.AddChild(Ui.Gap(4f));
        Button exit = Ui.Button(Words.Of("GERİ"), 22, leave);
        exit.CustomMinimumSize = new Vector2(320f, 52f);
        exit.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        all.AddChild(exit);
        first.GrabFocus();
    }

    /// <summary>Bir yuvanın silahı ve desenleri. first: seçili desenin düğmesi.</summary>
    private VBoxContainer GunSide(HeldSlot slot, string title, out Button first)
    {
        (WeaponKind kind, byte worn) = GameSettings.Gear.In(slot);
        VBoxContainer side = Ui.Column(6);
        side.AddChild(Ui.Text(Words.Of(title), 20, Palette.Accent, HorizontalAlignment.Center, Ui.Semi));
        side.AddChild(Ui.Text(Arsenal.Of(kind).Name, 40, null, HorizontalAlignment.Center));
        var stage = new GunStage { Kind = kind, CustomMinimumSize = new Vector2(GunWide, GunTall) };
        side.AddChild(stage);
        stage.Wear(worn);
        SkinRow skins = null!;
        skins = new SkinRow(new Vector2((GunWide - 5f * 8f) / 6f, 76f), 8, 18, look =>
        {
            if (Playing() is { } match) match.ChooseWeapon(kind, look);
            else GameSettings.Gear = GameSettings.Gear.With(kind, look);
            GameSettings.Save();
            skins.Mark(look);
            stage.Wear(look);
        });
        skins.Mark(worn);
        side.AddChild(skins);
        first = skins.Buttons[worn];
        return side;
    }
}

/// <summary>Bir silahın menüdeki canlı görünüşü: yandan başlar, ağır ağır döner.</summary>
public partial class GunStage : TextureRect
{
    private const float Pace = 0.5f; // Dönüş hızı (radyan/sn)

    private readonly SubViewport _view = CharacterStage.Studio();
    private readonly Camera3D _camera = new() { Fov = 20f, Near = 0.02f };
    private readonly Node3D _table = new();
    private MeshInstance3D _body = null!;
    private float _turn = 0.35f;

    public WeaponKind Kind { get; init; }
    /// <summary>Üstündeki desen.</summary>
    public byte Look { get; private set; }

    public GunStage()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ExpandMode = ExpandModeEnum.IgnoreSize;
        StretchMode = StretchModeEnum.Scale;
    }

    public override void _Ready()
    {
        AddChild(_view);
        Texture = _view.GetTexture();
        _view.AddChild(_camera);
        _view.AddChild(_table);
        GunModel gun = GunModel.Of(Kind);
        Aabb box = gun.Body.GetAabb().Merge(gun.Magazine.GetAabb());
        _table.AddChild(_body = new MeshInstance3D { Mesh = gun.Body, Position = -box.GetCenter() });
        _table.AddChild(new MeshInstance3D { Mesh = gun.Magazine, Position = -box.GetCenter() });
        float away = Mathf.Max(box.Size.Z * 0.62f, box.Size.Y * 1.1f) / (Mathf.Tan(Mathf.DegToRad(_camera.Fov * 0.5f)) * 1.72f) + box.Size.Z * 0.25f;
        _camera.LookAtFromPosition(new Vector3(0f, away * 0.16f, away), Vector3.Zero, Vector3.Up);
        Wear(Look);
    }

    public void Wear(byte look)
    {
        Look = look;
        if (_body is not null) GunModel.Of(Kind).Wear(_body, look);
    }

    public override void _Process(double delta)
    {
        CharacterStage.Fit(this, _view);
        _turn += Pace * (float)delta;
        _table.Basis = new Basis(Vector3.Up, Mathf.Pi * 0.5f + _turn);
    }
}
