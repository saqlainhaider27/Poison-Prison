using System.Collections.Generic;
using UnityEngine;

public static class FloatingText {
    private struct Entry {
        public string Text;
        public Vector3 Position;
        public Color Color;
        public float Start;
        public float Duration;
        public int Size;
    }

    private static readonly List<Entry> _entries = new List<Entry>();
    private static GUIStyle _style;

    public static void Spawn(string text, Vector3 worldPos, Color color, float duration = 1f, int size = 20) {
        if (_entries.Count > 60) _entries.RemoveAt(0);
        _entries.Add(new Entry {
            Text = text, Position = worldPos, Color = color, Start = Time.time, Duration = duration, Size = size,
        });
    }

    public static void Clear() => _entries.Clear();

    public static void Draw(Camera cam) {
        if (_style == null) {
            _style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, font = UIFactory.TitleFont, fontStyle = UIFactory.HasTitleFont ? FontStyle.Normal : FontStyle.Bold };
        }
        float scale = Screen.height / 1080f;
        for (int i = _entries.Count - 1; i >= 0; i--) {
            Entry e = _entries[i];
            float t = (Time.time - e.Start) / e.Duration;
            if (t >= 1f || t < 0f) {
                _entries.RemoveAt(i);
                continue;
            }
            Vector3 sp = cam.WorldToScreenPoint(e.Position + Vector3.up * (t * 1.5f));
            if (sp.z <= 0f) continue;
            float pop = t < 0.15f ? Mathf.Lerp(1.5f, 1f, t / 0.15f) : 1f;
            _style.fontSize = Mathf.RoundToInt(e.Size * pop * Mathf.Max(0.6f, scale));
            Rect r = new Rect(sp.x - 200, Screen.height - sp.y - 20, 400, 40);
            float a = 1f - Mathf.Clamp01((t - 0.6f) / 0.4f);
            _style.normal.textColor = new Color(0, 0, 0, 0.6f * a);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), e.Text, _style);
            Color c = e.Color;
            c.a = a;
            _style.normal.textColor = c;
            GUI.Label(r, e.Text, _style);
        }
    }
}
