using static Estergon.ArmoryModels;

namespace Estergon;

/// <summary>Türkiye'de üretilen beş uzun silahın görünüşü ve elde duruşu; oyunun ana silahlarıdır. Satırları Kaynak/silah/guns_yerli.py'dedir, ölçüleri uret.py yazdırır.</summary>
public static class NativeModels
{
    /// <summary>Doldurma hareketi hangi eski silahın kaydından geliyor? Sesin anları ona uyar.</summary>
    public static WeaponKind MovesOf(WeaponKind kind) => kind == WeaponKind.Mehmetcik ? WeaponKind.Carbine : StandIns.Of(kind);

    public static readonly GunModel[] All =
    [
        new GunModel
        {
            Kind = WeaponKind.Mehmetcik, Name = "mehmetcik", Light = true,
            Muzzle = new(0f, 0.033f, -0.619f), Port = new(0.024f, 0.044f, -0.114f), Kick = 0.65f, FlashSize = 1.4f, ShellSize = 1.3f,
            Hold = Hold(butt: new(0f, -0.013f, 0.298f), sight: 0.103f, grip: new(0f, -0.032f, 0.042f), fore: new(0f, 0.001f, -0.298f), magazine: new(-0.015f, -0.096f, -0.127f)),
        },
        new GunModel
        {
            Kind = WeaponKind.Tufan, Name = "tufan", Light = true, ShellDelay = 0.68f, Scoped = true,
            Muzzle = new(0f, 0.078f, -1.106f), Port = new(0.022f, 0.084f, -0.183f), Kick = 1f, FlashSize = 0.8f, ShellSize = 1.9f,
            Hold = Hold(butt: new(0f, 0.035f, 0.313f), sight: 0.157f, grip: new(0f, 0.009f, -0.011f), fore: new(0f, 0.006f, -0.370f), magazine: new(-0.009f, -0.066f, -0.178f), bottom: true),
        },
        new GunModel
        {
            Kind = WeaponKind.Tokmak, Name = "tokmak", Light = true,
            Muzzle = new(0f, 0.036f, -0.652f), Port = new(0.024f, 0.035f, -0.118f), Kick = 0.85f, FlashSize = 1.9f, ShellSize = 1.9f,
            Hold = Hold(butt: new(0f, -0.015f, 0.332f), sight: 0.094f, grip: new(0f, -0.025f, 0.038f), fore: new(0f, 0.013f, -0.286f), magazine: new(-0.010f, -0.102f, -0.106f)),
        },
        new GunModel
        {
            Kind = WeaponKind.Balta, Name = "balta", Light = true, ShellDelay = 0.50f,
            Muzzle = new(0f, 0.036f, -0.711f), Port = new(0.017f, 0.036f, -0.171f), Kick = 0.95f, FlashSize = 1.9f, ShellSize = 1.9f,
            Hold = Hold(butt: new(0f, -0.041f, 0.289f), sight: 0.065f, grip: new(0f, -0.016f, 0.007f), fore: new(0f, -0.008f, -0.401f), magazine: new(0f, 0.013f, -0.173f), bottom: true),
        },
        new GunModel
        {
            Kind = WeaponKind.Sesper, Name = "sesper", Light = true, ShellDelay = 0.50f,
            Muzzle = new(0f, 0.055f, -0.529f), Port = new(0.023f, 0.053f, 0.053f), Kick = 0.90f, FlashSize = 1.9f, ShellSize = 1.9f,
            Hold = Hold(butt: new(0f, 0.036f, 0.232f), sight: 0.156f, grip: new(0f, -0.013f, -0.003f), fore: new(0f, -0.015f, -0.339f), magazine: new(-0.028f, 0.101f, -0.061f)),
        },
    ];
}
