using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// "kare": altı sabit noktada gerçek kare hızı. Önce ilk atışın, ilk bombanın ve ilk ölümün karesi, sonra seçeneksiz hâl, <see cref="Tuning"/>
/// seçenekleri tek tek, hepsi birlikte ve yeniden seçeneksiz hâl ölçülür (ilk ve son satırın farkı ölçümün oynamasıdır). Sonuç CSV olur.
/// Pencere ister; --kuru=1 ile pencere açmadan yalnız akışı dener. --bolum=ilk yalnız ilk atış, bomba ve ölümü ölçer.
/// Seçenekler ölçülürken maç durur ki her satır aynı görüntüyü çizsin; "mac" satırları botlar savaşırken alınır.
/// </summary>
public partial class Tests
{
    private static readonly (string Name, Performance.Monitor Counter)[] Pipelines =
    [
        ("canvas", Performance.Monitor.PipelineCompilationsCanvas), ("mesh", Performance.Monitor.PipelineCompilationsMesh), ("surface", Performance.Monitor.PipelineCompilationsSurface),
        ("draw", Performance.Monitor.PipelineCompilationsDraw), ("specialization", Performance.Monitor.PipelineCompilationsSpecialization),
    ];

    private readonly record struct Timing(double Whole, double Card, double Draw);

    private async Task Frames()
    {
        bool dry = _args.ContainsKey("kuru"), firstOnly = _args.GetValueOrDefault("bolum") == "ilk";
        float settle = dry ? 0f : 0.4f, span = dry ? 0f : 1.3f;
        string file = _args.GetValueOrDefault("csv", "");
        var given = Tuning.All.Select(o => o.Name).Where(Tuning.On).ToArray();
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = 0;
        Rid view = GetViewport().GetViewportRid();
        RenderingServer.ViewportSetMeasureRenderTime(view, true);
        var lines = new List<string>();
        void Line(params object[] cells)
        {
            string line = string.Join(';', cells.Select(c => c is double d ? d.ToString("0.00", CultureInfo.InvariantCulture) : c.ToString()));
            lines.Add(line);
            GD.Print(line);
        }

        async Task<Timing> Next(ulong since)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            return new Timing((Time.GetTicksUsec() - since) / 1000.0, RenderingServer.ViewportGetMeasuredRenderTimeGpu(view), RenderingServer.ViewportGetMeasuredRenderTimeCpu(view) + RenderingServer.GetFrameSetupTimeCpu());
        }
        async Task<List<Timing>> Record(float seconds, int least)
        {
            var frames = new List<Timing>();
            ulong previous = Time.GetTicksUsec(), until = previous + (ulong)(seconds * 1e6f);
            while (frames.Count < least || Time.GetTicksUsec() < until)
            {
                frames.Add(await Next(previous));
                previous = Time.GetTicksUsec();
            }
            return frames;
        }
        double[] Compiled() => [.. Pipelines.Select(p => Performance.GetMonitor(p.Counter))];

        ulong began = Time.GetTicksMsec();
        Vector2I size = GetWindow().Size;
        Line("# pencere", $"{size.X}x{size.Y}", "kalite", TownLight.Quality, "ekran kartı", RenderingServer.GetVideoAdapterName(), "açılıştaki seçenekler", given.Length == 0 ? "yok" : string.Join('+', given));

        // İlk atış, ilk bomba, ilk ölüm: 8v8, botlar durur.
        double[] atStart = Compiled();
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 8 }, captureMouse: false);
        Silence(match);
        Soldier me = match.LocalSoldier!, enemy = match.Soldiers.First(s => s.Team != me.Team);
        const float east = -Mathf.Pi / 2f;
        me.Spawn(Open, east);
        enemy.Spawn(Open + new Vector3(6f, 0f, 0.8f), -east);
        match.Player!.OnSpawn(east);
        match.Player.Scripted = new SoldierCommand { Yaw = east };
        await Until(() => !match.Frozen && !me.Protected && !enemy.Protected, 10f);
        await Record(settle, 5);

        Line(["olay", "sıradan kare ms", "en uzun kare ms", .. Pipelines.Select(p => p.Name)]);
        async Task First(string name, Action act, Action? after = null)
        {
            double usual = (await Record(dry ? 0f : 0.3f, 5)).Select(f => f.Whole).Order().ElementAt(2);
            double[] before = Compiled();
            act();
            double longest = (await Record(dry ? 0.2f : 0.6f, 10)).Max(f => f.Whole);
            after?.Invoke();
            Line([name, usual, longest, .. Compiled().Zip(before, (now, then) => (object)(int)(now - then))]);
        }
        double[] ready = Compiled();
        Line(["mac kurulurken", 0.0, 0.0, .. ready.Zip(atStart, (now, then) => (object)(int)(now - then))]);
        int shots = match.Shots;
        await First("ilk atis", () => match.Player.Scripted = new SoldierCommand { Yaw = east, Pitch = -0.05f, Fire = true }, () => match.Player.Scripted = new SoldierCommand { Yaw = east });
        Check(match.Shots > shots, "ilk atış yapıldı");
        // Bomba başka dosyadadır (GrenadeEffects.Blast); olmayan sürümde atlanır.
        Node? bombs = match.FindChildren("*", "", true, false).FirstOrDefault(n => n.GetType().Name == "GrenadeEffects");
        if (bombs?.GetType().GetMethod("Blast", [typeof(Vector3)]) is { } blast) await First("ilk bomba", () => blast.Invoke(bombs, [Open + new Vector3(9f, 0f, 1f)]));
        else Line("ilk bomba", "bu sürümde yok");
        await First("ilk olum", () => match.ApplyDamage(me, enemy, 1000f, false));
        Check(!enemy.Alive, "ilk ölüm oldu");

        if (!firstOnly)
        {
            var camera = new Camera3D { Fov = GameSettings.CameraFov, Far = 400f, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
            AddChild(camera);
            camera.MakeCurrent();
            Line("secenek", "nokta", "ortalama FPS", "en yavas %1 FPS", "kare ms", "ekran karti ms", "cizim islemci ms", "goruntu bellegi MB", "cizim", "ucgen", "derlenen program");
            async Task Pass(string name)
            {
                var all = new List<Timing>();
                double[] before = Compiled();
                foreach ((string place, Vector3 eye, Vector3 look) in Views(_main.Map))
                {
                    camera.LookAtFromPosition(eye, look, Vector3.Up);
                    await Record(settle, 3);
                    double[] then = Compiled();
                    List<Timing> frames = await Record(span, 3);
                    all.AddRange(frames);
                    Row(name, place, frames, (int)Compiled().Zip(then, (a, b) => a - b).Sum());
                }
                Row(name, "hepsi", all, (int)Compiled().Zip(before, (a, b) => a - b).Sum());
            }
            void Row(string name, string place, List<Timing> frames, int compiled)
            {
                double mean = frames.Average(f => f.Whole), slow = frames.Select(f => f.Whole).OrderDescending().Take(Math.Max(1, frames.Count / 100)).Average();
                double Info(RenderingServer.RenderingInfo info) => RenderingServer.GetRenderingInfo(info);
                Line(name, place, 1000.0 / mean, 1000.0 / slow, mean, frames.Average(f => f.Card), frames.Average(f => f.Draw), Info(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576.0,
                    (long)Info(RenderingServer.RenderingInfo.TotalDrawCallsInFrame), (long)Info(RenderingServer.RenderingInfo.TotalPrimitivesInFrame), compiled);
            }

            foreach (Soldier soldier in match.Soldiers)
            foreach (BotController bot in soldier.GetChildren().OfType<BotController>()) bot.SetPhysicsProcess(true);
            Tuning.Set([]);
            await Pass("mac, yok");
            Tuning.Set(["hepsi"]);
            await Record(settle * 2f, 3);
            await Pass("mac, hepsi");
            GetTree().Paused = true;
            // Isınma yalnız maç kurulurken iş görür; onu iki ayrı açılışın "ilk" satırları karşılaştırır (olc.sh).
            foreach (string[] names in Tuning.All.Where(o => o.Name != "isinma").Select(o => new[] { o.Name }).Prepend([]).Append(["hepsi"]).Append([]))
            {
                Tuning.Set(names);
                await Record(settle * 2f, 3);
                await Pass(names.Length == 0 ? "yok" : names[0]);
            }
            GetTree().Paused = false;
            Tuning.Set(given);
            camera.QueueFree();
        }
        if (file.Length > 0)
        {
            File.WriteAllLines(file, lines, new System.Text.UTF8Encoding(true)); // Türkçe harfler tablo programında bozulmasın
            GD.Print($"yazıldı: {file}");
        }
        GD.Print($"süre {(Time.GetTicksMsec() - began) / 1000.0:0} sn");
    }
}
