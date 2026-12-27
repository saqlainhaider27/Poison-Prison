using UnityEngine;

[CreateAssetMenu(fileName = "Loot Settings", menuName = "Poison Prison/Settings/Loot")]
public class LootSettings : ScriptableObject {
    [Header("Drops from cured villagers")]
    [Range(0f, 100f), Tooltip("Percent, before luck")] public float DropChance = 12f;
    [Range(0f, 100f), Tooltip("Percent of the normal chance for cures from a chain reaction")] public float ChainDropPercent = 50f;
    [Min(0f), Tooltip("How often a drop is coins, compared with the other two")] public float CoinWeight = 55f;
    [Min(0f)] public float PowerUpWeight = 38f;
    [Min(0f)] public float HeartWeight = 7f;
    [Tooltip("Fewest and most coins")] public Vector2Int DropCoins = new Vector2Int(1, 3);

    [Header("Supply crates")]
    [Min(1f), Tooltip("Seconds")] public float CrateInterval = 20f;
    [Min(0)] public int MaxCrates = 2;
    [Tooltip("Fewest and most coins")] public Vector2Int CrateCoins = new Vector2Int(4, 7);
    [Min(0f)] public float CrateCoinsPerWave = 0.5f;

    [Header("Seconds before it disappears")]
    [Min(1f)] public float PickupLifetime = 22f;
    [Min(1f)] public float CrateLifetime = 30f;

    [Header("Cure combo")]
    [Min(0.1f), Tooltip("Seconds to cure the next one")] public float ComboWindow = 4f;
    [Min(0f), Tooltip("Percent more coins for each step")] public float ComboStep = 10f;
    [Min(1f), Tooltip("Highest coin multiplier")] public float ComboMax = 1.5f;
}
