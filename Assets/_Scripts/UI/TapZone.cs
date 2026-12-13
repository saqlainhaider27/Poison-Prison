using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class TapZone : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler {
    public static bool Held { get; private set; }
    public static Vector2 ScreenPosition { get; private set; }
    public static event Action<Vector2> Tapped;

    private int _pointerId = int.MinValue;

    public void OnPointerDown(PointerEventData eventData) {
        if (_pointerId != int.MinValue) return;
        _pointerId = eventData.pointerId;
        Held = true;
        ScreenPosition = eventData.position;
    }

    public void OnDrag(PointerEventData eventData) {
        if (eventData.pointerId != _pointerId) return;
        ScreenPosition = eventData.position;
    }

    public void OnPointerUp(PointerEventData eventData) {
        if (eventData.pointerId != _pointerId) return;
        ScreenPosition = eventData.position;
        Clear();
        Tapped?.Invoke(eventData.position);
    }

    private void OnDisable() => Clear();

    private void Clear() {
        _pointerId = int.MinValue;
        Held = false;
    }
}
