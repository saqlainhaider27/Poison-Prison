using System;
using UnityEngine;

public class Player : Singleton<Player>, IInfectable {
    private const float IDLE_SPEED = 0f;
    private const float HIT_INVULNERABILITY = 2.5f;
    private const float KNOCKBACK_RADIUS = 4.5f;
    private const float SHOVE_DISTANCE = 5f;
    public const float HOSPITAL_RADIUS = 4f;
    private const float HOSPITAL_DELAY = 1f;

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
    private float _stoodStillSince;
    private bool _angelUsed;

    // Field Hospital: villagers close to a doctor who stands still cannot be infected.
    public bool HospitalOpen => !IsDead && RunProgress.Instance.Has(Relic.FieldHospital) && Time.time - _stoodStillSince >= HOSPITAL_DELAY;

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
        if (CurrentState != PlayerStates.Idle) _stoodStillSince = Time.time;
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
        _angelUsed = false;
        _stoodStillSince = Time.time;
        _invulnerableUntil = Time.time + HIT_INVULNERABILITY;
    }

    private void LoseHeart() {
        bool saved = !_angelUsed && RunProgress.Instance.BuffStacks(Blessing.GuardianAngel) > 0;
        if (saved) {
            _angelUsed = true;
            GameEvents.Toast("Your guardian angel saved a heart!", new Color(1f, 0.9f, 0.5f));
        }
        else {
            Health -= 1;
        }
        _invulnerableUntil = Time.time + HIT_INVULNERABILITY;
        SplashEffect.Spawn(transform.position, KNOCKBACK_RADIUS, new Color(1f, 0.3f, 0.3f, 0.4f));
        GameFX.Play(l => l.PlayerHurt, transform.position + Vector3.up);
        foreach (Infected inf in Infected.AllInfected) {
            if ((inf.transform.position - transform.position).sqrMagnitude <= KNOCKBACK_RADIUS * KNOCKBACK_RADIUS) {
                inf.Stun(2f);
                if (Characters.Has(Passive.BigShove)) inf.Push(inf.transform.position - transform.position, SHOVE_DISTANCE);
            }
        }
        OnHealthChanged?.Invoke();
        if (!saved) OnInfectedHit?.Invoke();
        SFX.Play(SFX.Hurt);
        if (Health <= 0 && RunProgress.Instance.Has(Relic.SaintsBones) && !RunProgress.Instance.ReviveUsed) {
            RunProgress.Instance.ReviveUsed = true;
            Health = MaxHealth;
            OnHealthChanged?.Invoke();
            GameEvents.Toast("Saint's Bones brought you back!", new Color(1f, 0.9f, 0.5f));
            SFX.Play(SFX.PowerUp);
        }
        if (Health <= 0) {
            Die();
        }
    }

    private void Die() {
        CurrentState = PlayerStates.Died;
        OnDied?.Invoke();
    }
}
