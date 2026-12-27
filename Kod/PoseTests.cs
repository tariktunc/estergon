using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Kayma, sıçrama ve iniş duruşlarını pencere açmadan ölçer; iki takımın dört kıyafetine de bakar.
///   -- --test=durus                    ayaklar, kalça, baş ve silahı tutan eller yerinde mi?
///   -- --test=durus --klasor=C:/...    ayrıca pozlu ağları yazar (Kaynak/asker_resim.py bunları resme çevirir)
/// </summary>
public partial class Tests
{
    // Adı, komutu, komuttan sonra beklenen süre (fizik adımı), zıplasın mı?
    private static readonly (string Name, SoldierCommand Cmd, int Wait, bool Jump)[] Moves =
    [
        ("hazir", default, 45, false),
        ("nisan", new SoldierCommand { Aim = true }, 45, false),
        ("kosu", new SoldierCommand { Move = new Vector2(0f, -1f), Sprint = true }, 40, false),
        ("egil", new SoldierCommand { Aim = true, Crouch = true }, 45, false),
        ("kayma", new SoldierCommand { Move = new Vector2(0f, -1f), Slide = true }, 24, false),
        ("kayma-nisan", new SoldierCommand { Move = new Vector2(0f, -1f), Slide = true, Aim = true }, 24, false),
        ("kayma-yan", new SoldierCommand { Move = new Vector2(1f, 0f), Slide = true }, 24, false),
        ("havada", new SoldierCommand { Move = new Vector2(0f, -1f) }, 16, true),
        ("dusus", new SoldierCommand { Move = new Vector2(0f, -1f) }, 40, true),
        ("inis", new SoldierCommand { Move = new Vector2(0f, -1f) }, 0, true),
        ("olum", default, 60, false),
    ];

    private async Task Stances()
    {
        (Soldier[] pair, Camera3D _) = await Parade(2);
        foreach ((string name, SoldierCommand cmd, int wait, bool jump) in Moves)
        {
            await Strike(pair, WeaponKind.Carbine, "", cmd with { Slide = false }, 0.4f);
            Engine.TimeScale = 1;
            if (cmd.Slide) foreach (Soldier s in pair) s.Cmd.Slide = true;
            if (jump) foreach (Soldier s in pair) s.Cmd.Jump = true;
            if (name == "olum") foreach (Soldier s in pair) s.Die(s.GlobalPosition + Vector3.Right * 5f);
            await Ticks(2);
            foreach (Soldier s in pair) s.Cmd.Slide = s.Cmd.Jump = false;
            await Ticks(wait);
            if (name == "inis")
            {
                await Until(() => pair[0].Grounded, 2f);
                await Ticks(5);
            }
            bool sliding = pair[0].Sliding, grounded = pair[0].Grounded;
            Engine.TimeScale = 0;
            await Ticks(3);
            foreach (Soldier s in pair) Measure(s, name, cmd.Slide, sliding, grounded);
            Engine.TimeScale = 1;
        }
        await Upstanding(pair[0]);

        Material Worn(Team team, int look)
        {
            Node3D body = Assets.CreateSoldier(team, out Skeleton3D skeleton, look);
            Material worn = skeleton.GetChildren().OfType<MeshInstance3D>().First().MaterialOverride;
            body.Free();
            return worn;
        }
        Material[] all = [.. new[] { Team.Blue, Team.Red }.SelectMany(t => Enumerable.Range(0, Assets.Looks).Select(l => Worn(t, l)))];
        Check(all.Distinct().Count() == 2 * Assets.Looks, "her takımın kıyafetleri birbirinden ayrı");
        Check(Worn(Team.Red, 1) == all[Assets.Looks + 1], "aynı kıyafeti giyenler malzemeyi paylaşır");
    }

    private static Mesh BodyMesh(CharacterKind kind)
    {
        Node3D body = Assets.CreateSoldier(Team.Blue, kind, out Skeleton3D skeleton, 0);
        Mesh mesh = skeleton.GetChildren().OfType<MeshInstance3D>().First().Mesh;
        body.Free();
        return mesh;
    }

    /// <summary>Bir askerin duruşunu ölçer; --klasor verilirse pozlu ağını dosyaya yazar.</summary>
    private void Measure(Soldier soldier, string name, bool slide, bool sliding, bool grounded)
    {
        string team = soldier.Team == Team.Blue ? "mavi" : "kirmizi", who = $"{name} ({team})";
        var skeleton = soldier.Model.FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>().First();
        Vector3 Bone(string bone) => skeleton.GetBoneGlobalPose(skeleton.FindBone("Bip01 " + bone)).Origin;
        Vector3 left = Bone("L Foot"), right = Bone("R Foot"), hip = Bone("Pelvis"), head = Bone("Head");
        (string, Vector3 Place)[] body = [.. Skinned(soldier)];
        float low = body.Min(b => b.Place.Y), high = body.Max(b => b.Place.Y);
        GD.Print($"durus {who}: kalça {hip.Y:0.00}, sol ayak {left.Y:0.00}/{left.Z:0.00}, sağ ayak {right.Y:0.00}/{right.Z:0.00}, baş {head.Y:0.00}/{head.Z:0.00}, gövde {low:0.00}-{high:0.00} m, yukarıda {soldier.GlobalPosition.Y:0.00}, hız {soldier.HorizontalSpeed:0.0}, yer {soldier.GlobalPosition.X:0.0} {soldier.GlobalPosition.Z:0.0}");
        if (name != "olum")
        {
            GunHold hold = Looks.Model(soldier.Weapon.Kind, soldier.Weapon.Look).Hold;
            Transform3D gun = skeleton.GlobalTransform.AffineInverse() * soldier.Model.GetNode<Node3D>("Silah").GlobalTransform;
            float off = Mathf.Max(Bone("R Hand").DistanceTo(gun * hold.Right.Wrist), Bone("L Hand").DistanceTo(gun * hold.Left.Wrist));
            Check(off < 0.03f, $"{who}: iki el silahta ({off * 100f:0.0} cm)");
        }
        if (slide)
        {
            Check(sliding, $"{who}: ölçülürken kayıyor");
            Check(hip.Y < 0.42f && left.Y < 0.2f && right.Y < 0.2f, $"{who}: kalça yere yakın, ayaklar yerde");
            Check(new Vector2(left.X - hip.X, left.Z - hip.Z).Length() > 0.6f && new Vector2(right.X - hip.X, right.Z - hip.Z).Length() < 0.4f, $"{who}: bir bacak önde, öbürü altında");
            // Askerler hangi karakterle doğmuş olursa olsun hepsinin gövdesi aynı pozda ölçülür.
            foreach (Characters.Look look in Estergon.Characters.All.Where(c => c.Ready))
            {
                (string Bone, Vector3 Place)[] worn = [.. Skinned(soldier, BodyMesh(look.Kind))];
                (string bone, Vector3 deep) = worn.MinBy(b => b.Place.Y);
                (low, high) = (deep.Y, worn.Max(b => b.Place.Y));
                Check(low > -0.06f && high < Soldier.CrouchHeight + 0.06f, $"{who} {look.Name}: yere batmıyor, vuruş kutusundan yukarı taşmıyor ({low * 100f:0.0} cm {bone}, {high:0.00} m)");
            }
        }
        if (name is "havada" or "dusus")
        {
            Check(!grounded, $"{who}: ölçülürken havada");
            Check(left.Y > 0.14f && right.Y > 0.14f, $"{who}: ayaklar toplandı");
        }
        if (name == "inis") Check(low > -0.06f && hip.Y < 0.92f, $"{who}: dizler yaylanıyor, yere batmıyor");
        if (_args.TryGetValue("klasor", out string? folder)) Export(soldier, $"{folder}/{name}-{team}.ag");
    }

    /// <summary>Askerin ve silahının o anki ağı: köşe, normal, doku yeri, üçgen, pozsuz köşe; ardından silahın köşeleri ve üçgenleri.</summary>
    private static void Export(Soldier soldier, string path)
    {
        var skeleton = soldier.Model.FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>().First();
        MeshInstance3D body = skeleton.GetChildren().OfType<MeshInstance3D>().First();
        Skin skin = body.Skin;
        var turn = new Transform3D(new Basis(Vector3.Up, Mathf.Pi), Vector3.Zero); // İleri: -Z
        Transform3D[] move = [.. Enumerable.Range(0, skin.GetBindCount()).Select(i => turn * skeleton.GetBoneGlobalPose(skeleton.FindBone(skin.GetBindName(i))) * skin.GetBindPose(i))];
        var arrays = body.Mesh.SurfaceGetArrays(0);
        Vector3[] places = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array(), normals = arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
        int[] bones = arrays[(int)Mesh.ArrayType.Bones].AsInt32Array();
        float[] weights = arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array();
        int each = bones.Length / places.Length;
        using var file = new BinaryWriter(File.Create(path));
        void Put(IReadOnlyList<Vector3> list)
        {
            foreach (Vector3 v in list) { file.Write(v.X); file.Write(v.Y); file.Write(v.Z); }
        }
        var place = new Vector3[places.Length];
        var normal = new Vector3[places.Length];
        for (int v = 0; v < places.Length; v++)
        for (int k = v * each; k < (v + 1) * each; k++)
        {
            place[v] += move[bones[k]] * places[v] * weights[k];
            normal[v] += move[bones[k]].Basis * normals[v] * weights[k];
        }
        int[] faces = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
        file.Write(places.Length);
        file.Write(faces.Length / 3);
        Put(place);
        Put(normal);
        foreach (Vector2 uv in arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array()) { file.Write(uv.X); file.Write(uv.Y); }
        foreach (int i in faces) file.Write(i);
        Put(places);

        Node3D gun = soldier.Model.GetNode<Node3D>("Silah");
        List<Vector3> points = [];
        List<int> corners = [];
        foreach (MeshInstance3D part in gun.GetChildren().OfType<MeshInstance3D>())
            for (int s = 0; s < (part.Mesh?.GetSurfaceCount() ?? 0); s++)
            {
                var data = part.Mesh!.SurfaceGetArrays(s);
                int from = points.Count;
                Vector3[] own = data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                points.AddRange(own.Select(p => gun.Transform * part.Transform * p));
                int[] order = data[(int)Mesh.ArrayType.Index].AsInt32Array();
                corners.AddRange((order.Length > 0 ? order : [.. Enumerable.Range(0, own.Length)]).Select(i => i + from));
            }
        file.Write(points.Count);
        file.Write(corners.Count / 3);
        Put(points);
        foreach (int i in corners) file.Write(i);
    }
}
