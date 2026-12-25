using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class FloatingText : MonoBehaviour {
    private static FloatingText _host;
    private static readonly Stack<Item> _pool = new Stack<Item>();
    private static readonly List<Item> _active = new List<Item>();

    private RectTransform _root;

    private class Item {
        public RectTransform Rect;
        public Text Label;
        public Vector3 World;
        public float Rise;
        public Sequence Seq;
    }

    private static FloatingText Host {
        get {
            if (_host == null) {
                Tweens.Init();
                Canvas c = UIFactory.CreateCanvas("FloatingText", 45);
                _host = c.gameObject.AddComponent<FloatingText>();
                _host._root = (RectTransform)c.transform;
                _pool.Clear();
                _active.Clear();
            }
            return _host;
        }
    }

    public static void Spawn(string text, Vector3 worldPos, Color color, float duration = 1f, int size = 20) {
        FloatingText host = Host;
        Item item = _pool.Count > 0 ? _pool.Pop() : host.Create();
        if (item.Rect == null) item = host.Create();
        if (_active.Count > 50) Recycle(_active[0]);
        item.Rect.gameObject.SetActive(true);
        item.Label.text = text;
        item.Label.fontSize = Mathf.RoundToInt(size * 1.35f);
        item.Label.color = color;
        item.World = worldPos;
        item.Rise = 0f;
        item.Rect.localScale = Vector3.one * 1.6f;
        _active.Add(item);
        host.Place(item);

        item.Seq?.Kill();
        Item captured = item;
        Sequence s = DOTween.Sequence().SetUpdate(false).SetLink(item.Rect.gameObject);
        s.Append(item.Rect.DOScale(1f, Mathf.Min(0.25f, duration * 0.3f)).SetEase(Ease.OutBack, 2.4f));
        s.Insert(0f, DOTween.To(() => captured.Rise, v => captured.Rise = v, 1.5f, duration).SetEase(Ease.OutCubic));
        s.Insert(duration * 0.6f, item.Label.DOFade(0f, duration * 0.4f).SetEase(Ease.InQuad));
        s.OnComplete(() => Recycle(captured));
        item.Seq = s;
    }

    public static void Clear() {
        for (int i = _active.Count - 1; i >= 0; i--) Recycle(_active[i]);
    }

    private static void Recycle(Item item) {
        item.Seq?.Kill();
        item.Seq = null;
        _active.Remove(item);
        if (item.Rect != null) {
            item.Rect.gameObject.SetActive(false);
            _pool.Push(item);
        }
    }

    private Item Create() {
        Text t = UIFactory.Title("Popup", _root, "", 26, TextAnchor.MiddleCenter, Color.white);
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        Outline o = t.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0f, 0f, 0f, 0.55f);
        o.effectDistance = new Vector2(2f, -2f);
        RectTransform rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(500, 60);
        return new Item { Rect = rt, Label = t };
    }

    private void LateUpdate() {
        for (int i = 0; i < _active.Count; i++) Place(_active[i]);
    }

    private void Place(Item item) {
        Camera cam = Camera.main;
        if (cam == null || item.Rect == null) return;
        Vector3 sp = cam.WorldToScreenPoint(item.World + Vector3.up * item.Rise);
        bool visible = sp.z > 0f;
        if (item.Label.enabled != visible) item.Label.enabled = visible;
        if (!visible) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, sp, null, out Vector2 local);
        item.Rect.anchoredPosition = local;
    }
}
