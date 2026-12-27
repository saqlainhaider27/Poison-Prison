using System;
using UnityEngine;

// What makes a character special. The effect is in code; its strength is set on the character.
public enum Passive {
    LastingCure,
    QuickBrews,
    LongShot,
    GoldDigger,
    Collector,
    Haggler,
    HerbGrower,
    Momentum,
    WideRoots,
    TwoWeapons,
    RunningStart,
    Guardian,
    Outlaw,
    Rally,
    FirstTouch,
    BigShove,
    Tinkerer,
    LoneHunter,
    Brawler,
    WindRunner,
    Heirloom,
}

[Serializable]
public struct StartWeapon {
    public WeaponDef Weapon;
    public Rarity Rarity;
}

[CreateAssetMenu(fileName = "New Character", menuName = "Poison Prison/Character")]
public class CharacterDef : ScriptableObject {
    [Tooltip("Used by code and save files. Changing it loses this character's best wave.")]
    public string Id;
    public string Name;
    public Sprite Portrait;
    [Tooltip("Name of the character's mesh on the Player object")]
    public string Model;
    [Tooltip("Characters unlock from the lowest number to the highest. The first one is always unlocked.")]
    public int UnlockOrder;

    [Header("Stats")]
    [Min(1)] public int Hearts = 3;
    [Min(0f)] public float MoveSpeed = 7f;
    [Tooltip("Percent added to the normal value, so 10 means +10%")]
    public float CurePower;
    [Tooltip("Percent added to the normal value")] public float AttackSpeed;
    [Tooltip("Percent added to the normal value")] public float Range;
    [Tooltip("Percent added to the normal value")] public float ContactArea;
    [Tooltip("Percent less infection taken")] public float InfectionResistance;
    [Tooltip("Added to the starting luck of 20")] public float Luck;

    [Header("Passive")]
    public Passive Passive;
    [TextArea] public string PassiveText;
    [Tooltip("The main number in the passive text, for example 15 for 15%")]
    public float PassiveAmount;
    [Tooltip("The second number in the passive text, if it has one: a distance, a time or an amount")]
    public float PassiveExtra;

    [Header("Weapons")]
    public StartWeapon[] StartWeapons = new StartWeapon[0];

    public WeaponItem[] CreateWeapons() {
        StartWeapon[] weapons = Array.FindAll(StartWeapons, w => w.Weapon != null);
        if (weapons.Length > 0) return Array.ConvertAll(weapons, w => new WeaponItem(w.Weapon, w.Rarity));
        Debug.LogError($"{name} has no start weapon.", this);
        return new[] { new WeaponItem(WeaponCatalog.Get(WeaponCatalog.STARTING_WEAPON), Rarity.Common) };
    }

    public void ApplyStats() {
        PlayerStats s = PlayerStats.Instance;
        s.AddFlat(StatType.MaxHealth, Hearts - s.GetStat(StatType.MaxHealth).Base);
        s.AddFlat(StatType.MoveSpeed, MoveSpeed - s.GetStat(StatType.MoveSpeed).Base);
        s.AddFlat(StatType.Luck, Luck);
        s.AddPercent(StatType.CurePower, CurePower / 100f);
        s.AddPercent(StatType.AttackSpeed, AttackSpeed / 100f);
        s.AddPercent(StatType.Range, Range / 100f);
        s.AddPercent(StatType.ContactArea, ContactArea / 100f);
        s.AddPercent(StatType.InfectionTaken, -InfectionResistance / 100f);
        if (Passive == Passive.Collector) s.AddPercent(StatType.PickupRadius, PassiveAmount / 100f);
        if (Passive == Passive.Outlaw) s.AddPercent(StatType.CoinMultiplier, PassiveAmount / 100f);
    }
}
