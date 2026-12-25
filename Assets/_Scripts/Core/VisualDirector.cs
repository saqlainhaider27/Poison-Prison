using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class VisualDirector : MonoBehaviour {
    private static readonly Color OutbreakTint = new Color(0.84f, 1f, 0.72f);
    private static readonly Color OutbreakVignette = new Color(0.08f, 0.2f, 0.02f);
    private static readonly Color InfectedVignette = new Color(0.35f, 0.05f, 0.1f);

    private Volume _volume;
    private VolumeProfile _profile;
    private Tonemapping _tonemap;
    private ColorAdjustments _color;
    private WhiteBalance _white;
    private ShadowsMidtonesHighlights _smh;
    private Bloom _bloom;
    private Vignette _vignette;
    private ChromaticAberration _chroma;
    private FilmGrain _grain;
    private DepthOfField _dof;
    private MotionBlur _motion;

    private float _outbreak;
    private float _hurtPulse;
    private Camera _cam;

    private void Awake() {
        _profile = ScriptableObject.CreateInstance<VolumeProfile>();
        _profile.name = "Runtime Look";
        _tonemap = _profile.Add<Tonemapping>(true);
        _color = _profile.Add<ColorAdjustments>(true);
        _white = _profile.Add<WhiteBalance>(true);
        _smh = _profile.Add<ShadowsMidtonesHighlights>(true);
        _bloom = _profile.Add<Bloom>(true);
        _vignette = _profile.Add<Vignette>(true);
        _chroma = _profile.Add<ChromaticAberration>(true);
        _grain = _profile.Add<FilmGrain>(true);
        _dof = _profile.Add<DepthOfField>(true);
        _motion = _profile.Add<MotionBlur>(true);

        _tonemap.mode.value = TonemappingMode.ACES;

        _color.contrast.value = 8f;
        _color.saturation.value = 0f;
        _color.hueShift.value = 0f;

        _white.temperature.value = -9f;
        _white.tint.value = 0f;

        _smh.shadows.value = new Vector4(0.96f, 0.99f, 1.05f, 0f);
        _smh.midtones.value = new Vector4(1f, 1f, 1f, 0f);
        _smh.highlights.value = new Vector4(1f, 1f, 1.01f, 0f);

        _bloom.threshold.value = 1.25f;
        _bloom.intensity.value = 0.2f;
        _bloom.scatter.value = 0.5f;
        _bloom.tint.value = Color.white;

        _vignette.smoothness.value = 0.45f;
        _vignette.rounded.value = false;
        _vignette.center.value = new Vector2(0.5f, 0.5f);

        _grain.type.value = FilmGrainLookup.Thin1;
        _grain.response.value = 0.85f;

        _dof.mode.value = DepthOfFieldMode.Gaussian;
        _dof.gaussianMaxRadius.value = 1.1f;

        _motion.quality.value = MotionBlurQuality.Medium;
        _motion.clamp.value = 0.03f;

        var go = new GameObject("Runtime Look Volume");
        go.transform.SetParent(transform, false);
        _volume = go.AddComponent<Volume>();
        _volume.isGlobal = true;
        _volume.priority = 50f;
        _volume.weight = 1f;
        _volume.sharedProfile = _profile;
    }

    private void Start() {
        Color fog = RenderSettings.fogColor;
        float lum = fog.r * 0.3f + fog.g * 0.59f + fog.b * 0.11f;
        RenderSettings.fogColor = Color.Lerp(fog, new Color(lum * 0.97f, lum * 0.99f, lum * 1.03f), 0.6f);
        GameSettings.Changed += OnSettingsChanged;
        GameSettings.Apply();
        if (Player.Exists) Player.Instance.OnInfectedHit += OnHeartLost;
    }

    private void OnDestroy() {
        GameSettings.Changed -= OnSettingsChanged;
        if (Player.Exists) Player.Instance.OnInfectedHit -= OnHeartLost;
        if (_profile != null) Destroy(_profile);
    }

    private void OnSettingsChanged() {
        if (_cam != null) GameSettings.ApplyToCamera(_cam);
    }

    private void OnHeartLost() {
        _hurtPulse = 1f;
    }

    private void LateUpdate() {
        Camera cam = Camera.main;
        if (cam != _cam) {
            _cam = cam;
            GameSettings.ApplyToCamera(_cam);
        }

        GameSettings.Data s = GameSettings.S;
        bool ultra = s.Preset == (int)GameSettings.Preset.Ultra;
        float dt = Time.unscaledDeltaTime;

        float target = 0f;
        GameManager gm = GameManager.Instance;
        if (s.OutbreakEffects && gm != null && gm.State == GameState.Playing && gm.Waves != null) {
            target = gm.Waves.OutbreakLevel;
        }
        _outbreak = Mathf.MoveTowards(_outbreak, target, dt * 0.35f);
        float sick = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, _outbreak));
        float danger = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 1f, _outbreak));

        float infection = 0f;
        if (Player.Exists && s.OutbreakEffects) infection = Mathf.Clamp01(Player.Instance.InfectionProgress);
        _hurtPulse = Mathf.MoveTowards(_hurtPulse, 0f, dt * 1.6f);

        _color.postExposure.value = GameSettings.Exposure;
        _color.colorFilter.value = Color.Lerp(Color.white, OutbreakTint, sick * 0.55f);
        _color.saturation.value = Mathf.Lerp(0f, -12f, sick);

        float beat = danger > 0f ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.2f) : 0f;
        Color vColor = Color.Lerp(Color.black, OutbreakVignette, sick);
        vColor = Color.Lerp(vColor, InfectedVignette, Mathf.Max(infection, _hurtPulse));
        _vignette.color.value = vColor;
        _vignette.intensity.value = 0.2f + sick * 0.12f + danger * beat * 0.06f + Mathf.Max(infection * 0.14f, _hurtPulse * 0.2f);

        _chroma.intensity.value = Mathf.Max(danger * 0.28f, _hurtPulse * 0.4f);

        _bloom.intensity.value = s.Bloom ? 0.2f + danger * 0.08f : 0f;
        _bloom.highQualityFiltering.value = ultra;

        _grain.intensity.value = s.FilmGrain ? 0.1f + danger * 0.08f : 0f;

        _motion.active = true;
        _motion.intensity.value = s.MotionBlur ? 0.14f : 0f;

        _dof.mode.value = s.DepthOfField ? DepthOfFieldMode.Gaussian : DepthOfFieldMode.Off;
        if (s.DepthOfField && _cam != null) {
            float focus = 15f;
            if (Player.Exists) focus = Vector3.Distance(_cam.transform.position, Player.Instance.transform.position);
            _dof.gaussianStart.value = focus + 5f;
            _dof.gaussianEnd.value = focus + 30f;
            _dof.highQualitySampling.value = ultra;
        }
    }
}
