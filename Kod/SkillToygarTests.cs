using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// TOYGAR'ın denemeleri.
///   -- --test=yetenektoygar                      SEKİŞ, SESSİZ AYAK ve KANAT'ın kuralları, botları (yetenek denemesi de çağırır)
///   -- --test=yetenekfirlama [--harita=1] [--parca=0/4]   listedeki bütün haritalarda rastgele ve art arda fırlayış, eğik zıplama, kayma
///   -- --test=yetenektoygarresim --klasor=C:/... (pencereli)
///   -- --test=yetenektoygaroda --rol=…           konukta (Test/ag_testi.py yetenektoygaroda)
/// </summary>
public partial class Tests
{
    private const float DashEast = -Mathf.Pi / 2f;

    private async Task ToygarAll()
    {
        SpeedUp(4);
        GameSettings.Look = CharacterKind.Toygar;
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.TeamBattle, TeamSize = 3 }, captureMouse: false);
        Silence(match);
        Soldier me = match.LocalSoldier!;
        Soldier[] foes = [.. match.Soldiers.Where(s => s.Team != me.Team)];
        SkillState skill = me.Skill;
        List<(SkillSlot Slot, Refusal Reason)> denied = [];
        match.SkillDenied += (slot, reason) => denied.Add((slot, reason));
        match.Player!.Scripted = default(SoldierCommand);
        await Until(() => !match.Frozen, 10f);
        Vector3[] away = [.. match.Map.SpawnsOf(foes[0].Team)];
        foreach (Soldier s in match.Soldiers) if (s != me) await Wear(match, s, CharacterKind.Ceri, away[s.Id % away.Length]); // Şerit boş kalsın.

        async Task Put(Vector3 spot, float yaw = DashEast)
        {
            await Wear(match, me, CharacterKind.Toygar, spot, yaw);
            skill.Fill(charge: 0f, rested: true);
            match.Player!.Scripted = new SoldierCommand { Yaw = yaw };
            await Ticks(15);
            denied.Clear();
        }
        // Tuşa basar, fırlama bitene dek bekler; gidilen yolu, süresini ve bitince kalan hızı verir.
        async Task<(Vector3 Way, int Ticks, float After)> Leap(SoldierCommand cmd, int slot = 0)
        {
            Vector3 from = me.GlobalPosition;
            SoldierCommand press = cmd with { Skill1 = slot == 0, Skill3 = slot == 2 };
            match.Player!.Scripted = press;
            await Until(() => skill.Dash, 0.1f);
            match.Player.Scripted = cmd;
            int ticks = 0;
            for (; skill.Dash && ticks < 60; ticks++) await Ticks(1);
            return ((me.GlobalPosition - from) with { Y = 0f }, ticks, me.HorizontalSpeed);
        }
        var east = new SoldierCommand { Yaw = DashEast };

        // SEKİŞ yerde
        await Put(Open);
        var run = await Leap(east with { Move = new Vector2(0f, -1f) });
        Near(run.Way.X, SkillTable.Sekis.Ground, 0.15f, "SEKİŞ yerde");
        Check(Mathf.Abs(run.Way.Z) < 0.05f && run.Ticks is >= 14 and <= 16, $"dümdüz gider, çeyrek saniye sürer ({run.Ticks} adım)");
        Check(run.After <= me.FullPace + 0.01f, $"bitince kendi hızına iner ({run.After:0.0} m/sn)");
        await Tap(match, 0);
        Check(denied.LastOrDefault() == (SkillSlot.One, Refusal.Resting) && skill.Rest(SkillSlot.One) is > 10.5f and <= 12f, $"yeniden 12 saniyede dolar (kalan {skill.Rest(SkillSlot.One):0.0})");
        await Put(Open);
        Near((await Leap(east)).Way.X, SkillTable.Sekis.Ground, 0.15f, "tuşa basmadan bakılan yöne");
        await Put(Open + new Vector3(12f, 0f, 0f));
        Near((await Leap(east with { Move = new Vector2(0f, 1f) })).Way.X, -SkillTable.Sekis.Ground, 0.15f, "geri basarken geriye");

        // Havada
        await Put(Open);
        match.Player.Scripted = east with { Jump = true };
        await Ticks(12);
        Check(!me.IsOnFloor(), "havada");
        var air = await Leap(east);
        Near(air.Way.X, SkillTable.Sekis.Air, 0.2f, "SEKİŞ havada");
        await Put(Open);
        match.Player.Scripted = east with { Jump = true };
        await Ticks(10);
        skill.AirDashed = true;
        await Tap(match, 0);
        Check(denied.LastOrDefault() == (SkillSlot.One, Refusal.Locked) && skill.Rest(SkillSlot.One) == 0f, "havada bir kez; ret hakkı yemez");
        await Until(me.IsOnFloor, 3f);
        await Ticks(2);
        Check(!skill.AirDashed, "yere basınca havadaki hak yenilenir");

        // Kilitler
        await Put(Open);
        match.Player.Scripted = east with { Skill1 = true };
        await Until(() => skill.Dash, 0.1f);
        int shots = match.Shots, tick = 0, fired = 0, bomb = 0, blade = 0;
        match.Player.Scripted = east with { Fire = true };
        for (; tick < 80; tick++)
        {
            if (fired == 0 && match.Shots > shots) fired = tick;
            if (bomb == 0 && skill.MayThrow) bomb = tick;
            if (blade == 0 && skill.MayStab) blade = tick;
            await Ticks(1);
        }
        Check(fired is >= 16 and <= 22, $"atış kilidi 0,30 sn ({fired / 60f:0.00})");
        Check(bomb is >= 25 and <= 29 && blade is >= 58 and <= 62, $"bomba kilidi 0,45 sn, bıçak 1,0 sn ({bomb / 60f:0.00}, {blade / 60f:0.00})");

        // Tuş kilit sürerken basılı: bomba kilitten önce elden çıkmaz, bir kez atılır.
        foreach (int release in new[] { 6, 20, 40 })
        {
            await Put(Open);
            me.Belt.Refill();
            int thrown = match.Grenades.Thrown, threw = -1;
            match.Player.Scripted = east with { Skill1 = true };
            await Until(() => skill.Dash, 0.1f);
            for (tick = 0; tick < 90; tick++)
            {
                match.Player.Scripted = east with { Throw = tick < release };
                await Ticks(1);
                if (threw < 0 && match.Grenades.Thrown > thrown) threw = tick;
            }
            Check(threw >= 25 && match.Grenades.Thrown == thrown + 1, $"bomba tuşu {release} adım basılı: tek bomba, {threw / 60f:0.00} sn'de çıktı");
        }

        // Duvar, asker, yavaşlatma, zıplama ve kayma
        var ray = me.GetWorld3D().DirectSpaceState;
        Vector3 chest = Open + Vector3.Up * Soldier.CrouchHeight * 0.6f;
        float side = 0f;
        foreach (float way in new[] { 0f, Mathf.Pi, DashEast, -DashEast })
        {
            var hit = ray.IntersectRay(PhysicsRayQueryParameters3D.Create(chest, chest + new Basis(Vector3.Up, way) * Vector3.Forward * 30f, Layers.World));
            if (hit.Count > 0 && Mathf.Abs(hit["normal"].AsVector3().Y) < 0.1f) { side = way; chest = hit["position"].AsVector3(); break; }
        }
        Vector3 toWall = new Basis(Vector3.Up, side) * Vector3.Forward;
        await Put((chest - toWall * 2.2f) with { Y = Open.Y }, side);
        var wall = await Leap(new SoldierCommand { Yaw = side });
        Check(wall.Way.Length() is > 1f and < 2.2f && wall.Ticks < 14, $"duvarda durur ({wall.Way.Length():0.00} m, {wall.Ticks} adım)");
        await Until(() => !skill.Active(SkillSlot.One), 1f);
        skill.Fill(rested: true);
        skill.DashRest = 0f;
        denied.Clear();
        await Tap(match, 0);
        Check(denied.LastOrDefault() == (SkillSlot.One, Refusal.Nowhere) && skill.Rest(SkillSlot.One) == 0f, "duvara dayalıyken fırlamaz, hak gitmez");
        match.Teleport(foes[0], Open + new Vector3(3f, 0f, 0f), 0f);
        await Put(Open);
        var body = await Leap(east);
        Check(body.Way.X is > 1f and < 3f, $"askerin içinden geçmez ({body.Way.X:0.00} m)");
        match.Teleport(foes[0], match.Map.SpawnsOf(foes[0].Team)[0], 0f);
        await Put(Open);
        skill.Slow = 1f;
        await Tap(match, 0);
        Check(denied.LastOrDefault().Reason == Refusal.Locked, "yavaşlatılan fırlayamaz");
        await Put(Open);
        match.Player.Scripted = east with { Skill1 = true };
        await Until(() => skill.Dash, 0.1f);
        await Ticks(4);
        skill.Slow = 1f;
        await Ticks(2);
        Check(!skill.Dash && me.GlobalPosition.X - Open.X < 3f && me.HorizontalSpeed <= SkillTable.TopSpeed, "yavaşlatma süren fırlamayı keser");
        await Put(Open);
        bool rose = false;
        match.Player.Scripted = east with { Skill1 = true };
        await Until(() => skill.Dash, 0.1f);
        match.Player.Scripted = east with { Jump = true, Slide = true, Move = new Vector2(0f, -1f) };
        while (skill.Dash) { await Ticks(1); rose |= skill.Dash && (me.Sliding || me.GlobalPosition.Y > Open.Y + 0.3f); }
        Check(!rose, "fırlarken zıplanmaz, kayılmaz");

        // SESSİZ AYAK
        int steps = 0;
        void Step(Soldier who, AudioStream sound) { if (who == foes[0] && (Sounds.Steps.Any(t => t.Contains(sound)) || sound == Sounds.Land || sound == Sounds.LandSand || sound == Sounds.Jump)) steps++; }
        match.Effects.Sounded += Step;
        async Task<int> March(bool hush)
        {
            Soldier foe = foes[0];
            await Wear(match, foe, CharacterKind.Toygar, Open, DashEast);
            foe.Skill.Fill(rested: true);
            foe.Cmd = east with { Skill2 = hush };
            await Ticks(3);
            steps = 0;
            for (int i = 0; i < 170; i++)
            {
                foe.Cmd = east with { Move = new Vector2(0f, -1f), Jump = i is > 60 and < 65 };
                await Ticks(1);
                if (hush && i == 60) Check(foe.Skill.Active(SkillSlot.Two) && foe.Hushed && !foe.Skill.MayStab, "SESSİZ AYAK sürüyor, bıçak kapalı");
            }
            return steps;
        }
        int loud = await March(false), hushed = await March(true);
        Check(loud >= 5 && hushed == 0, $"koşan ve zıplayan rakip: normalde {loud} ses, SESSİZ AYAK'ta {hushed}");
        await Until(() => !foes[0].Skill.Active(SkillSlot.Two), 3f);
        float held = foes[0].Skill.BladeLock;
        Check(held is > 0.4f and <= 0.5f, $"bitince bıçak yarım saniye daha kapalı ({held:0.00})");
        match.Effects.Sounded -= Step;
        match.Teleport(foes[0], match.Map.SpawnsOf(foes[0].Team)[0], 0f);
        await Put(Open);
        await Tap(match, 1);
        Check(skill.Active(SkillSlot.Two), "R: SESSİZ AYAK");
        match.ApplyDamage(foes[0], me, 5f, false);
        Check(!skill.Active(SkillSlot.Two) && skill.Rest(SkillSlot.Two) > 19f, "vurulunca biter, bekleme başlar");
        await Put(Open);
        await Tap(match, 1);
        match.Player.Scripted = east with { Fire = true };
        await Ticks(4);
        Check(!skill.Active(SkillSlot.Two), "ateş edince biter");

        // KANAT
        await Put(Open);
        skill.Fill(charge: 100f, rested: true);
        await Tap(match, 2);
        Check(skill.Windup > 0f && skill.Dashes == 0, "T: KANAT hazırlanıyor");
        await Until(() => skill.Active(SkillSlot.Power), 2f);
        Check(skill is { Dashes: 3, Charge: 0f }, "KANAT açıldı, üç fırlama");
        int kanat = match.SkillUses[(int)SkillKind.Kanat];
        for (int i = 0; i < 3; i++)
        {
            var leap = await Leap(east, 2);
            Near(leap.Way.X, SkillTable.Sekis.Ground, 0.2f, $"KANAT {i + 1}. fırlama");
            denied.Clear();
            await Tap(match, i == 1 ? 0 : 2);
            Check(!skill.Dash && denied.Count == 1 && denied[0].Reason == (i == 2 ? Refusal.Empty : Refusal.Resting) && skill.Dashes == 2 - i, $"iki fırlama arası bir saniye, kalan hak {skill.Dashes}");
            match.Teleport(foes[1], foes[1].GlobalPosition, 0f);
            foes[1].EndProtection();
            match.ApplyDamage(me, foes[1], 300f, false);
            Check(skill.Dashes == 2 - i, "düşürmek hak vermez");
            await Until(() => skill.DashRest <= 0f, 2f);
        }
        Check(skill.Active(SkillSlot.Power) && match.SkillUses[(int)SkillKind.Kanat] == kanat, "üç fırlama tek kullanım sayılır, KANAT sürüyor");
        await Until(() => !skill.Active(SkillSlot.Power), 9f);
        Check(skill.Dashes == 0, "KANAT bitti");
        await Put(Open);
        skill.Fill(charge: 100f);
        await Tap(match, 2);
        await Until(() => skill.Active(SkillSlot.Power), 2f);
        match.Player.Scripted = east with { Skill3 = true };
        await Until(() => skill.Dash, 0.2f);
        match.ApplyDamage(me, me, 999f, false);
        Check(!skill.Dash && skill is { DashPace: 0f, Dashes: 0 } && !skill.Active(SkillSlot.Power), "fırlarken ölünce hepsi biter");
        match.Player.Scripted = default(SoldierCommand);

        // Botlar
        SpeedUp(8);
        match = _main.StartMatch(new MatchSettings { Mode = GameMode.TeamBattle, TeamSize = 4, Difficulty = Difficulty.Hard }, captureMouse: false);
        foreach (Soldier s in match.Soldiers) s.Look = CharacterKind.Toygar;
        match.Player!.Scripted = default(SoldierCommand);
        await Ticks(5);
        foreach (Soldier s in match.Soldiers)
        {
            match.Teleport(s, s.GlobalPosition, s.Cmd.Yaw);
            s.Skill.Fill(charge: 100f); // Maç, sekiz askerin yükü iki kez dolmadan biter; KANAT açan her bot da fırlamaz.
        }
        int Uses(SkillKind kind) => match.SkillUses[(int)kind];
        int flown = 0;
        Dictionary<Soldier, int> left = [];
        for (int i = 0; i < 400 * 60 && !(Uses(SkillKind.Sekis) > 2 && Uses(SkillKind.SessizAyak) > 2 && Uses(SkillKind.Kanat) > 1 && flown > 1); i++)
        {
            await Ticks(1);
            foreach (Soldier s in match.Soldiers)
            {
                if (s.Skill.Active(SkillSlot.Power) && s.Skill.Dashes < left.GetValueOrDefault(s)) flown++;
                left[s] = s.Skill.Dashes;
            }
        }
        Check(Uses(SkillKind.Sekis) > 2 && Uses(SkillKind.SessizAyak) > 2 && Uses(SkillKind.Kanat) > 1 && flown > 1,
            $"botlar kullanıyor: SEKİŞ {Uses(SkillKind.Sekis)}, SESSİZ AYAK {Uses(SkillKind.SessizAyak)}, KANAT {Uses(SkillKind.Kanat)} ({flown} fırlama)");
        SpeedUp(1);
    }

    // ---------------------------------------------------------------- Haritalar

    /// <summary>
    /// Listedeki her haritada her duruş yerinden: fırlayış yalnız ya da art arda, koşarken, havada, eğik zıplarken ve kayarken. Kimse duvardan geçmez,
    /// haritadan çıkmaz, zeminden düşmez. Aynı hareketler fırlamadan da koşar: çatıya ya da kapalı yere yalnız fırlayanın varması hatadır.
    /// </summary>
    private async Task DashEverywhere()
    {
        int only = int.Parse(_args.GetValueOrDefault("harita", "-1")), seed = int.Parse(_args.GetValueOrDefault("tohum", "1"));
        for (int index = 0; index < Maps.All.Length; index++)
        {
            if (only >= 0 && index != only) continue;
            Check(await _main.OpenMapAsync(index), $"{Maps.Of(index).Name} yüklendi");
            Maps.Default = index;
            await Until(() => NavigationServer3D.MapGetIterationId(_main.Map.NavigationMap) > 1, 10f);
            SpeedUp(20);
            Match match = _main.StartMatch(new MatchSettings { TeamSize = 8, Map = index, Mode = GameMode.TeamBattle, TimeLimit = 1e6f }, captureMouse: false);
            Silence(match);
            await Until(() => !match.Frozen, 5f);
            foreach (Soldier s in match.Soldiers) s.Look = CharacterKind.Toygar;
            float roof = match.Map.Plan.Top + 0.1f;
            List<Vector3> places = [.. Share(Stands(match, 2f)).Where(p => p.Y < roof)];
            var closed = new Dictionary<bool, List<Vector3>> { [false] = [], [true] = [] }; // Çatıda ya da yolla varılmayan yerde bitenler
            var bad = new Dictionary<string, List<string>>();
            int leaps = 0, airborne = 0, chained = 0;
            var refused = new Dictionary<string, int>();
            float longest = 0f, plainest = 0f;
            var space = match.GetWorld3D().DirectSpaceState;
            void Wrong(string what, Vector3 at, string more = "")
            {
                if (!bad.TryGetValue(what, out var list)) bad[what] = list = [];
                list.Add($"({at.X:0.0},{at.Y:0.0},{at.Z:0.0}){more}");
            }
            for (int from = 0; from < places.Count; from += match.Soldiers.Count)
            for (int round = 0; round < 8; round++) // İki kez fırlayarak, altı kez fırlamadan
            {
                bool dash = round < 2;
                Vector3[] group = [.. places.Skip(from).Take(match.Soldiers.Count)];
                var random = new Random((seed * 8 + round) * 7919 + from);
                var plan = group.Select(_ => (Yaw: random.NextSingle() * Mathf.Tau, Turn: (random.NextSingle() - 0.5f) * 0.08f, Style: random.Next(6), Phase: random.Next(30))).ToArray();
                for (int i = 0; i < match.Soldiers.Count; i++)
                    match.Teleport(match.Soldiers[i], i < group.Length ? group[i] : match.Map.SpawnsOf(Team.Blue)[0], i < group.Length ? plan[i].Yaw : 0f);
                Vector3[] last = [.. match.Soldiers.Select(s => s.GlobalPosition)], start = [.. last];
                var was = new bool[group.Length];
                var lost = new bool[group.Length];
                for (int tick = 0; tick < 260; tick++)
                {
                    for (int i = 0; i < group.Length; i++)
                    {
                        Soldier s = match.Soldiers[i];
                        var (yaw, turn, style, phase) = plan[i];
                        int beat = (tick + phase) % 65;
                        SkillState skill = s.Skill;
                        if (dash && beat == 0) skill.Fill(charge: 100f, rested: true); // KANAT'ın bir saniyelik arası kalır.
                        bool jump = style is 1 or 3 or 5 && beat is > 8 and < 14, crouch = style is 2 or 3 && beat > 11, slide = style is 4 or 5 && beat is > 2 and < 6;
                        bool key = dash && beat == (style is 1 or 3 or 5 ? 22 : 12);
                        var cmd = new SoldierCommand
                        {
                            Yaw = yaw + turn * tick, Move = tick % 130 < 100 ? new Vector2(style == 2 ? 0.7f : 0f, -1f).Normalized() : new Vector2(1f, 0f),
                            Jump = jump, Crouch = crouch, Slide = slide, Skill1 = key && !skill.Active(SkillSlot.Power), Skill3 = dash && (tick == 1 && style % 2 == 0 || key && skill.Active(SkillSlot.Power)),
                        };
                        if (s.IsLocal) match.Player!.Scripted = cmd;
                        else s.Cmd = cmd;
                        if (key) { string why = $"{skill.Judge(cmd.Skill1 ? SkillSlot.One : SkillSlot.Power)}"; refused[why] = refused.GetValueOrDefault(why) + 1; }
                    }
                    await Ticks(1);
                    for (int i = 0; i < group.Length; i++)
                    {
                        Soldier s = match.Soldiers[i];
                        if (lost[i] || !s.Alive) continue;
                        Vector3 p = s.GlobalPosition;
                        if (s.Skill.Dash && !was[i])
                        {
                            leaps++;
                            if (!s.IsOnFloor()) airborne++;
                            if (s.Skill.Active(SkillSlot.Power)) chained++;
                        }
                        was[i] = s.Skill.Dash;
                        string? what = !p.IsFinite() ? "sayı bozuldu" : p.Y < -0.4f ? "zeminden düştü"
                            : Mathf.Abs(p.X) > match.Map.HalfX || Mathf.Abs(p.Z) > match.Map.HalfZ ? "haritadan çıktı" : null;
                        if (what is null && Under(s) > roof)
                        {
                            closed[dash].Add(p);
                            lost[i] = true;
                            continue;
                        }
                        Vector3 up = Vector3.Up * Soldier.CrouchHeight * 0.5f, step = p - last[i];
                        if (dash) longest = Mathf.Max(longest, new Vector2(step.X, step.Z).Length());
                        else plainest = Mathf.Max(plainest, new Vector2(step.X, step.Z).Length());
                        if (what is null && step.LengthSquared() > 0.0001f && space.IntersectRay(PhysicsRayQueryParameters3D.Create(last[i] + up, p + up, Layers.World)).Count > 0) what = "duvardan geçti";
                        last[i] = p;
                        if (what is null) continue;
                        lost[i] = true;
                        Wrong(what + (dash ? "" : " (fırlamadan)"), start[i], $" biçim {plan[i].Style}, ({p.X:0.0},{p.Y:0.0},{p.Z:0.0}) altı {Under(s):0.0}, {tick}. adım");
                    }
                }
                for (int i = 0; i < group.Length; i++)
                {
                    Soldier s = match.Soldiers[i];
                    if (!lost[i] && s.Alive && s.IsOnFloor() && !Reachable(match.Map, s.GlobalPosition + Vector3.Up * 0.06f)) closed[dash].Add(s.GlobalPosition);
                }
            }
            GD.Print($"  {Maps.Of(index).Name}: {places.Count} yer, {leaps} fırlama ({airborne} havada, {chained} KANAT'ta), bir adımda en çok {longest:0.00} m (fırlamadan {plainest:0.00}); çatıda ya da kapalı yerde biten: fırlayarak {closed[true].Count}, fırlamadan {closed[false].Count}");
            GD.Print("  basış: " + string.Join(", ", refused.Select(p => $"{(p.Key == "" ? "uygun" : p.Key)} {p.Value}")));
            foreach ((string what, List<string> where) in bad) Check(false, $"{what}: {where.Count} kez, {string.Join(" ", where.Take(8))}");
            // Fırlamadan da çıkılan sandık ve siper üstleri haritanın kendi işidir; yalnız fırlayanın vardığı yer hatadır.
            Vector3[] fresh = [.. closed[true].Where(p => !closed[false].Any(q => q.DistanceTo(p) < 5f))];
            // Rastgele koşu her sandığın üstüne uğramaz: kalan yerlere çevresinden, fırlamadan, bilerek yürünüp zıplanır.
            var unknown = new List<Vector3>();
            List<Vector3> starts = [.. places, .. closed[false].Where(p => p.Y < roof)]; // Fırlamadan varılmış yer de başlangıçtır.
            foreach (Vector3 goal in fresh) if (!await Climb(match, goal, starts)) unknown.Add(goal);
            GD.Print("  fırlamadan bilerek denenen: " + string.Join(" ", fresh.Select(p => $"({p.X:0.0},{p.Y:0.0},{p.Z:0.0}) {(unknown.Contains(p) ? "varılmadı" : "varıldı")}")));
            Check(!match.Over && places.Count > 20 && leaps > places.Count && airborne > 0 && chained > 0, "yer ve fırlama bulundu, maç sonuna dek sürdü");
            Check(bad.Count == 0, $"{Maps.Of(index).Name}: kimse duvardan geçmedi, düşmedi, haritadan çıkmadı");
            Check(unknown.Count == 0, $"{Maps.Of(index).Name}: fırlayış, koşup zıplayarak varılmayan bir yere çıkarmadı {string.Join(" ", unknown.Select(p => $"({p.X:0.0},{p.Y:0.0},{p.Z:0.0})"))}");
            SpeedUp(1);
        }
    }

    /// <summary>Bu yere yakınındaki yerlerden koşup eğik zıplayarak, fırlamadan varılıyor mu?</summary>
    private async Task<bool> Climb(Match match, Vector3 goal, List<Vector3> places)
    {
        Vector3[] near = [.. places.Where(p => p.DistanceTo(goal) > 0.5f).OrderBy(p => p.DistanceTo(goal)).Take(48)];
        var random = new Random(5);
        for (int round = 0; round < 24; round++)
        {
            Vector3[] group = [.. near.Skip(round % 3 * 16).Take(match.Soldiers.Count)];
            for (int i = 0; i < group.Length; i++) match.Teleport(match.Soldiers[i], group[i], 0f);
            int[] beat = [.. group.Select(_ => random.Next(40))];
            float[] off = [.. group.Select(_ => (random.NextSingle() - 0.5f) * 0.9f)];
            for (int tick = 0; tick < 240; tick++)
            {
                for (int i = 0; i < group.Length; i++)
                {
                    Soldier s = match.Soldiers[i];
                    Vector3 to = goal - s.GlobalPosition, next = to;
                    if (s.Alive && s.IsOnFloor() && new Vector2(to.X, to.Z).Length() < 0.9f && Mathf.Abs(to.Y) < 0.35f) return true;
                    if (to.Length() > 3f) // Uzaktan yolu izler, yakından doğruca zıplar.
                    {
                        Vector3[] path = NavigationServer3D.MapGetPath(match.Map.NavigationMap, s.GlobalPosition, goal, true);
                        if (path.FirstOrDefault(p => new Vector2(p.X - s.GlobalPosition.X, p.Z - s.GlobalPosition.Z).Length() > 0.7f) is var turn && turn != default) next = turn - s.GlobalPosition;
                    }
                    int now = (tick + beat[i]) % 40;
                    var cmd = new SoldierCommand { Yaw = Mathf.Atan2(-next.X, -next.Z) + (tick < 120 ? off[i] : 0f), Move = new Vector2(0f, -1f), Jump = now < 4, Crouch = now is > 5 and < 30 };
                    if (s.IsLocal) match.Player!.Scripted = cmd;
                    else s.Cmd = cmd;
                }
                await Ticks(1);
            }
        }
        return false;
    }

    // ---------------------------------------------------------------- Resimler

    private async Task ToygarPictures()
    {
        string folder = _args.GetValueOrDefault("klasor", "");
        GameSettings.Look = CharacterKind.Toygar;
        Hud.ForgetCounters();
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.TeamBattle, TeamSize = 4 }, captureMouse: false);
        Silence(match);
        Soldier me = match.LocalSoldier!, foe = match.Soldiers.First(s => s.Team != me.Team);
        await Until(() => !match.Frozen, 10f);
        Hud hud = FindHud();
        SkillState skill = me.Skill;
        var ahead = new SoldierCommand { Yaw = DashEast, Move = new Vector2(0f, -1f) };
        IReadOnlyList<Vector3> away = match.Map.SpawnsOf(foe.Team);
        foreach (Soldier s in match.Soldiers) if (s != me && s != foe) match.Teleport(s, away[s.Id % away.Count], 0f); // Görüntüye girmesinler.
        match.Teleport(me, Open, DashEast);
        match.Player!.Scripted = new SoldierCommand { Yaw = DashEast };
        async Task Look(string name)
        {
            Inside(hud, name);
            await Shoot(folder, name);
        }
        // Rakip önümde, enine geçer.
        async Task Stand(float far, float side, float yaw)
        {
            await Wear(match, foe, CharacterKind.Toygar, Open + new Vector3(far, 0f, side), yaw);
            foe.Skill.Fill(charge: 100f, rested: true);
            foe.Cmd = new SoldierCommand { Yaw = yaw };
            await Seconds(0.5f);
        }
        async Task Key(int slot, SoldierCommand cmd)
        {
            foe.Cmd = cmd with { Skill1 = slot == 0, Skill2 = slot == 1, Skill3 = slot == 2 };
            await Ticks(2);
            foe.Cmd = cmd;
        }
        await Stand(3.2f, -0.5f, DashEast);
        await Look("1-rakip-kemer");
        await Stand(6f, -2.2f, Mathf.Pi);
        await Key(0, foe.Cmd);
        await Ticks(9);
        await Look("2-rakip-sekis");
        await Ticks(12);
        Check(match.Effects.Skill!.Trails >= 1, "fırlayışın izi görünüyor");
        await Look("3-rakip-iz");
        await Stand(8.5f, -0.6f, -DashEast);
        await Key(0, foe.Cmd);
        await Ticks(8);
        await Look("4-rakip-ustume");
        await Stand(3.2f, -0.7f, DashEast + 0.1f);
        await Key(1, foe.Cmd with { Move = new Vector2(0f, -1f) });
        await Ticks(20);
        await Look("5-rakip-sessiz");
        await Stand(3.8f, -0.7f, DashEast + 0.3f);
        await Key(2, foe.Cmd);
        await Ticks(30);
        await Look("6-rakip-kanat-hazir");
        await Until(() => foe.Skill.Active(SkillSlot.Power), 2f);
        await Ticks(6);
        await Look("7-rakip-kanat");
        foe.Cmd = foe.Cmd with { Yaw = Mathf.Pi };
        await Ticks(20);
        await Key(2, foe.Cmd);
        await Ticks(12);
        await Look("8-rakip-kanat-firlama");
        match.Teleport(foe, match.Map.SpawnsOf(foe.Team)[0], 0f);
        match.Teleport(me, Open, DashEast);
        skill.Fill(charge: 100f, rested: true);
        await Seconds(0.5f);
        match.Player.Scripted = ahead with { Skill1 = true };
        await Ticks(9);
        await Look("9-ben-sekis");
        match.Player.Scripted = new SoldierCommand { Yaw = DashEast };
        await Seconds(0.8f);
        await Tap(match, 1);
        await Seconds(0.4f);
        await Look("10-ben-sessiz");
        await Tap(match, 2);
        await Until(() => skill.Active(SkillSlot.Power), 2f);
        await Seconds(0.3f);
        await Tap(match, 2);
        await Seconds(0.5f);
        Check(skill is { Dashes: 2 }, "T hücresinde iki fırlama kaldı");
        await Look("11-ben-kanat");
    }

    // ---------------------------------------------------------------- Ağda

    private static bool IsBodySound(AudioStream sound) => Sounds.Steps.Any(t => t.Contains(sound)) || sound == Sounds.Land || sound == Sounds.LandSand || sound == Sounds.Jump || sound == Sounds.Slide;

    private async Task ToygarRoom()
    {
        GameSettings.PlayerName = Hosting ? "Kurucu" : "Konuk";
        GameSettings.Look = CharacterKind.Toygar;
        if (Hosting) await ToygarHost();
        else await ToygarGuest();
    }

    private async Task ToygarHost()
    {
        Check(await Net.HostAsync(false, new MatchSettings { TeamSize = 4, Mode = GameMode.TeamBattle }) is null, "oda kuruldu");
        _main.ShowRoom();
        Net.Begin();
        Match match = _main.Match!;
        Silence(match);
        Soldier me = match.LocalSoldier!;
        match.Player!.Scripted = default(SoldierCommand);
        await Until(() => !match.Frozen, 8f);
        GD.Print($"VERI oda {Net.RoomCode}");
        async Task<string> Ask(string word, string value = "")
        {
            _heard.Remove(word + "-yanit");
            Tell(word, value);
            return await Hear(word + "-yanit", 40f);
        }

        // Geç giren konuk süren KANAT'ı görür
        await Hear("kapida", 40f);
        me.Skill.Fill(charge: 100f, rested: true);
        await Tap(match, 2);
        await Until(() => me.Skill.Active(SkillSlot.Power), 3f);
        Tell("gir");
        await Hear("hazir", 40f);
        Soldier guest = match.Soldiers.Single(s => s.DisplayName == "Konuk");
        Check(me.Skill.Active(SkillSlot.Power), $"konuk girince KANAT sürüyor ({me.Skill.Left(SkillSlot.Power):0.0} sn)");
        Check(await Ask("kanat-goruyor") == "True", "geç giren konuk süren KANAT'ı görüyor");
        guest.Look = CharacterKind.Toygar;
        match.Teleport(me, Open + new Vector3(4f, 0f, 1.6f), DashEast);
        IReadOnlyList<Vector3> away = match.Map.SpawnsOf(Team.Red);
        foreach (Soldier s in match.Soldiers) if (s != me && s != guest) match.Teleport(s, away[s.Id % away.Count], 0f); // Şerit boş kalsın.

        async Task Ready(float charge = 0f)
        {
            match.Teleport(guest, Open, DashEast);
            guest.EndProtection();
            guest.Skill.Fill(charge: charge, rested: true);
            await Seconds(0.7f);
        }
        int Refused(Refusal reason) => match.Refused[(int)reason];
        int Uses(SkillKind kind) => match.SkillUses[(int)kind];

        // Fırlama, hemen ardından atış ve bomba
        int uses = Uses(SkillKind.Sekis), locked = Refused(Refusal.Locked), place = Refused(Refusal.Place), rejected = match.Grenades.Rejected, thrown = match.Grenades.Thrown;
        const int rounds = 6;
        int shown = 0;
        for (int i = 0; i < rounds; i++)
        {
            await Ready();
            Vector3 from = guest.GlobalPosition;
            int shots = match.Shots;
            Task<string> asked = Ask("sekis", i % 2 == 0 ? "atis" : "bomba");
            bool lit = false;
            for (int t = 0; t < 600 && !asked.IsCompleted; t++) { await Ticks(1); lit |= guest.Skill.Dash; }
            string far = await asked;
            await Seconds(0.4f);
            float way = guest.GlobalPosition.X - from.X;
            if (lit && way is > 4.9f and < 5.9f && far == "5,0") shown++; // Bitince kalan koşu hızıyla yarım metre daha gider.
            if (i % 2 == 0) Check(match.Shots > shots, $"fırlamadan hemen sonraki atış kabul edildi ({way:0.0} m, konukta {far})");
        }
        Check(Uses(SkillKind.Sekis) == uses + rounds && shown == rounds, $"{rounds} SEKİŞ kabul edildi, iki ekranda da 5 m ({shown})");
        Check(match.Grenades.Thrown == thrown + rounds / 2 && match.Grenades.Rejected == rejected, $"fırlamadan sonraki bombalar kabul edildi ({match.Grenades.Thrown - thrown})");
        Check(Refused(Refusal.Locked) == locked && Refused(Refusal.Place) == place, "dürüst konuğun atışı kilitten ve yerden ret almadı");

        // Hile: kilitliyken atış, bıçak ve bomba
        await Ready();
        await Ask("kilit-hilesi");
        await Seconds(0.4f);
        Check(Refused(Refusal.Locked) == locked + 1 && match.Grenades.Rejected == rejected + 1, $"kilitli sürede uydurulan bıçak ve bomba geri çevrildi ({Refused(Refusal.Locked) - locked}, {match.Grenades.Rejected - rejected})");

        // Ret: konuk hazır sanıyor
        await Ready();
        await Ask("sekis", "");
        await Seconds(0.3f);
        int resting = Refused(Refusal.Resting);
        string answer = await Ask("ret");
        Check(Refused(Refusal.Resting) == resting + 1 && answer == "Resting durdu", $"dolmamış SEKİŞ geri çevrildi, konukta durdu ({answer})");

        // KANAT: art arda üç fırlama
        await Ready(100f);
        await Seconds(0.4f);
        uses = Uses(SkillKind.Kanat);
        answer = await Ask("kanat");
        Check(answer == "3 True" && guest.Skill.Dashes == 0 && guest.Skill.Active(SkillSlot.Power) && Uses(SkillKind.Kanat) == uses + 1, $"konuk KANAT: üç fırlama, dördüncüsü yok, etki sürüyor ({answer}, {guest.Skill.Dashes})");
        int empty = Refused(Refusal.Empty);
        answer = await Ask("kanat-hilesi");
        await Seconds(0.3f);
        Check(Refused(Refusal.Empty) == empty + 1 && answer == "True" && guest.Skill.Active(SkillSlot.Power), "hakkı biten KANAT'ta fırlama ret, KANAT iki ekranda da sürüyor");
        await Seconds(2f);
        Check(match.FastSteps == 0, $"hız sayacı gerçek fırlamaları saymadı ({match.FastSteps})");

        // SESSİZ AYAK: iki yönde de rakip duymaz; aynı koşu yeteneksiz duyulur
        await Until(() => !guest.Skill.Active(SkillSlot.Power), 9f);
        int heard = 0;
        void Listen(Soldier who, AudioStream sound) { if (who == guest && IsBodySound(sound)) heard++; }
        match.Effects.Sounded += Listen;
        async Task<int> March(bool hush)
        {
            await Ready();
            heard = 0;
            await Ask("kos", hush ? "sessiz" : "");
            int count = heard;
            await Seconds(0.3f);
            return count;
        }
        int loud = await March(false), silent = await March(true);
        Check(loud >= 5 && silent == 0, $"oda sahibi konuğu dinliyor: koşu, zıplama ve iniş normalde {loud} ses, SESSİZ AYAK'ta {silent}");
        match.Effects.Sounded -= Listen;
        match.Teleport(guest, Open + new Vector3(4f, 0f, 1.6f), DashEast);
        async Task<string> Mine(bool hush)
        {
            match.Teleport(me, Open, DashEast);
            me.EndProtection();
            me.Skill.Fill(rested: true);
            await Seconds(0.6f);
            await Ask("dinle");
            await March3s(match, me, hush);
            await Seconds(0.3f);
            return await Ask("kac");
        }
        string far1 = await Mine(false), far2 = await Mine(true);
        Check(int.Parse(far1) >= 5 && far2 == "0", $"konuk oda sahibini dinliyor: normalde {far1} ses, SESSİZ AYAK'ta {far2}");
        match.Teleport(me, Open + new Vector3(4f, 0f, 1.6f), DashEast);

        // Saldırı bitirir
        await Ready();
        await Ask("sessiz-atis");
        await Seconds(0.3f);
        Check(!guest.Skill.Active(SkillSlot.Two) && guest.Skill.Rest(SkillSlot.Two) > 15f, "konuk ateş edince SESSİZ AYAK bitti");

        // Uydurma hız
        await Ready();
        Check(match.FastSteps == 0, "buraya dek hız aşımı yok");
        await Ask("hizli");
        await Seconds(2.5f);
        Check(match.FastSteps > 0, $"yeteneksiz 20 m/sn sayıldı ({match.FastSteps})");
        int fast = match.FastSteps;
        await Ready();
        await Ask("hizli", "sekis");
        await Seconds(2.5f);
        Check(match.FastSteps > fast, $"bir SEKİŞ'in arkasına saklanan hız da sayıldı ({match.FastSteps - fast})");
        GD.Print($"  geri çevirmeler: {Reasons(match.Refused)}; en büyük paket {Net.LargestPacket}");
        Tell("bitti");
        await Until(() => Net.Members.Count == 1, 10f);
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.5f);
    }

    /// <summary>Üç saniyelik koşu, ortasında bir zıplama; istenirse SESSİZ AYAK'la.</summary>
    private async Task March3s(Match match, Soldier me, bool hush)
    {
        var east = new SoldierCommand { Yaw = DashEast };
        if (hush) await Tap(match, 1);
        for (int i = 0; i < 168; i++)
        {
            match.Player!.Scripted = east with { Move = new Vector2(0f, -1f), Jump = i is > 50 and < 55 };
            await Ticks(1);
        }
        match.Player!.Scripted = east;
        if (hush) Check(me.Skill.Active(SkillSlot.Two), "koşu boyunca SESSİZ AYAK sürdü");
    }

    private async Task ToygarGuest()
    {
        Check(await Net.JoinAsync(_args["adres"]) is null, "odaya bağlanıldı");
        Tell("kapida");
        await Hear("gir", 20f);
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Until(() => _main.Match is null, 5f);
        _heard.Clear();
        Check(await Net.JoinAsync(_args["adres"]) is null, "yeniden bağlanıldı");
        await Until(() => _main.Match?.LocalSoldier is { Alive: true }, 20f);
        Match match = _main.Match!;
        Soldier me = match.LocalSoldier!, host = match.Soldiers.Single(s => s.DisplayName == "Kurucu");
        var east = new SoldierCommand { Yaw = DashEast };
        match.Player!.Scripted = east;
        Refusal? denied = null;
        match.SkillDenied += (_, reason) => denied = reason;
        await Until(() => host.Skill.Shown != SkillBits.None, 2f);
        bool wings = host.Skill.Active(SkillSlot.Power);
        Tell("hazir");
        SkillState skill = me.Skill;
        int heard = 0;
        match.Effects.Sounded += (who, sound) => { if (who == host && IsBodySound(sound)) heard++; };

        async Task Leap(int slot)
        {
            match.Player.Scripted = east with { Skill1 = slot == 0, Skill3 = slot == 2 };
            await Until(() => skill.Dash, 0.15f);
            match.Player.Scripted = east;
        }
        // Oda sahibinin sorduğu sırayla değil, geldikçe yanıtlanır.
        while (true)
        {
            string? word = null;
            await Until(() => (word = _heard.Keys.FirstOrDefault(k => !k.EndsWith("-yanit"))) is not null, 60f);
            if (word is null) throw new TimeoutException("oda sahibi sustu");
            string value = _heard[word], answer = "";
            _heard.Remove(word);
            if (word == "bitti") break;
            Vector3 from = me.GlobalPosition;
            switch (word)
            {
                case "kanat-goruyor": answer = $"{wings}"; break;
                case "sekis":
                    await Leap(0);
                    if (value == "atis") match.Player.Scripted = east with { Fire = true }; // Kilit biter bitmez çıkar.
                    if (value == "bomba") match.Player.Scripted = east with { Throw = true };
                    await Until(() => !skill.Dash, 1f);
                    answer = (me.GlobalPosition.X - from.X).ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));
                    await Ticks(8);
                    if (value == "bomba") await Until(() => skill.MayThrow, 1f);
                    if (value == "bomba") await Ticks(20);
                    match.Player.Scripted = east;
                    await Ticks(20);
                    break;
                case "kilit-hilesi":
                    await Leap(0);
                    Net.SendThrow(0, 9999, me.EyePosition, Vector3.Right * GrenadeRules.Speed);
                    Net.SendShot(new ShotInfo(me, me.EyePosition, me.EyePosition + Vector3.Right, Vector3.Zero, null, false, WeaponKind.Knife), -1, false);
                    await Ticks(20);
                    break;
                case "ret":
                    denied = null;
                    for (int i = 0; i < 20 && !skill.Dash; i++) // Araya giren paket beklemeyi yine yazar.
                    {
                        skill.Fill(rested: true);
                        skill.DashRest = 0f;
                        match.Player.Scripted = east with { Skill1 = true };
                        await Ticks(2);
                        match.Player.Scripted = east;
                        if (!skill.Dash) await Ticks(2);
                    }
                    denied = null;
                    await Until(() => denied is not null, 2f);
                    answer = $"{denied} {(!skill.Dash && !skill.Active(SkillSlot.One) ? "durdu" : "sürüyor")}";
                    break;
                case "kanat":
                    await Tap(match, 2);
                    await Until(() => skill.Active(SkillSlot.Power), 2f);
                    int flown = 0;
                    for (int i = 0; i < 4; i++)
                    {
                        await Until(() => skill.DashRest <= 0f, 2f);
                        Vector3 at = me.GlobalPosition;
                        await Leap(2);
                        await Until(() => !skill.Dash, 1f);
                        if (me.GlobalPosition.X - at.X > 4.5f) flown++;
                    }
                    await Seconds(0.3f);
                    answer = $"{flown} {skill.Active(SkillSlot.Power)}";
                    break;
                case "kanat-hilesi":
                    Net.AskSkill(skill.NextRequest(), me.Life, SkillSlot.Power, Vector2.Zero);
                    await Seconds(0.5f);
                    answer = $"{skill.Active(SkillSlot.Power)}";
                    break;
                case "kos": await March3s(match, me, value == "sessiz"); break;
                case "dinle": heard = 0; break;
                case "kac": answer = $"{heard}"; break;
                case "sessiz-atis":
                    await Tap(match, 1);
                    Check(skill.Active(SkillSlot.Two), "SESSİZ AYAK konukta başladı");
                    await Ticks(20);
                    match.Player.Scripted = east with { Fire = true };
                    await Ticks(5);
                    match.Player.Scripted = east;
                    Check(!skill.Active(SkillSlot.Two), "ateş edince konukta da hemen bitti");
                    break;
                case "hizli":
                    if (value == "sekis") await Leap(0);
                    for (int i = 0; i < 90; i++) // 20 m/sn; ileri geri, şeridin içinde
                    {
                        float x = Mathf.PingPong(i / 60f * 20f, 20f);
                        me.GlobalPosition = Open + new Vector3(x, 0f, 0f);
                        await Ticks(1);
                    }
                    me.GlobalPosition = Open;
                    break;
            }
            Tell(word + "-yanit", answer);
        }
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.5f);
    }
}
