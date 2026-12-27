using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>
/// Kare ölçeri: her karenin süresini paylarına ayırır, maçta 50 ms'yi aşan kareyi nedeniyle yazar, maç bitince özetler.
/// Yalnız ölçer, oyunun işleyişine dokunmaz. Kare başına birkaç saat okuması yapar; satır metni yalnız takılınca kurulur.
/// Kare, JournalPulse._Process'ten bir sonrakine kadardır: kod, temizlik, çizim, bekleme, sonra fizik ve ağ paketleri.
/// </summary>
public sealed class FrameMeter
{
    /// <summary>Bundan uzun kare takılmadır (sn) ve iki satır arası en az bu kadardır (sn).</summary>
    public const double Slow = 0.05, Gap = 5;

    /// <summary>Karenin payları. Çizim, dikey eşlemede ekranı beklemeyi de içerir; Fizik, oyunun fizik adımındaki kodunu da. Pencere simge durumundayken çizim olmaz, bekleme temizliğe yazılır.</summary>
    private enum Part { Code, Cleanup, Draw, Wait, Physics, Net }
    private static readonly string[] PartNames = ["kod", "temizlik", "çizim", "bekleme", "fizik", "ağ"];

    private static readonly Performance.Monitor[] Pipelines =
    [
        Performance.Monitor.PipelineCompilationsCanvas, Performance.Monitor.PipelineCompilationsMesh, Performance.Monitor.PipelineCompilationsSurface,
        Performance.Monitor.PipelineCompilationsDraw, Performance.Monitor.PipelineCompilationsSpecialization,
    ];
    private static readonly string[] PipelineNames = ["arayüz", "yükleme", "yüzey", "çizim", "arka plan"];

    /// <summary>Çöp toplama sayıları ve toplam duraklaması, derlenen pipeline sayıları.</summary>
    private struct Totals
    {
        public int Gc0, Gc1, Gc2;
        public double GcPause;
        public PipelineCounts Built;

        public static Totals Now()
        {
            var now = new Totals { Gc0 = GC.CollectionCount(0), Gc1 = GC.CollectionCount(1), Gc2 = GC.CollectionCount(2), GcPause = GC.GetTotalPauseDuration().TotalMilliseconds };
            for (int i = 0; i < Pipelines.Length; i++) now.Built[i] = (int)Performance.GetMonitor(Pipelines[i]);
            return now;
        }

        /// <summary>"çöp 1/0/0 (2.1 ms)  ·  pipeline 3 (çizim 3)"</summary>
        public readonly string Since(in Totals before)
        {
            string text = $"çöp {Gc0 - before.Gc0}/{Gc1 - before.Gc1}/{Gc2 - before.Gc2} ({Number(GcPause - before.GcPause)} ms)", kinds = "";
            int all = 0;
            for (int i = 0; i < Pipelines.Length; i++)
            {
                int built = Built[i] - before.Built[i];
                if (built == 0) continue;
                all += built;
                kinds += $"{(kinds.Length > 0 ? ", " : "")}{PipelineNames[i]} {built}";
            }
            return $"{text}  ·  derlenen pipeline {all}{(kinds.Length > 0 ? $" ({kinds})" : "")}";
        }
    }

    [System.Runtime.CompilerServices.InlineArray(5)]
    private struct PipelineCounts { private int _first; }

    // Süre dağılımı: 0,1 ms'lik 2000 göz ve daha uzunları için bir göz. Maç ne kadar sürerse sürsün büyümez.
    private const int Bins = 2000;
    private readonly int[] _count = new int[Bins + 1];
    private readonly double[] _sum = new double[Bins + 1];

    private readonly Action<string, string> _write;
    private readonly long[] _parts = new long[6], _worstParts = new long[6];
    private readonly int[] _blame = new int[6], _skippedBlame = new int[6];
    private long _mark;
    private Part _part = Part.Wait;
    private int _steps, _packets;
    private Totals _totals, _first, _end, _pace;
    private string _firstObjects = "", _lastObjects = "";
    private bool _matching;
    private int _frames, _slow, _skipped;
    private double _time, _worst, _skippedWorst, _sinceLine;

    /// <summary>write: tür ve metin alır (Journal.Add).</summary>
    public FrameMeter(Action<string, string> write)
    {
        _write = write;
        _mark = Stopwatch.GetTimestamp();
        _totals = _pace = Totals.Now();
    }

    // ---------------------------------------------------------------- Karenin içinden gelen işaretler

    /// <summary>Şu ana kadarki süre süren paya yazılır, sıradaki pay başlar.</summary>
    private void Turn(Part next)
    {
        long now = Stopwatch.GetTimestamp();
        _parts[(int)_part] += now - _mark;
        (_mark, _part) = (now, next);
    }

    public void PhysicsStep()
    {
        Turn(Part.Physics);
        _steps++;
    }

    /// <summary>Paketler fizikten sonra, _Process'ten hemen önce toplu okunur; ilki ağ payını başlatır.</summary>
    public void Packet()
    {
        _packets++;
        if (_part != Part.Net) Turn(Part.Net);
    }

    public void CodeEnded() => Turn(Part.Cleanup);
    public void DrawBegan() => Turn(Part.Draw);
    public void DrawEnded() => Turn(Part.Wait);

    // ---------------------------------------------------------------- Kare sonu

    /// <summary>Yeni kare başlıyor; biteni değerlendirir. counted: oynanan bir maç var, yükleme ya da duraklatma yok. where yalnız takılınca çağrılır.</summary>
    public void FrameEnded(double frame, bool counted, Func<string> where)
    {
        Turn(Part.Code);
        Totals now = Totals.Now();
        if (_matching && counted) Count(frame, now, where);
        _totals = now;
        Array.Clear(_parts);
        (_steps, _packets) = (0, 0);
    }

    private void Count(double frame, in Totals now, Func<string> where)
    {
        if (_frames == 0) (_first, _firstObjects) = (_totals, _lastObjects = Objects());
        _end = now;
        _frames++;
        _time += frame;
        _sinceLine += frame;
        int bin = Math.Clamp((int)(frame * 10_000), 0, Bins);
        _count[bin]++;
        _sum[bin] += frame;
        if (frame > _worst)
        {
            _worst = frame;
            _parts.CopyTo(_worstParts, 0);
        }
        if (frame <= Slow) return;
        _slow++;
        int blame = Largest(_parts);
        _blame[blame]++;
        if (_sinceLine < Gap)
        {
            _skipped++;
            _skippedBlame[blame]++;
            _skippedWorst = Math.Max(_skippedWorst, frame);
            return;
        }
        string text = $"{Number(frame * 1000)} ms kare, en çok {PartNames[blame]}: {Shares(_parts)}  ·  fizik adımı {_steps}, paket {_packets}  ·  {Engine.GetFramesPerSecond():0} FPS (maç ortalaması {_frames / _time:0})  ·  {now.Since(_totals)}  ·  {where()}  ·  {Objects()}";
        if (_skipped > 0) text += $"  ·  önceki satırdan beri {_skipped} takılma daha (en uzunu {Number(_skippedWorst * 1000)} ms; {Blames(_skippedBlame)})";
        _write("TAKILMA", text);
        ForgetSkipped();
        _sinceLine = 0;
    }

    private void ForgetSkipped()
    {
        (_skipped, _skippedWorst) = (0, 0);
        Array.Clear(_skippedBlame);
    }

    // ---------------------------------------------------------------- Maç

    public void MatchBegan()
    {
        _matching = true;
        (_frames, _slow, _time, _worst, _sinceLine) = (0, 0, 0, 0, Gap); // İlk takılma hemen yazılır.
        Array.Clear(_count);
        Array.Clear(_sum);
        Array.Clear(_blame);
        Array.Clear(_worstParts);
        ForgetSkipped();
    }

    /// <summary>Maç sürerken ara sıra çağrılır: özetteki son sayaçlar, maçın nesneleri silinmeden önce alınmış olur.</summary>
    public void KeepObjects() => _lastObjects = Objects();

    /// <summary>Maç bitti ya da yarıda bırakıldı: tek satır özet.</summary>
    public void MatchEnded(string map)
    {
        if (!_matching) return;
        _matching = false;
        if (_frames == 0) return;
        double low = LowTime();
        string text = $"Maç özeti ({map}): ortalama {_frames / _time:0} FPS, en kötü %1 {1 / low:0} FPS ({Number(low * 1000)} ms), {Slow * 1000:0} ms üstü {_slow} kare{(_slow > 0 ? $" ({Blames(_blame)})" : "")}, en uzun kare {Number(_worst * 1000)} ms ({Shares(_worstParts)})";
        _write("ÖZET", $"{text}  ·  {_frames} kare  ·  {_end.Since(_first)}  ·  başta {_firstObjects}  ·  sonda {_lastObjects}");
    }

    /// <summary>En uzun yüzde birlik karelerin ortalama süresi (sn).</summary>
    private double LowTime()
    {
        int wanted = Math.Max(1, _frames / 100), left = wanted;
        double time = 0;
        for (int i = Bins; i >= 0 && left > 0; i--)
        {
            if (_count[i] == 0) continue;
            int taken = Math.Min(left, _count[i]);
            time += _sum[i] / _count[i] * taken;
            left -= taken;
        }
        return time / wanted;
    }

    // ---------------------------------------------------------------- Metin

    /// <summary>30 saniyelik DURUM satırının eki: son satırdan beri çöp ve pipeline, şu anki nesne sayaçları.</summary>
    public string Pace()
    {
        string text = $"{_totals.Since(_pace)}  ·  {Objects()}";
        _pace = _totals;
        return text;
    }

    /// <summary>Nesne sayaçları. Sahipsiz düğüm ve Godot belleği yayımlanan pakette ölçülmez (hep 0 okunur), orada yazılmaz.</summary>
    public static string Objects()
    {
        static double Of(Performance.Monitor monitor) => Performance.GetMonitor(monitor);
        string text = $"nesne {Of(Performance.Monitor.ObjectCount):0}, düğüm {Of(Performance.Monitor.ObjectNodeCount):0}, kaynak {Of(Performance.Monitor.ObjectResourceCount):0}";
        if (OS.IsDebugBuild()) text += $", sahipsiz düğüm {Of(Performance.Monitor.ObjectOrphanNodeCount):0}";
        double memory = Of(Performance.Monitor.MemoryStatic) / (1024 * 1024);
        return memory > 0 ? $"{text}, Godot belleği {memory:0} MB" : text;
    }

    private static int Largest(long[] parts) => Array.IndexOf(parts, parts.Max());
    private static string Shares(long[] parts) => string.Join(", ", parts.Select((ticks, i) => $"{PartNames[i]} {Number(ticks * 1000.0 / Stopwatch.Frequency)}"));
    private static string Blames(int[] counts) => string.Join(", ", counts.Select((n, i) => (n, i)).Where(p => p.n > 0).OrderByDescending(p => p.n).Select(p => $"{PartNames[p.i]} {p.n}"));
    private static string Number(double ms) => ms.ToString(ms < 10 ? "0.0" : "0", CultureInfo.InvariantCulture);
}

/// <summary>Karenin sonundaki işaret: bütün düğümlerin _Process'i bitti.</summary>
public partial class FrameCloser : Node
{
    private readonly FrameMeter? _meter;

    public FrameCloser() { }
    public FrameCloser(FrameMeter meter) => _meter = meter;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        ProcessPriority = int.MaxValue;
    }

    public override void _Process(double delta) => _meter?.CodeEnded();
}
