using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using static UIFactory;

public class GameHUD : MonoBehaviour {
    public const float MARGIN = 24f;
    public const float MINIMAP_SIZE = 300f;

    private GameManager _gm;
    private Canvas _canvas;

    private RectTransform _hud;
    private RectTransform _heartRow;
    private readonly List<Image> _hearts = new List<Image>();
    private RectTransform _infectionFill;
    private Image _infectionFillImage;
    private Text _infectionLabel;
    private Text _waveLabel;
    private Text _timerLabel;
    private RectTransform _timerPill;
    private RectTransform _outbreakFill;
    private Image _outbreakFillImage;
    private Text _outbreakLabel;
    private Text _comboLabel;
    private RectTransform _comboFill;
    private RectTransform _comboRoot;
    private RectTransform _coinPanel;
    private RewardScreens _rewards;
    private RectTransform _victoryScreen;
    private RectTransform _victoryWindow;
    private Text _victoryStats;
    private RectTransform _gameOverWindow;
    private int _lastCountdown = -1;
    private int _lastHealth = -1;
    private Tween _timerPulse;

    public RectTransform HudRoot => _hud;
    private Text _countsLabel;
    private Text _coinsLabel;
    private Text _effectsLabel;
    private RectTransform _effectsPanel;
    private RectTransform _countdownRoot;
    private Text _countdownWave;
    private Text _countdownNumber;
    private RectTransform _countdownBadge;
    private readonly List<HotbarSlot> _slots = new List<HotbarSlot>();

    private RectTransform _toastRoot;
    private readonly List<RectTransform> _toasts = new List<RectTransform>();

    private RectTransform _gameOverScreen;
    private Text _gameOverStats;
    private Text _gameOverTitle;

    private static readonly Color Green = new Color(0.45f, 0.8f, 0.25f);
    private static readonly Color Red = new Color(0.88f, 0.27f, 0.2f);
    private static readonly Color Orange = new Color(1f, 0.6f, 0.15f);

    private class HotbarSlot {
        public Text Name;
        public RectTransform Cooldown;
        public Image Background;
        public Image Stripe;
        public WeaponItem Shown;
        public float LastCooldown;
    }

    private void Start() {
        _gm = GameManager.Instance;
        EnsureEventSystem();
        _canvas = CreateCanvas("GameUI", 50);

        BuildHud();
        BuildToasts();
        _rewards = new RewardScreens(_gm, _canvas.transform);
        BuildGameOverScreen();
        BuildVictoryScreen();

        GameEvents.OnToast += ShowToast;
        Wallet.Instance.OnCoinsGained += (amount, pos) => { if (_coinPanel != null) Tweens.Punch(_coinPanel, 0.18f, 0.35f); };
        _gm.OnStateChanged += HandleStateChanged;
        if (Player.Exists) {
            Player.Instance.OnInfectedHit += () => ShowToast("You lost a heart to the infection!", new Color(1f, 0.35f, 0.35f));
        }

        gameObject.AddComponent<TouchControls>().Build(_hud);

        HandleStateChanged(_gm.State);
    }

    private void OnDestroy() {
        GameEvents.OnToast -= ShowToast;
        if (_canvas != null) {
            Destroy(_canvas.gameObject);
        }
    }

    private static RectTransform BarRoot(Image fill) => (RectTransform)fill.transform.parent.parent;

    public static Image Plaque(string name, Transform parent, float ppu = 1f) {
        return SkinPanel(name, parent, k => k.WoodCorners, new Color(0.06f, 0.05f, 0.04f, 0.8f), ppu);
    }

    public static Text Light(string name, Transform parent, string text, int size, TextAnchor align) {
        return CreateLabel(name, parent, text, size, align, InkLight);
    }

    public static RectTransform TopLeft(RectTransform rt, float x, float y, float w, float h) {
        return rt.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y), new Vector2(w, h));
    }

    public static RectTransform TopStretch(RectTransform rt, float y, float h, float inset) {
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(0.5f, 1);
        rt.anchoredPosition = new Vector2(0, y);
        rt.sizeDelta = new Vector2(-inset * 2f, h);
        return rt;
    }

    public static Text HeaderPlate(Transform window, string text, float width, bool red) {
        Image plate = SkinPanel("Header", window, k => red ? k.ButtonRed : k.Button, red ? Red : ButtonColor, 0.55f);
        plate.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(width, 92));
        Text t = red || !Skinned
            ? Title("Title", plate.transform, text, 42, TextAnchor.MiddleCenter, InkLight)
            : Title("Title", plate.transform, text, 42, TextAnchor.MiddleCenter, Ink, false);
        t.rectTransform.Stretch(14f);
        t.rectTransform.offsetMin = new Vector2(28f, 12f);
        t.rectTransform.offsetMax = new Vector2(-28f, -10f);
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 20;
        t.resizeTextMaxSize = 42;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        return t;
    }

    private void BuildHud() {
        _hud = NewRect("HUD", _canvas.transform).Stretch();

        Image vitals = Plaque("Vitals", _hud, 1.2f);
        TopLeft(vitals.rectTransform, MARGIN, -MARGIN, 360, 146);
        _heartRow = TopLeft(NewRect("Hearts", vitals.transform), 26, -24, 300, 40);
        _infectionLabel = Light("InfLabel", vitals.transform, "Infection", 22, TextAnchor.MiddleLeft);
        _infectionLabel.supportRichText = true;
        TopLeft(_infectionLabel.rectTransform, 28, -70, 304, 26);
        _infectionFillImage = CreateBar("InfBar", vitals.transform, new Color(0, 0, 0, 0.6f), Green, out _infectionFill);
        TopStretch(BarRoot(_infectionFillImage), -100, 24, 24);

        _comboRoot = Plaque("Combo", _hud, 1.4f).rectTransform;
        TopLeft(_comboRoot, MARGIN, -MARGIN - 146 - 12, 360, 88);
        _comboLabel = Title("ComboLabel", _comboRoot, "", 28, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.45f));
        _comboLabel.supportRichText = true;
        TopStretch(_comboLabel.rectTransform, -16, 36, 20);
        Image comboBar = CreateBar("ComboBar", _comboRoot, new Color(0, 0, 0, 0.5f), Orange, out _comboFill, true);
        TopStretch(BarRoot(comboBar), -56, 16, 28);

        Image top = Plaque("WavePlaque", _hud, 1.1f);
        top.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -MARGIN + 4), new Vector2(560, 166));
        _waveLabel = Title("Wave", top.transform, "", 44, TextAnchor.MiddleLeft, InkLight);
        _waveLabel.supportRichText = true;
        TopLeft(_waveLabel.rectTransform, 30, -20, 300, 58);
        Image pill = SkinPanel("TimerPill", top.transform, k => k.Button, new Color(0, 0, 0, 0.5f), 1.2f);
        _timerPill = pill.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-26, -22), new Vector2(150, 56));
        _timerLabel = Title("Timer", pill.transform, "", 34, TextAnchor.MiddleCenter, Ink, false);
        _timerLabel.rectTransform.Stretch(4);
        _outbreakFillImage = CreateBar("Outbreak", top.transform, new Color(0, 0, 0, 0.6f), Green, out _outbreakFill);
        TopStretch(BarRoot(_outbreakFillImage), -88, 32, 26);
        _outbreakLabel = Title("OutbreakLabel", BarRoot(_outbreakFillImage), "", 19, TextAnchor.MiddleCenter, Color.white);
        _outbreakLabel.rectTransform.Stretch();
        _countsLabel = Light("Counts", top.transform, "", 21, TextAnchor.MiddleCenter);
        _countsLabel.supportRichText = true;
        TopStretch(_countsLabel.rectTransform, -124, 26, 26);

        Image coinPanel = Plaque("CoinPanel", _hud, 1.5f);
        _coinPanel = coinPanel.rectTransform.Place(new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(-MARGIN - MINIMAP_SIZE * 0.5f, -MARGIN - MINIMAP_SIZE - 10), new Vector2(230, 66));
        Image coinIcon = SkinPanel("CoinIcon", coinPanel.transform, k => k.IconCoin, Gold);
        coinIcon.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(22, 0), new Vector2(36, 36));
        _coinsLabel = Title("Coins", coinPanel.transform, "", 34, TextAnchor.MiddleRight, Gold);
        _coinsLabel.rectTransform.Stretch();
        _coinsLabel.rectTransform.offsetMin = new Vector2(66, 6);
        _coinsLabel.rectTransform.offsetMax = new Vector2(-26, -6);

        const float slotW = 150f;
        const float slotH = 88f;
        const float gap = 18f;
        const int slotCount = Loadout.MAX_WEAPONS;
        RectTransform bar = NewRect("Hotbar", _hud).Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, MARGIN), new Vector2(slotCount * slotW + (slotCount - 1) * gap, slotH));
        for (int i = 0; i < slotCount; i++) {
            Image bg = SkinPanel("WeaponSlot", bar, k => k.Parchment, new Color(0, 0, 0, 0.55f), 1.5f);
            bg.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(i * (slotW + gap), 0), new Vector2(slotW, slotH));
            Image cd = CreatePanel("Cooldown", bg.transform, new Color(0.25f, 0.13f, 0.05f, 0.45f));
            cd.raycastTarget = false;
            cd.rectTransform.anchorMin = Vector2.zero;
            cd.rectTransform.anchorMax = new Vector2(1, 0);
            cd.rectTransform.offsetMin = new Vector2(8, 8);
            cd.rectTransform.offsetMax = new Vector2(-8, -8);
            Image stripe = CreatePanel("Stripe", bg.transform, Color.clear);
            stripe.raycastTarget = false;
            stripe.rectTransform.anchorMin = new Vector2(0, 0);
            stripe.rectTransform.anchorMax = new Vector2(1, 0);
            stripe.rectTransform.pivot = new Vector2(0.5f, 0);
            stripe.rectTransform.offsetMin = new Vector2(18, 14);
            stripe.rectTransform.offsetMax = new Vector2(-18, 22);
            Text name = InkLabel("Name", bg.transform, "", 18, TextAnchor.MiddleCenter, FontStyle.Bold);
            name.rectTransform.Stretch();
            name.rectTransform.offsetMin = new Vector2(10, 24);
            name.rectTransform.offsetMax = new Vector2(-10, -10);
            _slots.Add(new HotbarSlot { Name = name, Cooldown = cd.rectTransform, Background = bg, Stripe = stripe });
        }

        Image effects = Plaque("EffectsPanel", _hud, 1.8f);
        _effectsPanel = effects.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, MARGIN + slotH + 16), new Vector2(600, 52));
        _effectsLabel = Light("Effects", effects.transform, "", 22, TextAnchor.MiddleCenter);
        _effectsLabel.color = new Color(0.95f, 0.85f, 1f);
        _effectsLabel.rectTransform.Stretch(6);

        Image cdPlaque = Plaque("Countdown", _canvas.transform, 0.9f);
        _countdownRoot = cdPlaque.rectTransform.Place(new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560, 230));
        _countdownWave = Title("Wave", _countdownRoot, "", 80, TextAnchor.MiddleCenter, InkLight);
        TopStretch(_countdownWave.rectTransform, -22, 96, 30);
        Text ready = Light("Ready", _countdownRoot, "Get ready!", 28, TextAnchor.MiddleCenter);
        TopStretch(ready.rectTransform, -118, 36, 30);
        Image numberBadge = SkinPanel("Number", _countdownRoot, k => k.Round, new Color(0, 0, 0, 0.6f));
        _countdownBadge = numberBadge.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(116, 116));
        _countdownNumber = Title("Count", numberBadge.transform, "", 60, TextAnchor.MiddleCenter, Ink, false);
        _countdownNumber.rectTransform.Stretch();
    }

    private void BuildToasts() {
        _toastRoot = NewRect("Toasts", _canvas.transform).Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -MARGIN - 166 - 16), new Vector2(820, 300));
    }

    public static RectTransform BuildScreen(Transform canvas, string name, Color overlay, System.Func<UISkin, Sprite> pattern, Color patternTint) {
        Image bg = CreatePanel(name, canvas, overlay);
        RectTransform screen = bg.rectTransform.Stretch();
        SkinTiled("Pattern", screen, pattern, patternTint, 0.5f).rectTransform.Stretch();
        return screen;
    }

    private void BuildGameOverScreen() {
        _gameOverScreen = BuildScreen(_canvas.transform, "GameOver", new Color(0.16f, 0.03f, 0.02f, 0.82f), k => k.PatternDiagonalRed, new Color(1f, 1f, 1f, 0.05f));
        _gameOverWindow = BuildEndWindow(_gameOverScreen, "YOU HAVE BEEN INFECTED", true, "Try again", out _gameOverTitle, out _gameOverStats);
    }

    private void BuildVictoryScreen() {
        _victoryScreen = BuildScreen(_canvas.transform, "Victory", new Color(0.05f, 0.12f, 0.03f, 0.72f), k => k.PatternDiagonal, new Color(1f, 1f, 1f, 0.05f));
        _victoryWindow = BuildEndWindow(_victoryScreen, "THE VILLAGE IS SAVED!", false, "Play again", out _, out _victoryStats);
        _victoryScreen.gameObject.SetActive(false);
    }

    private RectTransform BuildEndWindow(RectTransform screen, string title, bool red, string again, out Text titleLabel, out Text stats) {
        Image window = Plaque("Window", screen, 0.85f);
        RectTransform frame = window.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(920, 600));
        titleLabel = HeaderPlate(frame, title, 760, red);
        Image inner = SkinPanel("Stats", frame, k => k.Parchment, Color.clear, 1.1f);
        TopStretch(inner.rectTransform, -78, 300, 56);
        stats = InkLabel("StatsLabel", inner.transform, "", 28, TextAnchor.MiddleCenter);
        stats.supportRichText = true;
        stats.rectTransform.Stretch(24);
        Button restart = CreateButton("Restart", frame, again, 32, () => _gm.Restart(), out _, ButtonStyle.Red, 0.6f);
        restart.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-200, 52), new Vector2(370, 96));
        Button menu = CreateButton("MainMenu", frame, "Main menu", 32, () => _gm.QuitToMenu(), out _, ButtonStyle.Wood, 0.6f);
        menu.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(200, 52), new Vector2(370, 96));
        return frame;
    }

    private void HandleStateChanged(GameState state) {
        if (state != GameState.Playing) ClearToasts();
        bool hud = state == GameState.Playing || state == GameState.Countdown;
        if (hud && !_hud.gameObject.activeSelf) {
            _hud.gameObject.SetActive(true);
            CanvasGroup hg = Tweens.Group(_hud);
            hg.DOKill();
            hg.alpha = 0f;
            hg.DOFade(1f, 0.5f).SetUpdate(true);
        } else if (!hud) {
            _hud.gameObject.SetActive(false);
        }
        bool countdown = state == GameState.Countdown;
        if (countdown && !_countdownRoot.gameObject.activeSelf) {
            _countdownRoot.gameObject.SetActive(true);
            _lastCountdown = -1;
            _countdownRoot.DOKill(true);
            _countdownRoot.localScale = Vector3.one * 0.6f;
            _countdownRoot.DOScale(1f, 0.45f).SetEase(Ease.OutBack).SetUpdate(true);
        } else if (!countdown && _countdownRoot.gameObject.activeSelf) {
            _countdownRoot.DOKill(true);
            _countdownRoot.DOScale(0f, 0.25f).SetEase(Ease.InBack).SetUpdate(true)
                .OnComplete(() => { _countdownRoot.gameObject.SetActive(false); _countdownRoot.localScale = Vector3.one; });
        }
        _rewards.Show(state);
        ToggleScreen(_gameOverScreen, _gameOverWindow, state == GameState.GameOver);
        ToggleScreen(_victoryScreen, _victoryWindow, state == GameState.Victory);

        switch (state) {
            case GameState.GameOver:
                _gameOverTitle.text = string.IsNullOrEmpty(_gm.GameOverReason) ? "GAME OVER" : _gm.GameOverReason;
                _gameOverStats.text =
                    (_gm.NewBestThisRun ? "<color=#3f7a1e><b>NEW RECORD!</b></color>\n" : "All coins, weapons, relics and blessings are lost.\n\n") +
                    $"Waves survived: <b>{Mathf.Max(0, _gm.NextWave - 1)}</b>\n" +
                    $"Reached wave: <b>{_gm.Waves.CurrentWave}</b>\n" +
                    $"Coins earned: <b>{Wallet.Instance.TotalEarned}</b>\n" +
                    $"Best cure combo: <b>x{(CoinCombo.Instance != null ? CoinCombo.Instance.BestThisRun : 0)}</b>";
                break;
            case GameState.Victory:
                _victoryStats.text =
                    (_gm.UnlockedCharacter != null
                        ? $"<color=#3f7a1e><b>New character: {_gm.UnlockedCharacter.Name}!</b></color>\n\n"
                        : $"{Characters.Current.Name} survived all {WaveManager.LAST_WAVE} waves.\n\n") +
                    $"Villagers cured: <b>{_gm.RunCured}</b>\n" +
                    $"Coins earned: <b>{Wallet.Instance.TotalEarned}</b>\n" +
                    $"Best cure combo: <b>x{(CoinCombo.Instance != null ? CoinCombo.Instance.BestThisRun : 0)}</b>\n" +
                    $"Runs won: <b>{SaveSystem.GetRecords().RunsWon}</b>";
                break;
        }
    }

    public static void ToggleScreen(RectTransform screen, RectTransform window, bool on) {
        if (on && !screen.gameObject.activeSelf) {
            Tweens.ShowScreen(screen, window, 0.05f);
        } else if (!on && screen.gameObject.activeSelf) {
            Tweens.HideScreen(screen, window);
        }
    }

    private void Update() {
        if (_gm == null || !_hud.gameObject.activeSelf) {
            return;
        }

        if (_gm.State == GameState.Countdown) {
            _countdownWave.text = $"WAVE {_gm.NextWave}";
            int n = Mathf.Max(1, Mathf.CeilToInt(_gm.CountdownRemaining));
            if (n != _lastCountdown) {
                _lastCountdown = n;
                _countdownNumber.text = n.ToString();
                _countdownBadge.DOKill(true);
                _countdownBadge.localScale = Vector3.one * 1.35f;
                _countdownBadge.DOScale(1f, 0.4f).SetEase(Ease.OutBack, 2f).SetUpdate(true);
                _countdownBadge.localRotation = Quaternion.Euler(0, 0, 12f);
                _countdownBadge.DOLocalRotate(Vector3.zero, 0.35f).SetEase(Ease.OutBack).SetUpdate(true);
            }
        }

        WaveManager waves = _gm.Waves;
        _waveLabel.text = $"WAVE {(_gm.State == GameState.Countdown ? _gm.NextWave : waves.CurrentWave)}<size=26>/{WaveManager.LAST_WAVE}</size>";
        bool playing = _gm.State == GameState.Playing;
        float t = waves.TimeRemaining;
        bool showTimer = playing && waves.WaveActive;
        _timerLabel.text = showTimer ? $"{Mathf.FloorToInt(t / 60f)}:{Mathf.FloorToInt(t % 60f):00}" : "--:--";
        _timerLabel.color = showTimer && t <= 10f ? Red : Ink;
        bool urgent = t <= 10f && showTimer;
        if (urgent && (_timerPulse == null || !_timerPulse.IsActive())) {
            _timerPill.localScale = Vector3.one;
            _timerPulse = _timerPill.DOScale(1.08f, 0.25f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(_timerPill.gameObject);
        } else if (!urgent && _timerPulse != null && _timerPulse.IsActive()) {
            _timerPulse.Kill();
            _timerPulse = null;
            _timerPill.DOScale(1f, 0.2f);
        }

        float outbreak = playing ? waves.OutbreakLevel : 0f;
        SetBar(_outbreakFill, outbreak);
        _outbreakFillImage.color = Color.Lerp(Green, Red, outbreak);
        if (outbreak > 0.75f) {
            _outbreakFillImage.color = Color.Lerp(_outbreakFillImage.color, Color.white, 0.3f * (0.5f + 0.5f * Mathf.Sin(Time.time * 12f)));
        }
        _outbreakLabel.text = playing ? $"OUTBREAK {Mathf.RoundToInt(outbreak * 100)}%" : "OUTBREAK";
        _countsLabel.text = playing
            ? $"<color=#d9f1ff>Healthy {waves.HealthyCount}</color>      <color=#d4ffa8>Infected {waves.InfectedCount}</color>      <color=#fff3cf>Cured {waves.CuredThisWave}</color>"
            : "Get ready...";
        _coinsLabel.text = $"{Wallet.Instance.Coins}";

        CoinCombo combo = CoinCombo.Instance;
        bool showCombo = combo != null && combo.Count >= 2 && playing;
        if (showCombo && !_comboRoot.gameObject.activeSelf) {
            _comboRoot.gameObject.SetActive(true);
            _comboRoot.DOKill(true);
            _comboRoot.localScale = Vector3.one * 0.4f;
            _comboRoot.DOScale(1f, 0.35f).SetEase(Ease.OutBack, 2f);
        } else if (!showCombo) {
            _comboRoot.gameObject.SetActive(false);
        }
        if (showCombo) {
            _comboLabel.text = $"COMBO x{combo.Count}  <size=20>coins x{combo.Multiplier:0.##}</size>";
            SetBar(_comboFill, combo.TimeLeftFraction);
        }

        UpdateVitals();
        UpdateHotbar();
        UpdateEffects();
    }

    private void UpdateVitals() {
        if (!Player.Exists) return;
        Player p = Player.Instance;
        int max = p.MaxHealth;
        while (_hearts.Count < max) {
            Image h = SkinPanel("Heart", _heartRow, k => k.IconHeart, Color.red);
            h.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(_hearts.Count * 46, 0), new Vector2(40, 40));
            if (!Skinned) h.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            _hearts.Add(h);
        }
        if (_lastHealth >= 0 && p.Health != _lastHealth) {
            int idx = Mathf.Clamp(p.Health < _lastHealth ? p.Health : p.Health - 1, 0, _hearts.Count - 1);
            if (idx < _hearts.Count) Tweens.Punch(_hearts[idx].transform, p.Health < _lastHealth ? 0.6f : 0.4f, 0.45f);
            if (p.Health < _lastHealth) { _heartRow.DOKill(true); _heartRow.DOShakeAnchorPos(0.35f, 10f, 24).SetUpdate(true); }
        }
        _lastHealth = p.Health;
        for (int i = 0; i < _hearts.Count; i++) {
            Image h = _hearts[i];
            h.gameObject.SetActive(i < max);
            bool full = i < p.Health;
            if (Skinned) {
                h.sprite = full ? Skin.IconHeart : Skin.IconHeartEmpty;
                h.color = full ? Color.white : new Color(0.45f, 0.35f, 0.25f, 0.8f);
            }
            else {
                h.color = full ? new Color(1f, 0.25f, 0.3f) : new Color(0.25f, 0.25f, 0.25f, 0.8f);
            }
        }
        SetBar(_infectionFill, p.InfectionProgress);
        _infectionFillImage.color = Color.Lerp(Green, Red, p.InfectionProgress);
        _infectionLabel.text = p.IsInvulnerable && _gm.State == GameState.Playing
            ? "Infection  <color=#d4ffa8>protected</color>"
            : $"Infection  {Mathf.RoundToInt(p.InfectionProgress * 100)}%";
    }

    private PlayerWeapons _playerWeapons;

    private void UpdateHotbar() {
        if (_playerWeapons == null && Player.Exists) _playerWeapons = Player.Instance.GetComponent<PlayerWeapons>();
        if (_playerWeapons == null) return;
        for (int i = 0; i < _slots.Count; i++) {
            HotbarSlot slot = _slots[i];
            Weapon weapon = i < _playerWeapons.Weapons.Count ? _playerWeapons.Weapons[i] : null;
            WeaponItem item = weapon?.Item;
            WeaponDef def = item?.Def;
            if (slot.Shown != item || slot.Name.text.Length == 0) {
                slot.Shown = item;
                slot.Name.text = def != null ? def.Name : "Empty";
                slot.Stripe.color = item != null ? Rarities.ColorOf(item.Rarity) : Color.clear;
                slot.Background.color = def != null ? Color.white : new Color(0.78f, 0.72f, 0.66f, 0.55f);
            }
            float cooldown = weapon != null ? weapon.CooldownFraction : 0f;
            // Only slow weapons bounce; the fast ones would shake the whole bar.
            if (def != null && def.Cooldown >= 1f && cooldown > slot.LastCooldown + 0.5f) Tweens.Punch(slot.Background.transform, 0.1f, 0.25f);
            slot.LastCooldown = cooldown;
            slot.Cooldown.anchorMax = new Vector2(1f, cooldown);
        }
    }

    private void UpdateEffects() {
        var sb = new StringBuilder();
        PlayerStats stats = PlayerStats.Instance;
        for (int i = 0; i < 4; i++) {
            TimedEffect e = (TimedEffect)i;
            float remaining = stats.EffectRemaining(e);
            if (remaining > 0f) {
                if (sb.Length > 0) sb.Append("    ");
                sb.Append(Pickup.EffectName(e)).Append(' ').Append(Mathf.CeilToInt(remaining)).Append('s');
            }
        }
        _effectsLabel.text = sb.ToString();
        _effectsPanel.gameObject.SetActive(sb.Length > 0);
    }

    private void ShowToast(string message, Color color) {
        if (_toastRoot == null) return;
        if (!GameManager.IsPlaying) return;
        Image bg = Plaque("Toast", _toastRoot, 1.8f);
        float width = Mathf.Clamp(message.Length * 14f + 90f, 320f, 820f);
        RectTransform root = bg.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, 40), new Vector2(width, 54));
        Text t = Title("Text", root, message, 24, TextAnchor.MiddleCenter, Color.Lerp(color, Color.white, 0.55f));
        t.rectTransform.Stretch(6);
        CanvasGroup g = Tweens.Group(root);
        g.alpha = 0f;
        root.localScale = Vector3.one * 0.8f;
        _toasts.Insert(0, root);
        while (_toasts.Count > 3) {
            RectTransform old = _toasts[_toasts.Count - 1];
            _toasts.RemoveAt(_toasts.Count - 1);
            DismissToast(old, 0f);
        }
        Restack();
        g.DOFade(1f, 0.2f).SetUpdate(true).SetLink(root.gameObject);
        root.DOScale(1f, 0.35f).SetEase(Ease.OutBack, 2f).SetUpdate(true).SetLink(root.gameObject);
        DOVirtual.DelayedCall(2.6f, () => {
            if (_toasts.Remove(root)) {
                DismissToast(root, 0f);
                Restack();
            }
        }).SetUpdate(true).SetLink(root.gameObject);
    }

    private void Restack() {
        for (int i = 0; i < _toasts.Count; i++) {
            RectTransform r = _toasts[i];
            if (r == null) continue;
            r.DOAnchorPos(new Vector2(0, -i * 60f), 0.3f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(r.gameObject);
        }
    }

    private static void DismissToast(RectTransform root, float delay) {
        if (root == null) return;
        CanvasGroup g = Tweens.Group(root);
        Sequence s = DOTween.Sequence().SetUpdate(true).SetDelay(delay).SetLink(root.gameObject);
        s.Append(g.DOFade(0f, 0.3f));
        s.Join(root.DOScale(0.85f, 0.3f).SetEase(Ease.InQuad));
        s.OnComplete(() => { if (root != null) Destroy(root.gameObject); });
    }

    private void ClearToasts() {
        foreach (RectTransform root in _toasts) {
            if (root != null) Destroy(root.gameObject);
        }
        _toasts.Clear();
    }
}
