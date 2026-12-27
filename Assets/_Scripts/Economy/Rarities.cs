using System;
using UnityEngine;
using Random = UnityEngine.Random;

public enum Rarity { Common, Rare, Epic, Legendary, Mythic }

// How often each rarity turns up, what it costs, and how strong a combined weapon becomes.
// The numbers are in _SOs/Resources/Rarities and the Economy Settings asset.
public static class Rarities {
    public const Rarity HIGHEST = Rarity.Mythic;
    private const float USUAL_ODDS = 5f;

    private static readonly Rarity[] All = (Rarity[])Enum.GetValues(typeof(Rarity));

    private static float[] Odds(int wave) => Array.ConvertAll(All, r => GameData.Rarity(r).ChanceAt(wave));

    // Common enough at this wave for an offer to copy a carried weapon of that rarity.
    public static bool IsUsual(Rarity rarity, int wave) => GameData.Rarity(rarity).ChanceAt(wave) >= USUAL_ODDS;

    public static Rarity Roll(int wave) {
        float[] odds = Odds(wave);
        float luck = PlayerStats.Instance.LuckFactor;
        float total = 0f;
        for (int i = 0; i < odds.Length; i++) {
            if (i >= (int)Rarity.Epic) odds[i] *= luck;
            total += odds[i];
        }
        float roll = Random.value * total;
        for (int i = 0; i < odds.Length; i++) {
            if (roll < odds[i]) return (Rarity)i;
            roll -= odds[i];
        }
        return Rarity.Common;
    }

    public static int Price(Rarity rarity, int wave) {
        float growth = 1f + GameData.Economy.PriceGrowthPerWave / 100f * Mathf.Max(0, wave - 1);
        return Mathf.RoundToInt(GameData.Rarity(rarity).Price * growth * Characters.PriceMultiplier);
    }

    public static float CureMultiplier(int steps) => Mathf.Pow(1f + GameData.Economy.CurePerRarity / 100f, steps);
    public static float CooldownMultiplier(int steps) => Mathf.Pow(1f - GameData.Economy.CooldownPerRarity / 100f, steps);

    public static Color ColorOf(Rarity rarity) => GameData.Rarity(rarity).Color;
}
