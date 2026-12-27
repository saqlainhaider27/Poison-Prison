using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static UIFactory;
using static GameHUD;

// Put on any raycast target: after a short hover it shows the name of a stat, or everything about a weapon.
// Holding a finger on it, or selecting it with a gamepad or keyboard, works as well.
public class HoverTip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler {
    public Func<WeaponItem> Weapon;
    public StatDef Stat;
    // What the tooltip sits above; this object when empty.
    public RectTransform Anchor;

    private PointerEventData _touch;

    public static HoverTip Add(Graphic target) {
        target.raycastTarget = true;
        return target.gameObject.AddComponent<HoverTip>();
    }

    public void OnPointerEnter(PointerEventData e) {
        _touch = e is ExtendedPointerEventData { pointerType: UIPointerType.Touch } ? e : null;
        Tooltip.Hover(this);
    }

    public void OnPointerExit(PointerEventData e) => Tooltip.Leave(this);

    public void OnSelect(BaseEventData e) {
        // Clicking also selects, but the pointer is already hovering then.
        if (!(e is PointerEventData)) Tooltip.Hover(this);
    }

    public void OnDeselect(BaseEventData e) => Tooltip.Leave(this);

    private void OnDisable() => Tooltip.Leave(this);

    // A finger held long enough to read the tooltip should not also press the button.
    public void CancelTouchClick() {
        if (_touch != null) _touch.eligibleForClick = false;
        _touch = null;
    }
}

public class Tooltip : MonoBehaviour {
    private const float DELAY = 0.35f;
    private const float FADE = 0.12f;
    private const float WIDTH = 340f;
    private const float PAD = 24f;
    private const float ROW = 34f;
    private const float SPACE = 10f;
    private const float STAT_SPACE = 2f;
    private const float EDGE = 12f;

    private static readonly StatType[] RowIcons = { StatType.CurePower, StatType.AttackSpeed, StatType.Range, StatType.ContactArea };
    private static readonly string[] RowNames = { "Cure per hit", "Time between attacks", "Range", "Contact area" };

    private static Tooltip _instance;

    private Canvas _canvas;
    private RectTransform _panel;
    private CanvasGroup _group;
    private Text _title;
    private Text _rarity;
    private Text _description;
    private RectTransform _rows;
    private readonly Text[] _values = new Text[RowNames.Length];

    private HoverTip _target;
    private WeaponItem _shownWeapon;
    private float _hoverTime;
    private bool _open;

    public static void Hover(HoverTip target) {
        if (_instance == null) _instance = Build();
        if (_instance._target == target) return;
        _instance.Close();
        _instance._target = target;
    }

    public static void Leave(HoverTip target) {
        if (_instance != null && _instance._target == target) _instance.Close();
    }

    private static Tooltip Build() {
        Canvas canvas = CreateCanvas("TooltipUI", 80);
        Destroy(canvas.GetComponent<GraphicRaycaster>());
        Tooltip tip = canvas.gameObject.AddComponent<Tooltip>();
        tip._canvas = canvas;
        tip._panel = SkinPanel("Tooltip", canvas.transform, k => k.Parchment, new Color(0.05f, 0.05f, 0.04f, 0.95f), 1.4f).rectTransform;
        tip._group = tip._panel.gameObject.AddComponent<CanvasGroup>();
        tip._group.alpha = 0f;
        tip._group.blocksRaycasts = false;
        tip._title = Title("Title", tip._panel, "", 25, TextAnchor.MiddleCenter, Ink, false);
        tip._title.horizontalOverflow = HorizontalWrapMode.Overflow;
        tip._rarity = InkLabel("Rarity", tip._panel, "", 18, TextAnchor.MiddleCenter);
        tip._description = InkLabel("Description", tip._panel, "", 19, TextAnchor.UpperCenter);
        tip._rows = NewRect("Rows", tip._panel);
        for (int i = 0; i < RowNames.Length; i++) {
            float y = -i * ROW;
            TopLeft(CreateIcon("Icon", tip._rows, StatInfo.Get(RowIcons[i]).Icon).rectTransform, 0f, y - 3f, 28f, 28f);
            Text label = InkLabel("Name", tip._rows, RowNames[i], 19, TextAnchor.MiddleLeft);
            TopLeft(label.rectTransform, 38f, y, 210f, ROW);
            tip._values[i] = InkLabel("Value", tip._rows, "", 19, TextAnchor.MiddleRight, FontStyle.Bold);
            TopLeft(tip._values[i].rectTransform, WIDTH - PAD * 2f - 90f, y, 90f, ROW);
        }
        return tip;
    }

    private void Close() {
        _target = null;
        _shownWeapon = null;
        _hoverTime = 0f;
        _open = false;
        _group.alpha = 0f;
    }

    // Unscaled time, because the game is paused or slowed on some screens.
    private void LateUpdate() {
        if (_target == null) {
            if (_open) Close();
            return;
        }
        WeaponItem weapon = _target.Weapon?.Invoke();
        if (weapon == null && _target.Stat == null) {
            HoverTip empty = _target;
            Close();
            _target = empty;
            return;
        }
        if (!_open) {
            _hoverTime += Time.unscaledDeltaTime;
            if (_hoverTime < DELAY) return;
            _open = true;
            _target.CancelTouchClick();
            Fill(weapon);
        } else if (weapon != _shownWeapon) {
            Fill(weapon);
        }
        Position();
        _group.alpha = Mathf.MoveTowards(_group.alpha, 1f, Time.unscaledDeltaTime / FADE);
    }

    private void Fill(WeaponItem weapon) {
        _shownWeapon = weapon;
        bool detailed = weapon != null;
        _rarity.gameObject.SetActive(detailed);
        _description.gameObject.SetActive(detailed);
        _rows.gameObject.SetActive(detailed);
        _title.text = detailed ? weapon.Def.Name : _target.Stat.Name;
        if (!detailed) {
            TopStretch(_title.rectTransform, -14f, 34f, 0f);
            _panel.sizeDelta = new Vector2(_title.preferredWidth + PAD * 2f, 62f);
            return;
        }

        WeaponDef def = weapon.Def;
        TopStretch(_title.rectTransform, -18f, 34f, PAD);
        _rarity.text = $"{weapon.Rarity} {def.Family.ToString().ToLower()} weapon";
        TopStretch(_rarity.rectTransform, -50f, 26f, PAD);
        _description.text = def.Description;
        TopStretch(_description.rectTransform, -82f, 0f, PAD);
        _panel.sizeDelta = new Vector2(WIDTH, 0f);
        float descriptionHeight = _description.preferredHeight;
        TopStretch(_description.rectTransform, -82f, descriptionHeight, PAD);
        float rowsTop = 82f + descriptionHeight + 10f;
        TopStretch(_rows, -rowsTop, ROW * RowNames.Length, PAD);
        _values[0].text = $"{weapon.Cure:0.#}";
        _values[1].text = $"{weapon.Cooldown:0.##}s";
        _values[2].text = $"{def.Range:0.#}m";
        _values[3].text = $"{def.Contact:0.#}m";
        _panel.sizeDelta = new Vector2(WIDTH, rowsTop + ROW * RowNames.Length + 20f);
    }

    // Above the hovered element, or below it when there is no room, and always fully on screen.
    private void Position() {
        var corners = new Vector3[4];
        RectTransform anchor = _target.Anchor != null ? _target.Anchor : (RectTransform)_target.transform;
        anchor.GetWorldCorners(corners);
        float scale = _canvas.scaleFactor;
        Vector2 half = _panel.sizeDelta * scale * 0.5f;
        float space = (_shownWeapon != null ? SPACE : STAT_SPACE) * scale;
        float edge = EDGE * scale;
        float x = (corners[0].x + corners[2].x) * 0.5f;
        float y = corners[1].y + space + half.y;
        if (y + half.y > Screen.height - edge) y = corners[0].y - space - half.y;
        x = Mathf.Clamp(x, half.x + edge, Mathf.Max(half.x + edge, Screen.width - half.x - edge));
        y = Mathf.Clamp(y, half.y + edge, Mathf.Max(half.y + edge, Screen.height - half.y - edge));
        _panel.position = new Vector3(x, y, 0f);
    }
}
