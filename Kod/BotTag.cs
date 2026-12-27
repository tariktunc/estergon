using Godot;

namespace Estergon;

/// <summary>
/// Bot adının önündeki küçük soluk "BOT" rozeti; adın göründüğü her yer bunu kullanır.
/// Yazının parçası değildir, kendi rengi ve zemini vardır: adına "BOT" yazan bir oyuncu bot sanılmaz.
/// Kimin bot olduğunu Soldier.IsBot söyler (yerlerden gelir, konuklarda da bilinir).
/// </summary>
public partial class BotTag : Control
{
    public const string Word = "BOT";
    /// <summary>Rozetle ad arasındaki boşluk.</summary>
    public const float Gap = 6f;
    private const float Head = 30f, Name3D = 44f; // Baş üstü yazılarının boyu

    private static readonly Color Fill = new("8d9ba4"), Ink = new("12161a");

    private readonly int _size;

    public BotTag() : this(21) { }

    /// <summary>size: yanındaki adın yazı boyu.</summary>
    public BotTag(int size)
    {
        _size = size;
        CustomMinimumSize = Measure(size);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    private static int Letters(int size) => Mathf.RoundToInt(size * 0.68f);

    /// <summary>Verilen boydaki adın yanına konan rozetin eni ve boyu.</summary>
    public static Vector2 Measure(int size)
    {
        int letters = Letters(size);
        return new Vector2(Mathf.Ceil(Ui.Bold.GetStringSize(Word, fontSize: letters).X + letters * 0.6f), Mathf.Ceil(letters * 1.18f));
    }

    /// <summary>Rozetin ve ardındaki boşluğun yeri (bot değilse 0); eni sınırlı satırda ad bu kadar daralır.</summary>
    public static float Room(Soldier soldier, int size, float gap) => soldier.IsBot ? Measure(size).X + gap : 0f;

    public override void _Draw() => Paint(this, Size * 0.5f, _size);

    public static void Paint(CanvasItem on, Vector2 center, int size)
    {
        int letters = Letters(size);
        Vector2 box = Measure(size), corner = center - box * 0.5f;
        Ui.Fill(on, new Rect2(corner, box), Fill with { A = 0.85f }, 4);
        float baseline = center.Y + (Ui.Bold.GetAscent(letters) - Ui.Bold.GetDescent(letters)) * 0.5f;
        on.DrawString(Ui.Bold, new Vector2(corner.X, baseline), Word, HorizontalAlignment.Center, box.X, letters, Ink);
    }

    /// <summary>Asker botsa sıraya rozet ekler; ad hemen ardından eklenir.</summary>
    public static void Add(Container row, Soldier soldier, int size)
    {
        if (soldier.IsBot) row.AddChild(new BotTag(size));
    }

    /// <summary>Elle yerleştirilen satırda ad, rozet varsa onun sağından başlar.</summary>
    public void Beside(Label name, Soldier? soldier, float left)
    {
        Visible = soldier is { IsBot: true };
        Position = new Vector2(left, Mathf.Round((name.Size.Y - CustomMinimumSize.Y) * 0.5f));
        name.OffsetLeft = Visible ? left + CustomMinimumSize.X + Gap : left;
    }

    /// <summary>Ortalanmış çizim yazısının önüne rozet koyar; ikisi birlikte ortada kalsın diye adın kayacağı kadarını döner.</summary>
    public static float PaintBefore(CanvasItem on, Vector2 at, string name, Font font, int size)
    {
        float wide = Measure(size).X, shift = (wide + Gap) * 0.5f, half = font.GetStringSize(name, fontSize: size).X * 0.5f;
        Paint(on, new Vector2(at.X + shift - half - Gap - wide * 0.5f, at.Y - (font.GetAscent(size) - font.GetDescent(size)) * 0.5f), size);
        return shift;
    }

    // ---------------------------------------------------------------- Baş üstü

    /// <summary>Rozet, en son hangi ada göre yerleştiğini bilir: her karede sorulur, yazıyı motordan okumak her seferinde yeni metin üretir.</summary>
    private sealed partial class HeadTag : Label3D
    {
        public Shown<(string Name, bool Bot)> State;
    }

    /// <summary>Askerin başının üstündeki ad etiketine bağlı ikinci yazı; onunla görünür ve kaybolur.</summary>
    public static Label3D Overhead(Label3D name)
    {
        var tag = new HeadTag
        {
            Text = Word, Font = Ui.Bold, Billboard = name.Billboard, Modulate = Fill.Lightened(0.35f),
            OutlineSize = 8, OutlineModulate = name.OutlineModulate, FontSize = (int)Head, PixelSize = name.PixelSize,
            FixedSize = false, NoDepthTest = true, Visible = false,
        };
        name.AddChild(tag);
        return tag;
    }

    /// <summary>Ad ya da asker değişince iki yazıyı yan yana ortalar.</summary>
    public static void Arrange(Label3D name, Label3D tag, Soldier soldier)
    {
        if (!((HeadTag)tag).State.Changed((soldier.DisplayName, soldier.IsBot))) return;
        name.Text = soldier.DisplayName;
        tag.Visible = soldier.IsBot;
        float wide = Ui.Bold.GetStringSize(Word, fontSize: (int)Head).X + 10f, all = wide + Ui.Bold.GetStringSize(name.Text, fontSize: (int)Name3D).X;
        name.Offset = soldier.IsBot ? new Vector2(wide * 0.5f, 0f) : Vector2.Zero;
        tag.Offset = new Vector2((wide - 10f - all) * 0.5f, 0f);
    }
}
