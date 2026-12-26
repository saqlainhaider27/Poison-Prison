using DG.Tweening;
using UnityEngine;

public class SplashPotion : MonoBehaviour {
    private Vector3 _start;
    private Vector3 _end;
    private float _duration;
    private float _elapsed;
    private float _radius;
    private float _arcHeight;
    private float _cure;
    private Renderer _landingRing;

    public static SplashPotion Throw(Vector3 from, Vector3 to, float radius, float cure) {
        GameObject go;
        GameFX lib = GameFX.Library;
        if (lib != null && lib.PotionProjectile != null) {
            go = Instantiate(lib.PotionProjectile);
            go.name = "SplashPotion";
            foreach (Collider c in go.GetComponentsInChildren<Collider>()) Destroy(c);
        }
        else {
            go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "SplashPotion";
            Destroy(go.GetComponent<Collider>());
            go.transform.localScale = Vector3.one * 0.35f;
            VisualUtil.SetColor(go, new Color(1f, 0.55f, 0.15f), 1.5f);
        }

        SplashPotion potion = go.AddComponent<SplashPotion>();
        potion._start = from;
        potion._end = to;
        float distance = Vector3.Distance(from, to);
        potion._duration = Mathf.Clamp(distance / 18f, 0.25f, 0.9f);
        potion._arcHeight = Mathf.Clamp(distance * 0.25f, 1f, 4f);
        potion._radius = radius;
        potion._cure = cure;
        potion.ShowLanding();
        go.transform.position = from;
        Infected.WarnPotion(to, radius);
        return potion;
    }

    private void ShowLanding() {
        GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "PotionLanding";
        Destroy(disc.GetComponent<Collider>());
        disc.transform.position = _end + Vector3.up * 0.07f;
        disc.transform.localScale = new Vector3(_radius * 2f, 0.01f, _radius * 2f);
        _landingRing = disc.GetComponent<Renderer>();
        if (!FXMaterials.Ring(_landingRing, new Color(1f, 0.58f, 0.2f, 0.7f), 0.08f, 14f, 0.25f, 0.05f, 0.35f, 0.4f)) {
            VisualUtil.SetColor(disc, new Color(1f, 0.58f, 0.2f, 0.2f), 0f, transparent: true);
        }
    }

    private void OnDestroy() {
        if (_landingRing == null) return;
        Destroy(_landingRing.sharedMaterial);
        Destroy(_landingRing.gameObject);
    }

    private void Update() {
        _elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(_elapsed / _duration);
        Vector3 pos = Vector3.Lerp(_start, _end, t);
        pos.y += Mathf.Sin(t * Mathf.PI) * _arcHeight;
        transform.position = pos;
        transform.Rotate(720f * Time.deltaTime, 0f, 360f * Time.deltaTime);

        if (t >= 1f) {
            Splash();
            foreach (ParticleSystem ps in GetComponentsInChildren<ParticleSystem>()) {
                ps.transform.SetParent(null, true);
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                Destroy(ps.gameObject, 2f);
            }
            Destroy(gameObject);
        }
    }

    private void Splash() {
        SFX.Play(SFX.Splash, 0.7f);
        SplashEffect.Spawn(_end, _radius, new Color(1f, 0.5f, 0.12f, 0.45f));
        GameFX lib = GameFX.Library;
        GameFX.Play(l => l.PotionSplash, _end, lib != null ? Mathf.Max(0.5f, _radius * lib.SplashScalePerMetre) : 1f);
        Cures.Area(_end, _radius, _cure);
    }
}

public class SplashEffect : MonoBehaviour {
    private float _radius;
    private Renderer _renderer;
    private Color _color;
    private bool _shader;

    public static void Spawn(Vector3 position, float radius, Color color) {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "SplashFX";
        Destroy(go.GetComponent<Collider>());
        go.transform.position = position + Vector3.up * 0.06f;
        SplashEffect fx = go.AddComponent<SplashEffect>();
        fx._radius = radius;
        fx._renderer = go.GetComponent<Renderer>();
        fx._color = color;
        Color tint = new Color(color.r, color.g, color.b, Mathf.Clamp01(color.a * 1.6f));
        fx._shader = FXMaterials.Splash(fx._renderer, tint);
        float duration;
        if (fx._shader) {
            duration = 0.85f;
            go.transform.localScale = new Vector3(radius * 2.15f, 0.01f, radius * 2.15f);
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        } else {
            duration = 0.5f;
            go.transform.localScale = new Vector3(0.1f, 0.02f, 0.1f);
            VisualUtil.SetColor(go, color, 1f, transparent: true);
        }
        Tweens.Init();
        DOTween.To(() => 0f, fx.SetProgress, 1f, duration).SetEase(Ease.Linear).SetUpdate(false).SetLink(go)
            .OnComplete(() => { if (go != null) Destroy(go); });
    }

    private void SetProgress(float t) {
        if (_renderer == null) return;
        if (_shader) {
            _renderer.sharedMaterial.SetFloat(FXMaterials.ProgressId, t);
            return;
        }
        float size = Mathf.Lerp(0.1f, _radius * 2f, Mathf.Sqrt(t));
        transform.localScale = new Vector3(size, 0.02f, size);
        Color c = _color;
        c.a = _color.a * (1f - t);
        VisualUtil.SetColor(_renderer, c);
    }

    private void OnDestroy() {
        if (_shader && _renderer != null) Destroy(_renderer.sharedMaterial);
    }
}
