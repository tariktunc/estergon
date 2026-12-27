using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>Bölge kapmaca kurallarının ve üç silahın denemesi (--test=kapmaca).</summary>
public partial class Tests
{
    /// <summary>Botları susturur; askerler oldukları yerde kalır.</summary>
    private static void Silence(Match match)
    {
        foreach (Soldier soldier in match.Soldiers)
        foreach (BotController bot in soldier.GetChildren().OfType<BotController>()) bot.SetPhysicsProcess(false);
    }

    private async Task Zones()
    {
        SpeedUp(10);
        const float east = -Mathf.Pi / 2f;
        GameSettings.Weapon = WeaponKind.Carbine;
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.Conquest, TeamSize = 2 }, captureMouse: false);
        Soldier me = match.LocalSoldier!, mate = match.Soldiers.First(s => s.Team == Team.Blue && s != me), enemy = match.Soldiers[2];
        PlayerController player = match.Player!;
        Silence(match);
        player.Scripted = new SoldierCommand { Yaw = east };
        var changes = new List<ZoneChange>();
        match.ZoneChanged += changes.Add;

        int count = match.Map.Plan.Zones.Length;
        Zone a = match.Zones[0], b = match.Zones[1], c = match.Zones[^1]; // İki bölgeli haritada c ile b aynıdır.
        Check(count is 2 or 3 && match.Zones.Count == count && string.Concat(match.Zones.Select(z => z.Letter)) == "ABC"[..count], $"{count} bölge var: {string.Join(", ", match.Zones.Select(z => z.Letter))}");
        float Way(Zone z, Team t) => match.Map.SpawnsOf(t).SelectMany(_ => z.Spots, (from, to) => (from, to)).Average(way =>
        {
            Vector3[] path = NavigationServer3D.MapGetPath(match.Map.NavigationMap, way.from, way.to, true);
            return path.Zip(path.Skip(1), (p, q) => p.DistanceTo(q)).Sum();
        });
        void Fair(float blue, float red, string what) => Check(Mathf.Abs(blue - red) < 0.1f * Mathf.Min(blue, red), $"{what} ({blue:0.0} ve {red:0.0} m)");
        if (count == 3) Fair(Way(a, Team.Blue), Way(c, Team.Red), "A maviye ne kadar yakınsa C kırmızıya o kadar yakın");
        else Fair(Way(a, Team.Blue), Way(a, Team.Red), "A iki takıma eşit uzaklıkta");
        Fair(Way(b, Team.Blue), Way(b, Team.Red), "B iki takıma eşit uzaklıkta");
        int far = 0;
        foreach (Team team in new[] { Team.Blue, Team.Red })
        foreach (Zone zone in match.Zones)
        foreach (Vector3 spot in zone.Spots)
        {
            Vector3[] path = NavigationServer3D.MapGetPath(match.Map.NavigationMap, match.Map.SpawnsOf(team)[0], spot, true);
            if (path.Length < 2 || path[^1].DistanceTo(spot) > 1f || !zone.Contains(path[^1])) far++;
        }
        Check(far == 0, "bütün bölgelere yol var");
        await Until(() => !match.Frozen, 8f);

        async Task<float> Wait(Func<bool> done, float limit)
        {
            int ticks = 0;
            for (; ticks < limit * 60f && !done(); ticks++) await Ticks(1);
            return ticks / 60f;
        }
        Vector3 home = match.Map.SpawnsOf(Team.Blue)[3];
        match.Teleport(me, a.Spots[0] + Vector3.Up * 0.05f, east);
        Near(await Wait(() => a.Owner == Team.Blue, 8f), Conquest.CaptureTime, 0.2f, "boş bölgeyi tek kişi alır (saniye)");
        Check(changes.Count == 1 && changes[0].Owner == Team.Blue && me.Captures == 1 && mate.Captures == 0, "bölgeyi alan kişiye yazılır");
        int score = match.ScoreOf(Team.Blue);
        await Ticks(60 * 10);
        Near(match.ScoreOf(Team.Blue) - score, 5f, 1.01f, "bir bölge 10 saniyede beş puan getirir");

        match.Teleport(enemy, a.Spots[1] + new Vector3(0f, 0.05f, 0f), east);
        await Ticks(60);
        Check(a.Contested && a.Owner == Team.Blue && a.Progress > 0.99f, "iki takım da içerideyken bayrak durur");
        match.Teleport(me, home, east);
        Near(await Wait(() => a.Owner is null, 8f), Conquest.CaptureTime, 0.25f, "rakip bölgeyi önce tarafsız yapar (saniye)");
        Near(await Wait(() => a.Owner == Team.Red, 8f), Conquest.CaptureTime, 0.25f, "sonra kendine alır (saniye)");
        Check(enemy.Captures == 1 && changes.Count == 3 && changes[1].Owner is null && changes[1].By == Team.Red, "değişiklikler sırayla bildirilir");

        match.Teleport(enemy, match.Map.SpawnsOf(Team.Red)[3], -east);
        match.Teleport(me, c.Spots[0] + Vector3.Up * 0.05f, east);
        match.Teleport(mate, c.Spots[1] + new Vector3(0f, 0.05f, 0f), east);
        Near(await Wait(() => c.Owner == Team.Blue, 8f), Conquest.CaptureTime / 1.5f, 0.2f, "iki kişi daha hızlı alır (saniye)");
        match.Teleport(mate, home, east);

        (b.Owner, b.Progress) = (null, 0f);
        match.Teleport(me, b.Spots[0] + Vector3.Up * 0.05f, east);
        await Ticks(90);
        Check(b.Progress > 0.2f && b.Owner is null, $"bayrak yarıda ({b.Progress:0.00})");
        match.Teleport(me, home, east);
        await Ticks(60 * 6);
        Check(b.Owner is null && b.Progress == 0f, "yarım bırakılan bölge eski hâline döner");

        // Silahlar
        Check(match.CanSwapWeapon(me), "doğuş bölgesinde silah değiştirilebilir");
        foreach (WeaponSpec gun in Arsenal.Mains.Reverse())
        {
            match.Teleport(me, home, east);
            match.ChooseWeapon(gun.Kind);
            Check(me.Weapon.Kind == gun.Kind && me.Weapon.Magazine == gun.MagazineSize, $"{gun.Name}: doğuş bölgesinde hemen ele alınır");
            await Ticks(60);
            int before = match.Shots;
            player.Scripted = new SoldierCommand { Yaw = -east, Fire = true, Aim = true };
            await Ticks(90);
            player.Scripted = new SoldierCommand { Yaw = east };
            Near(match.Shots - before, Mathf.Min(gun.MagazineSize, Mathf.Ceil(1.5f / gun.FireInterval)), 1.1f, $"{gun.Name}: 1,5 saniyede atış");
            match.Teleport(me, home, east);
            player.Scripted = new SoldierCommand { Yaw = 0f, Move = new Vector2(0f, -1f) };
            await Ticks(20);
            Near(me.HorizontalSpeed, Soldier.RunSpeed * gun.Mobility, 0.1f, $"{gun.Name}: yürüme hızı");
        }
        float Hits(WeaponKind kind, float distance) => Mathf.Ceil(Soldier.MaxHealth / Arsenal.Of(kind).Damage(distance, false));
        GD.Print("  gövdeden öldüren mermi (8/25/50 m): " + string.Join(", ", Arsenal.Mains.Select(w => $"{w.Name} {Hits(w.Kind, 8f)}/{Hits(w.Kind, 25f)}/{Hits(w.Kind, 50f)}")));
        WeaponSpec sniper = Arsenal.Of(WeaponKind.Sniper);
        foreach (float distance in new[] { 5f, 50f, 120f })
        {
            float leg = sniper.Damage(distance, false, leg: true);
            Check(sniper.Damage(distance, true) >= Soldier.MaxHealth && sniper.Damage(distance, false) >= Soldier.MaxHealth, $"keskin nişancı {distance:0} m'de kafadan ve gövdeden tek mermi");
            Check(leg < Soldier.MaxHealth && leg * 2f >= Soldier.MaxHealth, $"bacaktan iki mermi ({leg:0} hasar)");
        }

        // Sahada seçilen silah bir sonraki doğuşta gelir.
        match.Teleport(me, b.Spots[0] + Vector3.Up * 0.05f, east);
        WeaponKind had = me.Weapon.Kind;
        match.ChooseWeapon(WeaponKind.Sniper);
        Check(me.Weapon.Kind == had, "sahada silah değişmez");
        score = match.ScoreOf(Team.Red);
        await Ticks(100);
        int zoneScore = match.ScoreOf(Team.Red) - score;
        match.ApplyDamage(enemy, me, 500f, false);
        int worth = count == 2 ? 1 : 0;
        Check(!me.Alive && match.ScoreOf(Team.Red) - score == zoneScore + worth && enemy.Kills == 1, $"kapmacada öldürme takıma {worth} puan getirir");
        await Until(() => me.Alive, 6f);
        Check(me.Alive && me.Weapon.Kind == WeaponKind.Sniper && me.Weapon.Magazine == 5, "yeniden doğunca seçilen silah elde");

        // Bitiş: bütün bölgeler kırmızıda kalınca puan sınırı maçı bitirir.
        foreach (Zone zone in match.Zones) (zone.Owner, zone.Progress) = (Team.Red, -1f);
        SpeedUp(30);
        await Until(() => match.Over, 420f / count); // Az bölge yavaş puan getirir.
        Check(match.Over && match.Winner == Team.Red && match.ScoreOf(Team.Red) >= match.Settings.ScoreLimit, $"puan sınırında maç biter ({match.ScoreOf(Team.Blue)}-{match.ScoreOf(Team.Red)})");
    }

    /// <summary>Deathmatch: herkes tek, kişisel skor, yayılmış doğuş, tek kazanan.</summary>
    private async Task Alone()
    {
        SpeedUp(10);
        GameSettings.Weapon = WeaponKind.Carbine;
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.Deathmatch, TeamSize = 8 }, captureMouse: false);
        Soldier me = match.LocalSoldier!, first = match.Soldiers[1], second = match.Soldiers[2];
        Check(match.Soldiers.Count == 16 && match.Zones.Count == 0, "on altı kişi, bölge yok");
        Check(me.Team == Team.Blue && match.Soldiers.All(s => s == me || s.Team == Team.Red), "kendi ekranında sen mavi, bütün rakipler kırmızı");
        Check(match.Soldiers.All(a => match.Soldiers.All(b => match.Hostile(a, b) == (a != b))), "herkes herkesin rakibi");

        float gap = match.Soldiers.Min(a => match.Soldiers.Where(b => b != a).Min(b => a.GlobalPosition.DistanceTo(b.GlobalPosition)));
        Check(gap > 5f, $"maç başında kimse iç içe değil (en yakın iki asker {gap:0.0} m)");
        Silence(match);
        await Ticks(60);
        Check(match.Soldiers.All(s => s.IsOnFloor()), "herkes yere basıyor");
        int walls = match.Soldiers.Count(s => s.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(s.EyePosition, s.EyePosition + new Basis(Vector3.Up, s.Cmd.Yaw) * Vector3.Forward * 2.5f, Layers.World)).Count > 0);
        Check(walls <= 1, $"doğan asker duvara bakmıyor ({walls} kişi)");
        await Until(() => !match.Frozen, 8f);

        // Aynı renkteki iki rakip birbirine saldırır.
        Vector3 south = Field;
        foreach (Soldier s in match.Soldiers) if (s != first && s != second) match.Teleport(s, match.Map.SpawnsOf(Team.Red)[s.Id % 6], 0f);
        match.Teleport(first, south, Mathf.Pi);
        match.Teleport(second, south + new Vector3(0f, 0f, 8f), 0f);
        foreach (Soldier s in new[] { first, second })
        foreach (BotController bot in s.GetChildren().OfType<BotController>()) bot.SetPhysicsProcess(true);
        await Until(() => first.Kills + second.Kills > 0, 20f);
        Check(first.Kills + second.Kills > 0, "aynı renkteki iki rakip savaşır");
        Silence(match);

        // Skor kişiseldir.
        int before = first.Kills + second.Kills;
        await Until(() => match.Soldiers.All(s => s.Alive && !s.Protected), 8f);
        match.ApplyDamage(me, first, 500f, false);
        match.ApplyDamage(me, second, 500f, false);
        Check(me.Kills == 2 && match.ScoreOf(Team.Blue) == 2 && match.ScoreOf(Team.Red) == match.Soldiers.Where(s => s != me).Max(s => s.Kills), "öldürme yalnız vurana yazılır");
        Check(match.RankOf(me) == 1 && match.Ranked.First() == me && match.Rival != me, "sıralama öldürmeye göre");
        Near(match.RespawnLeft(first), Match.SoloRespawnDelay, 0.05f, "yeniden doğuş süresi (saniye)");

        // Silah: üs yok, doğduktan hemen sonra değiştirilebilir.
        match.Teleport(me, south, Mathf.Pi);
        Check(match.CanSwapWeapon(me), "doğunca silah değiştirilebilir");
        match.ChooseWeapon(WeaponKind.Smg);
        Check(me.Weapon.Kind == WeaponKind.Smg, "seçilen silah hemen elde");
        await Ticks(60 * 9);
        Check(match.CanSwapWeapon(me), "dokuzuncu saniyede de değiştirilebilir");
        await Ticks(90);
        Check(!match.CanSwapWeapon(me), "on saniye sonra değiştirilemez");

        me.Kills = match.Settings.ScoreLimit - 1;
        await Ticks(3);
        Check(!match.Over, "sınırın bir altında maç sürer");
        await Until(() => second.Alive && !second.Protected, 8f);
        match.ApplyDamage(me, second, 500f, false);
        await Ticks(3);
        Check(match.Over && match.Champion == me && match.Won == true && match.Winner is null, "sınıra ilk ulaşan tek başına kazanır");

        // Doğuş (sekiz kişi): rakiplerden uzak ve bakmadıkları yerde.
        match = _main.StartMatch(new MatchSettings { Mode = GameMode.Deathmatch, TeamSize = 4 }, captureMouse: false);
        Silence(match);
        (me, first) = (match.LocalSoldier!, match.Soldiers[1]);
        await Until(() => !match.Frozen, 8f);
        Vector3[] posts = [.. match.Map.HotSpots];
        for (int i = 1; i < 8; i++) match.Teleport(match.Soldiers[i], posts[i * 2 % posts.Length] + Vector3.Up * 0.05f, i * 2.4f);
        var places = new HashSet<Vector3>();
        float nearest = 999f, sum = 0f;
        int seen = 0;
        const int tries = 30;
        for (int i = 0; i < tries; i++)
        {
            await Until(() => !me.Protected, 5f);
            match.ApplyDamage(first, me, 500f, false);
            first.Kills = 0; // Maç bitmesin.
            await Until(() => me.Alive, 5f);
            places.Add(me.GlobalPosition.Snapped(1f));
            float near = match.Soldiers.Where(s => s != me).Min(s => s.GlobalPosition.DistanceTo(me.GlobalPosition));
            (nearest, sum) = (Mathf.Min(nearest, near), sum + near);
            if (match.Soldiers.Any(s => s != me && (-s.GlobalBasis.Z.Rotated(Vector3.Up, s.Cmd.Yaw)).Dot((me.GlobalPosition - s.GlobalPosition).Normalized()) > 0.5f && s.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(s.EyePosition, me.EyePosition, Layers.World)).Count == 0)) seen++;
        }
        GD.Print($"  {tries} doğuş: {match.OpenSpawnCount} noktadan {places.Count} ayrı yer, en yakın rakip ortalama {sum / tries:0} m, en az {nearest:0.0} m, bir rakibin baktığı yerde {seen}");
        Check(places.Count >= 2 && nearest > 10f, "doğuş yerleri değişir ve rakipten uzaktır");
        Check(seen <= tries / 4, "doğuşlar çoğunlukla rakiplerin bakmadığı yerde");

        match = _main.StartMatch(new MatchSettings { Mode = GameMode.Deathmatch, TeamSize = 1, TimeLimit = 1f }, captureMouse: false);
        Silence(match);
        await Until(() => match.Over, 8f);
        Check(match.Over && match.Champion is null && match.Won is null, "süre eşit skorla biterse berabere");
        match = _main.StartMatch(new MatchSettings { Mode = GameMode.Deathmatch, TeamSize = 1, TimeLimit = 3f }, captureMouse: false);
        Silence(match);
        await Until(() => !match.Frozen && !match.LocalSoldier!.Protected, 5f);
        match.ApplyDamage(match.Soldiers[1], match.LocalSoldier!, 500f, false);
        await Until(() => match.Over, 8f);
        Check(match.Over && match.Champion == match.Soldiers[1] && match.Won == false, "süre bitince önde olan kazanır");
    }

    /// <summary>
    /// Botların üç seviyesi: duran oyuncuyu ne kadar sürede vururlar (--bolum=1) ve birbirlerine karşı
    /// ne yaparlar (--bolum=2)? Bölüm verilmezse ikisi de.
    /// </summary>
    private async Task Levels()
    {
        SpeedUp(20);
        Difficulty[] all = [Difficulty.Easy, Difficulty.Normal, Difficulty.Hard];
        string[] names = ["kolay", "orta", "zor"];
        string part = _args.GetValueOrDefault("bolum", "");
        if (part != "2") await Hunted(all, names);
        if (part == "1") return;
        foreach ((int low, int high) in new[] { (0, 1), (1, 2) })
        {
            Match match = _main.StartMatch(new MatchSettings { TeamSize = 4, AllBots = true, TimeLimit = 240f }, captureMouse: false);
            foreach (Soldier s in match.Soldiers)
            foreach (BotController b in s.GetChildren().OfType<BotController>()) b.Level = all[s.Team == Team.Blue ? low : high];
            await Until(() => match.Over, 260f);
            GD.Print($"  4'e 4: {names[low]} {match.ScoreOf(Team.Blue)} – {match.ScoreOf(Team.Red)} {names[high]}");
            Check(match.ScoreOf(Team.Red) > match.ScoreOf(Team.Blue) * 1.3f, $"{names[high]} botlar {names[low]} botları yener");
        }
    }

    private async Task Hunted(Difficulty[] all, string[] names)
    {
        // Deathmatch: öldürme sayısı sıfırlanınca maç bitmez.
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.Deathmatch, TeamSize = 1, TimeLimit = 6000f }, captureMouse: false);
        Soldier me = match.LocalSoldier!, bot = match.Soldiers[1];
        await Until(() => !match.Frozen, 5f);
        PhysicsDirectSpaceState3D space = me.GetWorld3D().DirectSpaceState;
        Vector3[] spots = [.. match.Map.HotSpots.Select(p => p + Vector3.Up * 0.05f)];
        var medians = new float[3, 3];
        (float Low, float High)[] bands = [(8f, 14f), (17f, 25f), (30f, 45f)];
        for (int band = 0; band < bands.Length; band++)
        {
            var pairs = (from a in spots from b in spots
                         where a.DistanceTo(b) > bands[band].Low && a.DistanceTo(b) < bands[band].High
                         where space.IntersectRay(PhysicsRayQueryParameters3D.Create(a + Vector3.Up * 1.5f * Soldier.Scale, b + Vector3.Up * 1.2f * Soldier.Scale, Layers.World)).Count == 0
                         select (From: a, To: b)).ToArray();
            for (int level = 0; level < 3; level++)
            {
                match.SetDifficulty(all[level]);
                var times = new List<float>();
                int trials = band < 2 ? 90 : 30; // Denetlenen iki uzaklıkta çok deneme: az denemede ortanca oynuyor.
                for (int i = 0; i < trials && pairs.Length > 0; i++)
                {
                    (Vector3 from, Vector3 to) = pairs[i * 7 % pairs.Length];
                    Vector3 way = from - to;
                    match.Teleport(me, to, 0f);
                    await Until(() => !me.Protected, 5f);
                    match.Teleport(bot, from, Mathf.Atan2(way.X, way.Z));
                    bot.Weapon.Equip(WeaponKind.Carbine);
                    int ticks = 0;
                    for (; ticks < 60 * 12 && me.Alive; ticks++) await Ticks(1);
                    times.Add(ticks / 60f);
                    bot.Kills = me.Deaths = 0;
                }
                if (times.Count == 0) continue;
                times.Sort();
                medians[level, band] = times[times.Count / 2];
            }
        }
        for (int level = 0; level < 3; level++)
            GD.Print($"  {names[level],-6} duran oyuncuyu vurma (ortanca saniye): 8–14 m {medians[level, 0]:0.0}, 17–25 m {medians[level, 1]:0.0}, 30–45 m {medians[level, 2]:0.0}");
        for (int band = 0; band < 2; band++)
            Check(medians[0, band] > medians[1, band] * 1.35f && medians[1, band] > medians[2, band] * 1.2f, $"seviyeler {(band == 0 ? "yakında" : "orta uzaklıkta")} belirgin farklı");
    }

    /// <summary>Bölge halkaları ve bayrakları: tarafsız, alınırken, bizde ve rakipte (resim).</summary>
    private async Task Flags()
    {
        string folder = _args["klasor"];
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.Conquest, TeamSize = 1 }, captureMouse: false);
        Silence(match);
        Zone a = match.Zones[0], b = match.Zones[1], c = match.Zones[^1];
        var camera = new Camera3D { Fov = 65f };
        AddChild(camera);
        async Task Look(string name, Vector3 from, Vector3 at)
        {
            camera.LookAtFromPosition(from, at, Vector3.Up);
            camera.MakeCurrent();
            await Seconds(1.2f);
            await Shoot(folder, name);
        }
        await Look("1-A-tarafsiz", a.Center + new Vector3(5.5f, 1.7f, 4.5f), a.Center + Vector3.Up * 2.6f);
        (a.Owner, a.Progress) = (Team.Blue, 1f);
        (b.Owner, b.Progress) = (Team.Red, -1f);
        (c.Owner, c.Progress) = (Team.Red, -1f);
        await Look("2-A-bizde", a.Center + new Vector3(5.5f, 1.7f, 4.5f), a.Center + Vector3.Up * 2.6f);
        await Look("3-B-rakipte", b.Center + new Vector3(1.5f, 1.7f, 9.5f), b.Center + Vector3.Up * 2.6f);
        await Look($"4-{c.Letter}-rakipte", c.Center + new Vector3(8f, 1.7f, 0.6f), c.Center + Vector3.Up * 2.6f);
        await Look("5-kusbakisi", new Vector3(-34f, 86f, 84f), new Vector3(0f, 0f, 4f));
        camera.QueueFree();
    }
}
