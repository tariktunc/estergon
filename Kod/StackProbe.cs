using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Estergon;

/// <summary>
/// Donan iş parçacığının C# yığınını dışarıdan alır. .NET başka bir iş parçacığının yığınını doğrudan vermez; ama her .NET programı
/// yalnız bu bilgisayardan ulaşılan bir tanı kanalı açar. Oyun kendi kanalına bağlanır, çok kısa bir örnekleme başlatır,
/// örneklerdeki adresleri yöntem adlarına çevirir. Yalnız oyun donunca kullanılır; ek paket gerektirmez.
/// </summary>
public static class StackProbe
{
    private const int SampleTime = 150, Patience = 15_000, MostFrames = 40;
    private const byte StopTracing = 1, CollectTracing2 = 3;

    // ---------------------------------------------------------------- İşletim sistemi

    /// <summary>Çağıran iş parçacığının işletim sistemindeki numarası.</summary>
    public static ulong ThisThread()
    {
        if (OperatingSystem.IsWindows()) return GetCurrentThreadId();
        if (OperatingSystem.IsMacOS() && pthread_threadid_np(0, out ulong id) == 0) return id;
        return 0;
    }

    /// <summary>Oyuncu pencereyi sürüklüyor, boyutlandırıyor ya da pencerenin menüsünü açık tutuyor mu?</summary>
    public static bool HeldByWindow(ulong thread)
    {
        const uint moving = 0x2, menu = 0x4, system = 0x8, popup = 0x10;
        if (!OperatingSystem.IsWindows()) return false;
        var info = new WindowState { Size = Marshal.SizeOf<WindowState>() };
        return GetGUIThreadInfo((uint)thread, ref info) && (info.Flags & (moving | menu | system | popup)) != 0;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowState
    {
        public int Size;
        public uint Flags;
        public nint Active, Focus, Capture, Menu, Moving, Caret;
        public int Left, Top, Right, Bottom;
    }

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetGUIThreadInfo(uint thread, ref WindowState info);

    [DllImport("libSystem.dylib")]
    private static extern int pthread_threadid_np(nint thread, out ulong id);

    /// <summary>async yöntemleri birbirine bağlayan .NET satırları; hatanın yerini göstermez, yığını uzatır.</summary>
    public static bool Plumbing(string frame) =>
        frame.Contains("System.Runtime.CompilerServices.") || frame.Contains("System.Threading.ExecutionContext.") || frame.Contains("System.Threading.Tasks.") && !frame.Contains(nameof(Estergon)) || frame.Contains("Godot.SignalAwaiter.");

    // ---------------------------------------------------------------- Örnekleme

    /// <summary>İş parçacığının en sık görülen yığını; her satır bir yöntem, en üstteki o an çalışan.</summary>
    public static string Take(ulong thread)
    {
        using Stream data = Connect();
        Send(data, CollectTracing2, w =>
        {
            w.Write(64); // Arabellek (MB)
            w.Write(1); // nettrace biçimi
            w.Write(true); // Bitince yöntem adları da gelsin
            w.Write(1);
            w.Write(0xF00000000000UL);
            w.Write(4u);
            Text(w, "Microsoft-DotNETCore-SampleProfiler");
            Text(w, "");
        });
        ulong session = Reply(data);
        var trace = new MemoryStream();
        var copy = new Thread(() =>
        {
            try { data.CopyTo(trace); }
            catch (Exception e) when (e is IOException or ObjectDisposedException) { }
        }) { IsBackground = true, Name = "Yığın" };
        copy.Start();
        Thread.Sleep(SampleTime);
        using (Stream stop = Connect())
        {
            Send(stop, StopTracing, w => w.Write(session));
            Reply(stop);
        }
        if (!copy.Join(Patience)) return "alınamadı (süre doldu)";
        return new Trace(trace.ToArray(), thread).Describe();
    }

    private static Stream Connect()
    {
        int id = System.Environment.ProcessId;
        if (OperatingSystem.IsWindows())
        {
            var pipe = new NamedPipeClientStream(".", $"dotnet-diagnostic-{id}", PipeDirection.InOut);
            pipe.Connect(3000);
            return pipe;
        }
        string path = Directory.GetFiles(Path.GetTempPath(), $"dotnet-diagnostic-{id}-*-socket").First();
        var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        socket.Connect(new UnixDomainSocketEndPoint(path));
        return new NetworkStream(socket, true);
    }

    private static void Send(Stream to, byte command, Action<BinaryWriter> body)
    {
        var message = new MemoryStream();
        var w = new BinaryWriter(message);
        w.Write("DOTNET_IPC_V1\0"u8);
        w.Write((ushort)0);
        w.Write((byte)2); // EventPipe
        w.Write(command);
        w.Write((ushort)0);
        body(w);
        byte[] bytes = message.ToArray();
        BitConverter.TryWriteBytes(bytes.AsSpan(14), (ushort)bytes.Length);
        to.Write(bytes);
        to.Flush();
    }

    private static void Text(BinaryWriter w, string text)
    {
        w.Write(text.Length + 1);
        w.Write(Encoding.Unicode.GetBytes(text + "\0"));
    }

    private static ulong Reply(Stream from)
    {
        var head = new byte[20];
        from.ReadExactly(head);
        var body = new byte[BitConverter.ToUInt16(head, 14) - head.Length];
        from.ReadExactly(body);
        if (head[17] != 0) throw new IOException($"tanı kanalı reddetti: 0x{(body.Length >= 4 ? BitConverter.ToUInt32(body) : 0):x}");
        return BitConverter.ToUInt64(body);
    }

    // ---------------------------------------------------------------- nettrace biçimi

    /// <summary>Gelen akıştan yalnız gerekenleri okur: örnekler, yığınlar ve yöntemlerin adresleri.</summary>
    private sealed class Trace
    {
        private const string Sampler = "Microsoft-DotNETCore-SampleProfiler", Rundown = "Microsoft-Windows-DotNETRuntimeRundown";
        private const int MethodEnd = 144;

        private readonly byte[] _all;
        private readonly ulong _thread;
        private readonly Dictionary<int, (string Provider, int Event)> _kinds = [];
        private readonly Dictionary<int, ulong[]> _stacks = [];
        private readonly List<(int Stack, int Mode)> _samples = [];
        private readonly List<(ulong Start, uint Size, string Name)> _methods = [];
        private int _pointer = 8;

        public Trace(byte[] all, ulong thread)
        {
            (_all, _thread) = (all, thread);
            int at = 8 + 4 + 20; // "Nettrace", uzunluk, "!FastSerialization.1"
            // Her adım en az bir bayt ilerler; bozuk akış ya biter ya da dizinin dışına çıkıp istisna verir.
            while (at < all.Length && all[at] == 5)
            {
                at += 3; // Nesne başı, tür başı, boş gösterge
                at += 8; // Sürümler
                int length = Int(at);
                string type = Encoding.ASCII.GetString(all, at + 4, length);
                at += 4 + length + 1;
                if (type == "Trace")
                {
                    _pointer = Int(at + 32);
                    at += 48;
                }
                else
                {
                    int size = Int(at);
                    at = at + 4 + 3 & ~3;
                    if (type == "StackBlock") ReadStacks(at);
                    else if (type is "EventBlock" or "MetadataBlock") ReadEvents(at, at + size, type == "MetadataBlock");
                    at += size;
                }
                at++; // Nesne sonu
            }
        }

        private int Int(int at) => BitConverter.ToInt32(_all, at);
        private ulong Address(int at) => _pointer == 8 ? BitConverter.ToUInt64(_all, at) : BitConverter.ToUInt32(_all, at);

        private ulong Packed(ref int at)
        {
            ulong value = 0;
            for (int shift = 0; shift < 70; shift += 7)
            {
                byte b = _all[at++];
                value |= (ulong)(b & 0x7f) << shift;
                if (b < 0x80) break;
            }
            return value;
        }

        private string Wide(ref int at)
        {
            int start = at;
            while (_all[at] != 0 || _all[at + 1] != 0) at += 2;
            string text = Encoding.Unicode.GetString(_all, start, at - start);
            at += 2;
            return text;
        }

        private void ReadStacks(int at)
        {
            int first = Int(at), count = Int(at + 4);
            at += 8;
            for (int i = 0; i < count; i++)
            {
                int bytes = Int(at);
                at += 4;
                var frames = new ulong[bytes / _pointer];
                for (int f = 0; f < frames.Length; f++) frames[f] = Address(at + f * _pointer);
                _stacks[first + i] = frames;
                at += bytes;
            }
        }

        private void ReadEvents(int at, int end, bool describing)
        {
            bool compressed = (BitConverter.ToInt16(_all, at + 2) & 1) != 0;
            if (!compressed) throw new InvalidDataException("beklenmeyen akış biçimi");
            at += BitConverter.ToInt16(_all, at);
            int kind = 0, stack = 0, size = 0;
            ulong thread = 0;
            while (at < end)
            {
                byte flags = _all[at++];
                if ((flags & 1) != 0) kind = (int)Packed(ref at);
                if ((flags & 2) != 0)
                {
                    Packed(ref at);
                    Packed(ref at);
                    Packed(ref at);
                }
                if ((flags & 4) != 0) thread = Packed(ref at);
                if ((flags & 8) != 0) stack = (int)Packed(ref at);
                Packed(ref at); // Zaman
                if ((flags & 16) != 0) at += 16;
                if ((flags & 32) != 0) at += 16;
                if ((flags & 128) != 0) size = (int)Packed(ref at);
                int body = at;
                at += size;
                if (describing)
                {
                    int id = Int(body);
                    body += 4;
                    string provider = Wide(ref body);
                    _kinds[id] = (provider, Int(body));
                }
                else if (_kinds.TryGetValue(kind, out var what))
                {
                    if (what.Provider == Sampler) { if (thread == _thread) _samples.Add((stack, Int(body))); }
                    else if (what is { Provider: Rundown, Event: MethodEnd }) ReadMethod(body);
                }
            }
        }

        private void ReadMethod(int at)
        {
            ulong start = BitConverter.ToUInt64(_all, at + 16);
            uint size = BitConverter.ToUInt32(_all, at + 24);
            at += 36;
            string type = Wide(ref at), name = Wide(ref at);
            _methods.Add((start, size, type.Length > 0 ? $"{type}.{name}" : name));
        }

        public string Describe()
        {
            if (_samples.Count == 0) return "yok (iş parçacığı o sırada C# kodunda değil: motorun ya da ekran kartı sürücüsünün içinde)";
            var most = _samples.GroupBy(s => s.Stack).MaxBy(g => g.Count())!;
            if (!_stacks.TryGetValue(most.Key, out ulong[]? frames) || frames.Length == 0) return "boş (iş parçacığı motorun ya da ekran kartı sürücüsünün içinde)";
            _methods.Sort((a, b) => a.Start.CompareTo(b.Start));
            var text = new StringBuilder($"{most.Count()}/{_samples.Count} örnekte aynı");
            if (most.First().Mode == 1) text.Append(", en üstteki yöntem motorun içini bekliyor");
            string[] names = [.. frames.Select(NameOf).Where(n => !Plumbing(n))];
            foreach (string name in names.Take(MostFrames)) text.Append("\n  ").Append(name);
            if (names.Length > MostFrames) text.Append($"\n  … {names.Length - MostFrames} satır daha");
            return text.ToString();
        }

        private string NameOf(ulong address)
        {
            int low = 0, high = _methods.Count - 1;
            while (low <= high)
            {
                int middle = (low + high) / 2;
                (ulong start, uint size, string name) = _methods[middle];
                if (address < start) high = middle - 1;
                else if (address > start + size) low = middle + 1; // Dönüş adresi yöntemin hemen sonunu gösterebilir.
                else return name;
            }
            return "?";
        }
    }
}
