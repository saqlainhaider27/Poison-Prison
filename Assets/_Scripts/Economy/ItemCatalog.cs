using System;
using System.Collections.Generic;
using UnityEngine;

public enum Rarity { Common, Rare, Epic }

public class ConsumableDef {
    public ConsumableType Type;
    public string Name;
    public string Description;
    public int Price;
    public string Hotkey;
    public Color Color;
}

public class UpgradeDef {
    public string Id;
    public string Name;
    public string Description;
    public int BaseCost;
    public float CostGrowth = 1.5f;
    public int MaxLevel = 5;
    public Action Apply;

    public int CostForLevel(int currentLevel) {
        return Mathf.RoundToInt(BaseCost * Mathf.Pow(CostGrowth, currentLevel));
    }
}

public class BuffDef {
    public string Id;
    public string Name;
    public string Description;
    public Rarity Rarity;
    public int MaxStacks = 99;
    public Action Apply;
}

public static class ItemCatalog {
    private static PlayerStats S => PlayerStats.Instance;

    public static readonly List<ConsumableDef> Consumables = new List<ConsumableDef> {
        new ConsumableDef { Type = ConsumableType.SplashPotion, Name = "Splash Potion", Price = 12, Hotkey = "LMB",
            Description = "Throw at the cursor. Cures infected villagers in the splash (not patient zero).", Color = new Color(0.3f, 0.9f, 0.5f) },
        new ConsumableDef { Type = ConsumableType.Antidote, Name = "Antidote", Price = 20, Hotkey = "1",
            Description = "Clears your infection and restores 1 heart.", Color = new Color(0.4f, 0.7f, 1f) },
        new ConsumableDef { Type = ConsumableType.SpeedTonic, Name = "Speed Tonic", Price = 15, Hotkey = "2",
            Description = "+40% move speed for 8 seconds.", Color = new Color(1f, 0.85f, 0.2f) },
        new ConsumableDef { Type = ConsumableType.GarlicWard, Name = "Garlic Ward", Price = 25, Hotkey = "3",
            Description = "Immune to infection for 6 seconds.", Color = new Color(0.95f, 0.95f, 0.85f) },
        new ConsumableDef { Type = ConsumableType.CalmingBell, Name = "Calming Bell", Price = 30, Hotkey = "4",
            Description = "Stuns every infected within 12m for 4 seconds.", Color = new Color(0.8f, 0.5f, 1f) },
    };

    public static ConsumableDef GetConsumable(ConsumableType type) => Consumables.Find(c => c.Type == type);

    public static readonly List<UpgradeDef> Upgrades = new List<UpgradeDef> {
        new UpgradeDef { Id = "boots", Name = "Running Boots", Description = "+8% move speed", BaseCost = 20,
            Apply = () => S.AddPercent(StatType.MoveSpeed, 0.08f) },
        new UpgradeDef { Id = "mask", Name = "Plague Mask", Description = "-10% infection taken", BaseCost = 25,
            Apply = () => S.AddPercent(StatType.InfectionTaken, -0.10f) },
        new UpgradeDef { Id = "immune", Name = "Herbal Diet", Description = "+30% infection recovery", BaseCost = 18,
            Apply = () => S.AddPercent(StatType.RecoveryRate, 0.30f) },
        new UpgradeDef { Id = "heart", Name = "Strong Constitution", Description = "+1 max heart", BaseCost = 45, CostGrowth = 1.8f, MaxLevel = 4,
            Apply = () => { S.AddFlat(StatType.MaxHealth, 1f); if (Player.Exists) Player.Instance.SyncMaxHealth(1); } },
        new UpgradeDef { Id = "flask", Name = "Bigger Flasks", Description = "+15% splash radius", BaseCost = 22,
            Apply = () => S.AddPercent(StatType.PotionRadius, 0.15f) },
        new UpgradeDef { Id = "arm", Name = "Throwing Arm", Description = "+15% throw range", BaseCost = 15,
            Apply = () => S.AddPercent(StatType.ThrowRange, 0.15f) },
        new UpgradeDef { Id = "hands", Name = "Quick Hands", Description = "-12% potion cooldown", BaseCost = 20,
            Apply = () => S.AddPercent(StatType.PotionCooldown, -0.12f) },
        new UpgradeDef { Id = "satchel", Name = "Potion Satchel", Description = "+2 potion capacity", BaseCost = 18,
            Apply = () => S.AddFlat(StatType.PotionCapacity, 2f) },
        new UpgradeDef { Id = "greed", Name = "Merchant's Ledger", Description = "+10% coins earned", BaseCost = 30,
            Apply = () => S.AddPercent(StatType.CoinMultiplier, 0.10f) },
        new UpgradeDef { Id = "luck", Name = "Rabbit's Foot", Description = "+6% loot drop chance", BaseCost = 25,
            Apply = () => S.AddFlat(StatType.LootChance, 0.06f) },
        new UpgradeDef { Id = "magnet", Name = "Lodestone", Description = "+0.8m pickup radius", BaseCost = 12,
            Apply = () => S.AddFlat(StatType.PickupRadius, 0.8f) },
        new UpgradeDef { Id = "quarantine", Name = "Quarantine Signs", Description = "Villagers get infected 8% slower", BaseCost = 28,
            Apply = () => S.AddPercent(StatType.VillagerInfectionMultiplier, -0.08f) },
    };

    public static readonly List<BuffDef> Buffs = new List<BuffDef> {
        new BuffDef { Id = "swift", Name = "Swift Feet", Rarity = Rarity.Common, Description = "+10% move speed",
            Apply = () => S.AddPercent(StatType.MoveSpeed, 0.10f) },
        new BuffDef { Id = "skin", Name = "Thick Skin", Rarity = Rarity.Common, Description = "-12% infection taken",
            Apply = () => S.AddPercent(StatType.InfectionTaken, -0.12f) },
        new BuffDef { Id = "breath", Name = "Deep Breaths", Rarity = Rarity.Common, Description = "+40% infection recovery",
            Apply = () => S.AddPercent(StatType.RecoveryRate, 0.40f) },
        new BuffDef { Id = "pocket", Name = "Pocket Change", Rarity = Rarity.Common, Description = "+15% coins earned",
            Apply = () => S.AddPercent(StatType.CoinMultiplier, 0.15f) },
        new BuffDef { Id = "spare", Name = "Spare Flasks", Rarity = Rarity.Common, Description = "+1 potion capacity and +2 potions now",
            Apply = () => { S.AddFlat(StatType.PotionCapacity, 1f); Inventory.Instance.Add(ConsumableType.SplashPotion, 2); } },
        new BuffDef { Id = "stash", Name = "Hidden Stash", Rarity = Rarity.Common, Description = "Gain 25 coins",
            Apply = () => Wallet.Instance.Earn(25) },
        new BuffDef { Id = "magnet", Name = "Sticky Fingers", Rarity = Rarity.Common, Description = "+1m pickup radius",
            Apply = () => S.AddFlat(StatType.PickupRadius, 1f) },

        new BuffDef { Id = "alchemist", Name = "Alchemist", Rarity = Rarity.Rare, Description = "+30% splash radius",
            Apply = () => S.AddPercent(StatType.PotionRadius, 0.30f) },
        new BuffDef { Id = "bounty", Name = "Bounty Hunter", Rarity = Rarity.Rare, Description = "+3 coins per villager cured",
            Apply = () => S.AddFlat(StatType.CureBounty, 3f) },
        new BuffDef { Id = "longarm", Name = "Long Arm", Rarity = Rarity.Rare, Description = "+30% throw range",
            Apply = () => S.AddPercent(StatType.ThrowRange, 0.30f) },
        new BuffDef { Id = "herd", Name = "Herd Immunity", Rarity = Rarity.Rare, Description = "Villagers get infected 20% slower",
            Apply = () => S.AddPercent(StatType.VillagerInfectionMultiplier, -0.20f) },
        new BuffDef { Id = "lucky", Name = "Four-Leaf Clover", Rarity = Rarity.Rare, Description = "+15% loot drop chance",
            Apply = () => S.AddFlat(StatType.LootChance, 0.15f) },
        new BuffDef { Id = "fasthands", Name = "Juggler", Rarity = Rarity.Rare, Description = "-25% potion cooldown",
            Apply = () => S.AddPercent(StatType.PotionCooldown, -0.25f) },
        new BuffDef { Id = "brewer", Name = "Field Brewer", Rarity = Rarity.Rare, Description = "Start each wave with +2 free potions",
            Apply = () => S.AddFlat(StatType.WaveStartPotions, 2f) },

        new BuffDef { Id = "heart", Name = "Second Heart", Rarity = Rarity.Epic, Description = "+1 max heart and fully heal", MaxStacks = 3,
            Apply = () => { S.AddFlat(StatType.MaxHealth, 1f); if (Player.Exists) Player.Instance.Heal(99); } },
        new BuffDef { Id = "chain", Name = "Chain Reaction", Rarity = Rarity.Epic, Description = "Cured villagers cleanse infected within 2.5m", MaxStacks = 3,
            Apply = () => S.AddFlat(StatType.ChainCureRadius, 2.5f) },
        new BuffDef { Id = "vaccine", Name = "Vaccine", Rarity = Rarity.Epic, Description = "Cured villagers are immune for 20s", MaxStacks = 3,
            Apply = () => S.AddFlat(StatType.VaccineDuration, 20f) },
        new BuffDef { Id = "sluggish", Name = "Sluggish Strain", Rarity = Rarity.Epic, Description = "Infected move 15% slower", MaxStacks = 3,
            Apply = () => S.AddPercent(StatType.InfectedSpeedMultiplier, -0.15f) },
        new BuffDef { Id = "midas", Name = "Midas Touch", Rarity = Rarity.Epic, Description = "+40% coins earned",
            Apply = () => S.AddPercent(StatType.CoinMultiplier, 0.40f) },
    };

    public static Color RarityColor(Rarity rarity) {
        switch (rarity) {
            case Rarity.Rare: return new Color(0.35f, 0.6f, 1f);
            case Rarity.Epic: return new Color(0.75f, 0.4f, 1f);
            default: return new Color(0.75f, 0.75f, 0.75f);
        }
    }
}
