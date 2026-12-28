using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>TOLGA ile YAMAN'ın yetenekleri: gözcü kuralı, işaretin yeri, süresi ve kime gittiği, sesler, botlar. "--test=yetenek" ile koşar; yalnız kendisi: "--test=yetenekgoz".</summary>
public partial class Tests
{
    private sealed record Sighted(SkillKind Kind, Vector3[] Places, float Time);

    private enum Gait { Run, Silent, Crouch, Stand }

    /// <summary>Asker, sahnenin düz şeridinde verilen biçimde yürür; yerine ilk koyuluşunda hızlanması beklenir.</summary>
    private async Task Walk(Scene s, Soldier one, Gait how, Vector3 from, float yaw, int ticks = 24, bool hush = false)
    {
        if (hush) one.Look = CharacterKind.Toygar;
        s.Match.Teleport(one, from, yaw);
        one.EndProtection();
        one.Cmd = new SoldierCommand { Yaw = yaw, Silent = how == Gait.Silent, Crouch = how == Gait.Crouch };
        if (hush) // SESSİZ AYAK 3 saniye sürer: her yürüyüşte yeniden açılır.
        {
            if (one.Skill.Active(SkillSlot.Two)) one.Skill.Finish(SkillSlot.Two, cut: true);
            one.Skill.Fill(rested: true);
            await Ticks(1);
            one.Cmd = one.Cmd with { Skill2 = true };
            await Ticks(2);
            one.Cmd = one.Cmd with { Skill2 = false };
        }
        await Ticks(6);
        if (how != Gait.Stand) one.Cmd = one.Cmd with { Move = new Vector2(0f, -1f) };
        await Ticks(ticks);
    }

    private static void Halt(Soldier one) => one.Cmd = new SoldierCommand { Yaw = one.Cmd.Yaw };

    /// <summary>Şeridin ortasını duvar ardından gören bir yer: 9 metreden uzakta, göğse giden yol hep kapalı.</summary>
    private static Vector3 BehindWall(Scene s, float most = 20f)
    {
        for (float x = -s.Match.Map.HalfX + 2f; x < s.Match.Map.HalfX; x += 1.5f)
            for (float z = -s.Match.Map.HalfZ + 2f; z < s.Match.Map.HalfZ; z += 1.5f)
            {
                Vector3 p = NavigationServer3D.MapGetClosestPoint(s.Match.Map.NavigationMap, new Vector3(x, s.Home.Y, z));
                if (new Vector2(p.X - x, p.Z - z).Length() > 0.3f || Mathf.Abs(p.Y - s.Home.Y) > 0.6f || p.DistanceTo(s.At(7f)) is < 9f || p.DistanceTo(s.At(7f)) > most) continue;
                bool shut = true;
                for (float d = 1f; d <= 13f; d += 1f)
                    foreach (float up in new[] { 0.9f, 1.4f, 1.9f }) shut &= s.Match.Grenades.Trace(p + Vector3.Up * 1.8f, s.At(d) + Vector3.Up * up, out _, out _);
                if (shut) return p;
            }
        throw new InvalidOperationException("Duvar ardı bulunamadı");
    }

    private async Task SightSkills()
    {
        await TolgaSkills();
        await YamanSkills();
        await BotsAndSight();
    }

    private async Task TolgaSkills()
    {
        SpeedUp(4);
        Scene s = await Stage(CharacterKind.Tolga);
        (Match match, Soldier me, Soldier mate, Soldier[] foes) = (s.Match, s.Me, s.Mate, s.Foes);
        SkillState skill = me.Skill;
        SkillEffects look = match.Effects.Skill!;
        List<Sighted> shown = [];
        Refusal? denied = null;
        match.SeenShown += (kind, places, _, time) => shown.Add(new Sighted(kind, places, time));
        match.SkillDenied += (_, reason) => denied = reason;
        float back = s.Yaw + Mathf.Pi;
        Check(skill.Usable, "TOLGA'nın yetenekleri açık");

        // DÖRT GÖZ: duvar ardından, yalnız gürültü yapan
        Vector3 hide = BehindWall(s);
        async Task<int> Look(Gait how, bool away = false, float after = 0f)
        {
            shown.Clear();
            match.Teleport(me, hide, 0f);
            skill.Fill(rested: true);
            await Until(() => match.MayLook(me), 9f);
            await Walk(s, foes[0], how, s.At(12f), back, 6);
            SoldierCommand face = s.Facing(s.At(9f) + Vector3.Up * 1.2f);
            await Use(s, 0, away ? face with { Yaw = face.Yaw + Mathf.Pi } : face);
            Check(skill.Active(SkillSlot.One) && shown.Count == 0, "DÖRT GÖZ 0,4 saniye hazırlanır");
            await Until(() => !skill.Active(SkillSlot.One), 2f);
            await Ticks(2);
            return shown.Sum(x => x.Places.Length);
        }
        Check(await Look(Gait.Run) == 1 && shown[0] is { Kind: SkillKind.DortGoz, Time: SkillTable.DortGoz.Shown }, "DÖRT GÖZ duvar ardında koşanı gösterdi");
        Vector3 at = shown[0].Places[0];
        Check(at.DistanceTo(foes[0].GlobalPosition) < 0.6f, "görüntü rakibin o anki yerinde");
        Check(foes[0].Skill.Seen > 1.5f && foes[1].Skill.Seen == 0f, "GÖRÜLDÜN yalnız görülene yazar");
        Check(look.Images == 1, "ekranda tek görüntü");
        await Ticks(30);
        Vector3 drawn = look.GetChildren().OfType<MeshInstance3D>().First(n => n.Visible && n.IgnoreOcclusionCulling).GlobalPosition;
        Check(drawn.DistanceTo(at) < 0.01f && foes[0].GlobalPosition.DistanceTo(at) > 1.5f, $"rakip {foes[0].GlobalPosition.DistanceTo(at):0.0} m gitti, görüntü yerinde kaldı");
        await Ticks(54);
        Halt(foes[0]);
        await Drawn();
        Check(look.Images == 1, "görüntü 1,5. saniyede duruyor");
        await Ticks(40);
        await Drawn();
        Check(look.Images == 0 && foes[0].Skill.Seen == 0f, "2 saniyede görüntü ve uyarı bitti");
        Check(skill.Rest(SkillSlot.One) is > 21f and <= 24f, $"dinlenme etki bitince 24 saniyeden sayılıyor ({skill.Rest(SkillSlot.One):0.0})");
        foreach (Gait how in new[] { Gait.Silent, Gait.Crouch, Gait.Stand }) Check(await Look(how) == 0 && foes[0].Skill.Seen == 0f, $"DÖRT GÖZ göstermedi: {how}");
        Check(await Look(Gait.Run, away: true) == 0, "arkası dönükken DÖRT GÖZ göstermez");
        Halt(foes[0]);
        shown.Clear();
        skill.Fill(rested: true);
        denied = null;
        match.Teleport(me, hide, 0f);
        await Use(s, 0, default);
        Check(denied == Refusal.Resting && !skill.Active(SkillSlot.One) && skill.Rest(SkillSlot.One) == 0f, "takımda 8 saniyede bir: ikincisi ret, harcanmadı");
        Check(!match.MayLook(mate) && match.MayLook(foes[0]), "sınır takımın, rakibinki ayrı");

        // Duran ama ateş eden
        await Until(() => match.MayLook(me), 9f);
        foreach (float after in new[] { 0.3f, 1.4f })
        {
            shown.Clear();
            skill.Fill(rested: true);
            await Until(() => match.MayLook(me), 9f);
            await Walk(s, foes[0], Gait.Stand, s.At(9f), back, 30);
            match.Player!.Scripted = s.Facing(s.At(9f) + Vector3.Up * 1.2f);
            foes[0].Cmd = foes[0].Cmd with { Fire = true };
            await Ticks(4);
            Halt(foes[0]);
            await Until(() => match.RateTime - foes[0].FiredAt >= after - 0.4f && match.RateTime - foes[0].FiredAt > 0.05f, 2f);
            await Use(s, 0, s.Facing(s.At(9f) + Vector3.Up * 1.2f));
            await Until(() => !skill.Active(SkillSlot.One), 2f);
            Check(shown.Count == (after < 1f ? 1 : 0), $"duran rakip ateşinden {after:0.0} sn sonra {(after < 1f ? "görünür" : "görünmez")}");
        }
        // Ölen gözcü göstermez
        shown.Clear();
        skill.Fill(rested: true);
        await Until(() => match.MayLook(me), 9f);
        await Walk(s, foes[0], Gait.Run, s.At(12f), back, 6);
        await Use(s, 0, s.Facing(s.At(9f) + Vector3.Up * 1.2f));
        match.ApplyDamage(foes[1], me, 500f, false);
        await Seconds(0.6f);
        Check(!me.Alive && shown.Count == 0, "bakarken ölen göstermez");
        await Until(() => me.Alive, 12f);

        // ÇINGIRAK
        await Park(s);
        await Wear(match, me, CharacterKind.Tolga, s.At(5f), s.Yaw);
        skill.Fill(rested: true);
        await Use(s, 1, new SoldierCommand { Yaw = s.Yaw });
        SkillObject bell = match.Objects.Single();
        Check(bell.Kind == SkillKind.Cingirak && bell.Place.DistanceTo(s.At(5.7f)) < 1f && look.Bells == 1, "ÇINGIRAK ayağının önüne kondu");
        Check(!skill.Active(SkillSlot.Two) || skill.Left(SkillSlot.Two) > 25f, "çıngırak 30 saniye durur");
        match.Teleport(me, hide, 0f);
        match.Player!.Scripted = default(SoldierCommand);
        shown.Clear();
        foreach (Gait how in new[] { Gait.Silent, Gait.Crouch, Gait.Stand })
        {
            await Walk(s, foes[0], how, s.At(how == Gait.Stand ? 8f : 13f), back, 110);
            Check(match.Objects.Count == 1 && shown.Count == 0 && foes[0].GlobalPosition.DistanceTo(bell.Place) < 6f, $"yakınından sessiz geçen çaldırmaz: {how}");
        }
        await Walk(s, mate, Gait.Run, s.At(13f), back, 60);
        Halt(mate);
        Check(match.Objects.Count == 1, "takım arkadaşı çaldırmaz");
        int rung = 0;
        match.ObjectOver += (o, _) => { if (o.Spent) rung++; };
        await Wear(match, me, CharacterKind.Tolga, s.At(5f), s.Yaw);
        skill.Fill(rested: true);
        await Use(s, 1, new SoldierCommand { Yaw = s.Yaw });
        bell = match.Objects.Single();
        Check(skill.Active(SkillSlot.Two), "yenisi konunca eskisi kalkar");
        await Walk(s, foes[0], Gait.Run, s.At(13f), back, 60);
        Halt(foes[0]);
        Check(rung == 1 && match.Objects.Count == 0 && shown.Count == 1 && shown[0] is { Kind: SkillKind.Cingirak, Time: 2f }, "gürültüyle yaklaşan bir kez çaldırdı ve göründü");
        Check(shown.Count > 0 && shown[0].Places[0].DistanceTo(bell.Place) is > 3f and < 6.05f, "altı metrede çaldı");
        Check(match.Effects.BellsRung == 1, "çalan çıngırağın sesi var");
        Check(!skill.Active(SkillSlot.Two) && skill.Rest(SkillSlot.Two) is > 25f and <= 28f, $"çalınca dinlenme başladı ({skill.Rest(SkillSlot.Two):0.0})");

        // Duvar ardındaki çaldırmaz; tek mermi kırar; ikinci konan birincinin yerine geçer; üs yakınına konmaz
        shown.Clear();
        match.Put(me, SkillKind.Cingirak, s.At(5f), 0f);
        match.Put(me, SkillKind.Cingirak, s.At(8f), 0f);
        Check(match.Objects.Count == 1 && match.Objects[0].Place.DistanceTo(s.At(8f)) < 0.1f, "kişi başına bir çıngırak");
        await Wear(match, foes[0], CharacterKind.Ceri, s.At(0f), s.Yaw);
        Vector3 aim = s.At(8f) + Vector3.Up * 0.25f - foes[0].EyePosition;
        foes[0].EndProtection();
        foes[0].Cmd = new SoldierCommand { Yaw = Mathf.Atan2(-aim.X, -aim.Z), Pitch = Mathf.Atan2(aim.Y, new Vector2(aim.X, aim.Z).Length()), Aim = true };
        await Ticks(30);
        bool shot = false;
        match.ObjectOver += (_, broken) => shot |= broken;
        foes[0].Cmd = foes[0].Cmd with { Fire = true };
        await Until(() => shot, 2f);
        Halt(foes[0]);
        Check(shot && shown.Count == 0, "tek mermi kırar, kırılan çalmaz");
        await Wear(match, me, CharacterKind.Tolga, match.Map.SpawnsOf(foes[0].Team)[0], 0f);
        skill.Fill(rested: true);
        denied = null;
        await Use(s, 1, default);
        Check(denied == Refusal.Nowhere && match.Objects.Count == 0 && skill.Rest(SkillSlot.Two) == 0f, "rakibin doğduğu yere çıngırak konmaz");

        // TAN VAKTİ
        await Park(s);
        await Wear(match, me, CharacterKind.Tolga, hide, 0f);
        skill.Fill(charge: 100f, rested: true);
        shown.Clear();
        List<double> when = [];
        match.SeenShown += (kind, _, _, _) => { if (kind == SkillKind.TanVakti) when.Add(match.RateTime); };
        foreach (Soldier foe in foes) match.Teleport(foe, s.At(12f), back);
        double begun = match.RateTime;
        await Use(s, 2, default);
        Check(skill.Windup > 0f && when.Count == 0, "TAN VAKTİ 0,8 saniye hazırlanır");
        for (int i = 0; i < 64 && !(when.Count >= 3); i++)
        {
            foes[1].Cmd = new SoldierCommand { Yaw = back, Silent = true, Move = new Vector2(0f, -1f) };
            await Walk(s, foes[0], Gait.Run, s.At(12f), back, 45);
            if (i % 3 == 0) match.Teleport(foes[1], s.At(12f, 1f), back);
            if (match.RateTime - begun > 8.0) break;
        }
        Halt(foes[0]);
        Halt(foes[1]);
        string times = string.Join(" ", when.Select(w => $"{w - begun:0.0}"));
        Check(when.Count == 3 && Mathf.Abs(when[0] - begun - 0.8) < 0.2 && Mathf.Abs(when[1] - when[0] - 2.5) < 0.1 && Mathf.Abs(when[2] - when[0] - 5.0) < 0.1, $"üç dalga 0, 2,5 ve 5. saniyede ({times})");
        Check(shown.All(x => x.Places.Length == 1 && x.Time == 1.5f) && foes[1].Skill.Seen == 0f, "dalga koşanı gösterdi, sessiz yürüyeni göstermedi");
        Hud hud = _main.GetChildren().Concat(match.GetChildren()).OfType<Hud>().FirstOrDefault() ?? Find<Hud>(_main)!;
        Minimap mini = Find<Minimap>(hud)!;
        Check(mini.Traces.Any(), "dalganın izi haritada");
        await Seconds(1.7f);
        Check(!mini.Traces.Any() && look.Images == 0, "1,5 saniye sonra iz ve görüntü yok");
        // Ölünce kalan dalga gelmez
        await Wear(match, me, CharacterKind.Tolga, hide, 0f);
        skill.Fill(charge: 100f, rested: true);
        when.Clear();
        _ = Walk(s, foes[0], Gait.Run, s.At(12f), back, 60);
        await Use(s, 2, default);
        await Until(() => skill.Active(SkillSlot.Power), 2f);
        await Ticks(5);
        int waves = when.Count;
        match.ApplyDamage(foes[1], me, 500f, false);
        for (int i = 0; i < 4; i++) await Walk(s, foes[0], Gait.Run, s.At(12f), back, 60);
        Check(when.Count == waves, "ölünce kalan dalgalar gelmez");
        Halt(foes[0]);
    }

    private static T? Find<T>(Node from) where T : Node
    {
        foreach (Node child in from.GetChildren())
            if (child is T hit || (hit = Find<T>(child)!) is not null) return hit;
        return null;
    }

    private async Task YamanSkills()
    {
        SpeedUp(4);
        Scene s = await Stage(CharacterKind.Yaman);
        (Match match, Soldier me, Soldier mate, Soldier other, Soldier[] foes) = (s.Match, s.Me, s.Mate, s.Other, s.Foes);
        SkillState skill = me.Skill;
        SkillEffects look = match.Effects.Skill!;
        List<Sighted> shown = [];
        match.SeenShown += (kind, places, _, time) => shown.Add(new Sighted(kind, places, time));
        float back = s.Yaw + Mathf.Pi;
        Minimap mini = Find<Minimap>(_main)!;

        // YANKI
        await Use(s, 0, s.Facing(s.At(10f)));
        SkillObject box = match.Objects.Single();
        Check(box.Kind == SkillKind.Yanki && box.Place.DistanceTo(s.At(10f)) < 0.7f && look.Speakers == 1, "YANKI baktığı yere atıldı");
        bool trace = false;
        for (int i = 0; i < 300 && match.Objects.Count > 0; i++)
        {
            await Ticks(1);
            trace |= mini.Traces.Any();
        }
        Check(match.Effects.Echoes >= 14, $"sahte adım, atış ve düğün davulu sırayla çaldı ({match.Effects.Echoes} ses)");
        Check(!trace, "kendi haritasında sahte iz yok");
        await Until(() => match.Objects.Count == 0, 2f);
        Check(match.Objects.Count == 0 && skill.Rest(SkillSlot.One) is > 20f and <= 22f, $"5 saniye sonra bitti, dinlenme 22 ({skill.Rest(SkillSlot.One):0.0})");
        match.Put(foes[0], SkillKind.Yanki, s.At(9f), 0f);
        int most = 0;
        float bright = 0f;
        for (int i = 0; i < 240; i++)
        {
            await Ticks(1);
            most = Mathf.Max(most, mini.Traces.Count());
            foreach (var (place, _, side, glow) in mini.Traces) if (side == foes[0].Team && place.DistanceTo(s.At(9f)) < 1.2f) bright = Mathf.Max(bright, glow);
        }
        Check(most == 1 && bright > 0.9f, "rakibin hoparlörü haritada tek sahte iz gösterir");
        SkillObject fake = match.Objects.Single();
        bool broke = false;
        match.ObjectOver += (_, b) => broke |= b;
        match.Player!.Scripted = s.Facing(s.At(9f) + Vector3.Up * 0.25f) with { Aim = true };
        await Ticks(20);
        match.Player.Scripted = s.Facing(s.At(9f) + Vector3.Up * 0.25f) with { Aim = true, Fire = true };
        await Until(() => broke || match.Objects.Count == 0, 1.5f);
        match.Player.Scripted = new SoldierCommand { Yaw = s.Yaw };
        Check(broke, "hoparlör tek mermide kırılır");

        // KULAK
        async Task<int> Listen(Gait how, float reach = 12f)
        {
            await Until(() => !skill.Active(SkillSlot.Two), 4f);
            shown.Clear();
            skill.Fill(rested: true);
            match.Teleport(me, s.Home, s.Yaw);
            await Walk(s, foes[0], how, s.At(reach), back, 20);
            await Use(s, 1, new SoldierCommand { Yaw = s.Yaw });
            await Ticks(20);
            Halt(foes[0]);
            return shown.Count;
        }
        Check(await Listen(Gait.Run) > 0 && shown[0].Kind == SkillKind.Kulak, "KULAK koşan rakibin yerini gösterir");
        Check(foes[0].Skill.Seen == 0f && look.Noises > 0 && look.Images == 0, "gösterdiği halkadır, görüntü değil");
        await Until(() => !skill.Active(SkillSlot.Two), 4f);
        await Ticks(2);
        Check(look.Noises == 0 && skill.Rest(SkillSlot.Two) is > 19f and <= 20f, "3 saniyede bitti, halka kalmadı");
        foreach (Gait how in new[] { Gait.Silent, Gait.Crouch, Gait.Stand }) Check(await Listen(how) == 0, $"KULAK duymaz: {how}");
        // SESSİZ AYAK (P4): yeteneği susturan asker koşsa da duyulmaz.
        await Walk(s, foes[0], Gait.Run, s.At(12f), back, 20, hush: true);
        Check(foes[0].Hushed && foes[0].HorizontalSpeed > 5f && !match.Loud(foes[0]) && !Match.Noisy(foes[0]), "sesi susturulan koşsa da gözcüye ve kulağa yakalanmaz");
        await Until(() => !skill.Active(SkillSlot.Two), 4f);
        shown.Clear();
        skill.Fill(rested: true);
        match.Put(mate, SkillKind.Cingirak, s.At(9f), 0f);
        await Use(s, 1, new SoldierCommand { Yaw = s.Yaw });
        for (int i = 0; i < 3; i++) await Walk(s, foes[0], Gait.Run, s.At(12f), back, 40, hush: true);
        Check(shown.Count == 0 && match.Objects.Count == 1, "SESSİZ AYAK'la koşan ne KULAK'ta duyulur ne ÇINGIRAK çaldırır");
        Halt(foes[0]);
        match.BlastObjects(foes[0], foes[0].Team, s.At(9f) + Vector3.Up * 0.3f);

        await Until(() => !skill.Active(SkillSlot.Two), 4f);
        skill.Fill(rested: true);
        match.Teleport(me, s.Home, s.Yaw);
        await Use(s, 1, new SoldierCommand { Yaw = s.Yaw });
        match.Player.Scripted = new SoldierCommand { Yaw = s.Yaw, Move = new Vector2(0f, -1f) };
        await Ticks(40);
        Check(me.HorizontalSpeed is > 5f and < 5.65f, $"dinlerken hız en çok 5,6 ({me.HorizontalSpeed:0.0})");
        match.Player.Scripted = new SoldierCommand { Yaw = s.Yaw, Fire = true };
        await Ticks(4);
        match.Player.Scripted = new SoldierCommand { Yaw = s.Yaw };
        Check(!skill.Active(SkillSlot.Two) && skill.Rest(SkillSlot.Two) > 19f, "ateş edince KULAK biter");

        // GÜMBÜRTÜ
        await Park(s);
        await Wear(match, me, CharacterKind.Yaman, s.Home, s.Yaw);
        await Wear(match, foes[0], CharacterKind.Yaman, s.At(6f), back);
        await Wear(match, foes[1], CharacterKind.Ceri, BehindWall(s, SkillTable.Gumburtu.Reach - 0.5f), 0f); // Davulun menzilinde
        await Wear(match, mate, CharacterKind.Ceri, s.At(3f), back);
        match.Teleport(me, s.At(7f), s.Yaw);
        match.Teleport(foes[0], s.At(12f), back);
        foreach (Soldier one in new[] { foes[0], foes[1], mate }) one.EndProtection();
        bool near = foes[1].GlobalPosition.DistanceTo(me.GlobalPosition) < 14f;
        float life = foes[0].Health;
        skill.Fill(charge: 100f, rested: true);
        await Use(s, 2, new SoldierCommand { Yaw = s.Yaw });
        Check(!foes[0].Skill.Slowed, "GÜMBÜRTÜ 0,8 saniye hazırlanır");
        await Until(() => foes[0].Skill.Slow > 0f, 2f);
        Near(foes[0].Skill.Slow, 3f, 0.1f, "yakındaki rakip 3 saniye yavaşlar");
        Check(foes[0].Skill.Mute > 2.8f && foes[0].Skill.Judge(SkillSlot.One, Vector2.Zero, 0f) == Refusal.Locked, "yetenek başlatamaz");
        Check(near && foes[1].Skill.Slow == 0f && mate.Skill.Slow == 0f && foes[0].Health == life, "duvar ardındaki ve arkadaş etkilenmez, hasar yok");
        foes[0].Cmd = new SoldierCommand { Yaw = back, Move = new Vector2(0f, -1f) };
        await Ticks(30);
        Check(foes[0].HorizontalSpeed <= SkillTable.SlowSpeed + 0.05f, $"hızı {foes[0].HorizontalSpeed:0.0} m/sn");
        Halt(foes[0]);
        await Seconds(2.7f);
        Check(foes[0].Skill is { Slow: 0f, Mute: 0f }, "3 saniye sonra geçti");

        // Herkes Tek
        GameSettings.Look = CharacterKind.Tolga;
        match = _main.StartMatch(new MatchSettings { Mode = GameMode.Deathmatch, TeamSize = 3 }, captureMouse: false);
        Silence(match);
        me = match.LocalSoldier!;
        match.Player!.Scripted = default(SoldierCommand);
        await Until(() => !match.Frozen, 10f);
        Soldier[] rest = [.. match.Soldiers.Where(x => x != me)];
        s = new Scene(match, me, rest[0], rest[1], rest, s.Home, s.Yaw);
        int got = 0;
        match.SeenShown += (_, _, _, _) => got++;
        await Wear(match, rest[0], CharacterKind.Tolga, s.Home, s.Yaw);
        match.Teleport(me, BehindWall(s), 0f);
        await Walk(s, rest[1], Gait.Run, s.At(12f), s.Yaw + Mathf.Pi, 12);
        rest[0].Skill.Aim = new Vector2(s.Yaw, 0f);
        match.LookAhead(rest[0]);
        Check(got == 0 && rest[1].Skill.Seen > 0f, "Herkes Tek'te başkasının gördüğü bana gösterilmez");
        me.Skill.Aim = new Vector2(s.Facing(rest[1].ChestPosition).Yaw, s.Facing(rest[1].ChestPosition).Pitch);
        match.LookAhead(me);
        Check(got == 1, "benim gördüğüm bana gösterilir");
        Halt(rest[1]);
    }

    private async Task BotsAndSight()
    {
        // İşarete tepki: gösterilen yer yalnız ipucu, görülen bazen sessiz yürür
        SpeedUp(4);
        GD.Seed(11);
        GameSettings.Look = CharacterKind.Tolga;
        FieldInfo sneak = typeof(BotController).GetField("_sneakFor", BindingFlags.NonPublic | BindingFlags.Instance)!, heard = typeof(BotController).GetField("_heard", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var quiet = new Dictionary<Difficulty, float>();
        var fooled = new Dictionary<Difficulty, float>();
        foreach (Difficulty level in new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard })
        {
            Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.TeamBattle, TeamSize = 1, Difficulty = level }, captureMouse: false);
            match.Player!.Scripted = default(SoldierCommand);
            Soldier me = match.LocalSoldier!, bot = match.Soldiers.First(x => x != me);
            BotController mind = bot.GetChildren().OfType<BotController>().Single();
            await Until(() => !match.Frozen, 10f);
            (Vector3 home, _) = Clearing(match);
            int hush = 0, fell = 0, asked = 0;
            const int tries = 60;
            for (int i = 0; i < tries; i++)
            {
                bot.Skill.Seen = 0f;
                await Ticks(2);
                sneak.SetValue(mind, 0f);
                bot.Skill.Seen = 2f;
                await Ticks(2);
                if ((float)sneak.GetValue(mind)! > 0f) hush++;
            }
            sneak.SetValue(mind, 0f);
            for (int i = 0; i < tries * 2; i++)
            {
                match.Teleport(me, match.Map.SpawnsOf(me.Team)[0], 0f);
                match.Teleport(bot, home, 0f);
                heard.SetValue(mind, 0f);
                match.Put(me, SkillKind.Yanki, home + new Vector3(5f, 0f, 0f), 0f);
                await Ticks(40);
                if (mind.Target is null) asked++; // Rakibini gören bot sese bakmaz.
                if (mind.Target is null && (float)heard.GetValue(mind)! > 0f) fell++;
                match.BlastObjects(bot, bot.Team, home + new Vector3(5f, 0.2f, 0f));
            }
            (quiet[level], fooled[level]) = (hush / (float)tries, fell / (float)Mathf.Max(1, asked));
        }
        Check(quiet[Difficulty.Easy] == 0f && quiet[Difficulty.Normal] is > 0.1f and < 0.5f && quiet[Difficulty.Hard] is > 0.4f and < 0.8f, $"görülen bot sessiz yürür: kolay {quiet[Difficulty.Easy]:0%}, orta {quiet[Difficulty.Normal]:0%}, zor {quiet[Difficulty.Hard]:0%}");
        Check(fooled[Difficulty.Easy] is > 0.5f and < 0.9f && fooled[Difficulty.Normal] is > 0.25f and < 0.65f && fooled[Difficulty.Hard] is > 0.05f and < 0.4f, $"YANKI'ya kanan bot: kolay {fooled[Difficulty.Easy]:0%}, orta {fooled[Difficulty.Normal]:0%}, zor {fooled[Difficulty.Hard]:0%}");

        // Gerçek maçlar: altı yetenek
        SpeedUp(8);
        foreach (GameMode mode in new[] { GameMode.Conquest, GameMode.TeamBattle })
        {
            Match match = _main.StartMatch(new MatchSettings { Mode = mode, TeamSize = 5, Difficulty = Difficulty.Hard }, captureMouse: false);
            foreach (Soldier one in match.Soldiers) one.Look = one.Id % 2 == 0 ? CharacterKind.Tolga : CharacterKind.Yaman;
            match.Player!.Scripted = default(SoldierCommand);
            await Ticks(5);
            foreach (Soldier one in match.Soldiers) match.Teleport(one, one.GlobalPosition, one.Cmd.Yaw);
            int rung = 0;
            match.ObjectOver += (o, _) => { if (o.Spent) rung++; };
            SkillKind[] kinds = [SkillKind.DortGoz, SkillKind.Cingirak, SkillKind.TanVakti, SkillKind.Yanki, SkillKind.Kulak, SkillKind.Gumburtu];
            await Until(() => match.Over || kinds.All(k => match.SkillUses[(int)k] > 1), 500f);
            string uses = string.Join(", ", kinds.Select(k => $"{SkillTable.Of(k)!.Name} {match.SkillUses[(int)k]}"));
            // Bölgesiz kipte GÜMBÜRTÜ, iki rakip bir arada yakınken gelir: her maçta olmaz.
            Check(kinds.All(k => match.SkillUses[(int)k] > (mode == GameMode.Conquest ? 1 : k == SkillKind.Gumburtu ? -1 : 0)), $"botlar kullanıyor ({mode}): {uses}; çalan çıngırak {rung}, takılma {match.StuckCount}, düşürme {match.Soldiers.Sum(x => x.Kills)}");
        }
    }

    /// <summary>Altı yeteneğin resimleri: yapanın ve rakibin gözünden (--test=yetenekresimp3 --klasor=…).</summary>
    private async Task SightPictures()
    {
        string folder = _args.GetValueOrDefault("klasor", "");
        foreach (CharacterKind who in new[] { CharacterKind.Tolga, CharacterKind.Yaman })
        {
            Scene s = await Stage(who);
            (Match match, Soldier me, Soldier mate, Soldier[] foes) = (s.Match, s.Me, s.Mate, s.Foes);
            Hud.ForgetCounters();
            float back = s.Yaw + Mathf.Pi;
            Vector3 hide = BehindWall(s);
            var ahead = new SoldierCommand { Yaw = s.Yaw, Pitch = -0.12f };
            await Seconds(1f);
            async Task Fresh(Vector3 at, float yaw)
            {
                foreach (Soldier one in foes) Halt(one);
                match.Player!.Scripted = new SoldierCommand { Yaw = yaw };
                await Park(s);
                await Until(() => match.Objects.Count == 0 && !me.Skill.Active(SkillSlot.Power) && me.Skill.Seen <= 0f && match.MayLook(me) && match.MayLook(foes[0]), 9f);
                await Wear(match, me, who, at, yaw);
                me.Skill.Fill(charge: 100f, rested: true);
                await Seconds(0.8f);
            }
            async Task Foe(int slot, SoldierCommand look)
            {
                foes[0].Skill.Fill(charge: 100f, rested: true);
                foes[0].Cmd = look with { Skill1 = slot == 0, Skill2 = slot == 1, Skill3 = slot == 2 };
                await Ticks(2);
                foes[0].Cmd = look;
            }
            // Oyuncu duvar ardından, iki rakip şeritte koşarken bakar.
            async Task Runners()
            {
                _ = Walk(s, foes[2], Gait.Run, s.At(12f, 1f), back, 4);
                await Walk(s, foes[1], Gait.Run, s.At(10f, -1f), back, 4);
            }
            if (who == CharacterKind.Tolga)
            {
                SoldierCommand face = s.Facing(s.At(8f));
                await Fresh(hide, 0f);
                face = s.Facing(s.At(8f) + Vector3.Up);
                match.Player!.Scripted = face;
                await Seconds(0.4f);
                await Runners();
                match.Player.Scripted = face with { Skill1 = true };
                await Ticks(2);
                match.Player.Scripted = face;
                await Seconds(0.25f);
                await Shoot(folder, "tolga-e-1-ben");
                await Seconds(0.45f);
                await Shoot(folder, "tolga-e-2-ben");
                await Fresh(s.Home, s.Yaw);
                await Wear(match, foes[0], who, s.At(8f, -1f), back + 0.1f);
                match.Player.Scripted = new SoldierCommand { Yaw = s.Yaw, Move = new Vector2(0f, -1f) };
                await Foe(0, new SoldierCommand { Yaw = back });
                await Seconds(0.3f);
                await Shoot(folder, "tolga-e-3-rakip");
                await Seconds(0.3f);
                match.Player.Scripted = ahead;
                await Shoot(folder, "tolga-e-4-rakip");

                await Fresh(s.Home, s.Yaw);
                match.Player.Scripted = ahead with { Pitch = -0.45f };
                await Use(s, 1, ahead with { Pitch = -1.05f });
                await Seconds(0.8f);
                await Shoot(folder, "tolga-r-1-ben");
                match.Teleport(me, hide, face.Yaw);
                match.Player.Scripted = face;
                await Seconds(0.5f);
                await Walk(s, foes[1], Gait.Run, s.At(8f, -0.5f), back, 40);
                await Seconds(0.2f);
                await Shoot(folder, "tolga-r-2-ben");
                await Fresh(s.Home, s.Yaw);
                match.Put(foes[0], SkillKind.Cingirak, s.At(3f, 0.6f), 0.4f);
                match.Player.Scripted = ahead with { Pitch = -0.35f };
                await Seconds(0.6f);
                await Shoot(folder, "tolga-r-3-rakip");
                match.Player.Scripted = ahead with { Pitch = -0.35f, Move = new Vector2(1f, 0f) };
                await Until(() => match.Objects.Count == 0, 1f);
                match.Player.Scripted = ahead with { Pitch = -0.35f };
                await Seconds(0.2f);
                await Shoot(folder, "tolga-r-4-rakip");

                await Fresh(hide, 0f);
                match.Player.Scripted = face;
                await Runners();
                match.Player.Scripted = face with { Skill3 = true };
                await Ticks(2);
                match.Player.Scripted = face;
                await Seconds(0.85f);
                Halt(foes[1]);
                await Shoot(folder, "tolga-t-1-ben");
                await Seconds(0.35f);
                await Shoot(folder, "tolga-t-2-ben");
                await Fresh(s.Home, s.Yaw);
                await Wear(match, foes[0], who, s.At(11f, -1f), back);
                await Foe(2, new SoldierCommand { Yaw = back });
                match.Player.Scripted = ahead;
                await Seconds(1f);
                await Shoot(folder, "tolga-t-3-rakip");
                await Seconds(0.15f);
                await Shoot(folder, "tolga-t-4-rakip");
                continue;
            }
            await Fresh(s.Home, s.Yaw);
            await Use(s, 0, s.Facing(s.At(6f)));
            await Seconds(0.9f);
            await Shoot(folder, "yaman-e-1-ben");
            await Fresh(s.Home, s.Yaw);
            await Wear(match, foes[0], who, s.At(12f, 1f), back);
            Vector3 way = s.At(4.5f, -0.5f) - foes[0].EyePosition;
            await Foe(0, new SoldierCommand { Yaw = Mathf.Atan2(-way.X, -way.Z), Pitch = Mathf.Atan2(way.Y, new Vector2(way.X, way.Z).Length()) });
            match.Player!.Scripted = ahead with { Pitch = -0.2f };
            await Seconds(1.4f);
            await Shoot(folder, "yaman-e-3-rakip");

            SoldierCommand look = default;
            await Fresh(hide, 0f);
            look = s.Facing(s.At(8f) + Vector3.Up);
            match.Player.Scripted = look;
            await Seconds(0.4f);
            await Runners();
            match.Player.Scripted = look with { Skill2 = true };
            await Ticks(2);
            match.Player.Scripted = look;
            await Seconds(0.75f);
            await Shoot(folder, "yaman-r-1-ben");
            await Fresh(s.Home, s.Yaw);
            await Wear(match, foes[0], who, s.At(6f, -0.8f), back);
            await Foe(1, new SoldierCommand { Yaw = back + 0.2f });
            match.Player.Scripted = ahead;
            await Seconds(0.6f);
            await Shoot(folder, "yaman-r-3-rakip");

            await Fresh(s.Home, s.Yaw);
            await Wear(match, foes[1], CharacterKind.Ceri, s.At(6f, 1.4f), back);
            await Wear(match, foes[2], CharacterKind.Barlas, s.At(8f, -1.2f), back);
            await Use(s, 2, ahead);
            await Seconds(0.4f);
            await Shoot(folder, "yaman-t-1-ben");
            await Seconds(0.55f);
            await Shoot(folder, "yaman-t-2-ben");
            await Fresh(s.Home, s.Yaw);
            await Wear(match, foes[0], who, s.At(7f, -0.6f), back);
            await Foe(2, new SoldierCommand { Yaw = back });
            match.Player.Scripted = ahead;
            await Seconds(0.5f);
            await Shoot(folder, "yaman-t-3-rakip");
            await Seconds(0.5f);
            await Shoot(folder, "yaman-t-4-rakip");
        }
    }
}
