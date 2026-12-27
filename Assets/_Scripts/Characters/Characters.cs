using System.Collections.Generic;
using UnityEngine;

// The character assets in _SOs/Resources/Characters. They unlock in order, one for each run won.
public static class Characters {
    private static List<CharacterDef> _all;
    private static CharacterDef _current;

    public static List<CharacterDef> All {
        get {
            if (_all != null) return _all;
            _all = new List<CharacterDef>(Resources.LoadAll<CharacterDef>("Characters"));
            _all.Sort((a, b) => a.UnlockOrder != b.UnlockOrder ? a.UnlockOrder.CompareTo(b.UnlockOrder) : string.CompareOrdinal(a.Id, b.Id));
            var ids = new HashSet<string>();
            foreach (CharacterDef c in _all) {
                if (string.IsNullOrEmpty(c.Id) || !ids.Add(c.Id)) Debug.LogError($"{c.name} needs an Id that no other character uses.", c);
            }
            return _all;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reload() {
        _all = null;
        _current = null;
    }

    // The character of the run being played.
    public static CharacterDef Current => _current != null ? _current : _current = All[0];
    public static bool Has(Passive passive) => Current.Passive == passive;

    public static CharacterDef Get(string id) => All.Find(c => c.Id == id) ?? All[0];

    // The character picked for the next new run.
    public static CharacterDef Selected {
        get {
            CharacterDef c = Get(SaveSystem.SelectedCharacter);
            return IsUnlocked(c) ? c : All[0];
        }
    }

    public static int UnlockedCount => Mathf.Clamp(SaveSystem.UnlockedCharacters, 1, All.Count);
    public static bool IsUnlocked(CharacterDef c) => All.IndexOf(c) < UnlockedCount;

    // Returns the new character, or null when everyone is already unlocked.
    public static CharacterDef UnlockNext() {
        int unlocked = UnlockedCount;
        if (unlocked >= All.Count) return null;
        SaveSystem.UnlockedCharacters = unlocked + 1;
        return All[unlocked];
    }

    public static void StartRun(CharacterDef character) {
        _current = character;
        character.ApplyStats();
        Loadout.Instance.Set(character.CreateWeapons());
        if (!Player.Exists) return;
        CharacterModel.Show(character);
        Player.Instance.RestoreHealth(0);
    }

    // The passive's percentage as a fraction, or 0 when the current character has another passive.
    private static float Share(Passive passive) => Has(passive) ? Current.PassiveAmount / 100f : 0f;

    public static float PriceMultiplier => Has(Passive.Outlaw) ? 1f + Current.PassiveExtra / 100f : 1f - Share(Passive.Haggler);
    public static float WeaponPriceMultiplier => 1f + Share(Passive.Heirloom);
    public static int ExtraRelicOffers => Has(Passive.TwoWeapons) ? -Mathf.RoundToInt(Current.PassiveAmount) : 0;
    public static bool CanUse(WeaponDef weapon) => !Has(Passive.Brawler) || weapon.Family == WeaponFamily.Touch;

    public static float FamilyHaste(WeaponFamily family) {
        switch (family) {
            case WeaponFamily.Brew: return 1f + Share(Passive.QuickBrews);
            case WeaponFamily.Herbal: return 1f + Share(Passive.HerbGrower);
            case WeaponFamily.Spark: return 1f + Share(Passive.Tinkerer);
            default: return 1f;
        }
    }

    public static float FamilyArea(WeaponFamily family) => family == WeaponFamily.Herbal ? 1f + Share(Passive.WideRoots) : 1f;
}
