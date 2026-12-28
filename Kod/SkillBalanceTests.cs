using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Yetenek dengesinin ölçümü: art arda bot maçları, her askerin bir satırı. Bir şey denetlemez, sayıyı Test/denge.py çıkarır.
///   -- --test=yetenekdenge --csv=C:/...csv [--tur=kapmaca/takim/deathmatch] [--kadro=karisik/ayna] [--mac=20] [--takim=4] [--sure=300] [--zorluk=1] [--harita=0] [--tohum=1]
/// karisik: her askerin karakteri rastgele; ayna: iki takımda aynı karakterler. Aynı tohum aynı kadroları kurar, maçın akışı her koşuda başkadır.
/// </summary>
public partial class Tests
{
    private async Task SkillBalance()
    {
        int size = int.Parse(_args.GetValueOrDefault("takim", "4")), matches = int.Parse(_args.GetValueOrDefault("mac", "20")), seed = int.Parse(_args.GetValueOrDefault("tohum", "1"));
        float seconds = float.Parse(_args.GetValueOrDefault("sure", "300"), CultureInfo.InvariantCulture);
        string tour = _args.GetValueOrDefault("tur", "takim"), cast = _args.GetValueOrDefault("kadro", "karisik");
        GameMode mode = tour switch { "kapmaca" => GameMode.Conquest, "deathmatch" => GameMode.Deathmatch, _ => GameMode.TeamBattle };
        CharacterKind[] all = [.. SkillTable.Kits.Select(k => k.Who)];
        SpeedUp(int.Parse(_args.GetValueOrDefault("hiz", "30")));
        for (int m = 0; m < matches; m++)
        {
            var dice = new Random(seed * 1000 + m);
            CharacterKind[] looks = [.. Enumerable.Range(0, size * 2).Select(_ => all[dice.Next(all.Length)])];
            if (cast == "ayna")
            {
                CharacterKind[] order = [.. all.OrderBy(_ => dice.Next())];
                for (int i = 0; i < size; i++) looks[i] = looks[i + size] = order[i % order.Length];
            }
            Match match = _main.StartMatch(new MatchSettings { Mode = mode, TeamSize = size, Difficulty = (Difficulty)int.Parse(_args.GetValueOrDefault("zorluk", "1")), AllBots = true, TimeLimit = seconds, BotSeed = (ulong)(seed * 1000 + m + 1) }, captureMouse: false);
            int n = match.Soldiers.Count;
            foreach (Soldier s in match.Soldiers) s.Look = looks[s.Id];
            await Ticks(5);
            foreach (Soldier s in match.Soldiers)
            {
                s.Skill.Reset(); // Maç başındaki gibi: E ve R hazır, T boş
                match.Teleport(s, s.GlobalPosition, s.Cmd.Yaw);
            }
            BotController[] bots = [.. match.Soldiers.Select(s => s.GetChildren().OfType<BotController>().Single())];
            var uses = new int[n, 3];
            var (gave, took, soaked, healed, alive, health, charged) = (new float[n], new float[n], new float[n], new float[n], new float[n], new float[n], new float[n]);
            var (cut, slaps, dashes, left) = (new int[n], new int[n], new int[n], new int[n]);
            match.SkillStarted += e => uses[e.Soldier.Id, (int)e.Slot]++;
            match.Damaged += d =>
            {
                took[d.Victim.Id] += d.Amount;
                soaked[d.Victim.Id] += d.Soaked;
                if (d.Attacker == d.Victim) return;
                gave[d.Attacker.Id] += d.Amount;
                if (!d.Fatal || d.Cause != DamageCause.Weapon) return;
                if (d.Kind == WeaponKind.Cutter) cut[d.Attacker.Id]++;
                if (Slap.Did(d.Attacker, d.Kind)) slaps[d.Attacker.Id]++;
            };
            await Until(() => !match.Frozen, 10f);
            float time = 0f;
            for (; !match.Over && time < seconds + 5f; time += 1f / 60f)
            {
                await Ticks(1);
                foreach (Soldier s in match.Soldiers)
                {
                    int i = s.Id;
                    if (s.Alive && health[i] > 0f && s.Health > health[i] && s.Age > 0.1f) healed[i] += s.Health - health[i];
                    health[i] = s.Alive ? s.Health : 0f;
                    if (s.Alive) alive[i] += 1f / 60f;
                    if (s.Skill.Dashes < left[i] && s.Skill.Active(SkillSlot.Power)) dashes[i]++;
                    left[i] = s.Skill.Dashes;
                    if (s.Skill.Charge >= SkillTable.Full) charged[i] += 1f / 60f;
                }
            }
            var rows = new StringBuilder();
            foreach (Soldier s in match.Soldiers)
                rows.AppendLine(string.Create(CultureInfo.InvariantCulture, $"{tour};{Maps.Default};{cast};{seed * 1000 + m};{size};{time:0};{match.ScoreOf(Team.Blue)};{match.ScoreOf(Team.Red)};{s.Id};{s.Id / size};{bots[s.Id].Character.Style};{looks[s.Id]};{s.Kills};{s.Deaths};{s.Assists};{s.Captures};{gave[s.Id]:0};{took[s.Id]:0};{soaked[s.Id]:0};{healed[s.Id]:0};{alive[s.Id]:0};{uses[s.Id, 0]};{uses[s.Id, 1]};{uses[s.Id, 2]};{dashes[s.Id]};{charged[s.Id]:0};{cut[s.Id]};{slaps[s.Id]};{match.StuckCount}"));
            System.IO.File.AppendAllText(_args["csv"], rows.ToString());
            GD.Print($"  {tour} {cast} {m + 1}/{matches}: {time:0} sn, {match.ScoreOf(Team.Blue)}-{match.ScoreOf(Team.Red)}, takılma {match.StuckCount}");
        }
    }
}
