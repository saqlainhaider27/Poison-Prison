using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class VefectsFXBuilder {
    private const string ELEMENTS = "Assets/Vefects/Flipbook VFX/Elements/";
    private const string POLYGON = "Assets/PolygonParticleFX/Prefabs/";
    private const string SHADER_PATH = "Assets/Vefects/Flipbook VFX/Shared/Shaders/SH_Vefects_Unlit_Flipbook_BIRP_Pro.shader";
    private const string OUT_DIR = "Assets/_Prefabs/FX/Vefects";
    private const string MAT_DIR = "Assets/Materials/FX/Vefects";
    private const string LIBRARY_PATH = "Assets/_SOs/Resources/Visuals/GameFX.asset";
    private const string POTION_PROJECTILE = "Assets/_Prefabs/FX/Potion_Projectile.prefab";
    private const string POTION_PICKUP = "Assets/_Prefabs/Pickups/Pickup_Potion.prefab";

    public const float ORANGE = 0.075f;
    private const float GOLD = 0.12f;
    private const float RED = 0.0f;
    private const float PURPLE = 0.78f;
    private const float NONE = -1f;

    private static readonly string[] PaletteProps = { "_R", "_G", "_B", "_Outline" };

    private struct Part {
        public string Path;
        public float Scale;
        public float Hue;
        public Vector3 Offset;
        public Part(string path, float scale, float hue, Vector3 offset = default) {
            Path = path;
            Scale = scale;
            Hue = hue;
            Offset = offset;
        }
    }

    [MenuItem("Tools/Poison Prison/Apply Vefects FX")]
    public static void Apply() {
        PatchShaderForURP();
        EnsureFolder(OUT_DIR);
        EnsureFolder(MAT_DIR);

        GameFX lib = AssetDatabase.LoadAssetAtPath<GameFX>(LIBRARY_PATH);
        if (lib == null) {
            Debug.LogError("VefectsFXBuilder: GameFX library not found at " + LIBRARY_PATH);
            return;
        }

        string W = ELEMENTS + "Water/", I = ELEMENTS + "Impact/", S = ELEMENTS + "Sparkles/", P = ELEMENTS + "Poison/",
            E = ELEMENTS + "Explosion/", D = ELEMENTS + "Dust/";

        Set(ref lib.PotionSplash, Build("FXV_PotionSplash",
            new Part(W + "VFX_Water_Main_Splash_01_OS", 1.1f, ORANGE),
            new Part(W + "VFX_Water_Ground_Splash_01_OS", 1.1f, ORANGE, new Vector3(0f, 0.05f, 0f)),
            new Part(W + "VFX_Water_Drops_01_OS", 1f, ORANGE)));
        Set(ref lib.CureBurst, Build("FXV_CureBurst",
            new Part(I + "VFX_Impact_Magic_01_OS", 0.55f, GOLD, new Vector3(0f, 1f, 0f)),
            new Part(S + "VFX_Sparkles_01_OS", 0.6f, GOLD, new Vector3(0f, 1.4f, 0f))));
        Set(ref lib.MultiCure, Build("FXV_MultiCure",
            new Part(E + "VFX_Explosion_Magic_01_OS", 0.7f, ORANGE),
            new Part(S + "VFX_Sparkles_01_OS", 1.1f, GOLD)));
        Set(ref lib.VillagerInfected, Build("FXV_VillagerInfected",
            new Part(P + "VFX_Poison_Burst_01", 0.45f, NONE),
            new Part(P + "VFX_Poison_Puff_01_OS", 0.5f, NONE, new Vector3(0f, 0.6f, 0f))));
        Set(ref lib.PatientZeroReveal, Build("FXV_PatientZeroReveal",
            new Part(E + "VFX_Explosion_Poison_01", 0.65f, RED)));
        Set(ref lib.PlayerHurt, Build("FXV_PlayerHurt",
            new Part(I + "VFX_Impact_01_OS", 0.5f, RED)));
        Set(ref lib.BruteWeakened, Build("FXV_BruteWeakened",
            new Part(I + "VFX_Impact_01_OS", 0.45f, PURPLE)));
        Set(ref lib.CrateLand, Build("FXV_CrateLand",
            new Part(D + "VFX_Dust_Omni_Directional_01_OS", 0.55f, NONE)));
        Set(ref lib.CoinCollect, Build("FXV_CoinCollect",
            new Part(S + "VFX_Sparkles_01_OS", 0.3f, GOLD)));
        Set(ref lib.CrateOpen, Build("FXV_CrateOpen",
            new Part(E + "VFX_Explosion_Magic_01_OS", 0.5f, GOLD, new Vector3(0f, 0.6f, 0f)),
            new Part(POLYGON + "FX_Confetti_01", 1f, NONE)));

        int recoloured = RecolourPrefab(POTION_PROJECTILE, ORANGE) + RecolourPrefab(POTION_PICKUP, ORANGE);

        EditorUtility.SetDirty(lib);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Vefects FX applied: library updated, {recoloured} potion particle systems recoloured orange.");
    }

    private static void Set(ref GameObject field, GameObject value) {
        if (value != null) field = value;
    }

    private static void PatchShaderForURP() {
        if (!File.Exists(SHADER_PATH)) return;
        string text = File.ReadAllText(SHADER_PATH);
        const string from = "Tags { \"LightMode\"=\"ForwardBase\" }";
        if (!text.Contains(from)) return;
        File.WriteAllText(SHADER_PATH, text.Replace(from, "Tags { \"LightMode\"=\"SRPDefaultUnlit\" }"));
        AssetDatabase.ImportAsset(SHADER_PATH, ImportAssetOptions.ForceUpdate);
        Debug.Log("Vefects flipbook shader set to render in URP.");
    }

    private static GameObject Build(string name, params Part[] parts) {
        var root = new GameObject(name);
        int built = 0;
        foreach (Part part in parts) {
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(part.Path + ".prefab");
            if (src == null) {
                Debug.LogWarning("VefectsFXBuilder: missing " + part.Path);
                continue;
            }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.transform.SetParent(root.transform, false);
            inst.transform.localPosition = part.Offset;
            inst.transform.localScale = src.transform.localScale * part.Scale;
            foreach (ParticleSystem ps in inst.GetComponentsInChildren<ParticleSystem>(true)) {
                ParticleSystem.MainModule main = ps.main;
                main.loop = false;
                main.playOnAwake = true;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.stopAction = ParticleSystemStopAction.None;
                if (main.duration > 2f) main.duration = 1.5f;
                if (part.Hue >= 0f) {
                    main.startColor = HueGradient(main.startColor, part.Hue);
                    var renderer = ps.GetComponent<ParticleSystemRenderer>();
                    if (renderer != null) renderer.sharedMaterials = HueMaterials(renderer.sharedMaterials, part.Hue);
                }
            }
            built++;
        }
        if (built == 0) {
            Object.DestroyImmediate(root);
            return null;
        }
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, $"{OUT_DIR}/{name}.prefab");
        Object.DestroyImmediate(root);
        return saved;
    }

    private static Material[] HueMaterials(Material[] mats, float hue) {
        var result = new Material[mats.Length];
        for (int i = 0; i < mats.Length; i++) result[i] = HueMaterial(mats[i], hue);
        return result;
    }

    private static Material HueMaterial(Material src, float hue) {
        if (src == null) return null;
        string path = $"{MAT_DIR}/{src.name}_h{Mathf.RoundToInt(hue * 360f)}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) {
            m = new Material(src);
            AssetDatabase.CreateAsset(m, path);
        } else {
            m.CopyPropertiesFromMaterial(src);
        }
        bool any = false;
        foreach (string prop in PaletteProps) {
            if (!src.HasProperty(prop)) continue;
            m.SetColor(prop, Shift(src.GetColor(prop), hue));
            any = true;
        }
        if (!any && src.HasProperty("_Color")) m.SetColor("_Color", Shift(src.GetColor("_Color"), hue));
        if (!any && src.HasProperty("_TintColor")) m.SetColor("_TintColor", Shift(src.GetColor("_TintColor"), hue));
        if (!any && src.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Shift(src.GetColor("_BaseColor"), hue));
        EditorUtility.SetDirty(m);
        return m;
    }

    public static Color Shift(Color c, float hue) {
        float intensity = Mathf.Max(1f, Mathf.Max(c.r, Mathf.Max(c.g, c.b)));
        Color n = new Color(c.r / intensity, c.g / intensity, c.b / intensity);
        Color.RGBToHSV(n, out float h, out float s, out float v);
        if (s < 0.12f) return c;
        Color o = Color.HSVToRGB(hue, s, v) * intensity;
        o.a = c.a;
        return o;
    }

    private static Gradient Shift(Gradient g, float hue) {
        if (g == null) return null;
        var keys = g.colorKeys;
        for (int i = 0; i < keys.Length; i++) keys[i].color = Shift(keys[i].color, hue);
        var result = new Gradient { mode = g.mode };
        result.SetKeys(keys, g.alphaKeys);
        return result;
    }

    private static bool IsNeutral(Color c) {
        Color.RGBToHSV(c, out _, out float s, out _);
        return s < 0.15f;
    }

    private static ParticleSystem.MinMaxGradient HueGradient(ParticleSystem.MinMaxGradient g, float hue) {
        switch (g.mode) {
            case ParticleSystemGradientMode.Color:
                return IsNeutral(g.color) ? g : new ParticleSystem.MinMaxGradient(Shift(g.color, hue));
            case ParticleSystemGradientMode.TwoColors:
                return new ParticleSystem.MinMaxGradient(
                    IsNeutral(g.colorMin) ? g.colorMin : Shift(g.colorMin, hue),
                    IsNeutral(g.colorMax) ? g.colorMax : Shift(g.colorMax, hue));
            case ParticleSystemGradientMode.Gradient:
            case ParticleSystemGradientMode.RandomColor:
                var r = new ParticleSystem.MinMaxGradient(Shift(g.gradient, hue)) { mode = g.mode };
                return r;
            case ParticleSystemGradientMode.TwoGradients:
                return new ParticleSystem.MinMaxGradient(Shift(g.gradientMin, hue), Shift(g.gradientMax, hue));
        }
        return g;
    }

    private static int RecolourPrefab(string path, float hue) {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return 0;
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        int n = 0;
        foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true)) {
            ParticleSystem.MainModule main = ps.main;
            main.startColor = HueGradient(main.startColor, hue);
            var col = ps.colorOverLifetime;
            if (col.enabled) col.color = HueGradient(col.color, hue);
            var trails = ps.trails;
            if (trails.enabled) trails.colorOverLifetime = HueGradient(trails.colorOverLifetime, hue);
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer != null) renderer.sharedMaterials = RecolourOwnMaterials(renderer.sharedMaterials, hue);
            n++;
        }
        foreach (TrailRenderer t in root.GetComponentsInChildren<TrailRenderer>(true)) {
            t.colorGradient = Shift(t.colorGradient, hue);
            t.sharedMaterials = RecolourOwnMaterials(t.sharedMaterials, hue);
            n++;
        }
        foreach (Light l in root.GetComponentsInChildren<Light>(true)) l.color = Shift(l.color, hue);
        foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true)) {
            mr.sharedMaterials = RecolourOwnMaterials(mr.sharedMaterials, hue);
        }
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        return n;
    }

    private static Material[] RecolourOwnMaterials(Material[] mats, float hue) {
        var result = new Material[mats.Length];
        for (int i = 0; i < mats.Length; i++) {
            Material m = mats[i];
            result[i] = m != null && m.name.Contains("PotionGreen") ? OrangePotionMaterial(m, hue) : m;
        }
        return result;
    }

    private static Material OrangePotionMaterial(Material src, float hue) {
        string path = "Assets/Materials/FX/FX_PotionOrange.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) {
            m = new Material(src);
            AssetDatabase.CreateAsset(m, path);
        }
        foreach (string prop in new[] { "_BaseColor", "_Color", "_EmissionColor", "_TintColor" }) {
            if (src.HasProperty(prop)) m.SetColor(prop, Shift(src.GetColor(prop), hue));
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    private static void EnsureFolder(string path) {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
