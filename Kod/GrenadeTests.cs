using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Bombaların testleri.
///   -- --test=bomba                            dört türün etkisi, uçuş, el, botlar, oda sahibi denetimi ve 5 dakikalık bot maçı (--bolum=mac: yalnız maç, --tohum=7; --bolum=eller: yalnız pimi çeken eller)
///   -- --test=bombaoda --rol=…                 iki kopyayla ağ (Test/ag_testi.py bombaoda)
/// </summary>
public partial class Tests
{
    private const float BombEast = -Mathf.Pi / 2f;

    private async Task Bombs()
    {
        if (_args.GetValueOrDefault("bolum") == "mac")
        {
            await LongFight();
            return;
        }
        SpeedUp(8);
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 2 }, captureMouse: false);
        Silence(match);
        await Until(() => !match.Frozen, 5f);
        if (_args.GetValueOrDefault("bolum") == "eller")
        {
            await HandsApart(match);
            return;
        }
        Grenades bombs = match.Grenades;
        Soldier me = match.LocalSoldier!, friend = match.Soldiers[1], foe = match.Soldiers[2], other = match.Soldiers[3];
        Vector3 away = match.Map.SpawnsOf(Team.Red)[0];
        var bursts = new List<(GrenadeKind Kind, Vector3 At)>();
        bombs.Burst += (kind, _, at) => bursts.Add((kind, at));

        // Herkesi yerine koyar, koruma bitene kadar bekler. Yeri verilmeyen uzağa gider.
        async Task Set(params (Soldier Who, Vector3 At, float Yaw)[] places)
        {
            match.Player!.Scripted = new SoldierCommand { Yaw = BombEast };
            int far = 0;
            foreach (Soldier s in match.Soldiers)
            {
                int i = Array.FindIndex(places, p => p.Who == s);
                (Vector3 at, float yaw) = i >= 0 ? (places[i].At, places[i].Yaw) : (match.Map.SpawnsOf(Team.Red)[far++], 0f);
                match.Teleport(s, at, yaw);
                if (s == me) match.Player.Scripted = new SoldierCommand { Yaw = yaw };
            }
            await Ticks(100);
        }
        async Task<int> Burst(GrenadeKind kind, Soldier owner, Vector3 at)
        {
            int before = bursts.Count, ticks = 0;
            bombs.Launch(owner, kind, at + Vector3.Up * 0.1f, Vector3.Zero);
            for (; ticks < 300 && bursts.Count == before; ticks++) await Ticks(1);
            return ticks;
        }

        Laws();
        await Flights(match);
        await HandsApart(match);
        await InHands(match, bursts);

        // El bombası
        Vector3 spot = Open + new Vector3(8f, 0f, 0f);
        await Set((me, Open, BombEast), (friend, spot + new Vector3(0f, 0f, 2f), 0f), (foe, spot + new Vector3(3f, 0f, 0f), 0f), (other, spot + new Vector3(8f, 0f, 0f), 0f));
        int fuse = await Burst(GrenadeKind.Frag, me, spot);
        await Ticks(2);
        Near(fuse / 60f, 2.5f, 0.05f, "el bombası 2,5 sn'de patlar");
        Near(100f - foe.Health, GrenadeRules.Blast(3f - Soldier.Radius), 6f, "3 m'deki rakibin hasarı");
        Check(friend.Health >= 100f, "takım arkadaşına işlemez");
        Check(other.Health >= 100f && me.Health >= 100f, "7 m'den ötesine ulaşmaz");
        await Set((me, Open, BombEast), (foe, spot + new Vector3(0.7f, 0f, 0f), 0f));
        int kills = me.Kills, score = match.ScoreOf(Team.Blue);
        DamageCause cause = DamageCause.Weapon;
        void Caused(DamageInfo d) { if (d.Fatal) cause = d.Cause; }
        match.Damaged += Caused;
        await Burst(GrenadeKind.Frag, me, spot);
        await Ticks(2);
        Check(!foe.Alive && me.Kills == kills + 1 && match.ScoreOf(Team.Blue) == score + 1 && cause == DamageCause.Blast, "dibindekini öldürür, skor atana yazılır");
        await Set((me, Open, BombEast));
        (kills, score, int deaths) = (me.Kills, match.ScoreOf(Team.Blue), me.Deaths);
        await Burst(GrenadeKind.Frag, me, Open + new Vector3(0.5f, 0f, 0f));
        await Ticks(2);
        Check(!me.Alive && me.Deaths == deaths + 1 && me.Kills == kills && match.ScoreOf(Team.Blue) == score, "atanı da öldürür, puan vermez");
        match.Damaged -= Caused;

        // Duvar: iki yanı da yürünebilen, aralarında görüş olmayan yakın iki yer
        (Vector3 here, Vector3 behind) = Divided(match);
        Check(here != behind, $"duvarın iki yanı bulundu ({here.X:0.0}, {here.Z:0.0}) – ({behind.X:0.0}, {behind.Z:0.0}), {here.DistanceTo(behind):0.0} m");
        await Set((me, Open, BombEast), (foe, behind, YawAt(behind, here)));
        await Burst(GrenadeKind.Frag, me, here);
        await Ticks(2);
        Check(foe.Health >= 100f, $"el bombası duvarın arkasına işlemez ({here.DistanceTo(behind):0.0} m)");
        await Burst(GrenadeKind.Flash, me, here);
        Check(!bombs.Blinded(foe), "flaş duvarın arkasını kör etmez");
        await Burst(GrenadeKind.Fire, me, here);
        await Ticks(90);
        Check(foe.Health >= 100f && !bombs.Burning(behind), "ateş duvarın arkasına geçmez");
        await Until(() => bombs.Fires == 0, 8f);

        // Flaş
        Vector3 pop = Open + new Vector3(6f, 0f, 0f);
        await Set((me, Open, BombEast), (friend, Open + new Vector3(2f, 0f, 1.5f), BombEast), (foe, Open + new Vector3(12f, 0f, 0f), -BombEast), (other, Open + new Vector3(12f, 0f, 1.6f), BombEast));
        fuse = await Burst(GrenadeKind.Flash, me, pop);
        Near(fuse / 60f, 1.6f, 0.05f, "flaş 1,6 sn'de açılır");
        float mine = bombs.BlindOf(me).Total, back = bombs.BlindOf(other).Total;
        Check(mine > 2.8f && bombs.BlindOf(friend).Total > 2.8f && bombs.BlindOf(foe).Total > 2.8f, $"bakan herkesi kör eder: atan {mine:0.0}, arkadaş {bombs.BlindOf(friend).Total:0.0}, rakip {bombs.BlindOf(foe).Total:0.0} sn");
        Check(back is >= GrenadeRules.BlindShortest and < 1.4f, $"arkası dönük olan az etkilenir ({back:0.0} sn)");
        Check(Veil.White(mine, mine) >= 1f && Veil.White(mine * 0.2f, mine) is > 0.05f and < 0.6f, "beyaz ekran yavaşça açılır");
        await Ticks(Mathf.CeilToInt(match.Soldiers.Max(s => bombs.BlindOf(s).Total) * 60f) + 2);
        Check(match.Soldiers.All(s => !bombs.Blinded(s)), "körlük süresinde biter");

        // Kör bot
        await Set((me, Open, BombEast), (foe, Open + new Vector3(12f, 0f, 0f), -BombEast));
        BotController bot = foe.GetChildren().OfType<BotController>().Single();
        bot.SetPhysicsProcess(true);
        await Until(() => bot.Target == me, 3f);
        Check(bot.Target == me, "bot önündeki rakibi görüyor");
        int shots = 0;
        void Heard(ShotInfo s) { if (s.Shooter == foe && bombs.Blinded(foe)) shots++; }
        match.ShotFired += Heard;
        bombs.Launch(me, GrenadeKind.Flash, foe.EyePosition - Vector3.Right * 3f, Vector3.Up * 8f);
        await Until(() => bombs.Blinded(foe), 3f);
        await Ticks(2);
        Check(bombs.Blinded(foe) && bot.Target is null, "kör olan bot hedefini yitirir");
        await Until(() => !bombs.Blinded(foe), 5f);
        Check(shots == 0, "kör bot ateş etmez");
        match.ShotFired -= Heard;
        bot.SetPhysicsProcess(false);

        // Yanıcı
        await Set((me, Open, BombEast), (friend, spot + new Vector3(1f, 0f, 0.8f), 0f), (foe, spot + new Vector3(1.5f, 0f, 0f), 0f), (other, spot + new Vector3(5f, 0f, 0f), 0f));
        fuse = await Burst(GrenadeKind.Fire, me, spot);
        Check(fuse < 30, $"yere değince kırılır ({fuse / 60f:0.00} sn)");
        await Ticks(30);
        float health = foe.Health;
        await Ticks(60);
        Near(health - foe.Health, GrenadeRules.FireDamage, 7.1f, "ateş saniyede 28 can yakar");
        Check(friend.Health >= 100f && other.Health >= 100f, "takım arkadaşını ve dışarıdakini yakmaz");
        match.Teleport(me, spot + new Vector3(-1f, 0f, 0f), BombEast);
        await Until(() => bombs.Fires == 0, 8f);
        Check(me.Health < 80f, $"atanı da yakar ({me.Health:0})");
        float burnt = 0f;
        await Burst(GrenadeKind.Fire, me, spot);
        while (bombs.Fires > 0 && burnt < 10f) { await Ticks(1); burnt += 1f / 60f; }
        Near(burnt, GrenadeRules.FireTime, 0.1f, "ateş 6 sn yanar");
        int start = bursts.Count;
        bombs.Launch(me, GrenadeKind.Fire, Open + Vector3.Up * 1.5f, new Vector3(2f, 15.8f, 0f));
        await Until(() => bursts.Count > start, 4f);
        Check(bursts.Count > start && bursts[^1].At.Y < 1f, "havada kırılan yanıcı altındaki yeri yakar");
        await Until(() => bombs.Fires == 0, 8f);

        // Bot ateşten çıkar
        await Set((foe, spot, 0f));
        bot.SetPhysicsProcess(true);
        await Burst(GrenadeKind.Fire, me, spot);
        await Ticks(100);
        Check(foe.Alive && !bombs.Burning(foe.GlobalPosition), $"içinde kalan bot ateşten çıkar ({foe.GlobalPosition.DistanceTo(spot):0.0} m, can {foe.Health:0})");
        bot.SetPhysicsProcess(false);
        await Until(() => bombs.Fires == 0, 8f);

        // Sis
        await Set((me, Open, BombEast), (foe, Open + new Vector3(14f, 0f, 0f), -BombEast));
        Check(bot.Sees(me), "sis yokken bot görüyor");
        fuse = await Burst(GrenadeKind.Smoke, me, Open + new Vector3(7f, 0f, 0f));
        Near(fuse / 60f, 1.5f, 0.05f, "sis 1,5 sn'de açılır");
        float hidden = 0f;
        await Ticks(40);
        Check(!bot.Sees(me), "sis arkasındakini bot göremez");
        Check(bombs.Fog(Open + new Vector3(7f, 1.6f, 0f)) > 0.8f && bombs.Fog(me.EyePosition) <= 0f, "sisin içi ve dışı ayrılır");
        while (bombs.Smokes > 0 && hidden < 16f) { await Ticks(1); hidden += 1f / 60f; }
        Near(hidden + 40f / 60f, GrenadeRules.SmokeTime, 0.1f, "sis 12 sn durur");
        Check(bot.Sees(me), "sis dağılınca bot yine görür");

        // Üst sınır: aynı anda en çok 16 bomba, 8 ateş, 8 sis
        int most = 0;
        for (int i = 0; i < 40; i++) bombs.Launch(me, (GrenadeKind)(i % 4), spot + new Vector3(i % 8 * 0.4f, 1f, 0f), new Vector3(0f, 2f, 0f));
        most = bombs.Flying;
        for (int round = 0; round < 6; round++)
        {
            for (int i = 0; i < 16; i++) bombs.Launch(me, i % 2 == 0 ? GrenadeKind.Fire : GrenadeKind.Smoke, spot + new Vector3(i % 8 * 0.4f, 1f, 0f), Vector3.Zero);
            await Ticks(95);
        }
        Check(most == GrenadeRules.Most && bombs.Fires <= 8 && bombs.Smokes <= 8, $"sınırlar aşılmaz (havada {most}, ateş {bombs.Fires}, sis {bombs.Smokes})");

        // Maç, bombalar havadayken biterse
        for (int i = 0; i < 4; i++) bombs.Launch(me, (GrenadeKind)i, spot + Vector3.Up, Vector3.Up * 3f);
        while (!match.Over)
        {
            match.ApplyDamage(me, foe, 999f, false);
            if (!foe.Alive) match.Teleport(foe, away, 0f);
            await Ticks(100);
            if (bombs.Flying == 0) for (int i = 0; i < 4; i++) bombs.Launch(me, (GrenadeKind)i, spot + Vector3.Up, Vector3.Up * 3f);
        }
        start = bursts.Count;
        await Ticks(200);
        Check(bursts.Count == start, "maç bitince bombalar donar");

        await Judged();
        await LongFight();
    }

    /// <summary>Sayıların kendisi: hasar, körlük ve görüş hesapları.</summary>
    private void Laws()
    {
        Near(GrenadeRules.Blast(0f), 110f, 0.01f, "patlamanın ortasında hasar");
        Check(GrenadeRules.Blast(7f) <= 0f && GrenadeRules.Blast(3.5f) is > 54f and < 56f, "hasar 7 m'de sıfıra iner");
        Near(GrenadeRules.Blind(2f, 1f), 3.5f, 0.01f, "dibinde flaşa bakan en uzun süre kör olur");
        Check(GrenadeRules.Blind(15f, 1f) > GrenadeRules.Blind(25f, 1f) && GrenadeRules.Blind(10f, 1f) > GrenadeRules.Blind(10f, -1f) && GrenadeRules.Blind(40f, 1f) <= 0f, "körlük uzaklık ve bakışla azalır");
        Near(GrenadeRules.Inside(Vector3.Zero, 2f, new Vector3(-5f, 0f, 0f), new Vector3(5f, 0f, 0f)), 4f, 0.001f, "küreyi boydan geçen çizgi");
        Check(GrenadeRules.Inside(Vector3.Zero, 2f, new Vector3(-5f, 3f, 0f), new Vector3(5f, 3f, 0f)) <= 0f && GrenadeRules.Inside(Vector3.Zero, 2f, new Vector3(3f, 0f, 0f), new Vector3(9f, 0f, 0f)) <= 0f, "yanından geçen ve uzağında kalan çizgi");
    }

    /// <summary>Haritanın her yerinden rastgele atışlar: duvardan geçmez, dışarı çıkmaz, aynı başlangıç aynı yolu verir.</summary>
    private async Task Flights(Match match)
    {
        Grenades bombs = match.Grenades;
        var rng = new RandomNumberGenerator { Seed = 77 };
        await Ticks(1);
        int through = 0, outside = 0, unlike = 0, moving = 0, hovering = 0, count = 0;
        ulong began = Time.GetTicksUsec(), longest = 0;
        foreach (Vector3 spot in _main.Map.HotSpots)
        for (int i = 0; i < 12; i++)
        {
            Basis look = Basis.FromEuler(new Vector3(rng.RandfRange(-0.6f, 1.2f), rng.Randf() * Mathf.Tau, 0f));
            Vector3 from = spot + Vector3.Up * 1.6f, velocity = -look.Z * GrenadeRules.Speed;
            GrenadeFlight flight = new(from, velocity), twin = new(from, velocity);
            count++;
            for (int step = 0; step < 420 && !flight.Resting; step++)
            {
                Vector3 before = flight.Position;
                ulong tick = Time.GetTicksUsec();
                flight.Step(bombs, 1f / 60f);
                longest = Math.Max(longest, Time.GetTicksUsec() - tick);
                twin.Step(bombs, 1f / 60f);
                if (bombs.Trace(before, flight.Position, out _, out Vector3 normal) && (flight.Position - before).Dot(normal) < -0.02f && bombs.Trace(flight.Position, before, out _, out _)) through++;
                if (Mathf.Abs(flight.Position.X) > _main.Map.HalfX || Mathf.Abs(flight.Position.Z) > _main.Map.HalfZ || flight.Position.Y < GrenadeFlight.Deepest
                    || flight.Position.Y < -0.1f && !bombs.Trace(flight.Position, flight.Position + Vector3.Down, out _, out _)) outside++;
            }
            if (flight.Position != twin.Position || flight.Velocity != twin.Velocity) unlike++;
            if (!flight.Resting) moving++;
            else if (!bombs.Trace(flight.Position, flight.Position + Vector3.Down * 0.3f, out _, out _)) hovering++;
        }
        GD.Print($"  {count} atış, bomba başına {(Time.GetTicksUsec() - began) / 1000.0 / count / 2:0.00} ms; en uzun adım {longest} µs; 7 sn'de durmayan {moving}");
        Check(through == 0, $"duvardan geçen yok ({through})");
        Check(outside == 0, "haritadan çıkan yok");
        Check(unlike == 0, "aynı başlangıç her seferinde aynı yolu izler");
        Check(hovering == 0, $"havada asılı kalan yok ({hovering})");
        Check(moving < count / 20, "bombalar kendiliğinden durur");
    }

    /// <summary>Pim çekilirken sol el ne sağ elin ne de bombanın içinden geçer: çizilen eldivenler kare kare ölçülür.</summary>
    private async Task HandsApart(Match match)
    {
        Soldier me = match.LocalSoldier!;
        match.Player!.Scripted = new SoldierCommand { Yaw = BombEast, Slot = HeldSlot.Bomb };
        await Until(() => me.Held == HeldSlot.Bomb && me.Belt.Now == GrenadeBelt.Step.Hold, 2f);
        GrenadeHand hand = match.Player.View.FindChildren("*", "Node3D", true, false).OfType<GrenadeHand>().First();
        Skeleton3D bones = hand.FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>().First();
        foreach (GrenadeKind kind in Enum.GetValues<GrenadeKind>())
        {
            me.Belt.Take(quick: false);
            me.Belt.Select(kind);
            hand.Pose(0f, out _);
            me.Belt.Take(quick: true);
            MeshInstance3D bomb = hand.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().First(m => m.Mesh == GrenadeModels.InHand(kind));
            (float deepest, int worst, string where) = (0f, 0, "");
            const int frames = 28;
            for (int frame = 0; frame < frames; frame++)
            {
                hand.Pose(1f + frame / 60f, out _);
                if (frame % 2 == 0)
                {
                    List<(Vector3 At, string Bone)> skin = Skinned(bones, bones.GlobalTransform);
                    bool Right(int i) => skin[i].Bone is var bone && bone.EndsWith("_R") && !bone.Contains("arm");
                    Vector3[] solid = [.. Enumerable.Range(0, skin.Count).Where(i => Right(i / 3 * 3) && Right(i / 3 * 3 + 1) && Right(i / 3 * 3 + 2)).Select(i => skin[i].At), .. bomb.Mesh.GetFaces().Select(p => bomb.GlobalTransform * p)];
                    Aabb box = solid.Aggregate(new Aabb(solid[0], Vector3.Zero), (b, p) => b.Expand(p));
                    foreach ((Vector3 at, string bone) in skin.Where(s => s.Bone.Contains("_L") && box.HasPoint(s.At)).DistinctBy(s => (Vector3I)(s.At / 0.003f).Round()))
                        if (Inside(at, solid) && Away(at, solid) is var deep && deep > deepest) (deepest, worst, where) = (deep, frame, bone);
                }
                me.Belt.Tick(1f / 60f, true);
            }
            Check(deepest < 0.004f, $"{kind}: pim çekilirken iki el iç içe geçmez (en derin {deepest * 1000f:0.0} mm{(where == "" ? "" : $", {worst}. kare, {where}")})");
        }
        me.Belt.PutAway();
        match.Player.Scripted = new SoldierCommand { Yaw = BombEast };
        await Ticks(60);
    }

    /// <summary>Tuşlar: 4 ele alır ve türü değiştirir, sol tık ve G atar, sonra önceki silaha dönülür.</summary>
    private async Task InHands(Match match, List<(GrenadeKind Kind, Vector3 At)> bursts)
    {
        Soldier me = match.LocalSoldier!;
        PlayerController player = match.Player!;
        Grenades bombs = match.Grenades;
        var idle = new SoldierCommand { Yaw = BombEast };
        async Task Do(SoldierCommand cmd, int ticks)
        {
            player.Scripted = cmd;
            await Ticks(ticks);
        }
        match.Teleport(me, Open, BombEast);
        await Do(idle, 30);
        Check(Enumerable.Range(0, 4).All(i => me.Belt.Of((GrenadeKind)i) == 1), "her türden bir bombayla doğulur");

        // G: bas, hazırla; bırak, at
        await Do(idle with { Throw = true }, 40);
        Check(me.Held == HeldSlot.Bomb && bombs.Flying == 0 && me.Belt.Now == GrenadeBelt.Step.Ready, "G basılıyken bomba elde bekler");
        int magazine = me.Weapon.Magazine;
        await Do(idle with { Fire = true }, 3);
        Check(bombs.Flying == 1 && me.Belt.Of(GrenadeKind.Frag) == 0, "G bırakılınca atılır, sayısı düşer");
        await Do(idle with { Fire = true }, 28);
        Check(me.Weapon.Magazine == magazine, "atarken ateş edilemez");
        await Do(idle with { Fire = true }, 14);
        Check(me.Held == HeldSlot.Main && me.Weapon.Magazine < magazine, "0,6 sn sonra önceki silah ateş eder");
        await Until(() => bursts.Count > 0, 4f);
        Check(bursts is [(GrenadeKind.Frag, var where), ..] && where.X - Open.X is > 12f and < 34f, $"düz atış {(bursts.Count > 0 ? bursts[0].At.X - Open.X : 0f):0.0} m öteye gider");

        // 4: ele al; yeniden 4: sıradaki kalan tür; sol tık: at
        await Do(idle, 5);
        await Do(idle with { Slot = HeldSlot.Bomb }, 25);
        Check(me.Held == HeldSlot.Bomb && me.Belt.Selected == GrenadeKind.Flash, "4 bombayı ele alır, biten tür atlanır");
        await Do(idle with { Slot = HeldSlot.Bomb, NextBomb = true }, 1);
        Check(me.Belt.Selected == GrenadeKind.Fire, "yeniden 4 sıradaki türe geçer");
        await Do(idle with { Slot = HeldSlot.Bomb, NextBomb = true }, 2);
        Check(me.Belt.Selected == GrenadeKind.Flash, "sıra başa döner, biten atlanır");
        await Do(idle, 2);
        Check(me.Held == HeldSlot.Main && me.Belt.Of(GrenadeKind.Flash) == 1, "1 bombayı atmadan silaha döner");
        await Do(idle with { Slot = HeldSlot.Bomb }, 25);
        await Do(idle with { Slot = HeldSlot.Bomb, Fire = true }, 30);
        Check(bombs.Flying == 0 && me.Belt.Now == GrenadeBelt.Step.Ready, "sol tık basılıyken bekler");
        await Do(idle with { Slot = HeldSlot.Bomb }, 2);
        Check(bombs.Flying == 1 && me.Belt.Of(GrenadeKind.Flash) == 0, "sol tık bırakılınca atılır");
        await Do(idle, 30);
        Check(me.Held == HeldSlot.Main, "attıktan sonra önceki yuvaya dönülür");

        // Kalanları da at; bitince tuşlar bir şey yapmaz
        for (int i = 0; i < 2; i++)
        {
            await Do(idle with { Throw = true }, 20);
            await Do(idle, 40);
        }
        int thrown = bombs.Thrown;
        await Do(idle with { Throw = true, Slot = HeldSlot.Bomb }, 40);
        await Do(idle, 20);
        Check(!me.Belt.Any && bombs.Thrown == thrown && me.Held == HeldSlot.Main, "bomba bitince atılamaz");
        match.Teleport(me, Open, BombEast);
        Check(me.Belt.Counts.Sum() == 4, "yeniden doğunca bombalar yenilenir");
        await Do(idle with { Throw = true }, 40);
        me.Die(me.GlobalPosition);
        await Ticks(5);
        Check(me.Held == HeldSlot.Main && me.Belt.Now == GrenadeBelt.Step.None, "elinde bombayla ölen onu atmaz");
        await Until(() => bombs is { Flying: 0, Fires: 0, Smokes: 0 }, 16f);
        Check(bombs is { Flying: 0, Fires: 0, Smokes: 0 }, "her şey süresinde söner");
    }

    /// <summary>Aralarında 3-4 m olan, birbirini hiçbir yükseklikten görmeyen yürünebilir iki yer.</summary>
    private (Vector3, Vector3) Divided(Match match)
    {
        Rid map = _main.Map.NavigationMap;
        Vector3 Ground(Vector3 at) => match.Grenades.Trace(at + Vector3.Up, at + Vector3.Down, out Vector3 floor, out _) ? floor : at;
        for (int x = (int)-_main.Map.HalfX; x < _main.Map.HalfX; x += 2)
        for (int z = (int)-_main.Map.HalfZ; z < _main.Map.HalfZ; z += 2)
        for (int i = 0; i < 8; i++)
        {
            Vector3 wanted = new(x, 0.1f, z), beyond = wanted + Vector3.Forward.Rotated(Vector3.Up, i * Mathf.Tau / 8f) * 3.6f;
            Vector3 spot = NavigationServer3D.MapGetClosestPoint(map, wanted), there = NavigationServer3D.MapGetClosestPoint(map, beyond);
            if (spot.DistanceTo(wanted) > 0.8f || there.DistanceTo(beyond) > 0.8f || spot.DistanceTo(there) > 4.4f || !Reachable(_main.Map, spot) || !Reachable(_main.Map, there)) continue;
            (spot, there) = (Ground(spot), Ground(there));
            float[] tall = [0.12f, 0.3f, 0.6f, 1.2f, 1.7f];
            if (tall.All(a => tall.All(b => match.Grenades.Trace(spot + Vector3.Up * a, there + Vector3.Up * b, out _, out _)))) return (spot, there);
        }
        return (Vector3.Zero, Vector3.Zero);
    }

    private static float YawAt(Vector3 from, Vector3 to) => Mathf.Atan2(from.X - to.X, from.Z - to.Z);

    /// <summary>Oda sahibinin denetimi: uydurma istekler geri çevrilir. Oda tek kişiyle açılır.</summary>
    private async Task Judged()
    {
        Engine.TimeScale = 1;
        Engine.PhysicsTicksPerSecond = 60;
        Check(await Net.HostAsync(false, new MatchSettings { TeamSize = 1 }) is null, "oda kuruldu");
        Net.Begin();
        Match match = _main.Match!;
        Silence(match);
        await Until(() => !match.Frozen, 8f);
        match.Player!.Scripted = new SoldierCommand { Yaw = BombEast };
        Soldier me = match.LocalSoldier!;
        Grenades bombs = match.Grenades;
        match.Teleport(me, Open, BombEast);
        await Ticks(10);
        (Vector3 from, Vector3 velocity) = bombs.Aim(me);
        int peer = Net.MyPeer;
        void Ask(int kind, Vector3 at, Vector3 speed, bool wanted, string name, int who = 0)
        {
            int thrown = bombs.Thrown;
            bombs.RemoteThrow(who == 0 ? peer : who, kind, 1, at, speed);
            Check(bombs.Thrown > thrown == wanted, name);
        }
        Ask(0, from, velocity, false, "tanınmayan konuk atamaz", 987654);
        Ask(0, from, velocity * 3f, false, "aşırı hızlı atış geri çevrilir");
        Ask(0, from + new Vector3(15f, 0f, 0f), velocity, false, "başka yerden atış geri çevrilir");
        Ask(0, new Vector3(500f, 1f, 0f), velocity, false, "harita dışından atış geri çevrilir");
        Ask(9, from, velocity, false, "olmayan tür geri çevrilir");
        Ask(0, from, velocity, true, "düzgün atış kabul edilir");
        Ask(1, from, velocity, false, "peş peşe atış geri çevrilir");
        await Ticks(40);
        Ask(0, from, velocity, false, "biten tür yeniden atılamaz");
        Ask(1, from, velocity, true, "sıradaki tür atılır");
        me.Die(me.GlobalPosition);
        await Ticks(40);
        Ask(2, from, velocity, false, "ölü asker atamaz");
        Check(bombs.Rejected == 7, $"geri çevrilenler sayıldı ({bombs.Rejected})");
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.3f);
    }

    /// <summary>Botlarla 5 dakikalık hızlandırılmış oyun: hata, takılma ve anlamsız atış aranır.</summary>
    private async Task LongFight()
    {
        SpeedUp(20);
        ulong seed = ulong.Parse(_args.GetValueOrDefault("tohum", "0"));
        int[] thrown = new int[4];
        int own = 0, blast = 0, fire = 0, deaths = 0, ownThrows = 0;
        var steps = new List<double>();
        float played = 0f, wanted = float.Parse(_args.GetValueOrDefault("sure", "300"));
        for (int round = 0; round < 6 && played < wanted; round++)
        {
            Match match = _main.StartMatch(new MatchSettings { Mode = round % 2 == 0 ? GameMode.Conquest : GameMode.TeamBattle, TeamSize = 6, Difficulty = round % 2 == 0 ? Difficulty.Normal : Difficulty.Hard, AllBots = true, TimeLimit = wanted - played, BotSeed = seed == 0 ? 0 : seed + (ulong)round }, captureMouse: false);
            match.Grenades.Burst += (kind, owner, at) =>
            {
                thrown[(int)kind]++;
                if (kind == GrenadeKind.Frag && owner.Alive && owner.GlobalPosition.DistanceTo(at) < 4f) ownThrows++;
            };
            match.Damaged += d =>
            {
                if (!d.Fatal) return;
                deaths++;
                if (d.Cause == DamageCause.Weapon) return;
                if (d.Attacker == d.Victim) own++;
                else if (d.Cause == DamageCause.Blast) blast++;
                else fire++;
            };
            ulong previous = Time.GetTicksUsec();
            (double worked, double paused) = Effort();
            while (!match.Over && played < wanted + 5f)
            {
                int burst = thrown.Sum();
                await Ticks(1);
                ulong now = Time.GetTicksUsec();
                (double work, double pause) = Effort();
                // Uzun adımın nedeni: işlemci süresi kısaysa oyun değil, sırasını bekleyen süreç durmuştur.
                if (now - previous > 300000) GD.Print($"  uzun adım: {(now - previous) / 1000.0:0} ms, bu sırada oyunun işlemci süresi {work - worked:0} ms, bellek toplama {pause - paused:0} ms, patlayan bomba {thrown.Sum() - burst}, {played:0}. saniye");
                (worked, paused) = (work, pause);
                if (match.TimeLeft < match.Settings.TimeLimit - 1f) steps.Add((now - previous) / 1000.0);
                previous = now;
                if (!match.Frozen) played += 1f / 60f;
            }
        }
        int all = thrown.Sum();
        steps.Sort();
        double slow = steps[(int)(steps.Count * 0.999)];
        GD.Print($"  {played:0} sn, 12 bot: el {thrown[0]}, flaş {thrown[1]}, yanıcı {thrown[2]}, sis {thrown[3]}; ölüm {deaths}, bombayla {blast}, ateşle {fire}, kendi bombasıyla {own}; adım süresi binde bir {slow:0.0}, en uzun {steps[^1]:0.0} ms");
        Check(played >= wanted - 1f, "5 dakikalık oyun hatasız sürdü");
        Check(thrown.All(n => n > 0), "botlar dört türü de atıyor");
        Check(all < played * 12f / 12f, $"atışlar seyrek (bot başına {played * 12f / Math.Max(1, all):0} sn'de bir)");
        Check(own <= Math.Max(2, all / 20) && ownThrows <= Math.Max(2, all / 15), $"kendi dibine atmıyor ({ownThrows} yakın, {own} kendi ölümü)");
        Check(steps[^1] < 1000.0, $"oyun hiç donmuyor (en uzun adım {steps[^1]:0} ms)");
    }

    /// <summary>Bu ana dek bütün iş parçacıklarının işlemci süresi ve bellek toplamanın oyunu durdurduğu süre (ms).</summary>
    private static (double Work, double Pause) Effort() => (System.Environment.CpuUsage.TotalTime.TotalMilliseconds, GC.GetTotalPauseDuration().TotalMilliseconds);

    // ---------------------------------------------------------------- İki kopyayla ağ

    private async Task BombRoom()
    {
        GameSettings.PlayerName = Hosting ? "Kurucu" : "Konuk";
        if (Hosting) await BombHost();
        else await BombGuest();
    }

    private async Task BombHost()
    {
        Check(await Net.HostAsync(false, new MatchSettings { TeamSize = 1 }) is null, "oda kuruldu");
        GD.Print($"VERI oda {Net.RoomCode}");
        await Until(() => Net.Members.Count == 2, 40f);
        Net.Begin();
        Match match = _main.Match!;
        await Hear("hazir");
        await Until(() => !match.Frozen, 6f);
        Soldier me = match.LocalSoldier!, guest = match.Soldiers[1];
        Grenades bombs = match.Grenades;
        match.Player!.Scripted = new SoldierCommand { Yaw = BombEast };
        var bursts = new List<(GrenadeKind Kind, Soldier Owner, Vector3 At)>();
        bombs.Burst += (kind, owner, at) => bursts.Add((kind, owner, at));

        // 1) Konuk atar: herkes aynı yerde patlatır, hasarı oda sahibi verir
        match.Teleport(me, Open, BombEast);
        match.Teleport(guest, Open + new Vector3(20f, 0f, 0f), -BombEast);
        await Seconds(2.2f);
        Tell("at");
        await Until(() => bursts.Count > 0, 12f);
        Check(bursts is [(GrenadeKind.Frag, _, _)] && bursts[0].Owner == guest && guest.Belt.Of(GrenadeKind.Frag) == 0 && bombs.Rejected == 0, $"konuğun bombası burada da patladı (geri çevrilen {bombs.Rejected})");
        Vector3 seen = Unpack(await Hear("patladi"));
        Check(bursts.Count > 0 && seen.DistanceTo(bursts[0].At) < 0.01f, "iki ekranda aynı yerde");
        float drift = float.Parse(await Hear("sapma"), System.Globalization.CultureInfo.InvariantCulture);
        Check(drift < 0.35f, $"konuğun kendi oynattığı yörünge de oraya vardı ({drift * 100f:0} cm)");

        // 2) Olmayan bombayı atmak
        Tell("hile");
        await Hear("hileyaptim");
        await Seconds(0.8f);
        Check(bombs.Rejected == 2 && bombs.Flying == 0, $"uydurma atışlar geri çevrildi ({bombs.Rejected})");
        await Hear("saydim"); // Yer değiştirmek bombaları yeniler; konuk önce saysın.

        // 3) Oda sahibi konuğu kör eder ve yakar
        match.Teleport(guest, Open + new Vector3(12f, 0f, 0f), -BombEast);
        await Seconds(2f);
        bombs.Launch(me, GrenadeKind.Flash, Open + new Vector3(6f, 0.2f, 0f), Vector3.Zero);
        await Until(() => bombs.Blinded(guest), 4f);
        float mine = bombs.BlindOf(guest).Total, theirs = float.Parse(await Hear("kor"), System.Globalization.CultureInfo.InvariantCulture);
        Near(theirs, mine, 0.02f, "körlük süresi iki ekranda aynı");
        bombs.Launch(me, GrenadeKind.Fire, guest.GlobalPosition + Vector3.Up * 0.3f, Vector3.Zero);
        await Hear("yandim");
        Check(guest.Health < 100f, "ateş konuğu yakıyor");

        // 4) Süren sise ve ateşe sonradan gelen konuk
        Tell("cik");
        await Until(() => Net.Members.Count == 1, 12f);
        Silence(match);
        bombs.Launch(me, GrenadeKind.Smoke, Open + new Vector3(8f, 0.2f, 0f), Vector3.Zero);
        await Until(() => bombs.Smokes > 0, 4f);
        Tell("gel"); // Kimse yok; konuk kendi süresiyle döner.
        await Until(() => match.Slots.Any(s => s is { Name: "Konuk", Kind: SlotKind.Player }), 20f);
        for (int i = 0; i < 40 && !_heard.ContainsKey("gordum"); i++)
        {
            if (bombs.Smokes == 0) bombs.Launch(me, GrenadeKind.Smoke, Open + new Vector3(8f, 0.2f, 0f), Vector3.Zero);
            await Seconds(0.5f);
        }
        Check(await Hear("gordum") == "1", "sonradan gelen konuk süren sisi görüyor");

        // 5) Bombalar havadayken maç biter
        for (int i = 0; i < 4; i++) bombs.Launch(me, (GrenadeKind)i, Open + new Vector3(8f, 1f, 0f), Vector3.Up * 9f);
        await FinishNow(match);
        await Hear("bitti");
        Check(match.Over, "maç bombalar havadayken de düzgün bitti");
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.5f);
    }

    private async Task BombGuest()
    {
        string address = _args["adres"];
        Check(await Net.JoinAsync(address) is null, "odaya bağlanıldı");
        await Until(() => _main.Match?.LocalSoldier is { Alive: true }, 20f);
        Match match = _main.Match!;
        Soldier me = match.LocalSoldier!;
        Grenades bombs = match.Grenades;
        PlayerController player = match.Player!;
        player.Scripted = new SoldierCommand { Yaw = -BombEast };
        var bursts = new List<(GrenadeKind Kind, Vector3 At)>();
        bombs.Burst += (kind, _, at) => bursts.Add((kind, at));
        await Until(() => !match.Frozen, 8f);
        Tell("hazir");

        await Hear("at");
        player.Scripted = new SoldierCommand { Yaw = -BombEast, Pitch = -0.1f, Throw = true };
        await Ticks(25);
        (Vector3 from, Vector3 velocity) = bombs.Aim(me);
        player.Scripted = new SoldierCommand { Yaw = -BombEast, Pitch = -0.1f };
        await Ticks(3);
        Check(bombs.Flying == 1 && me.Belt.Of(GrenadeKind.Frag) == 0, "bombam beklemeden uçuyor");
        var flight = new GrenadeFlight(from, velocity);
        for (int i = 0; i < 150; i++) flight.Step(bombs, 1f / 60f);
        await Until(() => bursts.Count > 0, 6f);
        Check(bursts is [(GrenadeKind.Frag, _)] && bombs.Flying == 0, "patladığını gördüm, elimde kopyası kalmadı");
        Tell("patladi", Pack(bursts.Count > 0 ? bursts[0].At : Vector3.Zero));
        Tell("sapma", (bursts.Count > 0 ? flight.Position.DistanceTo(bursts[0].At) : 99f).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));

        await Hear("hile");
        Net.SendThrow((int)GrenadeKind.Frag, 901, from, velocity);
        Net.SendThrow((int)GrenadeKind.Smoke, 902, from + Vector3.Up * 30f, velocity);
        Tell("hileyaptim");
        await Seconds(1f);
        Check(me.Belt.Of(GrenadeKind.Frag) == 0 && me.Belt.Of(GrenadeKind.Smoke) == 1, "geri çevrilen atıştan sonra sayılar oda sahibininkiyle aynı");
        Tell("saydim");

        await Until(() => bombs.Blinded(me), 12f);
        Check(bombs.Blinded(me), "flaşla kör oldum");
        Tell("kor", bombs.BlindOf(me).Total.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
        await Until(() => bombs.Fires > 0 && me.Health < 95f, 8f);
        Check(bombs.Fires > 0 && me.Health < 95f, $"ateşi gördüm, yanıyorum ({me.Health:0})");
        Tell("yandim");

        await Hear("cik");
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(3.5f);
        Check(await Net.JoinAsync(address) is null, "yeniden bağlanıldı");
        await Until(() => _main.Match?.LocalSoldier is { Alive: true }, 12f);
        match = _main.Match!;
        await Until(() => match.Grenades.Smokes > 0, 6f);
        Check(match.Grenades.Smokes > 0, "süren sis bana da anlatıldı");
        Tell("gordum", match.Grenades.Smokes > 0 ? "1" : "0");
        await Until(() => match.Over, 60f);
        await Seconds(1f);
        Check(match.Over, "maç sonu geldi");
        Tell("bitti");
        await Until(() => _main.Match is null, 15f);
    }
}
