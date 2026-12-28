using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// BARLAS'ın denemeleri.
///   -- --test=yetenekbarlas                              kurallar ve botlar (yetenek denemesinin de içinde)
///   -- --test=yetenekbarlasresim --klasor=C:/...         keski, savurma ve tam güç: oyuncunun gözünden ve rakibin gördüğü (pencereli)
///   -- --test=yetenekbarlas --rol=…                      konukta (Test/ag_testi.py yetenekbarlas)
/// </summary>
public partial class Tests
{
    private async Task BarlasAlone()
    {
        await BarlasRules();
        await BarlasView();
        await BarlasDuel();
        await BarlasBots();
    }

    private async Task BarlasRules()
    {
        SpeedUp(4);
        GameSettings.Look = CharacterKind.Barlas;
        KnifeLook worn = GameSettings.Knife;
        GameSettings.Knife = KnifeLook.Tokat; // Kınındaki tokat keskiye karışmasın.
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.TeamBattle, TeamSize = 1 }, captureMouse: false);
        Silence(match);
        foreach (Soldier s in match.Soldiers) s.Cmd = default;
        await Until(() => !match.Frozen, 10f);
        Soldier me = match.LocalSoldier!, foe = match.Soldiers.First(s => s.Team != me.Team);
        SkillState skill = me.Skill;
        PlayerController player = match.Player!;
        const float yaw = -Mathf.Pi / 2f;
        Vector3 ahead = Vector3.Right;
        List<DamageInfo> hits = [];
        match.Damaged += hits.Add;
        var still = new SoldierCommand { Yaw = yaw };
        async Task Fresh(float gap, CharacterKind who = CharacterKind.Ceri, float shield = 0f, float turned = 0f, float charge = 0f)
        {
            await Until(() => me.Alive && foe.Alive, 12f);
            player.Scripted = still;
            await Wear(match, me, CharacterKind.Barlas, Open, yaw);
            await Wear(match, foe, who, Open + ahead * gap, yaw + Mathf.Pi + turned);
            foe.Cmd = new SoldierCommand { Yaw = yaw + Mathf.Pi + turned };
            skill.Fill(charge: charge, rested: true);
            if (shield > 0f) foe.Skill.GiveShield(shield, 20f);
            hits.Clear();
        }
        async Task Use(int slot, SoldierCommand with)
        {
            player.Scripted = with with { Skill1 = slot == 0, Skill2 = slot == 1, Skill3 = slot == 2 };
            await Ticks(2);
            player.Scripted = with;
            await Ticks(1);
        }
        async Task<int> Shots(SoldierCommand cmd, int ticks)
        {
            int before = match.Shots;
            player.Scripted = cmd with { Fire = true };
            await Ticks(ticks);
            player.Scripted = cmd;
            await Ticks(1);
            return match.Shots - before;
        }
        void Shoot(float turn, float amount = 50f)
        {
            match.Teleport(foe, me.GlobalPosition + ahead.Rotated(Vector3.Up, turn) * 6f, 0f);
            hits.Clear();
            match.ApplyDamage(foe, me, amount, false, WeaponKind.Carbine);
        }

        // E: çekiş, tek vuruş, süre, kınındaki bıçak
        await Fresh(2.2f);
        Check(me.Slaps && me.Blade.Kind == WeaponKind.Knife, "elinde bıçak yuvasında tokat var");
        await Use(0, still);
        Check(me.Cutting && me.Held == HeldSlot.Knife && !me.Weapon.Spec.Main && me.InHand == Cutter.Models[0], "E: keski elde");
        Check(await Shots(still, 24) == 0 && foe.Alive, "çekerken (0,6 sn) vuramaz");
        Check(await Shots(still, 20) == 1 && !foe.Alive && hits.Any(h => h is { Fatal: true, Kind: WeaponKind.Cutter, Headshot: false }), "keski kalkansız rakibi tek vuruşta düşürür");
        int many = await Shots(still, 66);
        Check(many == 2, $"savuruş arası 0,55 sn (1,1 saniyede {many})");
        Check(me.Cutting && skill.Active(SkillSlot.One), "istenen yuva değişmedikçe elde kalır");
        await Until(() => !skill.Active(SkillSlot.One), 9f);
        await Ticks(2);
        Check(!me.Cutting && me.Held == HeldSlot.Main && me.Previous == HeldSlot.Pistol && me.Blade.Kind == WeaponKind.Knife && me.Slaps, "8 saniye sonra ana silah elde, tokat kınında, Q eskisi gibi");
        Near(skill.Rest(SkillSlot.One), 22f, 0.4f, "E'nin beklemesi bitince başlar");

        // Menzil ve kalkan
        await Fresh(3.6f);
        await Use(0, still);
        await Ticks(38);
        await Shots(still, 3);
        Check(foe.Health == Soldier.MaxHealth, "2,5 metreden uzağa yetişmez");
        await Fresh(2.2f, CharacterKind.Tunga, SkillTable.OmuzZirhi.Shield);
        await Use(0, still);
        await Ticks(38);
        await Shots(still, 3);
        Check(foe.Alive && hits.Count == 1 && hits[0].Soaked > 0f, $"kalkanlı ilk vuruşta sağ kalır (can {foe.Health:0})");
        await Fresh(2.2f, turned: Mathf.Pi);
        foe.Skill.GiveShield(60f, 20f);
        await Use(0, still);
        await Ticks(38);
        await Shots(still, 3);
        Check(foe.Alive && hits.Count == 1, "arkadan vuruşun çarpanı yok");
        Near(hits[0].Amount + hits[0].Soaked, SkillTable.Keski.Damage * foe.Skill.Kit.Taken, 0.1f, "keskinin hasarı");

        // Seçilen silah E'yi bitirir
        await Fresh(9f);
        await Use(0, still);
        await Ticks(10);
        player.Scripted = still with { Slot = HeldSlot.Pistol };
        await Ticks(3);
        Check(!skill.Active(SkillSlot.One) && me.Held == HeldSlot.Pistol && me.Blade.Kind == WeaponKind.Knife && skill.Rest(SkillSlot.One) > 21f, "tabanca seçince E biter, bekleme başlar");
        await Fresh(9f);
        me.Belt.Refill();
        await Use(0, still);
        await Ticks(5);
        player.Scripted = still with { Throw = true };
        await Ticks(3);
        Check(!skill.Active(SkillSlot.One) && me.Held == HeldSlot.Bomb, "bombaya el atınca da biter");
        player.Scripted = still;
        await Ticks(60);

        // Hız
        async Task<float> Pace(SoldierCommand cmd)
        {
            player.Scripted = cmd with { Move = new Vector2(0f, -1f) };
            await Ticks(28);
            float speed = me.HorizontalSpeed;
            player.Scripted = cmd;
            await Ticks(1);
            return speed;
        }
        await Fresh(30f);
        float plain = await Pace(still);
        await Fresh(30f);
        await Use(0, still);
        float fast = await Pace(still);
        Near(plain, 8.19f, 0.05f, "BARLAS'ın koşusu");
        Near(fast, 9.4f, 0.05f, "keskiyle koşu");
        await Fresh(30f);
        await Use(0, still);
        await Use(1, still);
        Near(await Pace(still), 9.4f, 0.05f, "keskiyle SAVURMA yavaşlatmaz");

        // SAVURMA, silah elde
        await Fresh(30f);
        await Use(1, still);
        float slow = await Pace(still);
        Check(slow <= 4.6f + 0.02f && slow > 4f, $"silahla SAVURMA'da hız sınırı ({slow:0.00})");
        await Fresh(30f);
        await Use(1, still);
        int early = await Shots(still, 76);
        Check(early == 0, $"SAVURMA sürerken ve 0,2 sn sonrasına dek ateş yok ({early})");
        Check(await Shots(still, 16) > 0, "sonra ateş eder");
        foreach ((float turn, float share, string where) in new[] { (0f, 0.4f, "önden"), (Mathf.DegToRad(50f), 0.4f, "50 dereceden"), (Mathf.DegToRad(60f), 1f, "60 dereceden"), (Mathf.Pi, 1f, "arkadan") })
        {
            await Fresh(6f);
            await Use(1, still);
            Shoot(turn);
            Near(hits[0].Amount, 50f * 1.04f * share, 0.05f, $"SAVURMA'da {where} gelen 50'lik mermi");
        }
        await Fresh(6f);
        await Use(1, still);
        match.ApplyDamage(foe, me, 50f, false, WeaponKind.Knife);
        Near(hits[0].Amount, 52f, 0.05f, "bıçağı zayıflatmaz");
        await Fresh(6f);
        await Use(0, still);
        await Use(1, still);
        Shoot(0f);
        Near(hits[0].Amount, 50f * 1.04f * 0.6f, 0.05f, "keskiyle SAVURMA %40 azaltır");

        // Oda sahibinin denetimi: 1 numaralı bağlantının (kendi askerimiz) bildirdikleri
        await Fresh(2.2f);
        int unarmed = match.Refused[(int)Refusal.Unarmed];
        void Claim(WeaponKind kind) => match.RemoteShot(1, me.EyePosition, foe.ChestPosition, Vector3.Up, false, foe.Id, true, kind);
        Claim(WeaponKind.Cutter);
        Check(foe.Health == Soldier.MaxHealth && match.Refused[(int)Refusal.Unarmed] == unarmed + 1, "izinsiz keski vuruşu geri çevrilir");
        me.ShowClaimed(WeaponKind.Cutter, 1, 1.0);
        Check(me.Blade.Kind == WeaponKind.Knife && me.Slaps, "izinsiz bildirilen keski yerine kendi bıçağı görünür");
        await Fresh(2.2f);
        await Use(1, still);
        await Ticks(26);
        int locked = match.Refused[(int)Refusal.Locked];
        Claim(WeaponKind.Knife);
        Check(foe.Health == Soldier.MaxHealth && match.Refused[(int)Refusal.Locked] == locked + 1, "SAVURMA sürerken bildirilen vuruş geri çevrilir");

        // T
        await Fresh(2.6f, CharacterKind.Tunga, SkillTable.Kale.Self, charge: 100f);
        await Use(0, still);
        await Ticks(20);
        await Use(2, still);
        Check(skill.Windup > 0f && me.Blade.Look == 0, "T hazırlanıyor, keski kısa");
        await Until(() => skill.Active(SkillSlot.Power), 2f);
        await Ticks(1);
        Check(me.Cutting && me.InHand == Cutter.Models[1] && !skill.Active(SkillSlot.One) && skill.Rest(SkillSlot.One) > 20f, "T: uzun keski, E bitti");
        Check(skill.Judge(SkillSlot.One) == Refusal.Locked && skill.Judge(SkillSlot.Two) == Refusal.Locked, "T sürerken E ve R kilitli");
        await Ticks(38);
        await Shots(still, 3);
        Check(!foe.Alive, "T'nin 150'si KALE'deki TUNGA'yı da düşürür");
        player.Scripted = still with { Slot = HeldSlot.Main, Throw = true };
        await Ticks(4);
        player.Scripted = still with { Slot = HeldSlot.Pistol };
        await Ticks(4);
        Check(me.Cutting && skill.Active(SkillSlot.Power), "T'de başka silah ve bomba ele alınmaz");
        await Until(() => foe.Alive, 12f);
        Shoot(0f);
        Near(hits[0].Amount, 50f * SkillTable.Of(CharacterKind.Tunga).Dealt * 1.04f * 0.6f, 0.05f, "T'de önden mermi");
        await Until(() => !skill.Active(SkillSlot.Power), 10f);
        await Ticks(2);
        Check(!me.Cutting && me.Blade.Kind == WeaponKind.Knife, "T bitince keski kapandı");

        // Ölüm ve silah menüsü
        await Fresh(9f);
        await Use(0, still);
        me.Give(WeaponKind.Knife, (byte)KnifeLook.Klasik);
        Check(me.Cutting && !me.Slaps, "keski elindeyken seçilen bıçak kınına girer");
        match.ApplyDamage(foe, me, 999f, false);
        Check(!me.Alive && me.Blade.Kind == WeaponKind.Knife, "ölünce keski kalmaz");
        await Until(() => me.Alive, 12f);
        await Ticks(3);
        Check(me.Held == HeldSlot.Main && !me.Cutting && skill.Speed <= 1.0501f, "doğunca silahı elde");
        await Fresh(9f);
        await Use(0, still);
        await Use(1, still);
        await Ticks(4);
        Check(match.Effects.Skill!.Curtains == 1, "perde görünüyor");
        await Until(() => !skill.Active(SkillSlot.Two), 3f);
        await Ticks(4);
        Check(match.Effects.Skill!.Curtains == 0, "perde kapandı");
        Check(new[] { CutterAudio.Burn, CutterAudio.Curtain, CutterAudio.Surge, CutterAudio.Swing, CutterAudio.Hit, CutterAudio.Wall }.All(s => s.Data.Length > 8000), "keskinin altı sesi hazır");
        GameSettings.Knife = worn;
        SpeedUp(1);
    }

    /// <summary>Oyuncunun gözünden: hiçbir hareketin savuruşunda kolun içi görünmez ve ekran dolmaz (elde denemesinin bıçak ölçüsü).</summary>
    private async Task BarlasView()
    {
        SpeedUp(1);
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.TeamBattle, TeamSize = 1 }, captureMouse: false);
        Silence(match);
        await Until(() => !match.Frozen, 10f);
        Soldier me = match.LocalSoldier!;
        PlayerController player = match.Player!;
        const float yaw = -Mathf.Pi / 2f;
        var still = new SoldierCommand { Yaw = yaw };
        var ahead = new Vector2(0f, -1f);
        foreach (int slot in new[] { 0, 2 })
        foreach ((string name, SoldierCommand cmd) in new (string, SoldierCommand)[]
        {
            ("dururken", still), ("koşarken", still with { Move = ahead }), ("sessiz", still with { Move = ahead, Silent = true }),
            ("eğilerek", still with { Move = ahead, Crouch = true }), ("zıplarken", still with { Move = ahead, Jump = true }),
        })
        {
            await Wear(match, me, CharacterKind.Barlas, Open, yaw);
            me.Skill.Fill(charge: 100f, rested: true);
            player.Scripted = Press(slot, yaw);
            await Ticks(2);
            player.Scripted = still;
            await Until(() => me.Cutting, 2f);
            await Seconds(0.8f);
            Sight calm = Look(player);
            float most = 0f, hollow = 0f, middle = 0f;
            string at = "";
            int first = match.Shots;
            for (int i = 0; i < 36; i++)
            {
                player.Scripted = cmd with { Fire = true };
                await Ticks(2);
                Sight now = Look(player);
                if (now.Hollow > hollow || now.All > most) at = $"{match.Shots - first}. savuruş, {i * 2} adım";
                (most, hollow, middle) = (Mathf.Max(most, now.All), Mathf.Max(hollow, now.Hollow), Mathf.Max(middle, now.Middle));
            }
            string blade = slot == 0 ? "keski" : "uzun keski";
            Check(calm.Middle < 0.5f && calm.All < 14f, $"{blade}: dururken ekranın ortası açık (alan %{calm.All:0.0})");
            Check(hollow < 0.1f && most < 25f, $"{blade}, {name} savururken ekran dolmuyor, kolun içi görünmüyor (en çok %{most:0.0}, orta %{middle:0}, iç yüz %{hollow:0.00}; {at})");
        }
    }

    /// <summary>Açık alanda tek bot: keskiden ateş ederek uzaklaşır; keski kendisindeyse yaklaşıp vurur, uzaktakine koşmaz.</summary>
    private async Task BarlasDuel()
    {
        SpeedUp(4);
        Match match = null!;
        Soldier me = null!, foe = null!;
        BotController bot = null!;
        Vector3 ground = default;
        async Task Begin(ulong seed)
        {
            match = _main.StartMatch(new MatchSettings { Mode = GameMode.TeamBattle, TeamSize = 1, Difficulty = Difficulty.Hard, BotSeed = seed }, captureMouse: false);
            Silence(match);
            foreach (Soldier s in match.Soldiers) s.Cmd = default;
            await Until(() => !match.Frozen, 10f);
            (me, foe) = (match.LocalSoldier!, match.Soldiers.First(s => s.Team != match.LocalSoldier!.Team));
            bot = foe.GetChildren().OfType<BotController>().Single();
            ground = Ground(match, 20f);
        }
        const float yaw = -Mathf.Pi / 2f;
        var still = new SoldierCommand { Yaw = yaw };
        async Task Meet(CharacterKind mine, CharacterKind its, float gap)
        {
            bot.SetPhysicsProcess(false);
            foe.Cmd = default;
            await Until(() => me.Alive && foe.Alive, 12f);
            match.Player!.Scripted = still;
            await Wear(match, me, mine, ground, yaw);
            await Wear(match, foe, its, ground + Vector3.Right * gap, yaw + Mathf.Pi);
            me.Skill.Fill(charge: mine == CharacterKind.Barlas ? 100f : 0f, rested: true);
            foe.Skill.Fill(charge: 0f, rested: its == CharacterKind.Barlas);
        }
        float Gap() => me.GlobalPosition.DistanceTo(foe.GlobalPosition);
        int back = 0, fired = 0;
        const int Tries = 12, Round = 4; // Her dört denemede yeni maç, başka huylu bot: puan sınırı maçı bitirmesin.
        for (int i = 0; i < Tries; i++)
        {
            if (i % Round == 0) await Begin((ulong)(1 + i / Round));
            await Meet(CharacterKind.Barlas, CharacterKind.Ceri, 5f);
            match.Player!.Scripted = Press(2, yaw);
            await Ticks(2);
            match.Player.Scripted = still;
            await Until(() => me.Cutting, 2f);
            int shots = match.Shots;
            bot.SetPhysicsProcess(true);
            await Until(() => !me.Alive, 1.6f);
            if (Gap() > (me.Alive ? 7f : 5.5f)) back++; // Kaçarken oyuncuyu düşürmüş olabilir.
            if (match.Shots > shots) fired++;
        }
        Check(back >= 8, $"zor bot 5 metredeki keskiden uzaklaşır ({Tries} denemede {back})");
        Check(fired >= 8, $"uzaklaşırken ateş eder ({fired})");
        int close = 0, dropped = 0;
        for (int i = 0; i < Tries; i++)
        {
            if (i % Round == 0) await Begin((ulong)(1 + i / Round));
            foreach (float gap in new[] { 7f, 20f })
            {
                await Meet(CharacterKind.Ceri, CharacterKind.Barlas, gap);
                foe.Cmd = Press(0, yaw + Mathf.Pi);
                await Ticks(2);
                foe.Cmd = new SoldierCommand { Yaw = yaw + Mathf.Pi, Slot = HeldSlot.Knife };
                await Ticks(1);
                bot.SetPhysicsProcess(true);
                if (gap > 12f) dropped += await Drops() ? 1 : 0;
                else
                {
                    await Until(() => !me.Alive, 4f);
                    if (!me.Alive && foe.Cutting) close++; // Silahıyla vurduysa sayılmaz.
                    else GD.Print($"    düşüremedi: deneme {i}, ara {Gap():0.0} m, bot {foe.GlobalPosition} {(foe.Alive ? "sağ" : "düştü")}, keski {foe.Cutting}");
                }
            }
        }
        async Task<bool> Drops()
        {
            await Until(() => !foe.Cutting, 2f);
            return !foe.Cutting && Gap() > 10f;
        }
        Check(close >= 10, $"keskili bot 7 metreden gelip düşürür ({Tries} denemede {close})");
        Check(dropped >= 10, $"açıkta 20 metredekine keskiyle koşmaz, silahına döner ({Tries} denemede {dropped})");
        SpeedUp(1);
    }

    /// <summary>BARLAS botları üç yeteneği de kullanır, keskiyle düşürür.</summary>
    private async Task BarlasBots()
    {
        SpeedUp(8);
        int struck = 0, cut = 0, killed = 0, tenths = 0;
        int[] uses = new int[3];
        bool Enough() => uses[0] > 5 && uses[1] > 2 && uses[2] > 2 && cut > 3;
        for (int round = 0; round < 4 && !Enough(); round++) // Bir maç T'lere yetmeden bitebilir.
        {
            Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.TeamBattle, TeamSize = 4, Difficulty = Difficulty.Hard, BotSeed = (ulong)round + 1 }, captureMouse: false);
            foreach (Soldier s in match.Soldiers) s.Look = s.Team == Team.Blue ? CharacterKind.Barlas : CharacterKind.Ceri;
            match.Player!.Scripted = default(SoldierCommand);
            await Ticks(5);
            foreach (Soldier s in match.Soldiers) match.Teleport(s, s.GlobalPosition, s.Cmd.Yaw);
            match.SkillStarted += e => { if (e.Skill.Kind is >= SkillKind.Keski and <= SkillKind.TamGuc) uses[e.Skill.Kind - SkillKind.Keski]++; };
            match.Damaged += d =>
            {
                bool ours = d.Kind == WeaponKind.Cutter && d.Cause == DamageCause.Weapon;
                if (ours) struck++;
                if (d.Fatal) (killed, cut) = (killed + 1, cut + (ours ? 1 : 0));
            };
            for (int i = 0; i < 4000 && !Enough() && !match.Over; i++)
            {
                await Ticks(6);
                if (!match.Frozen) tenths++;
            }
        }
        Check(Enough(), $"BARLAS botları {tenths / 10} sn'de: KESKİ {uses[0]}, SAVURMA {uses[1]}, TAM GÜÇ {uses[2]}; {killed} düşürmenin {cut}'i keskiyle ({struck} isabet)");
        SpeedUp(1);
    }

    // ---------------------------------------------------------------- Resimler

    private async Task BarlasPictures()
    {
        string folder = _args.GetValueOrDefault("klasor", "");
        GameSettings.Look = CharacterKind.Barlas;
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.TeamBattle, TeamSize = 2 }, captureMouse: false);
        Silence(match);
        Soldier me = match.LocalSoldier!, foe = match.Soldiers.First(s => s.Team != me.Team);
        foreach (Soldier s in match.Soldiers) s.Cmd = default;
        await Until(() => !match.Frozen, 10f);
        const float yaw = -Mathf.Pi / 2f;
        Vector3 ahead = new(-Mathf.Sin(yaw), 0f, -Mathf.Cos(yaw)), side = new(-ahead.Z, 0f, ahead.X), home = Open;
        PlayerController player = match.Player!;
        var still = new SoldierCommand { Yaw = yaw };
        player.Scripted = still;
        await Wear(match, me, CharacterKind.Barlas, home, yaw);
        foreach (Soldier s in match.Soldiers) if (s != me && s != foe) match.Teleport(s, home - ahead * 5f + side * 3f, yaw); // Kadraja girmesin.
        async Task Facing(float gap, float off, float turn = 0f)
        {
            await Until(() => foe.Alive, 10f);
            await Wear(match, foe, CharacterKind.Barlas, home + ahead * gap + side * off, yaw + Mathf.Pi + turn);
            foe.Cmd = new SoldierCommand { Yaw = yaw + Mathf.Pi + turn };
            foe.Skill.Fill(charge: 100f, rested: true);
        }
        async Task FoeUses(int slot)
        {
            SoldierCommand now = foe.Cmd;
            foe.Cmd = now with { Skill1 = slot == 0, Skill2 = slot == 1, Skill3 = slot == 2 };
            await Ticks(2);
            foe.Cmd = now;
        }

        // Oyuncunun gözünden
        await Facing(5f, 1.2f, -0.3f);
        me.Skill.Fill(charge: 100f, rested: true);
        await Tap(match, 0);
        await Seconds(1.1f);
        await Shoot(folder, "1-e-durus");
        for (int side2 = 0; side2 < 2; side2++)
        {
            player.Scripted = still with { Fire = true };
            await Ticks(2);
            player.Scripted = still;
            foreach (int i in new[] { 1, 2, 3 })
            {
                await Seconds(0.07f);
                await Shoot(folder, $"1-e-savurus-{side2 + 1}{i}");
            }
            await Seconds(0.5f);
        }
        await Tap(match, 1);
        await Seconds(0.45f);
        await Shoot(folder, "2-r-keskiyle");
        await Until(() => !me.Skill.Active(SkillSlot.One) && !me.Skill.Active(SkillSlot.Two), 12f);
        me.Skill.Fill(rested: true);
        await Seconds(0.6f);
        await Tap(match, 1);
        await Seconds(0.45f);
        await Shoot(folder, "2-r-silahla");
        await Until(() => !me.Skill.Active(SkillSlot.Two), 3f);
        me.Skill.Fill(charge: 100f);
        await Tap(match, 2);
        await Seconds(2f);
        await Shoot(folder, "3-t-durus");
        player.Scripted = still with { Fire = true };
        await Ticks(2);
        player.Scripted = still;
        await Seconds(0.16f);
        await Shoot(folder, "3-t-savurus");
        await Seconds(0.6f);

        // Düşürme akışı
        await Facing(2.2f, 0f);
        player.Scripted = still with { Fire = true };
        await Ticks(4);
        player.Scripted = still;
        await Seconds(0.25f);
        await Shoot(folder, "4-dusurme");
        await Until(() => !me.Skill.Active(SkillSlot.Power), 10f);

        // Rakibin gördüğü
        await Seconds(0.7f);
        await Facing(3f, -0.35f, 0.35f);
        await Seconds(0.4f);
        await Shoot(folder, "5-kolunda-kehribar");
        await FoeUses(0);
        await Seconds(1f);
        await Shoot(folder, "5-e-durus");
        for (int i = 0; i < 2; i++)
        {
            foe.Cmd = foe.Cmd with { Fire = true };
            await Ticks(2);
            foe.Cmd = foe.Cmd with { Fire = false };
            foreach (int k in new[] { 1, 2 })
            {
                await Seconds(0.09f);
                await Shoot(folder, $"5-e-savurus-{i + 1}{k}");
            }
            await Seconds(0.5f);
        }
        async Task Going(string name, SoldierCommand cmd, float turn, float start, float wait)
        {
            float way = yaw + turn;
            Vector3 walk = new(-Mathf.Sin(way), 0f, -Mathf.Cos(way));
            if (!foe.Cutting)
            {
                foe.Skill.Fill(rested: true);
                await FoeUses(0);
                await Seconds(0.8f);
            }
            foe.GlobalPosition = home + ahead * 3.4f - side * 0.5f - walk * start;
            foe.ResetPhysicsInterpolation();
            foe.Cmd = cmd with { Yaw = way, Slot = HeldSlot.Knife };
            await Seconds(wait);
            await Shoot(folder, name);
            foe.Cmd = new SoldierCommand { Yaw = way, Slot = HeldSlot.Knife };
        }
        var forward = new Vector2(0f, -1f);
        await Going("6-kosarken", new SoldierCommand { Move = forward }, Mathf.Pi * 0.62f, 4.2f, 0.55f);
        await Going("6-sessiz", new SoldierCommand { Move = forward, Silent = true }, Mathf.Pi * 0.62f, 2.8f, 0.5f);
        await Going("6-egilerek", new SoldierCommand { Move = forward, Crouch = true }, Mathf.Pi * 0.62f, 1.4f, 0.4f);
        await Going("6-ziplarken", new SoldierCommand { Move = forward, Jump = true }, Mathf.Pi * 0.62f, 2.4f, 0.16f);
        await Until(() => !foe.Skill.Active(SkillSlot.One), 10f);
        await Facing(3f, -0.35f, 0.35f);
        await FoeUses(1);
        await Seconds(0.5f);
        await Shoot(folder, "7-r-silahla");
        await Until(() => !foe.Skill.Active(SkillSlot.Two), 3f);
        await FoeUses(2);
        await Seconds(0.5f);
        await Shoot(folder, "8-t-hazirlik");
        await Seconds(1.4f);
        await Shoot(folder, "8-t-durus");
        await Wear(match, me, CharacterKind.Barlas, home - ahead * 0.8f, yaw); // Uzun keskinin menzilinden çıkar.
        foe.Cmd = foe.Cmd with { Fire = true };
        await Ticks(2);
        foe.Cmd = foe.Cmd with { Fire = false };
        await Seconds(0.12f);
        await Shoot(folder, "8-t-savurus");
    }

    // ---------------------------------------------------------------- Ağda

    private async Task BarlasRoom()
    {
        GameSettings.PlayerName = Hosting ? "Kurucu" : "Konuk";
        GameSettings.Look = CharacterKind.Barlas;
        GameSettings.Knife = KnifeLook.Klasik;
        if (Hosting) await BarlasHost();
        else await BarlasGuest();
    }

    private async Task BarlasHost()
    {
        Check(await Net.HostAsync(false, new MatchSettings { TeamSize = 2, Mode = GameMode.TeamBattle }) is null, "oda kuruldu");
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

        // Konuk, oda sahibinin TAM GÜÇ'ü sürerken girer.
        await Hear("kapida", 40f);
        me.Skill.Fill(charge: 100f, rested: true);
        await Tap(match, 2);
        await Until(() => me.Skill.Active(SkillSlot.Power), 3f);
        Tell("gir");
        _heard.Remove("hazir");
        await Hear("hazir", 40f);
        Soldier guest = match.Soldiers.Single(s => s.DisplayName == "Konuk");
        await Seconds(0.4f);
        Check(me.Skill.Active(SkillSlot.Power), $"konuk girince TAM GÜÇ sürüyor ({me.Skill.Left(SkillSlot.Power):0.0} sn)");
        Check(await Ask("oda-sahibi") == "True:Cutter:1:1", "geç giren konuk uzun keskiyi elde görüyor");
        guest.Look = CharacterKind.Barlas;
        match.Teleport(guest, Open, -Mathf.Pi / 2f);
        await Until(() => !me.Skill.Active(SkillSlot.Power), 10f);
        await Seconds(0.6f);
        Check(await Ask("oda-sahibi") == "False:Carbine:0:0" || me.Main.Kind != WeaponKind.Carbine, "T bitince konuk da silahı görüyor");
        guest.EndProtection();

        // İzinsiz keski: elinde sayılmaz, vuruşu geri çevrilir
        int unarmed = match.Refused[(int)Refusal.Unarmed];
        match.Teleport(me, guest.GlobalPosition + Vector3.Right * 2f, Mathf.Pi / 2f);
        me.EndProtection();
        guest.Skill.Fill(charge: 0f);
        await Seconds(0.5f);
        await Ask("hile");
        await Seconds(0.4f);
        Check(guest.Blade.Kind == WeaponKind.Knife && me.Health == Soldier.MaxHealth && match.Refused[(int)Refusal.Unarmed] > unarmed, $"izinsiz keski kabul edilmedi ({match.Refused[(int)Refusal.Unarmed] - unarmed} ret)");
        await Ask("duzelt");

        // Dürüst E: hemen elde, tek vuruş, seçince iki yanda biter
        guest.Skill.Fill(rested: true);
        await Seconds(0.5f);
        Check(await Ask("e") == "hemen", "E konukta beklemeden açıldı");
        await Seconds(0.6f);
        Check(guest.Cutting && guest.Skill.Active(SkillSlot.One), "oda sahibi konuğun elinde keskiyi görüyor");
        int kills = guest.Kills;
        await Ask("vur");
        await Seconds(0.5f);
        Check(!me.Alive && guest.Kills == kills + 1, "konuğun keskisi oda sahibini tek vuruşta düşürdü");
        await Ask("tabanca");
        await Seconds(0.4f);
        Check(!guest.Skill.Active(SkillSlot.One) && !guest.Cutting && guest.Weapon.Kind == WeaponKind.Pistol && guest.Skill.Rest(SkillSlot.One) > 20f, "konuk tabancaya geçince E oda sahibinde de bitti");
        Check(await Ask("bekleme") is var rest && Math.Abs(float.Parse(rest) - guest.Skill.Rest(SkillSlot.One)) < 1.2f, $"beklemesi iki yanda aynı ({rest})");

        // Hazır sanılan T'ye ret
        guest.Skill.Fill(charge: 0f);
        int empty = match.Refused[(int)Refusal.Empty];
        Check(await Ask("ret") == "Empty geri" && match.Refused[(int)Refusal.Empty] == empty + 1, "yükü olmayan T geri çevrildi, konukta da geri alındı");

        // SAVURMA ve T: süreler, hız ve geçerli vuruşların kabulü
        await Until(() => me.Alive, 8f);
        await Seconds(0.3f);
        Refusal[] honest = [Refusal.Unarmed, Refusal.Locked, Refusal.Reach, Refusal.Rate];
        int[] before = [.. honest.Select(r => match.Refused[(int)r])];
        guest.Skill.Fill(charge: 100f, rested: true);
        await Seconds(0.5f);
        await Ask("r");
        await Seconds(0.3f);
        Check(guest.Skill.Active(SkillSlot.Two), "SAVURMA oda sahibinde sürüyor");
        match.Teleport(me, guest.GlobalPosition + Vector3.Right * 8f, Mathf.Pi / 2f);
        float health = guest.Health;
        match.ApplyDamage(me, guest, 50f, false, WeaponKind.Carbine);
        Near(health - guest.Health, 50f * 1.04f * 1.04f * 0.4f, 0.05f, "konuğun perdesini oda sahibi hesaplıyor");
        await Hear("r-ates", 10f);
        await Seconds(0.5f);
        await Ask("t");
        await Until(() => guest.Skill.Active(SkillSlot.Power), 3f);
        await Seconds(0.5f);
        Check(guest.Cutting && guest.InHand == Cutter.Models[1], "konuğun uzun keskisi oda sahibinde görünüyor");
        string run = await Ask("kos");
        Check(float.Parse(run) is > 9.2f and < 9.45f, $"konuk keskiyle 9,4 m/sn koştu ({run})");
        await Hear("t-son", 20f);
        await Seconds(0.8f);
        Check(!guest.Cutting && !guest.Skill.Active(SkillSlot.Power), "T iki yanda da bitti");
        int[] after = [.. honest.Select(r => match.Refused[(int)r])];
        Check(before.SequenceEqual(after), $"dürüst konuğun hiçbir saldırısı geri çevrilmedi ({Reasons(match.Refused)})");
        Check(match.FastSteps == 0, "hız sayacı dürüst konuğu saymadı");
        Tell("bitti");
        await Until(() => Net.Members.Count == 1, 10f);
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.5f);
    }

    private async Task BarlasGuest()
    {
        Check(await Net.JoinAsync(_args["adres"]) is null, "odaya bağlanıldı");
        Tell("kapida");
        await Hear("gir", 20f);
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Until(() => _main.Match is null, 5f);
        _heard.Clear();
        int shows = 0;
        Check(await Net.JoinAsync(_args["adres"]) is null, "yeniden bağlanıldı");
        await Until(() => _main.Match is not null, 20f);
        _main.Match!.SkillStarted += e => { if (!e.Soldier.IsLocal) shows++; };
        await Until(() => _main.Match?.LocalSoldier is { Alive: true }, 20f);
        Match match = _main.Match!;
        Soldier me = match.LocalSoldier!, host = match.Soldiers.Single(s => s.DisplayName == "Kurucu");
        PlayerController player = match.Player!;
        const float yaw = -Mathf.Pi / 2f;
        var still = new SoldierCommand { Yaw = yaw };
        player.Scripted = still;
        Refusal? denied = null;
        match.SkillDenied += (_, reason) => denied = reason;
        Tell("hazir");

        async Task On(string word, Func<Task<string>> answer)
        {
            await Hear(word, 40f);
            _heard.Remove(word);
            Tell(word + "-yanit", await answer());
        }
        Task Say(string word, Func<string> answer) => On(word, () => Task.FromResult(answer()));
        async Task Use(int slot)
        {
            player.Scripted = Press(slot, yaw);
            await Ticks(2);
            player.Scripted = still;
        }
        string Host() => $"{host.Cutting}:{host.Weapon.Kind}:{host.Weapon.Look}:{(host.Skill.Active(SkillSlot.Power) ? 1 : 0)}";
        await On("oda-sahibi", async () =>
        {
            await Until(() => host.Cutting && shows == 1, 2f);
            Check(shows == 1, "süren T'nin gösterisi bir kez geldi");
            return Host();
        });
        await Say("oda-sahibi", Host);
        await On("hile", async () =>
        {
            for (int i = 0; i < 30; i++)
            {
                me.Show(WeaponKind.Cutter, Cutter.Long);
                await Ticks(1);
                if (i % 10 == 0) Net.SendShot(new ShotInfo(me, me.EyePosition, host.ChestPosition, Vector3.Up, host, false, WeaponKind.Cutter), host.Id, true);
            }
            return "";
        });
        await On("duzelt", async () =>
        {
            me.Show(WeaponKind.Knife, 0);
            await Ticks(5);
            return "";
        });
        await On("e", async () =>
        {
            await Use(0);
            return me.Cutting ? "hemen" : "geç";
        });
        await On("vur", async () =>
        {
            for (int i = 0; i < 80 && host.Alive; i++)
            {
                Vector3 to = host.ChestPosition - me.EyePosition;
                player.Scripted = still with { Yaw = Mathf.Atan2(-to.X, -to.Z), Fire = true };
                await Ticks(1);
            }
            player.Scripted = still;
            return "";
        });
        await On("tabanca", async () =>
        {
            player.Scripted = still = still with { Slot = HeldSlot.Pistol };
            await Ticks(3);
            Check(!me.Cutting && me.Held == HeldSlot.Pistol && !me.Skill.Active(SkillSlot.One), "tabanca seçince konukta E bitti");
            return "";
        });
        await Say("bekleme", () => $"{me.Skill.Rest(SkillSlot.One):0.0}");
        await On("ret", async () =>
        {
            await Seconds(0.6f);
            bool began = false;
            for (int i = 0; i < 20 && !began; i++) // Araya giren paket yükü yine sıfırlayabilir.
            {
                me.Skill.Fill(charge: 100f);
                await Use(2);
                began = me.Skill.Windup > 0f;
                if (!began) await Ticks(2);
            }
            denied = null;
            await Until(() => denied is not null, 2f);
            await Seconds(0.3f);
            return $"{denied} {(began && me.Skill.Windup <= 0f && !me.Cutting ? "geri" : "kaldı")}";
        });
        await On("r", async () =>
        {
            await Use(1);
            Check(me.Skill.Active(SkillSlot.Two), "SAVURMA konukta hemen başladı");
            return "";
        });
        int shots = 0;
        match.ShotFired += s => { if (s.Shooter == me) shots++; };
        player.Scripted = still with { Fire = true };
        await Until(() => !me.Skill.Active(SkillSlot.Two), 3f);
        Check(shots == 0, "perde sürerken konuk ateş edemedi");
        await Seconds(0.6f);
        Check(shots > 0, "perde bitince ateş etti");
        player.Scripted = still;
        Tell("r-ates");
        await On("t", async () =>
        {
            await Use(2);
            return "";
        });
        await On("kos", async () =>
        {
            float most = 0f;
            for (int i = 0; i < 40; i++)
            {
                player.Scripted = still with { Move = new Vector2(0f, -1f), Fire = true };
                await Ticks(1);
                most = Mathf.Max(most, me.HorizontalSpeed);
            }
            return $"{most:0.00}";
        });
        player.Scripted = still with { Fire = true }; // T boyunca ve biter bitmez saldırır.
        await Until(() => !me.Skill.Active(SkillSlot.Power), 12f);
        Check(!me.Cutting && me.Held == HeldSlot.Pistol, "T bitince konuğun elinde tabancası var");
        await Seconds(0.8f);
        player.Scripted = still;
        Tell("t-son");
        await Hear("bitti", 40f);
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.5f);
    }
}
