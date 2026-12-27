using System;
using System.Collections.Generic;
using UnityEngine;

public enum StatType {
    MoveSpeed,
    InfectionTaken,
    RecoveryRate,
    MaxHealth,
    ContactArea,
    Range,
    AttackSpeed,
    CurePower,
    MiracleChance,
    CoinMultiplier,
    Luck,
    PickupRadius,
    CureBounty,
    VillagerInfectionMultiplier,
    InfectedSpeedMultiplier,
    ChainCureRadius,
    VaccineDuration,
}

public enum TimedEffect {
    SpeedBurst,
    Immunity,
    DoubleCoins,
    RapidFire,
}

[Serializable]
public class Stat {
    public float Base;
    public float Flat;
    public float Factor = 1f;
    public float Min = float.MinValue;
    public float Max = float.MaxValue;

    public Stat(float baseValue, float min = float.MinValue, float max = float.MaxValue) {
        Base = baseValue;
        Min = min;
        Max = max;
    }

    public float Value => Mathf.Clamp((Base + Flat) * Factor, Min, Max);

    public float After(StatChange change) => Mathf.Clamp(
        (Base + Flat + (change.IsFlat ? change.Amount : 0f)) * Factor * (change.IsFlat ? 1f : 1f + change.Amount / 100f), Min, Max);
}

public class PlayerStats {
    private static PlayerStats _instance;
    public static PlayerStats Instance => _instance ??= new PlayerStats();

    public event Action OnStatsChanged;

    private readonly Dictionary<StatType, Stat> _stats = new Dictionary<StatType, Stat>();
    private readonly Dictionary<TimedEffect, float> _effectEnds = new Dictionary<TimedEffect, float>();

    public static void ResetRun() {
        _instance = new PlayerStats();
    }

    private PlayerStats() {
        foreach (StatType type in Enum.GetValues(typeof(StatType))) {
            StatDef def = StatInfo.Get(type);
            _stats[type] = new Stat(def.Base, def.Min, def.Max);
        }
    }

    public float Get(StatType type) {
        float value = _stats[type].Value;
        switch (type) {
            case StatType.MoveSpeed:
                value *= CharacterPassives.Speed;
                if (HasEffect(TimedEffect.SpeedBurst)) value *= GameData.PowerUp(TimedEffect.SpeedBurst).Multiplier;
                break;
            case StatType.CoinMultiplier:
                if (HasEffect(TimedEffect.DoubleCoins)) value *= GameData.PowerUp(TimedEffect.DoubleCoins).Multiplier;
                break;
            case StatType.AttackSpeed:
                if (HasEffect(TimedEffect.RapidFire)) value *= GameData.PowerUp(TimedEffect.RapidFire).Multiplier;
                break;
        }
        return value;
    }

    public int GetInt(StatType type) => Mathf.RoundToInt(Get(type));

    public Stat GetStat(StatType type) => _stats[type];

    // How many times luckier than an ordinary run.
    public float LuckFactor => Get(StatType.Luck) / Mathf.Max(1f, _stats[StatType.Luck].Base);

    public void AddFlat(StatType type, float amount) {
        _stats[type].Flat += amount;
        OnStatsChanged?.Invoke();
    }

    // Percentages compound: luck 20 becomes 22 with +10%, then 24.2 with another +10%.
    public void AddPercent(StatType type, float amount) {
        _stats[type].Factor *= 1f + amount;
        OnStatsChanged?.Invoke();
    }

    public void AddEffect(TimedEffect effect, float duration) {
        float end = Time.time + duration;
        if (_effectEnds.TryGetValue(effect, out float current)) {
            end = Mathf.Max(end, current + duration * 0.5f);
        }
        _effectEnds[effect] = end;
        OnStatsChanged?.Invoke();
    }

    public bool HasEffect(TimedEffect effect) {
        return _effectEnds.TryGetValue(effect, out float end) && Time.time < end;
    }

    public float EffectRemaining(TimedEffect effect) {
        return _effectEnds.TryGetValue(effect, out float end) ? Mathf.Max(0f, end - Time.time) : 0f;
    }

    public void ClearEffects() {
        _effectEnds.Clear();
    }
}
