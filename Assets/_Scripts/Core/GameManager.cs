using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState {
    Countdown,
    Playing,
    Draft,
    Shop,
    GameOver,
}

public class GameManager : MonoBehaviour {
    public static GameManager Instance { get; private set; }
    public static bool IsPlaying => Instance != null && Instance.State == GameState.Playing;

    [SerializeField] private float _countdownDuration = 3f;
    [SerializeField] private int _draftChoices = 3;

    public event Action<GameState> OnStateChanged;

    public GameState State { get; private set; }
    public WaveManager Waves { get; private set; }
    public LootDirector Loot { get; private set; }
    public float CountdownRemaining { get; private set; }
    public int NextWave { get; private set; } = 1;
    public WaveManager.WaveResult LastWaveResult { get; private set; }
    public List<BuffDef> DraftChoices { get; private set; } = new List<BuffDef>();
    public string GameOverReason { get; private set; } = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void RegisterSceneHook() {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
        if (FindAnyObjectByType<GameManager>() != null) {
            return;
        }
        if (FindAnyObjectByType<Player>() == null) {
            return;
        }
        new GameObject("GameSystems").AddComponent<GameManager>();
    }

    private void Awake() {
        if (Instance != null && Instance != this) {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Time.timeScale = 1f;

        GameEvents.Reset();
        PlayerStats.ResetRun();
        Wallet.ResetRun();
        Inventory.ResetRun();
        RunProgress.ResetRun();

        Waves = GetOrAdd<WaveManager>();
        Loot = GetOrAdd<LootDirector>();
        GetOrAdd<GameHUD>();
        GetOrAdd<InfectionBarsGUI>();
        GetOrAdd<Minimap>();
        GetOrAdd<CoinCombo>();
        SFX.Init(gameObject);

        Player player = FindAnyObjectByType<Player>();
        if (player != null && player.GetComponent<PlayerAbilities>() == null) {
            player.gameObject.AddComponent<PlayerAbilities>();
        }
    }

    private T GetOrAdd<T>() where T : Component {
        T c = GetComponent<T>();
        return c != null ? c : gameObject.AddComponent<T>();
    }

    private void Start() {
        Waves.OnWaveCompleted += HandleWaveCompleted;
        if (Player.Exists) {
            Player.Instance.OnDied += HandlePlayerDied;
        }
        BeginCountdown();
    }

    private void OnDestroy() {
        if (Instance == this) {
            Instance = null;
            Time.timeScale = 1f;
        }
    }

    private void Update() {
#if UNITY_EDITOR
        if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.f9Key.wasPressedThisFrame && IsPlaying) {
            Waves.DebugEndWave();
        }
#endif
        if (State == GameState.Countdown) {
            CountdownRemaining -= Time.unscaledDeltaTime;
            if (CountdownRemaining <= 0f) {
                StartWave();
            }
        }
    }

    private void SetState(GameState state) {
        State = state;
        Time.timeScale = state == GameState.Draft || state == GameState.Shop ? 0f : 1f;
        OnStateChanged?.Invoke(state);
    }

    private void BeginCountdown() {
        CountdownRemaining = _countdownDuration;
        Waves.ClearVillage();
        Waves.PrepareMap(NextWave);
        SetState(GameState.Countdown);
    }

    private void StartWave() {
        SetState(GameState.Playing);
        Waves.StartWave(NextWave);
        Loot.OnWaveStarted();
        GameEvents.Toast($"Wave {NextWave}: keep the village alive until time runs out!", new Color(0.7f, 1f, 0.5f));
        SFX.Play(SFX.WaveStart);
    }

    private void HandleWaveCompleted(WaveManager.WaveResult result) {
        LastWaveResult = result;
        PlayerStats.Instance.ClearEffects();

        if (result.Overrun) {
            SFX.Play(SFX.Hurt);
            EndRun("MORE THAN HALF THE VILLAGE IS INFECTED");
            return;
        }

        NextWave = result.Wave + 1;
        SFX.Play(SFX.WaveClear);
        Waves.ClearVillage();
        DraftChoices = RunProgress.Instance.RollBuffChoices(_draftChoices, result.Wave);
        SetState(DraftChoices.Count > 0 ? GameState.Draft : GameState.Shop);
    }

    private void HandlePlayerDied() {
        EndRun("YOU HAVE BEEN INFECTED");
    }

    private void EndRun(string reason) {
        if (State == GameState.GameOver) return;
        GameOverReason = reason;
        Waves.StopWave();
        SetState(GameState.GameOver);
    }

    public void PickBuff(BuffDef buff) {
        if (State != GameState.Draft) return;
        if (buff != null) {
            RunProgress.Instance.TakeBuff(buff);
        }
        SetState(GameState.Shop);
    }

    public void LeaveShop() {
        if (State != GameState.Shop) return;
        BeginCountdown();
    }

    public void Restart() {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
