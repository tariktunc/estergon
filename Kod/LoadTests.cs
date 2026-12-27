using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// İşlemci yükü: 8'e 8 maçta karenin süresi ve ayrılan bellek. Ekran kartını ölçmez (onu "hiz" ölçer).
///   --headless --fixed-fps 60 --path . -- --test=yuk --sure=20
/// Sabit adımda her kare bir oyun adımıdır, kareler beklemeden ardı ardına koşar.
/// </summary>
public partial class Tests
{
    private async Task Load()
    {
        float seconds = float.Parse(_args.GetValueOrDefault("sure", "20"));
        int size = int.Parse(_args.GetValueOrDefault("takim", "8"));
        GD.Seed(1);
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.Conquest, TeamSize = size }, captureMouse: false);
        await Until(() => !match.Frozen, 5f);
        await Ticks(600); // Botlar yayılsın, ilk derlemeler bitsin

        List<Node> models = [.. match.Soldiers.Select(s => (Node)s.Model)];
        List<Node> bots = [.. match.Soldiers.SelectMany(s => s.GetChildren().OfType<BotController>())];
        List<Node> hud = [.. _main.FindChildren("*", "", true, false).Where(n => n is Hud)];
        double all = await Stretch("hepsi", seconds);
        all = Math.Max(all, await Stretch("hepsi (2)", seconds));
        async Task Without(string name, List<Node> nodes)
        {
            foreach (Node node in nodes) node.ProcessMode = ProcessModeEnum.Disabled;
            await Stretch(name, seconds * 0.5f);
            foreach (Node node in nodes) node.ProcessMode = ProcessModeEnum.Inherit;
        }
        await Without("asker duruşları kapalı", models);
        await Without("göstergeler kapalı", hud);
        await Without("botlar kapalı", bots);
        Check(all < 8.0, $"işlemci bir kareye 8 ms'den az harcıyor ({all:0.00} ms)");
    }

    /// <summary>Verilen oyun süresi boyunca kareleri ölçer, ortalamayı döner.</summary>
    private async Task<double> Stretch(string name, float seconds)
    {
        GC.Collect();
        int young = GC.CollectionCount(0), old = GC.CollectionCount(2), count = (int)(seconds * 60f);
        var frames = new double[count];
        double pause = GC.GetTotalPauseDuration().TotalMilliseconds;
        long bytes = GC.GetTotalAllocatedBytes(true);
        TimeSpan busy = System.Environment.CpuUsage.TotalTime;
        ulong before = Time.GetTicksUsec();
        for (int i = 0; i < count; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            ulong now = Time.GetTicksUsec();
            frames[i] = (now - before) / 1000.0;
            before = now;
        }
        double worked = (System.Environment.CpuUsage.TotalTime - busy).TotalMilliseconds / count; // Bilgisayarda başka iş varken süreden daha güvenilirdir.
        bytes = GC.GetTotalAllocatedBytes(true) - bytes;
        pause = GC.GetTotalPauseDuration().TotalMilliseconds - pause;
        double average = frames.Average();
        Array.Sort(frames);
        // Ortanca, bilgisayarda başka iş varken de güvenilirdir; ortalama o işlerin beklettiği kareleri de sayar.
        GD.Print($"  {name}: işlemcide {worked:0.00} ms; kare ortanca {frames[count / 2]:0.00} ms, ortalama {average:0.00} ms, %99 {frames[(int)(count * 0.99)]:0.00} ms, en uzun {frames[^1]:0.0} ms; bellek kare başına {bytes / 1024.0 / count:0.0} KB; çöp toplama {GC.CollectionCount(0) - young} ({GC.CollectionCount(2) - old} büyük), toplam duruş {pause:0} ms");
        return average;
    }
}
