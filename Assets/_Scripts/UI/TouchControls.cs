using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;
using static UIFactory;

public class TouchControls : MonoBehaviour {
    private const float BASE_SIZE = 230f;
    private const float KNOB_SIZE = 104f;
    private const float REST_INSET = 210f;

    public const string PREF_KEY = "PoisonPrison.TouchControls";

    public static bool Enabled { get; private set; }
    public static event Action<bool> EnabledChanged;
    public static bool HasSavedChoice => PlayerPrefs.HasKey(PREF_KEY);

    private RectTransform _root;
    private TouchStick _move;
    private readonly List<GameObject> _keyBadges = new List<GameObject>();

    public static bool SavedOrDetected() {
        if (HasSavedChoice) return PlayerPrefs.GetInt(PREF_KEY) == 1;
        return Application.isMobilePlatform || Touchscreen.current != null;
    }

    public static void SetEnabled(bool on, bool save = true) {
        if (save) {
            PlayerPrefs.SetInt(PREF_KEY, on ? 1 : 0);
            PlayerPrefs.Save();
        }
        if (Enabled == on) return;
        Enabled = on;
        EnabledChanged?.Invoke(on);
    }


    public void Build(RectTransform hudRoot, RectTransform hotbar) {
        _root = NewRect("TouchControls", hudRoot).Stretch();
        _root.SetAsFirstSibling();

        Image tap = CreatePanel("TapZone", _root, new Color(1f, 1f, 1f, 0f));
        tap.raycastTarget = true;
        tap.rectTransform.Stretch();
        tap.gameObject.AddComponent<TapZone>();

        _move = CreateStick("MoveZone", "<Gamepad>/leftStick", new Vector2(0f, 0f), new Vector2(0.3f, 0.6f), new Vector2(0f, 0f), new Vector2(REST_INSET, REST_INSET), Color.white, "MOVE");
        _move.Radius = 100f;

        if (hotbar != null) {
            for (int i = 0; i < hotbar.childCount; i++) {
                Transform slot = hotbar.GetChild(i);
                Transform badge = slot.Find("KeyBadge");
                if (badge != null) _keyBadges.Add(badge.gameObject);
            }
        }

        Enabled = SavedOrDetected();
        EnabledChanged += Apply;
        Apply(Enabled);
    }

    public static void MakeHotbarButton(GameObject slot, string controlPath) {
        Image img = slot.GetComponent<Image>();
        if (img != null) img.raycastTarget = true;
        OnScreenButton button = slot.AddComponent<OnScreenButton>();
        button.controlPath = controlPath;
    }

    private void OnDestroy() {
        EnabledChanged -= Apply;
    }

    private void Apply(bool on) {
        if (_root == null) return;
        _root.gameObject.SetActive(on);
        foreach (GameObject badge in _keyBadges) {
            if (badge != null) badge.SetActive(!on);
        }
    }

    private void Update() {
        Touchscreen touch = Touchscreen.current;
        if (!Enabled && !HasSavedChoice && touch != null && touch.primaryTouch.press.wasPressedThisFrame) {
            SetEnabled(true, false);
        }
    }

    private TouchStick CreateStick(string name, string path, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 rest, Color knobTint, string label) {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.SetActive(false);
        RectTransform zone = (RectTransform)go.transform;
        zone.SetParent(_root, false);
        zone.anchorMin = anchorMin;
        zone.anchorMax = anchorMax;
        zone.pivot = pivot;
        zone.offsetMin = Vector2.zero;
        zone.offsetMax = Vector2.zero;
        Image hit = go.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        hit.raycastTarget = true;

        RectTransform stickBase = NewRect("Base", zone);
        stickBase.anchorMin = stickBase.anchorMax = pivot;
        stickBase.pivot = new Vector2(0.5f, 0.5f);
        stickBase.sizeDelta = new Vector2(BASE_SIZE, BASE_SIZE);
        Image ring = SkinPanel("Ring", stickBase, k => k.RoundDark, new Color(0f, 0f, 0f, 0.35f), 1f, new Color(1f, 1f, 1f, 0.55f));
        if (!Skinned) ring.sprite = Minimap.Circle;
        ring.rectTransform.Stretch();

        Image knob = SkinPanel("Knob", stickBase, k => k.Round, new Color(1f, 1f, 1f, 0.8f), 1f, knobTint);
        if (!Skinned) knob.sprite = Minimap.Circle;
        RectTransform knobRect = knob.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(KNOB_SIZE, KNOB_SIZE));
        Text t = CreateLabel("Label", knobRect, label, 22, TextAnchor.MiddleCenter, Ink, FontStyle.Bold);
        NoShadow(t);
        t.rectTransform.Stretch();

        TouchStick stick = go.AddComponent<TouchStick>();
        stick.controlPath = path;
        stick.Base = stickBase;
        stick.Knob = knobRect;
        stick.RestPosition = rest;
        go.SetActive(true);
        return stick;
    }
}
