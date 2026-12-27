using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Tepki süresi testleri: -- --test=tepki [--bolum=tik,seri,hedef,zipla,ag,bellek]
/// Tıklamalar ayrı bir iş parçacığından, gerçek farede olduğu gibi kareyle ilgisiz anlarda gelir. Aynı anda eski
/// yöntem de (tuşu fizik adımında yoklamak) izlenir; "önce" sayıları odur.
/// </summary>
public partial class Tests
{
    /// <summary>Tıklamayı, onu eski yöntemin ne zaman ve hangi bakışla göreceğini, bir de yeni atışı yazar.</summary>
    private partial class ClickWatch : Node
    {
        public sealed class Click
        {
            public double Time, Seen, Polled, Shot;
            public ulong Step; // Oyuna ulaştığı fizik adımı
            public float Yaw, OldYaw, NewYaw;
            public Vector3 Eye, OldEye, NewEye;
            public bool OldHit, NewHit;
            public bool Ready; // Basıldığında silahın bekleme süresi dolmuş muydu?
        }

        public required Match Match;
        public Soldier? Target;
        /// <summary>Sıradaki tıklamalar; olay, hangisi olduğunu Factor alanında taşır.</summary>
        public List<Click> Clicks = [];
        private Click? _now;
        private bool _down;
        private float _shownYaw;
        private Vector3 _shownEye;
        private ulong _lastShot, _shotBefore; // Son iki merminin fizik adımı

        public override void _Ready()
        {
            ProcessPhysicsPriority = ProcessPriority = 1; // Askerlerden sonra: eski atış, adımın hareketi bittikten sonra çıkıyordu.
            Match.ShotFired += OnShot;
        }

        public override void _ExitTree() => Match.ShotFired -= OnShot;

        public override void _Input(InputEvent @event)
        {
            if (@event is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } button || (int)button.Factor > Clicks.Count) return;
            // Atış bu olayın içinde, bu satırdan önce çıkmış olabilir; o zaman yeri hazırdır.
            _now = Clicks[(int)button.Factor - 1];
            (_now.Seen, _now.Step) = (Net.Now, Engine.GetPhysicsFrames());
            (_now.Yaw, _now.Eye) = (_shownYaw, _shownEye);
            ulong last = _early is null ? _lastShot : _shotBefore;
            _now.Ready = Engine.GetPhysicsFrames() - last > Match.LocalSoldier!.Weapon.Spec.FireInterval * 60f + 1f;
            if (_early is { } early) (_now.Shot, _now.NewYaw, _now.NewEye, _now.NewHit) = early;
            _early = null;
        }

        private (double, float, Vector3, bool)? _early;

        /// <summary>Oyuncunun ekranda gördüğü son görüntünün gözü ve bakışı.</summary>
        public override void _Process(double delta)
        {
            Transform3D shown = Match.Player!.Camera.GlobalTransform;
            (_shownYaw, _shownEye) = (Mathf.Atan2(shown.Basis.Z.X, shown.Basis.Z.Z), shown.Origin);
            _early = null;
        }

        public override void _PhysicsProcess(double delta)
        {
            bool down = Input.IsActionPressed("ates");
            Soldier me = Match.LocalSoldier!;
            if (down && !_down && _now is { Polled: 0.0 } click)
            {
                click.Polled = Net.Now;
                (click.OldYaw, click.OldEye) = (Match.Player!.Yaw, me.EyePosition);
                if (Target is not null) click.OldHit = Target.Meets(me.EyePosition, Match.Player.Yaw, Match.Player.Pitch);
            }
            _down = down;
        }

        private void OnShot(ShotInfo shot)
        {
            if (!shot.Shooter.IsLocal) return;
            (_shotBefore, _lastShot) = (_lastShot, Engine.GetPhysicsFrames());
            var made = (Net.Now, shot.Shooter.LastAim.X, shot.From, shot.Victim is not null);
            if (_now is { Shot: 0.0 } click) (click.Shot, click.NewYaw, click.NewEye, click.NewHit) = made;
            else _early = made;
        }
    }

    private static void Button(MouseButton button, bool down, int mark = 0) => Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = button, Pressed = down, Factor = mark == 0 ? 1e6f : mark });

    private async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

    private async Task Response()
    {
        string[] parts = _args.GetValueOrDefault("bolum", "tik,seri,hedef,zipla,ag,bellek").Split(',');
        if (parts.Contains("ag")) Losses();
        if (parts.Except(["ag"]).Any())
        {
            PlayerController.AlwaysListen = true;
            Match match = _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false);
            Silence(match);
            await Until(() => !match.Frozen, 5f);
            var watch = new ClickWatch { Match = match };
            AddChild(watch);
            if (parts.Contains("bellek")) await Memory(match);
            if (parts.Contains("tik")) await Clicks(match, watch);
            if (parts.Contains("hedef")) await MovingTarget(match, watch);
            if (parts.Contains("seri")) await Bursts(match);
            RemoveChild(watch);
            watch.QueueFree();
            if (parts.Contains("zipla")) await Hops(match);
            Engine.MaxFps = 0;
            PlayerController.AlwaysListen = false;
        }
    }

    private async Task Stand(Match match, WeaponKind kind, Vector3 place, float yaw)
    {
        Soldier me = match.LocalSoldier!;
        me.Main.Equip(kind);
        me.Spawn(place, yaw);
        match.Player!.OnSpawn(yaw);
        await Ticks(12);
    }

    // ---------------------------------------------------------------- Tıklamadan atışa geçen süre

    /// <summary>Yana yürüyüp dönerken rastgele anlarda kısa tıklamalar.</summary>
    private async Task Clicks(Match match, ClickWatch watch)
    {
        const int count = 36;
        PlayerController player = match.Player!;
        Soldier me = match.LocalSoldier!;
        GD.Print("  FPS | önce: orta / en çok ms, kaybolan, bakış ve göz hatası | sonra: orta / en çok ms, kaybolan, bakış ve göz hatası");
        foreach (int fps in new[] { 30, 60, 144 })
        {
            Engine.MaxFps = fps;
            await Stand(match, WeaponKind.Carbine, Open, -Mathf.Pi / 2f);
            List<ClickWatch.Click> clicks = watch.Clicks = Enumerable.Range(0, count).Select(_ => new ClickWatch.Click()).ToList();
            bool done = false;
            var hand = new Thread(() =>
            {
                var random = new Random(fps);
                for (int i = 0; i < count; i++)
                {
                    Thread.Sleep(random.Next(150, 175));
                    clicks[i].Time = Net.Now;
                    Button(MouseButton.Left, true, i + 1);
                    Thread.Sleep(random.Next(3, 28));
                    Button(MouseButton.Left, false);
                }
                Thread.Sleep(120);
                done = true;
            }) { IsBackground = true };
            hand.Start();
            float yaw = 0f;
            bool right = false;
            for (int frame = 0; frame < 5000 && !done; frame++)
            {
                await Frame();
                yaw += 2.5f * (float)GetProcessDeltaTime(); // Saniyede 143 derece dönüyor.
                player.Look(Mathf.Wrap(yaw, -Mathf.Pi, Mathf.Pi), 0.1f);
                if (me.Weapon.Magazine < 10) me.Weapon.Refill();
                if (frame % (fps / 2) == 0)
                {
                    Tap(right ? Key.D : Key.A, false);
                    right = !right;
                    Tap(right ? Key.D : Key.A, true);
                }
            }
            Tap(Key.A, false);
            Tap(Key.D, false);

            // Bilgisayar başka işlerle takılınca iki tıklama aynı kareye düşebilir; onlar ölçüme girmez. Tıklamalar en az 150 ms arayla yapılır.
            // Takılmada oyunun saati de durur: ikisinin arasında silahın bekleme süresi kadar adım atılmadıysa oyun ikisini tek basış sayar.
            List<ClickWatch.Click> all = clicks;
            float rest = Arsenal.Of(WeaponKind.Carbine).FireInterval * 60f + 1f;
            bool Close(int i) => i > 0 && i < all.Count && all[i].Seen > 0.0 && all[i].Step - all[i - 1].Step < rest;
            bool Crowded(int i) => Close(i) || Close(i + 1);
            clicks = all.Where((c, i) => c.Seen > 0.0 && c.Seen - c.Time < 0.09 && !Crowded(i)).ToList();
            for (int i = 0; i < all.Count; i++)
                if (all[i].Shot == 0.0 && all[i].Seen > 0.0)
                    GD.Print($"      mermisi görülmeyen {i + 1}. tıklama: {(all[i].Seen - all[i].Time) * 1000.0:0} ms geç geldi, öncekinden {(i > 0 ? (all[i].Seen - all[i - 1].Seen) * 1000.0 : 0.0):0} ms, sonrakinden {(i + 1 < all.Count ? (all[i + 1].Seen - all[i].Seen) * 1000.0 : 0.0):0} ms uzakta ({(i > 0 ? all[i].Step - all[i - 1].Step : 0)} ve {(i + 1 < all.Count ? all[i + 1].Step - all[i].Step : 0)} adım); silah {(all[i].Ready ? "hazır" : "hazır değil")}");
            string Row(Func<ClickWatch.Click, double> time, Func<ClickWatch.Click, float> look, Func<ClickWatch.Click, Vector3> eye)
            {
                List<ClickWatch.Click> heard = clicks.Where(c => time(c) > 0.0).ToList();
                double[] waits = heard.Select(c => (time(c) - c.Time) * 1000.0).Order().ToArray();
                return $"{waits.Average():0.0} / {waits[^1]:0.0}, {clicks.Count - heard.Count}/{clicks.Count}, {Mathf.RadToDeg(heard.Max(c => Mathf.Abs(Mathf.AngleDifference(look(c), c.Yaw)))):0.00}° {heard.Max(c => eye(c).DistanceTo(c.Eye)) * 100f:0.0} cm";
            }
            GD.Print($"  {fps,3} | {Row(c => c.Polled, c => c.OldYaw, c => c.OldEye)} | {Row(c => c.Shot, c => c.NewYaw, c => c.NewEye)}  (ölçülen {Engine.GetFramesPerSecond():0} FPS)");
            Check(clicks.All(c => c.Shot > 0.0), $"{fps} FPS: kısa tıklamaların hiçbiri kaybolmadı ({clicks.Count(c => c.Shot > 0.0)}/{clicks.Count})");
            List<ClickWatch.Click> both = clicks.Where(c => c.Polled > 0.0 && c.Shot > 0.0).ToList();
            GD.Print($"      ikisinin de duyduğu {both.Count} tıklamada mermi ortalama {both.Average(c => c.Polled - c.Shot) * 1000.0:0.0} ms, en çok {both.Max(c => c.Polled - c.Shot) * 1000.0:0.0} ms erken");
            // Takılan bilgisayarda iki tıklama silahın bekleme süresinden sık gelebilir; ikincisi silah hazır olunca çıkar.
            List<ClickWatch.Click> ready = clicks.Where(c => c.Ready).ToList();
            Check(ready.Count >= clicks.Count * 0.7f, $"{fps} FPS: tıklamaların çoğunda silah hazırdı ({ready.Count}/{clicks.Count})");
            Check(ready.All(c => c.Shot - c.Seen < 0.004), $"{fps} FPS: mermi tıklamanın işlendiği karede çıktı (en geç {ready.Max(c => c.Shot - c.Seen) * 1000.0:0.00} ms sonra)");
            Check(ready.All(c => Mathf.Abs(Mathf.AngleDifference(c.NewYaw, c.Yaw)) < 1e-4f && c.NewEye.DistanceTo(c.Eye) < 1e-3f), $"{fps} FPS: mermi tıklama anındaki gözden ve bakıştan çıktı");
        }
        Engine.MaxFps = 0;

        // Zıplama ve şarjör de iki adım arasında kaybolmaz: basış ve bırakış aynı karede gelir.
        await Stand(match, WeaponKind.Carbine, Open, -Mathf.Pi / 2f);
        int jumps = 0;
        for (int i = 0; i < 5; i++)
        {
            Tap(Key.Space, true);
            Tap(Key.Space, false);
            bool up = false;
            for (int tick = 0; tick < 60; tick++) // Takılan bilgisayarda basış birkaç adım geç işlenir.
            {
                await Ticks(1);
                up |= !me.IsOnFloor();
            }
            if (up) jumps++;
        }
        Check(jumps == 5, $"kısa zıplama basışları kaybolmadı ({jumps}/5)");
        Button(MouseButton.Left, true);
        Button(MouseButton.Left, false);
        await Ticks(12);
        Tap(Key.R, true);
        Tap(Key.R, false);
        await Ticks(4);
        Check(me.Weapon.Reloading, "kısa şarjör basışı kaybolmadı");
    }

    // ---------------------------------------------------------------- Hareketli hedef

    /// <summary>Yana koşan rakibin ekranda görünen kenarına nişan alınır; mermi görülen yere gitmeli.</summary>
    private async Task MovingTarget(Match match, ClickWatch watch)
    {
        PlayerController player = match.Player!;
        Soldier me = match.LocalSoldier!, enemy = match.Soldiers[1];
        foreach (int fps in new[] { 60, 144 })
        {
            Engine.MaxFps = fps;
            await Stand(match, WeaponKind.Sniper, Open, -Mathf.Pi / 2f);
            Button(MouseButton.Right, true);
            List<ClickWatch.Click> clicks = watch.Clicks = [];
            watch.Target = enemy;
            for (int shot = 0; shot < 24; shot++)
            {
                float side = shot % 2 == 0 ? 1f : -1f;
                me.Weapon.Refill();
                enemy.Spawn(Open + new Vector3(9f, 0f, 3.5f - side * 2f), Mathf.Pi / 2f);
                enemy.Cmd.Move = new Vector2(-side, 0f); // Batıya bakıyor: solu güney (+Z)
                await Ticks(20 + shot % 5);
                await Frame();
                await Frame();
                // Giden rakibin geride kalan kenarı: eski yöntem burayı sık kaçırırdı.
                Vector3 seen = enemy.GetGlobalTransformInterpolated().Origin, moving = enemy.Velocity.Normalized();
                Vector3 point = seen + Vector3.Up * 1.1f * Soldier.Scale - moving * (Soldier.Radius - 0.06f), to = point - player.Camera.GlobalPosition;
                player.Look(Mathf.Atan2(-to.X, -to.Z), Mathf.Atan2(to.Y, new Vector2(to.X, to.Z).Length()));
                clicks.Add(new ClickWatch.Click { Time = Net.Now });
                Button(MouseButton.Left, true, clicks.Count);
                await Ticks(3);
                Button(MouseButton.Left, false);
                await Frame(); // Bırakış işlenmeden silah doldurulursa ikinci mermi çıkar.
                await Frame();
                await Ticks(2);
            }
            enemy.Cmd = default;
            watch.Target = null;
            Button(MouseButton.Right, false);
            int old = clicks.Count(c => c.OldHit), now = clicks.Count(c => c.NewHit);
            GD.Print($"  {fps} FPS, yana koşan rakibin gövdesinin kenarı (6 cm içeriden): önce {old}/{clicks.Count}, sonra {now}/{clicks.Count} isabet");
            Check(now == clicks.Count, $"{fps} FPS: ekranda nişan alınan nokta vuruluyor");
        }
        Engine.MaxFps = 0;
        await Ticks(4);
    }

    // ---------------------------------------------------------------- Seri atış

    private async Task Bursts(Match match)
    {
        Soldier me = match.LocalSoldier!;
        var hits = new Dictionary<int, int[]>();
        foreach (int fps in new[] { 30, 60, 144 })
        {
            Engine.MaxFps = fps;
            var counts = new List<int>();
            foreach (WeaponKind kind in new[] { WeaponKind.Carbine, WeaponKind.Smg })
            {
                await Stand(match, kind, Open, -Mathf.Pi / 2f);
                int before = match.Shots, tick = 0;
                Button(MouseButton.Left, true);
                await Ticks(1);
                for (; tick < 90; tick++) await Ticks(1);
                Button(MouseButton.Left, false);
                await Ticks(6);
                counts.Add(match.Shots - before);
                Near(match.Shots - before, 91f / 60f / me.Weapon.Spec.FireInterval + 0.5f, 1.6f, $"{fps} FPS: {me.Weapon.Spec.Name}, basılı tutunca 1,5 saniyede mermi");
            }
            hits[fps] = [.. counts];

            // Çok hızlı tıklamak atış hızını aşırmaz.
            await Stand(match, WeaponKind.Carbine, Open, -Mathf.Pi / 2f);
            int first = match.Shots;
            for (int i = 0; i < 45; i++)
            {
                Button(MouseButton.Left, true);
                Button(MouseButton.Left, false);
                await Ticks(2);
            }
            await Ticks(8);
            float most = 98f / 60f / me.Weapon.Spec.FireInterval + 1f;
            Check(match.Shots - first <= most, $"{fps} FPS: saniyede 30 tıklama atış hızını aşırmıyor ({match.Shots - first} mermi, sınır {most:0.0})");

            // Bilgisayar takılırsa bir karede birçok adım atılır ve tuş istenenden uzun basılı kalır; öyle bir dokunuş sayılmaz, yinelenir.
            for (int attempt = 0; attempt < 20; attempt++)
            {
                me.Weapon.Refill();
                await Ticks(20);
                first = match.Shots;
                ulong pressed = Engine.GetPhysicsFrames();
                Button(MouseButton.Left, true);
                await Ticks(3);
                Button(MouseButton.Left, false);
                while (Input.IsMouseButtonPressed(MouseButton.Left)) await Frame();
                bool brief = (Engine.GetPhysicsFrames() - pressed) / 60f < me.Weapon.Spec.FireInterval;
                await Ticks(20);
                if (brief) break;
            }
            Check(match.Shots - first == 1, $"{fps} FPS: tek dokunuş tek mermi ({match.Shots - first})");
        }
        Check(hits.Values.All(c => Math.Abs(c[0] - hits[60][0]) <= 1 && Math.Abs(c[1] - hits[60][1]) <= 1), $"seri atışta mermi sayısı kare hızına bağlı değil ({string.Join("; ", hits.Select(h => $"{h.Key}: {string.Join("/", h.Value)}"))})");
        Engine.MaxFps = 0;
    }

    // ---------------------------------------------------------------- Zıplama

    private async Task Hops(Match match)
    {
        SpeedUp(6);
        Soldier me = match.LocalSoldier!;
        PlayerController player = match.Player!;
        const float east = -Mathf.Pi / 2f;
        // Sağa sola dönerek zıplamak 25 m boyunda, 7 m eninde düz yer ister; haritalarda bu yok, şehrin üstüne konur.
        var ground = new StaticBody3D { CollisionLayer = Layers.World, Position = new Vector3(0f, 80f, 0f) };
        ground.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(60f, 1f, 30f) }, Position = new Vector3(0f, -0.5f, 0f) });
        match.AddChild(ground);
        await Ticks(2);
        Vector3 start = new(-20f, 80.05f, 0f);
        match.Soldiers[1].Spawn(Open + new Vector3(-1f, 0f, 0f), east); // Hedef bölümünden kalan rakip yolda durmasın.
        float limit = Soldier.SprintSpeed * Soldier.HopLimit;

        async Task<(float Low, float High, int Hops)> Run(int ticks, Func<int, SoldierCommand> steer)
        {
            await Stand(match, WeaponKind.Carbine, start, east);
            player.Scripted = new SoldierCommand { Yaw = east, Move = new Vector2(0f, -1f), Sprint = true };
            await Ticks(16);
            float low = 99f, high = 0f;
            int hops = 0;
            bool floor = true;
            for (int i = 0; i < ticks; i++)
            {
                player.Scripted = steer(i);
                await Ticks(1);
                if (floor && !me.IsOnFloor()) hops++;
                floor = me.IsOnFloor();
                (low, high) = (Mathf.Min(low, me.HorizontalSpeed), Mathf.Max(high, me.HorizontalSpeed));
            }
            player.Scripted = new SoldierCommand { Yaw = east };
            await Ticks(50);
            return (low, high, hops);
        }

        var run = await Run(150, _ => new SoldierCommand { Yaw = east, Move = new Vector2(0f, -1f), Sprint = true, Jump = true });
        Check(run.Hops >= 3 && run.Low > Soldier.SprintSpeed - 0.05f, $"art arda {run.Hops} zıplamada hız düşmedi (en az {run.Low:0.00} m/sn, koşu {Soldier.SprintSpeed:0.00})");

        // Yana basıp o yöne dönerek hız kazanılır; sınır aşılmaz.
        SoldierCommand Weave(int i)
        {
            bool left = i / 24 % 2 == 1;
            float phase = i % 24 / 24f - 0.5f;
            return new SoldierCommand { Yaw = east + (left ? 1f : -1f) * phase * 1.3f, Move = new Vector2(left ? -0.7f : 0.7f, -0.7f), Sprint = true, Jump = true };
        }
        run = await Run(150, Weave);
        Check(run.High > Soldier.SprintSpeed + 0.3f && run.High <= limit + 0.02f, $"dönerek zıplayan en çok {run.High:0.00} m/sn'ye çıktı (sınır {limit:0.00}: koşunun %10 üstü)");
        Check(run.Low > Soldier.SprintSpeed - 0.4f, $"dönerek zıplarken hız korunuyor (en az {run.Low:0.00} m/sn)");

        // Zıplama tuşuna inmeden az önce ya da indikten az sonra basmak da sayılır.
        foreach (int late in new[] { -4, 3 })
        {
            await Stand(match, WeaponKind.Carbine, start, east);
            var forward = new SoldierCommand { Yaw = east, Move = new Vector2(0f, -1f), Sprint = true };
            player.Scripted = forward;
            await Ticks(16);
            player.Scripted = forward with { Jump = true };
            await Ticks(1);
            player.Scripted = forward;
            await Ticks(4);
            int air = 4;
            if (late < 0)
            {
                await Ticks(46 + late - air); // Zıplama yaklaşık 46 adım sürer.
                Check(!me.IsOnFloor(), "daha yere inmedi");
            }
            else
            {
                await Until(() => me.IsOnFloor(), 2f);
                await Ticks(late);
            }
            player.Scripted = forward with { Jump = true };
            await Ticks(1);
            player.Scripted = forward;
            await Ticks(10);
            Check(!me.IsOnFloor() && me.HorizontalSpeed > Soldier.SprintSpeed - 0.05f, late < 0 ? "inmeden 4 adım önce basılan zıplama sayıldı" : "indikten 3 adım sonra zıplarken hız korundu");
            await Ticks(50);
        }

        // Nişan alıp zıplayan hızlanamaz; zıplayınca nişan yine bozulur.
        run = await Run(60, i => Weave(i) with { Aim = true });
        Check(me.HorizontalSpeed < 0.1f, "durunca durur");
        player.Scripted = new SoldierCommand { Yaw = east, Jump = true };
        await Ticks(8);
        Check(me.Unsteady > 0.99f, "havada nişan bozulur");
        player.Scripted = new SoldierCommand { Yaw = east };
        await Until(() => me.IsOnFloor(), 2f);
        await Ticks(12);
        Check(me.Unsteady is > 0.3f and < 0.9f, $"inince nişan yavaşça oturur ({me.Unsteady:0.00})");
        player.Scripted = null;
        (Engine.PhysicsTicksPerSecond, Engine.TimeScale) = (60, 1);
        await Ticks(3);
    }

    // ---------------------------------------------------------------- Gecikme payı ve kayıp ölçümü (hesapla)

    private void Losses()
    {
        const double tickTime = 1.0 / 60.0;
        var random = new Random(5);
        double Gauss() => Math.Sqrt(-2.0 * Math.Log(1.0 - random.NextDouble())) * Math.Cos(Math.Tau * random.NextDouble());

        // Karşı taraf 7 m/sn ile düz koşuyor; paketler gecikmeli, düzensiz ve kayıplı geliyor.
        // slow: karşı bilgisayarda 40-90 ms süren karelerin payı; birikmiş fizik adımları o karenin sonunda birden koşar.
        (double Delay, double Worst, int Stalls, double Loss) Play(double jitter, double loss, double slow = 0.0)
        {
            var clock = new StreamClock();
            var steps = new StepClock();
            var buffer = new StateBuffer();
            var road = new PriorityQueue<(double Time, int Step), double>();
            double worst = 0.0, last = double.NaN, delay = 0.0, frame = 0.0;
            int stalls = 0, made = 0;
            for (int tick = 0; tick < 60 * 40; tick++)
            {
                double now = tick * tickTime;
                for (; frame < now + 1e-6; frame += slow > 0.0 && random.NextDouble() < slow ? 0.04 + 0.05 * random.NextDouble() : tickTime)
                    for (; made * tickTime < frame + 1e-6; made++)
                    {
                        steps.Step(frame, tickTime);
                        if (made % 2 == 0 && random.NextDouble() >= loss) road.Enqueue((steps.Time, made), frame + 0.06 + Math.Max(-0.05, Gauss() * jitter));
                    }
                while (road.TryPeek(out var sent, out double due) && due <= now)
                {
                    road.Dequeue();
                    clock.Observe(sent.Time, now, StreamClock.Order((ulong)sent.Step));
                    buffer.Add(sent.Time, new SoldierState { Position = new Vector3((float)(sent.Step * tickTime * 7.0), 0f, 0f), Velocity = new Vector2(7f, 0f) });
                }
                if (buffer.Empty) continue;
                double shown = buffer.Sample(clock.Advance(now, tickTime)).Position.X, step = shown - last;
                if (tick > 600)
                {
                    worst = Math.Max(worst, Math.Abs(step));
                    if (step < 0.04) stalls++;
                    delay += clock.Delay / (60 * 40 - 601);
                }
                last = shown;
            }
            return (delay * 1000.0, worst * 100.0, stalls, clock.Loss);
        }

        foreach ((string name, double jitter, double loss, double slow) in new[]
        {
            ("temiz bağlantı", 0.002, 0.0, 0.0), ("ev interneti", 0.004, 0.01, 0.0), ("düzensiz, %3 kayıp", 0.010, 0.03, 0.0), ("düzensiz, %5 kayıp", 0.010, 0.05, 0.0),
            ("karşı bilgisayar takılıyor", 0.004, 0.01, 0.05), ("takılıyor, %3 kayıp", 0.010, 0.03, 0.05),
        })
        {
            var seen = Play(jitter, loss, slow);
            GD.Print($"  {name}: gecikme payı {seen.Delay:0} ms; en büyük adım {seen.Worst:0.0} cm (düzgün adım 11,7), takılan kare {seen.Stalls}");
            Check(Math.Abs(seen.Loss - loss) < 0.05, $"{name}: ölçülen kayıp %{seen.Loss * 100.0:0}");
            Check(seen.Worst < 18.0 && seen.Stalls == 0, $"{name}: asker sıçramadan, takılmadan ilerliyor");
        }

        // Sırasını şaşıran paket yerine konur.
        var states = new StateBuffer();
        foreach (double t in new[] { 1.0, 1.1, 1.3, 1.2, 1.2 }) states.Add(t, new SoldierState { Position = new Vector3((float)(t * t), 0f, 0f) });
        Near(states.Sample(1.2).Position.X, 1.44f, 0.001f, "geç kalan paket yerine konur");
    }

    // ---------------------------------------------------------------- Bir atışın bedeli

    private async Task Memory(Match match)
    {
        Soldier me = match.LocalSoldier!;
        await Stand(match, WeaponKind.Carbine, Open, -Mathf.Pi / 2f);
        var times = new List<double>();
        var bytes = new List<long>();
        int nodes = 0;
        for (int i = 0; i < 24; i++)
        {
            await Ticks(8);
            if (i == 4) nodes = GetTree().GetNodeCount();
            long before = GC.GetAllocatedBytesForCurrentThread();
            ulong began = Time.GetTicksUsec();
            bool fired = me.FireNow(me.EyePosition, i * 0.26f, -0.3f);
            times.Add((Time.GetTicksUsec() - began) / 1000.0);
            bytes.Add(GC.GetAllocatedBytesForCurrentThread() - before);
            if (!fired) Check(false, "deneme atışı çıkmadı");
        }
        GD.Print($"  bir atışın bedeli: ilki {times[0]:0.00} ms, ikincisi {times[1]:0.00} ms, sonrakiler ortalama {times.Skip(4).Average():0.000} ms, {bytes.Skip(4).Average():0} bayt bellek");
        Check(GetTree().GetNodeCount() == nodes, "atışlar düğüm yaratmıyor");
    }
}
