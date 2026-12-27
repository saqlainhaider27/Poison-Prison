using System;
using UnityEngine;

[CreateAssetMenu(fileName = "New Rarity", menuName = "Poison Prison/Rarity")]
public class RarityDef : ScriptableObject {
    [Serializable]
    public struct Odds {
        [Min(1), Tooltip("Used from this wave until the next entry")] public int FromWave;
        [Min(0f), Tooltip("Compared with the other rarities at the same wave")] public float Chance;
    }

    public Rarity Rarity;
    public Color Color = Color.white;
    [Min(0), Tooltip("Price on wave 1")] public int Price = 25;
    [Tooltip("From the lowest wave to the highest")] public Odds[] Chances = new Odds[0];

    public float ChanceAt(int wave) {
        float chance = 0f;
        foreach (Odds odds in Chances) {
            if (wave >= odds.FromWave) chance = odds.Chance;
        }
        return chance;
    }
}
