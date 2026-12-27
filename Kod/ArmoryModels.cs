using Godot;

namespace Estergon;

/// <summary>
/// Sonradan gelen on beş ana silahın görünüşü ve elde duruşu, WeaponKind sırasıyla. Ölçülerini uret.py yazdırdı; bu silahların tablosu ve ona
/// uyan üretim araçları e5db75a commit'inin Kaynak/silah klasöründedir, buradakilerle daha birleştirilmedi.
/// Eldeki sürümleri ağırdır: ViewModel yalnız ele alınabilecek olanı arka planda yükler; askerler ve yerdekiler hafif sürümü kullanır.
/// </summary>
public static class ArmoryModels
{
    /// <summary>Sol elin tuttuğu yer: el kundağının altı ya da dik ön tutamak.</summary>
    internal enum Fore { Under, Upright }

    public static readonly GunModel[] All =
    [
        new GunModel
        {
            Kind = WeaponKind.Kaplan, Name = "kaplan", Light = true,
            Muzzle = new(0f, 0.018f, -0.639f), Port = new(0.017f, 0.035f, -0.110f), Kick = 0.70f, FlashSize = 1.6f, ShellSize = 1.5f,
            Hold = Hold(butt: new(0f, -0.035f, 0.304f), sight: 0.100f, grip: new(0f, -0.026f, 0.048f), fore: new(0f, -0.009f, -0.273f), magazine: new(-0.007f, -0.102f, -0.144f)),
        },
        new GunModel
        {
            Kind = WeaponKind.Sahin, Name = "sahin", Light = true, Tube = new(-0.002f, 0.119f, 0.042f, 0.011f),
            Muzzle = new(0f, 0.041f, -0.505f), Port = new(0.025f, 0.048f, -0.119f), Kick = 0.55f, FlashSize = 1.5f,
            Hold = Hold(butt: new(0f, 0.006f, 0.336f), sight: 0.119f, grip: new(0f, -0.023f, 0.044f), fore: new(0f, 0.010f, -0.274f), magazine: new(-0.010f, -0.125f, -0.122f)),
        },
        new GunModel
        {
            Kind = WeaponKind.Baykus, Name = "baykus", Light = true, // Susturucu alevi büyük ölçüde tutar.
            Muzzle = new(0f, 0.029f, -0.583f), Port = new(0.015f, 0.034f, -0.097f), Kick = 0.50f, FlashSize = 0.5f,
            Hold = Hold(butt: new(0f, -0.018f, 0.318f), sight: 0.103f, grip: new(0f, -0.025f, 0.046f), fore: new(0f, -0.001f, -0.272f), magazine: new(-0.010f, -0.117f, -0.111f)),
        },
        new GunModel
        {
            Kind = WeaponKind.Cakal, Name = "cakal", Light = true, Tube = new(0f, 0.092f, -0.032f, 0.012f),
            Muzzle = new(0f, 0.019f, -0.669f), Port = new(0.022f, 0.022f, -0.092f), Kick = 0.60f, FlashSize = 1.3f,
            Hold = Hold(butt: new(0f, -0.033f, 0.321f), sight: 0.092f, grip: new(0f, -0.028f, 0.045f), fore: new(0f, -0.020f, -0.282f), magazine: new(-0.011f, -0.089f, -0.113f)),
        },
        new GunModel
        {
            Kind = WeaponKind.Turna, Name = "turna", Light = true, Tube = new(0f, 0.151f, 0.007f, 0.012f),
            Muzzle = new(0f, 0.024f, -0.396f), Port = new(0.011f, 0.030f, 0.176f), Kick = 0.50f, FlashSize = 1.4f,
            Hold = Hold(butt: new(0f, -0.010f, 0.361f), sight: 0.151f, grip: new(0f, -0.024f, 0.043f), fore: new(0f, -0.033f, -0.200f), magazine: new(-0.005f, -0.098f, 0.164f), Fore.Upright),
        },
        new GunModel
        {
            Kind = WeaponKind.Vasak, Name = "vasak", Light = true,
            Muzzle = new(0f, 0.015f, -0.419f), Port = new(0.011f, 0.041f, -0.128f), Kick = 0.55f, FlashSize = 1.5f,
            Hold = Hold(butt: new(0f, -0.028f, 0.310f), sight: 0.094f, grip: new(0f, -0.025f, 0.045f), fore: new(0f, -0.011f, -0.262f), magazine: new(-0.013f, -0.100f, -0.115f)),
        },
        new GunModel
        {
            Kind = WeaponKind.Lacin, Name = "lacin", Light = true, Scoped = true,
            Muzzle = new(0f, 0.021f, -0.383f), Port = new(0.019f, 0.031f, 0.186f), Kick = 0.50f, FlashSize = 1.3f,
            Hold = Hold(butt: new(0f, -0.046f, 0.407f), sight: 0.100f, grip: new(0f, -0.026f, 0.047f), fore: new(0f, -0.042f, -0.222f), magazine: new(-0.013f, -0.119f, 0.170f), Fore.Upright),
        },
        new GunModel
        {
            Kind = WeaponKind.Simsek, Name = "simsek", Light = true, ShellDelay = 0.60f, Scoped = true,
            Muzzle = new(0f, 0.070f, -0.844f), Port = new(0.015f, 0.075f, -0.179f), Kick = 0.75f, FlashSize = 0.9f, ShellSize = 1.3f,
            Hold = Hold(butt: new(0f, 0.001f, 0.283f), sight: 0.118f, grip: new(0f, 0.009f, -0.012f), fore: new(0f, 0.028f, -0.370f), magazine: new(-0.008f, -0.023f, -0.242f), bottom: true),
        },
        new GunModel
        {
            Kind = WeaponKind.Yildirim, Name = "yildirim", Light = true, ShellDelay = 0.68f, Scoped = true,
            Muzzle = new(0f, 0.071f, -1.165f), Port = new(0.023f, 0.071f, -0.213f), Kick = 0.9f, FlashSize = 0.6f, ShellSize = 1.7f,
            Hold = Hold(butt: new(0f, -0.007f, 0.288f), sight: 0.128f, grip: new(0f, 0.010f, -0.013f), fore: new(0f, 0.018f, -0.351f), magazine: new(-0.010f, -0.040f, -0.137f), bottom: true),
        },
        new GunModel
        {
            Kind = WeaponKind.Akinci, Name = "akinci", Light = true, Scoped = true,
            Muzzle = new(0f, 0.033f, -0.742f), Port = new(0.020f, 0.053f, -0.076f), Kick = 0.75f, FlashSize = 1.2f, ShellSize = 1.3f,
            Hold = Hold(butt: new(0f, -0.007f, 0.318f), sight: 0.119f, grip: new(0f, -0.022f, 0.039f), fore: new(0f, 0.008f, -0.291f), magazine: new(-0.011f, -0.061f, -0.107f)),
        },
        new GunModel
        {
            Kind = WeaponKind.Sipahi, Name = "sipahi", Light = true, Scoped = true,
            Muzzle = new(0f, 0.061f, -0.643f), Port = new(0.014f, 0.080f, -0.125f), Kick = 0.75f, FlashSize = 1.5f, ShellSize = 1.3f,
            Hold = Hold(butt: new(0f, -0.010f, 0.378f), sight: 0.142f, grip: new(0f, -0.010f, 0.045f), fore: new(0f, 0.027f, -0.269f), magazine: new(-0.007f, -0.075f, -0.134f)),
        },
        new GunModel
        {
            Kind = WeaponKind.Kocbasi, Name = "kocbasi", Light = true, ShellDelay = 0.50f,
            Muzzle = new(0f, 0.031f, -0.697f), Port = new(0.024f, 0.031f, -0.179f), Kick = 0.95f, FlashSize = 1.9f, ShellSize = 1.9f,
            Hold = Hold(butt: new(0f, -0.044f, 0.293f), sight: 0.096f, grip: new(0f, -0.012f, 0.009f), fore: new(0f, -0.026f, -0.409f), magazine: new(0f, -0.014f, -0.164f)),
        },
        new GunModel
        {
            Kind = WeaponKind.Gurz, Name = "gurz", Light = true,
            Muzzle = new(0.003f, 0.031f, -0.644f), Port = new(0.018f, 0.025f, -0.196f), Kick = 0.85f, FlashSize = 1.8f, ShellSize = 1.9f,
            Hold = Hold(butt: new(0.003f, -0.062f, 0.253f), sight: 0.053f, grip: new(0.004f, -0.019f, -0.005f), fore: new(-0.004f, -0.014f, -0.305f), magazine: new(0.003f, -0.010f, -0.174f)),
        },
        new GunModel
        {
            Kind = WeaponKind.Topuz, Name = "topuz", Light = true, // Kovanlar namlu kırılınca çıkar; atışta fırlamaz.
            Muzzle = new(0f, 0.050f, -0.439f), Port = new(0.020f, 0.050f, -0.125f), Kick = 1.15f, FlashSize = 2.1f, ShellSize = 0f,
            Hold = Hold(butt: new(0f, -0.065f, 0.125f), sight: 0.109f, grip: new(0f, 0.007f, 0.010f), fore: new(0f, 0.013f, -0.275f), magazine: new(-0.017f, 0.049f, -0.135f)),
        },
        new GunModel
        {
            Kind = WeaponKind.Balyemez, Name = "balyemez", Light = true, Tube = new(0f, 0.244f, 0.097f, 0.016f),
            Muzzle = new(0f, 0.138f, -0.692f), Port = new(0.030f, 0.117f, -0.133f), Kick = 0.42f, FlashSize = 1.6f, ShellSize = 1.4f,
            Hold = Hold(butt: new(0f, 0.074f, 0.343f), sight: 0.244f, grip: new(0f, 0.040f, 0.031f), fore: new(0f, 0.062f, -0.291f), magazine: new(-0.051f, 0.024f, -0.140f)),
        },
    ];

    /// <summary>Doldurma kaydı hangi eski silahınkinden uyarlandı? Seslerin anları onunkidir. Modeli ödünç olanda ödünç alınanınki.</summary>
    public static WeaponKind MovesOf(WeaponKind kind) => StandIns.Of(kind) switch
    {
        WeaponKind.Mehmetcik or WeaponKind.Tokmak or WeaponKind.Tazi or WeaponKind.Karakulak or WeaponKind.Ari or WeaponKind.Cevik or WeaponKind.Golge => WeaponKind.Carbine,
        WeaponKind.Tufan or WeaponKind.Simsek or WeaponKind.Yildirim => WeaponKind.Sniper,
        WeaponKind.Balyemez => WeaponKind.Lmg,
        >= WeaponKind.Kaplan and <= WeaponKind.Sipahi => WeaponKind.Carbine,
        var like => like,
    };

    /// <summary>Gövde uzayındaki ölçülerden askerin tuttuğu yerler. sight: nişan çizgisinin yüksekliği. bottom: şarjör alttan, avuçla itilir.</summary>
    internal static GunHold Hold(Vector3 butt, float sight, Vector3 grip, Vector3 fore, Vector3 magazine, Fore front = Fore.Under, bool bottom = false) => new()
    {
        Butt = butt + GunModel.Seat, Eye = new(butt.X, sight, butt.Z + GunModel.Seat.Z - 0.114f),
        Right = GunHold.Hand(grip + GunModel.Seat + new Vector3(0.004f, -0.036f, -0.006f), new(0.30f, -0.26f, -0.91f), new(-0.93f, 0f, -0.35f)),
        Left = front == Fore.Under
            ? GunHold.Hand(fore + GunModel.Seat + new Vector3(0.003f, 0f, 0f), new(0.62f, 0.28f, -0.73f), new(0.12f, 0.95f, 0.25f), left: true)
            : GunHold.Hand(fore + GunModel.Seat, new(0.10f, 0.20f, -0.97f), new(1f, 0f, 0f), left: true),
        Magazine = bottom
            ? GunHold.Hand(magazine + GunModel.Seat, new(0.30f, 0.20f, -0.93f), new(0.75f, 0.66f, 0f), left: true)
            : GunHold.Hand(magazine + GunModel.Seat, new(0.10f, 0.35f, -0.93f), new(1f, 0f, 0f), left: true),
    };
}
