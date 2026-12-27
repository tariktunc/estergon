using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Askerin hareketlerini pencere açmadan kare kare dosyaya yazar; Kaynak/asker/film.py bunu resim ve video yapar.
///   --headless --fixed-fps 60 -- --test=film --klasor=C:/...    [--film=kosu,olum1]
/// </summary>
public partial class Tests
{
    // Süre (sn), komut, o anda olan: "vur" can azalır; "onden", "arkadan", "yandan" o yönden vurulup ölür.
    private readonly record struct Act(float Time, SoldierCommand Cmd, string Event = "");

    private static readonly SoldierCommand Aiming = new() { Aim = true };

    private static readonly (string Name, WeaponKind Kind, Act[] Acts)[] Films =
    [
        ("kosu", WeaponKind.Carbine, [new(0.5f, default), new(1.5f, new() { Move = new(0f, -1f) }), new(1.8f, new() { Move = new(0f, -1f), Sprint = true }), new(0.7f, default)]),
        ("yan", WeaponKind.Carbine, [new(0.4f, Aiming), new(1.5f, Aiming with { Move = new(1f, 0f) }), new(1.5f, Aiming with { Move = new(-1f, 0f) }), new(1.2f, Aiming with { Move = new(0f, 1f) }), new(0.4f, Aiming)]),
        ("capraz", WeaponKind.Carbine, [new(1.0f, Aiming with { Move = new(0.7f, -0.7f) }), new(1.0f, new() { Move = new(-0.7f, -0.7f) }), new(1.0f, new() { Move = new(0.7f, 0.7f) })]),
        ("zipla", WeaponKind.Carbine, [new(0.8f, new() { Move = new(0f, -1f) }), new(0.05f, new() { Move = new(0f, -1f), Jump = true }), new(1.5f, new() { Move = new(0f, -1f) }), new(0.4f, default), new(0.05f, new() { Jump = true }), new(1.4f, default)]),
        ("comel", WeaponKind.Carbine, [new(0.4f, Aiming), new(0.9f, Aiming with { Crouch = true }), new(1.5f, new() { Crouch = true, Move = new(0f, -1f) }), new(1.2f, new() { Crouch = true, Move = new(1f, 0f) }), new(0.8f, default)]),
        ("kayma", WeaponKind.Carbine, [new(0.8f, new() { Move = new(0f, -1f), Sprint = true }), new(0.05f, new() { Move = new(0f, -1f), Sprint = true, Slide = true }), new(1.6f, new() { Move = new(0f, -1f) }), new(0.5f, default)]),
        ("ates", WeaponKind.Carbine, [new(0.4f, Aiming), new(0.6f, Aiming with { Fire = true }), new(0.3f, Aiming), new(0.05f, new() { Reload = true }), new(2.9f, default)]),
        ("vurul", WeaponKind.Carbine, [new(0.4f, Aiming), new(0.9f, Aiming, "vur"), new(0.9f, Aiming, "vur")]),
        ("don", WeaponKind.Carbine, [new(0.4f, default), new(1.0f, new() { Yaw = 1.6f }), new(0.8f, new() { Yaw = 1.6f, Pitch = 0.8f }), new(0.8f, new() { Yaw = 1.6f, Pitch = -0.8f })]),
        ("olum1", WeaponKind.Carbine, [new(0.4f, Aiming), new(3.0f, default, "onden")]),
        ("olum2", WeaponKind.Carbine, [new(0.7f, new() { Move = new(0f, -1f) }), new(3.0f, default, "arkadan")]),
        ("olum3", WeaponKind.Carbine, [new(0.4f, Aiming), new(3.0f, default, "yandan")]),
        ("taramali", WeaponKind.Smg, [new(0.6f, default), new(0.8f, Aiming), new(0.8f, new() { Move = new(0f, -1f), Sprint = true }), new(0.05f, new() { Reload = true }), new(3.2f, default)]),
        ("nisanci", WeaponKind.Sniper, [new(0.6f, default), new(0.8f, Aiming), new(0.8f, new() { Move = new(0f, -1f), Sprint = true }), new(0.05f, new() { Reload = true }), new(3.2f, default)]),
        ("tufek", WeaponKind.Rifle, [new(0.6f, default), new(0.6f, Aiming), new(0.05f, new() { Fire = true }), new(0.5f, Aiming), new(0.8f, new() { Move = new(0f, -1f), Sprint = true }), new(0.05f, new() { Reload = true }), new(2.2f, default)]),
        ("pompali", WeaponKind.Shotgun, [new(0.6f, default), new(0.6f, Aiming), new(0.05f, new() { Fire = true }), new(0.5f, Aiming), new(0.8f, new() { Move = new(0f, -1f), Sprint = true }), new(0.05f, new() { Reload = true }), new(2.2f, default)]),
        ("agir", WeaponKind.Lmg, [new(0.6f, default), new(0.6f, Aiming), new(0.05f, new() { Fire = true }), new(0.5f, Aiming), new(0.8f, new() { Move = new(0f, -1f), Sprint = true }), new(0.05f, new() { Reload = true }), new(2.2f, default)]),
        ("tabanca", WeaponKind.Pistol, [new(0.6f, default), new(0.6f, Aiming), new(0.05f, new() { Fire = true }), new(0.5f, Aiming), new(0.8f, new() { Move = new(0f, -1f), Sprint = true }), new(0.05f, new() { Reload = true }), new(2.2f, default)]),
        ("bicak", WeaponKind.Knife, [new(0.6f, default), new(0.6f, Aiming), new(0.05f, new() { Fire = true }), new(0.5f, Aiming), new(0.8f, new() { Move = new(0f, -1f), Sprint = true }), new(0.05f, new() { Reload = true }), new(2.2f, default)]),
    ];

    private async Task Film()
    {
        string[] only = _args.GetValueOrDefault("film", "").Split(',', System.StringSplitOptions.RemoveEmptyEntries);
        (Soldier[] pair, Camera3D _) = await Parade(2);
        // Şehrin üstünde boş bir düzlük: asker duvara takılmaz.
        var ground = new StaticBody3D { CollisionLayer = Layers.World, Position = new Vector3(0f, 80f, 0f) };
        ground.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(90f, 1f, 90f) }, Position = new Vector3(0f, -0.5f, 0f) });
        AddChild(ground);

        using var file = new BinaryWriter(File.Create(_args["klasor"] + "/film.bin"));
        void Put(Transform3D t)
        {
            for (int c = 0; c < 4; c++) { file.Write(t[c].X); file.Write(t[c].Y); file.Write(t[c].Z); }
        }
        void PutMesh(ArrayMesh mesh)
        {
            List<Vector3> points = [];
            for (int s = 0; s < mesh.GetSurfaceCount(); s++)
            {
                var data = mesh.SurfaceGetArrays(s);
                Vector3[] own = data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                int[] order = data[(int)Mesh.ArrayType.Index].AsInt32Array();
                points.AddRange(order.Length > 0 ? order.Select(i => own[i]) : own);
            }
            file.Write(points.Count);
            foreach (Vector3 p in points) { file.Write(p.X); file.Write(p.Y); file.Write(p.Z); }
        }

        var first = pair[0].Model.FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>().First();
        int bones = first.GetBoneCount();
        file.Write(bones);
        for (int b = 0; b < bones; b++) file.Write(first.GetBoneName(b).ToString());
        GunModel[] guns = [GunModel.Of(WeaponKind.Smg), GunModel.Of(WeaponKind.Carbine), GunModel.Of(WeaponKind.Sniper), GunModel.Of(WeaponKind.Rifle), GunModel.Of(WeaponKind.Shotgun), GunModel.Of(WeaponKind.Lmg), GunModel.Of(WeaponKind.Pistol), GunModel.Of(WeaponKind.Knife)];
        foreach (GunModel gun in guns)
        {
            PutMesh(gun.Body);
            PutMesh(gun.Magazine);
            Put(gun.Hold.Right.Frame);
            Put(gun.Hold.Left.Frame);
            Put(gun.Hold.Magazine.Frame);
        }

        foreach ((string name, WeaponKind kind, Act[] acts) in Films)
        {
            if (only.Length > 0 && !only.Contains(name)) continue;
            Soldier s = pair[0];
            var skeleton = s.Model.FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>().First();
            Node3D gun = s.Model.GetNode<Node3D>("Silah"), magazine = gun.GetNode<Node3D>("Sarjor");
            var start = new Vector3(0f, 80.02f, 0f);
            s.Weapon.Equip(kind);
            s.Spawn(start, 0f);
            pair[1].Spawn(start + new Vector3(30f, 0f, 30f), 0f);
            await Ticks(20);
            float total = acts.Sum(a => a.Time);
            int frames = Mathf.RoundToInt(total * 30f), act = -1;
            float until = 0f;
            file.Write(name);
            file.Write(System.Array.FindIndex(guns, g => g.Kind == kind));
            file.Write(frames);
            for (int f = 0; f < frames; f++)
            {
                if (act + 1 < acts.Length && f / 30f >= until - 0.001f)
                {
                    act++;
                    until += acts[act].Time;
                    string what = acts[act].Event;
                    if (what == "vur") s.SetHealth(s.Health - 30f);
                    else if (what.Length > 0) s.Die(s.GlobalPosition + (what == "onden" ? new Vector3(0f, 0f, -5f) : what == "arkadan" ? new Vector3(0f, 0f, 5f) : new Vector3(5f, 0f, 0f)));
                }
                s.Cmd = acts[act].Cmd;
                for (int i = 0; i < 2; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                Transform3D world = skeleton.GlobalTransform with { Origin = s.GetGlobalTransformInterpolated().Origin - new Vector3(0f, 80f, 0f) };
                for (int b = 0; b < bones; b++) Put(world * skeleton.GetBoneGlobalPose(b));
                Transform3D held = new Transform3D(s.Model.GlobalTransform.Basis, world.Origin) * gun.Transform;
                Put(held);
                Put(held * magazine.Transform);
            }
            file.Write(0x4e4f53); // Bölüm sonu
        }
        ground.QueueFree();
    }
}
