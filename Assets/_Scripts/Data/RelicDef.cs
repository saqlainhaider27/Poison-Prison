using UnityEngine;

[CreateAssetMenu(fileName = "New Relic", menuName = "Poison Prison/Relic")]
public class RelicDef : UpgradeDef {
    [Min(1), Tooltip("How many can be bought in one run")]
    public int Max = 1;
}
