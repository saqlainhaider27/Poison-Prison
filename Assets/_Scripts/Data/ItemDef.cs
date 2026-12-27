using UnityEngine;

// What every weapon, relic and blessing asset has in common.
public abstract class ItemDef : ScriptableObject {
    [Tooltip("Used by code and save files. Changing it breaks saved runs.")]
    public string Id;
    public string Name;
    [TextArea] public string Description;
    public Sprite Icon;
    public Rarity Rarity;
}

public enum InstantEffect { None, GainCoins, HealHearts, RaiseRandomWeapon }

// A relic or blessing: changes stats, and can do one thing at once when it is taken.
// Effects such as "attack twice" are found by Id in the code that uses them.
public abstract class UpgradeDef : ItemDef {
    [Tooltip("Shown on the card as before and after. The Description text is separate.")]
    public StatChange[] Changes = new StatChange[0];
    [Tooltip("The main number of a special effect in the description. Not used by items that only change stats.")]
    public float EffectAmount;
    [Tooltip("The second number of a special effect, if it has one: a distance, a time or a level")]
    public float EffectExtra;
    public InstantEffect Instant;
    public int InstantAmount;

    public void Apply() {
        foreach (StatChange change in Changes) change.Apply();
        switch (Instant) {
            case InstantEffect.GainCoins:
                Wallet.Instance.Earn(InstantAmount);
                break;
            case InstantEffect.HealHearts:
                if (Player.Exists) Player.Instance.Heal(InstantAmount);
                break;
            case InstantEffect.RaiseRandomWeapon:
                for (int i = 0; i < InstantAmount; i++) Loadout.Instance.RaiseRandom();
                break;
        }
    }
}
