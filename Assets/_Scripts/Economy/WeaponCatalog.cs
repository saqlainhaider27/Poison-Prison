using System.Collections.Generic;
using UnityEngine;

public static class WeaponCatalog {
    public const string STARTING_WEAPON = "splash";

    public static List<WeaponDef> All => ItemCatalog.Weapons;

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
