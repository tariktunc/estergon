using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Askerin gövde duruşu: dik mi, sırtı düz mü, başı omuzlarının üstünde mi, nişanda gözü nişangâhın arkasında mı?
/// --test=durus içinde koşar. Yürüyen ve koşan askerde bütün bir adım boyunca ölçülür. Ölçüler iskelet uzayındadır (+Z ileri).
/// </summary>
public partial class Tests
{
    /// <summary>Bir andaki duruş; açılar derece, uzunluklar cm.</summary>
    /// <param name="Torso">Kalçadan boyun köküne giden çizginin dikeyden öne eğimi.</param>
    /// <param name="Round">Sırtın yuvarlaklığı: göğüs kalçadan ne kadar fazla öne dönük?</param>
    /// <param name="Neck">Boynun göğüsle yaptığı açı.</param>
    /// <param name="Ahead">Kulağın omuz hattının önünde kalışı.</param>
    /// <param name="Closed">Omuzların öne kapanışı: köprücük kemiklerinin rahat duruştan farkı.</param>
    /// <param name="Sight">Sağ gözün nişangâh hattına dik uzaklığı.</param>
    /// <param name="Elbow">Sağ dirseğin gövdeden yana açılışı.</param>
    /// <param name="Reach">Bileklerden uzak kalanın silahtaki yerine uzaklığı.</param>
    /// <param name="Wrist">Sağ elin ön kolla yaptığı açı; LeftWrist sol elinki. Yalnız yazılır, sınırı yoktur.</param>
    /// <param name="Head">Başın yerden yüksekliği.</param>
    private readonly record struct Stance(float Torso, float Round, float Neck, float Ahead, float Closed, float Sight, float Elbow, float Reach, float Head, float Wrist, float LeftWrist);

    // Kulağın ve sağ gözün dinlenme pozundaki yerleri
    private static readonly Vector3 Ear = new(0f, 1.645f, 0.020f), AimEye = new(-0.034f, 1.650f, 0.118f);

    private static Stance StanceOf(Soldier soldier)
    {
        var skeleton = soldier.Model.FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>().First();
        int Bone(string name) => skeleton.FindBone("Bip01 " + name);
        Vector3 At(string name) => skeleton.GetBoneGlobalPose(Bone(name)).Origin;
        // Kemiğin dinlenme pozuna göre yaptığı hareket
        Transform3D Moved(string name) => skeleton.GetBoneGlobalPose(Bone(name)) * skeleton.GetBoneGlobalRest(Bone(name)).AffineInverse();
        static float Tilt(Vector3 up) => Mathf.RadToDeg(Mathf.Atan2(up.Z, up.Y));

        Vector3 spine = At("Neck") - At("Pelvis"), chest = Moved("Spine2").Basis.Y, hips = Moved("Pelvis").Basis.Y, arm = At("R Forearm") - At("R UpperArm");
        float Closing(string side)
        {
            Vector3 way = Moved("Spine2").Basis.Transposed() * (At(side + " UpperArm") - At(side + " Clavicle"));
            Vector3 rest = skeleton.GetBoneGlobalRest(Bone(side + " UpperArm")).Origin - skeleton.GetBoneGlobalRest(Bone(side + " Clavicle")).Origin;
            return Mathf.RadToDeg(Mathf.Atan2(way.Z, Mathf.Abs(way.X)) - Mathf.Atan2(rest.Z, Mathf.Abs(rest.X)));
        }
        // Ön kolun doğrultusuyla elin (bilekten orta parmağın köküne) doğrultusu
        float Kink(string side) => Mathf.RadToDeg((At(side + " Hand") - At(side + " Forearm")).AngleTo(At(side + " Finger2") - At(side + " Hand")));
        GunHold hold = Looks.Model(soldier.Weapon.Kind, soldier.Weapon.Look).Hold;
        Transform3D gun = skeleton.GlobalTransform.AffineInverse() * soldier.Model.GetNode<Node3D>("Silah").GlobalTransform;
        Vector3 sight = gun.AffineInverse() * (Moved("Head") * AimEye) - hold.Eye;
        return new Stance(Tilt(spine), Tilt(chest) - Tilt(hips), Mathf.RadToDeg((At("Head") - At("Neck")).AngleTo(chest)),
            100f * ((Moved("Head") * Ear).Z - (At("L UpperArm").Z + At("R UpperArm").Z) / 2f), (Closing("L") + Closing("R")) / 2f,
            100f * new Vector2(sight.X, sight.Y).Length(), Mathf.RadToDeg(Mathf.Atan2(-arm.X, -arm.Y)),
            100f * Mathf.Max(At("R Hand").DistanceTo(gun * hold.Right.Wrist), At("L Hand").DistanceTo(gun * hold.Left.Wrist)), 100f * At("Head").Y, Kink("R"), Kink("L"));
    }

    // Adı, komutu, gövdenin öne eğiminin sınırları (derece), her silahla mı ölçülür?
    private static readonly (string Name, SoldierCommand Cmd, float Low, float High, bool Every)[] Upright =
    [
        ("hazır", default, 0f, 5f, true),
        ("nişan", new() { Aim = true }, 3f, 6f, true),
        ("nişanla ileri", new() { Aim = true, Move = new(0f, -1f) }, 4f, 8f, false),
        ("nişanla sağa", new() { Aim = true, Move = new(1f, 0f) }, 4f, 8f, false),
        ("nişanla sola", new() { Aim = true, Move = new(-1f, 0f) }, 4f, 8f, false),
        ("nişanla geri", new() { Aim = true, Move = new(0f, 1f) }, 2f, 8f, false),
        ("yürüyüş", new() { Move = new(0f, -1f) }, 4f, 10f, true),
        ("sessiz ilerleme", new() { Move = new(0f, -1f), Silent = true }, 4f, 10f, true),
        ("eğilme", new() { Aim = true, Crouch = true }, 4f, 11f, true),
        ("eğilerek yürüyüş", new() { Crouch = true, Move = new(0f, -1f) }, 8f, 16f, false),
    ];

    private async Task Upstanding(Soldier soldier)
    {
        foreach (GunModel gun in GunModel.All.Where(g => Arsenal.Shown(g.Kind)))
        foreach ((string name, SoldierCommand cmd, float low, float high, bool every) in Upright)
        {
            bool main = gun.Kind == WeaponKind.Carbine, walks = cmd.Move != Vector2.Zero;
            if (!main && !every) continue;
            await Strike([soldier], gun.Kind, "", cmd, 0.7f, street: true);
            Engine.TimeScale = 1;
            List<Stance> seen = [];
            (float Y, string Who) deep = (9f, "");
            float slowest = 99f;
            for (int i = 0; i < (!walks ? 1 : main ? 44 : 12); i++) // 44 kare: bir tam adım
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                seen.Add(StanceOf(soldier));
                slowest = Mathf.Min(slowest, soldier.HorizontalSpeed);
                if (main && i % 2 == 0) deep = Lowest(soldier, deep);
            }
            float Mean(Func<Stance, float> of) => seen.Average(of);
            float Most(Func<Stance, float> of) => seen.Max(of);
            float bob = Most(s => s.Head) - seen.Min(s => s.Head);
            string who = $"{gun.Name}, {name}";
            GD.Print($"duruş {who}: gövde {Mean(s => s.Torso):0.0}°, sırt {Mean(s => s.Round):0.0}°, boyun {Most(s => s.Neck):0.0}°, kulak {Mean(s => s.Ahead):0.0} cm, omuz {Mean(s => s.Closed):0.0}°, göz {Most(s => s.Sight):0.0} cm, dirsek {Mean(s => s.Elbow):0}°, bilek {Mean(s => s.Wrist):0}/{Mean(s => s.LeftWrist):0}°, el {Most(s => s.Reach):0.0} cm, baş {Mean(s => s.Head):0.0} cm, oynama {bob:0.0} cm");
            Check(Mean(s => s.Torso) > low && Most(s => s.Torso) < high + 0.5f, $"{who}: gövde {low:0}-{high:0}° öne eğik ({Mean(s => s.Torso):0.0}°)");
            Check(Most(s => Mathf.Abs(s.Round)) < 6f, $"{who}: sırt düz, eğim kalçadan ({Mean(s => s.Round):0.0}°)");
            Check(Most(s => s.Neck) < 8.5f, $"{who}: boyun göğüsle aynı doğrultuda ({Most(s => s.Neck):0.0}°)");
            Check(Most(s => s.Ahead) < 3.5f, $"{who}: baş omuzların üstünde ({Mean(s => s.Ahead):0.0} cm önde)");
            Check(Mean(s => s.Closed) < 14f, $"{who}: omuzlar açık ({Mean(s => s.Closed):0.0}°)");
            Check(Most(s => s.Reach) < 3f, $"{who}: iki el silahta ({Most(s => s.Reach):0.0} cm)");
            if (cmd.Aim && gun.Kind != WeaponKind.Knife) Check(Most(s => s.Sight) < 1f, $"{who}: göz nişangâhın arkasında ({Most(s => s.Sight):0.0} cm)");
            if (cmd.Aim && Arsenal.Of(gun.Kind).Class is not (GunClass.Knife or GunClass.Pistol)) Check(Mean(s => s.Elbow) is > 10f and < 38f, $"{who}: sağ dirsek gövdeye yakın ({Mean(s => s.Elbow):0}°)");
            if (main && walks) Check(slowest > 0.9f * Pace(cmd), $"{who}: ölçülürken önü açık (en az {slowest:0.0} m/sn, {(soldier.GlobalPosition - Place.Stage).Length():0.0} m)");
            if (main && walks) Check(bob < 3.5f, $"{who}: baş sallanmıyor ({bob:0.0} cm)");
            if (main) Check(deep.Y > -0.03f, $"{who}: ayak ve diz yere batmıyor ({deep.Who} {deep.Y * 100f:0.0} cm)");
        }
        // Yürürken sıçrayan asker adımın neresinde inerse insin ayağı yere gömülmez.
        foreach (int wait in new[] { 0, 5, 10, 15, 20, 25 })
        {
            await Strike([soldier], WeaponKind.Carbine, "", new SoldierCommand { Move = new Vector2(0f, -1f) }, 0.3f);
            Engine.TimeScale = 1;
            await Ticks(wait);
            soldier.Cmd.Jump = true;
            await Ticks(2);
            soldier.Cmd.Jump = false;
            await Until(() => soldier.Grounded, 2f);
            (float Y, string Who) deep = (9f, "");
            for (int i = 0; i < 24; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                if (i % 2 == 0) deep = Lowest(soldier, deep);
            }
            Check(deep.Y > -0.03f, $"{wait}. adımda sıçrayıp inen: ayak yere batmıyor ({deep.Who} {deep.Y * 100f:0.0} cm)");
        }
    }

    /// <summary>Aynı duruşta her karakterin ağının en alçak noktası; dizlikler ve botlar farklı kalınlıktadır.</summary>
    private static (float Y, string Who) Lowest(Soldier soldier, (float Y, string Who) deep) =>
        Estergon.Characters.All.Where(c => c.Ready).Select(c => (Skinned(soldier, BodyMesh(c.Kind)).Min(b => b.Place.Y), c.Name)).Append(deep).Min();
}
