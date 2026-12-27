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
        Check(all.Count >= 16 && all.Select(p => p.Key).Append(CrosshairSettings.Own).Distinct().Count() == all.Count + 1 && all.Select(p => p.Name).Distinct().Count() == all.Count, $"{all.Count} ayrı hazır seçenek");
        Check(all.All(p => p.Style == p.Style.Clean()), "hazır seçeneklerin ölçüleri sınırların içinde");
        Check(all.Select(p => p.Style).Distinct().Count() == all.Count, "hazır seçeneklerin hepsi birbirinden farklı");

        CrosshairStyle mine = all[3].Style with { Rgb = 0x12AB34, DotSize = 7 };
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
    }

    private void CrosshairCodes()
    {
        var random = new Random(47);
        int Any((int Min, int Max) range) => random.Next(range.Min, range.Max + 1);
        bool Flip() => random.Next(2) == 0;
        CrosshairArms Arms() => new()
        {
            On = Flip(), Across = Any(CrosshairLimits.Length), Down = Any(CrosshairLimits.Length), Thick = Any(CrosshairLimits.Thick), Gap = Any(CrosshairLimits.Gap),
            Alpha = Any(CrosshairLimits.Part), Moves = Flip(), Fires = Flip(),
        };
        CrosshairStyle Random() => new()
        {
            Rgb = random.Next(0x1000000), Alpha = Any(CrosshairLimits.Whole), Outline = Flip(), OutlineThick = Any(CrosshairLimits.Outline), OutlineAlpha = Any(CrosshairLimits.Part),
            Dot = Flip(), DotSize = Any(CrosshairLimits.Dot), DotRound = Flip(), DotAlpha = Any(CrosshairLimits.Part),
            Ring = Flip(), RingRadius = Any(CrosshairLimits.Radius), RingThick = Any(CrosshairLimits.RingThick), Inner = Arms(), Outer = Arms(), Tee = Flip(),
        };
        CrosshairStyle[] styles = [.. CrosshairSettings.Presets.Select(p => p.Style), .. Enumerable.Range(0, 500).Select(_ => Random())];
        Check(styles.All(s => CrosshairCode.TryRead($"  {CrosshairCode.Write(s)}\r\n", out CrosshairStyle read) && read == s), $"{styles.Length} nişangâhın kodu aynı ayarı geri verir");

        // Herkese açık gerçek kodlar ve beklenen karşılıkları
        CrosshairStyle Known(int rgb) => new() { Rgb = rgb, Inner = new() { Across = 6, Down = 6, Gap = 7, Alpha = 80, Fires = true }, Outer = new() { Across = 2, Down = 2, Gap = 14, Alpha = 35, Moves = true, Fires = true } };
        CrosshairStyle Inside(int rgb, CrosshairArms inner) { CrosshairStyle s = Known(rgb); return s with { Inner = inner, Outer = s.Outer with { On = false } }; }
        CrosshairStyle Bare(int rgb) { CrosshairStyle s = Known(rgb); return s with { Inner = s.Inner with { On = false }, Outer = s.Outer with { On = false } }; }
        const int white = 0xFFFFFF, cyan = 0x00FFFF, red = 0xFF0000;
        (string Code, CrosshairStyle Style)[] real =
        [
            ("0;P;c;5;0l;4;0o;2;0f;0;1b;0", Inside(cyan, new() { Across = 4, Down = 4, Gap = 2, Alpha = 80 })),
            ("0;P;c;5;h;0;0l;4;0o;2;0a;1;1b;0", Inside(cyan, new() { Across = 4, Down = 4, Gap = 6, Fires = true }) with { Outline = false }),
            ("0;P;c;8;u;000000FF;o;1;d;1;b;1;z;3;0b;0;1b;0", Bare(0) with { OutlineAlpha = 100, Dot = true, DotSize = 3 }),
            ("0;P;0l;7;0v;7;0g;1;0a;1;0f;0;1b;0", Inside(white, new() { Across = 7, Down = 7, Gap = 3 })),
            ("0;P;0t;4;0l;3;0v;4;0g;1;0o;0;1b;0", Inside(white, new() { Across = 3, Down = 4, Thick = 4, Gap = 4, Alpha = 80, Fires = true })),
            ("0;P;c;7;d;1;z;4;f;0;0b;0;1b;0", Bare(red) with { Dot = true, DotSize = 4 }),
            ("0;p;0;s;1;P;c;5;0o;4;0a;0.75;0f;0;1b;0;A;d;1;0b;0;1b;0;S;c;0", Inside(cyan, new() { Across = 6, Down = 6, Gap = 4, Alpha = 75 })),
            ("0;s;1;P;c;5;h;0;m;1;0o;2", Known(cyan) with { Outline = false, Inner = Known(cyan).Inner with { Gap = 2 }, Outer = Known(cyan).Outer with { Gap = 10 } }),
            ("0;P;c;7;1t;1;1l;5;1o;0;1a;0.7;1m;0;1f;0", Known(red) with { Outer = new() { Across = 5, Down = 5, Thick = 1, Gap = 0, Alpha = 70 } }),
            ("0;P;t;2;d;1;z;4;s;0;0b;0;1b;0", Bare(white) with { OutlineThick = 2, Dot = true, DotSize = 4 }),
            ("0;P;c;1;o;0;0l;3;0o;0;0a;1;0m;1;0f;0", Known(0x00FF00) with { OutlineAlpha = 0, Inner = new() { Across = 3, Down = 3, Gap = 0, Moves = true } }),
        ];
        int right = 0;
        foreach ((string code, CrosshairStyle style) in real)
            if (CrosshairCode.TryRead(code, out CrosshairStyle read) && read == style) right++;
            else Check(false, $"kod yanlış çözüldü: {code}\n  beklenen {style}\n  çıkan    {read}");
        Check(right == real.Length, $"yaygın biçimdeki {right} gerçek kod doğru çözülür");

        string own = CrosshairCode.Write(styles[0]);
        string[] broken =
        [
            "", " ", "0", "0;", "merhaba", "P;c;1", "0;P;c", "0;P;c;kirmizi", "0;P;c;-1", "0;P;c;1e9", "0;P;c;NaN", "0;P;c;1;;", "0;P;P;c;1", "0;P;uzun;1", "0;P;0l;4,5", "0;P;c;1;" + new string('9', 500), new string('0', 100_000),
            "0;" + string.Concat(Enumerable.Repeat("P;", 200)), "https://example.com/0;P;c;1", own[..^1], own + "A", own.Replace("NK1-", "NK2-"), "NK1-", "NK1-" + new string('!', 32), own[..10] + (own[10] == 'A' ? 'B' : 'A') + own[11..],
        ];
        foreach (string code in broken) if (CrosshairCode.TryRead(code, out _)) Check(false, $"bozuk kod kabul edildi: \"{(code.Length > 60 ? code[..60] : code)}\"");
        Check(!CrosshairCode.TryRead(null, out _), $"{broken.Length} bozuk yazı reddedilir");

        Check(CrosshairCode.TryRead("0;P;c;99;t;9999;o;7;d;1;z;500;a;3;0t;80;0l;900;0o;900;0a;4;1t;0;zz;5", out CrosshairStyle far) && far == far.Clean() && far is { DotSize: 6, OutlineAlpha: 100, Inner.Across: 20, Inner.Thick: 10, Inner.Gap: 40, Outer.On: false }, "sınırı aşan değerler sınıra çekilir, bilinmeyen alan atlanır");
        for (int i = 0; i < 3000; i++)
        {
            char[] junk = (i % 2 == 0 ? own : real[i % real.Length].Code).ToCharArray();
            for (int hit = random.Next(1, 5); hit > 0; hit--) junk[random.Next(junk.Length)] = (char)random.Next(32, 127);
            if (CrosshairCode.TryRead(new string(junk), out CrosshairStyle read) && read != read.Clean()) Check(false, $"sınır dışı değer: {new string(junk)}");
        }
        if (_args.TryGetValue("kodlar", out string? list)) // Bir dosyadaki bütün kodlar: her satırda bir kod
        {
            string[] lines = System.IO.File.ReadAllLines(list);
            string[] lost = [.. lines.Where(l => !CrosshairCode.TryRead(l, out _))];
            Check(lost.Length == 0, $"dosyadaki {lines.Length} koddan okunamayan {lost.Length} {string.Join(" | ", lost.Take(5))}");
        }
    }

    // ---------------------------------------------------------------- Çizim

    private void CrosshairDrawing()
    {
        int plans = 0, crowded = 0, crooked = 0, most = 0;
        foreach (float height in new[] { 720f, 900f, 1080f, 1440f, 2160f })
        foreach (CrosshairPreset preset in CrosshairSettings.Presets)
        foreach (float open in new[] { 0f, 4.25f, CrosshairOpening.Most })
        {
            Crosshair.Plan(preset.Style, height / 1080f, Vector2.Zero, open, 0f, out IReadOnlyList<Crosshair.Bar> bars, out IReadOnlyList<Crosshair.Disc> discs);
            plans++;
            most = Math.Max(most, bars.Count);
            if (bars.Any(b => b.Box.Size.X <= 0 || b.Box.Size.Y <= 0) || bars.Count + discs.Count == 0) crooked++;
            for (int i = 0; i < bars.Count; i++) for (int j = i + 1; j < bars.Count; j++) if (bars[i].Box.Intersects(bars[j].Box)) crowded++;
            // Sol yan sağ yanın, T dışında üst yan alt yanın aynadaki eşi olmalı.
            var ink = new Dictionary<Vector2I, Color>();
            foreach (Crosshair.Bar bar in bars) for (int x = bar.Box.Position.X; x < bar.Box.End.X; x++) for (int y = bar.Box.Position.Y; y < bar.Box.End.Y; y++) ink[new Vector2I(x, y)] = bar.Color;
            if (ink.Count == 0) continue;
            int width = ink.Keys.Min(p => p.X) + ink.Keys.Max(p => p.X), tall = ink.Keys.Min(p => p.Y) + ink.Keys.Max(p => p.Y);
            if (ink.Any(p => ink.GetValueOrDefault(new Vector2I(width - p.Key.X, p.Key.Y)) != p.Value || (!preset.Style.Tee && ink.GetValueOrDefault(new Vector2I(p.Key.X, tall - p.Key.Y)) != p.Value))) crooked++;
            if (width is < -2 or > -1 || (!preset.Style.Tee && tall is < -2 or > -1)) crooked++; // Ortadan en çok yarım nokta sapar.
        }
        Check(crowded == 0 && crooked == 0, $"{plans} çizimde parçalar üst üste binmez, iki yanı eş, ortası yerinde (en çok {most} parça; {crowded}, {crooked})");
        CrosshairStyle cross = new() { Inner = new() { Across = 6, Down = 6, Thick = 2, Gap = 4 } };
        int At(float height) => Crosshair.Reach(cross, height / 1080f);
        Check(At(1080f) == 11 && At(2160f) == 22 && At(1440f) is 14 or 15 && At(720f) is 8 or 9, $"boy ekranla orantılı ({At(720f)}, {At(1080f)}, {At(1440f)}, {At(2160f)} nokta)");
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

        async Task<(float Move, float Fire)> Opening(SoldierCommand cmd, int ticks)
        {
            var opening = new CrosshairOpening();
            player.Scripted = cmd;
            (float move, float fire) = (0f, 0f);
            for (int i = 0; i < ticks; i++)
            {
                await Ticks(1);
                opening.Update(me, player.Camera.Fov, 1f / 60f);
                (move, fire) = (Mathf.Max(move, opening.Move), Mathf.Max(fire, opening.Fire));
            }
            return (move, fire);
        }
        var still = new SoldierCommand { Yaw = east };
        await Ticks(40);
        (float Move, float Fire) rest = await Opening(still, 30), walk = await Opening(still with { Move = new Vector2(0f, -1f) }, 40);
        await Opening(still, 40);
        (float Move, float Fire) jump = await Opening(still with { Jump = true }, 25);
        await Opening(still, 60);
        (float Move, float Fire) fire = await Opening(still with { Fire = true }, 30);
        await Opening(still, 60);
        Check(rest is { Move: 0f, Fire: 0f }, "dururken kollar ayarlandığı yerde");
        Check(walk.Move is > 3f and < CrosshairOpening.Most, $"yürürken açılır ({walk.Move:0.0} nokta)");
        Check(jump.Move > 9f && jump.Move <= CrosshairOpening.Most, $"zıplarken en çok açılır ({jump.Move:0.0})");
        Check(fire.Fire is > 1f and < CrosshairOpening.Most && fire.Move == 0f, $"ateş edince ayrıca açılır ({fire.Fire:0.0})");
        me.Weapon.Equip(WeaponKind.Sniper);
        Check((await Opening(still, 40)).Move > 9f, "nişancı kalçadan ateşte geniş açıktır");
        me.Weapon.Equip(WeaponKind.Carbine);

        // Açılmayan seçenekte kollar hiç oynamaz.
        CrosshairStyle fixedOne = CrosshairSettings.Presets.First(p => p.Key == "yesil-arti").Style;
        Crosshair.Plan(fixedOne, 1f, Vector2.Zero, 0f, 0f, out IReadOnlyList<Crosshair.Bar> bars, out _);
        Crosshair.Bar[] first = [.. bars];
        Crosshair.Plan(fixedOne, 1f, Vector2.Zero, 8f, 5f, out bars, out _);
        Check(first.SequenceEqual(bars), "açılması kapalı nişangâh hareketle değişmez");

        // Duraklat, nişangâh ekranı, Esc ile önce menüye sonra oyuna
        async Task Escape()
        {
            foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.Escape, Keycode = Key.Escape, Pressed = down });
            await Seconds(0.2f);
        }
        Menu menu = _main.Menu;
        await Escape();
        Check(GetTree().Paused && menu.ButtonNamed(Words.Of("NİŞANGÂH")) is not null, "duraklatma menüsünde NİŞANGÂH düğmesi var");
        Inside(menu, "duraklat");
        menu.ButtonNamed(Words.Of("NİŞANGÂH"))!.EmitSignal(BaseButton.SignalName.Pressed);
        await Seconds(0.2f);
        Inside(menu, "duraklat-nisangah");
        await Choose(menu, "HALKA");
        Check(CrosshairSettings.Chosen == "halka", "duraklatınca da seçilir");
        await Escape();
        Check(GetTree().Paused && menu.ButtonNamed(Words.Of("DEVAM ET")) is not null, "Esc duraklatma menüsüne döner");
        await Escape();
        Check(!GetTree().Paused && !menu.Visible, "ikinci Esc oyuna döner");
        CrosshairSettings.Reset();
        _main.ShowMenu();
    }

    // ---------------------------------------------------------------- Ekran

    private async Task Choose(Menu menu, string name)
    {
        Button button = menu.ButtonNamed(Words.Of(name))!;
        if (button.ToggleMode) button.ButtonPressed = true;
        button.EmitSignal(BaseButton.SignalName.Pressed);
        await Seconds(0.12f);
    }

    /// <summary>Ayarlar açıkken nişangâh ekranını gezer, sonunda ayarlara döner. Oyuncunun panosuna dokunmaz.</summary>
    private async Task CrosshairScreen()
    {
        Menu menu = _main.Menu;
        (string chosen, CrosshairStyle custom) = (CrosshairSettings.Chosen, CrosshairSettings.Custom);
        CrosshairSettings.Reset();
        await Choose(menu, "NİŞANGÂH");
        Rect2 screen = menu.GetViewportRect().Grow(0.5f);
        async Task Look(string name)
        {
            await Ticks(3);
            Inside(menu, name);
            foreach (Control box in menu.FindChildren("*", "Control", true, false).Cast<Control>())
                if (box.IsVisibleInTree() && !box.IsQueuedForDeletion() && !screen.Encloses(box.GetGlobalRect())) Check(false, $"{name}: {box.GetClass()} ekrandan taşıyor {box.GetGlobalRect()}");
        }
        HSlider[] Sliders() => [.. menu.FindChildren("*", "HSlider", true, false).Cast<HSlider>().Where(s => s.IsVisibleInTree() && !s.IsQueuedForDeletion())];

        foreach (CrosshairPreset preset in CrosshairSettings.Presets)
        {
            await Choose(menu, preset.Name);
            if (CrosshairSettings.Chosen != preset.Key || !menu.Texts.Contains(Words.Of(preset.Name))) Check(false, $"{preset.Name} seçilmedi");
        }
        Button[] tiles = [.. menu.FindChildren("*", "GridContainer", true, false).Cast<GridContainer>().Single().GetChildren().Cast<Button>()];
        Check(tiles.Length == CrosshairSettings.Presets.Count + 1 && tiles.All(t => t.Size == tiles[0].Size), $"{tiles.Length} kutu aynı boyda ({tiles[0].Size}), hepsi seçilir");

        foreach (string tab in new[] { "ORTA", "KOLLAR", "DIŞ KOLLAR", "RENK" })
        {
            await Choose(menu, tab);
            await Look($"nisangah-{tab}");
            foreach (HSlider slider in Sliders())
            {
                CrosshairStyle before = CrosshairSettings.Current;
                slider.Value = slider.Value < slider.MaxValue ? slider.MaxValue : slider.MinValue;
                if (CrosshairSettings.Current == before || CrosshairSettings.Chosen != CrosshairSettings.Own) Check(false, $"{tab}: kaydırıcı işlemiyor");
            }
            await Look($"nisangah-{tab}-uc"); // Bütün ölçüler sınırdayken
        }
        await Choose(menu, "KENDİ RENGİM");
        await Look("nisangah-kendi-rengi");
        int count = Sliders().Length;
        Check(count == 6, $"kendi rengi üç kaydırıcıyla ayarlanır ({count})");
        Sliders()[0].Value = 18;
        Sliders()[1].Value = 52;
        Sliders()[2].Value = 86;
        Check(CrosshairSettings.Current.Rgb == 0x123456, "karışım renge işler");

        // Kaydırıcı uzun süre oynayınca küçük resimlerdeki daireler silinmemeli.
        ulong[] shown = [.. tiles.SelectMany(t => t.GetChild<CrosshairView>(-1).Pictures).Select(p => p.GetInstanceId())];
        CrosshairSettings.Choose("noktali-halka");
        for (int red = 0; red < 100; red++)
        {
            Sliders()[0].Value = red;
            await Ticks(1);
        }
        GC.Collect();
        GC.WaitForPendingFinalizers();
        await Ticks(3);
        Check(shown.Length > 0 && shown.All(GodotObject.IsInstanceIdValid), $"renk kaydırıcısı oynarken {shown.Length} küçük resim silinmez");

        CrosshairStyle mine = CrosshairSettings.Current;
        await Choose(menu, "NOKTA");
        await Choose(menu, "ELLE");
        Check(CrosshairSettings.Current == mine, "hazır seçenek seçmek ELLE'yi silmez");
        await Choose(menu, "KOLLAR");
        menu.PasteCrosshair("bozuk kod");
        Check(CrosshairSettings.Current == mine && menu.Texts.Contains(Words.Of("KOD TANINMADI")), "bozuk kodda uyarı çıkar, ayar değişmez");
        await Look("nisangah-kod-yanlis");
        menu.PasteCrosshair("0;P;c;5;0l;4;0o;2;0f;0;1b;0");
        Check(CrosshairSettings.Current is { Rgb: 0x00FFFF, Inner.Across: 4, Inner.Gap: 2 } && menu.Texts.Contains(Words.Of("KOD ALINDI")), "yapıştırılan kod ELLE'ye alınır");
        await Look("nisangah-kod-alindi");
        await Choose(menu, "GERİ");
        Check(menu.ButtonNamed(Words.Of("NİŞANGÂH")) is not null && menu.ButtonNamed(Words.Of("ELLE")) is null, "GERİ ayarlara döner");
        CrosshairSettings.Edit(custom);
        CrosshairSettings.Choose(chosen);
    }

    // ---------------------------------------------------------------- Resim

    /// <summary>Bütün hazır seçenekler üç zeminde, büyütülmüş ve gerçek boyda. Oyundaki planı bilgisayarın işlemcisiyle boyar, pencere gerekmez.</summary>
    private void CrosshairSheet(string folder)
    {
        const int columns = 3, wide = 200, tall = 130, label = 30, space = 20;
        IReadOnlyList<CrosshairPreset> presets = CrosshairSettings.Presets;
        int rows = (presets.Count + columns - 1) / columns;
        Image sheet = Image.CreateEmpty(columns * (wide * 3 + space) + space, rows * (tall + label + space) + space, false, Image.Format.Rgba8);
        sheet.Fill(new Color("101418"));
        for (int i = 0; i < presets.Count; i++)
            for (int g = 0; g < 3; g++)
            {
                var cell = new Rect2I(space + i % columns * (wide * 3 + space) + g * wide, space + label + i / columns * (tall + label + space), wide, tall);
                sheet.FillRect(cell, Menu.CrosshairGrounds[g]);
                PaintCrosshair(sheet, cell.Position + new Vector2I(72, tall / 2), presets[i].Style, 1f, Mathf.Clamp(62 / Crosshair.Reach(presets[i].Style, 1f), 1, 4));
                PaintCrosshair(sheet, cell.Position + new Vector2I(168, tall / 2), presets[i].Style, 1f, 1);
            }
        Check(sheet.SavePng($"{folder}/nisangahlar.png") == Error.Ok, "nisangahlar.png");
        GD.Print("  sırayla: " + string.Join(", ", presets.Select(p => p.Name)));
    }

    private static void PaintCrosshair(Image on, Vector2I at, CrosshairStyle style, float unit, int zoom)
    {
        void Dab(int x, int y, Color color)
        {
            for (int i = 0; i < zoom * zoom; i++)
            {
                var p = new Vector2I(at.X + x * zoom + i % zoom, at.Y + y * zoom + i / zoom);
                if (new Rect2I(Vector2I.Zero, on.GetSize()).HasPoint(p)) on.SetPixelv(p, on.GetPixelv(p).Blend(color));
            }
        }
        Crosshair.Plan(style, unit, Vector2.Zero, 0f, 0f, out IReadOnlyList<Crosshair.Bar> bars, out IReadOnlyList<Crosshair.Disc> discs);
        foreach (Crosshair.Disc disc in discs)
        {
            Image picture = Crosshair.ImageOf(disc.Look);
            for (int y = 0; y < picture.GetHeight(); y++) for (int x = 0; x < picture.GetWidth(); x++) Dab(disc.Corner.X + x, disc.Corner.Y + y, picture.GetPixel(x, y));
        }
        foreach (Crosshair.Bar bar in bars)
            for (int y = bar.Box.Position.Y; y < bar.Box.End.Y; y++) for (int x = bar.Box.Position.X; x < bar.Box.End.X; x++) Dab(x, y, bar.Color);
    }
}
