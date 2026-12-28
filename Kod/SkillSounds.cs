using System;
using System.Collections.Generic;
using Godot;

namespace Estergon;

/// <summary>Yeteneklerin hesapla üretilen sesleri. Yalnız yetenekler açıkken, ilk maç kurulurken bir kez hesaplanır.</summary>
public static partial class SkillAudio
{
    /// <summary>Kısa: tuş olmuyor, T doldu, mermi kalkana geldi. Uzun: onarım, kızışma, harlama.</summary>
    public static AudioStreamWav Denied { get; private set; } = null!;
    public static AudioStreamWav Charged { get; private set; } = null!;
    public static AudioStreamWav ShieldHit { get; private set; } = null!;
    public static AudioStreamWav Repair { get; private set; } = null!;
    public static AudioStreamWav HeatUp { get; private set; } = null!;
    public static AudioStreamWav Blaze { get; private set; } = null!;
    /// <summary>TOYGAR: fırlayış, sessizliğe geçiş, kanatların açılışı.</summary>
    public static AudioStreamWav Dash { get; private set; } = null!;
    public const float DashOwn = -14f, DashFoe = -6f, DashUnit = 9f;
    public static AudioStreamWav Hush { get; private set; } = null!;
    public static AudioStreamWav Wings { get; private set; } = null!;

    /// <summary>Tepesi sınırı aşan ses kırpılmaz, bütünüyle kısılır. Dalga, Sounds.Make gibi baştan sona bir kez hesaplanır.</summary>
    private static AudioStreamWav Fit(float seconds, Func<float, float> wave)
    {
        const float top = 0.92f;
        var values = new float[(int)(seconds * Sounds.Rate)];
        float peak = top;
        for (int i = 0; i < values.Length; i++) peak = Math.Max(peak, Math.Abs(values[i] = wave(i / (float)Sounds.Rate)));
        int next = 0;
        return Sounds.Make(seconds, _ => values[next++] * top / peak);
    }

    public static void Build()
    {
        if (Denied is not null) return;
        BuildThings();
        BuildMarks();
        var random = new Random(11);
        float Noise() => (float)(random.NextDouble() * 2.0 - 1.0);
        static float Tone(float hertz, float t) => MathF.Sin(MathF.Tau * hertz * t);
        static float Near(float t, float at, float fall) => t < at ? 0f : MathF.Exp(-(t - at) * fall);

        Denied = Sounds.Make(0.10f, t => (Tone(210f, t) + 0.5f * Tone(158f, t)) * MathF.Exp(-t * 38f) * 0.35f);
        Charged = Sounds.Make(0.75f, t => (Tone(587f, t) * Near(t, 0f, 9f) + Tone(880f, t) * Near(t, 0.11f, 7f) + 0.6f * Tone(1175f, t) * Near(t, 0.22f, 6f)) * 0.22f);
        float dull = 0f;
        ShieldHit = Sounds.Make(0.13f, t =>
        {
            dull += (Noise() - dull) * 0.22f;
            return (dull * 1.2f + 0.5f * Tone(330f, t) + 0.3f * Tone(497f, t)) * MathF.Exp(-t * 34f) * 0.7f;
        });

        // Onarım: anahtarın tıkırtısı, küçük bir motor ve kısa buhar.
        float hiss = 0f, body = 0f;
        Repair = Sounds.Make(2.5f, t =>
        {
            float beat = t * 7f, since = (beat - MathF.Floor(beat)) / 7f, click = MathF.Exp(-since * 170f);
            float n = Noise();
            hiss += (n - hiss) * 0.45f;
            body += (n - body) * 0.03f;
            float motor = (Tone(118f + 34f * MathF.Sin(t * 5f), t) * 0.10f + body * 0.35f) * Math.Min(1f, t * 9f);
            float steam = (n - hiss) * 0.35f * Near(t, 2.05f, 7f);
            return ((Tone(1450f, since) * 0.5f + Tone(2270f, since) * 0.3f + n * 0.25f) * click * 0.55f + motor + steam) * Math.Min(1f, (2.5f - t) * 8f);
        });

        // Kızışma: ocağın birden harlanması.
        float wind = 0f, deep = 0f;
        HeatUp = Fit(0.95f, t =>
        {
            float n = Noise(), swell = Math.Min(1f, t * 7f) * MathF.Exp(-Math.Max(0f, t - 0.16f) * 4.6f);
            wind += (n - wind) * (0.06f + 0.22f * swell);
            deep += (n - deep) * 0.02f;
            return (wind * 1.5f + deep * 2.2f + 0.25f * Tone(74f + 40f * swell, t)) * swell * 0.9f;
        });

        // Harlama: hazırlık boyunca (0,8 sn) yükselir, patlar, sonra çıtırdayarak söner.
        float roar = 0f, low = 0f, spark = 0f;
        Blaze = Fit(2.8f, t =>
        {
            float rise = Math.Clamp(t / SkillTable.Windup, 0f, 1f), after = Math.Max(0f, t - SkillTable.Windup);
            float level = (0.12f + 0.55f * rise * rise + (t > SkillTable.Windup ? 0.33f : 0f)) * MathF.Exp(-after * 1.7f);
            float n = Noise();
            roar += (n - roar) * (0.04f + 0.16f * rise);
            low += (n - low) * 0.015f;
            if (random.NextDouble() < 0.0011) spark = 1f;
            spark *= 0.988f;
            float thump = Tone(58f, after) * (t > SkillTable.Windup ? MathF.Exp(-after * 9f) : 0f);
            return (roar * 1.5f + low * 2.6f + spark * n * 0.5f) * level + thump * 0.6f;
        });

        // Fırlayış: iticinin patlaması, ardından incelip uzaklaşan hava.
        float air = 0f, thin = 0f;
        Dash = Fit(0.42f, t =>
        {
            float n = Noise(), level = Math.Min(1f, t * 60f) * MathF.Exp(-t * 9f);
            air += (n - air) * (0.10f + 0.45f * MathF.Exp(-t * 11f));
            thin += (n - thin) * 0.7f;
            return (air * 1.5f + (n - thin) * 0.5f * MathF.Exp(-t * 16f) + 0.45f * Tone(150f - 190f * t, t) * MathF.Exp(-t * 20f)) * level;
        });

        // Sessizliğe geçiş: itici kısılır, son bir soluk.
        float breath = 0f;
        Hush = Sounds.Make(0.5f, t =>
        {
            breath += (Noise() - breath) * (0.05f + 0.25f * MathF.Exp(-t * 7f));
            return (breath * 1.1f + 0.16f * Tone(520f - 520f * t, t)) * Math.Min(1f, t * 25f) * MathF.Exp(-t * 7f) * 0.8f;
        });

        // Kanat: iki itici hazırlık boyunca (0,8 sn) tizleşerek dolar, sonra kısa bir kanat çırpışı.
        float fill = 0f, turn = 0f, beatAir = 0f;
        Wings = Fit(1.7f, t =>
        {
            float rise = Math.Clamp(t / SkillTable.Windup, 0f, 1f), after = t - SkillTable.Windup, n = Noise();
            turn += (180f + 520f * rise * rise) / Sounds.Rate;
            fill += (n - fill) * (0.05f + 0.3f * rise);
            float build = after < 0f ? 0.15f + 0.85f * rise * rise : MathF.Exp(-after * 13f);
            float flap = Near(after, 0f, 10f) + 0.7f * Near(after, 0.17f, 11f) + 0.45f * Near(after, 0.34f, 12f);
            beatAir += (n - beatAir) * 0.09f;
            return (fill * 0.9f + 0.22f * MathF.Sin(MathF.Tau * turn) + 0.12f * MathF.Sin(MathF.Tau * turn * 1.5f)) * build * 0.7f + beatAir * 2.4f * flap;
        });
    }
}

/// <summary>Yetenek sesleri. Kısa olanlar öbür seslerle aynı havuzdan çalar; askeri izleyen uzun sesler ayrı sekizlidedir, adımları kesmez.</summary>
public partial class Effects
{
    private const int LongCount = 8;
    private readonly LongVoice[] _long = new LongVoice[LongCount];

    private sealed class LongVoice
    {
        public AudioStreamPlayer3D Player = null!;
        public Soldier? From;
        public SkillSlot Slot;
        public bool Tied; // Etki bitince susar
        public float Ask, Volume;
    }

    /// <summary>Askerler kurulduktan sonra çağrılır.</summary>
    public void BuildSkills()
    {
        if (!Skills.On) return;
        SkillAudio.Build();
        CutterAudio.Build();
        for (int i = 0; i < LongCount; i++) AddChild((_long[i] = new LongVoice { Player = new AudioStreamPlayer3D { AttenuationFilterCutoffHz = 6000f } }).Player);
        Skill = new SkillEffects { Name = "Yetenekler" };
        Skill.Setup(_match);
        AddChild(Skill);
        _match.SkillStarted += OnSkill;
        BuildThings();
    }

    private void DropSkills()
    {
        if (Skill is null) return;
        _match.SkillStarted -= OnSkill;
        DropThings();
    }

    public SkillEffects? Skill { get; private set; }

    /// <summary>
    /// Yeteneğin başlangıç sesi: kendi gürlüğün, başkasınınki, tam sesle duyulduğu uzaklık. 10 metredeki rakibin T'si atışını geçmez, öbürleri en az 3 dB
    /// altında kalır, hepsi adımından gürdür (SkillLevels ölçer). T'ninki hazırlıkla başlar. Karakterlerin sesleri buraya birer satır olarak eklenir.</summary>
    private void OnSkill(SkillEvent e)
    {
        Skill!.Show(e);
        if (e.Age > 0.5f) return; // Geç giren konuk, çoktan başlamış sesi duymaz.
        switch (e.Skill.Kind)
        {
            case SkillKind.Sargi: Long(e, SkillAudio.Bandage, -10f, 0.5f, 10f, tied: true); break;
            case SkillKind.Duduk: From(e.Soldier, SkillAudio.Whistle, -13f, -9f, 12f, e.Skill.Heard); break;
            case SkillKind.Semaver: Long(e, SkillAudio.Brew, -9f, -4f, 16f, tied: false); break;
            case SkillKind.DortGoz: From(e.Soldier, SkillAudio.Lenses, -13f, -3f, 11f, e.Skill.Heard); break;
            case SkillKind.Cingirak: From(e.Soldier, SkillAudio.BellSet, -12f, 0.5f, 10f, e.Skill.Heard); break;
            case SkillKind.TanVakti: Long(e, SkillAudio.Dawn, -10f, -3f, 16f, tied: false); break;
            case SkillKind.Yanki: From(e.Soldier, SkillAudio.Toss, -13f, -1.5f, 10f, e.Skill.Heard); break;
            case SkillKind.Kulak: From(e.Soldier, SkillAudio.Hark, -12f, 0f, 10f, e.Skill.Heard); break;
            case SkillKind.Gumburtu: Long(e, SkillAudio.Drum, -6f, -6f, 17f, tied: false); break;
            case SkillKind.OmuzZirhi: From(e.Soldier, SkillAudio.Plate, -12f, -2f, 10f, e.Skill.Heard); break;
            case SkillKind.Kale: Long(e, SkillAudio.Fort, -7f, -5.5f, 16f, tied: false); break;
            case SkillKind.Onarim: Long(e, SkillAudio.Repair, -10f, 1.5f, 10f, tied: true); break;
            case SkillKind.Kizisma: From(e.Soldier, SkillAudio.HeatUp, -12f, -4.5f, 8f, e.Skill.Heard); break;
            case SkillKind.Keski: Long(e, CutterAudio.Burn, -11f, -3f, 10f, tied: true); break;
            case SkillKind.Savurma: From(e.Soldier, CutterAudio.Curtain, -12f, -2.5f, 10f, e.Skill.Heard); break;
            case SkillKind.TamGuc: Long(e, CutterAudio.Surge, -11f, -3f, 15f, tied: true); break;
            case SkillKind.Harlama: Long(e, SkillAudio.Blaze, -8f, -4.5f, 16f, tied: false); break;
            case SkillKind.SessizAyak: From(e.Soldier, SkillAudio.Hush, -17f, 0f, 8f, e.Skill.Heard); break;
            case SkillKind.Kanat: Long(e, SkillAudio.Wings, -10f, -4f, 16f, tied: false); break;
        }
    }

    public void SkillDenied() => Flat(SkillAudio.Denied, -13f, 1f);
    public void SkillCharged() => Flat(SkillAudio.Charged, -12f, 1f);

    /// <summary>Askerle birlikte yürüyen uzun ses. Hepsi doluysa kulağa en uzak olan susar.</summary>
    private void Long(SkillEvent e, AudioStream stream, float own, float volume, float unit, bool tied)
    {
        Sounded?.Invoke(e.Soldier, stream);
        Vector3 ear = GetViewport().GetCamera3D()?.GlobalPosition ?? e.Soldier.GlobalPosition;
        float far = ear.DistanceTo(e.Soldier.ChestPosition);
        if (far > e.Skill.Heard) return;
        LongVoice best = _long[0];
        float worst = -1f;
        foreach (LongVoice voice in _long)
        {
            float away = !voice.Player.Playing ? float.PositiveInfinity : ear.DistanceTo(voice.Player.GlobalPosition);
            if (away > worst) (best, worst) = (voice, away);
        }
        if (worst < far) return;
        (best.From, best.Slot, best.Tied, best.Ask) = (e.Soldier, e.Slot, tied, 0f);
        best.Player.Stream = stream;
        best.Player.VolumeDb = best.Volume = e.Soldier.IsLocal ? own : volume;
        best.Player.MaxDb = best.Volume;
        best.Player.UnitSize = unit;
        best.Player.MaxDistance = e.Skill.Heard;
        Place(best, 0f);
        best.Player.Play();
    }

    private readonly HashSet<Soldier> _dashing = [];

    /// <summary>Fırlayış sesi durum baytından başlar: SEKİŞ'te ve KANAT'ın her fırlamasında, her bilgisayarda aynı yoldan.</summary>
    private void HearDashes()
    {
        foreach (Soldier soldier in _match.Soldiers)
        {
            if (!soldier.Alive || !soldier.Skill.Dash) _dashing.Remove(soldier);
            else if (_dashing.Add(soldier)) From(soldier, SkillAudio.Dash, SkillAudio.DashOwn, SkillAudio.DashFoe, SkillAudio.DashUnit, SkillTable.Of(SkillKind.Sekis)!.Heard);
        }
    }

    private void Place(LongVoice voice, float dt)
    {
        voice.Player.GlobalPosition = voice.From!.IsLocal ? GetViewport().GetCamera3D()?.GlobalPosition ?? voice.From.EyePosition : voice.From.ChestPosition;
        if ((voice.Ask -= dt) > 0f) return;
        voice.Ask = 0.25f; // Köşeyi dönünce sesin boğukluğu da değişir.
        voice.Player.Bus = Hearing.BusAt(this, voice.Player.GlobalPosition);
    }

    private void StepSkills(float dt)
    {
        if (Skill is null) return;
        HearDashes();
        StepThings(dt);
        foreach (LongVoice voice in _long)
        {
            if (voice.From is null) continue;
            if (!voice.Player.Playing)
            {
                voice.From = null;
                continue;
            }
            Place(voice, dt);
            bool over = !voice.From.Alive || voice.Tied && voice.Player.GetPlaybackPosition() > (voice.Slot == SkillSlot.Power ? SkillTable.Windup + 0.4f : 0.4f) && !voice.From.Skill.Active(voice.Slot);
            if (!over) continue;
            voice.Player.VolumeDb -= 90f * dt; // Çıtlamadan söner.
            if (voice.Player.VolumeDb < voice.Volume - 40f) voice.Player.Stop();
        }
    }
}
