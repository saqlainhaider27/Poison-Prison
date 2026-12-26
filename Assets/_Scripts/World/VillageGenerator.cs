using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;

[RequireComponent(typeof(VillageArea))]
public class VillageGenerator : MonoBehaviour {
    public static VillageGenerator Instance { get; private set; }

    [Header("Size")]
    public float BaseHalfSize = 16f;
    public float GrowthPerWave = 2.5f;
    public float MaxHalfSize = 34f;

    [Header("Ground")]
    public Material SandMaterial;
    public Material DirtMaterial;

    [Header("Prefabs")]
    public GameObject WallPiece;
    public GameObject Tower;
    public GameObject Gate;
    public GameObject Centerpiece;
    public GameObject[] PlazaProps;
    public GameObject[] Houses;
    public GameObject[] Props;
    public GameObject[] StreetProps;
    public GameObject[] SmallDecor;
    public GameObject[] MediumNature;
    public GameObject[] OuterNature;

    private const float STREET_WIDTH = 5f;
    private const float PLAZA_RADIUS = 6.5f;

    private enum StreetPattern { Cross, TJunction, DoubleCross, OffsetCross }

    private System.Random _rng;
    private readonly List<Rect> _occupied = new List<Rect>();
    private readonly List<Rect> _streets = new List<Rect>();
    private Transform _content;
    private float _half;
    private Vector3 _plaza;

    public float CurrentHalfSize => _half;
    public Vector3 PlayerSpawn { get; private set; }

    public struct PointOfInterest {
        public Vector3 Position;
        public Vector3 LookAt;
    }

    private readonly List<PointOfInterest> _points = new List<PointOfInterest>();
    // Spots beside houses, stalls and benches that villagers stroll to.
    public IReadOnlyList<PointOfInterest> PointsOfInterest => _points;

    private void Awake() {
        Instance = this;
    }

    private void OnDestroy() {
        if (Instance == this) Instance = null;
    }

    public float HalfSizeForWave(int wave) => Mathf.Min(BaseHalfSize + GrowthPerWave * (wave - 1), MaxHalfSize);

    public void GenerateForWave(int wave) {
        Generate(HalfSizeForWave(wave), System.Environment.TickCount ^ (wave * 7919), true);
    }

    public void Generate(float half, int seed, bool bakeNavMesh) {
        _rng = new System.Random(seed);
        _half = half;
        _occupied.Clear();
        _streets.Clear();

        ClearContent();
        _content = new GameObject("Generated").transform;
        _content.SetParent(transform, false);

        VillageArea area = GetComponent<VillageArea>();
        area.HalfExtents = new Vector2(half, half);
        area.SpawnInset = 2.5f;

        Transform ground = Group("Ground");
        Transform walls = Group("Walls");
        Transform buildings = Group("Buildings");
        Transform props = Group("Props");
        Transform nature = Group("Nature");
        Transform decor = Group("Decor");

        StreetPattern pattern = PickPattern();
        BuildGround(ground, pattern);
        if (GroundLayer.Layer >= 0) GroundLayer.Apply(ground, GroundLayer.Layer);
        BuildWalls(walls);
        BuildPlaza(props);
        BuildBuildings(buildings);
        BuildProps(props);
        BuildInnerNature(nature, decor);
        BuildOuterNature(nature);

        PlayerSpawn = Local(_plaza + new Vector3(0f, 0.05f, -PLAZA_RADIUS - 1.5f));

        if (bakeNavMesh) {
            BakeNavMesh();
            FindPointsOfInterest(buildings, props);
        }
    }

    public void ClearContent() {
        Transform old = transform.Find("Generated");
        while (old != null) {
            old.name = "Generated (old)";
            old.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(old.gameObject);
            else DestroyImmediate(old.gameObject);
            old = transform.Find("Generated");
        }
    }

    public NavMeshSurface ConfigureSurface() {
        NavMeshSurface surface = FindAnyObjectByType<NavMeshSurface>();
        if (surface == null) {
            surface = new GameObject("NavMeshSurface").AddComponent<NavMeshSurface>();
        }
        surface.collectObjects = CollectObjects.Volume;
        surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = ~LayerMask.GetMask("Player", "Villager", "UI");
        surface.center = transform.position + new Vector3(0f, 5f, 0f) - surface.transform.position;
        surface.size = new Vector3(_half * 2f - 0.6f, 20f, _half * 2f - 0.6f);
        return surface;
    }

    private void BakeNavMesh() {
        NavMeshSurface surface = ConfigureSurface();
        Physics.SyncTransforms();
        surface.BuildNavMesh();
    }

    private void FindPointsOfInterest(params Transform[] groups) {
        _points.Clear();
        foreach (Transform group in groups) {
            foreach (Transform child in group) {
                if (!child.gameObject.activeSelf) continue;
                Bounds b = WorldBounds(child.gameObject);
                Vector3 centre = new Vector3(b.center.x, transform.position.y, b.center.z);
                float reach = Mathf.Max(b.extents.x, b.extents.z) + 0.9f;
                float start = Range(0f, 360f);
                for (int i = 0; i < 4; i++) {
                    Vector3 p = centre + Quaternion.Euler(0f, start + i * 90f, 0f) * Vector3.forward * reach;
                    if (!UnityEngine.AI.NavMesh.SamplePosition(p, out UnityEngine.AI.NavMeshHit hit, 1f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                    if (Mathf.Abs(hit.position.y - transform.position.y) > 0.35f) continue;
                    _points.Add(new PointOfInterest { Position = hit.position, LookAt = centre });
                    break;
                }
            }
        }
    }

    private StreetPattern PickPattern() {
        int roll = _rng.Next(100);
        if (_half >= 24f && roll < 35) return StreetPattern.DoubleCross;
        if (roll < 55) return StreetPattern.Cross;
        if (roll < 78) return StreetPattern.OffsetCross;
        return StreetPattern.TJunction;
    }

    private void BuildGround(Transform parent, StreetPattern pattern) {
        GameObject sand = GameObject.CreatePrimitive(PrimitiveType.Plane);
        sand.name = "Sand";
        sand.transform.SetParent(parent, false);
        float groundSize = _half * 2f + 90f;
        sand.transform.localScale = new Vector3(groundSize / 10f, 1f, groundSize / 10f);
        if (SandMaterial != null) sand.GetComponent<Renderer>().sharedMaterial = SandMaterial;

        _plaza = Vector3.zero;
        if (pattern == StreetPattern.OffsetCross) {
            float max = _half * 0.3f;
            _plaza = new Vector3(Range(-max, max), 0f, Range(-max, max));
        }

        float full = _half * 2f;
        switch (pattern) {
            case StreetPattern.TJunction:
                AddStreet(parent, new Rect(_plaza.x - STREET_WIDTH / 2f, -_half, STREET_WIDTH, full));
                bool east = _rng.Next(2) == 0;
                float x0 = east ? _plaza.x : -_half;
                float width = east ? _half - _plaza.x : _plaza.x + _half;
                AddStreet(parent, new Rect(x0, _plaza.z - STREET_WIDTH / 2f, width, STREET_WIDTH));
                break;
            case StreetPattern.DoubleCross:
                float o = _half * 0.5f;
                AddStreet(parent, new Rect(-o - STREET_WIDTH / 2f, -_half, STREET_WIDTH, full));
                AddStreet(parent, new Rect(o - STREET_WIDTH / 2f, -_half, STREET_WIDTH, full));
                AddStreet(parent, new Rect(-_half, -o - STREET_WIDTH / 2f, full, STREET_WIDTH));
                AddStreet(parent, new Rect(-_half, o - STREET_WIDTH / 2f, full, STREET_WIDTH));
                AddStreet(parent, new Rect(-_half, -STREET_WIDTH / 2f, full, STREET_WIDTH));
                break;
            default:
                AddStreet(parent, new Rect(_plaza.x - STREET_WIDTH / 2f, -_half, STREET_WIDTH, full));
                AddStreet(parent, new Rect(-_half, _plaza.z - STREET_WIDTH / 2f, full, STREET_WIDTH));
                break;
        }
        CreateStrip(parent, "Plaza", new Rect(_plaza.x - PLAZA_RADIUS, _plaza.z - PLAZA_RADIUS, PLAZA_RADIUS * 2f, PLAZA_RADIUS * 2f), 0.014f);
    }

    private void AddStreet(Transform parent, Rect r) {
        _streets.Add(r);
        CreateStrip(parent, "Street", r, 0.01f + _streets.Count * 0.001f);
    }

    private void CreateStrip(Transform parent, string name, Rect r, float height) {
        GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Plane);
        strip.name = name;
        DestroyCollider(strip);
        strip.transform.SetParent(parent, false);
        strip.transform.localPosition = new Vector3(r.center.x, height, r.center.y);
        strip.transform.localScale = new Vector3(r.width / 10f, 1f, r.height / 10f);
        if (DirtMaterial != null) strip.GetComponent<Renderer>().sharedMaterial = DirtMaterial;
        IgnoreForNavMesh(strip);
    }

    private void BuildWalls(Transform parent) {
        if (WallPiece == null) return;
        GameObject probe = Instantiate(WallPiece);
        Bounds b = WorldBounds(probe);
        bool alongX = b.size.x >= b.size.z;
        float length = Mathf.Max(0.5f, alongX ? b.size.x : b.size.z);
        DestroyNow(probe);

        var sides = new (Vector3 start, Vector3 dir)[] {
            (new Vector3(-_half, 0f, _half), Vector3.right),
            (new Vector3(_half, 0f, -_half), Vector3.left),
            (new Vector3(_half, 0f, _half), Vector3.back),
            (new Vector3(-_half, 0f, -_half), Vector3.forward),
        };
        float sideLength = _half * 2f;
        int count = Mathf.CeilToInt(sideLength / length);
        float step = sideLength / count;

        foreach (var (start, dir) in sides) {
            for (int i = 0; i < count; i++) {
                Vector3 centre = start + dir * (step * (i + 0.5f));
                Quaternion rot = Quaternion.FromToRotation(alongX ? Vector3.right : Vector3.forward, dir);
                GameObject w = Place(WallPiece, parent, centre, rot);
                float scaleAlong = step / length * 1.02f;
                Vector3 s = w.transform.localScale;
                if (alongX) s.x *= scaleAlong; else s.z *= scaleAlong;
                w.transform.localScale = s;
                Recentre(w, centre);
            }
        }

        if (Tower != null) {
            foreach (Vector3 c in new[] { new Vector3(-_half, 0, -_half), new Vector3(_half, 0, -_half), new Vector3(-_half, 0, _half), new Vector3(_half, 0, _half) }) {
                GameObject t = Place(Tower, parent, c, Quaternion.LookRotation(-c.normalized));
                Recentre(t, c);
            }
        }

        if (Gate != null) {
            int side = _rng.Next(4);
            Vector3 pos;
            Quaternion rot;
            switch (side) {
                case 0: pos = new Vector3(0f, 0f, _half + 0.3f); rot = Quaternion.identity; break;
                case 1: pos = new Vector3(0f, 0f, -_half - 0.3f); rot = Quaternion.Euler(0f, 180f, 0f); break;
                case 2: pos = new Vector3(_half + 0.3f, 0f, 0f); rot = Quaternion.Euler(0f, 90f, 0f); break;
                default: pos = new Vector3(-_half - 0.3f, 0f, 0f); rot = Quaternion.Euler(0f, -90f, 0f); break;
            }
            GameObject g = Place(Gate, parent, pos, rot);
            Recentre(g, pos);
        }
    }

    private void BuildPlaza(Transform parent) {
        if (Centerpiece != null) {
            Place(Centerpiece, parent, _plaza, Quaternion.Euler(0f, _rng.Next(4) * 90f, 0f));
        }
        Reserve(_plaza, PLAZA_RADIUS);
        if (PlazaProps == null || PlazaProps.Length == 0) return;
        int count = 6;
        for (int i = 0; i < count; i++) {
            float a = (i / (float)count) * Mathf.PI * 2f + 0.4f;
            Vector3 offset = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (PLAZA_RADIUS - 0.6f);
            if (Mathf.Abs(offset.x) < 3f || Mathf.Abs(offset.z) < 3f) continue;
            GameObject prefab = Pick(PlazaProps);
            if (prefab != null) Place(prefab, parent, _plaza + offset, Quaternion.LookRotation(-offset.normalized));
        }
    }

    private void BuildBuildings(Transform parent) {
        if (Houses == null || Houses.Length == 0) return;
        var slots = new List<Vector3>();
        float spacing = 7f;
        for (float x = -_half + 5f; x <= _half - 5f; x += spacing) {
            for (float z = -_half + 5f; z <= _half - 5f; z += spacing) {
                slots.Add(new Vector3(x, 0f, z));
            }
        }
        Shuffle(slots);

        int target = Mathf.RoundToInt(_half * _half * 4f / 95f);
        int placed = 0;
        foreach (Vector3 slot in slots) {
            if (placed >= target) break;
            Vector3 pos = slot + new Vector3(Range(-1.5f, 1.5f), 0f, Range(-1.5f, 1.5f));
            Quaternion rot = Quaternion.LookRotation(FaceNearestStreet(pos));
            for (int tries = 0; tries < 3; tries++) {
                GameObject prefab = Pick(Houses);
                if (prefab == null) continue;
                GameObject go = Place(prefab, parent, pos, rot);
                Recentre(go, pos);
                if (TryClaim(go, 1.2f)) {
                    placed++;
                    break;
                }
                DestroyNow(go);
            }
        }
    }

    private Vector3 FaceNearestStreet(Vector3 pos) {
        float best = float.MaxValue;
        Vector3 dir = Vector3.forward;
        foreach (Rect r in _streets) {
            Vector2 p = new Vector2(pos.x, pos.z);
            Vector2 closest = new Vector2(Mathf.Clamp(p.x, r.xMin, r.xMax), Mathf.Clamp(p.y, r.yMin, r.yMax));
            Vector2 d = closest - p;
            if (d.sqrMagnitude < best && d.sqrMagnitude > 0.01f) {
                best = d.sqrMagnitude;
                dir = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector3(Mathf.Sign(d.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(d.y));
            }
        }
        return dir;
    }

    private void BuildProps(Transform parent) {
        if (Props == null || Props.Length == 0) return;
        int target = Mathf.RoundToInt(_half * _half * 4f / 32f);
        int placed = 0;
        for (int attempt = 0; attempt < target * 8 && placed < target; attempt++) {
            GameObject prefab = Pick(Props);
            if (prefab == null) continue;
            Vector3 p = RandomInside(2.5f);
            GameObject go = Place(prefab, parent, p, Quaternion.Euler(0f, Range(0f, 360f), 0f));
            if (TryClaim(go, 1.4f)) placed++;
            else DestroyNow(go);
        }

        if (StreetProps == null || StreetProps.Length == 0) return;
        int streetTarget = Mathf.RoundToInt(_half * 0.5f);
        for (int i = 0; i < streetTarget; i++) {
            Rect street = _streets[_rng.Next(_streets.Count)];
            bool vertical = street.height > street.width;
            Vector3 p = vertical
                ? new Vector3(street.center.x + (STREET_WIDTH / 2f - 0.6f) * (_rng.Next(2) == 0 ? -1 : 1), 0f, Range(street.yMin + 3f, street.yMax - 3f))
                : new Vector3(Range(street.xMin + 3f, street.xMax - 3f), 0f, street.center.y + (STREET_WIDTH / 2f - 0.6f) * (_rng.Next(2) == 0 ? -1 : 1));
            GameObject go = Place(Pick(StreetProps), parent, p, Quaternion.Euler(0f, Range(0f, 360f), 0f));
            if (go != null && !TryClaim(go, 0.8f, ignoreStreets: true)) DestroyNow(go);
        }
    }

    private void BuildInnerNature(Transform nature, Transform decor) {
        if (SmallDecor != null && SmallDecor.Length > 0) {
            int count = Mathf.RoundToInt(_half * _half * 4f / 18f);
            for (int i = 0; i < count; i++) {
                Vector3 p = RandomInside(1f);
                if (OnStreet(p)) continue;
                GameObject go = Place(Pick(SmallDecor), decor, p, Quaternion.Euler(0f, Range(0f, 360f), 0f));
                if (go == null) continue;
                IgnoreForNavMesh(go);
                foreach (Collider c in go.GetComponentsInChildren<Collider>()) DestroyNow(c);
            }
        }
        if (MediumNature != null && MediumNature.Length > 0) {
            int target = Mathf.RoundToInt(_half * _half * 4f / 130f);
            int placed = 0;
            for (int attempt = 0; attempt < target * 10 && placed < target; attempt++) {
                GameObject go = Place(Pick(MediumNature), nature, RandomInside(2f), Quaternion.Euler(0f, Range(0f, 360f), 0f));
                if (go == null) continue;
                if (TryClaim(go, 1.2f)) placed++;
                else DestroyNow(go);
            }
        }
    }

    private void BuildOuterNature(Transform parent) {
        if (OuterNature == null || OuterNature.Length == 0) return;
        int count = Mathf.RoundToInt(_half * 5f);
        for (int i = 0; i < count; i++) {
            float angle = Range(0f, Mathf.PI * 2f);
            float radius = Range(_half + 4f, _half + 28f);
            Vector3 p = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
            if (Mathf.Abs(p.x) < _half + 3f && Mathf.Abs(p.z) < _half + 3f) continue;
            GameObject go = Place(Pick(OuterNature), parent, p, Quaternion.Euler(0f, Range(0f, 360f), 0f));
            if (go == null) continue;
            go.transform.localScale *= Range(0.9f, 1.5f);
            Bounds ob = WorldBounds(go);
            if (ob.size.x > 12f || ob.size.z > 12f || ob.size.y > 16f) {
                DestroyNow(go);
                continue;
            }
            IgnoreForNavMesh(go);
        }
    }

    private Transform Group(string name) {
        Transform t = new GameObject(name).transform;
        t.SetParent(_content, false);
        return t;
    }

    private GameObject Place(GameObject prefab, Transform parent, Vector3 localPos, Quaternion rot) {
        if (prefab == null) return null;
        GameObject go = Instantiate(prefab, parent);
        go.transform.SetPositionAndRotation(Local(localPos), transform.rotation * rot);
        return go;
    }

    private Vector3 Local(Vector3 p) => transform.position + p;

    private void Recentre(GameObject go, Vector3 localTarget) {
        if (go == null) return;
        Bounds b = WorldBounds(go);
        Vector3 target = Local(localTarget);
        go.transform.position += new Vector3(target.x - b.center.x, 0f, target.z - b.center.z);
    }

    private static Bounds WorldBounds(GameObject go) {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    private bool TryClaim(GameObject go, float margin, bool ignoreStreets = false) {
        if (go == null) return false;
        Bounds b = WorldBounds(go);
        Vector3 min = b.min - transform.position;
        Vector3 max = b.max - transform.position;
        Rect r = new Rect(min.x - margin, min.z - margin, b.size.x + margin * 2f, b.size.z + margin * 2f);
        float limit = _half - 1.5f;
        if (min.x < -limit || max.x > limit || min.z < -limit || max.z > limit) return false;
        if (!ignoreStreets) {
            foreach (Rect street in _streets) {
                if (street.Overlaps(r)) return false;
            }
        }
        foreach (Rect o in _occupied) {
            if (o.Overlaps(r)) return false;
        }
        _occupied.Add(new Rect(min.x, min.z, b.size.x, b.size.z));
        return true;
    }

    private bool OnStreet(Vector3 p) {
        Vector2 q = new Vector2(p.x, p.z);
        foreach (Rect r in _streets) {
            if (r.Contains(q)) return true;
        }
        return (p - _plaza).sqrMagnitude < PLAZA_RADIUS * PLAZA_RADIUS;
    }

    private void Reserve(Vector3 centre, float radius) {
        _occupied.Add(new Rect(centre.x - radius, centre.z - radius, radius * 2f, radius * 2f));
    }

    private Vector3 RandomInside(float inset) {
        return new Vector3(Range(-_half + inset, _half - inset), 0f, Range(-_half + inset, _half - inset));
    }

    private static void IgnoreForNavMesh(GameObject go) {
        NavMeshModifier m = go.GetComponent<NavMeshModifier>();
        if (m == null) m = go.AddComponent<NavMeshModifier>();
        m.ignoreFromBuild = true;
    }

    private static void DestroyCollider(GameObject go) {
        Collider c = go.GetComponent<Collider>();
        if (c != null) DestroyNow(c);
    }

    private static void DestroyNow(Object o) {
        if (o == null) return;
        if (o is GameObject g) g.SetActive(false);
        if (o is Collider c) c.enabled = false;
        if (Application.isPlaying) Destroy(o);
        else DestroyImmediate(o);
    }

    private GameObject Pick(GameObject[] list) {
        if (list == null || list.Length == 0) return null;
        return list[_rng.Next(list.Length)];
    }

    private float Range(float min, float max) => (float)(min + _rng.NextDouble() * (max - min));

    private void Shuffle<T>(List<T> list) {
        for (int i = list.Count - 1; i > 0; i--) {
            int j = _rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
