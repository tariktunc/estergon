using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Yetenek seslerinin gürlüğü ("--test=ses --yetenek"). Çıkış ölçülür. İki kural: rakibin yeteneği adımından belirgin gür, atışından kısıktır
/// (T en çok atış kadar, ötekiler en az 3 dB altında); kendi atışın, senden çıkan en gür sestir.
/// </summary>
public partial class Tests
{
    private async Task SkillLevels(Match match, Soldier me, Soldier foe, Vector3 near, Vector3 street)
    {
        const BindingFlags inside = BindingFlags.NonPublic | BindingFlags.Instance;
        Effects effects = match.Effects;
        void Call(string method, params object?[] args) => typeof(Effects).GetMethod(method, inside)!.Invoke(effects, args);
        using var tap = new AudioEffectCapture { BufferLength = 6f };
        AudioServer.AddBusEffect(0, tap);
        float rate = AudioServer.GetMixRate();

        void Hush()
        {
            foreach (Node voice in effects.GetChildren())
                if (voice is AudioStreamPlayer flat) flat.Stop();
                else if (voice is AudioStreamPlayer3D placed) placed.Stop();
        }
        // En gür 0,1 saniye; birden çok kez çalınca gücün ortalaması (kayıtlar ve incelikler rastgele).
        async Task<float> Loud(float seconds, Action play, int times = 1)
        {
            double sum = 0;
            for (int i = 0; i < times; i++)
            {
                Hush();
                await Seconds(0.2f);
                tap.ClearBuffer();
                play();
                await Until(() => tap.GetFramesAvailable() >= seconds * rate, seconds + 2f);
                sum += Math.Pow(10.0, Felt(tap.GetBuffer(tap.GetFramesAvailable()), rate) / 10.0);
            }
            Hush();
            return (float)(10.0 * Math.Log10(Math.Max(sum / times, 1e-12)));
        }
        void Stand(float far)
        {
            foe.GlobalPosition = near + street * far;
            foe.Velocity = new Vector3(0f, 0f, Soldier.RunSpeed);
        }
        void Shoot(Soldier who) => Call("OnShot", new ShotInfo(who, who.EyePosition, who.EyePosition + Vector3.Up, Vector3.Up, null, false, WeaponKind.Carbine));
        SkillObject Thing(SkillKind kind, float far, bool spent = false) =>
            new() { Id = 9000, Kind = kind, Shape = SkillShape.Of(kind)!, Owner = foe, Side = foe.Team, Place = near + street * far, Yaw = 0f, Spent = spent };

        Stand(10f);
        await Ticks(4);
        float shot = await Loud(0.5f, () => Shoot(foe), 6), step = await Loud(0.4f, () => effects.Footstep(foe), 10), mine = await Loud(0.5f, () => Shoot(me), 6), tread = await Loud(0.4f, () => effects.Footstep(me, Soldier.RunSpeed), 6);
        GD.Print($"  rakip 10 m'de: atışı {shot:0.0}, adımı {step:0.0}; kendi atışın {mine:0.0}, adımın {tread:0.0} dB");

        const float clear = 3f, below = 3f;
        List<string> loud = [], faint = [], over = [], lost = [];
        foreach (SkillSpec spec in SkillTable.Kits.SelectMany(k => k.Skills))
        {
            SkillSlot slot = (SkillSlot)Array.IndexOf(SkillTable.Kits.First(k => k.Skills.Contains(spec)).Skills, spec);
            Action By(Soldier who) => spec.Kind switch
            {
                SkillKind.Kopuk => () => Call("OnPlaced", Thing(spec.Kind, who == me ? 5f : 10f)), // Sesi yalnız düştüğü yerdedir.
                SkillKind.Sekis => () => Call("From", who, SkillAudio.Dash, SkillAudio.DashOwn, SkillAudio.DashFoe, SkillAudio.DashUnit, spec.Heard),
                _ => () => Call("OnSkill", new SkillEvent(who, slot, spec, 0f)),
            };
            bool power = slot == SkillSlot.Power;
            float far = Mathf.Min(10f, spec.Heard * 0.5f); // SESSİZ AYAK 12 metreden duyulur: yarı yolunda ölçülür.
            Stand(far);
            await Ticks(2);
            float theirs = await Loud(power ? 1.6f : 1f, By(foe), 2), yours = await Loud(power ? 1.6f : 1f, By(me));
            Stand(10f);
            string line = $"{spec.Name} {theirs:0.0}";
            GD.Print($"  {spec.Name}: rakip {far:0} m'de {theirs:0.0}, {(spec.Kind == SkillKind.Kopuk ? "5 m'de" : "kendin")} {yours:0.0} dB");
            if (theirs > (power ? shot : shot - below)) loud.Add(line);
            if (theirs < step + clear) faint.Add(line);
            if (yours > mine - below) over.Add($"{spec.Name} {yours:0.0}");
            if (yours < tread + clear) lost.Add($"{spec.Name} {yours:0.0}");
        }
        foreach ((string name, float far, Action play) in new (string, float, Action)[]
        {
            ("kırılan nesne", 5f, () => Call("OnOver", Thing(SkillKind.Semaver, 5f), true)),
            ("çalan çıngırak", 5f, () => Call("OnOver", Thing(SkillKind.Cingirak, 5f, true), false)),
            ("keskinin değişi", 2f, () => Call("Scorch", new DamageInfo(me, foe, 110f, false, false, WeaponKind.Cutter))),
        })
        {
            Stand(far);
            await Ticks(2);
            float yours = await Loud(1f, play, 2);
            GD.Print($"  {name}: {far:0} m'de {yours:0.0} dB");
            if (yours > mine - below) over.Add($"{name} {yours:0.0}");
        }
        Stand(10f);
        Check(loud.Count == 0, $"rakibin T'si atışından ({shot:0.0} dB) gür değil, öbür yetenekleri en az {below:0} dB altında" + Listed(loud));
        Check(faint.Count == 0, $"rakibin her yeteneği koşan adımından ({step:0.0} dB) en az {clear:0} dB gür" + Listed(faint));
        Check(over.Count == 0, $"kendi atışın ({mine:0.0} dB) en gür sesin: yetenekler en az {below:0} dB altında" + Listed(over));
        Check(lost.Count == 0, $"kendi yeteneğin kendi adımının ({tread:0.0} dB) altında kalmaz" + Listed(lost));

        foreach (float far in new[] { 5f, 10f })
        {
            Stand(far);
            await Ticks(2);
            float real = await Loud(0.4f, () => effects.Footstep(foe), 8);
            int next = 0;
            float fake = await Loud(0.4f, () => effects.EchoStep(near + street * far, next++), 8);
            Check(Mathf.Abs(fake - real) < 1.5f, $"YANKI'nin adımı {far:0} m'de gerçeği kadar gür ({fake:0.0}, gerçeği {real:0.0} dB)");
        }

        string[] cut = [.. new[] { typeof(SkillAudio), typeof(CutterAudio) }.SelectMany(t => t.GetProperties()).Where(p => p.GetValue(null) is AudioStreamWav wave && Clipped(wave)).Select(p => p.Name)];
        Check(cut.Length == 0, "hesaplanan hiçbir ses kırpılmıyor" + Listed(cut));
        Stand(10f);
        AudioServer.RemoveBusEffect(0, AudioServer.GetBusEffectCount(0) - 1);
    }

    private static string Listed(IReadOnlyCollection<string> wrong) => wrong.Count == 0 ? "" : $": {string.Join(", ", wrong)}";

    private static bool Clipped(AudioStreamWav wave)
    {
        byte[] data = wave.Data;
        for (int i = 0; i + 1 < data.Length; i += 2) if (Math.Abs((int)BitConverter.ToInt16(data, i)) >= 31990) return true;
        return false;
    }

    /// <summary>Kulağın duyduğu gürlük (ITU-R BS.1770 ağırlığı): en gür 0,1 saniye, dB.</summary>
    private static float Felt(Vector2[] frames, float rate)
    {
        // Tizi yükselten raf, ardından pesi kesen süzgeç.
        double k = Math.Tan(Math.PI * 1681.9745 / rate), q = 0.70717524, high = 1.58486470, mid = Math.Pow(high, 0.49966677), a = 1 + k / q + k * k;
        double[] shelf = [(high + mid * k / q + k * k) / a, 2 * (k * k - high) / a, (high - mid * k / q + k * k) / a, 2 * (k * k - 1) / a, (1 - k / q + k * k) / a];
        (k, q) = (Math.Tan(Math.PI * 38.1354709 / rate), 0.50032704);
        a = 1 + k / q + k * k;
        double[] pass = [1, -2, 1, 2 * (k * k - 1) / a, (1 - k / q + k * k) / a];
        int window = (int)(rate * 0.1f);
        var power = new double[frames.Length];
        for (int side = 0; side < 2; side++)
        {
            double s1 = 0, s2 = 0, p1 = 0, p2 = 0;
            for (int i = 0; i < frames.Length; i++)
            {
                double x = side == 0 ? frames[i].X : frames[i].Y, y = shelf[0] * x + s1;
                (s1, s2) = (shelf[1] * x - shelf[3] * y + s2, shelf[2] * x - shelf[4] * y);
                double z = pass[0] * y + p1;
                (p1, p2) = (pass[1] * y - pass[3] * z + p2, pass[2] * y - pass[4] * z);
                power[i] += z * z;
            }
        }
        double sum = 0, best = 0;
        for (int i = 0; i < power.Length; i++)
        {
            sum += power[i];
            if (i >= window) sum -= power[i - window];
            best = Math.Max(best, sum / window);
        }
        return (float)(-0.691 + 10.0 * Math.Log10(Math.Max(best, 1e-12)));
    }
}
