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

// The weapon, relic and blessing assets in _SOs/Resources. A new asset in one of these folders is in the game straight away.
public static class ItemCatalog {
    private static List<WeaponDef> _weapons;
    private static List<RelicDef> _relics;
    private static List<BuffDef> _buffs;
    private static Dictionary<string, UpgradeDef> _upgrades;

    public static List<WeaponDef> Weapons => _weapons ??= Load<WeaponDef>("Weapons");
    public static List<RelicDef> Relics => _relics ??= Load<RelicDef>("Relics");
    public static List<BuffDef> Buffs => _buffs ??= Load<BuffDef>("Blessings");

    // The numbers of a relic's or blessing's special effect, set on its asset.
    public static float Amount(string id) => Upgrades.TryGetValue(id, out UpgradeDef u) ? u.EffectAmount : 0f;
    public static float Extra(string id) => Upgrades.TryGetValue(id, out UpgradeDef u) ? u.EffectExtra : 0f;

    private static Dictionary<string, UpgradeDef> Upgrades {
        get {
            if (_upgrades != null) return _upgrades;
            _upgrades = new Dictionary<string, UpgradeDef>();
            foreach (RelicDef relic in Relics) _upgrades[relic.Id] = relic;
            foreach (BuffDef buff in Buffs) {
                if (_upgrades.ContainsKey(buff.Id)) Debug.LogError($"{buff.name} uses the same Id as a relic.", buff);
                else _upgrades[buff.Id] = buff;
            }
            return _upgrades;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reload() {
        _weapons = null;
        _relics = null;
        _buffs = null;
        _upgrades = null;
    }

    private static List<T> Load<T>(string folder) where T : ItemDef {
        var items = new List<T>(Resources.LoadAll<T>(folder));
        items.Sort((a, b) => a.Rarity != b.Rarity ? a.Rarity.CompareTo(b.Rarity) : string.CompareOrdinal(a.Name, b.Name));
        var ids = new HashSet<string>();
        foreach (T item in items) {
            if (string.IsNullOrEmpty(item.Id) || !ids.Add(item.Id)) Debug.LogError($"{item.name} in _SOs/Resources/{folder} needs an Id that no other item there uses.", item);
        }
        return items;
    }
}
