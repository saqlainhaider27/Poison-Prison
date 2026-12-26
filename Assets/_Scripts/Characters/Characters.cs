using System.Collections.Generic;
using UnityEngine;

public enum Passive {
    LastingCure,
    QuickBrews,
    LongShot,
    GoldDigger,
    Collector,
    Haggler,
    HerbGrower,
    Momentum,
    WideRoots,
    TwoWeapons,
    RunningStart,
    Guardian,
    Outlaw,
    Rally,
    FirstTouch,
    BigShove,
    Tinkerer,
    LoneHunter,
    Brawler,
    WindRunner,
    Heirloom,
}

// A weapon some characters start with may not exist yet; the stand-in from the same family is used until it does.
public class StartWeapon {
    private readonly string _id;
    private readonly string _standIn;
    private readonly Rarity _rarity;

    public StartWeapon(string id, string standIn, Rarity rarity) {
        _id = id;
        _standIn = standIn;
        _rarity = rarity;
    }

    public WeaponItem Create() => new WeaponItem(WeaponCatalog.Get(_id) ?? WeaponCatalog.Get(_standIn), _rarity);
}

public class CharacterDef {
    public string Id;
    public string Name;
    public string Model;
    public Passive Passive;
    public string PassiveText;
    public int Hearts;
    public float Speed;
    public float Cure;
    public float Haste;
    public float Range;
    public float Area;
    public float Resist;
    public int Luck;
    public StartWeapon[] Weapons;

    public WeaponItem[] CreateWeapons() => System.Array.ConvertAll(Weapons, w => w.Create());

    public void ApplyStats() {
        PlayerStats s = PlayerStats.Instance;
        s.AddFlat(StatType.MaxHealth, Hearts - s.GetStat(StatType.MaxHealth).Base);
        s.AddFlat(StatType.MoveSpeed, Speed - s.GetStat(StatType.MoveSpeed).Base);
        s.AddFlat(StatType.Luck, Luck);
        s.AddPercent(StatType.CurePower, Cure);
        s.AddPercent(StatType.AttackSpeed, Haste);
        s.AddPercent(StatType.Range, Range);
        s.AddPercent(StatType.ContactArea, Area);
        s.AddPercent(StatType.InfectionTaken, -Resist);
        if (Passive == Passive.Collector) s.AddPercent(StatType.PickupRadius, 1f);
        if (Passive == Passive.Outlaw) s.AddPercent(StatType.CoinMultiplier, 0.25f);
    }
}

// Characters unlock in this order, one for each run won.
public static class Characters {
    public static readonly List<CharacterDef> All = new List<CharacterDef> {
        C("elias", "Father Elias", "Priest_Male_01", 3, 7f, 0, 0, 0, 0, 0, 0, Passive.LastingCure,
            "Cured villagers are immune for 2s longer", W("splash")),
        C("rosa", "Rosa Delgado", "Mexican_Female_01", 3, 7.4f, 0, 10, 0, -10, 0, 5, Passive.QuickBrews,
            "Brew weapons attack 10% faster", W("vials", "splash")),
        C("buck", "Buck Harlan", "Hunter_Male_01", 3, 7f, 0, 0, 20, -10, 0, 0, Passive.LongShot,
            "+1% cure power for every metre to the target", W("revolver")),
        C("pete", "Old Pete", "GoldMiner_Male_01", 4, 6.6f, 5, 0, -15, 0, 5, 0, Passive.GoldDigger,
            "Cures have a 10% chance to dig up 3 coins", W("spade")),
        C("clara", "Clara Whitlock", "Traveller_Female_01", 3, 7.7f, -5, 0, 0, 0, 0, 10, Passive.Collector,
            "Doubled pickup radius", W("lantern")),
        C("silas", "Silas Crane", "SnakeOilSales_Male_01", 3, 7f, -10, 0, 0, 0, 0, 10, Passive.Haggler,
            "Weapons and relics cost 12% less", W("jar")),
        C("willow", "Willow", "NativeAmerican_Female_01", 3, 7.2f, 0, 0, -10, 15, 0, 0, Passive.HerbGrower,
            "Herbal weapons attack 15% faster", W("sage")),
        C("mateo", "Mateo Cruz", "Mexican_Male_01", 3, 7.3f, 0, 12, -15, 0, 0, 0, Passive.Momentum,
            "+15% attack speed for 3s after each cure", W("kettle", "jar")),
        C("jack", "Dusty Jack", "GoldMiner_Male_02", 4, 6.4f, 0, 0, 0, 10, 0, 0, Passive.WideRoots,
            "Herbal weapons have 25% more contact area", W("seeds", "sage")),
        C("cole", "Sergeant Cole", "Soldier_Male_01", 3, 6.8f, -10, 10, 0, 0, 5, 0, Passive.TwoWeapons,
            "Starts with 2 weapons, but the shop shows 1 fewer relic", W("revolver"), W("lancet", "spade")),
        C("hawk", "Swift Hawk", "NativeAmericanWarrior_Male_01", 2, 8.4f, 10, 10, 0, 0, 0, 0, Passive.RunningStart,
            "After running 25m, the next hit is a miracle cure", W("lancet", "spade")),
        C("aiyana", "Grandmother Aiyana", "NativeAmericanElder_Female_01", 3, 6.2f, 0, 0, 0, 20, 10, 5, Passive.Guardian,
            "Villagers within 6m are infected 25% slower", W("pollen", "sage", Rarity.Rare)),
        C("red", "Red McGraw", "Bandit_Male_01", 3, 7.5f, 10, 0, -20, 0, -10, 0, Passive.Outlaw,
            "+25% coins, but weapons and relics cost 10% more", W("sprayer", "revolver", Rarity.Rare)),
        C("hargrove", "Captain Hargrove", "Captain_Male_01", 4, 6.5f, 0, -5, 0, 10, 5, 0, Passive.Rally,
            "+2% cure power for each healthy villager within 8m", W("bell", "lantern", Rarity.Rare)),
        C("tala", "Tala", "NativeAmericanWarrior_Female_01", 3, 7.6f, 0, 5, 10, -10, 0, 0, Passive.FirstTouch,
            "The first hit on every infected does double cure", W("star", "lantern", Rarity.Rare)),
        C("tom", "Big Tom", "Thug_Male_01", 5, 6f, 15, -15, -10, 10, 10, -5, Passive.BigShove,
            "Losing a heart throws nearby infected away", W("hammer", "spade", Rarity.Rare)),
        C("diego", "Diego Vargas", "Mexican_Male_02", 3, 7f, -15, 10, 0, 0, 0, 5, Passive.Tinkerer,
            "Spark weapons attack 30% faster", W("nurse", "jar", Rarity.Rare)),
        C("wolf", "Grey Wolf", "NativeAmericanWarrior_Male_02", 2, 7.4f, 20, -10, 25, -20, 0, 0, Passive.LoneHunter,
            "+30% cure power while no infected is within 6m", W("rifle", "revolver", Rarity.Rare)),
        C("knuckles", "Knuckles Malone", "Thug_Male_02", 4, 6.8f, 10, 0, -30, 0, 10, -10, Passive.Brawler,
            "Starts with 2 weapons, but only finds Touch weapons", W("spade"), W("hammer", "spade", Rarity.Rare)),
        C("elk", "Running Elk", "NativeAmericanWarrior_Male_03", 3, 8f, 0, 5, 0, -10, -5, 0, Passive.WindRunner,
            "Each cure gives +3% move speed for 5s, up to 30%", W("spear", "spade", Rarity.Epic)),
        C("bear", "Chief Stone Bear", "NativeAmericanChief_Male_01", 4, 6.4f, -10, -10, 0, 15, 10, 10, Passive.Heirloom,
            "Starts with a Legendary weapon, but new weapons cost 20% more", W("elderbloom", "sage", Rarity.Legendary)),
    };

    private static StartWeapon W(string id, string standIn = null, Rarity rarity = Rarity.Common) => new StartWeapon(id, standIn ?? id, rarity);

    private static CharacterDef C(string id, string name, string model, int hearts, float speed, int cure, int haste, int range, int area, int resist, int luck,
        Passive passive, string passiveText, params StartWeapon[] weapons) => new CharacterDef {
            Id = id, Name = name, Model = "Character_" + model, Hearts = hearts, Speed = speed,
            Cure = cure / 100f, Haste = haste / 100f, Range = range / 100f, Area = area / 100f, Resist = resist / 100f, Luck = luck,
            Passive = passive, PassiveText = passiveText, Weapons = weapons,
        };

    // The character of the run being played.
    public static CharacterDef Current { get; private set; } = All[0];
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
        Current = character;
        character.ApplyStats();
        Loadout.Instance.Set(character.CreateWeapons());
        if (!Player.Exists) return;
        CharacterModel.Show(character);
        Player.Instance.RestoreHealth(0);
    }

    public static float PriceMultiplier => Has(Passive.Haggler) ? 0.88f : Has(Passive.Outlaw) ? 1.1f : 1f;
    public static float WeaponPriceMultiplier => Has(Passive.Heirloom) ? 1.2f : 1f;
    public static int ExtraRelicOffers => Has(Passive.TwoWeapons) ? -1 : 0;
    public static bool CanUse(WeaponDef weapon) => !Has(Passive.Brawler) || weapon.Family == WeaponFamily.Touch;

    public static float FamilyHaste(WeaponFamily family) {
        if (Has(Passive.QuickBrews) && family == WeaponFamily.Brew) return 1.1f;
        if (Has(Passive.HerbGrower) && family == WeaponFamily.Herbal) return 1.15f;
        if (Has(Passive.Tinkerer) && family == WeaponFamily.Spark) return 1.3f;
        return 1f;
    }

    public static float FamilyArea(WeaponFamily family) => Has(Passive.WideRoots) && family == WeaponFamily.Herbal ? 1.25f : 1f;
}
