using System;
using UnityEngine;

public class Player : Singleton<Player>, IInfectable {
    private const float IDLE_SPEED = 0f;
    private const float HIT_INVULNERABILITY = 2.5f;
    private const float KNOCKBACK_RADIUS = 4.5f;

    public static bool Exists => _current != null;
    private static Player _current;

    public event Action<float> OnSpeedChanged;
    public event Action OnHealthChanged;
    public event Action OnInfectedHit;
    public event Action OnDied;

    private float _speed;
    public float Speed {
        get {
            return _speed;
        }
        private set {
            _speed = value;
            OnSpeedChanged?.Invoke(value);
        }
    }

    public int Health { get; private set; } = 3;
    public int MaxHealth => Mathf.RoundToInt(PlayerStats.Instance.Get(StatType.MaxHealth));
    public float InfectionProgress { get; private set; }

    private float _invulnerableUntil;
    private float _lastInfectedTime = -10f;

    public bool IsDead => CurrentState == PlayerStates.Died;
    public bool IsInvulnerable => Time.time < _invulnerableUntil || PlayerStats.Instance.HasEffect(TimedEffect.Immunity);
    public bool CanBeInfected => !IsDead && !IsInvulnerable && GameManager.IsPlaying;

    private PlayerStates _currentState;
    public PlayerStates CurrentState {
        get {
            return _currentState;
        }
        set {
            if (_currentState == PlayerStates.Died) {
                return;
            }
            _currentState = value;
            switch (CurrentState) {
                default:
                case PlayerStates.Idle:
                case PlayerStates.Died:
                    Speed = IDLE_SPEED;
                    break;
                case PlayerStates.Running:
                    Speed = PlayerStats.Instance.Get(StatType.MoveSpeed);
                    break;
                case PlayerStates.Falling:
                    break;
            }
        }
    }

    private void Awake() {
        _current = this;
        gameObject.layer = LayerMask.NameToLayer("Player");
    }

    private void OnDestroy() {
        if (_current == this) {
            _current = null;
        }
    }

    private void Start() {
        Health = MaxHealth;
        OnHealthChanged?.Invoke();
    }

    private void Update() {
        if (IsDead) {
            return;
        }
        if (Time.time - _lastInfectedTime > 0.5f && InfectionProgress > 0f) {
            float recovery = PlayerStats.Instance.Get(StatType.RecoveryRate);
            InfectionProgress = Mathf.Max(0f, InfectionProgress - recovery * Time.deltaTime);
        }
    }

    public void AddInfection(float amount) {
        if (!CanBeInfected) {
            return;
        }
        float taken = PlayerStats.Instance.Get(StatType.InfectionTaken);
        InfectionProgress += amount * taken;
        _lastInfectedTime = Time.time;
        if (InfectionProgress >= 1f) {
            InfectionProgress = 0f;
            LoseHeart();
        }
    }

    public void TakeHeartDamage() {
        if (!IsDead) LoseHeart();
    }

    public void ClearInfection() {
        InfectionProgress = 0f;
    }

    public void Heal(int amount) {
        if (IsDead) {
            return;
        }
        Health = Mathf.Min(MaxHealth, Health + amount);
        OnHealthChanged?.Invoke();
    }

    public void RestoreHealth(int health) {
        Health = health > 0 ? Mathf.Clamp(health, 1, MaxHealth) : MaxHealth;
        OnHealthChanged?.Invoke();
    }

    public void SyncMaxHealth(int gained) {
        Health = Mathf.Clamp(Health + Mathf.Max(0, gained), 0, MaxHealth);
        OnHealthChanged?.Invoke();
    }

    public void ResetForNewWave() {
        InfectionProgress = 0f;
        _invulnerableUntil = Time.time + HIT_INVULNERABILITY;
    }

    private void LoseHeart() {
        Health -= 1;
        _invulnerableUntil = Time.time + HIT_INVULNERABILITY;
        SplashEffect.Spawn(transform.position, KNOCKBACK_RADIUS, new Color(1f, 0.3f, 0.3f, 0.4f));
        GameFX.Play(l => l.PlayerHurt, transform.position + Vector3.up);
        foreach (Infected inf in Infected.AllInfected) {
            if ((inf.transform.position - transform.position).sqrMagnitude <= KNOCKBACK_RADIUS * KNOCKBACK_RADIUS) {
                inf.Stun(2f);
            }
        }
        OnHealthChanged?.Invoke();
        OnInfectedHit?.Invoke();
        SFX.Play(SFX.Hurt);
        if (Health <= 0) {
            Die();
        }
    }

    private void Die() {
        CurrentState = PlayerStates.Died;
        OnDied?.Invoke();
    }
}
