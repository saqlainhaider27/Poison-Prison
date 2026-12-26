using UnityEngine;

public enum Rarity { Common, Rare, Epic, Legendary, Mythic }

// How often each rarity turns up, what it costs, and how strong a combined weapon becomes.
public static class Rarities {
    public const Rarity HIGHEST = Rarity.Mythic;
    private const float CURE_PER_STEP = 1.35f;
    private const float COOLDOWN_PER_STEP = 0.95f;
    private const float PRICE_GROWTH = 0.05f;
    private const float USUAL_ODDS = 5f;
    private const float LUCK_PER_POINT = 1.01f;

    private static readonly int[] Prices = { 20, 40, 75, 130, 220 };

    private static float[] Odds(int wave) {
        if (wave < 5) return new[] { 75f, 23f, 2f, 0f, 0f };
        if (wave < 10) return new[] { 55f, 32f, 11f, 2f, 0f };
        if (wave < 15) return new[] { 38f, 35f, 20f, 6f, 1f };
        return new[] { 25f, 33f, 26f, 13f, 3f };
    }

    // Common enough at this wave for an offer to copy a carried weapon of that rarity.
    public static bool IsUsual(Rarity rarity, int wave) => Odds(wave)[(int)rarity] >= USUAL_ODDS;

    public static Rarity Roll(int wave) {
        float[] odds = Odds(wave);
        float luck = Mathf.Pow(LUCK_PER_POINT, PlayerStats.Instance.Get(StatType.Luck));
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

    public static int Price(Rarity rarity, int wave) => Mathf.RoundToInt(Prices[(int)rarity] * (1f + PRICE_GROWTH * Mathf.Max(0, wave - 1)) * Characters.PriceMultiplier);

    public static float CureMultiplier(int steps) => Mathf.Pow(CURE_PER_STEP, steps);
    public static float CooldownMultiplier(int steps) => Mathf.Pow(COOLDOWN_PER_STEP, steps);

    public static Color ColorOf(Rarity rarity) {
        switch (rarity) {
            case Rarity.Rare: return new Color(0.35f, 0.6f, 1f);
            case Rarity.Epic: return new Color(0.75f, 0.4f, 1f);
            case Rarity.Legendary: return new Color(1f, 0.75f, 0.2f);
            case Rarity.Mythic: return new Color(1f, 0.32f, 0.3f);
            default: return new Color(0.75f, 0.75f, 0.75f);
        }
    }
}
