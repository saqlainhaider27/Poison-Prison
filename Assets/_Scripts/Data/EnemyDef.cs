using System;
using UnityEngine;

// A type of infected villager. How it moves and attacks is in code; all of its numbers are here.
[CreateAssetMenu(fileName = "New Enemy", menuName = "Poison Prison/Enemy")]
public class EnemyDef : ScriptableObject {
    // How common the enemy is at a wave; waves in between are blended.
    [Serializable]
    public struct SharePoint {
        [Min(1)] public int Wave;
        [Range(0f, 100f)] public float Percent;
    }

    public InfectedVariant Variant;
    public string Name;
    public Color Color = Color.white;

    [Header("Stats")]
    [Min(1f), Tooltip("Cure needed on wave 1")] public float Resistance = 30f;
    [Min(0.1f), Tooltip("1 is the normal speed")] public float Speed = 1f;
    [Min(0.1f), Tooltip("1 is the normal infection reach")] public float Reach = 1f;
    [Min(0.1f)] public float Size = 1f;
    [Range(0f, 100f), Tooltip("Percent chance to jump away from a thrown potion")] public float DodgeChance = 12f;

    [Header("When it appears")]
    [Min(1)] public int FirstWave = 1;
    [TextArea, Tooltip("Shown when it first appears")] public string FirstWaveTip;
    [Tooltip("Percent of new infected that become this type. Empty for the normal one, which takes what is left.")]
    public SharePoint[] Share = new SharePoint[0];
    [Min(0), Tooltip("Most of this type at the same time; 0 is no limit")] public int MaxAtOnce;

    [Header("Rewards")]
    [Min(0)] public int BonusCoins;
    [Range(0f, 100f), Tooltip("Percent added to the loot chance")] public float BonusLootChance;

    [Header("Minimap")]
    [Min(1f)] public float MinimapSize = 11f;

    // From 0 to 1.
    public float ShareAt(int wave) {
        if (Share.Length == 0 || wave < Share[0].Wave) return 0f;
        for (int i = 1; i < Share.Length; i++) {
            if (wave > Share[i].Wave) continue;
            float t = Mathf.InverseLerp(Share[i - 1].Wave, Share[i].Wave, wave);
            return Mathf.Lerp(Share[i - 1].Percent, Share[i].Percent, t) / 100f;
        }
        return Share[Share.Length - 1].Percent / 100f;
    }
}
