using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Hata kaydı: user://kayit/estergon-kayit.txt. Oyunun adımları, hatalar ve donmalar buraya yazılır; oyuncu isterse gönderir,
/// kendiliğinden hiçbir yere gitmez. Yazan yalnız sıraya koyar, temizleme (Privacy) ve diske yazma arka plandadır.
/// Önceki dört oturum estergon-kayit-1…4.txt olarak kalır.
/// </summary>
public sealed class Journal : IDisposable
{
    public const string Name = "estergon-kayit";
    public const int Kept = 4;
    public const long MaxSize = 2 * 1024 * 1024;
    /// <summary>Dosyanın son satırında bu yoksa oyun düzgün kapanmamıştır.</summary>
    public const string Ending = "OTURUM DÜZGÜN KAPANDI";
    public const string Froze = "DONDU", Resumed = "SÜRDÜ";
    private const string Line = "\r\n", Carried = "  | ";
    private const int LongestText = 8000, LongestQueue = 5000, MostErrors = 300;

    private readonly record struct Entry(DateTime Time, string Kind, string Text, bool Hardware);
    private sealed class Repeat { public int Count, Written; public string Kind = "", Text = ""; }

    private readonly ConcurrentQueue<Entry> _queue = new();
    private readonly Dictionary<string, Repeat> _repeats = [];
    private readonly Queue<string> _recent = new();
    private readonly AutoResetEvent _wake = new(false);
    private readonly object _gate = new();
    private readonly FileStream _file, _claim;
    private readonly Thread _writer;
    private readonly JournalLogger _logger;
    private readonly long _max;
    private int _waiting, _dropped;
    private long _headEnd;
    private volatile bool _closed;

    /// <summary>Oyunun kaydı; testlerde ve klasöre yazılamıyorsa boştur.</summary>
    public static Journal? Current { get; set; }

    public string Path { get; }
    /// <summary>Bir önceki oturum çöktü, dondu ya da zorla mı kapatıldı?</summary>
    public bool Unclean { get; }

    // ---------------------------------------------------------------- Oyundan çağrılanlar

    /// <summary>Main'in tek çağrısı. Testlerde kayıt tutulmaz; --kayit=klasör verilirse oraya tutulur.</summary>
    public static void Start(Main main, bool testing)
    {
        const string key = "--kayit=";
        string? given = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(key))?[key.Length..];
        if (testing && given is null) return;
        try
        {
            Privacy.Folder(GameFolder.Files, "%OYUN%");
            Privacy.Folder(ProjectSettings.GlobalizePath("res://"), "%OYUN%");
            Privacy.Folder(ProjectSettings.GlobalizePath("user://"), "%VERİ%");
            main.AddChild(JournalPulse.Create(new Journal(given ?? ProjectSettings.GlobalizePath("user://kayit"), Machine.Describe()), main));
        }
        catch (Exception e) { GD.Print($"Hata kaydı açılamadı: {e.Message}"); }
    }

    /// <summary>Oyunda olan bir şeyi yazar.</summary>
    public static void Note(string text) => Current?.Add("OLAY", text);

    /// <summary>Menünün açtığı ekran; menü kapanınca "oyun".</summary>
    public static void Screen(string name) => JournalPulse.Current?.ShowScreen(name);

    /// <summary>Maç paketi okunuyor; karenin ağ payı buradan başlar.</summary>
    public static void Packet() => JournalPulse.Current?.Meter.Packet();

    /// <summary>Az sonra ana döngüyü bekletecek bir iş var (maç kurmak gibi); donma sayılmasın.</summary>
    public static void Busy() => JournalPulse.Current?.Watch.Busy();

    // ---------------------------------------------------------------- Kurulum ve kapanış

    public Journal(string folder, IEnumerable<string> machine, long maxSize = MaxSize)
    {
        _max = maxSize;
        Directory.CreateDirectory(folder);
        (_claim, int copy) = Claim(folder);
        // İkinci pencere, birincinin yazdığı dosyaya dokunmaz.
        Path = System.IO.Path.Combine(folder, copy == 0 ? $"{Name}.txt" : $"{Name}-pencere{copy + 1}.txt");
        try
        {
            string[]? last = Previous(Path);
            Unclean = last is not null;
            if (copy == 0) Rotate(folder);
            _file = new FileStream(Path, FileMode.Create, System.IO.FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete);
            _file.Write(Encoding.UTF8.Preamble);
            WriteHead(machine, last);
        }
        catch
        {
            _claim.Dispose();
            throw;
        }

        _logger = new JournalLogger(this);
        OS.AddLogger(_logger);
        AppDomain.CurrentDomain.UnhandledException += OnCrash;
        TaskScheduler.UnobservedTaskException += OnLostTask;
        _writer = new Thread(() =>
        {
            while (!_closed)
            {
                _wake.WaitOne(1000);
                Flush(false);
            }
        }) { Name = "Hata kaydı", IsBackground = true, Priority = ThreadPriority.BelowNormal };
        _writer.Start();
    }

    /// <summary>Aynı anda açık pencereler ayrı dosyaya yazar. Kilit dosyası oyun nasıl kapanırsa kapansın bırakılır.</summary>
    private static (FileStream, int) Claim(string folder)
    {
        for (int i = 0; ; i++)
        {
            try { return (new FileStream(System.IO.Path.Combine(folder, $"acik{i + 1}.tmp"), FileMode.OpenOrCreate, System.IO.FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose), i); }
            catch (IOException) when (i < 3) { }
        }
    }

    private static void Rotate(string folder)
    {
        string Old(int n) => System.IO.Path.Combine(folder, n == 0 ? $"{Name}.txt" : $"{Name}-{n}.txt");
        for (int n = Kept - 1; n >= 0; n--) if (File.Exists(Old(n))) File.Move(Old(n), Old(n + 1), true);
    }

    /// <summary>Önceki oturum düzgün kapanmadıysa son satırları; düzgün kapandıysa ya da önceki oturum yoksa null.</summary>
    private static string[]? Previous(string path)
    {
        const int most = 60;
        if (!File.Exists(path)) return null;
        using var file = new FileStream(path, FileMode.Open, System.IO.FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        file.Seek(-Math.Min(file.Length, 24_000), SeekOrigin.End);
        string[] lines = [.. new StreamReader(file).ReadToEnd().Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Length > 0 && !l.StartsWith(Carried))];
        if (lines.Length == 0 || lines[^1].Contains(Ending)) return null;
        lines = [.. lines.SkipWhile(l => l.Length < 3 || l[2] != ':')]; // Bilgisayar bilgisi bu dosyada da var.
        return lines[^Math.Min(most, lines.Length)..];
    }

    private void WriteHead(IEnumerable<string> machine, string[]? last)
    {
        var head = new List<string>
        {
            "ESTERGON HATA KAYDI",
            "Bu dosya yalnız bu bilgisayarda durur, kendiliğinden hiçbir yere gönderilmez.",
            "Kullanıcı adı, IP adresi, oda kodu, Epic kimliği ve oyuncu adı yazılmaz; yerlerinde %…% görünür.",
            "",
            $"Açılış       {DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture)}",
        };
        head.AddRange(machine);
        head.Add("");
        if (last is not null)
        {
            int froze = Array.FindLastIndex(last, l => l.Contains($"  {Froze}")), resumed = Array.FindLastIndex(last, l => l.Contains($"  {Resumed}"));
            head.Add(froze > resumed
                ? "ÖNCEKİ OTURUM DÜZGÜN KAPANMADI: oyun donmuştu ve o hâlde kapatıldı. Son satırları:"
                : "ÖNCEKİ OTURUM DÜZGÜN KAPANMADI: oyun çöktü, zorla kapatıldı ya da bilgisayar kapandı. Son satırları:");
            head.AddRange(last.Select(l => Carried + l));
            head.Add("");
        }
        _file.Write(Encoding.UTF8.GetBytes(string.Concat(head.Select(l => Privacy.Clean(l, hardware: true) + Line))));
        _file.Flush();
        _headEnd = Math.Min(_file.Length, _max / 4);
    }

    public void Dispose() => Close(clean: true);

    /// <summary>clean: false yalnız denemededir, çökmüş gibi kapanış satırı yazmaz.</summary>
    public void Close(bool clean)
    {
        if (_closed) return;
        OS.RemoveLogger(_logger);
        AppDomain.CurrentDomain.UnhandledException -= OnCrash;
        TaskScheduler.UnobservedTaskException -= OnLostTask;
        if (clean)
        {
            WriteRepeats();
            Add("KAPANIŞ", Ending);
        }
        _closed = true;
        _wake.Set();
        _writer.Join(2000);
        Flush(true);
        _file.Dispose();
        _claim.Dispose();
        if (Current == this) Current = null;
    }

    // ---------------------------------------------------------------- Satırlar

    /// <summary>Satırı sıraya koyar, hemen döner. urgent: bir saniye beklenmez.</summary>
    public void Add(string kind, string text, bool urgent = false, bool hardware = false)
    {
        if (_closed) return;
        if (Interlocked.Increment(ref _waiting) > LongestQueue)
        {
            Interlocked.Decrement(ref _waiting);
            Interlocked.Increment(ref _dropped);
            return;
        }
        if (text.Length > LongestText) text = text[..LongestText] + " …";
        _queue.Enqueue(new Entry(DateTime.Now, kind, text, hardware));
        if (kind is "OLAY" or "HATA")
            lock (_recent)
            {
                _recent.Enqueue($"{DateTime.Now:HH:mm:ss} {text.Split('\n', 2)[0].Trim()}");
                if (_recent.Count > 6) _recent.Dequeue();
            }
        if (urgent) _wake.Set();
    }

    /// <summary>Son olaylar; donma satırına eklenir.</summary>
    public string[] Recent { get { lock (_recent) return [.. _recent]; } }

    /// <summary>
    /// Hata, uyarı ya da çıktı. Aynısı yinelenince yeniden yazılmaz, sayılır: 10, 100, 1000… oldukça ve otuz saniyede bir sayısı yazılır.
    /// detail yalnız ilkinde çağrılır (yığın toplamak pahalıdır).
    /// </summary>
    public void AddOnce(string kind, string text, Func<string>? detail = null)
    {
        if (_closed) return;
        string key = kind + (kind == "ÇIKTI" ? text : Shape(text));
        int count;
        lock (_repeats)
        {
            if (!_repeats.TryGetValue(key, out Repeat? repeat))
            {
                if (_repeats.Count >= MostErrors) key = "çok";
                if (!_repeats.TryGetValue(key, out repeat)) _repeats[key] = repeat = new Repeat { Kind = kind, Text = key == "çok" ? "öteki iletiler" : First(text) };
            }
            count = ++repeat.Count;
            if (count == 1) repeat.Written = 1;
            else if (count is not (10 or 100 or 1000 or 10_000 or 100_000)) return;
            else repeat.Written = count;
            text = count == 1 ? text : $"{repeat.Text}  ·  {count}. kez";
        }
        if (count == 1 && detail is not null) text += detail();
        Add(kind, text, urgent: kind == "HATA");
    }

    /// <summary>Son yazılıştan beri artan yinelenmelerin toplamı.</summary>
    public void WriteRepeats()
    {
        (string Kind, string Text)[] grown;
        lock (_repeats)
        {
            grown = [.. _repeats.Values.Where(r => r.Count > r.Written).Select(r => (r.Kind, $"{r.Text}  ·  toplam {r.Count} kez"))];
            foreach (Repeat r in _repeats.Values) r.Written = r.Count;
        }
        foreach ((string kind, string text) in grown) Add(kind, text);
    }

    private static string First(string text)
    {
        text = text.Split('\n', 2)[0].Trim();
        return text.Length > 160 ? text[..160] + "…" : text;
    }

    /// <summary>Yalnız sayıları değişen iletiler (nesne numarası, süre) aynı hata sayılır.</summary>
    private static string Shape(string text)
    {
        var shape = new StringBuilder(Math.Min(text.Length, 400));
        foreach (char c in text.AsSpan(0, Math.Min(text.Length, 400)))
            if (!char.IsAsciiDigit(c)) shape.Append(c);
            else if (shape.Length == 0 || shape[^1] != '#') shape.Append('#');
        return shape.ToString();
    }

    private void OnCrash(object sender, UnhandledExceptionEventArgs args)
    {
        Add("HATA", $"Oyunu kapatan hata: {args.ExceptionObject}");
        Flush(true);
    }

    private void OnLostTask(object? sender, UnobservedTaskExceptionEventArgs args) => AddOnce("HATA", $"Arka plan işinde hata: {args.Exception.InnerException ?? args.Exception}");

    // ---------------------------------------------------------------- Dosya

    /// <summary>Sıradakileri dosyaya yazar. disk: bilgisayar birden kapansa da kaybolmasın diye diske işlenmesi beklenir.</summary>
    public void Flush(bool disk)
    {
        if (!Monitor.TryEnter(_gate, 2000)) return;
        try
        {
            if (!_file.CanWrite) return;
            var text = new StringBuilder();
            while (_queue.TryDequeue(out Entry entry))
            {
                Interlocked.Decrement(ref _waiting);
                text.Append(entry.Time.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture)).Append("  ").Append(entry.Kind.PadRight(8))
                    .Append(Privacy.Clean(entry.Text, entry.Hardware).TrimEnd().Replace("\r", "").Replace("\n", Line + "    ")).Append(Line);
                if (text.Length > _max / 8) Put(text);
            }
            if (Interlocked.Exchange(ref _dropped, 0) is > 0 and int dropped) text.Append($"… {dropped} satır çok hızlı geldiği için atlandı").Append(Line);
            Put(text);
            _file.Flush(disk);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ObjectDisposedException) { } // Disk dolu olabilir; oyun bundan etkilenmez.
        finally { Monitor.Exit(_gate); }
    }

    private void Put(StringBuilder text)
    {
        if (text.Length == 0) return;
        byte[] bytes = Encoding.UTF8.GetBytes(text.ToString());
        text.Clear();
        if (_file.Length + bytes.Length > _max) Shorten();
        _file.Seek(0, SeekOrigin.End);
        _file.Write(bytes);
    }

    /// <summary>Dosya dolunca baş bölüm ve son yarı kalır; donma ve çökme hep sondadır.</summary>
    private void Shorten()
    {
        var tail = new byte[Math.Min(_file.Length - _headEnd, _max / 2)];
        _file.Seek(-tail.Length, SeekOrigin.End);
        _file.ReadExactly(tail);
        int start = Array.IndexOf(tail, (byte)'\n') + 1;
        _file.SetLength(_headEnd);
        _file.Seek(0, SeekOrigin.End);
        _file.Write(Encoding.UTF8.GetBytes($"{Line}… dosya büyüdüğü için aradaki eski satırlar silindi …{Line}"));
        _file.Write(tail, start, tail.Length - start);
    }

    /// <summary>Panoya kopyalanacak metin: hepsi, çok uzunsa başı ve son bölümü.</summary>
    public string Text(int longest = 60_000)
    {
        Flush(true);
        using var file = new FileStream(Path, FileMode.Open, System.IO.FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        string all = new StreamReader(file).ReadToEnd();
        if (all.Length <= longest) return all;
        const string gap = "… kopyada arası atlandı, hepsi dosyada …";
        int head = all.LastIndexOf('\n', longest / 4) + 1, tail = all.IndexOf('\n', all.Length - (longest - head - gap.Length - 4)) + 1;
        return all[..head] + gap + Line + all[tail..];
    }
}

/// <summary>Godot'nun yazdığı hataları, uyarıları ve GD.Print satırlarını kayda alır. Her iş parçacığından çağrılabilir.</summary>
public partial class JournalLogger : Logger
{
    private readonly Journal? _journal;
    [ThreadStatic] private static bool _inside;

    public JournalLogger() { }
    public JournalLogger(Journal journal) => _journal = journal;

    public override void _LogError(string function, string file, int line, string code, string rationale, bool editorNotify, int errorType, Godot.Collections.Array<ScriptBacktrace> scriptBacktraces)
    {
        if (_inside || _journal is null) return;
        _inside = true;
        try
        {
            string what = rationale.Length > 0 ? rationale : code;
            string kind = (ErrorType)errorType == ErrorType.Warning ? "UYARI" : "HATA";
            _journal.AddOnce(kind, what, () => $"\n{function} ({file}:{line}){Stack(what, scriptBacktraces)}");
        }
        catch (Exception) { } // Kayıt, oyunu asla bozmaz.
        finally { _inside = false; }
    }

    public override void _LogMessage(string message, bool error)
    {
        if (_inside || _journal is null || string.IsNullOrWhiteSpace(message)) return;
        _inside = true;
        try { _journal.AddOnce("ÇIKTI", message.Trim()); }
        catch (Exception) { }
        finally { _inside = false; }
    }

    /// <summary>İletide yığın yoksa hatanın nereden geldiği: betik yığını, yoksa bu iş parçacığındaki C# yığını.</summary>
    private static string Stack(string what, Godot.Collections.Array<ScriptBacktrace> scripts)
    {
        if (what.Contains("\n   at ")) return "";
        string[] given = [.. scripts.Where(s => s is not null && !s.IsEmpty()).SelectMany(s => s.Format().Split('\n')).Where(l => !StackProbe.Plumbing(l))];
        if (given.Length > 0) return "\n" + string.Join('\n', given.Take(40));
        // Yayımlanan pakette Godot C# yığınını vermeyebilir; hata bu iş parçacığında çıktığı için buradan alınır.
        IEnumerable<string> own = new System.Diagnostics.StackTrace(true).ToString().Split('\n').Select(l => l.TrimEnd()).Where(l => l.Contains(nameof(Estergon) + ".") && !l.Contains(nameof(JournalLogger)) && !l.Contains(nameof(Journal) + "."));
        return string.Concat(own.Take(25).Select(l => "\n" + l));
    }
}
