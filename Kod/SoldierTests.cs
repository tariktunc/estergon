using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>Asker görünüşü sınamaları: duruş resimleri, vuruş kutusu, ayak kayması ve kalabalık sahnenin hızı.</summary>
public partial class Tests
{
    private const float East = -Mathf.Pi / 2f;

    // Adı, komutu, bekleme süresi, bakılan yükseklik
    private static readonly (string Name, SoldierCommand Cmd, float Wait, float Height)[] Poses =
    [
        ("hazir", default, 0.8f, 1.0f),
        ("nisan", new SoldierCommand { Aim = true }, 0.8f, 1.0f),
        ("yukari", new SoldierCommand { Aim = true, Pitch = 0.7f }, 0.8f, 1.0f),
        ("asagi", new SoldierCommand { Aim = true, Pitch = -0.7f }, 0.8f, 1.0f),
        ("yuru", new SoldierCommand { Move = new Vector2(0f, -1f), Aim = true }, 0.7f, 1.0f),
        ("yan", new SoldierCommand { Move = new Vector2(1f, 0f), Aim = true }, 0.5f, 1.0f),
        ("yansol", new SoldierCommand { Move = new Vector2(-1f, 0f), Aim = true }, 0.5f, 1.0f),
        ("geri", new SoldierCommand { Move = new Vector2(0f, 1f), Aim = true }, 0.5f, 1.0f),
        ("sessiz", new SoldierCommand { Move = new Vector2(0f, -1f), Silent = true }, 0.55f, 1.0f),
        ("kosu", new SoldierCommand { Move = new Vector2(0f, -1f) }, 0.55f, 1.0f),
        ("kosuyan", new SoldierCommand { Move = new Vector2(1f, 0f) }, 0.4f, 1.0f),
        ("kosucapraz", new SoldierCommand { Move = new Vector2(0.7f, -0.7f) }, 0.4f, 1.0f),
        ("kosugeri", new SoldierCommand { Move = new Vector2(0f, 1f) }, 0.4f, 1.0f),
        ("egil", new SoldierCommand { Aim = true, Crouch = true }, 0.8f, 0.7f),
        ("egilyuru", new SoldierCommand { Move = new Vector2(0f, -1f), Crouch = true }, 0.8f, 0.7f),
        ("egilyan", new SoldierCommand { Move = new Vector2(1f, 0f), Crouch = true }, 0.8f, 0.7f),
        ("sarjor", new SoldierCommand { Reload = true }, 0.7f, 1.0f),
        ("olum", default, 1.2f, 0.2f),
    ];

    /// <summary>
    /// Her duruşu iki takımda resimler. --poz=nisan,kosu yalnız bu duruşlar; --bakis=onden,sol yalnız bu açılar;
    /// --silah=2 elindeki silah; --karakter=tolga giydiği karakter; --kutu=1 vuruş kutusunu çizer ve modelin ondan ne kadar taştığını yazar.
    /// </summary>
    private async Task SoldierLook()
    {
        string folder = _args["klasor"];
        string[] List(string name) => _args.GetValueOrDefault(name, "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        string[] only = List("poz"), angles = List("bakis");
        bool box = _args.ContainsKey("kutu");
        var kind = (WeaponKind)(int.Parse(_args.GetValueOrDefault("silah", "1")) - 1);
        (Soldier[] pair, Camera3D camera) = await Parade(2);

        // Adı, kameranın askere göre yeri (ileri, yukarı, sağ), bakılan yükseklik farkı, görüş açısı
        (string Name, Vector3 From, float Up, float Fov)[] body =
        [
            ("yakin", new(1.35f, 1.55f, 0.75f), 0.42f, 40f), ("sol", new(0.75f, 1.35f, -1.15f), 0.28f, 32f), ("orta", new(4.4f, 1.6f, 2.6f), 0f, 28f),
            ("yandan", new(0.2f, 1.2f, 3.6f), 0f, 34f), ("karsidan", new(3.8f, 1.2f, 0f), 0f, 34f), ("arka", new(-3.2f, 1.6f, 1.6f), 0f, 34f), ("uzak", new(16f, 1.7f, 0.5f), 0f, 40f),
        ];
        // Ellere bakış, silahın uzayında: ileri -Z, yukarı +Y, sağ +X
        (string Name, Vector3 From)[] hands = [("el-sag", new(0.75f, 0.10f, -0.10f)), ("el-sol", new(-0.75f, 0.02f, -0.12f)), ("el-onden", new(0.28f, 0.16f, -0.95f)), ("el-alttan", new(-0.42f, -0.55f, -0.40f))];

        foreach ((string name, SoldierCommand cmd, float wait, float height) in Poses)
        {
            if (only.Length > 0 && !only.Contains(name)) continue;
            await Strike(pair, kind, name, cmd, wait);
            foreach (Soldier soldier in pair)
            {
                string team = soldier.Team == Team.Blue ? "mavi" : "kirmizi";
                foreach (Soldier other in pair) other.Model.Visible = other == soldier;
                MeshInstance3D? hull = box ? Hull(soldier, name, team) : null;
                Vector3 at = soldier.GetGlobalTransformInterpolated().Origin;
                foreach ((string view, Vector3 from, float up, float fov) in body)
                {
                    if (angles.Length > 0 && !angles.Contains(view)) continue;
                    camera.Fov = fov;
                    camera.LookAtFromPosition(at + from * Soldier.Scale, at + new Vector3(view is "yakin" or "sol" ? 0.2f : 0f, height + up, 0f) * Soldier.Scale, Vector3.Up);
                    await Shoot(folder, $"{name}-{view}-{team}");
                }
                GunHold hold = GunModel.Of(kind).Hold;
                Transform3D gun = soldier.Model.GetNode<Node3D>("Silah").GlobalTransform;
                foreach ((string view, Vector3 from) in hands)
                {
                    if (!angles.Contains(view)) continue;
                    camera.Fov = 34f;
                    Vector3 middle = (hold.Right.Wrist + hold.Left.Wrist) / 2f;
                    camera.LookAtFromPosition(gun * (middle + from), gun * (middle + new Vector3(0f, 0.03f, 0f)), Vector3.Up);
                    await Shoot(folder, $"{name}-{view}-{gunName(kind)}-{team}");
                }
                hull?.QueueFree();
            }
            Engine.TimeScale = 1;
        }
        camera.QueueFree();

        static string gunName(WeaponKind kind) => GunModel.Of(kind).Name;
    }

    /// <summary>Botları susturulmuş maçta iki takımdan birer (ya da daha çok) asker ve boş bir kamera.</summary>
    private async Task<(Soldier[] Soldiers, Camera3D Camera)> Parade(int teamSize)
    {
        Match match = _main.StartMatch(new MatchSettings { TeamSize = teamSize }, captureMouse: false);
        Silence(match);
        await Until(() => !match.Frozen, 5f);
        _main.GetChildren().OfType<CanvasLayer>().First().Visible = false;
        match.LocalSoldier!.Spawn(match.Map.SpawnsOf(Team.Red)[0], 0f);
        // --karakter=tolga,yaman: askerler sırayla bu karakterleri giyer (doğarken gövdeleri yenilenir).
        CharacterKind[] looks = [.. _args.GetValueOrDefault("karakter", "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(f => Estergon.Characters.All.First(c => c.File == f).Kind)];
        for (int i = 0; i < match.Soldiers.Count && looks.Length > 0; i++)
        {
            match.Soldiers[i].Look = looks[i % looks.Length];
            match.Soldiers[i].Spawn(match.Soldiers[i].GlobalPosition, 0f);
        }
        match.Player!.View.Visible = false; // Oyuncunun kendi elleri resme girmesin.
        var camera = new Camera3D { PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
        AddChild(camera);
        camera.MakeCurrent();
        return ([match.Soldiers.First(s => s.Team == Team.Blue && !s.IsLocal), match.Soldiers.First(s => s.Team == Team.Red)], camera);
    }

    /// <summary>Bu komutla gidilen hız (m/sn).</summary>
    private static float Pace(SoldierCommand cmd) => cmd.Crouch ? Soldier.CrouchSpeed : cmd.Aim ? Soldier.AimSpeed : cmd.Silent ? Soldier.SilentSpeed : Soldier.RunSpeed;

    /// <summary>Askerlere duruşu verir, süresini bekler (giden asker o anda sahnenin ortasındadır) ve zamanı durdurur. street: asker öyle döner ki hangi yöne giderse gitsin sokak boyunca ilerler, duvara çarpmaz.</summary>
    private async Task Strike(Soldier[] row, WeaponKind kind, string name, SoldierCommand cmd, float wait, bool street = false)
    {
        float yaw = street && cmd.Move != Vector2.Zero ? East + Mathf.Atan2(cmd.Move.X, -cmd.Move.Y) : East;
        for (int i = 0; i < row.Length; i++)
        {
            row[i].Weapon.Equip(kind);
            row[i].Spawn((Place.Stage + new Vector3(0f, 0f, i * 1.1f)) - Basis.FromEuler(new Vector3(0f, yaw, 0f)) * new Vector3(cmd.Move.X, 0f, cmd.Move.Y) * (cmd.Move == Vector2.Zero ? 0f : Pace(cmd) * wait), yaw);
            row[i].Cmd = cmd with { Yaw = yaw, Fire = cmd.Reload };
        }
        if (cmd.Reload)
        {
            await Ticks(2);
            foreach (Soldier s in row) s.Cmd.Fire = false;
            await Until(() => row.All(s => s.Weapon.Reloading), 3f);
        }
        if (name == "olum") foreach (Soldier s in row) s.Die(s.GlobalPosition + Vector3.Right * 5f);
        await Seconds(wait);
        Engine.TimeScale = 0;
    }

    /// <summary>Vuruş kapsülünü çizer (kırmızı: kafa vuruşu sayılan üst kısım) ve modelin ondan taşmasını yazar.</summary>
    private static MeshInstance3D Hull(Soldier soldier, string pose, string team)
    {
        float height = soldier.EyeHeight + Soldier.EyeDrop, line = height - Soldier.HeadSize;
        var shader = new Shader
        {
            Code = """
                shader_type spatial;
                render_mode unshaded, cull_disabled, depth_draw_never;
                uniform float line;
                varying float y;
                void vertex() { y = VERTEX.y; }
                void fragment() { ALBEDO = y > line ? vec3(1.0, 0.1, 0.1) : vec3(1.0, 0.85, 0.1); ALPHA = abs(y - line) < 0.004 ? 0.9 : 0.22; }
                """,
        };
        var paint = new ShaderMaterial { Shader = shader };
        paint.SetShaderParameter("line", line - height / 2f);
        var hull = new MeshInstance3D { Mesh = new CapsuleMesh { Radius = Soldier.Radius, Height = height }, MaterialOverride = paint, Position = Vector3.Up * height / 2f, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
        soldier.AddChild(hull);

        var parts = new Dictionary<string, (float Low, float High, int Out, int All)>();
        foreach ((string bone, Vector3 p) in Skinned(soldier))
        {
            string part = bone.Contains("Head") ? "baş" : bone.Contains("Spine") || bone.Contains("Pelvis") || bone.Contains("Clavicle") || bone.Contains("Neck") ? "gövde" : bone.Contains("Thigh") || bone.Contains("Calf") || bone.Contains("Foot") || bone.Contains("Toe") ? "bacak" : "kol";
            var core = new Vector3(0f, Mathf.Clamp(p.Y, Soldier.Radius, height - Soldier.Radius), 0f);
            (float low, float high, int outside, int all) = parts.GetValueOrDefault(part, (9f, -9f, 0, 0));
            parts[part] = (Mathf.Min(low, p.Y), Mathf.Max(high, p.Y), outside + (p.DistanceTo(core) > Soldier.Radius ? 1 : 0), all + 1);
        }
        GD.Print($"kutu {pose} {team}: kutu tepesi {height:0.00}, kafa sınırı {line:0.00}; " + string.Join("; ", parts.OrderBy(p => p.Key).Select(p => $"{p.Key} {p.Value.Low:0.00}-{p.Value.High:0.00} m, dışarıda %{100f * p.Value.Out / p.Value.All:0}")));
        return hull;
    }

    /// <summary>Modelin köşelerinin o anki pozdaki yerleri (askere göre) ve en çok bağlı oldukları kemik.</summary>
    private static IEnumerable<(string Bone, Vector3 Place)> Skinned(Soldier soldier, Mesh? mesh = null)
    {
        var skeleton = soldier.Model.FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>().First();
        MeshInstance3D body = skeleton.GetChildren().OfType<MeshInstance3D>().First();
        Skin skin = body.Skin;
        string[] names = [.. Enumerable.Range(0, skin.GetBindCount()).Select(i => (string)skin.GetBindName(i))];
        Transform3D toSoldier = new Transform3D(new Basis(Vector3.Up, soldier.Model.Rotation.Y).Scaled(Vector3.One * Soldier.Scale), Vector3.Zero) * new Transform3D(new Basis(Vector3.Up, Mathf.Pi), Vector3.Zero);
        Transform3D[] move = [.. Enumerable.Range(0, names.Length).Select(i => toSoldier * skeleton.GetBoneGlobalPose(skeleton.FindBone(names[i])) * skin.GetBindPose(i))];
        var arrays = (mesh ?? body.Mesh).SurfaceGetArrays(0);
        Vector3[] places = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        int[] bones = arrays[(int)Mesh.ArrayType.Bones].AsInt32Array();
        float[] weights = arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array();
        int each = bones.Length / places.Length;
        for (int v = 0; v < places.Length; v += 7)
        {
            Vector3 place = Vector3.Zero;
            int most = v * each;
            for (int k = v * each; k < (v + 1) * each; k++)
            {
                place += move[bones[k]] * places[v] * weights[k];
                if (weights[k] > weights[most]) most = k;
            }
            yield return (names[bones[most]], place);
        }
    }

    /// <summary>Yere basan ayağın dünyadaki hızı: sıfıra yakınsa ayak kaymıyor demektir. Ölçü kare süresinden etkilenir; godot --fixed-fps 144 ile koş.</summary>
    private async Task Slide()
    {
        (Soldier[] pair, Camera3D _) = await Parade(2);
        foreach ((string name, SoldierCommand cmd, float _, float _) in Poses.Where(p => p.Cmd.Move != Vector2.Zero))
        {
            await Strike(pair, WeaponKind.Carbine, name, cmd, 0.3f, street: true);
            Engine.TimeScale = 1;
            Skeleton3D skeleton = pair[0].Model.FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>().First();
            int[] toes = [skeleton.FindBone("Bip01 L Toe0"), skeleton.FindBone("Bip01 R Toe0")];
            var track = new List<(Vector3 L, Vector3 R, double Time)>();
            double time = 0;
            Vector3 start = pair[0].GlobalPosition;
            while (time < 1.2)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                time += GetProcessDeltaTime();
                Transform3D world = skeleton.GlobalTransform with { Origin = pair[0].GetGlobalTransformInterpolated().Origin };
                track.Add((world * skeleton.GetBoneGlobalPose(toes[0]).Origin, world * skeleton.GetBoneGlobalPose(toes[1]).Origin, time));
            }
            // Parmak ucu en alçak yerinden 2 cm'den az yukarıdaysa ayak yere değiyor sayılır; iki ayak da ayrı ayrı sayılır.
            float floor = Mathf.Min(track.Min(t => t.L.Y), track.Min(t => t.R.Y)) + 0.02f;
            var speeds = new List<float>();
            for (int i = 3; i < track.Count; i++)
                foreach ((Vector3 now, Vector3 old) in new[] { (track[i].L, track[i - 3].L), (track[i].R, track[i - 3].R) })
                    if (now.Y < floor && old.Y < floor) speeds.Add(((now - old) with { Y = 0f }).Length() / (float)(track[i].Time - track[i - 3].Time));
            speeds.Sort();
            string result = speeds.Count == 0 ? "yere değmedi" : $"ortanca {speeds[speeds.Count / 2]:0.00} m/sn, %90'ı {speeds[(int)(speeds.Count * 0.9f)]:0.00} m/sn altında, kayan (0,3 m/sn üstü) kare %{100f * speeds.Count(v => v > 0.3f) / speeds.Count:0}";
            GD.Print($"ayak {name}: asker {pair[0].HorizontalSpeed:0.0} m/sn, {pair[0].GlobalPosition.DistanceTo(start):0.0} m yol, {track.Count} kare, {speeds.Count} yere değme; ayak {result}");
        }
    }

    /// <summary>16 askerin hepsi ekrandayken hız; sadeleştirme (LOD) açık ve kapalı. --klasor verilirse uzaktan resimler de yazar.</summary>
    private async Task Formation()
    {
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        (Soldier[] _, Camera3D camera) = await Parade(8);
        Soldier[] all = [.. _main.FindChildren("*", "", true, false).OfType<Soldier>()];
        for (int i = 0; i < all.Length; i++)
        {
            all[i].Model.FindChildren("*", "GeometryInstance3D", true, false).Cast<GeometryInstance3D>().ToList().ForEach(m => m.CastShadow = GeometryInstance3D.ShadowCastingSetting.On);
            all[i].Weapon.Equip((WeaponKind)(i % 3));
            all[i].Spawn(Open + new Vector3(i % 4 * 1.5f, 0f, i / 4 * 1.5f), East);
            all[i].Cmd = new SoldierCommand { Yaw = East, Aim = i % 2 == 0, Crouch = i % 5 == 0 };
        }
        Mesh body = all[0].Model.FindChildren("*", "Skeleton3D", true, false).First().GetChildren().OfType<MeshInstance3D>().First().Mesh;
        // Godot iskeletli ağlara ayrı gölge ağı üretmez; gölgeyi de sadeleştirilmiş ağ düşürür.
        GD.Print($"gölge ağı: {(body is ArrayMesh { ShadowMesh: not null } ? "var" : "yok")}");
        camera.Fov = 50f;
        // Kare hızı ekranın tavanına takılabilir; asıl yükü ekran kartının ve işlemcinin çizim süresi gösterir.
        Rid view = GetViewport().GetViewportRid();
        RenderingServer.ViewportSetMeasureRenderTime(view, true);
        foreach ((string name, float far) in new[] { ("yakın", 6f), ("uzak", 25f) })
        foreach (float detail in new[] { 1f, 0f })
        {
            GetViewport().MeshLodThreshold = detail;
            camera.LookAtFromPosition(Open + new Vector3(2.3f + far, far * 0.36f, 2.2f), Open + new Vector3(2.3f, 0.9f, 2.2f), Vector3.Up);
            await Seconds(1f);
            List<double> frames = [], gpu = [], cpu = [];
            ulong previous = Time.GetTicksUsec(), until = previous + 4_000_000;
            while (previous < until)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                ulong now = Time.GetTicksUsec();
                frames.Add((now - previous) / 1000.0);
                gpu.Add(RenderingServer.ViewportGetMeasuredRenderTimeGpu(view));
                cpu.Add(RenderingServer.ViewportGetMeasuredRenderTimeCpu(view) + RenderingServer.GetFrameSetupTimeCpu());
                previous = now;
            }
            frames.Sort();
            long Count(Viewport.RenderInfoType type) => GetViewport().GetRenderInfo(type, Viewport.RenderInfo.PrimitivesInFrame);
            GD.Print($"16 asker {name}, sadeleştirme {(detail > 0f ? "açık" : "kapalı")}: {1000.0 / frames.Average():0} FPS, en yavaş %1 {frames[(int)(frames.Count * 0.99)]:0.0} ms, ekran kartı {gpu.Average():0.0} ms, işlemci çizimi {cpu.Average():0.0} ms, üçgen {Count(Viewport.RenderInfoType.Visible) / 1000} bin görünen, {Count(Viewport.RenderInfoType.Shadow) / 1000} bin gölge");
            if (_args.TryGetValue("klasor", out string? folder)) await Shoot(folder, $"kalabalik-{(far < 10f ? "yakin" : "uzak")}-{(detail > 0f ? "acik" : "kapali")}");
        }
        GetViewport().MeshLodThreshold = 1f;
    }
}
