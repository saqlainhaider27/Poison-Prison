using System.IO;
using UnityEditor;
using UnityEngine;

public static class FXPrefabBuilder {
    private const string PACK = "Assets/PolygonParticleFX/";
    private const string PACK_PREFABS = PACK + "Prefabs/";
    private const string PACK_MODELS = PACK + "Models/";
    private const string FX_DIR = "Assets/_Prefabs/FX";
    private const string PICKUP_DIR = "Assets/_Prefabs/Pickups";
    private const string RESOURCES_DIR = "Assets/_SOs/Resources/Visuals";
    private const string MATERIAL_DIR = "Assets/Materials/FX";
    private const string LIBRARY_PATH = RESOURCES_DIR + "/GameFX.asset";

    private static bool _overwrite;

    private static readonly Color Green = new Color(0.35f, 1f, 0.45f);
    private static readonly Color Gold = new Color(1f, 0.82f, 0.25f);
    private static readonly Color Purple = new Color(0.75f, 0.45f, 1f);
    private static readonly Color Red = new Color(1f, 0.25f, 0.2f);

    [MenuItem("Tools/Poison Prison/Create FX Prefabs")]
    public static void CreateMissing() => Build(false);

    [MenuItem("Tools/Poison Prison/Rebuild FX Prefabs (overwrite edits)")]
    public static void RebuildAll() {
        if (EditorUtility.DisplayDialog("Rebuild FX prefabs",
                "This overwrites every prefab in _Prefabs/FX and _Prefabs/Pickups, including your edits. Continue?",
                "Rebuild", "Cancel")) {
            Build(true);
        }
    }

    [MenuItem("Tools/Poison Prison/Convert Particle Pack To URP")]
    public static void ConvertPackMenu() {
        int n = ConvertPackMaterials();
        Debug.Log($"Poison Prison: converted {n} PolygonParticleFX materials to URP.");
    }

    public static void Build(bool overwrite) {
        _overwrite = overwrite;
        EnsureFolder(FX_DIR);
        EnsureFolder(PICKUP_DIR);
        EnsureFolder(RESOURCES_DIR);
        EnsureFolder(MATERIAL_DIR);

        int converted = ConvertPackMaterials();

        GameFX lib = AssetDatabase.LoadAssetAtPath<GameFX>(LIBRARY_PATH);
        if (lib == null) {
            lib = ScriptableObject.CreateInstance<GameFX>();
            AssetDatabase.CreateAsset(lib, LIBRARY_PATH);
        }

        Material gold = GetMaterial("FX_Gold", Gold, 0.8f);
        Material potion = GetMaterial("FX_PotionGreen", Green, 1.4f);
        Material heart = GetMaterial("FX_HeartRed", new Color(1f, 0.2f, 0.3f), 1.2f);
        Material buff = GetMaterial("FX_BuffPurple", Purple, 1.4f);
        Material crystal = GetMaterial("FX_CrystalBlue", new Color(0.4f, 0.75f, 1f), 1.4f);

        Assign(ref lib.CoinPickup, MakePickup("Pickup_Coin", PACK_MODELS + "FX_Money_Coin_01.fbx", 0.45f, gold, null, 1f, true));
        Assign(ref lib.PotionPickup, MakePickup("Pickup_Potion", PACK_MODELS + "FX_Crystal_02.fbx", 0.55f, potion, "FX_Pickup_Health_01", 0.6f, false));
        Assign(ref lib.HeartPickup, MakePickup("Pickup_Heart", PACK_MODELS + "FX_Heart_01.fbx", 0.55f, heart, "FX_Pickup_Heart_01", 0.6f, false));
        Assign(ref lib.BuffPickup, MakePickup("Pickup_Buff", PACK_MODELS + "FX_Question_01.fbx", 0.6f, buff, "FX_Pickup_Question_01", 0.6f, false));
        Assign(ref lib.ConsumablePickup, MakePickup("Pickup_Consumable", PACK_MODELS + "FX_Crystal_01.fbx", 0.55f, crystal, "FX_Pickup_Boost_01", 0.6f, false));
        Assign(ref lib.CratePickup, MakePickup("Pickup_Crate", "Assets/PolygonWesternFrontier/Prefabs/Props/SM_Prop_Crate_01.prefab", 1f, null, "FX_LightRayRound_01", 0.5f, false));
        Assign(ref lib.PotionProjectile, MakeProjectile(potion));

        Assign(ref lib.PotionSplash, MakeVariant("FX_PotionSplash", "FX_Impact_Water_01", 1f, Green, true));
        Assign(ref lib.CureBurst, MakeVariant("FX_CureBurst", "FX_Heal_01", 1f, null, true));
        Assign(ref lib.BruteWeakened, MakeVariant("FX_BruteWeakened", "FX_Impact_Small_01", 1f, Purple, true));
        Assign(ref lib.VillagerInfected, MakeVariant("FX_VillagerInfected", "FX_Poison_Green_01", 0.7f, null, true));
        Assign(ref lib.PatientZeroReveal, MakeVariant("FX_PatientZeroReveal", "FX_Smoke_Black_01", 0.8f, null, true));
        Assign(ref lib.InfectedAura, MakeVariant("FX_InfectedAura", "FX_Flies_01", 0.6f, null, false));
        Assign(ref lib.PatientZeroAura, MakeVariant("FX_PatientZeroAura", "FX_Poison_Purple_01", 0.6f, Red, false));
        Assign(ref lib.StunStars, MakeVariant("FX_StunStars", "FX_StarStunned_01", 0.8f, null, false));

        Assign(ref lib.PlayerHurt, MakeVariant("FX_PlayerHurt", "FX_Impact_Large_01", 1f, Red, true));
        Assign(ref lib.SpeedTrail, MakeVariant("FX_SpeedTrail", "FX_Cartoony_Sprint_01", 1f, null, false));
        Assign(ref lib.ImmunityShield, MakeVariant("FX_ImmunityShield", "FX_Sparkle_Orbit_01", 1f, null, false));
        Assign(ref lib.CalmingBell, MakeVariant("FX_CalmingBell", "FX_Cartoony_Rings_01", 2.5f, Purple, true));
        Assign(ref lib.BuffTaken, MakeVariant("FX_BuffTaken", "FX_LevelUp_01", 1f, null, true));

        Assign(ref lib.CoinCollect, MakeVariant("FX_CoinCollect", "FX_Sparkles_Small_01", 0.5f, Gold, true));
        Assign(ref lib.CoinBurst, MakeVariant("FX_CoinBurst", "FX_Money_Coins_Burst_01", 0.8f, null, true));
        Assign(ref lib.ItemCollect, MakeVariant("FX_ItemCollect", "FX_ExperienceGain_01", 1f, null, true));
        Assign(ref lib.HealCollect, MakeVariant("FX_HealCollect", "FX_Heal_02", 1f, null, true));
        Assign(ref lib.CrateLand, MakeVariant("FX_CrateLand", "FX_Dust_Big_01", 0.6f, null, true));
        Assign(ref lib.CrateOpen, MakeVariant("FX_CrateOpen", "FX_Confetti_01", 1f, null, true));
        Assign(ref lib.MultiCure, MakeVariant("FX_MultiCure", "FX_Fireworks_Small_Orange_01", 1f, null, true));

        EditorUtility.SetDirty(lib);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = lib;
        EditorGUIUtility.PingObject(lib);
        Debug.Log($"Poison Prison: FX library ready at {LIBRARY_PATH} ({converted} pack materials converted to URP). Edit prefabs in {FX_DIR} and {PICKUP_DIR}.");
    }

    private static void Assign(ref GameObject field, GameObject value) {
        if (value != null && (field == null || _overwrite)) {
            field = value;
        }
    }

    private static GameObject MakeVariant(string name, string packPrefab, float scale, Color? tint, bool oneShot) {
        string path = $"{FX_DIR}/{name}.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null && !_overwrite) return existing;

        GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(PACK_PREFABS + packPrefab + ".prefab");
        if (src == null) {
            Debug.LogWarning($"FXPrefabBuilder: missing pack prefab {packPrefab}");
            return existing;
        }
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
        inst.name = name;
        inst.transform.position = Vector3.zero;
        inst.transform.localScale = src.transform.localScale * scale;
        foreach (ParticleSystem ps in inst.GetComponentsInChildren<ParticleSystem>(true)) {
            ParticleSystem.MainModule main = ps.main;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.playOnAwake = true;
            if (oneShot) {
                main.loop = false;
                main.stopAction = ParticleSystemStopAction.None;
                if (main.duration > 2f) main.duration = 1.5f;
            }
            if (tint.HasValue) {
                main.startColor = Tint(main.startColor, tint.Value);
            }
        }
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(inst, path);
        Object.DestroyImmediate(inst);
        return saved;
    }

    private static ParticleSystem.MinMaxGradient Tint(ParticleSystem.MinMaxGradient g, Color tint) {
        switch (g.mode) {
            case ParticleSystemGradientMode.Color:
                return new ParticleSystem.MinMaxGradient(TintColor(g.color, tint));
            case ParticleSystemGradientMode.TwoColors:
                return new ParticleSystem.MinMaxGradient(TintColor(g.colorMin, tint), TintColor(g.colorMax, tint));
            case ParticleSystemGradientMode.Gradient:
                return new ParticleSystem.MinMaxGradient(TintGradient(g.gradient, tint));
            case ParticleSystemGradientMode.TwoGradients:
                return new ParticleSystem.MinMaxGradient(TintGradient(g.gradientMin, tint), TintGradient(g.gradientMax, tint));
            default:
                return new ParticleSystem.MinMaxGradient(tint);
        }
    }

    private static Color TintColor(Color c, Color tint) {
        float luma = Mathf.Max(0.35f, c.r * 0.3f + c.g * 0.59f + c.b * 0.11f);
        Color t = new Color(tint.r * luma * 1.6f, tint.g * luma * 1.6f, tint.b * luma * 1.6f, c.a);
        return Color.Lerp(c, t, 0.8f);
    }

    private static Gradient TintGradient(Gradient g, Color tint) {
        if (g == null) return null;
        GradientColorKey[] keys = g.colorKeys;
        for (int i = 0; i < keys.Length; i++) {
            keys[i].color = TintColor(keys[i].color, tint);
        }
        var result = new Gradient { mode = g.mode };
        result.SetKeys(keys, g.alphaKeys);
        return result;
    }

    private static GameObject MakePickup(string name, string modelPath, float size, Material mat, string glowFx, float glowScale, bool standUp) {
        string path = $"{PICKUP_DIR}/{name}.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null && !_overwrite) return existing;

        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (modelAsset == null) {
            Debug.LogWarning($"FXPrefabBuilder: missing model {modelPath}");
            return existing;
        }
        GameObject root = new GameObject(name);
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
        model.name = "Model";
        model.transform.SetParent(root.transform, false);
        foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        if (mat != null) {
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true)) {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
            }
        }
        Bounds b = Bounds(model);
        if (standUp && b.size.y < b.size.x * 0.5f && b.size.y < b.size.z * 0.5f) {
            model.transform.localRotation = Quaternion.Euler(90f, 0f, 0f) * model.transform.localRotation;
            b = Bounds(model);
        }
        float largest = Mathf.Max(b.size.x, b.size.y, b.size.z);
        if (largest > 0.0001f) {
            model.transform.localScale *= size / largest;
        }
        b = Bounds(model);
        model.transform.localPosition -= b.center - root.transform.position;

        if (!string.IsNullOrEmpty(glowFx)) {
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(PACK_PREFABS + glowFx + ".prefab");
            if (src != null) {
                GameObject glow = (GameObject)PrefabUtility.InstantiatePrefab(src);
                glow.name = "Glow";
                glow.transform.SetParent(root.transform, false);
                glow.transform.localPosition = Vector3.zero;
                glow.transform.localScale = src.transform.localScale * glowScale;
                foreach (ParticleSystem ps in glow.GetComponentsInChildren<ParticleSystem>(true)) {
                    ParticleSystem.MainModule main = ps.main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                }
            }
        }

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return saved;
    }

    private static GameObject MakeProjectile(Material potion) {
        string path = $"{FX_DIR}/Potion_Projectile.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null && !_overwrite) return existing;

        GameObject root = new GameObject("Potion_Projectile");
        GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = "Bottle";
        Object.DestroyImmediate(ball.GetComponent<Collider>());
        ball.transform.SetParent(root.transform, false);
        ball.transform.localScale = Vector3.one * 0.35f;
        ball.GetComponent<Renderer>().sharedMaterial = potion;

        GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(PACK_PREFABS + "FX_Sparkles_Trail_01.prefab");
        if (src != null) {
            GameObject trail = (GameObject)PrefabUtility.InstantiatePrefab(src);
            trail.name = "Trail";
            trail.transform.SetParent(root.transform, false);
            trail.transform.localPosition = Vector3.zero;
            foreach (ParticleSystem ps in trail.GetComponentsInChildren<ParticleSystem>(true)) {
                ParticleSystem.MainModule main = ps.main;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startColor = Tint(main.startColor, Green);
            }
        }
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return saved;
    }

    private static Bounds Bounds(GameObject go) {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.5f);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    private static Material GetMaterial(string name, Color color, float emission) {
        string path = $"{MATERIAL_DIR}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null && !_overwrite) return mat;
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (mat == null) {
            mat = new Material(lit) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = lit;
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", 0.6f);
        if (emission > 0f) {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * emission);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    public static int ConvertPackMaterials() {
        Shader particleUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (particleUnlit == null || lit == null) {
            Debug.LogError("FXPrefabBuilder: URP shaders not found.");
            return 0;
        }
        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { PACK.TrimEnd('/') })) {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null || m.shader == null) continue;
            string shaderName = m.shader.name;
            if (shaderName.StartsWith("Universal Render Pipeline") || shaderName.StartsWith("Shader Graphs")) continue;

            Texture tex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
            Vector2 tiling = m.HasProperty("_MainTex") ? m.GetTextureScale("_MainTex") : Vector2.one;
            Vector2 offset = m.HasProperty("_MainTex") ? m.GetTextureOffset("_MainTex") : Vector2.zero;
            bool legacyParticle = shaderName.Contains("Particles/") && !shaderName.Contains("Standard");
            bool standardParticle = shaderName.Contains("Particles/Standard");
            Color color = Color.white;
            if (m.HasProperty("_TintColor")) color = m.GetColor("_TintColor") * 2f;
            else if (m.HasProperty("_Color")) color = m.GetColor("_Color");
            float mode = m.HasProperty("_Mode") ? m.GetFloat("_Mode") : 0f;
            Color emission = m.HasProperty("_EmissionColor") && m.IsKeywordEnabled("_EMISSION") ? m.GetColor("_EmissionColor") : Color.black;
            Texture emissionMap = m.HasProperty("_EmissionMap") ? m.GetTexture("_EmissionMap") : null;
            float cutoff = m.HasProperty("_Cutoff") ? m.GetFloat("_Cutoff") : 0.5f;

            if (legacyParticle || standardParticle) {
                m.shader = particleUnlit;
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", tiling);
                m.SetTextureOffset("_BaseMap", offset);
                color.a = Mathf.Clamp01(color.a);
                m.SetColor("_BaseColor", color);
                int blend;
                if (legacyParticle) {
                    blend = shaderName.Contains("Additive") ? 2 : shaderName.Contains("Multiply") ? 3 : 0;
                }
                else {
                    blend = mode >= 4f ? (mode >= 6f ? 3 : 2) : 0;
                }
                if (standardParticle && mode < 2f) {
                    SetOpaque(m, mode >= 1f, cutoff);
                }
                else {
                    SetTransparent(m, blend);
                }
                if (emission.maxColorComponent > 0.01f) {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", emission);
                }
            }
            else {
                m.shader = lit;
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", tiling);
                m.SetTextureOffset("_BaseMap", offset);
                m.SetColor("_BaseColor", color);
                if (mode >= 2f) SetTransparent(m, 0);
                else SetOpaque(m, mode >= 1f, cutoff);
                if (emission.maxColorComponent > 0.01f || emissionMap != null) {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", emission);
                    if (emissionMap != null) m.SetTexture("_EmissionMap", emissionMap);
                }
            }
            EditorUtility.SetDirty(m);
            count++;
        }
        AssetDatabase.SaveAssets();
        return count;
    }

    private static void SetOpaque(Material m, bool cutout, float cutoff) {
        m.SetFloat("_Surface", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
        m.SetFloat("_ZWrite", 1f);
        m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", cutout ? "TransparentCutout" : "Opaque");
        if (cutout) {
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", cutoff);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }
        else {
            m.SetFloat("_AlphaClip", 0f);
            m.DisableKeyword("_ALPHATEST_ON");
            m.renderQueue = -1;
        }
    }

    private static void SetTransparent(Material m, int blend) {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", blend);
        m.SetFloat("_AlphaClip", 0f);
        m.DisableKeyword("_ALPHATEST_ON");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.DisableKeyword("_ALPHAMODULATE_ON");
        UnityEngine.Rendering.BlendMode src, dst, srcA, dstA;
        switch (blend) {
            case 2:
                src = UnityEngine.Rendering.BlendMode.SrcAlpha; dst = UnityEngine.Rendering.BlendMode.One;
                srcA = UnityEngine.Rendering.BlendMode.One; dstA = UnityEngine.Rendering.BlendMode.One;
                break;
            case 3:
                src = UnityEngine.Rendering.BlendMode.DstColor; dst = UnityEngine.Rendering.BlendMode.Zero;
                srcA = UnityEngine.Rendering.BlendMode.Zero; dstA = UnityEngine.Rendering.BlendMode.One;
                m.EnableKeyword("_ALPHAMODULATE_ON");
                break;
            default:
                src = UnityEngine.Rendering.BlendMode.SrcAlpha; dst = UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha;
                srcA = UnityEngine.Rendering.BlendMode.One; dstA = UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha;
                break;
        }
        m.SetFloat("_SrcBlend", (float)src);
        m.SetFloat("_DstBlend", (float)dst);
        m.SetFloat("_SrcBlendAlpha", (float)srcA);
        m.SetFloat("_DstBlendAlpha", (float)dstA);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
    }

    private static void EnsureFolder(string path) {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
