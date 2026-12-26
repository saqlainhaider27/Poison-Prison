using System;
using System.Collections.Generic;
using UnityEngine;

// What is on sale right now: random weapons after each wave, then random relics in the shop.
public class Offers {
    private const int WEAPON_OFFERS = 3;
    private const int RELIC_OFFERS = 5;
    private const int REROLL_COST = 5;
    private const int REROLL_GROWTH = 3;
    // Some offers copy a carried weapon, so combining does not depend on luck alone.
    private const float MATCH_CHANCE = 0.25f;

    private static Offers _instance;
    public static Offers Instance => _instance ??= new Offers();

    public static void ResetRun() {
        _instance = new Offers();
    }

    public event Action OnChanged;

    // Bought offers become null, so the others keep their place on screen.
    public WeaponItem[] Weapons { get; private set; } = new WeaponItem[0];
    public RelicDef[] Relics { get; private set; } = new RelicDef[0];

    private int _wave = 1;
    private int _rerolls;

    public int RerollCost {
        get {
            int cost = REROLL_COST + _wave + REROLL_GROWTH * _rerolls;
            return RunProgress.Instance.Has(Relic.SilverTongue) ? Mathf.CeilToInt(cost * 0.5f) : cost;
        }
    }

    public void OpenWeapons(int wave) {
        _wave = wave;
        _rerolls = 0;
        RollWeapons();
    }

    public void OpenRelics(int wave) {
        _wave = wave;
        _rerolls = 0;
        RollRelics();
    }

    public string[] SnapshotRelics() => Array.ConvertAll(Relics, r => r != null ? r.Id : "");

    // A continued run shows the same relics it was saved with.
    public void RestoreRelics(string[] ids, int wave) {
        OpenRelics(wave);
        if (ids == null || ids.Length == 0) return;
        Relics = Array.ConvertAll(ids, id => ItemCatalog.Relics.Find(r => r.Id == id));
        OnChanged?.Invoke();
    }

    public bool TryRerollWeapons() => TryReroll(RollWeapons);
    public bool TryRerollRelics() => TryReroll(RollRelics);

    private bool TryReroll(Action roll) {
        if (!Wallet.Instance.TrySpend(RerollCost)) {
            SFX.Play(SFX.Denied, 0.8f);
            return false;
        }
        _rerolls++;
        roll();
        return true;
    }

    public bool TryBuyWeapon(int index) {
        WeaponItem item = Weapons[index];
        if (item == null || !Loadout.Instance.TryBuy(item, _wave)) return false;
        Weapons[index] = null;
        OnChanged?.Invoke();
        return true;
    }

    public bool TryBuyRelic(int index) {
        RelicDef relic = Relics[index];
        if (relic == null || !RunProgress.Instance.TryBuyRelic(relic, _wave)) return false;
        Relics[index] = null;
        OnChanged?.Invoke();
        return true;
    }

    private void RollWeapons() {
        Weapons = new WeaponItem[WEAPON_OFFERS];
        for (int i = 0; i < Weapons.Length; i++) {
            for (int attempt = 0; attempt < 8; attempt++) {
                Weapons[i] = RollWeapon();
                if (!AlreadyOffered(i)) break;
            }
        }
        OnChanged?.Invoke();
    }

    private bool AlreadyOffered(int index) {
        for (int i = 0; i < index; i++) {
            if (Weapons[i].Matches(Weapons[index])) return true;
        }
        return false;
    }

    private WeaponItem RollWeapon() {
        if (UnityEngine.Random.value < MATCH_CHANCE) {
            var carried = new List<WeaponItem>();
            foreach (WeaponItem w in Loadout.Instance.Weapons) {
                if (w.Rarity < Rarities.HIGHEST && Rarities.IsUsual(w.Rarity, _wave)) carried.Add(w);
            }
            if (carried.Count > 0) return carried[UnityEngine.Random.Range(0, carried.Count)];
        }
        Rarity rarity = Rarities.Roll(_wave);
        List<WeaponDef> pool = WeaponCatalog.All.FindAll(w => w.Rarity <= rarity && Characters.CanUse(w));
        return new WeaponItem(pool[UnityEngine.Random.Range(0, pool.Count)], rarity);
    }

    private void RollRelics() {
        int count = RELIC_OFFERS + RunProgress.Instance.RelicCount(Relic.LoadedSaddlebag) + Characters.ExtraRelicOffers;
        var pool = ItemCatalog.Relics.FindAll(r => !RunProgress.Instance.IsMaxed(r));
        var picked = new List<RelicDef>();
        while (picked.Count < count && pool.Count > 0) {
            Rarity rarity = Rarities.Roll(_wave);
            List<RelicDef> candidates = pool.FindAll(r => r.Rarity == rarity);
            if (candidates.Count == 0) {
                // Nothing left of that rarity: take the closest one below it, or anything at all.
                candidates = pool.FindAll(r => r.Rarity < rarity);
                if (candidates.Count == 0) candidates = pool;
            }
            RelicDef pick = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            picked.Add(pick);
            pool.Remove(pick);
        }
        Relics = picked.ToArray();
        OnChanged?.Invoke();
    }
}
