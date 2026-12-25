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
    Menu,
}

public class GameManager : MonoBehaviour {
    public static GameManager Instance { get; private set; }
    public static bool IsPlaying => Instance != null && Instance.State == GameState.Playing && !PauseMenu.IsPaused;
    public static bool InWave => Instance != null && Instance.State == GameState.Playing;
    public static bool ShowMenuOnLoad = true;

    [SerializeField] private float _countdownDuration = 3f;
    [SerializeField] private int _draftChoices = 3;

    public event Action<GameState> OnStateChanged;

    public GameState State { get; private set; } = GameState.Menu;
    public WaveManager Waves { get; private set; }
    public LootDirector Loot { get; private set; }
    public float CountdownRemaining { get; private set; }
    public int NextWave { get; private set; } = 1;
    public int RunCured { get; private set; }
    public bool NewBestThisRun { get; private set; }
    public WaveManager.WaveResult LastWaveResult { get; private set; }
    public List<BuffDef> DraftChoices { get; private set; } = new List<BuffDef>();
    public string GameOverReason { get; private set; } = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void RegisterSceneHook() {
        ShowMenuOnLoad = true;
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
        Tweens.Init();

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
        GetOrAdd<MusicManager>();
        GetOrAdd<VisualDirector>();
        GetOrAdd<SettingsMenu>();
        GetOrAdd<PauseMenu>();
        GetOrAdd<MainMenu>();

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
        if (ShowMenuOnLoad) {
            EnterMenu();
        } else {
            StartNewRun();
        }
        ScreenFader.FadeIn(0.6f);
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
        if (State == GameState.Countdown && !PauseMenu.IsPaused) {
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

    private void EnterMenu() {
        Waves.ClearVillage();
        Waves.PrepareMap(1);
        SetState(GameState.Menu);
    }

    public void StartNewRun() {
        SaveSystem.ClearRun();
        NextWave = 1;
        RunCured = 0;
        BeginCountdown();
    }

    public bool ContinueRun() {
        SaveSystem.RunSnapshot run = SaveSystem.LoadRun();
        if (run == null) return false;
        RunProgress.Instance.Restore(SaveSystem.Zip(run.UpgradeIds, run.UpgradeLevels), SaveSystem.Zip(run.BuffIds, run.BuffStacks));
        Wallet.Instance.Restore(run.Coins, run.TotalEarned);
        Inventory.Instance.Restore(run.Inventory);
        if (Player.Exists) Player.Instance.RestoreHealth(run.Health);
        NextWave = run.Wave;
        RunCured = run.Cured;
        if (run.InShop && run.Result != null && run.Result.Length >= 7) {
            int[] r = run.Result;
            LastWaveResult = new WaveManager.WaveResult {
                Wave = r[0], Survivors = r[1], Cured = r[2], SurvivorCoins = r[3], HealthBonus = r[4], ClearBonus = r[5], TotalCoins = r[6],
            };
            Waves.ClearVillage();
            Waves.PrepareMap(NextWave);
            SetState(GameState.Shop);
        } else {
            BeginCountdown();
        }
        return true;
    }

    private void SaveCheckpoint(bool inShop) {
        WaveManager.WaveResult r = LastWaveResult;
        SaveSystem.SaveRun(new SaveSystem.RunSnapshot {
            InShop = inShop,
            Result = new[] { r.Wave, r.Survivors, r.Cured, r.SurvivorCoins, r.HealthBonus, r.ClearBonus, r.TotalCoins },
            Wave = NextWave,
            Coins = Wallet.Instance.Coins,
            TotalEarned = Wallet.Instance.TotalEarned,
            Health = Player.Exists ? Player.Instance.Health : 0,
            Cured = RunCured,
            BestCombo = CoinCombo.Instance != null ? CoinCombo.Instance.BestThisRun : 0,
            Inventory = Inventory.Instance.Snapshot(),
            UpgradeIds = Keys(RunProgress.Instance.AllUpgradeLevels, out int[] levels),
            UpgradeLevels = levels,
            BuffIds = Keys(RunProgress.Instance.AllBuffStacks, out int[] stacks),
            BuffStacks = stacks,
        });
    }

    private static string[] Keys(IReadOnlyDictionary<string, int> d, out int[] values) {
        var keys = new string[d.Count];
        values = new int[d.Count];
        int i = 0;
        foreach (var kv in d) {
            keys[i] = kv.Key;
            values[i] = kv.Value;
            i++;
        }
        return keys;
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
        RunCured += result.Cured;

        if (result.Overrun) {
            SFX.Play(SFX.Hurt);
            EndRun("MORE THAN HALF THE VILLAGE IS INFECTED");
            return;
        }

        NextWave = result.Wave + 1;
        Waves.ClearVillage();
        DraftChoices = RunProgress.Instance.RollBuffChoices(_draftChoices, result.Wave);
        if (DraftChoices.Count > 0) {
            SetState(GameState.Draft);
        } else {
            EnterShop();
        }
    }

    private void EnterShop() {
        SaveCheckpoint(true);
        SetState(GameState.Shop);
    }

    private void HandlePlayerDied() {
        EndRun("YOU HAVE BEEN INFECTED");
    }

    private void EndRun(string reason) {
        if (State == GameState.GameOver) return;
        GameOverReason = reason;
        Waves.StopWave();
        int best = CoinCombo.Instance != null ? CoinCombo.Instance.BestThisRun : 0;
        NewBestThisRun = SaveSystem.RecordRunEnd(Mathf.Max(0, NextWave - 1), RunCured, Wallet.Instance.TotalEarned, best);
        SetState(GameState.GameOver);
    }

    public void PickBuff(BuffDef buff) {
        if (State != GameState.Draft) return;
        if (buff != null) {
            RunProgress.Instance.TakeBuff(buff);
        }
        EnterShop();
    }

    public void LeaveShop() {
        if (State != GameState.Shop) return;
        SaveCheckpoint(false);
        BeginCountdown();
    }

    public void Restart() {
        ShowMenuOnLoad = false;
        ReloadScene();
    }

    public void QuitToMenu() {
        ShowMenuOnLoad = true;
        ReloadScene();
    }

    private static void ReloadScene() {
        int index = SceneManager.GetActiveScene().buildIndex;
        ScreenFader.FadeOut(0.45f, () => {
            Time.timeScale = 1f;
            SceneManager.LoadScene(index);
        });
    }

    public static void QuitGame() {
        ScreenFader.FadeOut(0.35f, () => {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        });
    }
}
