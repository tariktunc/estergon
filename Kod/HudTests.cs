using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

public partial class WeaponList
{
    /// <summary>Test ölçüsü: satırların görünen adı (yoksa boş) ve içindekilerin parlaklığı.</summary>
    public (string Name, float Light)[] Seen() => [.. _rows.Select(r => (r.Name.Visible ? r.Name.Text : "", r.Front.Modulate.A))];
    /// <summary>Test ölçüsü: satırın ekranda boyanan yeri.</summary>
    public Rect2 RowArea(int row) => new(_rows[row].Back.GlobalPosition + new Vector2(Left(_rows[row]), 0f), Wide - Left(_rows[row]), Line);
}

public partial class TeamStrip
{
    /// <summary>Test ölçüsü: simgesi görünen oyuncular (skora en yakından) ve çizilen canları; rakipte can hep 0'dır.</summary>
    public (Soldier Who, int Health)[] Seen() => [.. _side.Select(s => (s, _team == _match.ViewTeam ? Mathf.CeilToInt(s.Health) : 0))];
}

public partial class BigMap
{
    /// <summary>Test ölçüsü: panonun ekrandaki yeri.</summary>
    public Rect2 PanoArea => Pano with { Position = GlobalPosition + Pano.Position };
}

public partial class Hud
{
    /// <summary>Test: ağa bağlanmadan oda kodu kutusunu gösterir.</summary>
    public void ShowCode(string code) => (_link.Text, _linkBox.Visible) = (Words.Of("ODA  {0}", code), true);

    /// <summary>Test ölçüsü: şu an görünen parçaların adı ve ekranda kapladığı yer.</summary>
    public List<(string Name, Rect2 Area)> Parts()
    {
        var parts = new List<(string, Rect2)>();
        foreach (Control c in FindChildren("*", "Control", true, false).OfType<Control>())
        {
            if (!c.IsVisibleInTree() || c.IsQueuedForDeletion()) continue;
            string kind = c.GetType().Name;
            if (c is WeaponList list) for (int i = 0; i < 4; i++) parts.Add(($"silah {i + 1}", list.RowArea(i)));
            else if (c is BigMap map) parts.Add((kind, map.PanoArea));
            else if (c is Minimap) parts.Add((kind, c.GetGlobalRect().Grow((Minimap.Side - c.Size.X) * 0.5f)));
            else if (c is SkillBar bar) for (int i = 0; i < 3; i++) parts.Add(($"yetenek {i + 1}", bar.AreaOf(i)));
            else if (c is TeamStrip or ScoreBar or CaptureBar or RankRow or Vitals or GunPicker or KeyHint or SkillWord or Notice or Board || c.GetParent() is KillFeed or AssistNote) parts.Add((kind, c.GetGlobalRect()));
            else if (c == _linkBox || c == _time) parts.Add((c == _time ? "süre" : "oda kodu", c.GetGlobalRect()));
            else if (c is ZoneBadge && c.GetParent() is HBoxContainer) parts.Add((kind, c.GetGlobalRect()));
            else if (c is ZoneNews) parts.Add((kind, c.GetGlobalRect().GrowIndividual(-60f, 0f, -60f, 0f))); // Kutusu yazısı kadardır, denetimin eni sabittir.
            else if (c.GetParent() is ZoneMarks) parts.Add(("bölge işareti", new Rect2(c.GlobalPosition - new Vector2(35f, 20f), 70f, 63f)));
        }
        return parts;
    }
}

/// <summary>
/// Kapmaca göstergelerinin ve silah seçiminin resimli denemesi:
///   -- --test=gosterge --klasor=C:/...     (başka boy için --ekran=2560x1080; iki dilde koşar)
///   -- --test=liste --klasor=C:/...        sağ alttaki silah listesi: seçim, sönme, bombalar, ölüm, komşularıyla aralığı
///   -- --test=yerlesim --klasor=C:/...     üç oyun türünde bütün parçaların yeri: hiçbiri ötekine değmez; takım simgeleri, can panosu, geniş ekran
/// </summary>
public partial class Tests
{
    private async Task GunList()
    {
        string folder = _args.GetValueOrDefault("klasor", "");
        GameSettings.Weapon = WeaponKind.Rifle;
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.Conquest, TeamSize = 8 }, captureMouse: false);
        Soldier me = match.LocalSoldier!, foe = match.Soldiers.First(s => s.Team != me.Team);
        PlayerController player = match.Player!;
        Silence(match);
        Hud hud = FindHud();
        WeaponList list = Part<WeaponList>(hud);
        Vitals vitals = hud.GetChildren().OfType<Vitals>().Single();
        string[] names = [Arsenal.Of(WeaponKind.Rifle).Title, Names.Pistol, Words.Of("BIÇAK"), Words.Of("EL BOMBASI")];
        var still = new SoldierCommand { Yaw = Mathf.Pi };
        async Task Hold(SoldierCommand cmd, float seconds = 0.4f)
        {
            player.Scripted = cmd;
            await Seconds(seconds);
        }
        async Task Look(string name)
        {
            Inside(hud, name);
            await Shoot(folder, name);
        }
        // Eldeki satır hep tam parlak, yalnız onun adı yazılı; ötekilerin parlaklığı verilen kadar.
        void Shows(HeldSlot held, string name, float others, string when)
        {
            var rows = list.Seen();
            Check(list.IsVisibleInTree() && rows.Select((r, i) => i == (int)held ? r.Name == name && r.Light > 0.99f : r.Name.Length == 0 && Mathf.Abs(r.Light - others) < 0.02f).All(x => x), $"{when}: {string.Join(", ", rows.Select(r => $"{(r.Name.Length > 0 ? r.Name : "-")} %{r.Light * 100f:0}"))}");
        }

        await Seconds(0.6f);
        Shows(HeldSlot.Main, names[0], 1f, "maç öncesinde dört satır da parlak");
        await Until(() => !match.Frozen, 5f);
        match.Teleport(me, Field, still.Yaw);
        await Hold(still, 4.5f);
        Shows(HeldSlot.Main, names[0], 0.55f, "bir süre sonra eldeki dışındakiler söner, kaybolmaz");
        await Look("s1-ana-silah");

        // Yeri ve boyu
        float k = 1080f / 900f; // 1920x1080'de bir birimin pikseli
        Rect2 box = list.GetGlobalRect(), card = vitals.GetGlobalRect(), main = list.RowArea(0), other = list.RowArea(1);
        Vector2 screen = hud.GetViewportRect().Size;
        Near(box.End.X, screen.X - HudLook.Edge - HudLook.Inset(screen.X), 0.5f, "liste sağ kenarda");
        Check(Mathf.Abs(box.End.Y - card.End.Y) < 0.5f && card.End.X < box.Position.X && Mathf.Abs(card.GetCenter().X - screen.X * 0.5f) < 0.5f, $"liste en altta, can ve mermi panosuyla aynı hizada; pano tam ortada ({card.Size * k})");
        Check(main.Size.X * k is > 210f and < 285f && main.Size.Y * k is >= 40f and <= 48f && other.Size.X < main.Size.X && other.End.X == main.End.X, $"1920x1080'de eldeki satır {main.Size.X * k:0}x{main.Size.Y * k:0}, ötekiler {other.Size.X * k:0} piksel");

        foreach ((HeldSlot slot, string name) in new[] { (HeldSlot.Pistol, "s2-tabanca"), (HeldSlot.Knife, "s3-bicak"), (HeldSlot.Bomb, "s4-bomba") })
        {
            await Hold(still with { Slot = slot });
            Shows(slot, names[(int)slot], 1f, "silah değişince hepsi parlar");
            await Look(name + "-hemen");
            await Hold(still with { Slot = slot }, 4.5f);
            Shows(slot, names[(int)slot], 0.55f, "sonra söner");
            await Look(name);
        }

        // Bombalar biter
        await Hold(still with { Slot = HeldSlot.Bomb, NextBomb = true }, 0.02f);
        await Hold(still);
        me.Belt.Refill();
        me.Belt.Use(GrenadeKind.Frag);
        Check(me.Belt is { Selected: GrenadeKind.Frag, Coming: GrenadeKind.Flash }, "biten bombanın yerine sıradaki kalan işaretlenir");
        await Seconds(0.2f);
        await Look("s5-bir-bomba-bitti");
        await Hold(still with { Slot = HeldSlot.Bomb });
        Shows(HeldSlot.Bomb, Words.Of("FLAŞ"), 1f, "sıradaki bomba adıyla");
        await Hold(still);
        me.Belt.Set([0, 0, 0, 0]);
        me.Sidearm.Load(0, 0);
        await Hold(still with { Slot = HeldSlot.Bomb });
        Shows(HeldSlot.Main, names[0], 1f, "bomba kalmayınca 4 eldekini değiştirmez");
        Check(list.RowArea(3) == new Rect2(other.Position.X, list.RowArea(3).Position.Y, other.Size), "bombalar bitince satır yerini korur");
        await Look("s6-bomba-ve-tabanca-bitti");

        // Bölge işaretleri nereye bakılırsa bakılsın listenin üstünden geçer.
        ZoneMarks marks = hud.GetChildren().OfType<ZoneMarks>().Single();
        int over = 0, seen = 0;
        for (int i = 0; i < 48; i++)
        {
            player.Scripted = still with { Yaw = i * Mathf.Tau / 24f, Pitch = i < 24 ? 0.7f : 0f };
            await Ticks(3);
            await Frames(2);
            foreach (Control mark in marks.GetChildren().OfType<Control>().Where(m => m.Visible))
            {
                seen++;
                if (new Rect2(mark.GlobalPosition - new Vector2(35f, 20f), 70f, 63f).Intersects(box)) over++;
            }
        }
        Check(over == 0 && seen > 24, $"bölge işareti listenin üstüne binmez ({seen} yerden {over})");

        // Silah seçme ekranı, ipucu, skor tablosu
        await Hold(still);
        GunPicker picker = hud.GetChildren().OfType<GunPicker>().Single();
        picker.Toggle(true);
        await Seconds(0.3f);
        Check(!picker.GetGlobalRect().Intersects(box), "silah seçme ekranı listeye değmez");
        await Look("s7-silah-sec");
        picker.Toggle(false);
        Input.ActionPress("tablo");
        await Seconds(0.4f);
        Board board = hud.GetChildren().OfType<Board>().Single();
        Check(list.IsVisibleInTree() && Enumerable.Range(0, 4).All(i => !list.RowArea(i).Intersects(board.GetGlobalRect())), $"16 kişilik skor tablosu listeye değmez ({board.GetGlobalRect()}, {list.RowArea(0)})");
        await Look("s8-tablo");
        Input.ActionRelease("tablo");
        BigMap map = hud.GetChildren().OfType<BigMap>().Single();
        foreach (bool open in new[] { true, false }) // Aynı tuş açar, kapatır.
        {
            await Frames(1); // Basış, göstergelerin işlediği kareden hemen önceye düşsün.
            Input.ActionPress("harita");
            await Frames(1);
            Input.ActionRelease("harita");
            await Seconds(0.2f);
            Check(map.Visible == open && list.IsVisibleInTree(), $"büyük harita {(open ? "açılır" : "kapanır")}, liste kaybolmaz");
            if (open) await Look("s11-harita");
        }

        // Ölüm ve doğuş
        await Until(() => !me.Protected, 5f);
        await Hold(still with { Slot = HeldSlot.Pistol });
        match.ApplyDamage(foe, me, 999f, true);
        await Seconds(1f);
        Check(!me.Alive && list.IsVisibleInTree() && Mathf.Abs(list.Modulate.A - 0.45f) < 0.01f && vitals.Modulate.A == list.Modulate.A, "ölünce liste panoyla birlikte soluklaşır, kaybolmaz");
        foreach (Control neighbour in hud.GetChildren().OfType<Control>().Where(c => c is GunPicker or Notice or KeyHint && c.Visible)) Check(!neighbour.GetGlobalRect().Intersects(box), $"ölüm ekranında {neighbour.GetType().Name} listeye değmez");
        await Look("s9-olu");
        player.Scripted = still;
        await Until(() => me.Alive, 10f);
        await Seconds(0.5f);
        Check(list.Modulate.A == 1f && me.Belt.Counts.Sum() == 4 && !me.Sidearm.Empty, "doğunca liste tam parlak, bombalar ve mermiler yeniden dolu");
        Shows(HeldSlot.Main, names[0], 1f, "doğunca ana silah seçili");
        await Look("s10-dogdu");
        GameSettings.Weapon = WeaponKind.Carbine;
    }

    private static T Part<T>(Hud hud) where T : Control => hud.FindChildren("*", "Control", true, false).OfType<T>().Single();

    /// <summary>Görünen parçalar ekranın içinde mi, birbirine değiyor mu?</summary>
    private void Apart(Hud hud, string name)
    {
        List<(string Name, Rect2 Area)> parts = hud.Parts();
        Label fps = _main.GetNode<FpsMeter>("Fps").GetChildren().OfType<Label>().Single();
        if (fps.IsVisibleInTree()) parts.Add(("kare hızı", fps.GetGlobalRect()));
        Rect2 screen = hud.GetViewportRect().Grow(0.5f);
        var bad = parts.Where(p => !screen.Encloses(p.Area)).Select(p => $"{p.Name} ekrandan taşıyor {p.Area}").ToList();
        for (int i = 0; i < parts.Count; i++)
        for (int j = i + 1; j < parts.Count; j++)
            if (parts[i].Area.Grow(-0.5f).Intersects(parts[j].Area.Grow(-0.5f))) bad.Add($"{parts[i].Name} {parts[i].Area} ile {parts[j].Name} {parts[j].Area}");
        Check(bad.Count == 0, $"{name}: {parts.Count} parça ayrı duruyor{(bad.Count > 0 ? ": " + string.Join("; ", bad.Distinct().Take(4)) : "")}");
    }

    private async Task Arrangement()
    {
        string folder = _args.GetValueOrDefault("klasor", "");
        bool fps = GameSettings.ShowFps;
        GameSettings.ShowFps = true;
        GameSettings.Weapon = WeaponKind.Carbine;
        Match match = null!;
        Hud hud = null!;
        Soldier me = null!;
        SoldierCommand still = new() { Yaw = Mathf.Pi };
        async Task Open(GameMode mode, int size)
        {
            match = _main.StartMatch(new MatchSettings { Mode = mode, TeamSize = size }, captureMouse: false);
            (hud, me) = (FindHud(), match.LocalSoldier!);
            Silence(match);
            match.Player!.Scripted = still;
            await Seconds(0.5f);
            hud.ShowCode("482915"); // İlk karede göstergeler kutuyu gizler.
            Check(hud.Parts().Any(p => p.Name == "oda kodu"), "oda kodu görünüyor");
        }
        int smallest = 99;
        async Task Look(string name)
        {
            await Frames(2);
            Apart(hud, name);
            smallest = Mathf.Min(smallest, hud.FindChildren("*", "Label", true, false).Cast<Label>().Where(l => l.IsVisibleInTree() && l.Text.Length > 0).Min(l => l.GetThemeFontSize("font_size")));
            Inside(hud, name);
            await Shoot(folder, name);
        }
        async Task Press(string action)
        {
            await Frames(1);
            Input.ActionPress(action);
            await Frames(1);
            Input.ActionRelease(action);
            await Seconds(0.25f);
        }
        // Akışı en uzun satırlarla doldurur: iki geniş adlı bot, yardım eden bot, kafadan vuruş.
        async Task Fill()
        {
            Soldier[] foes = [.. match.Soldiers.Where(s => s != me && (match.Settings.Solo || s.Team != me.Team))], mates = [.. match.Soldiers.Where(s => s != me && !foes.Contains(s))];
            foreach (Soldier s in match.Soldiers.Where(s => s != me)) s.DisplayName = $"MÖĞÜŞMÜŞ{s.Id:00}WMWM";
            for (int i = 0; i < 5; i++)
            {
                Soldier foe = foes[i % foes.Length], killer = i == 0 ? me : mates.Length > 1 ? mates[0] : foes[(i + 1) % foes.Length];
                await Until(() => foe.Alive && !foe.Protected && killer.Alive, 9f);
                if (mates.Length > 1) match.ApplyDamage(mates[1], foe, 45f, false);
                match.ApplyDamage(killer, foe, 999f, true);
            }
            await Seconds(0.2f);
        }

        foreach ((GameMode mode, string name) in new[] { (GameMode.TeamBattle, "y1-takim"), (GameMode.Conquest, "y2-kapmaca"), (GameMode.Deathmatch, "y3-deathmatch") })
        {
            await Open(mode, 8);
            await Look(name + "-once");
            await Until(() => !match.Frozen, 6f);
            match.Teleport(me, Field, still.Yaw);
            await Seconds(3.5f); // Doğuş koruması
            Soldier shooter = match.Soldiers.Last();
            foreach (Soldier s in match.Soldiers.Where(s => s != me && s != shooter && s.Id % 3 == 1)) match.ApplyDamage(shooter, s, 20f + s.Id * 8f, false);
            await Seconds(0.2f);
            await Look(name);
            await Fill();
            if (match.Zones.Count > 0) match.Teleport(me, match.Zones[0].Spots[0] + Vector3.Up * 0.05f, still.Yaw);
            await Seconds(0.3f);
            await Look(name + "-dolu");
            if (match.Zones.Count > 0)
            {
                match.ShowZone(1, (int)Team.Red, (int)Team.Red, []);
                await Seconds(0.5f);
                await Look(name + "-haber");
            }
            await Press("harita");
            await Look(name + "-harita");
            Check(Part<BigMap>(hud).Visible, "büyük harita açık");
            Input.ActionPress("tablo");
            await Seconds(0.3f);
            await Look(name + "-tablo");
            Input.ActionRelease("tablo");
            await Exposed(me); // Bölgeye ışınlanmak da korumayı yeniler.
            Soldier killer = match.Soldiers.Last(s => s != me && s.Alive);
            match.ApplyDamage(killer, me, 999f, true);
            await Seconds(0.8f);
            Check(hud.Picking && !Part<BigMap>(hud).Visible, "ölünce silah seçme ekranı gelir, harita ona yer verir");
            await Look(name + "-olu");
            await Press("harita");
            Check(!hud.Picking && Part<BigMap>(hud).Visible, "ölüyken M haritayı öne alır");
            await Look(name + "-olu-harita");
            await Press("harita");
            Check(!hud.Picking && !Part<BigMap>(hud).Visible, "M haritayı kapatır");
            await Look(name + "-olu-bos");
        }

        // Kişi sayısı değişince skor ortada kalır; bölge işaretleri nereye bakılırsa bakılsın kimseye değmez.
        foreach (int size in new[] { 1, 2, 5, 8 })
        {
            await Open(size % 2 == 0 ? GameMode.TeamBattle : GameMode.Conquest, size);
            TeamStrip[] strips = [.. hud.FindChildren("*", "Control", true, false).OfType<TeamStrip>()];
            float middle = hud.GetViewportRect().GetCenter().X;
            Check(strips.Length == 2 && strips.All(s => s.Seen().Length == size) && Mathf.Abs(strips[0].GetGlobalRect().Position.X + strips[1].GetGlobalRect().End.X - middle * 2f) < 1f, $"{size} kişi: iki yanda {size} simge, skor tam ortada");
            await Look($"y4-kisi-{size}");
        }
        await Until(() => !match.Frozen, 6f);
        Soldier mate = match.Soldiers.First(s => s != me && s.Team == me.Team), rival = match.Soldiers.First(s => s.Team != me.Team);
        TeamStrip[] teams = [.. hud.FindChildren("*", "Control", true, false).OfType<TeamStrip>()];
        await Seconds(3f);
        Unmarked(match);
        foreach (Soldier s in match.Soldiers) s.EndProtection();
        match.ApplyDamage(rival, mate, 60f, false);
        match.ApplyDamage(mate, rival, 60f, false);
        await Seconds(0.2f);
        Check(teams[0].Seen()[0].Who == me && teams[0].Seen().Single(s => s.Who == mate).Health == 40, "sen skora en yakındasın; takım arkadaşının canı görünür");
        Check(teams[1].Seen().Length == 8 && teams[1].Seen().All(s => s.Health == 0), "rakibin canı simgeye hiç gitmez");

        await Open(GameMode.Conquest, 8);
        await Until(() => !match.Frozen, 6f);
        match.Teleport(me, Field, still.Yaw);
        int touching = 0, seen = 0;
        for (int i = 0; i < 48; i++)
        {
            match.Player!.Scripted = still with { Yaw = i * Mathf.Tau / 24f, Pitch = i < 24 ? 0.7f : -0.7f };
            await Ticks(3);
            await Frames(2);
            var parts = hud.Parts();
            foreach ((_, Rect2 mark) in parts.Where(p => p.Name == "bölge işareti"))
            {
                seen++;
                if (parts.Any(p => p.Name is not ("bölge işareti" or "KeyHint") && p.Area.Intersects(mark))) touching++;
            }
        }
        Check(touching == 0 && seen > 48, $"bölge işaretleri hiçbir parçaya binmez ({seen} yerden {touching})");

        // Her silah ve bomba elde: önünde duran pano ile liste okunur mu, resimden bakılır.
        await Until(() => !me.Protected, 5f);
        foreach (WeaponSpec gun in Arsenal.All)
        {
            HeldSlot slot = gun.Main ? HeldSlot.Main : gun.Melee ? HeldSlot.Knife : HeldSlot.Pistol;
            if (gun.Main) me.Main.Equip(gun.Kind);
            match.Player!.Scripted = still with { Slot = slot };
            await Seconds(4.5f); // Liste sönük hâline insin.
            Check(me.Held == slot, $"{gun.Title} elde");
            await Look($"y8-{gun.Kind}");
        }
        match.Player!.Scripted = still with { Slot = HeldSlot.Bomb };
        await Seconds(4.5f);
        await Look("y8-Bomba");

        // Can ve mermi panosu: bıçakta ve bombada sağı boş, doldururken yazısı üstünde
        match.Player!.Scripted = still with { Slot = HeldSlot.Knife };
        await Seconds(0.5f);
        Check(!Part<Vitals>(hud).GetChildren().OfType<Label>().Any(l => l.Text.Contains('/')), "bıçakta mermi yazmaz");
        await Look("y5-bicak");
        match.Player.Scripted = still with { Slot = HeldSlot.Main };
        await Until(() => !me.Protected && me.Held == HeldSlot.Main, 4f);
        me.Weapon.Load(3, 60);
        match.ApplyDamage(match.Soldiers.Last(), me, 78f, false);
        await Seconds(0.3f);
        await Look("y6-can-ve-mermi-az");
        match.Player.Scripted = still with { Reload = true };
        await Until(() => me.Weapon.Reloading, 3f);
        await Seconds(0.5f);
        Check(Shows(hud, Words.Of("ŞARJÖR DEĞİŞİYOR")), "doldururken yazısı panonun üstünde");
        await Look("y7-dolduruyor");
        Check(smallest * 0.8f >= 14f, $"1280x720'de en küçük yazı {smallest * 0.8f:0.0} piksel");
        GameSettings.ShowFps = fps;
        _main.ShowMenu();
    }

    private async Task HudStates()
    {
        string folder = _args.GetValueOrDefault("klasor", "");
        const float south = 180f;
        GameSettings.Weapon = WeaponKind.Carbine;
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.Conquest, TeamSize = 4 }, captureMouse: false);
        Soldier me = match.LocalSoldier!, mate = match.Soldiers[1], foe = match.Soldiers[4], foe2 = match.Soldiers[5];
        PlayerController player = match.Player!;
        Silence(match);
        Control hud = _main.GetChildren().OfType<CanvasLayer>().SelectMany(l => l.GetChildren()).OfType<Hud>().Single();
        Zone a = match.Zones[0], b = match.Zones[1], c = match.Zones[^1], lost = c == b ? a : b; // İki bölgede c ile b aynıdır, kaybedilen A olur.
        // Haritanın bu noktaya en yakın yürünen yeri; küçük haritada dışarıda ya da duvarın içinde kalmasın.
        Vector3 Ground(float x, float z) => NavigationServer3D.MapGetClosestPoint(match.Map.NavigationMap, new Vector3(x, 0f, z)) + Vector3.Up * 0.05f;
        Vector3 field = Field;

        async Task Stand(Vector3 position, float yaw, SoldierCommand cmd = default, float wait = 0.5f)
        {
            match.Teleport(me, position, Mathf.DegToRad(yaw));
            player.Scripted = cmd with { Yaw = Mathf.DegToRad(yaw) };
            await Seconds(wait);
        }
        static void Set(Zone zone, Team? owner, float progress) => (zone.Owner, zone.Progress) = (owner, progress);
        async Task Look(string name, params string[] words)
        {
            Label[] labels = [.. hud.FindChildren("*", "Label", true, false).Cast<Label>().Where(l => l.IsVisibleInTree() && l.Text.Length > 0)];
            foreach (string word in words) Check(labels.Any(l => l.Text.Contains(word)), $"{name}: \"{word}\" ekranda");
            Inside(hud, name);
            await Shoot(folder, name);
        }

        await Seconds(1.2f);
        await Look("g01-mac-oncesi", Words.Of(match.Settings.KillsScore ? "Bölge tut, rakibi vur, {0} puana ulaş" : "Bölgeleri ele geçir, {0} puana ulaş", 200), Names.Carbine, Words.Of("HEDEF {0} PUAN", 200));
        await Until(() => !match.Frozen, 5f);
        SpeedUp(30);
        Set(a, Team.Blue, 1f);
        Set(b, Team.Red, -1f);
        await Ticks(60 * 74);
        Set(a, null, 0f);
        await Ticks(60 * 40);
        SpeedUp(1);
        Set(b, null, 0f);

        await Stand(match.Map.SpawnsOf(Team.Blue)[0], south, wait: 1f);
        GunPicker picker = hud.GetChildren().OfType<GunPicker>().Single(); // B tuşunun açtığı ekran
        picker.Toggle(true);
        await Seconds(0.2f);
        await Look("g02-dogus-bolgesi", Words.Of("SİLAH SEÇ"), Words.Of("HEMEN ELİNDE"), Words.Of(Arsenal.Of(WeaponKind.Carbine).Hint));
        picker.Toggle(false);
        await Stand(a.Center + new Vector3(1.9f, 0.05f, 29.85f), 0f, wait: 0.8f);
        await Look("g03-tarafsiz", "30 m");

        await Stand(a.Center + new Vector3(-2.6f, 0.05f, 2.4f), -140f);
        Set(a, null, 0.38f);
        await Seconds(0.25f);
        await Look("g04-aliniyor", Words.Of("{0} BÖLGESİ ALINIYOR", "A"));
        match.Teleport(foe, a.Center + new Vector3(2.4f, 0.05f, 2.4f), 0f);
        await Seconds(0.45f);
        await Look("g05-cekisme", Words.Of("ÇEKİŞME"));
        match.Teleport(foe, match.Map.SpawnsOf(Team.Red)[0], 0f);
        Set(a, null, 0.97f);
        await Until(() => a.Owner == Team.Blue, 3f);
        await Seconds(1f);
        await Look("g06-alindi", Words.Of("{0} BÖLGESİ ALINDI", "A"), Words.Of("{0} BÖLGESİ KORUNUYOR", "A"));

        // Dolu ekran: öldürmeler, düşen can, arka arkaya iki bölge haberi
        Set(c, Team.Red, -1f);
        Set(lost, Team.Blue, 0.6f);
        foe.Weapon.Equip(WeaponKind.Sniper);
        foe2.Weapon.Equip(WeaponKind.Smg);
        await Stand(field, south, wait: 2.6f);
        match.ApplyDamage(me, foe, 999f, true);
        match.ApplyDamage(foe, mate, 999f, true);
        match.ApplyDamage(foe2, match.Soldiers[2], 999f, false);
        match.ApplyDamage(foe2, me, 76f, false);
        match.ShowZone(lost.Index, -1, (int)Team.Red, []);
        match.ShowZone(c.Index, (int)Team.Red, (int)Team.Red, [4, 5]);
        await Seconds(0.4f);
        await Look("g07-haber", Words.Of("{0} BÖLGESİ KAYBEDİLDİ", lost.Letter));
        await Seconds(1.9f);
        await Look("g08-haber-sirada", Words.Of("RAKİP {0} BÖLGESİNİ ALDI", c.Letter));
        match.ChooseWeapon(WeaponKind.Smg);
        await Seconds(0.3f);
        await Look("g09-sahada-secim", Words.Of("SONRAKİ DOĞUŞTA: {0}", Names.Smg), Names.Carbine);

        Set(b, Team.Red, -0.7f);
        await Stand(Ground(b.Center.X + 4f, b.Center.Z - 4f) is var near && b.Contains(near) ? near : b.Spots[0] + Vector3.Up * 0.05f, 60f);
        await Look("g10-rakip-bolgesi", Words.Of("RAKİP BÖLGESİ"), Names.Smg);
        await Stand(Ground(2.2f, -33.5f), south, new SoldierCommand { Fire = true }, 0.8f);
        await Look("g11-ic-mekan-kenarda");

        await Stand(field, south, new SoldierCommand { Aim = true, Pitch = 0.18f }, 0.8f);
        await Look("g12-nisan");
        match.ChooseWeapon(WeaponKind.Sniper);
        await Stand(field, south, wait: 1f);
        await Look("g13-keskin-nisanci", Names.Sniper);
        await Stand(field, south, new SoldierCommand { Aim = true, Pitch = 0.18f }, 0.9f);
        await Look("g14-durbun");

        await Seconds(0.8f); // doğuş koruması bitsin
        match.ApplyDamage(foe2, me, 999f, true);
        await Seconds(1.2f);
        await Look("g15-olu", Words.Of("VURULDUN"), Words.Of("Nişancı, uzakta tek atış"));
        Input.ActionPress("tablo");
        await Seconds(0.3f);
        await Look("g16-tablo", Words.Of("SKOR TABLOSU"), Words.Of("BÖLGE"), $"{Words.Of("BÖLGE KAPMACA")}  –  {Words.Of("HEDEF {0} PUAN", 200)}");
        Input.ActionRelease("tablo");

        // Maç sonu
        await Until(() => me.Alive, 6f);
        foreach (Zone zone in match.Zones) Set(zone, Team.Blue, 1f);
        SpeedUp(30);
        await Until(() => match.Over, 200f);
        SpeedUp(1);
        await Seconds(0.4f);
        Check(match.Over && _main.Menu.Texts.Split(" | ").Contains(Words.Of("BÖLGE")) && _main.Menu.Texts.Contains(Words.Of("MAÇIN EN İYİSİ")), "maç sonu tablosunda bölge sütunu var");
        Inside(_main.Menu, "g17-mac-sonu");
        await Shoot(folder, "g17-mac-sonu");

        // Takım savaşında eski görünüm
        GameSettings.Weapon = WeaponKind.Carbine;
        match = _main.StartMatch(new MatchSettings { TeamSize = 4 }, captureMouse: false);
        hud = _main.GetChildren().OfType<CanvasLayer>().SelectMany(l => l.GetChildren()).OfType<Hud>().Single();
        (me, player) = (match.LocalSoldier!, match.Player!);
        Silence(match);
        await Until(() => !match.Frozen, 5f);
        await Stand(field, south, wait: 1f);
        await Look("g18-takim-savasi", $"{Words.Of("TAKIM SAVAŞI")}  –  {Words.Of("HEDEF {0}", 30)}");
        Check(!hud.FindChildren("*", "Label", true, false).Cast<Label>().Any(l => l.IsVisibleInTree() && l.Text.Contains(Words.Of("BÖLGE"))), "takım savaşında bölge göstergesi yok");
    }

    /// <summary>Deathmatch'in menüsü, göstergeleri ve sonuç ekranları; sonunda aynı yer dört görüş açısıyla.</summary>
    private async Task AloneLook()
    {
        string folder = _args.GetValueOrDefault("klasor", "");
        GameSettings.Mode = GameMode.Deathmatch;
        GameSettings.TeamSize = 4;
        _main.Menu.ShowMain();
        _main.Menu.ShowSolo();
        await Seconds(0.25f);
        Check(_main.Menu.Texts.Contains(Words.Of("KİŞİ SAYISI")) && _main.Menu.ButtonNamed(Words.Of("{0} KİŞİ", 8)) is not null && _main.Menu.ButtonNamed(Words.Of("ORTA")) is not null, "menüde kişi sayısı ve bot seviyesi var");
        Button hard = _main.Menu.ButtonNamed(Words.Of("ZOR"))!;
        hard.ButtonPressed = true;
        hard.EmitSignal(BaseButton.SignalName.Pressed);
        Check(GameSettings.Difficulty == Difficulty.Hard, "bot seviyesi seçilir");
        await Seconds(0.2f);
        Inside(_main.Menu, "d1-menu");
        await Shoot(folder, "d1-menu");

        async Task<(Match, Soldier, Hud)> Open(int size)
        {
            Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.Deathmatch, TeamSize = size }, captureMouse: false);
            Silence(match);
            await Seconds(0.8f);
            return (match, match.LocalSoldier!, _main.GetChildren().OfType<CanvasLayer>().SelectMany(l => l.GetChildren()).OfType<Hud>().Single(h => !h.IsQueuedForDeletion()));
        }
        void Give(Match match, params int[] kills)
        {
            for (int i = 0; i < match.Soldiers.Count; i++) (match.Soldiers[i].Kills, match.Soldiers[i].Deaths) = (kills[i % kills.Length], i * 5 % 9);
        }

        (Match match, Soldier me, Hud hud) = await Open(4);
        async Task Look(string name, params string[] words)
        {
            foreach (string word in words) Check(hud.FindChildren("*", "Label", true, false).Cast<Label>().Any(l => l.IsVisibleInTree() && l.Text.Contains(word)), $"{name}: \"{word}\" ekranda");
            Inside(hud, name);
            await Shoot(folder, name);
        }
        await Look("d2-mac-oncesi", Words.Of("Herkes rakibin! Hedef {0} öldürme", 25), $"{Words.Of("DEATHMATCH")}  –  {Words.Of("HEDEF {0} ÖLDÜRME", 25)}");
        await Until(() => !match.Frozen, 5f);
        Give(match, 9, 14, 3, 11, 12, 6, 2, 8);
        match.Teleport(me, Field, Mathf.Pi);
        match.Player!.Scripted = new SoldierCommand { Yaw = Mathf.Pi };
        match.Teleport(match.Soldiers[1], Field + new Vector3(0.8f, 0f, 8f), 0f);
        await Seconds(3f);
        match.ApplyDamage(match.Soldiers[4], match.Soldiers[2], 999f, false);
        match.ApplyDamage(me, match.Soldiers[5], 999f, true);
        await Seconds(0.4f);
        await Look("d3-oyun", Words.Of("SEN"), match.Rival!.DisplayName, "4.");
        Input.ActionPress("tablo");
        await Seconds(0.4f);
        await Look("d4-tablo", "1 – 8", Words.Of("ÖLDÜRME"));
        Input.ActionRelease("tablo");
        me.Kills = match.Settings.ScoreLimit;
        await Seconds(0.6f);
        Check(_main.Menu.Texts.Contains(Words.Of("ZAFER")) && _main.Menu.Texts.Contains(Words.Of("KAZANAN: {0}", me.DisplayName)), "kazanınca ZAFER yazar");
        Inside(_main.Menu, "d5-kazandin");
        await Shoot(folder, "d5-kazandin");

        (match, me, hud) = await Open(8);
        await Until(() => !match.Frozen, 5f);
        Give(match, 17, 14, 3, 21, 12, 6, 2, 8, 19, 25);
        Input.ActionPress("tablo");
        await Seconds(0.4f);
        await Look("d6-tablo-16", "1 – 8", "9 – 16");
        Input.ActionRelease("tablo");
        match.Soldiers[9].Kills = match.Settings.ScoreLimit;
        await Seconds(0.6f);
        Check(_main.Menu.Texts.Contains(Words.Of("{0}. OLDUN", match.RankOf(me))), "kaybedince kaçıncı olduğun yazar");
        Inside(_main.Menu, "d7-kaybettin");
        await Shoot(folder, "d7-kaybettin");

        // Görüş açısı ayarının iki ucu ve ortası
        (match, me, hud) = await Open(4);
        await Until(() => !match.Frozen, 5f);
        float saved = GameSettings.Fov;
        foreach (int angle in new[] { 80, 92, 100, 120 })
        {
            GameSettings.Fov = angle;
            match.Teleport(me, Field, Mathf.Pi);
            match.Teleport(match.Soldiers[1], Field + new Vector3(0.8f, 0f, 8.8f), 0f);
            match.Player!.Scripted = new SoldierCommand { Yaw = Mathf.Pi };
            await Seconds(0.7f);
            Check(Mathf.Abs(match.Player.Camera.Fov - GameSettings.CameraFov) < 0.3f, $"görüş açısı {angle}° kameraya işler (dikey {match.Player.Camera.Fov:0.0}°)");
            await Shoot(folder, $"d8-aci-{angle}");
        }
        GameSettings.Fov = saved;
    }

    /// <summary>Görünen yazıların ekranda ve kendi kutusunda kaldığını, öz Türkçe kipte de hepsinin sözlükten geldiğini denetler.</summary>
    private void Inside(Control root, string name)
    {
        Rect2 screen = root.GetViewportRect().Grow(0.5f);
        foreach (Label label in root.FindChildren("*", "Label", true, false).Cast<Label>())
        {
            if (!label.IsVisibleInTree() || label.IsQueuedForDeletion() || label.Text.Length == 0) continue;
            float width = TextWidth(label);
            if (!screen.Encloses(label.GetGlobalRect())) Check(false, $"{name}: \"{label.Text}\" ekrandan taşıyor {label.GetGlobalRect()}");
            else if (width > label.Size.X + 1f && !Shortened(label)) Check(false, $"{name}: \"{label.Text}\" kutusuna sığmıyor ({width:0} > {label.Size.X:0})");
            else if (label.GetParent() is Control box and not Container && box.Size.X > 0f)
            {
                // Elle yerleştirilen yazı: etiket uzun yazıda kendi büyür, o yüzden dış kutuya ve yanındakine bakılır.
                Rect2 ink = Ink(label);
                if (ink.Position.X < box.GlobalPosition.X - 1f || ink.End.X > box.GlobalPosition.X + box.Size.X + 1f) Check(false, $"{name}: \"{label.Text}\" dış kutusundan taşıyor");
                foreach (Label other in box.GetChildren().OfType<Label>())
                    if (other.GetIndex() > label.GetIndex() && other.IsVisibleInTree() && other.Text.Length > 0 && ink.Intersects(Ink(other))) Check(false, $"{name}: \"{label.Text}\" ile \"{other.Text}\" üst üste");
            }
        }
        foreach (Button button in root.FindChildren("*", "Button", true, false).Cast<Button>())
            if (button.IsVisibleInTree() && !button.IsQueuedForDeletion() && !screen.Encloses(button.GetGlobalRect())) Check(false, $"{name}: \"{button.Text}\" düğmesi ekrandan taşıyor {button.GetGlobalRect()}");
        if (GameSettings.Language == Language.Gokturk) Translated(root, name);
    }

    private static float TextWidth(Label label) => label.ClipText || label.AutowrapMode != TextServer.AutowrapMode.Off
        ? label.GetThemeFont("font").GetMultilineStringSize(label.Text, HorizontalAlignment.Left, label.AutowrapMode == TextServer.AutowrapMode.Off ? -1f : label.Size.X, label.GetThemeFontSize("font_size")).X
        : label.GetMinimumSize().X;

    /// <summary>Yazının kapladığı yer: harflerin eni, satırın orta yüksekliği.</summary>
    private static Rect2 Ink(Label label)
    {
        Rect2 all = label.GetGlobalRect();
        float width = Mathf.Min(TextWidth(label), all.Size.X), free = all.Size.X - width;
        float left = label.HorizontalAlignment switch { HorizontalAlignment.Left => 0f, HorizontalAlignment.Right => free, _ => free * 0.5f };
        return new Rect2(all.Position + new Vector2(left, all.Size.Y * 0.3f), width, all.Size.Y * 0.4f);
    }
}
