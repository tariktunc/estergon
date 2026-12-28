using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Ayrı paketlerde yapılan karakterlerin birbirine değdiği yerler: köpüğe fırlamak, keskinin üstüne fırlamak, perde ile kalkan ve semaver,
/// semaverin yanında SESSİZ AYAK, SESSİZ AYAK ile gözcüler, GÜMBÜRTÜ altında bütün karakterler. "--test=yetenek" ile koşar; yalnız kendisi: "--test=yetenekkarma". Ağda hepsi sürerken giren konuk ile
/// herkes yetenek kullanırken paketin boyu: Test/ag_testi.py yetenekkarmaoda.
/// </summary>
public partial class Tests
{
    private async Task MixedSkills()
    {
        SpeedUp(4);
        Scene s = await Stage(CharacterKind.Toygar);
        (Match match, Soldier me, Soldier mate, Soldier[] foes) = (s.Match, s.Me, s.Mate, s.Foes);
        PlayerController player = match.Player!;
        SkillState skill = me.Skill;
        var ahead = new SoldierCommand { Yaw = s.Yaw };
        Refusal? denied = null;
        match.SkillDenied += (_, reason) => denied = reason;
        float Gone() => new Vector2(me.GlobalPosition.X - s.Home.X, me.GlobalPosition.Z - s.Home.Z).Length();
        async Task Ready(CharacterKind who, float charge = 0f)
        {
            await Until(() => me.Alive && match.Objects.Count == 0, 12f);
            player.Scripted = ahead;
            await Wear(match, me, who, s.Home, s.Yaw);
            skill.Fill(charge: charge, rested: true);
            denied = null;
        }
        async Task Order(Soldier one, int slot, float yaw)
        {
            SoldierCommand still = new() { Yaw = yaw, Slot = one.Skill.Kit.Who == CharacterKind.Barlas ? HeldSlot.Knife : HeldSlot.Main }; // Keskiyi elde tutan, başka yuva istemez.
            one.Cmd = still with { Skill1 = slot == 0, Skill2 = slot == 1, Skill3 = slot == 2 };
            await Ticks(2);
            one.Cmd = still;
            await Ticks(1);
        }

        // Fırlayış köpüğün kıyısında biter; arkadaşının köpüğü durdurmaz.
        await Ready(CharacterKind.Toygar);
        match.Put(mate, SkillKind.Kopuk, s.At(6f), 0f);
        await Use(s, 0, ahead);
        await Until(() => !skill.Dash, 1f);
        Check(Gone() > 4.7f && !skill.Slowed, $"arkadaşının köpüğüne sonuna dek fırlar ({Gone():0.0} m)");
        await Ready(CharacterKind.Toygar, 100f);
        match.Put(foes[0], SkillKind.Kopuk, s.At(6f), 0f);
        await Use(s, 0, ahead);
        await Until(() => !skill.Dash, 1f);
        await Ticks(3);
        Check(Gone() is > 2.2f and < 3.4f && skill.Slowed, $"rakibin köpüğü fırlayışı kıyısında durdurur ({Gone():0.0} m)");
        float most = 0f;
        for (int i = 0; i < 40; i++)
        {
            player.Scripted = ahead with { Move = new Vector2(0f, -1f) };
            await Ticks(1);
            if (i > 12) most = Mathf.Max(most, me.HorizontalSpeed);
        }
        Check(most <= SkillTable.SlowSpeed + 0.05f, $"köpükte yavaş yürür ({most:0.0} m/sn)");
        player.Scripted = ahead;
        skill.Fill(rested: true);
        await Use(s, 0, ahead);
        Check(denied == Refusal.Locked && !skill.Dash && skill.Rest(SkillSlot.One) == 0f, "köpüğün içinden fırlanmaz, hak gitmez");
        await Use(s, 2, ahead);
        await Until(() => skill.Active(SkillSlot.Power), 2f);
        denied = null;
        await Use(s, 2, ahead);
        Check(skill.Active(SkillSlot.Power) && denied == Refusal.Locked && skill.Dashes == SkillTable.Kanat.Dashes, "KANAT köpükte açılır ama fırlatmaz; üç hakkı durur");
        await Until(() => match.Objects.Count == 0, 9f);
        await Ticks(20);
        if (skill.Active(SkillSlot.Power))
        {
            match.Teleport(me, s.Home, s.Yaw);
            skill.Fill(charge: 100f, rested: true);
        }

        // Keskili rakibe fırlayan önünde durur, içinden geçmez; tek vuruşta düşer, hemen vuramaz.
        Soldier cutter = foes[0];
        await Ready(CharacterKind.Toygar);
        await Wear(match, cutter, CharacterKind.Barlas, s.At(4f), s.Yaw + Mathf.Pi);
        cutter.Skill.Fill(charge: 0f, rested: true);
        await Order(cutter, 0, s.Yaw + Mathf.Pi);
        await Ticks(40);
        Check(cutter.Cutting, "rakip keskiyi çekti");
        await Use(s, 0, ahead);
        await Until(() => !skill.Dash, 1f);
        float gap = me.GlobalPosition.DistanceTo(cutter.GlobalPosition);
        Check(gap is > 0.6f and < 2f && Gone() < 4f && cutter.GlobalPosition.DistanceTo(s.At(4f)) < 0.3f, $"fırlayan keskilinin önünde durur, onu itmez (arada {gap:0.0} m)");
        Check(!skill.MayStab && !skill.MayFire, "fırlayanın bıçağı ve silahı kısa süre kapalı");
        int kills = cutter.Kills;
        cutter.Cmd = new SoldierCommand { Yaw = s.Yaw + Mathf.Pi, Slot = HeldSlot.Knife, Fire = true };
        await Ticks(20);
        cutter.Cmd = new SoldierCommand { Yaw = s.Yaw + Mathf.Pi, Slot = HeldSlot.Knife };
        Check(!me.Alive && cutter.Kills == kills + 1, "keski onu tek vuruşta düşürür");
        // Yanından fırlayıp uzaklaşan, savuruşun menzilinden çıkar.
        await Ready(CharacterKind.Toygar);
        await Wear(match, cutter, CharacterKind.Barlas, s.At(1.6f, 1.6f), s.Yaw + Mathf.Pi);
        cutter.Skill.Fill(charge: 0f, rested: true);
        await Order(cutter, 0, s.Yaw + Mathf.Pi);
        await Ticks(40);
        await Use(s, 0, ahead);
        await Until(() => !skill.Dash, 1f);
        cutter.Cmd = new SoldierCommand { Yaw = s.Yaw, Slot = HeldSlot.Knife, Fire = true };
        await Ticks(4);
        cutter.Cmd = new SoldierCommand { Yaw = s.Yaw, Slot = HeldSlot.Knife };
        Check(Gone() > 4.7f && me.Alive, $"keskilinin yanından geçen {Gone():0.0} m öteye varır, savuruş yetişmez");
        await Park(s);

        // SAVURMA ile KALE'nin kalkanı: perde önce azaltır, kalan kalkandan düşer.
        await Ready(CharacterKind.Barlas);
        await Wear(match, mate, CharacterKind.Tunga, s.At(0f, 1.8f), s.Yaw);
        mate.Skill.Fill(charge: 100f);
        await Order(mate, 2, s.Yaw);
        await Until(() => skill.Shield > 0f, 2f);
        Check(skill.Shield == SkillTable.Kale.Friend, "BARLAS arkadaşının KALE'sinden 15 kalkan aldı");
        await Wear(match, foes[1], CharacterKind.Ceri, s.At(7f), s.Yaw + Mathf.Pi);
        await Use(s, 1, ahead);
        Check(skill.Active(SkillSlot.Two), "SAVURMA kalkanla birlikte açılır");
        float gun = 50f * Match.Factor(foes[1], me, true) * SkillTable.Savurma.Gun;
        match.ApplyDamage(foes[1], me, 50f, false, WeaponKind.Carbine);
        Near(Soldier.MaxHealth - me.Health, gun - SkillTable.Kale.Friend, 0.05f, "önden mermi: perde %60'ını, kalkan kalanın 15'ini alır");
        Check(skill.Shield == 0f, "kalkan bitti");
        skill.GiveShield(SkillTable.Kale.Friend, 5f);
        float health = me.Health;
        match.ApplyDamage(foes[1], me, SkillTable.Keski.Damage, false, WeaponKind.Cutter);
        Near(health - me.Health, Mathf.Min(health, SkillTable.Keski.Damage * Match.Factor(foes[1], me, false) - SkillTable.Kale.Friend), 0.05f, "keskiyi perde azaltmaz, kalkan yine 15'ini alır");

        // SAVURMA ile SEMAVER: perdenin ardında da iyileşme vuruştan sonra durur, yeniden başlar.
        await Ready(CharacterKind.Barlas);
        await Wear(match, mate, CharacterKind.Ceri, s.At(0f, 2.5f), s.Yaw);
        match.Put(mate, SkillKind.Semaver, s.At(1.5f, 1.5f), 0f);
        await Use(s, 1, ahead);
        health = me.Health;
        match.ApplyDamage(foes[1], me, 80f, false, WeaponKind.Carbine);
        float hurt = me.Health;
        Near(health - hurt, 80f * Match.Factor(foes[1], me, true) * SkillTable.Savurma.Gun, 0.05f, "semaverin yanında da perde azaltır");
        await Ticks(36);
        Check(me.Health == hurt, "vurulan 0,75 saniye iyileşmez");
        await Ticks(39);
        Check(me.Health > hurt + 6f && skill.Mending, $"sonra semaver yine iyileştirir ({hurt:0} → {me.Health:0})");
        await Until(() => me.Health >= Soldier.MaxHealth, 4f);
        Check(me.Health == Soldier.MaxHealth, "can 100'de durur");

        // Rakibin keskisi semaveri kırar.
        await Wear(match, cutter, CharacterKind.Barlas, s.At(3.2f, 1.5f), s.Yaw);
        cutter.Skill.Fill(charge: 0f, rested: true);
        match.Teleport(me, s.At(0f, -3f), s.Yaw);
        match.Teleport(mate, s.At(-1f, 4f), s.Yaw);
        await Order(cutter, 0, s.Yaw);
        await Ticks(40);
        int swings = Mathf.CeilToInt(SkillTable.Semaver.Health / Arsenal.Of(WeaponKind.Cutter).NearDamage), before = match.Shots;
        for (int i = 0; i < 200 && match.Objects.Count > 0; i++)
        {
            cutter.Cmd = new SoldierCommand { Yaw = s.Yaw + Mathf.Pi, Slot = HeldSlot.Knife, Pitch = -0.8f, Fire = true };
            await Ticks(1);
        }
        cutter.Cmd = new SoldierCommand { Yaw = s.Yaw + Mathf.Pi, Slot = HeldSlot.Knife };
        Check(match.Objects.Count == 0 && match.Shots - before == swings, $"keski semaveri {match.Shots - before} vuruşta kırdı (hesap {swings})");
        await Park(s);

        // SESSİZ AYAK semaverin yanında: iyileşir, adımı duyulmaz; vurulunca ikisi de durur.
        await Ready(CharacterKind.Ceri);
        await Park(s);
        Soldier quiet = foes[0];
        int steps = 0, tea = 0;
        void Listen(Soldier who, AudioStream sound) { if (who == quiet && IsBodySound(sound)) steps++; if (sound == SkillAudio.Bandage) tea++; }
        match.Effects.Sounded += Listen;
        foreach (bool hush in new[] { false, true })
        {
            match.Put(foes[1], SkillKind.Semaver, s.At(7f), 0f);
            await Wear(match, quiet, CharacterKind.Toygar, s.At(3f), s.Yaw + Mathf.Pi);
            match.ApplyDamage(me, quiet, 70f, false);
            quiet.Skill.Fill(rested: true);
            await Ticks(50);
            if (hush) await Order(quiet, 1, s.Yaw);
            steps = 0;
            health = quiet.Health;
            bool stayed = true;
            for (int i = 0; i < 110; i++) // Semaverin çevresinde iki yana koşar.
            {
                quiet.Cmd = new SoldierCommand { Yaw = s.Yaw, Move = new Vector2(0f, i % 60 < 30 ? -1f : 1f) };
                await Ticks(1);
                stayed &= !hush || quiet.Hushed;
            }
            quiet.Cmd = new SoldierCommand { Yaw = s.Yaw };
            Check(hush ? steps == 0 && stayed : steps > 2, $"semaverin yanında koşan rakip {(hush ? "SESSİZ AYAK'ta duyulmaz, iyileşme onu bitirmez" : "duyulur")} ({steps} adım)");
            Check(quiet.Health > health + 25f, $"koşarken iyileşir ({health:0} → {quiet.Health:0})");
            if (hush)
            {
                match.ApplyDamage(me, quiet, 5f, false);
                Check(!quiet.Hushed, "vurulunca duyulur");
            }
            await Until(() => match.Objects.Count == 0, 11f);
        }
        match.Effects.Sounded -= Listen;
        await HushedFromSight();
        await MutedAll();
        await BotsOfAll();
    }

    /// <summary>SESSİZ AYAK'ta koşan TOYGAR dört gözcü yeteneğinin hiçbirine yakalanmaz; aynı koşu yeteneksiz yakalanır. Gözcü oyuncu da olur bot da.</summary>
    private async Task HushedFromSight()
    {
        Scene s = await Stage(CharacterKind.Tolga);
        (Match match, Soldier me, Soldier mate, Soldier runner) = (s.Match, s.Me, s.Mate, s.Foes[0]);
        float back = s.Yaw + Mathf.Pi;
        int shown = 0;
        match.SeenShown += (_, _, _, _) => shown++;
        System.Reflection.FieldInfo heard = typeof(BotController).GetField("_heard", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        BotController mind = mate.GetChildren().OfType<BotController>().Single();
        (SkillKind Kind, CharacterKind Who, int Slot, int Walks)[] tools =
            [(SkillKind.DortGoz, CharacterKind.Tolga, 0, 1), (SkillKind.Cingirak, CharacterKind.Tolga, 1, 3), (SkillKind.TanVakti, CharacterKind.Tolga, 2, 8), (SkillKind.Kulak, CharacterKind.Yaman, 1, 4)];
        foreach (Soldier by in new[] { me, mate })
            foreach (var (kind, who, slot, walks) in tools)
                foreach (bool hush in new[] { false, true })
                {
                    await Until(() => match.MayLook(me) && match.Objects.Count == 0, 40f);
                    if (by == me) await Wear(match, mate, CharacterKind.Ceri, match.Map.SpawnsOf(mate.Team)[mate.Id]);
                    else await Wear(match, me, CharacterKind.Ceri, match.Map.SpawnsOf(me.Team)[me.Id]);
                    Halt(runner);
                    await Wear(match, runner, hush ? CharacterKind.Toygar : CharacterKind.Ceri, s.At(13f), back);
                    await Wear(match, by, who, kind == SkillKind.Cingirak ? s.At(5f) : s.Home, s.Yaw);
                    by.Skill.Fill(charge: 100f, rested: true);
                    int used = match.SkillUses[(int)kind];
                    if (kind == SkillKind.Cingirak) await Push(by, slot); // Önce konur, sonra yanına koşulur.
                    if (kind == SkillKind.Cingirak) match.Teleport(by, s.Home, s.Yaw);
                    (shown, runner.Skill.Seen) = (0, 0f);
                    heard.SetValue(mind, 0f);
                    bool kept = true, learned = false, warned = false;
                    for (int i = 0; i < walks; i++)
                    {
                        Task walk = Walk(s, runner, Gait.Run, s.At(12f), back, 40, hush);
                        if (i == 0 && kind != SkillKind.Cingirak)
                        {
                            await Ticks(14); // Koşu başlasın.
                            await Push(by, slot);
                        }
                        await walk;
                        kept &= runner.HorizontalSpeed > 5f && runner.Hushed == hush;
                        learned |= (float)heard.GetValue(mind)! > 0f;
                        warned |= runner.Skill.Seen > 0f;
                    }
                    Halt(runner);
                    bool caught = kind == SkillKind.Kulak ? (by == me ? shown > 0 : learned) : shown > 0 && warned;
                    bool nothing = shown == 0 && !warned && !learned && (kind != SkillKind.Cingirak || match.Objects.Count == 1);
                    Check(match.SkillUses[(int)kind] == used + 1 && kept && (hush ? nothing : caught), $"{SkillTable.Of(kind)!.Name}, {(by == me ? "oyuncu" : "bot")}: {(hush ? "SESSİZ AYAK'ta koşanı bulmaz" : "koşanı bulur")} ({shown} gösterim)");
                    foreach (SkillObject left in match.Objects.ToArray()) match.BlastObjects(runner, runner.Team, left.Place + Vector3.Up * 0.3f);
                    await Until(() => !by.Skill.Active(SkillSlot.Power) && !by.Skill.Active(SkillSlot.Two), 9f);
                }

        async Task Push(Soldier one, int slot)
        {
            if (one == me)
            {
                await Use(s, slot, new SoldierCommand { Yaw = s.Yaw });
                return;
            }
            one.Cmd = Press(slot, s.Yaw);
            await Ticks(2);
            one.Cmd = new SoldierCommand { Yaw = s.Yaw };
            await Ticks(2);
        }
    }

    /// <summary>GÜMBÜRTÜ altında hiçbir karakterin hiçbir yeteneği başlamaz, hak gitmez; KANAT'ın sonraki fırlayışı da. Eldeki keski ise kesmeyi sürdürür.</summary>
    private async Task MutedAll()
    {
        Scene s = await Stage(CharacterKind.Ceri);
        (Match match, Soldier me, Soldier foe) = (s.Match, s.Me, s.Foes[0]);
        float back = s.Yaw + Mathf.Pi;
        async Task Go(Soldier one, int slot)
        {
            HeldSlot hold = one.Cutting || one.Skill.Kit.Who == CharacterKind.Barlas && slot != 1 ? HeldSlot.Knife : HeldSlot.Main; // Başka yuva isteyen keskiyi kapatır.
            SoldierCommand still = new() { Yaw = one == me ? s.Yaw : back, Pitch = -0.3f, Slot = hold };
            foreach (SoldierCommand cmd in new[] { still, still with { Skill1 = slot == 0, Skill2 = slot == 1, Skill3 = slot == 2 }, still })
            {
                if (one == me) match.Player!.Scripted = cmd;
                else one.Cmd = cmd;
                await Ticks(2);
            }
        }
        async Task Meet(Soldier one, CharacterKind who, Soldier drummer)
        {
            await Until(() => me.Alive && foe.Alive && match.Objects.Count == 0, 40f);
            await Wear(match, one, who, one == me ? s.Home : s.At(5f), one == me ? s.Yaw : back);
            await Wear(match, drummer, CharacterKind.Yaman, drummer == me ? s.Home : s.At(5f), drummer == me ? s.Yaw : back);
            one.Skill.Fill(charge: 100f, embers: 3, rested: true);
            drummer.Skill.Fill(charge: 100f, rested: true);
        }
        async Task Beat(Soldier drummer, Soldier one)
        {
            await Go(drummer, 2);
            await Until(() => one.Skill.Mute > 0f, 2f);
        }
        foreach (Soldier one in new[] { me, foe })
        {
            Soldier drummer = one == me ? foe : me;
            string whose = one == me ? "oyuncu" : "bot";
            foreach (Kit kit in SkillTable.Kits)
            {
                await Meet(one, kit.Who, drummer);
                await Beat(drummer, one);
                int before = match.SkillUses.Sum();
                bool shut = one.Skill.Mute > 1f && one.Skill.Slowed;
                for (int slot = 0; slot < SkillState.Slots; slot++) await Go(one, slot);
                shut &= one.Skill.Mute > 0f && one.Skill.Windup <= 0f && one.Skill.Charge >= SkillTable.Full && one.Skill.Rest(SkillSlot.One) == 0f && one.Skill.Rest(SkillSlot.Two) == 0f;
                for (int slot = 0; slot < SkillState.Slots; slot++) shut &= !one.Skill.Active((SkillSlot)slot);
                Check(shut && match.SkillUses.Sum() == before && match.Objects.Count == 0, $"GÜMBÜRTÜ altında {kit.Who} ({whose}) hiçbir yeteneğini başlatamaz, hakkı durur");
                await Until(() => one.Skill.Mute <= 0f, 4f);
                await Go(one, 2);
                Check(one.Skill.Windup > 0f || one.Skill.Active(SkillSlot.Power), $"davul geçince {kit.Who} ({whose}) yine kullanır");
                await Until(() => one.Skill.Windup <= 0f, 2f);
                foreach (SkillObject left in match.Objects.ToArray()) match.BlastObjects(drummer, drummer.Team, left.Place + Vector3.Up * 0.3f);
            }

            // KANAT açıkken: sonraki fırlayış da başlamaz
            await Meet(one, CharacterKind.Toygar, drummer);
            await Go(one, 2);
            await Until(() => one.Skill.Active(SkillSlot.Power), 2f);
            await Beat(drummer, one);
            Vector3 stood = one.GlobalPosition;
            await Go(one, 2);
            Check(one.Skill.Mute > 0f && one.Skill.Active(SkillSlot.Power) && !one.Skill.Dash && one.Skill.Dashes == SkillTable.Kanat.Dashes && one.GlobalPosition.DistanceTo(stood) < 0.2f, $"KANAT ({whose}): davul sürerken fırlamaz, üç hakkı durur");
            one.Skill.Finish(SkillSlot.Power, cut: true);

            // Keski elde: silahtır, çalışır; yeni yetenek başlamaz
            await Meet(one, CharacterKind.Barlas, drummer);
            await Go(one, 0);
            await Ticks(45);
            await Beat(drummer, one);
            bool held = one.Cutting;
            await Go(one, 1);
            await Go(one, 2);
            Check(held && one.Cutting && one.Skill.Mute > 0f && !one.Skill.Active(SkillSlot.Two) && one.Skill.Windup <= 0f && one.Skill.Charge >= SkillTable.Full, $"keski ({whose}) davulda elde kalır, SAVURMA ve TAM GÜÇ başlamaz");
            int swung = match.Shots;
            SoldierCommand cut = new() { Yaw = one == me ? s.Yaw : back, Slot = HeldSlot.Knife, Fire = true };
            if (one == me) match.Player!.Scripted = cut;
            else one.Cmd = cut;
            await Ticks(8);
            Check(match.Shots > swung, $"keski ({whose}) davulda keser");
            if (one == me) match.Player!.Scripted = cut with { Fire = false };
            else one.Cmd = cut with { Fire = false };
            one.Skill.Finish(SkillSlot.One, cut: true);
        }
    }

    /// <summary>Yedi karakterin botları aynı maçta: hepsi yeteneklerini kullanır; takılma sayısı yazılır. Oyuncu kıpırdamaz: üssün dar yerinde durursa ona dayanan botlar sayıyı birden 25-60 yapar.</summary>
    private async Task BotsOfAll()
    {
        SpeedUp(8);
        CharacterKind[] all = [.. SkillTable.Kits.Select(k => k.Who)];
        foreach (GameMode mode in new[] { GameMode.Conquest, GameMode.TeamBattle })
        {
            Match match = _main.StartMatch(new MatchSettings { Mode = mode, TeamSize = 7, Difficulty = Difficulty.Hard }, captureMouse: false);
            foreach (Soldier one in match.Soldiers) one.Look = all[one.Id % all.Length];
            match.Player!.Scripted = default(SoldierCommand);
            await Ticks(5);
            foreach (Soldier one in match.Soldiers) match.Teleport(one, one.GlobalPosition, one.Cmd.Yaw);
            double begun = match.RateTime;
            await Until(() => match.Over || match.RateTime - begun > 240.0, 300f);
            string uses = string.Join(", ", SkillTable.Kits.Select(k => $"{k.Who} {string.Join("/", Enumerable.Range(0, SkillState.Slots).Select(i => match.SkillUses[(int)k[(SkillSlot)i]!.Kind]))}"));
            Check(SkillTable.Kits.All(k => Enumerable.Range(0, SkillState.Slots).Sum(i => match.SkillUses[(int)k[(SkillSlot)i]!.Kind]) > 0), $"yedi karakterin botları ({mode}, {match.RateTime - begun:0} sn): {uses}; takılma {match.StuckCount}, düşürme {match.Soldiers.Sum(x => x.Kills)}");
        }
    }

    // ---------------------------------------------------------------- Ağ

    private async Task MixedRoom()
    {
        GameSettings.PlayerName = Hosting ? "Kurucu" : "Konuk";
        GameSettings.Look = Hosting ? CharacterKind.Ceri : CharacterKind.Toygar;
        if (Hosting) await MixedHost();
        else await MixedGuest();
    }

    /// <summary>Bir askerin yetenek durumu: her ekranda aynı yazılmalıdır.</summary>
    private static string Condition(Soldier s) =>
        $"{s.Id}:{s.Skill.Kit.Who}:{string.Concat(Enumerable.Range(0, SkillState.Slots).Select(i => s.Skill.Active((SkillSlot)i) ? '1' : '0'))}:{(s.Cutting ? s.Weapon.Look + 1 : 0)}:{(s.Skill.Shielded ? 1 : 0)}:{(s.Skill.Slowed ? 1 : 0)}:{(s.Hushed ? 1 : 0)}";

    private static string Things(Match match) => string.Join(" ", match.Objects.Select(o => string.Create(CultureInfo.InvariantCulture, $"{o.Id}:{o.Kind}:{o.Place.X:0.0}:{o.Place.Z:0.0}")));

    private async Task MixedHost()
    {
        Check(await Net.HostAsync(false, new MatchSettings { TeamSize = 8, Mode = GameMode.TeamBattle }) is null, "oda kuruldu");
        _main.ShowRoom();
        Net.Begin();
        Match match = _main.Match!;
        Silence(match);
        Soldier me = match.LocalSoldier!;
        match.Player!.Scripted = default(SoldierCommand);
        await Until(() => !match.Frozen, 8f);
        GD.Print($"VERI oda {Net.RoomCode}");
        async Task<string> Ask(string word, string value = "")
        {
            _heard.Remove(word + "-yanit");
            Tell(word, value);
            return await Hear(word + "-yanit");
        }

        // Konuk girerken her hazır karakter bir yeteneğini sürdürür; biten yeniden açılır.
        await Hear("kapida", 40f);
        (CharacterKind Who, int Slot)[] cast =
        [
            (CharacterKind.Barlas, 2), (CharacterKind.Barlas, 1), (CharacterKind.Barlas, 0), (CharacterKind.Tunga, 2), (CharacterKind.Toygar, 1), (CharacterKind.Toygar, 2), (CharacterKind.Alpagut, 2), (CharacterKind.Ceri, 1), (CharacterKind.Tolga, 2), (CharacterKind.Yaman, 1),
        ];
        Soldier[] bots = [.. match.Soldiers.Where(s => s != me)];
        var part = new Dictionary<Soldier, int>();
        for (int i = 0; i < bots.Length; i++)
        {
            (CharacterKind who, int slot) = cast[(i > 7 ? i - 1 : i) % cast.Length]; // 7. sıraya konuk oturur.
            await Wear(match, bots[i], who, match.Map.SpawnsOf(bots[i].Team)[i % 8], 0f);
            part[bots[i]] = slot;
        }
        await Wear(match, me, CharacterKind.Ceri, match.Map.SpawnsOf(me.Team)[7], 0f);
        Soldier foe = bots.First(s => s.Team != me.Team), slowed = bots.First(s => s.Team == me.Team && s.Skill.Kit.Who == CharacterKind.Alpagut);
        _heard.Remove("hazir");
        bool told = false;
        async Task Keep(int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                foreach (Soldier s in bots)
                {
                    if (!s.Alive || s.Remote) continue;
                    var slot = (SkillSlot)part[s];
                    HeldSlot hold = s.Skill.Kit.Who == CharacterKind.Barlas && part[s] != 1 ? HeldSlot.Knife : HeldSlot.Main;
                    bool press = i % 6 < 3 && !s.Skill.Active(slot) && s.Skill.Windup <= 0f;
                    if (press && i % 6 == 0) s.Skill.Fill(charge: 100f, embers: 3, rested: true);
                    s.Cmd = (press ? Press(part[s]) : default) with { Slot = hold };
                }
                if (match.Objects.Count(o => o.Kind == SkillKind.Semaver) == 0) match.Put(me, SkillKind.Semaver, me.GlobalPosition, 0f);
                if (match.Objects.Count(o => o.Kind == SkillKind.Kopuk) == 0) match.Put(foe, SkillKind.Kopuk, slowed.GlobalPosition, 0f);
                if (match.Objects.Count(o => o.Kind == SkillKind.Cingirak) == 0) match.Put(me, SkillKind.Cingirak, me.GlobalPosition, 0f);
                if (match.Objects.Count(o => o.Kind == SkillKind.Yanki) == 0) match.Put(me, SkillKind.Yanki, me.GlobalPosition, 0f);
                await Ticks(1);
            }
        }
        while (!_heard.ContainsKey("hazir"))
        {
            await Keep(30);
            if (!told) Tell("gir");
            told = true;
        }
        Soldier guest = match.Soldiers.Single(s => s.DisplayName == "Konuk");
        // Bir an her şey sürsün ve hiçbiri bitmek üzere olmasın: o anın durumu iki ekranda aynıdır.
        bool same = false;
        string mine = "", seen = "";
        for (int attempt = 0; attempt < 6 && !same; attempt++)
        {
            for (int i = 0; i < 400 && !bots.All(s => s.Remote || s.Alive && s.Skill.Left((SkillSlot)part[s]) > 0.75f); i++) await Keep(6);
            foreach (Soldier s in bots) s.Cmd = new SoldierCommand { Slot = s.Cutting ? HeldSlot.Knife : HeldSlot.Main };
            mine = string.Join(" ", bots.Where(s => s != guest && s.Alive).Select(Condition)) + "|" + Things(match);
            await Seconds(0.35f);
            if (mine != string.Join(" ", bots.Where(s => s != guest && s.Alive).Select(Condition)) + "|" + Things(match)) continue; // Bu arada biri bitti.
            seen = await Ask("durum");
            same = seen == mine;
        }
        GD.Print($"  oda sahibi: {mine}");
        if (!same) GD.Print($"  konuk     : {seen}");
        Check(same, "her yetenek sürerken giren konuk hepsini oda sahibindeki gibi görüyor");
        Check(cast.Distinct().All(c => mine.Contains($":{c.Who}:{(c.Slot == 0 ? "1" : "0")}{(c.Slot == 1 ? "1" : "0")}{(c.Slot == 2 ? "1" : "0")}:")), "karşılaştırılan anda on ayrı yetenek de sürüyordu");
        Check(mine.Contains("Semaver") && mine.Contains("Kopuk") && mine.Contains("Cingirak") && mine.Contains("Yanki") && slowed.Skill.Slowed, "semaver, köpük, çıngırak, hoparlör ve yavaşlattığı asker de içindeydi");
        string shown = await Ask("goruntu");
        Check(shown == "1 1 1 1 True", $"konukta semaver, köpük, çıngırak, hoparlör ve kalkan levhası çizili ({shown})");

        // Herkes koşar, ateş eder ve üç yeteneğini durmadan kullanır: en büyük paket.
        CharacterKind[] ready = [.. SkillTable.Kits.Where(k => SkillSet.Of(k).Ready).Select(k => k.Who)];
        for (int i = 0; i < bots.Length; i++) if (!bots[i].Remote) await Wear(match, bots[i], ready[i % ready.Length], match.Map.SpawnsOf(bots[i].Team)[i % 8], 0f);
        guest.Skill.Fill(charge: 100f, embers: 3, rested: true);
        Tell("kos");
        int used = match.SkillUses.Sum();
        for (int i = 0; i < 1200; i++)
        {
            foreach (Soldier s in match.Soldiers)
            {
                if (i % 45 == 0) s.Skill.Fill(charge: 100f, embers: 3, rested: true);
                if (s.Remote || !s.Alive) continue;
                int beat = (i + s.Id * 7) % 45;
                SoldierCommand cmd = Press(beat < 3 ? (i / 45 + s.Id) % 3 : -1, i * 0.02f + s.Id) with { Move = new Vector2(0.3f, -1f).Normalized(), Fire = beat > 3, Jump = beat == 20 };
                if (s == me) match.Player.Scripted = cmd;
                else s.Cmd = cmd;
            }
            await Ticks(1);
        }
        used = match.SkillUses.Sum() - used;
        GD.Print($"  herkes yetenek kullanırken en büyük paket {Net.LargestPacket} bayt; {used} kullanım, {match.Shots} atış, geri çevirmeler: {Reasons(match.Refused)}, hız aşımı {match.FastSteps}");
        Check(used > 100 && Net.LargestPacket < 1150, $"16 kişi yetenek kullanırken paket 1150 baytın altında ({Net.LargestPacket} bayt, {used} kullanım)");
        Check(match.FastSteps == 0, "hız denetimi dürüst konuğu saymadı");
        Tell("bitti");
        await Until(() => Net.Members.Count == 1, 10f);
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.5f);
    }

    private async Task MixedGuest()
    {
        Check(await Net.JoinAsync(_args["adres"]) is null, "odaya bağlanıldı");
        Tell("kapida");
        await Hear("gir", 40f);
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Until(() => _main.Match is null, 5f);
        _heard.Clear();
        Check(await Net.JoinAsync(_args["adres"]) is null, "yeniden bağlanıldı");
        await Until(() => _main.Match?.LocalSoldier is { Alive: true }, 20f);
        Match match = _main.Match!;
        Soldier me = match.LocalSoldier!;
        match.Player!.Scripted = default(SoldierCommand);
        await Ticks(3);
        Tell("hazir");
        while (!_heard.ContainsKey("kos"))
        {
            if (_heard.Remove("durum"))
                Tell("durum-yanit", string.Join(" ", match.Soldiers.Where(s => s != me && s.DisplayName != "Kurucu" && s.Alive).Select(Condition)) + "|" + Things(match));
            if (_heard.Remove("goruntu"))
                Tell("goruntu-yanit", $"{match.Effects.Skill!.Teas} {match.Effects.Skill.Foams} {match.Effects.Skill.Bells} {match.Effects.Skill.Speakers} {match.Effects.Skill.Plates > 0}");
            await Ticks(1);
        }
        for (int i = 0; !_heard.ContainsKey("bitti") && i < 3000; i++)
        {
            int beat = i % 45;
            match.Player.Scripted = Press(beat < 3 ? i / 45 % 3 : -1, i * 0.02f) with { Move = new Vector2(0f, -1f), Fire = beat > 25 };
            await Ticks(1);
        }
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.5f);
    }
}
