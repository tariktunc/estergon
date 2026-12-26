using Godot;

namespace KasabaCephesi;

public enum Quality { Low, Medium, High }

/// <summary>
/// Kasabanın ışığı: gökyüzü, ikindi güneşi, toz ve renk düzeni. Seken ışık önceden pişmiştir
/// (Varliklar/otuken/isik.lmbake); güneşin yönü ya da gücü değişirse Kaynak/otuken/kur.gd ile yeniden pişmelidir.
/// Pahalı etkilerin hepsi <see cref="Quality"/> değerine bağlıdır; oyun sürerken de değiştirilebilir.
/// </summary>
public partial class TownLight : Node3D
{
    /// <summary>Gökyüzü resmindeki güneş 215,9° yönündedir; resim bu açı kadar döndürülür.</summary>
    private const float SkyTurn = 10.9f, SunAzimuth = 215.9f, SunHeight = 44f;

    private static Quality _quality = Quality.High;
    private static TownLight? _current;

    private readonly Godot.Environment _look = new();
    private readonly DirectionalLight3D _sun = new();

    /// <summary>Görüntü kalitesi. Menü buradan ayarlar; harita kurulmadan önce de verilebilir.</summary>
    public static Quality Quality
    {
        get => _quality;
        set
        {
            _quality = value;
            _current?.Apply();
        }
    }

    /// <summary>Güneşe doğru birim yön.</summary>
    public static Vector3 ToSun
    {
        get
        {
            float azimuth = Mathf.DegToRad(SunAzimuth - SkyTurn), height = Mathf.DegToRad(SunHeight);
            return new Vector3(Mathf.Sin(azimuth) * Mathf.Cos(height), Mathf.Sin(height), -Mathf.Cos(azimuth) * Mathf.Cos(height));
        }
    }

    public override void _Ready()
    {
        _current = this;
        _look.BackgroundMode = Godot.Environment.BGMode.Sky;
        _look.Sky = new Sky { SkyMaterial = new PanoramaSkyMaterial { Panorama = GD.Load<Texture2D>("res://Varliklar/gok/gok.hdr"), EnergyMultiplier = 1.25f }, RadianceSize = Sky.RadianceSizeEnum.Size256 };
        _look.SkyRotation = new Vector3(0f, Mathf.DegToRad(SkyTurn), 0f);
        _look.AmbientLightSource = Godot.Environment.AmbientSource.Sky;
        _look.AmbientLightEnergy = 1.6f; // Işık haritasının dışında kalan her şey için.
        _look.TonemapMode = Godot.Environment.ToneMapper.Agx;
        _look.TonemapExposure = 1.02f;
        _look.SsaoRadius = 1.1f;
        _look.SsaoIntensity = 2.6f;
        _look.SsaoPower = 1.5f;
        _look.SsaoLightAffect = 0.12f;
        _look.SsilRadius = 3.5f;
        _look.SsilIntensity = 0.9f;
        _look.GlowEnabled = true;
        _look.GlowIntensity = 0.35f;
        _look.GlowBloom = 0.02f;
        _look.GlowHdrThreshold = 1.2f;
        _look.VolumetricFogDensity = 0.0008f;
        _look.VolumetricFogAlbedo = new Color("e4dccf");
        _look.VolumetricFogAnisotropy = 0.4f;
        _look.VolumetricFogLength = 90f;
        _look.VolumetricFogAmbientInject = 0.35f;
        _look.VolumetricFogSkyAffect = 0.1f;
        _look.VolumetricFogGIInject = 0.6f;
        _look.FogEnabled = true;
        _look.FogLightColor = new Color("b3b4b2");
        _look.FogSkyAffect = 0.08f;
        _look.FogSunScatter = 0.12f;
        _look.AdjustmentEnabled = true;
        _look.AdjustmentContrast = 1.18f;
        _look.AdjustmentSaturation = 1.08f;
        _look.AdjustmentColorCorrection = new GradientTexture1D { Gradient = new Gradient { Offsets = [0f, 0.3f, 0.7f, 1f], Colors = [Colors.Black, new Color(0.315f, 0.298f, 0.272f), new Color(0.712f, 0.7f, 0.682f), Colors.White] } }; // Gölgelere hafif sıcaklık.
        AddChild(new WorldEnvironment { Environment = _look });

        _sun.LightColor = new Color("ffdeb6");
        _sun.LightEnergy = 4.3f;
        _sun.ShadowEnabled = true;
        _sun.ShadowBlur = 1.3f;
        _sun.ShadowBias = 0.05f;
        _sun.ShadowNormalBias = 1.0f;
        AddChild(_sun);
        if (OS.HasFeature("macos")) GetViewport().SizeChanged += Fit;
        _sun.LookAtFromPosition(ToSun * 50f, Vector3.Zero, Vector3.Up);
        // Koyu üniformalar gölgede ve pusta seçilsin: iki yandan gelen zayıf ışık yalnız askerlere, silahlara ve siperlere düşer.
        foreach (float azimuth in new[] { 75f, 255f })
        {
            var rim = new DirectionalLight3D { LightColor = new Color("dfe6f0"), LightEnergy = 0.7f, LightSpecular = 0.3f, LightCullMask = 1u, SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly };
            AddChild(rim);
            rim.RotationDegrees = new Vector3(-28f, 180f - azimuth, 0f);
        }
        Apply();
    }

    public override void _ExitTree()
    {
        if (_current == this) _current = null;
        if (OS.HasFeature("macos")) GetViewport().SizeChanged -= Fit;
    }

    private void Apply()
    {
        bool high = _quality == Quality.High, low = _quality == Quality.Low;
        _look.SsaoEnabled = !low;
        _look.SsilEnabled = high;
        _look.VolumetricFogEnabled = !low;
        _look.FogDensity = low ? 0.0014f : 0.0010f;
        _sun.DirectionalShadowMaxDistance = low ? 60f : 95f;
        _sun.DirectionalShadowMode = high ? DirectionalLight3D.ShadowMode.Parallel4Splits : DirectionalLight3D.ShadowMode.Parallel2Splits;
        RenderingServer.DirectionalSoftShadowFilterSetQuality(high ? RenderingServer.ShadowQuality.SoftMedium : low ? RenderingServer.ShadowQuality.Hard : RenderingServer.ShadowQuality.SoftLow);
        RenderingServer.DirectionalShadowAtlasSetSize(low ? 2048 : 4096, true);
        Viewport view = GetViewport();
        view.Msaa3D = high ? Viewport.Msaa.Msaa4X : low ? Viewport.Msaa.Disabled : Viewport.Msaa.Msaa2X;
        Surfaces.Detailed = !low;
        if (OS.HasFeature("macos")) Fit();
    }

    /// <summary>
    /// Retina ekran 1080p'nin iki üç katı nokta ister. Mac'te üç boyutlu görüntü en çok bu kadar satırla çizilip büyütülür;
    /// yazılar ve göstergeler ekranın kendi çözünürlüğünde kalır.
    /// </summary>
    private void Fit()
    {
        float rows = _quality switch { Quality.High => 1200f, Quality.Medium => 1000f, _ => 800f };
        Viewport view = GetViewport();
        view.Scaling3DMode = RenderingServer.GetCurrentRenderingDriverName() == "metal" ? Viewport.Scaling3DModeEnum.MetalfxSpatial : Viewport.Scaling3DModeEnum.Fsr;
        view.Scaling3DScale = Mathf.Min(1f, rows / GetWindow().Size.Y);
    }
}
