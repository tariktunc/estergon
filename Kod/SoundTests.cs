using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>Oyunun sesleri (--test=ses). Ses kartı olmadan da karıştırılmış çıkış ölçülür: yön, uzaklık ve boğukluk gerçekten duyulana göre denetlenir.</summary>
public partial class Tests
{
    /// <summary>Çıkışta ölçülen ses: en gür 60 ms (dB), sol ve sağ kanal (dB), 1500 Hz üstünün payı.</summary>
    private readonly record struct Level(float Loud, float Left, float Right, float Sharp);

    private async Task Hear()
    {
        Recordings();

        Match match = _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false);
                Soldier me = match.LocalSoldier!, foe = match.Soldiers[1];
        PlayerController player = match.Player!;
        Silence(match);
        SpeedUp(8);
        await Until(() => !match.Frozen, 8f);
        SpeedUp(1);
        Unmarked(match); // Karakterin hızı adım sayısını değiştirir.

        var said = new List<(Soldier Who, AudioStream Sound)>();
        match.Effects.Sounded += (who, sound) => said.Add((who, sound));
        int Count(Soldier who, AudioStream sound) => said.Count(s => s.Who == who && s.Sound == sound);
        bool IsStep(AudioStream sound) => Sounds.Steps.Any(takes => takes.Contains(sound));

        async Task Put(Soldier soldier, Vector3 spot, float yaw)
        {
            match.Teleport(soldier, spot, yaw);
            if (soldier == me) player.Scripted = new SoldierCommand { Yaw = yaw };
            else soldier.Cmd = new SoldierCommand { Yaw = yaw };
            await Ticks(12);
        }

        // Hareket: ikisi de aynı sırayla yürür, zıplar, silah değiştirir.
        const float east = -Mathf.Pi / 2f;
        foreach (Soldier who in new[] { me, foe })
        {
            string name = who == me ? "kendi" : "rakip";
            void Order(SoldierCommand cmd) { if (who == me) player.Scripted = cmd; else who.Cmd = cmd; }
            await Put(who == me ? foe : me, match.Map.SpawnsOf(Team.Red)[0], 0f);
            await Put(who, Open, east);

            foreach ((string gait, SoldierCommand cmd, float least, float most) in new (string, SoldierCommand, float, float)[]
            {
                ("nişan alıp yürürken", new SoldierCommand { Yaw = east, Move = new Vector2(0f, -1f), Aim = true }, 1.8f, 2.7f),
                ("koşarken", new SoldierCommand { Yaw = east, Move = new Vector2(0f, -1f) }, 2.8f, 4.2f),
            })
            {
                await Put(who, Open, east);
                Order(cmd);
                await Ticks(15);
                said.Clear();
                await Ticks(120);
                AudioStream[] steps = [.. said.Where(s => s.Who == who && IsStep(s.Sound)).Select(s => s.Sound)];
                Check(steps.Length / 2f >= least && steps.Length / 2f <= most, $"{name}: {gait} saniyede {steps.Length / 2f:0.0} adım");
                Check(!steps.Zip(steps.Skip(1)).Any(pair => pair.First == pair.Second), $"{name}: aynı adım kaydı art arda çalmaz");
            }
            foreach ((string gait, SoldierCommand cmd) in new[] { ("eğilince", new SoldierCommand { Crouch = true }), ("sessiz ilerleyince", new SoldierCommand { Silent = true }) })
            {
                await Put(who, Open, east);
                Order(cmd with { Yaw = east, Move = new Vector2(0f, -1f) });
                await Ticks(20);
                said.Clear();
                await Ticks(100);
                Check(said.Any(s => s.Who == who && IsStep(s.Sound)) == (who == me), who == me ? $"kendi: {gait} adım çok hafif duyulur" : $"rakip: {gait} adımı duyulmaz");
            }

            // Sessiz ilerleyen de yere inerken ve ateş ederken duyulur.
            said.Clear();
            Order(new SoldierCommand { Yaw = east, Silent = true, Jump = true });
            await Ticks(4);
            Order(new SoldierCommand { Yaw = east, Silent = true });
            await Until(() => who.IsOnFloor(), 2f);
            await Ticks(3);
            Check(Count(who, Sounds.Land) == 1, $"{name}: sessiz ilerlerken de iniş duyulur");
            Order(new SoldierCommand { Yaw = east, Silent = true, Fire = true });
            await Ticks(3);
            Order(new SoldierCommand { Yaw = east });
            Check(Count(who, Sounds.ShotOf(who.Weapon.Kind)) >= 1, $"{name}: sessiz ilerlerken de atış duyulur");

            await Put(who, Open, east);
            said.Clear();
            Order(new SoldierCommand { Yaw = east, Jump = true });
            await Ticks(4);
            Order(new SoldierCommand { Yaw = east });
            Check(Count(who, Sounds.Jump) == 1 && Count(who, Sounds.Land) == 0, $"{name}: zıplama sesi hemen çalar");
            await Until(() => who.IsOnFloor(), 2f);
            await Ticks(3);
            Check(Count(who, Sounds.Jump) == 1 && Count(who, Sounds.Land) == 1, $"{name}: yere inince iniş sesi çalar");

            who.Weapon.Equip(WeaponKind.Carbine);
            await Ticks(3);
            foreach (WeaponKind kind in new[] { WeaponKind.Smg, WeaponKind.Sniper, WeaponKind.Rifle, WeaponKind.Shotgun, WeaponKind.Lmg, WeaponKind.Carbine })
            {
                said.Clear();
                who.Weapon.Equip(kind);
                await Ticks(3);
                Check(Count(who, Sounds.DrawOf(kind)) == 1, $"{name}: {Arsenal.Of(kind).Name} çekme sesi");
            }
            await Until(() => !who.Weapon.Reloading, 5f);
            Order(new SoldierCommand { Yaw = east, Fire = true });
            await Ticks(50);
            Order(new SoldierCommand { Yaw = east, Reload = true });
            said.Clear();
            await Ticks(30);
            Order(new SoldierCommand { Yaw = east });
            await Until(() => !who.Weapon.Reloading, 5f);
            Check(Count(who, Sounds.MagazineOutOf(WeaponKind.Carbine)) == 1 && Count(who, Sounds.MagazineInOf(WeaponKind.Carbine)) == 1, $"{name}: şarjör çıkarma ve takma sesi");

            who.Weapon.Equip(WeaponKind.Shotgun);
            await Ticks(60);
            for (int shot = 0; shot < 2; shot++)
            {
                Order(new SoldierCommand { Yaw = east, Fire = true });
                await Ticks(2);
                Order(new SoldierCommand { Yaw = east });
                await Ticks(60);
            }
            int left = who.Weapon.Magazine;
            said.Clear();
            Order(new SoldierCommand { Yaw = east, Reload = true });
            await Ticks(2);
            Order(new SoldierCommand { Yaw = east });
            await Until(() => !who.Weapon.Reloading, 6f);
            await Ticks(2);
            Check(left == 4 && Count(who, Sounds.ShellIn) == 2, $"{name}: pompalıya giren her fişek bir kez duyulur ({Count(who, Sounds.ShellIn)})");
            who.Weapon.Equip(WeaponKind.Carbine);
            await Ticks(50);
        }
        WeaponSpec[] voiced = [.. Arsenal.All.Where(w => w.Voice is null)];
        Check(voiced.Length == 8 && voiced.Select(w => Sounds.DrawOf(w.Kind)).Distinct().Count() == 8, "kendi kaydı olan sekiz silahın çekme sesi ayrı");
        Check(Arsenal.All.Where(w => w.Voice is not null).All(w => Arsenal.Of(w.Voice!.Value) is { Voice: null } lender && lender.Pellets > 1 == w.Pellets > 1), "ses ödünç alan silah kaydı olan, benzer bir silahtan alır");

        // Zemin
        AudioStream? StepAt(Vector3 spot)
        {
            foe.GlobalPosition = spot;
            said.Clear();
            match.Effects.Footstep(foe);
            return said.Count > 0 ? said[^1].Sound : null;
        }
        foreach ((string ground, float x, float y, float z, Footing kind) in Place.Grounds)
        {
            AudioStream? step = StepAt(new Vector3(x, y + 0.02f, z));
            int heard = Array.FindIndex(Sounds.Steps, takes => takes.Contains(step));
            Check(heard == (int)kind, $"{ground} ({x:0.#}, {z:0.#}): adım sesi {kind} (duyulan {(heard < 0 ? "yok" : ((Footing)heard).ToString())})");
        }
        Check(Place.Grounds.Select(g => g.Kind).Distinct().Count() == Sounds.Steps.Length, "haritada dört zemin sesi de var");

        // Duyulan: çıkışın kendisi ölçülür.
        using var tap = new AudioEffectCapture { BufferLength = 2f };
        AudioServer.AddBusEffect(0, tap);
        await Put(foe, Open + new Vector3(8f, 0f, 0f), 0f); // Üst üste binen askerleri fizik birbirinden fırlatır.
        await Put(me, Open, 0f);
        await Seconds(0.8f);
        foe.SetPhysicsProcess(false); // Rakip konduğu yerde ve hızda kalsın.
        async Task<Level> Out(Action play)
        {
            await Seconds(0.4f);
            tap.ClearBuffer();
            for (int i = 0; i < 3; i++) // Kayıtlar birbirinden farklı: üçünün ortalaması
            {
                play();
                await Seconds(0.35f);
            }
            return Measure(tap.GetBuffer(tap.GetFramesAvailable()), AudioServer.GetMixRate());
        }
        async Task<Level> From(Vector3 spot, float yaw, bool fast = true)
        {
            player.Scripted = new SoldierCommand { Yaw = yaw };
            foe.GlobalPosition = spot;
            foe.Velocity = new Vector3(0f, 0f, fast ? Soldier.RunSpeed : Soldier.AimSpeed);
            await Ticks(4);
            return await Out(() => match.Effects.Footstep(foe));
        }
        string Way() => Hearing.BusAt(match, foe.GlobalPosition + Vector3.Up);
        static float Facing(Vector3 way) => Mathf.Atan2(-way.X, -way.Z);

        Vector3 right = Open + new Vector3(8f, 0f, 0f);
        Level beside = await From(right, 0f), other = await From(right, Mathf.Pi), front = await From(right, east);
        Check(Way() == Hearing.Open, "öndeki ses açık yoldan gelir");
        Level back = await From(right, -east);
        Check(Way() == Hearing.Behind && back.Sharp < front.Sharp, $"arkadaki ses hafif boğuk: tizi {back.Sharp:0%}, önde {front.Sharp:0%}");
        Check(beside.Right - beside.Left is > 10f and < 25f, $"sağdaki adım sağ kulakta {beside.Right - beside.Left:0} dB daha güçlü");
        Check(other.Left - other.Right is > 10f and < 25f, $"soldaki adım sol kulakta {other.Left - other.Right:0} dB daha güçlü");
        Check(Mathf.Abs(front.Left - front.Right) < 1f && Mathf.Abs(back.Left - back.Right) < 1f, "öndeki ve arkadaki adım tam ortada");

        // Duvar arkası: gözün görmediği yakın bir köşe
        Vector3 hidden = match.Map.HotSpots.Where(spot => Hearing.BusAt(match, spot + Vector3.Up) == Hearing.Walled).OrderBy(spot => spot.DistanceTo(Open)).First();
        Level walled = await From(hidden, Facing(hidden - Open));
        Check(Way() == Hearing.Walled, "duvar arkasındaki ses boğuk yolu seçer");
        Level clear = await From(Open + new Vector3(hidden.DistanceTo(Open), 0f, 0f), east);
        Check(walled.Sharp < clear.Sharp * 0.6f && walled.Loud < clear.Loud && walled.Loud > -60f, $"{hidden.DistanceTo(Open):0} m'de duvar arkasındaki adım: tizi {walled.Sharp:0%} (açıkta {clear.Sharp:0%}), gürlüğü {walled.Loud:0} dB (açıkta {clear.Loud:0})");

        // Uzaklık: iki ucu birbirini gören, en az 40 m'lik bir sokak
        var space = match.GetWorld3D().DirectSpaceState;
        bool Sees(Vector3 a, Vector3 b) => new[] { 0.4f, 1f, 1.6f }.All(up => space.IntersectRay(PhysicsRayQueryParameters3D.Create(a + Vector3.Up * up, b + Vector3.Up * up, Layers.World)).Count == 0);
        (Vector3 near, Vector3 end) = Place.Street;
        Check(near.DistanceTo(end) > 40f && Sees(near, end), $"sokağın iki ucu birbirini görür ({near.DistanceTo(end):0.0} m)");
        Vector3 street = (end - near).Normalized();
        await Put(me, near, Facing(street));
        await Seconds(0.8f);
        Level[] walks = new Level[3], runs = new Level[3];
        float[] meters = [5f, 27f, 40f];
        for (int i = 0; i < 3; i++) (walks[i], runs[i]) = (await From(near + street * meters[i], Facing(street), false), await From(near + street * meters[i], Facing(street)));
        Check(Way() == Hearing.Open && walks[0].Loud > -52f && walks[1].Loud < -80f && walks[2].Loud < -80f, $"nişan alıp yürüyen rakip 5 m'de {walks[0].Loud:0} dB duyulur, 27 ve 40 m'de duyulmaz");
        Check(runs[0].Loud > runs[1].Loud + 8f && runs[1].Loud > walks[1].Loud && runs[2].Loud > -52f, $"koşan rakip 5 m'de {runs[0].Loud:0}, 27 m'de {runs[1].Loud:0}, 40 m'de {runs[2].Loud:0} dB");

        Level own = await Out(() => match.Effects.Footstep(me));
        Check(Mathf.Abs(own.Left - own.Right) < 0.5f && own.Loud is > -52f and < -38f, $"kendi adımın ortada ve kısık ({own.Loud:0} dB)");

        if (Skills.On) await SkillLevels(match, me, foe, near, street);

        // Ölünce dinleyici ölüm kamerasıdır.
        foe.GlobalPosition = near + street * 8f;
        await Until(() => !me.Protected, 5f);
        match.ApplyDamage(me, me, 500f, false); // Öldüren rakip olsaydı kamera ona dönerdi.
        await Until(() => !me.Alive, 3f);
        await Seconds(1.2f);
        Camera3D ear = me.GetViewport().GetCamera3D();
        Check(!me.Alive && ear == player.Camera && ear.Current, "ölünce dinleyici ölüm kamerası");
        Vector3 side = ear.GlobalBasis.X with { Y = 0f };
        foe.GlobalPosition = ear.GlobalPosition with { Y = 0.05f } + side.Normalized() * 5f;
        Level after = await Out(() => match.Effects.Slide(foe));
        Check(after.Right > after.Left + 8f, $"ölünce de yön doğru: kameranın sağındaki ses sağda ({after.Right - after.Left:0} dB)");

        AudioServer.RemoveBusEffect(0, AudioServer.GetBusEffectCount(0) - 1);
        foe.SetPhysicsProcess(true);
        _main.ShowMenu();
        await Seconds(0.3f);
    }

    /// <summary>
    /// Atışlar çıkışta ölçülür (--test=atissesi): ses hangi adımda başlıyor, adımların ne kadar üstünde, kırpılıyor mu, uzaktan duyuluyor mu?
    /// "--write-movie C:/...avi --fixed-fps 60" ile (pencereli) karışım kareyle eş yürür: başlama süresi milisaniyesine ölçülür, WAV'ı dinlenebilir.
    /// </summary>
    private async Task GunLevels()
    {
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false);
        Unmarked(match);
        Soldier me = match.LocalSoldier!, foe = match.Soldiers[1];
        PlayerController player = match.Player!;
        Silence(match);
        await Until(() => !match.Frozen, 8f);
        using var tap = new AudioEffectCapture { BufferLength = 3f };
        AudioServer.AddBusEffect(0, tap);
        bool exact = OS.HasFeature("movie");
        float rate = AudioServer.GetMixRate();
        (Vector3 near, Vector3 end) = Place.Street;
        Vector3 street = (end - near).Normalized();
        float ahead = Mathf.Atan2(-street.X, -street.Z), look = ahead;

        void Order(Soldier who, SoldierCommand cmd)
        {
            (cmd.Yaw, cmd.Pitch) = (look, cmd.Fire ? 1.2f : 0f); // Göğe ateş: isabet sesi karışmasın.
            if (who == me) player.Scripted = cmd;
            else who.Cmd = cmd;
        }
        bool Sounding(WeaponKind kind) => Sounds.ShotOf(kind) is { } bang && match.Effects.GetChildren().Any(c =>
            c is AudioStreamPlayer { Playing: true } flat && flat.Stream == bang || c is AudioStreamPlayer3D { Playing: true } voice && voice.Stream == bang);
        // Bilgisayar yavaşlayınca adımlar toplu atılır ama ses gerçek zamanda akar: adımlar kadar sesin de geçmesi beklenir.
        async Task Pass(int ticks, ulong since)
        {
            await Ticks(ticks);
            int due = (int)(((Engine.GetPhysicsFrames() - since) / 60f + 0.12f) * rate);
            for (int i = 0; !exact && i < 300 && tap.GetFramesAvailable() < due; i++) await Ticks(1);
        }
        async Task<(Level Out, float Peak, float Start)> Listen(int ticks, Func<Task> act)
        {
            tap.ClearBuffer();
            await Pass(30, Engine.GetPhysicsFrames()); // Önceki ses bitsin.
            tap.ClearBuffer();
            ulong began = Engine.GetPhysicsFrames();
            await act();
            await Pass(ticks, began);
            Vector2[] frames = tap.GetBuffer(tap.GetFramesAvailable());
            static float Top(Vector2 f) => Mathf.Max(Mathf.Abs(f.X), Mathf.Abs(f.Y));
            float peak = frames.Length == 0 ? 0f : frames.Max(Top);
            return (Measure(frames, rate), Mathf.LinearToDb(Mathf.Max(peak, 1e-6f)), Array.FindIndex(frames, f => Top(f) > peak * 0.1f) / rate * 1000f);
        }

        // Hareket sesleri
        match.Teleport(foe, end, ahead);
        async Task<float> Own(SoldierCommand cmd)
        {
            match.Teleport(me, near + street, ahead);
            float loud = (await Listen(55, async () => { Order(me, cmd); await Ticks(1); })).Out.Loud;
            Order(me, default);
            return loud;
        }
        var forward = new Vector2(0f, -1f);
        float run = await Own(new SoldierCommand { Move = forward }), quiet = await Own(new SoldierCommand { Move = forward, Silent = true });
        float jump = await Own(new SoldierCommand { Jump = true }), slide = await Own(new SoldierCommand { Move = forward, Slide = true });
        GD.Print($"  kendi koşun {run:0.0}, sessiz ilerlemen {quiet:0.0}, zıplayıp inişin {jump:0.0}, kayman {slide:0.0} dB");
        float loudest = new[] { run, quiet, jump, slide }.Max();

        match.Teleport(me, near, ahead);
        foe.SetPhysicsProcess(false);
        float[] meters = [5f, 10f, 20f, 40f], steps = new float[meters.Length];
        for (int i = 0; i < meters.Length; i++)
        {
            (foe.GlobalPosition, foe.Velocity) = (near + street * meters[i], street * Soldier.RunSpeed);
            steps[i] = (await Listen(1, async () => { for (int k = 0; k < 3; k++) { match.Effects.Footstep(foe); await Ticks(20); } })).Out.Loud;
        }
        foe.SetPhysicsProcess(true);
        GD.Print($"  rakibin koşusu {string.Join(", ", meters.Zip(steps).Select(m => $"{m.First:0} m'de {m.Second:0.0}"))} dB");
        Check(steps[0] > run + 5f && steps[1] > run + 3f, "yakındaki rakibin adımı kendi adımının altında kalmaz");

        float quietest = 0f, nearest = -120f, hushed = 0f;
        foreach (WeaponSpec gun in Arsenal.All.Where(g => !g.Melee))
        {
            int first = -1;
            async Task<(Level Out, float Peak, float Start)> Fire(Soldier who, int hold)
            {
                first = -1;
                return await Listen(25, async () =>
                {
                    Order(who, new SoldierCommand { Fire = true });
                    for (int i = 1; i <= Math.Max(hold, 6); i++)
                    {
                        await Ticks(1);
                        if (first < 0 && Sounding(gun.Kind)) first = i;
                        if (i == hold) Order(who, default);
                    }
                });
            }
            match.Teleport(foe, near + street * 10f, ahead);
            me.Weapon.Equip(gun.Kind);
            foe.Weapon.Equip(gun.Kind);
            await Ticks(20);
            var own = await Fire(me, 1);
            int mine = first;
            var close = await Fire(foe, 1);
            int theirs = first;
            var burst = await Fire(me, 50);
            match.Teleport(foe, near + street * 40f, ahead);
            foe.Weapon.Equip(gun.Kind); // Işınlanan bot kendine yeni silah seçer.
            await Ticks(Math.Max(20, (int)(gun.FireInterval * 40f)));
            var far = await Fire(foe, 1);
            float lead = Enumerable.Range(0, 6).Max(_ => Lead(Sounds.ShotOf(gun.Kind), rate));
            GD.Print($"  {gun.Name}: tek {own.Out.Loud:0.0} (tepe {own.Peak:0.0}), seri {burst.Out.Loud:0.0} (tepe {burst.Peak:0.0}), rakip 10 m'de {close.Out.Loud:0.0}, 40 m'de {far.Out.Loud:0.0} dB; kaydın başında {lead:0} ms sessizlik{(exact ? $", çıkışta {own.Start:0} ve {close.Start:0} ms" : "")}");
            Check(mine is 1 or 2 && theirs is 1 or 2 && lead < 12f && (!exact || own.Start < 45f && close.Start < 45f), $"{gun.Name}: ses ateşle birlikte başlar (kendi {mine}., rakip {theirs}. adım)");
            if (gun.Carry < 1f)
            {
                Check(own.Out.Loud > loudest + 10f, $"{gun.Name}: susturuculu da olsa kendi atışın hareket seslerinden {own.Out.Loud - loudest:0} dB gür");
                Check(close.Out.Loud > steps[1] && close.Out.Loud < hushed - 6f, $"{gun.Name}: 10 m'de duyulur ama öbür silahlardan çok hafif ({close.Out.Loud:0} dB)");
                Check(far.Out.Loud < close.Out.Loud - 10f && far.Out.Loud < -40f, $"{gun.Name}: 40 m'de güçlükle seçilir ({far.Out.Loud:0} dB)");
            }
            else
            {
                Check(own.Out.Loud > loudest + 20f, $"{gun.Name}: kendi atışın kendi hareket seslerinden {own.Out.Loud - loudest:0} dB gür");
                (quietest, nearest, hushed) = (Mathf.Min(quietest, own.Out.Loud), Mathf.Max(nearest, close.Out.Loud), Mathf.Min(hushed, close.Out.Loud));
                Check(close.Out.Loud > steps[1] + 6f, $"{gun.Name}: 10 m'deki rakibin atışı adımının çok üstünde");
                Check(far.Out.Loud > -32f, $"{gun.Name}: 40 m'deki atış seçilir ({far.Out.Loud:0} dB)");
            }
            Check(own.Peak < -0.3f && burst.Peak < -0.3f, $"{gun.Name}: ses kırpılmaz (tepe {burst.Peak:0.0} dB)");

            // Konuğun yolu: atış, oda sahibinin paketinden gelir.
            var packet = new Snapshot { Time = double.NegativeInfinity };
            packet.Shots.Add(new Snapshot.Shot((byte)foe.Id, foe.EyePosition, foe.EyePosition + Vector3.Up * 50f, Vector3.Up, false, gun.Kind));
            await Until(() => !Sounding(gun.Kind), 3f);
            match.ShowSnapshot(Snapshot.Read(packet.Write()));
            await Ticks(2);
            Check(Sounding(gun.Kind), $"{gun.Name}: ağdan gelen atış da duyulur");
        }

        Check(quietest > nearest, $"en hafif silahın bile ({quietest:0.0} dB) 10 m'deki en gür silahtan ({nearest:0.0} dB) baskın");

        look = ahead + Mathf.Pi / 2f; // Sokağa yan dön: rakip sağda kalır.
        match.Teleport(foe, near + street * 10f, look);
        match.Teleport(me, near, look);
        Order(me, default);
        foe.Weapon.Equip(WeaponKind.Carbine);
        await Ticks(50);
        Level side = (await Listen(25, async () => { Order(foe, new SoldierCommand { Fire = true }); await Ticks(1); Order(foe, default); })).Out;
        Check(side.Right > side.Left + 8f, $"sağdaki rakibin atışı sağ kulakta {side.Right - side.Left:0} dB güçlü");

        AudioServer.RemoveBusEffect(0, AudioServer.GetBusEffectCount(0) - 1);
        _main.ShowMenu();
        await Seconds(0.3f);
    }

    /// <summary>Kaydın başındaki sessizlik (ms): çıkışa gitmeden, kayıttan okunur.</summary>
    private static float Lead(AudioStream? stream, float rate)
    {
        if (stream?.InstantiatePlayback() is not { } play) return float.PositiveInfinity;
        using (play)
        {
            play.Start();
            Vector2[] frames = play.MixAudio(1f, (int)(rate * 0.1f));
            return Array.FindIndex(frames, f => Mathf.Abs(f.X) > 0.1f) is var first and >= 0 ? first / rate * 1000f : float.PositiveInfinity;
        }
    }

    /// <summary>Her kayıt yükleniyor mu; tek kanallı, sessiz başlamayan ve gürlüğü dengeli mi?</summary>
    private void Recordings()
    {
        string[] files = [.. Sounds.Files.Where(file => file.Contains("/ses/"))];
        AudioStream?[] streams = [.. files.Select(file => ResourceLoader.Exists(file) ? GD.Load<AudioStream>(file) : null)];
        Check(files.Length > 60 && streams.All(s => s is not null && s.GetLength() > 0.15), $"{files.Length} kaydın hepsi yükleniyor");
        Check(streams.OfType<AudioStreamWav>().All(s => !s.Stereo && s.LoopMode == AudioStreamWav.LoopModeEnum.Disabled), "kısa kayıtlar tek kanallı ve başa sarmaz");
        var named = typeof(Sounds).GetProperties().Where(p => typeof(AudioStream).IsAssignableFrom(p.PropertyType)).ToArray();
        Check(named.All(p => p.GetValue(null) is not null), $"adı olan {named.Length} ses de hazır");
        Check(Sounds.Steps.Length == Enum.GetValues<Footing>().Length && Sounds.Steps.All(takes => takes.Distinct().Count() >= 6), "her zeminin en az altı ayrı adımı var");
        AudioStream?[] shots = [.. Arsenal.All.Select(w => Sounds.ShotOf(w.Kind))];
        Check(shots.All(s => s is not null) && shots.Distinct().Count() == 8, "her silahın ateş sesi var, sekiz ayrı kayıt"); // Bir kez üç silah boş sesle, sessiz çıktı.
        // Aynı kaydı paylaşanlar incelikleriyle ayrılır: yakın iki inceliği kulak ayıramaz.
        foreach (IGrouping<AudioStream, WeaponSpec> same in Arsenal.All.GroupBy(w => Sounds.ShotOf(w.Kind)))
        {
            WeaponSpec[] row = [.. same.OrderBy(w => w.Sound.Pitch)];
            float close = row.Zip(row.Skip(1)).Select(p => p.Second.Sound.Pitch / p.First.Sound.Pitch).DefaultIfEmpty(2f).Min();
            Check(close >= 1.05f, $"aynı kaydı kullananlar incelikle ayrılır: {string.Join(", ", row.Select(w => $"{w.Name} {w.Sound.Pitch:0.00}"))}");
        }
        Check(Sounds.FireLoop is AudioStreamOggVorbis { Loop: true } && Sounds.SmokeHiss is AudioStreamOggVorbis { Loop: false }, "yalnız ateş sesi başa sarar");
    }

    private static Level Measure(Vector2[] frames, float rate)
    {
        if (frames.Length == 0) return new Level(-120f, -120f, -120f, 0f);
        static float Db(double power) => (float)(10.0 * Math.Log10(Math.Max(power, 1e-12)));
        int window = (int)(rate * 0.06f);
        double left = 0, right = 0, high = 0, all = 0, sum = 0, best = 0, low = 0, low2 = 0;
        double k = 1.0 - Math.Exp(-Math.Tau * 1500.0 / rate);
        for (int i = 0; i < frames.Length; i++)
        {
            double l = frames[i].X, r = frames[i].Y, mono = l + r;
            (left, right) = (left + l * l, right + r * r);
            low += (mono - low) * k;
            low2 += (low - low2) * k;
            high += (mono - low2) * (mono - low2);
            all += mono * mono;
            sum += (l * l + r * r) * 0.5;
            if (i >= window) sum -= (frames[i - window].LengthSquared()) * 0.5;
            best = Math.Max(best, sum / window);
        }
        return new Level(Db(best), Db(left / frames.Length), Db(right / frames.Length), all > 0 ? (float)(high / all) : 0f);
    }
}
