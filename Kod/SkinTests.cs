using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Silah desenleri.
///   -- --test=desenresim --klasor=…   her silah her desenle: yandan, elde ve nişanda
///   -- --test=desen                   seçim, kayıt, paket, eldeki ve yerdeki silah, menü (--klasor ile menünün resmi)
///   python Test/ag_testi.py desen     iki oyun kopyası arasında (--rol ile çağrılır)
/// </summary>
public partial class Tests
{
    /// <summary>Modeli kendisinin olan silahlar; aynı dosyayı kullananlar bir kez sayılır.</summary>
    private static GunModel[] SkinGuns => [.. GunModel.All.Where(g => g.Kind != WeaponKind.Knife).DistinctBy(g => g.Name)];

    /// <summary>Her silah her desenle: yandan (--klasor/ad-desen-sag, sol, uzak), elde ve nişanda. --silah=N: yalnız o silah (WeaponKind sırası + 1). --kisa: yalnız yandan.</summary>
    private async Task SkinLook()
    {
        string folder = _args["klasor"];
        int only = int.Parse(_args.GetValueOrDefault("silah", "0"));
        string[] sides = _args.GetValueOrDefault("yan", "sag").Split(',');
        GameSettings.Fov = 100f;
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false);
        Silence(match);
        await Until(() => !match.Frozen, 5f);
        Soldier me = match.LocalSoldier!;
        PlayerController player = match.Player!;
        CanvasLayer ui = _main.GetChildren().OfType<CanvasLayer>().First();
        const float yaw = -Mathf.Pi / 2f;
        foreach (GunModel gun in SkinGuns)
        {
            if (only != 0 && only != (int)gun.Kind + 1) continue;
            ulong start = Time.GetTicksUsec();
            GunFace face = gun.Face;
            GD.Print($"  {Arsenal.Of(gun.Kind).Name} ({gun.Name}): üst {face.Top:0.000}, namlu {face.Axis:0.000} (ağzı {gun.Muzzle.Y:0.000}), burun {face.Nose:0.000}, yarı en {face.Half:0.000}, orta {face.Middle:0.000}, işaret sol {face.Left}, sağ {face.Right}; {(Time.GetTicksUsec() - start) / 1000f:0.0} ms");
            ui.Visible = player.View.Visible = false;
            await Aside(gun, sides, name => Shoot(folder, name));
            ui.Visible = player.View.Visible = true;
            player.Camera.MakeCurrent();
            if (_args.ContainsKey("kisa")) continue;
            for (byte look = 1; look < GunSkins.Count; look++)
            {
                me.In(Arsenal.Of(gun.Kind).Slot).Equip(gun.Kind, look);
                me.Spawn(Open, yaw);
                player.OnSpawn(yaw);
                player.Scripted = new SoldierCommand { Yaw = yaw, Slot = Arsenal.Of(gun.Kind).Slot };
                await Seconds(1.3f);
                await Shoot(folder, $"{gun.Name}-{look}-elde");
                player.Scripted = player.Scripted.Value with { Aim = true };
                await Seconds(0.8f);
                await Shoot(folder, $"{gun.Name}-{look}-nisan");
            }
        }
    }

    /// <summary>Silahın kendisi, elsiz: güneş kameranın arkasında, düz gri fonda. uzak: askerlerin elindeki sürümü.</summary>
    private async Task Aside(GunModel gun, string[] sides, Func<string, Task> shot)
    {
        var stage = new Node3D { Position = Open + new Vector3(0f, 60f, 0f), PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
        AddChild(stage);
        Node3D scene = gun.Create(Team.Blue);
        stage.AddChild(scene);
        var rig = new GunRig(scene);
        rig.Mix("Idle", 0f);
        rig.Apply();
        gun.Settle(scene);
        rig.Body.Transform = Transform3D.Identity;
        foreach (MeshInstance3D part in scene.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>()) part.Visible = part.Skin is null && part.Name != "yedek";
        var far = new Node3D { Position = -GunModel.Seat };
        stage.AddChild(far);
        var body = new MeshInstance3D { Mesh = gun.Body };
        far.AddChild(body);
        far.AddChild(new MeshInstance3D { Mesh = gun.Magazine });

        Aabb box = gun.Body.GetAabb().Merge(gun.Magazine.GetAabb());
        Vector3 middle = box.GetCenter() - GunModel.Seat;
        float size = Mathf.Max(box.Size.Z, box.Size.Y * 1.9f) * 1.10f;
        var camera = new Camera3D { Fov = 20f, Near = 0.02f };
        stage.AddChild(camera);
        camera.MakeCurrent();
        GunModel.Fov = camera.Fov;
        var back = new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(8f, 5f), Material = new StandardMaterial3D { AlbedoColor = new Color("b4bac3"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        camera.AddChild(back);
        float away = size * 9f / 16f * 0.5f / Mathf.Tan(Mathf.DegToRad(10f));
        back.Position = new Vector3(0f, 0f, -away - 1.2f);
        DirectionalLight3D lamp = _main.FindChildren("*", "DirectionalLight3D", true, false).Cast<DirectionalLight3D>().First();
        (Color color, float energy) = (lamp.LightColor, lamp.LightEnergy);
        (lamp.LightColor, lamp.LightEnergy) = (Colors.White, energy * 0.5f); // Renkler ışığın renginden etkilenmesin.
        for (byte look = 0; look < GunSkins.Count; look++)
        {
            gun.Paint(scene, look);
            gun.Wear(body, look);
            foreach (string side in sides)
            {
                Vector3 from = side switch { "sol" => new(-1f, 0.12f, 0f), "arka" => new(-0.55f, 0.5f, 0.75f), "ust" => new(0.2f, 1f, 0.1f), _ => new(1f, 0.12f, 0f) };
                (scene.Visible, far.Visible) = (side != "uzak", side == "uzak");
                Vector3 sun = lamp.GlobalBasis.Z;
                stage.Rotation = new Vector3(0f, Mathf.Atan2(sun.X, sun.Z) - Mathf.Atan2(from.X, from.Z) + 0.5f, 0f);
                camera.Position = middle + from.Normalized() * away;
                camera.LookAt(stage.ToGlobal(middle), Vector3.Up);
                for (int i = 0; i < 6; i++) await Drawn();
                await shot($"{gun.Name}-{look}-{side}");
            }
        }
        (lamp.LightColor, lamp.LightEnergy) = (color, energy);
        stage.QueueFree();
        await Drawn();
    }

    // ---------------------------------------------------------------- Seçim, kayıt, paket

    private const byte Kilim = (byte)GunSkin.Kilim, Neon = (byte)GunSkin.Neon, Karbon = (byte)GunSkin.Karbon;

    /// <summary>Silahın üstündeki desenli malzeme; düz silahta null.</summary>
    private static ShaderMaterial? Coat(Node3D gun) => gun.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>()
        .SelectMany(m => Enumerable.Range(0, m.GetSurfaceOverrideMaterialCount()).Select(m.GetSurfaceOverrideMaterial)).OfType<ShaderMaterial>().FirstOrDefault(m => m.GetShaderParameter("pattern").VariantType == Variant.Type.Object);

    private static bool Wears(Node3D gun, byte look) => GunSkins.Of(look) is { } style ? Coat(gun)?.GetShaderParameter("pattern").As<Texture2D>() == GunSkins.Image(style.File) : Coat(gun) is null;

    private async Task Skins()
    {
        if (_args.ContainsKey("rol"))
        {
            GameSettings.PlayerName = Hosting ? "Kurucu" : "Konuk";
            GameSettings.Gear = Hosting ? new Loadout(WeaponKind.Carbine, Neon, WeaponKind.Pistol, 0, 0) : new Loadout(WeaponKind.Smg, Kilim, WeaponKind.Pistol, Karbon, 0);
            if (Hosting) await SkinHost();
            else await SkinGuest();
            return;
        }
        Loadout start = GameSettings.Gear;
        SkinPacked();
        SkinSaved();
        await SkinMatch();
        GameSettings.Gear = start with { MainLook = 0, PistolLook = 0 };
        await SkinMenu();
        GameSettings.Gear = start;
    }

    private void SkinPacked()
    {
        Check(Enum.GetValues<GunSkin>().Length == GunSkins.Count && GunSkins.Of(0) is null && Enumerable.Range(0, GunSkins.Count).Select(i => GunSkins.Title((byte)i)).Distinct().Count() == GunSkins.Count, $"{GunSkins.Count - 1} desen ve düz silah, adları ayrı");
        int lost = 0;
        for (byte main = 0; main < GunSkins.Count; main++)
        for (byte side = 0; side < GunSkins.Count; side++)
            if (new Loadout(WeaponKind.Smg, main, WeaponKind.Pistol, side, 0) is var gear && (gear.Pack().Length != 5 || Loadout.Read(gear.Pack()) != gear)) lost++;
        Check(lost == 0, "ana silahın ve tabancanın deseni beş baytlık seçimden aynı çıkar");
        Check(Loadout.Read([(byte)WeaponKind.Smg, (byte)GunSkins.Count, (byte)WeaponKind.Pistol, 255, 0]) is { MainLook: 0, PistolLook: 0 }, "tanınmayan desen düz sayılır");
        Check(Enumerable.Range(0, 256).All(b => Looks.Valid(WeaponKind.Rifle, b) == (b < GunSkins.Count ? b : 0)), "bilinmeyen her desen baytı düz silahtır");
        var sent = new Snapshot();
        for (byte look = 0; look < GunSkins.Count; look++) sent.Soldiers.Add(new Snapshot.Entry(look, true, 1, new SoldierState { Weapon = WeaponKind.Rifle, Look = look }));
        Check(Snapshot.Read(sent.Write()).Soldiers.Select(e => e.State.Look).SequenceEqual(sent.Soldiers.Select(e => e.State.Look)), "askerlerin elindeki desen anlık paketten aynı çıkar");
    }

    private void SkinSaved()
    {
        (string path, bool only, Loadout gear) = (GameSettings.Path, GameSettings.ReadOnly, GameSettings.Gear);
        string file = $"{OS.GetCacheDir()}/estergon-desen-{System.Environment.ProcessId}.cfg";
        try
        {
            (GameSettings.Path, GameSettings.ReadOnly) = (file, false);
            var wanted = new Loadout(WeaponKind.Rifle, Kilim, WeaponKind.Pistol, Karbon, gear.Blade);
            GameSettings.Gear = wanted;
            GameSettings.Save();
            GameSettings.Gear = gear;
            GameSettings.Load();
            Check(GameSettings.Gear == wanted, $"iki silahın deseni ayrı ayrı kaydolur ({GameSettings.WeaponSkin}, {GameSettings.PistolSkin})");
            System.IO.File.WriteAllText(file, System.IO.File.ReadAllText(file).Replace($"silah_desen={Kilim}", "silah_desen=77"));
            GameSettings.Load();
            Check(GameSettings.Gear == wanted with { MainLook = 0 }, "dosyadaki tanınmayan desen düz sayılır");
        }
        finally
        {
            System.IO.File.Delete(file);
            (GameSettings.Path, GameSettings.ReadOnly) = (path, only);
            GameSettings.Gear = gear;
        }
    }

    // ---------------------------------------------------------------- Maçta

    private async Task SkinMatch()
    {
        GameSettings.Gear = new Loadout(WeaponKind.Carbine, 0, WeaponKind.Pistol, 0, 0);
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 8 }, captureMouse: false);
        Silence(match);
        await Until(() => !match.Frozen, 6f);
        Soldier me = match.LocalSoldier!;
        PlayerController player = match.Player!;
        Node3D Held() => player.View.FindChildren("govde", "MeshInstance3D", true, false).Cast<MeshInstance3D>().First(n => n.IsVisibleInTree()).GetParent<Node3D>();
        GunPicker picker = FindHud().GetChildren().OfType<GunPicker>().Single();
        Check(match.CanSwapWeapon(me) && Wears(Held(), 0) && Wears(me.Model, 0), "düz silahla başlar");

        async Task Pick(GunClass type, byte look)
        {
            picker.Toggle(true);
            picker.TabOf(type)!.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(2);
            picker.Skins[look].EmitSignal(BaseButton.SignalName.Pressed);
            await Until(() => me.Weapon.Look == look, 1f);
            await Frames(3);
        }
        await Pick(GunClass.Rifle, Kilim);
        Check(GameSettings.WeaponSkin == Kilim && GameSettings.PistolSkin == 0 && me.Main is { Kind: WeaponKind.Carbine, Look: Kilim }, "seçilen desen yalnız ana silaha geçer");
        Check(Wears(Held(), Kilim) && Wears(me.Model, Kilim), "desen elde ve askerin modelinde görünür");
        await Pick(GunClass.Pistol, Neon);
        Check(GameSettings.PistolSkin == Neon && GameSettings.WeaponSkin == Kilim && me.Sidearm.Look == Neon && Wears(Held(), Neon) && Wears(me.Model, Neon), "tabancanın deseni ayrıdır");

        picker.Toggle(true);
        await Frames(2);
        Check(picker.Skins[Kilim].ButtonPressed && picker.Skins.Count(b => b.ButtonPressed) == 1 && picker.Skins.All(b => b.IsVisibleInTree()), "açık türün silahındaki desen işaretli");
        picker.CardOf(WeaponKind.Smg).EmitSignal(BaseButton.SignalName.Pressed);
        await Until(() => me.InHand.Kind == WeaponKind.Smg && Wears(Held(), Kilim), 3f);
        Check(me.Main is { Kind: WeaponKind.Smg, Look: Kilim } && Wears(Held(), Kilim), "silah değişince desen kalır");
        picker.Toggle(true);
        picker.TabOf(GunClass.Knife)!.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(2);
        Check(picker.Skins.All(b => !b.IsVisibleInTree()), "bıçakta desen satırı görünmez");
        picker.Toggle(false);
        await Pick(GunClass.Smg, 0);
        Check(me.Main.Look == 0 && Wears(Held(), 0) && Wears(me.Model, 0), "SADE seçince silah düz olur");

        BotController mind = match.Soldiers.SelectMany(s => s.GetChildren().OfType<BotController>()).First();
        Loadout[] gears = [.. Enumerable.Range(0, 600).Select(_ => mind.PickGear())];
        float share = gears.Count(g => g.MainLook > 0) / 600f;
        Check(share is > 0.2f and < 0.45f && gears.Select(g => g.MainLook).Distinct().Count() == GunSkins.Count && gears.Any(g => g.MainLook != g.PistolLook) && gears.All(g => Loadout.Read(g.Pack()) == g), $"botların {share:P0} kadarı desenli ana silah alır, her desen çıkar");

        // Konuğun oyunundan gelen tanınmayan sayılar: silahı bilinmeyen seçim geri çevrilir, bilinmeyen desen düz sayılır; oda sahibinin oyunu sürer.
        Loadout mineNow = match.ChoiceOf(me);
        Check(new byte[] { 48, 99, 200, 255 }.All(k => !match.RemoteChoice(1, [k, 0, (byte)WeaponKind.Pistol, 0, 0]) && !match.RemoteChoice(1, [(byte)WeaponKind.Smg, 0, k, 0, 0])) && match.ChoiceOf(me) == mineNow, "tanınmayan silah numarası oda sahibinde geri çevrilir");
        Check(match.RemoteChoice(1, [(byte)WeaponKind.Tazi, 200, (byte)WeaponKind.Kuzgun, 255, 0]) && match.ChoiceOf(me) is { Main: WeaponKind.Tazi, MainLook: 0, Pistol: WeaponKind.Kuzgun, PistolLook: 0 }, "tanınmayan desen numarası oda sahibinde düz silahtır");
        await Frames(5);
        Check(Wears(me.Model, 0), "tanınmayan desenle gelen silah düz görünür");
        match.RemoteChoice(1, mineNow.Pack());
        await Frames(5);

        // Yere düşen silah desenini korur
        Soldier foe = match.Soldiers.First(s => s.Team == Team.Red);
        match.Teleport(foe, Open + new Vector3(1.6f, 0f, 0f), 0f);
        match.Teleport(me, Open, -Mathf.Pi / 2f);
        foe.Main.Equip(WeaponKind.Rifle, Karbon);
        await Exposed(foe);
        Check(Wears(foe.Model, Karbon), "rakibin elindeki desen görünür");
        match.ApplyDamage(me, foe, 999f, false);
        await Frames(3);
        Drop drop = match.Drops.All[^1];
        Check(drop.Gun is { Kind: WeaponKind.Rifle, Look: Karbon } && Wears(drop.Shape, Karbon), "yere düşen silah desenini korur");
        match.Teleport(me, drop.Spot + new Vector3(-1.4f, 0.05f, 0f), -Mathf.Pi / 2f);
        player.Scripted = LookAt(me, drop.Spot);
        await Until(() => match.Drops.Target == drop, 3f);
        match.Drops.Take();
        await Until(() => me.InHand.Kind == WeaponKind.Rifle && Wears(Held(), Karbon) && Wears(me.Model, Karbon), 4f); // Askerin modeli bir kare sonra değişir.
        Check(me.Main is { Kind: WeaponKind.Rifle, Look: Karbon } && Wears(Held(), Karbon) && Wears(me.Model, Karbon), "yerden alınan silah deseniyle ele gelir");
        Check(GameSettings.WeaponSkin == 0, "yerden alınan desen oyuncunun seçimini değiştirmez");
        Drop mine = match.Drops.All[^1];
        Check(mine.Gun.Look == 0 && Wears(mine.Shape, 0), "bırakılan düz silah düz görünür");

        // Takım değişince kolların kumaşı yenilenir, silahın deseni kalır
        GameSettings.Gear = new Loadout(WeaponKind.Carbine, Neon, WeaponKind.Pistol, 0, 0);
        me.Give(WeaponKind.Carbine, Neon);
        await Until(() => Wears(Held(), Neon), 3f);
        Team before = me.Team;
        Check(match.AskSwitch() == SwitchAnswer.Done && me.Team != before, "takım değişti");
        await Until(() => me.Alive, 10f);
        await Frames(3);
        Check(me.Alive && me.Main is { Kind: WeaponKind.Carbine, Look: Neon } && Wears(Held(), Neon) && Wears(me.Model, Neon), "takım değişince silahın deseni kalır");
        _main.ShowMenu();
        await Seconds(0.3f);
    }

    // ---------------------------------------------------------------- Menü

    private async Task SkinMenu()
    {
        string folder = _args.GetValueOrDefault("klasor", "");
        Menu menu = _main.FindChildren("*", "", true, false).OfType<Menu>().Last(m => !m.IsQueuedForDeletion());
        await Choose(menu, "SİLAH");
        await Frames(4);
        GunStage[] stages = [.. menu.FindChildren("*", "", true, false).OfType<GunStage>().Where(s => s.IsVisibleInTree())];
        SkinRow[] rows = [.. menu.FindChildren("*", "", true, false).OfType<SkinRow>().Where(s => s.IsVisibleInTree())];
        Check(stages.Length == 2 && rows.Length == 2 && stages[0].Kind == GameSettings.Weapon && stages[1].Kind == GameSettings.Pistol, "menüde ana silah ve tabanca yan yana");
        rows[0].Buttons[(int)GunSkin.AyYildiz].EmitSignal(BaseButton.SignalName.Pressed);
        rows[1].Buttons[Neon].EmitSignal(BaseButton.SignalName.Pressed);
        Check(GameSettings.WeaponSkin == (byte)GunSkin.AyYildiz && GameSettings.PistolSkin == Neon && stages[0].Look == (byte)GunSkin.AyYildiz && stages[1].Look == Neon, "menüden seçilen desenler geçerli olur ve silahta görünür");
        Vector2I before = GetTree().Root.Size;
        foreach (Vector2I size in new Vector2I[] { new(1920, 1080), new(1280, 720), new(1024, 768), new(3440, 1440) })
        {
            GetTree().Root.Size = size;
            await Seconds(0.4f);
            Rect2 screen = GetViewport().GetVisibleRect();
            Button[] all = [.. menu.FindChildren("*", "Button", true, false).Cast<Button>().Where(b => b.IsVisibleInTree())];
            Check(all.All(b => screen.Encloses(b.GetGlobalRect())) && !all.Any(a => all.Any(b => a != b && a.GetGlobalRect().Grow(-0.5f).Intersects(b.GetGlobalRect()))), $"{size.X}x{size.Y}: silah sayfası ekrana sığar, düğmeler üst üste gelmez");
            await Shoot(folder, $"menu-silah-{size.X}x{size.Y}");
        }
        GetTree().Root.Size = before;
        await Choose(menu, "GERİ");
    }

    // ---------------------------------------------------------------- İki oyun kopyası

    private async Task SkinHost()
    {
        Check(await Net.HostAsync(OverEpic, new MatchSettings { TeamSize = 1 }) is null, "oda kuruldu");
        GD.Print($"VERI oda {Net.RoomCode}");
        await Until(() => Net.Members.Count == 2, 40f);
        Net.Begin();
        Match match = _main.Match!;
        await Hear("hazir");
        Soldier guest = match.Soldiers.First(s => s.DisplayName == "Konuk");
        await Until(() => guest.Main.Look == Kilim, 3f);
        Check(guest.Main is { Kind: WeaponKind.Smg, Look: Kilim } && guest.Sidearm.Look == Karbon && Wears(guest.Model, Kilim), "konuğun iki deseni de oda sahibine ulaşır, elinde görünür");
        Tell("degis");
        await Hear("degistim");
        await Until(() => guest.Weapon.Look == Neon, 3f);
        Check(guest.Main.Look == Neon && Wears(guest.Model, Neon), "konuk maçta desenini değiştirince oda sahibi görür");
        Tell("cik");
        await Until(() => Net.Members.Count == 1, 12f);
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.5f);
    }

    private async Task SkinGuest()
    {
        Check(await Net.JoinAsync(_args["adres"]) is null, "odaya bağlanıldı");
        await Until(() => _main.Match?.LocalSoldier is { Alive: true }, 20f);
        Match match = _main.Match!;
        Soldier host = match.Soldiers.First(s => s != match.LocalSoldier);
        await Until(() => !match.Frozen, 6f);
        await Until(() => host.Weapon.Look == Neon, 3f);
        Check(host.Weapon is { Kind: WeaponKind.Carbine, Look: Neon } && Wears(host.Model, Neon), "oda sahibinin deseni konukta görünür");
        Tell("hazir");
        await Hear("degis");
        match.ChooseWeapon(WeaponKind.Smg, Neon);
        Check(match.LocalSoldier!.Main.Look == Neon, "doğuş bölgesinde desen hemen değişir");
        await Seconds(0.5f);
        Tell("degistim");
        await Hear("cik");
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.5f);
    }
}
