using UnityEngine;

[CreateAssetMenu(fileName = "New Blessing", menuName = "Poison Prison/Blessing")]
public class BuffDef : UpgradeDef {
    [Min(1), Tooltip("How many times it can be chosen in one run")]
    public int MaxStacks = 99;
}
