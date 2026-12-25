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
    private RectTransform _draftWindow;
    private RectTransform _shopWindow;
    private RectTransform _gameOverWindow;
    private int _lastCountdown = -1;
    private int _lastHealth = -1;
    private Tween _timerPulse;
    private readonly Dictionary<ConsumableType, int> _lastCounts = new Dictionary<ConsumableType, int>();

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
    private RectTransform _hotbar;
    private readonly List<RectTransform> _toasts = new List<RectTransform>();

    private RectTransform _draftScreen;
    private RectTransform _draftCardsRoot;
    private RectTransform _shopScreen;
    private Text _shopHeader;
    private Text _shopSummary;
    private Text _shopCoins;
    private Text _shopBuffs;
    private readonly List<ShopRow> _upgradeRows = new List<ShopRow>();
    private readonly List<ShopRow> _consumableRows = new List<ShopRow>();
    private Text _startWaveLabel;
    private RectTransform _gameOverScreen;
    private Text _gameOverStats;
    private Text _gameOverTitle;

    private static readonly Color Overlay = new Color(0.08f, 0.05f, 0.02f, 0.72f);
    private static readonly Color Green = new Color(0.45f, 0.8f, 0.25f);
    private static readonly Color Red = new Color(0.88f, 0.27f, 0.2f);
    private static readonly Color Orange = new Color(1f, 0.6f, 0.15f);

    private class HotbarSlot {
        public ConsumableType Type;
        public Text Count;
        public RectTransform Cooldown;
        public Image Background;
    }

    private class ShopRow {
        public Button Button;
        public Text Label;
        public Text Cost;
        public UpgradeDef Upgrade;
        public ConsumableDef Consumable;
    }

    private void Start() {
        _gm = GameManager.Instance;
        EnsureEventSystem();
        _canvas = CreateCanvas("GameUI", 50);

        BuildHud();
        BuildToasts();
        BuildDraftScreen();
        BuildShopScreen();
        BuildGameOverScreen();

        GameEvents.OnToast += ShowToast;
        Wallet.Instance.OnCoinsGained += (amount, pos) => { if (_coinPanel != null) Tweens.Punch(_coinPanel, 0.18f, 0.35f); };
        _gm.OnStateChanged += HandleStateChanged;
        RunProgress.Instance.OnChanged += RefreshShop;
        Wallet.Instance.OnCoinsChanged += _ => RefreshShop();
        Inventory.Instance.OnChanged += RefreshShop;
        if (Player.Exists) {
            Player.Instance.OnInfectedHit += () => ShowToast("You lost a heart to the infection!", new Color(1f, 0.35f, 0.35f));
        }

        gameObject.AddComponent<TouchControls>().Build(_hud, _hotbar);

        HandleStateChanged(_gm.State);
    }

    private static string HotbarControlPath(ConsumableType type) {
        switch (type) {
            case ConsumableType.Antidote: return "<Gamepad>/dpad/up";
            case ConsumableType.SpeedTonic: return "<Gamepad>/dpad/right";
            case ConsumableType.GarlicWard: return "<Gamepad>/dpad/down";
            case ConsumableType.CalmingBell: return "<Gamepad>/dpad/left";
            default: return "<Gamepad>/rightTrigger";
        }
    }

    private void OnDestroy() {
        GameEvents.OnToast -= ShowToast;
        if (_canvas != null) {
            Destroy(_canvas.gameObject);
        }
    }

    private static RectTransform BarRoot(Image fill) => (RectTransform)fill.transform.parent.parent;

    private static Image Plaque(string name, Transform parent, float ppu = 1f) {
        return SkinPanel(name, parent, k => k.WoodCorners, new Color(0.06f, 0.05f, 0.04f, 0.8f), ppu);
    }

    private static Text Light(string name, Transform parent, string text, int size, TextAnchor align) {
        return CreateLabel(name, parent, text, size, align, InkLight);
    }

    private static RectTransform TopLeft(RectTransform rt, float x, float y, float w, float h) {
        return rt.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y), new Vector2(w, h));
    }

    private static RectTransform TopStretch(RectTransform rt, float y, float h, float inset) {
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(0.5f, 1);
        rt.anchoredPosition = new Vector2(0, y);
        rt.sizeDelta = new Vector2(-inset * 2f, h);
        return rt;
    }

    private static Text HeaderPlate(Transform window, string text, float width, bool red) {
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
        const float slotH = 104f;
        const float gap = 18f;
        int slotCount = ItemCatalog.Consumables.Count;
        RectTransform bar = _hotbar = NewRect("Hotbar", _hud).Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, MARGIN), new Vector2(slotCount * slotW + (slotCount - 1) * gap, slotH));
        for (int i = 0; i < slotCount; i++) {
            ConsumableDef def = ItemCatalog.Consumables[i];
            Image bg = SkinPanel(def.Name, bar, k => k.Parchment, new Color(0, 0, 0, 0.55f), 1.5f);
            bg.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(i * (slotW + gap), 0), new Vector2(slotW, slotH));
            Image cd = CreatePanel("Cooldown", bg.transform, new Color(0.25f, 0.13f, 0.05f, 0.45f));
            cd.raycastTarget = false;
            cd.rectTransform.anchorMin = Vector2.zero;
            cd.rectTransform.anchorMax = new Vector2(1, 0);
            cd.rectTransform.offsetMin = new Vector2(8, 8);
            cd.rectTransform.offsetMax = new Vector2(-8, -8);
            Image stripe = CreatePanel("Stripe", bg.transform, def.Color);
            stripe.raycastTarget = false;
            stripe.rectTransform.anchorMin = new Vector2(0, 0);
            stripe.rectTransform.anchorMax = new Vector2(1, 0);
            stripe.rectTransform.pivot = new Vector2(0.5f, 0);
            stripe.rectTransform.offsetMin = new Vector2(18, 14);
            stripe.rectTransform.offsetMax = new Vector2(-18, 22);
            Text name = InkLabel("Name", bg.transform, def.Name, 21, TextAnchor.MiddleCenter, FontStyle.Bold);
            name.rectTransform.Stretch();
            name.rectTransform.offsetMin = new Vector2(10, 54);
            name.rectTransform.offsetMax = new Vector2(-10, -20);
            Text count = InkLabel("Count", bg.transform, "0", 24, TextAnchor.MiddleCenter, FontStyle.Bold);
            count.rectTransform.anchorMin = new Vector2(0, 0);
            count.rectTransform.anchorMax = new Vector2(1, 0);
            count.rectTransform.pivot = new Vector2(0.5f, 0);
            count.rectTransform.offsetMin = new Vector2(10, 24);
            count.rectTransform.offsetMax = new Vector2(-10, 54);
            Image keyBadge = SkinPanel("KeyBadge", bg.transform, k => k.RoundDark, new Color(0, 0, 0, 0.7f));
            keyBadge.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(44, 44));
            Text key = Title("Key", keyBadge.transform, def.Hotkey, def.Hotkey.Length > 1 ? 15 : 20, TextAnchor.MiddleCenter, InkLight);
            key.rectTransform.Stretch();
            _slots.Add(new HotbarSlot { Type = def.Type, Count = count, Cooldown = cd.rectTransform, Background = bg });
            TouchControls.MakeHotbarButton(bg.gameObject, HotbarControlPath(def.Type));
        }

        Image effects = Plaque("EffectsPanel", _hud, 1.8f);
        _effectsPanel = effects.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, MARGIN + slotH + 34), new Vector2(600, 52));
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

    private RectTransform BuildScreen(string name, Color overlay, System.Func<UISkin, Sprite> pattern, Color patternTint) {
        Image bg = CreatePanel(name, _canvas.transform, overlay);
        RectTransform screen = bg.rectTransform.Stretch();
        SkinTiled("Pattern", screen, pattern, patternTint, 0.5f).rectTransform.Stretch();
        return screen;
    }

    private void BuildDraftScreen() {
        _draftScreen = BuildScreen("Draft", Overlay, k => k.PatternDiagonal, new Color(1f, 1f, 1f, 0.05f));
        Image window = Plaque("Window", _draftScreen, 0.8f);
        _draftWindow = window.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(1320, 700));
        HeaderPlate(window.transform, "CHOOSE A BLESSING", 620, false);
        Text sub = Light("Sub", window.transform, "Pick one. It lasts for the rest of the run.", 26, TextAnchor.MiddleCenter);
        TopStretch(sub.rectTransform, -66, 36, 40);

        _draftCardsRoot = NewRect("Cards", window.transform);
        _draftCardsRoot.anchorMin = Vector2.zero;
        _draftCardsRoot.anchorMax = Vector2.one;
        _draftCardsRoot.offsetMin = new Vector2(56, 56);
        _draftCardsRoot.offsetMax = new Vector2(-56, -140);
        HorizontalLayoutGroup layout = _draftCardsRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 44;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
    }

    private void PopulateDraft() {
        for (int i = _draftCardsRoot.childCount - 1; i >= 0; i--) {
            Destroy(_draftCardsRoot.GetChild(i).gameObject);
        }
        foreach (BuffDef buff in _gm.DraftChoices) {
            BuffDef captured = buff;
            Color rarity = ItemCatalog.RarityColor(buff.Rarity);
            Button card = CreateButton(buff.Name, _draftCardsRoot, "", 20, () => _gm.PickBuff(captured), out Text unused, ButtonStyle.Parchment, 0.9f);
            if (!Skinned) {
                card.GetComponent<Image>().color = new Color(rarity.r * 0.25f, rarity.g * 0.25f, rarity.b * 0.25f, 1f);
            }
            Destroy(unused.gameObject);

            Image tag = SkinPanel("Rarity", card.transform, k => k.Button, rarity, 1f, rarity);
            tag.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(200, 50));
            Text r = Title("Label", tag.transform, buff.Rarity.ToString().ToUpper(), 22, TextAnchor.MiddleCenter, Ink, false);
            r.rectTransform.Stretch(4);

            Text n = Title("Name", card.transform, buff.Name, 36, TextAnchor.MiddleCenter, Ink, false);
            TopStretch(n.rectTransform, -44, 96, 26);
            Image line = CreatePanel("Line", card.transform, new Color(Ink.r, Ink.g, Ink.b, 0.25f));
            line.raycastTarget = false;
            line.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -150), new Vector2(200, 3));
            Text d = InkLabel("Desc", card.transform, buff.Description, 25, TextAnchor.UpperCenter);
            TopStretch(d.rectTransform, -172, 150, 30);

            int stacks = RunProgress.Instance.BuffStacks(buff);
            Text owned = InkLabel("Owned", card.transform, stacks > 0 ? $"Owned x{stacks}" : "New!", 21, TextAnchor.MiddleCenter);
            owned.color = stacks > 0 ? Ink : new Color(0.25f, 0.5f, 0.12f);
            owned.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 92), new Vector2(260, 30));
            Image choose = SkinPanel("Choose", card.transform, k => k.ButtonRed, Red, 0.9f);
            choose.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 28), new Vector2(200, 56));
            Text c = Title("Label", choose.transform, "Choose", 26, TextAnchor.MiddleCenter, InkLight);
            c.rectTransform.Stretch(4);
        }
    }

    private void BuildShopScreen() {
        _shopScreen = BuildScreen("Shop", Overlay, k => k.PatternDiagonal, new Color(1f, 1f, 1f, 0.05f));
        Image window = Plaque("Window", _shopScreen, 0.8f);
        RectTransform w = window.rectTransform;
        w.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -26), new Vector2(1720, 930));
        _shopWindow = w;

        _shopHeader = HeaderPlate(w, "", 640, false);
        _shopSummary = Light("Summary", w, "", 22, TextAnchor.MiddleCenter);
        _shopSummary.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-60, -64), new Vector2(1180, 32));

        Image coins = SkinPanel("CoinsPanel", w, k => k.Button, new Color(0, 0, 0, 0.4f), 1.2f);
        coins.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -40), new Vector2(220, 62));
        Image coinIcon = SkinPanel("CoinIcon", coins.transform, k => k.IconCoin, Gold);
        coinIcon.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(34, 34));
        _shopCoins = Title("Coins", coins.transform, "", 32, TextAnchor.MiddleRight, Ink, false);
        _shopCoins.rectTransform.Stretch();
        _shopCoins.rectTransform.offsetMin = new Vector2(60, 4);
        _shopCoins.rectTransform.offsetMax = new Vector2(-22, -4);

        const float pad = 40f;
        const float leftW = 860f;
        const float rightW = 1720f - pad * 2f - leftW - 36f;
        const float listTop = -164f;

        Text upTitle = Title("UpgradesTitle", w, "Upgrades", 30, TextAnchor.LowerLeft, InkLight);
        TopLeft(upTitle.rectTransform, pad + 8, -112, 400, 44);
        Image upPanel = SkinPanel("UpgradesPanel", w, k => k.Parchment, new Color(0, 0, 0, 0.3f), 1.2f);
        int upCount = ItemCatalog.Upgrades.Count;
        TopLeft(upPanel.rectTransform, pad, listTop, leftW, upCount * 50f + (upCount - 1) * 6f + 36f);
        RectTransform upCol = NewRect("Upgrades", upPanel.transform).Stretch(18);
        AddVerticalLayout(upCol, 6);
        foreach (UpgradeDef def in ItemCatalog.Upgrades) {
            UpgradeDef captured = def;
            _upgradeRows.Add(CreateShopRow(upCol, () => RunProgress.Instance.TryBuyUpgrade(captured), def, null));
        }

        float rightX = -pad;
        Text coTitle = Title("SuppliesTitle", w, "Supplies", 30, TextAnchor.LowerLeft, InkLight);
        coTitle.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(rightX, -112), new Vector2(rightW - 8, 44));
        Image coPanel = SkinPanel("SuppliesPanel", w, k => k.Parchment, new Color(0, 0, 0, 0.3f), 1.2f);
        int coCount = ItemCatalog.Consumables.Count;
        float coH = coCount * 72f + (coCount - 1) * 6f + 36f;
        coPanel.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(rightX, listTop), new Vector2(rightW, coH));
        RectTransform coCol = NewRect("Consumables", coPanel.transform).Stretch(18);
        AddVerticalLayout(coCol, 6);
        foreach (ConsumableDef def in ItemCatalog.Consumables) {
            ConsumableDef captured = def;
            _consumableRows.Add(CreateShopRow(coCol, () => RunProgress.Instance.TryBuyConsumable(captured), null, def));
        }

        Image buffs = SkinPanel("BlessingsPanel", w, k => k.Parchment, new Color(0, 0, 0, 0.3f), 1.2f);
        buffs.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(rightX, listTop - coH - 20), new Vector2(rightW, 150));
        _shopBuffs = InkLabel("Buffs", buffs.transform, "", 21, TextAnchor.UpperLeft);
        _shopBuffs.supportRichText = true;
        _shopBuffs.rectTransform.Stretch(22);

        Button start = CreateButton("StartWave", w, "Start wave", 36, () => _gm.LeaveShop(), out _startWaveLabel, ButtonStyle.Red, 0.6f);
        start.GetComponent<RectTransform>().Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(rightX, pad), new Vector2(rightW, 96));
    }

    private static void AddVerticalLayout(RectTransform rt, float spacing) {
        VerticalLayoutGroup v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = spacing;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = true;
        v.childControlHeight = true;
        v.childControlWidth = true;
    }

    private ShopRow CreateShopRow(Transform parent, System.Action onBuy, UpgradeDef up, ConsumableDef co) {
        Button b = CreateButton(up != null ? up.Id : co.Name, parent, "", 20, onBuy, out Text label, ButtonStyle.Wood, 2f);
        label.alignment = TextAnchor.MiddleLeft;
        label.fontSize = 20;
        label.font = UIFactory.Font;
        label.rectTransform.offsetMin = new Vector2(18, 4);
        label.rectTransform.offsetMax = new Vector2(-136, -4);
        label.supportRichText = true;
        Image costBadge = SkinPanel("CostBadge", b.transform, k => k.Wood, ButtonColor, 2.4f);
        costBadge.rectTransform.anchorMin = new Vector2(1, 0);
        costBadge.rectTransform.anchorMax = new Vector2(1, 1);
        costBadge.rectTransform.pivot = new Vector2(1, 0.5f);
        costBadge.rectTransform.offsetMin = new Vector2(-118, 6);
        costBadge.rectTransform.offsetMax = new Vector2(-7, -6);
        Image icon = SkinPanel("Coin", costBadge.transform, k => k.IconCoin, Gold);
        icon.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(22, 22));
        Text cost = Title("Cost", costBadge.transform, "", 22, TextAnchor.MiddleRight, InkLight);
        cost.rectTransform.Stretch();
        cost.rectTransform.offsetMin = new Vector2(34, 2);
        cost.rectTransform.offsetMax = new Vector2(-12, -2);
        return new ShopRow { Button = b, Label = label, Cost = cost, Upgrade = up, Consumable = co };
    }

    private void BuildGameOverScreen() {
        _gameOverScreen = BuildScreen("GameOver", new Color(0.16f, 0.03f, 0.02f, 0.82f), k => k.PatternDiagonalRed, new Color(1f, 1f, 1f, 0.05f));
        Image window = Plaque("Window", _gameOverScreen, 0.85f);
        _gameOverWindow = window.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(920, 600));
        _gameOverTitle = HeaderPlate(window.transform, "YOU HAVE BEEN INFECTED", 760, true);
        Image inner = SkinPanel("Stats", window.transform, k => k.Parchment, Color.clear, 1.1f);
        TopStretch(inner.rectTransform, -78, 300, 56);
        _gameOverStats = InkLabel("StatsLabel", inner.transform, "", 28, TextAnchor.MiddleCenter);
        _gameOverStats.supportRichText = true;
        _gameOverStats.rectTransform.Stretch(24);
        Button restart = CreateButton("Restart", window.transform, "Try again", 32, () => _gm.Restart(), out _, ButtonStyle.Red, 0.6f);
        restart.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-200, 52), new Vector2(370, 96));
        Button menu = CreateButton("MainMenu", window.transform, "Main menu", 32, () => _gm.QuitToMenu(), out _, ButtonStyle.Wood, 0.6f);
        menu.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(200, 52), new Vector2(370, 96));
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
        ToggleScreen(_draftScreen, _draftWindow, state == GameState.Draft);
        ToggleScreen(_shopScreen, _shopWindow, state == GameState.Shop);
        ToggleScreen(_gameOverScreen, _gameOverWindow, state == GameState.GameOver);

        switch (state) {
            case GameState.Draft:
                PopulateDraft();
                AnimateDraftCards();
                break;
            case GameState.Shop:
                RefreshShop();
                break;
            case GameState.GameOver:
                _gameOverTitle.text = string.IsNullOrEmpty(_gm.GameOverReason) ? "GAME OVER" : _gm.GameOverReason;
                _gameOverStats.text =
                    (_gm.NewBestThisRun ? "<color=#3f7a1e><b>NEW RECORD!</b></color>\n" : "All coins, upgrades and blessings are lost.\n\n") +
                    $"Waves survived: <b>{Mathf.Max(0, _gm.NextWave - 1)}</b>\n" +
                    $"Reached wave: <b>{_gm.Waves.CurrentWave}</b>\n" +
                    $"Coins earned: <b>{Wallet.Instance.TotalEarned}</b>\n" +
                    $"Best cure combo: <b>x{(CoinCombo.Instance != null ? CoinCombo.Instance.BestThisRun : 0)}</b>";
                break;
        }
    }

    private void ToggleScreen(RectTransform screen, RectTransform window, bool on) {
        if (on && !screen.gameObject.activeSelf) {
            Tweens.ShowScreen(screen, window, 0.05f);
        } else if (!on && screen.gameObject.activeSelf) {
            Tweens.HideScreen(screen, window);
        }
    }

    private void AnimateDraftCards() {
        int i = 0;
        foreach (RectTransform card in _draftCardsRoot) {
            card.DOKill(true);
            card.localScale = Vector3.one * 0.5f;
            CanvasGroup g = Tweens.Group(card);
            g.alpha = 0f;
            float d = 0.2f + i * 0.09f;
            card.DOScale(1f, 0.5f).SetDelay(d).SetEase(Ease.OutBack, 1.8f).SetUpdate(true);
            g.DOFade(1f, 0.25f).SetDelay(d).SetUpdate(true);
            i++;
        }
    }

    private void RefreshShop() {
        if (_shopScreen == null || !_shopScreen.gameObject.activeSelf) {
            return;
        }
        var r = _gm.LastWaveResult;
        _shopHeader.text = $"WAVE {r.Wave} SURVIVED";
        _shopSummary.text =
            $"{r.Survivors} healthy +{r.SurvivorCoins}     Survival bonus +{r.ClearBonus}     Village health +{r.HealthBonus}     {r.Cured} cured";
        _shopCoins.text = $"{Wallet.Instance.Coins}";
        _startWaveLabel.text = $"Start wave {_gm.NextWave}";

        string lv = Skinned ? "#3f7a1e" : "#9adf8a";
        string desc = Skinned ? "#8a6542" : "#cccccc";
        RunProgress progress = RunProgress.Instance;
        foreach (ShopRow row in _upgradeRows) {
            UpgradeDef def = row.Upgrade;
            int level = progress.UpgradeLevel(def);
            bool maxed = progress.IsMaxed(def);
            int cost = progress.UpgradeCost(def);
            row.Label.text = $"{def.Name}  <color={lv}>Lv {level}/{def.MaxLevel}</color>   <color={desc}>{def.Description}</color>";
            row.Cost.text = maxed ? "MAX" : $"{cost}";
            row.Button.interactable = !maxed && Wallet.Instance.CanAfford(cost);
        }
        foreach (ShopRow row in _consumableRows) {
            ConsumableDef def = row.Consumable;
            Inventory inv = Inventory.Instance;
            bool full = inv.IsFull(def.Type);
            row.Label.text = $"{def.Name}  <color={lv}>{inv.Count(def.Type)}/{inv.Capacity(def.Type)}</color>\n<size=15><color={desc}>{def.Description}</color></size>";
            row.Cost.text = full ? "FULL" : $"{def.Price}";
            row.Button.interactable = !full && Wallet.Instance.CanAfford(def.Price);
        }

        var sb = new StringBuilder("<size=24>Blessings</size>\n");
        bool any = false;
        foreach (BuffDef b in ItemCatalog.Buffs) {
            int stacks = progress.BuffStacks(b);
            if (stacks <= 0) continue;
            sb.Append(any ? ", " : "").Append(b.Name).Append(stacks > 1 ? $" x{stacks}" : "");
            any = true;
        }
        _shopBuffs.text = any ? sb.ToString() : "<size=24>Blessings</size>\nNone yet. Survive a wave to earn one.";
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
        _waveLabel.text = _gm.State == GameState.Countdown ? $"WAVE {_gm.NextWave}" : $"WAVE {waves.CurrentWave}";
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

    private void UpdateHotbar() {
        PlayerAbilities abilities = Player.Exists ? Player.Instance.GetComponent<PlayerAbilities>() : null;
        foreach (HotbarSlot slot in _slots) {
            int count = Inventory.Instance.Count(slot.Type);
            if (_lastCounts.TryGetValue(slot.Type, out int before) && before != count) {
                Tweens.Punch(slot.Background.transform, count > before ? 0.2f : -0.12f, 0.3f);
            }
            _lastCounts[slot.Type] = count;
            slot.Count.text = slot.Type == ConsumableType.SplashPotion
                ? $"{count}/{Inventory.Instance.Capacity(slot.Type)}"
                : $"x{count}";
            slot.Count.color = count > 0 ? Ink : Red;
            slot.Background.color = count > 0 ? Color.white : new Color(0.78f, 0.72f, 0.66f, 0.9f);
            float cd = slot.Type == ConsumableType.SplashPotion && abilities != null ? abilities.CooldownFraction : 0f;
            slot.Cooldown.anchorMax = new Vector2(1f, cd);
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
