using System.Collections.Generic;
using UnityEngine;

public enum WeaponFamily { Brew, Shot, Herbal, Light, Spark, Touch }

public class WeaponDef {
    public string Id;
    public string Name;
    public string Description;
    public WeaponFamily Family;
    public Rarity Rarity;
    public float Cure;
    public float Cooldown;
    public float Range;
    public float Contact;
    public System.Func<Weapon> Create;

    public Color Color => WeaponCatalog.FamilyColor(Family);
}

public static class WeaponCatalog {
    public const string STARTING_WEAPON = "splash";

    public static readonly List<WeaponDef> All = new List<WeaponDef> {
        new WeaponDef { Id = STARTING_WEAPON, Name = "Splash Potion", Family = WeaponFamily.Brew,
            Cure = 12f, Cooldown = 1.6f, Range = 10f, Contact = 2.8f, Create = () => new SplashPotionWeapon(),
            Description = "Splashes the thickest group" },
        new WeaponDef { Id = "revolver", Name = "Tonic Revolver", Family = WeaponFamily.Shot,
            Cure = 6f, Cooldown = 0.8f, Range = 11f, Contact = 0.4f, Create = () => new RevolverWeapon(),
            Description = "Quick shots at the nearest infected" },
        new WeaponDef { Id = "sage", Name = "Sage Bundle", Family = WeaponFamily.Herbal,
            Cure = 3f, Cooldown = 0.5f, Range = 3f, Contact = 3f, Create = () => new SageWeapon(),
            Description = "Healing smoke all around you" },
        new WeaponDef { Id = "lantern", Name = "Blessed Lantern", Family = WeaponFamily.Light,
            Cure = 7f, Cooldown = 0.9f, Range = 2.5f, Contact = 1.1f, Create = () => new LanternWeapon(),
            Description = "Circles you and cures what it touches" },
        new WeaponDef { Id = "jar", Name = "Static Jar", Family = WeaponFamily.Spark,
            Cure = 7f, Cooldown = 1.1f, Range = 8f, Contact = 0.5f, Create = () => new StaticJarWeapon(),
            Description = "A spark that jumps to 2 more infected" },
        new WeaponDef { Id = "spade", Name = "Herb Spade", Family = WeaponFamily.Touch,
            Cure = 11f, Cooldown = 1.4f, Range = 3.2f, Contact = 2.4f, Create = () => new SpadeWeapon(),
            Description = "Wide sweep that pushes infected back" },
    };

    public static WeaponDef Get(string id) => All.Find(w => w.Id == id);

    public static Color FamilyColor(WeaponFamily family) {
        switch (family) {
            case WeaponFamily.Brew: return new Color(1f, 0.58f, 0.18f);
            case WeaponFamily.Shot: return new Color(0.45f, 0.75f, 1f);
            case WeaponFamily.Herbal: return new Color(0.5f, 0.9f, 0.4f);
            case WeaponFamily.Light: return new Color(1f, 0.88f, 0.45f);
            case WeaponFamily.Spark: return new Color(0.6f, 0.6f, 1f);
            default: return new Color(0.95f, 0.5f, 0.45f);
        }
    }
}
