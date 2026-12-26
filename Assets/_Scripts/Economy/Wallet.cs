using System;
using UnityEngine;

public class Wallet {
    private static Wallet _instance;
    public static Wallet Instance => _instance ??= new Wallet();

    public static void ResetRun() {
        _instance = new Wallet();
    }

    public event Action<int> OnCoinsChanged;
    public event Action<int, Vector3?> OnCoinsGained;

    public int Coins { get; private set; }
    public int TotalEarned { get; private set; }

    public int Earn(int baseAmount, Vector3? worldPos = null) {
        if (baseAmount <= 0) {
            return 0;
        }
        int amount = Mathf.Max(1, Mathf.RoundToInt(baseAmount * PlayerStats.Instance.Get(StatType.CoinMultiplier)));
        Coins += amount;
        TotalEarned += amount;
        OnCoinsGained?.Invoke(amount, worldPos);
        OnCoinsChanged?.Invoke(Coins);
        return amount;
    }

    // Money back from selling: no coin bonus, and it does not count as earned.
    public void Refund(int amount) {
        Coins += Mathf.Max(0, amount);
        OnCoinsChanged?.Invoke(Coins);
    }

    public bool CanAfford(int cost) => Coins >= cost;

    public void Restore(int coins, int totalEarned) {
        Coins = Mathf.Max(0, coins);
        TotalEarned = Mathf.Max(Coins, totalEarned);
        OnCoinsChanged?.Invoke(Coins);
    }

    public bool TrySpend(int cost) {
        if (cost < 0 || Coins < cost) {
            return false;
        }
        Coins -= cost;
        OnCoinsChanged?.Invoke(Coins);
        return true;
    }
}
