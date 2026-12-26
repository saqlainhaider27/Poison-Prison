using System.Collections.Generic;
using UnityEngine;

public class SplashPotionWeapon : Weapon {
    protected override GameObject CreateModel() => Spawn(GameFX.Library != null ? GameFX.Library.PotionModel : null, 1.5f);

    protected override bool TryFire() {
        Infected target = Cures.ThickestGroup(Owner.position, Range, Contact);
        if (target == null) return false;
        Vector3 landing = GroundLayer.Snap(target.transform.position + target.Velocity * 0.35f, Owner.position.y);
        SplashPotion.Throw(CarryPoint, landing, Contact, Cure);
        SFX.Play(SFX.Throw, 0.45f);
        return true;
    }
}

public class RevolverWeapon : Weapon {
    private const float RECOIL_TIME = 0.15f;
    private float _recoil;
    private Quaternion _aim = Quaternion.identity;

    protected override GameObject CreateModel() => Spawn(GameFX.Library != null ? GameFX.Library.RevolverModel : null, 1.6f);

    protected override bool TryFire() {
        Infected target = Cures.Nearest(Owner.position, Range, needsClearLine: true);
        if (target == null) return false;
        Vector3 aim = target.transform.position + Vector3.up * 1.1f - CarryPoint;
        _aim = Quaternion.LookRotation(aim);
        _recoil = RECOIL_TIME;
        DoseShot.Fire(CarryPoint, target, Contact, Cure, Range, Def.Color);
        SFX.Play(SFX.Throw, 0.3f, 1.7f);
        return true;
    }

    protected override void OnAnimate(float dt) {
        if (Model == null) return;
        _recoil = Mathf.Max(0f, _recoil - dt);
        Infected target = Cures.Nearest(Owner.position, Range);
        Quaternion wanted = target != null ? Quaternion.LookRotation(target.transform.position + Vector3.up * 1.1f - CarryPoint) : Owner.rotation;
        _aim = Quaternion.Slerp(_aim, wanted, 1f - Mathf.Exp(-16f * dt));
        float kick = _recoil / RECOIL_TIME;
        Model.SetPositionAndRotation(CarryPoint - _aim * Vector3.forward * (0.2f * kick), _aim * Quaternion.Euler(-28f * kick, 0f, 0f));
    }
}

public class SageWeapon : Weapon {
    private Renderer _ring;
    private GameObject _smoke;

    protected override void OnEquipped() {
        Color c = Def.Color;
        _ring = CreateGroundRing("SageRing", new Color(c.r, c.g, c.b, 0.45f), 0.16f, 0f);
        if (GameFX.Library != null && GameFX.Library.SageSmoke != null) _smoke = Object.Instantiate(GameFX.Library.SageSmoke);
        OnAnimate(0f);
    }

    protected override bool TryFire() {
        Cures.Area(Owner.position, Contact, Cure);
        return true;
    }

    protected override void OnAnimate(float dt) {
        float pulse = 1f + 0.03f * Mathf.Sin(Time.time * 5f + CopyIndex);
        PlaceRing(_ring, Owner.position + Vector3.up * 0.004f * Slot, Contact * pulse);
        if (_smoke != null) _smoke.transform.position = Owner.position + Vector3.up * 0.2f;
    }

    public override void SetVisible(bool on) {
        if (_ring != null) _ring.gameObject.SetActive(on);
        if (_smoke != null) _smoke.SetActive(on);
    }

    public override void Dispose() {
        DestroyRing(_ring);
        if (_smoke != null) Object.Destroy(_smoke);
    }
}

public class LanternWeapon : Weapon {
    private const float DEGREES_PER_SECOND = 170f;

    private readonly Dictionary<Infected, float> _nextHit = new Dictionary<Infected, float>();
    private Renderer _ring;

    protected override GameObject CreateModel() => Spawn(GameFX.Library != null ? GameFX.Library.LanternModel : null, 1.5f);

    protected override void OnEquipped() {
        Color c = Def.Color;
        _ring = CreateGroundRing("LanternRing", new Color(c.r, c.g, c.b, 0.8f), 0.3f, 0f);
    }

    private Vector3 OrbitPoint {
        get {
            float angle = (Time.time * DEGREES_PER_SECOND + 360f / Copies * CopyIndex) * Mathf.Deg2Rad;
            return Owner.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Range;
        }
    }

    // Always touching the ground it passes over; each infected can be hit once per cooldown.
    protected override bool TryFire() => false;

    protected override void OnAnimate(float dt) {
        Vector3 point = OrbitPoint;
        PlaceRing(_ring, point, Contact);
        if (Model != null) {
            Model.SetPositionAndRotation(point + Vector3.up * 0.9f, Quaternion.Euler(0f, Time.time * 90f, 8f * Mathf.Sin(Time.time * 5f)));
        }
        if (dt <= 0f || !GameManager.IsPlaying) return;
        foreach (Infected inf in Cures.Within(point, Contact)) {
            if (_nextHit.TryGetValue(inf, out float next) && Time.time < next) continue;
            if (_nextHit.Count > 40) _nextHit.Clear();
            _nextHit[inf] = RepeatsForFree() ? 0f : Time.time + Interval;
            SplashEffect.Spawn(inf.transform.position, 0.7f, new Color(1f, 0.88f, 0.45f, 0.4f));
            SFX.Play(SFX.Splash, 0.2f, 1.6f);
            if (!Cures.Hit(inf, Cure) && AttacksTwice) Cures.Hit(inf, Cure);
        }
    }

    public override void SetVisible(bool on) {
        base.SetVisible(on);
        if (_ring != null) _ring.gameObject.SetActive(on);
    }

    public override void Dispose() {
        base.Dispose();
        DestroyRing(_ring);
    }
}

public class StaticJarWeapon : Weapon {
    private const int JUMPS = 2;
    private const float JUMP_RANGE = 4f;

    protected override GameObject CreateModel() {
        GameObject jar = Spawn(GameFX.Library != null ? GameFX.Library.PotionModel : null, 1.5f);
        if (jar == null) return null;
        Material glow = FXMaterials.Glow(Def.Color, 1.1f);
        if (glow != null) FXMaterials.SetGlow(jar.GetComponentsInChildren<MeshRenderer>(), glow, null);
        return jar;
    }

    protected override bool TryFire() {
        Infected target = Cures.Nearest(Owner.position, Range);
        if (target == null) return false;
        int jumps = JUMPS + RunProgress.Instance.RelicCount(Relic.CopperWiring);
        var struck = new List<Infected>();
        Vector3 from = CarryPoint;
        for (int i = 0; i <= jumps && target != null; i++) {
            Vector3 position = target.transform.position;
            struck.Add(target);
            SparkArc.Spawn(from, position + Vector3.up * 1.1f, Def.Color);
            SplashEffect.Spawn(position, Contact + 0.3f, new Color(0.6f, 0.6f, 1f, 0.5f));
            from = position + Vector3.up * 1.1f;
            Infected next = i < jumps ? Cures.Nearest(position, JUMP_RANGE, false, struck) : null;
            Cures.Hit(target, Cure);
            target = next;
        }
        SFX.Play(SFX.Speed, 0.25f, 1.9f);
        return true;
    }
}

public class SpadeWeapon : Weapon {
    private const float SWING_TIME = 0.28f;
    private const float SWING_ARC = 170f;
    private const float PUSH_DISTANCE = 2.2f;
    private const float REACH = 1.4f;

    private float _swing;
    private Vector3 _direction = Vector3.forward;

    protected override GameObject CreateModel() => Spawn(GameFX.Library != null ? GameFX.Library.SpadeModel : null, 1.3f);

    protected override bool TryFire() {
        Infected target = Cures.Nearest(Owner.position, Range);
        if (target == null) return false;
        Vector3 to = target.transform.position - Owner.position;
        to.y = 0f;
        _direction = to.sqrMagnitude > 0.01f ? to.normalized : Owner.forward;
        _swing = SWING_TIME;
        // Swings further out when range upgrades let it pick a distant target.
        Vector3 center = Owner.position + _direction * Mathf.Max(REACH, to.magnitude - Contact + 0.4f);
        SplashEffect.Spawn(center, Contact, new Color(0.95f, 0.6f, 0.45f, 0.35f));
        Vector3 origin = Owner.position;
        Cures.Area(center, Contact, Cure, false, inf => inf.Push(inf.transform.position - origin, PUSH_DISTANCE));
        SFX.Play(SFX.Throw, 0.5f, 0.65f);
        return true;
    }

    protected override void OnAnimate(float dt) {
        if (Model == null) return;
        _swing = Mathf.Max(0f, _swing - dt);
        if (_swing <= 0f) {
            Model.SetPositionAndRotation(CarryPoint, Quaternion.Euler(0f, Owner.eulerAngles.y, 12f));
            return;
        }
        float t = 1f - _swing / SWING_TIME;
        Vector3 dir = Quaternion.Euler(0f, Mathf.Lerp(-SWING_ARC * 0.5f, SWING_ARC * 0.5f, Mathf.SmoothStep(0f, 1f, t)), 0f) * _direction;
        Model.SetPositionAndRotation(Owner.position + Vector3.up * 1f + dir * 1.3f, Quaternion.LookRotation(dir) * Quaternion.Euler(-90f, 0f, 0f));
    }
}
