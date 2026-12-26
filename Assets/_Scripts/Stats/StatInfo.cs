using System;
using System.Collections.Generic;
using UnityEngine;

// One bonus an item gives. Percentages multiply the current value, so they build on each other.
[Serializable]
public struct StatChange {
    public StatType Stat;
    [Tooltip("6 means +6%, or +6 when Is Flat is ticked")]
    public float Amount;
    public bool IsFlat;

    public void Apply() {
        if (IsFlat) PlayerStats.Instance.AddFlat(Stat, Amount);
        else PlayerStats.Instance.AddPercent(Stat, Amount / 100f);
    }
}

// The stat assets in Resources/Items/Stats.
public static class StatInfo {
    private static Dictionary<StatType, StatDef> _defs;
    private static List<StatDef> _shown;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reload() {
        _defs = null;
        _shown = null;
    }

    private static Dictionary<StatType, StatDef> Defs {
        get {
            if (_defs != null) return _defs;
            _defs = new Dictionary<StatType, StatDef>();
            foreach (StatDef def in Resources.LoadAll<StatDef>("Items/Stats")) {
                if (_defs.ContainsKey(def.Stat)) Debug.LogError($"{def.name}: there is already an asset for {def.Stat}.", def);
                else _defs[def.Stat] = def;
            }
            foreach (StatType stat in Enum.GetValues(typeof(StatType))) {
                if (_defs.ContainsKey(stat)) continue;
                Debug.LogError($"No stat asset for {stat} in Resources/Items/Stats.");
                StatDef missing = ScriptableObject.CreateInstance<StatDef>();
                missing.Stat = stat;
                missing.Name = stat.ToString();
                _defs[stat] = missing;
            }
            return _defs;
        }
    }

    public static StatDef Get(StatType stat) => Defs[stat];

    public static List<StatDef> Shown {
        get {
            if (_shown != null) return _shown;
            _shown = new List<StatDef>();
            foreach (StatDef def in Defs.Values) {
                if (def.ShowInStatPanels) _shown.Add(def);
            }
            _shown.Sort((a, b) => a.Order.CompareTo(b.Order));
            return _shown;
        }
    }

    // Positive when the stat is now better than it was at the base value, negative when worse.
    public static int Compare(StatDef def, float value) {
        if (Mathf.Abs(value - def.Base) < 0.0005f) return 0;
        return value > def.Base != def.LowerIsBetter ? 1 : -1;
    }

    // "Luck 20 to 22" for each change, so the player sees exactly what an item does.
    public static string Preview(StatChange[] changes) {
        string text = "";
        foreach (StatChange change in changes) {
            StatDef def = Get(change.Stat);
            Stat stat = PlayerStats.Instance.GetStat(change.Stat);
            if (text.Length > 0) text += "   ";
            text += $"{def.Name} {def.Format(stat.Value)} \u2192 {def.Format(stat.After(change))}";
        }
        return text;
    }
}
