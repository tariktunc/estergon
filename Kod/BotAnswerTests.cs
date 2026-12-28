using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>Botların yeteneklere karşılığı: KANAT'ta fırlama, KALE'den ve keskiden çekilme, takım yeteneklerini açma, doğuş süzgeci. "--test=yetenekbot"; "yetenek" denemesinin de içinde.</summary>
public partial class Tests
{
    private static BotController MindOf(Soldier bot) => bot.GetChildren().OfType<BotController>().Single();

    private async Task BotAnswers()
    {
        await BotFlies();
        await BotYields();
        await BotShuns();
        await BotTeamPowers();
        await CalmSpawns();
    }

    /// <summary>Kurulu sahne: önü açık yerde kıpırdamayan oyuncu ve karşısında tek bot.</summary>
    private async Task<(Match Match, Soldier Me, Soldier Bot, BotController Mind)> Duel(Difficulty level, ulong seed)
    {
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.TeamBattle, TeamSize = 1, Difficulty = level, BotSeed = seed }, captureMouse: false);
        Silence(match);
        foreach (Soldier s in match.Soldiers) s.Cmd = default;
        await Until(() => !match.Frozen, 10f);
        Soldier me = match.LocalSoldier!, bot = match.Soldiers.First(s => s.Team != me.Team);
        BotController mind = MindOf(bot);
        mind.Reseed(seed * 2654435761UL);
        return (match, me, bot, mind);
    }

    private readonly Dictionary<float, Vector3> _ground = []; // Bu denemeler hep ilk haritada

    /// <summary>
    /// Doğuya uzanan açık, düz bir şerit; iki üssün de dışında. Açık (Open) mavinin üssündedir: kırmızı bot orada hiçbir işine bakmadan
    /// kendi hedefine yürür (OffLimits), davranışı ölçülmez.
    /// </summary>
    private Vector3 Ground(Match match, float length)
    {
        if (_ground.TryGetValue(length, out Vector3 best)) return best;
        best = Vector3.Inf;
        float least = float.MaxValue;
        for (float x = -60f; x < 60f; x += 1f)
            for (float z = -60f; z < 60f; z += 1f)
            {
                Vector3 from = NavigationServer3D.MapGetClosestPoint(match.Map.NavigationMap, new Vector3(x, 0.3f, z));
                if (Mathf.Abs(from.X - x) > 0.1f || Mathf.Abs(from.Z - z) > 0.1f) continue;
                bool Fits(float along) => Enumerable.Range(-2, 5).All(side => match.Tactics.Routes.Open(from + new Vector3(along, 0f, side)))
                    && Mathf.Abs(NavigationServer3D.MapGetClosestPoint(match.Map.NavigationMap, from + Vector3.Right * along).Y - from.Y) < 0.1f
                    && !match.Tactics.OffLimits(Team.Red, from + Vector3.Right * along) && !match.Tactics.OffLimits(Team.Blue, from + Vector3.Right * along);
                if (from.Length() >= least || !Enumerable.Range(-2, (int)length + 3).All(i => Fits(i))) continue;
                (best, least) = (from, from.Length());
            }
        Check(best.IsFinite(), $"{length:0} metrelik açık yer bulundu: {best}");
        return _ground[length] = best;
    }

    /// <summary>KANAT açık, rakip görüşte, yer açık: her bot fırlar. Rakip görünmezse yoluna fırlar; dar yerde duvara fırlamaz.</summary>
    private async Task BotFlies()
    {
        SpeedUp(4);
        const float yaw = -Mathf.Pi / 2f;
        const int Tries = 9;
        int flew = 0, twice = 0, total = 0;
        for (int i = 0; i < Tries; i++)
        {
            (Match match, Soldier me, Soldier bot, BotController mind) = await Duel(Difficulty.Hard, (ulong)i + 1);
            Vector3 ground = Ground(match, 18f);
            await Wear(match, me, CharacterKind.Ceri, ground, yaw);
            await Wear(match, bot, CharacterKind.Toygar, ground + Vector3.Right * 12f, yaw + Mathf.Pi);
            match.Player!.Scripted = new SoldierCommand { Yaw = yaw };
            bot.Skill.Fill(charge: 100f, rested: true);
            bot.Cmd = Press(2, yaw + Mathf.Pi);
            await Ticks(2);
            bot.Cmd = new SoldierCommand { Yaw = yaw + Mathf.Pi };
            await Until(() => bot.Skill.Active(SkillSlot.Power), 2f);
            int left = bot.Skill.Dashes, dashes = 0;
            mind.SetPhysicsProcess(true);
            for (int t = 0; t < 9 * 60 && bot.Skill.Active(SkillSlot.Power); t++)
            {
                await Ticks(1);
                if (me.Health < 60f) me.Heal(100f); // Rakip görüşte kalsın.
                if (bot.Skill.Dashes < left) dashes++;
                left = bot.Skill.Dashes;
            }
            total += dashes;
            if (dashes > 0) flew++;
            if (dashes > 1) twice++;
        }
        Check(flew == Tries && twice >= Tries - 2, $"KANAT'taki bot, rakip görüşteyken açık yerde fırlar ({Tries} denemede {flew}; en az iki kez {twice}; toplam {total})");
        SpeedUp(1);
    }

    /// <summary>Zor ve orta bot KALE'den ateş ederek açılır, kolay bot açılmaz; kalkanı olmayan TUNGA'dan kaçmaz.</summary>
    private async Task BotYields()
    {
        SpeedUp(4);
        const float yaw = -Mathf.Pi / 2f;
        const int Tries = 16;
        async Task<(int Away, int Fired)> Count(Difficulty level, bool fort, int tries = Tries)
        {
            int away = 0, fired = 0;
            for (int i = 0; i < tries; i++)
            {
                (Match match, Soldier me, Soldier bot, BotController mind) = await Duel(level, (ulong)i + 1);
                Vector3 ground = Ground(match, 18f);
                await Wear(match, me, CharacterKind.Tunga, ground, yaw);
                await Wear(match, bot, CharacterKind.Ceri, ground + Vector3.Right * 8f, yaw + Mathf.Pi);
                bot.Main.Equip(WeaponKind.Carbine); // Dürbünlü ya da saçmalı silah kendi uzaklığını arardı.
                me.Skill.Fill(charge: fort ? 100f : 0f, rested: true);
                match.Player!.Scripted = Press(2, yaw);
                await Ticks(2);
                match.Player.Scripted = new SoldierCommand { Yaw = yaw };
                if (fort) await Until(() => me.Skill.Active(SkillSlot.Power), 2f);
                int shots = match.Shots;
                mind.SetPhysicsProcess(true);
                float far = 0f;
                for (int t = 0; t < 110 && me.Alive && (!fort || me.Skill.Shielded); t++)
                {
                    if (bot.Main.Spec.Kind != WeaponKind.Carbine) bot.Main.Equip(WeaponKind.Carbine);
                    await Ticks(1);
                    if (me.Health < 70f) me.Heal(100f);
                    if (fort && me.Skill.Shield < 20f) me.Skill.GiveShield(SkillTable.Kale.Self, 4f); // Zor bot kalkanı bir saniyede kırar; burada çekilme kararı sınanır.
                    far = Mathf.Max(far, bot.GlobalPosition.DistanceTo(me.GlobalPosition));
                }
                if (far > 11f) away++;
                if (match.Shots > shots) fired++;
            }
            return (away, fired);
        }
        (int hard, int fire) = await Count(Difficulty.Hard, true, 3 * Tries); // Zar atılan oranlar: üç kat denenir.
        (int normal, _) = await Count(Difficulty.Normal, true, 3 * Tries);
        (int easy, _) = await Count(Difficulty.Easy, true);
        (int bare, _) = await Count(Difficulty.Hard, false);
        Check(hard >= 21 && normal >= 6 && hard > normal, $"rakip KALE'deyken 8 metreden açılır: zor {hard}, orta {normal} ({3 * Tries} denemede)");
        Check(easy <= hard / 6 && hard >= 3 * bare + 15 && fire >= 36, $"kolay bot KALE'den çekilmez ({Tries} denemede {easy}); KALE yokken zor bot da çekilmez ({bare}); açılırken ateş eder ({fire})");
        SpeedUp(1);
    }

    /// <summary>Keskili, botun hedefi değilken de fark edilir: arkadan gelen ve başka rakiple uğraşırken yandan gelen keskiden çekilir. Yetenekler kapalıyken bu yok.</summary>
    private async Task BotShuns()
    {
        SpeedUp(4);
        Scene s = await Stage(CharacterKind.Barlas);
        (Match match, Soldier me, Soldier other) = (s.Match, s.Me, s.Foes[1]);
        const int Tries = 10;
        int behind = 0, turned = 0;
        foreach (bool busy in new[] { false, true })
            for (int i = 0; i < Tries; i++)
            {
                Soldier bot = s.Foes[0];
                BotController mind = MindOf(bot);
                mind.SetPhysicsProcess(false);
                mind.Level = Difficulty.Hard; // On keskiden dokuzundan kaçar.
                bot.Cmd = default;
                await Until(() => me.Alive && bot.Alive, 12f);
                Vector3 from = s.At(7f);
                await Wear(match, bot, CharacterKind.Ceri, from, s.Yaw); // Sırtı oyuncuya dönük
                await Wear(match, me, CharacterKind.Barlas, s.At(1.5f), s.Yaw);
                Soldier decoy = s.Mate;
                if (busy) await Wear(match, decoy, CharacterKind.Ceri, s.At(14f), s.Yaw + Mathf.Pi);
                else match.Teleport(decoy, match.Map.SpawnsOf(decoy.Team)[decoy.Id], 0f);
                me.Skill.Fill(rested: true);
                await Use(s, 0, new SoldierCommand { Yaw = s.Yaw });
                await Until(() => me.Cutting, 2f);
                mind.SetPhysicsProcess(true);
                float gap = 0f;
                for (int t = 0; t < 150 && bot.Alive && me.Cutting; t++)
                {
                    await Ticks(1);
                    decoy.Skill.GiveShield(500f, 1f); // Bot birini düşürüp denemeyi bitirmesin.
                    me.Skill.GiveShield(500f, 1f);
                    gap = Mathf.Max(gap, bot.GlobalPosition.DistanceTo(me.GlobalPosition));
                }
                mind.SetPhysicsProcess(false);
                bot.Cmd = default;
                if (gap > 7f) { if (busy) turned++; else behind++; }
                else GD.Print($"    kaçmadı: {(busy ? "meşgul" : "arkadan")} {i}, en çok {gap:0.0} m, bot {bot.GlobalPosition} {(bot.Alive ? "sağ" : "düştü")}, keskili {me.GlobalPosition}, keski {me.Cutting}, kaçar {typeof(BotController).GetField("_flees", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(mind)}");
                await Until(() => !me.Skill.Active(SkillSlot.One), 9f);
            }
        Check(behind >= 6, $"arkasından gelen keskiyi duyup çekilir ({Tries} denemede {behind})");
        Check(turned >= 6, $"başka rakiple çatışırken gelen keskiyi hedef alıp çekilir ({Tries} denemede {turned})");
        SpeedUp(1);
    }

    /// <summary>SEMAVER, KALE ve GÜMBÜRTÜ'nün uygun anı: botun kararı durum durum sorulur.</summary>
    private async Task BotTeamPowers()
    {
        SpeedUp(4);
        Scene s = await Stage(CharacterKind.Ceri);
        (Match match, Soldier bot, Soldier mate) = (s.Match, s.Mate, s.Other);
        BotSense Sense(Soldier? rival, float unseen) => new(match, bot, rival, rival is not null && unseen <= 0f, rival is null ? float.PositiveInfinity : rival.GlobalPosition.DistanceTo(bot.GlobalPosition), unseen, Difficulty.Hard, null);
        bool Wants(Soldier? rival = null, float unseen = 5f) => bot.Skill.Set.BotWants(Sense(rival, unseen), SkillSlot.Power);
        Vector3 far = match.Map.SpawnsOf(bot.Team)[0], away = match.Map.SpawnsOf(s.Foes[0].Team)[0];

        await Wear(match, s.Me, CharacterKind.Ceri, match.Map.SpawnsOf(bot.Team)[1]); // Sahnenin ortasındaki oyuncu da arkadaş sayılırdı.
        await Wear(match, bot, CharacterKind.Ceri, s.Home, s.Yaw);
        await Wear(match, mate, CharacterKind.Ceri, far);
        bool healthy = Wants();
        match.ApplyDamage(s.Foes[0], bot, 60f, false);
        await Ticks(1);
        Check(!healthy && Wants() && !Wants(s.Foes[0], 0f), "SEMAVER: yalnız ama yaralı ve görülmeyen bot kurar; sağlamken ve görülürken kurmaz");

        await Wear(match, bot, CharacterKind.Tunga, s.Home, s.Yaw);
        await Wear(match, s.Foes[0], CharacterKind.Ceri, s.At(10f));
        bool close = Wants(s.Foes[0], 0f), idle = Wants();
        await Wear(match, s.Foes[0], CharacterKind.Ceri, s.At(14f));
        Check(close && !idle, "KALE: yakındaki rakibin karşısında yalnızken de açılır, boşa açılmaz");
        await Wear(match, mate, CharacterKind.Ceri, s.At(-1f, 1.2f));
        Check(Wants(s.Foes[0], 0f) && !Wants(), "KALE: çatışmada yanında bir arkadaşı olması yeter, çatışma yokken yetmez");

        await Wear(match, bot, CharacterKind.Yaman, s.Home, s.Yaw);
        Silence(match);
        await Wear(match, s.Foes[0], CharacterKind.Ceri, s.At(9f));
        typeof(BotController).GetField("_yaw", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(MindOf(bot), s.Yaw);
        s.Foes[0].Cmd = new SoldierCommand { Yaw = s.Yaw + Mathf.Pi };
        await Ticks(1);
        bool faced = Wants(s.Foes[0], 0f);
        s.Foes[0].Cmd = new SoldierCommand { Yaw = s.Yaw };
        await Ticks(1);
        bool pair = Wants(s.Foes[0], 0f);
        await Wear(match, mate, CharacterKind.Ceri, far);
        bool single = Wants(s.Foes[0], 0f);
        await Wear(match, s.Foes[1], CharacterKind.Ceri, s.At(9f, 1.5f));
        bool two = Wants(s.Foes[0], 0f);
        Check(pair && !faced && !single && two, $"GÜMBÜRTÜ: sırtı dönük bir rakibe arkadaşıyla, yalnızken iki rakibe vurulur ({pair}, bakana {faced}, {single}, {two})");
        await Wear(match, s.Foes[0], CharacterKind.Ceri, away);
        SpeedUp(1);
    }

    /// <summary>Yetenekler açıkken rakibin yakınındaki ve gördüğü doğuş noktası seçilmez; hepsi elenirse en iyi puanlı seçilir. Kapalıyken seçim eskisi gibidir.</summary>
    private async Task CalmSpawns()
    {
        SpeedUp(4);
        Scene s = await Stage(CharacterKind.Ceri);
        Match match = s.Match;
        Soldier born = s.Mate, foe = s.Foes[0];
        MethodInfo pick = typeof(Match).GetMethod("PickSpawn", BindingFlags.NonPublic | BindingFlags.Instance)!, watched = typeof(Match).GetMethod("Watched", BindingFlags.NonPublic | BindingFlags.Instance)!;
        IReadOnlyList<Vector3> spots = match.Map.SpawnsOf(born.Team);
        bool Bad(Vector3 p) => (bool)watched.Invoke(match, [born, p])!;
        int Wrong()
        {
            int wrong = 0;
            for (int i = 0; i < 100; i++) wrong += Bad((Vector3)pick.Invoke(match, [born])!) ? 1 : 0;
            return wrong;
        }
        int mixed = 0, on = 0, off = 0, all = 0;
        foreach (Vector3 near in spots)
            for (int turn = 0; turn < 12; turn++)
            {
                Vector3 at = NavigationServer3D.MapGetClosestPoint(match.Map.NavigationMap, near + Vector3.Right.Rotated(Vector3.Up, turn * Mathf.Tau / 12f) * 21f);
                match.Teleport(foe, at, 0f);
                await Ticks(1);
                int bad = spots.Count(Bad);
                if (bad == spots.Count) all++;
                if (bad == 0 || bad == spots.Count) continue;
                mixed++;
                on += Wrong();
                Skills.Turn(false);
                off += Wrong();
                Skills.Turn(true);
            }
        Check(mixed > 0 && on == 0, $"rakibin gördüğü ya da 20 metresindeki noktada doğulmaz ({mixed} durumda {on}; süzgeçsiz {off})");
        match.Teleport(foe, spots[0], 0f);
        foreach (Soldier one in s.Foes.Skip(1)) match.Teleport(one, spots[^1], 0f);
        await Ticks(1);
        Check(spots.Contains((Vector3)pick.Invoke(match, [born])!), $"her nokta elenirse de bir nokta bulunur ({all} durumda hepsi elendi)");
        SpeedUp(1);
    }
}
