using UnityEngine;

// A short boost picked up during a wave.
[CreateAssetMenu(fileName = "New Power-up", menuName = "Poison Prison/Power-up")]
public class PowerUpDef : ScriptableObject {
    public TimedEffect Effect;
    public string Name;
    [Min(0f), Tooltip("Seconds")] public float Duration = 8f;
    [Min(0f), Tooltip("Multiplies the stat it boosts. Immunity does not use it.")] public float Multiplier = 1f;
}
