using System.Collections.Generic;
using UnityEngine;

// Every ScriptableObject with game data, loaded from Assets/_SOs/Resources.
// A new asset in one of those folders is in the game straight away.
public static class GameData {
    private static Dictionary<InfectedVariant, EnemyDef> _enemies;
    private static List<EnemyDef> _enemyList;
    private static Dictionary<Rarity, RarityDef> _rarities;
    private static Dictionary<TimedEffect, PowerUpDef> _powerUps;
    private static WaveSettings _waves;
    private static EconomySettings _economy;
    private static LootSettings _loot;
    private static CombatSettings _combat;

    public static WaveSettings Waves => _waves != null ? _waves : _waves = LoadOne<WaveSettings>("Settings");
    public static EconomySettings Economy => _economy != null ? _economy : _economy = LoadOne<EconomySettings>("Settings");
    public static LootSettings Loot => _loot != null ? _loot : _loot = LoadOne<LootSettings>("Settings");
    public static CombatSettings Combat => _combat != null ? _combat : _combat = LoadOne<CombatSettings>("Settings");

    public static EnemyDef Enemy(InfectedVariant variant) {
        _enemies ??= LoadByKey<InfectedVariant, EnemyDef>("Enemies", e => e.Variant, (e, key) => e.Variant = key);
        return _enemies[variant];
    }

    // In the order they first appear.
    public static List<EnemyDef> Enemies {
        get {
            if (_enemyList != null) return _enemyList;
            Enemy(InfectedVariant.Normal);
            _enemyList = new List<EnemyDef>(_enemies.Values);
            _enemyList.Sort((a, b) => a.FirstWave != b.FirstWave ? a.FirstWave.CompareTo(b.FirstWave) : a.Variant.CompareTo(b.Variant));
            return _enemyList;
        }
    }

    public static RarityDef Rarity(Rarity rarity) {
        _rarities ??= LoadByKey<Rarity, RarityDef>("Rarities", r => r.Rarity, (r, key) => r.Rarity = key);
        return _rarities[rarity];
    }

    public static PowerUpDef PowerUp(TimedEffect effect) {
        _powerUps ??= LoadByKey<TimedEffect, PowerUpDef>("PowerUps", p => p.Effect, (p, key) => p.Effect = key);
        return _powerUps[effect];
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reload() {
        _enemies = null;
        _enemyList = null;
        _rarities = null;
        _powerUps = null;
        _waves = null;
        _economy = null;
        _loot = null;
        _combat = null;
    }

    private static T LoadOne<T>(string folder) where T : ScriptableObject {
        T[] found = Resources.LoadAll<T>(folder);
        if (found.Length == 1) return found[0];
        Debug.LogError($"There should be exactly one {typeof(T).Name} asset in _SOs/Resources/{folder}, but there are {found.Length}.");
        return found.Length > 0 ? found[0] : ScriptableObject.CreateInstance<T>();
    }

    // One asset for each value of an enum. A missing one is reported and replaced by its default values.
    public static Dictionary<TKey, T> LoadByKey<TKey, T>(string folder, System.Func<T, TKey> keyOf, System.Action<T, TKey> setKey)
        where TKey : System.Enum where T : ScriptableObject {
        var found = new Dictionary<TKey, T>();
        foreach (T item in Resources.LoadAll<T>(folder)) {
            if (found.ContainsKey(keyOf(item))) Debug.LogError($"{item.name}: _SOs/Resources/{folder} already has an asset for {keyOf(item)}.", item);
            else found[keyOf(item)] = item;
        }
        foreach (TKey key in System.Enum.GetValues(typeof(TKey))) {
            if (found.ContainsKey(key)) continue;
            Debug.LogError($"There is no {typeof(T).Name} asset for {key} in _SOs/Resources/{folder}.");
            T missing = ScriptableObject.CreateInstance<T>();
            missing.name = key.ToString();
            setKey(missing, key);
            found[key] = missing;
        }
        return found;
    }
}
