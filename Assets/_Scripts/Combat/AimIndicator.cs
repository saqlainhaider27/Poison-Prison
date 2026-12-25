using UnityEngine;

public class AimIndicator : MonoBehaviour {
    private const int SEGMENTS = 48;

    private LineRenderer _ring;
    private LineRenderer _line;
    private Renderer _disc;
    private bool _useDisc;
    private bool _lastReady;
    private bool _colorSet;
    private static Material _material;

    private static readonly Color ReadyColor = new Color(1f, 0.58f, 0.2f, 0.8f);
    private static readonly Color BusyColor = new Color(0.7f, 0.32f, 0.28f, 0.5f);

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
        GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "Disc";
        Destroy(disc.GetComponent<Collider>());
        disc.transform.SetParent(transform, false);
        _disc = disc.GetComponent<Renderer>();
        _useDisc = FXMaterials.Ring(_disc, ReadyColor, 0.08f, 14f, 0.25f, 0.05f, 0.35f, 0.4f);
        if (!_useDisc) Destroy(disc);
        else _ring.gameObject.SetActive(false);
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
        Color c = ready ? new Color(1f, 0.6f, 0.22f, 0.9f) : new Color(0.75f, 0.4f, 0.35f, 0.75f);
        if (_useDisc) {
            if (!_colorSet || ready != _lastReady) {
                _disc.sharedMaterial.SetColor("_Color", ready ? ReadyColor : BusyColor);
                _lastReady = ready;
                _colorSet = true;
            }
            _disc.transform.position = new Vector3(target.x, target.y + 0.07f, target.z);
            _disc.transform.localScale = new Vector3(radius * 2f, 0.01f, radius * 2f);
        } else {
            _ring.startColor = _ring.endColor = c;
        }
        Color lineStart = c;
        lineStart.a = 0.15f;
        _line.startColor = lineStart;
        _line.endColor = c;
        float y = target.y + 0.08f;
        for (int i = 0; i < SEGMENTS && !_useDisc; i++) {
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
