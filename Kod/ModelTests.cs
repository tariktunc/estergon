using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>Sonradan gelen silahların modelleri: oyunun içinden elde ve yandan resimleri, ağır dosyaların oyun sırasında yüklenmesi.</summary>
public partial class Tests
{
    private static GunModel[] Armory => [.. GunModel.All.Where(gun => gun.Light)];

    /// <summary>Resimler: duruş, ateş, nişan, şarjör, yan. --silah=N: WeaponKind sırası + 1 (0: sonradan gelenlerin hepsi). --kisa: duruş, nişan ve yan yeter.</summary>
    private async Task Models()
    {
        string folder = _args["klasor"];
        int only = int.Parse(_args.GetValueOrDefault("silah", "0"));
        bool brief = _args.ContainsKey("kisa");
        GameSettings.Fov = 100f;
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false);
        Silence(match);
        await Until(() => !match.Frozen, 5f);
        Soldier me = match.LocalSoldier!;
        PlayerController player = match.Player!;
        CanvasLayer ui = _main.GetChildren().OfType<CanvasLayer>().First();
        const float yaw = -Mathf.Pi / 2f;
        Check(GunModel.All.All(gun => Geometry2D.TriangulatePolygon(WeaponShapes.Of(gun.Kind)).Length > 0), "bütün siluetler çizilebilir");
        foreach (GunModel gun in only == 0 ? Armory : [.. GunModel.All.Where(gun => only == (int)gun.Kind + 1)])
        {
            Task Shot(string name) => Shoot(folder, $"{gun.Name}-{name}");
            void Restart(SoldierCommand cmd)
            {
                Give(me, gun.Kind);
                me.Spawn(Open, yaw);
                player.OnSpawn(yaw);
                player.Scripted = cmd;
            }
            var idle = new SoldierCommand { Yaw = yaw, Slot = Arsenal.Of(gun.Kind).Slot };
            Restart(idle);
            await Until(() => player.View.FindChild(gun.Kind.ToString(), true, false) is Node3D { Visible: true }, 3f);
            await Seconds(1.6f);
            await Shot("elde");
            if (!brief)
            {
                player.Scripted = idle with { Fire = true };
                for (int i = 1; i <= (gun.ShellDelay > 0f ? 5 : 1); i++)
                {
                    await Seconds(i == 1 ? 0.05f : 0.22f);
                    await Shot($"ates-{i}");
                }
                Restart(idle);
                await Seconds(1.2f);
                me.Weapon.Load(me.Weapon.Spec.ShellTime > 0f ? 0 : 1, 50);
                player.Scripted = idle with { Reload = true };
                for (int i = 1; i <= 6; i++)
                {
                    await Until(() => me.Weapon.Reloading && me.Weapon.ReloadShare >= i * 0.15f - 0.05f, 4f);
                    await Shot($"sarjor-{i}");
                }
                Restart(idle);
                await Seconds(1.2f);
                me.Weapon.Load(0, 50);
                player.Scripted = idle with { Reload = true };
                for (int i = 1; i <= 3; i++)
                {
                    await Until(() => me.Weapon.Reloading && me.Weapon.ReloadShare >= 0.55f + i * 0.12f, 4f);
                    await Shot($"bos-{i}");
                }
                Restart(idle);
                await Seconds(1.2f);
            }
            player.Scripted = idle with { Aim = true };
            await Seconds(1f);
            await Shot("nisan");
            ui.Visible = player.View.Visible = false;
            await Profile(gun, false, Shot);
            await Profile(gun, true, Shot);
            ui.Visible = player.View.Visible = true;
            player.Camera.MakeCurrent();
        }
    }

    /// <summary>Silahın kendisi, elsiz: iki yandan ve arkadan çaprazdan, haritanın üstünde beyaz güneşte (renkler olduğu gibi görünsün), düz gri fonda. far: askerlerin elindeki hafif sürümü.</summary>
    private async Task Profile(GunModel gun, bool far, Func<string, Task> shot)
    {
        var stage = new Node3D { Position = Open + new Vector3(0f, 60f, 0f), PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
        AddChild(stage);
        if (far)
        {
            stage.AddChild(new MeshInstance3D { Mesh = gun.Body });
            stage.AddChild(new MeshInstance3D { Mesh = gun.Magazine });
        }
        else
        {
            Node3D scene = gun.Create(Team.Blue);
            stage.AddChild(scene);
            var rig = new GunRig(scene);
            rig.Mix("Idle", 0f);
            rig.Apply();
            rig.Body.Transform = Transform3D.Identity;
            foreach (MeshInstance3D part in scene.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>()) part.Visible = part.Skin is null && part.Name != "yedek";
        }
        Aabb box = gun.Body.GetAabb();
        Vector3 middle = box.GetCenter() - (far ? Vector3.Zero : GunModel.Seat);
        float size = Mathf.Max(box.Size.Z, box.Size.Y * 1.9f) * 1.16f;
        var camera = new Camera3D { Fov = 20f, Near = 0.02f };
        stage.AddChild(camera);
        camera.MakeCurrent();
        GunModel.Fov = camera.Fov;
        var back = new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(8f, 5f), Material = new StandardMaterial3D { AlbedoColor = new Color("c9ced6"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        camera.AddChild(back);
        float away = size * 9f / 16f * 0.5f / Mathf.Tan(Mathf.DegToRad(10f));
        back.Position = new Vector3(0f, 0f, -away - 1.2f);
        DirectionalLight3D lamp = Lamp();
        (Color warm, float strong) = (lamp.LightColor, lamp.LightEnergy);
        (lamp.LightColor, lamp.LightEnergy) = (Colors.White, strong * 0.55f);
        // Güneş kameranın arkasından gelsin: sahne, ışığa göre döner.
        foreach ((string name, Vector3 from) in new[] { ("sag", new Vector3(1f, 0.06f, 0f)), ("sol", new Vector3(-1f, 0.06f, 0f)), ("arka", new Vector3(-0.55f, 0.45f, 0.75f)) })
        {
            if (far && name != "sag") continue;
            Vector3 sun = lamp.GlobalBasis.Z;
            stage.Rotation = new Vector3(0f, Mathf.Atan2(sun.X, sun.Z) - Mathf.Atan2(from.X, from.Z) + 0.5f, 0f);
            camera.Position = middle + from.Normalized() * away * (name == "arka" ? 0.95f : 1f);
            camera.LookAt(stage.ToGlobal(middle), Vector3.Up);
            for (int i = 0; i < 12; i++) await Drawn();
            await shot(far ? "uzak" : name);
        }
        (lamp.LightColor, lamp.LightEnergy) = (warm, strong);
        stage.QueueFree();
        await Drawn();
    }

    /// <summary>En kötü durum: hiç hazırlanmamış ağır silahlar art arda ele verilir. Ele gelme süresi, bu sıradaki en uzun kare ve ekran kartı belleği ölçülür.</summary>
    private async Task ModelLoads()
    {
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false);
        Silence(match);
        await Until(() => !match.Frozen, 5f);
        Soldier me = match.LocalSoldier!;
        PlayerController player = match.Player!;
        player.Scripted = new SoldierCommand();
        await Seconds(2f);
        double Memory() => Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / (1024 * 1024);
        double before = Memory(), most = 0;
        for (int round = 1; round <= 2; round++)
            foreach (GunModel gun in Armory)
            {
                player.Scripted = new SoldierCommand { Slot = Give(me, gun.Kind) };
                ulong start = Time.GetTicksUsec(), last = start;
                float longest = 0f, ready = -1f;
                while (last - start < 1_500_000)
                {
                    await Drawn();
                    ulong now = Time.GetTicksUsec();
                    longest = Mathf.Max(longest, (now - last) / 1000f);
                    last = now;
                    if (ready < 0f && player.View.FindChild(gun.Kind.ToString(), true, false) is Node3D { Visible: true }) ready = (now - start) / 1000f;
                }
                most = System.Math.Max(most, Memory() - before);
                Check(ready is >= 0f and < 1000f && longest < 50f, $"{round}. tur {gun.Name}: {ready:0} ms sonra elde, en uzun kare {longest:0.0} ms, bellek +{Memory() - before:0} MB");
            }
        Check(most < 90, $"ağır silahların belleği sınırlı kalır: en çok +{most:0} MB");
    }

    private DirectionalLight3D Lamp() => _main.FindChildren("*", "DirectionalLight3D", true, false).Cast<DirectionalLight3D>().First();
}
