using System;
using System.Collections.Generic;
using UnityEngine;

public enum ConsumableType {
    SplashPotion,
    Antidote,
    SpeedTonic,
    GarlicWard,
    CalmingBell,
}

public class Inventory {
    private static Inventory _instance;
    public static Inventory Instance => _instance ??= new Inventory();

    public static void ResetRun() {
        _instance = new Inventory();
        _instance._counts[ConsumableType.SplashPotion] = 3;
        _instance._counts[ConsumableType.Antidote] = 1;
    }

    public event Action OnChanged;

    private readonly Dictionary<ConsumableType, int> _counts = new Dictionary<ConsumableType, int>();

    public int Count(ConsumableType type) => _counts.TryGetValue(type, out int c) ? c : 0;

    public int Capacity(ConsumableType type) {
        if (type == ConsumableType.SplashPotion) {
            return PlayerStats.Instance.GetInt(StatType.PotionCapacity);
        }
        return 9;
    }

    public bool IsFull(ConsumableType type) => Count(type) >= Capacity(type);

    public int[] Snapshot() {
        var values = (ConsumableType[])Enum.GetValues(typeof(ConsumableType));
        var counts = new int[values.Length];
        for (int i = 0; i < values.Length; i++) counts[i] = Count(values[i]);
        return counts;
    }

    public void Restore(int[] counts) {
        if (counts == null) return;
        var values = (ConsumableType[])Enum.GetValues(typeof(ConsumableType));
        _counts.Clear();
        for (int i = 0; i < values.Length && i < counts.Length; i++) {
            _counts[values[i]] = Mathf.Clamp(counts[i], 0, Capacity(values[i]));
        }
        OnChanged?.Invoke();
    }

    public int Add(ConsumableType type, int amount = 1) {
        int space = Capacity(type) - Count(type);
        int added = Mathf.Clamp(amount, 0, Mathf.Max(0, space));
        if (added > 0) {
            _counts[type] = Count(type) + added;
            OnChanged?.Invoke();
        }
        return added;
    }

    public bool TryUse(ConsumableType type) {
        if (Count(type) <= 0) {
            return false;
        }
        _counts[type] = Count(type) - 1;
        OnChanged?.Invoke();
        return true;
    }
}
