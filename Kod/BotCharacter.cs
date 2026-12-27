using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Keskin nişancı ruhlu, çevik, sinsi, avcı, acemi ve bölgeci (yalnız kapmacada).</summary>
public enum BotStyle : byte { Sharp, Agile, Sneaky, Hunter, Rookie, Holder }

/// <summary>
/// Botun huyu: maç başında verilir, maç boyunca değişmez. Reaction ile Aim seviyenin sayılarını çarpar (küçük iyidir),
/// ötekiler 0-1 arasıdır (büyük çoktur). Botlar bu yüzden aynı seviyede bile birbirine benzemez.
/// </summary>
/// <param name="Reaction">Tepki süresinin çarpanı.</param>
/// <param name="Aim">Nişan hatasının çarpanı.</param>
/// <param name="Moves">Hareket: yana kayma sıklığı, kayma, koşma.</param>
/// <param name="Awareness">Farkındalık: görüş açısı ve uzaklığı, işitme, sesin yerini doğru kestirme.</param>
/// <param name="Courage">Cesaret: ateş altında ilerleme, yaralıyken geri çekilmeme.</param>
/// <param name="Stealth">Sinsilik: kenar yollar, yakında sessiz yürüme, fark edilmeden önce bekleyip nişanı oturtma.</param>
public sealed record BotCharacter(BotStyle Style, float Reaction, float Aim, float Moves, float Awareness, float Courage, float Stealth)
{
    private static readonly BotCharacter[] Kinds =
    [
        new(BotStyle.Sharp, 0.85f, 0.66f, 0.2f, 0.65f, 0.4f, 0.3f),
        new(BotStyle.Agile, 0.9f, 1.05f, 1f, 0.65f, 0.85f, 0.15f),
        new(BotStyle.Sneaky, 0.95f, 0.76f, 0.55f, 0.85f, 0.4f, 1f),
        new(BotStyle.Hunter, 1f, 1f, 0.6f, 0.9f, 0.9f, 0.1f),
        new(BotStyle.Rookie, 1.5f, 1.65f, 0.15f, 0.2f, 0.5f, 0f),
        new(BotStyle.Holder, 1f, 0.95f, 0.4f, 0.7f, 0.6f, 0.2f),
    ];

    /// <summary>Takımları eşitlemek için kabaca güç: iyi nişan, çabuk tepki, hareket ve farkındalık.</summary>
    public float Power => 1f / Aim + 0.6f / Reaction + 0.5f * Moves + 0.4f * Awareness;

    public bool Is(BotStyle style) => Style == style;

    /// <summary>
    /// Maçtaki her yere bir huy dağıtır; sonuç yalnız tohuma bağlıdır. İki takım aynı huyları alır, yalnız sıraları başkadır:
    /// toplam güç eşit çıkar. İnsanın oturduğu yere takımın ortalama huyu düşer ki yokluğu dengeyi bozmasın.
    /// </summary>
    public static BotCharacter[] Roster(MatchSettings settings, IReadOnlyList<Slot> slots, ulong seed)
    {
        var rng = new RandomNumberGenerator { Seed = seed };
        int size = Math.Max(1, slots.Count / 2);
        BotCharacter[] team = [.. Mix(settings.Difficulty, settings.Mode, size, rng).Select(style => Personal(style, rng))];
        var all = new BotCharacter[slots.Count];
        for (int side = 0; side < 2; side++)
        {
            var left = team.ToList();
            Shuffle(left, rng);
            int[] places = [.. Enumerable.Range(0, slots.Count).Where(i => i / size == side)];
            foreach (int i in places.Where(i => slots[i].Kind == SlotKind.Player))
            {
                float middle = left.Average(c => c.Power);
                left.Remove(all[i] = left.MinBy(c => Mathf.Abs(c.Power - middle))!);
            }
            foreach (int i in places.Where(i => slots[i].Kind != SlotKind.Player))
            {
                all[i] = left[^1];
                left.RemoveAt(left.Count - 1);
            }
        }
        return all;
    }

    /// <summary>
    /// Seviyeye göre karışım. KOLAY: çoğu acemi, en çok bir iyi. ORTA: her huydan. ZOR: çoğu iyi, ama takımda bir acemi hep vardır.
    /// Baştakiler küçük takımlarda da bulunur.
    /// </summary>
    private static IEnumerable<BotStyle> Mix(Difficulty difficulty, GameMode mode, int size, RandomNumberGenerator rng)
    {
        var good = new List<BotStyle> { BotStyle.Sharp, BotStyle.Agile, BotStyle.Sneaky };
        Shuffle(good, rng);
        BotStyle fourth = mode == GameMode.Conquest ? BotStyle.Holder : BotStyle.Hunter;
        BotStyle[] list = difficulty switch
        {
            Difficulty.Easy => [BotStyle.Rookie, BotStyle.Hunter, BotStyle.Rookie, good[0], BotStyle.Rookie, BotStyle.Rookie, fourth, BotStyle.Rookie],
            Difficulty.Hard => [good[0], BotStyle.Rookie, good[1], good[2], fourth, good[0], good[1], good[2]],
            _ => [BotStyle.Hunter, BotStyle.Rookie, good[0], good[1], good[2], fourth, BotStyle.Rookie, BotStyle.Hunter],
        };
        return Enumerable.Range(0, size).Select(i => list[i % list.Length]);
    }

    /// <summary>Aynı huydaki iki bot da birbirinin eşi olmasın diye küçük kişisel sapma.</summary>
    private static BotCharacter Personal(BotStyle style, RandomNumberGenerator rng)
    {
        float Near(float value) => value * rng.RandfRange(0.93f, 1.07f);
        float Share(float value) => Mathf.Clamp(value + rng.RandfRange(-0.06f, 0.06f), 0f, 1f);
        BotCharacter kind = Kinds[(int)style];
        return new BotCharacter(style, Near(kind.Reaction), Near(kind.Aim), Share(kind.Moves), Share(kind.Awareness), Share(kind.Courage), Share(kind.Stealth));
    }

    private static void Shuffle<T>(List<T> list, RandomNumberGenerator rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.RandiRange(0, i);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
