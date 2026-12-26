using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Uninfected : Villager, IInfectable {
    public static readonly List<Uninfected> AllHealthy = new List<Uninfected>();

    private enum Activity { Idle, Stroll, Chat, Watch, Flee, Recover }

    private const float BASE_RECOVERY = 0.03f;

    // Senses
    private const float NOTICE_RANGE = 12f;
    private const float VIEW_ANGLE = 210f;
    private const float HEAR_RANGE = 4.5f;
    private const float SCAN_INTERVAL = 0.18f;
    private const float CALM_DOWN_TIME = 1.6f;
    private const float WATCH_LIMIT = 2.5f;

    // Panic
    private const float PANIC_RADIUS = 6f;
    private const float FLEE_SPEED = 0.86f;
    private const float ADRENALINE_SPEED = 0.95f;
    private const float ADRENALINE_TIME = 1.5f;
    private const float BEDSIDE_SPEED = 1.3f;
    private const float BEDSIDE_TIME = 5f;
    private const float CRIER_RADIUS = 12f;

    // Chatting
    private const float CHAT_SEARCH_RADIUS = 14f;
    private const float CHAT_DISTANCE = 1.7f;

    private static readonly string[] TalkGestures = { "Talk1", "Talk2", "Talk3", "Question", "Nod" };
    private static readonly string[] IdleGestures = { "Idle2", "HeadShake", "Idle2" };

    [SerializeField] private GameObject _infectedNPCPrefab;

    private Activity _activity = Activity.Idle;
    private float _activityStarted;
    private float _activityEnds;
    private Vector3 _lookAt;
    private bool _hasLookAt;
    private float _nextGesture;
    private float _nextGreeting;

    private float _nerve;
    private Infected _threat;
    private Vector3 _threatPos;
    private float _lastThreatTime = -100f;
    private float _reactAt;
    private float _nextScan;
    private float _nextFleeThink;
    private Vector3 _fleeGoal;
    private float _fleeGoalDanger;
    private float _panicAt = float.MaxValue;
    private float _panicUntil;

    private Uninfected _partner;
    private bool _leadsChat;
    private bool _chatting;
    private float _nextChat;

    private float _lastInfectedTime = -10f;
    private float _immuneUntil;
    private float _boostedUntil;
    private bool _turned;

    public float InfectionProgress { get; private set; }
    public bool CanBeInfected => !_turned && Time.time >= _immuneUntil;
    public bool IsImmune => !CanBeInfected;
    public bool IsFleeing => _activity == Activity.Flee;

    public GameObject InfectedPrefab => _infectedNPCPrefab;

    protected override float SpeedMultiplier {
        get {
            float boost = Time.time < _boostedUntil ? BEDSIDE_SPEED : 1f;
            if (_activity != Activity.Flee) return boost;
            return (Time.time - _activityStarted < ADRENALINE_TIME ? ADRENALINE_SPEED : FLEE_SPEED) * boost;
        }
    }

    protected override void Awake() {
        base.Awake();
        _nerve = Random.Range(5.5f, 8f);
        _nextScan = Time.time + Random.value * SCAN_INTERVAL;
        _nextChat = Time.time + Random.Range(0f, 6f);
        _activityEnds = Time.time + Random.Range(0f, 2.5f);
        _nextGesture = Time.time + Random.Range(1f, 6f);
    }

    protected override void OnEnable() {
        base.OnEnable();
        AllHealthy.Add(this);
    }
    protected override void OnDisable() {
        base.OnDisable();
        AllHealthy.Remove(this);
        LeaveChat();
    }

    private void Update() {
        if (Time.time - _lastInfectedTime > 1.5f && InfectionProgress > 0f) {
            InfectionProgress = Mathf.Max(0f, InfectionProgress - BASE_RECOVERY * Time.deltaTime);
        }
        if (IsStunned) return;

        TickMovement();
        if (Time.time >= _nextScan) {
            _nextScan = Time.time + SCAN_INTERVAL;
            Scan();
        }

        switch (_activity) {
            case Activity.Idle: UpdateIdle(); break;
            case Activity.Stroll: UpdateStroll(); break;
            case Activity.Chat: UpdateChat(); break;
            case Activity.Watch: UpdateWatch(); break;
            case Activity.Flee: UpdateFlee(); break;
            case Activity.Recover: UpdateRecover(); break;
        }
    }

    private void Enter(Activity activity, float duration) {
        if (activity != Activity.Chat) LeaveChat();
        _activity = activity;
        _activityStarted = Time.time;
        _activityEnds = Time.time + duration;
    }

    #region Senses

    private void Scan() {
        if (IsImmune) {
            _threat = null;
            return;
        }
        _threat = FindThreat();
        if (_threat != null) {
            _threatPos = _threat.transform.position;
            _lastThreatTime = Time.time;
        }

        bool alarmed = _activity == Activity.Watch || _activity == Activity.Flee;
        if (!alarmed && _threat != null) {
            Notice();
        }
        else if (Time.time >= _panicAt) {
            _panicAt = float.MaxValue;
            if (_activity != Activity.Flee) {
                _panicUntil = Time.time + Random.Range(1.2f, 2.2f);
                StartFleeing();
            }
        }
    }

    private Infected FindThreat() {
        bool alert = _activity == Activity.Watch || _activity == Activity.Flee || _activity == Activity.Recover;
        bool beingInfected = Time.time - _lastInfectedTime < 0.5f;
        Infected closest = null;
        float best = NOTICE_RANGE * NOTICE_RANGE;
        foreach (Infected inf in Infected.AllInfected) {
            Vector3 p = inf.transform.position;
            float d = (p - transform.position).sqrMagnitude;
            if (d >= best) continue;
            bool felt = d < HEAR_RANGE * HEAR_RANGE || beingInfected && d < 36f;
            if (!felt && !CanSee(p, NOTICE_RANGE, alert ? 360f : VIEW_ANGLE)) continue;
            best = d;
            closest = inf;
        }
        return closest;
    }

    private void Notice() {
        bool wasWary = _activity == Activity.Recover;
        Enter(Activity.Watch, WATCH_LIMIT);
        StopGesture();
        _reactAt = Time.time + (wasWary ? 0.05f : Random.Range(0.1f, 0.3f));
    }

    private float ThreatDistance() => Vector3.Distance(_threatPos, transform.position);

    #endregion

    #region Everyday life

    private void UpdateIdle() {
        StandStill();
        if (_hasLookAt) Face(_lookAt, 140f);
        GreetPlayer();
        if (Time.time >= _nextGesture) {
            _nextGesture = Time.time + Random.Range(5f, 11f);
            Gesture(Pick(IdleGestures), 3.5f);
        }
        if (Time.time < _activityEnds) return;

        if (Time.time >= _nextChat && Random.value < 0.45f && TryStartChat()) return;
        StartStroll();
    }

    private void GreetPlayer() {
        if (!Player.Exists || Time.time < _nextGreeting) return;
        Vector3 p = Player.Instance.transform.position;
        if (!CanSee(p, 5f, 180f)) return;
        _nextGreeting = Time.time + Random.Range(12f, 25f);
        _lookAt = p;
        _hasLookAt = true;
        _activityEnds = Mathf.Max(_activityEnds, Time.time + 1.8f);
        if (Random.value < 0.6f) Gesture("Wave", 2f);
    }

    private void StartStroll() {
        for (int i = 0; i < 6; i++) {
            if (!PickStrollGoal(out Vector3 goal)) continue;
            if (DangerAt(goal) > 0f || !IsReachableGround(goal)) continue;
            Enter(Activity.Stroll, 16f);
            _agent.stoppingDistance = 0.4f;
            SetDestination(goal);
            CurrentState = VillagerStates.Walking;
            return;
        }
        Enter(Activity.Idle, Random.Range(1f, 2.5f));
    }

    private bool PickStrollGoal(out Vector3 goal) {
        _hasLookAt = false;
        VillageGenerator village = VillageGenerator.Instance;
        if (village != null && village.PointsOfInterest.Count > 0 && Random.value < 0.7f) {
            var point = village.PointsOfInterest[Random.Range(0, village.PointsOfInterest.Count)];
            goal = point.Position;
            float d = Vector3.Distance(goal, transform.position);
            if (d < 3f || d > 22f) return false;
            _lookAt = point.LookAt;
            _hasLookAt = true;
            return true;
        }
        Vector2 r = Random.insideUnitCircle.normalized * Random.Range(5f, 14f);
        Vector3 p = transform.position + new Vector3(r.x, 0f, r.y);
        bool found = NavMesh.SamplePosition(p, out NavMeshHit hit, 3f, NavMesh.AllAreas);
        goal = hit.position;
        return found;
    }

    private void UpdateStroll() {
        CurrentState = VillagerStates.Walking;
        if (!IsStopped() && !IsStuck && Time.time < _activityEnds) return;
        if (IsStuck) _hasLookAt = false;
        Enter(Activity.Idle, Random.Range(1.5f, 6f));
    }

    #endregion

    #region Chatting

    private bool FreeToChat => (_activity == Activity.Idle || _activity == Activity.Stroll)
        && _partner == null && Time.time >= _nextChat && !IsStunned;

    private bool TryStartChat() {
        Uninfected best = null;
        float bestDist = CHAT_SEARCH_RADIUS * CHAT_SEARCH_RADIUS;
        foreach (Uninfected other in AllHealthy) {
            if (other == this || !other.FreeToChat) continue;
            float d = (other.transform.position - transform.position).sqrMagnitude;
            if (d < bestDist && IsReachableGround(other.transform.position)) {
                bestDist = d;
                best = other;
            }
        }
        if (best == null) return false;

        JoinChat(best, true);
        best.JoinChat(this, false);
        return true;
    }

    private void JoinChat(Uninfected partner, bool leads) {
        Enter(Activity.Chat, 9f);
        _partner = partner;
        _leadsChat = leads;
        _chatting = false;
        if (leads) {
            _agent.stoppingDistance = CHAT_DISTANCE;
            SetDestination(partner.transform.position);
        }
    }

    private void LeaveChat() {
        if (_partner == null) return;
        Uninfected other = _partner;
        _partner = null;
        _nextChat = Time.time + Random.Range(8f, 18f);
        if (other._partner == this) other.LeaveChat();
    }

    private void UpdateChat() {
        if (_partner == null || Time.time >= _activityEnds || IsStuck) {
            StopGesture();
            Enter(Activity.Idle, Random.Range(0.4f, 1.5f));
            return;
        }
        Vector3 other = _partner.transform.position;
        if (!_chatting) {
            if (_leadsChat && !IsStopped()) {
                CurrentState = VillagerStates.Walking;
                return;
            }
            StandStill();
            Face(other, 180f);
            if (_leadsChat) {
                float length = Random.Range(5f, 10f);
                BeginTalking(length, 0.2f);
                _partner.BeginTalking(length, Random.Range(1.5f, 2.5f));
            }
            return;
        }
        StandStill();
        Face(other, 180f);
        if (Time.time >= _nextGesture) {
            _nextGesture = Time.time + Random.Range(2.5f, 4.5f);
            Gesture(Pick(TalkGestures), 2.4f);
        }
    }

    private void BeginTalking(float length, float firstLine) {
        _chatting = true;
        _activityEnds = Time.time + length;
        _nextGesture = Time.time + firstLine;
    }

    #endregion

    #region Danger

    private void UpdateWatch() {
        StandStill();
        Face(_threatPos, 420f);
        if (Time.time < _reactAt) return;
        if (Time.time - _lastThreatTime > CALM_DOWN_TIME) {
            StartRecovering();
            return;
        }
        bool approaching = _threat != null && Vector3.Dot(_threat.Velocity, transform.position - _threatPos) > 0f;
        if (ThreatDistance() < _nerve + (approaching ? 1.5f : 0f) || Time.time >= _activityEnds) StartFleeing();
    }

    private void StartFleeing() {
        Enter(Activity.Flee, float.MaxValue);
        _panicAt = float.MaxValue;
        StopGesture();
        _agent.stoppingDistance = 0.5f;
        ChooseFleeGoal();
        CurrentState = VillagerStates.Running;
        Shout();
    }

    // Neighbours hear the scream and bolt a moment later instead of all at once.
    private void Shout() {
        foreach (Uninfected other in AllHealthy) {
            if (other == this || other.IsImmune || other._activity == Activity.Flee || other._activity == Activity.Watch) continue;
            float d = Vector3.Distance(other.transform.position, transform.position);
            if (d > PANIC_RADIUS) continue;
            if (other._threat == null) other._threatPos = _threatPos;
            other._panicAt = Mathf.Min(other._panicAt, Time.time + 0.15f + d * 0.06f + Random.Range(0f, 0.25f));
        }
    }

    private void UpdateFlee() {
        CurrentState = VillagerStates.Running;
        bool safe = Time.time - _lastThreatTime > CALM_DOWN_TIME && Time.time >= _panicUntil;
        bool arrived = IsStopped();
        if (safe && (arrived || Time.time - _lastThreatTime > CALM_DOWN_TIME * 2f)) {
            StartRecovering();
            return;
        }
        if (arrived || IsStuck) {
            ChooseFleeGoal();
        }
        else if (Time.time >= _nextFleeThink) {
            // Sticks with the escape route unless it has become clearly worse.
            _nextFleeThink = Time.time + Random.Range(0.25f, 0.4f);
            if (DangerAt(_fleeGoal) > _fleeGoalDanger + 2f || RouteBlocked()) ChooseFleeGoal();
        }
    }

    private void StartRecovering() {
        Enter(Activity.Recover, Random.Range(1.5f, 3.5f));
        StandStill();
        if (Random.value < 0.6f) Gesture("Fear", _activityEnds - Time.time);
    }

    private void UpdateRecover() {
        StandStill();
        Face(_threatPos, 200f);
        if (Time.time < _activityEnds) return;
        StopGesture();
        StartStroll();
    }

    private bool RouteBlocked() {
        Vector3 toGoal = _fleeGoal - transform.position;
        toGoal.y = 0f;
        float length = toGoal.magnitude;
        if (length < 0.5f) return false;
        toGoal /= length;
        foreach (Infected inf in Infected.AllInfected) {
            Vector3 d = inf.transform.position - transform.position;
            d.y = 0f;
            float along = Vector3.Dot(d, toGoal);
            if (along > 0f && along < Mathf.Min(length, 6f) && (d - toGoal * along).sqrMagnitude < 6f) return true;
        }
        return false;
    }

    private static float DangerAt(Vector3 point) {
        float danger = 0f;
        foreach (Infected inf in Infected.AllInfected) {
            float d = Vector3.Distance(point, inf.transform.position + inf.Velocity * 0.6f);
            if (d < 8f) danger += 8f - d;
        }
        return danger;
    }

    private Vector3 AwayFromThreats() {
        Vector3 away = Vector3.zero;
        foreach (Infected inf in Infected.AllInfected) {
            Vector3 d = transform.position - (inf.transform.position + inf.Velocity * 0.4f);
            d.y = 0f;
            float dist = d.magnitude;
            if (dist > 9f || dist < 0.01f) continue;
            away += d / (dist * dist);
        }
        if (away.sqrMagnitude < 0.0001f) away = transform.position - _threatPos;
        away.y = 0f;
        return away.sqrMagnitude < 0.0001f ? transform.forward : away.normalized;
    }

    private void ChooseFleeGoal() {
        Vector3 origin = transform.position;
        Vector3 away = AwayFromThreats();
        Vector3 heading = Velocity.sqrMagnitude > 1f ? Velocity.normalized : Vector3.zero;
        float baseAngle = Mathf.Atan2(away.z, away.x);
        float bestScore = float.MinValue;
        Vector3 best = origin;
        Vector3 toPlayer = Vector3.zero;
        if (Player.Exists && RunProgress.Instance.Has(Relic.TownCrier)) {
            toPlayer = Player.Instance.transform.position - origin;
            toPlayer.y = 0f;
            toPlayer = toPlayer.magnitude <= CRIER_RADIUS ? toPlayer.normalized : Vector3.zero;
        }
        for (int i = -5; i <= 5; i++) {
            float a = baseAngle + i * (Mathf.PI / 7f);
            Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Vector3 end = origin + dir * Random.Range(6.5f, 9.5f);
            if (NavMesh.Raycast(origin, end, out NavMeshHit block, NavMesh.AllAreas)) end = block.position;
            float reach = Vector3.Distance(origin, end);
            if (reach < 1.5f) continue;

            float score = Vector3.Dot(dir, away) * 4f + reach * 0.9f - DangerAt(end) * 0.8f;
            score += Vector3.Dot(dir, heading) * 1.2f + Vector3.Dot(dir, toPlayer) * 5f;
            if (!ClearLine(_threatPos, end)) score += 1.8f;
            if (IsDeadEnd(end)) score -= 3f;
            if (Player.Exists && Vector3.Distance(Player.Instance.transform.position, end) < 6f) score += 1f;
            if (score > bestScore) {
                bestScore = score;
                best = end;
            }
        }
        if (bestScore > float.MinValue) {
            _fleeGoal = best;
            _fleeGoalDanger = DangerAt(best);
            SetDestination(best);
        }
        else {
            _fleeGoal = origin + away * 6f;
            _fleeGoalDanger = DangerAt(_fleeGoal);
            FleeFrom(origin - away);
        }
        _nextFleeThink = Time.time + 0.3f;
    }

    private static bool IsDeadEnd(Vector3 point) {
        int open = 0;
        for (int i = 0; i < 4; i++) {
            Vector3 probe = point + Quaternion.Euler(0f, i * 90f + 45f, 0f) * Vector3.forward * 3f;
            if (!NavMesh.Raycast(point, probe, out _, NavMesh.AllAreas)) open++;
        }
        return open <= 1;
    }

    #endregion

    private static string Pick(string[] list) => list[Random.Range(0, list.Length)];

    public void AddInfection(float amount) {
        if (!CanBeInfected || InsideHospital()) {
            return;
        }
        float multiplier = PlayerStats.Instance != null ? PlayerStats.Instance.Get(StatType.VillagerInfectionMultiplier) : 1f;
        InfectionProgress += amount * multiplier * CharacterPassives.VillagerInfection(transform.position);
        _lastInfectedTime = Time.time;
        if (InfectionProgress >= 1f) {
            BecomeInfected();
        }
    }

    private bool InsideHospital() {
        return Player.Exists && Player.Instance.HospitalOpen
            && Cures.FlatSqrDistance(Player.Instance.transform.position, transform.position) <= Player.HOSPITAL_RADIUS * Player.HOSPITAL_RADIUS;
    }

    public void GrantImmunity(float duration) {
        _immuneUntil = Time.time + duration;
        InfectionProgress = 0f;
    }

    // Freshly cured: takes a moment to come round before getting on with the day.
    public void ComeRound() {
        _hasLookAt = false;
        if (RunProgress.Instance.BuffStacks(Blessing.BedsideManner) > 0) _boostedUntil = Time.time + BEDSIDE_TIME;
        Enter(Activity.Idle, Random.Range(1f, 1.8f));
        _nextGesture = Time.time + 4f;
        Gesture(Random.value < 0.5f ? "HeadShake" : "Cheer", 1.6f);
    }

    public Infected BecomeInfected() {
        if (_turned) {
            return null;
        }
        _turned = true;
        GameFX.Play(l => l.VillagerInfected, transform.position + Vector3.up);
        GameObject prefab = _infectedNPCPrefab != null ? _infectedNPCPrefab : VillagePrefabs.InfectedPrefab;
        Villager v = ReplaceWith(prefab);
        if (v is Infected infected) infected.BeginTurning();
        GameEvents.RaiseVillagerInfected(v);
        return v as Infected;
    }
}
