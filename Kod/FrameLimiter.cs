using Godot;

namespace Estergon;

/// <summary>Saniyedeki kare sınırı. Screen: ekranın yenileme hızı (dikey eşleme).</summary>
public enum FrameLimit { Screen, Fps60, Fps120, Fps144, Unlimited }

/// <summary>
/// Oyunun boş yere kare çizmesini önler: menüde ve duraklatınca 60, pencere arkadayken 30 kare yeter.
/// Testlerde yoktur.
/// </summary>
public partial class FrameLimiter : Node
{
    private const int Calm = 60, Away = 30;

    private Main _main = null!;
    private FrameLimit? _limit;
    private bool _focused;

    public void Setup(Main main) => _main = main;

    public override void _Ready() => ProcessMode = ProcessModeEnum.Always;

    /// <summary>Kare sınırı; 0 sınırsızdır, o zaman yalnız dikey eşleme tutar.</summary>
    /// <param name="online">Odadaki maç arkadayken de 60'ta kalır: seyrek kare, konuklara giden paketleri geciktirir.</param>
    public static int CapFor(FrameLimit limit, bool focused, bool calm, bool online)
    {
        int cap = limit switch { FrameLimit.Fps60 => 60, FrameLimit.Fps120 => 120, FrameLimit.Fps144 => 144, _ => 0 };
        int most = focused ? calm ? Calm : 0 : online ? Calm : Away;
        return cap == 0 ? most : most == 0 ? cap : Mathf.Min(cap, most);
    }

    /// <summary>İstenen hız ekranınkinden yüksekse dikey eşleme kapanır, yoksa oyun ekranın hızında kalırdı.</summary>
    /// <param name="screen">Ekranın yenileme hızı; bilinmiyorsa sıfırdan küçüktür.</param>
    public static bool SyncFor(FrameLimit limit, float screen) => limit switch
    {
        FrameLimit.Screen => true,
        FrameLimit.Unlimited => false,
        _ => CapFor(limit, true, false, false) <= (screen > 0f ? screen : 60f) + 1f,
    };

    public override void _Process(double delta)
    {
        bool showing = _main.Match is { Over: false }, focused = GetWindow().HasFocus();
        int cap = CapFor(GameSettings.FrameLimit, focused, !showing || GetTree().Paused, showing && _main.Match!.Online);
        if (Engine.MaxFps != cap) Engine.MaxFps = cap;

        // Ekranın hızı her karede sorulmaz; pencere öne gelince bakılır, bu arada başka ekrana taşınmış olabilir.
        if (_limit != GameSettings.FrameLimit || focused && !_focused)
        {
            _limit = GameSettings.FrameLimit;
            DisplayServer.WindowSetVsyncMode(SyncFor(_limit.Value, DisplayServer.ScreenGetRefreshRate()) ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
        }
        _focused = focused;

        RenderScale.Keep();
    }
}
