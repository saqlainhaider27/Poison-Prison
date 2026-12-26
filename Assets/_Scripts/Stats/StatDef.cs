using UnityEngine;

// One player stat: where it starts, its limits, and how it is shown.
[CreateAssetMenu(fileName = "New Stat", menuName = "Poison Prison/Stat")]
public class StatDef : ScriptableObject {
    public StatType Stat;
    public string Name;
    public Sprite Icon;

    [Header("Value")]
    public float Base = 1f;
    public float Min;
    public float Max = 10f;
    [Tooltip("Colours a drop green instead of red")]
    public bool LowerIsBetter;

    [Header("Display")]
    [Tooltip("The value is multiplied by this on screen, so 1 can read as 100")]
    public float DisplayScale = 1f;
    public string NumberFormat = "0.#";
    public string Suffix;
    public bool ShowInStatPanels;
    [Tooltip("Lower numbers come first in the stat panels")]
    public int Order;

    public string Format(float value) => (value * DisplayScale).ToString(NumberFormat) + Suffix;
}
