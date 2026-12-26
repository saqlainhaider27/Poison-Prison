using System;
using System.Collections.Generic;
using UnityEngine;

// Relics and blessings collected this run.
public class RunProgress {
    private static RunProgress _instance;
    public static RunProgress Instance => _instance ??= new RunProgress();

    public static void ResetRun() {
        _instance = new RunProgress();
    }

    public event Action OnChanged;

    private readonly Dictionary<string, int> _relics = new Dictionary<string, int>();
    private readonly Dictionary<string, int> _buffStacks = new Dictionary<string, int>();

    public bool ReviveUsed { get; set; }

    public IReadOnlyDictionary<string, int> AllRelics => _relics;
    public IReadOnlyDictionary<string, int> AllBuffStacks => _buffStacks;

    public int RelicCount(string id) => _relics.TryGetValue(id, out int n) ? n : 0;
    public bool Has(string relicId) => RelicCount(relicId) > 0;
    public int BuffStacks(string id) => _buffStacks.TryGetValue(id, out int s) ? s : 0;
    public int BuffStacks(BuffDef def) => BuffStacks(def.Id);
    public bool IsMaxed(RelicDef def) => RelicCount(def.Id) >= def.Max;

    public void Restore(Dictionary<string, int> relics, Dictionary<string, int> buffs, bool reviveUsed) {
        ReviveUsed = reviveUsed;
        foreach (RelicDef def in ItemCatalog.Relics) {
            if (!relics.TryGetValue(def.Id, out int count)) continue;
            count = Mathf.Clamp(count, 0, def.Max);
            for (int i = 0; i < count; i++) def.Apply?.Invoke();
            if (count > 0) _relics[def.Id] = count;
        }
        foreach (BuffDef def in ItemCatalog.Buffs) {
            if (!buffs.TryGetValue(def.Id, out int stacks)) continue;
            stacks = Mathf.Clamp(stacks, 0, def.MaxStacks);
            for (int i = 0; i < stacks; i++) def.Apply?.Invoke();
            if (stacks > 0) _buffStacks[def.Id] = stacks;
        }
        OnChanged?.Invoke();
    }

    public bool TryBuyRelic(RelicDef def, int wave) {
        if (IsMaxed(def) || !Wallet.Instance.TrySpend(Rarities.Price(def.Rarity, wave))) {
            SFX.Play(SFX.Denied, 0.8f);
            return false;
        }
        _relics[def.Id] = RelicCount(def.Id) + 1;
        SFX.Play(SFX.Buy, 0.7f);
        def.Apply?.Invoke();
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
        var pool = ItemCatalog.Buffs.FindAll(b => BuffStacks(b) < b.MaxStacks);
        var result = new List<BuffDef>();
        while (result.Count < count && pool.Count > 0) {
            Rarity wanted = Rarities.Roll(wave);
            if (wanted > Rarity.Legendary) wanted = Rarity.Legendary;
            var candidates = pool.FindAll(b => b.Rarity == wanted);
            if (candidates.Count == 0) candidates = pool;
            BuffDef pick = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            result.Add(pick);
            pool.Remove(pick);
        }
        return result;
    }
}
