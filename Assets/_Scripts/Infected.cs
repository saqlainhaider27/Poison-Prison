using System.Collections.Generic;
using UnityEngine;

public enum InfectedVariant {
    Normal,
    Runner,
    Brute,
}

public class Infected : Villager {
    public static readonly List<Infected> AllInfected = new List<Infected>();

    [Header("Senses")]
    [SerializeField] private float _searchRadius = 14f;
    [SerializeField] private float _sightRadius = 16f;
    [SerializeField] private float _viewAngle = 140f;
    [SerializeField] private float _forgetPlayerAfter = 3f;
    [SerializeField] private LayerMask _searchLayer;
    [Header("Infection")]
    [SerializeField] private float _infectRange = 2f;
    [SerializeField] private float _villagerInfectTime = 1f;
    [SerializeField] private float _playerInfectTime = 4f;

    private static readonly Vector3 EYE_OFFSET = new Vector3(0f, 1.5f, 0f);
    private const float WANDER_DELAY = 4f;

    private float _lastSawPlayerTime = -100f;
    private Vector3 _lastKnownPlayerPos;
    private float _nextRepath;
    private float _nextWander;
    private IInfectable _currentTarget;

    private float _variantSpeed = 1f;
    private float _variantRange = 1f;
    private Renderer _aura;
    private GameObject _auraFx;
    private Renderer[] _bodyRenderers;
    private Material _glowMat;

    public bool IsChasingPlayer { get; private set; }
    public InfectedVariant Variant { get; private set; } = InfectedVariant.Normal;
    public int CureHitsRemaining { get; private set; } = 1;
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
    public float InfectRange => _infectRange * _variantRange;

    public static float DifficultySpeed = 1f;
    public static float DifficultyInfection = 1f;
    public static float DifficultySight = 0f;
    public static float HearingRadius = 0f;

    protected override float SpeedMultiplier {
        get {
            float mult = DifficultySpeed * _variantSpeed;
            if (PlayerStats.Instance != null) {
                mult *= PlayerStats.Instance.Get(StatType.InfectedSpeedMultiplier);
            }
            return mult;
        }
    }

    protected override void Awake() {
        base.Awake();
        _searchRadius = Mathf.Max(_searchRadius, 60f);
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
            default: return new Color(0.45f, 1f, 0.15f);
        }
    }

    public void SetVariant(InfectedVariant variant) {
        Variant = variant;
        switch (variant) {
            case InfectedVariant.Runner:
                _variantSpeed = 1.35f;
                _variantRange = 0.85f;
                CureHitsRemaining = 1;
                transform.localScale = Vector3.one * 0.92f;
                break;
            case InfectedVariant.Brute:
                _variantSpeed = 0.8f;
                _variantRange = 1.5f;
                CureHitsRemaining = 2;
                transform.localScale = Vector3.one * 1.3f;
                break;
            default:
                _variantSpeed = 1f;
                _variantRange = 1f;
                CureHitsRemaining = 1;
                transform.localScale = Vector3.one;
                break;
        }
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
        if (IsStunned) {
            return;
        }

        Player player = Player.Exists ? Player.Instance : null;
        bool playerTargetable = player != null && player.CanBeInfected;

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

        if (Time.time >= _nextThink || _targetVillager == null || !_targetVillager.CanBeInfected) {
            _nextThink = Time.time + 0.3f;
            _targetVillager = IsPatientZero ? PickClusterTarget() : PickVillagerTarget();
        }

        float villagerDist = _targetVillager != null ? Vector3.Distance(_targetVillager.transform.position, transform.position) : float.MaxValue;
        bool villagerFirst = _targetVillager != null && (IsPatientZero || villagerDist < InfectRange * 1.6f);

        IsChasingPlayer = false;
        if (villagerFirst) {
            _currentTarget = _targetVillager;
            Chase(Lead(_targetVillager.transform.position, _targetVillager.Velocity, 0.5f));
        }
        else if (tracking) {
            IsChasingPlayer = true;
            _currentTarget = player;
            bool fresh = Time.time - _lastSawPlayerTime < 0.3f;
            Chase(fresh ? Lead(player.transform.position, PlayerVelocity(player), 0.6f) : _lastKnownPlayerPos);
        }
        else if (searching) {
            IsChasingPlayer = true;
            Search();
        }
        else if (_targetVillager != null) {
            _currentTarget = _targetVillager;
            Chase(Lead(_targetVillager.transform.position, _targetVillager.Velocity, 0.5f));
        }
        else if (playerTargetable) {
            IsChasingPlayer = true;
            _currentTarget = player;
            Chase(player.transform.position);
        }
        else {
            Wander();
        }

        TryInfectInRange(player);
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
            if (d > _searchRadius) continue;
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

    private Uninfected PickClusterTarget() {
        Uninfected best = null;
        float bestScore = float.MinValue;
        Vector3 playerPos = Player.Exists ? Player.Instance.transform.position : new Vector3(9999f, 0f, 9999f);
        foreach (Uninfected v in Uninfected.AllHealthy) {
            if (!v.CanBeInfected) continue;
            int neighbours = 0;
            foreach (Uninfected n in Uninfected.AllHealthy) {
                if (n != v && (n.transform.position - v.transform.position).sqrMagnitude < 25f) neighbours++;
            }
            float d = Vector3.Distance(v.transform.position, transform.position);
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
        if (Time.time >= _nextRepath) {
            SetDestination(position);
            _nextRepath = Time.time + 0.15f;
        }
        CurrentState = VillagerStates.Running;
    }

    private void Wander() {
        if (Time.time >= _nextWander) {
            SetRandomDestination();
            _nextWander = Time.time + WANDER_DELAY;
        }
        CurrentState = IsStopped() ? VillagerStates.Idle : VillagerStates.Walking;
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
        Vector3 eye = transform.position + EYE_OFFSET;
        Vector3 target = player.transform.position + Vector3.up * 1.2f;
        int mask = ~LayerMask.GetMask("Player", "Villager", "Ignore Raycast", "UI", "TransparentFX");
        return !Physics.Linecast(eye, target, mask, QueryTriggerInteraction.Ignore);
    }

    public bool IsCured { get; private set; }

    public bool Cure(bool fromChain = false) {
        if (IsCured) {
            return false;
        }
        if (IsPatientZero) {
            Stun(1.5f);
            FloatingText.Spawn("Immune!", transform.position + Vector3.up * 2.4f, PatientZeroColor, 1f, 24);
            return false;
        }
        CureHitsRemaining--;
        if (CureHitsRemaining > 0) {
            GameFX.Play(l => l.BruteWeakened, transform.position + Vector3.up);
            Stun(0.8f);
            GameEvents.RaiseInfectedWeakened(transform.position);
            return false;
        }
        IsCured = true;
        Vector3 pos = transform.position;
        GameFX.Play(l => l.CureBurst, pos);
        InfectedVariant variant = Variant;
        Villager v = ReplaceWith(VillagePrefabs.UninfectedPrefab);
        if (v is Uninfected healthy && PlayerStats.Instance != null) {
            float vaccine = PlayerStats.Instance.Get(StatType.VaccineDuration);
            healthy.GrantImmunity(Mathf.Max(1.5f, vaccine));
        }
        GameEvents.RaiseVillagerCured(pos, fromChain, variant);
        return true;
    }
}
