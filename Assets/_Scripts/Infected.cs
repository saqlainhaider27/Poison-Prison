using System.Collections.Generic;
using UnityEngine;

public enum InfectedVariant {
    Normal,
    Runner,
    Brute,
    Crawler,
}

public class Infected : Villager {
    public static readonly List<Infected> AllInfected = new List<Infected>();

    [Header("Senses")]
    [SerializeField] private float _sightRadius = 16f;
    [SerializeField] private float _viewAngle = 140f;
    [SerializeField] private float _forgetPlayerAfter = 3f;
    [Header("Infection")]
    [SerializeField] private float _infectRange = 2f;
    [SerializeField] private float _villagerInfectTime = 1f;
    [SerializeField] private float _playerInfectTime = 4f;


    // Stops well inside its own reach; stopping at the edge left runners unable to touch a standing target.
    private const float STOP_FRACTION = 0.8f;
    private const float SMELL_RADIUS = 5f;
    private const float HEAR_FLEEING_RADIUS = 8f;
    private const float PREY_MEMORY = 3f;
    private const float PROWL_SPEED = 1.35f;
    private const float ZERO_PROWL_SPEED = 1.5f;
    private const float TURNING_TIME = 2.2f;
    private const float FLANK_WIDTH = 2.4f;
    private const float BASE_RESISTANCE = 10f;
    private const float ZERO_SLOW = 0.7f;
    private const float ZERO_SLOW_TIME = 1f;
    private const float PUSH_TIME = 0.2f;
    private const float LASTING_CURE_TIME = 2f;

    private float _lastSawPlayerTime = -100f;
    private Vector3 _lastKnownPlayerPos;
    private float _nextRepath;
    private float _prowlEnds;
    private float _sniffUntil;
    private bool _prowling;
    private float _turningUntil;
    private float _reactUntil;
    private Vector3 _preyPos;
    private float _preySeenTime = -100f;
    private int _flankSide;

    private float _variantSpeed = 1f;
    private float _variantRange = 1f;
    private Renderer _aura;
    private GameObject _auraFx;
    private Renderer[] _bodyRenderers;
    private Material _glowMat;

    public bool IsChasingPlayer { get; private set; }
    public InfectedVariant Variant { get; private set; } = InfectedVariant.Normal;
    public float Resistance { get; private set; } = BASE_RESISTANCE;
    public float MaxResistance { get; private set; } = BASE_RESISTANCE;
    public bool IsPatientZero { get; private set; }

    public static readonly Color PatientZeroColor = new Color(1f, 0.15f, 0.15f);

    public void MakePatientZero() {
        SetVariant(InfectedVariant.Normal);
        IsPatientZero = true;
        transform.localScale = Vector3.one * 1.15f;
        GameFX.Play(l => l.PatientZeroReveal, transform.position);
        GameObject zeroAura = GameFX.Attach(l => l.PatientZeroAura, transform, Vector3.zero);
        if (zeroAura != null && _auraFx != null) Destroy(_auraFx);
        UpdateAura();
    }

    // The newly infected stagger for a moment before they start hunting.
    public void BeginTurning() {
        _turningUntil = Time.time + TURNING_TIME;
        Gesture("Pain", TURNING_TIME);
    }

    public float InfectRange => _infectRange * _variantRange;

    public static float DifficultySpeed = 1f;
    public static float DifficultyInfection = 1f;
    public static float DifficultySight = 0f;
    public static float DifficultyResistance = 1f;
    public static float HearingRadius = 0f;

    protected override float SpeedMultiplier {
        get {
            float mult = DifficultySpeed * _variantSpeed;
            if (Time.time < _slowUntil) mult *= _slowFactor;
            if (_prowling) mult *= IsPatientZero ? ZERO_PROWL_SPEED : PROWL_SPEED;
            if (PlayerStats.Instance != null) {
                mult *= PlayerStats.Instance.Get(StatType.InfectedSpeedMultiplier);
            }
            return mult;
        }
    }

    protected override void Awake() {
        base.Awake();
        _flankSide = Random.Range(-1, 2);
        _agent.stoppingDistance = InfectRange * STOP_FRACTION;
        CreateAura();
        _auraFx = GameFX.Attach(l => l.InfectedAura, transform, Vector3.zero);
    }

    protected override void OnEnable() {
        base.OnEnable();
        AllInfected.Add(this);
    }
    protected override void OnDisable() {
        base.OnDisable();
        AllInfected.Remove(this);
    }

    public static Color VariantColor(InfectedVariant v) {
        switch (v) {
            case InfectedVariant.Runner: return new Color(1f, 0.55f, 0.1f);
            case InfectedVariant.Brute: return new Color(0.75f, 0.25f, 1f);
            case InfectedVariant.Crawler: return new Color(0.95f, 0.9f, 0.45f);
            default: return new Color(0.45f, 1f, 0.15f);
        }
    }

    public void SetVariant(InfectedVariant variant) {
        Variant = variant;
        float resistance = BASE_RESISTANCE;
        switch (variant) {
            case InfectedVariant.Runner:
                _variantSpeed = 1.35f;
                _variantRange = 0.85f;
                resistance = 8f;
                transform.localScale = Vector3.one * 0.92f;
                break;
            case InfectedVariant.Brute:
                _variantSpeed = 0.8f;
                _variantRange = 1.5f;
                resistance = 30f;
                transform.localScale = Vector3.one * 1.3f;
                break;
            case InfectedVariant.Crawler:
                _variantSpeed = 0.7f;
                _variantRange = 0.8f;
                resistance = 6f;
                transform.localScale = Vector3.one * 0.95f;
                break;
            default:
                _variantSpeed = 1f;
                _variantRange = 1f;
                transform.localScale = Vector3.one;
                break;
        }
        MaxResistance = Resistance = resistance * DifficultyResistance;
        _ambush = variant == InfectedVariant.Crawler ? Ambush.Seeking : Ambush.None;
        _ambushTimer = Time.time + TURNING_TIME + HIDE_SEEK_TIME;
        SetMovementStyle(variant == InfectedVariant.Crawler ? "CrouchWalk" : "Movement Tree");
        _agent.stoppingDistance = InfectRange * STOP_FRACTION;
        UpdateAura();
    }

    private void CreateAura() {
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "InfectedAura";
        Destroy(ring.GetComponent<Collider>());
        ring.layer = gameObject.layer;
        ring.transform.SetParent(transform, false);
        ring.transform.localPosition = new Vector3(0f, 0.03f, 0f);
        _aura = ring.GetComponent<Renderer>();
        UpdateAura();
    }

    private void UpdateAura() {
        if (_aura == null) return;
        float d = InfectRange * 2f / Mathf.Max(0.01f, transform.localScale.x);
        _aura.transform.localScale = new Vector3(d, 0.01f, d);
        Color c = IsPatientZero ? PatientZeroColor : VariantColor(Variant);
        c.a = IsPatientZero ? 0.4f : 0.28f;
        Color hdr = new Color(c.r, c.g, c.b, IsPatientZero ? 0.7f : 0.5f);
        if (!FXMaterials.Ring(_aura, hdr, IsPatientZero ? 0.3f : 0.18f, IsPatientZero ? 10f : 0f, 0.6f, 0.06f, 0.25f, 0.35f)) {
            VisualUtil.SetColor(_aura.gameObject, c, 0f, transparent: true);
        }
        UpdateGlow();
    }

    private void UpdateGlow() {
        if (_bodyRenderers == null) {
            var list = new System.Collections.Generic.List<Renderer>();
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) {
                if (r == _aura) continue;
                if (r is SkinnedMeshRenderer || r is MeshRenderer) list.Add(r);
            }
            _bodyRenderers = list.ToArray();
        }
        Color gc = IsPatientZero ? PatientZeroColor : VariantColor(Variant);
        Material glow = FXMaterials.Glow(gc, IsPatientZero ? 0.7f : 0.35f);
        if (glow == null) return;
        FXMaterials.SetGlow(_bodyRenderers, glow, _glowMat);
        _glowMat = glow;
    }

    private void Update() {
        _prowling = false;
        TickPush();
        if (IsStunned) {
            if (_ambush != Ambush.None) EndAmbush();
            return;
        }
        if (Time.time < _turningUntil) {
            IsChasingPlayer = false;
            StandStill();
            return;
        }
        TickMovement();

        Player player = Player.Exists ? Player.Instance : null;
        bool playerTargetable = player != null && player.CanBeInfected;

        if (_ambush != Ambush.None) {
            TickAmbush(player);
            return;
        }

        if (Time.time < _dodgeUntil) {
            CurrentState = VillagerStates.Running;
            TryInfectInRange(player);
            return;
        }

        if (playerTargetable && (CanSeePlayer(player) || CanHearPlayer(player))) {
            SpotPlayer(player.transform.position, true);
        }
        bool tracking = playerTargetable && Time.time - _lastSawPlayerTime < _forgetPlayerAfter;
        bool searching = playerTargetable && !tracking && Time.time - _lastSawPlayerTime < _forgetPlayerAfter + SEARCH_DURATION;

        ThinkAboutVillagers();

        float villagerDist = _targetVillager != null ? Vector3.Distance(_targetVillager.transform.position, transform.position) : float.MaxValue;
        bool villagerFirst = _targetVillager != null && (IsPatientZero || villagerDist < InfectRange * 1.6f);

        IsChasingPlayer = false;
        if (Time.time < _reactUntil) {
            // Locks eyes with the prey for a beat before charging.
            IsChasingPlayer = tracking && !villagerFirst;
            StandStill();
            Face(IsChasingPlayer ? _lastKnownPlayerPos : _preyPos, 420f);
        }
        else if (villagerFirst) {
            ChaseVillager();
        }
        else if (tracking) {
            IsChasingPlayer = true;
            bool fresh = Time.time - _lastSawPlayerTime < 0.3f;
            Chase(fresh ? Flank(Lead(player.transform.position, PlayerVelocity(player), 0.6f)) : _lastKnownPlayerPos);
        }
        else if (searching) {
            IsChasingPlayer = true;
            Search();
        }
        else if (_targetVillager != null) {
            ChaseVillager();
        }
        else if (Time.time - _preySeenTime < PREY_MEMORY && !IsNear(_preyPos)) {
            Chase(_preyPos);
        }
        else if (Uninfected.AllHealthy.Count > 0 || !playerTargetable) {
            Prowl();
        }
        else {
            IsChasingPlayer = true;
            Chase(player.transform.position);
        }

        TryInfectInRange(player);
    }

    private bool IsNear(Vector3 point) => (point - transform.position).sqrMagnitude < 4f;

    private void ThinkAboutVillagers() {
        if (Time.time < _nextThink && _targetVillager != null && _targetVillager.CanBeInfected) return;
        if (Time.time < _nextThink && _targetVillager == null) return;
        _nextThink = Time.time + Random.Range(0.22f, 0.35f);

        bool wasHunting = _targetVillager != null || IsChasingPlayer || Time.time - _preySeenTime < PREY_MEMORY;
        _targetVillager = IsPatientZero ? PickClusterTarget() : PickVillagerTarget();
        if (_targetVillager == null) return;

        _preyPos = _targetVillager.transform.position;
        _preySeenTime = Time.time;
        if (!wasHunting && !IsNear(_preyPos)) {
            _reactUntil = Time.time + Random.Range(0.15f, 0.35f);
        }
    }

    private void ChaseVillager() {
        Chase(Lead(_targetVillager.transform.position, _targetVillager.Velocity, 0.5f));
    }

    // Sees what is in front of it, smells what is close, and hears people running and screaming.
    private bool Senses(Uninfected v, float distance) {
        if (distance < SMELL_RADIUS) return true;
        if (v.IsFleeing && distance < HEAR_FLEEING_RADIUS) return true;
        return CanSee(v.transform.position, _sightRadius, v == _targetVillager ? 300f : _viewAngle);
    }

    // Each hunter keeps to its own side, so a pack spreads around the player instead of queueing up behind.
    private Vector3 Flank(Vector3 target) {
        Vector3 to = target - transform.position;
        to.y = 0f;
        float distance = to.magnitude;
        if (_flankSide == 0 || distance < 4f) return target;
        Vector3 side = Vector3.Cross(Vector3.up, to / distance) * (_flankSide * Mathf.Min(FLANK_WIDTH, (distance - 3f) * 0.5f));
        return UnityEngine.AI.NavMesh.SamplePosition(target + side, out UnityEngine.AI.NavMeshHit hit, 1f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : target;
    }

    private const float SEARCH_DURATION = 4f;
    private const float ALERT_RADIUS = 10f;

    private float _nextThink;
    private float _nextSearchPoint;
    private float _dodgeUntil;
    private Uninfected _targetVillager;

    public static void WarnPotion(Vector3 landing, float radius) {
        foreach (Infected inf in AllInfected) {
            inf.ConsiderDodge(landing, radius);
        }
    }

    private void ConsiderDodge(Vector3 landing, float radius) {
        if (IsChasingPlayer && Variant != InfectedVariant.Runner) return;
        Vector3 d = transform.position - landing;
        d.y = 0f;
        if (d.sqrMagnitude > (radius + 0.8f) * (radius + 0.8f)) return;
        float chance = Variant == InfectedVariant.Runner ? 0.4f : Variant == InfectedVariant.Brute ? 0f : 0.12f;
        if (Random.value > chance) return;
        _dodgeUntil = Time.time + 0.45f;
        FleeFrom(landing, radius + 2f);
    }

    private void SpotPlayer(Vector3 position, bool alertOthers) {
        bool fresh = Time.time - _lastSawPlayerTime > 1f;
        if (alertOthers && Time.time - _lastSawPlayerTime > _forgetPlayerAfter + SEARCH_DURATION && !IsNear(position)) {
            _reactUntil = Time.time + Random.Range(0.2f, 0.4f);
        }
        _lastSawPlayerTime = Time.time;
        _lastKnownPlayerPos = position;
        if (!alertOthers || !fresh) return;
        foreach (Infected other in AllInfected) {
            if (other == this || other.IsPatientZero) continue;
            if ((other.transform.position - transform.position).sqrMagnitude <= ALERT_RADIUS * ALERT_RADIUS) {
                other.SpotPlayer(position, false);
            }
        }
    }

    private float _slowUntil;
    private float _slowFactor = 1f;
    private float _nextImmuneText;
    private Vector3 _push;
    private float _pushUntil;

    public void Slow(float factor, float duration) {
        _slowFactor = Time.time < _slowUntil ? Mathf.Min(_slowFactor, factor) : factor;
        _slowUntil = Mathf.Max(_slowUntil, Time.time + duration);
    }

    public void Push(Vector3 direction, float distance) {
        if (Variant == InfectedVariant.Brute) return;
        direction.y = 0f;
        _push = direction.normalized * (distance / PUSH_TIME);
        _pushUntil = Time.time + PUSH_TIME;
    }

    private void TickPush() {
        if (Time.time < _pushUntil && _agent.isOnNavMesh) _agent.Move(_push * Time.deltaTime);
    }

    private enum Ambush { None, Seeking, Hidden, Rising, Lunging }

    private const float AMBUSH_RADIUS = 5f;
    private const float HIDE_SEEK_TIME = 5f;
    private const float HIDE_TIME = 20f;
    private const float RISE_TIME = 0.4f;
    private const float LUNGE_TIME = 0.6f;
    private const float LUNGE_SPEED = 10f;
    private const float LUNGE_ACCELERATION = 70f;

    private Ambush _ambush;
    private float _ambushTimer;
    private bool _hidingSpotPicked;
    private Vector3 _lungeTarget;

    // Crawlers creep to the edge of something solid, lie still without a circle, and lunge once at whoever comes close.
    private void TickAmbush(Player player) {
        IsChasingPlayer = false;
        switch (_ambush) {
            case Ambush.Seeking:
                if (!_hidingSpotPicked) {
                    _hidingSpotPicked = true;
                    SetDestination(PickHidingSpot());
                }
                CurrentState = VillagerStates.Walking;
                TryInfectInRange(player);
                if (IsStopped() || IsStuck || Time.time >= _ambushTimer) Hide();
                break;
            case Ambush.Hidden:
                StandStill();
                if (FindAmbushPrey(player, out Vector3 prey)) StartLunge(prey);
                else if (Time.time >= _ambushTimer) EndAmbush();
                break;
            case Ambush.Rising:
                StandStill();
                Face(_lungeTarget, 720f);
                if (Time.time >= _ambushTimer) {
                    if (FindAmbushPrey(player, out Vector3 latest)) _lungeTarget = latest;
                    _ambush = Ambush.Lunging;
                    _ambushTimer = Time.time + LUNGE_TIME;
                    SetDestination(_lungeTarget);
                }
                break;
            case Ambush.Lunging:
                CurrentState = VillagerStates.Running;
                _agent.speed = LUNGE_SPEED;
                _agent.acceleration = LUNGE_ACCELERATION;
                TryInfectInRange(player);
                if (Time.time >= _ambushTimer || IsStopped()) EndAmbush();
                break;
        }
    }

    private Vector3 PickHidingSpot() {
        for (int i = 0; i < 5; i++) {
            Vector2 r = Random.insideUnitCircle * 7f;
            Vector3 p = transform.position + new Vector3(r.x, 0f, r.y);
            if (UnityEngine.AI.NavMesh.FindClosestEdge(p, out UnityEngine.AI.NavMeshHit edge, UnityEngine.AI.NavMesh.AllAreas) && IsReachableGround(edge.position)) {
                return edge.position;
            }
        }
        return transform.position;
    }

    private void Hide() {
        _ambush = Ambush.Hidden;
        _ambushTimer = Time.time + HIDE_TIME;
        StandStill();
        Gesture("Lie", HIDE_TIME);
        ShowAura(false);
    }

    private bool FindAmbushPrey(Player player, out Vector3 position) {
        position = Vector3.zero;
        float best = AMBUSH_RADIUS * AMBUSH_RADIUS;
        bool found = false;
        if (player != null && player.CanBeInfected) Consider(player.transform.position, ref position, ref best, ref found);
        foreach (Uninfected v in Uninfected.AllHealthy) {
            if (v.CanBeInfected) Consider(v.transform.position, ref position, ref best, ref found);
        }
        return found;
    }

    private void Consider(Vector3 candidate, ref Vector3 position, ref float best, ref bool found) {
        float d = (candidate - transform.position).sqrMagnitude;
        if (d >= best || !ClearLine(transform.position, candidate)) return;
        best = d;
        position = candidate;
        found = true;
    }

    private void StartLunge(Vector3 target) {
        _ambush = Ambush.Rising;
        _ambushTimer = Time.time + RISE_TIME;
        _lungeTarget = target;
        StopGesture();
        ShowAura(true);
        SFX.Play(SFX.Warning, 0.35f, 1.5f);
    }

    private void EndAmbush() {
        _ambush = Ambush.None;
        StopGesture();
        ShowAura(true);
    }

    private void ShowAura(bool on) {
        if (_aura != null) _aura.enabled = on;
        if (_auraFx != null) _auraFx.SetActive(on);
    }

    private Vector3 Lead(Vector3 targetPos, Vector3 targetVelocity, float maxLead) {
        float distance = Vector3.Distance(targetPos, transform.position);
        if (distance < 2.5f) {
            return targetPos;
        }
        float mySpeed = Mathf.Max(1f, RUN_SPEED * SpeedMultiplier);
        float t = Mathf.Min(distance / mySpeed, maxLead);
        Vector3 predicted = targetPos + new Vector3(targetVelocity.x, 0f, targetVelocity.z) * t;
        if (UnityEngine.AI.NavMesh.SamplePosition(predicted, out UnityEngine.AI.NavMeshHit hit, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) {
            return hit.position;
        }
        return targetPos;
    }

    private static Vector3 PlayerVelocity(Player player) {
        CharacterController cc = player.GetComponent<CharacterController>();
        return cc != null ? cc.velocity : Vector3.zero;
    }

    private void Search() {
        if (Time.time >= _nextSearchPoint || IsStopped()) {
            _nextSearchPoint = Time.time + 1.2f;
            Vector2 r = Random.insideUnitCircle * 5f;
            Vector3 p = _lastKnownPlayerPos + new Vector3(r.x, 0f, r.y);
            if (UnityEngine.AI.NavMesh.SamplePosition(p, out UnityEngine.AI.NavMeshHit hit, 3f, UnityEngine.AI.NavMesh.AllAreas)) {
                SetDestination(hit.position);
            }
        }
        CurrentState = IsStopped() ? VillagerStates.Idle : VillagerStates.Running;
    }

    private Uninfected PickVillagerTarget() {
        Uninfected best = null;
        float bestScore = float.MaxValue;
        foreach (Uninfected v in Uninfected.AllHealthy) {
            if (!v.CanBeInfected) continue;
            float d = Vector3.Distance(v.transform.position, transform.position);
            if (!Senses(v, d)) continue;
            float score = d - v.InfectionProgress * 4f;
            foreach (Infected other in AllInfected) {
                if (other == this || other._targetVillager != v) continue;
                if (Vector3.Distance(other.transform.position, v.transform.position) < d) score += 2.5f;
            }
            if (v == _targetVillager) score -= 1.5f;
            if (score < bestScore) {
                bestScore = score;
                best = v;
            }
        }
        return best;
    }

    private Uninfected PickClusterTarget(bool sensedOnly = true) {
        Uninfected best = null;
        float bestScore = float.MinValue;
        Vector3 playerPos = Player.Exists ? Player.Instance.transform.position : new Vector3(9999f, 0f, 9999f);
        foreach (Uninfected v in Uninfected.AllHealthy) {
            if (!v.CanBeInfected) continue;
            float d = Vector3.Distance(v.transform.position, transform.position);
            if (sensedOnly && !Senses(v, d)) continue;
            int neighbours = 0;
            foreach (Uninfected n in Uninfected.AllHealthy) {
                if (n != v && (n.transform.position - v.transform.position).sqrMagnitude < 25f) neighbours++;
            }
            float nearPlayer = Vector3.Distance(v.transform.position, playerPos) < 5f ? 4f : 0f;
            float score = neighbours * 2f - d * 0.6f - nearPlayer;
            if (v == _targetVillager) score += 1.5f;
            if (score > bestScore) {
                bestScore = score;
                best = v;
            }
        }
        return best;
    }

    private void Chase(Vector3 position) {
        Vector3 to = position - transform.position;
        to.y = 0f;
        if (to.magnitude <= _agent.stoppingDistance) {
            StandStill();
            Face(position, 420f);
            return;
        }
        if (Time.time >= _nextRepath) {
            SetDestination(position);
            _nextRepath = Time.time + 0.15f;
        }
        CurrentState = VillagerStates.Running;
    }

    // Roams towards where people are likely to be, pausing to sniff the air, until it senses someone.
    private void Prowl() {
        _prowling = true;
        if (Time.time < _sniffUntil) {
            StandStill();
            return;
        }
        if (IsStopped() || IsStuck || Time.time >= _prowlEnds) {
            if (_prowlEnds > 0f && !IsStuck && Random.value < 0.4f) {
                _sniffUntil = Time.time + Random.Range(0.4f, 1f);
            }
            _prowlEnds = Time.time + Random.Range(2.5f, 4.5f);
            PickProwlGoal();
        }
        CurrentState = VillagerStates.Walking;
    }

    private void PickProwlGoal() {
        Uninfected lure = IsPatientZero ? PickClusterTarget(false) : NearestVillager();
        if (lure == null) {
            SetRandomDestination();
            return;
        }
        Vector2 r = Random.insideUnitCircle * 5f;
        Vector3 p = lure.transform.position + new Vector3(r.x, 0f, r.y);
        if (UnityEngine.AI.NavMesh.SamplePosition(p, out UnityEngine.AI.NavMeshHit hit, 3f, UnityEngine.AI.NavMesh.AllAreas) && IsReachableGround(hit.position)) {
            SetDestination(hit.position);
        }
        else {
            SetDestination(lure.transform.position);
        }
    }

    private Uninfected NearestVillager() {
        Uninfected best = null;
        float bestDist = float.MaxValue;
        foreach (Uninfected v in Uninfected.AllHealthy) {
            if (!v.CanBeInfected) continue;
            float d = (v.transform.position - transform.position).sqrMagnitude;
            if (d < bestDist) {
                bestDist = d;
                best = v;
            }
        }
        return best;
    }

    private void TryInfectInRange(Player player) {
        float range = InfectRange;
        float rangeSqr = range * range;
        float dt = Time.deltaTime * DifficultyInfection;

        if (player != null && player.CanBeInfected &&
            (player.transform.position - transform.position).sqrMagnitude <= rangeSqr) {
            player.AddInfection(dt / _playerInfectTime);
        }

        float villagerRange = range * 1.35f;
        float villagerRangeSqr = villagerRange * villagerRange;
        for (int i = Uninfected.AllHealthy.Count - 1; i >= 0; i--) {
            if (i >= Uninfected.AllHealthy.Count) {
                continue;
            }
            Uninfected v = Uninfected.AllHealthy[i];
            if (v != null && v.CanBeInfected &&
                (v.transform.position - transform.position).sqrMagnitude <= villagerRangeSqr) {
                v.AddInfection(dt / _villagerInfectTime);
            }
        }
    }

    private bool CanHearPlayer(Player player) {
        return HearingRadius > 0f &&
               (player.transform.position - transform.position).sqrMagnitude <= HearingRadius * HearingRadius;
    }

    private bool CanSeePlayer(Player player) {
        Vector3 toPlayer = player.transform.position - transform.position;
        float distance = toPlayer.magnitude;
        if (distance > _sightRadius + DifficultySight) {
            return false;
        }
        if (distance > InfectRange * 1.5f) {
            Vector3 flat = new Vector3(toPlayer.x, 0f, toPlayer.z);
            if (Vector3.Angle(transform.forward, flat) > _viewAngle * 0.5f && !IsChasingPlayer) {
                return false;
            }
        }
        return ClearLine(transform.position, player.transform.position);
    }

    public bool IsCured { get; private set; }

    // Lowers resistance. Returns true when it reaches zero and the villager is healthy again.
    public bool TakeCure(float amount, bool fromChain = false) {
        if (IsCured) {
            return false;
        }
        if (IsPatientZero) {
            Slow(ZERO_SLOW, ZERO_SLOW_TIME);
            if (Time.time >= _nextImmuneText) {
                _nextImmuneText = Time.time + 3f;
                FloatingText.Spawn("Immune!", transform.position + Vector3.up * 2.4f, PatientZeroColor, 1f, 24);
            }
            return false;
        }
        if (_ambush == Ambush.Hidden) StartLunge(Player.Exists ? Player.Instance.transform.position : transform.position);
        float before = Resistance;
        Resistance = Mathf.Max(0f, Resistance - amount);
        if (Resistance > 0.001f) {
            float half = MaxResistance * 0.5f;
            if (Variant == InfectedVariant.Brute && before > half && Resistance <= half) {
                GameFX.Play(l => l.BruteWeakened, transform.position + Vector3.up);
                GameEvents.RaiseInfectedWeakened(transform.position);
            }
            return false;
        }
        IsCured = true;
        Vector3 pos = transform.position;
        GameFX.Play(l => l.CureBurst, pos);
        InfectedVariant variant = Variant;
        Villager v = ReplaceWith(VillagePrefabs.UninfectedPrefab);
        if (v is Uninfected healthy && PlayerStats.Instance != null) {
            float vaccine = PlayerStats.Instance.Get(StatType.VaccineDuration);
            float lasting = Characters.Has(Passive.LastingCure) ? LASTING_CURE_TIME : 0f;
            healthy.GrantImmunity(Mathf.Max(1.5f, vaccine) + lasting);
        }
        (v as Uninfected)?.ComeRound();
        GameEvents.RaiseVillagerCured(pos, fromChain, variant);
        return true;
    }
}
