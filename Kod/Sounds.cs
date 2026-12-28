using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Oyunun sesleri: gerçek kayıtlar (Varliklar/ses), kodla üretilen isabet sesleri ve maç sonu müzikleri.</summary>
public static partial class Sounds
{
    private const int Rate = 32000;

    public static AudioStreamWav Impact { get; private set; } = null!;
    public static AudioStreamWav HitMark { get; private set; } = null!;
    public static AudioStreamWav Kill { get; private set; } = null!;
    public static AudioStreamWav Hurt { get; private set; } = null!;

    // Kayıtlar. Birden çok çeşidi olan ses kendi içinden rastgele seçer, aynısını art arda çalmaz.
    /// <summary>Adımlar: Footing sırasıyla her zeminin kayıtları.</summary>
    public static AudioStream[][] Steps { get; private set; } = null!;
    public static AudioStream Jump { get; private set; } = null!;
    public static AudioStream Land { get; private set; } = null!;
    public static AudioStream LandSand { get; private set; } = null!;
    public static AudioStream Slide { get; private set; } = null!;
    /// <summary>Pompalıya giren tek fişek.</summary>
    public static AudioStream ShellIn { get; private set; } = null!;
    /// <summary>Makineli tüfeğin kapağı.</summary>
    public static AudioStream Lid { get; private set; } = null!;
    public static AudioStream PistolDraw { get; private set; } = null!;
    public static AudioStream WeaponPickup { get; private set; } = null!;
    public static AudioStream WeaponDrop { get; private set; } = null!;
    public static AudioStream KnifeSwing { get; private set; } = null!;
    public static AudioStream KnifeHit { get; private set; } = null!;
    public static AudioStream KnifeWall { get; private set; } = null!;
    public static AudioStream KnifeDraw { get; private set; } = null!;
    // Tokat: Kaynak/ses/tokat.py hesaplar. Vuruş ile duvar, elin varacağı ana kadar (0,085 sn) sessiz başlar.
    public static AudioStream SlapSwing { get; private set; } = null!;
    public static AudioStream SlapHit { get; private set; } = null!;
    public static AudioStream SlapWall { get; private set; } = null!;

    /// <summary>Kaydı olan ilk sekiz silahın sesleri, WeaponKind sırasıyla (karabina, makineli, nişancı, tabanca, bıçak, tüfek, pompalı, makineli tüfek).</summary>
    private static AudioStream[] _shots = null!, _draws = null!, _magazinesOut = null!, _magazinesIn = null!;
    public static AudioStream ShotOf(WeaponKind kind) => Of(_shots, kind);
    public static AudioStream DrawOf(WeaponKind kind) => Of(_draws, kind);
    public static AudioStream MagazineOutOf(WeaponKind kind) => Of(_magazinesOut, kind);
    public static AudioStream MagazineInOf(WeaponKind kind) => Of(_magazinesIn, kind);
    /// <summary>Kendi kaydı olmayan silah, WeaponSpec.Voice'takinin sesini kullanır.</summary>
    private static AudioStream Of(AudioStream[] list, WeaponKind kind) => list[(int)(Arsenal.Of(kind) is var gun ? gun.Voice ?? gun.Kind : kind)];

    // Bombalar
    public static AudioStream GrenadePin { get; private set; } = null!;
    public static AudioStream GrenadeThrow { get; private set; } = null!;
    public static AudioStream GrenadeBounce { get; private set; } = null!;
    public static AudioStream Explosion { get; private set; } = null!;
    public static AudioStream FlashBang { get; private set; } = null!;
    public static AudioStream EarRing { get; private set; } = null!;
    public static AudioStream FireBreak { get; private set; } = null!;
    public static AudioStream FireLoop { get; private set; } = null!;
    public static AudioStream SmokeHiss { get; private set; } = null!;

    private const string WinFile = "res://Varliklar/muzik/kazanma.ogg", LossFile = "res://Varliklar/muzik/kaybetme.ogg";

    public static AudioStream Win { get; private set; } = null!;
    public static AudioStream Loss { get; private set; } = null!;

    /// <summary>Varliklar/ses altındaki kayıtlar ve çeşit sayıları; çeşidi olanların adı _1, _2 diye biter.</summary>
    private static readonly Dictionary<string, int> Records = new()
    {
        ["adim_tas.wav"] = 8, ["adim_kum.wav"] = 8, ["adim_ahsap.wav"] = 6, ["adim_metal.wav"] = 6,
        ["zipla.wav"] = 3, ["inis_tas.wav"] = 3, ["inis_kum.wav"] = 3, ["kayma.wav"] = 2,
        ["karabina_atis.wav"] = 2, ["karabina_cek.wav"] = 1, ["karabina_sarjor_cikar.wav"] = 1, ["karabina_sarjor_tak.wav"] = 1,
        ["makineli_atis.wav"] = 3, ["makineli_cek.wav"] = 1, ["makineli_sarjor_cikar.wav"] = 1, ["makineli_sarjor_tak.wav"] = 1,
        ["nisanci_atis.wav"] = 2, ["nisanci_cek.wav"] = 1, ["nisanci_sarjor_cikar.wav"] = 1, ["nisanci_sarjor_tak.wav"] = 1,
        ["tabanca_atis.wav"] = 3, ["tabanca_cek.wav"] = 1, ["tabanca_sarjor_cikar.wav"] = 1, ["tabanca_sarjor_tak.wav"] = 1,
        ["tufek_atis.wav"] = 1, ["tufek_cek.wav"] = 1, ["tufek_sarjor_cikar.wav"] = 1, ["tufek_sarjor_tak.wav"] = 1,
        ["pompali_atis.wav"] = 1, ["pompali_cek.wav"] = 1, ["pompali_sarjor_cikar.wav"] = 1, ["pompali_fisek.wav"] = 3,
        ["agir_atis.wav"] = 1, ["agir_cek.wav"] = 1, ["agir_kapak.wav"] = 1, ["agir_sarjor_cikar.wav"] = 1, ["agir_sarjor_tak.wav"] = 1,
        ["silah_al.wav"] = 1, ["silah_dusme.wav"] = 2,
        ["bicak_cek.wav"] = 1, ["bicak_salla.wav"] = 3, ["bicak_et.wav"] = 3, ["bicak_duvar.wav"] = 2,
        ["tokat_salla.wav"] = 3, ["tokat_vur.wav"] = 3, ["tokat_duvar.wav"] = 2,
        ["bomba_pim.wav"] = 1, ["bomba_at.wav"] = 3, ["bomba_sek.wav"] = 3,
        ["patlama.ogg"] = 1, ["flas.ogg"] = 1, ["cinlama.ogg"] = 1, ["sise_kir.ogg"] = 1, ["ates.ogg"] = 1, ["sis.ogg"] = 1,
    };

    /// <summary>Açılışta arka planda yüklenecek dosyalar.</summary>
    public static IEnumerable<string> Files => Records.Keys.SelectMany(Paths).Append(WinFile).Append(LossFile);

    private static IEnumerable<string> Paths(string record) => Records[record] == 1 ? [$"res://Varliklar/ses/{record}"]
        : Enumerable.Range(1, Records[record]).Select(i => $"res://Varliklar/ses/{record.Insert(record.IndexOf('.'), $"_{i}")}");

    public static void Load()
    {
        Build();
        (Win, Loss) = (GD.Load<AudioStream>(WinFile), GD.Load<AudioStream>(LossFile));
        static AudioStream[] Each(string record) => [.. Paths(record).Select(path => GD.Load<AudioStream>(path))];
        static AudioStream Any(string record)
        {
            AudioStream[] takes = Each(record);
            if (takes.Length == 1) return takes[0];
            var any = new AudioStreamRandomizer { PlaybackMode = AudioStreamRandomizer.PlaybackModeEnum.RandomNoRepeats };
            foreach (AudioStream take in takes) any.AddStream(-1, take);
            return any;
        }
        Steps = [Each("adim_tas.wav"), Each("adim_kum.wav"), Each("adim_ahsap.wav"), Each("adim_metal.wav")];
        (Jump, Land, LandSand, Slide) = (Any("zipla.wav"), Any("inis_tas.wav"), Any("inis_kum.wav"), Any("kayma.wav"));
        (PistolDraw, WeaponPickup, WeaponDrop) = (Any("tabanca_cek.wav"), Any("silah_al.wav"), Any("silah_dusme.wav"));
        (KnifeDraw, KnifeSwing, KnifeHit, KnifeWall) = (Any("bicak_cek.wav"), Any("bicak_salla.wav"), Any("bicak_et.wav"), Any("bicak_duvar.wav"));
        (SlapSwing, SlapHit, SlapWall) = (Any("tokat_salla.wav"), Any("tokat_vur.wav"), Any("tokat_duvar.wav"));
        (GrenadePin, GrenadeThrow, GrenadeBounce) = (Any("bomba_pim.wav"), Any("bomba_at.wav"), Any("bomba_sek.wav"));
        (Explosion, FlashBang, EarRing) = (Any("patlama.ogg"), Any("flas.ogg"), Any("cinlama.ogg"));
        (FireBreak, FireLoop, SmokeHiss) = (Any("sise_kir.ogg"), Any("ates.ogg"), Any("sis.ogg"));
        ((AudioStreamOggVorbis)FireLoop).Loop = true;
        (ShellIn, Lid) = (Any("pompali_fisek.wav"), Any("agir_kapak.wav"));
        _shots = [Any("karabina_atis.wav"), Any("makineli_atis.wav"), Any("nisanci_atis.wav"), Any("tabanca_atis.wav"), KnifeSwing, Any("tufek_atis.wav"), Any("pompali_atis.wav"), Any("agir_atis.wav")];
        _draws = [Any("karabina_cek.wav"), Any("makineli_cek.wav"), Any("nisanci_cek.wav"), PistolDraw, KnifeDraw, Any("tufek_cek.wav"), Any("pompali_cek.wav"), Any("agir_cek.wav")];
        _magazinesOut = [Any("karabina_sarjor_cikar.wav"), Any("makineli_sarjor_cikar.wav"), Any("nisanci_sarjor_cikar.wav"), Any("tabanca_sarjor_cikar.wav"), KnifeDraw, Any("tufek_sarjor_cikar.wav"), Any("pompali_sarjor_cikar.wav"), Any("agir_sarjor_cikar.wav")];
        _magazinesIn = [Any("karabina_sarjor_tak.wav"), Any("makineli_sarjor_tak.wav"), Any("nisanci_sarjor_tak.wav"), Any("tabanca_sarjor_tak.wav"), KnifeDraw, Any("tufek_sarjor_tak.wav"), ShellIn, Any("agir_sarjor_tak.wav")];
    }

    /// <summary>Biten maçın bu bilgisayardaki oyuncuya göre müziği. Berabere kalınca ve oyuncu yokken müzik yok.</summary>
    public static AudioStream? MusicOf(Match match) => match.LocalSoldier is null || match.Won is not { } won ? null : won ? Win : Loss;

    /// <summary>İsabet sesleri kodla üretilir.</summary>
    private static void Build()
    {
        var random = new Random(5);
        float Noise() => (float)(random.NextDouble() * 2.0 - 1.0);

        float low = 0f, mid = 0f;
        Impact = Make(0.16f, t =>
        {
            mid += (Noise() - mid) * 0.5f;
            return mid * MathF.Exp(-t * 42f) * 0.9f;
        });
        HitMark = Make(0.05f, t => MathF.Sin(MathF.Tau * 1900f * t) * MathF.Exp(-t * 75f) * 0.5f);
        Kill = Make(0.22f, t => (MathF.Sin(MathF.Tau * 880f * t) + 0.6f * MathF.Sin(MathF.Tau * 1320f * t)) * MathF.Exp(-t * 17f) * 0.35f);
        Hurt = Make(0.2f, t =>
        {
            low += (Noise() - low) * 0.1f;
            return (low * 1.4f + MathF.Sin(MathF.Tau * 95f * t) * 0.6f) * MathF.Exp(-t * 20f);
        });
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
