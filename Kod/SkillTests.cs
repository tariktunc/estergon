using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Yeteneklerin denemeleri; anahtar (Skills.On) açıktır, --yeteneksiz öbür denemeleri kapalıyken koşturur.
///   -- --test=yetenek                            tek bilgisayarda bütün kurallar
///   -- --test=yetenekresim --klasor=C:/...       üç hücre, ALPAGUT'un yetenekleri ve kurbana yazılanlar (pencereli)
///   -- --test=yetenekoda --rol=…                 konukta (Test/ag_testi.py yetenekoda)
/// </summary>
public partial class Tests
{
    /// <summary>Askeri verilen karakterle, düşmansız bir yerde yeniden doğurur ve korumasını bitirir.</summary>
    private async Task Wear(Match match, Soldier soldier, CharacterKind who, Vector3 spot, float yaw = 0f)
    {
        soldier.Look = who;
        match.Teleport(soldier, spot, yaw);
        soldier.EndProtection();
        await Ticks(2);
    }

    /// <summary>Yetenekler açıkken herkes ÇERİ olur: karakterin etkeni öbür denemelerin hasar sayılarına karışmasın.</summary>
    private static void Unmarked(Match match)
    {
        if (!Skills.On) return;
        foreach (Soldier soldier in match.Soldiers)
        {
            soldier.Look = CharacterKind.Ceri;
            match.Teleport(soldier, soldier.GlobalPosition, soldier.Cmd.Yaw);
        }
    }

    private static SoldierCommand Press(int slot, float yaw = 0f) => new() { Yaw = yaw, Skill1 = slot == 0, Skill2 = slot == 1, Skill3 = slot == 2 };

    /// <summary>Oyuncu yetenek tuşuna basıp bırakır.</summary>
    private async Task Tap(Match match, int slot)
    {
        float yaw = match.LocalSoldier!.Cmd.Yaw;
        match.Player!.Scripted = Press(slot, yaw);
        await Ticks(2);
        match.Player.Scripted = new SoldierCommand { Yaw = yaw };
        await Ticks(2);
    }

    private async Task SkillsAll()
    {
        Kits();
        SpeedUp(4);
        GameSettings.Look = CharacterKind.Alpagut;
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.TeamBattle, TeamSize = 3 }, captureMouse: false);
        Silence(match);
        Soldier me = match.LocalSoldier!, mate = match.Soldiers.First(s => s.Team == me.Team && s != me);
        Soldier[] foes = [.. match.Soldiers.Where(s => s.Team != me.Team)];
        foreach (Soldier s in match.Soldiers) if (s != me) await Wear(match, s, CharacterKind.Ceri, s.GlobalPosition); // Etkenleri 1,00
        SkillState skill = me.Skill;
        Vector3 home = me.GlobalPosition;
        match.Player!.Scripted = default(SoldierCommand);
        List<(SkillSlot Slot, Refusal Reason)> denied = [];
        List<SkillKind> begun = [];
        match.SkillDenied += (slot, reason) => denied.Add((slot, reason));
        match.SkillStarted += e => { if (e.Soldier == me) begun.Add(e.Skill.Kind); };

        // Geri sayım
        Check(match.Frozen && skill is { Usable: true, Embers: 1, Charge: 0f } && skill.Rest(SkillSlot.One) == 0f, "maç başı: E ve R hazır, bir kor var, T boş");
        await Tap(match, 1);
        Check(begun.Count == 0 && skill.Embers == 1 && skill.Charge == 0f, "geri sayımda yetenek yok, T dolmaz");
        await Until(() => !match.Frozen, 10f);
        match.Teleport(me, home, 0f);
        Check(me.Protected, "doğuşta koruma var");
        await Tap(match, 1);
        Check(begun.SequenceEqual([SkillKind.Kizisma]) && !me.Protected, "R: KIZIŞMA başladı, doğuş koruması bitti");
        Check(skill.Embers == 0 && skill.Active(SkillSlot.Two), "bir kor yandı");
        Near(skill.Speed, SkillTable.Kizisma.Speed, 0.001f, "kızışınca hız çarpanı");
        Near(Match.Factor(me, foes[0], gun: true), 1.15f, 0.001f, "kızışınca silah hasarı");
        Near(Match.Factor(me, foes[0], gun: false), 1f, 0.001f, "kızışınca bıçak ve bomba hasarı aynı");
        await Tap(match, 0);
        Check(denied.LastOrDefault() == (SkillSlot.One, Refusal.Empty), "koru olmayan E ret");
        await Until(() => !skill.Active(SkillSlot.Two), 6f);
        Check(skill.Speed == 1f && Match.Factor(me, foes[0], true) == 1f, "4 saniye sonra etki bitti");
        float wait = skill.Rest(SkillSlot.One);
        Check(wait is > 19f and < 23f, $"yeni kor 25 saniyede gelir (kalan {wait:0.0})");
        await Until(() => skill.Embers > 0, 30f);
        Check(skill.Embers == 1 && skill.Rest(SkillSlot.One) == 0f, "kor geldi, yetenek yine hazır");

        // Onarım
        skill.Fill(embers: 3, rested: true);
        match.ApplyDamage(foes[0], me, 60f, false);
        Near(me.Health, 40f, 0.01f, "60 hasar");
        await Tap(match, 0);
        Check(skill.Active(SkillSlot.One) && skill.Embers == 2, "E: ONARIM başladı");
        await Tap(match, 1);
        Check(!skill.Active(SkillSlot.Two) && denied[^1] == (SkillSlot.Two, Refusal.Resting) && skill.Embers == 2, "iki kullanım arası 6 saniye");
        int shots = match.Shots;
        match.Player.Scripted = new SoldierCommand { Fire = true };
        await Ticks(6);
        match.Player.Scripted = default(SoldierCommand);
        Check(match.Shots > shots && skill.Active(SkillSlot.One), "onarırken ateş edilir");
        await Until(() => !skill.Active(SkillSlot.One), 4f);
        Near(me.Health, 75f, 0.6f, "ONARIM 35 can verdi");
        skill.Fill(embers: 2, rested: true);
        await Tap(match, 0);
        await Ticks(40);
        float before = me.Health;
        match.ApplyDamage(foes[0], me, 10f, false);
        Check(!skill.Active(SkillSlot.One), "vurulunca ONARIM durdu");
        await Ticks(60);
        Near(me.Health, before - 10f, 0.01f, "durduktan sonra can gelmiyor");

        // Yük kaynakları
        skill.Fill(charge: 0f, embers: 1, rested: true);
        await Ticks(120);
        Near(skill.Charge, 1.4f, 0.05f, "iki saniyede yük");
        async Task Ready(Soldier foe)
        {
            await Until(() => foe.Alive, 10f);
            foe.EndProtection();
        }
        skill.Fill(charge: 0f);
        await Ready(foes[0]);
        match.ApplyDamage(me, foes[0], 200f, false);
        Check(!foes[0].Alive && skill.Embers == 2, "düşürme bir kor verdi");
        Near(skill.Charge, 10f, 0.01f, "düşürme yükü");
        skill.Fill(charge: 0f);
        await Ready(foes[1]);
        match.ApplyDamage(me, foes[1], 60f, false);
        match.ApplyDamage(mate, foes[1], 60f, false);
        Check(!foes[1].Alive && me.Assists == 1 && skill.Embers == 3, "yardım bir kor verdi");
        Near(skill.Charge, 6f, 0.01f, "yardım yükü");
        await Ready(foes[2]);
        match.ApplyDamage(me, foes[2], 200f, false);
        Check(skill.Embers == 3, "en çok üç kor");

        // HARLAMA
        skill.Fill(charge: 50f);
        denied.Clear();
        await Tap(match, 2);
        Check(denied.SequenceEqual([(SkillSlot.Power, Refusal.Empty)]), "yarım yükle T ret");
        skill.Fill(charge: 100f, embers: 2, rested: true);
        await Tap(match, 2);
        Check(skill.Windup > 0.6f && skill.Charge == 100f && !skill.Active(SkillSlot.Power), "T hazırlanıyor, yük daha durur");
        await Tap(match, 0);
        Check(skill.Embers == 2 && !skill.Active(SkillSlot.One), "hazırlıkta başka yetenek yok");
        await Until(() => skill.Active(SkillSlot.Power), 2f);
        Near(skill.Left(SkillSlot.Power), 14f, 0.1f, "HARLAMA iki korla 14 saniye");
        Check(skill is { Charge: 0f, Embers: 2, Shield: 20f }, "yük harcandı, kor durdu, 20 kalkan");
        await Tap(match, 1);
        Check(denied[^1] == (SkillSlot.Two, Refusal.Locked) && skill.Embers == 2, "HARLAMA'da E ve R kilitli");
        Near(Match.Factor(me, foes[0], true), 1.15f, 0.001f, "HARLAMA'da silah hasarı");
        DamageInfo last = default;
        match.Damaged += d => last = d;
        before = me.Health;
        float assisted = me.Wounds.From(foes[0]);
        match.ApplyDamage(foes[0], me, 12f, false);
        Check(me.Health == before && last is { Amount: 0f, Soaked: 12f } && skill.Shield == 8f && me.Wounds.From(foes[0]) == assisted, "kalkan 12 hasarı emdi, can ve yardım payı aynı");
        match.ApplyDamage(foes[0], me, 20f, false);
        Near(me.Health, before - 12f, 0.01f, "kalkanı aşan hasar cana gitti");
        Check(last.Soaked == 8f && skill.Shield == 0f, "kalkan bitti");
        match.ApplyDamage(foes[0], me, me.Health - 30f, false);
        await Ready(foes[0]);
        float left = skill.Left(SkillSlot.Power);
        match.ApplyDamage(me, foes[0], 200f, false);
        Near(me.Health, 70f, 0.01f, "HARLAMA'da düşürme 40 can verdi");
        Check(skill.Left(SkillSlot.Power) == left && skill.Charge == 0f, "süre uzamadı, sürerken yük gelmedi");
        skill.GiveShield(20f, 10f);
        me.EndProtection();
        KnifeLook look = foes[1].KnifeLook;
        await Ready(foes[1]);
        foes[1].Give(WeaponKind.Knife, (byte)KnifeLook.Tokat);
        match.ApplyDamage(foes[1], me, 45f, false, WeaponKind.Knife);
        Check(!me.Alive && last.Fatal && last.Amount == 70f, "tokat kalkanı da geçip düşürdü");
        foes[1].Give(WeaponKind.Knife, (byte)look);
        Check(!skill.Active(SkillSlot.Power) && skill is { Shield: 0f, Embers: 1 } && skill.Bits == SkillBits.None, "ölünce HARLAMA ve kalkan bitti, bir kor kaldı");

        // Ölüm, karakter, takım
        skill.Fill(charge: 100f);
        await Until(() => me.Alive, 10f);
        Check(skill.Charge == 100f, "yük ölümden sonra durur");
        await Tap(match, 2);
        match.ApplyDamage(me, me, 999f, false);
        Check(!me.Alive && skill.Charge == 100f && skill.Windup == 0f, "hazırlanırken ölen yükünü kaybetmez");
        await Tap(match, 0);
        Check(denied[^1].Reason == Refusal.Locked, "ölüyken yetenek yok");
        skill.Fill(charge: 80f, embers: 1);
        await Wear(match, me, CharacterKind.Tunga, home);
        Check(skill.Kit.Who == CharacterKind.Tunga && skill.Charge is >= 40f and < 40.1f, "karakter değişti: yük yarıya indi"); // TUNGA hazır: aradaki iki adımda yükü kendiliğinden de artar.
        Check(skill.Rest(SkillSlot.One) > 15f, "karakter değişince E tam beklemede");
        Near(Match.Factor(foes[0], me, true), 0.97f, 0.001f, "TUNGA'nın aldığı hasar");
        if (SkillTable.Kits.FirstOrDefault(k => !SkillSet.Of(k).Ready) is { } later)
        {
            await Wear(match, me, later.Who, home);
            Check(!skill.Usable, $"yapılmamış yetenekler kapalı ({later.Who})");
            await Wear(match, me, CharacterKind.Tunga, home);
        }
        me.Look = CharacterKind.Alpagut;
        Check(skill.Kit.Who == CharacterKind.Tunga, "hayatın ortasında karakter değişmez");
        await Wear(match, me, CharacterKind.Alpagut, home);
        Check(match.AskSwitch() == SwitchAnswer.Done && skill.Charge == 0f && skill.Embers == 1, "takım değişince yük sıfırlandı");
        await Until(() => me.Alive, 10f);
        Check(skill.Rest(SkillSlot.One) == 0f, "yeni takımda E ve R hazır");

        await Order(match, me, foes.First(f => f.Team != me.Team || f.IsBot && f.Team != me.Team));
        await Moving(match, me);

        // Maç sonu
        skill.Fill(charge: 90f, embers: 2, rested: true);
        await Tap(match, 1);
        Check(skill.Active(SkillSlot.Two), "maç bitmeden KIZIŞMA");
        typeof(Match).GetMethod("End", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(match, [null]);
        Check(!skill.Active(SkillSlot.Two) && skill.Charge == 0f, "maç bitince her etki ve yük silindi");

        await BotSkills();
        await ToygarAll();
        await CeriSkills();
        await TungaSkills();
        await BarlasAlone();
        await SightSkills();
        await MixedSkills();
        await BotAnswers();
    }

    /// <summary>Etkenlerin hesapla vuruş sayıları (YAPIM-PLANI bölüm 3).</summary>
    private void Kits()
    {
        Check(SkillTable.Kits.Count == 7 && SkillTable.Kits.All(k => k.Skills.Length == 3), "yedi karakter, üçer yetenek");
        Check(SkillTable.Kits.SelectMany(k => k.Skills).Select(s => s.Kind).Distinct().Count() == 21, "yirmi bir ayrı yetenek");
        Check(SkillTable.Kits.All(k => k.Skills[2] is { Rest: 0f, Heard: SkillTable.PowerHeard, Counter.Length: > 0 }), "her T 65 metreden duyulur, karşılık ipucu var");
        Kit light = SkillTable.Of(CharacterKind.Toygar), heavy = SkillTable.Of(CharacterKind.Tunga);
        float hot = SkillTable.Kizisma.Damage;
        int Hits(string gun, bool far, float factor, float shield = 0f)
        {
            WeaponSpec spec = Arsenal.All.Single(w => w.Name == gun);
            float one = spec.Damage(far ? 200f : 0f, false) * spec.Pellets * Mathf.Clamp(factor, SkillTable.LeastFactor, SkillTable.MostFactor);
            return Mathf.CeilToInt((Soldier.MaxHealth + shield) / one - 0.0001f);
        }
        foreach ((string gun, string expected) in new[]
        {
            ("BOZKURT", "4/6 4/7 5 6 4/6 4/6"), ("MEHMETÇİK", "3/4 3/4 4 5 3/4 3/4"), ("KARTAL", "3/3 3/4 4 4 3/3 3/3"), ("PARS", "5/10 5/10 6 7 5/9 5/8"),
            ("ŞAHİ", "5/7 5/7 6 7 4/6 4/6"), ("ATMACA", "4/7 4/7 5 5 4/6 3/6"), ("DOĞAN", "1/1 1/1 2 2 1/1 1/1"), ("ARSLAN", "1/4 1/4 2 2 1/3 1/3"),
            // 0.6.8'in silahları: plan değil, silah ve karakter tablosunun bugünkü sonucu. Biri değişirse burada görünür.
            ("ŞAHİN", "4/7 5/7 5 6 4/6 4/6"), ("BAYKUŞ", "4/6 4/6 5 6 4/5 4/5"), ("ÇAKAL", "5/8 5/8 6 7 5/7 4/7"), ("TURNA", "5/9 5/9 6 7 5/8 4/8"),
            ("VAŞAK", "3/4 3/4 4 5 3/4 3/4"), ("LAÇİN", "4/5 4/5 5 6 4/5 4/5"), ("ŞİMŞEK", "2/2 2/2 2 2 2/2 2/2"), ("YILDIRIM", "1/1 1/1 1 1 1/1 1/1"),
            ("AKINCI", "1/1 1/2 2 2 1/1 1/1"), ("SİPAHİ", "1/1 1/2 2 2 1/1 1/1"), ("TUFAN", "1/1 1/1 1 1 1/1 1/1"), ("KOÇBAŞI", "1/3 1/3 2 2 1/3 1/3"),
            ("GÜRZ", "2/5 2/5 2 3 2/4 2/4"), ("TOPUZ", "1/7 1/7 1 1 1/6 1/6"), ("TOKMAK", "1/5 1/5 2 2 1/4 1/4"), ("BALTA", "1/5 1/5 1 2 1/4 1/4"),
            ("BALYEMEZ", "4/5 4/6 5 5 4/5 3/5"), ("TAZI", "4/9 4/9 5 6 4/8 4/8"), ("KARAKULAK", "4/7 4/7 5 6 4/7 4/6"), ("ARI", "6/12 6/12 7 9 6/11 5/10"),
            ("ÇEVİK", "5/7 6/7 7 8 5/7 5/6"), ("GÖLGE", "5/8 5/8 6 7 5/8 4/7"), ("ŞAHBAZ", "4/7 4/7 5 6 4/7 4/6"), ("BALABAN", "2/3 2/4 3 3 2/3 2/3"),
            ("ÇAVUŞ", "3/6 3/7 4 5 3/6 3/6"), ("KUZGUN", "4/4 4/5 4 5 3/4 3/4"), ("DEMİR", "5/12 6/12 7 8 5/11 5/10"), ("ALTIPATLAR", "2/2 2/2 2 3 2/2 2/2"),
        })
        {
            string Both(float factor) => $"{Hits(gun, false, factor)}/{Hits(gun, true, factor)}";
            string found = $"{Both(1f)} {Both(heavy.Taken)} {Hits(gun, false, heavy.Taken, SkillTable.OmuzZirhi.Shield)} {Hits(gun, false, heavy.Taken, SkillTable.Kale.Self)} {Both(light.Dealt * light.Taken)} {Both(hot)}";
            Check(found == expected, $"{gun}: gövdeye vuruş sayıları {found}" + (found == expected ? "" : $" (beklenen: {expected})"));
        }
        Check(Hits("BOZKURT", false, heavy.Dealt * heavy.Taken) == 5 && Hits("DOĞAN", true, heavy.Dealt * heavy.Taken) == 2, "TUNGA TUNGA'ya: BOZKURT 5, DOĞAN uzakta 2");
    }

    /// <summary>Hasar sırası gerçek askerlerde: koruma, etken, kalkan, düşme.</summary>
    private async Task Order(Match match, Soldier me, Soldier foe)
    {
        await Until(() => foe.Alive && me.Alive, 10f);
        DamageInfo last = default;
        void Seen(DamageInfo d) => last = d;
        match.Damaged += Seen;
        match.Teleport(foe, foe.GlobalPosition, 0f);
        match.ApplyDamage(me, foe, 50f, false);
        Check(foe.Health == Soldier.MaxHealth && last.Victim is null, "korunan asker hasar almaz");
        await Wear(match, foe, CharacterKind.Barlas, foe.GlobalPosition);
        match.ApplyDamage(me, foe, 50f, false, WeaponKind.Carbine);
        Near(last.Amount, 52f, 0.01f, "BARLAS'a 50'lik mermi");
        match.ApplyDamage(me, foe, 10f, false, cause: DamageCause.Blast);
        Near(last.Amount, 10.4f, 0.01f, "bombada yalnız kurbanın etkeni");
        foe.Skill.GiveShield(40f, 5f);
        match.ApplyDamage(foe, foe, 999f, false);
        Check(!foe.Alive && last.Soaked == 0f, "düşme hasarı kalkana takılmaz");
        match.Damaged -= Seen;
    }

    /// <summary>Hız tavanı, yavaşlama, kilitler ve tuşlar.</summary>
    private async Task Moving(Match match, Soldier me)
    {
        await Until(() => me.Alive, 10f);
        SkillState skill = me.Skill;
        const float yaw = Mathf.Pi; // Field, +Z yönü
        var run = new SoldierCommand { Move = new Vector2(0f, -1f), Yaw = yaw, Slot = HeldSlot.Knife };
        async Task<float> Fastest(SoldierCommand cmd, int ticks)
        {
            match.Teleport(me, Field, yaw); // Üste olmaz: orada doğan arkadaşı onu iter, 1,5 m öndeki duvar yavaşlatır.
            float most = 0f;
            for (int i = 0; i < ticks; i++)
            {
                if (cmd.Skill2) skill.Slow = 1f;
                match.Player!.Scripted = cmd with { Skill2 = false };
                await Ticks(1);
                if (i > ticks / 2) most = Mathf.Max(most, me.HorizontalSpeed);
            }
            match.Player!.Scripted = new SoldierCommand { Yaw = yaw, Slot = HeldSlot.Knife };
            return most;
        }
        float plain = await Fastest(run, 40), slow = await Fastest(run with { Skill2 = true }, 40);
        Check(plain >= Soldier.RunSpeed && plain <= SkillTable.TopSpeed + 0.01f, $"bıçakla koşu tavanın altında ({plain:0.00})");
        Check(slow is > 2.5f and <= SkillTable.SlowSpeed + 0.01f, $"yavaşlatılan 3,4 m/sn'yi geçemez ({slow:0.00})");
        match.Player!.Scripted = new SoldierCommand { Yaw = yaw };
        await Ticks(60);
        int shots = match.Shots;
        skill.ShotLock = 0.3f;
        match.Player!.Scripted = new SoldierCommand { Yaw = yaw, Fire = true };
        await Ticks(10);
        Check(match.Shots == shots, "atış kilidinde silah susar");
        await Ticks(20);
        Check(match.Shots > shots, "kilit bitince ateş eder");
        skill.Fill(embers: 1, rested: true);
        match.Player.Scripted = new SoldierCommand { Yaw = yaw, Reload = true };
        await Ticks(3);
        bool loading = me.Weapon.Reloading;
        await Tap(match, 1);
        Check(loading && !me.Weapon.Reloading && skill.Active(SkillSlot.Two), "yetenek doldurmayı keser");
        skill.Mute = 1f;
        Check(skill.Judge(SkillSlot.One) == Refusal.Locked, "susturulan yetenek başlatamaz");
        skill.Mute = 0f;
        string Key(string action) => string.Join("+", InputMap.ActionGetEvents(action).OfType<InputEventKey>().Select(k => k.PhysicalKeycode));
        string keys = string.Join(" ", new[] { "al", "sarjor", "yetenek1", "yetenek2", "yetenek3" }.Select(Key));
        Check(keys == "F V E R T", $"tuşlar: F alır, V doldurur, E R T yetenek ({keys})");
        Skills.Turn(false);
        keys = string.Join(" ", new[] { "al", "sarjor", "yetenek1", "yetenek2", "yetenek3" }.Select(Key)).Trim();
        Check(keys == "E R" && !skill.Usable && skill.Bits == SkillBits.None, $"anahtar kapanınca eski tuşlar, yetenek yok ({keys})");
        Skills.Turn(true);
    }

    /// <summary>ALPAGUT botları üç yeteneği de kullanıyor; kullanımlar hata çıkarmıyor.</summary>
    private async Task BotSkills()
    {
        SpeedUp(8);
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.TeamBattle, TeamSize = 4, Difficulty = Difficulty.Hard }, captureMouse: false);
        foreach (Soldier s in match.Soldiers) s.Look = CharacterKind.Alpagut;
        match.Player!.Scripted = default(SoldierCommand);
        await Ticks(5);
        foreach (Soldier s in match.Soldiers) match.Teleport(s, s.GlobalPosition, s.Cmd.Yaw);
        int Uses(SkillKind kind) => match.SkillUses[(int)kind];
        await Until(() => Uses(SkillKind.Onarim) > 2 && Uses(SkillKind.Kizisma) > 2 && Uses(SkillKind.Harlama) > 1, 400f);
        Check(Uses(SkillKind.Onarim) > 2 && Uses(SkillKind.Kizisma) > 2 && Uses(SkillKind.Harlama) > 1,
            $"botlar kullanıyor: ONARIM {Uses(SkillKind.Onarim)}, KIZIŞMA {Uses(SkillKind.Kizisma)}, HARLAMA {Uses(SkillKind.Harlama)}; düşürme {match.Soldiers.Sum(s => s.Kills)}");
        SpeedUp(1);
    }

    // ---------------------------------------------------------------- Resimler

    private async Task SkillPictures()
    {
        string folder = _args.GetValueOrDefault("klasor", "");
        GameSettings.Look = CharacterKind.Alpagut;
        Hud.ForgetCounters();
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.TeamBattle, TeamSize = 4 }, captureMouse: false);
        Silence(match);
        Soldier me = match.LocalSoldier!, foe = match.Soldiers.First(s => s.Team != me.Team);
        SkillState skill = me.Skill;
        await Until(() => !match.Frozen, 10f);
        Hud hud = FindHud();
        float yaw = match.Map.SpawnYaw(me.Team);
        Vector3 ahead = new(-Mathf.Sin(yaw), 0f, -Mathf.Cos(yaw)), side = new(ahead.Z, 0f, -ahead.X);
        match.Player!.Scripted = new SoldierCommand { Yaw = yaw };
        await Wear(match, foe, CharacterKind.Alpagut, me.GlobalPosition + ahead * 4.2f + side * 0.9f, yaw + Mathf.Pi - 0.35f);
        foe.Cmd = new SoldierCommand { Yaw = yaw + Mathf.Pi - 0.35f };
        SkillBar bar = Part<SkillBar>(hud);
        float middle = bar.GetViewportRect().Size.X * 0.5f;
        async Task Look(string name)
        {
            Inside(hud, name);
            Apart(hud, name);
            await Shoot(folder, name);
        }
        await Seconds(1f);
        Check(bar.IsVisibleInTree() && bar.AreaOf(0).Position.IsEqualApprox(new Vector2(middle - 383f, 820f)) && bar.AreaOf(2).End.X < middle - 175f, $"üç hücre can panosunun solunda ({bar.AreaOf(0).Position}, {bar.AreaOf(2).End})");
        Check(hud.FindChildren("*", "Label", true, false).Cast<Label>().Any(l => l.IsVisibleInTree() && l.Text == Words.Of(SkillTable.FirstLife)), "ilk hayatta yetenek ipucu");
        await Look("1-hazir");
        skill.Fill(charge: 62f, embers: 2, rested: true);
        await Tap(match, 1);
        await Seconds(0.6f);
        await Look("2-kizisma");
        match.ApplyDamage(foe, me, 55f, false);
        await Until(() => skill.Rest(SkillSlot.One) <= 0f && !skill.Active(SkillSlot.Two), 9f);
        await Tap(match, 0);
        await Seconds(1f);
        Check(skill.Active(SkillSlot.One), "ONARIM sürüyor");
        await Look("3-onarim");
        foe.Skill.Fill(charge: 100f, embers: 3, rested: true);
        skill.Fill(charge: 100f, embers: 3, rested: true);
        foe.Cmd = Press(2, foe.Cmd.Yaw);
        await Ticks(2);
        foe.Cmd = new SoldierCommand { Yaw = foe.Cmd.Yaw };
        await Seconds(0.3f);
        Check(hud.FindChildren("*", "Label", true, false).Cast<Label>().Any(l => l.IsVisibleInTree() && l.Text == Words.Of(foe.Skill.Kit[SkillSlot.Power]!.Counter)), "yakındaki düşmanın T'sine karşılık yazdı");
        Check(match.Effects.Skill!.Burning >= 1, "T hazırlığı görünüyor");
        await Seconds(1.2f);
        await Look("4-dusman-harlama");
        await Tap(match, 2);
        await Seconds(1.3f);
        Check(skill.Active(SkillSlot.Power) && skill.Shield > 0f, "HARLAMA ve kalkan açık");
        await Look("5-harlama");
        skill.Seen = 3f;
        await Seconds(0.3f);
        await Look("6-goruldun");
        skill.Slow = 3f;
        await Seconds(0.2f);
        await Look("7-yavasladin");
        skill.Mute = 3f;
        await Seconds(0.2f);
        await Look("8-sustu");
        match.ApplyDamage(me, me, 999f, false);
        await Seconds(0.5f);
        await Look("9-olu");
    }

    // ---------------------------------------------------------------- Ağda

    private static string Now(SkillState s) => $"{(int)s.Bits}:{s.Embers}:{Mathf.FloorToInt(s.Charge)}";

    private async Task SkillRoom()
    {
        GameSettings.PlayerName = Hosting ? "Kurucu" : "Konuk";
        GameSettings.Look = CharacterKind.Alpagut;
        if (Hosting) await SkillHost();
        else await SkillGuest();
    }

    private async Task SkillHost()
    {
        Check(await Net.HostAsync(false, new MatchSettings { TeamSize = 4, Mode = GameMode.TeamBattle }) is null, "oda kuruldu");
        _main.ShowRoom();
        Net.Begin();
        Match match = _main.Match!;
        Silence(match);
        Soldier me = match.LocalSoldier!;
        match.Player!.Scripted = default(SoldierCommand);
        await Until(() => !match.Frozen, 8f);
        GD.Print($"VERI oda {Net.RoomCode}");

        async Task<Soldier> Enter()
        {
            _heard.Remove("hazir");
            await Hear("hazir", 40f);
            Soldier guest = match.Soldiers.Single(s => s.DisplayName == "Konuk");
            guest.Look = CharacterKind.Alpagut;
            match.Teleport(guest, guest.GlobalPosition, 0f);
            await Seconds(0.6f);
            return guest;
        }
        async Task<string> Ask(string word, string value = "")
        {
            _heard.Remove(word + "-yanit");
            Tell(word, value);
            return await Hear(word + "-yanit");
        }

        // Konuk maç sürerken girer; oda sahibinin HARLAMA'sı açıktır.
        await Hear("kapida", 40f);
        me.Skill.Fill(charge: 100f, embers: 3, rested: true);
        await Tap(match, 2);
        await Until(() => me.Skill.Active(SkillSlot.Power), 3f);
        Tell("gir");
        Soldier guest = await Enter();
        guest.EndProtection();
        Check(me.Skill.Active(SkillSlot.Power), $"konuk girince HARLAMA sürüyor ({me.Skill.Left(SkillSlot.Power):0.0} sn)");
        Check(await Ask("oda-sahibi") == $"{(int)(SkillBits.Power | SkillBits.Shield)} 1", "geç giren konuk süren HARLAMA'yı ve kalkanı görüyor, gösterisi bir kez geldi");
        guest.Skill.Fill(charge: 44f, embers: 2);
        await Seconds(0.5f);
        Check(await Ask("yuk") == "44:2", "konuk kendi yükünü ve korunu görüyor");

        // Kızışma: konukta hemen, oda sahibinde yolda geçen süre kadar sonra
        guest.Skill.Fill(charge: 0f, embers: 3, rested: true);
        await Seconds(0.4f);
        int uses = match.SkillUses[(int)SkillKind.Kizisma];
        string hot = await Ask("r");
        await Seconds(0.3f);
        Check(hot == "hemen" && match.SkillUses[(int)SkillKind.Kizisma] == uses + 1 && guest.Skill is { Embers: 2 } && guest.Skill.Active(SkillSlot.Two), $"konuk R: kendi ekranında {hot}, oda sahibinde kabul");
        Near(Match.Factor(guest, me, true), 1.15f, 0.001f, "konuğun hasarını oda sahibi artırıyor");
        Check(match.Refused[(int)Refusal.Resting] == 0, "geçerli istek ret almadı");

        // Çift istek ve önceki hayattan istek
        guest.Skill.Fill(embers: 3, rested: true);
        await Until(() => !guest.Skill.Active(SkillSlot.Two), 6f);
        guest.Skill.Fill(embers: 3, rested: true);
        match.ApplyDamage(me, guest, 50f, false);
        await Seconds(0.4f);
        int stale = match.Refused[(int)Refusal.Stale], bad = match.Refused[(int)Refusal.Malformed];
        uses = match.SkillUses[(int)SkillKind.Onarim];
        float hurt = guest.Health;
        await Ask("cift");
        await Seconds(0.4f);
        Check(match.SkillUses[(int)SkillKind.Onarim] == uses + 1 && guest.Skill.Embers == 2, "aynı isteğin yinelenmesi bir kor yakar");
        await Until(() => !guest.Skill.Active(SkillSlot.One), 5f);
        Near(guest.Health, hurt + 35f, 0.6f, "ONARIM oda sahibinde 35 can verdi");
        await Seconds(0.4f);
        string seen = await Ask("can");
        Check(seen == $"{Mathf.CeilToInt(guest.Health)}", $"iki ekranda can aynı ({seen})");
        await Ask("eski");
        await Ask("bozuk");
        await Seconds(0.4f);
        Check(match.Refused[(int)Refusal.Stale] == stale + 1 && match.Refused[(int)Refusal.Malformed] == bad + 1, "eski hayattan ve bozuk istek ret");

        // Ret: konuk hazır sanıyor, oda sahibinde yük yok
        guest.Skill.Fill(charge: 0f, embers: 3);
        int empty = match.Refused[(int)Refusal.Empty];
        string answer = await Ask("ret");
        Check(match.Refused[(int)Refusal.Empty] == empty + 1 && answer == "Empty geri", $"dolu olmayan T geri çevrildi, konukta da geri alındı ({answer})");

        // T, kalkan ve ölüm
        guest.Skill.Fill(charge: 100f, embers: 1, rested: true);
        await Seconds(0.5f);
        await Ask("t");
        await Until(() => guest.Skill.Active(SkillSlot.Power), 3f);
        await Seconds(0.4f);
        Check(guest.Skill.Shield == 20f && await Ask("durum") == "True:20:0", "HARLAMA konukta ve oda sahibinde açık, 20 kalkan, yük 0");
        match.ApplyDamage(me, guest, 15f, false);
        await Seconds(0.5f);
        Check(await Ask("emilen") == "0:15" && await Ask("durum") == "True:5:0", "kalkanın emdiği konuğa bildirildi, etki sürüyor");
        match.ApplyDamage(me, guest, 999f, false);
        await Seconds(0.6f);
        Check(await Ask("durum") == "False:0:0" && guest.Skill.Bits == SkillBits.None, "ölünce iki ekranda da bitti");

        await Until(() => guest.Alive, 10f);
        // Kalabalık paket: bütün askerler canlı, hepsi ateş ediyor
        await Seconds(1f);
        GD.Print($"  en büyük paket {Net.LargestPacket} bayt, geri çevirmeler: {Reasons(match.Refused)}, hız aşımı {match.FastSteps}");
        Check(Net.LargestPacket < 1150, $"paket 1150 baytın altında ({Net.LargestPacket})");
        var full = new Snapshot();
        for (int i = 0; i < 16; i++) full.Soldiers.Add(new Snapshot.Entry((byte)i, true, 100, me.Capture(), 255));
        int common = full.Write().Length + SkillState.PrivateSize;
        for (int i = 0; i < 16; i++) full.Shots.Add(new Snapshot.Shot((byte)i, me.EyePosition, Vector3.One, Vector3.Up, true, WeaponKind.Rifle));
        GD.Print($"  hesapla: 16 canlı asker {common} bayt, hepsi aynı anda ateş ederse {full.Write().Length + SkillState.PrivateSize} bayt");
        Check(full.Write().Length + SkillState.PrivateSize < 1150, "en kalabalık paket de sınırın altında");
        Check(match.FastSteps == 0, "hız sayacı dürüst konuğu saymadı");
        Tell("bitti");
        await Until(() => Net.Members.Count == 1, 10f);
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.5f);
    }

    private async Task SkillGuest()
    {
        Dictionary<Soldier, int> shows = [];
        // Oda sahibi, konuk bağlanmadan önce HARLAMA'yı açsın: kapıda haberleşmek için önce bağlanılır, maça sonra girilir.
        Check(await Net.JoinAsync(_args["adres"]) is null, "odaya bağlanıldı");
        Tell("kapida");
        await Hear("gir", 20f);
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Until(() => _main.Match is null, 5f);
        _heard.Clear();
        Check(await Net.JoinAsync(_args["adres"]) is null, "yeniden bağlanıldı");
        await Until(() => _main.Match is not null, 20f);
        _main.Match!.SkillStarted += e => shows[e.Soldier] = shows.GetValueOrDefault(e.Soldier) + 1;
        await Until(() => _main.Match?.LocalSoldier is { Alive: true }, 20f);
        Match match = _main.Match!;
        Soldier me = match.LocalSoldier!, host = match.Soldiers.Single(s => s.DisplayName == "Kurucu");
        match.Player!.Scripted = default(SoldierCommand);
        Refusal? denied = null;
        DamageInfo last = default;
        match.SkillDenied += (_, reason) => denied = reason;
        match.Damaged += d => { if (d.Victim == me) last = d; };
        Tell("hazir");

        async Task On(string word, Func<Task<string>> answer)
        {
            await Hear(word, 40f);
            _heard.Remove(word);
            Tell(word + "-yanit", await answer());
        }
        Task Say(string word, Func<string> answer) => On(word, () => Task.FromResult(answer()));

        await Say("oda-sahibi", () => $"{(int)host.Skill.Shown} {shows.GetValueOrDefault(host)}");
        await Say("yuk", () => $"{Mathf.FloorToInt(me.Skill.Charge)}:{me.Skill.Embers}");
        await On("r", async () =>
        {
            match.Player.Scripted = Press(1);
            await Ticks(2);
            string at = me.Skill.Active(SkillSlot.Two) ? "hemen" : "geç";
            match.Player.Scripted = default(SoldierCommand);
            await Seconds(1f);
            Check(me.Skill.Active(SkillSlot.Two) && denied is null && me.Skill.Speed > 1.07f && me.Skill.Embers == 2, "KIZIŞMA konukta kesintisiz sürüyor");
            return at;
        });
        await On("cift", async () =>
        {
            await Tap(match, 0);
            Check(me.Skill.Active(SkillSlot.One), "ONARIM konukta hemen başladı");
            int sent = (int)typeof(SkillState).GetField("_sent", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(me.Skill)!;
            for (int i = 0; i < 3; i++) Net.AskSkill(sent, me.Life, SkillSlot.One, Vector2.Zero);
            return "";
        });
        await Say("can", () => $"{Mathf.CeilToInt(me.Health)}");
        await Say("eski", () =>
        {
            Net.AskSkill(me.Skill.NextRequest(), (byte)(me.Life - 1), SkillSlot.One, Vector2.Zero);
            return "";
        });
        await Say("bozuk", () =>
        {
            Net.AskSkill(me.Skill.NextRequest(), me.Life, (SkillSlot)9, new Vector2(float.NaN, 0f));
            return "";
        });
        await Seconds(2.2f); // Yanıtsız kalan istek iki saniyede unutulur.
        await On("ret", async () =>
        {
            await Seconds(0.6f);
            denied = null;
            bool began = false;
            for (int i = 0; i < 20 && !began; i++) // Araya giren paket yükü yine sıfırlayabilir.
            {
                me.Skill.Fill(charge: 100f);
                match.Player.Scripted = Press(2);
                await Ticks(2);
                began = me.Skill.Windup > 0f;
                match.Player.Scripted = default(SoldierCommand);
                if (!began) await Ticks(2);
            }
            denied = null;
            match.Player.Scripted = default(SoldierCommand);
            await Until(() => denied is not null, 2f);
            await Seconds(0.3f);
            return $"{denied} {(began && me.Skill.Windup <= 0f && me.Skill.Charge < 10f && !me.Skill.Active(SkillSlot.Power) ? "geri" : "kaldı")}";
        });
        await On("t", async () =>
        {
            await Tap(match, 2);
            Check(me.Skill.Windup > 0f, "T konukta hemen hazırlanıyor");
            return "";
        });
        string State() => $"{me.Skill.Active(SkillSlot.Power)}:{me.Skill.Shield:0}:{Mathf.FloorToInt(me.Skill.Charge)}";
        await Say("durum", State);
        await Say("emilen", () => $"{last.Amount:0}:{last.Soaked:0}");
        await Say("durum", State);
        await Say("durum", State);
        await Hear("bitti", 40f);
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.5f);
    }
}
