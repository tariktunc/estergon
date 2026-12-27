using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Asist denemesi (--test=asist): hasar defteri, kimlere yazıldığı, sıralama ve ekrandaki yazılar.
/// Ağdaki aktarımı --test=oda, buradaki AssistHost ve AssistGuest ile dener.
/// </summary>
public partial class Tests
{
    private async Task AssistRules()
    {
        SpeedUp(10);
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 4 }, captureMouse: false);
        Soldier me = match.LocalSoldier!, mate = match.Soldiers[1], third = match.Soldiers[2], foe = match.Soldiers[4], foe2 = match.Soldiers[5];
        Silence(match);
        await Until(() => !match.Frozen, 5f);

        // Rakibi taze canla sahaya koyar, sayıları sıfırlar.
        async Task Fresh()
        {
            foreach (Soldier s in match.Soldiers) s.Kills = s.Assists = s.Deaths = 0;
            match.Teleport(foe, match.Map.SpawnsOf(Team.Red)[0], 0f);
            await Until(() => match.Soldiers.All(s => s.Alive && !s.Protected), 9f);
        }
        void Hit(Soldier by, float amount) => match.ApplyDamage(by, foe, amount, false);
        int Total() => match.Soldiers.Sum(s => s.Assists);

        await Fresh();
        Hit(mate, 39f);
        Hit(me, 500f);
        Check(!foe.Alive && me.Kills == 1 && Total() == 0, "39 hasar asist getirmez");

        await Fresh();
        int score = match.ScoreOf(Team.Blue);
        Hit(mate, 25f);
        Hit(mate, 15f);
        Hit(me, 500f);
        Check(mate.Assists == 1 && Total() == 1 && mate.Kills == 0, "iki vuruşta 40 hasar asist getirir");
        Check(match.ScoreOf(Team.Blue) == score + 1, "asist takım puanı getirmez");
        Check(me.Points == 2 && mate.Points == 1, "kişisel sıralamada asist yarım öldürmedir");

        await Fresh();
        Hit(mate, 41f);
        Hit(third, 42f);
        Hit(me, 500f);
        Check(mate.Assists == 1 && third.Assists == 1 && Total() == 2, "koşulu sağlayan iki kişiye de yazılır");

        await Fresh();
        Hit(me, 60f);
        Hit(me, 500f);
        Check(Total() == 0, "öldürenin kendisine asist yazılmaz");

        await Fresh();
        Hit(mate, 70f);
        Hit(third, 500f);
        Hit(me, 500f);
        Check(third.Kills == 1 && mate.Assists == 1 && Total() == 1, "ölüye verilen hasar sayılmaz");

        // Yalnız öldürenin takımı; kendi hasarı kimseye yazılmaz.
        await Fresh();
        Hit(foe2, 45f);
        Hit(me, 500f);
        Check(me.Kills == 1 && Total() == 0, "öldürenin takımından olmayana asist yok");
        await Fresh();
        Hit(foe, 60f);
        Hit(mate, 20f);
        Hit(me, 500f);
        Check(me.Kills == 1 && Total() == 0, "askerin kendine verdiği hasar sayılmaz");
        await Fresh();
        Hit(mate, 60f);
        Hit(foe, 500f);
        Check(!foe.Alive && match.Soldiers.Sum(s => s.Kills) == 0 && Total() == 0, "kendini öldürende asist yok");

        // Can dolunca pay küçülür.
        await Fresh();
        Hit(mate, 60f);
        Hit(third, 20f);
        await Until(() => foe.Health >= 60f, 12f);
        Near(foe.Wounds.From(mate) + foe.Wounds.From(third), Soldier.MaxHealth - foe.Health, 0.05f, "paylar eksik canla birlikte azalır");
        Near(foe.Wounds.From(mate), foe.Wounds.From(third) * 3f, 0.05f, "paylar orantılı azalır");
        Hit(me, 500f);
        Check(foe.Health <= 0f && me.Kills == 1 && Total() == 0, "can dolunca 40'ın altına inen pay asist getirmez");
        await Fresh();
        Hit(mate, 90f);
        await Until(() => foe.Health >= 30f, 12f);
        Hit(me, 500f);
        Check(mate.Assists == 1, "biraz can dolsa da 40'ın üstünde kalan pay sayılır");
        await Fresh();
        Hit(mate, 80f);
        await Until(() => foe.Health >= Soldier.MaxHealth, 16f);
        Check(foe.Wounds.From(mate) == 0f, "can tam dolunca eski hasar silinir");
        Hit(mate, 80f);
        match.Teleport(foe, match.Map.SpawnsOf(Team.Red)[0], 0f);
        Check(foe.Wounds.From(mate) == 0f, "yeni yaşam temiz başlar");

        var wounds = new Wounds();
        wounds.Add(mate, 50f);
        wounds.Add(third, 20f);
        wounds.Forget(mate);
        Check(wounds.From(mate) == 0f && wounds.From(third) == 20f, "ayrılan oyuncunun payı düşer");
        await Fresh();
        Hit(mate, 60f);
        Hit(third, 10f);
        match.ApplyDamage(foe, mate, 30f, false);
        mate.Assists = 3;
        match.ForgetAssists(mate);
        Check(mate.Assists == 0 && mate.Wounds.From(foe) == 0f && foe.Wounds.From(mate) == 0f && foe.Wounds.From(third) == 10f, "takımı değişenin asist ve hasar kaydı silinir, başkasınınki kalır");
        Hit(me, 500f);
        Check(me.Kills == 1 && Total() == 0, "takımı değişen eski vuruşundan asist almaz");

        await AssistAlone();
        SpeedUp(1);
        await InBoth(AssistLook);
    }

    /// <summary>Deathmatch: asist herkese açık, bitiş yalnız öldürmeyle.</summary>
    private async Task AssistAlone()
    {
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.Deathmatch, TeamSize = 4 }, captureMouse: false);
        Soldier me = match.LocalSoldier!, a = match.Soldiers[1], b = match.Soldiers[2], c = match.Soldiers[3];
        Silence(match);
        await Until(() => !match.Frozen && match.Soldiers.All(s => !s.Protected), 8f);
        match.ApplyDamage(me, a, 40f, false);
        match.ApplyDamage(b, a, 45f, false);
        match.ApplyDamage(c, a, 500f, false);
        Check(c.Kills == 1 && me.Assists == 1 && b.Assists == 1 && match.Soldiers.Sum(s => s.Assists) == 2, "Deathmatch'te asist herkese yazılır");
        Check(match.RankOf(c) == 1 && match.RankOf(me) == 2 && match.RankOf(b) == 2 && match.ScoreOf(Team.Blue) == 0, "asist sıralamayı etkiler, öldürme sayısını değil");

        // b'nin puanı daha yüksek; sınıra c ulaşır ve kazanır.
        int limit = match.Settings.ScoreLimit;
        (c.Kills, c.Assists, b.Kills, b.Assists, me.Kills, me.Assists) = (limit - 1, 0, limit - 2, 8, 0, 500);
        await Ticks(5);
        Check(!match.Over && match.RankOf(b) < match.RankOf(c), "asist maçı bitirmez");
        Check(match.Rival == c, "gösterge sınıra en yakın rakibi gösterir");
        await Until(() => a.Alive && !a.Protected, 8f);
        match.ApplyDamage(c, a, 500f, false);
        await Ticks(3);
        Check(match.Over && match.Champion == c && match.Ranked.First() == c && match.RankOf(me) == 2, "sınıra ilk ulaşan kazanır, asisti çok olan değil");
    }

    /// <summary>Ekrandaki yazılar: bildirim, öldürme akışı, tablo ve maç sonu; en uzun adlarla da kutularında kalır.</summary>
    private async Task AssistLook()
    {
        string folder = _args.GetValueOrDefault("klasor", "");
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.Conquest, TeamSize = 8 }, captureMouse: false);
        Soldier me = match.LocalSoldier!, mate = match.Soldiers[1], third = match.Soldiers[2], foe = match.Soldiers[8];
        Silence(match);
        foreach (Soldier s in match.Soldiers) if (s != me) s.DisplayName = $"MÖĞÜŞMÜŞ{s.Id:00}WMWM"; // En geniş harflerle 14 harf
        Hud hud = _main.GetChildren().OfType<CanvasLayer>().SelectMany(l => l.GetChildren()).OfType<Hud>().Single(h => !h.IsQueuedForDeletion());
        string[] Shown(Control root) => [.. root.FindChildren("*", "Label", true, false).Cast<Label>().Where(l => l.IsVisibleInTree() && !l.IsQueuedForDeletion()).Select(l => l.Text)];
        await Until(() => !match.Frozen && match.Soldiers.All(s => !s.Protected), 8f);

        match.ApplyDamage(mate, foe, 45f, false);
        match.ApplyDamage(me, foe, 500f, false);
        await Seconds(0.2f);
        Check(!Shown(hud).Contains(Words.Of("ASİST")) && Shown(hud).Contains(mate.DisplayName), "başkasının asisti yalnız akışta görünür");
        Inside(hud, "a1-akis");
        match.ApplyDamage(me, match.Soldiers[9], 41f, false);
        match.ApplyDamage(third, match.Soldiers[9], 43f, false);
        match.ApplyDamage(mate, match.Soldiers[9], 500f, false);
        match.ApplyDamage(me, match.Soldiers[10], 60f, false);
        match.ApplyDamage(mate, match.Soldiers[10], 500f, true);
        await Seconds(0.2f);
        string[] texts = Shown(hud);
        Check(me.Assists == 2 && texts.Count(t => t == Words.Of("ASİST")) == 2 && texts.Contains(match.Soldiers[10].DisplayName), "asist yapınca ekranda yazar");
        KillFeed feed = hud.GetChildren().OfType<KillFeed>().Single();
        string[] rows = Shown(feed);
        Check(rows.Count(t => t == "+") == 3 && rows.Count(t => t == me.DisplayName) == 3 && !rows.Contains(third.DisplayName), "akışta öldürenin yanında yardım eden, iki kişiyse oyuncunun kendisi");
        Inside(hud, "a2-bildirim");
        float end = feed.FindChildren("*", "Label", true, false).Cast<Label>().Where(l => l.IsVisibleInTree()).Max(l => l.GetGlobalRect().End.X);
        float bar = (hud.Size.X - hud.FindChildren("*", "", true, false).OfType<CaptureBar>().Single().CustomMinimumSize.X) * 0.5f; // Gizliyken yeri hesaplanmaz, ortaya oturur
        Check(end < bar, $"akışın en uzun satırı ({end:0}) üst ortadaki bölge çubuğuna ({bar:0}) değmez");
        await Shoot(folder, "a2-bildirim");
        match.ApplyDamage(match.Soldiers[11], me, 500f, false);
        await Seconds(0.2f);
        Check(Shown(hud).Count(t => t == "+") == 3, "asistsiz öldürmede ek yazı yok");

        foreach (Soldier s in match.Soldiers) (s.Kills, s.Assists, s.Deaths, s.Captures) = (188, 188, 188, 88);
        Input.ActionPress("tablo");
        await Seconds(0.4f);
        Check(Shown(hud).Count(t => t == Words.Of("ASİST")) == 2, "skor tablosunda asist sütunu");
        Inside(hud, "a3-tablo");
        await Shoot(folder, "a3-tablo");
        Input.ActionRelease("tablo");
        await Seconds(3f);
        Check(!Shown(hud).Contains(Words.Of("ASİST")), "bildirim birkaç saniyede kaybolur");

        Menu menu = _main.Menu;
        hud.Visible = false;
        menu.ShowResult(match);
        await Seconds(0.3f);
        string[] last = Shown(menu);
        Check(last.Count(t => t == Words.Of("ASİST")) == 2 && last.Contains(Words.Of("Asist")) && last.Contains(Words.Of("PUAN")), "maç sonunda asist sütunu ve satırı");
        Inside(menu, "a4-mac-sonu");
        PanelContainer[] panels = [.. menu.FindChildren("*", "PanelContainer", true, false).Cast<PanelContainer>().Where(p => !p.IsQueuedForDeletion() && p.GetParent().GetParent() == menu)];
        Rect2 table = panels.Single(p => p.FindChildren("*", "GridContainer", true, false).Count > 0).GetGlobalRect(), side = panels.MaxBy(p => p.GlobalPosition.X)!.GetGlobalRect();
        GD.Print($"  maç sonu: tablo {table.Position.X:0}-{table.End.X:0}, sağ panel {side.Position.X:0}-{side.End.X:0}, ekran {menu.GetViewportRect().Size}");
        Check(table.End.X < side.Position.X, "maç sonunda tablo sağdaki panelin altına girmez");
        await Shoot(folder, "a4-mac-sonu");
        menu.HideAll();
    }

    // ---------------------------------------------------------------- Ağda

    /// <summary>Oda testinin asist bölümü: önce konuk, sonra oda sahibi asist yapar.</summary>
    private async Task AssistHost(Match match, Soldier me, Soldier guest)
    {
        Soldier mate = match.Soldiers.First(s => s != me && s.Team == me.Team), foe = match.Soldiers.First(s => s != guest && s.Team == guest.Team);
        await Until(() => match.Soldiers.All(s => s.Alive && !s.Protected), 12f);
        match.ApplyDamage(guest, me, 45f, false);
        match.ApplyDamage(foe, me, 500f, false);
        Check(!me.Alive && guest.Assists == 1, "konuğun asisti yazıldı");
        Check(await Hear("asistim") == "1", "konuk kendi asistini gördü");
        match.ApplyDamage(me, foe, 45f, false);
        match.ApplyDamage(mate, foe, 500f, false);
        Check(!foe.Alive && me.Assists == 1, "oda sahibinin asisti yazıldı");
        Check(await Hear("asistin") == "1", "konuk oda sahibinin asistini gördü");
    }

    private async Task AssistGuest(Match match, Soldier me, Soldier host)
    {
        AssistInfo? seen = null;
        match.Assisted += info => seen ??= info;
        await Until(() => me.Assists == 1, 20f);
        await Seconds(0.1f);
        Hud hud = _main.GetChildren().OfType<CanvasLayer>().SelectMany(l => l.GetChildren()).OfType<Hud>().Single();
        Check(seen is { } i && i.Victim == host && i.Helpers.Single() == me && i.Attacker.Team == me.Team, "asist haberinde kimin kimi vurduğu doğru");
        Check(hud.FindChildren("*", "Label", true, false).Cast<Label>().Any(l => l.IsVisibleInTree() && l.Text == Words.Of("ASİST")), "asist konuğun ekranında yazıyor");
        Tell("asistim", me.Assists.ToString());
        await Until(() => host.Assists == 1, 8f);
        Tell("asistin", host.Assists.ToString());
    }
}
