using UnityEngine;

[CreateAssetMenu(fileName = "Combat Settings", menuName = "Poison Prison/Settings/Combat")]
public class CombatSettings : ScriptableObject {
    [Header("Curing")]
    [Min(1f), Tooltip("A miracle hit cures this many times as much")] public float MiracleMultiplier = 2f;
    [Min(0f), Tooltip("Cure done by the Chain Reaction burst")] public float ChainCure = 12f;

    [Header("When the player loses a heart")]
    [Min(0f), Tooltip("Seconds")] public float ProtectionTime = 2.5f;
    [Min(0f), Tooltip("Infected this close are stunned, in metres")] public float StunRadius = 4.5f;
    [Min(0f), Tooltip("Seconds")] public float StunTime = 2f;
}
