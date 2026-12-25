using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;

public enum PickupKind {
    Coins,
    Potion,
    Heart,
    RandomBuff,
    Consumable,
    Crate,
}

public class Pickup : MonoBehaviour {
    public static readonly List<Pickup> All = new List<Pickup>();

    private const float LIFETIME = 22f;
    private const float CRATE_LIFETIME = 30f;
    private const float COLLECT_DISTANCE = 1.0f;
    private const float GRAVITY = 22f;

    public PickupKind Kind { get; private set; }
    public int Amount { get; private set; }

    private Transform _visual;
    private bool _spinning;
    private bool _hovering;
    private Renderer _marker;
    private float _spawnTime;
    private Vector3 _velocity;
    private bool _grounded;
    private float _groundY;
    private float _homeDelay;
    private bool _homing;
    private bool _landed;
    private float _homeSpeed;

    private static float _coinStreak;
    private static float _lastCoinTime;

    public static Pickup Spawn(PickupKind kind, Vector3 position, int amount = 1) {
        return Spawn(kind, position, amount, Vector3.zero);
    }

    public static Pickup Spawn(PickupKind kind, Vector3 position, int amount, Vector3 velocity) {
        GameObject root = new GameObject($"Pickup_{kind}");
        root.transform.position = position;

        PrimitiveType shape;
        Color color;
        Vector3 scale;
        switch (kind) {
            case PickupKind.Coins:      shape = PrimitiveType.Cylinder; color = new Color(1f, 0.82f, 0.2f); scale = new Vector3(0.38f, 0.04f, 0.38f); break;
            case PickupKind.Potion:     shape = PrimitiveType.Sphere;   color = new Color(1f, 0.55f, 0.15f);  scale = Vector3.one * 0.5f; break;
            case PickupKind.Heart:      shape = PrimitiveType.Cube;     color = new Color(1f, 0.25f, 0.3f); scale = Vector3.one * 0.42f; break;
            case PickupKind.Consumable: shape = PrimitiveType.Capsule;  color = new Color(0.45f, 0.7f, 1f); scale = Vector3.one * 0.38f; break;
            case PickupKind.Crate:      shape = PrimitiveType.Cube;     color = new Color(0.55f, 0.35f, 0.18f); scale = Vector3.one * 0.9f; break;
            default:                    shape = PrimitiveType.Cube;     color = new Color(0.8f, 0.45f, 1f); scale = Vector3.one * 0.45f; break;
        }

        GameObject visual = GameFX.Visual(l => VisualPrefab(l, kind), root.transform);
        bool custom = visual != null;
        if (!custom) {
            visual = GameObject.CreatePrimitive(shape);
            Object.Destroy(visual.GetComponent<Collider>());
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = scale;
            if (kind == PickupKind.Coins) {
                visual.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            VisualUtil.SetColor(visual, color, kind == PickupKind.Crate ? 0f : 2f);
        }

        if (kind == PickupKind.Crate && !custom) {
            GameObject band = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(band.GetComponent<Collider>());
            band.transform.SetParent(visual.transform, false);
            band.transform.localScale = new Vector3(1.04f, 0.22f, 1.04f);
            VisualUtil.SetColor(band, new Color(1f, 0.8f, 0.2f), 1.5f);
        }

        Pickup p = root.AddComponent<Pickup>();
        p.Kind = kind;
        p.Amount = amount;
        p._visual = visual.transform;
        p._spawnTime = Time.time;
        p._groundY = position.y;
        p._velocity = velocity;
        p._grounded = velocity == Vector3.zero;
        p._homeDelay = Random.Range(0.35f, 0.6f);

        if (kind != PickupKind.Coins) {
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(marker.GetComponent<Collider>());
            marker.transform.SetParent(root.transform, false);
            marker.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            float d = kind == PickupKind.Crate ? 2.2f : 1.2f;
            marker.transform.localScale = new Vector3(d, 0.01f, d);
            Color mc = kind == PickupKind.Crate ? new Color(1f, 0.8f, 0.2f, 0.35f) : new Color(color.r, color.g, color.b, 0.35f);
            Renderer markerRenderer = marker.GetComponent<Renderer>();
            Color ringColor = new Color(mc.r, mc.g, mc.b, 0.75f);
            if (!FXMaterials.Ring(markerRenderer, ringColor, 0.14f, kind == PickupKind.Crate ? 12f : 8f, 0f, 0.1f, 0.3f, 0.5f)) {
                VisualUtil.SetColor(marker, mc, 0f, transparent: true);
            }
            p._marker = marker.GetComponent<Renderer>();
        }

        if (kind == PickupKind.Crate) {
            p._visual.localPosition = Vector3.up * 18f;
        }
        return p;
    }

    private static GameObject VisualPrefab(GameFX lib, PickupKind kind) {
        switch (kind) {
            case PickupKind.Coins: return lib.CoinPickup;
            case PickupKind.Potion: return lib.PotionPickup;
            case PickupKind.Heart: return lib.HeartPickup;
            case PickupKind.Consumable: return lib.ConsumablePickup;
            case PickupKind.Crate: return lib.CratePickup;
            default: return lib.BuffPickup;
        }
    }

    public static void BurstCoins(Vector3 position, int totalValue) {
        if (totalValue <= 0) return;
        int coins = Mathf.Clamp(totalValue, 1, 12);
        int perCoin = Mathf.Max(1, totalValue / coins);
        int remainder = Mathf.Max(0, totalValue - perCoin * coins);
        for (int i = 0; i < coins; i++) {
            Vector2 dir = Random.insideUnitCircle.normalized * Random.Range(2f, 4.5f);
            Vector3 vel = new Vector3(dir.x, Random.Range(6f, 9f), dir.y);
            int value = perCoin + (i == 0 ? remainder : 0);
            Spawn(PickupKind.Coins, position + Vector3.up * 1.2f, value, vel);
        }
    }

    public static void Pop(PickupKind kind, Vector3 position, int amount = 1) {
        Vector2 dir = Random.insideUnitCircle.normalized * Random.Range(1.5f, 3f);
        Spawn(kind, position + Vector3.up * 1f, amount, new Vector3(dir.x, 7f, dir.y));
    }

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    private void Update() {
        float age = Time.time - _spawnTime;
        float lifetime = Kind == PickupKind.Crate ? CRATE_LIFETIME : LIFETIME;
        if (age > lifetime && !_homing) {
            Destroy(gameObject);
            return;
        }

        if (!_grounded && !_homing) {
            _velocity.y -= GRAVITY * Time.deltaTime;
            Vector3 pos = transform.position + _velocity * Time.deltaTime;
            if (pos.y <= _groundY && _velocity.y < 0f) {
                pos.y = _groundY;
                if (Mathf.Abs(_velocity.y) > 3f) {
                    _velocity = new Vector3(_velocity.x * 0.5f, -_velocity.y * 0.35f, _velocity.z * 0.5f);
                }
                else {
                    _grounded = true;
                }
            }
            transform.position = pos;
        }

        AnimateVisual(age, lifetime);

        if (!Player.Exists || Player.Instance.IsDead || !GameManager.IsPlaying) {
            return;
        }
        Vector3 target = Player.Instance.transform.position + Vector3.up * 1f;
        Vector3 toPlayer = target - transform.position;
        Vector3 flat = new Vector3(toPlayer.x, 0f, toPlayer.z);

        bool shouldHome = Kind == PickupKind.Coins
            ? age >= _homeDelay
            : Kind != PickupKind.Crate && _grounded && flat.magnitude <= PlayerStats.Instance.Get(StatType.PickupRadius);
        if (shouldHome && !_homing) {
            _homing = true;
            _homeSpeed = Kind == PickupKind.Coins ? 6f : 10f;
        }
        if (_homing) {
            _homeSpeed += 40f * Time.deltaTime;
            transform.position = Vector3.MoveTowards(transform.position, target, _homeSpeed * Time.deltaTime);
            toPlayer = target - transform.position;
            if (toPlayer.magnitude <= 0.4f) {
                Collect();
            }
            return;
        }

        bool landed = Kind != PickupKind.Crate || age > 0.8f;
        if (landed && flat.magnitude <= COLLECT_DISTANCE + (Kind == PickupKind.Crate ? 0.6f : 0f)) {
            Collect();
        }
    }

    private void AnimateVisual(float age, float lifetime) {
        if (_visual == null) return;
        if (!_spinning) {
            _spinning = true;
            float period = Kind == PickupKind.Crate ? 12f : Kind == PickupKind.Coins ? 0.67f : 2.4f;
            _visual.DOLocalRotate(new Vector3(0f, 360f, 0f), period, RotateMode.LocalAxisAdd)
                .SetEase(Ease.Linear).SetLoops(-1, LoopType.Incremental).SetUpdate(false).SetLink(_visual.gameObject);
            if (Kind == PickupKind.Crate) {
                _visual.localPosition = Vector3.up * 18f;
                _visual.DOLocalMoveY(0.45f, 0.8f).SetEase(Ease.InQuad).SetUpdate(false).SetLink(_visual.gameObject).OnComplete(Land);
            }
        }
        if (Kind != PickupKind.Crate && _grounded && !_hovering) {
            _hovering = true;
            _visual.localPosition = Vector3.up * 0.38f;
            _visual.DOLocalMoveY(0.62f, 0.78f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(false).SetLink(_visual.gameObject);
            _visual.DOPunchScale(Vector3.one * 0.35f, 0.35f, 6, 0.5f).SetUpdate(false).SetLink(_visual.gameObject);
        }
        bool blink = age > lifetime - 4f && Mathf.Repeat(age * 6f, 1f) < 0.35f;
        _visual.gameObject.SetActive(!blink);
        if (_marker != null) {
            _marker.enabled = _grounded || Kind == PickupKind.Crate;
        }
    }

    private void Land() {
        if (_landed) return;
        _landed = true;
        SplashEffect.Spawn(transform.position, 1.6f, new Color(0.8f, 0.65f, 0.4f, 0.5f));
        GameFX.Play(l => l.CrateLand, transform.position);
        SFX.Play(SFX.Splash, 0.4f, 0.6f);
        if (_visual != null) _visual.DOPunchScale(new Vector3(0.25f, -0.3f, 0.25f), 0.45f, 5, 0.6f).SetUpdate(false).SetLink(_visual.gameObject);
    }

    private void Collect() {
        Vector3 pos = transform.position;
        switch (Kind) {
            case PickupKind.Coins: {
                int gained = Wallet.Instance.Earn(Amount, pos);
                _coinStreak = Time.time - _lastCoinTime < 0.6f ? _coinStreak + 1f : 0f;
                _lastCoinTime = Time.time;
                SFX.Play(SFX.Coin, 0.45f, 1f + Mathf.Min(_coinStreak, 14f) * 0.05f);
                GameFX.Play(l => l.CoinCollect, Player.Instance.transform.position + Vector3.up * 1f);
                FloatingText.Spawn($"+{gained}", pos + Vector3.up * 0.8f, new Color(1f, 0.85f, 0.25f), 0.8f);
                break;
            }
            case PickupKind.Potion:
                if (Inventory.Instance.Add(ConsumableType.SplashPotion, Amount) == 0) {
                    int c = Wallet.Instance.Earn(5);
                    Announce($"Potions full: +{c} coins", new Color(1f, 0.85f, 0.3f), pos);
                }
                else {
                    Announce("+1 Splash Potion", new Color(1f, 0.65f, 0.3f), pos);
                }
                SFX.Play(SFX.PowerUp, 0.6f);
                break;
            case PickupKind.Heart:
                Player.Instance.Heal(1);
                GameFX.Play(l => l.HealCollect, Player.Instance.transform.position);
                Announce("+1 Heart", new Color(1f, 0.4f, 0.45f), pos);
                SFX.Play(SFX.PowerUp, 0.6f, 0.9f);
                break;
            case PickupKind.Consumable: {
                ConsumableType type = (ConsumableType)Random.Range((int)ConsumableType.Antidote, (int)ConsumableType.CalmingBell + 1);
                ConsumableDef def = ItemCatalog.GetConsumable(type);
                if (Inventory.Instance.Add(type, 1) == 0) {
                    Announce($"{def.Name} full: +{Wallet.Instance.Earn(8)} coins", def.Color, pos);
                }
                else {
                    Announce($"+1 {def.Name}", def.Color, pos);
                }
                SFX.Play(SFX.PowerUp, 0.6f);
                break;
            }
            case PickupKind.Crate:
                OpenCrate(pos);
                break;
            default: {
                TimedEffect effect = (TimedEffect)Random.Range(0, 4);
                float duration = effect == TimedEffect.Immunity ? 5f : 10f;
                PlayerStats.Instance.AddEffect(effect, duration);
                Announce($"{EffectName(effect)}! ({duration:0}s)", new Color(0.85f, 0.55f, 1f), pos);
                SFX.Play(SFX.PowerUp, 0.7f, 1.15f);
                break;
            }
        }
        if (Kind == PickupKind.Potion || Kind == PickupKind.Consumable || Kind == PickupKind.RandomBuff) {
            GameFX.Play(l => l.ItemCollect, Player.Instance.transform.position);
        }
        Destroy(gameObject);
    }

    private static void Announce(string message, Color color, Vector3 pos) {
        FloatingText.Spawn(message, pos + Vector3.up * 1.2f, color, 1.4f, 22);
        GameEvents.Toast(message, color);
    }

    private static void OpenCrate(Vector3 pos) {
        SplashEffect.Spawn(pos, 2.5f, new Color(1f, 0.8f, 0.2f, 0.5f));
        GameFX.Play(l => l.CrateOpen, pos);
        SFX.Play(SFX.Combo, 0.7f);
        BurstCoins(pos, Random.Range(8, 15) + GameManager.Instance.Waves.CurrentWave * 2);
        float r = Random.value;
        PickupKind bonus = r < 0.4f ? PickupKind.Potion : r < 0.75f ? PickupKind.RandomBuff : r < 0.93f ? PickupKind.Consumable : PickupKind.Heart;
        Pop(bonus, pos);
        if (Random.value < 0.35f) Pop(PickupKind.Potion, pos);
        FloatingText.Spawn("Supply crate!", pos + Vector3.up * 1.5f, new Color(1f, 0.85f, 0.3f), 1.2f, 24);
    }

    public static string EffectName(TimedEffect effect) {
        switch (effect) {
            case TimedEffect.SpeedBurst: return "Speed Burst";
            case TimedEffect.Immunity: return "Immunity";
            case TimedEffect.DoubleCoins: return "Double Coins";
            case TimedEffect.RapidFire: return "Rapid Fire";
            default: return effect.ToString();
        }
    }

    public static int CashOutCoins() {
        int total = 0;
        for (int i = All.Count - 1; i >= 0; i--) {
            Pickup p = All[i];
            if (p != null && p.Kind == PickupKind.Coins) {
                total += Wallet.Instance.Earn(p.Amount);
                Destroy(p.gameObject);
            }
        }
        return total;
    }

    public static void ClearAll() {
        for (int i = All.Count - 1; i >= 0; i--) {
            if (All[i] != null) Destroy(All[i].gameObject);
        }
    }
}
