using System;
using System.Collections.Generic;
using UnityEngine;

// A weapon at a certain rarity: carried by the player or offered after a wave.
public class WeaponItem {
    public readonly WeaponDef Def;
    public readonly Rarity Rarity;

    public WeaponItem(WeaponDef def, Rarity rarity) {
        Def = def;
        Rarity = rarity < def.Rarity ? def.Rarity : rarity;
    }

    private int Steps => Rarity - Def.Rarity;
    public float Cure => Def.Cure * Rarities.CureMultiplier(Steps);
    public float Cooldown => Def.Cooldown * Rarities.CooldownMultiplier(Steps);
    public bool Matches(WeaponItem other) => other != null && other.Def == Def && other.Rarity == Rarity;
}

// The weapons carried this run. The same weapon can be carried more than once, and two identical ones combine.
public class Loadout {
    public const int MAX_WEAPONS = 5;

    private static Loadout _instance;
    public static Loadout Instance => _instance ??= new Loadout();

    public static void ResetRun() {
        _instance = new Loadout();
    }

    public event Action OnChanged;

    private readonly List<WeaponItem> _weapons = new List<WeaponItem> { StartingWeapon() };

    private static WeaponItem StartingWeapon() {
        WeaponDef def = WeaponCatalog.Get(WeaponCatalog.STARTING_WEAPON);
        return new WeaponItem(def, def.Rarity);
    }

    public IReadOnlyList<WeaponItem> Weapons => _weapons;
    public bool IsFull => _weapons.Count >= MAX_WEAPONS;
    public bool CanSell => _weapons.Count > 1;

    public static int PriceOf(WeaponItem item, int wave) => Mathf.RoundToInt(Rarities.Price(item.Rarity, wave) * Characters.WeaponPriceMultiplier);
    public static int SellValueOf(WeaponItem item, int wave) => Mathf.FloorToInt(PriceOf(item, wave) * GameData.Economy.SellPercent / 100f);

    private int FindMatch(WeaponItem item, int except = -1) {
        if (item.Rarity >= Rarities.HIGHEST) return -1;
        for (int i = 0; i < _weapons.Count; i++) {
            if (i != except && _weapons[i].Matches(item)) return i;
        }
        return -1;
    }

    public bool CombinesWithCarried(WeaponItem item) => FindMatch(item) >= 0;
    public bool CanCombine(int slot) => slot >= 0 && slot < _weapons.Count && FindMatch(_weapons[slot], slot) >= 0;

    // With every slot taken, a new weapon still fits if it combines with one already carried.
    public bool HasRoomFor(WeaponItem item) => !IsFull || CombinesWithCarried(item);

    public bool TryBuy(WeaponItem item, int wave) {
        if (!HasRoomFor(item) || !Wallet.Instance.TrySpend(PriceOf(item, wave))) {
            SFX.Play(SFX.Denied, 0.8f);
            return false;
        }
        if (IsFull) Raise(FindMatch(item));
        else _weapons.Add(item);
        SFX.Play(SFX.Buy, 0.7f);
        OnChanged?.Invoke();
        return true;
    }

    public bool TryCombine(int slot) {
        if (!CanCombine(slot)) {
            SFX.Play(SFX.Denied, 0.8f);
            return false;
        }
        int other = FindMatch(_weapons[slot], slot);
        int keep = Mathf.Min(slot, other);
        Raise(keep);
        _weapons.RemoveAt(Mathf.Max(slot, other));
        SFX.Play(SFX.PowerUp, 0.8f, 1.1f);
        OnChanged?.Invoke();
        return true;
    }

    public bool TrySell(int slot, int wave) {
        if (!CanSell || slot < 0 || slot >= _weapons.Count) {
            SFX.Play(SFX.Denied, 0.8f);
            return false;
        }
        int value = SellValueOf(_weapons[slot], wave);
        _weapons.RemoveAt(slot);
        Wallet.Instance.Refund(value);
        SFX.Play(SFX.Coin, 0.7f);
        OnChanged?.Invoke();
        return true;
    }

    public void RaiseRandom() {
        var candidates = new List<int>();
        for (int i = 0; i < _weapons.Count; i++) {
            if (_weapons[i].Rarity < Rarities.HIGHEST) candidates.Add(i);
        }
        if (candidates.Count == 0) return;
        Raise(candidates[UnityEngine.Random.Range(0, candidates.Count)]);
        OnChanged?.Invoke();
    }

    private void Raise(int slot) {
        _weapons[slot] = new WeaponItem(_weapons[slot].Def, _weapons[slot].Rarity + 1);
    }

    public WeaponFamily TopFamily() {
        var counts = new Dictionary<WeaponFamily, int>();
        WeaponFamily top = _weapons[0].Def.Family;
        foreach (WeaponItem w in _weapons) {
            counts.TryGetValue(w.Def.Family, out int n);
            counts[w.Def.Family] = n + 1;
            if (n + 1 > counts[top]) top = w.Def.Family;
        }
        return top;
    }

    public void Set(WeaponItem[] weapons) {
        _weapons.Clear();
        _weapons.AddRange(weapons);
        OnChanged?.Invoke();
    }

    public string[] Snapshot() {
        var saved = new string[_weapons.Count];
        for (int i = 0; i < saved.Length; i++) saved[i] = _weapons[i].Def.Id + ":" + (int)_weapons[i].Rarity;
        return saved;
    }

    public void Restore(string[] saved) {
        _weapons.Clear();
        foreach (string entry in saved ?? new string[0]) {
            string[] parts = entry.Split(':');
            WeaponDef def = WeaponCatalog.Get(parts[0]);
            if (def == null || IsFull) continue;
            int rarity = parts.Length > 1 && int.TryParse(parts[1], out int r) ? Mathf.Clamp(r, 0, (int)Rarities.HIGHEST) : 0;
            _weapons.Add(new WeaponItem(def, (Rarity)rarity));
        }
        if (_weapons.Count == 0) _weapons.Add(StartingWeapon());
        OnChanged?.Invoke();
    }
}
