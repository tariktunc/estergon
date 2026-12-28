using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>Yerdeki nesneler ağda: sonradan giren görür, konuk köpük atar, yavaşlar, geçersiz yer ve sıra ret alır, kırılan nesne herkeste kalkar (Test/ag_testi.py yeteneknesne).</summary>
public partial class Tests
{
    private async Task ThingRoom()
    {
        GameSettings.PlayerName = Hosting ? "Kurucu" : "Konuk";
        GameSettings.Look = Hosting ? CharacterKind.Ceri : CharacterKind.Tunga;
        if (Hosting) await ThingHost();
        else await ThingGuest();
    }

    private async Task ThingHost()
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
            return await Hear(word + "-yanit");
        }
        (Vector3 home, float yaw) = Clearing(match);
        Vector3 ahead = new Basis(Vector3.Up, yaw) * Vector3.Forward;

        // Konuk girmeden önce: oda sahibinin semaveri ve köpüğü yerdedir.
        await Hear("kapida", 40f);
        await Wear(match, me, CharacterKind.Ceri, home, yaw);
        me.Skill.Fill(charge: 100f, rested: true);
        await Tap(match, 2);
        await Until(() => match.Objects.Count > 0, 3f);
        match.Put(me, SkillKind.Kopuk, home + ahead * 7f, 0f);
        Tell("gir");
        await Hear("hazir", 40f);
        string here = string.Join(" ", match.Objects.Select(o => $"{o.Id}:{o.Kind}:{o.Place.X:0.0}:{o.Place.Z:0.0}"));
        float age = match.Objects.Count > 0 ? match.Objects[0].Age : 0f;
        string[] seen = (await Ask("nesneler")).Split('|');
        Check(here.Length > 0 && seen[0] == here && seen[1] == "1/1", $"sonradan giren semaveri ve köpüğü görüyor ({seen[0]}, görünen {seen[1]})");
        Near(float.Parse(seen[2], System.Globalization.CultureInfo.InvariantCulture), age, 0.6f, "nesnenin yaşı da geldi");

        // Konuk köpük atar
        Soldier guest = match.Soldiers.Single(s => s.DisplayName == "Konuk");
        await Wear(match, guest, CharacterKind.Tunga, home, yaw);
        guest.Skill.Fill(charge: 0f, rested: true);
        await Until(() => match.Objects.Count == 0, 11f);
        await Seconds(1f);
        Vector3 target = home + ahead * 8f;
        string mine = await Ask("kopuk", FormattableString.Invariant($"{target.X}_{target.Y}_{target.Z}"));
        Check(match.Objects.Count == 1 && match.Objects[0].Owner == guest && match.Objects[0].Place.DistanceTo(target) < 0.6f, "konuğun köpüğünü oda sahibi kendi hesabıyla koydu");
        Check(mine == FormattableString.Invariant($"1 {match.Objects[0].Place.X:0.0} {match.Objects[0].Place.Z:0.0} hemen"), $"konuk da aynı yerde bir tane görüyor ({mine})");

        // Geçersiz yer: konuk "atabilirim" dese de oda sahibi bakar
        int nowhere = match.Refused[(int)Refusal.Nowhere];
        Soldier foe = match.Soldiers.First(s => s.Team != guest.Team);
        await Until(() => match.Objects.Count == 0, 9f);
        await Wear(match, guest, CharacterKind.Tunga, match.Map.SpawnsOf(foe.Team)[0], 0f);
        guest.Skill.Fill(rested: true);
        await Seconds(0.6f);
        await Ask("yersiz");
        await Seconds(0.4f);
        Check(match.Refused[(int)Refusal.Nowhere] == nowhere + 1 && match.Objects.Count == 0 && guest.Skill.Rest(SkillSlot.Two) == 0f, "rakibin üssüne köpük: oda sahibi ret verdi, harcanmadı");

        // Rakibin köpüğünde yavaşlama
        await Wear(match, guest, CharacterKind.Tunga, home, yaw);
        await Seconds(0.8f);
        int fast = match.FastSteps;
        match.Put(foe, SkillKind.Kopuk, home + ahead * 2f, 0f);
        string[] walk = (await Ask("yuru")).Split(' ');
        Check(walk[0] == "True" && float.Parse(walk[1], System.Globalization.CultureInfo.InvariantCulture) <= SkillTable.SlowSpeed + 0.05f, $"konuk rakibin köpüğünde yavaş yürüyor ({walk[1]} m/sn)");
        await Seconds(0.4f);
        Check(match.FastSteps == fast && guest.GlobalPosition.DistanceTo(home) > 1f, "yeri iki ekranda uyuyor, hız denetimi dürüst konuğu saymadı");
        await Until(() => match.Objects.Count == 0, 9f);

        // Konuğun bilemeyeceği sınır: düdük 12 saniyede bir
        await Wear(match, guest, CharacterKind.Ceri, home, yaw);
        await Wear(match, me, CharacterKind.Ceri, match.Map.SpawnsOf(me.Team)[0], 0f);
        guest.Skill.Fill(rested: true);
        await Seconds(0.8f);
        string first = await Ask("duduk");
        await Until(() => !guest.Skill.Active(SkillSlot.Two), 6f);
        guest.Skill.Fill(rested: true);
        await Seconds(0.8f);
        int resting = match.Refused[(int)Refusal.Resting];
        string second = await Ask("duduk");
        Check(first == "True yok" && match.Refused[(int)Refusal.Resting] == resting + 1 && second == "False Resting", $"düdük: ilki kabul, sınırı dolmayan ikincisi ret ve konukta geri alındı ({first}; {second})");

        // Kırılan semaver ve maçtan çıkanın nesnesi
        match.Put(guest, SkillKind.Semaver, home + ahead * 3f, 0f);
        await Seconds(0.5f);
        match.BlastObjects(foe, foe.Team, home + ahead * 3f + Vector3.Up * 0.3f);
        await Seconds(0.5f);
        Check(await Ask("kirik") == "0 True 0", "kırılan semaver konukta da kırıldı ve kalktı");
        match.Put(guest, SkillKind.Semaver, home + ahead * 3f, 0f);
        Check(match.FastSteps == 0 && Net.LargestPacket < 1150, $"hız aşımı yok, en büyük paket {Net.LargestPacket} bayt");
        Tell("bitti");
        await Until(() => Net.Members.Count == 1, 10f);
        await Seconds(0.3f);
        Check(match.Objects.Count == 0, "maçtan çıkanın semaveri kalktı");
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.5f);
    }

    private async Task ThingGuest()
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
        Soldier me = match.LocalSoldier!;
        match.Player!.Scripted = default(SoldierCommand);
        Refusal? denied = null;
        bool? broken = null;
        match.SkillDenied += (_, reason) => denied = reason;
        match.ObjectOver += (_, broke) => broken = broke;
        await Ticks(3);
        Tell("hazir");

        async Task On(string word, Func<string, Task<string>> answer)
        {
            string value = await Hear(word, 40f);
            _heard.Remove(word);
            Tell(word + "-yanit", await answer(value));
        }

        await On("nesneler", _ => Task.FromResult(string.Join(" ", match.Objects.Select(o => $"{o.Id}:{o.Kind}:{o.Place.X:0.0}:{o.Place.Z:0.0}")) + $"|{match.Effects.Skill!.Teas}/{match.Effects.Skill.Foams}|"
            + FormattableString.Invariant($"{(match.Objects.Count > 0 ? match.Objects[0].Age : 0f)}")));
        await On("kopuk", async value =>
        {
            float[] at = [.. value.Split('_').Select(v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture))];
            Vector3 way = new Vector3(at[0], at[1], at[2]) - me.EyePosition;
            var look = new SoldierCommand { Yaw = Mathf.Atan2(-way.X, -way.Z), Pitch = Mathf.Atan2(way.Y, new Vector2(way.X, way.Z).Length()) };
            match.Player.Scripted = look;
            await Ticks(4);
            match.Player.Scripted = look with { Skill2 = true };
            await Ticks(2);
            string when = me.Skill.Active(SkillSlot.Two) || me.Skill.Rest(SkillSlot.Two) > 0f ? "hemen" : "geç";
            match.Player.Scripted = look;
            await Until(() => match.Objects.Count > 0, 2f);
            await Seconds(0.3f);
            return match.Objects.Count == 0 ? "0" : FormattableString.Invariant($"{match.Objects.Count} {match.Objects[0].Place.X:0.0} {match.Objects[0].Place.Z:0.0} {when}");
        });
        await On("yersiz", _ =>
        {
            Net.AskSkill(me.Skill.NextRequest(), me.Life, SkillSlot.Two, new Vector2(me.Cmd.Yaw, -1.2f));
            return Task.FromResult("");
        });
        await On("yuru", async _ =>
        {
            await Until(() => match.Objects.Count > 0, 2f);
            await Seconds(0.3f);
            match.Player.Scripted = new SoldierCommand { Yaw = me.Cmd.Yaw, Move = new Vector2(0f, -1f) };
            float most = 0f;
            bool slow = true;
            for (int i = 0; i < 50; i++)
            {
                await Ticks(1);
                if (i > 12) most = Mathf.Max(most, me.HorizontalSpeed);
                slow &= me.Skill.Slowed;
            }
            match.Player.Scripted = new SoldierCommand { Yaw = me.Cmd.Yaw };
            return FormattableString.Invariant($"{slow} {most:0.00}");
        });
        for (int i = 0; i < 2; i++)
            await On("duduk", async _ =>
            {
                denied = null;
                await Tap(match, 1);
                await Seconds(0.9f);
                return $"{me.Skill.Active(SkillSlot.Two)} {(denied is { } reason ? reason : "yok")}";
            });
        await On("kirik", _ => Task.FromResult($"{match.Objects.Count} {broken} {match.Effects.Skill!.Teas}"));
        await Hear("bitti", 40f);
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(0.5f);
    }
}
