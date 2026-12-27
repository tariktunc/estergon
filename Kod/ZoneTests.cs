using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// İki bölgeli (A ve B) kapmacanın denetimi. Üç bölgeli kural da, haritanın araya bölge eklenmiş eşiyle denenir.
///   -- --test=ikibolge [--harita=0] [--bolum=kural|ekran|ag|mac]   bölüm verilmezse hepsi
///      kural   öldürme puanı, birer bölgeyle başa baş giden maçın kazananı, puan sınırı
///      ekran   skor satırı, işaretler, büyük harita, sonuç, menü ve oda; iki dilde
///      ag      durum paketi iki ve üç bölgeyi aynı düzende taşır
///      mac     8'e 8 bot maçı: süre, kazanan, bölgelere ve yollara dağılma (--takim=8, --tohum=7)
/// </summary>
public partial class Tests
{
    /// <summary>Haritanın üç bölgeli eşi: iki bölgenin tam ortasına biri daha eklenir. Yalnız kural ve yazılar denenir, bot oynatılmaz.</summary>
    private static MapPlan ThreeZones(MapPlan plan) =>
        plan with { Zones = [plan.Zones[0], new("ARA", (plan.Zones[0].Center + plan.Zones[^1].Center) * 0.5f, plan.Zones[0].Radius), plan.Zones[^1]] };

    private async Task ZonePair()
    {
        MapPlan[] all = Maps.All;
        int chosen = Maps.Default, three = all.Length;
        Maps.All = [.. all, ThreeZones(Maps.Of(chosen))];
        GameSettings.Map = chosen;
        string part = _args.GetValueOrDefault("bolum", "");
        if (part is "" or "kural") await PairRules(three);
        if (part is "" or "ekran") await InBoth(() => PairLook(three));
        if (part is "" or "ag") PairPackets();
        if (part is "" or "mac") await PairMatch();
        SpeedUp(1);
        (Maps.All, Maps.Default, GameSettings.Map) = (all, chosen, chosen);
    }

    private static void Hold(Zone zone, Team? owner) => (zone.Owner, zone.Progress) = (owner, owner is { } team ? Zone.Sign(team) : 0f);

    private async Task PairRules(int three)
    {
        SpeedUp(10);
        async Task<Match> Open(int map, GameMode mode)
        {
            Match opened = _main.StartMatch(new MatchSettings { Map = map, Mode = mode, TeamSize = 2 }, captureMouse: false);
            Silence(opened);
            await Until(() => !opened.Frozen, 8f);
            return opened;
        }
        async Task<bool> Kill(Match match, Soldier by, Soldier who)
        {
            await Until(() => who is { Alive: true, Protected: false }, 12f);
            int deaths = who.Deaths;
            match.ApplyDamage(by, who, 999f, false);
            return who.Deaths == deaths + 1;
        }

        Match match = await Open(Maps.Default, GameMode.Conquest);
        Soldier me = match.LocalSoldier!, foe = match.Soldiers[2];
        Check(match.Zones.Count == 2 && string.Concat(match.Zones.Select(z => z.Letter)) == "AB" && match.Settings.KillsScore, "iki bölge var: A ve B");
        Hold(match.Zones[0], Team.Blue);
        Hold(match.Zones[1], Team.Red);
        (int blue, int red) = (match.ScoreOf(Team.Blue), match.ScoreOf(Team.Red));
        await Ticks(60 * 20);
        (blue, red) = (match.ScoreOf(Team.Blue) - blue, match.ScoreOf(Team.Red) - red);
        Check(blue == red && blue is 9 or 10 or 11, $"birer bölgede puanlar başa baş gider (20 saniyede {blue}-{red})");
        (blue, red) = (match.ScoreOf(Team.Blue), match.ScoreOf(Team.Red));
        bool died = await Kill(match, me, foe);
        Check(died && match.ScoreOf(Team.Blue) - blue == match.ScoreOf(Team.Red) - red + 1, "öldürme takıma bir puan getirir");
        (blue, red) = (match.ScoreOf(Team.Blue), match.ScoreOf(Team.Red));
        died = await Kill(match, me, me);
        Check(died && match.ScoreOf(Team.Blue) - blue == match.ScoreOf(Team.Red) - red, "kendini öldüren puan almaz, rakibe de vermez");

        // Bölgeler sonuna dek birer birer kalsa da çatışmayı kazanan maçı alır.
        SpeedUp(30);
        while (!match.Over && match.TimeLeft > 5f)
        {
            await Kill(match, me, foe);
            await Ticks(30);
        }
        Check(match.Over && match.Winner == Team.Blue && match.TimeLeft > 5f && match.ScoreOf(Team.Blue) is >= 200 and < 256,
            $"birer bölgeyle de maç süreden önce bir kazananla biter ({match.ScoreOf(Team.Blue)}-{match.ScoreOf(Team.Red)}, {match.Settings.TimeLimit - match.TimeLeft:0} sn)");

        SpeedUp(10);
        match = await Open(three, GameMode.Conquest);
        Check(match.Zones.Count == 3 && !match.Settings.KillsScore && await Kill(match, match.LocalSoldier!, match.Soldiers[2]) && match.ScoreOf(Team.Blue) == 0, "üç bölgeli haritada öldürme puan getirmez");
        match = await Open(Maps.Default, GameMode.TeamBattle);
        Check(match.Zones.Count == 0 && await Kill(match, match.LocalSoldier!, match.Soldiers[2]) && match.ScoreOf(Team.Blue) == 1, "takım savaşında öldürme yine bir puan");
        SpeedUp(1);
    }

    private async Task PairLook(int three)
    {
        string goal = Words.Of("Bölge tut, rakibi vur, {0} puana ulaş", 200), rule = Words.Of("Bölge tutan da rakibi vuran da puan toplar"), old = Words.Of("Bölge tutan takım puan toplar");
        string folder = _args.GetValueOrDefault("klasor", "");
        static IEnumerable<T> All<T>(Node root) => root.FindChildren("*", "Control", true, false).OfType<T>();
        static string Shown(Node root) => string.Join(" | ", All<Label>(root).Where(l => l.IsVisibleInTree() && !l.IsQueuedForDeletion()).Select(l => l.Text));

        // Menü ve oda: kural, seçilen haritaya göre yazar.
        GameSettings.Mode = GameMode.Conquest;
        GameSettings.Map = three;
        Menu menu = _main.Menu;
        _main.ShowMenu();
        menu.ShowSolo();
        await Seconds(0.2f);
        Button[] cards = [.. menu.FindChildren("*", "Button", true, false).Cast<Button>().Where(b => b.IsInGroup(Menu.MapGroup) && !b.IsQueuedForDeletion())];
        bool before = menu.Texts.Contains(old) && !menu.Texts.Contains(rule);
        cards[Maps.Default].EmitSignal(BaseButton.SignalName.Pressed);
        await Seconds(0.1f);
        Check(before && GameSettings.Map == Maps.Default && menu.Texts.Contains(rule), "menüdeki kural haritaya göre değişir");
        Inside(menu, "i1-menu");
        await Shoot(folder, "i1-menu");
        Check(await Net.HostAsync(false, GameSettings.NewMatch()) is null, "oda kuruldu");
        _main.ShowRoom();
        await Seconds(0.2f);
        Check(menu.Texts.Contains(rule), "odada iki bölgeli haritanın kuralı yazar");
        Inside(menu, "i2-oda");
        await Shoot(folder, "i2-oda");
        await Net.LeaveAsync();
        _main.ShowMenu();

        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.Conquest, TeamSize = 4 }, captureMouse: false);
        Silence(match);
        Soldier me = match.LocalSoldier!;
        Hud hud = _main.GetChildren().OfType<CanvasLayer>().SelectMany(l => l.GetChildren()).OfType<Hud>().Single(h => !h.IsQueuedForDeletion());
        await Seconds(1f);
        Check(Shown(hud).Contains(goal), "maç başında iki bölgenin hedefi yazar");
        Inside(hud, "i3-mac-oncesi");
        await Shoot(folder, "i3-mac-oncesi");

        // Skor satırı: iki rozet, iki çubuğun tam ortasında.
        ZoneBadge[] badges = [.. All<ZoneBadge>(hud).Where(b => b.GetParent() is HBoxContainer)];
        var row = (HBoxContainer)badges[0].GetParent();
        float middle = hud.GetViewportRect().GetCenter().X, center = badges.Average(b => b.GetGlobalRect().GetCenter().X);
        Check(badges.Length == 2 && row.GetChildCount() == 4 && badges[0].Zone == match.Zones[0] && badges[1].Zone == match.Zones[1], "skor satırında iki rozet var, boş yer yok");
        Check(Mathf.Abs(center - middle) < 1f && Mathf.Abs(row.GetGlobalRect().GetCenter().X - middle) < 1f, $"rozetler tam ortada ({center - middle:0.0} px)");
        ZoneMarks marks = All<ZoneMarks>(hud).Single();
        Check(marks.GetChildCount() == 2, "sahada iki bölge işareti var");
        Check(_main.Match!.GetNode("Bayraklar").GetChildren().Count(n => n.Name.ToString().StartsWith("Bolge")) == 2, "sahada iki bayrak var");
        await Until(() => !match.Frozen, 5f);

        // Bölgenin içi, haberi ve büyük harita
        Zone b = match.Zones[1];
        match.Teleport(me, b.Spots[0] + Vector3.Up * 0.05f, 0f);
        await Seconds(0.4f);
        Check(Shown(hud).Contains(Words.Of("{0} BÖLGESİ ALINIYOR", "B")), "ikinci bölge B adıyla alınır");
        (b.Owner, b.Progress) = (null, 0.99f);
        await Until(() => b.Owner == Team.Blue, 3f);
        await Seconds(0.4f);
        Check(Shown(hud).Contains(Words.Of("{0} BÖLGESİ ALINDI", "B")) && Shown(hud).Contains(b.Place), "alınan bölgenin haberi ve adı görünür");
        match.ShowZone(2, (int)Team.Red, (int)Team.Red, [4]);
        Check(match.Soldiers[4].Captures == 0, "olmayan üçüncü bölgenin iletisi yok sayılır");
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); // Tuş karenin başında basılsın; sayaçtan sonra basılırsa ekran görmez.
        Input.ActionPress("harita");
        await Seconds(0.3f);
        Input.ActionRelease("harita");
        Check(All<BigMap>(hud).Single().Visible, "büyük harita açılır");
        await Shoot(folder, "i4-buyuk-harita");
        Input.ActionPress("tablo");
        await Seconds(0.3f);
        Inside(hud, "i5-tablo");
        await Shoot(folder, "i5-tablo");
        Input.ActionRelease("tablo");

        foreach (Zone zone in match.Zones) Hold(zone, Team.Blue);
        SpeedUp(30);
        await Until(() => match.Over, 230f);
        SpeedUp(1);
        await Seconds(0.4f);
        Check(match.Over && match.Won == true && menu.Texts.Contains(Words.Of("ZAFER")) && menu.Texts.Split(" | ").Contains(Words.Of("BÖLGE")), "iki bölgeyi tutan kazanır, sonuç ekranı açılır");
        Inside(menu, "i6-sonuc");
        await Shoot(folder, "i6-sonuc");
        _main.ShowMenu();
    }

    /// <summary>Paket bölge sayısını kendisi taşır; iki bölgede iki bayt kısalır, üç bölgede düzeni eskisiyle aynıdır.</summary>
    private void PairPackets()
    {
        Snapshot.Area[] areas = [new(Team.Blue, false, 1f), new(Team.Red, true, -0.4f), new(null, false, 0.25f)];
        int[] sizes = [.. Enumerable.Range(0, 4).Select(count =>
        {
            var sent = new Snapshot { Time = 12.5, TimeLeft = 300f, Blue = 199, Red = 208 };
            sent.Areas.AddRange(areas.Take(count));
            sent.Soldiers.Add(new Snapshot.Entry(3, false, 0, new SoldierState { Life = 7 }));
            byte[] data = sent.Write();
            Snapshot got = Snapshot.Read(data);
            bool same = got.Areas.Count == count && got.Areas.Zip(areas).All(p => p.First.Owner == p.Second.Owner && p.First.Contested == p.Second.Contested && Mathf.Abs(p.First.Progress - p.Second.Progress) < 0.006f);
            Check(same && got.Blue == 199 && got.Red == 208 && got.Soldiers is [{ Id: 3, State.Life: 7 }], $"{count} bölgeli durum paketi bozulmadan gidip gelir ({data.Length} bayt)");
            return data.Length;
        })];
        Check(sizes.Zip(sizes.Skip(1)).All(p => p.Second - p.First == 2), "her bölge pakette iki bayt tutar");
    }

    private async Task PairMatch()
    {
        SpeedUp(int.Parse(_args.GetValueOrDefault("hiz", "30")));
        int size = int.Parse(_args.GetValueOrDefault("takim", "8"));
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.Conquest, TeamSize = size, AllBots = true, BotSeed = ulong.Parse(_args.GetValueOrDefault("tohum", "7")) }, captureMouse: false);
        var taken = new int[2];
        var inside = new int[2];
        int even = 0, swept = 0, samples = 0;
        match.ZoneChanged += c => { if (c.Owner is not null) taken[c.Zone.Index]++; };
        while (!match.Over && match.TimeLeft > -5f)
        {
            await Ticks(6);
            if (match.Frozen) continue;
            samples++;
            foreach (Zone zone in match.Zones) inside[zone.Index] += match.Soldiers.Count(s => s.Alive && zone.Contains(s.GlobalPosition));
            if (match.Zones[0].Owner == match.Zones[1].Owner) swept += match.Zones[0].Owner is null ? 0 : 1;
            else if (match.Zones.All(z => z.Owner is not null)) even++;
        }
        float time = match.Settings.TimeLimit - match.TimeLeft, share = 100f * inside[0] / Math.Max(1, inside.Sum());
        GD.Print($"  {size}'e {size}: {time:0} sn, skor {match.ScoreOf(Team.Blue)}-{match.ScoreOf(Team.Red)}, öldürme {match.Soldiers.Sum(s => s.Kills)}; bölgeler birer birer %{100f * even / samples:0}, ikisi bir takımda %{100f * swept / samples:0}");
        GD.Print($"  alma A {taken[0]}, B {taken[1]}; bölgelerde ortalama A {(float)inside[0] / samples:0.0}, B {(float)inside[1] / samples:0.0} asker");
        Check(match.Over && match.Winner is not null && match.TimeLeft > 0f, "bot maçı süreden önce bir kazananla bitti");
        Check(taken.Min() >= 5, $"iki bölge de el değiştiriyor (A {taken[0]}, B {taken[1]})");
        Check(share is > 30f and < 70f, $"botlar iki bölgeye dengeli bölünüyor (A %{share:0})");
        SpeedUp(1);
        _main.ShowMenu();
        await Ticks(3);
    }
}
