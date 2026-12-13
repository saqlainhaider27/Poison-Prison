using System.Collections.Generic;
using UnityEngine;

public class Uninfected : Villager, IInfectable {
    public static readonly List<Uninfected> AllHealthy = new List<Uninfected>();

    private const float MOVE_DELAY = 3f;
    private const float FLEE_RADIUS = 6.5f;
    private const float FLEE_SPEED_MULT = 0.72f;
    private const float BASE_RECOVERY = 0.03f;

    [SerializeField] private GameObject _infectedNPCPrefab;

    private float _timeToNextAction;
    private float _lastInfectedTime = -10f;
    private float _immuneUntil;
    private bool _fleeing;
    private bool _turned;

    public float InfectionProgress { get; private set; }
    public bool CanBeInfected => !_turned && Time.time >= _immuneUntil;
    public bool IsImmune => !CanBeInfected;

    public GameObject InfectedPrefab => _infectedNPCPrefab;

    protected override float SpeedMultiplier => _fleeing ? FLEE_SPEED_MULT : 1f;

    protected override void OnEnable() {
        base.OnEnable();
        AllHealthy.Add(this);
    }
    protected override void OnDisable() {
        base.OnDisable();
        AllHealthy.Remove(this);
    }

    private void Update() {
        if (Time.time - _lastInfectedTime > 1.5f && InfectionProgress > 0f) {
            InfectionProgress = Mathf.Max(0f, InfectionProgress - BASE_RECOVERY * Time.deltaTime);
        }

        if (IsStunned) {
            return;
        }

        Infected closest = FindClosestInfected(FLEE_RADIUS);
        bool threatened = !IsImmune && (closest != null || Time.time < _panicUntil);
        if (threatened) {
            if (!_fleeing && closest != null) {
                SpreadPanic(closest.transform.position);
            }
            _fleeing = true;
            if (Time.time >= _timeToNextAction || IsStopped()) {
                FleeSmart();
                _timeToNextAction = Time.time + 0.5f;
            }
            CurrentState = VillagerStates.Running;
            return;
        }

        _fleeing = false;
        HandleIdleAndWalkingTransition(MOVE_DELAY);
    }

    private const float PANIC_RADIUS = 5f;
    private const float PANIC_DURATION = 1.2f;
    private float _panicUntil;
    private Vector3 _panicFrom;

    private void SpreadPanic(Vector3 source) {
        foreach (Uninfected other in AllHealthy) {
            if (other == this || other._fleeing) continue;
            if ((other.transform.position - transform.position).sqrMagnitude <= PANIC_RADIUS * PANIC_RADIUS) {
                other._panicUntil = Mathf.Max(other._panicUntil, Time.time + PANIC_DURATION);
                other._panicFrom = source;
            }
        }
    }

    private Vector3 ThreatVector(float radius) {
        Vector3 away = Vector3.zero;
        foreach (Infected inf in Infected.AllInfected) {
            Vector3 d = transform.position - (inf.transform.position + inf.Velocity * 0.4f);
            d.y = 0f;
            float dist = d.magnitude;
            if (dist > radius || dist < 0.01f) continue;
            away += d / (dist * dist);
        }
        return away;
    }

    private float DangerAt(Vector3 point) {
        float danger = 0f;
        foreach (Infected inf in Infected.AllInfected) {
            float d = Vector3.Distance(point, inf.transform.position + inf.Velocity * 0.6f);
            if (d < 8f) danger += 8f - d;
        }
        return danger;
    }

    private void FleeSmart() {
        Vector3 away = ThreatVector(FLEE_RADIUS + 3f);
        if (away.sqrMagnitude < 0.0001f) {
            Infected threat = FindClosestInfected(FLEE_RADIUS + 3f);
            away = transform.position - (threat != null ? threat.transform.position : _panicFrom);
            away.y = 0f;
        }
        away.Normalize();
        Vector3 origin = transform.position;
        float baseAngle = Mathf.Atan2(away.z, away.x);
        float bestScore = float.MinValue;
        Vector3 best = origin;
        bool found = false;
        for (int i = -4; i <= 4; i++) {
            float a = baseAngle + i * (Mathf.PI / 8f);
            Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Vector3 candidate = origin + dir * 7f;
            Vector3 end = candidate;
            if (UnityEngine.AI.NavMesh.Raycast(origin, candidate, out UnityEngine.AI.NavMeshHit block, UnityEngine.AI.NavMesh.AllAreas)) {
                end = block.position;
            }
            float reach = Vector3.Distance(origin, end);
            if (reach < 1.5f) continue;
            float score = Vector3.Dot(dir, away) * 4f + reach * 0.9f - DangerAt(end) * 0.8f;
            if (score > bestScore) {
                bestScore = score;
                best = end;
                found = true;
            }
        }
        if (found) {
            SetDestination(best);
        }
        else {
            FleeFrom(origin - away);
        }
    }

    private void WanderSafely() {
        Vector3 best = transform.position;
        float bestDanger = float.MaxValue;
        for (int i = 0; i < 4; i++) {
            Vector3 p = transform.position + Random.insideUnitSphere * Random.Range(5f, 18f);
            p.y = transform.position.y;
            if (!UnityEngine.AI.NavMesh.SamplePosition(p, out UnityEngine.AI.NavMeshHit hit, 3f, UnityEngine.AI.NavMesh.AllAreas)) continue;
            if (!IsReachableGround(hit.position)) continue;
            float danger = DangerAt(hit.position);
            if (danger < bestDanger) {
                bestDanger = danger;
                best = hit.position;
            }
        }
        if (bestDanger < float.MaxValue) SetDestination(best);
        else SetRandomDestination();
    }

    private Infected FindClosestInfected(float radius) {
        Infected closest = null;
        float best = radius * radius;
        foreach (Infected infected in Infected.AllInfected) {
            float d = (infected.transform.position - transform.position).sqrMagnitude;
            if (d < best) {
                best = d;
                closest = infected;
            }
        }
        return closest;
    }

    public void HandleIdleAndWalkingTransition(float waitDuration) {
        if (IsStopped()) {
            CurrentState = VillagerStates.Idle;
        }
        else {
            CurrentState = VillagerStates.Walking;
        }

        if (Time.time >= _timeToNextAction) {
            WanderSafely();
            _timeToNextAction = Time.time + waitDuration + Random.Range(0f, 2f);
        }
    }

    public void AddInfection(float amount) {
        if (!CanBeInfected) {
            return;
        }
        float multiplier = PlayerStats.Instance != null ? PlayerStats.Instance.Get(StatType.VillagerInfectionMultiplier) : 1f;
        InfectionProgress += amount * multiplier;
        _lastInfectedTime = Time.time;
        if (InfectionProgress >= 1f) {
            BecomeInfected();
        }
    }

    public void GrantImmunity(float duration) {
        _immuneUntil = Time.time + duration;
        InfectionProgress = 0f;
    }

    public Infected BecomeInfected() {
        if (_turned) {
            return null;
        }
        _turned = true;
        GameFX.Play(l => l.VillagerInfected, transform.position + Vector3.up);
        GameObject prefab = _infectedNPCPrefab != null ? _infectedNPCPrefab : VillagePrefabs.InfectedPrefab;
        Villager v = ReplaceWith(prefab);
        GameEvents.RaiseVillagerInfected(v);
        return v as Infected;
    }
}
