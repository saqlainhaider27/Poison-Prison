using UnityEngine;

public class CoinCombo : MonoBehaviour {
    public static CoinCombo Instance { get; private set; }

    [SerializeField] private float _window = 4f;
    [SerializeField] private float _stepBonus = 0.1f;
    [SerializeField] private float _maxMultiplier = 1.5f;

    public int Count { get; private set; }
    public float Multiplier => Mathf.Min(1f + _stepBonus * Mathf.Max(0, Count - 1), _maxMultiplier);
    public float TimeLeftFraction => Count == 0 ? 0f : Mathf.Clamp01((_expires - Time.time) / _window);
    public int BestThisRun { get; private set; }

    private float _expires;
    private float _owed;

    private void Awake() {
        Instance = this;
    }

    private void OnEnable() {
        GameEvents.OnVillagerCured += HandleCured;
        GameEvents.OnMultiCure += HandleMultiCure;
    }
    private void OnDisable() {
        GameEvents.OnVillagerCured -= HandleCured;
        GameEvents.OnMultiCure -= HandleMultiCure;
    }

    private void Update() {
        if (Count > 0 && (Time.time > _expires || !GameManager.InWave)) {
            Count = 0;
        }
    }

    private void HandleCured(Vector3 pos, bool fromChain, InfectedVariant variant) {
        Count++;
        _expires = Time.time + _window;
        BestThisRun = Mathf.Max(BestThisRun, Count);

        int baseValue = PlayerStats.Instance.GetInt(StatType.CureBounty);
        if (variant == InfectedVariant.Brute) baseValue += 2;
        // Carries the fraction over, so a combo of x1.5 really pays half as much again.
        _owed += baseValue * Multiplier;
        int value = Mathf.FloorToInt(_owed);
        _owed -= value;
        Pickup.BurstCoins(pos, value);
        GameFX.Play(l => l.CoinBurst, pos + Vector3.up);

        SFX.Play(SFX.Cure, 0.6f, 1f + Mathf.Min(Count, 10) * 0.04f);
        if (Count >= 2) {
            FloatingText.Spawn($"Combo x{Count}", pos + Vector3.up * 2.2f, new Color(1f, 0.6f, 0.2f), 1f, 24);
        }
        if (Count == 5 || Count == 10 || Count == 15) {
            GameEvents.Toast($"{Count} cure combo! Coins x{Multiplier:0.##}", new Color(1f, 0.65f, 0.2f));
            SFX.Play(SFX.Combo, 0.7f);
        }
    }

    private void HandleMultiCure(int count, Vector3 pos) {
        string label = count == 2 ? "DOUBLE CURE" : count == 3 ? "TRIPLE CURE" : count == 4 ? "QUAD CURE" : $"{count}x MEGA CURE";
        int bonus = count - 1;
        Pickup.BurstCoins(pos, bonus);
        GameFX.Play(l => l.MultiCure, pos + Vector3.up * 1.5f);
        FloatingText.Spawn($"{label}!  +{bonus}", pos + Vector3.up * 2.8f, new Color(1f, 0.9f, 0.3f), 1.6f, 30);
        SFX.Play(SFX.Combo, 0.8f, 1f + count * 0.05f);
        if (count >= 4 && Random.value < 0.5f) {
            Pickup.Pop(PickupKind.RandomBuff, pos);
        }
    }
}
