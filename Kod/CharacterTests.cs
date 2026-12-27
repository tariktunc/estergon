using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Seçilebilen karakterlerin görünüş denemesi. Modeli hazır her karakterin iskeletini, dokusunu, takım ayrımını ve üçgen sayısını yoklar.
///   -- --test=karakterler                                        yalnız denetler
///   -- --test=karakterler --klasor=C:/... [--karakter=tolga]     resimlerini de çeker (--cekim=ceri,tek,hareket,portre ile yalnız bunlar)
///   -- --test=karakterler --klasor=C:/... --cekim=ek              kayma, zıplama, bıçak, bomba ve bütün silahların tutuşu
///   -- --test=karakterler --takilma=1                            her karakter ilk kez doğarken en uzun kareyi ölçer (pencereli)
/// </summary>
public partial class Tests
{
    private const uint PortraitLayer = 1u << 12, TagLayer = 1u << 13;

    private async Task Wardrobe()
    {
        string[] List(string name) => _args.GetValueOrDefault(name, "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        string[] only = List("karakter"), shots = List("cekim");
        bool Wants(string shot) => _args.ContainsKey("klasor") && (shots.Length == 0 || shots.Contains(shot));
        string folder = _args.GetValueOrDefault("klasor", "");
        _args.Remove("karakter"); // Sırayı burada bu deneme dağıtır.
        (Soldier[] _, Camera3D camera) = await Parade(3);
        Soldier[] all = [.. _main.FindChildren("*", "", true, false).OfType<Soldier>()];
        Soldier[] blue = [.. all.Where(s => s.Team == Team.Blue && !s.IsLocal)], red = [.. all.Where(s => s.Team == Team.Red && !s.IsLocal)];

        foreach (Characters.Look look in Estergon.Characters.All.Where(c => c.Ready && (only.Length == 0 || only.Contains(c.File))))
        {
            Inspect(look);
            void Wear(Soldier soldier, CharacterKind kind)
            {
                soldier.Look = kind;
                soldier.Spawn(soldier.GlobalPosition, East);
                foreach (Label3D tag in soldier.Model.FindChildren("*", "Label3D", true, false).Cast<Label3D>()) tag.Layers = TagLayer;
            }
            void Only(params Soldier[] seen)
            {
                foreach (Soldier s in all) s.Model.Visible = seen.Contains(s);
            }
            camera.CullMask = ~(TagLayer | PortraitLayer);
            if (SealedModel.Has(look.File))
            {
                ulong start = Time.GetTicksUsec();
                (Mesh body, Texture2D[] skin) = SealedModel.Open(look.File);
                GD.Print($"    korumalı dosya {(Time.GetTicksUsec() - start) / 1000f:0} ms'de açıldı");
                Check(body.GetSurfaceCount() == 1 && skin.Length == 3 && skin.All(t => t.GetImage() is { } i && i.IsCompressed() && i.HasMipmaps()), $"{look.Name}: korumalı dosyada ağ ve üç sıkıştırılmış doku");
                Check(!ResourceLoader.Exists($"res://Varliklar/asker/{look.File}.res") && !ResourceLoader.Exists($"res://Varliklar/asker/{look.File}_renk.jpg"), $"{look.Name}: düz dosyası yok");
            }
            if (_args.ContainsKey("takilma"))
            {
                async Task<float> Worst(int frames)
                {
                    float worst = 0f;
                    ulong last = Time.GetTicksUsec();
                    for (int i = 0; i < frames; i++)
                    {
                        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                        ulong now = Time.GetTicksUsec();
                        worst = Mathf.Max(worst, (now - last) / 1000f);
                        last = now;
                    }
                    return worst;
                }
                float calm = await Worst(120);
                foreach (Soldier s in new[] { blue[1], red[0] }) Wear(s, look.Kind);
                GD.Print($"    en uzun kare: doğmadan önce {calm:0.0} ms, doğarken {await Worst(60):0.0} ms");
                continue;
            }

            // ÇERİ'nin yanında: mavi ÇERİ, mavi karakter, kırmızı karakter, kırmızı ÇERİ
            Soldier[] row = [blue[0], blue[1], red[0], red[1]], pair = [blue[1], red[0]];
            foreach (Soldier s in row) Wear(s, pair.Contains(s) ? look.Kind : CharacterKind.Ceri);
            if (Wants("ceri"))
            {
                await Strike(row, WeaponKind.Carbine, "", new SoldierCommand { Aim = true }, 0.8f);
                Only(row);
                Vector3 middle = Place.Stage + new Vector3(0f, 1.05f, 1.65f);
                camera.Fov = 30f;
                camera.LookAtFromPosition(middle + new Vector3(6.2f, 0.7f, 0f), middle, Vector3.Up);
                await Shoot(folder, $"{look.File}-ceri-yakin");
                camera.Fov = GameSettings.CameraFov;
                camera.LookAtFromPosition(middle + new Vector3(24.9f, 2.6f, 0.5f), middle, Vector3.Up);
                await Shoot(folder, $"{look.File}-ceri-25m");
                Engine.TimeScale = 1;
            }

            // Yakından ön, yan ve arka; ardından hareketler. İki takım aynı yerde durur, sırayla görünür.
            (string Name, SoldierCommand Cmd, float Wait, float Height, (string View, Vector3 From)[] Views)[] poses =
            [
                ("dur", default, 0.8f, 1.0f, [("on", new(4f, 1.3f, 0.6f)), ("yan", new(0.3f, 1.3f, 4f)), ("arka", new(-3.8f, 1.5f, 1.2f))]),
                ("kosu", new SoldierCommand { Move = new Vector2(0f, -1f), Sprint = true }, 0.55f, 0.95f, [("", new(3.2f, 1.3f, 2.4f))]),
                ("egil", new SoldierCommand { Aim = true, Crouch = true }, 0.8f, 0.75f, [("", new(3.2f, 1.3f, 2.4f))]),
                ("sarjor", new SoldierCommand { Reload = true }, 0.7f, 1.0f, [("", new(3.6f, 1.4f, -1.6f))]),
                ("olum", default, 1.6f, 0.2f, [("", new(2.4f, 2.6f, 2.6f))]),
            ];
            foreach ((string name, SoldierCommand cmd, float wait, float height, (string View, Vector3 From)[] views) in poses)
            {
                if (!Wants(name == "dur" ? "tek" : "hareket")) continue;
                await Strike(pair, WeaponKind.Carbine, name, cmd, wait);
                foreach (Soldier soldier in pair)
                {
                    Only(soldier);
                    Vector3 at = soldier.GetGlobalTransformInterpolated().Origin;
                    foreach ((string view, Vector3 from) in views)
                    {
                        Vector3 middle = at + new Vector3(0f, height * Soldier.Scale, 0f), eye = at + from * Soldier.Scale;
                        float fov = name == "olum" ? 40f : 33f;
                        // Arada duvar varsa kamera önüne alınır, kadraj aynı kalsın diye görüş açısı büyür.
                        var hit = camera.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(middle, eye, Layers.World));
                        if (hit.Count > 0)
                        {
                            float full = middle.DistanceTo(eye), near = middle.DistanceTo((Vector3)hit["position"]) - 0.3f;
                            eye = middle.MoveToward(eye, near);
                            fov = Mathf.RadToDeg(2f * Mathf.Atan(Mathf.Tan(Mathf.DegToRad(fov / 2f)) * full / near));
                        }
                        camera.Fov = fov;
                        camera.LookAtFromPosition(eye, middle, Vector3.Up);
                        await Shoot(folder, $"{look.File}-{name}{(view.Length > 0 ? "-" + view : "")}-{(soldier.Team == Team.Blue ? "mavi" : "kirmizi")}");
                    }
                }
                Engine.TimeScale = 1;
            }
            if (shots.Contains("ek")) await Extras(pair[0], look, camera, folder, Only);
            if (!Wants("portre")) continue;
            await Strike(pair, WeaponKind.Carbine, "", default, 0.8f);
            foreach (Soldier soldier in pair)
            {
                Only(soldier);
                await Portrait(soldier, camera, $"{folder}/{look.File}{(soldier.Team == Team.Red ? "_kirmizi" : "")}.png");
            }
            Engine.TimeScale = 1;
        }
        camera.QueueFree();
    }

    /// <summary>Kayma, zıplama, bıçak ve bomba duruşları; ardından silahlar. Her silahı bir karakter tutar, her karakter silahların dokuzda birini.</summary>
    private async Task Extras(Soldier soldier, Characters.Look look, Camera3D camera, string folder, Action<Soldier[]> only)
    {
        only([soldier]);
        var run = new SoldierCommand { Move = new Vector2(0f, -1f) };
        // Adı, duruş boyunca verilen komut, bir an basılan komut, basılınca beklenen adım
        (string Name, SoldierCommand Keep, SoldierCommand Press, int Wait)[] moves =
        [
            ("kayma", run, run with { Slide = true }, 24), ("zipla", run, run with { Jump = true }, 16),
            ("bicak", new SoldierCommand { Slot = HeldSlot.Knife }, new SoldierCommand { Slot = HeldSlot.Knife, Fire = true }, 6),
            ("bomba", new SoldierCommand { Throw = true }, new SoldierCommand { Throw = true }, 6), ("atis", new SoldierCommand { Throw = true }, default, 8),
        ];
        foreach ((string name, SoldierCommand keep, SoldierCommand press, int wait) in moves)
        {
            soldier.Spawn(soldier.GlobalPosition, East); // Ana silah ele gelir; yoksa Strike karabinayı bıçağın yuvasına koyar.
            await Strike([soldier], WeaponKind.Carbine, "", keep, 0.8f);
            Engine.TimeScale = 1;
            soldier.Cmd = press with { Yaw = East };
            await Ticks(2);
            soldier.Cmd = (name == "atis" ? press : keep) with { Yaw = East };
            await Ticks(wait);
            Engine.TimeScale = 0;
            await Look(name, new(3.2f, 1.3f, 2.4f), name == "kayma" ? 0.6f : 1f, 33f);
            Engine.TimeScale = 1;
        }
        int own = Array.FindIndex([.. Estergon.Characters.All.Where(c => c.Ready)], c => c.Kind == look.Kind), count = Estergon.Characters.All.Count(c => c.Ready);
        WeaponKind[] guns = [.. Enum.GetValues<WeaponKind>().Where(k => k != WeaponKind.Knife)];
        for (int i = own; i < guns.Length; i += count)
        {
            await Strike([soldier], guns[i], "", new SoldierCommand { Aim = true }, 0.8f);
            await Look($"silah{i:00}", new(0.9f, 1.45f, 2.6f), 1.3f, 26f);
            Engine.TimeScale = 1;
        }

        async Task Look(string name, Vector3 from, float height, float fov)
        {
            Vector3 at = soldier.GetGlobalTransformInterpolated().Origin;
            camera.Fov = fov;
            camera.LookAtFromPosition(at + from * Soldier.Scale, at + new Vector3(0f, height * Soldier.Scale, 0f), Vector3.Up);
            await Shoot(folder, $"{look.File}-{name}");
        }
    }

    /// <summary>Karakter ortak iskelete uyuyor mu, iki takımı ayrı mı, ayrıntı düzeyleri sınırın altında mı?</summary>
    private void Inspect(Characters.Look look)
    {
        Material Cloth(Team team, out Mesh mesh, out Skin skin, out Skeleton3D skeleton)
        {
            Node3D body = Assets.CreateSoldier(team, look.Kind, out skeleton, 0);
            MeshInstance3D shape = skeleton.GetChildren().OfType<MeshInstance3D>().First();
            (mesh, skin, Material cloth) = (shape.Mesh, shape.Skin, shape.MaterialOverride);
            body.QueueFree();
            return cloth;
        }
        Material mine = Cloth(Team.Blue, out Mesh mesh, out Skin skin, out _), theirs = Cloth(Team.Red, out Mesh same, out _, out _);
        var arrays = mesh.SurfaceGetArrays(0);
        int near = arrays[(int)Mesh.ArrayType.Index].AsInt32Array().Length / 3, most = arrays[(int)Mesh.ArrayType.Bones].AsInt32Array().Max();
        Aabb size = mesh.GetAabb();
        GD.Print($"karakter {look.Name}: {near} üçgen, {arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length} köşe, {mesh.GetSurfaceCount()} malzeme, boy {size.End.Y:0.00} m, en {size.Size.X:0.00} m, derinlik {size.Size.Z:0.00} m");
        Check(near <= 22000 && mesh.GetSurfaceCount() <= 2, $"{look.Name}: yakın ağı hafif");
        Check(most < skin.GetBindCount(), $"{look.Name}: ortak iskelete bağlı");
        Check(mine != theirs && mesh == same, $"{look.Name}: iki takımın ağı ortak, rengi ayrı");
        Check(size.Position.Y > -0.03f && size.End.Y is > 1.72f and < 1.88f, $"{look.Name}: boyu vuruş kutusuna uyuyor");
    }

    /// <summary>Seçme ekranı için belden yukarı, saydam zeminli resim. Harita ve ışıkları bu kameraya girmez; önden ana ışık, arkadan iki kenar ışığı alır.</summary>
    private async Task Portrait(Soldier soldier, Camera3D main, string path)
    {
        GeometryInstance3D[] parts = [.. soldier.Model.FindChildren("*", "MeshInstance3D", true, false).Cast<GeometryInstance3D>()];
        foreach (GeometryInstance3D part in parts) part.Layers |= PortraitLayer;
        var view = new SubViewport { Size = new Vector2I(1024, 1280), TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, MeshLodThreshold = 0f };
        var air = (Godot.Environment)main.GetWorld3D().Environment.Duplicate();
        air.BackgroundMode = Godot.Environment.BGMode.ClearColor;
        air.FogEnabled = air.VolumetricFogEnabled = air.GlowEnabled = false;
        air.AmbientLightSource = Godot.Environment.AmbientSource.Color;
        air.AmbientLightColor = new Color(0.86f, 0.90f, 1f);
        air.AmbientLightEnergy = 0.55f;
        var camera = new Camera3D { Fov = 18f, CullMask = PortraitLayer, Environment = air, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
        AddChild(view);
        view.AddChild(camera);
        foreach ((Vector3 from, float energy, Color color) in new[] { (new Vector3(2.4f, 2.2f, 2.2f), 1.7f, new Color(1f, 0.97f, 0.92f)), (new(-2f, 1.8f, 2.6f), 1.5f, new(0.85f, 0.92f, 1f)), (new(-2.2f, 2.0f, -2.4f), 2.6f, new(0.85f, 0.92f, 1f)) })
        {
            var lamp = new DirectionalLight3D { LightEnergy = energy, LightColor = color, Layers = PortraitLayer };
            view.AddChild(lamp);
            lamp.LookAtFromPosition(from, Vector3.Zero, Vector3.Up);
        }
        Vector3 at = soldier.GetGlobalTransformInterpolated().Origin, aim = at + new Vector3(0.10f, 1.40f, 0f) * Soldier.Scale;
        camera.LookAtFromPosition(at + new Vector3(3.05f, 1.48f, 0.95f) * Soldier.Scale, aim, Vector3.Up);
        for (int i = 0; i < 4; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        Check(view.GetTexture().GetImage().SavePng(path) == Error.Ok, path[(path.LastIndexOf('/') + 1)..]);
        view.QueueFree();
        foreach (GeometryInstance3D part in parts) part.Layers &= ~PortraitLayer;
    }
}
