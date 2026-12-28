using System;
using Godot;

namespace Estergon;

/// <summary>ÇERİ ile TUNGA'nın ve yerdeki nesnelerin hesapla üretilen sesleri.</summary>
public static partial class SkillAudio
{
    public static AudioStreamWav Bandage { get; private set; } = null!;
    public static AudioStreamWav Whistle { get; private set; } = null!;
    public static AudioStreamWav Brew { get; private set; } = null!;
    public static AudioStreamWav Simmer { get; private set; } = null!;
    public static AudioStreamWav Clink { get; private set; } = null!;
    public static AudioStreamWav Shatter { get; private set; } = null!;
    public static AudioStreamWav Plate { get; private set; } = null!;
    public static AudioStreamWav Foam { get; private set; } = null!;
    public static AudioStreamWav Fort { get; private set; } = null!;

    private static void BuildThings()
    {
        var random = new Random(23);
        float Noise() => (float)(random.NextDouble() * 2.0 - 1.0);
        static float Tone(float hertz, float t) => MathF.Sin(MathF.Tau * hertz * t);
        static float After(float t, float at, float fall) => t < at ? 0f : MathF.Exp(-(t - at) * fall);
        static float Metal(float t, float hertz) => Tone(hertz, t) + 0.6f * Tone(hertz * 1.51f, t) + 0.4f * Tone(hertz * 2.37f, t) + 0.25f * Tone(hertz * 3.13f, t);

        // Sargı: bezin yırtılışı, sonra dört sarım.
        float low = 0f, high = 0f;
        Bandage = Sounds.Make(2f, t =>
        {
            float n = Noise();
            low += (n - low) * 0.18f;
            high += (n - high) * 0.6f;
            float rip = t < 0.28f ? (0.5f + 0.5f * MathF.Sin(t * 420f)) * MathF.Sin(t / 0.28f * MathF.PI) : 0f, turn = 0f;
            for (int i = 0; i < 4; i++) if (t - (0.45f + i * 0.37f) is >= 0f and < 0.3f and var s) turn = MathF.Sin(s / 0.3f * MathF.PI);
            return (n - low) * rip * 0.7f + (high - low) * turn * turn * 0.6f;
        });

        // Düdük: içinde bilyesi dönen, iki kısa soluk. Perdesi titrer, soluk azalırken düşer: kulağı tırmalayan düz bir tiz olmaz.
        float phase = 0f, soft = 0f;
        Whistle = Sounds.Make(0.70f, t =>
        {
            float breath = Math.Clamp(MathF.Min(t / 0.03f, (0.17f - t) / 0.05f), 0f, 1f) + Math.Clamp(MathF.Min((t - 0.25f) / 0.04f, (0.66f - t) / 0.24f), 0f, 1f), ball = MathF.Sin(MathF.Tau * 27f * t);
            phase += (2080f + 190f * breath + 170f * ball) / 32000f;
            soft += (Noise() - soft) * 0.35f;
            return (MathF.Sin(MathF.Tau * phase) + 0.10f * MathF.Sin(MathF.Tau * phase * 2f) + 0.35f * soft) * breath * (0.62f + 0.38f * ball) * 0.42f;
        });

        // Semaver: hazırlık boyunca yükselen buhar, sonra pirincin yere konuşu ve bir fokurtu.
        float hiss = 0f, bubble = 0f;
        Brew = Fit(2.4f, t =>
        {
            float n = Noise(), rise = Math.Clamp(t / SkillTable.Windup, 0f, 1f), set = t - SkillTable.Windup;
            hiss += (n - hiss) * 0.5f;
            bubble += (n - bubble) * 0.02f;
            float steam = (n - hiss) * 0.35f * (set < 0f ? rise * rise : MathF.Exp(-set * 2.2f)), kettle = Tone(620f + 520f * rise, t) * 0.12f * (set < 0f ? rise : MathF.Exp(-set * 9f));
            float clang = set < 0f ? 0f : Metal(set, 410f) * MathF.Exp(-set * 8f) * 0.28f + Tone(95f, set) * MathF.Exp(-set * 22f) * 0.6f;
            return steam + kettle + clang + (set > 0.1f ? bubble * 2.2f * MathF.Exp(-(set - 0.1f) * 1.4f) : 0f);
        });

        // Fokurtu: aralıksız döner.
        float drop = 1f, pitch = 400f, murmur = 0f;
        Simmer = Sounds.Make(2f, t =>
        {
            if (random.NextDouble() < 0.0006) (drop, pitch) = (0f, 260f + 300f * (float)random.NextDouble());
            drop += 1f / 32000f;
            float n = Noise();
            murmur += (n - murmur) * 0.12f;
            return Tone(pitch * (1f + drop * 5f), drop) * MathF.Exp(-drop * 45f) * 0.4f + murmur * 0.22f;
        });
        (Simmer.LoopMode, Simmer.LoopEnd) = (AudioStreamWav.LoopModeEnum.Forward, 2 * 32000 - 220);

        Clink = Sounds.Make(0.35f, t => Metal(t, 1180f) * MathF.Exp(-t * 17f) * 0.28f);
        float dust = 0f;
        Shatter = Sounds.Make(1.3f, t =>
        {
            float n = Noise();
            dust += (n - dust) * 0.4f;
            return Metal(t, 370f) * MathF.Exp(-t * 6f) * 0.24f + Metal(t, 2050f) * (After(t, 0.03f, 20f) + 0.7f * After(t, 0.14f, 22f) + 0.5f * After(t, 0.27f, 24f)) * 0.2f + (n - dust) * MathF.Exp(-t * 4f) * 0.4f;
        });

        // Omuz zırhı: iki levha yerine oturur.
        Plate = Sounds.Make(0.6f, t => Metal(t, 520f) * After(t, 0f, 26f) * 0.3f + Metal(Math.Max(0f, t - 0.17f), 690f) * After(t, 0.17f, 18f) * 0.3f + Noise() * (After(t, 0f, 90f) + After(t, 0.17f, 90f)) * 0.35f);

        // Köpük: basınçlı fışkırma, sonra sönen çıtırtı.
        float jet = 0f, pop = 0f;
        Foam = Fit(1.9f, t =>
        {
            float n = Noise(), push = Math.Clamp(t * 18f, 0f, 1f) * MathF.Exp(-Math.Max(0f, t - 0.35f) * 7f);
            jet += (n - jet) * 0.3f;
            if (random.NextDouble() < 0.006) pop = 1f;
            pop *= 0.96f;
            return jet * push * 1.3f + pop * n * 0.22f * MathF.Exp(-t * 1.1f);
        });

        // Kale: hazırlıkta ağır levhalar yaklaşır, sonunda kapanır.
        float ground = 0f;
        Fort = Fit(2.2f, t =>
        {
            float rise = Math.Clamp(t / SkillTable.Windup, 0f, 1f), shut = t - SkillTable.Windup;
            ground += (Noise() - ground) * 0.03f;
            float steps = Metal(t, 210f) * After(t, 0.02f, 11f) * 0.2f + Metal(Math.Max(0f, t - 0.4f), 250f) * After(t, 0.4f, 11f) * 0.28f;
            return steps + ground * 2.4f * rise * (shut < 0f ? 1f : MathF.Exp(-shut * 5f)) + (shut < 0f ? 0f : (Tone(62f, shut) * 0.6f + Tone(196f, shut) * 0.35f + Metal(shut, 165f) * 0.45f) * MathF.Exp(-shut * 5f));
        });
    }
}

public partial class Effects
{
    /// <summary>Yerdeki nesnenin durduğu yerde dönen sesi (fokurtu, tıkırtı). Nesne kalkınca susar.</summary>
    private readonly (AudioStreamPlayer3D Player, SkillObject? Of)[] _hums = new (AudioStreamPlayer3D, SkillObject?)[8];
    private float _humAsk;

    private void BuildThings()
    {
        for (int i = 0; i < _hums.Length; i++) AddChild((_hums[i] = (new AudioStreamPlayer3D { AttenuationFilterCutoffHz = 6000f }, null)).Player);
        _match.ObjectPlaced += OnPlaced;
        _match.ObjectStruck += OnStruck;
        _match.ObjectOver += OnOver;
    }

    private void DropThings()
    {
        _match.ObjectPlaced -= OnPlaced;
        _match.ObjectStruck -= OnStruck;
        _match.ObjectOver -= OnOver;
    }

    private void OnPlaced(SkillObject thing)
    {
        switch (thing.Kind)
        {
            case SkillKind.Semaver: Hum(thing, SkillAudio.Simmer, -10f, 3f, 18f); break;
            case SkillKind.Kopuk when thing.Age < 0.5f: Voice(SkillAudio.Foam, thing.Place + Vector3.Up * 0.4f, -4.5f, 7f, reach: SkillTable.Of(thing.Kind)!.Heard, top: -4f); break;
        }
    }

    private void OnStruck(SkillObject thing, Vector3 at) => Voice(SkillAudio.Clink, at, -3f, 6f, reach: 35f, top: 0f);

    private void OnOver(SkillObject thing, bool broken)
    {
        OnMarkOver(thing);
        for (int i = 0; i < _hums.Length; i++)
        {
            if (_hums[i].Of != thing) continue;
            _hums[i].Of = null;
            _hums[i].Player.Stop();
        }
        if (broken) Voice(SkillAudio.Shatter, thing.Place + Vector3.Up * 0.5f, -2.5f, 9f, reach: 45f, top: -2.5f);
    }

    /// <summary>Nesneye bağlı, aralıksız ses. stream döngülü olmalıdır.</summary>
    private void Hum(SkillObject thing, AudioStream stream, float volume, float unit, float reach)
    {
        for (int i = 0; i < _hums.Length; i++)
        {
            if (_hums[i].Of is not null) continue;
            _hums[i].Of = thing;
            AudioStreamPlayer3D player = _hums[i].Player;
            (player.Stream, player.VolumeDb, player.MaxDb, player.UnitSize, player.MaxDistance) = (stream, volume, volume, unit, reach);
            player.GlobalPosition = thing.Place + Vector3.Up * 0.6f;
            player.Bus = Hearing.BusAt(this, player.GlobalPosition);
            player.Play();
            return;
        }
    }

    private void StepThings(float dt)
    {
        StepMarks(dt);
        if ((_humAsk -= dt) > 0f) return;
        _humAsk = 0.25f;
        foreach ((AudioStreamPlayer3D player, SkillObject? of) in _hums) if (of is not null) player.Bus = Hearing.BusAt(this, player.GlobalPosition);
    }
}
