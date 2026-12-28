using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>Yolun ortasında kıpırdamadan duran oyuncu: botlar yanından dolanır, ona dayanıp kalmaz.</summary>
public partial class Tests
{
    private async Task Blocked()
    {
        await PassBy();
        if (!_args.ContainsKey("mac")) return;
        SpeedUp(60);
        int size = int.Parse(_args.GetValueOrDefault("takim", "5"));
        for (int round = 0; round < int.Parse(_args["mac"]); round++)
        {
            Match match = _main.StartMatch(new MatchSettings { Mode = _args.GetValueOrDefault("tur") == "kapmaca" ? GameMode.Conquest : GameMode.TeamBattle, TeamSize = size, Difficulty = Difficulty.Hard, TimeLimit = 300f }, captureMouse: false);
            match.Player!.Scripted = default(SoldierCommand);
            await Until(() => !match.Frozen, 10f);
            int was = 0;
            var spots = new Dictionary<string, int>();
            for (int i = 0; i < 300 * 60 && !match.Over; i++)
            {
                await Ticks(1);
                if (match.StuckCount == was) continue;
                was = match.StuckCount;
                foreach (Soldier s in match.Soldiers.Where(s => s.Alive && s.IsBot))
                {
                    BotController mind = s.GetChildren().OfType<BotController>().Single();
                    if ((float)typeof(BotController).GetField("_stuckTimer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(mind)! != 0f || (float)typeof(BotController).GetField("_jumpFor", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(mind)! < 0.08f) continue;
                    Soldier near = match.Soldiers.Where(o => o != s && o.Alive).MinBy(o => o.GlobalPosition.DistanceTo(s.GlobalPosition))!;
                    string key = $"({s.GlobalPosition.X:0},{s.GlobalPosition.Y:0.0},{s.GlobalPosition.Z:0}) {(near.IsBot ? "bot" : "OYUNCU")} {near.GlobalPosition.DistanceTo(s.GlobalPosition):0.0} m {(near.Team == s.Team ? "dost" : "rakip")}";
                    spots[key] = spots.GetValueOrDefault(key) + 1;
                }
            }
            GD.Print($"  maç {round}: takılma {match.StuckCount}; oyuncu {match.LocalSoldier!.GlobalPosition}; " + string.Join(" | ", spots.OrderByDescending(p => p.Value).Take(8).Select(p => $"{p.Key} x{p.Value}")));
        }
    }

    /// <summary>Botun yolunun ortasına kıpırdamayan oyuncu konur; yanında yer olan her yerde bot onu geçip hedefine varır.</summary>
    private async Task PassBy()
    {
        SpeedUp(20);
        int only = int.Parse(_args.GetValueOrDefault("harita", "-1"));
        for (int map = 0; map < Maps.All.Length; map++)
        {
            if (only >= 0 && map != only) continue;
            Check(await _main.OpenMapAsync(map), $"{Maps.Of(map).Name} yüklendi");
            Maps.Default = map;
            await Until(() => NavigationServer3D.MapGetIterationId(_main.Map.NavigationMap) > 1, 10f);
            SpeedUp(20);
            Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.TeamBattle, TeamSize = 2, Map = map, TimeLimit = 1e6f }, captureMouse: false);
            Silence(match);
            foreach (Soldier s in match.Soldiers) s.Cmd = default;
            await Until(() => !match.Frozen, 10f);
            Soldier me = match.LocalSoldier!, bot = match.Soldiers.First(s => s.Team == me.Team && s != me);
            match.Player!.Scripted = default(SoldierCommand);
            BotController mind = bot.GetChildren().OfType<BotController>().Single();
            void Set(string field, object value) => typeof(BotController).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(mind, value);
            foreach (Soldier s in match.Soldiers.Where(s => s.Team != me.Team)) match.Teleport(s, match.Map.SpawnsOf(s.Team)[s.Id % 2], 0f);
            var rng = new RandomNumberGenerator { Seed = 5 };
            Rid nav = match.Map.NavigationMap;
            Vector3[] places = [.. Stands(match, 1f)], home = [.. places.Where(p => match.Map.AtBase(me.Team, p))];
            int wide = 0, passed = 0, tight = 0, squeezed = 0;
            var bad = new List<string>();
            for (int i = 0; i < 20000 && wide < 80; i++)
            {
                // Yarısı üste, yarısı haritanın her yerinde.
                Vector3 from = i % 2 == 0 ? home[rng.RandiRange(0, home.Length - 1)] : places[rng.RandiRange(0, places.Length - 1)], to = places[rng.RandiRange(0, places.Length - 1)];
                if (from.DistanceTo(to) is < 7f or > 11f || Mathf.Abs(from.Y - to.Y) > 0.3f) continue;
                Vector3[] path = NavigationServer3D.MapGetPath(nav, from, to, true);
                if (path.Length < 2 || path[^1].DistanceTo(to) > 0.5f || BotRoutes.Length(path) > from.DistanceTo(to) * 1.03f || match.Map.AtBase(bot.Team == Team.Blue ? Team.Red : Team.Blue, from)) continue;
                Vector3 middle = NavigationServer3D.MapGetClosestPoint(nav, from.Lerp(to, 0.5f)), way = (to - from).Normalized(), right = way.Cross(Vector3.Up);
                bool Free(float side) => Enumerable.Range(-1, 3).All(d => match.Tactics.Routes.Open(middle + way * d * 0.9f + right * side));
                bool room = Free(1f) || Free(-1f);
                match.Teleport(me, middle, 0f);
                match.Teleport(bot, from, Mathf.Atan2(-way.X, -way.Z));
                mind.SetPhysicsProcess(true);
                Set("_target", null!);
                Set("_goal", to);
                Set("_investigating", true);
                Set("_wait", 0f);
                Set("_path", System.Array.Empty<Vector3>());
                bool there = false;
                for (int t = 0; t < 5 * 60 && !there; t++)
                {
                    await Ticks(1);
                    there = bot.GlobalPosition.DistanceTo(to) < 1.6f;
                }
                mind.SetPhysicsProcess(false);
                bot.Cmd = default;
                if (room) (wide, passed) = (wide + 1, passed + (there ? 1 : 0));
                else (tight, squeezed) = (tight + 1, squeezed + (there ? 1 : 0));
                if (room && !there) bad.Add($"({middle.X:0},{middle.Z:0})");
            }
            Check(wide >= 40 && passed >= wide * 0.95f, $"{Maps.Of(map).Name}: yolun ortasında duran oyuncunun yanından geçer ({wide} yerde {passed}; dar yerde {tight} denemede {squeezed}){(bad.Count > 0 ? "; kalan: " + string.Join(" ", bad) : "")}");
        }
        SpeedUp(1);
    }
}
