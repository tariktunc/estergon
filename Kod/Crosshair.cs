using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Dört kol. Boylar 1080p ekranın noktasıdır; görünürlük yüzde.</summary>
public sealed record CrosshairArms
{
    public bool On { get; init; } = true;
    /// <summary>Yatay ve dikey kolların boyu, kalınlığı ve ortadan uzaklığı.</summary>
    public int Across { get; init; } = 4;
    public int Down { get; init; } = 4;
    public int Thick { get; init; } = 2;
    public int Gap { get; init; } = 3;
    public int Alpha { get; init; } = 100;
    /// <summary>Koşunca, zıplayınca ve ateş edince ortadan uzaklaşır mı?</summary>
    public bool Moves { get; init; }
    public bool Fires { get; init; }

    public CrosshairArms Clean() => this with
    {
        Across = CrosshairLimits.In(Across, CrosshairLimits.Length), Down = CrosshairLimits.In(Down, CrosshairLimits.Length),
        Thick = CrosshairLimits.In(Thick, CrosshairLimits.Thick), Gap = CrosshairLimits.In(Gap, CrosshairLimits.Gap), Alpha = CrosshairLimits.In(Alpha, CrosshairLimits.Part),
    };
}

/// <summary>Bir nişangâhın bütün görünüşü. Değişmez; ayar ekranı her değişiklikte yenisini yapar.</summary>
public sealed record CrosshairStyle
{
    /// <summary>0xRRGGBB.</summary>
    public int Rgb { get; init; } = 0xFFFFFF;
    public int Alpha { get; init; } = 100;

    public bool Outline { get; init; } = true;
    public int OutlineThick { get; init; } = 1;
    public int OutlineAlpha { get; init; } = 50;

    public bool Dot { get; init; }
    public int DotSize { get; init; } = 2;
    public bool DotRound { get; init; }
    public int DotAlpha { get; init; } = 100;

    /// <summary>Yarıçap çemberin dış kenarınadır.</summary>
    public bool Ring { get; init; }
    public int RingRadius { get; init; } = 10;
    public int RingThick { get; init; } = 2;

    public CrosshairArms Inner { get; init; } = new();
    public CrosshairArms Outer { get; init; } = new() { On = false, Across = 2, Down = 2, Gap = 10, Alpha = 35 };
    /// <summary>T biçimi: üst kol çizilmez.</summary>
    public bool Tee { get; init; }

    public CrosshairStyle Clean() => this with
    {
        Rgb = Rgb & 0xFFFFFF, Alpha = CrosshairLimits.In(Alpha, CrosshairLimits.Whole),
        OutlineThick = CrosshairLimits.In(OutlineThick, CrosshairLimits.Outline), OutlineAlpha = CrosshairLimits.In(OutlineAlpha, CrosshairLimits.Part),
        DotSize = CrosshairLimits.In(DotSize, CrosshairLimits.Dot), DotAlpha = CrosshairLimits.In(DotAlpha, CrosshairLimits.Part),
        RingRadius = CrosshairLimits.In(RingRadius, CrosshairLimits.Radius), RingThick = CrosshairLimits.In(RingThick, CrosshairLimits.RingThick),
        Inner = Inner.Clean(), Outer = Outer.Clean(),
    };

    public static Color ColorOf(int rgb) => Color.Color8((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
}

/// <summary>Ölçülerin alt ve üst sınırları; kaydırıcılar da bunları kullanır.</summary>
public static class CrosshairLimits
{
    public static readonly (int Min, int Max) Whole = (10, 100), Part = (0, 100), Outline = (1, 4), Dot = (1, 12), Radius = (3, 40), RingThick = (1, 8),
        Length = (0, 30), Thick = (1, 10), Gap = (0, 40);

    public static int In(int value, (int Min, int Max) range) => Math.Clamp(value, range.Min, range.Max);
}

/// <summary>Hazır seçenek. Key ayar dosyasına yazılır, değişmez.</summary>
public sealed record CrosshairPreset(string Key, string Name, CrosshairStyle Style);

/// <summary>Oyuncunun seçtiği nişangâh. Elle yapılanı ayrı durur: hazır seçenek seçmek onu silmez.</summary>
public static class CrosshairSettings
{
    /// <summary>Ayar dosyasında elle yapılanın adı.</summary>
    public const string Own = "elle";
    private const string Section = "nisangah";
    private const int White = 0xFFFFFF, Red = 0xFF0000, Green = 0x00FF00, Yellow = 0xFFFF00, Cyan = 0x00FFFF;

    public static readonly IReadOnlyList<CrosshairPreset> Presets =
    [
        new("varsayilan", "VARSAYILAN", new() { Alpha = 95, OutlineAlpha = 45, Dot = true, Inner = new() { Across = 6, Down = 6, Gap = 8, Moves = true, Fires = true } }),
        new("nokta", "NOKTA", Only(White) with { Dot = true, DotSize = 4, DotRound = true, OutlineAlpha = 100 }),
        new("kirmizi-nokta", "KIRMIZI NOKTA", Only(Red) with { Dot = true, DotSize = 4, DotRound = true, OutlineAlpha = 100 }),
        new("kare-nokta", "KARE NOKTA", Only(Cyan) with { Dot = true, DotSize = 4, OutlineAlpha = 100 }),
        new("kucuk-arti", "KÜÇÜK ARTI", Cross(White, 3, 2, 2)),
        new("dort-nokta", "DÖRT NOKTA", Cross(White, 2, 2, 2) with { OutlineAlpha = 70 }),
        new("turkuaz-arti", "TURKUAZ ARTI", Cross(Cyan, 4, 2, 3)),
        new("turkuaz-dortlu", "TURKUAZ DÖRTLÜ", Cross(Cyan, 2, 2, 3) with { OutlineAlpha = 70 }),
        new("yesil-arti", "YEŞİL ARTI", Cross(Green, 8, 2, 5)),
        new("genis-arti", "GENİŞ ARTI", Cross(White, 10, 1, 10)),
        new("noktali-arti", "NOKTALI ARTI", Cross(White, 6, 1, 4) with { Dot = true, DotSize = 1 }),
        new("yatik-arti", "YATIK ARTI", Cross(White, 10, 2, 4) with { OutlineAlpha = 100, Inner = new() { Across = 10, Down = 4, Gap = 4 } }),
        new("kalin-arti", "KALIN ARTI", Cross(White, 4, 4, 3) with { OutlineAlpha = 100 }),
        new("koyu-arti", "KOYU ARTI", Cross(0x141414, 5, 2, 3)),
        new("halka", "HALKA", Only(White) with { Ring = true, RingRadius = 7 }),
        new("noktali-halka", "NOKTALI HALKA", Only(White) with { Ring = true, RingRadius = 11, RingThick = 1, Dot = true, DotSize = 3 }),
        new("t", "T BİÇİMİ", Cross(Green, 7, 2, 4) with { Tee = true }),
        new("cift-kollu", "ÇİFT KOLLU", Cross(White, 5, 2, 3) with { Outer = new() { Across = 3, Down = 3, Gap = 12, Alpha = 50 } }),
        new("dolu-arti", "DOLU ARTI", Cross(Yellow, 5, 2, 0)),
    ];

    /// <summary>Seçili hazır seçeneğin anahtarı ya da Own.</summary>
    public static string Chosen { get; private set; } = Presets[0].Key;
    public static CrosshairStyle Custom { get; private set; } = Presets[0].Style;
    public static CrosshairStyle Current { get; private set; } = Presets[0].Style;
    /// <summary>Her değişiklikte artar; çizim buna bakıp yenilenir.</summary>
    public static int Version { get; private set; }

    private static CrosshairStyle Only(int rgb) => new() { Rgb = rgb, Inner = new() { On = false } };
    private static CrosshairStyle Cross(int rgb, int length, int thick, int gap) => new() { Rgb = rgb, Inner = new() { Across = length, Down = length, Thick = thick, Gap = gap } };

    public static void Choose(string key) => Set(key, Custom);

    /// <summary>Elle değişiklik: ELLE olarak saklanır ve seçilir.</summary>
    public static void Edit(CrosshairStyle style) => Set(Own, style);

    /// <summary>Oyunla gelen hâline döner; elle yapılan da silinir. Kaydetmez.</summary>
    public static void Reset() => Set(Presets[0].Key, Presets[0].Style);

    private static void Set(string key, CrosshairStyle custom)
    {
        Custom = custom.Clean();
        CrosshairPreset? preset = Presets.FirstOrDefault(p => p.Key == key);
        Chosen = key == Own ? Own : (preset ??= Presets[0]).Key;
        Current = preset?.Style ?? Custom;
        Version++;
    }

    public static void Load(ConfigFile file) =>
        Set(file.GetValue(Section, "secili", Presets[0].Key).AsString(), CrosshairCode.TryRead(file.GetValue(Section, Own, "").AsString(), out CrosshairStyle saved) ? saved : Presets[0].Style);

    public static void Save(ConfigFile file)
    {
        file.SetValue(Section, "secili", Chosen);
        file.SetValue(Section, Own, CrosshairCode.Write(Custom));
    }
}

/// <summary>Nişangâhı arkadaşa gönderilen kısa yazıya çevirir. Yaygın "0;P;c;1;o;1;…" biçimindeki kodları da okur.</summary>
public static class CrosshairCode
{
    private const string Mark = "NK1-";
    private const int Bytes = 24, Longest = 600;

    public static string Write(CrosshairStyle style)
    {
        CrosshairStyle s = style.Clean();
        byte[] data = new byte[Bytes];
        data[0] = Bits(s.Outline, s.Dot, s.DotRound, s.Ring, s.Tee, s.Inner.On, s.Outer.On);
        data[1] = Bits(s.Inner.Moves, s.Inner.Fires, s.Outer.Moves, s.Outer.Fires);
        (data[2], data[3], data[4]) = ((byte)(s.Rgb >> 16), (byte)(s.Rgb >> 8), (byte)s.Rgb);
        int[] sizes =
        [
            s.Alpha, s.OutlineThick, s.OutlineAlpha, s.DotSize, s.DotAlpha,
            s.Inner.Across, s.Inner.Down, s.Inner.Thick, s.Inner.Gap, s.Inner.Alpha,
            s.Outer.Across, s.Outer.Down, s.Outer.Thick, s.Outer.Gap, s.Outer.Alpha,
            s.RingRadius, s.RingThick,
        ];
        for (int i = 0; i < sizes.Length; i++) data[5 + i] = (byte)sizes[i];
        int sum = Sum(data);
        (data[22], data[23]) = ((byte)(sum >> 8), (byte)sum);
        return Mark + Convert.ToBase64String(data).Replace('+', '-').Replace('/', '_');
    }

    /// <summary>Tanınmayan, bozuk ya da çok uzun yazıda false. Okunan değerler her zaman sınırların içindedir.</summary>
    public static bool TryRead(string? text, out CrosshairStyle style)
    {
        style = CrosshairSettings.Presets[0].Style;
        if (text is null || text.Length > Longest) return false;
        text = text.Trim().Trim('"', '\'', '`').Trim();
        CrosshairStyle? read = text.StartsWith(Mark, StringComparison.Ordinal) ? Own(text[Mark.Length..]) : text.StartsWith("0;", StringComparison.Ordinal) ? Common(text) : null;
        if (read is null) return false;
        style = read.Clean();
        return true;
    }

    private static CrosshairStyle? Own(string text)
    {
        byte[] data = new byte[Bytes];
        if (text.Length != Bytes / 3 * 4 || !Convert.TryFromBase64String(text.Replace('-', '+').Replace('_', '/'), data, out int count) || count != Bytes) return null;
        if (Sum(data) != (data[22] << 8 | data[23])) return null;
        bool On(int at, int bit) => (data[at] >> bit & 1) == 1;
        CrosshairArms Arms(int at, int on, int moves) => new()
        {
            On = On(0, on), Moves = On(1, moves), Fires = On(1, moves + 1),
            Across = data[at], Down = data[at + 1], Thick = data[at + 2], Gap = data[at + 3], Alpha = data[at + 4],
        };
        return new()
        {
            Rgb = data[2] << 16 | data[3] << 8 | data[4], Alpha = data[5],
            Outline = On(0, 0), OutlineThick = data[6], OutlineAlpha = data[7],
            Dot = On(0, 1), DotRound = On(0, 2), DotSize = data[8], DotAlpha = data[9],
            Inner = Arms(10, 5, 0), Outer = Arms(15, 6, 2), Tee = On(0, 4),
            Ring = On(0, 3), RingRadius = data[20], RingThick = data[21],
        };
    }

    private static byte Bits(params bool[] flags)
    {
        int bits = 0;
        for (int i = 0; i < flags.Length; i++) if (flags[i]) bits |= 1 << i;
        return (byte)bits;
    }

    /// <summary>Elle bozulmuş ya da eksik kopyalanmış kodu yakalar.</summary>
    private static int Sum(byte[] data)
    {
        int sum = 0x4E4B;
        for (int i = 0; i < 22; i++) sum = (sum * 31 + data[i]) & 0xFFFF;
        return sum;
    }

    // ---------------------------------------------------------------- Yaygın biçim

    /// <summary>Yaygın kodların hazır renkleri; 8 özel renktir (u alanı).</summary>
    private static readonly int[] Colors = [0xFFFFFF, 0x00FF00, 0x7FFF00, 0xDFFF00, 0xFFFF00, 0x00FFFF, 0xFF00FF, 0xFF0000];

    /// <summary>
    /// "0;" ile başlar; P ana nişangâh, A nişan alırken, S dürbünsüz tüfek bölümüdür, yalnız P okunur. Ardından alan;değer çiftleri gelir,
    /// yazılmayan alan o biçimin varsayılanıdır. Bilinmeyen alan atlanır, çift bozuksa kodun tamamı reddedilir.
    /// </summary>
    private static CrosshairStyle? Common(string text)
    {
        string[] parts = text.Split(';');
        var values = new Dictionary<string, float>();
        int custom = 0xFFFFFF;
        string section = "", seen = "";
        for (int i = 1; i < parts.Length;)
        {
            string key = parts[i++];
            if (key is "P" or "A" or "S")
            {
                if (seen.Contains(key)) return null;
                seen += section = key;
                continue;
            }
            if (key.Length is 0 or > 2 || !key.All(char.IsAsciiLetterOrDigit) || i >= parts.Length) return null;
            string value = parts[i++];
            if (value.Length is 6 or 8 && value.All(char.IsAsciiHexDigit) && key is "u" or "t")
            {
                if (section == "P" && key == "u") custom = int.Parse(value[..6], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
                if (key == "u" || section == "S") continue;
            }
            if (!float.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out float number) || !float.IsFinite(number)) return null;
            if (section == "P") values[key] = number;
        }

        float Number(string key, float normal, float max) => Math.Clamp(values.GetValueOrDefault(key, normal), 0f, max);
        int Whole(string key, int normal, int max) => (int)MathF.Round(Number(key, normal, max));
        int Percent(string key, float normal) => (int)MathF.Round(Number(key, normal, 1f) * 100f);
        bool On(string key, bool normal) => Whole(key, normal ? 1 : 0, 1) != 0;
        CrosshairArms Arms(string set, int length, int gap, float alpha, bool moves)
        {
            int thick = Whole(set + "t", 2, 10), across = Whole(set + "l", length, 20);
            bool fires = On(set + "f", true);
            return new()
            {
                On = On(set + "b", true) && thick > 0, Thick = thick, Across = across,
                Down = On(set + "g", false) ? Whole(set + "v", length, 20) : across,
                // Ateşte açılan kollar o biçimde dururken de dört nokta uzakta çizilir; m alanı bunu kapatır.
                Gap = Whole(set + "o", gap, 40) + (fires && !On("m", false) ? 4 : 0),
                Alpha = Percent(set + "a", alpha), Moves = On(set + "m", moves), Fires = fires,
            };
        }
        int color = Whole("c", 0, 8);
        return new()
        {
            Rgb = color == 8 ? custom : Colors[color],
            Outline = On("h", true), OutlineThick = Whole("t", 1, 6), OutlineAlpha = Percent("o", 0.5f),
            Dot = On("d", false), DotSize = Whole("z", 2, 6), DotAlpha = Percent("a", 1f),
            Inner = Arms("0", 6, 3, 0.8f, false), Outer = Arms("1", 2, 10, 0.35f, true),
        };
    }
}

/// <summary>Sapmanın kolları kaç nokta açtığı. Hareket ve ateş ayrı tutulur, her kol takımı kendi ayarına göre ikisini de kullanır.</summary>
public sealed class CrosshairOpening
{
    /// <summary>Kolların durduğu yerden en çok uzaklaşması (1080p noktası).</summary>
    public const float Most = 10f;
    private float _move, _fire;

    public float Move => Mathf.Snapped(_move, 0.25f);
    public float Fire => Mathf.Snapped(_fire, 0.25f);

    /// <summary>
    /// Yürürken ve ateşte açılma yalnız görüntüdür: mermi yine nişan alınan yere gider. Zıplama ve dürbünsüz nişancı gerçekten saptırır, onlarda
    /// kollar gerçek açının üçte biri kadar açılır. Duran oyuncuda kollar ayarlandığı yerdedir.
    /// </summary>
    public void Update(Soldier me, float fov, float delta)
    {
        float Points(float degrees) => Mathf.Tan(Mathf.DegToRad(degrees)) / Mathf.Tan(Mathf.DegToRad(fov * 0.5f)) * 540f * 0.33f;
        float still = Points(Mathf.Min(me.Weapon.Spec.HipSpread, Arsenal.Of(WeaponKind.Carbine).HipSpread)), real = Points(me.Spread) - still;
        float pace = Mathf.Min(1f, new Vector2(me.Velocity.X, me.Velocity.Z).Length() / 5f), eased = Mathf.Lerp(1f, 0.18f, me.AimAmount);
        float follow = 1f - Mathf.Exp(-20f * delta);
        _move = Mathf.Lerp(_move, Mathf.Clamp(Mathf.Max(real, 5f * pace * eased), 0f, Most), follow);
        _fire = Mathf.Lerp(_fire, me.Weapon.JustFired ? 4f * eased : 0f, follow);
    }
}

/// <summary>
/// Nişangâhın çizimi. Kollar ve kare nokta ekran noktalarına oturan dolu dikdörtgenlerdir; çember ve yuvarlak nokta küçük bir resme bir kez çizilir.
/// Maçtaki, ayar ekranındaki ve denemelerdeki görüntü aynı plandan çıkar.
/// </summary>
public static class Crosshair
{
    public readonly record struct Bar(Rect2I Box, Color Color);
    public readonly record struct Disc(Vector2I Corner, DiscLook Look);
    /// <summary>Çap, çizgi (yarıçapsa dolu daire) ve dış çizgi ekran noktasıdır.</summary>
    public readonly record struct DiscLook(int Across, int Thick, int Edge, Color Ink, Color EdgeInk);

    private static readonly List<Bar> _bars = [];
    private static readonly List<Disc> _discs = [];
    private static readonly List<(Rect2I Box, float Alpha)> _fills = [];
    private static readonly List<int> _columns = [], _rows = [];
    private static readonly Dictionary<DiscLook, ImageTexture> _pictures = [];

    /// <summary>1080p'deki bir noktanın bu ekranda kaç nokta olduğu.</summary>
    public static float UnitOf(Viewport view) => view.GetFinalTransform().Scale.Y * view.GetVisibleRect().Size.Y / 1080f;

    /// <summary>
    /// at: ortası (on'un kendi ölçüsünde). held: çizenin elinde tuttuğu resimler; ortak depo boşalınca ekrandaki resim silinmesin.
    /// zoom: ayar ekranında büyütme; noktaları olduğu gibi büyütür.
    /// </summary>
    public static void Draw(CanvasItem on, List<ImageTexture> held, Vector2 at, CrosshairStyle style, float opacity = 1f, float move = 0f, float fire = 0f, int zoom = 1)
    {
        Viewport view = on.GetViewport();
        Transform2D screen = view.GetFinalTransform() * on.GetGlobalTransformWithCanvas();
        // Ortası iki noktanın sınırına (çift genişlik) ya da bir noktanın içine (tek genişlik) düşebilir; arası kabul edilmez.
        Vector2 middle = ((screen * at) * 2f + Vector2.One * 0.02f).Floor() * 0.5f, whole = middle.Floor();
        Plan(style, UnitOf(view), zoom == 1 ? middle - whole : Vector2.Zero, move, fire, out IReadOnlyList<Bar> bars, out IReadOnlyList<Disc> discs);
        on.DrawSetTransformMatrix(screen.AffineInverse() * new Transform2D(0f, Vector2.One * zoom, 0f, whole));
        held.Clear();
        foreach (Disc disc in discs)
        {
            ImageTexture picture = PictureOf(disc.Look);
            held.Add(picture);
            on.DrawTextureRect(picture, new Rect2(disc.Corner, picture.GetSize()), false, new Color(1f, 1f, 1f, opacity));
        }
        foreach (Bar bar in bars) on.DrawRect(bar.Box, bar.Color with { A = bar.Color.A * opacity });
        on.DrawSetTransformMatrix(Transform2D.Identity);
    }

    /// <summary>Ortadan en uzak noktası (ekran noktası).</summary>
    public static int Reach(CrosshairStyle style, float unit)
    {
        Plan(style, unit, Vector2.Zero, 0f, 0f, out IReadOnlyList<Bar> bars, out IReadOnlyList<Disc> discs);
        int reach = 0;
        foreach (Bar bar in bars) reach = Math.Max(reach, Math.Max(Math.Max(-bar.Box.Position.X, -bar.Box.Position.Y), Math.Max(bar.Box.End.X, bar.Box.End.Y)));
        foreach (Disc disc in discs) reach = Math.Max(reach, -disc.Corner.X);
        return reach;
    }

    /// <summary>Nişangâhı ekran noktalarına böler. offset: ortanın tam noktadan sapması (0 ya da yarım). Listeler bir sonraki çağrıya kadar geçerlidir.</summary>
    public static void Plan(CrosshairStyle style, float unit, Vector2 offset, float move, float fire, out IReadOnlyList<Bar> bars, out IReadOnlyList<Disc> discs)
    {
        _bars.Clear();
        _discs.Clear();
        _fills.Clear();
        (bars, discs) = (_bars, _discs);

        int Points(float size) => size <= 0f ? 0 : Math.Max(1, (int)MathF.Floor(size * unit + 0.5f));
        Vector2I Start(int size) => new(Mathf.FloorToInt(offset.X - size * 0.5f + 0.01f), Mathf.FloorToInt(offset.Y - size * 0.5f + 0.01f));

        float alpha = style.Alpha * 0.01f;
        int edge = style.Outline ? Points(style.OutlineThick) : 0;
        Color ink = CrosshairStyle.ColorOf(style.Rgb);
        // Koyu renkte siyah çizgi görünmez, beyaza döner.
        Color edgeInk = (Math.Max(ink.R, Math.Max(ink.G, ink.B)) < 0.25f ? Godot.Colors.White : Godot.Colors.Black) with { A = style.OutlineAlpha * 0.01f * alpha };

        // Kalınlığı tek sayı olan kolların ortası bir noktanın içindedir; çember de onlarla aynı ortaya oturur.
        int thick = style.Inner.On ? style.Inner.Thick : style.Outer.On ? style.Outer.Thick : style.DotSize, odd = Points(thick) & 1;
        if (style.Ring) Round(Points(style.RingRadius) * 2 + odd, Points(style.RingThick), 1f);
        if (style.Dot)
        {
            int size = Points(style.DotSize);
            if (style.DotRound && size > 2) Round(size, size, style.DotAlpha * 0.01f);
            else _fills.Add((new Rect2I(Start(size), size, size), style.DotAlpha * 0.01f));
        }
        Arms(style.Inner);
        Arms(style.Outer);
        Flatten(ink with { A = alpha }, edge, edgeInk);

        void Arms(CrosshairArms arms)
        {
            if (!arms.On) return;
            int wide = Points(arms.Thick), core = wide & 1, across = Points(arms.Across), down = Points(arms.Down);
            float open = Math.Min(CrosshairOpening.Most, (arms.Moves ? move : 0f) + (arms.Fires ? fire : 0f));
            int gap = Points(arms.Gap) + (int)MathF.Floor(open * unit + 0.5f);
            Vector2I c = Start(core), side = Start(wide);
            float part = arms.Alpha * 0.01f;
            if (across > 0)
            {
                _fills.Add((new Rect2I(c.X - gap - across, side.Y, across, wide), part));
                _fills.Add((new Rect2I(c.X + core + gap, side.Y, across, wide), part));
            }
            if (down > 0)
            {
                _fills.Add((new Rect2I(side.X, c.Y + core + gap, wide, down), part));
                if (!style.Tee) _fills.Add((new Rect2I(side.X, c.Y - gap - down, wide, down), part));
            }
        }

        void Round(int size, int line, float part) =>
            _discs.Add(new Disc(Start(size + edge * 2), new DiscLook(size, Math.Min(line, (size + 1) / 2), edge, ink with { A = alpha * part }, edgeInk)));
    }

    /// <summary>
    /// Üst üste binen kutuları örtüşmeyen parçalara böler: saydam kollar kesiştikleri yerde koyulaşmaz, dış çizgi yalnız biçimin dışında kalır.
    /// </summary>
    private static void Flatten(Color ink, int edge, Color edgeInk)
    {
        if (_fills.Count == 0) return;
        _columns.Clear();
        _rows.Clear();
        foreach ((Rect2I box, _) in _fills)
            foreach (int grow in edge > 0 ? [0, edge] : new[] { 0 })
            {
                _columns.Add(box.Position.X - grow);
                _columns.Add(box.End.X + grow);
                _rows.Add(box.Position.Y - grow);
                _rows.Add(box.End.Y + grow);
            }
        _columns.Sort();
        _rows.Sort();
        for (int y = 0; y + 1 < _rows.Count; y++)
        {
            int first = _bars.Count, height = _rows[y + 1] - _rows[y];
            if (height == 0) continue;
            Color last = default;
            for (int x = 0; x + 1 < _columns.Count; x++)
            {
                int width = _columns[x + 1] - _columns[x];
                if (width == 0) continue;
                Color color = At(new Vector2I(_columns[x], _rows[y]));
                if (color.A > 0f && color == last && _bars.Count > first)
                {
                    Bar bar = _bars[^1];
                    _bars[^1] = bar with { Box = new Rect2I(bar.Box.Position, bar.Box.Size.X + width, bar.Box.Size.Y) };
                }
                else if (color.A > 0f) _bars.Add(new Bar(new Rect2I(_columns[x], _rows[y], width, height), color));
                last = color;
            }
            // Üstteki satırda aynı yerde aynı renk varsa o parça uzar.
            for (int i = _bars.Count - 1; i >= first; i--)
                for (int j = 0; j < first; j++)
                {
                    (Bar up, Bar low) = (_bars[j], _bars[i]);
                    if (up.Color != low.Color || up.Box.Position.X != low.Box.Position.X || up.Box.Size.X != low.Box.Size.X || up.Box.End.Y != low.Box.Position.Y) continue;
                    _bars[j] = up with { Box = new Rect2I(up.Box.Position, up.Box.Size.X, up.Box.Size.Y + low.Box.Size.Y) };
                    _bars.RemoveAt(i);
                    break;
                }
        }

        Color At(Vector2I point)
        {
            float part = -1f;
            bool near = false;
            foreach ((Rect2I box, float alpha) in _fills)
            {
                if (box.HasPoint(point)) part = Math.Max(part, alpha);
                else near |= edge > 0 && box.Grow(edge).HasPoint(point);
            }
            return part >= 0f ? ink with { A = ink.A * part } : near ? edgeInk : default;
        }
    }

    private static ImageTexture PictureOf(DiscLook look)
    {
        if (_pictures.TryGetValue(look, out ImageTexture? picture)) return picture;
        if (_pictures.Count >= 64) _pictures.Clear(); // Kaydırıcı oynarken birikmesin.
        return _pictures[look] = ImageTexture.CreateFromImage(ImageOf(look));
    }

    /// <summary>Kenarı yumuşak daire ya da çember; her noktanın rengi kapladığı alan kadardır.</summary>
    public static Image ImageOf(DiscLook look)
    {
        int size = look.Across + look.Edge * 2;
        float outer = look.Across * 0.5f, inner = outer - look.Thick;
        byte[] data = new byte[size * size * 4];
        for (int y = 0, i = 0; y < size; y++)
            for (int x = 0; x < size; x++, i += 4)
            {
                float far = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).Length();
                float Inside(float radius) => radius <= 0f ? 0f : Math.Clamp(radius - far + 0.5f, 0f, 1f);
                float fill = Inside(outer) - Inside(inner), edge = Math.Max(0f, Inside(outer + look.Edge) - Inside(inner - look.Edge) - fill);
                float a = fill * look.Ink.A, b = edge * look.EdgeInk.A, all = a + b;
                if (all <= 0f) continue;
                Color mixed = (look.Ink * a + look.EdgeInk * b) / all;
                (data[i], data[i + 1], data[i + 2], data[i + 3]) = (Byte(mixed.R), Byte(mixed.G), Byte(mixed.B), Byte(all));
            }
        return Image.CreateFromData(size, size, false, Image.Format.Rgba8, data);

        static byte Byte(float value) => (byte)Math.Clamp((int)(value * 255f + 0.5f), 0, 255);
    }
}
