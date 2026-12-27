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
        Sounds.Build();
        Recordings();

        Match match = _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false);
        Soldier me = match.LocalSoldier!, foe = match.Soldiers[1];
        PlayerController player = match.Player!;
        Silence(match);
        SpeedUp(8);
        await Until(() => !match.Frozen, 8f);
        SpeedUp(1);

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
                ("yürürken", new SoldierCommand { Yaw = east, Move = new Vector2(0f, -1f) }, 2.4f, 3.6f),
                ("koşarken", new SoldierCommand { Yaw = east, Move = new Vector2(0f, -1f), Sprint = true }, 2.8f, 4.2f),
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
            await Put(who, Open, east);
            Order(new SoldierCommand { Yaw = east, Move = new Vector2(0f, -1f), Crouch = true });
            await Ticks(20);
            said.Clear();
            await Ticks(100);
            Check(said.Any(s => s.Who == who && IsStep(s.Sound)) == (who == me), who == me ? "kendi: eğilince adım çok hafif duyulur" : "rakip: eğilince adımı duyulmaz");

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
        Check(Arsenal.All.Select(w => Sounds.DrawOf(w.Kind)).Distinct().Count() == Arsenal.All.Count, "her silahın çekme sesi ayrı");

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
        async Task<Level> From(Vector3 spot, float yaw, bool sprint = true)
        {
            player.Scripted = new SoldierCommand { Yaw = yaw };
            foe.GlobalPosition = spot;
            foe.Velocity = new Vector3(0f, 0f, sprint ? Soldier.SprintSpeed : Soldier.RunSpeed);
            typeof(Soldier).GetProperty(nameof(Soldier.Sprinting))!.SetValue(foe, sprint);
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
        Check(Way() == Hearing.Open && walks[0].Loud > walks[1].Loud + 8f && walks[1].Loud > -52f && walks[2].Loud < -80f, $"yürüyen rakip 5 m'de {walks[0].Loud:0}, 27 m'de {walks[1].Loud:0} dB duyulur, 40 m'de duyulmaz");
        Check(runs[0].Loud > runs[1].Loud + 8f && runs[1].Loud > walks[1].Loud && runs[2].Loud > -52f, $"koşan rakip 5 m'de {runs[0].Loud:0}, 27 m'de {runs[1].Loud:0}, 40 m'de {runs[2].Loud:0} dB");

        Level own = await Out(() => match.Effects.Footstep(me));
        Check(Mathf.Abs(own.Left - own.Right) < 0.5f && own.Loud is > -44f and < -26f, $"kendi adımın ortada ve kısık ({own.Loud:0} dB)");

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
