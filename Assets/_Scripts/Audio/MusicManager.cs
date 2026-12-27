using UnityEngine;

public class MusicManager : MonoBehaviour {
    public static MusicManager Instance { get; private set; }

    [SerializeField, Range(0f, 1f)] private float _musicVolume = 0.55f;
    [SerializeField, Range(0f, 1f)] private float _ambienceVolume = 0.35f;
    [SerializeField] private float _fadeSpeed = 0.4f;

    private const float TENSE_START = 0.3f;
    private const float TENSE_FULL = 0.55f;
    private const float INTENSE_START = 0.68f;
    private const float INTENSE_FULL = 0.8f;

    private AudioSource _calm, _tense, _intense, _shop, _ambience, _sting;
    private float _calmW, _tenseW, _intenseW, _shopW, _ambW, _duck = 1f;
    private float _stingDuckUntil;
    private int _lastTick = -1;
    private float _lastInfectSound;
    private bool _layersStarted;
    private GameManager _game;

    public float Intensity { get; private set; }

    private void Awake() {
        Instance = this;
        _calm = MakeSource("Music Calm", "music_calm", true);
        _tense = MakeSource("Music Tense", "music_tense", true);
        _intense = MakeSource("Music Intense", "music_intense", true);
        _shop = MakeSource("Music Shop", "music_shop", true);
        _ambience = MakeSource("Ambience", "amb_village", true);
        _sting = MakeSource("Sting", null, false);
    }

    private AudioSource MakeSource(string name, string clip, bool loop) {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        AudioSource s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = 0f;
        s.ignoreListenerPause = true;
        s.volume = 0f;
        s.priority = 0;
        if (clip != null) s.clip = Resources.Load<AudioClip>("Audio/" + clip);
        return s;
    }

    private void Start() {
        _game = GameManager.Instance;
        if (_game != null) _game.OnStateChanged += HandleState;
        GameEvents.OnVillagerInfected += HandleInfected;
    }

    public bool ClipsLoaded => IsLoaded(_calm) && IsLoaded(_tense) && IsLoaded(_intense) && IsLoaded(_shop) && IsLoaded(_ambience);

    private static bool IsLoaded(AudioSource s) => s.clip == null || s.clip.loadState != AudioDataLoadState.Loading;

    public void Begin() {
        if (_layersStarted) return;
        StartLayers();
        if (_shop.clip != null) _shop.Play();
        if (_ambience.clip != null) _ambience.Play();
    }

    private void OnDestroy() {
        if (_game != null) _game.OnStateChanged -= HandleState;
        GameEvents.OnVillagerInfected -= HandleInfected;
        if (Instance == this) Instance = null;
    }

    private void StartLayers() {
        double at = AudioSettings.dspTime + 0.2;
        foreach (AudioSource s in new[] { _calm, _tense, _intense }) {
            if (s.clip != null) s.PlayScheduled(at);
        }
        _layersStarted = true;
    }

    private void HandleState(GameState state) {
        switch (state) {
            case GameState.Draft:
            case GameState.Victory:
                PlaySting("sting_win");
                break;
            case GameState.GameOver:
                PlaySting("sting_lose");
                break;
        }
    }

    private void PlaySting(string clip) {
        AudioClip c = Resources.Load<AudioClip>("Audio/" + clip);
        if (c == null) return;
        _sting.Stop();
        _sting.clip = c;
        _sting.volume = _musicVolume * GameSettings.MusicVolume * 1.15f;
        _sting.Play();
        _stingDuckUntil = Time.unscaledTime + c.length * 0.8f;
    }

    private void HandleInfected(Villager v) {
        if (Time.unscaledTime - _lastInfectSound < 0.3f) return;
        _lastInfectSound = Time.unscaledTime;
        SFX.Play(SFX.Infect, 0.5f, Random.Range(0.9f, 1.1f));
    }

    private void Update() {
        if (!_layersStarted) return;
        if (_game == null) _game = GameManager.Instance;
        float dt = Time.unscaledDeltaTime;
        GameState state = _game != null ? _game.State : GameState.Countdown;

        float calm = 0f, tense = 0f, intense = 0f, shop = 0f, amb = 0f;
        switch (state) {
            case GameState.Menu:
                calm = 0.85f;
                amb = 0.8f;
                Intensity = 0f;
                break;
            case GameState.Countdown:
                calm = 0.75f;
                amb = 1f;
                Intensity = 0f;
                CountdownTicks(_game != null ? _game.CountdownRemaining : 0f, 3, 1f);
                break;
            case GameState.Playing:
                WaveManager waves = _game.Waves;
                float o = waves != null ? waves.OutbreakLevel : 0f;
                float timeLeft = waves != null && waves.WaveActive ? waves.TimeRemaining : 999f;
                if (timeLeft <= 15f) o = Mathf.Max(o, TENSE_FULL);
                Intensity = Mathf.MoveTowards(Intensity, o, dt * 0.5f);
                float toTense = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(TENSE_START, TENSE_FULL, Intensity));
                float toIntense = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(INTENSE_START, INTENSE_FULL, Intensity));
                calm = 1f - toTense;
                tense = toTense * (1f - toIntense);
                intense = toIntense;
                amb = 1f - toIntense * 0.6f;
                CountdownTicks(timeLeft, 5, 1.15f);
                break;
            case GameState.Draft:
            case GameState.Shop:
            case GameState.Victory:
                shop = Time.unscaledTime >= _stingDuckUntil ? 1f : 0f;
                Intensity = 0f;
                break;
            case GameState.GameOver:
                Intensity = 0f;
                break;
        }

        _duck = Mathf.MoveTowards(_duck, Time.unscaledTime < _stingDuckUntil ? 0.25f : 1f, dt * 1.5f);

        _calmW = Mathf.MoveTowards(_calmW, calm, dt * _fadeSpeed);
        _tenseW = Mathf.MoveTowards(_tenseW, tense, dt * _fadeSpeed);
        _intenseW = Mathf.MoveTowards(_intenseW, intense, dt * _fadeSpeed);
        _shopW = Mathf.MoveTowards(_shopW, shop, dt * _fadeSpeed * 1.5f);
        _ambW = Mathf.MoveTowards(_ambW, amb, dt * _fadeSpeed);

        float m = _musicVolume * GameSettings.MusicVolume * _duck;
        _calm.volume = Mathf.Sqrt(_calmW) * m;
        _tense.volume = Mathf.Sqrt(_tenseW) * m;
        _intense.volume = Mathf.Sqrt(_intenseW) * m;
        _shop.volume = Mathf.Sqrt(_shopW) * m;
        _ambience.volume = _ambW * _ambienceVolume * GameSettings.AmbienceVolume;

        KeepLayersInSync();
    }

    private void CountdownTicks(float remaining, int from, float pitch) {
        int sec = Mathf.CeilToInt(remaining);
        if (sec != _lastTick) {
            if (sec >= 1 && sec <= from && _lastTick > sec) SFX.Play(SFX.Tick, 0.8f, pitch);
            _lastTick = sec;
        }
    }

    private void KeepLayersInSync() {
        if (!_layersStarted || !_calm.isPlaying) return;
        int master = _calm.timeSamples;
        Resync(_tense, master);
        Resync(_intense, master);
    }

    private static void Resync(AudioSource s, int master) {
        if (!s.isPlaying || s.clip == null || master >= s.clip.samples) return;
        if (Mathf.Abs(s.timeSamples - master) > 2048) s.timeSamples = master;
    }
}
