using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UIFactory;

public class PauseMenu : MonoBehaviour {
    public static bool IsPaused { get; private set; }

    private static readonly Color Overlay = new Color(0.06f, 0.04f, 0.02f, 0.72f);

    private Canvas _canvas;
    private RectTransform _button;
    private RectTransform _screen;
    private RectTransform _window;
    private RectTransform _buttons;
    private float _prevTimeScale = 1f;
    private GameObject _firstButton;

    private void Start() {
        EnsureEventSystem();
        _canvas = CreateCanvas("PauseUI", 75);
        _canvas.transform.SetParent(transform, false);
        BuildButton();
        BuildScreen();
        _screen.gameObject.SetActive(false);
    }

    private void OnDestroy() {
        if (IsPaused) {
            IsPaused = false;
            Time.timeScale = _prevTimeScale;
        }
    }

    private static bool InWave() {
        GameManager gm = GameManager.Instance;
        return gm != null && (gm.State == GameState.Playing || gm.State == GameState.Countdown);
    }

    private static bool CanPause() {
        GameManager gm = GameManager.Instance;
        return InWave() || (gm != null && (gm.State == GameState.Draft || gm.State == GameState.Shop));
    }

    private void Update() {
        bool canPause = CanPause();
        bool showButton = InWave() && !IsPaused;
        if (_button != null && _button.gameObject.activeSelf != showButton) {
            _button.gameObject.SetActive(showButton);
            if (showButton) {
                _button.localScale = Vector3.zero;
                _button.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(_button.gameObject);
            }
        }

        if (IsPaused && !SettingsMenu.IsOpen && _firstButton != null && UnityEngine.EventSystems.EventSystem.current != null
            && UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject == null && MenuNav.WantsSelection()) {
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(_firstButton);
        }
        if (SettingsMenu.IsOpen || SettingsMenu.ClosedFrame == Time.frameCount) return;
        bool toggle = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
        if (!toggle) return;
        if (IsPaused) Resume();
        else if (canPause) Pause();
    }

    private void OnApplicationFocus(bool focus) {
        if (!focus && !Application.isEditor && !IsPaused && InWave()) Pause();
    }

    private void OnApplicationPause(bool paused) {
        if (paused && !IsPaused && InWave()) Pause();
    }

    public void Pause() {
        if (IsPaused || _screen == null) return;
        IsPaused = true;
        _prevTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        AudioListener.pause = false;
        SFX.Play(SFX.Click, 0.6f);
        Tweens.ShowScreen(_screen, _window);
        Tweens.Stagger(_buttons, 0.08f, 0.05f, new Vector2(0, -24));
    }

    public void Resume() {
        if (!IsPaused) return;
        if (SettingsMenu.IsOpen) SettingsMenu.Close();
        IsPaused = false;
        Time.timeScale = _prevTimeScale;
        if (UnityEngine.EventSystems.EventSystem.current != null) UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        Tweens.HideScreen(_screen, _window);
    }

    private void BuildButton() {
        Button b = CreateButton("PauseButton", _canvas.transform, "", 10, Pause, out Text label, ButtonStyle.Wood, 0.5f);
        label.gameObject.SetActive(false);
        _button = b.GetComponent<RectTransform>();
        _button.Place(new Vector2(1, 1), new Vector2(1, 1),
            new Vector2(-GameHUD.MARGIN - GameHUD.MINIMAP_SIZE - 14f, -GameHUD.MARGIN - 6f), new Vector2(84, 84));
        Image icon = CreatePanel("Icon", _button, Ink);
        icon.sprite = PauseSprite();
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.rectTransform.Stretch(22f);
        icon.rectTransform.offsetMin = new Vector2(22f, 26f);
        _button.gameObject.SetActive(false);
    }

    private void BuildScreen() {
        Image bg = CreatePanel("Pause", _canvas.transform, Overlay);
        bg.raycastTarget = true;
        _screen = bg.rectTransform.Stretch();
        SkinTiled("Pattern", _screen, k => k.PatternDiagonal, new Color(1f, 1f, 1f, 0.05f), 0.5f).rectTransform.Stretch();

        Image window = SkinPanel("Window", _screen, k => k.WoodCorners, new Color(0.06f, 0.05f, 0.04f, 0.92f), 0.8f);
        window.raycastTarget = true;
        _window = window.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(640, 720));

        Image plate = SkinPanel("Header", window.transform, k => k.Button, ButtonColor, 0.55f);
        plate.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(380, 92));
        Text title = Skinned
            ? Title("Title", plate.transform, "PAUSED", 42, TextAnchor.MiddleCenter, Ink, false)
            : Title("Title", plate.transform, "PAUSED", 42, TextAnchor.MiddleCenter, InkLight);
        title.rectTransform.Stretch(10f);
        title.rectTransform.offsetMin = new Vector2(10f, 14f);

        _buttons = NewRect("Buttons", window.transform);
        _buttons.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -86), new Vector2(460, 440));
        float y = 0f;
        AddButton("Resume", ButtonStyle.Red, Resume, ref y);
        AddButton("Settings", ButtonStyle.Wood, () => SettingsMenu.Open(null), ref y);
        AddButton("Main Menu", ButtonStyle.Wood, () => {
            IsPaused = false;
            GameManager.Instance.QuitToMenu();
        }, ref y);
        if (!Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer) {
            AddButton("Quit Game", ButtonStyle.Wood, GameManager.QuitGame, ref y);
        }

        Text note = CreateLabel("Note", window.transform,
            "Your run is saved after every wave.\n<size=18>Move  WASD / Left stick     Throw  Mouse / RT     Items  1-4 / D-pad</size>",
            22, TextAnchor.MiddleCenter, InkLight);
        note.supportRichText = true;
        note.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 30), new Vector2(580, 100));
    }

    private void AddButton(string text, ButtonStyle style, System.Action onClick, ref float y) {
        Button b = CreateButton(text, _buttons, text, 34, onClick, out _, style, 0.6f);
        if (_firstButton == null) _firstButton = b.gameObject;
        b.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(440, 92));
        y -= 106f;
    }

    private static Sprite _pause;

    private static Sprite PauseSprite() {
        if (_pause != null) return _pause;
        const int S = 64;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++) {
            for (int x = 0; x < S; x++) {
                float u = (x + 0.5f) / S;
                float v = (y + 0.5f) / S;
                bool bar = v > 0.12f && v < 0.88f && ((u > 0.18f && u < 0.4f) || (u > 0.6f && u < 0.82f));
                px[y * S + x] = new Color32(255, 255, 255, (byte)(bar ? 255 : 0));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        _pause = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        return _pause;
    }
}
