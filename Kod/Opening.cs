using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>Açılışta tek başına duran bir logo ya da resim: Varliklar/ekran içindeki adı, boyu (1: ekran boyu) ve belirmesiyle birlikte süresi (sn).</summary>
public readonly record struct Slide(string Art, float Tall, float Time, bool Logo = false);

/// <summary>
/// Oyunun açılışı: pencerenin düz rengi, sırayla Slides, sonra başlık. Yükleme bu sırada sürer; bir tuş ya da fare düğmesi hepsini geçer.
/// Yalnız ilk yüklemede vardır, sonraki harita yüklemeleri beklemez.
/// </summary>
public partial class Opening : Node
{
    /// <summary>
    /// Gösterilme sırası; eklemek ya da çıkarmak için satırını eklemek ya da silmek yeter. Logolar düz zeminde durur ve sönmeden sonraki gelmez, resimler
    /// birbirinin üstünde belirir. Küçük resmin boyu, büyüyüp bulanmasın diye azaltılır. Logoların boyu, beyaz alanları eşit olacak kadardır.
    /// </summary>
    public static readonly Slide[] Slides =
    [
        new("logo_blakfy", 0.187f, 1.2f, Logo: true),
        new("logo_blakfy_studio", 0.14f, 1.2f, Logo: true),
        new("acilis_1", 1f, 1.3f),
        new("acilis_2", 0.72f, 1.3f),
    ];

    /// <summary>Yükleme yavaşsa ilk resim bu paya kadar bekler; logolardan o ana dek yükleme ekranı ve çubuğu görünür.</summary>
    private const float NearEnd = 0.6f;
    private const float Fade = 0.25f;

    private static Opening? _current;
    private readonly ulong _began = Time.GetTicksMsec();
    private float _share, _since, _cover = 1f;
    private bool _skipped, _over;
    private ColorRect? _back;
    private OpeningSlide? _view, _previous;

    /// <summary>Açılış sürüyor mu?</summary>
    public static bool Active => _current is not null;

    /// <summary>Kaç logo ve resim gösterildi?</summary>
    public int Shown { get; private set; }

    /// <summary>Gerçek saatle ölçülür: yüklerken kareler uzar.</summary>
    private float Passed => (Time.GetTicksMsec() - _began) / 1000f;

    private Slide Current => Slides[Shown - 1];

    /// <summary>Bir geçiş sürüyor ya da sıradaki bekleniyor.</summary>
    private bool Moving => _view is null ? Shown < Slides.Length : _view.Strength < 1f;

    /// <summary>
    /// Testte, penceresiz çalışmada ve güncellemenin ya da onarımın ardından oyun kendini yeniden açtığında açılış yoktur, null döner.
    /// </summary>
    public static Opening? Of(Main main, bool testing)
    {
        if (testing || DisplayServer.GetName() == "headless") return null;
        if (OS.HasFeature("template") && (UpdateStore.OfGame().JustApplied || OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--dogrula=")))) return null;
        return Start(main);
    }

    public static Opening Start(Main main)
    {
        _current = new Opening { Name = "Acilis", ProcessMode = ProcessModeEnum.Always };
        main.AddChild(_current);
        return _current;
    }

    /// <summary>Oyun açılamıyor: açılış hemen kalkar, altındaki ileti görünür.</summary>
    public static void Stop()
    {
        _current?.QueueFree();
        _current = null;
    }

    /// <summary>Yüklenen pay.</summary>
    public static void Loaded(float share)
    {
        if (_current is not null) _current._share = share;
    }

    /// <summary>Yükleme ekranını düz açılış rengiyle örter (project.godot: boot_splash/bg_color ve default_clear_color).</summary>
    public static void Cover(Control root)
    {
        if (_current is not { _cover: > 0f } opening) return;
        opening._back = new ColorRect { Color = RenderingServer.GetDefaultClearColor(), Modulate = Colors.White with { A = opening._cover }, MouseFilter = Control.MouseFilterEnum.Ignore };
        opening._back.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(opening._back);
    }

    public override void _Process(double delta)
    {
        // Yükleme kareleri uzatır; adım sınırlı ki geçişler birden bitmesin.
        float step = Mathf.Min((float)delta, 0.05f) / Fade;
        if (_over)
        {
            if ((_view!.Strength -= step) <= 0f) QueueFree();
            return;
        }
        bool ending = _view is not null && Current.Logo && (_skipped || Passed >= _since + Current.Time - Fade);
        if (_view is not null) _view.Strength += ending ? -step : step;
        if (_view is { Strength: >= 1f }) Drop();
        if (ending && _view!.Strength <= 0f)
        {
            _view.QueueFree();
            _view = null;
        }
        if (!_skipped && Shown < Slides.Length && (Shown == 0 || (Current.Logo ? _view is null : Passed >= _since + Current.Time)))
        {
            if (Slides[Shown].Logo || _share >= NearEnd) Next();
            else Uncover(step);
        }
        else if (_skipped && _view is null) Uncover(step);
    }

    private void Next()
    {
        _previous = _view;
        AddChild(_view = new OpeningSlide(Slides[Shown++]));
        _since = Passed;
    }

    /// <summary>Yeni resim tam belirince alttaki kalkar.</summary>
    private void Drop()
    {
        _previous?.QueueFree();
        _previous = null;
    }

    /// <summary>Gösterilecek bir şey kalmadı ama yükleme sürüyor: örtü açılır, çubuk görünür.</summary>
    private void Uncover(float step)
    {
        _cover = Mathf.Max(0f, _cover - step);
        if (IsInstanceValid(_back)) _back!.Modulate = Colors.White with { A = _cover };
    }

    /// <summary>Basış yutulmaz: güncelleme penceresinin düğmeleri de çalışsın. Başlık ekranı o sırada açık olmadığı için basıştan etkilenmez.</summary>
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false } or InputEventMouseButton { Pressed: true }) _skipped = true;
    }

    /// <summary>
    /// Dosyalar okununca çağrılır. Haritanın kurulması oyunu kısa süre durdurur; bu, geçişin ortasına değil duran bir logonun ya da resmin altına
    /// denk gelsin diye beklenir. Açılış yoksa ya da geçildiyse hemen döner.
    /// </summary>
    public static async Task StillAsync()
    {
        while (_current is { _skipped: false, Moving: true } opening) await opening.ToSignal(opening.GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    /// <summary>Yükleme bitince çağrılır; hepsinin süresi dolunca ya da oyuncu bir tuşa basınca döner. Ekrandaki resim, açılan başlığın üstünde erir.</summary>
    public async Task EndAsync()
    {
        while (!_skipped && (Shown < Slides.Length || (Shown > 0 && Passed < _since + Current.Time))) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        _current = null;
        _over = true;
        SetProcessInput(false);
        Drop();
        if (_view is not null && !Current.Logo) return;
        SetProcess(false);
        QueueFree();
        if (_view is not null) _view.Visible = false;
    }
}
