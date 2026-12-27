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

    protected virtual float SpeedMultiplier => 1f;

    private const float WALK_TURN_SPEED = 220f;
    private const float RUN_TURN_SPEED = 420f;
    private const float STUCK_TIME = 1.2f;
    private const float ACCELERATION = 11f;
    private const float BRAKING = 30f;

    private VillagerAnimator _animator;
    private float _pace = 1f;
    private float _blockedSince = -1f;

    // True when it has been trying to move for a while without getting anywhere.
    protected bool IsStuck => _blockedSince >= 0f && Time.time - _blockedSince > STUCK_TIME;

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
                _agent.acceleration = value > 0f ? ACCELERATION : BRAKING;
            }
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
                    Speed = WALK_SPEED * SpeedMultiplier * _pace;
                    break;
                case VillagerStates.Running:
                    Speed = RUN_SPEED * SpeedMultiplier * Mathf.Lerp(1f, _pace, 0.4f);
                    break;
            }
        }
    }

    protected virtual void Awake() {
        _agent = GetComponent<NavMeshAgent>();
        _animator = GetComponentInChildren<VillagerAnimator>();
        _pace = UnityEngine.Random.Range(0.85f, 1.15f);
        _agent.avoidancePriority = UnityEngine.Random.Range(30, 70);
    }

    protected void TickMovement() {
        _agent.angularSpeed = _currentState == VillagerStates.Running ? RUN_TURN_SPEED : WALK_TURN_SPEED;
        bool blocked = _currentState != VillagerStates.Idle && !IsStopped() && Velocity.sqrMagnitude < 0.09f;
        if (!blocked) _blockedSince = -1f;
        else if (_blockedSince < 0f) _blockedSince = Time.time;
    }

    protected void Gesture(string state, float duration) {
        if (_animator != null) _animator.Gesture(state, duration);
    }

    protected void StopGesture() {
        if (_animator != null) _animator.StopGesture();
    }

    protected void SetMovementStyle(string state) {
        if (_animator != null) _animator.SetMovement(state);
    }

    protected void StandStill() {
        if (_agent.isOnNavMesh && _agent.hasPath) _agent.ResetPath();
        CurrentState = VillagerStates.Idle;
    }

    protected void Face(Vector3 point, float degreesPerSecond = 260f) {
        Vector3 d = point - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), degreesPerSecond * Time.deltaTime);
    }

    protected float AngleTo(Vector3 point) {
        Vector3 d = point - transform.position;
        d.y = 0f;
        return Vector3.Angle(transform.forward, d);
    }

    private static int _sightMask;

    // Everything solid: walls, props and ground, but no people.
    public static int SightMask {
        get {
            if (_sightMask == 0) _sightMask = ~LayerMask.GetMask("Player", "Villager", "Ignore Raycast", "UI", "TransparentFX");
            return _sightMask;
        }
    }

    public static bool ClearLine(Vector3 from, Vector3 to) {
        return !Physics.Linecast(from + Vector3.up * 1.5f, to + Vector3.up * 1.2f, SightMask, QueryTriggerInteraction.Ignore);
    }

    protected bool CanSee(Vector3 point, float range, float viewAngle) {
        return (point - transform.position).sqrMagnitude <= range * range
            && AngleTo(point) <= viewAngle * 0.5f
            && ClearLine(transform.position, point);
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
        Gesture("Stun", _stunnedUntil - Time.time);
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
