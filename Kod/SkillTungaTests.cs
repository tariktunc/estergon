using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>TUNGA'nın yetenekleri, köpük ve botların nesnelerle işi. "--test=yetenek" ile koşar; yalnız kendisi: "--test=yetenektunga".</summary>
public partial class Tests
{
    private async Task TungaSkills()
    {
        SpeedUp(4);
        Scene s = await Stage(CharacterKind.Tunga);
        (Match match, Soldier me, Soldier mate, Soldier other, Soldier[] foes) = (s.Match, s.Me, s.Mate, s.Other, s.Foes);
        SkillState skill = me.Skill;
        var ahead = new SoldierCommand { Yaw = s.Yaw };
        List<(SkillSlot Slot, Refusal Reason)> denied = [];
        List<AudioStream> heard = [];
        match.SkillDenied += (slot, reason) => denied.Add((slot, reason));
        match.Effects.Sounded += (_, stream) => heard.Add(stream);

        // OMUZ ZIRHI
        await Use(s, 0, ahead);
        Check(skill.Shield == 20f && skill.Active(SkillSlot.One) && heard.Contains(SkillAudio.Plate) && skill.Lowered, "E: OMUZ ZIRHI 20 kalkan, sesi ve silah inişi");
        int shots = match.Shots;
        match.Player!.Scripted = ahead with { Fire = true };
        await Ticks(12);
        Check(match.Shots == shots, "ilk 0,4 saniye ateş yok");
        await Ticks(20);
        Check(match.Shots > shots, "sonra ateş edilir");
        match.Player.Scripted = ahead;
        match.ApplyDamage(foes[0], me, 10f, false);
        Check(me.Health == 100f && skill.Shield < 11f, "zırh hasarı emdi");
        await Until(() => !skill.Active(SkillSlot.One), 6f);
        Check(skill.Shield == 0f && skill.Rest(SkillSlot.One) > 19f, "5 saniyede bitti, 20 saniye bekleme");

        // KALE
        await Wear(match, mate, CharacterKind.Ceri, s.At(6f), s.Yaw);
        await Wear(match, other, CharacterKind.Ceri, s.At(10f), s.Yaw);
        await Wear(match, foes[0], CharacterKind.Ceri, s.At(4f, 2f), s.Yaw);
        skill.Fill(charge: 100f);
        await Use(s, 2, ahead);
        Check(skill.Shield == 0f && heard.Contains(SkillAudio.Fort), "T: KALE hazırlanıyor, sesi başladı");
        await Until(() => skill.Active(SkillSlot.Power), 2f);
        Check(skill.Shield == 40f && mate.Skill.Shield == 15f && other.Skill.Shield == 0f && foes[0].Skill.Shield == 0f, "kendine 40, 8 metredeki arkadaşa 15; uzaktakine ve rakibe yok");
        await Ticks(4);
        Check(match.Effects.Skill!.Plates == 2, "arkadaşın omuzlarında iki levha");
        await Until(() => !skill.Active(SkillSlot.Power), 9f);
        await Ticks(4);
        Check(skill.Shield == 0f && mate.Skill.Shield == 0f && match.Effects.Skill.Plates == 0, "8 saniyede ikisi de bitti");
        match.Teleport(other, s.At(5f), s.Yaw);
        skill.Fill(charge: 100f);
        await Use(s, 2, ahead);
        await Until(() => skill.Active(SkillSlot.Power), 2f);
        Check(skill.Shield == 40f && mate.Skill.Shield == 0f && other.Skill.Shield == 15f, "aynı arkadaş 20 saniyede bir alır, öbürü alır");
        match.ApplyDamage(foes[1], me, 41f, false);
        Check(me.Health is > 99f and < 100.5f && skill.Active(SkillSlot.Power), $"kırılan kalkan T'yi bitirmez ({me.Health:0.0})");
        match.ApplyDamage(me, me, 999f, false);
        await Ticks(2);
        Check(!skill.Active(SkillSlot.Power) && other.Skill.Shield == 15f, "TUNGA ölünce kendi T'si biter, arkadaşın kalkanı süresini doldurur");
        await Until(() => me.Alive, 10f);

        // KÖPÜK
        match.Teleport(me, s.Home, s.Yaw);
        await Park(s);
        denied.Clear();
        skill.Fill(rested: true);
        await Use(s, 1, s.Facing(s.At(9f)));
        Check(match.Objects.Count == 1 && match.Objects[0].Place.DistanceTo(s.At(9f)) < 0.5f, "R: KÖPÜK bakılan yere düştü");
        SkillObject foam = match.Objects[0];
        await Ticks(40);
        Check(match.Effects.Skill.Foams == 1, "köpük görünüyor");
        await Wear(match, foes[0], CharacterKind.Ceri, s.At(9f, 3f), s.Yaw);
        await Wear(match, foes[1], CharacterKind.Ceri, s.At(13f), s.Yaw);
        await Wear(match, mate, CharacterKind.Ceri, s.At(8f), s.Yaw);
        await Ticks(3);
        Check(foes[0].Skill.Slowed && !foes[1].Skill.Slowed && !mate.Skill.Slowed, "3,5 metre içindeki rakip yavaş; dışarıdaki ve arkadaş değil");
        foes[0].Cmd = new SoldierCommand { Yaw = s.Yaw, Move = new Vector2(-1f, 0f) };
        float fastest = 0f;
        for (int i = 0; i < 40; i++)
        {
            await Ticks(1);
            if (i > 10) fastest = Mathf.Max(fastest, foes[0].HorizontalSpeed);
        }
        Check(fastest is > 2.5f and <= SkillTable.SlowSpeed + 0.01f, $"köpükte 3,4 m/sn'yi geçemez ({fastest:0.00})");
        foes[0].Cmd = new SoldierCommand { Yaw = s.Yaw };
        match.Teleport(foes[0], s.At(9f) + Vector3.Up * 1.2f, s.Yaw);
        foes[0].EndProtection();
        await Ticks(1);
        Check(foam.Covers(s.At(9f) + Vector3.Up * 1.2f, SkillTable.Kopuk.Height) && !foam.Covers(s.At(9f) + Vector3.Up * 1.4f, SkillTable.Kopuk.Height), "1,3 metreye kadar havada da tutar");
        match.Teleport(foes[0], s.At(1f, 2f), s.Yaw);
        await Ticks(20);
        Check(!foes[0].Skill.Slowed, "çıkınca yavaşlama hemen biter");
        await Until(() => match.Objects.Count == 0, 9f);
        Near(foam.Age, 7f, 0.1f, "köpük 7 saniye durdu");

        // Yer: duvar, rakip üssü, boşluk
        Vector3 spawn = match.Map.SpawnsOf(foes[0].Team)[0];
        match.Teleport(me, spawn, match.Map.SpawnYaw(foes[0].Team));
        skill.Fill(rested: true);
        await Use(s, 1, new SoldierCommand { Yaw = me.Cmd.Yaw, Pitch = -1.2f });
        Check(denied.LastOrDefault() == (SkillSlot.Two, Refusal.Nowhere) && match.Objects.Count == 0 && skill.Rest(SkillSlot.Two) == 0f, "rakibin doğuş yerine köpük atılmaz, yetenek harcanmaz");
        match.Teleport(me, s.Home + Vector3.Up * 40f, s.Yaw);
        denied.Clear();
        await Use(s, 1, ahead);
        Check(denied.LastOrDefault() == (SkillSlot.Two, Refusal.Nowhere), "altında zemin olmayan yere atılmaz");
        int tried = 0, walls = 0, bad = 0;
        foreach (Vector3 from in match.Map.HotSpots)
        {
            match.Teleport(me, from, 0f);
            await Ticks(1);
            for (int i = 0; i < 16; i++)
            {
                var aim = new Vector2(i * Mathf.Tau / 16f, i % 3 * 0.15f - 0.2f);
                if (!match.FindPlace(me, aim, SkillTable.Kopuk.Reach, out Vector3 place)) continue;
                tried++;
                if (match.Grenades.Trace(place + Vector3.Up * 0.15f, place + Vector3.Down * 0.3f, out Vector3 floor, out Vector3 up) && floor.DistanceTo(place) < 0.05f && up.Y > 0.7f
                    && !match.Grenades.Trace(place + Vector3.Up * 0.05f, place + Vector3.Up * 0.4f, out _, out _) && place.DistanceTo(me.EyePosition) < SkillTable.Kopuk.Reach + SkillTable.GroundDepth) continue;
                bad++;
            }
        }
        match.Teleport(me, s.Home, s.Yaw);
        for (int i = 0; i < 32 && walls == 0; i++) // Yakın duvar: köpük arkasına taşmaz.
        {
            float yaw = i * Mathf.Tau / 32f;
            foreach (Vector3 from in match.Map.HotSpots)
            {
                Vector3 way = new Basis(Vector3.Up, yaw) * Vector3.Forward;
                if (!match.Grenades.Trace(from + Vector3.Up * 0.8f, from + Vector3.Up * 0.8f + way * 6f, out Vector3 wall, out Vector3 normal) || Mathf.Abs(normal.Y) > 0.1f || wall.DistanceTo(from) < 2f) continue;
                match.Put(me, SkillKind.Kopuk, from + way * (wall.DistanceTo(from + Vector3.Up * 0.8f) - 1f), 0f);
                Vector3 behind = match.Objects[^1].Place + way * 2f;
                if (match.Grenades.Trace(match.Objects[^1].Place + Vector3.Up * 0.5f, behind + Vector3.Up * 0.5f, out _, out _))
                {
                    walls++;
                    Check(!match.Objects[^1].Covers(behind, 1.3f) && match.Objects[^1].Covers(match.Objects[^1].Place - way * 1f, 1.3f), "köpük duvarın arkasına geçmez");
                    break;
                }
            }
        }
        Check(tried > 40 && bad == 0 && walls > 0, $"{tried} bakışta bulunan yerlerin hepsi düz zeminde ({bad} hatalı)");
        for (int i = 0; i < 6; i++) match.Put(me, SkillKind.Kopuk, s.At(2f + i), 0f);
        Check(match.Objects.Count == 4, "haritada en çok dört köpük durur, yenisi en eskisini kaldırır");
        Check(match.AskSwitch() == SwitchAnswer.Done && match.Objects.All(o => !match.Ours(o, me)), "takım değiştirenin köpüğü eski takımında kalır");

        await BotsAndObjects();
        SpeedUp(1);
    }

    /// <summary>Botlar: köpüğün çevresinden dolanır, geçit kapalıysa içinden geçer, semavere bomba atar, yavaşlayanı duyar; ÇERİ ve TUNGA'yı kullanır.</summary>
    private async Task BotsAndObjects()
    {
        GameSettings.Look = CharacterKind.Tunga;
        GD.Seed(7);
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.TeamBattle, TeamSize = 1, Difficulty = Difficulty.Hard }, captureMouse: false);
        match.Player!.Scripted = default(SoldierCommand);
        Soldier me = match.LocalSoldier!, bot = match.Soldiers.First(x => x != me);
        await Until(() => !match.Frozen, 10f);
        (Vector3 home, float yaw) = Clearing(match);
        Vector3 way = new Basis(Vector3.Up, yaw) * Vector3.Forward;
        match.Teleport(me, match.Map.SpawnsOf(me.Team)[0], 0f);
        BotController mind = bot.GetChildren().OfType<BotController>().Single();
        System.Reflection.MethodInfo go = typeof(BotController).GetMethod("Investigate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        async Task<(int Inside, float Time)> Cross(bool foam)
        {
            match.Teleport(bot, home, yaw);
            await Ticks(2);
            if (foam) match.Put(me, SkillKind.Kopuk, home + way * 7f, 0f);
            Vector3 goal = home + way * 14f;
            int inside = 0, ticks = 0;
            for (; ticks < 420 && bot.GlobalPosition.DistanceTo(goal) > 2.5f; ticks++)
            {
                if (ticks % 30 == 0) go.Invoke(mind, [goal]);
                await Ticks(1);
                if (match.FoamAt(bot, bot.GlobalPosition) is not null) inside++;
            }
            return (inside, ticks / 60f);
        }
        (int _, float free) = await Cross(false);
        (int inside, float round) = await Cross(true);
        Check(inside == 0 && round < 7f, $"bot köpüğün çevresinden dolandı ({free:0.0} sn yerine {round:0.0} sn, içinde {inside} adım)");
        int stuck = match.StuckCount;
        await Until(() => match.Objects.Count == 0, 9f);
        Check(match.StuckCount - stuck <= 1, "dolanırken takılmadı");

        // Uzun yol: köpükler yolun üstünde, geçitlerde de; bot hepsinde varır
        var tactics = (BotTactics)typeof(BotController).GetField("_tactics", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(mind)!;
        foreach (bool foams in new[] { false, true })
        {
        int arrived = 0, runs = 0;
        float slowest = 0f;
        stuck = match.StuckCount;
        foreach (Vector3 spot in match.Map.HotSpots.Where(p => !tactics.OffLimits(bot.Team, p)).Take(6)) // Bot rakibin üssüne gitmez.
        {
            Vector3 from = match.Map.SpawnsOf(bot.Team)[0];
            Vector3[] path = NavigationServer3D.MapGetPath(match.Map.NavigationMap, from, spot, true);
            if (path.Length < 3) continue;
            runs++;
            match.Teleport(bot, from, 0f);
            await Ticks(2);
            float length = 0f;
            for (int i = 1; i < path.Length; i++) length += path[i].DistanceTo(path[i - 1]);
            int ticks = 0;
            for (; ticks < 60 * 60 && bot.GlobalPosition.DistanceTo(path[^1]) > 3f; ticks++)
            {
                if (ticks % 30 == 0) go.Invoke(mind, [path[^1]]);
                if (foams && ticks % 400 == 0) for (int k = 1; k <= 4; k++) match.Put(me, SkillKind.Kopuk, path[Mathf.Min(path.Length - 1, k * path.Length / 5)], 0f);
                await Ticks(1);
            }
            if (ticks < 60 * 60) arrived++;
            slowest = Mathf.Max(slowest, ticks / 60f / (length / 7.3f));
        }
        Check(runs > 2 && arrived == runs, $"yolun üstünde {(foams ? "dört köpük varken" : "köpük yokken")} bot {runs} yolun {arrived} tanesinde vardı (en yavaşı koşudan {slowest:0.0} kat uzun, takılma {match.StuckCount - stuck})");
        }
        await Until(() => match.Objects.Count == 0, 9f);

        // Yavaşlayanı duyar
        match.Teleport(bot, home + way * 8f, yaw); // Sırtı dönük
        match.Teleport(me, home + way, yaw);
        System.Reflection.FieldInfo heard = typeof(BotController).GetField("_heard", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        heard.SetValue(mind, 0f);
        match.Player.Scripted = new SoldierCommand { Yaw = yaw, Move = new Vector2(1f, 0f) };
        bool noticed = false;
        for (int i = 0; i < 300 && !noticed; i++)
        {
            me.Skill.Slow = 0.5f;
            if (i % 60 == 0) match.Player.Scripted = new SoldierCommand { Yaw = yaw, Move = new Vector2(i % 120 == 0 ? 1f : -1f, 0f) };
            await Ticks(1);
            noticed = (float)heard.GetValue(mind)! > 0f || mind.Target == me;
        }
        Check(noticed, "yavaşlatılanın yürüyüşünü bot duyar");
        match.Player.Scripted = default(SoldierCommand);
        match.Teleport(me, match.Map.SpawnsOf(me.Team)[0], 0f);

        // Semavere bomba
        int thrown = 0;
        match.Grenades.Burst += (kind, owner, _) => { if (kind == GrenadeKind.Frag && owner == bot) thrown++; };
        bool broken = false;
        match.ObjectOver += (o, b) => broken |= o.Kind == SkillKind.Semaver && b;
        // Maçtaki gibi: semaver uğrak yerlerde durur, bot ona 20 metreden yürür. Tek yerde denenmez; açık zeminde bomba hedefi aşıp yuvarlanabilir, bot o atıştan vazgeçer.
        Vector3[] spots = [.. match.Map.HotSpots.Where(p => !tactics.OffLimits(bot.Team, p))];
        for (int i = 0; i < 12 && !broken; i++)
        {
            Vector3[] path = NavigationServer3D.MapGetPath(match.Map.NavigationMap, match.Map.SpawnsOf(bot.Team)[0], spots[i % spots.Length], true);
            int at = path.Length - 1;
            while (at > 0 && path[at].DistanceTo(path[^1]) < 20f) at--;
            float gap = path[at].DistanceTo(path[^1]);
            Vector3 start = gap <= 20f ? path[at] : path[at].Lerp(path[at + 1], Mathf.Clamp((gap - 20f) / path[at].DistanceTo(path[at + 1]), 0f, 1f));
            match.Teleport(bot, start, yaw);
            bot.Belt.Refill();
            typeof(BotController).GetField("_lobRest", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(mind, 0f);
            match.Put(me, SkillKind.Semaver, path[^1], 0f);
            for (int ticks = 0; ticks < 660 && !broken && match.Objects.Count > 0; ticks++)
            {
                if (ticks % 30 == 0) go.Invoke(mind, [path[^1]]);
                await Ticks(1);
            }
        }
        Check(broken && thrown > 0, $"bot rakibin semaverini bombayla kırdı ({thrown} bomba)");

        // Gerçek maç: iki karakterin altı yeteneği
        SpeedUp(8);
        match = _main.StartMatch(new MatchSettings { Mode = GameMode.Conquest, TeamSize = 5, Difficulty = Difficulty.Hard }, captureMouse: false);
        foreach (Soldier s in match.Soldiers) s.Look = s.Id % 2 == 0 ? CharacterKind.Ceri : CharacterKind.Tunga;
        match.Player!.Scripted = default(SoldierCommand);
        await Ticks(5);
        foreach (Soldier s in match.Soldiers) match.Teleport(s, s.GlobalPosition, s.Cmd.Yaw);
        SkillKind[] kinds = [SkillKind.Sargi, SkillKind.Duduk, SkillKind.Semaver, SkillKind.OmuzZirhi, SkillKind.Kopuk, SkillKind.Kale];
        await Until(() => match.Over || kinds.All(k => match.SkillUses[(int)k] > 1), 500f);
        Check(kinds.All(k => match.SkillUses[(int)k] > 1), "botlar kullanıyor: " + string.Join(", ", kinds.Select(k => $"{SkillTable.Of(k)!.Name} {match.SkillUses[(int)k]}")) + $"; takılma {match.StuckCount}, düşürme {match.Soldiers.Sum(x => x.Kills)}");
    }

    /// <summary>
    /// Altı yetenek maçta: yapanın gözünden ve rakibin gözünden. Pencere ister.
    ///   -- --test=yetenekresimp2 --klasor=...
    /// </summary>
    private async Task ThingPictures()
    {
        string folder = _args.GetValueOrDefault("klasor", "");
        foreach (CharacterKind who in new[] { CharacterKind.Ceri, CharacterKind.Tunga })
        {
            Scene s = await Stage(who);
            (Match match, Soldier me, Soldier mate, Soldier other, Soldier[] foes) = (s.Match, s.Me, s.Mate, s.Other, s.Foes);
            Hud.ForgetCounters();
            string name = who == CharacterKind.Ceri ? "ceri" : "tunga";
            string[] skills = who == CharacterKind.Ceri ? ["sargi", "duduk", "semaver"] : ["zirh", "kopuk", "kale"];
            var ahead = new SoldierCommand { Yaw = s.Yaw, Pitch = -0.12f };
            GD.Print($"yer {s.Home} {s.Yaw}");
            await Seconds(1f);
            for (int slot = 0; slot < 3; slot++)
            {
                // Yapanın gözünden: önünde iki arkadaşı
                float back = s.Yaw + Mathf.Pi;
                await Park(s);
                match.Teleport(me, s.Home, s.Yaw);
                await Wear(match, mate, CharacterKind.Ceri, s.At(4.2f, -1.7f), s.Yaw + 0.6f);
                await Wear(match, other, CharacterKind.Barlas, s.At(4.8f, 1.6f), s.Yaw - 0.4f);
                foreach (Soldier one in new[] { me, mate, other })
                {
                    one.EndProtection();
                    match.ApplyDamage(foes[1], one, 45f, false);
                    one.Skill.Fill(charge: 100f, rested: true);
                }
                await Seconds(0.9f);
                await Use(s, slot, slot == 1 && who == CharacterKind.Tunga ? s.Facing(s.At(8.5f)) : ahead);
                await Seconds(0.22f);
                await Shoot(folder, $"{name}-{skills[slot]}-1-ben");
                await Seconds(slot == 2 ? 1.6f : 0.6f);
                await Shoot(folder, $"{name}-{skills[slot]}-2-ben");
                await Until(() => match.Objects.Count == 0, 11f);
                me.Skill.Fill(rested: true);

                // Rakibin gözünden: yapan karşıda, yanında arkadaşı
                await Park(s);
                match.Teleport(me, s.Home, s.Yaw);
                await Wear(match, foes[0], who, s.At(5f, -0.6f), back + 0.25f);
                await Wear(match, foes[1], CharacterKind.Barlas, s.At(6f, 1.7f), back - 0.3f);
                foreach (Soldier one in new[] { foes[0], foes[1] })
                {
                    match.ApplyDamage(me, one, 45f, false);
                    one.Skill.Fill(charge: 100f, rested: true);
                    one.Cmd = new SoldierCommand { Yaw = one == foes[0] ? back + 0.25f : back - 0.3f };
                }
                await Seconds(0.9f);
                match.Player!.Scripted = ahead;
                bool pour = slot == 1 && who == CharacterKind.Tunga;
                var cmd = pour ? new SoldierCommand { Yaw = back, Pitch = -0.36f } : foes[0].Cmd;
                foes[0].Cmd = cmd with { Skill1 = slot == 0, Skill2 = slot == 1, Skill3 = slot == 2 };
                await Ticks(2);
                foes[0].Cmd = cmd;
                await Seconds(0.25f);
                await Shoot(folder, $"{name}-{skills[slot]}-3-rakip");
                await Seconds(slot == 2 ? 1.4f : 0.6f);
                await Shoot(folder, $"{name}-{skills[slot]}-4-rakip");
                await Until(() => match.Objects.Count == 0, 11f);
                me.Skill.Fill(rested: true);
            }
        }
    }
}
