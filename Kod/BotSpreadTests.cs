using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Botların haritaya dağılımı ve huyları: üslerde, bölgelerde ve yolda geçen süre, yığılma, uç köşeler, doğunca üsten çıkış,
/// takım değişimi; huylara göre isabet ve hareket; yol araması ve ışın sayısı.
/// Yollar haritadan bulunur (BotRoutes); ölçülerin hiçbiri belli bir haritaya bağlı değildir.
///   -- --test=dagilim [--tur=kapmaca/takim/deathmatch] [--takim=8] [--sure=180] [--zorluk=1] [--tohum=7] [--iz=C:/...csv]   iz: saniyede iki kez her askerin yeri
/// </summary>
public partial class Tests
{
    /// <summary>Yakın sayılan uzaklık (metre) ve maçın sayılmayan ilk saniyeleri.</summary>
    private const float NearMate = 6f, SkipStart = 20f;
    /// <summary>Doğduktan sonra üssünden çıkmak için yeten süre (saniye); sonrası üste oyalanmadır.</summary>
    private const float Leaving = 5f;

    /// <summary>Bir maçın dağılım ölçüleri. Yüzdeler, sahadaki askerlerin toplam süresine göredir.</summary>
    private sealed class Spread
    {
        public float Own, Foe, Area, Road; // Kendi üssü, rakip üssü, bölgelerin içi, yollar
        public float WorstOwn;             // Üssünde en çok kalan botun yüzdesi
        public float Loiter;               // Doğduktan beş saniye sonra hâlâ ya da yeniden kendi üssünde geçen süre
        public float Rear;                 // Üs ve önü: cephenin kendi tarafındaki ilk üçte biri
        public float Mates, Crowded;       // Yakındaki ortalama arkadaş; dört kişi ve üstü yığılmanın yüzdesi
        public float Leave, LateLeave;     // Üsten çıkış süresi: ortanca ve onda dokuzun altında kaldığı (saniye)
        public float Camped;               // Kendi üssünde ölenlerin yüzdesi
        public float Cells;                // Haritanın uğranan karelerinin yüzdesi
        public float[] Lanes = [];         // Üslerin arasında her yolun payı (BotRoutes.Lanes sırası)
        public float Stuck;                // Bot başına dakikada takılma
        public float Clump;                // 6 m içinde dörtten az olmayan bir küme bulunan süre (saniye, maçın bütününde)
        public float Chance;               // Aynı botlar aynı yerlerde birbirinden habersiz gezseydi çıkacak küme süresi
        public int Corners, AllCorners;    // Uğranan uç ve bütün uçlar
        public float Paths, Rays;          // Bot başına saniyede yol araması ve ışın
    }

    /// <summary>Bir huyun üç maçtaki toplamı.</summary>
    private sealed class Habit
    {
        public int Bots, Shots, Hits, Kills, Deaths, Slides, Samples, FightTicks;
        public float FightSpeed, Edge; // Edge: iki üssün arasındaki çizgiye uzaklık; üslerin yönü haritadan haritaya değişir
        public float Accuracy => 100f * Hits / Math.Max(1, Shots);
        public float Pace => FightSpeed / Math.Max(1, FightTicks);
        public float Outside => Edge / Math.Max(1, Samples);
    }

    private static readonly string[] StyleNames = ["KESKİN", "ÇEVİK", "SİNSİ", "AVCI", "ACEMİ", "BÖLGECİ"];

    private readonly Habit[] _habits = [.. StyleNames.Select(_ => new Habit())];

    private async Task Dispersal()
    {
        Characters();
        SpeedUp(int.Parse(_args.GetValueOrDefault("hiz", "30")));
        string only = _args.GetValueOrDefault("tur", "");
        foreach ((GameMode mode, string name) in new[] { (GameMode.Conquest, "kapmaca"), (GameMode.TeamBattle, "takim"), (GameMode.Deathmatch, "deathmatch") })
        {
            if (only.Length > 0 && only != name) continue;
            Spread s = await Measure(mode, name);
            GD.Print($"    kendi üssü %{s.Own:0.0} (en çok kalan bot %{s.WorstOwn:0}), 5 sn sonrası %{s.Loiter:0.0}, üs ve önü %{s.Rear:0.0}, rakip üssü %{s.Foe:0.0}, bölgeler %{s.Area:0.0}, yol %{s.Road:0.0}");
            GD.Print($"    yolların payı: {string.Join(", ", s.Lanes.Select(l => $"%{l:0}"))}; uğranan kare %{s.Cells:0}");
            GD.Print($"    6 m içinde ortalama arkadaş {s.Mates:0.00}, dört kişi ve üstü yığılma %{s.Crowded:0.0}; üsten çıkış ortanca {s.Leave:0.0} sn, onda dokuzu {s.LateLeave:0.0} sn; üssünde ölen %{s.Camped:0.0}; takılma {s.Stuck:0.00}");
            GD.Print($"    küme (4+ bot, 6 m) {s.Clump:0.0} sn, rastgele gezinti tabanı {s.Chance:0.0} sn; uçlar {s.Corners}/{s.AllCorners}; bot başına saniyede {s.Paths:0.00} yol araması, {s.Rays:0.0} ışın");
            Check(s.Corners >= s.AllCorners - 1, $"{name}: haritanın uçlarına gidiliyor ({s.Corners}/{s.AllCorners})");
            // Küçük haritada botlar birbirinden habersiz gezse de daha sık bir araya düşer; sınır o tabanın 6 saniye üstüdür.
            float most = Math.Max(8f, s.Chance + 6f);
            Check(s.Clump < most, $"{name}: üçten çok bot bir arada kalmıyor ({s.Clump:0.0} < {most:0.0} sn)");
            Check(s.Cells > 40f, $"{name}: haritanın çoğu kullanılıyor (%{s.Cells:0})");
            Check(s.Stuck < 0.6f, $"{name}: dar yerde kilitlenme seyrek (bot başına dakikada {s.Stuck:0.00})");
            if (mode == GameMode.Deathmatch)
            {
                Check(s.Mates < 0.3f, $"{name}: kimse kümeleşmiyor ({s.Mates:0.00})");
                continue;
            }
            Check(s.Leave < 3.7f && s.LateLeave < 5.3f, $"{name}: doğan bot üssünden hemen çıkıyor (ortanca {s.Leave:0.0}, onda dokuzu {s.LateLeave:0.0} sn)");
            Check(s.Loiter < 3f && s.Own < 21f, $"{name}: üste oyalanan yok (%{s.Loiter:0.0}; doğup çıkanlarla %{s.Own:0.0})");
            Check(s.Mates < 0.5f && s.Crowded < 2f, $"{name}: takım üst üste yığılmıyor ({s.Mates:0.00}; dört kişi bir arada %{s.Crowded:0.0})");
            float full = s.Lanes.Length == 2 ? 70f : 50f; // İki yollu haritada payların toplamı 100'dür.
            Check(s.Lanes.Min() > 2f && s.Lanes.Max() < full, $"{name}: takım bütün yollara dağılıyor (en boş %{s.Lanes.Min():0}, en dolu %{s.Lanes.Max():0})");
            Check(s.Foe < 2f && s.Camped < 6f, $"{name}: rakip üssünde doğan beklenmiyor (%{s.Foe:0.0}; üssünde ölen %{s.Camped:0.0})");
        }
        if (only.Length == 0) Habits();
        if (only is "" or "takim") await Turncoat();
    }

    /// <summary>Huy dağıtımı: aynı tohum aynı kadro, eşit takımlar, seviyeye göre karışım.</summary>
    private void Characters()
    {
        foreach (Difficulty level in Enum.GetValues<Difficulty>())
        foreach (int size in new[] { 2, 4, 8 })
        {
            float worst = 0f;
            int fewest = 99, most = 0;
            bool same = true;
            for (ulong seed = 1; seed <= 40; seed++)
            {
                var settings = new MatchSettings { TeamSize = size, Difficulty = level };
                Slot[] slots = Match.BuildSlots(settings, []);
                BotCharacter[] all = BotCharacter.Roster(settings, slots, seed);
                same &= all.SequenceEqual(BotCharacter.Roster(settings, slots, seed));
                worst = Mathf.Max(worst, Mathf.Abs(all.Take(size).Sum(c => c.Power) - all.Skip(size).Sum(c => c.Power)));
                foreach (int side in new[] { 0, 1 })
                {
                    int rookies = all.Skip(side * size).Take(size).Count(c => c.Is(BotStyle.Rookie));
                    (fewest, most) = (Math.Min(fewest, rookies), Math.Max(most, rookies));
                }
            }
            Check(same && worst < 0.01f && fewest >= 1 && most < size, $"huylar: {level}, {size} kişilik takım: aynı tohum aynı kadro, takımlar eşit güçte, {fewest} acemi");
            if (size == 8) Check(level switch { Difficulty.Easy => fewest >= 5, Difficulty.Normal => fewest == 2, _ => most == 1 }, $"huylar: {level} seviyesinde karışım doğru");
        }
    }

    /// <summary>Üç maçın toplamında huylar birbirinden ayrılıyor mu?</summary>
    private void Habits()
    {
        for (int i = 0; i < _habits.Length; i++)
        {
            Habit h = _habits[i];
            if (h.Bots > 0) GD.Print($"  {StyleNames[i],-8} {h.Bots,2} bot: atış {h.Shots,4}, isabet %{h.Accuracy,4:0.0}, öldürme/ölüm {h.Kills / (float)Math.Max(1, h.Deaths):0.00}, çatışırken hız {h.Pace:0.00} m/sn, kayma {h.Slides,3}, kenarda oluş {h.Outside:0.00}");
        }
        Habit sharp = _habits[(int)BotStyle.Sharp], agile = _habits[(int)BotStyle.Agile], sneaky = _habits[(int)BotStyle.Sneaky], rookie = _habits[(int)BotStyle.Rookie], hunter = _habits[(int)BotStyle.Hunter];
        // Kolayda takımda tek iyi bot vardır, bazı huylar hiç çıkmaz; zorda herkes iyi vurduğu için aradaki fark daralır.
        float gap = _args.GetValueOrDefault("zorluk") == "2" ? 0.5f : 1f;
        if (sharp.Bots > 0) Check(sharp.Accuracy > rookie.Accuracy * (1f + 0.4f * gap), "keskin, acemiden belirgin iyi vuruyor");
        if (sneaky.Bots > 0) Check(sneaky.Accuracy > rookie.Accuracy * (1f + 0.25f * gap), "sinsi, acemiden iyi vuruyor");
        if (agile.Bots > 0 && sharp.Bots > 0) Check(agile.Pace > sharp.Pace * 1.25f && agile.Slides > rookie.Slides, "çevik, çatışırken belirgin daha hareketli");
        if (sneaky.Bots > 0) Check(sneaky.Outside > hunter.Outside * 1.04f, "sinsi haritanın kenarından dolanıyor");
    }

    /// <summary>Maç içinde takımı değişen bot eski hedefini bırakır, artık rakibin olan üsten çıkar ve eski arkadaşlarıyla savaşır.</summary>
    private async Task Turncoat()
    {
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 4, AllBots = true, TimeLimit = 300f }, captureMouse: false);
        await Until(() => !match.Frozen, 5f);
        await Ticks(30);
        Soldier soldier = match.Soldiers[0];
        BotController bot = soldier.GetChildren().OfType<BotController>().First();
        Vector3 before = bot.Destination;
        typeof(Soldier).GetProperty(nameof(Soldier.Team))!.SetValue(soldier, Team.Red);
        await Ticks(2);
        Check(bot.Destination != before && !match.Tactics.OffLimits(Team.Red, bot.Destination), "takımı değişen bot hedefini yeniler");
        await Until(() => !soldier.Alive || !match.Map.AtBase(Team.Blue, soldier.GlobalPosition), 8f);
        Check(!soldier.Alive || !match.Map.AtBase(Team.Blue, soldier.GlobalPosition), "eski üssünde kalmaz");
        await Until(() => soldier.Alive && match.Map.AtBase(Team.Red, soldier.GlobalPosition) || match.Over, 200f);
        Check(match.Over || match.Map.AtBase(Team.Red, soldier.GlobalPosition), "sonraki doğuşu yeni takımının üssünde");
    }

    /// <summary>
    /// Her bot kendi gezdiği yerlerde, ama rastgele bir anda dursaydı 4+ kişilik küme kaç saniye görülürdü?
    /// Haritanın darlığından gelen kısmı verir; bunun üstü botların birbirine yapışmasıdır. moments yarım saniyede bir, iki takım art ardadır.
    /// </summary>
    private static float ByChance(List<int[]> moments, List<Vector3>[] seen)
    {
        const int Tries = 20;
        var dice = new Random(1);
        int found = 0;
        for (int t = 0; t < Tries; t++)
            for (int i = 0; i + 1 < moments.Count; i += 2)
                if (Together(moments[i]) || Together(moments[i + 1])) found++;
        return found * 0.5f / Tries;

        bool Together(int[] mates)
        {
            Vector3[] at = [.. mates.Select(id => seen[id][dice.Next(seen[id].Count)])];
            return at.Any(p => at.Count(q => q.DistanceTo(p) < NearMate) >= 4);
        }
    }

    private async Task<Spread> Measure(GameMode mode, string name)
    {
        int size = int.Parse(_args.GetValueOrDefault("takim", "8"));
        float seconds = float.Parse(_args.GetValueOrDefault("sure", "180"), CultureInfo.InvariantCulture);
        Match match = _main.StartMatch(new MatchSettings { Mode = mode, TeamSize = size, Difficulty = (Difficulty)int.Parse(_args.GetValueOrDefault("zorluk", "1")), AllBots = true, TimeLimit = seconds, BotSeed = ulong.Parse(_args.GetValueOrDefault("tohum", "7")) }, captureMouse: false);
        TownMap map = match.Map;
        Zone[] areas = map.CreateZones();
        bool solo = match.Settings.Solo;
        IReadOnlyList<Vector3[]> ways = BotRoutes.Of(map).Lanes;
        int n = match.Soldiers.Count, samples = 0, foe = 0, area = 0, rear = 0, mates = 0, crowded = 0, away = 0, deaths = 0, camped = 0;
        int[] own = new int[n], alive = new int[n], life = [.. Enumerable.Repeat(-1, n)], lanes = new int[ways.Count];
        int grown = 0, loiter = 0, clumped = 0;
        BotRoutes routes = BotRoutes.Of(map);
        var corners = new HashSet<Vector3>();
        BotController[] bots = [.. match.Soldiers.Select(s => s.GetChildren().OfType<BotController>().First())];
        Habit HabitOf(Soldier s) => _habits[(int)bots[s.Id].Character.Style];
        foreach (Soldier s in match.Soldiers) HabitOf(s).Bots++;
        var sliding = new bool[n];
        match.ShotFired += shot =>
        {
            HabitOf(shot.Shooter).Shots++;
            if (shot.Victim is { } v && match.Hostile(v, shot.Shooter)) HabitOf(shot.Shooter).Hits++;
        };
        float middleX = routes.Sectors.Average(p => p.Spot.X), middleZ = routes.Sectors.Average(p => p.Spot.Z);
        float halfX = routes.Sectors.Max(p => Mathf.Abs(p.Spot.X - middleX)), halfZ = routes.Sectors.Max(p => Mathf.Abs(p.Spot.Z - middleZ));
        var left = new bool[n];
        var born = new float[n];
        var leaves = new List<float>();
        var cells = new HashSet<(int, int)>();
        var trace = new StringBuilder();
        List<Vector3>[] seen = [.. Enumerable.Range(0, n).Select(_ => new List<Vector3>())];
        var moments = new List<int[]>(); // Aynı anda yaşayan takım arkadaşları
        match.Damaged += d =>
        {
            if (!d.Fatal) return;
            deaths++;
            HabitOf(d.Attacker).Kills++;
            HabitOf(d.Victim).Deaths++;
            if (!solo && map.AtBase(d.Victim.Team, d.Victim.GlobalPosition)) camped++;
        };
        await Until(() => !match.Frozen, 5f);
        float time = 0f;
        for (int tick = 0; !match.Over && tick < (seconds + 5f) * 60f; tick++)
        {
            await Ticks(1);
            time += 1f / 60f;
            for (int i = 0; i < n; i++)
            {
                Soldier s = match.Soldiers[i];
                if (s.Sliding && !sliding[i]) HabitOf(s).Slides++;
                sliding[i] = s.Sliding;
                if (!s.Alive) continue;
                if (life[i] != s.Life) (life[i], left[i], born[i]) = (s.Life, false, time);
                if (left[i] || solo || map.AtBase(s.Team, s.GlobalPosition)) continue;
                left[i] = true;
                leaves.Add(time - born[i]);
            }
            if (tick % 30 == 0 && _args.ContainsKey("iz"))
                foreach (Soldier s in match.Soldiers.Where(s => s.Alive))
                    trace.AppendLine(string.Create(CultureInfo.InvariantCulture, $"{name};{time:0.0};{s.Id};{(int)s.Team};{s.GlobalPosition.X:0.0};{s.GlobalPosition.Z:0.0};{s.Age:0.0};{bots[s.Id].Doing}"));
            if (time < SkipStart || tick % 6 != 0) continue;
            bool clump = false;
            if (!solo && tick % 30 == 0)
            {
                foreach (Soldier s in match.Soldiers.Where(s => s.Alive)) seen[s.Id].Add(s.GlobalPosition);
                foreach (Team team in new[] { Team.Blue, Team.Red }) moments.Add([.. match.Soldiers.Where(s => s.Alive && s.Team == team).Select(s => s.Id)]);
            }
            for (int i = 0; i < n; i++)
            {
                Soldier s = match.Soldiers[i];
                if (!s.Alive) continue;
                Vector3 p = s.GlobalPosition;
                foreach (Vector3 c in routes.Corners) if (c.DistanceTo(p) < 8f) corners.Add(c);
                Habit habit = HabitOf(s);
                if (bots[i].Doing == "savas") (habit.FightTicks, habit.FightSpeed) = (habit.FightTicks + 1, habit.FightSpeed + s.HorizontalSpeed);
                else if (s.Age > Leaving) (habit.Samples, habit.Edge) = (habit.Samples + 1, habit.Edge + routes.Flank(p));
                samples++;
                alive[i]++;
                cells.Add((Mathf.FloorToInt(p.X / 8f), Mathf.FloorToInt(p.Z / 8f)));
                int near = match.Soldiers.Count(o => o != s && o.Alive && (solo || o.Team == s.Team) && o.GlobalPosition.DistanceTo(p) < NearMate);
                mates += near;
                if (near >= 3) (crowded, clump) = (crowded + 1, true);
                if (map.AtBase(s.Team, p) || (solo && map.AtBase(1 - s.Team, p))) own[i]++;
                else if (map.AtBase(1 - s.Team, p)) foe++;
                else if (areas.Any(z => z.Contains(p))) area++;
                if (s.Age > Leaving)
                {
                    grown++;
                    if (!solo && map.AtBase(s.Team, p)) loiter++;
                }
                float advance = map.Advance(s.Team, p);
                if (advance < 0.33f) rear++;
                if (advance is < 0.27f or > 0.73f) continue;
                away++;
                lanes[Enumerable.Range(0, ways.Count).MinBy(l => Away(ways[l], p))]++;
            }
            if (clump) clumped++;
        }
        if (_args.TryGetValue("iz", out string? file)) System.IO.File.AppendAllText(file, trace.ToString());

        var walkable = new HashSet<(int, int)>();
        Vector3[] ground = map.Walkable.GetVertices();
        (float west, float east, float north, float south) = (ground.Min(v => v.X), ground.Max(v => v.X), ground.Min(v => v.Z), ground.Max(v => v.Z));
        for (float x = west + 1f; x < east; x += 2f)
        for (float z = north + 1f; z < south; z += 2f)
        {
            Vector3 at = NavigationServer3D.MapGetClosestPoint(map.NavigationMap, new Vector3(x, 0.3f, z));
            if (new Vector2(at.X - x, at.Z - z).Length() < 0.1f) walkable.Add((Mathf.FloorToInt(x / 8f), Mathf.FloorToInt(z / 8f)));
        }
        leaves.Sort();
        float Part(int count, int of) => 100f * count / Math.Max(1, of);
        GD.Print($"  {name}: {time:0} sn, skor {match.ScoreOf(Team.Blue)}-{match.ScoreOf(Team.Red)}, atış {match.Shots}, ölüm {deaths}");
        return new Spread
        {
            Own = Part(own.Sum(), samples), Foe = Part(foe, samples), Area = Part(area, samples), Road = Part(samples - own.Sum() - foe - area, samples),
            WorstOwn = Enumerable.Range(0, n).Max(i => Part(own[i], alive[i])), Rear = Part(rear, samples), Loiter = Part(loiter, grown),
            Mates = (float)mates / Math.Max(1, samples), Crowded = Part(crowded, samples), Camped = Part(camped, deaths),
            Leave = leaves.Count == 0 ? 0f : leaves[leaves.Count / 2], LateLeave = leaves.Count == 0 ? 0f : leaves[leaves.Count * 9 / 10],
            Lanes = [.. lanes.Select(l => Part(l, away))], Cells = Part(cells.Count, walkable.Union(cells).Count()),
            Stuck = match.StuckCount / Math.Max(1f, time / 60f * n), Clump = clumped / 10f, Chance = ByChance(moments, seen), Corners = corners.Count, AllCorners = routes.Corners.Count,
            Paths = match.Tactics.Paths / Math.Max(1f, time * n), Rays = match.Tactics.Rays / Math.Max(1f, time * n),
        };
    }

    /// <summary>Noktanın yola uzaklığı.</summary>
    private static float Away(Vector3[] way, Vector3 p)
    {
        float least = float.MaxValue;
        for (int i = 0; i < way.Length; i += 3) least = Mathf.Min(least, way[i].DistanceSquaredTo(p));
        return least;
    }
}
