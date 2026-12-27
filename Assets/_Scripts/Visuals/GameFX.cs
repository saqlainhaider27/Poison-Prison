using UnityEngine;

[CreateAssetMenu(fileName = "GameFX", menuName = "Poison Prison/Game FX Library")]
public class GameFX : ScriptableObject {
    [Header("Pickups")]
    public GameObject CoinPickup;
    public GameObject PotionPickup;
    public GameObject HeartPickup;
    public GameObject BuffPickup;
    public GameObject ConsumablePickup;
    public GameObject CratePickup;

    [Header("Potion")]
    public GameObject PotionProjectile;
    public GameObject PotionSplash;

    [Header("Weapons")]
    public GameObject PotionModel;
    public GameObject RevolverModel;
    public GameObject LanternModel;
    public GameObject SpadeModel;
    public GameObject SageSmoke;

    [Header("Infection")]
    public GameObject CureBurst;
    public GameObject BruteWeakened;
    public GameObject VillagerInfected;
    public GameObject PatientZeroReveal;
    public GameObject InfectedAura;
    public GameObject PatientZeroAura;
    public GameObject StunStars;

    [Header("Player")]
    public GameObject PlayerHurt;
    public GameObject SpeedTrail;
    public GameObject ImmunityShield;
    public GameObject CalmingBell;
    public GameObject BuffTaken;

    [Header("Loot")]
    public GameObject CoinCollect;
    public GameObject CoinBurst;
    public GameObject ItemCollect;
    public GameObject HealCollect;
    public GameObject CrateLand;
    public GameObject CrateOpen;
    public GameObject MultiCure;

    [Header("Tuning")]
    public float SplashScalePerMetre = 0.35f;
    public float MaxOneShotLifetime = 4f;

    private static GameFX _instance;
    private static bool _loaded;

    public static GameFX Library {
        get {
            if (!_loaded) {
                _loaded = true;
                _instance = Resources.Load<GameFX>("Visuals/GameFX");
            }
            return _instance;
        }
    }

    public static GameObject Play(System.Func<GameFX, GameObject> pick, Vector3 position, float scale = 1f, bool unscaledTime = false) {
        GameFX lib = Library;
        if (lib == null) return null;
        GameObject prefab = pick(lib);
        if (prefab == null) return null;
        GameObject go = Instantiate(prefab, position, prefab.transform.rotation);
        if (!Mathf.Approximately(scale, 1f)) {
            go.transform.localScale = prefab.transform.localScale * scale;
            foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>()) {
                ParticleSystem.MainModule main = ps.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
        }
        float life = 0f;
        foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>()) {
            ParticleSystem.MainModule main = ps.main;
            if (unscaledTime) main.useUnscaledTime = true;
            float l = main.loop ? lib.MaxOneShotLifetime : main.duration + main.startLifetime.constantMax + main.startDelay.constantMax;
            life = Mathf.Max(life, l);
            if (main.loop) {
                ps.Play(true);
            }
        }
        if (life <= 0f) life = 2f;
        life = Mathf.Min(life, lib.MaxOneShotLifetime + 2f);
        foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>()) {
            if (ps.main.loop) {
                StopAfter(ps, lib.MaxOneShotLifetime);
            }
        }
        Destroy(go, life);
        return go;
    }

    public static GameObject Attach(System.Func<GameFX, GameObject> pick, Transform parent, Vector3 localOffset, float lifetime = 0f) {
        GameFX lib = Library;
        if (lib == null || parent == null) return null;
        GameObject prefab = pick(lib);
        if (prefab == null) return null;
        GameObject go = Instantiate(prefab, parent);
        go.transform.localPosition = localOffset + prefab.transform.localPosition;
        go.transform.localRotation = prefab.transform.localRotation;
        go.layer = parent.gameObject.layer;
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) {
            t.gameObject.layer = parent.gameObject.layer;
        }
        if (lifetime > 0f) {
            Destroy(go, lifetime);
        }
        return go;
    }

    public static GameObject Visual(System.Func<GameFX, GameObject> pick, Transform parent) {
        GameFX lib = Library;
        if (lib == null) return null;
        GameObject prefab = pick(lib);
        if (prefab == null) return null;
        GameObject go = Instantiate(prefab, parent, false);
        foreach (Collider c in go.GetComponentsInChildren<Collider>()) {
            Destroy(c);
        }
        return go;
    }

    private static void StopAfter(ParticleSystem ps, float seconds) {
        FXStopper stopper = ps.gameObject.AddComponent<FXStopper>();
        stopper.StopAt = Time.time + seconds;
    }
}

public class FXStopper : MonoBehaviour {
    public float StopAt;
    private ParticleSystem _ps;

    private void Awake() {
        _ps = GetComponent<ParticleSystem>();
    }

    private void Update() {
        if (_ps != null && Time.time >= StopAt) {
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            enabled = false;
        }
    }
}
