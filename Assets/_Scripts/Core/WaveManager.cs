using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class WaveManager : MonoBehaviour {
    [Header("Spawn area (used when the scene has no VillageArea)")]
    [SerializeField] private Vector3 _spawnBoundsMin = new Vector3(-20, 0, -20);
    [SerializeField] private Vector3 _spawnBoundsMax = new Vector3(20, 0, 20);

    // Surviving this wave wins the run.
    public static int LastWave => GameData.Waves.LastWave;

    public event Action<int> OnWaveStarted;
    public event Action<WaveResult> OnWaveCompleted;

    public int CurrentWave { get; private set; }
    public float WaveDuration { get; private set; }
    public float TimeRemaining { get; private set; }
    public bool WaveActive { get; private set; }
    public int CuredThisWave { get; private set; }
    public int InfectedThisWave { get; private set; }
    public float OutbreakThreshold => GameData.Waves.OutbreakPercent / 100f;

    private float _patientZeroTime;
    private bool _patientZeroReleased;
    private bool _warned;
    private bool _hourglassUsed;

    public int HealthyCount => Uninfected.AllHealthy.Count;
    public int InfectedCount => Infected.AllInfected.Count;

    public float InfectedShare {
        get {
            int total = HealthyCount + InfectedCount;
            return total == 0 ? 0f : (float)InfectedCount / total;
        }
    }

    public float OutbreakLevel => Mathf.Clamp01(InfectedShare / OutbreakThreshold);

    public struct WaveResult {
        public int Wave;
        public bool Overrun;
        public int Survivors;
        public int Cured;
        public int SurvivorCoins;
        public int HealthBonus;
        public int ClearBonus;
        public int TotalCoins;
    }

    private bool _debutShown;

    private static EnemyDef DebutOf(int wave) => GameData.Enemies.Find(e => e.Variant != InfectedVariant.Normal && e.FirstWave == wave);

    public static string DebutTip(int wave) {
        EnemyDef debut = DebutOf(wave);
        return debut != null ? debut.FirstWaveTip : null;
    }

    private void ApplyDifficulty(int wave) {
        WaveSettings w = GameData.Waves;
        Infected.DifficultySpeed = w.Speed(wave);
        Infected.DifficultyResistance = w.Resistance(wave);
        Infected.DifficultyInfection = w.Infection(wave);
        Infected.DifficultySight = w.ExtraSight(wave);
        Infected.HearingRadius = w.Hearing(wave);
    }

    // The wave's new type is always the second villager to turn, so every player meets it.
    public InfectedVariant RollVariant() {
        EnemyDef debut = DebutOf(CurrentWave);
        if (!_debutShown && debut != null && InfectedThisWave >= 2) {
            _debutShown = true;
            return debut.Variant;
        }
        EnemyDef rolled = null;
        float r = UnityEngine.Random.value;
        foreach (EnemyDef enemy in GameData.Enemies) {
            if (enemy.Variant == InfectedVariant.Normal) continue;
            float share = enemy.ShareAt(CurrentWave);
            if (r < share) {
                rolled = enemy;
                break;
            }
            r -= share;
        }
        if (rolled == null || rolled.MaxAtOnce > 0 && CountVariant(rolled.Variant) >= rolled.MaxAtOnce) return InfectedVariant.Normal;
        if (rolled == debut) _debutShown = true;
        return rolled.Variant;
    }

    private static int CountVariant(InfectedVariant variant) {
        int n = 0;
        foreach (Infected inf in Infected.AllInfected) {
            if (inf.Variant == variant) n++;
        }
        return n;
    }

    private void Awake() {
        ReadSceneSpawners();
    }

    private void OnEnable() {
        GameEvents.OnVillagerCured += HandleCured;
        GameEvents.OnVillagerInfected += HandleInfected;
    }
    private void OnDisable() {
        GameEvents.OnVillagerCured -= HandleCured;
        GameEvents.OnVillagerInfected -= HandleInfected;
    }

    private void HandleCured(Vector3 pos, bool chain, InfectedVariant variant) {
        if (WaveActive) CuredThisWave++;
    }

    private void HandleInfected(Villager v) {
        if (WaveActive) InfectedThisWave++;
        if (v is Infected infected) {
            infected.SetVariant(RollVariant());
        }
    }

    private void ReadSceneSpawners() {
        foreach (Spawner spawner in FindObjectsByType<Spawner>(FindObjectsSortMode.None)) {
            spawner.CanSpawn = false;
            foreach (Transform prefab in spawner.PrefabList) {
                if (prefab == null) continue;
                if (prefab.GetComponent<Uninfected>() != null) {
                    VillagePrefabs.UninfectedPrefab = prefab.gameObject;
                    _spawnBoundsMin = spawner.SpawnBoundsMin;
                    _spawnBoundsMax = spawner.SpawnBoundsMax;
                }
                else if (prefab.GetComponent<Infected>() != null) {
                    VillagePrefabs.InfectedPrefab = prefab.gameObject;
                }
            }
        }
        if (VillagePrefabs.InfectedPrefab == null && VillagePrefabs.UninfectedPrefab != null) {
            Uninfected u = VillagePrefabs.UninfectedPrefab.GetComponent<Uninfected>();
            VillagePrefabs.InfectedPrefab = u.InfectedPrefab;
        }
        if (VillagePrefabs.UninfectedPrefab == null || VillagePrefabs.InfectedPrefab == null) {
            Debug.LogError("WaveManager: couldn't find the Uninfected / Infected prefabs. Add them to a Spawner in the scene.");
        }
    }

    public void StartWave(int wave) {
        CurrentWave = wave;
        CuredThisWave = 0;
        InfectedThisWave = 0;
        _warned = false;
        _hourglassUsed = false;
        _debutShown = false;

        ClearVillage();
        ApplyDifficulty(wave);

        int count = GameData.Waves.VillagerCount(wave);
        for (int i = 0; i < count; i++) {
            SpawnVillager(VillagePrefabs.UninfectedPrefab);
        }

        WaveDuration = GameData.Waves.Duration(wave);
        TimeRemaining = WaveDuration;
        _patientZeroTime = Time.time + GameData.Waves.PatientZeroDelay;
        _patientZeroReleased = false;
        WaveActive = true;

        if (Player.Exists) {
            Player.Instance.ResetForNewWave();
        }

        OnWaveStarted?.Invoke(wave);
    }

    private void Update() {
        if (!WaveActive || !GameManager.IsPlaying) {
            return;
        }

        if (!_patientZeroReleased) {
            if (Time.time >= _patientZeroTime) {
                ReleasePatientZero();
            }
            return;
        }

        TimeRemaining -= Time.deltaTime;
        if (TimeRemaining <= 0f) {
            TimeRemaining = 0f;
            CompleteWave(overrun: false);
            return;
        }

        if (!_hourglassUsed && RunProgress.Instance.Has(Relic.HourglassOfMercy) && OutbreakLevel * 100f >= ItemCatalog.Extra(Relic.HourglassOfMercy)) {
            _hourglassUsed = true;
            foreach (Infected inf in Infected.AllInfected) inf.Stun(ItemCatalog.Amount(Relic.HourglassOfMercy));
            GameEvents.Toast("The Hourglass of Mercy freezes the infected!", new Color(0.7f, 0.9f, 1f));
            SFX.Play(SFX.PowerUp, 0.8f, 0.7f);
        }
        if (!_warned && OutbreakLevel >= 0.75f) {
            _warned = true;
            GameEvents.Toast("Almost half the village is infected - cure them fast!", new Color(1f, 0.45f, 0.3f));
            SFX.Play(SFX.Warning);
        }
        if (InfectedShare > OutbreakThreshold) {
            CompleteWave(overrun: true);
        }
    }

    private void ReleasePatientZero() {
        _patientZeroReleased = true;
        int zeros = GameData.Waves.PatientZeroCount(CurrentWave);

        var candidates = new List<Uninfected>(Uninfected.AllHealthy);
        Vector3 playerPos = Player.Exists ? Player.Instance.transform.position : Vector3.zero;
        candidates.Sort((a, b) =>
            (b.transform.position - playerPos).sqrMagnitude.CompareTo((a.transform.position - playerPos).sqrMagnitude));

        int released = 0;
        while (candidates.Count > 0 && released < zeros) {
            int index = UnityEngine.Random.Range(0, Mathf.Max(1, candidates.Count / 2));
            Uninfected pick = candidates[index];
            candidates.RemoveAt(index);
            Infected zero = pick.BecomeInfected();
            if (zero != null) zero.MakePatientZero();
            released++;
        }

        if (released == 0) {
            Infected zero = SpawnVillager(VillagePrefabs.InfectedPrefab)?.GetComponent<Infected>();
            if (zero != null) zero.MakePatientZero();
        }
        GameEvents.Toast(zeros > 1 ? $"{zeros} patient zeros have appeared! They can't be cured." : "Patient zero has appeared! It can't be cured.", new Color(1f, 0.35f, 0.3f));
        SFX.Play(SFX.Warning);
        SFX.Play(SFX.PatientZero, 0.9f);
    }

    private void CompleteWave(bool overrun) {
        WaveActive = false;
        Pickup.CashOutCoins();

        var result = new WaveResult {
            Wave = CurrentWave,
            Overrun = overrun,
            Survivors = HealthyCount,
            Cured = CuredThisWave,
        };
        if (!overrun) {
            EconomySettings e = GameData.Economy;
            result.SurvivorCoins = Wallet.Instance.Earn(e.CoinsPerSurvivor * result.Survivors);
            result.ClearBonus = Wallet.Instance.Earn(e.ClearBonus + e.ClearBonusPerWave * CurrentWave);
            result.HealthBonus = Wallet.Instance.Earn(Mathf.RoundToInt((1f - InfectedShare) * (e.VillageHealthBonus + e.VillageHealthBonusPerWave * CurrentWave)));
        }
        result.TotalCoins = result.SurvivorCoins + result.ClearBonus + result.HealthBonus;

        OnWaveCompleted?.Invoke(result);
    }

    public void DebugEndWave() {
        if (WaveActive && _patientZeroReleased) {
            CompleteWave(overrun: false);
        }
    }

    public void StopWave() {
        WaveActive = false;
    }

    public void PrepareMap(int wave) {
        VillageGenerator generator = VillageGenerator.Instance;
        if (generator == null) {
            return;
        }
        generator.GenerateForWave(wave);
        if (Player.Exists) {
            Transform p = Player.Instance.transform;
            CharacterController cc = p.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            p.SetPositionAndRotation(generator.PlayerSpawn, Quaternion.identity);
            if (cc != null) cc.enabled = true;
        }
        Minimap minimap = GetComponent<Minimap>();
        if (minimap != null) minimap.Refresh();
    }

    public void ClearVillage() {
        for (int i = Villager.All.Count - 1; i >= 0; i--) {
            Villager v = Villager.All[i];
            if (v != null) {
                v.gameObject.SetActive(false);
                Destroy(v.gameObject);
            }
        }
        Pickup.ClearAll();
    }

    private Vector3 RandomSpawnPoint() {
        if (VillageArea.Instance != null) {
            return VillageArea.Instance.RandomPoint();
        }
        return new Vector3(
            UnityEngine.Random.Range(_spawnBoundsMin.x, _spawnBoundsMax.x),
            UnityEngine.Random.Range(_spawnBoundsMin.y, _spawnBoundsMax.y),
            UnityEngine.Random.Range(_spawnBoundsMin.z, _spawnBoundsMax.z));
    }

    private GameObject SpawnVillager(GameObject prefab) {
        if (prefab == null) {
            return null;
        }
        Vector3 playerPos = Player.Exists ? Player.Instance.transform.position : new Vector3(9999, 0, 9999);
        if (VillageArea.Instance != null) {
            if (VillageArea.Instance.TryFindOpenGround(out Vector3 spot, playerPos, GameData.Waves.SpawnDistanceFromPlayer)) {
                return Instantiate(prefab, spot, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
            }
            return null;
        }
        for (int attempt = 0; attempt < 20; attempt++) {
            if (!NavMesh.SamplePosition(RandomSpawnPoint(), out NavMeshHit hit, 4f, NavMesh.AllAreas)) {
                continue;
            }
            Vector3 flat = hit.position - playerPos;
            flat.y = 0f;
            if (flat.magnitude < GameData.Waves.SpawnDistanceFromPlayer && attempt < 15) {
                continue;
            }
            return Instantiate(prefab, hit.position, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
        }
        return null;
    }
}
