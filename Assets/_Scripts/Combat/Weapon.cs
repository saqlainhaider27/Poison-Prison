using UnityEngine;

// One carried weapon. It aims and fires by itself whenever something is in range.
public abstract class Weapon {
    private const float CARRY_DISTANCE = 0.95f;
    private const float CARRY_HEIGHT = 1.25f;
    private const float ECHO_DELAY = 0.18f;
    private const int GAUGE_ATTACKS = 8;
    private const float BARBER_RANGE = 0.6f;
    private const float SPECIALIST_BONUS = 0.25f;

    public WeaponItem Item { get; private set; }
    public WeaponDef Def => Item.Def;
    public float CooldownFraction => _interval <= 0f ? 0f : Mathf.Clamp01(_cooldown / _interval);

    protected Transform Owner { get; private set; }
    protected int Slot { get; private set; }
    protected int CopyIndex { get; private set; }
    protected int Copies { get; private set; }
    protected Transform Model { get; private set; }

    protected float Range {
        get {
            float range = Def.Range * PlayerStats.Instance.Get(StatType.Range);
            if (Def.Family == WeaponFamily.Touch) range += BARBER_RANGE * RunProgress.Instance.RelicCount(Relic.BarbersPole);
            return range;
        }
    }
    protected float Cure {
        get {
            int specialist = RunProgress.Instance.BuffStacks(Blessing.Specialist);
            bool favoured = specialist > 0 && Loadout.Instance.TopFamily() == Def.Family;
            return Item.Cure * (favoured ? 1f + SPECIALIST_BONUS * specialist : 1f);
        }
    }
    protected bool AttacksTwice => (Slot == 0 || Slot == Loadout.MAX_WEAPONS - 1) && RunProgress.Instance.Has(Relic.Ambidexterity);
    protected float Contact => Def.Contact * PlayerStats.Instance.Get(StatType.ContactArea) * Characters.FamilyArea(Def.Family);
    protected float Interval => Item.Cooldown / (PlayerStats.Instance.Get(StatType.AttackSpeed) * Characters.FamilyHaste(Def.Family) * CharacterPassives.Haste);
    protected Vector3 CarryPoint { get; private set; }

    private float _cooldown;
    private float _interval;
    private float _echo;
    private int _attacks;
    private int _slotCount;

    public void Equip(WeaponItem item, Transform owner, int slot, int slotCount, int copyIndex, int copies) {
        Item = item;
        Owner = owner;
        Slot = slot;
        _slotCount = Mathf.Max(1, slotCount);
        CopyIndex = copyIndex;
        Copies = Mathf.Max(1, copies);
        _interval = item.Cooldown;
        // Staggered so weapons bought together do not all fire on the same frame.
        _cooldown = item.Cooldown * 0.2f * slot;
        CarryPoint = owner.position + Vector3.up * CARRY_HEIGHT;
        GameObject model = CreateModel();
        if (model != null) {
            model.name = "Weapon_" + Def.Id;
            foreach (Collider c in model.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            Model = model.transform;
            Model.position = CarryPoint;
        }
        OnEquipped();
    }

    public void Tick(float dt) {
        _cooldown = Mathf.Max(0f, _cooldown - dt);
        if (_echo > 0f) {
            _echo -= dt;
            if (_echo <= 0f) TryFire();
        }
        if (_cooldown > 0f || !TryFire()) return;
        _interval = Interval;
        _cooldown = RepeatsForFree() ? 0f : _interval;
        if (AttacksTwice) _echo = ECHO_DELAY;
    }

    public void CutCooldown(float seconds) {
        _cooldown = Mathf.Max(0f, _cooldown - seconds);
    }

    // Pressure Gauge: counts attacks and lets every eighth one skip its cooldown.
    protected bool RepeatsForFree() {
        if (!RunProgress.Instance.Has(Relic.PressureGauge)) return false;
        _attacks++;
        return _attacks % GAUGE_ATTACKS == 0;
    }

    public void Animate(float dt) {
        float angle = (Slot + 0.5f) / _slotCount * Mathf.PI * 2f;
        float bob = Mathf.Sin(Time.time * 2.4f + Slot * 1.7f) * 0.06f;
        Vector3 rest = Owner.position + new Vector3(Mathf.Cos(angle) * CARRY_DISTANCE, CARRY_HEIGHT + bob, Mathf.Sin(angle) * CARRY_DISTANCE);
        CarryPoint = Vector3.Lerp(CarryPoint, rest, 1f - Mathf.Exp(-14f * dt));
        OnAnimate(dt);
    }

    public virtual void SetVisible(bool on) {
        if (Model != null) Model.gameObject.SetActive(on);
    }

    public virtual void Dispose() {
        if (Model != null) Object.Destroy(Model.gameObject);
    }

    protected virtual GameObject CreateModel() => null;
    protected virtual void OnEquipped() { }
    protected virtual void OnAnimate(float dt) {
        if (Model != null) Model.position = CarryPoint;
    }
    protected abstract bool TryFire();

    protected static GameObject Spawn(GameObject prefab, float scale) {
        if (prefab == null) return null;
        GameObject holder = new GameObject();
        GameObject visual = Object.Instantiate(prefab, holder.transform);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localScale = prefab.transform.localScale * scale;
        return holder;
    }

    public static Renderer CreateGroundRing(string name, Color color, float fill, float dashes) {
        GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = name;
        Object.Destroy(disc.GetComponent<Collider>());
        Renderer r = disc.GetComponent<Renderer>();
        if (!FXMaterials.Ring(r, color, fill, dashes, 0.3f, 0.05f, 0.35f, 0.4f)) VisualUtil.SetColor(disc, new Color(color.r, color.g, color.b, 0.2f), 0f, transparent: true);
        return r;
    }

    public static void PlaceRing(Renderer ring, Vector3 position, float radius) {
        ring.transform.position = position + Vector3.up * 0.06f;
        ring.transform.localScale = new Vector3(radius * 2f, 0.01f, radius * 2f);
    }

    public static void DestroyRing(Renderer ring) {
        if (ring == null) return;
        Object.Destroy(ring.sharedMaterial);
        Object.Destroy(ring.gameObject);
    }
}
