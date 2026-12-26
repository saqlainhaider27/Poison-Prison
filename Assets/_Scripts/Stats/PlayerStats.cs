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
    LootChance,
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
    public float Percent;
    public float Min = float.MinValue;
    public float Max = float.MaxValue;

    public Stat(float baseValue, float min = float.MinValue, float max = float.MaxValue) {
        Base = baseValue;
        Min = min;
        Max = max;
    }

    public float Value => Mathf.Clamp((Base + Flat) * (1f + Percent), Min, Max);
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
        _stats[StatType.MoveSpeed] = new Stat(7f, 2f, 16f);
        _stats[StatType.InfectionTaken] = new Stat(1f, 0.15f, 5f);
        _stats[StatType.RecoveryRate] = new Stat(0.12f, 0f, 5f);
        _stats[StatType.MaxHealth] = new Stat(3f, 1f, 12f);
        _stats[StatType.ContactArea] = new Stat(1f, 0.5f, 2.5f);
        _stats[StatType.Range] = new Stat(1f, 0.5f, 2f);
        _stats[StatType.AttackSpeed] = new Stat(1f, 0.5f, 3f);
        _stats[StatType.CurePower] = new Stat(1f, 0.5f, 5f);
        _stats[StatType.MiracleChance] = new Stat(0.03f, 0f, 0.6f);
        _stats[StatType.CoinMultiplier] = new Stat(1f, 0.1f, 10f);
        _stats[StatType.LootChance] = new Stat(0.2f, 0f, 1f);
        _stats[StatType.Luck] = new Stat(0f, -50f, 200f);
        _stats[StatType.PickupRadius] = new Stat(1.6f, 0.5f, 15f);
        _stats[StatType.CureBounty] = new Stat(2f, 0f, 100f);
        _stats[StatType.VillagerInfectionMultiplier] = new Stat(1f, 0.1f, 5f);
        _stats[StatType.InfectedSpeedMultiplier] = new Stat(1f, 0.3f, 3f);
        _stats[StatType.ChainCureRadius] = new Stat(0f, 0f, 10f);
        _stats[StatType.VaccineDuration] = new Stat(0f, 0f, 600f);
    }

    public float Get(StatType type) {
        float value = _stats[type].Value;
        switch (type) {
            case StatType.MoveSpeed:
                value *= CharacterPassives.Speed;
                if (HasEffect(TimedEffect.SpeedBurst)) value *= 1.4f;
                break;
            case StatType.CoinMultiplier:
                if (HasEffect(TimedEffect.DoubleCoins)) value *= 2f;
                break;
            case StatType.AttackSpeed:
                if (HasEffect(TimedEffect.RapidFire)) value *= 2f;
                break;
        }
        return value;
    }

    public int GetInt(StatType type) => Mathf.RoundToInt(Get(type));

    public Stat GetStat(StatType type) => _stats[type];

    public void AddFlat(StatType type, float amount) {
        _stats[type].Flat += amount;
        OnStatsChanged?.Invoke();
    }

    public void AddPercent(StatType type, float amount) {
        _stats[type].Percent += amount;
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
