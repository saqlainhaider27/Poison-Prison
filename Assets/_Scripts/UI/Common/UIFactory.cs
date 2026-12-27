using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class UIFactory {
    private static Font _font;
    private static Font Builtin => _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
    public static Font Font => Skin != null && Skin.BodyFont != null ? Skin.BodyFont : Builtin;
    public static Font TitleFont => Skin != null && Skin.TitleFont != null ? Skin.TitleFont : Font;
    public static bool HasTitleFont => Skin != null && Skin.TitleFont != null;
    public static Color ShadowColor => Skinned ? Skin.Shadow : new Color(0f, 0f, 0f, 0.6f);

    public static readonly Color PanelColor = new Color(0.08f, 0.1f, 0.09f, 0.88f);
    public static readonly Color ButtonColor = new Color(0.2f, 0.28f, 0.22f, 1f);
    public static readonly Color ButtonDisabled = new Color(0.22f, 0.22f, 0.22f, 1f);
    public static readonly Color Accent = new Color(0.55f, 1f, 0.45f);
    public static readonly Color Gold = new Color(1f, 0.83f, 0.3f);

    public enum ButtonStyle { Wood, Red, Grey, Parchment }

    public static UISkin Skin => UISkin.Current;
    public static bool Skinned => Skin != null;
    public static Color Ink => Skinned ? Skin.InkDark : Color.white;
    public static Color InkLight => Skinned ? Skin.InkLight : Color.white;

    public static Sprite Sp(Func<UISkin, Sprite> pick) => Skin != null ? pick(Skin) : null;

    public static Image SkinPanel(string name, Transform parent, Func<UISkin, Sprite> pick, Color fallback, float ppu = 1f, Color? tint = null) {
        Sprite sprite = Sp(pick);
        Image img = CreatePanel(name, parent, sprite != null ? (tint ?? Color.white) : fallback);
        img.raycastTarget = false;
        if (sprite != null) {
            img.sprite = sprite;
            img.type = sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            img.pixelsPerUnitMultiplier = ppu;
            if (img.type == Image.Type.Simple) img.preserveAspect = true;
        }
        return img;
    }

    public static Image SkinTiled(string name, Transform parent, Func<UISkin, Sprite> pick, Color tint, float ppu = 1f) {
        Sprite sprite = Sp(pick);
        Image img = CreatePanel(name, parent, sprite != null ? tint : Color.clear);
        img.raycastTarget = false;
        if (sprite != null) {
            img.sprite = sprite;
            img.type = Image.Type.Tiled;
            img.pixelsPerUnitMultiplier = ppu;
        }
        return img;
    }

    // An item or stat picture; hidden while it has no sprite.
    public static Image CreateIcon(string name, Transform parent, Sprite sprite = null) {
        Image icon = CreatePanel(name, parent, Color.white);
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.SetIcon(sprite);
        return icon;
    }

    public static void SetIcon(this Image icon, Sprite sprite) {
        icon.sprite = sprite;
        icon.enabled = sprite != null;
    }

    public static Text InkLabel(string name, Transform parent, string text, int size, TextAnchor align, FontStyle style = FontStyle.Normal) {
        Text t = CreateLabel(name, parent, text, size, align, Ink, style);
        if (Skinned) NoShadow(t);
        return t;
    }

    public static Text Title(string name, Transform parent, string text, int size, TextAnchor align, Color color, bool shadow = true) {
        Text t = CreateLabel(name, parent, text, size, align, color, FontStyle.Bold);
        if (!shadow) NoShadow(t);
        else if (Skinned) {
            Shadow s = t.GetComponent<Shadow>();
            s.effectDistance = new Vector2(0f, -Mathf.Max(2f, size * 0.07f));
        }
        return t;
    }

    public static void NoShadow(Text t) {
        foreach (Shadow s in t.GetComponents<Shadow>()) UnityEngine.Object.Destroy(s);
    }

    public static Canvas CreateCanvas(string name, int sortOrder) {
        GameObject go = new GameObject(name, typeof(RectTransform));
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortOrder;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static void EnsureEventSystem() {
        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) {
            return;
        }
        GameObject go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    public static RectTransform NewRect(string name, Transform parent) {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size) {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    public static RectTransform Stretch(this RectTransform rt, float padding = 0f) {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(padding, padding);
        rt.offsetMax = new Vector2(-padding, -padding);
        return rt;
    }

    public static Image CreatePanel(string name, Transform parent, Color color) {
        RectTransform rt = NewRect(name, parent);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    public static Text CreateLabel(string name, Transform parent, string text, int size, TextAnchor align, Color color, FontStyle style = FontStyle.Normal) {
        RectTransform rt = NewRect(name, parent);
        Text t = rt.gameObject.AddComponent<Text>();
        bool bold = style == FontStyle.Bold || style == FontStyle.BoldAndItalic;
        t.font = bold ? TitleFont : Font;
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.fontStyle = Skin != null && Skin.BodyFont != null ? (style == FontStyle.BoldAndItalic ? FontStyle.Italic : style == FontStyle.Bold ? FontStyle.Normal : style) : style;
        t.lineSpacing = 0.95f;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        if (Skinned) {
            Shadow shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = ShadowColor;
            shadow.effectDistance = new Vector2(0f, -2f);
        }
        else {
            Outline outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.6f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }
        return t;
    }

    public static Button CreateButton(string name, Transform parent, string text, int fontSize, Action onClick, out Text label) {
        return CreateButton(name, parent, text, fontSize, onClick, out label, ButtonStyle.Wood);
    }

    public static Button CreateButton(string name, Transform parent, string text, int fontSize, Action onClick, out Text label, ButtonStyle style, float ppu = 1f) {
        Func<UISkin, Sprite> pick = style == ButtonStyle.Red ? (Func<UISkin, Sprite>)(k => k.ButtonRed)
            : style == ButtonStyle.Grey ? k => k.ButtonGrey
            : style == ButtonStyle.Parchment ? k => k.Parchment
            : k => k.Button;
        Image img = SkinPanel(name, parent, pick, ButtonColor, ppu);
        img.raycastTarget = true;
        Button b = img.gameObject.AddComponent<Button>();
        ColorBlock colors = b.colors;
        colors.highlightedColor = new Color(1f, 0.92f, 0.78f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.7f);
        b.colors = colors;
        b.onClick.AddListener(() => { SFX.Play(SFX.Click, 0.7f); onClick?.Invoke(); });
        bool lightFace = Skinned && (style == ButtonStyle.Parchment || style == ButtonStyle.Wood);
        label = lightFace
            ? InkLabel("Label", img.transform, text, fontSize, TextAnchor.MiddleCenter, FontStyle.Bold)
            : Title("Label", img.transform, text, fontSize, TextAnchor.MiddleCenter, InkLight);
        label.rectTransform.Stretch(10f);
        label.rectTransform.offsetMin = new Vector2(10f, 8f);
        b.gameObject.AddComponent<ButtonJuice>();
        return b;
    }

    public static Image CreateBar(string name, Transform parent, Color back, Color fill, out RectTransform fillRect, bool small = false) {
        Image bg = SkinPanel(name, parent, k => small ? k.BarSmallBack : k.BarBack, back, small ? 2f : 1.6f, new Color(0.2f, 0.12f, 0.06f, 0.85f));
        RectTransform clip = NewRect("Clip", bg.transform).Stretch(Skinned ? 3f : 2f);
        Image f = SkinPanel("Fill", clip, k => small ? k.BarSmallWhite : k.BarWhite, fill, small ? 2f : 1.6f, fill);
        fillRect = f.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        return f;
    }

    public static void SetBar(RectTransform fillRect, float value) {
        value = Mathf.Clamp01(value);
        fillRect.anchorMax = new Vector2(value, 1f);
        Graphic g = fillRect.GetComponent<Graphic>();
        if (g != null) g.enabled = value > 0.005f;
        RectTransform parent = fillRect.parent as RectTransform;
        if (parent != null) {
            float width = parent.rect.width * value;
            float min = parent.rect.height;
            fillRect.offsetMax = new Vector2(width < min ? min - width : 0f, 0f);
        }
    }
}

public class ButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler {
    public float HoverScale = 1.06f;
    public float PressScale = 0.94f;

    private Selectable _selectable;
    private Vector3 _base = Vector3.one;
    private bool _hover;
    private bool _pressed;
    private bool _selected;
    private float _target = 1f;

    private void Awake() {
        _selectable = GetComponent<Selectable>();
        _base = transform.localScale;
        if (_base.sqrMagnitude < 0.0001f) _base = Vector3.one;
    }

    private void OnDisable() {
        transform.DOKill();
        _hover = false;
        _pressed = false;
        _selected = false;
        _target = 1f;
        transform.localScale = _base;
    }

    private bool Active => _selectable == null || _selectable.interactable;

    private void Refresh() {
        float target = !Active ? 1f : _pressed ? PressScale : (_hover || _selected) ? HoverScale : 1f;
        if (Mathf.Approximately(target, _target) && DOTween.IsTweening(transform)) return;
        bool growing = target > _target;
        _target = target;
        Tweens.Init();
        transform.DOKill();
        float duration = _pressed ? 0.08f : growing ? 0.2f : 0.16f;
        Ease ease = growing && !_pressed ? Ease.OutBack : Ease.OutQuad;
        transform.DOScale(_base * target, duration).SetEase(ease, 1.2f).SetUpdate(true).SetLink(gameObject);
    }

    public void OnPointerEnter(PointerEventData e) {
        _hover = true;
        EventSystem es = EventSystem.current;
        if (Active && es != null && es.currentSelectedGameObject != null && es.currentSelectedGameObject != gameObject)
            es.SetSelectedGameObject(null);
        Refresh();
    }

    public void OnPointerExit(PointerEventData e) {
        _hover = false;
        _pressed = false;
        EventSystem es = EventSystem.current;
        if (es != null && es.currentSelectedGameObject == gameObject) es.SetSelectedGameObject(null);
        Refresh();
    }

    public void OnPointerDown(PointerEventData e) {
        _pressed = true;
        Refresh();
    }

    public void OnPointerUp(PointerEventData e) {
        _pressed = false;
        Refresh();
    }

    public void OnSelect(BaseEventData e) {
        _selected = true;
        Refresh();
    }

    public void OnDeselect(BaseEventData e) {
        _selected = false;
        Refresh();
    }
}
