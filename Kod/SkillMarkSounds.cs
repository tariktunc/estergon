using System;
using System.Collections.Generic;
using Godot;

namespace Estergon;

/// <summary>TOLGA ile YAMAN'ın hesapla üretilen sesleri.</summary>
public static partial class SkillAudio
{
    public static AudioStreamWav Lenses { get; private set; } = null!;
    public static AudioStreamWav BellSet { get; private set; } = null!;
    public static AudioStreamWav BellTick { get; private set; } = null!;
    public static AudioStreamWav BellRing { get; private set; } = null!;
    public static AudioStreamWav Dawn { get; private set; } = null!;
    public static AudioStreamWav Toss { get; private set; } = null!;
    public static AudioStreamWav Tin { get; private set; } = null!;
    public static AudioStreamWav Wedding { get; private set; } = null!;
    public static AudioStreamWav Hark { get; private set; } = null!;
    public static AudioStreamWav Drum { get; private set; } = null!;

    private static void BuildMarks()
    {
        var random = new Random(41);
        float Noise() => (float)(random.NextDouble() * 2.0 - 1.0);
        static float Tone(float hertz, float t) => MathF.Sin(MathF.Tau * hertz * t);
        static float Since(float t, float at, float fall) => t < at ? 0f : MathF.Exp(-(t - at) * fall);
        static float Chime(float t, float hertz) => t < 0f ? 0f : Tone(hertz, t) + 0.55f * Tone(hertz * 2.76f, t) * MathF.Exp(-t * 5f) + 0.3f * Tone(hertz * 5.4f, t) * MathF.Exp(-t * 11f);
        // Davul: tokmak gerilip gevşeyen deriye iner, yüksekliği hızla düşer.
        static float Hit(float t, float at, float hertz, float fall) => t < at ? 0f : MathF.Sin(MathF.Tau * (hertz * (t - at) + hertz * 0.055f * (1f - MathF.Exp(-(t - at) * 22f)))) * MathF.Exp(-(t - at) * fall);

        // Dört göz: dört merceğin yerine oturuşu, incelen bir vınlama.
        Lenses = Sounds.Make(0.9f, t =>
        {
            float clicks = 0f;
            for (int i = 0; i < 4; i++) clicks += (Tone(1250f + i * 240f, t) + 0.4f * Noise()) * Since(t, i * 0.09f, 75f);
            float whine = Tone(480f + 900f * t, t) * 0.13f * Math.Clamp(t * 8f, 0f, 1f) * Since(t, 0f, 0.1f) * MathF.Exp(-MathF.Max(0f, t - 0.4f) * 9f);
            return clicks * 0.33f + whine + Chime(t - 0.4f, 990f) * Since(t, 0.4f, 9f) * 0.22f;
        });

        BellSet = Sounds.Make(0.7f, t => (Chime(t, 1720f) * Since(t, 0f, 13f) + 0.7f * Chime(t - 0.13f, 1960f) * Since(t, 0.13f, 13f)) * 0.2f + (Tone(140f, t) * 0.5f + Noise() * 0.2f) * Since(t, 0.05f, 38f) * 0.6f);
        BellTick = Sounds.Make(0.3f, t => (Chime(t, 2150f) * Since(t, 0f, 26f) + 0.6f * Chime(t - 0.09f, 2380f) * Since(t, 0.09f, 28f)) * 0.22f);
        // Çalış: hızlı hızlı sallanan çan.
        BellRing = Sounds.Make(1.7f, t =>
        {
            float sum = 0f;
            for (int i = 0; i < 9; i++) sum += Chime(t - i * 0.105f, i % 2 == 0 ? 1480f : 1660f) * Since(t, i * 0.105f, 6.5f);
            return sum * 0.17f;
        });

        // Tan vakti: hazırlıkta ağaran ses; her dalgada açılan üçlü ve uzaklaşan hava.
        float air = 0f;
        Dawn = Sounds.Make(7.6f, t =>
        {
            float rise = Math.Clamp(t / SkillTable.Windup, 0f, 1f), sum = (Tone(220f + 220f * rise, t) + 0.5f * Tone(330f + 330f * rise, t)) * 0.14f * rise * Since(t, 0f, 0f) * (t < SkillTable.Windup ? 1f : MathF.Exp(-(t - SkillTable.Windup) * 10f));
            float n = Noise(), wash = 0f;
            for (int i = 0; i < SkillTable.TanVakti.Waves; i++)
            {
                float at = SkillTable.Windup + i * SkillTable.TanVakti.Every, s = t - at;
                if (s < 0f) continue;
                sum += (Chime(s, 440f) + 0.8f * Chime(s - 0.05f, 554f) + 0.7f * Chime(s - 0.10f, 659f)) * MathF.Exp(-s * 2.6f) * 0.17f;
                wash = Math.Max(wash, Math.Min(1f, s * 9f) * MathF.Exp(-s * 3.4f));
            }
            air += (n - air) * (0.05f + 0.25f * wash);
            return sum + air * wash * 0.55f;
        });

        Toss = Sounds.Make(0.5f, t => (Tone(170f, t) * 0.5f + Noise() * 0.35f) * Since(t, 0.33f, 40f) + Chime(t - 0.33f, 610f) * Since(t, 0.33f, 18f) * 0.22f);
        // Hoparlörün teneke tınısı: her sahte sese karışır, dinleyen ayırır.
        Tin = Sounds.Make(0.28f, t => (Tone(1130f, t) + 0.8f * Tone(1710f, t) + 0.5f * Tone(2630f, t)) * MathF.Exp(-t * 21f) * 0.24f);

        // Düğün davulu ve kalabalık: düm, tek tek, düm, tek.
        float crowd = 0f, slow = 0f;
        Wedding = Sounds.Make(1.15f, t =>
        {
            float n = Noise(), hall = Math.Clamp(MathF.Min(t * 6f, (1.15f - t) * 6f), 0f, 1f), beat = Hit(t, 0f, 92f, 9f) + 0.85f * Hit(t, 0.56f, 92f, 9f);
            foreach (float at in new[] { 0.21f, 0.35f, 0.77f, 0.91f }) beat += (Tone(610f, t) * 0.4f + n * 0.5f) * Since(t, at, 55f) * 0.55f;
            crowd += (n - crowd) * 0.16f;
            slow += (crowd - slow) * 0.02f;
            return beat * 0.6f + (crowd - slow) * hall * (0.75f + 0.25f * Tone(6.3f, t)) * 0.42f;
        });

        // Kulak: nefes tutulur, iki yumuşak ses kalır.
        float breath = 0f;
        Hark = Sounds.Make(1.0f, t =>
        {
            float n = Noise();
            breath += (n - breath) * 0.12f;
            return breath * MathF.Sin(Math.Clamp(t / 0.45f, 0f, 1f) * MathF.PI) * 0.55f + (Tone(523f, t) * Since(t, 0.25f, 7f) + Tone(784f, t) * Since(t, 0.5f, 7f)) * 0.17f;
        });

        // Gümbürtü: hazırlıkta sıklaşan üç vuruş, sonunda yeri titreten. Derinin üst sesleri (190-330 Hz) küçük hoparlörden de duyulur.
        float dust = 0f, deep = 0f;
        Drum = Fit(3.0f, t =>
        {
            float n = Noise(), s = t - SkillTable.Windup, sum = 0.35f * Hit(t, 0f, 84f, 10f) + 0.45f * Hit(t, 0.32f, 84f, 10f) + 0.55f * Hit(t, 0.56f, 84f, 10f)
                + 0.22f * Hit(t, 0f, 210f, 14f) + 0.28f * Hit(t, 0.32f, 210f, 14f) + 0.34f * Hit(t, 0.56f, 210f, 14f);
            deep += (n - deep) * 0.012f;
            dust += (n - dust) * 0.10f;
            if (s < 0f) return sum;
            return sum + Hit(t, SkillTable.Windup, 58f, 2.6f) * 0.85f + 0.5f * Hit(t, SkillTable.Windup, 196f, 7f) + 0.3f * Hit(t, SkillTable.Windup, 318f, 10f) + 0.5f * Hit(t, SkillTable.Windup, 116f, 6f) + n * MathF.Exp(-s * 45f) * 0.35f + (deep * 2.4f + dust * 0.5f) * MathF.Exp(-s * 2.2f) * 0.6f;
        });
    }
}

public partial class Effects
{
    private enum Fake { Step, Shot, Drum }

    /// <summary>YANKI'nin sırası: koşan ayak, kısa atış, arada düğün davulu.</summary>
    private static readonly (float At, Fake What)[] EchoLine =
    [
        (0.45f, Fake.Step), (0.77f, Fake.Step), (1.08f, Fake.Step), (1.30f, Fake.Shot), (1.42f, Fake.Shot), (1.54f, Fake.Shot), (1.85f, Fake.Step), (2.17f, Fake.Step),
        (2.35f, Fake.Drum), (3.30f, Fake.Step), (3.61f, Fake.Step), (3.80f, Fake.Shot), (3.92f, Fake.Shot), (4.15f, Fake.Step), (4.40f, Fake.Step), (4.60f, Fake.Step),
    ];
    /// <summary>Sahte sesler koşan adım kadar uzağa gider (m).</summary>
    private const float EchoReach = 55f, TickEvery = 1.3f;

    private readonly Dictionary<int, int> _echoed = []; // Hoparlörün numarası ve sıradaki sesi
    private float _bellAsk;

    /// <summary>Test ölçümü: hoparlörlerden çıkan sahte sesler ve çalan çıngıraklar.</summary>
    public int Echoes { get; private set; }
    public int BellsRung { get; private set; }

    private void OnMarkOver(SkillObject thing)
    {
        _echoed.Remove(thing.Id);
        if (!thing.Spent) return;
        BellsRung++;
        Voice(SkillAudio.BellRing, thing.Place + Vector3.Up * 0.3f, -2f, 11f, reach: SkillTable.Cingirak.Ring, top: -2f);
    }

    private void StepMarks(float dt)
    {
        bool tick = (_bellAsk -= dt) <= 0f;
        if (tick) _bellAsk = TickEvery;
        foreach (SkillObject thing in _match.Objects)
        {
            if (thing.Kind == SkillKind.Cingirak && tick) Voice(SkillAudio.BellTick, thing.Place + Vector3.Up * 0.3f, -14f, 3f, reach: SkillTable.Cingirak.Tick, top: -14f);
            if (thing.Kind == SkillKind.Yanki) Echo(thing);
        }
    }

    private void Echo(SkillObject thing)
    {
        int next = _echoed.GetValueOrDefault(thing.Id);
        if (next >= EchoLine.Length || thing.Age < EchoLine[next].At) return;
        _echoed[thing.Id] = next + 1;
        (float at, Fake what) = EchoLine[next];
        if (thing.Age > at + 0.25f) return; // Sonradan giren, geçmiş sesleri üst üste duymaz.
        Echoes++;
        Vector3 place = thing.Place + Vector3.Up * 0.4f;
        switch (what)
        {
            case Fake.Step:
                EchoStep(thing.Place, next);
                return;
            case Fake.Shot:
                WeaponSpec gun = Arsenal.Of(thing.Owner.Main.Kind);
                if (gun.Carry < 1f) gun = Arsenal.Of(WeaponKind.Carbine);
                Voice(Sounds.ShotOf(gun.Kind), place, gun.Sound.Item2 - 4f, 14f, gun.Sound.Item1 * 1.03f, EchoReach, gun.Sound.Item2 - 5f);
                break;
            default:
                Voice(SkillAudio.Wedding, place, -4f, 11f, reach: EchoReach, top: -4f);
                return;
        }
        Voice(SkillAudio.Tin, place, -8f, 9f, reach: 35f, top: -8f);
    }

    /// <summary>Hoparlörün sahte adımı: gerçek adım kadar gür, içinde ince bir teneke tınısı.</summary>
    public void EchoStep(Vector3 ground, int next)
    {
        Vector3 place = ground + Vector3.Up * 0.4f;
        AudioStream[] takes = Sounds.Steps[(int)Under(ground)];
        Voice(takes[next % takes.Length], place, -5f, 14f, reach: EchoReach, top: -5f);
        Voice(SkillAudio.Tin, place, -16f, 9f, reach: 35f, top: -16f);
    }
}
