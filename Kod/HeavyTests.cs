using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Ağır silahların denetimi:
///   -- --test=silahlar                         denge tablosu, saçma, doldurma, ağ, eldeki duruş ve botlar (--mac=4 --sure=90: bot maçlarının sayısı ve süresi)
///   -- --test=sacma --rol=kurucu | konuk       pompalı gerçek bağlantıda; Test/ag_testi.py sacma başlatır
/// </summary>
public partial class Tests
{
    private async Task Arms()
    {
        Balance();
        Loading();
        Packets();
        SpeedUp(4);
        GameSettings.Weapon = WeaponKind.Carbine;
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false);
        Unmarked(match);
        Silence(match);
        await Until(() => !match.Frozen, 5f);
        Unmarked(match);
        await Shooting(match);
        await Judging(match);
        await Holding(match);
        await Cards(match);
        await Company();
    }

    // ---------------------------------------------------------------- Denge

    /// <summary>Göğse nişan alınca bu uzaklıktaki askere giren saçma sayısı.</summary>
    private static int Landing(WeaponSpec gun, float distance) => gun.Pellets == 1 ? 1 : Blast.Pattern.Count(p =>
    {
        float x = Mathf.Tan(p.X * gun.Spray) * distance, y = Soldier.StandHeight * 0.68f + Mathf.Tan(p.Y * gun.Spray) * distance;
        float round = Mathf.Max(0f, Mathf.Max(Soldier.Radius - y, y - (Soldier.StandHeight - Soldier.Radius))); // Kapsülün yuvarlak uçları
        return round < Soldier.Radius && Mathf.Abs(x) < Mathf.Sqrt(Soldier.Radius * Soldier.Radius - round * round);
    });

    private static int Needed(WeaponSpec gun, float distance, bool head = false) =>
        Mathf.CeilToInt(Soldier.MaxHealth / (gun.Damage(distance, head) * Math.Max(1, Landing(gun, distance))) - 0.0001f);

    /// <summary>İlk mermiden öldürene kadar geçen süre (saniye).</summary>
    private static float Lethal(WeaponSpec gun, float distance) => (Needed(gun, distance) - 1) * gun.FireInterval;

    private void Balance()
    {
        float[] at = [3f, 6f, 10f, 15f, 20f, 30f, 45f, 60f, 80f];
        GD.Print("  gövdeden öldüren atış / süre (ms):" + string.Concat(at.Select(d => $"{d,9:0} m")));
        foreach (WeaponSpec gun in Arsenal.Mains)
            GD.Print($"  {gun.Name,-8} {gun.MagazineSize,3}+{gun.StartReserve,-3} {gun.ReloadTime:0.00} sn       " + string.Concat(at.Select(d => $"{Needed(gun, d) + " / " + Mathf.RoundToInt(Lethal(gun, d) * 1000f),11}")));

        WeaponSpec rifle = Arsenal.Of(WeaponKind.Rifle), shotgun = Arsenal.Of(WeaponKind.Shotgun), lmg = Arsenal.Of(WeaponKind.Lmg);
        Check(at.All(d => Needed(rifle, d) == 3 && Needed(rifle, d, head: true) == 1), "tüfek: gövdede üç, kafada tek mermi, her uzaklıkta");
        Check(Needed(shotgun, 3f) == 1 && Needed(shotgun, 6f) == 1, "pompalı: yakında tek atış");
        Check(Needed(shotgun, 13f) >= 3 && Needed(shotgun, 20f) >= 5, $"pompalı: 12 metreden sonra zayıf (13 m'de {Needed(shotgun, 13f)}, 20 m'de {Needed(shotgun, 20f)} atış)");
        Check(lmg.MagazineSize is >= 75 and <= 100 && Arsenal.Mains.Where(w => w.Class != GunClass.Lmg && w.ShellTime == 0f).All(w => w.ReloadTime <= lmg.ReloadTime), "makineli tüfek: çok mermi, şarjörlülerin en uzun doldurması");
        Near(lmg.Mobility, 0.9f, 0.001f, "makineli tüfekle koşu yüzde on yavaş");

        // Keskin nişancı tek mermiyle öldürür ama ıskalayan 1,35 sn bekler; sıralama öbürlerinin arasındadır. Bütün silahların dengesi ArmoryTests.cs'tedir.
        var best = new Dictionary<WeaponKind, (int From, int To)>();
        for (int d = 1; d <= 90; d++)
        {
            WeaponKind first = Arsenal.Mains.Where(w => w.Kind != WeaponKind.Sniper && w.Kind <= WeaponKind.Lmg).MinBy(w => Lethal(w, d))!.Kind;
            best[first] = (best.TryGetValue(first, out var range) ? range.From : d, d);
        }
        GD.Print("  en çabuk öldürdüğü uzaklık: " + string.Join(", ", best.Select(b => $"{Arsenal.Of(b.Key).Name} {b.Value.From}-{b.Value.To} m")));
        Check(best.Count == 5, "ilk altı silahın her birinin en iyi olduğu bir uzaklık var");

        Check(Arsenal.All.Select((w, i) => (int)w.Kind == i).All(same => same) && GunModel.All.Select((g, i) => (int)g.Kind == i).All(same => same), "silahların ve modellerin sırası ağdaki sırayla aynı");
        Check(Arsenal.Mains.Select((w, i) => Arsenal.MainIndex(w.Kind) == i).All(same => same), "seçilebilen ana silahların sırası tutarlı");
        Check(new[] { rifle, shotgun, lmg }.All(w => new Weapon().Also(g => g.Equip(w.Kind)).SpreadDegrees(0f, 0f) == 0f), "ağır silahlar yürürken ve kalçadan da saptırmaz");
    }

    // ---------------------------------------------------------------- Doldurma

    private void Loading()
    {
        const float dt = 1f / 60f;
        var pull = new SoldierCommand { Fire = true };
        var load = new SoldierCommand { Reload = true };

        Weapon Fresh(WeaponKind kind, int shots)
        {
            var gun = new Weapon();
            gun.Equip(kind);
            for (int i = 0, fired = 0; i < 3000 && fired < shots; i++) if (gun.Tick(dt, pull, true)) fired++;
            for (int i = 0; i < 70 && shots > 0 && !gun.Reloading; i++) gun.Tick(dt, default, true);
            return gun;
        }

        foreach (WeaponKind kind in new[] { WeaponKind.Rifle, WeaponKind.Lmg })
        {
            Weapon gun = Fresh(kind, 5);
            gun.Tick(dt, load, true);
            float took = 0f;
            for (; took < 10f && gun.Reloading; took += dt) gun.Tick(dt, default, true);
            Near(took, gun.Spec.ReloadTime, 0.04f, $"{gun.Spec.Name}: şarjör değişme süresi (saniye)");
            Check(gun.Magazine == gun.Spec.MagazineSize && gun.Reserve == gun.Spec.StartReserve - 5, $"{gun.Spec.Name}: şarjör dolar, yedekten beş mermi düşer");
        }

        Weapon pump = Fresh(WeaponKind.Shotgun, 3);
        pump.Tick(dt, load, true);
        float time = 0f, clip = 0f;
        bool single = true, ahead = true;
        for (; time < 10f && pump.Reloading; time += dt)
        {
            int had = pump.Magazine;
            pump.Tick(dt, default, true);
            single &= pump.Magazine - had is 0 or 1;
            if (!pump.Reloading) break;
            ahead &= pump.ReloadClip >= clip;
            clip = pump.ReloadClip;
        }
        Near(time, Weapon.ShellEntry + 3 * pump.Spec.ShellTime + Weapon.ShellExit, 0.05f, "pompalı: üç fişek doldurma süresi (saniye)");
        Check(single && pump.Magazine == 6 && pump.Reserve == pump.Spec.StartReserve - 3, "pompalı: fişekler tek tek girer, yedekten üç fişek düşer");
        Check(ahead && clip > 0.95f, "pompalı: hareket kaydı geri sarmaz ve sonuna varır");

        pump = Fresh(WeaponKind.Shotgun, 6);
        for (int i = 0; i < 90 && !pump.Reloading; i++) pump.Tick(dt, pull, true);
        for (int i = 0; i < 600 && pump.Magazine < 2; i++) pump.Tick(dt, pull, true);
        Check(pump.Reloading && pump.Magazine == 2, "pompalı: basılı kalan tetik doldurmayı kesmez");
        pump.Tick(dt, default, true);
        int wait = 0;
        for (; wait < 60 && !pump.Tick(dt, pull, true); wait++) { }
        Check(!pump.Reloading && pump.Magazine == 1 && wait <= 12, $"pompalı: tetiğe yeniden basınca doldurma kesilir ve atar ({wait} adım)");

        pump = Fresh(WeaponKind.Shotgun, 0);
        int all = 0;
        for (int i = 0; i < 60 * 90; i++) if (pump.Tick(dt, i % 2 == 0 && !pump.Reloading ? pull : default, true)) all++;
        Check(all == pump.Spec.MagazineSize + pump.Spec.StartReserve && pump is { Magazine: 0, Reserve: 0, Reloading: false }, $"pompalı: yedek bitince durur ({all} atış)");
    }

    // ---------------------------------------------------------------- Ağ paketleri

    private void Packets()
    {
        var sent = new Snapshot();
        foreach (WeaponSpec gun in Arsenal.All) sent.Soldiers.Add(new Snapshot.Entry((byte)gun.Kind, true, 100, new SoldierState { Weapon = gun.Kind, Flags = SoldierState.ReloadBit }));
        Snapshot got = Snapshot.Read(sent.Write());
        Check(got.Soldiers.Select(e => e.State.Weapon).SequenceEqual(Arsenal.All.Select(w => w.Kind)), "bütün silahlar ağ paketinden aynı çıkar");
        var one = new SoldierState { Weapon = (WeaponKind)200 };
        var stream = new System.IO.MemoryStream();
        one.Write(new System.IO.BinaryWriter(stream));
        stream.Position = 0;
        Check((int)SoldierState.Read(new System.IO.BinaryReader(stream)).Weapon < Arsenal.All.Count, "tanınmayan silah sayısı oyunu bozmaz");

        MethodInfo call = typeof(Net).GetMethod("SprayAsked", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var mode = call.GetCustomAttribute<RpcAttribute>()!;
        Check(mode.TransferMode == MultiplayerPeer.TransferModeEnum.Reliable && mode.Mode == MultiplayerApi.RpcMode.AnyPeer, "saçmalı atış kesin iletilen yoldan gider");
    }

    // ---------------------------------------------------------------- Atış

    /// <summary>İkisini açık şeride karşılıklı koyar ve doğuş korumasını bekler.</summary>
    private async Task Face(Match match, WeaponKind kind, float distance)
    {
        Soldier me = match.LocalSoldier!, enemy = match.Soldiers[1];
        const float east = -Mathf.Pi / 2f;
        await Until(() => enemy.Alive && me.Alive, 8f);
        HeldSlot slot = Give(me, kind);
        me.Spawn(Open, east);
        match.Player!.OnSpawn(east);
        match.Player.Scripted = new SoldierCommand { Yaw = east, Slot = slot };
        enemy.Spawn(Open + new Vector3(distance, 0f, 0f), -east);
        await Ticks(110);
    }

    private async Task Shooting(Match match)
    {
        Soldier me = match.LocalSoldier!, enemy = match.Soldiers[1];
        PlayerController player = match.Player!;
        async Task<float> Shot(Vector3 at)
        {
            float before = enemy.Health;
            player.Scripted = AimFrom(me, at);
            await Ticks(30);
            player.Scripted = AimFrom(me, at) with { Fire = true };
            await Ticks(1);
            player.Scripted = AimFrom(me, at);
            await Ticks(3);
            return before - enemy.Health;
        }

        await Face(match, WeaponKind.Rifle, 15f);
        WeaponSpec rifle = me.Weapon.Spec;
        Near(await Shot(enemy.ChestPosition), rifle.Damage(15f, false), 0.6f, "tüfek: gövde hasarı");
        await Shot(enemy.ChestPosition);
        Check(enemy.Alive, "tüfek: iki mermi öldürmez");
        await Shot(enemy.ChestPosition);
        Check(!enemy.Alive, "tüfek: üçüncü mermi öldürür");
        await Face(match, WeaponKind.Rifle, 15f);
        await Shot(enemy.GlobalPosition + Vector3.Up * (Soldier.StandHeight - 0.14f * Soldier.Scale));
        Check(!enemy.Alive, "tüfek: kafaya tek mermi");

        int hits = 0, traces = 0;
        void OnHit(DamageInfo d) { if (d.Attacker == me) hits++; }
        void OnShot(ShotInfo s) { if (s.Shooter == me) traces++; }
        match.Damaged += OnHit;
        match.ShotFired += OnShot;
        await Face(match, WeaponKind.Shotgun, 4f);
        await Shot(enemy.ChestPosition);
        Check(!enemy.Alive && hits == 1 && traces == 1, $"pompalı: dört metrede tek atış öldürür, isabet bir kez işlenir ({hits} isabet, {traces} atış)");
        await Face(match, WeaponKind.Shotgun, 18f);
        float far = await Shot(enemy.ChestPosition), expected = me.Weapon.Spec.Damage(18f, false) * Landing(me.Weapon.Spec, 18f);
        match.Damaged -= OnHit;
        match.ShotFired -= OnShot;
        Check(enemy.Alive && far > 0f && far < 35f, $"pompalı: 18 metrede zayıf ({far:0.0} hasar, tablo {expected:0.0})");

        // Desen: hep aynı ve dar; ağdan yuvarlanmış yönle yeniden bulunca saçmalar aynı yere varır.
        Vector3 from = me.EyePosition, way = new Vector3(1f, 0.02f, 0.03f).Normalized();
        WeaponSpec pump = Arsenal.Of(WeaponKind.Shotgun);
        Pellet[] first = Blast.Trace(me, pump, from, way), again = Blast.Trace(me, pump, from, way);
        Check(first.Length == 8 && first.SequenceEqual(again), "pompalı: sekiz saçma, desen her atışta aynı");
        float widest = first.Max(p => Mathf.RadToDeg((p.To - from).AngleTo(way)));
        Near(widest, 2.4f * Soldier.Scale, 0.05f, "pompalı: en dıştaki saçmanın açısı (derece)");
        var packet = new Snapshot();
        packet.Shots.Add(new Snapshot.Shot(0, from, from + way * Blast.Reach, Vector3.Up, false, WeaponKind.Shotgun));
        Snapshot.Shot read = Snapshot.Read(packet.Write()).Shots[0];
        Pellet[] there = Blast.Trace(me, pump, read.From, (read.To - read.From).Normalized());
        float off = first.Zip(there, (a, b) => a.To.DistanceTo(b.To)).Max();
        Check(off < 0.1f, $"pompalı: başka ekranda saçmalar aynı yerde görünür (en çok {off * 100f:0.0} cm fark)");
    }

    /// <summary>Oda sahibi konuğun saçmalı atışını denetler: doğrusu işler, uydurması geri çevrilir.</summary>
    private async Task Judging(Match match)
    {
        Soldier me = match.LocalSoldier!, enemy = match.Soldiers[1];
        async Task<(float Damage, int Rejected)> Send(float distance, byte count, WeaponKind kind = WeaponKind.Shotgun, float turn = 0f, float drop = 0f, int times = 1, WeaponKind? said = null)
        {
            await Face(match, kind, distance);
            await Ticks(60);
            float health = enemy.Health;
            int rejected = match.RejectedShots;
            Vector3 from = me.EyePosition, spot = enemy.ChestPosition + Vector3.Left * Soldier.Radius + Vector3.Down * drop;
            for (int i = 0; i < times; i++) match.RemoteBlast(1, said ?? WeaponKind.Shotgun, from, (spot - from).Rotated(Vector3.Up, turn).Normalized(), [spot], [(byte)enemy.Id, count, 0]);
            return (health - enemy.Health, match.RejectedShots - rejected);
        }
        WeaponSpec gun = Arsenal.Of(WeaponKind.Shotgun);
        (float damage, int no) = await Send(10f, 4);
        Check(no == 0 && Mathf.Abs(damage - gun.Damage(10f - Soldier.Radius, false) * 4f) < 1f, $"ağ: konuğun geçerli saçması işler ({damage:0.0} hasar)");
        (damage, no) = await Send(10f, 9);
        Check(no == 1 && damage == 0f, "ağ: sekizden çok saçma geri çevrilir");
        (damage, no) = await Send(10f, 4, turn: Mathf.DegToRad(12f));
        Check(no == 1 && damage == 0f, "ağ: bakılan yönün dışındaki isabet geri çevrilir");
        (damage, no) = await Send(10f, 4, drop: 4f);
        Check(no == 1 && damage == 0f, "ağ: rakibin olmadığı yerdeki isabet geri çevrilir");
        (damage, no) = await Send(10f, 4, WeaponKind.Rifle);
        Check(no == 1 && damage == 0f, "ağ: elinde pompalı olmayanın saçması geri çevrilir");
        (damage, no) = await Send(10f, 4, said: WeaponKind.Gurz);
        Check(no == 1 && damage == 0f, "ağ: taşımadığı pompalıyı bildirenin saçması geri çevrilir");
        (damage, no) = await Send(10f, 4, WeaponKind.Rifle, said: WeaponKind.Rifle);
        Check(no == 1 && damage == 0f, "ağ: saçma atmayan silahla saçma bildirilemez");
        (damage, no) = await Send(8f, 4, WeaponKind.Kocbasi, said: WeaponKind.Kocbasi);
        Check(no == 0 && Mathf.Abs(damage - Arsenal.Of(WeaponKind.Kocbasi).Damage(8f - Soldier.Radius, false) * 4f) < 1f, $"ağ: yeni pompalının saçması kendi hasarıyla işler ({damage:0.0})");
        (_, no) = await Send(18f, 1, times: 6);
        Check(no >= 3, $"ağ: pompalıdan hızlı atış geri çevrilir (6 atışın {no} tanesi)");
    }

    /// <summary>İki kopya: konuk BALTA'yla oda sahibini vurur, sonra oda sahibinin KOÇBAŞI atışını kendi ekranında görür.</summary>
    private async Task Pellets()
    {
        GameSettings.PlayerName = Hosting ? "Kurucu" : "Konuk";
        GameSettings.Weapon = Hosting ? WeaponKind.Kocbasi : WeaponKind.Balta;
        string? problem = Hosting ? await Net.HostAsync(false, new MatchSettings { TeamSize = 1 }) : await Net.JoinAsync(_args["adres"]);
        Check(problem is null, $"bağlantı kuruldu {problem}");
        _main.ShowRoom();
        if (Hosting)
        {
            GD.Print($"VERI oda {Net.RoomCode}");
            await Until(() => Net.Members.Count == 2, 40f);
            Net.Begin();
        }
        await Until(() => _main.Match?.LocalSoldier is { Alive: true }, 20f);
        Match match = _main.Match!;
        Soldier me = match.LocalSoldier!, other = match.Soldiers.First(s => s != me);
        PlayerController player = match.Player!;
        await Until(() => !match.Frozen, 8f);
        const float east = -Mathf.Pi / 2f;
        async Task Pull()
        {
            for (int i = 0; i < 60; i++)
            {
                player.Scripted = AimFrom(me, other.ChestPosition) with { Fire = i == 40 };
                await Ticks(1);
            }
        }
        if (Hosting)
        {
            await Hear("hazir");
            await Until(() => other.Weapon.Kind == WeaponKind.Balta, 3f);
            Check(other.Weapon.Kind == WeaponKind.Balta, $"konuğun seçtiği yeni silah oda sahibinde de elinde ({other.Weapon.Kind})");
            match.Teleport(me, Open, east);
            match.Teleport(other, Open + new Vector3(4f, 0f, 0f), -east);
            await Seconds(2f);
            int seen = 0;
            match.ShotFired += s => { if (s.Shooter == other && s.Kind == WeaponKind.Balta) seen++; };
            WeaponKind? cause = null;
            match.Damaged += d => { if (d.Victim == me && d.Fatal) cause = d.Kind; };
            Tell("vur");
            await Hear("vurdum");
            await Seconds(0.5f);
            Check(!me.Alive && other.Kills == 1 && match.RejectedShots == 0, $"konuğun pompalısı tek atışta vurdu (geri çevrilen: {Reasons(match.Refused)})");
            Check(seen == 1 && cause == WeaponKind.Balta, $"konuğun atışı bir kez, kendi silahıyla göründü ({seen}, {cause})");
            await Until(() => me.Alive, 8f);
            match.Teleport(me, Open, east);
            await Seconds(2f);
            await Pull();
            await Hear("gordum");
        }
        else
        {
            int seen = 0;
            WeaponKind? cause = null;
            match.ShotFired += s => { if (s.Shooter == other && s.Kind == WeaponKind.Kocbasi) seen++; };
            match.Damaged += d => { if (d.Victim == me && d.Fatal) cause = d.Kind; };
            Tell("hazir");
            await Hear("vur");
            await Pull();
            await Until(() => me.Kills == 1, 3f);
            Check(me.Kills == 1, "öldürme konuğa da yazıldı");
            Tell("vurdum");
            await Until(() => !me.Alive, 15f);
            await Until(() => seen > 0, 1f); // Hasar hemen, atışın görüntüsü sıradaki durum paketiyle gelir.
            Check(!me.Alive && seen == 1 && cause == WeaponKind.Kocbasi && other.Weapon.Kind == WeaponKind.Kocbasi, $"oda sahibinin yeni pompalısı da tek atışta vurdu ve bir kez, kendi türüyle göründü ({seen}, {cause})");
            Tell("gordum");
            await Seconds(0.5f);
        }
    }

    // ---------------------------------------------------------------- Eldeki duruş

    /// <summary>Eldeki silahı görmeden ölçer: parmaklar silaha değiyor mu, silah ekranda mı, nişan çizgisi açık mı, kayıt süreleri tutuyor mu?</summary>
    private async Task Holding(Match match)
    {
        Soldier me = match.LocalSoldier!;
        PlayerController player = match.Player!;
        SpeedUp(1);
        await Face(match, WeaponKind.Carbine, 20f);
        foreach (WeaponKind kind in new[] { WeaponKind.Carbine, WeaponKind.Smg, WeaponKind.Rifle, WeaponKind.Shotgun, WeaponKind.Lmg })
        {
            GunModel model = GunModel.Of(kind);
            bool heavy = kind >= WeaponKind.Rifle; // Öbür ikisi karşılaştırmak içindir.
            me.Weapon.Equip(kind);
            player.Scripted = new SoldierCommand { Yaw = -Mathf.Pi / 2f };
            await Seconds(1.6f);
            var scene = (Node3D)player.View.FindChild(kind.ToString(), true, false);
            (float right, float left) = Grip(scene);
            GD.Print($"  {model.Name}: kabzaya sağ el {right * 1000f:0} mm, sol el {left * 1000f:0} mm (parmak ortasından silahın yüzeyine)");
            if (heavy) Check(right < 0.02f && left < 0.02f, $"{model.Name}: iki elin parmakları silahta");
            Vector2 tip = Seen(player, scene, model.Muzzle, model.HipFov);
            if (heavy) Check(tip.X is > 0f and < 0.9f && tip.Y is > -1f and < 0.2f, $"{model.Name}: namlu ucu ekranda, sağ altta ({tip.X:0.00}, {tip.Y:0.00})");

            player.Scripted = new SoldierCommand { Yaw = -Mathf.Pi / 2f, Aim = true };
            await Seconds(1.6f);
            tip = Seen(player, scene, model.Muzzle, model.AimFov);
            float[] below = [.. Enumerable.Range(0, 60).Select(i => i * 0.1f).Where(a => Blocked(player, scene, a))];
            GD.Print($"  {model.Name}: nişanda namlu ucu ({tip.X:0.000}, {tip.Y:0.000}); ortanın {(below.Length > 0 ? below[0] : -1f):0.0} derece altında arpacık başlar");
            if (heavy) Check(Mathf.Abs(tip.X) < 0.03f && below.Length > 0 && below[0] < 1.5f && !Enumerable.Range(1, 20).Any(i => Blocked(player, scene, i * -0.1f)), $"{model.Name}: nişanda ortanın üstü açık, arpacığın ucu ortada");

            AnimationPlayer clips = scene.FindChildren("*", "AnimationPlayer", true, false).Cast<AnimationPlayer>().First();
            if (heavy) Near((float)clips.GetAnimation("Reload").Length, Arsenal.Of(kind).ReloadTime, 0.04f, $"{model.Name}: doldurma kaydı oyundaki süreyle aynı (saniye)");
        }
        var other = match.Soldiers[1];
        foreach (WeaponKind kind in new[] { WeaponKind.Rifle, WeaponKind.Shotgun, WeaponKind.Lmg })
        {
            other.Weapon.Equip(kind);
            await Seconds(0.8f);
            GunModel model = GunModel.Of(kind);
            Check(other.Model.FindChild("Govde", true, false) is MeshInstance3D body && body.Mesh == model.Body, $"{model.Name}: diğer askerin elinde de görünür");
            Check(model.Magazine.GetSurfaceCount() > 0, $"{model.Name}: dışarıdan görünen şarjörü ya da fişeği var");
        }
    }

    /// <summary>Silahın yüzeyini gövdenin uzayında üçgenlere ayırır.</summary>
    private static List<Vector3> Skin(Node3D scene)
    {
        var faces = new List<Vector3>();
        foreach (MeshInstance3D part in scene.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>())
            if (part.Skin is null) faces.AddRange(part.Mesh.GetFaces().Select(v => part.GlobalTransform * v));
        return faces;
    }

    /// <summary>Sağ ve sol elin parmaklarının silaha en yakın olduğu uzaklık; parmak başına en yakın boğum, elin ikinci en iyi parmağı.</summary>
    private static (float Right, float Left) Grip(Node3D scene)
    {
        List<Vector3> faces = Skin(scene);
        var bones = scene.FindChildren("*", "Skeleton3D", true, false).Cast<Skeleton3D>().First();
        float Hand(string side) => new[] { "index", "middle", "ring", "pinky" }.Select(finger => new[] { 2, 3 }.Min(joint =>
        {
            Vector3 at = bones.GlobalTransform * bones.GetBoneGlobalPose(bones.FindBone($"DEF-f_{finger}_0{joint}_{side}")).Origin;
            float best = float.MaxValue;
            for (int i = 0; i < faces.Count; i += 3) best = Mathf.Min(best, Away(at, faces[i], faces[i + 1], faces[i + 2]));
            return best;
        })).Order().ElementAt(1);
        return (Hand("R"), Hand("L"));
    }

    /// <summary>Noktanın üçgene uzaklığı.</summary>
    private static float Away(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 normal = (b - a).Cross(c - a);
        if (normal.LengthSquared() > 1e-14f)
        {
            normal = normal.Normalized();
            Vector3 flat = p - normal * normal.Dot(p - a);
            if ((b - a).Cross(flat - a).Dot(normal) >= 0f && (c - b).Cross(flat - b).Dot(normal) >= 0f && (a - c).Cross(flat - c).Dot(normal) >= 0f) return p.DistanceTo(flat);
        }
        static float Edge(Vector3 p, Vector3 a, Vector3 b) => p.DistanceTo(Geometry3D.GetClosestPointToSegment(p, a, b));
        return Mathf.Min(Edge(p, a, b), Mathf.Min(Edge(p, b, c), Edge(p, c, a)));
    }

    /// <summary>Silahın bir noktasının ekrandaki yeri: orta 0, üst ve alt kenar 1 ve -1.</summary>
    private static Vector2 Seen(PlayerController player, Node3D scene, Vector3 point, float fov)
    {
        var body = (Node3D)scene.FindChild("govde", true, false);
        Vector3 view = player.Camera.GlobalTransform.AffineInverse() * (body.GlobalTransform * point);
        return new Vector2(view.X, view.Y) / -view.Z / Mathf.Tan(Mathf.DegToRad(fov / 2f));
    }

    /// <summary>Gözden, ortanın bu kadar altına bakan çizgi silaha çarpıyor mu?</summary>
    private static bool Blocked(PlayerController player, Node3D scene, float degrees)
    {
        Transform3D eye = player.Camera.GlobalTransform;
        Vector3 way = eye.Basis * new Vector3(0f, -Mathf.Sin(Mathf.DegToRad(degrees)), -Mathf.Cos(Mathf.DegToRad(degrees)));
        List<Vector3> faces = Skin(scene);
        for (int i = 0; i < faces.Count; i += 3)
            if (Geometry3D.RayIntersectsTriangle(eye.Origin, way, faces[i], faces[i + 1], faces[i + 2]).VariantType == Variant.Type.Vector3) return true;
        return false;
    }

    /// <summary>Bütün silahların kartları seçme ekranında sığıyor mu: yazılar kartın, kartlar ekranın içinde; hangi silah önerilirse önerilsin. Ekran boyları: --test=secme.</summary>
    private async Task Cards(Match match)
    {
        Hud hud = FindHud();
        GunPicker picker = hud.GetChildren().OfType<GunPicker>().Single();
        picker.Toggle(true);
        picker.Advise([.. new[] { WeaponKind.Rifle, WeaponKind.Shotgun, WeaponKind.Lmg }.Select(k => new GunTip(k, Words.Of("EN ÇOK İŞİNE YARAYAN")))]);
        await Ticks(10);
        Button[] cards = [.. picker.FindChildren("*", "Button", true, false).Cast<Button>().Where(b => b.IsVisibleInTree())];
        var screen = new Rect2(Vector2.Zero, hud.GetViewportRect().Size);
        float spare = cards.SelectMany(b => b.GetChildren().OfType<Label>().Select(l => (l.Text, l.GetThemeFont("font"), l.GetThemeFontSize("font_size"))).Append((b.Text, b.GetThemeFont("font"), b.GetThemeFontSize("font_size")))
            .Select(x => b.Size.X - x.Item2.GetStringSize(x.Item1, fontSize: x.Item3).X)).DefaultIfEmpty(-1f).Min();
        Check(cards.Length == picker.Cards.Count(c => c.Visible) + (picker.Tabs.Count > 1 ? picker.Tabs.Count : 0) + 3 + picker.Skins.Count && picker.CardOf(GameSettings.Weapon).IsVisibleInTree() && spare >= 4f && cards.All(b => screen.Encloses(b.GetGlobalRect())), $"seçme ekranı: eldeki silahın türü ve üç öneri sığıyor ({cards.Length} kart, en dar yerde {spare:0} piksel boşluk)");
        picker.Toggle(false);
    }

    // ---------------------------------------------------------------- Botlar

    private async Task Company()
    {
        SpeedUp(20);
        var (shots, kills, deaths) = (new int[Arsenal.All.Count], new int[Arsenal.All.Count], new int[Arsenal.All.Count]);
        var reach = new List<float>();
        int games = int.Parse(_args.GetValueOrDefault("mac", "4"));
        for (int game = 0; game < games; game++) // Bir maçta az silah denenir; birkaç maçın toplamına bakılır.
        {
            Match match = _main.StartMatch(new MatchSettings { TeamSize = 8, AllBots = true, TimeLimit = float.Parse(_args.GetValueOrDefault("sure", "90")) }, captureMouse: false);
            if (game == 0)
            {
                BotController[] bots = [.. match.Soldiers.SelectMany(s => s.GetChildren().OfType<BotController>())]; // Her huyun ayrı bir tercihi var.
                Dictionary<WeaponKind, int> picks = Enumerable.Range(0, 3200).Select(i => bots[i % bots.Length].PickGear().Main).GroupBy(k => k).ToDictionary(g => g.Key, g => g.Count());
                Check(Arsenal.Mains.All(w => picks.GetValueOrDefault(w.Kind) > 12) && picks.Count == Arsenal.Mains.Count, "botlar seçilebilen ana silahların hepsini alır: " + string.Join(", ", Arsenal.Mains.Select(w => $"{w.Name} %{picks.GetValueOrDefault(w.Kind) / 32f:0.0}")));
            }
            match.ShotFired += s =>
            {
                shots[(int)s.Kind]++;
                if (Arsenal.Of(s.Kind).Pellets > 1) reach.Add(match.Soldiers.Where(o => match.Hostile(o, s.Shooter)).Min(o => o.GlobalPosition.DistanceTo(s.From)));
            };
            match.Damaged += d =>
            {
                if (!d.Fatal || d.Attacker == d.Victim || d.Cause != DamageCause.Weapon) return;
                kills[(int)d.Kind]++;
                deaths[(int)d.Victim.Weapon.Kind]++;
            };
            ulong started = Time.GetTicksMsec();
            while (!match.Over && Time.GetTicksMsec() - started < 60_000) await Ticks(1);
        }
        GD.Print($"  {games} bot maçı (atış/öldürme/ölme): " + string.Join(", ", Arsenal.Mains.Select(w => $"{w.Name} {shots[(int)w.Kind]}/{kills[(int)w.Kind]}/{deaths[(int)w.Kind]}")));
        foreach (GunClass kind in new[] { GunClass.Rifle, GunClass.Sniper, GunClass.Smg, GunClass.Shotgun, GunClass.Lmg })
            Check(Arsenal.Mains.Where(w => w.Class == kind).Sum(w => kills[(int)w.Kind]) > 0, $"botlar bu türle ateş edip öldürüyor: {kind}");
        Check(Arsenal.Mains.Count(w => shots[(int)w.Kind] > 0) >= Math.Min(17, Arsenal.Mains.Count), $"maçlarda {Arsenal.Mains.Count(w => shots[(int)w.Kind] > 0)} ayrı ana silah ateşlendi");
        Check(reach.Count == 0 || reach.Max() < 32f, $"botlar pompalıyla uzağa atmıyor (en çok {(reach.Count > 0 ? reach.Max() : 0f):0} m)");
    }
}

file static class Handy
{
    /// <summary>Nesneye bir iş yaptırıp kendisini geri verir.</summary>
    public static T Also<T>(this T self, Action<T> work)
    {
        work(self);
        return self;
    }
}
