using System;
using System.Collections.Generic;

public class RelicDef {
    public string Id;
    public string Name;
    public string Description;
    public Rarity Rarity;
    public int Max = 1;
    // Null for relics whose effect is checked where it happens.
    public Action Apply;
}

public class BuffDef {
    public string Id;
    public string Name;
    public string Description;
    public Rarity Rarity;
    public int MaxStacks = 99;
    public Action Apply;
}

// Relics that do more than change a stat.
public static class Relic {
    public const string SecondOpinion = "opinion";
    public const string LoadedSaddlebag = "saddlebag";
    public const string BarbersPole = "barber";
    public const string PressureGauge = "gauge";
    public const string TownCrier = "crier";
    public const string CopperWiring = "copper";
    public const string FieldHospital = "hospital";
    public const string BorrowedTime = "borrowed";
    public const string SilverTongue = "tongue";
    public const string HeartOfTheVillage = "villageheart";
    public const string HourglassOfMercy = "hourglass";
    public const string Ambidexterity = "ambidexterity";
    public const string SaintsBones = "bones";
    public const string TheFirstCure = "firstcure";
}

public static class Blessing {
    public const string BedsideManner = "bedside";
    public const string FieldMedic = "medic";
    public const string Specialist = "specialist";
    public const string Overdose = "overdose";
    public const string GuardianAngel = "angel";
}

public static class ItemCatalog {
    private static PlayerStats S => PlayerStats.Instance;

    private static void AddHeart() {
        S.AddFlat(StatType.MaxHealth, 1f);
        if (Player.Exists) Player.Instance.SyncMaxHealth(1);
    }

    private static RelicDef R(string id, string name, Rarity rarity, int max, string description, Action apply = null) =>
        new RelicDef { Id = id, Name = name, Rarity = rarity, Max = max, Description = description, Apply = apply };

    private static BuffDef B(string id, string name, Rarity rarity, string description, Action apply = null, int max = 99) =>
        new BuffDef { Id = id, Name = name, Rarity = rarity, Description = description, Apply = apply, MaxStacks = max };

    public static readonly List<RelicDef> Relics = new List<RelicDef> {
        R("boots", "Running Boots", Rarity.Common, 5, "+6% move speed", () => S.AddPercent(StatType.MoveSpeed, 0.06f)),
        R("mask", "Plague Mask", Rarity.Common, 5, "-7% infection taken", () => S.AddPercent(StatType.InfectionTaken, -0.07f)),
        R("diet", "Herbal Diet", Rarity.Common, 5, "+25% infection recovery", () => S.AddPercent(StatType.RecoveryRate, 0.25f)),
        R("glove", "Throwing Glove", Rarity.Common, 5, "+8% weapon range", () => S.AddPercent(StatType.Range, 0.08f)),
        R("flask", "Wide-Neck Flask", Rarity.Common, 5, "+8% contact area", () => S.AddPercent(StatType.ContactArea, 0.08f)),
        R("buckle", "Quick Buckle", Rarity.Common, 5, "+6% attack speed", () => S.AddPercent(StatType.AttackSpeed, 0.06f)),
        R("notes", "Doctor's Notes", Rarity.Common, 5, "+7% cure power", () => S.AddPercent(StatType.CurePower, 0.07f)),
        R("lodestone", "Lodestone", Rarity.Common, 4, "+0.8m pickup radius", () => S.AddFlat(StatType.PickupRadius, 0.8f)),
        R("ledger", "Merchant's Ledger", Rarity.Common, 5, "+8% coins earned", () => S.AddPercent(StatType.CoinMultiplier, 0.08f)),
        R("rabbit", "Rabbit's Foot", Rarity.Common, 5, "+6 luck: better rarities and more drops", () => S.AddFlat(StatType.Luck, 6f)),

        R("constitution", "Strong Constitution", Rarity.Rare, 4, "+1 max heart", AddHeart),
        R("quarantine", "Quarantine Signs", Rarity.Rare, 4, "Villagers are infected 10% slower", () => S.AddPercent(StatType.VillagerInfectionMultiplier, -0.10f)),
        R("horseshoe", "Lucky Horseshoe", Rarity.Rare, 4, "+6% chance of a miracle cure", () => S.AddFlat(StatType.MiracleChance, 0.06f)),
        R(Relic.SecondOpinion, "Second Opinion", Rarity.Rare, 3, "+15% cure power against Brutes"),
        R(Relic.LoadedSaddlebag, "Loaded Saddlebag", Rarity.Rare, 2, "The shop shows 1 extra relic"),
        R(Relic.BarbersPole, "Barber's Pole", Rarity.Rare, 3, "Touch weapons reach 0.6m further"),
        R(Relic.PressureGauge, "Pressure Gauge", Rarity.Rare, 1, "After every 8th attack, a weapon fires again at once"),
        R(Relic.TownCrier, "Town Crier", Rarity.Rare, 1, "Fleeing villagers within 12m run towards you"),

        R("beak", "Plague Doctor's Beak", Rarity.Epic, 2, "-20% infection taken, +10% cure power", () => {
            S.AddPercent(StatType.InfectionTaken, -0.20f);
            S.AddPercent(StatType.CurePower, 0.10f);
        }),
        R(Relic.CopperWiring, "Copper Wiring", Rarity.Epic, 2, "Sparks jump to 1 more infected"),
        R("serum", "Growth Serum", Rarity.Epic, 2, "+20% contact area, -5% attack speed", () => {
            S.AddPercent(StatType.ContactArea, 0.20f);
            S.AddPercent(StatType.AttackSpeed, -0.05f);
        }),
        R(Relic.FieldHospital, "Field Hospital", Rarity.Epic, 1, "Stand still for 1s: villagers within 4m cannot be infected"),
        R(Relic.BorrowedTime, "Borrowed Time", Rarity.Epic, 1, "Each cure cuts 0.1s from every weapon's cooldown"),
        R(Relic.SilverTongue, "Silver Tongue", Rarity.Epic, 1, "Rerolls cost half"),

        R(Relic.HeartOfTheVillage, "Heart of the Village", Rarity.Legendary, 1, "+3% cure power for every 2 healthy villagers"),
        R(Relic.HourglassOfMercy, "Hourglass of Mercy", Rarity.Legendary, 1, "Once per wave, at 40% outbreak, every infected freezes for 3s"),
        R(Relic.Ambidexterity, "Ambidexterity", Rarity.Legendary, 1, "Weapons in slots 1 and 5 attack twice"),
        R(Relic.SaintsBones, "Saint's Bones", Rarity.Legendary, 1, "Once per run, come back with full hearts"),

        R(Relic.TheFirstCure, "The First Cure", Rarity.Mythic, 1, "Each cure also takes 30% resistance off the nearest infected"),
    };

    public static readonly List<BuffDef> Buffs = new List<BuffDef> {
        B("swift", "Swift Feet", Rarity.Common, "+8% move speed", () => S.AddPercent(StatType.MoveSpeed, 0.08f)),
        B("skin", "Thick Skin", Rarity.Common, "-10% infection taken", () => S.AddPercent(StatType.InfectionTaken, -0.10f)),
        B("breath", "Deep Breaths", Rarity.Common, "+40% infection recovery", () => S.AddPercent(StatType.RecoveryRate, 0.40f)),
        B("pocket", "Pocket Change", Rarity.Common, "+12% coins earned", () => S.AddPercent(StatType.CoinMultiplier, 0.12f)),
        B("stash", "Hidden Stash", Rarity.Common, "Gain 30 coins", () => Wallet.Instance.Earn(30)),
        B("magnet", "Sticky Fingers", Rarity.Common, "+1m pickup radius", () => S.AddFlat(StatType.PickupRadius, 1f)),
        B("steady", "Steady Hands", Rarity.Common, "+8% cure power", () => S.AddPercent(StatType.CurePower, 0.08f)),
        B("eyes", "Keen Eyes", Rarity.Common, "+10% weapon range", () => S.AddPercent(StatType.Range, 0.10f)),

        B("alchemist", "Alchemist", Rarity.Rare, "+18% contact area", () => S.AddPercent(StatType.ContactArea, 0.18f)),
        B("bounty", "Bounty Hunter", Rarity.Rare, "+1 coin per villager cured", () => S.AddFlat(StatType.CureBounty, 1f)),
        B("juggler", "Juggler", Rarity.Rare, "+14% attack speed", () => S.AddPercent(StatType.AttackSpeed, 0.14f)),
        B("herd", "Herd Immunity", Rarity.Rare, "Villagers are infected 15% slower", () => S.AddPercent(StatType.VillagerInfectionMultiplier, -0.15f)),
        B("clover", "Four-Leaf Clover", Rarity.Rare, "+15 luck: better rarities and more drops", () => S.AddFlat(StatType.Luck, 15f)),
        B(Blessing.BedsideManner, "Bedside Manner", Rarity.Rare, "Cured villagers run faster for 5s", null, 1),
        B(Blessing.FieldMedic, "Field Medic", Rarity.Rare, "Heal 1 heart at the end of every 3rd wave", null, 3),

        B("heart", "Second Heart", Rarity.Epic, "+1 max heart and fully heal", () => {
            S.AddFlat(StatType.MaxHealth, 1f);
            if (Player.Exists) Player.Instance.Heal(99);
        }, 3),
        B("chain", "Chain Reaction", Rarity.Epic, "Cured villagers release a 2.5m cure burst", () => S.AddFlat(StatType.ChainCureRadius, 2.5f), 3),
        B("vaccine", "Vaccine", Rarity.Epic, "Cured villagers stay immune for 12s", () => S.AddFlat(StatType.VaccineDuration, 12f), 3),
        B("sluggish", "Sluggish Strain", Rarity.Epic, "Infected move 12% slower", () => S.AddPercent(StatType.InfectedSpeedMultiplier, -0.12f), 3),
        B("midas", "Midas Touch", Rarity.Epic, "+30% coins earned", () => S.AddPercent(StatType.CoinMultiplier, 0.30f)),
        B(Blessing.Specialist, "Specialist", Rarity.Epic, "Your most-carried weapon family gains +25% cure power", null, 3),

        B(Blessing.Overdose, "Overdose", Rarity.Legendary, "Miracle cures splash 4m around the target", null, 1),
        B(Blessing.GuardianAngel, "Guardian Angel", Rarity.Legendary, "Ignore the first heart lost each wave", null, 1),
        B("order", "Upgrade Order", Rarity.Legendary, "Raise one random weapon by one rarity", () => Loadout.Instance.RaiseRandom()),
    };
}
