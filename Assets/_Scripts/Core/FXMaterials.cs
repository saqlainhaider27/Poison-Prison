using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class FXMaterials {
    private static Shader _ring, _splash, _glow;
    private static bool _loaded;
    private static readonly Dictionary<int, Material> _glowCache = new Dictionary<int, Material>();

    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int RingWidthId = Shader.PropertyToID("_RingWidth");
    private static readonly int FillId = Shader.PropertyToID("_Fill");
    private static readonly int DashesId = Shader.PropertyToID("_Dashes");
    private static readonly int SpinId = Shader.PropertyToID("_Spin");
    private static readonly int PulseId = Shader.PropertyToID("_Pulse");
    private static readonly int SwirlId = Shader.PropertyToID("_Swirl");
    private static readonly int GlowId = Shader.PropertyToID("_Glow");
    private static readonly int GlowColorId = Shader.PropertyToID("_GlowColor");
    private static readonly int StrengthId = Shader.PropertyToID("_Strength");
    public static readonly int ProgressId = Shader.PropertyToID("_Progress");
    private static readonly int SeedId = Shader.PropertyToID("_Seed");

    private static void Load() {
        if (_loaded) return;
        _loaded = true;
        _ring = Shader.Find("PoisonPrison/GroundRing");
        _splash = Shader.Find("PoisonPrison/ToxicSplash");
        _glow = Shader.Find("PoisonPrison/InfectedGlow");
        if (_ring != null && !_ring.isSupported) _ring = null;
        if (_splash != null && !_splash.isSupported) _splash = null;
        if (_glow != null && !_glow.isSupported) _glow = null;
    }

    public static bool HasRing { get { Load(); return _ring != null; } }
    public static bool HasSplash { get { Load(); return _splash != null; } }

    public static bool Ring(Renderer r, Color color, float fill = 0.3f, float dashes = 0f, float swirl = 0.5f, float ringWidth = 0.08f, float spin = 0.3f, float glow = 1.5f) {
        Load();
        if (r == null || _ring == null) return false;
        var m = new Material(_ring);
        m.SetColor(ColorId, color);
        m.SetFloat(RingWidthId, ringWidth);
        m.SetFloat(FillId, fill);
        m.SetFloat(DashesId, dashes);
        m.SetFloat(SpinId, spin);
        m.SetFloat(PulseId, 2.2f);
        m.SetFloat(SwirlId, swirl);
        m.SetFloat(GlowId, glow);
        m.renderQueue = (int)RenderQueue.Transparent - 10;
        Material old = r.sharedMaterial;
        if (old != null && old.shader == _ring) Object.Destroy(old);
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return true;
    }

    public static bool Splash(Renderer r, Color color) {
        Load();
        if (r == null || _splash == null) return false;
        var m = new Material(_splash);
        m.SetColor(ColorId, color);
        m.SetFloat(ProgressId, 0f);
        m.SetFloat(SeedId, Random.Range(0f, 100f));
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return true;
    }

    public static Material Glow(Color color, float strength) {
        Load();
        if (_glow == null) return null;
        int key = ((Color32)color).GetHashCode() ^ Mathf.RoundToInt(strength * 100f) * 7919;
        if (_glowCache.TryGetValue(key, out Material m) && m != null) return m;
        m = new Material(_glow);
        m.SetColor(GlowColorId, color);
        m.SetFloat(StrengthId, strength);
        _glowCache[key] = m;
        return m;
    }

    public static void SetGlow(Renderer[] renderers, Material glow, Material previous) {
        if (renderers == null) return;
        foreach (Renderer r in renderers) {
            if (r == null) continue;
            Material[] mats = r.sharedMaterials;
            var list = new List<Material>(mats.Length + 1);
            foreach (Material m in mats) {
                if (m == null || m == previous || (m.shader != null && m.shader == _glow)) continue;
                list.Add(m);
            }
            if (glow != null) list.Add(glow);
            r.sharedMaterials = list.ToArray();
        }
    }
}
