using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>ÇERİ'nin yetenekleri ve yerdeki nesnelerin ortak kuralları (yer bulma, isabet, süre, temizlik). "--test=yetenek" ile koşar; yalnız kendisi: "--test=yetenekceri".</summary>
public partial class Tests
{
    /// <summary>Yetenek denemelerinin sahnesi: düz bir yerde oyuncu, iki arkadaş ve üç rakip; botlar durur.</summary>
    private sealed record Scene(Match Match, Soldier Me, Soldier Mate, Soldier Other, Soldier[] Foes, Vector3 Home, float Yaw)
    {
        public Vector3 At(float ahead, float side = 0f) => Home + new Basis(Vector3.Up, Yaw) * new Vector3(side, 0f, -ahead);
        /// <summary>Oyuncunun, yerdeki noktaya bakışı.</summary>
        public SoldierCommand Facing(Vector3 at)
        {
            Vector3 way = at - Me.EyePosition;
            return new SoldierCommand { Yaw = Mathf.Atan2(-way.X, -way.Z), Pitch = Mathf.Atan2(way.Y, new Vector2(way.X, way.Z).Length()) };
        }
    }

    private async Task<Scene> Stage(CharacterKind who, GameMode mode = GameMode.TeamBattle)
    {
        GameSettings.Look = who;
        Match match = _main.StartMatch(new MatchSettings { Mode = mode, TeamSize = 3 }, captureMouse: false);
        Silence(match);
        Soldier me = match.LocalSoldier!;
        match.Player!.Scripted = default(SoldierCommand);
        await Until(() => !match.Frozen, 10f);
        Soldier[] mates = [.. match.Soldiers.Where(s => s.Team == me.Team && s != me)], foes = [.. match.Soldiers.Where(s => s.Team != me.Team)];
        (Vector3 home, float yaw) = Clearing(match);
        var scene = new Scene(match, me, mates[0], mates[1], foes, home, yaw);
        await Wear(match, me, who, home, yaw);
        match.Player.Scripted = new SoldierCommand { Yaw = yaw };
        await Park(scene);
        return scene;
    }

    /// <summary>Haritanın ortasına yakın, önü on altı metre açık ve düz bir yer.</summary>
    private static (Vector3 Place, float Yaw) Clearing(Match match)
    {
        Grenades world = match.Grenades;
        var spots = new List<Vector3>();
        for (float x = -match.Map.HalfX + 2f; x < match.Map.HalfX; x += 1.5f)
            for (float z = -match.Map.HalfZ + 2f; z < match.Map.HalfZ; z += 1.5f)
                if (NavigationServer3D.MapGetClosestPoint(match.Map.NavigationMap, new Vector3(x, 0f, z)) is var p && new Vector2(p.X - x, p.Z - z).Length() < 0.3f
                    && NavigationServer3D.MapGetPath(match.Map.NavigationMap, match.Map.SpawnsOf(Team.Blue)[0], p, true) is { Length: > 1 } road && road[^1].DistanceTo(p) < 0.5f) spots.Add(p); // Yapıların kapalı içi değil, yürünerek varılan yer
        foreach (float roof in new[] { 9f, 3.2f }) // Olursa üstü açık yer
        foreach (Vector3 spot in spots.OrderBy(p => p.Length()))
            for (int i = 0; i < 24; i++)
            {
                float yaw = i * Mathf.Tau / 24f;
                if (!world.Trace(spot + Vector3.Up, spot + Vector3.Down * 2f, out Vector3 floor, out _)) break;
                bool flat = true;
                Vector3 At(float ahead, float side, float up) => floor + new Basis(Vector3.Up, yaw) * new Vector3(side, up, -ahead);
                // Şerit on dört metre açık; köpüğün düşeceği yerde iki yana üçer metre de açık.
                foreach (float up in new[] { 0.35f, 1f, 1.7f, 2.3f })
                {
                    foreach (float side in new[] { -1.9f, -1f, 0f, 1f, 1.9f }) flat = flat && !world.Trace(At(0f, 0f, up), At(0f, side, up), out _, out _) && !world.Trace(At(0f, side, up), At(14f, side, up), out _, out _);
                    foreach (float ahead in new[] { 5.5f, 7f, 9f, 11f }) flat = flat && !world.Trace(At(ahead, 0f, up), At(ahead, 3.3f, up), out _, out _) && !world.Trace(At(ahead, 0f, up), At(ahead, -3.3f, up), out _, out _);
                }
                for (float d = 0f; flat && d <= 14f; d += 1.4f)
                    foreach (float side in d is > 5f and < 12f ? new[] { -3.2f, -1.6f, 0f, 1.6f, 3.2f } : [-1.6f, 0f, 1.6f])
                        flat = flat && !world.Trace(At(d, side, 1f), At(d, side, roof), out _, out _) && world.Trace(At(d, side, 0.4f), At(d, side, -0.4f), out Vector3 under, out _) && Mathf.Abs(under.Y - floor.Y) < 0.1f;
                if (flat && !match.Map.SpawnsOf(Team.Red).Concat(match.Map.SpawnsOf(Team.Blue)).Any(p => p.DistanceTo(floor + new Basis(Vector3.Up, yaw) * new Vector3(0f, 0f, -9f)) < 15f)) return (floor, yaw);
            }
        throw new InvalidOperationException("Düz yer bulunamadı");
    }

    /// <summary>Öbür askerleri sahneden uzağa, üslerine koyar; canları dolar.</summary>
    private async Task Park(Scene s)
    {
        foreach (Soldier one in s.Match.Soldiers)
            if (one != s.Me) await Wear(s.Match, one, CharacterKind.Ceri, s.Match.Map.SpawnsOf(one.Team)[one.Id]);
    }

    /// <summary>Oyuncu bakışını çevirip tuşa basar.</summary>
    private async Task Use(Scene s, int slot, SoldierCommand look)
    {
        s.Match.Player!.Scripted = look;
        await Ticks(2);
        s.Match.Player.Scripted = look with { Skill1 = slot == 0, Skill2 = slot == 1, Skill3 = slot == 2 };
        await Ticks(2);
        s.Match.Player.Scripted = look;
        await Ticks(2);
    }

    private async Task CeriSkills()
    {
        SpeedUp(4);
        Scene s = await Stage(CharacterKind.Ceri);
        (Match match, Soldier me, Soldier mate, Soldier other, Soldier[] foes) = (s.Match, s.Me, s.Mate, s.Other, s.Foes);
        SkillState skill = me.Skill;
        var ahead = new SoldierCommand { Yaw = s.Yaw };
        List<(SkillSlot Slot, Refusal Reason)> denied = [];
        List<AudioStream> heard = [];
        match.SkillDenied += (slot, reason) => denied.Add((slot, reason));
        match.Effects.Sounded += (_, stream) => heard.Add(stream);
        Check(skill.Usable && skill.Rest(SkillSlot.One) == 0f, "ÇERİ'nin yetenekleri açık, E hazır");

        // SARGI
        await Wear(match, mate, CharacterKind.Ceri, s.At(3f), s.Yaw);
        await Wear(match, other, CharacterKind.Ceri, s.At(7f), s.Yaw);
        await Wear(match, foes[0], CharacterKind.Ceri, s.At(2f, 2f), s.Yaw);
        foreach (Soldier one in new[] { mate, other, foes[0] }) match.ApplyDamage(one == foes[0] ? me : foes[1], one, 50f, false);
        match.ApplyDamage(foes[1], me, 60f, false);
        await Ticks(4);
        await Use(s, 0, ahead);
        Check(skill.Active(SkillSlot.One) && (skill.Bits & SkillBits.Heal) != 0 && skill.Lowered, "E: SARGI başladı, silah indi");
        Check(heard.Contains(SkillAudio.Bandage) && (mate.Skill.Bits & SkillBits.Heal) != 0, "sargı sesi çıktı, arkadaşta iyileşme işareti var");
        int shots = match.Shots;
        match.Player!.Scripted = ahead with { Fire = true };
        await Ticks(20);
        Check(match.Shots == shots, "ilk 0,6 saniye ateş yok");
        await Ticks(25);
        Check(match.Shots > shots && skill.Active(SkillSlot.One), "sonra ateş edilir, sargı sürer");
        match.Player.Scripted = ahead;
        await Until(() => !skill.Active(SkillSlot.One), 3f);
        Near(me.Health, 65f, 0.5f, "SARGI kendine 25 can");
        Near(mate.Health, 70f, 0.5f, "5 metredeki arkadaşa 20 can");
        Check(other.Health == 50f && foes[0].Health is 50f or < 50f, "uzaktaki arkadaşa ve rakibe can yok");
        Near(skill.Rest(SkillSlot.One), 20f, 0.2f, "bekleme bitince 20 saniye");
        await Use(s, 0, ahead);
        Check(denied[^1] == (SkillSlot.One, Refusal.Resting), "beklerken ret");
        skill.Fill(rested: true);
        await Use(s, 0, ahead);
        await Ticks(30);
        match.ApplyDamage(foes[1], mate, 5f, false);
        float mates = mate.Health;
        await Ticks(20);
        Check(mate.Health == mates && skill.Active(SkillSlot.One), "vurulan arkadaşa sargı kesilir, ötekiler sürer");
        match.ApplyDamage(foes[1], me, 5f, false);
        float mine = me.Health;
        await Ticks(30);
        Check(!skill.Active(SkillSlot.One) && me.Health == mine && skill.Rest(SkillSlot.One) > 18f, "sargı saran vurulunca biter, bekleme başlar");

        // DÜDÜK
        await Wear(match, mate, CharacterKind.Ceri, s.At(8f), s.Yaw);
        await Wear(match, other, CharacterKind.Ceri, s.At(12f), s.Yaw);
        await Use(s, 1, ahead);
        Check(skill.Fast && mate.Skill.Fast && !other.Skill.Fast && !foes[0].Skill.Fast && heard.Contains(SkillAudio.Whistle), "R: DÜDÜK 10 metredekileri hızlandırdı, düdük duyuldu");
        Near(me.Skill.Speed, 1.12f, 0.001f, "hız çarpanı");
        await Until(() => !mate.Skill.Fast, 6f);
        Check(!skill.Active(SkillSlot.Two) && skill.Speed == 1f && skill.Rest(SkillSlot.Two) > 25f, "4 saniye sonra bitti, 26 saniye bekleme");
        skill.Fill(rested: true);
        denied.Clear();
        await Use(s, 1, ahead);
        Check(denied.SequenceEqual([(SkillSlot.Two, Refusal.Resting)]) && skill.Rest(SkillSlot.Two) == 0f, "12 saniye dolmadan düdük kimseye işlemez, harcanmaz");
        match.Teleport(other, s.At(5f), s.Yaw);
        await Use(s, 1, ahead);
        Check(other.Skill.Fast && !mate.Skill.Fast && !skill.Fast, "sınırda olmayan arkadaş yine hızlanır, ötekiler hızlanmaz");
        await Until(() => !skill.Active(SkillSlot.Two), 6f);

        // SEMAVER
        await Park(s);
        await Wear(match, mate, CharacterKind.Ceri, s.At(4f), s.Yaw);
        await Wear(match, other, CharacterKind.Ceri, s.At(9f), s.Yaw);
        await Wear(match, foes[0], CharacterKind.Ceri, s.At(3f, 2f), s.Yaw);
        foreach (Soldier one in new[] { mate, other, foes[0] }) match.ApplyDamage(one == foes[0] ? me : foes[1], one, 60f, false);
        skill.Fill(charge: 100f, rested: true);
        await Use(s, 2, ahead);
        Check(match.Objects.Count == 0 && skill.Windup > 0f && heard.Contains(SkillAudio.Brew), "T: SEMAVER hazırlanıyor, sesi başladı, daha yerde değil");
        await Until(() => match.Objects.Count > 0, 2f);
        SkillObject tea = match.Objects[0];
        Check(tea.Kind == SkillKind.Semaver && skill.Charge == 0f && tea.Place.DistanceTo(me.GlobalPosition) < 1.2f && Mathf.Abs(tea.Place.Y - s.Home.Y) < 0.1f, "semaver ayak dibinde, yerde");
        await Ticks(3);
        Check(match.Effects.Skill!.Teas == 1, "semaver görünüyor");
        await Ticks(60);
        Check(mate.Health > 55f && other.Health == 40f && foes[0].Health == 40f, $"6 metredeki arkadaş iyileşiyor ({mate.Health:0}), uzaktaki ve rakip iyileşmiyor");
        match.ApplyDamage(foes[1], mate, 10f, false);
        float hurt = mate.Health;
        await Ticks(40);
        Check(mate.Health == hurt, "vurulan 0,75 saniye iyileşmez");
        await Ticks(30);
        Check(mate.Health > hurt + 3f, "sonra yine iyileşir");
        Vector3 through = tea.Place - me.GlobalPosition;
        match.Player.Scripted = new SoldierCommand { Yaw = s.Yaw, Move = new Vector2(0f, -1f) };
        await Ticks(30);
        Check(me.GlobalPosition.DistanceTo(s.Home) > through.Length() + 1f && Mathf.Abs(me.GlobalPosition.Y - s.Home.Y) < 0.1f, "semaver kimseyi durdurmaz, kaldırmaz: içinden geçilir");
        match.Teleport(me, s.Home, s.Yaw);
        me.EndProtection();

        // İsabet: rakibin mermisi, arkadaşınki değil
        List<SkillObject> struck = [], gone = [];
        bool? broke = null;
        match.ObjectStruck += (o, _) => struck.Add(o);
        match.ObjectOver += (o, broken) => { gone.Add(o); broke = broken; };
        Vector3 middle = tea.Place + Vector3.Up * 0.5f, away = middle + new Basis(Vector3.Up, s.Yaw) * Vector3.Forward * 6f, past = middle + (middle - away);
        match.HitObjects(mate, away, past, WeaponKind.Carbine);
        match.HitObjects(foes[1], away + Vector3.Up * 1.5f, past + Vector3.Up * 1.5f, WeaponKind.Carbine);
        match.HitObjects(foes[1], away, middle + (away - middle) * 0.5f, WeaponKind.Carbine);
        Check(struck.Count == 0 && tea.Health == 150f, "arkadaşın mermisi, üstünden geçen ve önünde duran mermi değmez");
        int bullets = 0;
        while (gone.Count == 0 && bullets < 20)
        {
            match.HitObjects(foes[1], away, past, WeaponKind.Carbine);
            bullets++;
        }
        Check(bullets == Mathf.CeilToInt(150f / Arsenal.Of(WeaponKind.Carbine).Damage(6f, false)) && broke == true && struck.Count == bullets, $"semaver {bullets} mermide kırıldı");
        Check(!skill.Active(SkillSlot.Power) && match.Objects.Count == 0, "kırılınca T de biter, yük yeniden dolar");
        await Ticks(2);
        Check(match.Effects.Skill.Teas == 0, "görüntüsü kalktı");

        // Bomba, duvar, ölüm, süre
        async Task<SkillObject> Again()
        {
            skill.Fill(charge: 100f, rested: true);
            await Use(s, 2, ahead);
            await Until(() => match.Objects.Count > 0, 2f);
            return match.Objects[0];
        }
        tea = await Again();
        match.BlastObjects(mate, me.Team, tea.Place + Vector3.Up * 0.2f);
        match.BlastObjects(foes[1], foes[1].Team, tea.Place + new Vector3(0f, 0.2f, 0f) + (away - middle).Normalized() * 4.3f);
        Check(match.Objects.Count == 1, "takımın bombası ve 4 metreden uzaktaki bomba kırmaz");
        match.BlastObjects(foes[1], foes[1].Team, tea.Place + new Vector3(0f, 0.2f, 0f) + (away - middle).Normalized() * 3.5f);
        Check(match.Objects.Count == 0 && broke == true, "4 metre içindeki parça bombası kırar");
        tea = await Again();
        match.ApplyDamage(me, me, 999f, false);
        await Ticks(4);
        Check(!me.Alive && !skill.Active(SkillSlot.Power) && match.Objects.Contains(tea), "koyan ölünce T biter, semaver yerde kalır (kural 10)");
        await Until(() => match.Objects.Count == 0, 11f);
        Near(tea.Age, 10f, 0.1f, "semaver 10 saniye durdu");
        Check(broke == false, "süresi dolan kırılmış sayılmaz");

        // Takım değişimi, yer yokluğu, maç sonu
        await Until(() => me.Alive, 10f);
        match.Teleport(me, s.Home, s.Yaw);
        tea = await Again();
        Check(match.Ours(tea, mate) && !match.Ours(tea, foes[1]), "semaver takımındır");
        denied.Clear();
        await Until(() => !skill.Active(SkillSlot.Power), 12f);
        skill.Fill(charge: 100f);
        match.Teleport(me, s.Home + Vector3.Up * 40f, s.Yaw);
        await Use(s, 2, ahead);
        Check(denied.LastOrDefault() == (SkillSlot.Power, Refusal.Nowhere) && skill.Charge == 100f, "altında 14 metrede zemin yoksa semaver konmaz, yük durur");
        match.Teleport(me, s.Home, s.Yaw);
        await Again();
        typeof(Match).GetMethod("End", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(match, [null]);
        await Ticks(2);
        Check(match.Objects.Count == 0 && match.Effects.Skill.Teas == 0, "maç bitince semaver kalkar");

        // Er Meydanı
        Match solo = _main.StartMatch(new MatchSettings { Mode = GameMode.Deathmatch, TeamSize = 3 }, captureMouse: false);
        Silence(solo);
        solo.Player!.Scripted = default(SoldierCommand);
        await Until(() => !solo.Frozen, 10f);
        me = solo.LocalSoldier!;
        Soldier near = solo.Soldiers.First(x => x != me);
        await Wear(solo, near, CharacterKind.Ceri, me.GlobalPosition + Vector3.Back.Rotated(Vector3.Up, me.Cmd.Yaw) * 1.5f);
        me.EndProtection();
        solo.ApplyDamage(near, me, 50f, false);
        solo.ApplyDamage(me, near, 50f, false);
        await Ticks(60);
        await Tap(solo, 0);
        await Tap(solo, 1);
        await Ticks(60);
        Check(me.Health > 60f && near.Health == 50f && me.Skill.Fast && !near.Skill.Fast, "Er Meydanı: sargı ve düdük yalnız kullanana");
        me.Skill.Fill(charge: 100f);
        await Tap(solo, 2);
        await Until(() => solo.Objects.Count > 0, 2f);
        Check(solo.Ours(solo.Objects[0], me) && !solo.Ours(solo.Objects[0], near), "Er Meydanı: semaver yalnız koyanın, başkası kırabilir");
        SpeedUp(1);
    }
}
