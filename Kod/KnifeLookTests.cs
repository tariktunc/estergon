using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Bıçağın biçimleri ve dosyadan gelen bombalar: ağırlıkları, elde ve başkasının elinde değişmeleri, ekrandaki yerleri, kelebeğin açılışı, çekilen pim.
///   -- --test=bicaklar                    ölçüm (--headless olur)
///   -- --test=bicaklar --klasor=C:/...    resimleriyle (pencere ister; yalnız biri: --ad=kelebek)
/// </summary>
public partial class Tests
{
    private async Task KnifeLooks()
    {
        string folder = _args.GetValueOrDefault("klasor", ""), only = _args.GetValueOrDefault("ad", "");
        GameSettings.Fov = 100f;
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false);
        Silence(match);
        await Until(() => !match.Frozen, 5f);
        KnifeWeights();
        foreach (KnifeLook look in Enum.GetValues<KnifeLook>())
            if ((only is "" || KnifeModels.Of(look).Name == only) && (folder == "" || look != KnifeLook.Sungu)) await InHands(match, look, folder);
        foreach (GrenadeKind kind in Enum.GetValues<GrenadeKind>())
            if (only is "" || kind.ToString() == only) await PinPulled(match, kind, folder);
        if (folder != "") await OnStand(match, folder, only);
    }

    private static int Faces(Mesh mesh) => mesh.GetFaces().Length / 3;

    private void KnifeWeights()
    {
        foreach (GunModel knife in KnifeModels.All.Where(k => k.Name != Slap.Name))
        {
            var scene = GD.Load<PackedScene>($"res://Varliklar/silah/{knife.Name}.glb").Instantiate<Node3D>();
            int near = scene.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().Where(p => p.Skin is null).Sum(p => Faces(p.Mesh)), far = Faces(knife.Body);
            scene.Free();
            Check(near is > 1000 and <= 8000 && far is > 100 and <= 1000, $"{knife.Name}: elde {near}, başkasının elinde {far} üçgen");
        }
        Check(KnifeModels.Of(KnifeLook.Tokat) is { Name: Slap.Name } palm && palm.Body.GetSurfaceCount() == 0, "tokatta elde ve başkasının elinde nesne yok");
        foreach (GrenadeKind kind in new[] { GrenadeKind.Frag, GrenadeKind.Fire })
        {
            (int near, int far) = (Faces(GrenadeModels.InHand(kind)) + Faces(GrenadeModels.PinOf(kind)), Faces(GrenadeModels.Of(kind)));
            Check(near <= 8000 && far <= 1000, $"{kind}: elde {near}, dünyada {far} üçgen");
        }
        Check(KnifeModels.Of(KnifeLook.Klasik) == GunModel.Of(WeaponKind.Knife) && KnifeModels.Of(KnifeLook.Sungu) == GunModel.Of(WeaponKind.Knife), "modeli gelmeyen biçim klasik bıçakla görünür");
        Vector2[][] shapes = [.. Enum.GetValues<KnifeLook>().Select(KnifeShapes.Of), KnifeShapes.Of(GrenadeKind.Frag)!, KnifeShapes.Of(GrenadeKind.Fire)!];
        Check(shapes.All(s => Mathf.Abs(s.Max(p => p.X) - 100f) < 0.1f && s.Min(p => p.X) == 0f && Geometry2D.TriangulatePolygon(s).Length > 0), "siluetler 100 genişliğinde ve çizilebilir");
    }

    /// <summary>Biçim maçta değişir: elde yenisi görünür, eskisi bellekten kalkar, başkasının elindeki de değişir.</summary>
    private async Task InHands(Match match, KnifeLook look, string folder)
    {
        Soldier me = match.LocalSoldier!, other = match.Soldiers[1];
        PlayerController player = match.Player!;
        GunModel model = KnifeModels.Of(look);
        const float yaw = -Mathf.Pi / 2f;
        var idle = new SoldierCommand { Yaw = yaw, Slot = HeldSlot.Knife };
        match.Teleport(me, Open, yaw);
        match.Teleport(other, Open + new Vector3(12f, 0f, 1.5f), 0f);
        other.Cmd = new SoldierCommand { Slot = HeldSlot.Knife };
        me.KnifeLook = other.KnifeLook = look;
        player.Scripted = idle;
        if (look == KnifeLook.Tokat)
        {
            await BareHand(player, other, idle, folder);
            return;
        }
        string? NameOf(MeshInstance3D body) => body.Mesh?.SurfaceGetMaterial(0)?.ResourceName;
        MeshInstance3D[] Knives() => [.. player.View.FindChildren("govde", "MeshInstance3D", true, false).Cast<MeshInstance3D>().Where(n => NameOf(n) == "bicak" || KnifeModels.All.Any(k => k.Name == NameOf(n)))];
        MeshInstance3D? Shown() => Knives().FirstOrDefault(n => n.IsVisibleInTree());
        bool Right() => Shown() is { } body && NameOf(body) == model.Name;
        await Until(Right, 5f);
        await Seconds(0.6f);
        Check(Right() && Knives().Length <= 2, $"{look}: elde görünür, kurulu bıçak {Knives().Length}");
        if (!Right()) return;
        Check(other.Model.FindChild("Govde", true, false) is MeshInstance3D held && held.Mesh == model.Body, $"{look}: başkasının elinde de görünür");

        Transform3D view = player.Camera.GlobalTransform.AffineInverse();
        Vector3 tip = view * Shown()!.GlobalTransform * model.Muzzle;
        Vector2 at = new Vector2(tip.X * 9f / 16f, -tip.Y) / -tip.Z / Mathf.Tan(Mathf.DegToRad(GunModel.Fov * 0.5f)) * 50f + Vector2.One * 50f;
        Check(at.DistanceTo(TipPlaces["bicak"]) <= 3f, $"{look}: ucu ekranda yerinde ({at.X:0},{at.Y:0})");
        if (folder != "")
        {
            await Seconds(2f); // Yuva kartları solsun.
            await Shoot(folder, $"{model.Name}-elde");
            for (int i = 1; i <= 2; i++) // Biri sağdan, biri soldan
            {
                player.Scripted = idle with { Fire = true };
                await Seconds(0.12f);
                await Shoot(folder, $"{model.Name}-vurus-{i}");
                player.Scripted = idle;
                await Seconds(0.7f);
            }
        }

        // Çekiş: kelebek kapalı gelir, açılarak kalkar.
        player.Scripted = idle with { Slot = HeldSlot.Main };
        await Seconds(0.5f);
        player.Scripted = idle;
        float folded = 0f;
        if (folder != "") Engine.TimeScale = 0.1;
        await Until(() => me.Held == HeldSlot.Knife, 1f);
        for (int i = 0; i < 24; i++)
        {
            await Ticks(folder == "" ? 1 : 10);
            if (Shown()?.FindChild("agiz", true, false) is Node3D blade) folded = Mathf.Max(folded, blade.Quaternion.AngleTo(Quaternion.Identity));
            if (folder != "" && i % 2 == 1) await Shoot(folder, $"{model.Name}-cekis-{i / 2 + 1}");
        }
        Engine.TimeScale = 1;
        float left = Shown()?.FindChild("agiz", true, false) is Node3D open ? open.Quaternion.AngleTo(Quaternion.Identity) : 0f;
        Check(look == KnifeLook.Kelebek ? folded > 2f && left < 0.01f : folded == 0f, $"{look}: çekilirken ağzı {Mathf.RadToDeg(folded):0}° kapalıdan {Mathf.RadToDeg(left):0}°'ye açılır");
    }

    /// <summary>Tokat: elde bıçak yoktur, tek sağ kol görünür; el savrulurken yer değiştirir, sonra yerine döner. Seçim ağdan da geçer.</summary>
    private async Task BareHand(PlayerController player, Soldier other, SoldierCommand idle, string folder)
    {
        Match match = _main.Match!;
        await Seconds(1.2f);
        MeshInstance3D[] seen = [.. player.View.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().Where(p => p.IsVisibleInTree() && p.Mesh is not (null or QuadMesh))];
        Check(seen.Length > 0 && seen.All(p => p.Skin is not null), $"Tokat: elde bir şey yok, yalnız kol görünür ({seen.Length} parça)");
        Check(other.Model.FindChild("Govde", true, false) is MeshInstance3D held && held.Mesh.GetSurfaceCount() == 0, "Tokat: başkasının eli de boş");
        Skeleton3D bones = seen[0].GetNode<Skeleton3D>(seen[0].Skeleton);
        Vector2 On(string bone)
        {
            if (!IsInstanceValid(bones)) // Yeniden doğan askerin kolu da yeniden kurulur.
            {
                MeshInstance3D arm = player.View.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().First(p => p.IsVisibleInTree() && p.Skin is not null);
                bones = arm.GetNode<Skeleton3D>(arm.Skeleton);
            }
            Vector3 at = player.Camera.GlobalTransform.AffineInverse() * bones.GlobalTransform * bones.GetBoneGlobalPose(bones.FindBone(bone)).Origin;
            return new Vector2(at.X * 9f / 16f, -at.Y) / -at.Z / Mathf.Tan(Mathf.DegToRad(GunModel.Fov * 0.5f)) * 50f + Vector2.One * 50f;
        }
        const string finger = "DEF-f_middle_03_R";
        Vector2 rest = On(finger);
        Check(rest.X is > 52f and < 70f && rest.Y is > 55f and < 75f, $"Tokat: el sağ altta durur ({rest.X:0},{rest.Y:0})");
        await Shoot(folder, $"{Slap.Name}-elde");
        for (int i = 1; i <= 2; i++) // Avuçla sağdan sola, elin tersiyle soldan sağa
        {
            int shots = match.Shots;
            player.Scripted = idle with { Fire = true };
            await Until(() => match.Shots > shots, 1f);
            player.Scripted = idle;
            bool palm = match.LocalSoldier!.Model.FromRight;
            float early = 0f, late = 0f;
            for (int t = 0; t < 14; t++)
            {
                await Ticks(1);
                await Frames(1);
                float x = On(finger).X;
                if (t < 5) early = palm ? Mathf.Max(early, x) : Mathf.Min(t == 0 ? x : early, x);
                else late = t == 5 ? x : palm ? Mathf.Min(late, x) : Mathf.Max(late, x);
            }
            Check(palm ? early > 80f && late < 20f : early < 20f && late > 80f, $"Tokat: {(palm ? "avuç sağdan sola" : "elin tersi soldan sağa")} ekranı geçer ({early:0} -> {late:0})");
            await Seconds(0.7f);
        }
        Check(On(finger).DistanceTo(rest) < 2f, "Tokat: el yerine döner");
        await SlapOnTheMove(match, player, other, idle, () => On(finger).X, folder);

        // Seçim oda sahibine beş baytla, herkese askerin durumuyla gider.
        Loadout mine = GameSettings.Gear with { Blade = (byte)KnifeLook.Tokat };
        var sent = new Snapshot { Time = 1d };
        sent.Soldiers.Add(new Snapshot.Entry(3, true, 80, new SoldierState { Weapon = WeaponKind.Knife, Look = (byte)KnifeLook.Tokat }));
        Check(Snapshot.Read(sent.Write()).Soldiers[0].State.Look == (byte)KnifeLook.Tokat && Loadout.Read(mine.Pack()) == mine, "Tokat: seçim ağdan bozulmadan geçer");
    }

    /// <summary>Tokat dururken, tam hızda, sessiz ilerlerken ve eğilip zıplarken de ekranı boydan boya geçer; resimlerde bir de başkasının tokadı.</summary>
    private async Task SlapOnTheMove(Match match, PlayerController player, Soldier other, SoldierCommand idle, Func<float> finger, string folder)
    {
        Soldier me = match.LocalSoldier!;
        SoldierCommand ahead = idle with { Move = new Vector2(0f, -1f) };
        foreach ((string name, SoldierCommand cmd, bool jump) in new[]
        {
            ("dururken", idle, false), ("hizli", ahead, false), ("sessiz", ahead with { Silent = true }, false), ("egik-zipla", ahead with { Crouch = true }, true),
        })
        {
            match.Teleport(me, Open, idle.Yaw);
            match.Teleport(other, Open + new Vector3(0f, 0f, 3f), idle.Yaw);
            me.KnifeLook = other.KnifeLook = KnifeLook.Tokat; // Doğan asker kendi seçtiği bıçağa döner.
            player.Scripted = other.Cmd = cmd;
            await Seconds(0.7f);
            if (jump)
            {
                player.Scripted = other.Cmd = cmd with { Jump = true };
                await Ticks(2);
                player.Scripted = other.Cmd = cmd;
                await Ticks(6);
            }
            bool right = name switch { "hizli" => me.HorizontalSpeed > 7f && !me.Silent, "sessiz" => me.Silent && me.HorizontalSpeed > 4.5f, "egik-zipla" => me.Crouching && !me.IsOnFloor(), _ => me.HorizontalSpeed < 0.1f };
            float speed = me.HorizontalSpeed;
            int shots = match.Shots;
            player.Scripted = other.Cmd = cmd with { Fire = true };
            await Until(() => match.Shots > shots, 1f);
            player.Scripted = other.Cmd = cmd;
            float low = 100f, high = 0f;
            Camera3D? aside = null;
            if (folder != "") Engine.TimeScale = 0.1; // Resim kaydedilirken el kaçmasın.
            for (int t = 0; t < (folder == "" ? 14 : 24); t++) // Yavaşlatılmış zamanda kareler adım kazandırmaz.
            {
                await Ticks(1);
                await Frames(1);
                float x = finger();
                (low, high) = (Mathf.Min(low, x), Mathf.Max(high, x));
                if (folder == "" || t is not (3 or 6 or 9)) continue;
                await Shoot(folder, $"{Slap.Name}-{name}-{t}");
                match.AddChild(aside = new Camera3D { Fov = 45f });
                aside.GlobalPosition = other.GlobalPosition + new Vector3(3.6f, 1.7f, 2.6f);
                aside.LookAt(other.GlobalPosition + Vector3.Up * 1.1f);
                aside.MakeCurrent();
                await Frames(2);
                await Shoot(folder, $"{Slap.Name}-{name}-{t}-yandan");
                player.Camera.MakeCurrent();
                aside.QueueFree();
                await Frames(1);
            }
            Engine.TimeScale = 1;
            Check(right && low < 20f && high > 80f, $"Tokat {name}: el ekranı geçer ({low:0} - {high:0}, {speed:0.0} m/sn)");
            await Seconds(0.7f);
        }
        player.Scripted = other.Cmd = idle;
    }

    /// <summary>Pim çekilince halkayı tutan elle bombadan ayrılır; savrulunca ikisi de görünmez.</summary>
    private async Task PinPulled(Match match, GrenadeKind kind, string folder)
    {
        Soldier me = match.LocalSoldier!;
        PlayerController player = match.Player!;
        var idle = new SoldierCommand { Yaw = -Mathf.Pi / 2f, Slot = HeldSlot.Bomb };
        match.Teleport(me, Open, idle.Yaw);
        player.Scripted = idle;
        await Until(() => me.Held == HeldSlot.Bomb, 1f);
        while (me.Belt.Selected != kind) me.Belt.Next();
        await Seconds(folder == "" ? 0.5f : 2.6f);
        MeshInstance3D? Part(Mesh mesh) => player.View.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().FirstOrDefault(p => p.Mesh == mesh && p.IsVisibleInTree());
        (Mesh body, Mesh pin) = (GrenadeModels.InHand(kind), GrenadeModels.PinOf(kind));
        float Apart() => Part(pin) is { } ring && Part(body) is { } bomb ? ring.GlobalPosition.DistanceTo(bomb.GlobalPosition) : 0f;
        bool rests = Part(body) is not null && Apart() < 0.001f;
        (float near, float root, float loose) = Hugged(player.View, Part(body)!);
        Check(near < 0.003f && root < 0.003f && loose < 0.01f, $"{kind}: parmaklar gövdeye batmadan sarar (boğumlar {near * 1000f:0.0}, elin içindeki dipleri {root * 1000f:0.0} mm içeride; en uzak parmak ucu {loose * 1000f:0.0} mm açıkta)");
        await Shoot(folder, $"{kind}-elde");
        player.Scripted = idle with { Fire = true };
        if (folder != "") Engine.TimeScale = 0.1; // Resim kaydedilirken hareket kaçmasın.
        float pulled = 0f;
        for (int i = 1; i <= 8; i++)
        {
            await Ticks(folder == "" ? 2 : 20);
            pulled = Mathf.Max(pulled, Apart());
            await Shoot(folder, $"{kind}-pim-{i}");
        }
        Engine.TimeScale = 1;
        await Until(() => me.Belt.Now == GrenadeBelt.Step.Ready, 1f);
        Check(rests && pulled > 0.1f, $"{kind}: pim çekilince {pulled * 100f:0} cm uzaklaşır");
        await Until(() => me.Belt.Time > 0.25f, 1f); // Sol el pimle birlikte çıksın.
        player.Scripted = idle;
        await Until(() => me.Belt.Now == GrenadeBelt.Step.Swing, 1f);
        for (int i = 0; i < 2; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); // Eller ekran yenilenirken yerine konur.
        Check(Part(body) is null && Part(pin) is null, $"{kind}: atılan bomba elde kalmaz");
        await Until(() => match.Grenades is { Flying: 0, Fires: 0, Smokes: 0 }, 20f);
    }

    /// <summary>
    /// Çizilen sağ eldivenden: boğumların ve elin içinde kalan diplerinin bombanın içindeki en derin noktası, bombaya en uzak parmak ucunun açıklığı.
    /// </summary>
    private static (float Near, float Root, float Loose) Hugged(Node view, MeshInstance3D bomb)
    {
        Skeleton3D bones = view.FindChildren("*", "Node3D", true, false).OfType<GrenadeHand>().First().FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>().First();
        Vector3[] faces = bomb.Mesh.GetFaces();
        (float deep, float root) = (0f, 0f);
        var tips = new Dictionary<string, float>();
        foreach ((Vector3 p, string name) in Skinned(bones, bomb.GlobalTransform.AffineInverse() * bones.GlobalTransform).Where((_, i) => i % 2 == 0))
        {
            if (!name.EndsWith("_R") || !(name.Contains("f_") || name.Contains("thumb")) || p.Length() > 0.15f) continue;
            bool inside = Inside(p, faces), tip = name.EndsWith("03_R");
            if (!inside && !tip) continue;
            float near = Away(p, faces);
            if (tip) tips[name] = Mathf.Min(tips.GetValueOrDefault(name, 1f), inside ? 0f : near);
            if (inside && name.EndsWith("01_R")) root = Mathf.Max(root, near);
            else if (inside) deep = Mathf.Max(deep, near);
        }
        return (deep, root, tips.Values.Max());
    }

    /// <summary>Ekranda çizildikleri hâliyle iki kolun üçgen köşeleri ve en çok bağlı oldukları kemik; her üçü bir üçgendir.</summary>
    private static List<(Vector3 At, string Bone)> Skinned(Skeleton3D bones, Transform3D into)
    {
        List<(Vector3, string)> all = [];
        foreach (MeshInstance3D arm in bones.GetParent().FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().Where(m => m.Skin is not null))
        for (int s = 0; s < arm.Mesh.GetSurfaceCount(); s++)
        {
            Godot.Collections.Array data = arm.Mesh.SurfaceGetArrays(s);
            Vector3[] points = data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            int[] joints = data[(int)Mesh.ArrayType.Bones].AsInt32Array();
            float[] weights = data[(int)Mesh.ArrayType.Weights].AsFloat32Array();
            int wide = joints.Length / points.Length;
            string[] names = [.. Enumerable.Range(0, arm.Skin.GetBindCount()).Select(b => arm.Skin.GetBindName(b).ToString())];
            Transform3D[] poses = [.. Enumerable.Range(0, arm.Skin.GetBindCount()).Select(b => into * bones.GetBoneGlobalPose(bones.FindBone(names[b])) * arm.Skin.GetBindPose(b))];
            var made = new (Vector3, string)[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                (Vector3 p, int bone, float most) = (Vector3.Zero, 0, 0f);
                for (int k = i * wide; k < (i + 1) * wide; k++)
                {
                    p += poses[joints[k]] * points[i] * weights[k];
                    if (weights[k] > most) (most, bone) = (weights[k], joints[k]);
                }
                made[i] = (p, names[bone]);
            }
            int[] order = data[(int)Mesh.ArrayType.Index].AsInt32Array();
            all.AddRange(order.Length > 0 ? order.Select(i => made[i]) : made);
        }
        return all;
    }

    /// <summary>Nokta, çevresini saran üçgenlerin açısı tamsa içeridedir.</summary>
    private static bool Inside(Vector3 p, Vector3[] faces)
    {
        float turn = 0f;
        for (int f = 0; f < faces.Length; f += 3)
        {
            (Vector3 a, Vector3 b, Vector3 c) = (faces[f] - p, faces[f + 1] - p, faces[f + 2] - p);
            (float x, float y, float z) = (a.Length(), b.Length(), c.Length());
            turn += 2f * Mathf.Atan2(a.Dot(b.Cross(c)), x * y * z + a.Dot(b) * z + b.Dot(c) * x + c.Dot(a) * y);
        }
        return Mathf.Abs(turn) > Mathf.Tau;
    }

    /// <summary>Noktanın yüzeye uzaklığı.</summary>
    private static float Away(Vector3 p, Vector3[] faces)
    {
        float near = 1f;
        for (int f = 0; f < faces.Length; f += 3) near = Mathf.Min(near, FromTriangle(faces[f] - p, faces[f + 1] - p, faces[f + 2] - p));
        return near;
    }

    /// <summary>Üçgenin başlangıç noktasına uzaklığı.</summary>
    private static float FromTriangle(Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 normal = (b - a).Cross(c - a);
        if (normal.LengthSquared() > 1e-16f && a.Cross(b).Dot(normal) >= 0f && b.Cross(c).Dot(normal) >= 0f && c.Cross(a).Dot(normal) >= 0f) return Mathf.Abs(a.Dot(normal.Normalized()));
        static float Edge(Vector3 p, Vector3 q) => (p + (q - p) * Mathf.Clamp(-p.Dot(q - p) / Mathf.Max((q - p).LengthSquared(), 1e-12f), 0f, 1f)).Length();
        return Mathf.Min(Edge(a, b), Mathf.Min(Edge(b, c), Edge(c, a)));
    }

    /// <summary>Haritanın ışığında, düz bir duvarın önünde tek başına, yandan.</summary>
    private async Task OnStand(Match match, string folder, string only)
    {
        foreach (CanvasLayer layer in GetTree().Root.FindChildren("*", "CanvasLayer", true, false).Cast<CanvasLayer>()) layer.Visible = false;
        match.Player!.View.Visible = false;
        match.Teleport(match.LocalSoldier!, Open + new Vector3(0f, 0f, 20f), 0f);
        var camera = new Camera3D { Fov = 24f, Near = 0.02f, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
        AddChild(camera);
        camera.MakeCurrent();
        var wall = new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(6f, 6f), Material = new StandardMaterial3D { AlbedoColor = new Color("8d8c88"), Roughness = 1f } } };
        AddChild(wall);
        IEnumerable<(string Name, bool Bomb)> all = KnifeModels.All.Where(k => k.Name != Slap.Name).Append(GunModel.Of(WeaponKind.Knife)).Select(k => (k.Name, false)).Concat([("elbombasi", true), ("yanici", true)]);
        foreach ((string name, bool bomb) in all.Where(a => only is "" || a.Name == only))
        {
            var scene = GD.Load<PackedScene>($"res://Varliklar/silah/{name}.glb").Instantiate<Node3D>();
            var box = new Aabb();
            foreach (MeshInstance3D part in scene.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>())
            {
                if (!(part.Visible = part.Skin is null)) continue;
                part.MaterialOverride = GunModel.Build(name);
                box = box.Size == Vector3.Zero ? part.Mesh.GetAabb() : box.Merge(part.Mesh.GetAabb());
            }
            // Eldeki bıçak 64° dik durur; burada yatar. Işık değişmesin diye bakış yönü aynı kalır, öbür yanı için model döner.
            Vector3 middle = Open + new Vector3(0f, 1.6f, 0f), look = new Vector3(-0.75f, 0.2f, 0.65f).Normalized();
            AddChild(scene);
            float far = (bomb ? box.Size.Y * 0.75f : new Vector2(box.Size.Y, box.Size.Z).Length() * 0.6f * 9f / 16f) / Mathf.Tan(Mathf.DegToRad(12f)) + 0.05f;
            camera.LookAtFromPosition(middle + look * far, middle, Vector3.Up);
            wall.GlobalTransform = camera.GlobalTransform.TranslatedLocal(new Vector3(0f, 0f, -far - 0.7f));
            foreach ((string side, Vector3 front) in bomb ? new[] { ("yandan", new Vector3(0.45f, 0f, 1f)), ("arkadan", new Vector3(0.45f, 0f, -1f)) } : [("yandan", Vector3.Right), ("arkadan", Vector3.Left)])
            {
                Basis turn = new Basis(Vector3.Up, Mathf.Atan2(look.X, look.Z) - Mathf.Atan2(front.X, front.Z)) * new Basis(Vector3.Right, bomb ? 0f : Mathf.DegToRad(-64f));
                scene.Transform = new Transform3D(turn, middle - turn * box.GetCenter());
                await Seconds(0.4f);
                await Shoot(folder, $"{name}-{side}");
            }
            scene.QueueFree();
        }
        wall.QueueFree();
        camera.QueueFree();
    }
}
