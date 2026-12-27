using Godot;

namespace Estergon;

/// <summary>Estergon'un, Blakfy'nin ve Blakfy Studio'nun logoları. Kaynakları ve resimleri çizen betik Kaynak/logo klasöründedir.</summary>
public static partial class Logos
{
    /// <summary>Test: ekrandaki logoları bulur.</summary>
    public static readonly StringName Group = "logo";

    /// <summary>Oyunun yatay logosu; tall sancağın tepesinden surun dibine yükseklik.</summary>
    public static Control Game(float tall, int shadow) => new Logo(Ui.Art("logo_estergon"), tall, shadow);

    /// <summary>Açılışta düz zeminde tek başına duran logo.</summary>
    public static Control Alone(Slide slide) => new Logo(Ui.Art(slide.Art), slide.Tall * 900f, 0);

    /// <summary>
    /// Yükleme ekranındaki yapımcı logosu. Blakfy ile Blakfy Studio iki ayrı markadır, hiçbir ekranda yan yana gelmez: her yüklemede sıradaki görünür.
    /// next kapalıysa sıra ilerlemez (oyun açılırken ekran iki kez kurulabilir).
    /// </summary>
    public static Control Maker(bool next)
    {
        (string art, float tall) = Makers[_turn % Makers.Length];
        if (next) _turn++;
        return new Logo(Ui.Art(art), tall, 2);
    }

    /// <summary>Boyları farklıdır ki beyaz alanları eşit olsun, biri ötekinden baskın görünmesin.</summary>
    private static readonly (string Art, float Tall)[] Makers = [("logo_blakfy", 96f), ("logo_blakfy_studio", 72f)];
    private static int _turn;

    /// <summary>Resim, yazılardaki gibi gölgesiyle çizilir; hangi boyda olursa olsun kenarları pürüzsüz kalır.</summary>
    private sealed partial class Logo : Control
    {
        private readonly Texture2D _art;
        private readonly int _shadow;

        public Logo(Texture2D art, float tall, int shadow)
        {
            (_art, _shadow) = (art, shadow);
            Name = art.ResourcePath.GetFile().GetBaseName();
            CustomMinimumSize = new Vector2(Mathf.Round(tall * art.GetWidth() / art.GetHeight()), tall);
            (SizeFlagsHorizontal, SizeFlagsVertical) = (SizeFlags.ShrinkBegin, SizeFlags.ShrinkCenter);
            MouseFilter = MouseFilterEnum.Ignore;
            TextureFilter = TextureFilterEnum.LinearWithMipmaps;
            AddToGroup(Group);
        }

        public override void _Draw()
        {
            var place = new Rect2(Vector2.Zero, Size);
            for (int i = 2; i >= 0 && _shadow > 0; i--) DrawTextureRect(_art, new Rect2(Vector2.One * _shadow * (0.5f + 0.5f * i), Size), false, new Color(0f, 0f, 0f, 0.25f));
            DrawTextureRect(_art, place, false);
        }
    }
}
