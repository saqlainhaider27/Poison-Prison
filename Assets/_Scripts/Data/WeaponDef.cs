using UnityEngine;

public enum WeaponFamily { Brew, Shot, Herbal, Light, Spark, Touch }

// How a weapon behaves. Several weapon assets can share one behaviour with different numbers.
public enum WeaponBehaviour { SplashPotion, Revolver, Sage, Lantern, StaticJar, Spade }

[CreateAssetMenu(fileName = "New Weapon", menuName = "Poison Prison/Weapon")]
public class WeaponDef : ItemDef {
    public WeaponFamily Family;
    public WeaponBehaviour Behaviour;

    [Header("At its lowest rarity")]
    [Min(0f), Tooltip("Resistance removed per hit")] public float Cure = 10f;
    [Min(0.05f), Tooltip("Seconds between attacks")] public float Cooldown = 1f;
    [Min(0f), Tooltip("How far it reaches, in metres")] public float Range = 7f;
    [Min(0f), Tooltip("Radius it cures where it lands, in metres")] public float Contact = 1f;

    [Header("Only used by some behaviours")]
    [Min(0), Tooltip("Static Jar: how many more infected the spark reaches")] public int Jumps = 2;
    [Min(0f), Tooltip("Static Jar: longest jump, in metres")] public float JumpRange = 4f;
    [Min(0f), Tooltip("Spade: how far it pushes, in metres")] public float Push = 2.2f;
    [Min(0.1f), Tooltip("Lantern: metres per second")] public float FlySpeed = 9f;

    public Color Color => WeaponCatalog.FamilyColor(Family);

    public Weapon Create() {
        switch (Behaviour) {
            case WeaponBehaviour.Revolver: return new RevolverWeapon();
            case WeaponBehaviour.Sage: return new SageWeapon();
            case WeaponBehaviour.Lantern: return new LanternWeapon();
            case WeaponBehaviour.StaticJar: return new StaticJarWeapon();
            case WeaponBehaviour.Spade: return new SpadeWeapon();
            default: return new SplashPotionWeapon();
        }
    }
}
