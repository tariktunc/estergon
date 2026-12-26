using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace KasabaCephesi;

/// <summary>
/// Sitenin görüntüleri: Kaynak/site/sahneler.json içindeki her sahneyi resimler. Harita değişince yalnız o dosyadaki yerler değişir.
/// Sahnede ya "kamera", "hedef" ve "aci" ya da oyuncunun gözünden bakış için "oyuncu", "yon" ve "silah" (1-3) yazar.
/// Yönler derecedir: 0 kuzey (-z), 90 batı. "gosterge" varsa göstergeler de görünür. --sahne=kapak,silah-nisanci yalnız bu sahneler.
/// </summary>
public partial class Tests
{
    private async Task SitePictures()
    {
        string folder = _args["klasor"];
        string[] only = _args.GetValueOrDefault("sahne", "").Split(',', System.StringSplitOptions.RemoveEmptyEntries);
        var scenes = Json.ParseString(FileAccess.GetFileAsString("res://Kaynak/site/sahneler.json")).AsGodotDictionary<string, Godot.Collections.Dictionary>();

        Match match = _main.StartMatch(new MatchSettings { TeamSize = 8 }, captureMouse: false);
        Silence(match);
        await Until(() => !match.Frozen, 5f);
        CanvasLayer hud = _main.GetChildren().OfType<CanvasLayer>().First();
        Soldier me = match.LocalSoldier!;
        PlayerController player = match.Player!;
        foreach (Label3D tag in match.FindChildren("*", "Label3D", true, false).Cast<Label3D>()) tag.Modulate = tag.OutlineModulate = Colors.Transparent;
        var camera = new Camera3D { PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off, Far = 600f };
        AddChild(camera);

        foreach ((string name, Godot.Collections.Dictionary scene) in scenes)
        {
            if (only.Length > 0 && !only.Contains(name)) continue;
            var people = scene.TryGetValue("askerler", out Variant list) ? list.AsGodotArray<Godot.Collections.Dictionary>() : [];
            var free = new Queue<Soldier>[] { new(match.Soldiers.Where(s => s.Team == Team.Blue && !s.IsLocal)), new(match.Soldiers.Where(s => s.Team == Team.Red)) };
            var row = new List<(Soldier Soldier, SoldierCommand Cmd)>();
            foreach (var one in people)
            {
                Soldier soldier = free[one["takim"].AsString() == "gok" ? 0 : 1].Dequeue();
                soldier.Weapon.Equip((WeaponKind)(one.TryGetValue("silah", out Variant gun) ? gun.AsInt32() - 1 : 0));
                float yaw = Mathf.DegToRad(one["yon"].AsSingle());
                soldier.Spawn(Place(one["yer"]), yaw);
                row.Add((soldier, Pose(one["poz"].AsString()) with { Yaw = yaw, Pitch = Mathf.DegToRad(one.TryGetValue("egim", out Variant pitch) ? pitch.AsSingle() : 0f) }));
            }
            // Sahnede yeri olmayanlar görünmeden üslerinde bekler.
            foreach (Soldier other in free[0].Concat(free[1])) other.Spawn(match.Map.SpawnsOf(other.Team)[0], 0f);
            foreach (Soldier soldier in match.Soldiers) soldier.Model.Visible = row.Any(r => r.Soldier == soldier);

            bool eyes = scene.ContainsKey("oyuncu");
            player.View.Visible = eyes;
            hud.Visible = scene.ContainsKey("gosterge");
            if (eyes)
            {
                player.Camera.MakeCurrent();
                float yaw = Mathf.DegToRad(scene["yon"].AsSingle());
                me.Weapon.Equip((WeaponKind)(scene["silah"].AsInt32() - 1));
                me.Spawn(Place(scene["oyuncu"]), yaw);
                player.OnSpawn(yaw);
                player.Scripted = Pose(scene["poz"].AsString()) with { Yaw = yaw, Pitch = Mathf.DegToRad(scene.TryGetValue("egim", out Variant pitch) ? pitch.AsSingle() : 0f) };
            }
            else
            {
                me.Spawn(match.Map.SpawnsOf(me.Team)[0], 0f);
                camera.Fov = scene["aci"].AsSingle();
                camera.LookAtFromPosition(Place(scene["kamera"]), Place(scene["hedef"]), Vector3.Up);
                camera.MakeCurrent();
            }
            float wait = scene.TryGetValue("bekle", out Variant time) ? time.AsSingle() : 0.6f;
            for (float t = 0f; t < wait; t += 1f / 60f)
            {
                foreach ((Soldier soldier, SoldierCommand cmd) in row) soldier.Cmd = cmd;
                await Ticks(1);
            }
            await Shoot(folder, name);
        }
        camera.QueueFree();

        static Vector3 Place(Variant numbers) => numbers.AsFloat32Array() is var n ? new Vector3(n[0], n[1], n[2]) : default;
        static SoldierCommand Pose(string name) => name switch
        {
            "nisan" => new() { Aim = true },
            "ates" => new() { Aim = true, Fire = true },
            "kalcadan" => new() { Fire = true },
            "egil" => new() { Aim = true, Crouch = true },
            "yuru" => new() { Aim = true, Move = new Vector2(0f, -1f) },
            "kos" => new() { Sprint = true, Move = new Vector2(0f, -1f) },
            _ => default,
        };
    }
}
