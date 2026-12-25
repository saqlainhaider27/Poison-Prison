using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class GameSettings {
    public enum Preset { Low, Medium, High, Ultra, Custom }

    [Serializable]
    public class Data {
        public int Preset = 2;
        public int RenderScale = 3;
        public int Shadows = 2;
        public int AntiAliasing = 2;
        public bool AmbientOcclusion = true;
        public bool Bloom = true;
        public bool DepthOfField = true;
        public bool MotionBlur = true;
        public bool FilmGrain = true;
        public bool OutbreakEffects = true;
        public int Brightness = 2;
        public bool VSync = true;
        public int FrameCap = 1;
        public bool Fullscreen = true;
        public int Master = 10;
        public int Music = 8;
        public int Sfx = 10;
        public int Ambience = 7;
    }

    public static readonly string[] PresetNames = { "Low", "Medium", "High", "Ultra", "Custom" };
    public static readonly string[] RenderScaleNames = { "60%", "75%", "85%", "100%" };
    public static readonly float[] RenderScaleValues = { 0.6f, 0.75f, 0.85f, 1f };
    public static readonly string[] ShadowNames = { "Off", "Low", "Medium", "High" };
    public static readonly string[] AntiAliasingNames = { "Off", "FXAA", "SMAA", "MSAA 4x" };
    public static readonly string[] FrameCapNames = { "30", "60", "120", "144", "Unlimited" };
    public static readonly int[] FrameCapValues = { 30, 60, 120, 144, -1 };
    public static readonly string[] BrightnessNames = { "Darkest", "Darker", "Normal", "Brighter", "Brightest" };

    private const string KEY = "PoisonPrison.Settings";

    public static Data S { get; private set; }
    public static event Action Changed;

    public static float MasterVolume => S.Master / 10f;
    public static float MusicVolume => S.Music / 10f;
    public static float SfxVolume => S.Sfx / 10f;
    public static float AmbienceVolume => S.Ambience / 10f;
    public static float Exposure => (S.Brightness - 2) * 0.2f;

    private static bool _snapshotTaken;
    private static float _origScale, _origShadowDistance;
    private static int _origMsaa, _origCascades, _origShadowRes;
    private static readonly Dictionary<ScriptableRendererFeature, bool> _origFeatures = new Dictionary<ScriptableRendererFeature, bool>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot() {
        Load();
        Application.quitting -= RestoreProjectAssets;
        Application.quitting += RestoreProjectAssets;
        Apply();
    }

    public static void Load() {
        string json = SaveSystem.SettingsJson;
        if (string.IsNullOrEmpty(json) && PlayerPrefs.HasKey(KEY)) {
            json = PlayerPrefs.GetString(KEY, "");
            PlayerPrefs.DeleteKey(KEY);
            if (!string.IsNullOrEmpty(json)) SaveSystem.SettingsJson = json;
        }
        Data d = null;
        if (!string.IsNullOrEmpty(json)) {
            try { d = JsonUtility.FromJson<Data>(json); } catch { d = null; }
        }
        if (d == null) {
            d = new Data();
            ApplyPresetTo(d, Application.isMobilePlatform ? Preset.Medium : Preset.High);
        }
        S = d;
    }

    public static void Save() {
        SaveSystem.SettingsJson = JsonUtility.ToJson(S);
    }

    public static void SetPreset(Preset p) {
        if (p == Preset.Custom) {
            S.Preset = (int)Preset.Custom;
        } else {
            ApplyPresetTo(S, p);
        }
        Commit();
    }

    public static void MarkCustom() {
        S.Preset = (int)Preset.Custom;
    }

    public static void Commit() {
        Save();
        Apply();
        Changed?.Invoke();
    }

    public static void ResetAll() {
        S = new Data();
        ApplyPresetTo(S, Application.isMobilePlatform ? Preset.Medium : Preset.High);
        Commit();
    }

    private static void ApplyPresetTo(Data d, Preset p) {
        d.Preset = (int)p;
        switch (p) {
            case Preset.Low:
                d.RenderScale = 1; d.Shadows = 1; d.AntiAliasing = 1; d.AmbientOcclusion = false;
                d.Bloom = false; d.DepthOfField = false; d.MotionBlur = false; d.FilmGrain = false;
                break;
            case Preset.Medium:
                d.RenderScale = 2; d.Shadows = 2; d.AntiAliasing = 1; d.AmbientOcclusion = false;
                d.Bloom = true; d.DepthOfField = false; d.MotionBlur = false; d.FilmGrain = false;
                break;
            case Preset.High:
                d.RenderScale = 3; d.Shadows = 2; d.AntiAliasing = 2; d.AmbientOcclusion = true;
                d.Bloom = true; d.DepthOfField = true; d.MotionBlur = true; d.FilmGrain = true;
                break;
            case Preset.Ultra:
                d.RenderScale = 3; d.Shadows = 3; d.AntiAliasing = 3; d.AmbientOcclusion = true;
                d.Bloom = true; d.DepthOfField = true; d.MotionBlur = true; d.FilmGrain = true;
                break;
        }
    }

    public static void Apply() {
        if (S == null) Load();

        QualitySettings.vSyncCount = S.VSync ? 1 : 0;
        Application.targetFrameRate = FrameCapValues[Mathf.Clamp(S.FrameCap, 0, FrameCapValues.Length - 1)];
        if (!Application.isMobilePlatform && !Application.isEditor) {
            FullScreenMode mode = S.Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (Screen.fullScreenMode != mode) Screen.fullScreenMode = mode;
        }

        AudioListener.volume = MasterVolume;
        SFX.Volume = SfxVolume;

        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp != null) {
            Snapshot(urp);
            urp.renderScale = RenderScaleValues[Mathf.Clamp(S.RenderScale, 0, RenderScaleValues.Length - 1)];
            urp.msaaSampleCount = S.AntiAliasing == 3 ? 4 : 1;
            switch (S.Shadows) {
                case 0: urp.shadowDistance = 0f; break;
                case 1: urp.shadowDistance = 30f; urp.shadowCascadeCount = 1; urp.mainLightShadowmapResolution = 1024; break;
                case 2: urp.shadowDistance = 45f; urp.shadowCascadeCount = 2; urp.mainLightShadowmapResolution = 2048; break;
                default: urp.shadowDistance = 60f; urp.shadowCascadeCount = 4; urp.mainLightShadowmapResolution = 4096; break;
            }
            foreach (ScriptableRendererData data in urp.rendererDataList) {
                if (data == null) continue;
                foreach (ScriptableRendererFeature f in data.rendererFeatures) {
                    if (f != null && f.GetType().Name == "ScreenSpaceAmbientOcclusion") f.SetActive(S.AmbientOcclusion);
                }
            }
        }

        foreach (Light l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) {
            if (l.type != LightType.Directional) continue;
            l.shadows = S.Shadows == 0 ? LightShadows.None : S.Shadows == 1 ? LightShadows.Hard : LightShadows.Soft;
        }
    }

    public static void ApplyToCamera(Camera cam) {
        if (cam == null) return;
        UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
        if (data == null) return;
        data.renderPostProcessing = true;
        data.antialiasing = S.AntiAliasing == 1 ? AntialiasingMode.FastApproximateAntialiasing
            : S.AntiAliasing == 2 ? AntialiasingMode.SubpixelMorphologicalAntiAliasing
            : AntialiasingMode.None;
        data.antialiasingQuality = AntialiasingQuality.High;
        data.stopNaN = false;
        cam.allowMSAA = S.AntiAliasing == 3;
        cam.allowHDR = true;
    }

    private static void Snapshot(UniversalRenderPipelineAsset urp) {
        if (_snapshotTaken) return;
        _snapshotTaken = true;
        _origScale = urp.renderScale;
        _origMsaa = urp.msaaSampleCount;
        _origShadowDistance = urp.shadowDistance;
        _origCascades = urp.shadowCascadeCount;
        _origShadowRes = urp.mainLightShadowmapResolution;
        _origFeatures.Clear();
        foreach (ScriptableRendererData data in urp.rendererDataList) {
            if (data == null) continue;
            foreach (ScriptableRendererFeature f in data.rendererFeatures) {
                if (f != null && !_origFeatures.ContainsKey(f)) _origFeatures[f] = f.isActive;
            }
        }
    }

    private static void RestoreProjectAssets() {
        if (!Application.isEditor || !_snapshotTaken) return;
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp != null) {
            urp.renderScale = _origScale;
            urp.msaaSampleCount = _origMsaa;
            urp.shadowDistance = _origShadowDistance;
            urp.shadowCascadeCount = _origCascades;
            urp.mainLightShadowmapResolution = _origShadowRes;
        }
        foreach (var kv in _origFeatures) {
            if (kv.Key != null) kv.Key.SetActive(kv.Value);
        }
        _snapshotTaken = false;
    }
}
