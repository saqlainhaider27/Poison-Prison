using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static UIFactory;

public class Minimap : MonoBehaviour {
    private const float SIZE = GameHUD.MINIMAP_SIZE * 0.9f;
    private const int TEXTURE_SIZE = 512;

    private RectTransform _root;
    private RectTransform _dotLayer;
    private RawImage _mapImage;
    private Texture2D _texture;
    private Vector3 _center;
    private float _halfExtent;

    private readonly List<Image> _pool = new List<Image>();
    private int _used;
    private RectTransform _playerDot;
    private bool _built;
    private Coroutine _rendering;
    private bool _pending;
    private static Sprite _circle;

    public static Sprite Circle {
        get {
            if (_circle != null) return _circle;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "MinimapCircle", wrapMode = TextureWrapMode.Clamp };
            float r = size * 0.5f;
            for (int y = 0; y < size; y++) {
                for (int x = 0; x < size; x++) {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - d)));
                }
            }
            tex.Apply();
            _circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _circle;
        }
    }

    private static readonly Color HealthyColor = new Color(0.45f, 0.8f, 1f);
    private static readonly Color CrateColor = new Color(1f, 0.8f, 0.2f);
    private static readonly Color LootColor = new Color(0.85f, 0.55f, 1f);

    private IEnumerator Start() {
        yield return null;
        Build();
        _built = true;
        Refresh();
    }

    public void Refresh() {
        if (!_built) return;
        if (_rendering != null) {
            _pending = true;
            return;
        }
        ResolveArea();
        _rendering = StartCoroutine(RenderMap());
    }

    private void ResolveArea() {
        if (VillageArea.Instance != null) {
            _center = VillageArea.Instance.Center;
            _halfExtent = Mathf.Max(VillageArea.Instance.HalfExtents.x, VillageArea.Instance.HalfExtents.y) + 3f;
        }
        else {
            _center = Vector3.zero;
            _halfExtent = 25f;
        }
    }

    private const float VIEW_RADIUS = 20f;
    private RectTransform _mapRect;
    private RectTransform _maskRect;
    private float Scale => SIZE * 0.5f / Mathf.Min(VIEW_RADIUS, _halfExtent);

    private void Build() {
        GameHUD hud = GetComponent<GameHUD>();
        Transform parent = hud != null && hud.HudRoot != null ? hud.HudRoot : null;
        if (parent == null) {
            parent = CreateCanvas("MinimapCanvas", 40).transform;
        }

        _root = NewRect("Minimap", parent).Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-GameHUD.MARGIN, -GameHUD.MARGIN), new Vector2(GameHUD.MINIMAP_SIZE, GameHUD.MINIMAP_SIZE));

        Image mask = SkinPanel("Mask", _root, k => k.MinimapMask, new Color(0.2f, 0.15f, 0.1f, 1f));
        mask.preserveAspect = false;
        _maskRect = mask.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(SIZE, SIZE));
        if (Skinned) {
            mask.color = new Color(0.86f, 0.68f, 0.45f, 1f);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        }
        else {
            mask.gameObject.AddComponent<RectMask2D>();
        }

        _mapImage = NewRect("Map", _maskRect).gameObject.AddComponent<RawImage>();
        _mapRect = _mapImage.rectTransform;
        _mapRect.anchorMin = _mapRect.anchorMax = new Vector2(0.5f, 0.5f);
        _mapImage.color = new Color(0.55f, 0.5f, 0.4f, 0f);
        _mapImage.raycastTarget = false;

        _dotLayer = NewRect("Dots", _maskRect).Stretch();

        Image ring = SkinPanel("PlayerRing", _dotLayer, k => null, Color.black);
        ring.sprite = Circle;
        _playerDot = ring.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18, 18));
        Image p = CreatePanel("Player", _playerDot, Color.white);
        p.sprite = Circle;
        p.raycastTarget = false;
        p.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(13, 13));
        Image nose = SkinPanel("Facing", _playerDot, k => k.PlayerArrow, Color.white);
        if (!Skinned) nose.sprite = Circle;
        nose.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, -2f), Skinned ? new Vector2(16, 16) : new Vector2(7, 7));

        Image frame = SkinPanel("Ring", _root, k => k.MinimapRing, new Color(0, 0, 0, 0.6f));
        frame.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(GameHUD.MINIMAP_SIZE, GameHUD.MINIMAP_SIZE));
        if (!Skinned) {
            frame.color = Color.clear;
        }
        Image north = SkinPanel("North", _root, k => k.CompassNorth, Color.clear);
        north.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, -8), new Vector2(38, 38));
        if (!Skinned) {
            Text label = CreateLabel("Label", _root, "VILLAGE", 16, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.8f), FontStyle.Bold);
            label.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -14), new Vector2(200, 22));
        }
    }

    private IEnumerator RenderMap() {
        GameObject camGo = new GameObject("MinimapCamera");
        Camera cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = _halfExtent;
        cam.transform.position = _center + Vector3.up * 30f;
        cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        cam.nearClipPlane = 1f;
        cam.farClipPlane = 60f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.35f, 0.3f, 0.22f);
        cam.cullingMask = ~LayerMask.GetMask("Player", "Villager", "UI", "Ignore Raycast");
        cam.depth = -100;

        var rt = new RenderTexture(TEXTURE_SIZE, TEXTURE_SIZE, 24) { name = "MinimapRT" };
        cam.targetTexture = rt;

        bool fog = RenderSettings.fog;
        RenderSettings.fog = false;
        yield return null;
        yield return null;
        RenderSettings.fog = fog;
        cam.enabled = false;

        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = rt;
        if (_texture != null) Destroy(_texture);
        _texture = new Texture2D(TEXTURE_SIZE, TEXTURE_SIZE, TextureFormat.RGB24, false) { name = "Minimap" };
        _texture.ReadPixels(new Rect(0, 0, TEXTURE_SIZE, TEXTURE_SIZE), 0, 0);
        _texture.Apply();
        RenderTexture.active = previous;
        cam.targetTexture = null;
        rt.Release();
        Destroy(rt);
        Destroy(camGo);

        _mapImage.texture = _texture;
        _mapImage.color = Color.white;
        _rendering = null;
        if (_pending) {
            _pending = false;
            Refresh();
        }
    }

    private void OnDestroy() {
        if (_texture != null) {
            Destroy(_texture);
        }
    }

    private void LateUpdate() {
        if (_dotLayer == null) return;
        bool show = GameManager.Instance != null &&
                    (GameManager.Instance.State == GameState.Playing || GameManager.Instance.State == GameState.Countdown);
        _root.gameObject.SetActive(show);
        if (!show) return;

        _focus = Player.Exists ? Player.Instance.transform.position : _center;
        float scale = Scale;
        _mapRect.sizeDelta = Vector2.one * (_halfExtent * 2f * scale);
        Vector3 offset = _center - _focus;
        _mapRect.anchoredPosition = new Vector2(offset.x, offset.z) * scale;

        _used = 0;
        foreach (Uninfected v in Uninfected.AllHealthy) {
            Dot(v.transform.position, HealthyColor, 10f, false, null);
        }
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 10f);
        foreach (Infected inf in Infected.AllInfected) {
            Color c = inf.IsPatientZero ? Infected.PatientZeroColor : Infected.VariantColor(inf.Variant);
            float size = inf.IsPatientZero ? 15f : inf.Variant == InfectedVariant.Brute ? 13f : 11f;
            if (inf.IsChasingPlayer) {
                c = Color.Lerp(c, new Color(1f, 0.2f, 0.2f), pulse);
                size += 2f * pulse;
            }
            Dot(inf.transform.position, c, size, true, null);
            if (inf.IsPatientZero && Skinned) {
                Dot(inf.transform.position + new Vector3(0f, 0f, 14f / scale), Color.white, 18f, true, Skin.IconPatientZero);
            }
        }
        foreach (Pickup p in Pickup.All) {
            if (p.Kind == PickupKind.Coins) continue;
            bool crate = p.Kind == PickupKind.Crate;
            Sprite icon = Skinned ? (crate ? Skin.IconCrate : Skin.IconLoot) : null;
            Dot(p.transform.position, icon != null ? Color.white : (crate ? CrateColor : LootColor), crate ? 22f : 14f, crate, icon);
        }
        for (int i = _used; i < _pool.Count; i++) {
            if (_pool[i].gameObject.activeSelf) _pool[i].gameObject.SetActive(false);
        }

        if (Player.Exists) {
            Transform t = Player.Instance.transform;
            _playerDot.anchoredPosition = Vector2.zero;
            _playerDot.localRotation = Quaternion.Euler(0f, 0f, -t.eulerAngles.y);
            _playerDot.SetAsLastSibling();
        }
    }

    private Vector3 _focus;

    private Vector2 WorldToMap(Vector3 world) {
        Vector3 local = world - _focus;
        float scale = Scale;
        return new Vector2(local.x * scale, local.z * scale);
    }

    private void Dot(Vector3 world, Color color, float size, bool pinToRim, Sprite sprite) {
        Vector2 pos = WorldToMap(world);
        float rim = SIZE * 0.5f - size * 0.6f - 4f;
        if (pos.magnitude > rim) {
            if (!pinToRim) return;
            pos = pos.normalized * rim;
            size *= 0.8f;
        }
        Image img;
        if (_used < _pool.Count) {
            img = _pool[_used];
        }
        else {
            img = CreatePanel("Dot", _dotLayer, color);
            img.raycastTarget = false;
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _pool.Add(img);
        }
        _used++;
        if (!img.gameObject.activeSelf) img.gameObject.SetActive(true);
        img.sprite = sprite != null ? sprite : Circle;
        img.preserveAspect = sprite != null;
        img.color = color;
        RectTransform rt = img.rectTransform;
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = pos;
    }
}
