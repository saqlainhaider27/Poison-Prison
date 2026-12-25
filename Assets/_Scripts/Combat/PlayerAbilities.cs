using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Player))]
public class PlayerAbilities : MonoBehaviour {
    private const float BELL_RADIUS = 12f;
    private const float BELL_STUN = 4f;

    private Player _player;
    private float _nextThrowTime;

    public float CooldownRemaining => Mathf.Max(0f, _nextThrowTime - Time.time);
    public float CooldownFraction {
        get {
            float cd = PlayerStats.Instance.Get(StatType.PotionCooldown);
            return cd <= 0f ? 0f : Mathf.Clamp01(CooldownRemaining / cd);
        }
    }

    private static readonly ConsumableType[] ItemSlots = {
        ConsumableType.Antidote, ConsumableType.SpeedTonic, ConsumableType.GarlicWard, ConsumableType.CalmingBell,
    };

    private AimIndicator _aimFx;

    private void Awake() {
        _player = GetComponent<Player>();
        TapZone.Tapped += OnScreenTapped;
    }

    private void OnDestroy() {
        TapZone.Tapped -= OnScreenTapped;
        if (_aimFx != null) Destroy(_aimFx.gameObject);
    }

    private bool CanAct => GameManager.IsPlaying && !_player.IsDead;

    private void OnScreenTapped(Vector2 screenPos) {
        if (CanAct) TryThrowPotion(ScreenAimPoint(screenPos));
    }

    private GameObject _speedFx;
    private GameObject _immunityFx;

    private void UpdateEffectVisuals() {
        bool playing = GameManager.IsPlaying && !_player.IsDead;
        ToggleFx(ref _speedFx, playing && PlayerStats.Instance.HasEffect(TimedEffect.SpeedBurst), l => l.SpeedTrail, Vector3.zero);
        ToggleFx(ref _immunityFx, playing && PlayerStats.Instance.HasEffect(TimedEffect.Immunity), l => l.ImmunityShield, new Vector3(0f, 1f, 0f));
    }

    private void ToggleFx(ref GameObject fx, bool on, System.Func<GameFX, GameObject> pick, Vector3 offset) {
        if (on && fx == null) {
            fx = GameFX.Attach(pick, transform, offset);
        }
        else if (!on && fx != null) {
            Destroy(fx);
            fx = null;
        }
    }

    private void Update() {
        UpdateEffectVisuals();
        if (!CanAct) {
            HideAim();
            return;
        }

        InputController input = InputController.Instance;
        Vector2 aim = input.GetAimVector();
        bool aiming = aim.sqrMagnitude > 0.04f;
        bool pointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        Vector3? preview = null;
        if (aiming) {
            preview = StickTarget(aim);
        }
        else if (TouchControls.Enabled) {
            if (TapZone.Held) preview = ScreenAimPoint(TapZone.ScreenPosition);
        }
        else if (Mouse.current != null && !pointerOverUI) {
            preview = ScreenAimPoint(Mouse.current.position.ReadValue());
        }
        if (preview.HasValue) {
            if (_aimFx == null) _aimFx = AimIndicator.Create();
            bool ready = Time.time >= _nextThrowTime && Inventory.Instance.Count(ConsumableType.SplashPotion) > 0;
            _aimFx.Show(transform.position, preview.Value, PlayerStats.Instance.Get(StatType.PotionRadius), ready);
        }
        else {
            HideAim();
        }

        if (input.IsAttackPressed()) {
            if (input.AttackCameFromMouse()) {
                if (!pointerOverUI) TryThrowPotion();
            }
            else {
                TryThrowPotion(aiming ? StickTarget(aim) : AutoAimPoint());
            }
        }

        for (int i = 0; i < ItemSlots.Length; i++) {
            if (input.IsItemPressed(i)) Use(ItemSlots[i]);
        }
    }

    private void HideAim() {
        if (_aimFx != null) _aimFx.Hide();
    }

    private Vector3 StickTarget(Vector2 aim) {
        float range = PlayerStats.Instance.Get(StatType.ThrowRange);
        float t = Mathf.InverseLerp(0.2f, 1f, aim.magnitude);
        float distance = Mathf.Lerp(Mathf.Min(2f, range), range, t);
        Vector3 dir = new Vector3(aim.x, 0f, aim.y).normalized;
        return GroundAt(transform.position + dir * distance);
    }

    private Vector3 GroundAt(Vector3 point) {
        int mask = GroundLayer.Mask;
        if (Physics.Raycast(point + Vector3.up * 60f, Vector3.down, out RaycastHit hit, 120f, mask, QueryTriggerInteraction.Ignore)) {
            return hit.point;
        }
        point.y = transform.position.y;
        return point;
    }

    private Vector3 AutoAimPoint() {
        float range = PlayerStats.Instance.Get(StatType.ThrowRange);
        float radius = PlayerStats.Instance.Get(StatType.PotionRadius);
        Vector3 origin = transform.position;
        Infected best = null;
        float bestScore = float.MinValue;
        foreach (Infected inf in Infected.AllInfected) {
            if (inf.IsPatientZero) continue;
            Vector3 offset = inf.transform.position - origin;
            offset.y = 0f;
            float d = offset.magnitude;
            if (d > range) continue;
            int near = 0;
            foreach (Infected other in Infected.AllInfected) {
                if (other.IsPatientZero) continue;
                if ((other.transform.position - inf.transform.position).sqrMagnitude <= radius * radius * 0.8f) near++;
            }
            float score = near * 3f - d * 0.15f + (inf.IsChasingPlayer ? 1f : 0f);
            if (score > bestScore) {
                bestScore = score;
                best = inf;
            }
        }
        if (best == null) {
            return GroundAt(origin + transform.forward * range * 0.6f);
        }
        return GroundAt(best.transform.position + best.Velocity * 0.35f);
    }

    public void TryThrowPotion() {
        TryThrowPotion(GetAimPoint());
    }

    public void TryThrowPotion(Vector3 target) {
        if (Time.time < _nextThrowTime) {
            return;
        }
        if (!Inventory.Instance.TryUse(ConsumableType.SplashPotion)) {
            GameEvents.Toast("Out of splash potions!", new Color(1f, 0.5f, 0.4f));
            _nextThrowTime = Time.time + 0.4f;
            return;
        }
        _nextThrowTime = Time.time + PlayerStats.Instance.Get(StatType.PotionCooldown);

        target = ClampToRange(target);
        Vector3 from = transform.position + Vector3.up * 1.5f;
        SplashPotion.Throw(from, target, PlayerStats.Instance.Get(StatType.PotionRadius));
        SFX.Play(SFX.Throw, 0.6f);

        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f) {
            transform.rotation = Quaternion.LookRotation(dir);
        }
    }

    private Vector3 GetAimPoint() {
        if (Mouse.current == null) {
            return ClampToRange(transform.position + transform.forward * PlayerStats.Instance.Get(StatType.ThrowRange) * 0.6f);
        }
        return ScreenAimPoint(Mouse.current.position.ReadValue());
    }

    private Vector3 ScreenAimPoint(Vector2 screenPos) {
        float range = PlayerStats.Instance.Get(StatType.ThrowRange);
        Vector3 origin = transform.position;
        Vector3 target = origin + transform.forward * range * 0.6f;

        Camera cam = Camera.main;
        if (cam != null) {
            Ray ray = cam.ScreenPointToRay(screenPos);
            int mask = GroundLayer.Mask;
            if (Physics.Raycast(ray, out RaycastHit hit, 1000f, mask, QueryTriggerInteraction.Ignore)) {
                target = hit.point;
            }
            else {
                Plane ground = new Plane(Vector3.up, origin);
                if (ground.Raycast(ray, out float enter)) {
                    target = ray.GetPoint(enter);
                }
            }
        }

        return ClampToRange(target);
    }

    private Vector3 ClampToRange(Vector3 target) {
        float range = PlayerStats.Instance.Get(StatType.ThrowRange);
        Vector3 origin = transform.position;
        Vector3 offset = target - origin;
        offset.y = 0f;
        if (offset.magnitude > range) {
            Vector3 clamped = origin + offset.normalized * range;
            clamped.y = target.y;
            target = clamped;
        }
        return target;
    }

    public void Use(ConsumableType type) {
        ConsumableDef def = ItemCatalog.GetConsumable(type);
        if (Inventory.Instance.Count(type) <= 0) {
            GameEvents.Toast($"No {def.Name} left", new Color(1f, 0.5f, 0.4f));
            return;
        }
        switch (type) {
            case ConsumableType.Antidote:
                if (_player.InfectionProgress <= 0.01f && _player.Health >= _player.MaxHealth) {
                    GameEvents.Toast("You're already healthy");
                    return;
                }
                _player.ClearInfection();
                _player.Heal(1);
                SFX.Play(SFX.Drink, 0.9f);
                break;
            case ConsumableType.SpeedTonic:
                PlayerStats.Instance.AddEffect(TimedEffect.SpeedBurst, 8f);
                SFX.Play(SFX.Drink, 0.7f, 1.1f);
                SFX.Play(SFX.Speed, 0.8f);
                break;
            case ConsumableType.GarlicWard:
                PlayerStats.Instance.AddEffect(TimedEffect.Immunity, 6f);
                SFX.Play(SFX.Ward, 0.9f);
                break;
            case ConsumableType.CalmingBell:
                SplashEffect.Spawn(transform.position, BELL_RADIUS, new Color(0.8f, 0.5f, 1f, 0.35f));
                GameFX.Play(l => l.CalmingBell, transform.position);
                SFX.Play(SFX.Bell, 1f);
                foreach (Infected inf in Infected.AllInfected) {
                    if ((inf.transform.position - transform.position).sqrMagnitude <= BELL_RADIUS * BELL_RADIUS) {
                        inf.Stun(BELL_STUN);
                    }
                }
                break;
            default:
                return;
        }
        Inventory.Instance.TryUse(type);
        GameEvents.Toast($"Used {def.Name}", def.Color);
    }
}
