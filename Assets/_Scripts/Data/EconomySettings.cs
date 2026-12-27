using UnityEngine;

[CreateAssetMenu(fileName = "Economy Settings", menuName = "Poison Prison/Settings/Economy")]
public class EconomySettings : ScriptableObject {
    [Header("Coins after a wave")]
    [Min(0)] public int CoinsPerSurvivor = 1;
    [Min(0)] public int ClearBonus = 8;
    [Min(0)] public int ClearBonusPerWave = 2;
    [Min(0f), Tooltip("Paid in full when nobody is infected")] public float VillageHealthBonus = 5f;
    [Min(0f)] public float VillageHealthBonusPerWave = 1f;

    [Header("Offers")]
    [Range(1, 3)] public int BlessingChoices = 3;
    [Range(1, 3)] public int WeaponOffers = 3;
    [Range(1, 5)] public int RelicOffers = 5;
    [Range(0f, 100f), Tooltip("Percent chance that an offer copies a carried weapon, so combining does not depend on luck alone")]
    public float MatchChance = 25f;

    [Header("Prices")]
    [Tooltip("Percent higher each wave")] public float PriceGrowthPerWave = 7f;
    [Range(0f, 100f), Tooltip("Percent of the price you get back")] public float SellPercent = 50f;
    [Min(0)] public int RerollCost = 5;
    [Min(0)] public int RerollCostPerWave = 1;
    [Min(0), Tooltip("Added after each reroll in the same shop")] public int RerollGrowth = 3;

    [Header("Each rarity a weapon is raised")]
    [Tooltip("Percent more cure")] public float CurePerRarity = 35f;
    [Tooltip("Percent less time between attacks")] public float CooldownPerRarity = 5f;
}
