using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Bir nişangâhın bütün görünüşü. Boylar 1080p ekranın noktasıdır. Değişmez; ayar ekranı her değişiklikte yenisini yapar.</summary>
public sealed record CrosshairStyle
{
    /// <summary>Koşunca, zıplayınca ve ateş edince kollar ortadan uzaklaşır mı?</summary>
    public bool Moves { get; init; }
    public int Length { get; init; } = 5;
    public int Thick { get; init; } = 2;
    /// <summary>Kolların ortadan uzaklığı. Sıfırda kollar birleşir, eksi değer kolları ortaya çekip kısaltır.</summary>
    public int Gap { get; init; } = 2;
    /// <summary>Ortadaki kare nokta; kollar kadar kalındır.</summary>
    public bool Dot { get; init; }
    /// <summary>T biçimi: üst kol çizilmez.</summary>
    public bool Tee { get; init; }
    /// <summary>Dış çizginin kalınlığı; 0 çizgi yok demektir.</summary>
    public int Outline { get; init; } = 1;
    /// <summary>0xRRGGBB.</summary>
    public int Rgb { get; init; } = 0x00FF00;
    /// <summary>Görünürlük, yüzde.</summary>
    public int Alpha { get; init; } = 100;

    public CrosshairStyle Clean() => this with
    {
        Length = CrosshairLimits.In(Length, CrosshairLimits.Length), Thick = CrosshairLimits.In(Thick, CrosshairLimits.Thick), Gap = CrosshairLimits.In(Gap, CrosshairLimits.Gap),
        Outline = CrosshairLimits.In(Outline, CrosshairLimits.Outline), Alpha = CrosshairLimits.In(Alpha, CrosshairLimits.Alpha), Rgb = Rgb & 0xFFFFFF,
    };

    public static Color ColorOf(int rgb) => Color.Color8((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
}

/// <summary>Ölçülerin alt ve üst sınırları; kaydırıcılar da bunları kullanır.</summary>
public static class CrosshairLimits
{
    public static readonly (int Min, int Max) Length = (0, 20), Thick = (1, 6), Gap = (-5, 15), Outline = (0, 3), Alpha = (10, 100);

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
    private const int White = 0xFFFFFF, Yellow = 0xFFFF00, Cyan = 0x00FFFF, Pink = 0xFF5AD2;

    /// <summary>Hepsi küçüktür; her biri ötekilerden başka biçimdedir.</summary>
    public static readonly IReadOnlyList<CrosshairPreset> Presets =
    [
        new("varsayilan", "VARSAYILAN", new()),
        new("kucuk-arti", "KÜÇÜK ARTI", new() { Length = 3, Gap = 1, Rgb = White }),
        new("ince-arti", "İNCE ARTI", new() { Length = 6, Thick = 1, Rgb = Cyan }),
        new("dolu-arti", "DOLU ARTI", new() { Length = 4, Gap = 0, Rgb = Yellow }),
        new("noktali-arti", "NOKTALI ARTI", new() { Length = 4, Gap = 3, Dot = true, Rgb = White }),
        new("dort-nokta", "DÖRT NOKTA", new() { Length = 2, Rgb = Pink }),
        new("nokta", "NOKTA", new() { Length = 0, Thick = 3, Dot = true, Rgb = White }),
        new("t", "T BİÇİMİ", new() { Tee = true, Rgb = Cyan }),
        new("acilan-arti", "AÇILAN ARTI", new() { Length = 4, Moves = true, Rgb = White }),
    ];

    /// <summary>Seçili hazır seçeneğin anahtarı ya da Own.</summary>
    public static string Chosen { get; private set; } = Presets[0].Key;
    public static CrosshairStyle Custom { get; private set; } = Presets[0].Style;
    public static CrosshairStyle Current { get; private set; } = Presets[0].Style;
    /// <summary>Her değişiklikte artar; çizim buna bakıp yenilenir.</summary>
    public static int Version { get; private set; }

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

    public static void Load(ConfigFile file)
    {
        (string chosen, string code) = (file.GetValue(Section, "secili", "").AsString(), file.GetValue(Section, Own, "").AsString());
        if (OldCrosshair.Read(code) is not null) (chosen, code) = OldCrosshair.Renew(chosen, code);
        Set(chosen, CrosshairCode.TryRead(code, out CrosshairStyle saved) ? saved : Presets[0].Style);
    }

    public static void Save(ConfigFile file)
    {
        file.SetValue(Section, "secili", Chosen);
        file.SetValue(Section, Own, CrosshairCode.Write(Custom));
    }
}

/// <summary>Nişangâhı arkadaşa gönderilen 16 harflik yazıya çevirir. 0.5.0'ın kodlarını da okur.</summary>
public static class CrosshairCode
{
    private const string Mark = "NK2-";
    private const int Bytes = 9, Longest = 100, Shift = 64;

    public static string Write(CrosshairStyle style)
    {
        CrosshairStyle s = style.Clean();
        int flags = (s.Moves ? 1 : 0) | (s.Dot ? 2 : 0) | (s.Tee ? 4 : 0) | s.Outline << 4;
        byte[] data = [(byte)flags, (byte)(s.Rgb >> 16), (byte)(s.Rgb >> 8), (byte)s.Rgb, (byte)s.Alpha, (byte)s.Length, (byte)s.Thick, (byte)(s.Gap + Shift), 0];
        data[^1] = Sum(data);
        return Mark + Convert.ToBase64String(data).Replace('+', '-').Replace('/', '_');
    }

    /// <summary>Tanınmayan, bozuk ya da çok uzun yazıda false. Okunan değerler her zaman sınırların içindedir.</summary>
    public static bool TryRead(string? text, out CrosshairStyle style)
    {
        style = CrosshairSettings.Presets[0].Style;
        if (text is null || text.Length > Longest) return false;
        text = text.Trim().Trim('"', '\'', '`').Trim();
        if ((text.StartsWith(Mark, StringComparison.Ordinal) ? Read(text[Mark.Length..]) : OldCrosshair.Read(text)) is not { } read) return false;
        style = read.Clean();
        return true;
    }

    private static CrosshairStyle? Read(string text)
    {
        if (Decode(text, Bytes) is not { } data || data[^1] != Sum(data)) return null;
        return new()
        {
            Moves = (data[0] & 1) != 0, Dot = (data[0] & 2) != 0, Tee = (data[0] & 4) != 0, Outline = data[0] >> 4,
            Rgb = data[1] << 16 | data[2] << 8 | data[3], Alpha = data[4], Length = data[5], Thick = data[6], Gap = data[7] - Shift,
        };
    }

    /// <summary>Kodun taşıdığı baytlar; boyu ya da harfleri yanlışsa yok.</summary>
    public static byte[]? Decode(string text, int bytes)
    {
        byte[] data = new byte[bytes];
        return text.Length == bytes / 3 * 4 && Convert.TryFromBase64String(text.Replace('-', '+').Replace('_', '/'), data, out int count) && count == bytes ? data : null;
    }

    /// <summary>Elle bozulmuş ya da eksik kopyalanmış kodu yakalar (CRC-8): tek harf hatası her zaman ortaya çıkar.</summary>
    private static byte Sum(byte[] data)
    {
        int sum = 0x4E;
        foreach (byte part in data.AsSpan(..^1))
        {
            sum ^= part;
            for (int bit = 0; bit < 8; bit++) sum = (sum & 0x80) != 0 ? (sum << 1 ^ 0x07) & 0xFF : sum << 1;
        }
        return (byte)sum;
    }
}

/// <summary>
/// 0.5.0'ın nişangâhı: yatay ve dikey kol, iç ve dış kol, çember ayrı ayrı ayarlanırdı. Ayar dosyasındaki seçim ve arkadaştan gelen
/// eski kod bugünkü tek uzunluk, tek kalınlık, tek boşluğa çevrilir.
/// </summary>
public static class OldCrosshair
{
    private const string Mark = "NK1-";
    /// <summary>Artık olmayan büyük varsayılan; ona dokunmamış oyuncunun ELLE'si de budur.</summary>
    private const string Default = "NK1-IwP___9fAS0CZAYGAghkAgICCiMKAqGO";

    /// <summary>Kalkan hazır seçeneklerin bugün en yakını. Yazmayan kendi adıyla sürer.</summary>
    private static readonly Dictionary<string, string> Nearest = new()
    {
        ["kirmizi-nokta"] = "nokta", ["kare-nokta"] = "nokta", ["halka"] = "nokta", ["noktali-halka"] = "noktali-arti", ["turkuaz-dortlu"] = "dort-nokta", ["turkuaz-arti"] = "ince-arti",
        ["genis-arti"] = "ince-arti", ["yesil-arti"] = "varsayilan", ["yatik-arti"] = "kucuk-arti", ["kalin-arti"] = "kucuk-arti", ["koyu-arti"] = "kucuk-arti", ["cift-kollu"] = "kucuk-arti",
    };

    /// <summary>Eski seçimin ve eski ELLE kodunun bugünkü karşılığı. Büyük varsayılanı kullanan yeni küçük varsayılana geçer.</summary>
    public static (string Chosen, string Code) Renew(string chosen, string code) =>
        code == Default && chosen == CrosshairSettings.Own ? (CrosshairSettings.Presets[0].Key, "") : (Nearest.GetValueOrDefault(chosen, chosen), code == Default ? "" : code);

    /// <summary>Eski kod değilse ya da bozuksa null.</summary>
    public static CrosshairStyle? Read(string text)
    {
        if (!text.StartsWith(Mark, StringComparison.Ordinal) || CrosshairCode.Decode(text[Mark.Length..], 24) is not { } data) return null;
        int sum = 0x4E4B;
        foreach (byte part in data.AsSpan(..22)) sum = (sum * 31 + part) & 0xFFFF;
        if (sum != (data[22] << 8 | data[23])) return null;

        bool On(int bit) => (data[0] >> bit & 1) == 1;
        bool outline = On(0) && data[7] > 0, dot = On(1), arms = On(5) || On(6), outer = !On(5);
        var style = new CrosshairStyle { Rgb = data[2] << 16 | data[3] << 8 | data[4], Alpha = data[5], Outline = outline ? data[6] : 0, Dot = dot, Tee = On(4) };
        if (!arms) return dot ? style with { Length = 0, Thick = data[8] } : style; // Yalnız çemberse bugünkü küçük kollar gelir.
        int at = outer ? 15 : 10;
        return style with
        {
            Length = (data[at] + data[at + 1] + 1) / 2, Thick = data[at + 2], Gap = data[at + 3], Alpha = data[5] * data[at + 4] / 100, Moves = (data[1] >> (outer ? 2 : 0) & 3) != 0,
        };
    }
}

/// <summary>Sapmanın kolları kaç nokta açtığı.</summary>
public sealed class CrosshairOpening
{
    /// <summary>Kolların durduğu yerden en çok uzaklaşması (1080p noktası).</summary>
    public const float Most = 10f;
    private float _move, _fire;

    public float Now => Mathf.Snapped(Mathf.Min(Most, _move + _fire), 0.25f);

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
/// Nişangâhın çizimi: ekran noktalarına oturan dolu dikdörtgenler. Maçtaki, ayar ekranındaki ve denemelerdeki görüntü aynı plandan, aynı boyda çıkar.
/// </summary>
public static class Crosshair
{
    public readonly record struct Bar(Rect2I Box, Color Color);

    private static readonly List<Bar> _bars = [];
    private static readonly List<Rect2I> _fills = [];
    private static readonly List<int> _columns = [], _rows = [];

    /// <summary>1080p'deki bir noktanın bu ekranda kaç nokta olduğu.</summary>
    public static float UnitOf(Viewport view) => view.GetFinalTransform().Scale.Y * view.GetVisibleRect().Size.Y / 1080f;

    /// <summary>at: ortası (on'un kendi ölçüsünde). open: kolların açılması; açılmayan biçimde işlemez.</summary>
    public static void Draw(CanvasItem on, Vector2 at, CrosshairStyle style, float opacity = 1f, float open = 0f)
    {
        Viewport view = on.GetViewport();
        Transform2D screen = view.GetFinalTransform() * on.GetGlobalTransformWithCanvas();
        // Ortası iki noktanın sınırına (çift genişlik) ya da bir noktanın içine (tek genişlik) düşebilir; arası kabul edilmez.
        Vector2 middle = ((screen * at) * 2f + Vector2.One * 0.02f).Floor() * 0.5f, whole = middle.Floor();
        on.DrawSetTransformMatrix(screen.AffineInverse() * new Transform2D(0f, whole));
        foreach (Bar bar in Plan(style, UnitOf(view), middle - whole, open)) on.DrawRect(bar.Box, bar.Color with { A = bar.Color.A * opacity });
        on.DrawSetTransformMatrix(Transform2D.Identity);
    }

    /// <summary>Nişangâhı ekran noktalarına böler. offset: ortanın tam noktadan sapması (0 ya da yarım). Liste bir sonraki çağrıya kadar geçerlidir.</summary>
    public static IReadOnlyList<Bar> Plan(CrosshairStyle style, float unit, Vector2 offset, float open)
    {
        _bars.Clear();
        _fills.Clear();
        int Points(float size) => size == 0f ? 0 : Math.Sign(size) * Math.Max(1, (int)MathF.Floor(Math.Abs(size) * unit + 0.5f));
        Vector2I Start(int size) => new(Mathf.FloorToInt(offset.X - size * 0.5f + 0.01f), Mathf.FloorToInt(offset.Y - size * 0.5f + 0.01f));

        int wide = Points(style.Thick), core = wide & 1;
        Vector2I c = Start(core), side = Start(wide);
        if (style.Dot) _fills.Add(new Rect2I(side, wide, wide));
        if (style.Length > 0)
        {
            // Boşluk kalmayınca kollar ortadaki noktayı da kapatır; eksi boşlukta uçları ortaya yaklaşır ama hiç yok olmaz.
            int gap = Points(style.Gap) + (style.Moves ? (int)MathF.Floor(Math.Min(CrosshairOpening.Most, open) * unit + 0.5f) : 0);
            int near = gap > 0 ? gap : -core, far = Math.Max(gap + Points(style.Length), 1), length = far - near;
            _fills.Add(new Rect2I(c.X - far, side.Y, length, wide));
            _fills.Add(new Rect2I(c.X + core + near, side.Y, length, wide));
            _fills.Add(new Rect2I(side.X, c.Y + core + near, wide, length));
            if (!style.Tee) _fills.Add(new Rect2I(side.X, c.Y - far, wide, length));
        }

        Color ink = CrosshairStyle.ColorOf(style.Rgb) with { A = style.Alpha * 0.01f };
        // Koyu renkte siyah çizgi görünmez, beyaza döner.
        Flatten(ink, Points(style.Outline), (Math.Max(ink.R, Math.Max(ink.G, ink.B)) < 0.25f ? Colors.White : Colors.Black) with { A = ink.A });
        return _bars;
    }

    /// <summary>
    /// Üst üste binen kutuları örtüşmeyen parçalara böler: saydam kollar kesiştikleri yerde koyulaşmaz, dış çizgi yalnız biçimin dışında kalır.
    /// </summary>
    private static void Flatten(Color ink, int edge, Color edgeInk)
    {
        _columns.Clear();
        _rows.Clear();
        foreach (Rect2I box in _fills)
            for (int grow = 0; grow <= edge; grow += Math.Max(1, edge))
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
            bool near = false;
            foreach (Rect2I box in _fills)
            {
                if (box.HasPoint(point)) return ink;
                near |= edge > 0 && box.Grow(edge).HasPoint(point);
            }
            return near ? edgeInk : default;
        }
    }
}
