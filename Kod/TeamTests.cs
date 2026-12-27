using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Maç sürerken takım değiştirme ve bot rozetleri.
///   -- --test=takim                            tek bilgisayarda bütün kurallar ve etiketler
///   -- --test=takim --rol=kurucu | --rol=konuk --adres=…     ağda istek, kabul ve ret (Test/ag_testi.py takim)
/// </summary>
public partial class Tests
{
    private async Task Sides()
    {
        if (_args.ContainsKey("rol"))
        {
            GameSettings.PlayerName = Hosting ? "Kurucu" : "Konuk";
            Net.Closed += reason => _closed = reason;
            if (Hosting) await SidesHost();
            else await SidesGuest();
            return;
        }
        SideVerdicts();
        await SideRules();
        await SideLabels();
    }

    private Hud ScreenHud() => _main.GetChildren().OfType<CanvasLayer>().SelectMany(l => l.GetChildren()).OfType<Hud>().Single(h => !h.IsQueuedForDeletion());
    private static bool Shows(Control root, string text) => root.FindChildren("*", "Label", true, false).Cast<Label>().Any(l => l.IsVisibleInTree() && !l.IsQueuedForDeletion() && l.Text == text);
    /// <summary>Rozetli bir bot adı üç noktayla mı kısalmış? Oyunun kendi bot adları kısalmaz (SideLabels denetler).</summary>
    private static bool Shortened(Label label) => label is { ClipText: true, TextOverrunBehavior: TextServer.OverrunBehavior.TrimEllipsis } && label.GetParent().GetChildren().OfType<BotTag>().Any(t => t.Visible);
    /// <summary>Skorun yanında simgesi olan oyuncular.</summary>
    private Soldier[] Strip(Team team) => [.. ScreenHud().FindChildren("*", "Control", true, false).OfType<TeamStrip>().Select(s => s.Seen().Select(p => p.Who).ToArray()).Single(s => s.Length > 0 && s[0].Team == team)];
    /// <summary>Ekranda görünen bot rozetlerinin sayısı.</summary>
    private static int Badges(Control root) => root.FindChildren("*", "Control", true, false).OfType<BotTag>().Count(t => t.IsVisibleInTree() && !t.IsQueuedForDeletion());

    // ---------------------------------------------------------------- Karar

    /// <summary>Kararın kendisi: insan sayıları, dolu takım, boş yer.</summary>
    private void SideVerdicts()
    {
        // P: soran oyuncu, i: başka oyuncu, b: bot, -: boş yer. Çizginin solu soranın takımı.
        static SwitchAnswer Of(string own, string other)
        {
            var slots = new List<Slot>();
            foreach ((string side, Team team) in new[] { (own, Team.Blue), (other, Team.Red) })
            foreach (char c in side)
                slots.Add(new Slot(slots.Count, team, c switch { 'b' => SlotKind.Bot, '-' => SlotKind.Empty, _ => SlotKind.Player }, c == 'P' ? 7 : c == 'i' ? 100 + slots.Count : 0, $"{c}"));
            return TeamSwitch.Judge(slots, 7);
        }
        foreach ((string own, string other, SwitchAnswer wanted, string what) in new[]
        {
            ("Pbbb", "bbbb", SwitchAnswer.Done, "botlara karşı tek başına değiştirilir"),
            ("Pi", "bb", SwitchAnswer.Done, "iki arkadaştan biri karşıya geçebilir"),
            ("Pii-", "ib--", SwitchAnswer.Done, "kalabalık takımdan az olana geçilir"),
            ("Pb", "ib", SwitchAnswer.Unbalanced, "bire birken geçilmez"),
            ("Pib", "iib", SwitchAnswer.Unbalanced, "sayılar eşitken geçilmez"),
            ("Pbb", "iib", SwitchAnswer.Unbalanced, "az olan takımdan çıkılmaz"),
            ("P", "i", SwitchAnswer.Full, "karşıda bot ya da boş yer yoksa geçilmez"),
            ("Pi", "ii", SwitchAnswer.Full, "dolu takıma geçilmez"),
            ("ib", "ib", SwitchAnswer.Closed, "maçta yeri olmayan değiştiremez"),
        })
        {
            SwitchAnswer answer = Of(own, other);
            Check(answer == wanted, $"{what} ({own} | {other}: {answer})");
        }
    }

    // ---------------------------------------------------------------- Kurallar

    private async Task SideRules()
    {
        SpeedUp(8);
        GameSettings.Weapon = WeaponKind.Carbine;
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.Conquest, TeamSize = 4 }, captureMouse: false);
        Soldier me = match.LocalSoldier!;
        PlayerController player = match.Player!;
        Silence(match);
        player.Scripted = default(SoldierCommand);
        Hud hud = ScreenHud();
        var answers = new List<(SwitchAnswer Answer, int Seconds)>();
        match.SwitchAnswered += (a, s) => answers.Add((a, s));
        await Until(() => !match.Frozen, 8f);

        int[] Sizes() => [match.Soldiers.Count(s => s.Team == Team.Blue), match.Soldiers.Count(s => s.Team == Team.Red)];
        void Agree(string when) => Check(match.Soldiers.All(s => match.Slots[s.Id].Team == s.Team) && Sizes().All(n => n == 4), $"{when}: iki takım da dört kişi, yerlerle askerler aynı");

        // Skorlar farklı olsun; en az puanlı bot geçsin.
        for (int i = 0; i < 8; i++) (match.Soldiers[i].Kills, match.Soldiers[i].Deaths, match.Soldiers[i].Captures) = (3 + i, 2, 1);
        Soldier partner = match.Soldiers[6];
        partner.Kills = 1;
        match.Teleport(me, match.Zones[0].Center + Vector3.Up * 0.05f, 0f);
        await Ticks(30);
        Check(match.Zones[0].Progress > 0f, "önce mavi sayılıyor");
        int blue = match.ScoreOf(Team.Blue), deaths = me.Deaths, fed = 0;
        match.Damaged += _ => fed++;
        me.Assists = 5;
        match.Soldiers[7].Wounds.Add(me, 30f);
        SpeedUp(1); // Makine yavaşsa hızlandırılmış saatte iki kare bir saniyeyi geçer; doğuş süresi olağan saatte okunur.
        Input.ActionPress("takim");
        await Frames(2);
        Input.ActionRelease("takim");
        Check(me.Team == Team.Red && partner.Team == Team.Blue && !me.Alive && !partner.Alive, "L tuşu: oyuncu kırmızıya, karşıdaki en düşük puanlı bot maviye geçti, ikisi de düştü");
        Agree("değişince");
        Check((me.Kills, me.Deaths, me.Captures) == (3, deaths, 1) && (partner.Kills, partner.Deaths, partner.Captures) == (1, 2, 1), "ikisinin de skoru kaldı, ölüm yazılmadı");
        Check(me.Assists == 5 && match.Soldiers[7].Wounds.From(me) == 0f, "asist sayısı kaldı, eski takımla verdiği hasar silindi");
        Check(match.Soldiers.Where(s => s != me && s != partner).All(s => s.Deaths == 2) && fed == 0 && match.ScoreOf(Team.Blue) - blue <= 1, "kimseye öldürme yazılmadı");
        Check(answers is [(SwitchAnswer.Done, 0)] && Shows(hud, Words.Of("{0} TAKIMA GEÇTİN", Names.Red)), "yeni takım ekranda yazıyor");
        await Frames(2);
        KeyHint news = hud.GetChildren().OfType<KeyHint>().Single();
        GunPicker picker = hud.GetChildren().OfType<GunPicker>().Single();
        Check(hud.Picking && news.IsVisibleInTree() && picker.Visible && !news.GetGlobalRect().Intersects(picker.GetGlobalRect()) && !news.GetGlobalRect().Intersects(hud.GetChildren().OfType<Notice>().Single().GetGlobalRect()), "takım yazısı ölünce açılan silah seçme ekranıyla üst üste gelmiyor");
        Check(match.RespawnLeft(me) is > 3f and <= Match.RespawnDelay, $"olağan doğuş süresi beklenir ({match.RespawnLeft(me):0.0} sn)");
        SpeedUp(8);
        await Frames(2);
        Check(Strip(me.Team) is { Length: 4 } side && side[0] == me && !side.Contains(partner) && Strip(partner.Team).Contains(partner), "skorun yanındaki simgeler yeni takımları gösteriyor");

        SoldierModel old = me.Model;
        await Until(() => me.Alive && partner.Alive, 6f);
        Check(me.Alive && match.Map.AtBase(Team.Red, me.GlobalPosition) && match.Map.AtBase(Team.Blue, partner.GlobalPosition), "ikisi de yeni üssünde doğdu");
        Check(me.Model != old && me.Model.Side == Team.Red && partner.Model.Side == Team.Blue && match.Soldiers.All(s => s.Model.Side == s.Team), "giysiler yeni takımın");
        Check(match.CanSwapWeapon(me), "yeni üssünde silah değiştirebilir");
        SoldierModel mate = match.Soldiers.First(s => s.Team == Team.Red && s != me).Model, foe = partner.Model;
        await Frames(3);
        Check(mate.FindChildren("*", "Label3D", true, false).Cast<Label3D>().First().Visible && !foe.FindChildren("*", "Label3D", true, false).Cast<Label3D>().First().Visible, "ad etiketleri yeni takım arkadaşlarında");

        // Bölge ve öldürme artık kırmızıya yazılır.
        match.Teleport(me, match.Zones[1].Center + Vector3.Up * 0.05f, 0f);
        await Until(() => match.Zones[1].Owner is not null, 8f);
        Check(match.Zones[1].Owner == Team.Red && me.Captures == 2, "aldığı bölge yeni takımın oldu");
        Check(!match.Hostile(me, match.Soldiers[7]) && match.Hostile(me, match.Soldiers[1]), "eski arkadaş rakip, eski rakip arkadaş");

        // Geçiş maç ortasında takılma yapmamalı: giysiyle doğuş, düz doğuşla karşılaştırılır.
        double Spawn(Soldier s)
        {
            ulong from = Time.GetTicksUsec();
            match.Teleport(s, s.GlobalPosition, 0f);
            return (Time.GetTicksUsec() - from) / 1000.0;
        }
        Soldier bot = match.Soldiers[2];
        double plain = Spawn(bot), dressed = 0.0;
        for (int i = 0; i < 6; i++) // Çift sayıda: sonunda kendi takımında kalır.
        {
            bot.Team = TeamSwitch.Other(bot.Team);
            dressed = Math.Max(dressed, Spawn(bot));
        }
        Check(dressed < 16.0, $"giysi değişimi bir kareyi doldurmuyor (en uzunu {dressed:0.0} ms, giysisiz doğuş {plain:0.0} ms)");
        ulong arms = Time.GetTicksUsec();
        player.View.Wear(Team.Blue);
        player.View.Wear(Team.Red);
        Check(Time.GetTicksUsec() - arms < 16000, $"kolların kumaşı yüklü, iki kez değişmesi {(Time.GetTicksUsec() - arms) / 1000.0:0.0} ms");

        // Bekleme süresi
        answers.Clear();
        Check(match.AskSwitch() == SwitchAnswer.Wait && me.Team == Team.Red && me.Alive, "15 saniye dolmadan yeniden değiştirilemez");
        await Frames(2);
        Check(answers is [(SwitchAnswer.Wait, > 0 and <= 15)] && Shows(hud, Words.Of("{0} SN BEKLE", answers[0].Seconds)), $"kalan süre yazıyor ({answers.FirstOrDefault().Seconds} sn)");
        int waited = 0;
        for (; waited < 60 * 16 && match.MySwitch.Answer == SwitchAnswer.Wait; waited++) await Ticks(1);
        Check(match.MySwitch.Answer == SwitchAnswer.Done, "süre dolunca yeniden açılır");

        // Ölüyken değiştirmek doğuş süresini uzatmaz.
        match.ApplyDamage(match.Soldiers[1], me, 999f, false);
        deaths = me.Deaths;
        await Ticks(120);
        float left = match.RespawnLeft(me);
        Check(match.AskSwitch() == SwitchAnswer.Done && me.Team == Team.Blue && Mathf.Abs(match.RespawnLeft(me) - left) < 0.05f && me.Deaths == deaths, $"ölüyken de değiştirilir, doğuş sayacı sürer ({left:0.0} sn)");
        Agree("geri dönünce");
        await Until(() => me.Alive, 6f);
        Check(match.Map.AtBase(Team.Blue, me.GlobalPosition) && me.Model.Side == Team.Blue, "mavi üsse döndü");

        // Menüdeki düğme: önce sönük ve nedeniyle, süre dolunca basılır.
        _main.Menu.ShowPause(false);
        await Seconds(0.1f);
        Button? button = _main.Menu.FindChildren("*", "Button", true, false).Cast<Button>().FirstOrDefault(b => b.IsVisibleInTree() && b.Text.StartsWith(Words.Of("TAKIM DEĞİŞTİR")));
        Check(button is { Disabled: true } && button.Text.Contains("SN"), $"Esc menüsünde düğme var, beklerken sönük (\"{button?.Text}\")");
        await Until(() => button is { Disabled: false }, 18f);
        Check(button is { Disabled: false } && button.Text == Words.Of("TAKIM DEĞİŞTİR"), "süre dolunca düğme açılır");
        button?.EmitSignal(BaseButton.SignalName.Pressed);
        Check(me.Team == Team.Red && !_main.Menu.Visible, "düğme takımı değiştirir ve menüyü kapatır");
        await Until(() => me.Alive, 6f);

        // Sonuç son takıma göre
        foreach (Zone zone in match.Zones) (zone.Owner, zone.Progress) = (Team.Red, -1f);
        SpeedUp(30);
        await Until(() => match.Over, 200f);
        SpeedUp(1);
        await Seconds(0.3f);
        Check(match.Winner == Team.Red && match.Won == true && _main.Menu.Texts.Contains(Words.Of("ZAFER")) && _main.Music == Sounds.Win, "son takım kazanınca ZAFER yazar ve kazanma müziği çalar");
        Check(match.AskSwitch() == SwitchAnswer.Closed && me.Team == Team.Red, "biten maçta takım değişmez");

        // Maç öncesi: beklemeden yeni üsde doğar.
        match = _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false);
        me = match.LocalSoldier!;
        Silence(match);
        await Ticks(5);
        Check(match.AskSwitch() == SwitchAnswer.Done && me is { Team: Team.Red, Alive: true } && match.Map.AtBase(Team.Red, me.GlobalPosition), "maç başlamadan değiştiren hemen yeni üssünde");
        _main.Menu.ShowPause(false);
        Check(_main.Menu.FindChildren("*", "Button", true, false).Cast<Button>().Any(b => b.IsVisibleInTree() && b.Text.StartsWith(Words.Of("TAKIM DEĞİŞTİR"))), "takım savaşında da düğme var");
        _main.Menu.HideAll();

        // Havadaki bomba atıldığı andaki takımın bombasıdır: eski rakibe işler, eski arkadaşa işlemez, sayı eski takıma yazılır.
        match = _main.StartMatch(new MatchSettings { TeamSize = 2 }, captureMouse: false);
        me = match.LocalSoldier!;
        Soldier friend = match.Soldiers[1], target = match.Soldiers[3];
        Silence(match);
        target.Kills = 5; // Karşıya geçecek bot öbürü olsun.
        await Until(() => !match.Frozen && !target.Protected && !friend.Protected, 8f);
        Vector3 spot = Open;
        match.Teleport(target, spot, 0f);
        match.Teleport(friend, spot + Vector3.Right * 1.5f, 0f);
        await Until(() => !target.Protected && !friend.Protected, 8f);
        match.Grenades.Launch(me, GrenadeKind.Frag, target.GlobalPosition + new Vector3(0.8f, 0.2f, 0f), Vector3.Zero);
        await Ticks(20);
        Check(match.AskSwitch() == SwitchAnswer.Done && me.Team == Team.Red && target.Team == Team.Red, "bomba havadayken takım değişti");
        await Until(() => match.Grenades.Flying == 0, 5f);
        await Ticks(5);
        Check(!target.Alive && friend.Alive && friend.Health >= Soldier.MaxHealth, "eski takımla atılan bomba o anki rakibe işledi, arkadaşa işlemedi");
        Check((match.ScoreOf(Team.Blue), match.ScoreOf(Team.Red)) == (1, 0), $"sayı bombanın atıldığı takıma yazıldı ({match.ScoreOf(Team.Blue)}-{match.ScoreOf(Team.Red)})");

        match = _main.StartMatch(new MatchSettings { Mode = GameMode.Deathmatch, TeamSize = 2 }, captureMouse: false);
        me = match.LocalSoldier!;
        Silence(match);
        await Until(() => !match.Frozen, 5f);
        Check(match.AskSwitch() == SwitchAnswer.Closed && me is { Team: Team.Blue, Alive: true }, "Deathmatch'te takım değişmez");
        _main.Menu.ShowPause(false);
        Check(!_main.Menu.FindChildren("*", "Button", true, false).Cast<Button>().Any(b => b.IsVisibleInTree() && b.Text.StartsWith(Words.Of("TAKIM DEĞİŞTİR"))), "Deathmatch'te düğme yok");
        _main.Menu.HideAll();
    }

    // ---------------------------------------------------------------- Bot rozetleri

    private async Task SideLabels()
    {
        SpeedUp(1);
        GameSettings.PlayerName = "BOT Kerem"; // Adına BOT yazan gerçek oyuncu
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.Conquest, TeamSize = 4 }, captureMouse: false);
        Soldier me = match.LocalSoldier!, foe = match.Soldiers[5];
        Silence(match);
        Hud hud = ScreenHud();
        await Until(() => !match.Frozen, 5f);
        Check(!me.IsBot && match.Soldiers.Where(s => s != me).All(s => s.IsBot), "botlar biliniyor; adına BOT yazan oyuncu bot sayılmıyor");
        await Seconds(0.2f);
        Check(Badges(hud) == 0 && Strip(me.Team).Length == 4, $"takım simgelerinde ad ve rozet yok ({Badges(hud)})");
        Label3D tag = match.Soldiers[1].Model.FindChildren("*", "Label3D", true, false).Cast<Label3D>().First(), extra = tag.GetChild<Label3D>(0);
        Check(tag.Visible && tag.Text == match.Soldiers[1].DisplayName && extra is { Visible: true, Text: BotTag.Word } && extra.Modulate != tag.Modulate && extra.Offset.X < tag.Offset.X, "baş üstünde adın solunda ayrı renkte BOT yazıyor");
        float gap = tag.Offset.X - Ui.Bold.GetStringSize(tag.Text, fontSize: tag.FontSize).X * 0.5f - (extra.Offset.X + Ui.Bold.GetStringSize(extra.Text, fontSize: extra.FontSize).X * 0.5f);
        Near(gap, 10f, 0.6f, "baş üstünde rozetle adın arası (piksel)");

        await Seconds(1.6f); // Doğuş koruması
        int before = Badges(hud);
        match.ApplyDamage(match.Soldiers[1], foe, 999f, false);
        match.ApplyDamage(match.Soldiers[6], me, 999f, true);
        await Seconds(0.3f);
        Check(Badges(hud) == before + 4, $"öldürme akışında iki bot ve bir bot, \"seni vuran\" yazısında bir rozet ({Badges(hud) - before})");
        Check(Shows(hud, Words.Of("{0} seni kafadan vurdu", match.Soldiers[6].DisplayName)), "seni vuranın adı yazıyor");
        Inside(hud, "t1-olu");

        Input.ActionPress("tablo");
        await Seconds(0.4f);
        Board board = hud.FindChildren("*", "PanelContainer", true, false).OfType<Board>().Single();
        Check(board.Visible && Badges(board) == 7, $"skor tablosunda yedi botun rozeti var ({Badges(board)})");
        Check(Shows(board, Words.Of("TAKIM DEĞİŞTİR")) && Shows(board, TeamSwitch.KeyName), "skor tablosunda takım değiştirme tuşu yazıyor");
        Inside(hud, "t2-tablo");
        Input.ActionRelease("tablo");
        Input.ActionPress("harita");
        await Seconds(0.3f);
        Input.ActionRelease("harita");
        Inside(hud, "t3-harita");

        float widest = Names.Bots.Max(n => Ui.Semi.GetStringSize(n, fontSize: KillFeed.Small).X), room = KillFeed.HelperWidth - BotTag.Room(match.Soldiers[1], KillFeed.Small, KillFeed.Space);
        Check(widest + 2f <= room, $"oyunun bütün bot adları en dar satırda da kısalmadan sığar ({widest:0} <= {room:0})");

        // En geniş ad (14 harf) rozetle birlikte satırında kalır; sığmayan kısmı üç noktayla kısalır.
        string wide = new('W', 14);
        match.Soldiers[1].DisplayName = wide;
        match.ApplyDamage(match.Soldiers[1], match.Soldiers[7], 999f, false);
        await Seconds(0.4f);
        Label[] Wide() => [.. hud.FindChildren("*", "Label", true, false).Cast<Label>().Where(l => l.IsVisibleInTree() && l.Text == wide)];
        Trimmed("öldürme akışında", 1);
        Input.ActionPress("tablo"); // Tablo açıkken akış gizlenir.
        await Seconds(0.4f);
        Trimmed("skor tablosunda", 1);
        Input.ActionRelease("tablo");
        void Trimmed(string where, int count)
        {
            Label[] names = Wide();
            Check(names.Length == count && names.All(l => l is { ClipText: true, TextOverrunBehavior: TextServer.OverrunBehavior.TrimEllipsis } && l.GetParent<Control>().GetGlobalRect().Grow(1f).Encloses(l.GetGlobalRect())),
                $"uzun ad {where} kısalıyor, satırından taşmıyor ({names.Length})");
            Check(names.All(l => l.GetParent().GetChildren().OfType<BotTag>().Any(b => b.Visible && b.GetGlobalRect().End.X <= l.GetGlobalRect().Position.X + 0.5f)), $"uzun adın rozeti {where} solunda, üstüne binmiyor");
        }

        await Until(() => me.Alive, 6f);
        foreach (Zone zone in match.Zones) (zone.Owner, zone.Progress) = (Team.Blue, 1f);
        for (int i = 0; i < 8; i++) match.Soldiers[i].Kills = 20 - i;
        me.Kills = 0;
        SpeedUp(30);
        await Until(() => match.Over, 200f);
        SpeedUp(1);
        await Seconds(0.4f);
        Check(Badges(_main.Menu) == 7 + 1 + 5, $"sonuç ekranında tablo, en iyi ve ilk beş rozetli ({Badges(_main.Menu)})");
        Inside(_main.Menu, "t5-sonuc");

        match = _main.StartMatch(new MatchSettings { Mode = GameMode.Deathmatch, TeamSize = 2 }, captureMouse: false);
        Silence(match);
        hud = ScreenHud();
        await Until(() => !match.Frozen, 5f);
        await Seconds(0.5f);
        Check(Badges(hud) == 3, $"Deathmatch sıralamasında üç botun rozeti var ({Badges(hud)})");
        Label[] ranked = [.. hud.FindChildren("*", "Control", true, false).OfType<RankRow>().SelectMany(r => r.FindChildren("*", "Label", true, false).Cast<Label>()).Where(l => match.Soldiers.Any(s => s.IsBot && s.DisplayName == l.Text))];
        float longest = Names.Bots.Max(n => Ui.Semi.GetStringSize(n, fontSize: ranked[0].GetThemeFontSize("font_size")).X);
        Check(ranked.Length == 3 && ranked.All(l => l.Size.X >= longest), $"sıralamada bütün bot adları kısalmadan sığar ({longest:0} <= {ranked.Min(l => l.Size.X):0})");
        Inside(hud, "t6-deathmatch");
        match.Soldiers[2].Kills = match.Settings.ScoreLimit;
        await Seconds(0.6f);
        Check(match.Champion is { IsBot: true } winner && _main.Menu.Texts.Contains(Words.Of("KAZANAN: {0}", winner.DisplayName)) && Badges(_main.Menu) == 1 + 1 + 3 + 3, $"kazanan botun da rozeti var ({Badges(_main.Menu)})");
        Inside(_main.Menu, "t7-kazanan");
        _main.ShowMenu();
    }

    // ---------------------------------------------------------------- Ağda

    private async Task SidesHost()
    {
        Check(await Net.HostAsync(false, new MatchSettings { TeamSize = 2, Mode = GameMode.TeamBattle }) is null, "oda kuruldu");
        _main.ShowRoom();
        GD.Print($"VERI oda {Net.RoomCode}");
        await Until(() => Net.Members.Count == 2, 40f);
        await Hear("ayni-takim");
        Check(Net.Members.All(m => m.Team == Team.Blue), "odada takım seçimi çalışıyor: ikisi de mavide");
        Net.Begin();
        Match match = _main.Match!;
        Silence(match);
        await Hear("hazir");
        Soldier me = match.LocalSoldier!, guest = match.Soldiers.First(s => s.DisplayName == "Konuk");
        await Until(() => !match.Frozen, 6f);
        Check(guest is { Team: Team.Blue, Alive: true, IsBot: false } && match.Soldiers.Count(s => s.IsBot) == 2, "konuk mavide, karşıda iki bot");
        guest.Kills = 4;
        guest.Deaths = 1;
        match.Describe(Net.Members[1].Peer); // Konuk da aynı skoru görsün.
        await Seconds(0.5f);

        Tell("gec");
        await Until(() => guest.Team == Team.Red, 6f);
        Check(guest is { Team: Team.Red, Kills: 4, Deaths: 1 } && match.Soldiers.Count(s => s.Team == Team.Red) == 2, "konuk karşıya geçti, skoru kaldı");
        Check(match.Soldiers.Single(s => s.Team == Team.Blue && s != me).IsBot, "boşalan yeri bot aldı");
        Check(Net.Members[1].Team == Team.Red, "oda listesindeki takımı da değişti");
        Check(match.AskSwitch() == SwitchAnswer.Unbalanced && me.Team == Team.Blue, "oda sahibi konuğun yanına geçemez: takımlar dengesiz olur");
        await Hear("gecti");
        // Denge engel olmasın diye denetim oda sahibini konuğun yanına koyar: geriye yalnız bekleme süresi kalır.
        void Together(Team team)
        {
            Soldier other = match.Soldiers.First(s => s.IsBot && s.Team == team);
            Slot mine = match.Slots[me.Id], bots = match.Slots[other.Id];
            match.ShowSlot(mine with { Team = team });
            match.ShowSlot(bots with { Team = mine.Team });
        }
        Together(Team.Red);
        Tell("sor");
        await Hear("ret-sure");
        Check(guest.Team == Team.Red, "süresi dolmayan istek geri çevrildi");
        Together(Team.Blue);
        ulong moved = Engine.GetPhysicsFrames();
        Tell("yine-sor");
        await Hear("ret-denge", 40f);
        Check(guest.Team == Team.Red, "dengeyi bozan istek geri çevrildi");

        // Konuk çıkınca yerine geçen bot, oda sahibi geçince yeni yerler
        // Oda sahibinin kendi süresi konuk çıkmadan dolsun: konuk çıkınca hemen geri bağlanır.
        await Until(() => Engine.GetPhysicsFrames() - moved > (TeamSwitch.Rest + 0.5f) * 60f, 20f);
        Tell("cik");
        await Until(() => Net.Members.Count == 1, 12f);
        await Seconds(0.3f);
        Check(guest is { IsBot: true, Team: Team.Red } && guest.DisplayName != "Konuk", "konuk çıkınca yerine geçen bot, bot olarak etiketli");
        (SwitchAnswer alone, int rest) = match.MySwitch;
        Check(match.AskSwitch() == SwitchAnswer.Done && me.Team == Team.Red, $"yalnız kalan oda sahibi takım değiştirdi ({alone} {rest}, {Layout(match)}, bitti: {match.Over})");
        await Until(() => Net.Members.Count == 2 && match.Slots.Any(s => s.Name == "Konuk"), 25f);
        guest = match.Soldiers.First(s => s.DisplayName == "Konuk");
        Check(guest is { Team: Team.Blue, IsBot: false }, "dönen konuk az kişili takıma verildi");
        _heard.Remove("hazir");
        await Hear("hazir");
        Check(await Hear("yerler") == Layout(match), "iki ekranda da takımlar aynı");
        while (!match.Over)
        {
            foreach (Soldier s in match.Soldiers.Where(s => s.Team == Team.Blue)) match.ApplyDamage(me, s, 999f, false);
            foreach (Soldier s in match.Soldiers.Where(s => s.Team == Team.Blue && !s.Alive)) match.Teleport(s, match.Map.SpawnsOf(Team.Blue)[s.Id], 0f);
            await Seconds(1.55f);
        }
        Check(match.Winner == Team.Red && _main.Music == Sounds.Win, "kırmızıya geçen oda sahibi kazandı");
        await Hear("bitti");
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.5f);
    }

    /// <summary>Kim hangi takımda, kim bot?</summary>
    private static string Layout(Match match) => string.Join(",", match.Soldiers.Select(s => $"{s.DisplayName}:{(int)s.Team}{(s.IsBot ? "b" : "")}"));

    private async Task SidesGuest()
    {
        string address = _args["adres"];
        Check(await Net.JoinAsync(address) is null, "odaya bağlanıldı");
        _main.ShowRoom();
        await Until(() => Net.Members.Count == 2, 8f);
        Net.SwitchTeam();
        await Until(() => Net.Members[1].Team == Team.Blue, 6f);
        Tell("ayni-takim");
        await Until(() => _main.Match?.LocalSoldier is { Alive: true }, 15f);
        Match match = _main.Match!;
        Soldier me = match.LocalSoldier!, host = match.Soldiers.First(s => s.DisplayName == "Kurucu");
        match.Player!.Scripted = new SoldierCommand { Yaw = me.Cmd.Yaw };
        await Until(() => !match.Frozen, 6f);
        Check(me is { Team: Team.Blue, IsBot: false } && !host.IsBot && match.Soldiers.Count(s => s.IsBot) == 2, "konuk da kimin bot olduğunu biliyor");
        await Seconds(0.3f);
        Check(Strip(me.Team) is { Length: 2 } both && !both.Any(s => s.IsBot), "takım simgelerinde iki oyuncu, bot yok");
        var answers = new List<(SwitchAnswer Answer, int Seconds)>();
        match.SwitchAnswered += (a, s) => answers.Add((a, s));
        Tell("hazir");

        await Hear("gec");
        Check(match.AskSwitch() == SwitchAnswer.Done && me.Team == Team.Blue, "istek gitti, karar oda sahibinde");
        await Until(() => answers.Count > 0, 6f);
        Check(answers is [(SwitchAnswer.Done, 0)] && me is { Team: Team.Red, Alive: false }, "kabul edildi: yeni takımdayım, doğmayı bekliyorum");
        Check((me.Kills, me.Deaths) == (4, 1), $"skorum kaldı ({me.Kills}/{me.Deaths})");
        await Until(() => match.Soldiers.Count(s => s.Team == Team.Blue) == 2, 3f);
        await Seconds(0.2f);
        Check(match.Soldiers.Single(s => s.Team == Team.Blue && s != host).IsBot && Strip(me.Team).Count(s => s.IsBot) == 1, "bot karşıya geçti, takım simgelerinde şimdi bir bot var");
        await Until(() => Net.Members[1].Team == Team.Red, 3f);
        Check(Net.Members[1].Team == Team.Red, "oda listesinde de kırmızıyım");
        await Until(() => me.Alive, 8f);
        Check(match.Map.AtBase(Team.Red, me.GlobalPosition) && me.Model.Side == Team.Red, "kırmızı üste, kırmızı giysiyle doğdum");
        Tell("gecti");

        // Kendi ekranımdaki denetimi atlayıp doğrudan sorsam da oda sahibi izin vermez.
        await Hear("sor");
        answers.Clear();
        Net.AskSide();
        await Until(() => answers.Count > 0, 6f);
        Check(answers is [(SwitchAnswer.Wait, > 0 and <= 15)] && me.Team == Team.Red, $"oda sahibi bekletti ({answers.FirstOrDefault().Seconds} sn)");
        Tell("ret-sure");
        await Hear("yine-sor");
        await Seconds(answers.FirstOrDefault().Seconds + 1f);
        answers.Clear();
        Net.AskSide();
        await Until(() => answers.Count > 0, 6f);
        Check(answers is [(SwitchAnswer.Unbalanced, 0)] && me.Team == Team.Red, "oda sahibi dengeyi bozan isteği geri çevirdi");
        await Seconds(0.1f);
        Check(Shows(ScreenHud(), Words.Of("TAKIMLAR DENGESİZ OLUR")), "nedeni ekranda yazıyor");
        Tell("ret-denge");

        await Hear("cik");
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(2.5f); // Bu arada oda sahibi yalnızken takım değiştirir.
        Check(await Net.JoinAsync(address) is null, "yeniden bağlanıldı");
        await Until(() => _main.Match?.LocalSoldier is { Alive: true }, 14f);
        match = _main.Match!;
        me = match.LocalSoldier!;
        host = match.Soldiers.First(s => s.DisplayName == "Kurucu");
        await Seconds(1f);
        Check(me.Team == Team.Blue && host.Team == Team.Red, "oda sahibinin yeni takımı dönen konukta doğru");
        Tell("yerler", Layout(match));
        Tell("hazir");
        await Until(() => match.Over, 100f);
        Check(match.Over && match.Won == false && _main.Music == Sounds.Loss, "kaybeden takımdaki konukta kaybetme müziği");
        Tell("bitti");
        await Until(() => _closed.Length > 0, 8f);
        _main.ShowMenu();
    }
}
