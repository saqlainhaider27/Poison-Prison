using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UIFactory;

public class SettingsMenu : MonoBehaviour {
    public static bool IsOpen { get; private set; }

    private enum Tab { Graphics, Display, Audio }

    private static SettingsMenu _instance;
    private Canvas _canvas;
    private RectTransform _screen;
    private RectTransform _window;
    private readonly Dictionary<Tab, RectTransform> _pages = new Dictionary<Tab, RectTransform>();
    private readonly Dictionary<Tab, Image> _tabButtons = new Dictionary<Tab, Image>();
    private readonly List<Action> _refreshers = new List<Action>();
    private Tab _tab = Tab.Graphics;
    private Action _onClosed;
    private int _openedFrame;

    private static readonly Color Overlay = new Color(0.06f, 0.04f, 0.02f, 0.78f);
    private static readonly Color TabIdle = new Color(0.72f, 0.66f, 0.6f, 1f);

    public static int ClosedFrame { get; private set; } = -1;

    private void Awake() {
        _instance = this;
    }

    private void Start() {
        EnsureEventSystem();
        _canvas = CreateCanvas("SettingsUI", 85);
        _canvas.transform.SetParent(transform, false);
        BuildMenu();
        _screen.gameObject.SetActive(false);
    }

    private void OnDestroy() {
        if (_instance == this) {
            _instance = null;
            IsOpen = false;
        }
    }

    private void Update() {
        if (!IsOpen || Time.frameCount == _openedFrame) return;
        bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            || (Gamepad.current != null && (Gamepad.current.buttonEast.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame));
        if (back) Close();
    }

    public static void Open(Action onClosed) {
        if (_instance == null || _instance._screen == null || IsOpen) return;
        _instance.OpenInternal(onClosed);
    }

    private void OpenInternal(Action onClosed) {
        _onClosed = onClosed;
        _openedFrame = Time.frameCount;
        IsOpen = true;
        _screen.SetAsLastSibling();
        Tweens.ShowScreen(_screen, _window);
        SelectTab(_tab);
        Canvas.ForceUpdateCanvases();
        RefreshAll();
    }

    public static void Close() {
        if (_instance == null || !IsOpen) return;
        SettingsMenu m = _instance;
        IsOpen = false;
        ClosedFrame = Time.frameCount;
        Action done = m._onClosed;
        m._onClosed = null;
        Tweens.HideScreen(m._screen, m._window);
        done?.Invoke();
    }

    private void BuildMenu() {
        Image bg = CreatePanel("Settings", _canvas.transform, Overlay);
        bg.raycastTarget = true;
        _screen = bg.rectTransform.Stretch();
        SkinTiled("Pattern", _screen, k => k.PatternDiagonal, new Color(1f, 1f, 1f, 0.05f), 0.5f).rectTransform.Stretch();

        Image window = SkinPanel("Window", _screen, k => k.WoodCorners, new Color(0.06f, 0.05f, 0.04f, 0.92f), 0.8f);
        window.raycastTarget = true;
        window.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -16), new Vector2(1180, 900));
        _window = window.rectTransform;

        Image plate = SkinPanel("Header", window.transform, k => k.Button, ButtonColor, 0.55f);
        plate.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(460, 92));
        Text title = Skinned
            ? Title("Title", plate.transform, "SETTINGS", 42, TextAnchor.MiddleCenter, Ink, false)
            : Title("Title", plate.transform, "SETTINGS", 42, TextAnchor.MiddleCenter, InkLight);
        title.rectTransform.Stretch(10f);

        RectTransform tabs = NewRect("Tabs", window.transform);
        tabs.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -66), new Vector2(900, 78));
        AddTab(tabs, Tab.Graphics, "Graphics", 0);
        AddTab(tabs, Tab.Display, "Display", 1);
        AddTab(tabs, Tab.Audio, "Audio", 2);

        Image inner = SkinPanel("Body", window.transform, k => k.Parchment, new Color(0.9f, 0.85f, 0.75f, 1f), 1.1f);
        RectTransform body = inner.rectTransform;
        body.anchorMin = new Vector2(0, 0);
        body.anchorMax = new Vector2(1, 1);
        body.offsetMin = new Vector2(48, 150);
        body.offsetMax = new Vector2(-48, -156);

        _pages[Tab.Graphics] = BuildGraphicsPage(body);
        _pages[Tab.Display] = BuildDisplayPage(body);
        _pages[Tab.Audio] = BuildAudioPage(body);

        Button reset = CreateButton("Reset", window.transform, "Reset to defaults", 28, () => {
            GameSettings.ResetAll();
            RefreshAll();
        }, out _, ButtonStyle.Wood, 0.6f);
        reset.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-250, 44), new Vector2(420, 88));

        Button resume = CreateButton("Back", window.transform, "Back", 34, Close, out _, ButtonStyle.Red, 0.6f);
        resume.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(250, 44), new Vector2(420, 88));
    }

    private void AddTab(RectTransform parent, Tab tab, string text, int index) {
        Button b = CreateButton(tab + "Tab", parent, text, 30, () => SelectTab(tab), out _, ButtonStyle.Wood, 0.6f);
        b.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((index - 1) * 300f, 0), new Vector2(280, 76));
        _tabButtons[tab] = b.GetComponent<Image>();
    }

    private void SelectTab(Tab tab) {
        _tab = tab;
        foreach (var kv in _pages) kv.Value.gameObject.SetActive(kv.Key == tab);
        foreach (var kv in _tabButtons) {
            kv.Value.color = kv.Key == tab ? Color.white : TabIdle;
        }
        Canvas.ForceUpdateCanvases();
        RefreshAll();
    }

    private RectTransform NewPage(RectTransform body, string name) {
        RectTransform page = NewRect(name, body).Stretch(18f);
        VerticalLayoutGroup v = page.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 5f;
        v.childControlHeight = false;
        v.childControlWidth = true;
        v.childForceExpandHeight = false;
        v.childForceExpandWidth = true;
        v.childAlignment = TextAnchor.UpperCenter;
        return page;
    }

    private RectTransform BuildGraphicsPage(RectTransform body) {
        RectTransform p = NewPage(body, "GraphicsPage");
        Stepper(p, "Quality preset", () => GameSettings.PresetNames[GameSettings.S.Preset], dir => {
            int cur = GameSettings.S.Preset;
            int next = cur == (int)GameSettings.Preset.Custom
                ? (dir > 0 ? (int)GameSettings.Preset.Ultra : (int)GameSettings.Preset.Low)
                : Mathf.Clamp(cur + dir, 0, 3);
            if (next == cur) return;
            GameSettings.SetPreset((GameSettings.Preset)next);
            RefreshAll();
        }, () => GameSettings.S.Preset == (int)GameSettings.Preset.Custom || GameSettings.S.Preset > 0,
           () => GameSettings.S.Preset == (int)GameSettings.Preset.Custom || GameSettings.S.Preset < 3, true);
        Ranged(p, "Render resolution", GameSettings.RenderScaleNames, () => GameSettings.S.RenderScale, v => GameSettings.S.RenderScale = v, true);
        Ranged(p, "Shadows", GameSettings.ShadowNames, () => GameSettings.S.Shadows, v => GameSettings.S.Shadows = v, true);
        Ranged(p, "Anti-aliasing", GameSettings.AntiAliasingNames, () => GameSettings.S.AntiAliasing, v => GameSettings.S.AntiAliasing = v, true);
        Toggle(p, "Ambient occlusion", () => GameSettings.S.AmbientOcclusion, () => Custom(() => GameSettings.S.AmbientOcclusion = !GameSettings.S.AmbientOcclusion));
        Toggle(p, "Bloom glow", () => GameSettings.S.Bloom, () => Custom(() => GameSettings.S.Bloom = !GameSettings.S.Bloom));
        Toggle(p, "Depth of field", () => GameSettings.S.DepthOfField, () => Custom(() => GameSettings.S.DepthOfField = !GameSettings.S.DepthOfField));
        Toggle(p, "Motion blur", () => GameSettings.S.MotionBlur, () => Custom(() => GameSettings.S.MotionBlur = !GameSettings.S.MotionBlur));
        Toggle(p, "Film grain", () => GameSettings.S.FilmGrain, () => Custom(() => GameSettings.S.FilmGrain = !GameSettings.S.FilmGrain));
        return p;
    }

    private RectTransform BuildDisplayPage(RectTransform body) {
        RectTransform p = NewPage(body, "DisplayPage");
        Ranged(p, "Brightness", GameSettings.BrightnessNames, () => GameSettings.S.Brightness, v => GameSettings.S.Brightness = v, false);
        Toggle(p, "Outbreak screen effects", () => GameSettings.S.OutbreakEffects, () => Commit(() => GameSettings.S.OutbreakEffects = !GameSettings.S.OutbreakEffects));
        Toggle(p, "V-Sync", () => GameSettings.S.VSync, () => Commit(() => GameSettings.S.VSync = !GameSettings.S.VSync));
        Ranged(p, "Frame rate limit", GameSettings.FrameCapNames, () => GameSettings.S.FrameCap, v => GameSettings.S.FrameCap = v, false);
        if (!Application.isMobilePlatform) {
            Toggle(p, "Fullscreen", () => GameSettings.S.Fullscreen, () => Commit(() => GameSettings.S.Fullscreen = !GameSettings.S.Fullscreen));
        }
        return p;
    }

    private RectTransform BuildAudioPage(RectTransform body) {
        RectTransform p = NewPage(body, "AudioPage");
        Volume(p, "Master volume", () => GameSettings.S.Master, v => GameSettings.S.Master = v);
        Volume(p, "Music", () => GameSettings.S.Music, v => GameSettings.S.Music = v);
        Volume(p, "Sound effects", () => GameSettings.S.Sfx, v => GameSettings.S.Sfx = v);
        Volume(p, "Ambience", () => GameSettings.S.Ambience, v => GameSettings.S.Ambience = v);
        return p;
    }

    private void Ranged(RectTransform page, string label, string[] names, Func<int> get, Action<int> set, bool custom) {
        Stepper(page, label, () => names[Mathf.Clamp(get(), 0, names.Length - 1)], dir => {
            int next = Mathf.Clamp(get() + dir, 0, names.Length - 1);
            if (next == get()) return;
            if (custom) Custom(() => set(next));
            else Commit(() => set(next));
        }, () => get() > 0, () => get() < names.Length - 1, false);
    }

    private void Custom(Action change) {
        change();
        GameSettings.MarkCustom();
        GameSettings.Commit();
        RefreshAll();
    }

    private void Commit(Action change) {
        change();
        GameSettings.Commit();
        RefreshAll();
    }

    private void Volume(RectTransform page, string label, Func<int> get, Action<int> set) {
        RectTransform row = Row(page, label, false);
        Image bar = CreateBar("Bar", row, new Color(0, 0, 0, 0.35f), new Color(0.45f, 0.75f, 0.3f), out RectTransform fill);
        RectTransform barRoot = bar.rectTransform.parent == row ? bar.rectTransform : (RectTransform)bar.rectTransform.parent;
        while (barRoot.parent != row) barRoot = (RectTransform)barRoot.parent;
        barRoot.Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(ValueRight - 10f, 0), new Vector2(ValueWidth - 20f, 26));
        Text value = InkLabel("Value", row, "", 26, TextAnchor.MiddleRight, FontStyle.Bold);
        value.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(LeftArrowRight - ArrowSize - 14f, 0), new Vector2(110, 50));
        Button down = Arrow(row, false, LeftArrowRight, () => Commit(() => set(Mathf.Clamp(get() - 1, 0, 10))));
        Button up = Arrow(row, true, RightArrowRight, () => Commit(() => set(Mathf.Clamp(get() + 1, 0, 10))));
        _refreshers.Add(() => {
            value.text = get() * 10 + "%";
            SetBar(fill, get() / 10f);
            SetArrow(down, get() > 0);
            SetArrow(up, get() < 10);
        });
    }

    private void Toggle(RectTransform page, string label, Func<bool> get, Action flip) {
        Stepper(page, label, () => get() ? "On" : "Off", _ => flip(), null, null, false);
    }

    private void Stepper(RectTransform page, string label, Func<string> value, Action<int> step, Func<bool> canDown, Func<bool> canUp, bool highlight) {
        RectTransform row = Row(page, label, highlight);
        Text v = InkLabel("Value", row, "", 28, TextAnchor.MiddleCenter, FontStyle.Bold);
        v.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(ValueRight, 0), new Vector2(ValueWidth, 50));
        Button down = Arrow(row, false, LeftArrowRight, () => step(-1));
        Button up = Arrow(row, true, RightArrowRight, () => step(1));
        _refreshers.Add(() => {
            v.text = value();
            SetArrow(down, canDown == null || canDown());
            SetArrow(up, canUp == null || canUp());
        });
    }

    private static void SetArrow(Button b, bool on) {
        b.interactable = on;
        CanvasGroup g = b.GetComponent<CanvasGroup>();
        if (g == null) g = b.gameObject.AddComponent<CanvasGroup>();
        g.alpha = on ? 1f : 0.35f;
    }

    private RectTransform Row(RectTransform page, string label, bool highlight) {
        RectTransform row = NewRect(label, page);
        row.sizeDelta = new Vector2(0, 54);
        Image strip = CreatePanel("Strip", row, highlight ? new Color(0.55f, 0.32f, 0.12f, 0.22f) : new Color(0.36f, 0.22f, 0.11f, 0.08f));
        strip.raycastTarget = false;
        strip.rectTransform.Stretch();
        Text l = InkLabel("Label", row, label, 28, TextAnchor.MiddleLeft, highlight ? FontStyle.Bold : FontStyle.Normal);
        l.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(420, 50));
        return row;
    }

    private const float ArrowSize = 50f;
    private static readonly Color ArrowColor = new Color(0.36f, 0.22f, 0.12f, 1f);
    private static readonly Color ArrowHover = new Color(0.72f, 0.38f, 0.12f, 1f);
    private const float ArrowGap = 12f;
    private const float ValueWidth = 260f;
    private const float RightArrowRight = -14f;
    private const float ValueRight = RightArrowRight - ArrowSize - ArrowGap;
    private const float LeftArrowRight = ValueRight - ValueWidth - ArrowGap;

    private Button Arrow(RectTransform row, bool right, float rightEdge, Action onClick) {
        Button b = CreateButton(right ? "ArrowRight" : "ArrowLeft", row, "", 10, onClick, out Text label, ButtonStyle.Wood, 0.45f);
        label.gameObject.SetActive(false);
        b.GetComponent<RectTransform>().Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(rightEdge, 0), new Vector2(ArrowSize, ArrowSize));
        Image hit = b.GetComponent<Image>();
        hit.sprite = null;
        hit.color = new Color(0f, 0f, 0f, 0f);
        Image icon = CreatePanel("Icon", b.transform, Color.white);
        icon.sprite = TriangleSprite();
        icon.raycastTarget = false;
        icon.preserveAspect = true;
        icon.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f));
        b.targetGraphic = icon;
        ColorBlock colors = b.colors;
        colors.normalColor = ArrowColor;
        colors.highlightedColor = ArrowHover;
        colors.selectedColor = ArrowColor;
        colors.pressedColor = ArrowHover * 0.8f;
        colors.disabledColor = ArrowColor;
        b.colors = colors;
        icon.rectTransform.localScale = new Vector3(right ? 1f : -1f, 1f, 1f);
        return b;
    }

    private static Sprite _triangle;

    private static Sprite TriangleSprite() {
        if (_triangle != null) return _triangle;
        const int S = 64;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[S * S];
        Vector2 a = new Vector2(0.16f, 0.06f), b = new Vector2(0.16f, 0.94f), c = new Vector2(0.92f, 0.5f);
        float aa = 1.5f / S;
        for (int y = 0; y < S; y++) {
            for (int x = 0; x < S; x++) {
                Vector2 p = new Vector2((x + 0.5f) / S, (y + 0.5f) / S);
                float d = Mathf.Min(EdgeDistance(p, a, b), Mathf.Min(EdgeDistance(p, b, c), EdgeDistance(p, c, a)));
                float alpha = Mathf.Clamp01(d / aa + 0.5f);
                px[y * S + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        _triangle = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        return _triangle;
    }

    private static float EdgeDistance(Vector2 p, Vector2 from, Vector2 to) {
        Vector2 e = to - from;
        Vector2 n = new Vector2(e.y, -e.x).normalized;
        return Vector2.Dot(p - from, n);
    }

    private void RefreshAll() {
        foreach (Action r in _refreshers) r();
    }

    private static Sprite _gear;

    public static Sprite GearSprite() {
        if (_gear != null) return _gear;
        const int S = 128;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[S * S];
        float aa = 2f / S;
        for (int y = 0; y < S; y++) {
            for (int x = 0; x < S; x++) {
                float u = (x + 0.5f) / S * 2f - 1f;
                float w = (y + 0.5f) / S * 2f - 1f;
                float r = Mathf.Sqrt(u * u + w * w);
                float a = Mathf.Atan2(w, u);
                float tooth = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.25f, 0.25f, Mathf.Cos(a * 8f)));
                float outer = Mathf.Lerp(0.66f, 0.92f, tooth);
                float alpha = Mathf.Clamp01((outer - r) / aa) * Mathf.Clamp01((r - 0.3f) / aa);
                px[y * S + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        _gear = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        return _gear;
    }
}
