using System;
using System.Collections.Generic;
using DG.Tweening;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UIFactory;

public class MainMenu : MonoBehaviour {
    private static readonly Color Toxic = new Color(0.56f, 1f, 0.36f);
    private static readonly Color Cream = new Color(1f, 0.93f, 0.78f);
    private static readonly Color DarkWood = new Color(0.06f, 0.05f, 0.04f, 0.88f);

    private Canvas _canvas;
    private RectTransform _root;
    private RectTransform _shade;
    private RectTransform _titleBlock;
    private RectTransform _poison;
    private RectTransform _prison;
    private RectTransform _tagline;
    private RectTransform _underline;
    private RectTransform _buttons;
    private RectTransform _records;
    private RectTransform _footer;
    private RectTransform _motes;
    private RectTransform _confirm;
    private RectTransform _confirmWindow;
    private Button _firstButton;
    private readonly List<Tween> _loops = new List<Tween>();

    private CinemachineCamera _menuCam;
    private Vector3 _orbitCenter;
    private float _orbitAngle;
    private bool _leaving;
    private CharacterSelect _characters;
    private float _closeUp;
    private Tween _closeUpTween;
    private bool _shown;

    private GameManager _gm;

    private void Start() {
        _gm = GameManager.Instance;
        _gm.OnStateChanged += HandleState;
    }

    private void OnDestroy() {
        if (_gm != null) _gm.OnStateChanged -= HandleState;
        KillLoops();
    }

    private void HandleState(GameState state) {
        if (state != GameState.Menu || _shown) return;
        Prepare();
        _shown = true;
        PlayIntro();
    }

    // Builds the menu and its camera without starting the intro, so it can happen while the screen is still black.
    public void Prepare() {
        if (_root != null) return;
        EnsureEventSystem();
        Tweens.Init();
        _canvas = CreateCanvas("MainMenuUI", 70);
        _canvas.transform.SetParent(transform, false);
        _root = NewRect("Menu", _canvas.transform).Stretch();
        Build();
        SetupCamera();
    }

    private void Update() {
        if (!_shown || _root == null || _leaving) return;
        if (_confirm != null && _confirm.gameObject.activeSelf) {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) CloseConfirm();
            return;
        }
        if (_characters != null && _characters.IsOpen) {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) CloseCharacters();
            return;
        }
        if (SettingsMenu.IsOpen || EventSystem.current == null) return;
        if (MenuNav.WantsSelection() && EventSystem.current.currentSelectedGameObject == null && _firstButton != null) {
            EventSystem.current.SetSelectedGameObject(_firstButton.gameObject);
        }
    }

    private void LateUpdate() {
        if (_menuCam == null) return;
        float a = _orbitAngle * Mathf.Deg2Rad;
        Vector3 pos = _orbitCenter + new Vector3(Mathf.Cos(a) * 30f, 17f, Mathf.Sin(a) * 30f);
        Quaternion look = Quaternion.LookRotation(_orbitCenter + Vector3.up * 1.5f - pos);
        if (_closeUp > 0f && Player.Exists) {
            Transform player = Player.Instance.transform;
            Vector3 near = player.position + player.forward * 4.2f + Vector3.up * 1.7f;
            pos = Vector3.Lerp(pos, near, _closeUp);
            look = Quaternion.Slerp(look, Quaternion.LookRotation(player.position + Vector3.up * 0.95f - near), _closeUp);
        }
        _menuCam.transform.SetPositionAndRotation(pos, look);
    }

    private void SetupCamera() {
        _orbitCenter = Player.Exists ? Player.Instance.transform.position + Vector3.forward * 8f : Vector3.zero;
        CinemachineCamera gameplay = FindAnyObjectByType<CinemachineCamera>();
        var go = new GameObject("MenuCamera");
        _menuCam = go.AddComponent<CinemachineCamera>();
        if (gameplay != null) {
            LensSettings lens = gameplay.Lens;
            lens.FieldOfView = 42f;
            _menuCam.Lens = lens;
        }
        _menuCam.Priority = 100;
        _orbitAngle = 200f;
        LateUpdate();
        _loops.Add(DOTween.To(() => _orbitAngle, v => _orbitAngle = v, _orbitAngle + 360f, 110f)
            .SetEase(Ease.Linear).SetLoops(-1, LoopType.Incremental).SetUpdate(true).SetLink(go));

        CinemachineBrain brain = FindAnyObjectByType<CinemachineBrain>();
        if (brain != null) {
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1.8f);
            brain.IgnoreTimeScale = true;
        }
    }

    private void Build() {
        Image shade = CreatePanel("Shade", _root, Color.white);
        shade.sprite = GradientSprite();
        shade.raycastTarget = false;
        _shade = shade.rectTransform;
        _shade.anchorMin = new Vector2(0, 0);
        _shade.anchorMax = new Vector2(0, 1);
        _shade.pivot = new Vector2(0, 0.5f);
        _shade.sizeDelta = new Vector2(1250, 0);
        _shade.anchoredPosition = Vector2.zero;

        _motes = NewRect("Motes", _root).Stretch();
        BuildMotes();

        _titleBlock = NewRect("Title", _root).Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(130, -70), new Vector2(900, 330));
        Text poison = Title("Poison", _titleBlock, "POISON", 156, TextAnchor.UpperLeft, Toxic);
        _poison = poison.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(900, 170));
        AddOutline(poison, new Color(0.08f, 0.2f, 0.04f, 1f), 5f);
        Text prison = Title("Prison", _titleBlock, "PRISON", 156, TextAnchor.UpperLeft, Cream);
        _prison = prison.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(46, -138), new Vector2(900, 170));
        AddOutline(prison, new Color(0.22f, 0.12f, 0.05f, 1f), 5f);

        Image line = CreatePanel("Underline", _titleBlock, Toxic);
        line.raycastTarget = false;
        _underline = line.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(52, -300), new Vector2(560, 6));
        Text tag = Title("Tagline", _titleBlock, "Cure the village before the plague takes it.", 32, TextAnchor.UpperLeft, Cream);
        _tagline = tag.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(52, -318), new Vector2(900, 44));

        _buttons = NewRect("Buttons", _root).Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(170, -440), new Vector2(480, 520));
        BuildButtons();

        BuildRecords();

        Text version = CreateLabel("Version", _root, $"v{Application.version}", 22, TextAnchor.LowerLeft, new Color(Cream.r, Cream.g, Cream.b, 0.6f));
        _footer = version.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(28, 20), new Vector2(400, 34));

        _characters = new CharacterSelect(_root, BeginNewRun, CloseCharacters);
        BuildConfirm();
    }

    private void BuildButtons() {
        float y = 0f;
        _firstButton = null;
        bool hasRun = SaveSystem.HasRun;
        if (hasRun) {
            SaveSystem.RunSnapshot run = SaveSystem.LoadRun();
            Button cont = MenuButton("Continue", ButtonStyle.Red, Continue, ref y);
            Text sub = CreateLabel("Sub", cont.transform, $"Wave {run.Wave}", 22, TextAnchor.MiddleRight, new Color(1f, 0.92f, 0.8f, 0.85f));
            sub.rectTransform.Stretch();
            sub.rectTransform.offsetMin = new Vector2(20, 8);
            sub.rectTransform.offsetMax = new Vector2(-26, -4);
        }
        Button newGame = MenuButton("New Game", hasRun ? ButtonStyle.Wood : ButtonStyle.Red, NewGame, ref y);
        Text count = CreateLabel("Sub", newGame.transform, $"{Characters.UnlockedCount}/{Characters.All.Count} characters", 20, TextAnchor.MiddleRight, hasRun && Skinned ? Ink : new Color(1f, 0.92f, 0.8f, 0.85f));
        if (hasRun && Skinned) NoShadow(count);
        count.rectTransform.Stretch();
        count.rectTransform.offsetMin = new Vector2(20, 8);
        count.rectTransform.offsetMax = new Vector2(-26, -4);
        MenuButton("Settings", ButtonStyle.Wood, OpenSettings, ref y);
        if (!Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer) {
            MenuButton("Quit", ButtonStyle.Wood, GameManager.QuitGame, ref y);
        }
    }

    private Button MenuButton(string text, ButtonStyle style, Action onClick, ref float y) {
        Button b = CreateButton(text, _buttons, text, 38, () => { if (!_leaving) onClick(); }, out Text label, style, 0.6f);
        label.alignment = TextAnchor.MiddleLeft;
        label.rectTransform.offsetMin = new Vector2(34, 8);
        b.GetComponent<RectTransform>().Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, y), new Vector2(460, 96));
        ButtonJuice juice = b.GetComponent<ButtonJuice>();
        if (juice != null) juice.HoverScale = 1.05f;
        y -= 112f;
        if (_firstButton == null) _firstButton = b;
        return b;
    }

    private void BuildRecords() {
        SaveSystem.Records r = SaveSystem.GetRecords();
        Image card = SkinPanel("Records", _root, k => k.WoodCorners, DarkWood, 0.8f);
        _records = card.rectTransform.Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 40), new Vector2(460, 300));
        Image plate = SkinPanel("Header", card.transform, k => k.Button, ButtonColor, 0.55f);
        plate.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(280, 70));
        Text h = Skinned
            ? Title("Title", plate.transform, "RECORDS", 30, TextAnchor.MiddleCenter, Ink, false)
            : Title("Title", plate.transform, "RECORDS", 30, TextAnchor.MiddleCenter, InkLight);
        h.rectTransform.Stretch(6f);
        h.rectTransform.offsetMin = new Vector2(6f, 10f);

        string body = r.RunsPlayed == 0
            ? "No runs yet.\nSurvive as many waves as you can!"
            : $"Best wave survived  <b>{r.BestWave}</b>\nVillagers cured  <b>{r.TotalCured}</b>\nBest cure combo  <b>x{r.BestCombo}</b>\nRuns won  <b>{r.RunsWon} of {r.RunsPlayed}</b>";
        Text t = CreateLabel("Body", card.transform, body, 26, TextAnchor.MiddleCenter, Cream);
        t.supportRichText = true;
        t.lineSpacing = 1.15f;
        t.rectTransform.Stretch(26f);
        t.rectTransform.offsetMax = new Vector2(-26f, -46f);
    }

    private void BuildConfirm() {
        Image bg = CreatePanel("Confirm", _root, new Color(0.05f, 0.03f, 0.02f, 0.75f));
        bg.raycastTarget = true;
        _confirm = bg.rectTransform.Stretch();
        Image window = SkinPanel("Window", _confirm, k => k.WoodCorners, DarkWood, 0.8f);
        window.raycastTarget = true;
        _confirmWindow = window.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 380));
        Text msg = CreateLabel("Message", window.transform, "Start a new run?\n<size=24>Your saved run will be lost.</size>", 36, TextAnchor.MiddleCenter, Cream);
        msg.supportRichText = true;
        msg.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -50), new Vector2(680, 150));
        Button yes = CreateButton("Yes", window.transform, "New run", 32, () => { CloseConfirm(); OpenCharacters(); }, out _, ButtonStyle.Red, 0.6f);
        yes.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-170, 44), new Vector2(300, 90));
        Button no = CreateButton("No", window.transform, "Cancel", 32, CloseConfirm, out _, ButtonStyle.Wood, 0.6f);
        no.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(170, 44), new Vector2(300, 90));
        _confirm.gameObject.SetActive(false);
    }

    private void BuildMotes() {
        Sprite dot = DotSprite();
        for (int i = 0; i < 22; i++) {
            Image m = CreatePanel("Mote", _motes, new Color(Toxic.r, Toxic.g, Toxic.b, 0f));
            m.sprite = dot;
            m.raycastTarget = false;
            float size = UnityEngine.Random.Range(8f, 22f);
            RectTransform rt = m.rectTransform.Place(new Vector2(0, 0), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            LoopMote(rt, m, UnityEngine.Random.Range(0f, 8f));
        }
    }

    private void LoopMote(RectTransform rt, Image img, float delay) {
        float x = UnityEngine.Random.Range(40f, 1100f);
        float drift = UnityEngine.Random.Range(-90f, 90f);
        float duration = UnityEngine.Random.Range(7f, 13f);
        float peak = UnityEngine.Random.Range(0.25f, 0.7f);
        rt.anchoredPosition = new Vector2(x, -30f);
        Color c = img.color;
        c.a = 0f;
        img.color = c;
        Sequence s = DOTween.Sequence().SetUpdate(true).SetDelay(delay).SetLink(rt.gameObject);
        s.Append(rt.DOAnchorPos(new Vector2(x + drift, 1110f), duration).SetEase(Ease.InOutSine));
        s.Insert(0f, img.DOFade(peak, duration * 0.25f));
        s.Insert(duration * 0.7f, img.DOFade(0f, duration * 0.3f));
        s.OnComplete(() => LoopMote(rt, img, UnityEngine.Random.Range(0f, 2f)));
        _loops.Add(s);
    }

    private void PlayIntro() {
        Fade(_shade, 0f);
        _shade.GetComponent<CanvasGroup>().DOFade(1f, 0.9f).SetEase(Ease.OutQuad).SetUpdate(true);

        DropIn(_poison, 0.25f);
        DropIn(_prison, 0.4f);
        _underline.localScale = new Vector3(0f, 1f, 1f);
        _underline.DOScaleX(1f, 0.6f).SetDelay(0.75f).SetEase(Ease.OutCubic).SetUpdate(true);
        Fade(_tagline, 0f);
        _tagline.GetComponent<CanvasGroup>().DOFade(1f, 0.6f).SetDelay(0.9f).SetUpdate(true);

        Tweens.Stagger(_buttons, 0.85f, 0.08f, new Vector2(-90f, 0f));

        Vector2 rec = _records.anchoredPosition;
        _records.anchoredPosition = rec + new Vector2(560f, 0f);
        _records.DOAnchorPos(rec, 0.7f).SetDelay(1.1f).SetEase(Ease.OutBack, 1.1f).SetUpdate(true);
        Fade(_footer, 0f);
        _footer.GetComponent<CanvasGroup>().DOFade(1f, 0.5f).SetDelay(1.3f).SetUpdate(true);

        _loops.Add(_titleBlock.DOAnchorPosY(_titleBlock.anchoredPosition.y - 10f, 2.6f).SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo).SetDelay(1.2f).SetUpdate(true));
        _loops.Add(_poison.DORotate(new Vector3(0, 0, 1.2f), 3.4f).From(new Vector3(0, 0, -1.2f)).SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo).SetDelay(1.4f).SetUpdate(true));

        DOVirtual.DelayedCall(1f, () => {
            if (Gamepad.current != null && _firstButton != null && EventSystem.current != null) {
                EventSystem.current.SetSelectedGameObject(_firstButton.gameObject);
            }
        }).SetUpdate(true).SetLink(gameObject);
    }

    private static CanvasGroup Fade(RectTransform rt, float alpha) {
        CanvasGroup g = Tweens.Group(rt);
        g.alpha = alpha;
        return g;
    }

    private static void DropIn(RectTransform rt, float delay) {
        Vector2 target = rt.anchoredPosition;
        rt.anchoredPosition = target + new Vector2(0f, 240f);
        CanvasGroup g = Fade(rt, 0f);
        rt.DOAnchorPos(target, 0.85f).SetDelay(delay).SetEase(Ease.OutBounce).SetUpdate(true);
        g.DOFade(1f, 0.35f).SetDelay(delay).SetUpdate(true);
    }

    private void Continue() {
        Leave(() => {
            if (!_gm.ContinueRun()) _gm.StartNewRun();
        });
    }

    private void NewGame() {
        if (SaveSystem.HasRun) {
            _confirm.SetAsLastSibling();
            Tweens.ShowScreen(_confirm, _confirmWindow);
            return;
        }
        OpenCharacters();
    }

    private void OpenCharacters() {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        // Faces the sun for the close-up; starting a run places the player again.
        if (Player.Exists) Player.Instance.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        ShowMenu(false);
        ZoomTo(1f);
        _characters.Open();
    }

    private void CloseCharacters() {
        if (_leaving) return;
        _characters.Close();
        ZoomTo(0f);
        ShowMenu(true);
    }

    private void ZoomTo(float closeUp) {
        _closeUpTween?.Kill();
        _closeUpTween = DOTween.To(() => _closeUp, v => _closeUp = v, closeUp, 0.9f).SetEase(Ease.InOutCubic).SetUpdate(true).SetLink(gameObject);
    }

    private void ShowMenu(bool on) {
        foreach (RectTransform part in new[] { _titleBlock, _buttons, _records, _shade, _footer }) {
            CanvasGroup g = Tweens.Group(part);
            g.DOKill();
            g.DOFade(on ? 1f : 0f, 0.3f).SetUpdate(true);
            g.blocksRaycasts = on;
        }
    }

    private void BeginNewRun() {
        Leave(() => _gm.StartNewRun());
    }

    private void CloseConfirm() {
        if (_confirm.gameObject.activeSelf) Tweens.HideScreen(_confirm, _confirmWindow);
    }

    private void OpenSettings() {
        CanvasGroup g = Tweens.Group(_buttons);
        g.DOKill();
        g.DOFade(0f, 0.15f).SetUpdate(true);
        g.blocksRaycasts = false;
        SettingsMenu.Open(() => {
            g.DOFade(1f, 0.25f).SetUpdate(true);
            g.blocksRaycasts = true;
            if (Gamepad.current != null && _firstButton != null && EventSystem.current != null) {
                EventSystem.current.SetSelectedGameObject(_firstButton.gameObject);
            }
        });
    }

    private void Leave(Action then) {
        if (_leaving) return;
        _leaving = true;
        _characters.Close();
        KillLoops();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        SFX.Play(SFX.WaveStart, 0.6f);

        Sequence s = DOTween.Sequence().SetUpdate(true);
        int i = 0;
        foreach (RectTransform b in _buttons) {
            CanvasGroup g = Tweens.Group(b);
            s.Insert(i * 0.05f, b.DOAnchorPosX(b.anchoredPosition.x - 140f, 0.35f).SetEase(Ease.InBack));
            s.Insert(i * 0.05f, g.DOFade(0f, 0.3f));
            i++;
        }
        s.Insert(0.05f, _titleBlock.DOAnchorPosY(_titleBlock.anchoredPosition.y + 260f, 0.55f).SetEase(Ease.InBack));
        s.Insert(0.05f, Tweens.Group(_titleBlock).DOFade(0f, 0.45f));
        s.Insert(0.1f, _records.DOAnchorPosX(_records.anchoredPosition.x + 560f, 0.45f).SetEase(Ease.InBack));
        s.Insert(0.1f, Tweens.Group(_footer).DOFade(0f, 0.3f));
        s.Insert(0.2f, Tweens.Group(_shade).DOFade(0f, 0.6f));
        s.Insert(0.2f, Tweens.Group(_motes).DOFade(0f, 0.5f));
        s.InsertCallback(0.25f, () => {
            if (_menuCam != null) _menuCam.Priority = -10;
            then?.Invoke();
        });
        s.OnComplete(() => {
            DOVirtual.DelayedCall(2f, () => {
                if (_menuCam != null) Destroy(_menuCam.gameObject);
            }).SetUpdate(true);
            if (_canvas != null) Destroy(_canvas.gameObject);
            _root = null;
            _shown = false;
            _leaving = false;
        });
    }

    private void KillLoops() {
        foreach (Tween t in _loops) t?.Kill();
        _loops.Clear();
    }

    private static void AddOutline(Text t, Color color, float size) {
        Outline o = t.gameObject.AddComponent<Outline>();
        o.effectColor = color;
        o.effectDistance = new Vector2(size, -size);
        Shadow s = t.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.55f);
        s.effectDistance = new Vector2(0f, -size * 2.4f);
    }

    private static Sprite _gradient;
    private static Sprite _dot;

    private static Sprite GradientSprite() {
        if (_gradient != null) return _gradient;
        const int W = 256;
        var tex = new Texture2D(W, 4, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[W * 4];
        for (int x = 0; x < W; x++) {
            float t = x / (W - 1f);
            float a = Mathf.Pow(1f - t, 1.6f) * 0.86f;
            for (int y = 0; y < 4; y++) px[y * W + x] = new Color(0.05f, 0.035f, 0.02f, a);
        }
        tex.SetPixels32(px);
        tex.Apply();
        _gradient = Sprite.Create(tex, new Rect(0, 0, W, 4), new Vector2(0.5f, 0.5f), 100f);
        return _gradient;
    }

    private static Sprite DotSprite() {
        if (_dot != null) return _dot;
        const int S = 32;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++) {
            for (int x = 0; x < S; x++) {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(S / 2f, S / 2f)) / (S / 2f);
                float a = Mathf.Clamp01(1f - d);
                px[y * S + x] = new Color(1f, 1f, 1f, a * a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        _dot = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        return _dot;
    }
}
