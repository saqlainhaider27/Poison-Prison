using UnityEngine;

public class AimIndicator : MonoBehaviour {
    private const int SEGMENTS = 48;

    private LineRenderer _ring;
    private LineRenderer _line;
    private static Material _material;

    public static AimIndicator Create() {
        GameObject go = new GameObject("AimIndicator");
        return go.AddComponent<AimIndicator>();
    }

    private void Awake() {
        if (_material == null) {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null) _material = new Material(shader);
        }
        _ring = MakeLine("Ring", true, 0.12f);
        _ring.positionCount = SEGMENTS;
        _line = MakeLine("Line", false, 0.08f);
        _line.positionCount = 2;
        Hide();
    }

    private LineRenderer MakeLine(string name, bool loop, float width) {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.loop = loop;
        lr.widthMultiplier = width;
        lr.numCapVertices = 2;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        if (_material != null) lr.sharedMaterial = _material;
        return lr;
    }

    public void Show(Vector3 from, Vector3 target, float radius, bool ready) {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        Color c = ready ? new Color(0.55f, 1f, 0.45f, 0.9f) : new Color(1f, 0.55f, 0.45f, 0.75f);
        _ring.startColor = _ring.endColor = c;
        Color lineStart = c;
        lineStart.a = 0.15f;
        _line.startColor = lineStart;
        _line.endColor = c;
        float y = target.y + 0.08f;
        for (int i = 0; i < SEGMENTS; i++) {
            float a = i / (float)SEGMENTS * Mathf.PI * 2f;
            _ring.SetPosition(i, new Vector3(target.x + Mathf.Cos(a) * radius, y, target.z + Mathf.Sin(a) * radius));
        }
        _line.SetPosition(0, new Vector3(from.x, y, from.z));
        _line.SetPosition(1, new Vector3(target.x, y, target.z));
    }

    public void Hide() {
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }
}
