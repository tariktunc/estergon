using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace KasabaCephesi;

/// <summary>Sürümün tek dosyası. Path oyun klasörüne göredir; Size ile Sha açılmış dosyanın, Download inecek bayttır.</summary>
public sealed record ReleaseFile(string Path, long Size, string Sha, Uri Url, long Download, bool Gzip);

/// <summary>surum.json'un bu bilgisayarı ilgilendiren bölümü. Tek alanı bile kurala uymuyorsa bütünü reddedilir.</summary>
public sealed record Release(Version Version, bool Required, string[] Notes, ReleaseFile[] Files, string[] Removed)
{
    private const long MaxFile = 4L << 30;

    /// <summary>Bu sistem için paket yoksa null döner. macOS'ta uygulama paketi (.app) bütün olarak değişir, o yüzden zip iner.</summary>
    public static Release? Parse(string json, string platform, ReleaseSource source)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;
        Version version = VersionOf(root.GetProperty("surum").GetString());
        if (!root.GetProperty("platformlar").TryGetProperty(platform, out JsonElement part)) return null;
        bool required = !root.TryGetProperty("zorunlu", out JsonElement must) || must.GetBoolean();
        string[] notes = root.TryGetProperty("notlar", out JsonElement list) ? [.. list.EnumerateArray().Select(n => Plain(n.GetString())).Where(n => n.Length > 0)] : [];

        ReleaseFile[] files;
        string[] removed = [];
        if (platform == "macos")
        {
            JsonElement zip = part.GetProperty("zip");
            long size = Length(zip, "boyut");
            files = [new ReleaseFile("Estergon.zip", size, Sha(zip), source.Address(zip.GetProperty("url").GetString()), size, false)];
        }
        else
        {
            files = [.. part.GetProperty("dosyalar").EnumerateArray().Select(f =>
            {
                long size = Length(f, "boyut"), download = Length(f, "indirme");
                bool gzip = f.GetProperty("sikistirma").GetString() switch { "gzip" => true, "yok" => false, var other => throw new FormatException($"Bilinmeyen sıkıştırma: {other}") };
                if (!gzip && size != download) throw new FormatException("Sıkıştırılmamış dosyanın boyutları farklı.");
                return new ReleaseFile(SafePath(f.GetProperty("yol").GetString()), size, Sha(f), source.Address(f.GetProperty("url").GetString()), download, gzip);
            })];
            if (part.TryGetProperty("silinecek", out JsonElement gone)) removed = [.. gone.EnumerateArray().Select(p => SafePath(p.GetString()))];
        }
        if (files.Length == 0) throw new FormatException("Sürümde dosya yok.");
        if (files.Select(f => f.Path).Concat(removed).Distinct(StringComparer.OrdinalIgnoreCase).Count() != files.Length + removed.Length) throw new FormatException("Aynı dosya iki kez yazılmış.");
        return new Release(version, required, notes, files, removed);
    }

    public static Version VersionOf(string? text) =>
        Regex.IsMatch(text ?? "", @"^\d{1,5}\.\d{1,5}\.\d{1,5}\z") ? Version.Parse(text!) : throw new FormatException($"Sürüm numarası bozuk: \"{text}\"");

    /// <summary>
    /// Yalnız oyun klasörünün içini gösteren düz yolu kabul eder: "..", mutlak yol, sürücü harfi, ters bölü,
    /// Windows'un sessizce değiştirdiği adlar ve güncellemenin kendi klasörü reddedilir.
    /// </summary>
    public static string SafePath(string? path)
    {
        string[] parts = (path ?? "").Split('/');
        bool bad = path is null or { Length: 0 or > 240 } || path.Any(c => c < ' ' || "\\:*?\"<>|".Contains(c))
            || parts.Any(p => p.Length == 0 || p[0] == ' ' || p[^1] is '.' or ' ' || Regex.IsMatch(p, @"^(con|prn|aux|nul|com\d|lpt\d)(\.|$)", RegexOptions.IgnoreCase))
            || parts[0].Equals(UpdateStore.Folder, StringComparison.OrdinalIgnoreCase);
        return bad ? throw new FormatException($"Dosya yolu kabul edilmedi: \"{path}\"") : path!;
    }

    private static long Length(JsonElement from, string name) =>
        from.GetProperty(name).GetInt64() is >= 0 and <= MaxFile and var size ? size : throw new FormatException($"{name} sınır dışında.");

    private static string Sha(JsonElement from) =>
        from.GetProperty("sha256").GetString() is { } sha && Regex.IsMatch(sha, @"^[0-9a-fA-F]{64}\z") ? sha.ToLowerInvariant() : throw new FormatException("sha256 bozuk.");

    private static string Plain(string? note) => new string([.. (note ?? "").Where(c => !char.IsControl(c))]).Trim();
}

/// <summary>Güncellemenin alınabildiği yerler: yalnız oyunun sitesi ve deposu. Denemede yalnız bu bilgisayarın kendisi (127.0.0.1).</summary>
public sealed class ReleaseSource
{
    /// <summary>Oyunun indirme sayfası.</summary>
    public const string Page = "https://tariktunc.github.io/estergon/";
    private const string Files = "https://github.com/tariktunc/estergon/releases/download/";

    /// <summary>GitHub, sürüm dosyasını istenince buradaki geçici adrese yönlendirir.</summary>
    private const string Store = ".githubusercontent.com";

    /// <summary>Sunucu bu kadar saniye tek bayt yollamazsa bağlantı kopmuş sayılır.</summary>
    private const double Patience = 20;

    private static readonly HttpClient Client = new(new SocketsHttpHandler { AllowAutoRedirect = false, ConnectTimeout = TimeSpan.FromSeconds(10) }) { Timeout = Timeout.InfiniteTimeSpan };

    private readonly string[] _allowed;
    private readonly bool _official;

    public Uri Info { get; }

    private ReleaseSource(Uri info, bool official, params string[] allowed) => (Info, _official, _allowed) = (info, official, allowed);

    public static ReleaseSource Official { get; } = new(new Uri(Page + "surum.json"), true, Page, Files);

    /// <summary>Deneme adresi. 127.0.0.1'den başka yer kabul edilmez, null döner; oyun başka bir adresle kandırılamaz.</summary>
    public static ReleaseSource? Local(string address) =>
        Uri.TryCreate(address, UriKind.Absolute, out Uri? uri) && uri is { Scheme: "http", Host: "127.0.0.1", UserInfo: "" }
            ? new ReleaseSource(uri, false, $"http://127.0.0.1:{uri.Port}/") : null;

    public Uri Address(string? text) =>
        Uri.TryCreate(text, UriKind.Absolute, out Uri? uri) && Allows(uri) ? uri : throw new FormatException($"Adres kabul edilmedi: \"{text}\"");

    private bool Allows(Uri uri) =>
        _allowed.Any(a => uri.AbsoluteUri.StartsWith(a, StringComparison.Ordinal)) && !uri.AbsoluteUri.Contains("..") && !uri.AbsoluteUri.Contains("%2e", StringComparison.OrdinalIgnoreCase);

    private bool AllowsNext(Uri uri) => Allows(uri) || _official && uri is { Scheme: "https", IsDefaultPort: true, UserInfo: "" } && uri.Host.EndsWith(Store, StringComparison.Ordinal);

    /// <summary>surum.json'un içeriği. Küçük bir yazı dosyasıdır; büyükse yanlış şey iniyor demektir.</summary>
    public async Task<string> InfoAsync(CancellationToken stop)
    {
        using HttpResponseMessage reply = await OpenAsync(Info, 0, stop);
        await using Stream from = await reply.Content.ReadAsStreamAsync(stop);
        using var text = new MemoryStream();
        var buffer = new byte[16384];
        for (int read; (read = await from.ReadAsync(buffer, stop)) > 0;)
        {
            text.Write(buffer, 0, read);
            if (text.Length > 1 << 20) throw new FormatException("surum.json çok büyük.");
        }
        return System.Text.Encoding.UTF8.GetString(text.ToArray()).TrimStart('\uFEFF');
    }

    /// <summary>
    /// Dosyayı indirir. Önceki denemeden kalan bölüm varsa sunucudan yalnız kalanı istenir; sunucu bunu bilmiyorsa baştan başlar.
    /// Bağlantı koparsa HttpRequestException, diske yazılamazsa IOException atar.
    /// </summary>
    public async Task DownloadAsync(ReleaseFile file, string part, Action<long> got, CancellationToken stop)
    {
        long have = File.Exists(part) ? new FileInfo(part).Length : 0;
        if (have > file.Download) have = 0;
        got(have);
        if (have == file.Download && have > 0) return;
        using HttpResponseMessage reply = await Patient(token => OpenAsync(file.Url, have, token), stop);
        if (reply.StatusCode != HttpStatusCode.PartialContent || reply.Content.Headers.ContentRange?.From != have) have = 0;
        await using Stream from = await Patient(token => reply.Content.ReadAsStreamAsync(token), stop);
        await using var to = new FileStream(part, have > 0 ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.Read);
        var buffer = new byte[131072];
        while (true)
        {
            int read = await Patient(token => from.ReadAsync(buffer, token).AsTask(), stop);
            if (read == 0) break;
            have += read;
            if (have > file.Download) throw new HttpRequestException("Dosya söylenenden büyük.");
            await to.WriteAsync(buffer.AsMemory(0, read), stop);
            got(have);
        }
        if (have < file.Download) throw new HttpRequestException("Dosya yarıda kesildi.");
    }

    /// <summary>Yönlendirmeler elle izlenir ki izin verilen yerlerin dışına çıkılmasın.</summary>
    private async Task<HttpResponseMessage> OpenAsync(Uri uri, long from, CancellationToken stop)
    {
        for (int hop = 0; hop < 5; hop++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.UserAgent.ParseAdd("Estergon");
            request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };
            if (from > 0) request.Headers.Range = new RangeHeaderValue(from, null);
            HttpResponseMessage reply = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, stop);
            if (reply.StatusCode is HttpStatusCode.OK or HttpStatusCode.PartialContent) return reply;
            Uri? next = (int)reply.StatusCode is 301 or 302 or 303 or 307 or 308 ? reply.Headers.Location : null;
            HttpStatusCode status = reply.StatusCode;
            reply.Dispose();
            if (status == HttpStatusCode.RequestedRangeNotSatisfiable && from > 0)
            {
                from = 0; // Kalan bölüm istenemiyor: dosya baştan iner.
                continue;
            }
            if (next is null) throw new HttpRequestException($"Sunucu {(int)status} döndü.");
            uri = new Uri(uri, next);
            if (!AllowsNext(uri)) throw new HttpRequestException("Sunucu izin verilmeyen bir adrese yönlendirdi.");
        }
        throw new HttpRequestException("Sunucu durmadan yönlendiriyor.");
    }

    /// <summary>Yanıt gecikirse bekleyişi keser. Ağdan gelen her hata HttpRequestException olur ki disk hatasıyla karışmasın.</summary>
    private static async Task<T> Patient<T>(Func<CancellationToken, Task<T>> ask, CancellationToken stop)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(TimeSpan.FromSeconds(Patience));
        try { return await ask(limit.Token); }
        catch (Exception e) when (!stop.IsCancellationRequested && e is IOException or OperationCanceledException) { throw new HttpRequestException("Bağlantı kesildi.", e); }
    }
}
