using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Silahın, bıçağın ve bombanın oyuncunun gözünden duruşu: göze uzaklığı, kapladığı alan, ekrana girdiği yer, kollar ve kesik yerler.
/// Ekran kartı gerekmez, görünen üçgenler yazılımla çizilir; yalnız kaydı kısa sürsün diye --headless --fixed-fps 60 ile çalıştırılır.
///   -- --test=elde                             hepsi, bütün hareketleriyle; önce bomba, sonra dört bıçak, sonra silahlar (yalnız kalça: --kisa=1)
///   -- --test=elde --silah=1                   yalnız biri: sıra numarası (5 klasik bıçak) ya da adı: bomba, kelebek, pala, caki
///   -- --test=elde --parca=1/4                 turun dörtte biri; dört parça ayrı ayrı koşulabilir
///   -- --test=elde --klasor=C:/... --fov=100   ölçüm yerine kalça, nişan ve bomba atma resimleri (pencere ister)
/// </summary>
public partial class Tests
{
    /// <summary>Ucun kalçadan dururken ekrandaki yeri (sol üstten yüzde): namlu, bıçak ucu, bombanın tepesi.</summary>
    private static readonly Dictionary<string, Vector2> TipPlaces = new()
    {
        ["karabina"] = new(63f, 66f), ["makineli"] = new(64f, 64f), ["tufek"] = new(62f, 65f), ["agir"] = new(63f, 66f), ["keskin"] = new(61f, 65f),
        ["pompali"] = new(60f, 66f), ["tabanca"] = new(58f, 63f), ["bicak"] = new(58f, 61f), ["bomba"] = new(67f, 61f),
        ["kaplan"] = new(62f, 65f), ["sahin"] = new(63f, 66f), ["baykus"] = new(63f, 66f), ["cakal"] = new(63f, 66f), ["turna"] = new(63f, 66f),
        ["vasak"] = new(62f, 65f), ["lacin"] = new(63f, 66f), ["simsek"] = new(61f, 65f), ["yildirim"] = new(61f, 65f), ["akinci"] = new(62f, 65f),
        ["sipahi"] = new(62f, 65f), ["kocbasi"] = new(60f, 66f), ["gurz"] = new(60f, 66f), ["topuz"] = new(60f, 66f), ["balyemez"] = new(63f, 66f),
        ["mehmetcik"] = new(62f, 65f), ["tufan"] = new(61f, 65f), ["tokmak"] = new(60f, 66f), ["balta"] = new(60f, 66f), ["sesper"] = new(60f, 66f),
        ["tazi"] = new(63f, 66f), ["karakulak"] = new(63f, 66f), ["sahbaz"] = new(58f, 63f), ["balaban"] = new(58f, 63f), ["cavus"] = new(58f, 63f), ["kuzgun"] = new(58f, 63f),
        ["demir"] = new(58f, 63f), ["altipatlar"] = new(58f, 63f), ["ari"] = new(64f, 64f), ["cevik"] = new(64f, 64f), ["golge"] = new(63f, 66f),
    };

    /// <summary>Bıçakların uçtan ağız boyu (metre, modelden ölçüldü). Kolun örttüğü bıçakta yalnız ağız sayılır, kabza zaten elin içindedir.</summary>
    private static readonly Dictionary<string, float> Blades = new() { ["bicak"] = 0.155f, ["kelebek"] = 0.09f, ["pala"] = 0.20f, ["caki"] = 0.085f };

    /// <summary>Ekranda görünenin ölçüsü, hep yüzde: kapladığı alan, sol üstten uzaklık. Cover: sağ kolun örttüğü silah (avucun içindeki kabza sayılmaz: tabancada tetiğin üstüne, bıçakta yalnız ağza bakılır); Aimed: gez ile arpacığın çevresindeki kol; Bottom, Side: silahın alt ve sağ kenardaki yeri; Sleeves: kolların alt kenardaki yeri; Butt: silahın arka ucu ekranda mı.</summary>
    private sealed record Sight(float Gun, float Arms, float Middle, float Hollow, float Top, float Depth, float Cover, float Aimed, Vector2 Bottom, Vector2 Side, Vector2 Sleeves, bool Butt)
    {
        public float All => Gun + Arms;
    }

    /// <summary>Bir ağın üçgenleri ve kemikleri; her karede yeniden okunmaz.</summary>
    private sealed record Shell(Vector3[] Points, int[] Faces, int[] Bones, float[] Weights);

    private static readonly Dictionary<Mesh, Shell[]> Shells = [];

    private static Shell[] Unpack(Mesh mesh)
    {
        if (Shells.TryGetValue(mesh, out Shell[]? made)) return made;
        return Shells[mesh] = [.. Enumerable.Range(0, mesh.GetSurfaceCount()).Select(i =>
        {
            Godot.Collections.Array data = mesh.SurfaceGetArrays(i);
            Vector3[] points = data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            int[] faces = data[(int)Mesh.ArrayType.Index].AsInt32Array();
            return new Shell(points, faces.Length > 0 ? faces : [.. Enumerable.Range(0, points.Length)], data[(int)Mesh.ArrayType.Bones].AsInt32Array(), data[(int)Mesh.ArrayType.Weights].AsFloat32Array());
        })];
    }

    /// <summary>Eldekini ekran kartının çizdiği gibi (kendi görüş açısı ve yakın kesim düzlemiyle) çizip ölçer.</summary>
    private static Sight Look(PlayerController player, int tall = 216, string? picture = null, GunModel? gun = null)
    {
        int wide = tall * 16 / 9;
        var depth = new float[wide * tall];
        var kind = new byte[wide * tall]; // 0 boş, 1 silah, 2 sol kol, 3 sağ kol; +4: arka yüzü, yani içi görünüyor
        var whole = new bool[wide * tall]; // Kolun arkasında kalanıyla birlikte silah
        var butt = new List<Vector3>();
        Array.Fill(depth, float.MaxValue);
        Transform3D view = player.Camera.GlobalTransform.AffineInverse();
        float tan = Mathf.Tan(Mathf.DegToRad(GunModel.Fov * 0.5f)), near = player.Camera.Near;
        Transform3D body = Transform3D.Identity; // Gözden silahın gövdesine
        (Vector3 up, float palm) = (Vector3.Up, float.MinValue); // Gövdede bu yönde bundan geride kalan avucun içindedir.
        if (gun is { Kind: WeaponKind.Knife })
        {
            body = (view * Shown(player).GlobalTransform).AffineInverse();
            up = (gun.Muzzle - gun.Wrist).Normalized();
            palm = up.Dot(gun.Muzzle) - Blades[gun.Name];
        }
        if (gun is not null && Arsenal.Of(gun.Kind).Class == GunClass.Pistol)
        {
            var trigger = player.View.FindChildren("tetik", "MeshInstance3D", true, false).Cast<MeshInstance3D>().First(p => p.IsVisibleInTree());
            body = (view * trigger.GetParent<Node3D>().GlobalTransform).AffineInverse();
            palm = (trigger.Transform * trigger.Mesh.GetAabb()).End.Y;
        }
        foreach (MeshInstance3D part in player.View.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().Where(p => p.IsVisibleInTree() && p.Mesh is not (null or QuadMesh)))
        {
            Transform3D[] moves = [view * part.GlobalTransform];
            bool[] right = [];
            if (part.Skin is { } skin)
            {
                var bones = part.GetNode<Skeleton3D>(part.Skeleton);
                moves = [.. Enumerable.Range(0, skin.GetBindCount()).Select(i => view * bones.GlobalTransform * bones.GetBoneGlobalPose(skin.GetBindName(i) != "" ? bones.FindBone(skin.GetBindName(i)) : skin.GetBindBone(i)) * skin.GetBindPose(i))];
                HashSet<int> arm = [.. GunRig.Side(bones, "R")];
                right = [.. Enumerable.Range(0, skin.GetBindCount()).Select(i => arm.Contains(skin.GetBindName(i) != "" ? bones.FindBone(skin.GetBindName(i)) : skin.GetBindBone(i)))];
            }
            foreach (Shell shell in Unpack(part.Mesh))
            {
                var at = new Vector3[shell.Points.Length];
                int each = shell.Bones.Length / Math.Max(1, at.Length);
                for (int v = 0; v < at.Length; v++)
                    if (part.Skin is null) at[v] = moves[0] * shell.Points[v];
                    else for (int k = v * each; k < (v + 1) * each; k++) if (shell.Weights[k] > 0f) at[v] += moves[shell.Bones[k]] * shell.Points[v] * shell.Weights[k];
                if (part.Skin is null) butt.AddRange(at);
                for (int f = 0; f < shell.Faces.Length; f += 3) Paint(at[shell.Faces[f]], at[shell.Faces[f + 1]], at[shell.Faces[f + 2]], part.Skin is null ? (byte)1 : right[shell.Bones[shell.Faces[f] * each]] ? (byte)3 : (byte)2);
            }
        }

        // Üçgenin göze yakın kesim düzleminin arkasında kalan ucu kesilir.
        void Paint(Vector3 a, Vector3 b, Vector3 c, byte what)
        {
            Vector3[] corners = [a, b, c];
            Span<Vector3> kept = stackalloc Vector3[4];
            int count = 0;
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = corners[i], q = corners[(i + 1) % 3];
                if (-p.Z >= near) kept[count++] = p;
                if (-p.Z >= near != -q.Z >= near) kept[count++] = p.Lerp(q, (-near - p.Z) / (q.Z - p.Z));
            }
            bool counted = what == 1 && up.Dot(body * ((a + b + c) / 3f)) > palm;
            for (int i = 2; i < count; i++) Fill(kept[0], kept[i - 1], kept[i], what, counted);
        }

        void Fill(Vector3 a, Vector3 b, Vector3 c, byte what, bool counted)
        {
            Vector2 On(Vector3 p) => new((p.X / -p.Z / tan * 9f / 16f + 1f) * 0.5f * wide, (1f - p.Y / -p.Z / tan) * 0.5f * tall);
            (Vector2 p, Vector2 q, Vector2 r) = (On(a), On(b), On(c));
            float area = (q - p).Cross(r - p);
            if (Mathf.Abs(area) < 1e-6f) return;
            if (area < 0f) what += 4; // Godot'ta ön yüz ekranda saat yönündedir.
            int left = Math.Max(0, (int)Mathf.Floor(Mathf.Min(p.X, Mathf.Min(q.X, r.X)))), right = Math.Min(wide - 1, (int)Mathf.Ceil(Mathf.Max(p.X, Mathf.Max(q.X, r.X))));
            int top = Math.Max(0, (int)Mathf.Floor(Mathf.Min(p.Y, Mathf.Min(q.Y, r.Y)))), low = Math.Min(tall - 1, (int)Mathf.Ceil(Mathf.Max(p.Y, Mathf.Max(q.Y, r.Y))));
            for (int y = top; y <= low; y++)
            for (int x = left; x <= right; x++)
            {
                var s = new Vector2(x + 0.5f, y + 0.5f);
                float u = (q - s).Cross(r - s) / area, v = (r - s).Cross(p - s) / area, w = 1f - u - v;
                if (u < 0f || v < 0f || w < 0f) continue;
                whole[y * wide + x] |= counted;
                float z = 1f / (u / -a.Z + v / -b.Z + w / -c.Z);
                if (z >= depth[y * wide + x]) continue;
                (depth[y * wide + x], kind[y * wide + x]) = (z, what);
            }
        }

        if (picture is not null)
        {
            var image = Image.CreateEmpty(wide, tall, false, Image.Format.Rgb8);
            for (int i = 0; i < kind.Length; i++)
                image.SetPixel(i % wide, i / wide, kind[i] == 0 ? Colors.White : kind[i] > 4 ? Colors.Red : new Color(kind[i] == 1 ? "3a5f8a" : kind[i] == 2 ? "c08a4a" : "7aa05a").Darkened(Mathf.Clamp(depth[i], 0f, 0.8f)));
            image.SavePng(picture);
        }
        float Share(Func<int, bool> chosen) => 100f * Enumerable.Range(0, kind.Length).Count(chosen) / kind.Length;
        // Nişangâhın çevresi: yarıçapı ekran yüksekliğinin sekizde biri
        float Off(int i) => new Vector2(i % wide + 0.5f - wide * 0.5f, i / wide + 0.5f - tall * 0.5f).Length() / tall;
        bool Middle(int i) => Off(i) < 0.125f;
        float ring = Share(Middle);
        Vector2 Range(IEnumerable<float> places) => places.DefaultIfEmpty(float.NaN).ToArray() is var all ? new Vector2(all.Min(), all.Max()) : default;
        Vector2 Low(bool gun) => Range(Enumerable.Range(0, wide).Where(x => kind[(tall - 1) * wide + x] > 0 && (kind[(tall - 1) * wide + x] & 3) == 1 == gun).Select(x => 100f * x / wide));
        float rear = butt.Select(p => p.Z).DefaultIfEmpty(0f).Max();
        return new Sight(Share(i => (kind[i] & 3) == 1), Share(i => (kind[i] & 3) > 1), 100f * Share(i => kind[i] > 0 && Middle(i)) / ring, Share(i => kind[i] > 4),
            100f * Array.FindIndex(kind, k => k > 0) / wide / tall,
            Enumerable.Range(0, kind.Length).Where(i => (kind[i] & 3) == 1).Select(i => depth[i]).DefaultIfEmpty(0f).Min(),
            100f * Share(i => whole[i] && (kind[i] & 3) == 3) / Mathf.Max(0.01f, Share(i => whole[i])), 100f * Share(i => (kind[i] & 3) > 1 && Off(i) < 0.09f) / Share(i => Off(i) < 0.09f),
            Low(true), Range(Enumerable.Range(0, tall).Where(y => (kind[y * wide + wide - 1] & 3) == 1).Select(y => 100f * y / tall)), Low(false),
            butt.Any(p => p.Z > rear - 0.03f && -p.Z > near && Mathf.Abs(p.X * 9f / 16f) < -p.Z * tan && Mathf.Abs(p.Y) < -p.Z * tan));
    }

    /// <summary>Elde görünen silahın gövdesi; dört bıçağın türü aynı olduğundan türün adıyla aranmaz.</summary>
    private static MeshInstance3D Shown(PlayerController player) => player.View.FindChildren("govde", "MeshInstance3D", true, false).Cast<MeshInstance3D>().First(body => body.IsVisibleInTree());

    /// <summary>Gövdenin de kolların da içinde olduğu sahne.</summary>
    private static Node3D SceneOf(Node3D body)
    {
        while (body.FindChildren("*", "Skeleton3D", true, false).Count == 0) body = body.GetParent<Node3D>();
        return body;
    }

    /// <summary>Dirseğin açısı (derece): 180 dümdüz uzanmış kol.</summary>
    private static float Bend(Node3D scene, string side)
    {
        var bones = scene.FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>().First();
        Vector3 At(string bone) => bones.GetBoneGlobalPose(bones.FindBone($"DEF-{bone}_{side}")).Origin;
        return Mathf.RadToDeg((At("upper_arm") - At("forearm")).AngleTo(At("hand") - At("forearm")));
    }

    /// <summary>Elin ön kola göre açıları (derece): X bükülme, Y ön kolun ekseninde burulma; 0 modelin düz duruşu.</summary>
    private static Vector2 Wrist(Node3D scene, string side)
    {
        MeshInstance3D arms = scene.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().First(m => m.Skin is not null);
        var bones = arms.GetNode<Skeleton3D>(arms.Skeleton);
        // Kemiğin çıplak ağa göre dönüşü
        Quaternion Turned(string bone)
        {
            int at = bones.FindBone($"DEF-{bone}_{side}");
            int bind = Enumerable.Range(0, arms.Skin.GetBindCount()).First(i => arms.Skin.GetBindName(i) == bones.GetBoneName(at) || arms.Skin.GetBindBone(i) == at);
            return (bones.GetBoneGlobalPose(at) * arms.Skin.GetBindPose(bind)).Basis.GetRotationQuaternion();
        }
        Quaternion hand = Turned("forearm").Inverse() * Turned("hand");
        Transform3D Bare(string bone) => bones.GetBoneGlobalPose(bones.FindBone($"DEF-{bone}_{side}"));
        Vector3 axis = new Basis(Turned("forearm").Inverse()) * (Bare("hand").Origin - Bare("forearm").Origin).Normalized(), moved = new Basis(hand) * axis;
        Quaternion twist = Rig.Shortest(moved, axis).GetRotationQuaternion() * hand;
        return new Vector2(Mathf.RadToDeg(axis.AngleTo(moved)), Mathf.RadToDeg(2f * Mathf.Acos(Mathf.Min(1f, Mathf.Abs(twist.W)))));
    }

    private async Task Hold()
    {
        string folder = _args.GetValueOrDefault("klasor", "");
        string only = _args.GetValueOrDefault("silah", "");
        GameSettings.Fov = float.Parse(_args.GetValueOrDefault("fov", "100"));
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 1, TimeLimit = 36000f }, captureMouse: false); // Bütün tur on dakikayı aşar.
        Silence(match);
        await Until(() => !match.Frozen, 5f);
        int[] part = [.. _args.GetValueOrDefault("parca", "1/1").Split('/').Select(int.Parse)];
        GunModel?[] all = [null, GunModel.Of(WeaponKind.Knife), .. KnifeModels.All.Where(k => k.Name != Slap.Name), .. GunModel.All.Where(gun => gun.Kind != WeaponKind.Knife)];
        for (int i = 0; i < all.Length; i++)
        {
            string name = all[i]?.Name ?? "bomba", number = $"{Array.IndexOf(GunModel.All, all[i]) + 1}"; // Üç bıçağın numarası yok: 0
            if (only == "" ? i % part[1] == part[0] - 1 && (all[i] is not { } gun || Arsenal.Shown(gun.Kind)) : // Modeli gelmeyen gizli silahlar yalnız adıyla ya da numarasıyla ölçülür.
                only == name || (only == number && only != "0")) await Held(match, all[i], folder);
        }
    }

    /// <summary>Birini (null: bomba) eline alıp kalçadan ve nişandan bakar, sonra bütün hareketlerini gezer.</summary>
    private async Task Held(Match match, GunModel? gun, string folder)
    {
        Soldier me = match.LocalSoldier!;
        PlayerController player = match.Player!;
        string name = gun?.Name ?? "bomba";
        const float yaw = -Mathf.Pi / 2f;
        me.Belt.Refill();
        var idle = new SoldierCommand { Yaw = yaw, Slot = gun is null ? HeldSlot.Bomb : Give(me, gun.Kind) };
        void Restart(SoldierCommand cmd)
        {
            if (gun is not null) Give(me, gun.Kind);
            me.Spawn(Open, yaw);
            if (gun is { Kind: WeaponKind.Knife }) me.KnifeLook = Enum.GetValues<KnifeLook>().First(look => KnifeModels.Of(look) == gun); // Doğan asker ayarlardaki bıçağı taşır.
            me.Belt.Refill();
            player.OnSpawn(yaw);
            player.Scripted = cmd;
        }
        Restart(idle);
        // Ağır dosyalı silah arka planda yüklenir, o sırada eskisi elde kalır. Yükleme gerçek süreyle ölçülür: hızlandırılmış oyunun saniyesi ondan kısadır.
        ulong asked = Time.GetTicksMsec();
        bool There() => player.View.FindChildren("*", "AnimationPlayer", true, false).Select(n => n.GetParent()).OfType<Node3D>().Any(n => n.IsVisibleInTree() && n.Name == gun!.Kind.ToString());
        while (gun is not null && !There() && Time.GetTicksMsec() - asked < 10_000) await Ticks(1);
        if (gun is { Light: true }) Check(There(), $"{name}: dosyaları yüklendi, elde ({Time.GetTicksMsec() - asked} ms)");
        await Seconds(2f);
        if (DisplayServer.GetName() != "headless")
        {
            await Seconds(1.5f); // Yuva kartları solsun.
            await Shoot(folder, $"{name}-kalca");
            for (int i = 1; gun is null && i < GrenadeRules.Kinds; i++)
            {
                me.Belt.Next();
                await Seconds(0.5f);
                await Shoot(folder, $"{name}-kalca-{i + 1}");
            }
            for (int i = 1; gun is null && i <= 5; i++) // Pim, bekleyiş, savruluş
            {
                player.Scripted = idle with { Fire = i <= 3 };
                if (i == 4) await Until(() => me.Belt.Now == GrenadeBelt.Step.Swing, 1f);
                else await Seconds(i == 3 ? 0.3f : 0.07f);
                await Shoot(folder, $"{name}-atis-{i}");
            }
            if (gun is null or { Kind: WeaponKind.Knife } || _args.ContainsKey("kisa")) return;
            player.Scripted = idle with { Aim = true };
            await Seconds(1.2f);
            await Shoot(folder, $"{name}-nisan");
            return;
        }

        Sight hip = Look(player, 540, folder.Length > 0 ? $"{folder}/{name}.png" : null, gun);
        Node3D scene = gun is null ? player.View.FindChildren("*", "Node3D", true, false).OfType<GrenadeHand>().First() : SceneOf(Shown(player));
        Transform3D view = player.Camera.GlobalTransform.AffineInverse();
        var skeleton = scene.FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>().First();
        Vector3 Bone(string bone) => view * skeleton.GlobalTransform * skeleton.GetBoneGlobalPose(skeleton.FindBone(bone)).Origin;
        Vector2 On(Vector3 at) => new Vector2(at.X * 9f / 16f, -at.Y) / -at.Z / Mathf.Tan(Mathf.DegToRad(GunModel.Fov * 0.5f)) * 50f + Vector2.One * 50f;
        string Hand(string side) => On((Bone($"DEF-hand_{side}") + Bone($"DEF-f_middle_01_{side}")) * 0.5f) is var at ? $"{at.X:0},{at.Y:0}" : "";
        Node3D body = gun is null ? scene : Shown(player); // Kollar gövdenin altında olabilir: sahnenin içinde gövde aranmaz.
        MeshInstance3D? bomb = gun is null ? scene.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().First(m => m.IsVisibleInTree() && m.Skin is null && m.Mesh is not null) : null;
        Vector3 tipAt = gun is null ? view * bomb!.GlobalTransform * (bomb.Mesh.GetAabb() is var box ? box.GetCenter() with { Y = box.End.Y } : default) : view * body.GlobalTransform * gun.Muzzle;
        Vector3 rootAt = gun is null ? view * bomb!.GlobalTransform * bomb.Mesh.GetAabb().GetCenter() : view * body.GlobalTransform * (gun.Kind == WeaponKind.Knife ? gun.Wrist : gun.Wrist with { Y = gun.Muzzle.Y });
        (Vector2 tip, Vector2 root) = (On(tipAt), On(rootAt));
        GD.Print($"  {name,-9} uç {tip.X:0},{tip.Y:0} dip {root.X:0},{root.Y:0} sol el {Hand("L")} sağ el {Hand("R")} | eğim {Mathf.RadToDeg(Mathf.Atan2((root.Y - tip.Y) * 9f, (root.X - tip.X) * 16f)):0}°, üst sınır y {hip.Top:0} | alt kenar x {hip.Bottom.X:0}-{hip.Bottom.Y:0}, sağ kenar y {hip.Side.X:0}-{hip.Side.Y:0}, kollar x {hip.Sleeves.X:0}-{hip.Sleeves.Y:0} | alan %{hip.All:0.0} (silah {hip.Gun:0.0}), orta %{hip.Middle:0.0}, iç yüz %{hip.Hollow:0.00}, sağ kolun örttüğü silah %{hip.Cover:0} | bilek {-Bone("DEF-hand_R").Z * 100f:0} cm, en yakın {hip.Depth * 100f:0} cm | dirsek sağ {Bend(scene, "R"):0}°, sol {Bend(scene, "L"):0}°");
        bool stocked = gun is not null && Arsenal.Of(gun.Kind).Class is not (GunClass.Pistol or GunClass.Knife);
        float room = stocked ? 22f : 14f;
        Check(tip.DistanceTo(TipPlaces[gun is { Kind: WeaponKind.Knife } ? "bicak" : name]) <= 3f, $"{name}: ucu ekranda yerinde ({tip.X:0},{tip.Y:0})");
        Check(hip.Top >= 51f && hip.Middle < 0.5f && hip.All < room, $"{name}: ekranın ortası açık (üst sınır y {hip.Top:0}, alan %{hip.All:0.0})");
        Check(Bend(scene, "R") < 150f && Bend(scene, "L") < 150f, $"{name}: dirsekler bükük");
        Check(hip.Cover < 15f, $"{name}: sağ kol silahı örtmüyor (%{hip.Cover:0})");
        if (stocked) Check(!hip.Butt, $"{name}: dipçiğin arkası ekranın dışında");
        Vector2 wrist = Wrist(scene, "R");
        Check(wrist.X < 60f && wrist.Y < 80f, $"{name}: sağ bilek insan sınırında (bükülme {wrist.X:0}°, burulma {wrist.Y:0}°)");
        if (_args.ContainsKey("kisa")) return;

        async Task Watch(string move, SoldierCommand cmd, float seconds)
        {
            player.Scripted = cmd;
            var (hollow, most, middle) = ((Share: 0f, At: 0f), 0f, 0f);
            for (float t = 0f; t < seconds; t += 4f / 60f)
            {
                await Ticks(4);
                Sight now = Look(player);
                if (now.Hollow > hollow.Share)
                {
                    hollow = (now.Hollow, t);
                    if (folder.Length > 0) Look(player, 540, $"{folder}/{name}-{move}.png");
                }
                (most, middle) = (Mathf.Max(most, now.All), Mathf.Max(middle, now.Middle));
            }
            Check(hollow.Share < 0.1f && (most < 25f || cmd.Aim), $"{name}, {move}: kesik yer görünmüyor, ekran dolmuyor");
            GD.Print($"      {move,-10} en çok kaplanan %{most,4:0.0}, orta %{middle,5:0.0}, iç yüz %{hollow.Share,4:0.00} ({hollow.At:0.0}. sn)");
        }
        await Watch("yuru", idle with { Move = new Vector2(1f, 0f) }, 1.2f);
        await Watch("kos", idle with { Move = new Vector2(0f, -1f) }, 1.4f);
        Restart(idle);
        await Watch("cek", idle, 1.2f);
        if (gun is null)
        {
            await Watch("at", idle with { Fire = true }, 0.8f);
            await Watch("birak", idle, 1f);
            return;
        }
        await Watch("ates", idle with { Fire = true }, gun.Kind == WeaponKind.Knife ? 1.2f : 0.3f);
        if (gun.Kind == WeaponKind.Knife) return;
        await Watch("doldur", idle with { Reload = true }, me.Weapon.Spec.ReloadTime + 0.2f);
        Restart(idle);
        await Seconds(1f);
        await Watch("nisana", idle with { Aim = true }, 0.5f);
        await Seconds(0.5f);
        Sight aimed = Look(player, 540, folder.Length > 0 ? $"{folder}/{name}-nisan.png" : null, gun);
        Check(aimed.Cover < 15f && aimed.Aimed == 0f, $"{name}: nişanda kollar silahı ve nişangâhı örtmüyor (silah %{aimed.Cover:0}, nişangâh %{aimed.Aimed:0.0})");
        player.Scripted = idle with { Fire = true };
        await Until(() => me.Weapon.Reloading, 20f);
        await Watch("bos", idle, me.Weapon.Spec.ReloadTime + 0.1f);
    }
}
