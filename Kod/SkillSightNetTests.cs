using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Gözcülük ağda: oda sahibi, bir arkadaş ve bir rakip konuk (Test/ag_testi.py yetenekgozcu). Rakibin yeri yalnız hakkı olana yollanır;
/// konuklar kendilerine gelen her görülme iletisini, çizilsin çizilmesin, sayar.
/// </summary>
public partial class Tests
{
    private async Task SightRoom()
    {
        GameSettings.PlayerName = Hosting ? "Kurucu" : "Konuk" + _args["sira"];
        GameSettings.Look = CharacterKind.Tolga;
        if (Hosting) await SightHost();
        else await SightGuest();
    }

    /// <summary>Konuğun gördükleri: gelen iletiler, kendi uyarısı, nesneler, çizilenler, etkiler, son ret.</summary>
    private sealed record GuestView(string Got, string At, float Seen, int Things, int Images, int Noises, float Slow, string Denied, int Traces, bool Listening);

    private async Task SightHost()
    {
        Check(await Net.HostAsync(false, new MatchSettings { TeamSize = 3, Mode = GameMode.TeamBattle }) is null, "oda kuruldu");
        _main.ShowRoom();
        Net.Begin();
        Match match = _main.Match!;
        Silence(match);
        Soldier me = match.LocalSoldier!;
        match.Player!.Scripted = default(SoldierCommand);
        await Until(() => !match.Frozen, 8f);
        GD.Print($"VERI oda {Net.RoomCode}");
        int asked = 0;
        async Task<string> Ask(int who, string op, string value = "")
        {
            int n = ++asked;
            Tell($"is{who}", $"{n}|{op}|{value}");
            return await Hear($"y{who}-{n}", 25f);
        }
        async Task<GuestView> See(int who)
        {
            string[] v = (await Ask(who, "gor")).Split('|');
            float F(string x) => float.Parse(x, CultureInfo.InvariantCulture);
            return new GuestView(v[0], v[1], F(v[2]), int.Parse(v[3]), int.Parse(v[4]), int.Parse(v[5]), F(v[6]), v[7], int.Parse(v[8]), v[9] == "True");
        }
        (Vector3 home, float yaw) = Clearing(match);
        var spots = new Scene(match, me, me, me, [], home, yaw);
        Vector3 At(float ahead, float side = 0f) => spots.At(ahead, side);
        float back = yaw + Mathf.Pi;
        Vector3 hide = BehindWall(spots);
        List<(int Peer, SkillKind Kind)> sent = [];
        int mine = 0;
        match.SeenSent += (peer, kind, _) => sent.Add((peer, kind));
        match.SeenShown += (_, _, _, _) => mine++;

        // Birinci konuk girer; ikinci, çıngırak yerdeyken ve TAN VAKTİ sürerken girer.
        await Hear("kapida1", 40f);
        await Hear("kapida2", 40f);
        Tell("gir1");
        await Hear("hazir1", 40f);
        Soldier runner = match.Soldiers.Last(x => x.Team != me.Team && match.HasBot(x));
        await Wear(match, me, CharacterKind.Tolga, home, yaw);
        me.Skill.Fill(charge: 100f, rested: true);
        await Tap(match, 1);
        await Until(() => match.Objects.Count == 1, 3f);
        await Wear(match, me, CharacterKind.Tolga, hide, 0f);
        me.Skill.Fill(charge: 100f, rested: true);
        Tell("gir2");
        await Until(() => Net.Members.Count == 3, 20f);
        await Tap(match, 2);
        async Task Pace(Func<bool> until, float limit)
        {
            for (float t = 0f; t < limit && !until(); t += 1f) await Walk(spots, runner, Gait.Run, At(13f, 1f), back, 54);
            Halt(runner);
        }
        await Pace(() => !me.Skill.Active(SkillSlot.Power) && me.Skill.Windup <= 0f, 9f);
        await Hear("hazir2", 40f);
        Soldier one = match.Soldiers.Single(x => x.DisplayName == "Konuk1"), two = match.Soldiers.Single(x => x.DisplayName == "Konuk2");
        Check(one.Team != two.Team, "bir konuk arkadaş, bir konuk rakip");
        (int friend, int enemy) = one.Team == me.Team ? (1, 2) : (2, 1);
        (Soldier mate, Soldier foe) = friend == 1 ? (one, two) : (two, one);
        int Peer(Soldier who) => match.Slots[who.Id].Peer;
        GuestView late = await See(2), early = await See(1);
        Check(late.Things == match.Objects.Count && early.Things == match.Objects.Count, $"sonradan giren çıngırağı görüyor ({late.Things})");
        Check((enemy == 1 ? early : late).Got.Length == 0, $"TAN VAKTİ sürerken rakip konuğa yer gelmedi; arkadaşa gelen: \"{(friend == 1 ? early : late).Got}\"");
        Check(mine >= 3, $"üç dalga oda sahibinde göründü ({mine})");
        foreach (SkillObject thing in match.Objects.ToArray()) match.BlastObjects(foe, foe.Team, thing.Place + Vector3.Up * 0.3f);

        // Oda sahibinin DÖRT GÖZ'ü: arkadaşa gider, rakibe gitmez
        async Task Settle(Soldier who, CharacterKind kind, Vector3 at, float turn)
        {
            await Wear(match, who, kind, at, turn);
            who.Skill.Fill(charge: 100f, rested: true);
        }
        await Settle(mate, CharacterKind.Tolga, hide, 0f);
        await Settle(foe, CharacterKind.Tolga, match.Map.SpawnsOf(foe.Team)[0], 0f);
        await Settle(me, CharacterKind.Tolga, hide, 0f);
        await Until(() => match.MayLook(me), 9f);
        await Seconds(0.6f);
        foreach (int who in new[] { 1, 2 }) await Ask(who, "sil");
        sent.Clear();
        mine = 0;
        SoldierCommand face = spots.Facing(At(8f) + Vector3.Up * 1.2f);
        await Walk(spots, runner, Gait.Run, At(13f), back, 8);
        match.Player.Scripted = face;
        await Ticks(2);
        match.Player.Scripted = face with { Skill1 = true };
        await Ticks(2);
        match.Player.Scripted = face;
        await Until(() => mine > 0, 1.5f);
        Vector3 place = runner.GlobalPosition;
        Halt(runner);
        await Seconds(0.5f);
        (GuestView friendly, GuestView hostile) = (await See(friend), await See(enemy));
        Check(mine == 1 && friendly.Got == "DortGoz" && friendly.Images == 1 && Unpack(friendly.At).DistanceTo(place) < 0.7f, $"DÖRT GÖZ: arkadaş konuk rakibi gördü ({friendly.Got}, {friendly.Images})");
        Check(hostile.Got.Length == 0 && hostile.Images == 0 && sent.Count == 1 && sent[0].Peer == Peer(mate), "rakip konuğa hiçbir yer yollanmadı");

        // Takım sınırı: arkadaşın hemen ardından basışı ret alır; süre dolunca kabul
        string denied = await Ask(friend, "bas", FormattableString.Invariant($"0;{face.Yaw};{face.Pitch}"));
        Check(denied == "False Resting" && mate.Skill.Rest(SkillSlot.One) == 0f, $"8 saniye dolmadan arkadaşın DÖRT GÖZ'ü ret, harcanmadı ({denied})");
        await Until(() => match.MayLook(me), 9f);
        await Seconds(0.3f);
        await Ask(friend, "sil");
        await Ask(enemy, "sil");
        // Koşan bu kez rakip konuk
        match.Teleport(runner, match.Map.SpawnsOf(runner.Team)[runner.Id], 0f); // Yolda durursa konuk ona çarpıp durur.
        await Settle(foe, CharacterKind.Tolga, At(13f), back);
        foe.EndProtection();
        await Seconds(0.8f);
        (mine, denied) = (0, "");
        sent.Clear();
        Task<string> run = Ask(enemy, "kos", FormattableString.Invariant($"{back};False;1.7"));
        await Until(() => Match.Noisy(foe), 5f); // "Koş" iletisi kaybolup gecikebilir.
        string took = await Ask(friend, "bas", FormattableString.Invariant($"0;{face.Yaw};{face.Pitch}"));
        await run;
        (friendly, hostile) = (await See(friend), await See(enemy));
        Check(took.StartsWith("True") && mine == 1 && friendly.Got == "DortGoz", $"arkadaşın DÖRT GÖZ'ü onu ve oda sahibini gösterdi ({took}; {mine}; {friendly.Got})");
        Check(hostile.Got.Length == 0 && hostile.Seen > 0f && friendly.Seen == 0f && sent.All(x => x.Peer == Peer(mate)), $"görülen konuk yalnız GÖRÜLDÜN uyarısını aldı ({hostile.Seen:0.0} sn)");

        // ÇINGIRAK: sessiz geçen konuk çaldırmaz, koşan çaldırır
        await Settle(mate, CharacterKind.Tolga, hide, 0f);
        match.Put(mate, SkillKind.Cingirak, At(6f), 0f);
        await Settle(foe, CharacterKind.Tolga, At(13f), back);
        await Seconds(0.8f);
        await Ask(friend, "sil");
        await Ask(enemy, "sil");
        mine = 0;
        await Ask(enemy, "kos", FormattableString.Invariant($"{back};True;2.2"));
        Check(match.Objects.Count == 1 && mine == 0 && foe.GlobalPosition.DistanceTo(At(6f)) < 6f, $"Shift'le geçen konuk çıngırağı çaldırmadı ({foe.GlobalPosition.DistanceTo(At(6f)):0.0} m)");
        await Settle(foe, CharacterKind.Tolga, At(13f), back);
        await Seconds(0.8f);
        await Ask(enemy, "kos", FormattableString.Invariant($"{back};False;0.9"));
        (friendly, hostile) = (await See(friend), await See(enemy));
        Check(match.Objects.Count == 0 && friendly is { Got: "Cingirak", Things: 0 } && mine == 1, "koşan çaldırdı: koyana ve takımına göründü, çıngırak herkeste kalktı");
        Check(hostile is { Got: "", Things: 0, Seen: > 0f }, "çaldıran konuk yer almadı, uyarısını aldı");

        // KULAK: yalnız dinleyene
        await Settle(mate, CharacterKind.Yaman, At(0f), yaw);
        await Settle(foe, CharacterKind.Tolga, At(13f), back);
        await Settle(me, CharacterKind.Yaman, hide, 0f);
        await Until(() => foe.Skill.Seen <= 0f, 3f);
        await Seconds(0.8f);
        await Ask(friend, "sil");
        await Ask(enemy, "sil");
        sent.Clear();
        mine = 0;
        run = Ask(enemy, "kos", FormattableString.Invariant($"{back};False;1.4"));
        await Until(() => Match.Noisy(foe), 5f);
        took = await Ask(friend, "bas", FormattableString.Invariant($"1;{yaw};0"));
        friendly = await See(friend);
        await run;
        hostile = await See(enemy);
        Check(took.StartsWith("True") && friendly.Got.StartsWith("Kulak") && friendly.Noises > 0 && friendly.Images == 0, $"KULAK: dinleyen konuk gürültünün yerini aldı ({friendly.Got})");
        Check(mine == 0 && hostile is { Got: "", Seen: 0f } && sent.Count > 0 && sent.All(x => x == (Peer(mate), SkillKind.Kulak)), "takımına ve rakibine gitmedi");
        await Settle(mate, CharacterKind.Yaman, At(0f), yaw);
        await Seconds(0.8f);
        await Ask(friend, "bas", FormattableString.Invariant($"1;{yaw};0"));
        await Ask(friend, "ates");
        friendly = await See(friend);
        Check(!mate.Skill.Active(SkillSlot.Two) && friendly is { Listening: false, Noises: 0 } && mate.Skill.Rest(SkillSlot.Two) > 15f, "ateş edince iki ekranda da bitti");

        // YANKI: rakibin haritasında sahte iz, arkadaşınkinde yok
        await Settle(mate, CharacterKind.Yaman, At(0f), yaw);
        await Seconds(0.8f);
        SoldierCommand toss = new Scene(match, mate, mate, mate, [], home, yaw).Facing(At(9f));
        await Ask(friend, "bas", FormattableString.Invariant($"0;{toss.Yaw};{toss.Pitch}"));
        await Seconds(0.5f);
        (friendly, hostile) = (await See(friend), await See(enemy));
        Check(match.Objects.Count == 1 && friendly is { Things: 1, Traces: 0 } && hostile is { Things: 1, Traces: 1 }, $"YANKI: sahte iz yalnız rakibin haritasında ({friendly.Traces}/{hostile.Traces})");

        // GÜMBÜRTÜ: konuk yavaşlar, basışı ret alır
        await Settle(foe, CharacterKind.Tolga, At(8f), back);
        foe.EndProtection();
        await Settle(me, CharacterKind.Yaman, At(1f), yaw);
        me.EndProtection();
        await Seconds(0.8f);
        await Tap(match, 2);
        await Until(() => foe.Skill.Slow > 0f, 2f);
        await Seconds(0.3f);
        hostile = await See(enemy);
        denied = await Ask(enemy, "bas", FormattableString.Invariant($"1;{back};0"));
        Check(hostile.Slow > 0f && denied == "False Locked", $"GÜMBÜRTÜ: konuk yavaşladı ve yetenek başlatamadı ({denied})");

        // KANAT açık konuk davulda fırlayamaz
        await Until(() => foe.Skill.Mute <= 0f, 5f);
        await Settle(foe, CharacterKind.Toygar, At(8f), back);
        foe.EndProtection();
        await Settle(me, CharacterKind.Yaman, At(1f), yaw);
        await Seconds(0.8f);
        denied = await Ask(enemy, "bas", FormattableString.Invariant($"2;{back};0"));
        await Until(() => foe.Skill.Active(SkillSlot.Power), 2f);
        await Tap(match, 2);
        await Until(() => foe.Skill.Mute > 0f, 2f);
        await Seconds(0.3f);
        Vector3 stood = foe.GlobalPosition;
        denied = await Ask(enemy, "bas", FormattableString.Invariant($"2;{back};0"));
        Check(denied == "True Locked" && foe.Skill.Dashes == SkillTable.Kanat.Dashes && foe.GlobalPosition.DistanceTo(stood) < 0.3f, $"GÜMBÜRTÜ: KANAT'ı açık konuk fırlayamadı ({denied}, {foe.Skill.Dashes} hak)");

        // SESSİZ AYAK'ta koşan TOYGAR konuk: dört gözcü yeteneği de onu bulmaz
        foreach (bool hush in new[] { false, true })
        {
            await Until(() => foe.Skill.Mute <= 0f && !foe.Skill.Active(SkillSlot.Power) && match.MayLook(me), 12f);
            foreach (SkillObject thing in match.Objects.ToArray()) match.BlastObjects(foe, foe.Team, thing.Place + Vector3.Up * 0.3f);
            await Settle(foe, CharacterKind.Toygar, At(14f), back);
            foe.EndProtection();
            await Settle(mate, CharacterKind.Yaman, At(0f), yaw);
            await Settle(me, CharacterKind.Tolga, hide, 0f);
            match.Put(mate, SkillKind.Cingirak, At(6f), 0f);
            await Seconds(0.8f);
            await Until(() => foe.Skill.Seen <= 0f, 4f);
            await Ask(friend, "sil");
            await Ask(enemy, "sil");
            sent.Clear();
            mine = 0;
            await Tap(match, 2); // TAN VAKTİ'nin ilk dalgası 0,8 saniye sonra
            run = Ask(enemy, "kos", FormattableString.Invariant($"{back};False;1.3;{(hush ? 1 : 0)}"));
            await Until(() => foe.HorizontalSpeed > 5f, 5f);
            bool quiet = foe.Hushed;
            took = await Ask(friend, "bas", FormattableString.Invariant($"1;{yaw};0"));
            quiet &= foe.Hushed || foe.HorizontalSpeed < 1f;
            await run;
            (friendly, hostile) = (await See(friend), await See(enemy));
            bool bell = match.Objects.Any(o => o.Kind == SkillKind.Cingirak);
            if (hush) Check(took.StartsWith("True") && quiet && mine == 0 && sent.Count == 0 && friendly.Got.Length == 0 && hostile is { Got: "", Seen: 0f } && bell, $"SESSİZ AYAK'ta koşan konuğu TAN VAKTİ, KULAK ve ÇINGIRAK bulmadı ({sent.Count} ileti, çıngırak {(bell ? "duruyor" : "çaldı")})");
            else Check(!quiet && mine > 0 && friendly.Got.Contains("Kulak") && hostile is { Got: "", Seen: > 0f } && !bell, $"aynı konuk yeteneksiz koşunca bulundu ({friendly.Got})");
        }
        await Until(() => match.MayLook(me) && !foe.Skill.Active(SkillSlot.Two) && !me.Skill.Active(SkillSlot.Power), 12f);
        foreach (SkillObject thing in match.Objects.ToArray()) match.BlastObjects(foe, foe.Team, thing.Place + Vector3.Up * 0.3f);
        await Settle(foe, CharacterKind.Toygar, At(14f), back);
        foe.EndProtection();
        await Settle(me, CharacterKind.Tolga, hide, 0f);
        await Seconds(0.8f);
        sent.Clear();
        mine = 0;
        run = Ask(enemy, "kos", FormattableString.Invariant($"{back};False;1.3;1"));
        await Until(() => foe.HorizontalSpeed > 5f, 5f);
        face = spots.Facing(At(9f) + Vector3.Up * 1.2f);
        match.Player.Scripted = face with { Skill1 = true };
        await Ticks(2);
        match.Player.Scripted = face;
        await Until(() => me.Skill.Active(SkillSlot.One), 0.5f);
        await Until(() => !me.Skill.Active(SkillSlot.One), 1f);
        bool ran = foe.Hushed && foe.HorizontalSpeed > 5f;
        await run;
        Check(ran && mine == 0 && sent.Count == 0 && me.Skill.Rest(SkillSlot.One) > 15f, "SESSİZ AYAK'ta koşan konuğu DÖRT GÖZ de bulmadı");

        // Bir iletide en çok 16 yer
        int seen = GD.VarToBytes(new Vector3[Match.MostSeen]).Length + GD.VarToBytes(new float[Match.MostSeen]).Length + 32;
        Check(match.FastSteps == 0 && Net.LargestPacket < 1150 && seen < 1150, $"hız aşımı yok; en büyük paket {Net.LargestPacket} bayt, en dolu görülme iletisi {seen} bayt");
        Tell("bitti");
        await Until(() => Net.Members.Count == 1, 10f);
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.5f);
    }

    private async Task SightGuest()
    {
        string who = _args["sira"];
        Check(await Net.JoinAsync(_args["adres"]) is null, "odaya bağlanıldı");
        Tell("kapida" + who);
        await Hear("gir" + who, 60f);
        if (who == "2") // Sonradan giren: çıkar ve maçın ortasında yeniden girer.
        {
            await Net.LeaveAsync();
            _main.ShowMenu();
            await Until(() => _main.Match is null, 5f);
            _heard.Clear();
            Check(await Net.JoinAsync(_args["adres"]) is null, "yeniden bağlanıldı");
        }
        await Until(() => _main.Match?.LocalSoldier is { Alive: true }, 20f);
        Match match = _main.Match!;
        Soldier me = match.LocalSoldier!;
        PlayerController player = match.Player!;
        player.Scripted = default(SoldierCommand);
        Refusal? denied = null;
        match.SkillDenied += (_, reason) => denied = reason;
        Minimap mini = Find<Minimap>(_main)!;
        await Ticks(3);
        Tell("hazir" + who);
        int done = 0;
        while (!_heard.ContainsKey("bitti"))
        {
            await Until(() => _heard.ContainsKey("bitti") || _heard.TryGetValue("is" + who, out string? word) && int.Parse(word.Split('|')[0]) > done, 60f);
            if (_heard.ContainsKey("bitti") || !_heard.TryGetValue("is" + who, out string? order)) break;
            string[] part = order.Split('|');
            done = int.Parse(part[0]);
            float[] v = part[1] == "bas" ? [.. part[2].Split(';').Select(x => float.Parse(x, CultureInfo.InvariantCulture))] : [];
            string answer = "";
            switch (part[1])
            {
                case "sil":
                    match.SeenGot.Clear();
                    break;
                case "gor":
                    answer = FormattableString.Invariant($"{string.Join(",", match.SeenGot.Select(x => x.Kind))}|{(match.SeenGot.Count > 0 ? Pack(match.SeenGot[^1].Places[0]) : "")}|{me.Skill.Seen}|{match.Objects.Count}|{match.Effects.Skill!.Images}|{match.Effects.Skill.Noises}|{me.Skill.Slow}|{denied}|{mini.Traces.Count()}|{me.Skill.Active(SkillSlot.Two)}");
                    break;
                case "kos":
                    string[] how = part[2].Split(';');
                    player.Scripted = new SoldierCommand { Yaw = float.Parse(how[0], CultureInfo.InvariantCulture), Silent = how[1] == "True" };
                    if (how.Length > 3 && how[3] == "1") // SESSİZ AYAK'la koşar.
                    {
                        player.Scripted = player.Scripted!.Value with { Skill2 = true };
                        await Ticks(2);
                        player.Scripted = player.Scripted!.Value with { Skill2 = false };
                    }
                    await Ticks(6); // Shift, yürümeden önce basılı.
                    player.Scripted = player.Scripted!.Value with { Move = new Vector2(0f, -1f) };
                    await Seconds(float.Parse(how[2], CultureInfo.InvariantCulture));
                    player.Scripted = player.Scripted!.Value with { Move = Vector2.Zero };
                    await Seconds(0.4f); // Son adımlar oda sahibine varsın.
                    break;
                case "bas":
                    denied = null;
                    int slot = (int)v[0];
                    var look = new SoldierCommand { Yaw = v[1], Pitch = v[2] };
                    player.Scripted = look;
                    await Ticks(4);
                    player.Scripted = look with { Skill1 = slot == 0, Skill2 = slot == 1, Skill3 = slot == 2 };
                    await Ticks(2);
                    player.Scripted = look;
                    await Seconds(0.8f);
                    answer = $"{me.Skill.Active((SkillSlot)slot) || me.Skill.Rest((SkillSlot)slot) > 0f} {(denied is { } reason ? reason : "yok")}";
                    break;
                case "ates":
                    player.Scripted = player.Scripted!.Value with { Fire = true };
                    await Ticks(3);
                    player.Scripted = player.Scripted!.Value with { Fire = false };
                    await Seconds(0.4f);
                    break;
            }
            Tell($"y{who}-{done}", answer);
        }
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.5f);
    }
}
