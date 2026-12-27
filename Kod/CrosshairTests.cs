using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>Nişangâh denemesi (--test=nisangah): saklama, kodlar, çizim, maçtaki davranış ve ayar ekranı.</summary>
public partial class Tests
{
    private async Task Crosshairs()
    {
        GetTree().Root.Size = new Vector2I(1600, 900); // Pencere olmayınca ekran kare sayılır, taşma görünmezdi.
        await Ticks(2);
        Check(_main.Menu.GetViewportRect().Size == new Vector2(1600f, 900f), $"deneme ekranı {_main.Menu.GetViewportRect().Size}");
        CrosshairKeeping();
        CrosshairCodes();
        CrosshairDrawing();
        await CrosshairInMatch();
        await InBoth(async () =>
        {
            _main.ShowMenu();
            _main.Menu.ButtonNamed(Words.Of("AYARLAR"))!.EmitSignal(BaseButton.SignalName.Pressed);
            await Seconds(0.2f);
            await CrosshairScreen();
        });
        string folder = _args.GetValueOrDefault("klasor", "");
        if (folder.Length > 0) CrosshairSheet(folder);
    }

    // ---------------------------------------------------------------- Saklama ve kod

    private void CrosshairKeeping()
    {
        IReadOnlyList<CrosshairPreset> all = CrosshairSettings.Presets;
        Check(all.Count is >= 6 and <= 10 && all.Select(p => p.Key).Append(CrosshairSettings.Own).Distinct().Count() == all.Count + 1 && all.Select(p => p.Name).Distinct().Count() == all.Count, $"{all.Count} ayrı hazır seçenek");
        Check(all.All(p => p.Style == p.Style.Clean()), "hazır seçeneklerin ölçüleri sınırların içinde");
        Check(all.Select(p => p.Style with { Rgb = 0 }).Distinct().Count() == all.Count, "hazır seçeneklerin biçimleri birbirinden farklı, yalnız renkleri değil");
        // Dış çizgi dışında 1080p'deki eni
        int Width(CrosshairStyle style) => WidthOf(style with { Outline = 0 }, 1f);
        Check(Width(all[0].Style) is >= 14 and <= 18 && !all[0].Style.Moves, $"varsayılan küçüktür: 1080p'de {Width(all[0].Style)} nokta, hareketle açılmaz");
        Check(all.All(p => Width(p.Style) <= 20), $"hazır seçeneklerin hepsi küçük: {string.Join(", ", all.Select(p => $"{p.Name} {Width(p.Style)}"))}");

        CrosshairStyle mine = all[3].Style with { Rgb = 0x12AB34, Length = 7 };
        CrosshairSettings.Edit(mine);
        Check(CrosshairSettings.Chosen == CrosshairSettings.Own && CrosshairSettings.Current == mine, "elle değişiklik ELLE olur ve seçilir");
        int kept = 0;
        foreach (string key in all.Select(p => p.Key).Append(CrosshairSettings.Own))
        {
            CrosshairSettings.Choose(key);
            CrosshairStyle before = CrosshairSettings.Current;
            var file = new ConfigFile();
            CrosshairSettings.Save(file);
            var again = new ConfigFile();
            again.Parse(file.EncodeToText());
            CrosshairSettings.Reset();
            CrosshairSettings.Load(again);
            if (CrosshairSettings.Chosen == key && CrosshairSettings.Current == before && CrosshairSettings.Custom == mine) kept++;
        }
        Check(kept == all.Count + 1, "her seçenek dosyaya yazılıp geri okunur, ELLE hiçbirinde silinmez");

        var bad = new ConfigFile();
        bad.SetValue("nisangah", "secili", "yok-boyle-bir-sey");
        bad.SetValue("nisangah", "elle", 42);
        CrosshairSettings.Load(bad);
        Check(CrosshairSettings.Current == all[0].Style, "bozuk ayar dosyasında varsayılana dönülür");
        CrosshairSettings.Edit(mine);
        CrosshairSettings.Reset();
        Check(CrosshairSettings.Chosen == all[0].Key && CrosshairSettings.Custom == all[0].Style, "sıfırlama varsayılana döndürür");
        CrosshairMoving();
    }

    /// <summary>0.5.0'ın ayar dosyaları: büyük varsayılan küçülür, elle yapılan ve kalkan seçenekler karşılığını bulur.</summary>
    private void CrosshairMoving()
    {
        const string big = "NK1-IwP___9fAS0CZAYGAghkAgICCiMKAqGO", mine = "NK1-IwD___9kAS0CZAUFAgJkAgICCiMKAiTq";
        CrosshairStyle first = CrosshairSettings.Presets[0].Style, small = new() { Dot = true, Rgb = 0xFFFFFF };
        void Old(string chosen, string code, string expected, CrosshairStyle custom, string what)
        {
            var file = new ConfigFile();
            file.SetValue("nisangah", "secili", chosen);
            file.SetValue("nisangah", "elle", code);
            CrosshairSettings.Load(file);
            bool right = CrosshairSettings.Chosen == expected && CrosshairSettings.Custom == custom;
            CrosshairStyle seen = CrosshairSettings.Current;
            var again = new ConfigFile();
            CrosshairSettings.Save(again);
            CrosshairSettings.Load(again);
            Check(right && CrosshairSettings.Chosen == expected && CrosshairSettings.Current == seen, $"eski ayar, {what}: {CrosshairSettings.Chosen}, {CrosshairSettings.Custom}");
        }
        Old("varsayilan", big, "varsayilan", first, "büyük varsayılan yeni küçük varsayılana geçer");
        Old("elle", big, "varsayilan", first, "ELLE'si büyük varsayılanla aynı olan da geçer");
        Old("elle", mine, "elle", small, "elle yapılan aynı görünüşle sürer");
        Old("nokta", mine, "nokta", small, "süren seçenek ve ELLE korunur");
        Old("halka", big, "nokta", first, "kalkan seçeneğin en yakını gelir");
        Old("yok-boyle", "NK1-bozuk", "varsayilan", first, "bozuk dosya varsayılana döner");
        string[] old = ["varsayilan", "nokta", "kirmizi-nokta", "kare-nokta", "kucuk-arti", "dort-nokta", "turkuaz-arti", "turkuaz-dortlu", "yesil-arti", "genis-arti", "noktali-arti", "yatik-arti", "kalin-arti", "koyu-arti", "halka", "noktali-halka", "t", "cift-kollu", "dolu-arti"];
        Check(old.All(k => CrosshairSettings.Presets.Any(p => p.Key == OldCrosshair.Renew(k, big).Chosen)), $"eski {old.Length} seçeneğin hepsinin karşılığı var");

        (string Code, CrosshairStyle Style)[] codes =
        [
            (mine, small),
            ("NK1-IQASNFYyBGQCZAoEAgRQAgICCiMKAmVJ", new() { Length = 7, Gap = 4, Outline = 3, Rgb = 0x123456, Alpha = 40 }), // Yatay 10, dikey 4
            ("NK1-BwD_AABkAWQEZAQEAgNkAgICCiMKAp18", new() { Length = 0, Thick = 4, Dot = true, Rgb = 0xFF0000 }), // Yuvarlak nokta
            ("NK1-CQD___9kATICZAQEAgNkAgICCiMHAlqN", new() { Rgb = 0xFFFFFF }), // Yalnız çember
            ("NK1-MAEA_wBkATICZAcHAgRkAgICCiMKAnCD", new() { Moves = true, Length = 7, Gap = 4, Tee = true, Outline = 0 }),
            ("NK1-QQj___9kATICZAQEAgNkAwMDDDIKAiYo", new() { Moves = true, Length = 3, Thick = 3, Gap = 12, Rgb = 0xFFFFFF, Alpha = 50 }), // Yalnız dış kollar
            ("NK1-IQD___9kATICZB4eCihkAgICCiMKAmEv", new() { Length = 20, Thick = 6, Gap = 15, Rgb = 0xFFFFFF }), // Bugünkü sınırdan büyük
        ];
        foreach ((string code, CrosshairStyle style) in codes)
            if (!CrosshairCode.TryRead(code, out CrosshairStyle read) || read != style) Check(false, $"eski kod yanlış çevrildi: {code}\n  beklenen {style}\n  çıkan    {read}");
        CrosshairSettings.Reset();
    }

    private void CrosshairCodes()
    {
        var random = new Random(47);
        int Any((int Min, int Max) range) => random.Next(range.Min, range.Max + 1);
        bool Flip() => random.Next(2) == 0;
        CrosshairStyle Random() => new()
        {
            Moves = Flip(), Length = Any(CrosshairLimits.Length), Thick = Any(CrosshairLimits.Thick), Gap = Any(CrosshairLimits.Gap), Dot = Flip(), Tee = Flip(),
            Outline = Any(CrosshairLimits.Outline), Rgb = random.Next(0x1000000), Alpha = Any(CrosshairLimits.Alpha),
        };
        CrosshairStyle[] styles = [.. CrosshairSettings.Presets.Select(p => p.Style), .. Enumerable.Range(0, 500).Select(_ => Random())];
        Check(styles.All(s => CrosshairCode.TryRead($"  {CrosshairCode.Write(s)}\r\n", out CrosshairStyle read) && read == s), $"{styles.Length} nişangâhın kodu aynı ayarı geri verir");

        string own = CrosshairCode.Write(styles[0]), old = "NK1-IwD___9kAS0CZAUFAgJkAgICCiMKAiTq";
        Check(own.Length == 16, $"kod kısadır: {own}");
        const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";
        int missed = 0;
        for (int at = 4; at < own.Length; at++) foreach (char other in letters) if (other != own[at] && CrosshairCode.TryRead(own[..at] + other + own[(at + 1)..], out _)) missed++;
        Check(missed == 0, "koddaki tek harf hatası her zaman yakalanır");
        string[] broken = ["", " ", "0", "merhaba", "0;P;c;1", new string('0', 100_000), $"https://example.com/{own}", own[..^1], own + "A", own.Replace("NK2-", "NK3-"), "NK2-", "NK2-" + new string('!', 12), "NK1-", old[..^1], old[..10] + (old[10] == 'A' ? 'B' : 'A') + old[11..]];
        foreach (string code in broken) if (CrosshairCode.TryRead(code, out _)) Check(false, $"bozuk kod kabul edildi: \"{(code.Length > 60 ? code[..60] : code)}\"");
        Check(!CrosshairCode.TryRead(null, out _), $"{broken.Length} bozuk yazı reddedilir");
        for (int i = 0; i < 3000; i++)
        {
            char[] junk = (i % 2 == 0 ? own : old).ToCharArray();
            for (int hit = random.Next(1, 5); hit > 0; hit--) junk[random.Next(junk.Length)] = (char)random.Next(32, 127);
            if (CrosshairCode.TryRead(new string(junk), out CrosshairStyle read) && read != read.Clean()) Check(false, $"sınır dışı değer: {new string(junk)}");
        }
    }

    // ---------------------------------------------------------------- Çizim

    /// <summary>Nişangâhın ekrandaki eni (nokta).</summary>
    private static int WidthOf(CrosshairStyle style, float unit, float open = 0f)
    {
        IReadOnlyList<Crosshair.Bar> bars = Crosshair.Plan(style, unit, Vector2.Zero, open);
        return bars.Count == 0 ? 0 : bars.Max(b => b.Box.End.X) - bars.Min(b => b.Box.Position.X);
    }

    private void CrosshairDrawing()
    {
        int plans = 0, crowded = 0, crooked = 0, most = 0;
        CrosshairStyle[] odd = [.. from thick in Enumerable.Range(1, 6) from gap in new[] { -5, -1, 0, 15 } from length in new[] { 1, 5, 20 } from dot in new[] { false, true } select new CrosshairStyle { Thick = thick, Gap = gap, Length = length, Dot = dot, Outline = thick % 4, Tee = thick == 5, Moves = true }];
        foreach (float height in new[] { 720f, 900f, 1080f, 1440f, 2160f })
        foreach (CrosshairStyle style in CrosshairSettings.Presets.Select(p => p.Style).Concat(odd))
        foreach (float open in new[] { 0f, 4.25f, CrosshairOpening.Most })
        {
            IReadOnlyList<Crosshair.Bar> bars = Crosshair.Plan(style, height / 1080f, Vector2.Zero, open);
            plans++;
            most = Math.Max(most, bars.Count);
            if (bars.Any(b => b.Box.Size.X <= 0 || b.Box.Size.Y <= 0) || bars.Count == 0) crooked++;
            for (int i = 0; i < bars.Count; i++) for (int j = i + 1; j < bars.Count; j++) if (bars[i].Box.Intersects(bars[j].Box)) crowded++;
            // Sol yan sağ yanın, T dışında üst yan alt yanın aynadaki eşi olmalı.
            var ink = new Dictionary<Vector2I, Color>();
            foreach (Crosshair.Bar bar in bars) for (int x = bar.Box.Position.X; x < bar.Box.End.X; x++) for (int y = bar.Box.Position.Y; y < bar.Box.End.Y; y++) ink[new Vector2I(x, y)] = bar.Color;
            if (ink.Count == 0) continue;
            int width = ink.Keys.Min(p => p.X) + ink.Keys.Max(p => p.X), tall = ink.Keys.Min(p => p.Y) + ink.Keys.Max(p => p.Y);
            if (ink.Any(p => ink.GetValueOrDefault(new Vector2I(width - p.Key.X, p.Key.Y)) != p.Value || (!style.Tee && ink.GetValueOrDefault(new Vector2I(p.Key.X, tall - p.Key.Y)) != p.Value))) crooked++;
            if (width is < -2 or > -1 || (!style.Tee && tall is < -2 or > -1)) crooked++; // Ortadan en çok yarım nokta sapar.
        }
        Check(crowded == 0 && crooked == 0, $"{plans} çizimde parçalar üst üste binmez, iki yanı eş, ortası yerinde (en çok {most} parça; {crowded}, {crooked})");
        CrosshairStyle cross = new() { Length = 6, Gap = 4, Outline = 1 };
        int At(float height) => WidthOf(cross, height / 1080f);
        Check(At(1080f) == 22 && At(2160f) == 44 && At(1440f) is >= 28 and <= 31 && At(720f) is >= 14 and <= 18, $"boy ekranla orantılı ({At(720f)}, {At(1080f)}, {At(1440f)}, {At(2160f)} nokta)");
        int[] gaps = [.. Enumerable.Range(CrosshairLimits.Gap.Min, CrosshairLimits.Gap.Max - CrosshairLimits.Gap.Min + 1).Select(g => WidthOf(new() { Gap = g, Outline = 0 }, 1f))];
        Check(gaps.Zip(gaps.Skip(1)).All(p => p.First <= p.Second) && gaps[0] == 2 && gaps[5] == 10, $"boşluk azaldıkça küçülür, eksi boşlukta da yok olmaz ({string.Join(" ", gaps)})");
        Check(Crosshair.Plan(new() { Gap = 0, Thick = 3, Outline = 1 }, 1f, Vector2.Zero, 0f).Any(b => b.Color.G > 0.5f && b.Box.HasPoint(new Vector2I(0, 0))), "boşluk sıfırken ortada delik kalmaz");
    }

    // ---------------------------------------------------------------- Maçta

    private async Task CrosshairInMatch()
    {
        CrosshairSettings.Reset();
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false);
        Silence(match);
        await Until(() => !match.Frozen, 5f);
        Soldier me = match.LocalSoldier!;
        PlayerController player = match.Player!;
        const float east = -Mathf.Pi / 2f;
        me.Spawn(Open, east);
        player.OnSpawn(east);

        async Task<float> Opening(SoldierCommand cmd, int ticks)
        {
            var opening = new CrosshairOpening();
            player.Scripted = cmd;
            float open = 0f;
            for (int i = 0; i < ticks; i++)
            {
                await Ticks(1);
                opening.Update(me, player.Camera.Fov, 1f / 60f);
                open = Mathf.Max(open, opening.Now);
            }
            return open;
        }
        var still = new SoldierCommand { Yaw = east };
        await Ticks(40);
        float rest = await Opening(still, 30), walk = await Opening(still with { Move = new Vector2(0f, -1f) }, 40);
        await Opening(still, 40);
        float jump = await Opening(still with { Jump = true }, 25);
        await Opening(still, 60);
        float fire = await Opening(still with { Fire = true }, 30);
        await Opening(still, 60);
        Check(rest == 0f, "dururken kollar ayarlandığı yerde");
        Check(walk is > 3f and < CrosshairOpening.Most, $"yürürken açılır ({walk:0.0} nokta)");
        Check(jump > 9f && jump <= CrosshairOpening.Most, $"zıplarken en çok açılır ({jump:0.0})");
        Check(fire is > 1f and < CrosshairOpening.Most, $"ateş edince açılır ({fire:0.0})");
        me.Weapon.Equip(WeaponKind.Sniper);
        Check(await Opening(still, 40) > 9f, "nişancı kalçadan ateşte geniş açıktır");
        me.Weapon.Equip(WeaponKind.Carbine);

        // Sabit biçimde kollar hiç oynamaz.
        CrosshairStyle fixedOne = CrosshairSettings.Presets[0].Style;
        Check(Crosshair.Plan(fixedOne, 1f, Vector2.Zero, 0f).ToArray().SequenceEqual(Crosshair.Plan(fixedOne, 1f, Vector2.Zero, 8f)) && WidthOf(fixedOne, 1f) < WidthOf(fixedOne with { Moves = true }, 1f, 8f), "sabit nişangâh hareketle değişmez, açılan değişir");

        // Duraklat, ayarlar, Esc ile önce menüye sonra oyuna
        Menu menu = _main.Menu;
        me.Spawn(Open, east);
        player.Scripted = still;
        await Seconds(0.5f);
        CrosshairStyle seen = new() { Rgb = 0xFF00FF, Outline = 0, Length = 6, Gap = 3 };
        CrosshairSettings.Edit(seen);
        Hud hud = _main.GetChildren().OfType<CanvasLayer>().SelectMany(l => l.GetChildren()).OfType<Hud>().Single();
        Vector2I playing = await CrosshairOnScreen(menu.GetViewportRect());
        await Escape();
        Check(GetTree().Paused && menu.ButtonNamed(Words.Of("DEVAM ET")) is not null && !hud.Visible, "Esc menüsünde göstergeler arkadan görünmez");
        await Tidy(menu, "duraklat");
        await Choose(menu, "AYARLAR");
        await Choose(menu, "CROSSHAIR");
        await Tidy(menu, "duraklat-nisangah");
        foreach (CrosshairView view in GetTree().GetNodesInGroup(Menu.CrosshairGroup).Cast<CrosshairView>().Where(v => v.Ground is null))
        {
            Vector2I shown = await CrosshairOnScreen(view.GetGlobalRect());
            Check(shown == playing, $"önizleme maçtakiyle aynı boyda (maçta {playing}, menüde {shown})");
        }
        await Choose(menu, "T BİÇİMİ");
        Check(CrosshairSettings.Chosen == "t", "duraklatınca da seçilir");
        await Escape();
        Check(GetTree().Paused && menu.ButtonNamed(Words.Of("DEVAM ET")) is not null, "Esc duraklatma menüsüne döner");
        await Escape();
        Check(!GetTree().Paused && !menu.Visible && hud.Visible, "ikinci Esc oyuna döner, göstergeler geri gelir");
        CrosshairSettings.Reset();
        _main.ShowMenu();
    }

    /// <summary>Verilen yerin ortasındaki pembe nişangâhın ekranda kapladığı yer (nokta). Pencere yoksa ölçülemez, sıfırdır.</summary>
    private async Task<Vector2I> CrosshairOnScreen(Rect2 area)
    {
        if (DisplayServer.GetName() == "headless") return Vector2I.Zero;
        await Ticks(3);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        Image picture = GetViewport().GetTexture().GetImage();
        Vector2I middle = (Vector2I)(GetViewport().GetFinalTransform() * area.GetCenter());
        var ink = new List<Vector2I>();
        for (int x = middle.X - 40; x < middle.X + 40; x++) for (int y = middle.Y - 40; y < middle.Y + 40; y++) if (picture.GetPixel(x, y) is { R: > 0.98f, G: < 0.02f, B: > 0.98f }) ink.Add(new Vector2I(x, y));
        Check(ink.Count > 0, $"nişangâh ekranda, {ink.Count} nokta boyalı");
        return ink.Count == 0 ? Vector2I.Zero : new Vector2I(ink.Max(p => p.X) - ink.Min(p => p.X) + 1, ink.Max(p => p.Y) - ink.Min(p => p.Y) + 1);
    }

    // ---------------------------------------------------------------- Ekran

    private async Task Escape()
    {
        foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.Escape, Keycode = Key.Escape, Pressed = down });
        await Seconds(0.2f);
    }

    private async Task Choose(Menu menu, string name, bool said = false)
    {
        Button button = menu.ButtonNamed(said ? name : Words.Of(name))!;
        if (button.ToggleMode) button.ButtonPressed = true;
        button.EmitSignal(BaseButton.SignalName.Pressed);
        await Seconds(0.12f);
    }

    /// <summary>Ayarlar açıkken CROSSHAIR bölümünü gezer. Oyuncunun panosuna dokunmaz.</summary>
    private async Task CrosshairScreen()
    {
        Menu menu = _main.Menu;
        (string chosen, CrosshairStyle custom) = (CrosshairSettings.Chosen, CrosshairSettings.Custom);
        CrosshairSettings.Reset();
        await Choose(menu, "CROSSHAIR");
        await Tidy(menu, "nisangah");
        HSlider[] Sliders() => [.. menu.FindChildren("*", "HSlider", true, false).Cast<HSlider>().Where(s => s.IsVisibleInTree() && !s.IsQueuedForDeletion())];

        foreach (CrosshairPreset preset in CrosshairSettings.Presets.Reverse())
        {
            await Choose(menu, preset.Name);
            if (CrosshairSettings.Chosen != preset.Key) Check(false, $"{preset.Name} seçilmedi");
        }
        Button[] tiles = [.. menu.FindChildren("*", "GridContainer", true, false).Cast<GridContainer>().Single().GetChildren().Cast<Button>()];
        Check(tiles.Length == CrosshairSettings.Presets.Count + 1 && tiles.All(t => t.Size == tiles[0].Size), $"{tiles.Length} kutu aynı boyda ({tiles[0].Size}), hepsi seçilir");

        Check(Sliders().Length == 7, $"uzunluk, kalınlık, boşluk, görünürlük ve üç renk: {Sliders().Length} kaydırıcı");
        foreach (bool top in new[] { true, false }) // Bütün ölçüler sınırdayken
        {
            foreach (HSlider slider in Sliders())
            {
                CrosshairStyle before = CrosshairSettings.Current;
                double end = top ? slider.MaxValue : slider.MinValue;
                if (slider.Value == end) slider.Value = top ? slider.MinValue : slider.MaxValue;
                slider.Value = end;
                if (CrosshairSettings.Current == before && before != CrosshairSettings.Current.Clean() || CrosshairSettings.Chosen != CrosshairSettings.Own) Check(false, "kaydırıcı işlemiyor");
            }
            await Tidy(menu, top ? "nisangah-en-cok" : "nisangah-en-az");
            CrosshairStyle at = CrosshairSettings.Current;
            Check(top ? at is { Length: 20, Thick: 6, Gap: 15, Alpha: 100, Rgb: 0xFFFFFF } : at is { Length: 0, Thick: 1, Gap: -5, Alpha: 10, Rgb: 0 }, $"bütün ölçüler {(top ? "en çokta" : "en azda")}");
        }
        CrosshairSettings.Reset();
        await Choose(menu, "VARSAYILAN");
        foreach ((string option, Func<CrosshairStyle, bool> done) in new (string, Func<CrosshairStyle, bool>)[] { ("HAREKETLE AÇILAN", s => s.Moves), ("SABİT", s => !s.Moves) })
        {
            await Choose(menu, option);
            Check(done(CrosshairSettings.Current), $"{option} seçilir");
        }
        // AÇIK'lar sırayla nokta ve T; dış çizginin düğmeleri sayılıdır.
        Button[] on = [.. menu.FindChildren("*", "Button", true, false).Cast<Button>().Where(b => b.IsVisibleInTree() && !b.IsQueuedForDeletion() && b.Text == Words.Of("AÇIK"))];
        foreach (Button button in on) button.EmitSignal(BaseButton.SignalName.Pressed);
        await Choose(menu, "3", said: true);
        Check(on.Length == 2 && CrosshairSettings.Current is { Dot: true, Tee: true, Outline: 3 }, "nokta, T biçimi ve dış çizgi açılır");

        // Kendi rengin: kaydırıcılar ve hazır renkler birbirini izler.
        HSlider[] mix = Sliders()[3..6];
        (mix[0].Value, mix[1].Value, mix[2].Value) = (0x12, 0x34, 0x56);
        Check(CrosshairSettings.Current.Rgb == 0x123456, "karışım renge işler");
        Button[] spots = [.. menu.FindChildren("*", "Button", true, false).Cast<Button>().Where(b => b.IsVisibleInTree() && b.Text.Length == 0)];
        Check(spots.Length == 7 && spots.All(b => !b.ButtonPressed), "karışık renkte hazır renk seçili durmaz");
        spots[^1].ButtonPressed = true;
        spots[^1].EmitSignal(BaseButton.SignalName.Pressed);
        Check(CrosshairSettings.Current.Rgb == 0xFF0000 && mix[0].Value == 255 && mix[1].Value == 0 && spots[^1].ButtonPressed, "hazır renk kaydırıcılara işler");

        CrosshairStyle mine = CrosshairSettings.Current;
        await Choose(menu, "NOKTA");
        await Choose(menu, "ELLE");
        Check(CrosshairSettings.Current == mine, "hazır seçenek seçmek ELLE'yi silmez");
        menu.PasteCrosshair("bozuk kod");
        Check(CrosshairSettings.Current == mine && menu.Texts.Contains(Words.Of("KOD TANINMADI")), "bozuk kodda uyarı çıkar, ayar değişmez");
        await Tidy(menu, "nisangah-kod-yanlis");
        CrosshairStyle sent = new() { Length = 9, Gap = -2, Rgb = 0xABCDEF, Alpha = 70 };
        menu.PasteCrosshair($" {CrosshairCode.Write(sent)} ");
        Check(CrosshairSettings.Current == sent && CrosshairSettings.Chosen == CrosshairSettings.Own && menu.Texts.Contains(Words.Of("KOD ALINDI")) && Sliders()[0].Value == 9, "yapıştırılan kod ELLE'ye alınır, kaydırıcılar ona uyar");
        await Tidy(menu, "nisangah-kod-alindi");
        CrosshairSettings.Edit(custom);
        CrosshairSettings.Choose(chosen);
    }

    // ---------------------------------------------------------------- Resim

    /// <summary>
    /// CROSSHAIR ayarındaki iki önizlemenin arkasını oyundan çeker (--test=nisangahresmi, 2560×1440 pencere ister): Varliklar/ekran/nisangah_(ad).webp.
    /// Resim menüde de oyundaki boyda görünür. Sonra --import gerekir.
    /// </summary>
    private async Task CrosshairGrounds()
    {
        if (DisplayServer.GetName() == "headless" || GetTree().Root.Size.Y != 1440)
        {
            Check(false, "önizleme resmi 1440 nokta yüksek pencere ister");
            return;
        }
        TownLight.Quality = Quality.High;
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false);
        Silence(match);
        await Until(() => !match.Frozen, 5f);
        _main.GetChildren().OfType<CanvasLayer>().SelectMany(l => l.GetChildren()).OfType<Hud>().Single().Visible = false;
        Soldier foe = match.Soldiers[1];
        match.Teleport(match.LocalSoldier!, match.Map.SpawnsOf(match.LocalSoldier!.Team)[0], 0f); // Elindeki silah resme girmesin.
        var camera = new Camera3D { Fov = GameSettings.CameraFov };
        _main.AddChild(camera);
        camera.MakeCurrent();
        Vector3 eye = Open + Vector3.Up * 1.65f;
        foreach ((string name, Vector3 foeAt, Vector3 look) in new[]
        {
            ("aydinlik", new Vector3(9f, 0f, 1.1f), new Vector3(9f, 1.2f, 0f)),
            ("golge", new Vector3(5.6f, 0f, 3.1f), new Vector3(8f, 1.7f, 5.2f)),
        })
        {
            match.Teleport(foe, Open + foeAt, Mathf.Pi / 2f);
            camera.LookAtFromPosition(eye, Open + look, Vector3.Up);
            await Seconds(2f);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            Image picture = GetViewport().GetTexture().GetImage();
            var size = new Vector2I(840, 290);
            picture = picture.GetRegion(new Rect2I((picture.GetSize() - size) / 2, size));
            string file = ProjectSettings.GlobalizePath($"res://Varliklar/ekran/nisangah_{name}.webp");
            Check(picture.SaveWebp(file, true, 0.9f) == Error.Ok, file);
        }
    }

    /// <summary>Bütün hazır seçenekler üç zeminde, büyütülmüş ve gerçek boyda. Oyundaki planı bilgisayarın işlemcisiyle boyar, pencere gerekmez.</summary>
    private void CrosshairSheet(string folder)
    {
        const int columns = 3, wide = 200, tall = 130, space = 20;
        Color[] grounds = [new("d8ccb4"), new("23262a"), new("8db7dc")];
        IReadOnlyList<CrosshairPreset> presets = CrosshairSettings.Presets;
        int rows = (presets.Count + columns - 1) / columns;
        Image sheet = Image.CreateEmpty(columns * (wide * 3 + space) + space, rows * (tall + space) + space, false, Image.Format.Rgba8);
        sheet.Fill(new Color("101418"));
        for (int i = 0; i < presets.Count; i++)
            for (int g = 0; g < 3; g++)
            {
                var cell = new Rect2I(space + i % columns * (wide * 3 + space) + g * wide, space + i / columns * (tall + space), wide, tall);
                sheet.FillRect(cell, grounds[g]);
                foreach ((int x, int zoom) in new[] { (72, 4), (168, 1) })
                    foreach (Crosshair.Bar bar in Crosshair.Plan(presets[i].Style, 1f, Vector2.Zero, 0f))
                        for (int px = 0; px < bar.Box.Area * zoom * zoom; px++)
                        {
                            Vector2I at = cell.Position + new Vector2I(x, tall / 2) + bar.Box.Position * zoom + new Vector2I(px % (bar.Box.Size.X * zoom), px / (bar.Box.Size.X * zoom));
                            sheet.SetPixelv(at, sheet.GetPixelv(at).Blend(bar.Color));
                        }
            }
        Check(sheet.SavePng($"{folder}/nisangahlar.png") == Error.Ok, "nisangahlar.png");
        GD.Print("  sırayla: " + string.Join(", ", presets.Select(p => p.Name)));
    }
}
