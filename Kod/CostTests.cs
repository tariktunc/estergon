using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Bilgisayarın o anki yükünden bağımsız sayılar: 8'e 8 maçın açılışı, kurduğu düğümler, belleği, sabit bir sahnede çizim çağrısı ve üçgen, silah
/// değişen kare. Eski ve yeni kod karşılaştırılırken "hiz" ve "yuk" ile birlikte okunur. Çizim sayıları için pencere ister.
///   --resolution 1600x900 --path . -- --test=sayim
/// </summary>
public partial class Tests
{
    private async Task Costs()
    {
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        async Task<double> Frame()
        {
            ulong start = Time.GetTicksUsec();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            return (Time.GetTicksUsec() - start) / 1000.0;
        }
        async Task<double> LongestOfThree() => Math.Max(await Frame(), Math.Max(await Frame(), await Frame()));
        async Task Collect() // Bırakılanlar sayılmasın.
        {
            for (int i = 0; i < 3; i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                await Frame();
            }
        }
        static double Now(Performance.Monitor what) => Performance.GetMonitor(what);

        GD.Print($"  oyun {Time.GetTicksMsec()} ms'de açıldı");
        await Collect();
        (double nodes, double memory) = (Now(Performance.Monitor.ObjectNodeCount), Now(Performance.Monitor.MemoryStatic));
        ulong opened = Time.GetTicksUsec();
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 8 }, captureMouse: false);
        double start = (Time.GetTicksUsec() - opened) / 1000.0;
        var first = new List<double>();
        for (int i = 0; i < 30; i++) first.Add(await Frame());
        GD.Print($"  açılış: maçın kurulması {start:0} ms, ilk 30 karenin en uzunu {first.Max():0} ms, toplam {start + first.Sum():0} ms");
        opened = Time.GetTicksUsec();
        match = _main.StartMatch(new MatchSettings { TeamSize = 8 }, captureMouse: false);
        GD.Print($"  ikinci maçın kurulması {(Time.GetTicksUsec() - opened) / 1000.0:0} ms");
        Silence(match);
        await Until(() => !match.Frozen, 6f);

        // Sabit sahne: on beş asker önümüzde sıralı, hepsinde aynı silah.
        Soldier me = match.LocalSoldier!;
        const float yaw = -Mathf.Pi / 2f;
        match.Teleport(me, Open, yaw);
        me.TakeMain(WeaponKind.Carbine, 30, 90);
        match.Player!.Scripted = new SoldierCommand { Yaw = yaw };
        Soldier[] others = [.. match.Soldiers.Where(s => s != me)];
        for (int i = 0; i < others.Length; i++)
        {
            match.Teleport(others[i], Open + new Vector3(5f + i / 5 * 3f, 0f, (i % 5 - 2) * 1.6f), 0f);
            others[i].TakeMain(WeaponKind.Carbine, 30, 90);
            others[i].Cmd = new SoldierCommand();
        }
        await Seconds(1.5f);
        await Collect();
        double calls = 0.0, faces = 0.0, objects = 0.0;
        for (int i = 0; i < 60; i++)
        {
            await Frame();
            calls += Now(Performance.Monitor.RenderTotalDrawCallsInFrame) / 60.0;
            faces += Now(Performance.Monitor.RenderTotalPrimitivesInFrame) / 60.0;
            objects += Now(Performance.Monitor.RenderTotalObjectsInFrame) / 60.0;
        }
        Node view = match.Player!.View;
        int held = view.FindChildren("*", "AnimationPlayer", true, false).Count - 1; // Biri bomba tutan ellerindir.
        GD.Print($"  düğüm: maçta {Now(Performance.Monitor.ObjectNodeCount) - nodes:0}, eldeki görünümde {view.FindChildren("*", "", true, false).Count} ({held} silah); nesne {Now(Performance.Monitor.ObjectCount):0}, kaynak {Now(Performance.Monitor.ObjectResourceCount):0}");
        GD.Print($"  bellek: {Now(Performance.Monitor.MemoryStatic) / 1048576.0:0.0} MB (maç {(Now(Performance.Monitor.MemoryStatic) - memory) / 1048576.0:0.0} MB), görüntü belleği {Now(Performance.Monitor.RenderVideoMemUsed) / 1048576.0:0} MB (doku {Now(Performance.Monitor.RenderTextureMemUsed) / 1048576.0:0} MB, ağ {Now(Performance.Monitor.RenderBufferMemUsed) / 1048576.0:0} MB)");
        GD.Print($"  sabit sahne: {calls:0} çizim çağrısı, {faces / 1000.0:0} bin üçgen, {objects:0} nesne");

        // Silah değişen kare: değişimden önceki ve sonraki üçer karenin en uzunu.
        var usual = new List<double>();
        var changed = new List<double>();
        WeaponKind[] mains = [WeaponKind.Smg, WeaponKind.Sniper, WeaponKind.Rifle, WeaponKind.Shotgun, WeaponKind.Lmg, WeaponKind.Carbine];
        for (int round = 0; round < 10; round++)
        foreach (WeaponKind kind in mains)
        {
            await Seconds(0.15f);
            usual.Add(await LongestOfThree());
            me.TakeMain(kind, 10, 30);
            changed.Add(await LongestOfThree());
        }
        usual.Sort();
        changed.Sort();
        GD.Print($"  silah değişimi: önceki kareler ortanca {usual[usual.Count / 2]:0.00} ms, değişen kareler ortanca {changed[changed.Count / 2]:0.00} ms, en uzun {usual[^1]:0.0} ve {changed[^1]:0.0} ms");
        Check(calls >= 0.0, "sayıldı");
    }
}
