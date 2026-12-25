using System;
using System.Collections.Generic;
using UnityEngine;

public class RunProgress {
    private static RunProgress _instance;
    public static RunProgress Instance => _instance ??= new RunProgress();

    public static void ResetRun() {
        _instance = new RunProgress();
    }

    public event Action OnChanged;

    private readonly Dictionary<string, int> _upgradeLevels = new Dictionary<string, int>();
    private readonly Dictionary<string, int> _buffStacks = new Dictionary<string, int>();

    public int UpgradeLevel(UpgradeDef def) => _upgradeLevels.TryGetValue(def.Id, out int l) ? l : 0;
    public int BuffStacks(BuffDef def) => _buffStacks.TryGetValue(def.Id, out int s) ? s : 0;
    public IReadOnlyDictionary<string, int> AllBuffStacks => _buffStacks;
    public IReadOnlyDictionary<string, int> AllUpgradeLevels => _upgradeLevels;

    public void Restore(Dictionary<string, int> upgrades, Dictionary<string, int> buffs) {
        foreach (UpgradeDef def in ItemCatalog.Upgrades) {
            if (!upgrades.TryGetValue(def.Id, out int level)) continue;
            level = Mathf.Clamp(level, 0, def.MaxLevel);
            for (int i = 0; i < level; i++) def.Apply?.Invoke();
            if (level > 0) _upgradeLevels[def.Id] = level;
        }
        foreach (BuffDef def in ItemCatalog.Buffs) {
            if (!buffs.TryGetValue(def.Id, out int stacks)) continue;
            stacks = Mathf.Clamp(stacks, 0, def.MaxStacks);
            for (int i = 0; i < stacks; i++) def.Apply?.Invoke();
            if (stacks > 0) _buffStacks[def.Id] = stacks;
        }
        OnChanged?.Invoke();
    }

    public bool IsMaxed(UpgradeDef def) => UpgradeLevel(def) >= def.MaxLevel;
    public int UpgradeCost(UpgradeDef def) => def.CostForLevel(UpgradeLevel(def));

    public bool TryBuyUpgrade(UpgradeDef def) {
        if (IsMaxed(def) || !Wallet.Instance.TrySpend(UpgradeCost(def))) {
            SFX.Play(SFX.Denied, 0.8f);
            return false;
        }
        _upgradeLevels[def.Id] = UpgradeLevel(def) + 1;
        SFX.Play(SFX.Buy, 0.7f);
        def.Apply?.Invoke();
        OnChanged?.Invoke();
        return true;
    }

    public bool TryBuyConsumable(ConsumableDef def) {
        if (Inventory.Instance.IsFull(def.Type) || !Wallet.Instance.TrySpend(def.Price)) {
            SFX.Play(SFX.Denied, 0.8f);
            return false;
        }
        Inventory.Instance.Add(def.Type, 1);
        SFX.Play(SFX.Buy, 0.7f);
        OnChanged?.Invoke();
        return true;
    }

    public void TakeBuff(BuffDef def) {
        _buffStacks[def.Id] = BuffStacks(def) + 1;
        SFX.Play(SFX.PowerUp, 0.8f);
        if (Player.Exists) GameFX.Play(l => l.BuffTaken, Player.Instance.transform.position, 1f, true);
        def.Apply?.Invoke();
        OnChanged?.Invoke();
    }

    public List<BuffDef> RollBuffChoices(int count, int wave) {
        float epicChance = Mathf.Clamp01(0.05f + wave * 0.025f);
        float rareChance = Mathf.Clamp01(0.25f + wave * 0.03f);

        var pool = ItemCatalog.Buffs.FindAll(b => BuffStacks(b) < b.MaxStacks);
        var result = new List<BuffDef>();
        int guard = 0;
        while (result.Count < count && pool.Count > 0 && guard++ < 100) {
            float roll = UnityEngine.Random.value;
            Rarity wanted = roll < epicChance ? Rarity.Epic : roll < epicChance + rareChance ? Rarity.Rare : Rarity.Common;
            var candidates = pool.FindAll(b => b.Rarity == wanted);
            if (candidates.Count == 0) {
                candidates = pool;
            }
            BuffDef pick = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            result.Add(pick);
            pool.Remove(pick);
        }
        return result;
    }
}
