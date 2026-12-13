using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public abstract class Villager : MonoBehaviour {
    public static readonly List<Villager> All = new List<Villager>();

    protected NavMeshAgent _agent;
    [SerializeField] private float _minWalkDistance = 5;
    [SerializeField] private float _maxWalkDistance = 20;

    protected const float IDLE_SPEED = 0f;
    protected const float WALK_SPEED = 2f;
    protected const float RUN_SPEED = 4.5f;

    public event Action<float> OnSpeedChanged;

    protected virtual float SpeedMultiplier => 1f;

    private float _stunnedUntil;
    public bool IsStunned => Time.time < _stunnedUntil;
    public Vector3 Velocity => _agent != null && _agent.isOnNavMesh ? _agent.velocity : Vector3.zero;

    private float _speed = IDLE_SPEED;
    public float Speed {
        get {
            return _speed;
        }
        private set {
            _speed = value;
            if (_agent != null) {
                _agent.speed = Mathf.Max(value, 0.01f);
            }
            OnSpeedChanged?.Invoke(Speed);
        }
    }
    private VillagerStates _currentState = VillagerStates.Idle;
    public VillagerStates CurrentState {
        get {
            return _currentState;
        }
        set {
            _currentState = value;
            switch (CurrentState) {
                default:
                case VillagerStates.Idle:
                    Speed = IDLE_SPEED;
                    break;
                case VillagerStates.Walking:
                    Speed = WALK_SPEED * SpeedMultiplier;
                    break;
                case VillagerStates.Running:
                    Speed = RUN_SPEED * SpeedMultiplier;
                    break;
            }
        }
    }

    protected virtual void Awake() {
        _agent = GetComponent<NavMeshAgent>();
    }
    protected virtual void OnEnable() {
        All.Add(this);
    }
    protected virtual void OnDisable() {
        All.Remove(this);
    }

    private GameObject _stunFx;

    public void Stun(float duration) {
        _stunnedUntil = Mathf.Max(_stunnedUntil, Time.time + duration);
        if (_stunFx != null) Destroy(_stunFx);
        _stunFx = GameFX.Attach(l => l.StunStars, transform, new Vector3(0f, 2.1f, 0f), _stunnedUntil - Time.time);
        if (_agent != null && _agent.isOnNavMesh) {
            _agent.ResetPath();
        }
        CurrentState = VillagerStates.Idle;
    }

    public void SetRandomDestination() {
        for (int i = 0; i < 4; i++) {
            float distance = UnityEngine.Random.Range(_minWalkDistance, _maxWalkDistance);
            Vector3 randomDirection = UnityEngine.Random.insideUnitSphere * distance;
            randomDirection.y = 0f;
            randomDirection += transform.position;
            if (NavMesh.SamplePosition(randomDirection, out NavMeshHit hit, 3f, NavMesh.AllAreas) && IsReachableGround(hit.position)) {
                SetDestination(hit.position);
                return;
            }
        }
    }

    private static NavMeshPath _scratchPath;

    protected bool IsReachableGround(Vector3 point) {
        if (Mathf.Abs(point.y - transform.position.y) > 0.6f) return false;
        if (_agent == null || !_agent.isOnNavMesh) return false;
        _scratchPath ??= new NavMeshPath();
        return NavMesh.CalculatePath(_agent.nextPosition, point, NavMesh.AllAreas, _scratchPath) &&
               _scratchPath.status == NavMeshPathStatus.PathComplete;
    }

    protected void SetDestination(Vector3 position) {
        if (_agent != null && _agent.isOnNavMesh) {
            _agent.SetDestination(position);
        }
    }

    protected void FleeFrom(Vector3 threat, float distance = 8f) {
        Vector3 away = transform.position - threat;
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f) {
            away = UnityEngine.Random.insideUnitSphere;
            away.y = 0f;
        }
        Vector3 target = transform.position + away.normalized * distance;
        if (NavMesh.SamplePosition(target, out NavMeshHit hit, distance, NavMesh.AllAreas)) {
            SetDestination(hit.position);
        }
    }

    public bool IsStopped() {
        if (_agent == null || !_agent.isOnNavMesh) {
            return true;
        }
        if (_agent.pathPending) {
            return false;
        }
        return _agent.remainingDistance <= _agent.stoppingDistance;
    }

    protected Villager ReplaceWith(GameObject prefab) {
        if (prefab == null) {
            return null;
        }
        GameObject go = Instantiate(prefab, transform.position, transform.rotation);
        Destroy(gameObject);
        return go.GetComponent<Villager>();
    }
}
