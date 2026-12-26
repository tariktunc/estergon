using System;
using System.Collections.Generic;
using Godot;

namespace KasabaCephesi;

/// <summary>Kodla üretilen geçici sesler (4. aşamada ücretsiz ses kayıtlarıyla değişecek) ve maç sonu müzikleri.</summary>
public static class Sounds
{
    private const int Rate = 32000;

    public static AudioStreamWav Shot { get; private set; } = null!;
    public static AudioStreamWav Step { get; private set; } = null!;
    public static AudioStreamWav Impact { get; private set; } = null!;
    public static AudioStreamWav HitMark { get; private set; } = null!;
    public static AudioStreamWav Kill { get; private set; } = null!;
    public static AudioStreamWav Hurt { get; private set; } = null!;
    public static AudioStreamWav Click { get; private set; } = null!;

    private const string WinFile = "res://Varliklar/muzik/kazanma.ogg", LossFile = "res://Varliklar/muzik/kaybetme.ogg";

    public static AudioStream Win { get; private set; } = null!;
    public static AudioStream Loss { get; private set; } = null!;

    /// <summary>Açılışta arka planda yüklenecek dosyalar.</summary>
    public static IEnumerable<string> Files => [WinFile, LossFile];

    public static void Load() => (Win, Loss) = (GD.Load<AudioStream>(WinFile), GD.Load<AudioStream>(LossFile));

    /// <summary>Biten maçın bu bilgisayardaki oyuncuya göre müziği. Berabere kalınca ve oyuncu yokken müzik yok.</summary>
    public static AudioStream? MusicOf(Match match) => match.LocalSoldier is null || match.Won is not { } won ? null : won ? Win : Loss;

    public static void Build()
    {
        if (Shot is not null) return;
        var random = new Random(5);
        float Noise() => (float)(random.NextDouble() * 2.0 - 1.0);

        float low = 0f, mid = 0f;
        Shot = Make(0.55f, t =>
        {
            float n = Noise();
            low += (n - low) * 0.07f;
            mid += (n - mid) * 0.35f;
            float crack = n * MathF.Exp(-t * 95f) * 0.9f;
            float body = mid * MathF.Exp(-t * 24f) * 1.1f;
            float tail = low * MathF.Exp(-t * 7f) * 1.5f;
            float thump = MathF.Sin(MathF.Tau * (62f + 90f * MathF.Exp(-t * 40f)) * t) * MathF.Exp(-t * 19f) * 0.9f;
            return MathF.Tanh((crack + body + tail + thump) * 1.5f) * 0.85f;
        });
        low = 0f;
        Step = Make(0.14f, t =>
        {
            low += (Noise() - low) * 0.16f;
            return low * MathF.Exp(-t * 36f) * 1.5f + MathF.Sin(MathF.Tau * 75f * t) * MathF.Exp(-t * 45f) * 0.35f;
        });
        mid = 0f;
        Impact = Make(0.16f, t =>
        {
            mid += (Noise() - mid) * 0.5f;
            return mid * MathF.Exp(-t * 42f) * 0.9f;
        });
        HitMark = Make(0.05f, t => MathF.Sin(MathF.Tau * 1900f * t) * MathF.Exp(-t * 75f) * 0.5f);
        Kill = Make(0.22f, t => (MathF.Sin(MathF.Tau * 880f * t) + 0.6f * MathF.Sin(MathF.Tau * 1320f * t)) * MathF.Exp(-t * 17f) * 0.35f);
        low = 0f;
        Hurt = Make(0.2f, t =>
        {
            low += (Noise() - low) * 0.1f;
            return (low * 1.4f + MathF.Sin(MathF.Tau * 95f * t) * 0.6f) * MathF.Exp(-t * 20f);
        });
        Click = Make(0.05f, t => (Noise() * 0.5f + MathF.Sin(MathF.Tau * 2600f * t) * 0.4f) * MathF.Exp(-t * 130f));
    }

    private static AudioStreamWav Make(float seconds, Func<float, float> wave)
    {
        int count = (int)(seconds * Rate);
        var data = new byte[count * 2];
        for (int i = 0; i < count; i++)
        {
            float fade = Math.Min(1f, (count - i) / 200f); // Sondaki çıtlamayı önler.
            short value = (short)(Math.Clamp(wave(i / (float)Rate) * fade, -1f, 1f) * 32000f);
            data[i * 2] = (byte)(value & 0xff);
            data[i * 2 + 1] = (byte)((value >> 8) & 0xff);
        }
        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Data = data };
    }
}
