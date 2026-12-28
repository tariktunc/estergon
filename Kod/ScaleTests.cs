using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Askerin ölçeği ve haritanın ona uyması.
///   -- --test=olcek   boy, göz, kafa bölgesi, model, zıplama; doğuş yerleri, yollar, geçitlerin yüksekliği ve siperlerin boyu
/// Sınırlar Soldier.Scale ile Measures'tan okunur. Siper çizelgesi her haritanın kendisinindir (TestPlaces.cs).
/// </summary>
public partial class Tests
{
    private async Task Proportions()
    {
        SpeedUp(8);
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.Conquest, TeamSize = 1 }, captureMouse: false);
        Silence(match);
        await Until(() => !match.Frozen, 5f);
        Unmarked(match);
        await Body(match);
        Places(match);
        Passages(match);
        await Covers(match);
    }

    // ---------------------------------------------------------------- Asker

    private async Task Body(Match match)
    {
        const float k = Soldier.Scale, east = -Mathf.Pi / 2f;
        Soldier me = match.LocalSoldier!, enemy = match.Soldiers[1];
        PlayerController player = match.Player!;
        Near(Soldier.StandHeight, 1.8f * k, 0.001f, "ayakta boy");
        me.Spawn(Open, east);
        player.OnSpawn(east);
        player.Scripted = new SoldierCommand { Yaw = east };
        enemy.Spawn(Open + new Vector3(6f, 0f, 0f), -east);
        await Ticks(110); // Doğuş koruması bitsin.
        Near(me.EyeHeight, 1.63f * k, 0.001f, "ayakta göz yüksekliği");
        Near(player.Camera.GlobalPosition.Y - me.GlobalPosition.Y, me.EyeHeight, 0.03f, "kamera gözün yerinde");

        // Botun karakteri rastgeledir: hepsi sırayla giyilir ki hiçbiri şansa kalmasın.
        foreach (Characters.Look look in Estergon.Characters.All.Where(c => c.Ready))
        {
            enemy.Look = look.Kind;
            enemy.Spawn(Open + new Vector3(6f, 0f, 0f), -east);
            await Ticks(50);
            float top = Skinned(enemy).Max(p => p.Place.Y);
            Check(enemy.Model.Look == look.Kind && Mathf.Abs(top - Soldier.StandHeight) < 0.1f * k, $"{look.Name}: modelin tepesi vuruş kapsülünün tepesinde ({top:0.00} m, kapsül {Soldier.StandHeight:0.00} m)");
        }
        await Ticks(110); // Yeniden doğdu: koruması yine bitsin.
        Near(enemy.Model.GlobalBasis.Scale.Y, k, 0.001f, "model ölçeği");
        Near(player.View.GlobalBasis.Scale.Y, 1f, 0.001f, "eldeki silahın ekrandaki boyu değişmez");

        // Kafa sınırının 5 cm üstü kafa, 5 cm altı gövdedir; kapsülün 5 cm üstü boşluktur.
        async Task<float> Hit(float height)
        {
            await Until(() => enemy.Health >= Soldier.MaxHealth && !me.Weapon.Reloading, 12f);
            Vector3 to = enemy.GlobalPosition + Vector3.Up * height - me.EyePosition;
            var aim = new SoldierCommand { Yaw = Mathf.Atan2(-to.X, -to.Z), Pitch = Mathf.Atan2(to.Y, new Vector2(to.X, to.Z).Length()), Aim = true };
            player.Scripted = aim;
            await Ticks(40);
            player.Scripted = aim with { Fire = true };
            await Ticks(1);
            player.Scripted = aim;
            await Ticks(3);
            return Soldier.MaxHealth - enemy.Health;
        }
        WeaponSpec gun = me.Weapon.Spec;
        float line = Soldier.StandHeight - Soldier.HeadSize;
        Near(await Hit(line + 0.05f), gun.Damage(6f, true), 1f, "kafa bölgesinin altı kafa sayılır");
        Near(await Hit(line - 0.05f), gun.Damage(6f, false), 1f, "hemen altı gövde sayılır");
        Near(await Hit(Soldier.StandHeight + 0.05f), 0f, 0.1f, "başın üstünden geçen mermi değmez");

        player.Scripted = new SoldierCommand { Yaw = east };
        await Ticks(30);
        float ground = me.GlobalPosition.Y, peak = ground;
        int air = 0;
        player.Scripted = new SoldierCommand { Yaw = east, Jump = true };
        await Ticks(2);
        player.Scripted = new SoldierCommand { Yaw = east };
        for (int i = 0; i < 90; i++)
        {
            await Ticks(1);
            peak = Mathf.Max(peak, me.GlobalPosition.Y);
            if (!me.IsOnFloor()) air++;
        }
        Near(peak - ground, 0.98f * k, 0.06f, "zıplama boyla aynı oranda yükselir (m)");
        Near(air / 60f, 0.77f, 0.06f, "havada kalma süresi değişmez (sn)");

        player.Scripted = new SoldierCommand { Yaw = east, Crouch = true };
        await Ticks(60);
        Near(me.EyeHeight, 1.08f * k, 0.001f, "eğilince göz yüksekliği");
        player.Scripted = new SoldierCommand { Yaw = east };
        await Ticks(60);
        Near(me.EyeHeight, 1.63f * k, 0.001f, "yeniden ayağa kalkar");
    }

    // ---------------------------------------------------------------- Yerler ve yollar

    private void Places(Match match)
    {
        TownMap map = match.Map;
        PhysicsDirectSpaceState3D space = map.GetWorld3D().DirectSpaceState;
        Vector3[] open = OpenSpawns.Find(map);
        Vector3[] spawns = [.. map.SpawnsOf(Team.Blue), .. map.SpawnsOf(Team.Red)];
        Vector3[] tight = [.. spawns.Concat(open).Where(p => !Fits(space, p, Soldier.StandHeight))];
        Check(tight.Length == 0, $"bütün doğuş yerleri boş ({spawns.Length} üste, {open.Length} Deathmatch'te){Spots(tight)}");

        Vector3[] goals = [.. map.HotSpots, .. open, .. match.Zones.Select(z => z.Center), .. match.Zones.SelectMany(z => z.Spots)];
        var lost = new HashSet<Vector3>();
        foreach (Team team in new[] { Team.Blue, Team.Red })
        foreach (Vector3 goal in goals)
        {
            Vector3[] path = NavigationServer3D.MapGetPath(map.NavigationMap, map.SpawnsOf(team)[0], goal, true);
            if (path.Length < 2 || path[^1].DistanceTo(goal) > 2.6f) lost.Add(goal); // Bölge ortasında kaide ya da araç olabilir.
        }
        Check(lost.Count == 0, $"iki üsten bütün bölgelere ve hedeflere yol var ({goals.Length} yer){Spots(lost)}");
    }

    /// <summary>Askerin kapsülü yerden lift kadar yukarıda hiçbir şeye değmeden durabiliyor mu?</summary>
    private static bool Fits(PhysicsDirectSpaceState3D space, Vector3 foot, float height, float lift = 0.06f)
    {
        var body = new CapsuleShape3D { Radius = Soldier.Radius, Height = height };
        var at = new Transform3D(Basis.Identity, foot + Vector3.Up * (height * 0.5f + lift));
        return space.IntersectShape(new PhysicsShapeQueryParameters3D { Shape = body, Transform = at, CollisionMask = Layers.World }, 1).Count == 0;
    }

    private static string Spots(IEnumerable<Vector3> places) => places.Any() ? ": " + string.Join(" ", places.Take(10).Select(p => $"({p.X:0.0},{p.Y:0.0},{p.Z:0.0})")) : "";

    /// <summary>Yürünebilen yüzeyi yarım metrede bir tarar: hiçbir yerde eğilmek gerekmez, tavan her yerde kapı boyundan yüksektir.</summary>
    private void Passages(Match match)
    {
        TownMap map = match.Map;
        PhysicsDirectSpaceState3D space = map.GetWorld3D().DirectSpaceState;
        List<Vector3> low = [], knock = [];
        int looked = 0;
        float lowest = 99f;
        for (float x = -map.HalfX; x <= map.HalfX; x += 0.5f)
        for (float z = -map.HalfZ; z <= map.HalfZ; z += 0.5f)
        {
            var down = space.IntersectRay(PhysicsRayQueryParameters3D.Create(new Vector3(x, 1.8f, z), new Vector3(x, -1f, z), Layers.World));
            if (down.Count == 0) continue;
            Vector3 foot = down["position"].AsVector3();
            Vector3 near = NavigationServer3D.MapGetClosestPoint(map.NavigationMap, foot);
            if (((near - foot) with { Y = 0f }).Length() > 0.05f || Mathf.Abs(near.Y - foot.Y) > 0.7f || !Reachable(map, foot)) continue;
            looked++;
            if (Fits(space, foot, Soldier.CrouchHeight) && !Fits(space, foot, Soldier.StandHeight)) low.Add(foot);
            var up = space.IntersectRay(PhysicsRayQueryParameters3D.Create(foot + Vector3.Up * 0.3f, foot + Vector3.Up * 6f, Layers.World));
            if (up.Count == 0) continue;
            float ceiling = up["position"].AsVector3().Y - foot.Y;
            lowest = Mathf.Min(lowest, ceiling);
            if (ceiling < Measures.DoorHeight) knock.Add(foot);
        }
        Check(looked > 2000, $"yürünebilen yüzey tarandı ({looked} nokta)");
        Check(low.Count == 0, $"ayakta geçilemeyen yer yok{Spots(low)}");
        Check(knock.Count == 0, $"en alçak geçit {lowest:0.00} m, en az {Measures.DoorHeight:0.00} m olmalı{Spots(knock)}");

        // Üsler ve bölgeler arasındaki yol, iki kişinin yan yana sığmasa da rahat geçtiği genişliktedir.
        Vector3[] stops = [map.SpawnsOf(Team.Blue)[0], .. match.Zones.Select(zone => zone.Spots[0]), map.SpawnsOf(Team.Red)[0]];
        var narrow = new List<Vector3>();
        foreach (Vector3 from in stops)
        foreach (Vector3 to in stops)
        {
            Vector3[] path = NavigationServer3D.MapGetPath(map.NavigationMap, from, to, true);
            for (int i = 1; i < path.Length; i++)
            for (float t = 0f; t < 1f; t += 0.25f / Mathf.Max(0.25f, path[i - 1].DistanceTo(path[i])))
            {
                Vector3 p = path[i - 1].Lerp(path[i], t);
                var down = space.IntersectRay(PhysicsRayQueryParameters3D.Create(p + Vector3.Up * 0.9f, p + Vector3.Down, Layers.World));
                if (down.Count == 0 || down["normal"].AsVector3().Y < 0.99f) continue; // Merdivende kapsül eğime değer.
                if (!Fits(space, down["position"].AsVector3(), Soldier.StandHeight, 0.25f)) narrow.Add(p);
            }
        }
        Check(narrow.Count == 0, $"üslerle bölgeler arasında ayakta, hiçbir yere sürtünmeden yürünür{Spots(narrow)}");
    }

    // ---------------------------------------------------------------- Siperler

    private async Task Covers(Match match)
    {
        PhysicsDirectSpaceState3D space = match.GetWorld3D().DirectSpaceState;
        foreach ((string name, float x, float z, float height, float ground) in Place.Covers)
        {
            var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(new Vector3(x, 6f, z), new Vector3(x, -1f, z), Layers.World));
            Near(hit.Count == 0 ? 0f : hit["position"].AsVector3().Y - ground, height * Measures.Cover, 0.03f, $"{name} ({x:0.0}, {z:0.0}) boyu");
        }

        // Siperin ardında: eğilen askerin gövdesi örtülür, ayaktaki siperin üstünden görür.
        Soldier me = match.LocalSoldier!, enemy = match.Soldiers[1];
        me.Spawn(Place.Cover.Behind, 0f);
        enemy.Spawn(Place.Cover.Far, Mathf.Pi);
        bool Seen(Vector3 point) => space.IntersectRay(PhysicsRayQueryParameters3D.Create(enemy.EyePosition, point, Layers.World)).Count == 0;
        match.Player!.Scripted = default(SoldierCommand);
        await Ticks(30);
        Check(Seen(me.EyePosition), "siperin ardında ayakta duranın başı görünür");
        match.Player!.Scripted = new SoldierCommand { Crouch = true };
        await Ticks(60);
        Check(!Seen(me.ChestPosition), "eğilenin gövdesi örtülür");
    }
}
