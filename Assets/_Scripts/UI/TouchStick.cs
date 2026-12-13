using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;

public class TouchStick : OnScreenControl, IPointerDownHandler, IDragHandler, IPointerUpHandler {
    [InputControl(layout = "Vector2")]
    [SerializeField] private string _controlPath;

    public float Radius = 110f;
    public float DeadZone = 0.12f;
    public RectTransform Base;
    public RectTransform Knob;
    public Vector2 RestPosition;

    public event Action<Vector2> Released;
    public event Action Tapped;

    public bool Held => _pointerId != int.MinValue;
    public Vector2 Value { get; private set; }

    private int _pointerId = int.MinValue;
    private Vector2 _origin;
    private float _downTime;
    private float _maxDrag;
    private RectTransform _area;
    private CanvasGroup _group;

    protected override string controlPathInternal {
        get => _controlPath;
        set => _controlPath = value;
    }

    private void Awake() {
        _area = (RectTransform)transform;
        if (Base != null) {
            _group = Base.GetComponent<CanvasGroup>();
            if (_group == null) _group = Base.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
        }
        ResetVisual();
    }

    protected override void OnDisable() {
        Release(false);
        base.OnDisable();
    }

    public void OnPointerDown(PointerEventData eventData) {
        if (Held) return;
        _pointerId = eventData.pointerId;
        _downTime = Time.unscaledTime;
        _maxDrag = 0f;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, eventData.position, eventData.pressEventCamera, out _origin);
        if (Base != null) {
            Base.anchoredPosition = _origin;
            if (_group != null) _group.alpha = 1f;
        }
        UpdateValue(eventData);
    }

    public void OnDrag(PointerEventData eventData) {
        if (eventData.pointerId != _pointerId) return;
        UpdateValue(eventData);
    }

    public void OnPointerUp(PointerEventData eventData) {
        if (eventData.pointerId != _pointerId) return;
        Release(true);
    }

    private void UpdateValue(PointerEventData eventData) {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, eventData.position, eventData.pressEventCamera, out Vector2 local);
        Vector2 delta = Vector2.ClampMagnitude(local - _origin, Radius);
        if (Knob != null) Knob.anchoredPosition = delta;
        Vector2 v = delta / Radius;
        _maxDrag = Mathf.Max(_maxDrag, v.magnitude);
        Value = v.magnitude < DeadZone ? Vector2.zero : v;
        SendValueToControl(Value);
    }

    private void Release(bool notify) {
        if (!Held) return;
        Vector2 last = Value;
        bool tap = _maxDrag < 0.25f && Time.unscaledTime - _downTime < 0.35f;
        _pointerId = int.MinValue;
        Value = Vector2.zero;
        if (isActiveAndEnabled) SendValueToControl(Vector2.zero);
        ResetVisual();
        if (!notify) return;
        if (tap) Tapped?.Invoke();
        else if (last.sqrMagnitude > 0.04f) Released?.Invoke(last);
    }

    private void ResetVisual() {
        if (Base != null) {
            Base.anchoredPosition = RestPosition;
            if (_group != null) _group.alpha = 0.45f;
        }
        if (Knob != null) Knob.anchoredPosition = Vector2.zero;
    }
}
