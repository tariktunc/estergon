using System.Linq;
using System.Threading.Tasks;
using EOSG;
using Godot;

namespace Estergon;

/// <summary>
/// Epic Online Services bilgileri ve girişi. Bilgiler epic.cfg dosyasından okunur
/// (önce oyunun yan dosyaları, sonra proje klasörü). Oyuncular Epic hesabı açmaz; giriş anonimdir.
/// </summary>
public static class EpicAccess
{
    private static readonly string[] Keys = ["product_id", "sandbox_id", "deployment_id", "client_id", "client_secret"];

    private static ConfigFile? _file;

    /// <summary>Beş bilginin hepsi doldurulmuş mu?</summary>
    public static bool Configured => Keys.All(k => Value(k).Length > 0);

    private static string Value(string key)
    {
        if (_file is null)
        {
            _file = new ConfigFile();
            foreach (string path in new[] { GameFolder.Files.PathJoin("epic.cfg"), "res://epic.cfg" })
                if (_file.Load(path) == Error.Ok) break;
        }
        string value = _file.GetValue("epic", key, "").AsString().Trim();
        Privacy.Secret(value);
        return value;
    }

    /// <summary>
    /// Gerekiyorsa bağlanır. Sorun varsa oyuncuya gösterilecek açıklamayı döner.
    /// newIdentity yalnız test içindir: aynı bilgisayardaki ikinci kopya ayrı bir oyuncu sayılsın diye yeni anonim kimlik alır.
    /// </summary>
    public static async Task<string?> SignInAsync(bool newIdentity = false)
    {
        if (!Configured) return Words.Problem("İnternetten oynamak için Epic bilgileri henüz girilmemiş (epic.cfg).");
        if (!HPlatform.IsReady())
        {
            var credentials = new HCredentials
            {
                ProductName = "Estergon", ProductVersion = Packs.Version,
                ProductId = Value("product_id"), SandboxId = Value("sandbox_id"), DeploymentId = Value("deployment_id"),
                ClientId = Value("client_id"), ClientSecret = Value("client_secret"), EncryptionKey = Value("encryption_key"),
            };
            if (!await HPlatform.SetupEosAsync(credentials)) return Words.Problem("Epic bağlantısı kurulamadı ({0}). epic.cfg içindeki bilgileri düzeltip oyunu yeniden açın.", HPlatform.LastResult);
        }
        if (HAuth.IsLoggedIn()) return null;
        if (newIdentity) await HAuth.DeleteDeviceIdAsync();
        if (await HAuth.LoginAnonymousAsync(GameSettings.PlayerName)) return null;
        return HAuth.LastResult switch
        {
            Result.NoConnection or Result.TimedOut => Words.Problem("Epic'e ulaşılamadı. İnternet bağlantınızı denetleyin."),
            var other => Words.Problem("Epic girişi yapılamadı ({0}). epic.cfg içindeki bilgileri düzeltip oyunu yeniden açın.", other),
        };
    }
}
