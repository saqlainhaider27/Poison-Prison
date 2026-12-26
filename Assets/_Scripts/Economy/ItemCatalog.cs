using System.Collections.Generic;
using UnityEngine;

// Relics that do more than change a stat.
public static class Relic {
    public const string SecondOpinion = "opinion";
    public const string LoadedSaddlebag = "saddlebag";
    public const string BarbersPole = "barber";
    public const string PressureGauge = "gauge";
    public const string TownCrier = "crier";
    public const string CopperWiring = "copper";
    public const string FieldHospital = "hospital";
    public const string BorrowedTime = "borrowed";
    public const string SilverTongue = "tongue";
    public const string HeartOfTheVillage = "villageheart";
    public const string HourglassOfMercy = "hourglass";
    public const string Ambidexterity = "ambidexterity";
    public const string SaintsBones = "bones";
    public const string TheFirstCure = "firstcure";
}

public static class Blessing {
    public const string BedsideManner = "bedside";
    public const string FieldMedic = "medic";
    public const string Specialist = "specialist";
    public const string Overdose = "overdose";
    public const string GuardianAngel = "angel";
}

// Loads the item assets in Resources/Items. A new asset in one of these folders is in the game straight away.
public static class ItemCatalog {
    private static List<WeaponDef> _weapons;
    private static List<RelicDef> _relics;
    private static List<BuffDef> _buffs;

    public static List<WeaponDef> Weapons => _weapons ??= Load<WeaponDef>("Items/Weapons");
    public static List<RelicDef> Relics => _relics ??= Load<RelicDef>("Items/Relics");
    public static List<BuffDef> Buffs => _buffs ??= Load<BuffDef>("Items/Blessings");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reload() {
        _weapons = null;
        _relics = null;
        _buffs = null;
    }

    private static List<T> Load<T>(string folder) where T : ItemDef {
        var items = new List<T>(Resources.LoadAll<T>(folder));
        items.Sort((a, b) => a.Rarity != b.Rarity ? a.Rarity.CompareTo(b.Rarity) : string.CompareOrdinal(a.Name, b.Name));
        var ids = new HashSet<string>();
        foreach (T item in items) {
            if (string.IsNullOrEmpty(item.Id) || !ids.Add(item.Id)) Debug.LogError($"{item.name} in Resources/{folder} needs an Id that no other item there uses.", item);
        }
        return items;
    }
}
