using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Karakter seçimi: liste, kayıt, ağ kodlaması, botlara dağıtım, maç içinde değişme ve ekran.
///   -- --test=karakter                         tek bilgisayarda bütün kurallar (--klasor verilirse ekranın resimleri)
///   -- --test=karakter --rol=kurucu | --rol=konuk --adres=…     ağda seçim, yanlış sayı, takım değiştirme, kopup dönme (Test/ag_testi.py karakter)
/// Modeli girmemiş karakterler de denensin diye bütün liste bu denemede açılır; --acma=0 yayındaki listeyle koşar. Ağda yayındaki liste kullanılır.
/// </summary>
public partial class Tests
{
    private static Characters.Look[] Cast => Estergon.Characters.All;

    /// <summary>Modeli girmemiş karakterler denemede TOLGA'nın dosyalarını ödünç alır.</summary>
    private static void OpenCast()
    {
        for (int i = 0; i < Cast.Length; i++) if (!Cast[i].Ready) Cast[i] = Cast[i] with { Ready = true, File = Cast[(int)CharacterKind.Tolga].File };
    }

    private async Task Casts()
    {
        bool open = _args.GetValueOrDefault("acma") != "0";
        if (_args.ContainsKey("rol"))
        {
            if (Casting.Ready.Count() < 2) OpenCast();
            GameSettings.PlayerName = Hosting ? "Kurucu" : "Konuk";
            GameSettings.Look = Hosting ? HostFirst : GuestFirst;
            Net.Closed += reason => _closed = reason;
            if (Hosting) await CastHost();
            else await CastGuest();
            return;
        }
        CastList();
        if (open) OpenCast();
        CastSaved();
        CastPacked();
        CastDealt();
        if (open) await CastMatch();
        await CastScreen();
        if (Skills.On) await InBoth(CastSheets);
    }

    // ---------------------------------------------------------------- Hikâye ve yetenek satırları

    /// <summary>Yetenekler açıkken bütün karakterlerin hikâyesi ve üç satırı, dil başına bütün ekran oranlarında. --test=karakterekran yalnız bunu koşar; --klasor ile resimleri.</summary>
    private async Task CastSheets()
    {
        string folder = _args.GetValueOrDefault("klasor", "");
        Menu menu = _main.Menu;
        Vector2I[] sizes = [new(1024, 768), new(1280, 720), new(1280, 800), new(1600, 900), new(1920, 1200), new(2560, 1080), new(3440, 1440)];
        Vector2I before = GetTree().Root.Size;
        CharacterStage[] Stage() => [.. Seen<TextureRect>(menu).OfType<CharacterStage>().Where(s => s.Portrait is null)];
        Button Story() => Seen<Button>(menu).Single(b => b.Text == Words.Of(SkillTable.StoryButton));
        Button Card(string name) => Seen<Button>(menu).Last(b => b.FindChildren("*", "Label", true, false).Cast<Label>().Any(l => l.Text == name));
        async Task Take(string name)
        {
            Button card = Card(name);
            card.ButtonPressed = true;
            card.EmitSignal(BaseButton.SignalName.Pressed);
            await Ticks(2);
        }
        async Task Turn()
        {
            Story().ButtonPressed = !Story().ButtonPressed;
            Story().EmitSignal(BaseButton.SignalName.Pressed);
            await Ticks(2);
        }
        async Task Look(string name) => await Shoot(folder, $"kart-{GetTree().Root.Size.X}x{GetTree().Root.Size.Y}-{name}");
        async Task Press(Key key)
        {
            foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = down });
            await Seconds(0.1f);
        }
        if (folder.Length > 0) GetWindow().Mode = Window.ModeEnum.Windowed; // Büyütülmüş pencerenin boyu değişmez.
        await Seconds(0.5f);

        foreach (bool everyone in new[] { false, true })
        foreach (Vector2I size in sizes)
        {
            CharacterSheet.Everyone = everyone;
            GetTree().Root.Size = size;
            await Ticks(2);
            GameSettings.Look = CharacterKind.Ceri;
            menu.ShowCharacters();
            await Ticks(3);
            Check(menu.Texts.Contains(Words.Of(SkillTable.Look)), $"{size}: başlığın altında yetenekler yazar");
            var frames = new List<Rect2>();
            foreach (Kit kit in SkillTable.Kits)
            {
                Characters.Look look = Estergon.Characters.Of(kit.Who);
                await Take(look.Name);
                string name = $"{size.X}x{size.Y} {look.File}";
                bool lines = everyone || SkillSet.Of(kit).Ready;
                SkillLine[] rows = [.. Seen<PanelContainer>(menu).OfType<SkillLine>()];
                string shown = string.Join("|", rows.SelectMany(r => Seen<Label>(r)).Select(l => l.Text));
                string wanted = lines ? string.Join("|", kit.Skills.Select((s, i) => $"{Skills.KeyOf((SkillSlot)i)}|{s.Name}|{Words.Of(s.Text)}")) : "";
                if (shown != wanted) Check(false, $"{name}: satırlar yanlış ({shown})");
                if (!menu.Texts.Contains(Words.Of(kit.Short)) || Stage().Length != 1 || Stage()[0].Shown[0].Look != kit.Who) Check(false, $"{name}: kısa hikâye ya da sahne yanlış");
                if (Stage()[0].Size.Y < 339f) Check(false, $"{name}: sahne {Stage()[0].Size.Y:0} birime düştü");
                frames.Add(await Tidy(menu, name));
                if (folder.Length > 0) await Seconds(0.15f);
                if (everyone || kit.Who == CharacterKind.Ceri) await Look(everyone ? look.File : $"{look.File}-yapilmadi");
                // Hikâye sahnenin yerine açılır, bütünü görünür.
                await Turn();
                Label text = Seen<Label>(menu).Single(l => l.Text == Words.Of(kit.Story));
                if (Stage().Length != 0 || text.GetVisibleLineCount() < text.GetLineCount() || text.GetParent<Control>().Size.Y < text.GetMinimumSize().Y) Check(false, $"{name}: hikâye bütünüyle görünmüyor");
                frames.Add(await Tidy(menu, $"{name} hikâye"));
                if (everyone) await Look($"{look.File}-hikaye");
                await Turn();
            }
            Check(frames.All(f => f.IsEqualApprox(frames[0])), $"{size}: {(everyone ? "bütün satırlar açıkken" : "yapılmamış karakterlerde de")} çerçeve kıpırdamaz ({string.Join(", ", frames.Select(f => $"{f.Size.X:0}×{f.Size.Y:0}").Distinct())})");
        }
        // Hikâye açıkken başka karakter seçilince onunki yazar.
        await Turn();
        await Take("TOLGA");
        Check(menu.Texts.Contains(Words.Of(SkillTable.Kits[1].Story)) && Stage().Length == 0, "hikâye açıkken seçim değişince yeni karakterin hikâyesi gelir");

        // Klavye: kartlardan düğmeye varılır, Enter hikâyeyi açar ve kapatır, Esc çıkar.
        GameSettings.Look = CharacterKind.Yaman;
        menu.ShowCharacters();
        await Ticks(3);
        await Press(Key.Right);
        bool reached = Story().HasFocus();
        await Press(Key.Enter);
        bool opened = Stage().Length == 0 && GameSettings.Look == CharacterKind.Yaman;
        await Press(Key.Enter);
        Check(reached && opened && Stage().Length == 1, $"klavyeyle HİKÂYESİ düğmesine gidilir, hikâye açılıp kapanır ({reached}, {opened})");
        await Press(Key.Escape);
        Check(menu.Texts.Contains(Words.Of("ODA KUR")), "Esc ana menüye döner");

        // Yükleme ekranı: bütün ipuçları sırayla çıkar ve en dar ekranda da sığar.
        GetTree().Root.Size = sizes[0];
        GameSettings.Look = CharacterKind.Alpagut;
        string[] all = [Words.Of("İpucu: Eğilerek ya da durarak ateş edersen mermi daha az sapar."), Words.Of(SkillTable.Legend), Words.Of(SkillTable.FirstLife)];
        var tips = new HashSet<string>();
        for (int i = 0; i < 3; i++)
        {
            menu.ShowLoading();
            menu.Loading(1f);
            await Ticks(3);
            Inside(menu, "yükleme ipucu");
            tips.UnionWith(all.Where(menu.Texts.Contains));
            await Look($"yukleme{i}");
        }
        Check(tips.Count == 3, $"yükleme ekranında {tips.Count} ayrı ipucu");
        CharacterSheet.Everyone = false;
        GameSettings.Look = CharacterKind.Ceri;
        GetTree().Root.Size = before;
        _main.ShowMenu();
        await Ticks(3);
    }

    // ---------------------------------------------------------------- Liste, kayıt, ağ kodlaması

    private void CastList()
    {
        Check(GameSettings.Look == CharacterKind.Ceri, "ilk açılışta karakter ÇERİ");
        Check(Cast.Select((c, i) => (int)c.Kind == i).All(x => x) && Cast.Length == Enum.GetValues<CharacterKind>().Length, "listedeki sıra ağdaki sayıdır");
        Check(Cast.Select(c => c.Name).Distinct().Count() == Cast.Length && Cast.Select(c => c.File).Distinct().Count() == Cast.Length, "adlar ve dosyalar ayrı");
        Check(Cast[0].Ready && Casting.Ready.First() == CharacterKind.Ceri, $"ÇERİ her zaman seçilebilir (hazır: {string.Join(", ", Casting.Ready)})");
        Check(new[] { -1, -256, Cast.Length, 255, 256, 9999, int.MinValue, int.MaxValue }.All(n => Casting.Known(n) == CharacterKind.Ceri), "tanınmayan sayı ÇERİ olur");
        Check(Cast.All(c => Casting.Known((int)c.Kind) == (c.Ready ? c.Kind : CharacterKind.Ceri)), "modeli olmayan karakter ÇERİ olur");
    }

    private void CastSaved()
    {
        (string path, bool only) = (GameSettings.Path, GameSettings.ReadOnly);
        FieldInfo[] fields = [.. typeof(GameSettings).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => !f.IsLiteral && !f.IsInitOnly)];
        object?[] before = [.. fields.Select(f => f.GetValue(null))];
        string file = $"{OS.GetCacheDir()}/estergon-karakter-{System.Environment.ProcessId}.cfg";
        void Old(string text)
        {
            System.IO.File.WriteAllText(file, text);
            GameSettings.Look = CharacterKind.Ceri;
            GameSettings.Load();
        }
        try
        {
            (GameSettings.Path, GameSettings.ReadOnly) = (file, false);
            foreach (Characters.Look one in Cast)
            {
                GameSettings.Look = one.Kind;
                GameSettings.Save();
                GameSettings.Look = CharacterKind.Ceri;
                GameSettings.Load();
                if (GameSettings.Look != one.Kind) Check(false, $"{one.Name} kaydedilip okunmadı ({GameSettings.Look})");
            }
            Check(GameSettings.Look == Cast[^1].Kind, "her karakter ayar dosyasına yazılıp geri okunur");
            Old("[oyuncu]\nad=\"Selcan\"\nsilah=0\n[mac]\ntakim=6\n");
            Check(GameSettings.Look == CharacterKind.Ceri && GameSettings.PlayerName == "Selcan" && GameSettings.TeamSize == 6, "karakter satırı olmayan eski dosya okunur, karakter ÇERİ kalır");
            foreach (int wrong in new[] { -3, 99, 100000 })
            {
                Old($"[oyuncu]\nad=\"Selcan\"\nkarakter={wrong}\n");
                Check(GameSettings.Look == CharacterKind.Ceri && GameSettings.PlayerName == "Selcan", $"dosyadaki yanlış sayı ({wrong}) ÇERİ olur, öteki ayarlar okunur");
            }
        }
        finally
        {
            (GameSettings.Path, GameSettings.ReadOnly) = (path, only);
            System.IO.File.Delete(file);
            for (int i = 0; i < fields.Length; i++) fields[i].SetValue(null, before[i]);
            CrosshairSettings.Reset();
            GameSettings.ApplyVolume();
            TownLight.Quality = GameSettings.Quality;
        }
    }

    private void CastPacked()
    {
        T Call<T>(string method, object value) => (T)typeof(Net).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [value])!;
        Slot[] slots = [.. Cast.Select((c, i) => new Slot(i, (Team)(i % 2), i % 3 == 0 ? SlotKind.Player : SlotKind.Bot, i % 3 == 0 ? 100 + i : 0, $"Ad{i}", c.Kind))];
        Check(slots.All(s => Call<Slot>("ReadSlot", Call<Godot.Collections.Array>("PackSlot", s)) == s with { Look = Casting.Known((int)s.Look) }), "yer, karakteriyle birlikte paketlenip açılır");
        Godot.Collections.Array wrong = Call<Godot.Collections.Array>("PackSlot", slots[0]);
        foreach (int number in new[] { -5, 77, 4000 })
        {
            wrong[5] = number;
            if (Call<Slot>("ReadSlot", wrong).Look != CharacterKind.Ceri) Check(false, $"paketteki yanlış sayı kabul edildi: {number}");
        }
        string[] calls = [.. typeof(Net).GetMethods(BindingFlags.NonPublic | BindingFlags.Instance).Where(m => m.GetCustomAttribute<RpcAttribute>() is not null).Select(m => m.Name).Order(StringComparer.Ordinal)];
        Check(calls.Contains("SetLook") && string.CompareOrdinal("SetLook", "Refuse") > 0, "yeni ileti \"Refuse\"dan sonra sıralanır: eski sürüm yanıtını alır");
    }

    // ---------------------------------------------------------------- Botlara dağıtım

    private void CastDealt()
    {
        int ready = Casting.Ready.Count();
        HashSet<CharacterKind> first = [];
        int trials = 0, uneven = 0, doubled = 0, unready = 0, lost = 0;
        foreach (int size in new[] { 1, 2, 4, 6, 8 })
        foreach (int humans in new[] { 0, 1, 3 })
        for (int n = 0; n < 40; n++, trials++)
        {
            (int, string, Team)[] players = [.. Enumerable.Range(1, Math.Min(humans, size * 2)).Select(i => (i, $"K{i}", (Team)(i % 2)))];
            CharacterKind Chosen(int peer) => Casting.Known(peer % ready);
            Slot[] slots = Match.BuildSlots(new MatchSettings { TeamSize = size }, players, Chosen);
            Slot[] bots = [.. slots.Where(s => s.Kind == SlotKind.Bot)];
            if (slots.Where((s, i) => s.Id != i).Any() || slots.Any(s => s.Kind == SlotKind.Player && s.Look != Chosen(s.Peer))) lost++;
            if (bots.Any(b => !Cast[(int)b.Look].Ready)) unready++;
            if (bots.Length > 0) first.Add(bots[0].Look);
            int[] counts = [.. Casting.Ready.Select(k => bots.Count(b => b.Look == k))];
            if (counts.Max() - counts.Min() > 1) uneven++;
            foreach (Team team in new[] { Team.Blue, Team.Red })
            {
                CharacterKind[] worn = [.. bots.Where(b => b.Team == team).Select(b => b.Look)];
                if (worn.Distinct().Count() < worn.Length && slots.Where(s => s.Team == team).Select(s => s.Look).Distinct().Count() < ready) doubled++;
            }
        }
        Check(lost == 0, $"{trials} dağıtımda oyuncular seçtiği karakterde, yerlerin sırası aynı");
        Check(unready == 0, "botlara yalnız hazır karakterler verilir");
        Check(uneven == 0, $"hazır karakterler tükenmeden hiçbiri yinelenmez ({ready} karakter, {uneven} aykırı)");
        Check(doubled == 0, $"iki takımın içinde de çeşit var: takımda bütün karakterler görülmeden iki bot aynısını giymez ({doubled} aykırı)");
        Check(first.Count >= Math.Min(ready, 6), $"dağıtım her maçta başka ({first.Count} ayrı karakterle başladı)");
    }

    // ---------------------------------------------------------------- Maçın içinde

    private async Task CastMatch()
    {
        SpeedUp(8);
        GameSettings.Look = CharacterKind.Toygar;
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.TeamBattle, TeamSize = 4 }, captureMouse: false);
        Silence(match);
        Soldier me = match.LocalSoldier!;
        match.Player!.Scripted = default(SoldierCommand);
        await Until(() => !match.Frozen, 8f);
        CharacterKind[] Worn() => [.. match.Soldiers.Select(s => s.Model.Look)];
        CharacterKind[] dealt = Worn();
        Check(me.Look == CharacterKind.Toygar && me.Model.Look == CharacterKind.Toygar, "oyuncu seçtiği karakterle başlar");
        Check(match.Soldiers.All(s => match.Slots[s.Id].Look == s.Look && s.Model.Look == s.Look), "botlar yerlerine yazılan karakterle görünür");
        Check(match.Soldiers.Where(s => s.IsBot).Select(s => s.Look).Distinct().Count() == 7, "yedi bot yedi ayrı karakter");

        // Seçim hemen yazılır, görünüş sonraki doğuşta gelir.
        (me.Kills, me.Deaths) = (3, 1);
        GameSettings.Look = CharacterKind.Cakir;
        match.AskLook();
        SoldierModel old = me.Model;
        Check(match.Slots[me.Id].Look == CharacterKind.Cakir && me is { Alive: true, Kills: 3, Deaths: 1 } && me.Model == old && old.Look == CharacterKind.Toygar, "maçta değişince asker düşmez, skor kalır, görünüş yaşarken aynıdır");
        match.ApplyDamage(match.Soldiers[5], me, 999f, false);
        await Ticks(60);
        Check(!me.Alive && me.Model == old && old.Visible, "yerdeki beden eski karakteriyle yatar");
        await Until(() => me.Alive, 8f);
        await Ticks(2);
        Check(me.Model.Look == CharacterKind.Cakir && me.Model != old, "yeni doğuşta yeni karakter");
        old = me.Model;
        match.AskLook();
        match.Teleport(me, me.GlobalPosition, 0f);
        Check(me.Model == old, "aynı karakterle doğunca gövde yeniden kurulmaz");

        // Yalnız görünüş: aynı iskelet ölçüsü, can, göz ve çarpışma gövdesi.
        float Height(Soldier s) => ((CapsuleShape3D)s.GetChildren().OfType<CollisionShape3D>().Single().Shape).Height;
        Check(match.Soldiers.All(s => Mathf.IsEqualApprox(Height(s), Soldier.StandHeight) && s.Health == Soldier.MaxHealth && Mathf.IsEqualApprox(s.EyeHeight, me.EyeHeight) && s.Model.Scale.IsEqualApprox(me.Model.Scale)), "boy, can, göz yüksekliği ve çarpışma gövdesi bütün karakterlerde aynı");

        // Botlar maç boyunca aynı kalır: ölünce ve takım değiştirince de.
        foreach (Soldier bot in match.Soldiers.Where(s => s.IsBot)) match.ApplyDamage(me, bot, 999f, false);
        await Until(() => match.Soldiers.All(s => s.Alive), 10f);
        Check(match.AskSwitch() == SwitchAnswer.Done, "takım değiştirildi");
        await Until(() => match.Soldiers.All(s => s.Alive), 10f);
        dealt[me.Id] = CharacterKind.Cakir;
        Check(me.Team == Team.Red && Worn().SequenceEqual(dealt), "doğuştan ve takım değişiminden sonra herkes aynı karakterde");

        // Deathmatch
        match = _main.StartMatch(new MatchSettings { Mode = GameMode.Deathmatch, TeamSize = 4 }, captureMouse: false);
        Silence(match);
        await Ticks(5);
        Check(match.LocalSoldier!.Model.Look == CharacterKind.Cakir && match.Soldiers.Where(s => s.IsBot).Select(s => s.Model.Look).Distinct().Count() == 7, "Deathmatch'te de seçilen karakter ve çeşitli botlar");

        // Odada yer değiştirenler: gelen oyuncu bildirene kadar ÇERİ, ayrılanın yerine geçen bot en az görülen karakterle.
        _main.ShowMenu();
        Check(await Net.HostAsync(false, new MatchSettings { TeamSize = 4 }) is null, "oda kuruldu");
        Net.Begin();
        match = _main.Match!;
        Silence(match);
        await Ticks(5);
        Check(match.LocalSoldier!.Look == CharacterKind.Cakir, "odadan başlayan maçta oda sahibi seçtiği karakterde");
        Check(match.Seat(77, "Konuk", Team.Red), "konuk maça alındı");
        Soldier guest = match.Soldiers.Single(s => s.DisplayName == "Konuk");
        Check(guest.Look == CharacterKind.Ceri && guest.Model.Look == CharacterKind.Ceri, "seçimini bildirmeyen konuk ÇERİ görünür");
        CharacterKind[] others = [.. match.Soldiers.Where(s => s.IsBot).Select(s => s.Look)];
        match.Unseat(77);
        Check(guest.IsBot && guest.Model.Look == guest.Look && !others.Contains(guest.Look), $"yerine geçen bot öteki botlarda olmayan bir karakter aldı ({guest.Look})");
        SpeedUp(1);
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.2f);
    }

    // ---------------------------------------------------------------- Ekran

    private async Task CastScreen()
    {
        string folder = _args.GetValueOrDefault("klasor", ""), size = $"secme-{GetWindow().Size.X}x{GetWindow().Size.Y}";
        Menu menu = _main.Menu;
        Characters.Look[] ready = [.. Cast.Where(c => c.Ready)];
        CharacterStage Stage() => menu.FindChildren("*", "TextureRect", true, false).OfType<CharacterStage>().Last(s => s.Portrait is null && !s.IsQueuedForDeletion() && s.IsVisibleInTree());
        Button Card(CharacterKind kind) => menu.FindChildren("*", "Button", true, false).Cast<Button>().Last(b => b.IsVisibleInTree() && b.FindChildren("*", "Label", true, false).Cast<Label>().Any(l => l.Text == Cast[(int)kind].Name));
        async Task Press(Key key)
        {
            foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = down });
            await Seconds(0.1f);
        }
        bool Stands(CharacterKind kind) => Stage().Shown is [{ Team: Team.Blue } blue, { Team: Team.Red } red] && blue.Look == kind && red.Look == kind && blue.Model.Look == kind && red.Model.Look == kind;
        double orphans = Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount);

        GameSettings.Look = CharacterKind.Ceri;
        menu.ShowMain();
        await Seconds(0.3f);
        Inside(menu, "karakter-menu");
        await Shoot(folder, $"{size}-anamenu");
        ulong began = Time.GetTicksUsec();
        await Choose(menu, "KARAKTER");
        await Ticks(1);
        GD.Print($"ekranın açılışı: {(Time.GetTicksUsec() - began) / 1000.0:0} ms");
        Check(ready.All(c => menu.Texts.Contains(c.Name)) && Cast.Where(c => !c.Ready).All(c => !menu.Texts.Contains(c.Name)), $"ekranda yalnız hazır karakterler var ({ready.Length})");
        Check(Card(CharacterKind.Ceri) is { ButtonPressed: true } own && own.HasFocus() && Stands(CharacterKind.Ceri), "açılınca seçili kart işaretli, iki takımın askeri sahnede");
        float turned = Stage().Shown[0].Rotation.Y;
        await Seconds(0.8f);
        Check(Mathf.AngleDifference(turned, Stage().Shown[0].Rotation.Y) > 0.1f, "askerler yavaşça döner");
        // Bir tam dönüşte silahın ucu sahnenin kenarında kesilmez.
        Camera3D camera = Stage().FindChildren("*", "Camera3D", true, false).Cast<Camera3D>().Single();
        float wide = camera.GetViewport().GetVisibleRect().Size.X, room = float.MaxValue;
        foreach (Soldier one in Stage().Shown)
        {
            Transform3D kept = one.Transform;
            for (int i = 0; i < 72; i++)
            {
                one.Transform = new Transform3D(new Basis(Vector3.Up, i * Mathf.Tau / 72f), Vector3.Zero) * kept;
                float x = camera.UnprojectPosition(one.Model.Muzzle.GlobalPosition).X;
                room = Mathf.Min(room, Mathf.Min(x, wide - x) / wide);
            }
            one.Transform = kept;
        }
        Check(room > 0.005f, $"dönerken silah sahnenin kenarında kesilmiyor (en dar pay %{room * 100f:0.0})");
        await Tidy(menu, "karakter");
        await Seconds(1.2f);
        GD.Print($"ekranın hızı: {Engine.GetFramesPerSecond():0} FPS");
        await Shoot(folder, $"{size}-karakter");
        if (ready.Length > 1)
        {
            // Klavye: sağ, (ikinci sıra varsa) aşağı, Enter
            await Press(Key.Right);
            if (ready.Length > 4) await Press(Key.Down);
            CharacterKind there = ready[ready.Length > 4 ? 4 : 1].Kind, last = ready[^1].Kind;
            Check(Card(there).HasFocus() && GameSettings.Look == CharacterKind.Ceri && Stands(CharacterKind.Ceri), "ok tuşlarıyla gezilir, seçim değişmez");
            await Shoot(folder, $"{size}-klavye");
            await Press(Key.Enter);
            Check(GameSettings.Look == there && Stands(there) && Card(there).ButtonPressed && !Card(CharacterKind.Ceri).ButtonPressed, "Enter karakteri seçer, sahne değişir");
            // Fare
            foreach (CharacterKind kind in new[] { CharacterKind.Ceri, last })
            {
                Vector2 spot = GetViewport().GetStretchTransform() * Card(kind).GetGlobalRect().GetCenter();
                foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = spot, GlobalPosition = spot });
                await Seconds(0.3f);
                Check(GameSettings.Look == kind && Stands(kind), $"fareyle tıklanan karakter seçilir ({kind})");
            }
            await Tidy(menu, "karakter-secili");
            await Shoot(folder, $"{size}-secili");
        }
        CharacterKind chosen = GameSettings.Look;
        await Press(Key.Escape);
        Check(menu.ButtonNamed(Words.Of("ODA KUR")) is not null || menu.Texts.Contains(Words.Of("ODA KUR")), "Esc ana menüye döner");
        await Choose(menu, "KARAKTER");
        Check(Card(chosen).ButtonPressed && Stands(chosen), "yeniden açılınca seçim yerinde");
        await Choose(menu, "GERİ");

        // Maçta: Esc menüsünden
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 2 }, captureMouse: false);
        Silence(match);
        Soldier me = match.LocalSoldier!;
        await Until(() => !match.Frozen, 5f);
        await Seconds(0.3f);
        await Press(Key.Escape);
        Check(GetTree().Paused && menu.ButtonNamed(Words.Of("KARAKTER")) is not null, "duraklatma menüsünde KARAKTER düğmesi var");
        await Tidy(menu, "karakter-durakla");
        await Shoot(folder, $"{size}-durakla");
        await Choose(menu, "KARAKTER");
        Check(menu.Texts.Contains(Words.Of(Skills.On ? SkillTable.LookLater : "Yeni görünüşün sonraki doğuşta gelir")) && Stands(chosen), "maçta da aynı ekran açılır, ne zaman değişeceği yazar");
        await Seconds(0.3f);
        await Tidy(menu, "karakter-macta");
        await Shoot(folder, $"{size}-macta");
        CharacterKind next = ready[(Array.FindIndex(ready, c => c.Kind == chosen) + 1) % ready.Length].Kind;
        Card(next).EmitSignal(BaseButton.SignalName.Pressed);
        await Seconds(0.1f);
        Check(match.Slots[me.Id].Look == next && me.Model.Look == chosen && Stands(next), "maçta seçilen karakter yazıldı, asker doğana dek aynı");
        await Press(Key.Escape);
        Check(GetTree().Paused && menu.ButtonNamed(Words.Of("DEVAM ET")) is not null, "Esc duraklatma menüsüne döner");
        await Press(Key.Escape);
        Check(!GetTree().Paused && !menu.Visible, "ikinci Esc oyuna döner");
        match.Teleport(me, me.GlobalPosition, 0f);
        Check(me.Model.Look == next, "sonraki doğuşta yeni karakter");
        await Seconds(0.3f);

        // Odada
        _main.ShowMenu();
        Check(await Net.HostAsync(false, new MatchSettings { TeamSize = 4 }) is null, "oda kuruldu");
        _main.ShowRoom();
        await Seconds(0.3f);
        await Tidy(menu, "karakter-oda");
        await Shoot(folder, $"{size}-oda");
        await Choose(menu, "KARAKTER");
        await Seconds(0.2f);
        Check(Stands(next), "odadan da açılır");
        // Oda dolunca da düğme sığar.
        var members = (List<Net.Member>)typeof(Net).GetField("_members", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(Net)!;
        for (int i = 1; i < 16; i++) members.Add(new Net.Member(900 + i, Names.Bots[i], (Team)(i % 2)));
        foreach (GameMode mode in new[] { GameMode.TeamBattle, GameMode.Deathmatch })
        {
            (Net.Settings.Mode, Net.Settings.TeamSize) = (mode, 8);
            menu.ShowRoom();
            await Seconds(0.2f);
            await Shoot(folder, $"{size}-dolu-oda-{(mode == GameMode.Deathmatch ? "dm" : "takim")}");
            Rect2 people = Seen<Button>(menu).Single(b => b.Text == Words.Of("KARAKTER")).GetGlobalRect();
            float top = Seen<PanelContainer>(menu).Min(p => p.GetGlobalRect().Position.Y);
            GD.Print($"dolu oda ({mode}): düğmenin altı {people.End.Y:0}, en üst çerçeve {top:0}, ekran {menu.GetViewportRect().Size.Y:0}");
            await Tidy(menu, $"dolu-oda-{mode}");
        }
        members.RemoveRange(1, members.Count - 1);
        await Choose(menu, "KARAKTER");
        await Tidy(menu, "karakter-odadan");
        await Choose(menu, "GERİ");
        Check(menu.ButtonNamed(Words.Of("BAŞLAT")) is not null, "GERİ odaya döner");
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.3f);
        double left = Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount) - orphans;
        Check(left <= 0, $"kapanan ekranlardan geride nesne kalmadı ({left})");
        GameSettings.Look = CharacterKind.Ceri;
    }

    // ---------------------------------------------------------------- Ağda

    // Konuk bilinmeyen sayıyı yollarken üstünde ÇERİ olmayan bir karakter bulunur.
    private static CharacterKind HostFirst => Casting.Ready.ElementAt(1);
    private static CharacterKind HostNext => Casting.Ready.First();
    private static CharacterKind GuestFirst => Casting.Ready.First();
    private static CharacterKind GuestNext => Casting.Ready.Last();

    /// <summary>Botların karakterleri dengeli mi: en çok görülenle en az görülen arasında en çok bir fark.</summary>
    private static bool Mixed(Match match)
    {
        int[] counts = [.. Casting.Ready.Select(k => match.Soldiers.Count(s => s.IsBot && s.Look == k))];
        return counts.Max() - counts.Min() <= 1;
    }

    /// <summary>Kim hangi karakterde: yerde yazan ve askerin üstündeki.</summary>
    private static string Cloak(Match match) => string.Join(",", match.Soldiers.Select(s => $"{s.DisplayName}:{(int)match.Slots[s.Id].Look}{(s.Alive && s.Model.Look != s.Look ? $"!{(int)s.Model.Look}" : "")}"));

    private async Task CastHost()
    {
        Check(await Net.HostAsync(false, new MatchSettings { TeamSize = 4, Mode = GameMode.TeamBattle }) is null, "oda kuruldu");
        _main.ShowRoom();
        // Konuk maç sürerken girsin: ilk bağlanışında herkesin karakterini öğrenmeli.
        Net.Begin();
        Match match = _main.Match!;
        Silence(match);
        Check(Mixed(match), $"botlara karakterler dengeli dağılmış ({string.Join(", ", match.Soldiers.Where(s => s.IsBot).Select(s => s.Look))})");
        Soldier me = match.LocalSoldier!;
        await Until(() => !match.Frozen, 8f);
        GD.Print($"VERI oda {Net.RoomCode}");
        await Hear("hazir", 40f);
        Soldier guest = match.Soldiers.Single(s => s.DisplayName == "Konuk");
        int peer = match.Slots[guest.Id].Peer;
        Check(me.Model.Look == HostFirst && guest.Look == GuestFirst && guest.Model.Look == GuestFirst, $"oda sahibi {HostFirst}, sonradan giren konuk hemen {guest.Model.Look}");
        Check(await Hear("ilk") == Cloak(match), $"konuk herkesi aynı karakterle görüyor: {Cloak(match)}");

        // Konuk maçta değiştirir
        guest.Kills = 4;
        match.Describe(peer);
        await Seconds(0.4f);
        Tell("degistir");
        await Until(() => guest.Look == GuestNext, 6f);
        Check(guest is { Alive: true, Kills: 4 } && guest.Look == GuestNext && guest.Model.Look == GuestFirst, "konuğun seçimi geldi: skoru ve askeri kaldı, görünüşü doğana dek aynı");
        await Hear("degisti");
        match.ApplyDamage(me, guest, 999f, false);
        await Seconds(1f);
        Check(!guest.Alive && guest.Model.Look == GuestFirst, "düşen beden eski karakteriyle");
        await Until(() => guest.Alive, 10f);
        Check(guest.Model.Look == GuestNext, "konuk yeni karakteriyle doğdu");
        await Seconds(0.5f);
        Tell("dogdu");
        Check(await Hear("yeni") == Cloak(match), "iki ekranda da aynı");

        // Yanlış sayı
        Tell("yanlis");
        await Hear("yolladi");
        await Until(() => guest.Look == CharacterKind.Ceri, 6f);
        Check(guest.Look == CharacterKind.Ceri && match.Slots[guest.Id].Look == CharacterKind.Ceri, "bilinmeyen sayı ÇERİ oldu");
        Tell("duzelt");
        await Until(() => guest.Look == GuestNext, 6f);

        // Oda sahibi değiştirir, konuk takım değiştirir
        GameSettings.Look = HostNext;
        match.AskLook();
        // Denge kuralı geçişe izin versin diye oda sahibi önce konuğun yanına konur.
        Soldier other = match.Soldiers.First(s => s.IsBot && s.Team == Team.Red);
        (Slot mine, Slot theirs) = (match.Slots[me.Id], match.Slots[other.Id]);
        match.ShowSlot(mine with { Team = Team.Red });
        match.ShowSlot(theirs with { Team = Team.Blue });
        match.Describe(peer);
        await Seconds(0.5f);
        Tell("takim");
        await Until(() => guest.Team == Team.Blue, 6f);
        match.Teleport(me, me.GlobalPosition, 0f);
        await Until(() => match.Soldiers.All(s => s.Alive), 10f);
        Check(guest.Team == Team.Blue && guest.Look == GuestNext && guest.Model.Look == GuestNext && guest.Model.Side == Team.Blue && me.Model.Look == HostNext, "takım değiştiren konuk karakterini korudu, oda sahibininki değişti");
        await Seconds(0.5f);
        Tell("bak");
        Check(await Hear("takimdan-sonra") == Cloak(match), $"takım değişince de aynı: {Cloak(match)}");

        // Kopup döner
        Tell("cik");
        await Until(() => Net.Members.Count == 1, 12f);
        await Seconds(0.3f);
        Check(guest.IsBot && Mixed(match), $"yerine geçen bot en az görülen karakteri aldı ({guest.Look})");
        _heard.Remove("hazir");
        _heard.Remove("ilk");
        Tell("don");
        await Hear("hazir", 30f);
        guest = match.Soldiers.Single(s => s.DisplayName == "Konuk");
        Check(guest.Look == GuestNext && guest.Model.Look == GuestNext, "dönen konuk son seçtiği karakterde");
        Check(await Hear("ilk") == Cloak(match), "döndükten sonra iki ekranda da aynı");

        // Yeni maç: botlar yeniden dağıtılır
        Net.Begin();
        match = _main.Match!;
        Silence(match);
        await Hear("yeni-mac", 30f);
        Check(match.LocalSoldier!.Look == HostNext && Mixed(match) && await Hear("yeni-mac") == Cloak(match), $"yeni maçta da aynı: {Cloak(match)}");
        Tell("bitti");
        await Until(() => Net.Members.Count == 1, 10f);
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.5f);
    }

    private async Task CastGuest()
    {
        async Task<Match> Enter()
        {
            Check(await Net.JoinAsync(_args["adres"]) is null, "odaya bağlanıldı");
            await Until(() => _main.Match?.LocalSoldier is { Alive: true } && _main.Match.Soldiers.All(s => s.Alive), 20f);
            _main.Match!.Player!.Scripted = default(SoldierCommand);
            await Seconds(0.5f);
            Tell("hazir");
            Tell("ilk", Cloak(_main.Match));
            return _main.Match;
        }
        Match match = await Enter();
        Soldier me = match.LocalSoldier!, host = match.Soldiers.Single(s => s.DisplayName == "Kurucu");
        Check(me.Model.Look == GuestFirst && host.Model.Look == HostFirst, $"konuk kendini {me.Model.Look}, oda sahibini {host.Model.Look} görüyor");

        await Hear("degistir");
        GameSettings.Look = GuestNext;
        match.AskLook();
        await Until(() => me.Look == GuestNext, 6f);
        Check(me is { Alive: true, Kills: 4 } && me.Look == GuestNext && me.Model.Look == GuestFirst, $"yeni seçim herkese yayıldı, skor sıfırlanmadı ({me.Kills})");
        Tell("degisti");
        await Hear("dogdu", 30f);
        Check(me.Alive && me.Model.Look == GuestNext, $"yeni karakterle doğdu ({me.Model.Look})");
        Tell("yeni", Cloak(match));

        await Hear("yanlis");
        Net.RpcId(1, "SetLook", 250);
        Tell("yolladi");
        await Until(() => me.Look == CharacterKind.Ceri, 6f);
        Check(me.Look == CharacterKind.Ceri, "bilinmeyen sayı konukta da ÇERİ göründü");
        await Hear("duzelt");
        match.AskLook();
        await Hear("takim");
        await Until(() => me.Look == GuestNext && me.Alive, 8f);
        match.AskSwitch();
        await Hear("bak", 30f);
        Check(host.Model.Look == HostNext && me.Model.Look == GuestNext && me.Model.Side == Team.Blue, "oda sahibinin yeni karakteri görünüyor, konuk kendi karakterinde ve yeni takımında");
        Tell("takimdan-sonra", Cloak(match));

        await Hear("cik");
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(1.5f);
        match = await Enter();
        Check(match.LocalSoldier!.Model.Look == GuestNext, "dönünce yine son seçtiği karakterde");
        Match before = match;
        await Until(() => _main.Match is { LocalSoldier.Alive: true } now && now != before && now.Soldiers.All(s => s.Alive), 30f);
        await Seconds(0.5f);
        Tell("yeni-mac", Cloak(_main.Match!));
        await Hear("bitti");
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.3f);
    }
}
