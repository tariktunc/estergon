using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Bir haritanın kurallara uygunluğu ve haritalar arası geçiş. Yeni harita eklenince ilk koşulacak denetim budur.
///   -- --test=harita2 [--harita=0] [--bolum=yer|mac|gecis|kart]   bölüm verilmezse hepsi
///      yer    doğuşlar boş mu, bölgelere iki üsten eşit yol var mı, zeminde delik, duvarda açık var mı
///      mac    8'e 8 bot maçı: takım savaşı, kapmaca, deathmatch (--sure=60 saniye, --kisi=8)
///      gecis  harita değiştirip geri dönünce bellekte artan bir şey kalıyor mu
///      kart   harita kartları üç ekranda, iki dilde, dört ve altı haritayla sığıyor mu
/// Zıplayarak kaçış denetimi ayrıdır: --test=gezinti --harita=1 --parca=0/4
/// </summary>
public partial class Tests
{
    private async Task MapCheck()
    {
        int index = Maps.Clamp(int.Parse(_args.GetValueOrDefault("harita", "0")));
        string part = _args.GetValueOrDefault("bolum", "");
        Check(await _main.OpenMapAsync(index), $"{Maps.Of(index).Name} yüklendi");
        Maps.Default = index;
        if (part is "" or "yer") await MapPlaces();
        if (part is "" or "mac") await MapMatches();
        if (part is "" or "gecis") await MapSwitches(index);
        if (part is "" or "kart") await InBoth(MapCards);
    }

    /// <summary>Kartların seçimi ve sığması; altı harita, var olanlar yinelenerek denenir.</summary>
    private async Task MapCards()
    {
        string folder = _args.GetValueOrDefault("klasor", "");
        MapPlan[] all = Maps.All;
        Menu menu = _main.Menu;
        Button[] Cards() => [.. menu.FindChildren("*", "Button", true, false).Cast<Button>().Where(b => b.IsInGroup(Menu.MapGroup) && b.IsVisibleInTree() && !b.IsQueuedForDeletion())];
        async Task Look(string name, int count)
        {
            await Seconds(0.2f);
            Button[] cards = Cards();
            Rect2 screen = menu.GetViewportRect();
            Check(cards.Length == count && cards.Count(c => c.ButtonPressed) == 1 && cards.All(c => screen.Encloses(c.GetGlobalRect())), $"{name}: {cards.Length} kart ekranda, biri seçili");
            Inside(menu, name);
            await Shoot(folder, name);
        }
        foreach (int count in new[] { all.Length, 4, 6 }.Distinct())
        {
            Maps.All = [.. Enumerable.Range(0, count).Select(i => all[i % all.Length])];
            GameSettings.Map = 0;
            menu.ShowSolo();
            await Look($"k{count}-botlar", count);
            Cards()[count - 1].EmitSignal(BaseButton.SignalName.Pressed);
            Check(GameSettings.Map == count - 1, "karta basınca harita seçilir");
            menu.ShowHost();
            await Look($"k{count}-oda-kur", count);
            Check(await _main.Net.HostAsync(false, GameSettings.NewMatch()) is null, "oda kuruldu");
            _main.ShowRoom();
            await Look($"k{count}-oda", count);
            Check(_main.Net.Settings.Map == count - 1, "odanın haritası kurarken seçilendir");
            int next = Math.Min(1, count - 1);
            Cards()[next].EmitSignal(BaseButton.SignalName.Pressed);
            await Seconds(0.2f);
            Check(_main.Net.Settings.Map == next && Cards()[next].ButtonPressed, "oda sahibi haritayı odada değiştirir");
            await _main.Net.LeaveAsync();
            _main.ShowMenu();
        }
        Maps.All = all;
        GameSettings.Map = 0;
    }

    private float WayLength(Vector3 from, Vector3 to)
    {
        Vector3[] path = NavigationServer3D.MapGetPath(_main.Map.NavigationMap, from, to, true);
        if (path.Length < 2 || path[^1].DistanceTo(to) > 1f || path[0].DistanceTo(from) > 1f) return -1f;
        return path.Zip(path.Skip(1), (p, q) => p.DistanceTo(q)).Sum();
    }

    private async Task MapPlaces()
    {
        TownMap map = _main.Map;
        MapPlan plan = map.Plan;
        await Ticks(3);
        PhysicsDirectSpaceState3D space = map.GetWorld3D().DirectSpaceState;
        bool Blocked(Vector3 foot, float radius, float height) => space.IntersectShape(new PhysicsShapeQueryParameters3D
        {
            Shape = new CapsuleShape3D { Radius = radius, Height = height },
            Transform = new Transform3D(Basis.Identity, foot + Vector3.Up * (height * 0.5f + 0.06f)), CollisionMask = Layers.World,
        }, 1).Count > 0;
        bool Floor(Vector3 p, float down) => space.IntersectRay(PhysicsRayQueryParameters3D.Create(p + Vector3.Up * 0.5f, p + Vector3.Down * down, Layers.World)).Count > 0;

        // Doğuşlar: 1,2 kat büyük asker (yarıçap 0,43, boy 2,16) de sığmalı.
        int crowded = 0, airborne = 0, close = 0;
        foreach (Team team in new[] { Team.Blue, Team.Red })
        {
            IReadOnlyList<Vector3> spots = map.SpawnsOf(team);
            Check(spots.Count >= 8, $"{Palette.NameOf(team)} üssünde {spots.Count} doğuş yeri");
            for (int i = 0; i < spots.Count; i++)
            {
                if (Blocked(spots[i], 0.45f, 2.2f)) crowded++;
                if (!Floor(spots[i], 0.3f)) airborne++;
                for (int j = 0; j < i; j++) if (spots[i].DistanceTo(spots[j]) < 1.5f) close++;
                if (!map.AtBase(team, spots[i])) Check(false, $"doğuş yeri üssün silah alanı dışında: {spots[i]}");
            }
        }
        Check(crowded == 0 && airborne == 0 && close == 0, $"bütün doğuşlar boş, yerde ve aralıklı (dolu {crowded}, havada {airborne}, dip dibe {close})");

        // Bölgeler: iki takımın yolu eşit, içinde durulacak yer var.
        foreach (Zone zone in map.CreateZones())
        {
            float[] ways = [.. new[] { Team.Blue, Team.Red }.Select(team =>
            {
                float[] all = [.. map.SpawnsOf(team).SelectMany(_ => zone.Spots, (from, to) => WayLength(from, to))];
                return all.Any(w => w < 0f) ? -1f : all.Average();
            })];
            Check(ways.Min() > 0f, $"{zone.Letter} {zone.Place}: her doğuştan yol var");
            Check(Mathf.Abs(ways[0] - ways[1]) < 0.05f * ways.Min(), $"{zone.Letter} {zone.Place}: iki üsten yol eşit ({ways[0]:0.0} ve {ways[1]:0.0} m)");
            int free = 0, all = 0;
            for (float x = -zone.Radius; x <= zone.Radius; x++)
            for (float z = -zone.Radius; z <= zone.Radius; z++)
            {
                if (new Vector2(x, z).Length() > zone.Radius - 0.5f) continue;
                all++;
                if (!Blocked(zone.Center + new Vector3(x, 0f, z), 0.45f, 2.2f)) free++;
            }
            Check(free > all * 0.45f, $"{zone.Letter} {zone.Place}: alanın %{100 * free / all} kadarında durulabiliyor");
        }
        int lost = map.HotSpots.Count(spot => map.SpawnsOf(Team.Blue).Concat(map.SpawnsOf(Team.Red)).Any(from => WayLength(from, spot) < 0f));
        Check(lost == 0 && map.HotSpots.Count >= 20, $"{map.HotSpots.Count} hedefin hepsine iki üsten yol var ({lost} erişilmez)");
        Vector3[] open = OpenSpawns.Find(map);
        Check(open.Length >= 24, $"Deathmatch'te {open.Length} doğuş yeri");

        // Zemin: oynanan alanın her yerinde altta bir şey olmalı.
        var holes = new List<Vector3>();
        for (float x = -plan.HalfX + 0.5f; x < plan.HalfX; x += 0.5f)
        for (float z = -plan.HalfZ + 0.5f; z < plan.HalfZ; z += 0.5f)
            if (space.IntersectRay(PhysicsRayQueryParameters3D.Create(new Vector3(x, 60f, z), new Vector3(x, -1f, z), Layers.World)).Count == 0) holes.Add(new Vector3(x, 0f, z));
        Check(holes.Count == 0, $"zeminde delik yok ({holes.Count}{(holes.Count > 0 ? $", ör. {holes[0]}" : "")})");

        // Çevre: yürünebilen yüzeyden dışarı bakan ışın sınırdan önce bir duvara çarpmalı.
        var leaks = new List<Vector3>();
        foreach (Vector3 spot in open.Concat(map.HotSpots))
            for (int i = 0; i < 96; i++)
            for (float high = 0.6f; high < 3.6f; high += 1.4f)
            {
                Vector3 from = spot + Vector3.Up * high, way = Vector3.Forward.Rotated(Vector3.Up, i * Mathf.Tau / 96f);
                var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(from, from + way * 260f, Layers.World));
                Vector3 end = hit.Count > 0 ? hit["position"].AsVector3() : from + way * 260f;
                if (hit.Count == 0 || Mathf.Abs(end.X) > plan.HalfX + 2f || Mathf.Abs(end.Z) > plan.HalfZ + 2f) leaks.Add(end);
            }
        Check(leaks.Count == 0, $"çevre duvarında açık yok ({leaks.Count}{(leaks.Count > 0 ? $", ör. {leaks[0]}" : "")})");
        Vector3 climb = map.Walkable.GetVertices().MaxBy(v => v.Y);
        GD.Print($"  yol ağı {map.Walkable.GetPolygonCount()} parça, en yüksek nokta {climb.Y:0.0} m, siper {map.Footprints.Count}");
        Check(map.Walkable.GetPolygonCount() < 2500, "yol ağı sade");
    }

    private async Task MapMatches()
    {
        SpeedUp(int.Parse(_args.GetValueOrDefault("hiz", "20")));
        float seconds = float.Parse(_args.GetValueOrDefault("sure", "60"));
        foreach (GameMode mode in new[] { GameMode.TeamBattle, GameMode.Conquest, GameMode.Deathmatch })
        {
            Match match = _main.StartMatch(new MatchSettings { Mode = mode, TeamSize = int.Parse(_args.GetValueOrDefault("kisi", "8")), AllBots = true, TimeLimit = seconds }, captureMouse: false);
            var taken = new int[match.Map.Plan.Zones.Length];
            match.ZoneChanged += c => { if (c.Owner is not null) taken[c.Zone.Index]++; };
            Vector3[] last = [.. match.Soldiers.Select(s => s.GlobalPosition)];
            var distance = new float[last.Length];
            int outside = 0;
            float highest = 0f;
            for (int tick = 0; tick < (seconds + 30f) * 60f && !match.Over; tick++)
            {
                await Ticks(1);
                for (int i = 0; i < last.Length; i++)
                {
                    Vector3 now = match.Soldiers[i].GlobalPosition;
                    if (now.DistanceTo(last[i]) is var step && step < 1f) distance[i] += step;
                    last[i] = now;
                    highest = Mathf.Max(highest, now.Y);
                    if (Mathf.Abs(now.X) > match.Map.HalfX || Mathf.Abs(now.Z) > match.Map.HalfZ || now.Y < -0.5f) outside++;
                }
            }
            string name = match.Settings.ModeName;
            GD.Print($"  {name}: {match.ScoreOf(Team.Blue)}-{match.ScoreOf(Team.Red)}, öldürme {match.Soldiers.Sum(s => s.Kills)}, bölge {string.Join("/", taken)}, takılma {match.StuckCount}, en yüksek {highest:0.0} m, en az yol {distance.Min():0} m");
            Check(match.Over, $"{name} bitti");
            Check(outside == 0, $"{name}: harita dışına çıkan ya da düşen yok");
            Check(match.Soldiers.Sum(s => s.Kills) >= 8, $"{name}: botlar birbirini buluyor");
            Check(distance.Min() > seconds * 0.25f, $"{name}: yerinde sayan bot yok");
            Check(match.StuckCount < seconds * 16 / 45f, $"{name}: takılma seyrek ({match.StuckCount})");
            if (mode == GameMode.Conquest) Check(taken.Min() >= 1, $"{name}: bütün bölgeler el değiştirdi");
        }
        SpeedUp(1);
        _main.ShowMenu();
        await Ticks(3);
    }

    private async Task MapSwitches(int index)
    {
        MapPlan[] all = Maps.All;
        if (all.Length < 2) Maps.All = [all[0], all[0] with { Name = "İKİZ" }]; // Tek harita varken geçiş, onun ikinci bir tanımıyla denenir.
        int other = index == 0 ? 1 : 0;
        async Task<(double Nodes, double Resources, double Objects, double Memory)> Tour()
        {
            foreach (int map in new[] { other, index })
            {
                Check(await _main.OpenMapAsync(map) && _main.Map.Plan == Maps.Of(map), $"{Maps.Of(map).Name} açıldı");
                Match match = _main.StartMatch(new MatchSettings { Map = map, Mode = GameMode.Deathmatch, TeamSize = 4 }, captureMouse: false);
                Check(match.Map == _main.Map && match.OpenSpawnCount >= 24 && match.OpenSpawnCount != match.Map.HotSpots.Count, $"{Maps.Of(map).Name} üstünde maç kuruldu, {match.OpenSpawnCount} doğuş yeri");
                await Ticks(30);
                _main.ShowMenu();
                await Ticks(5);
            }
            for (int i = 0; i < 3; i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                await Ticks(2);
            }
            return (Performance.GetMonitor(Performance.Monitor.ObjectNodeCount), Performance.GetMonitor(Performance.Monitor.ObjectResourceCount),
                Performance.GetMonitor(Performance.Monitor.ObjectCount), Performance.GetMonitor(Performance.Monitor.MemoryStatic) / 1048576.0);
        }
        await Tour(); // Bir kez kurulan önbellekler sayılmasın.
        var first = await Tour();
        for (int i = 0; i < 2; i++) await Tour();
        var last = await Tour();
        GD.Print($"  düğüm {first.Nodes} → {last.Nodes}, kaynak {first.Resources} → {last.Resources}, nesne {first.Objects} → {last.Objects}, bellek {first.Memory:0} → {last.Memory:0} MB");
        Check(last.Nodes <= first.Nodes + 5 && last.Resources <= first.Resources + 20 && last.Objects <= first.Objects + 100, "harita değiştirmek nesne biriktirmiyor");
        Check(last.Memory < first.Memory + 12.0, "harita değiştirmek bellek biriktirmiyor");

        // Yükleme sürerken menüye dönülürse maç açılmaz; sonraki seçim yine çalışır.
        Task<bool> late = _main.OpenMapAsync(other);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        _main.ShowMenu();
        Check(!await late && _main.Match is null, "yarıda bırakılan yükleme maç açmıyor");
        Check(await _main.OpenMapAsync(other) && await _main.OpenMapAsync(index) && _main.Map.Plan == Maps.Of(index), "sonraki seçim yine çalışıyor");
        Maps.All = all;
    }
}
