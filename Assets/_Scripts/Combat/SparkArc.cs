using UnityEngine;

public class SparkArc : MonoBehaviour {
    private const float LIFETIME = 0.22f;
    private const int POINTS = 9;

    private static Material _material;

    private LineRenderer _line;
    private Vector3 _from;
    private Vector3 _to;
    private Color _color;
    private float _age;

    public static void Spawn(Vector3 from, Vector3 to, Color color) {
        if (_material == null) {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) return;
            _material = new Material(shader);
        }
        SparkArc arc = new GameObject("SparkArc").AddComponent<SparkArc>();
        arc._from = from;
        arc._to = to;
        arc._color = Color.Lerp(color, Color.white, 0.45f);
        arc._line = arc.gameObject.AddComponent<LineRenderer>();
        arc._line.sharedMaterial = _material;
        arc._line.positionCount = POINTS;
        arc._line.widthMultiplier = 0.16f;
        arc._line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        arc._line.receiveShadows = false;
        arc.Redraw();
    }

    private void Update() {
        _age += Time.deltaTime;
        if (_age >= LIFETIME) {
            Destroy(gameObject);
            return;
        }
        Redraw();
    }

    private void Redraw() {
        Color c = _color;
        c.a = 1f - _age / LIFETIME;
        _line.startColor = _line.endColor = c;
        for (int i = 0; i < POINTS; i++) {
            float t = i / (POINTS - 1f);
            Vector3 jitter = i == 0 || i == POINTS - 1 ? Vector3.zero : Random.insideUnitSphere * 0.3f;
            _line.SetPosition(i, Vector3.Lerp(_from, _to, t) + jitter);
        }
    }
}
