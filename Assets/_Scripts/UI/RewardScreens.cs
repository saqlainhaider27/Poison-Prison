using System;
using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using static UIFactory;
using static GameHUD;

// The two screens between waves: first blessings and weapon offers, then the relic shop.
public class RewardScreens {
    private const float WIDTH = 1720f;
    private const float HEIGHT = 940f;
    private const float PAD = 40f;
    private const float INNER = WIDTH - PAD * 2f;
    private const float CARD_GAP = 28f;
    private const float CARD_HEIGHT = 226f;
    private const float BOTTOM_HEIGHT = 196f;
    private const float CARRIED_WIDTH = 1240f;
    private const int MAX_RELIC_ROWS = 7;

    private static readonly Color Overlay = new Color(0.08f, 0.05f, 0.02f, 0.72f);
    private static readonly string Muted = Skinned ? "#8a6542" : "#cccccc";
    private static readonly string Good = Skinned ? "#3f7a1e" : "#9adf8a";

    private class Card {
        public Button Button;
        public CanvasGroup Group;
        public Image Tag;
        public Text TagLabel;
        public Text Name;
        public Text Body;
        public GameObject Coin;
        public Text Action;
    }

    private class RelicRow {
        public Button Button;
        public Image Stripe;
        public Text Label;
        public Text Cost;
    }

    private class CarriedSlot {
        public CanvasGroup Group;
        public Image Stripe;
        public Text Name;
        public Button Combine;
        public Button Sell;
        public Text SellLabel;
    }

    private class Window {
        public RectTransform Screen;
        public RectTransform Frame;
        public Text Header;
        public Text Summary;
        public Text Coins;
        public Text CarriedTitle;
        public readonly List<CarriedSlot> Carried = new List<CarriedSlot>();
        public Button Next;
        public Text NextLabel;
        public Button Reroll;
        public Text RerollLabel;
    }

    private readonly GameManager _gm;
    private readonly Window _loot;
    private readonly Window _shop;
    private readonly List<Card> _blessings = new List<Card>();
    private readonly List<Card> _weapons = new List<Card>();
    private readonly List<RelicRow> _relics = new List<RelicRow>();
    private Text _build;
    private Text _buildTitle;

    private Loadout Loadout => Loadout.Instance;
    private RunProgress Run => RunProgress.Instance;

    public RewardScreens(GameManager gm, Transform canvas) {
        _gm = gm;
        _loot = BuildWindow(canvas, "Draft", () => _gm.LeaveDraft());
        BuildLoot();
        _shop = BuildWindow(canvas, "Shop", () => _gm.LeaveShop());
        BuildShop();
        _loot.Screen.gameObject.SetActive(false);
        _shop.Screen.gameObject.SetActive(false);

        Run.OnChanged += Refresh;
        Loadout.OnChanged += Refresh;
        Offers.Instance.OnChanged += Refresh;
        Wallet.Instance.OnCoinsChanged += _ => Refresh();
    }

    public void Show(GameState state) {
        bool lootOpens = state == GameState.Draft && !_loot.Screen.gameObject.activeSelf;
        ToggleScreen(_loot.Screen, _loot.Frame, state == GameState.Draft);
        ToggleScreen(_shop.Screen, _shop.Frame, state == GameState.Shop);
        Refresh();
        if (lootOpens) {
            DealCards(_blessings, 0.2f);
            DealCards(_weapons, 0.45f);
        }
    }

    #region Building

    private static Window BuildWindow(Transform canvas, string name, Action onNext) {
        var w = new Window();
        w.Screen = BuildScreen(canvas, name, Overlay, k => k.PatternDiagonal, new Color(1f, 1f, 1f, 0.05f));
        w.Frame = Plaque("Window", w.Screen, 0.8f).rectTransform;
        w.Frame.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -26), new Vector2(WIDTH, HEIGHT));
        w.Header = HeaderPlate(w.Frame, "", 640, false);
        w.Summary = Light("Summary", w.Frame, "", 22, TextAnchor.MiddleCenter);
        w.Summary.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -58), new Vector2(1100, 32));

        Image coins = SkinPanel("CoinsPanel", w.Frame, k => k.Button, new Color(0, 0, 0, 0.4f), 1.2f);
        coins.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-PAD, -34), new Vector2(200, 58));
        CoinIcon(coins.transform, 18, 32);
        w.Coins = Title("Coins", coins.transform, "", 30, TextAnchor.MiddleRight, Ink, false);
        w.Coins.rectTransform.Stretch();
        w.Coins.rectTransform.offsetMin = new Vector2(56, 4);
        w.Coins.rectTransform.offsetMax = new Vector2(-22, -4);

        Image carried = SkinPanel("CarriedPanel", w.Frame, k => k.Parchment, new Color(0, 0, 0, 0.3f), 1.2f);
        carried.rectTransform.Place(Vector2.zero, Vector2.zero, new Vector2(PAD, PAD), new Vector2(CARRIED_WIDTH, BOTTOM_HEIGHT));
        w.CarriedTitle = InkLabel("Title", carried.transform, "", 21, TextAnchor.MiddleLeft);
        w.CarriedTitle.supportRichText = true;
        TopStretch(w.CarriedTitle.rectTransform, -14, 28, 26);
        const float slotGap = 12f;
        float slotWidth = (CARRIED_WIDTH - 44f - slotGap * (Loadout.MAX_WEAPONS - 1)) / Loadout.MAX_WEAPONS;
        for (int i = 0; i < Loadout.MAX_WEAPONS; i++) {
            w.Carried.Add(BuildCarriedSlot(carried.transform, i, 22f + i * (slotWidth + slotGap), slotWidth));
        }

        w.Next = CreateButton("Next", w.Frame, "", 34, onNext, out w.NextLabel, ButtonStyle.Red, 0.6f);
        ((RectTransform)w.Next.transform).Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-PAD, PAD), new Vector2(INNER - CARRIED_WIDTH - 28f, BOTTOM_HEIGHT));
        return w;
    }

    private static CarriedSlot BuildCarriedSlot(Transform parent, int slot, float x, float width) {
        Image box = SkinPanel("Slot" + slot, parent, k => k.Button, new Color(0, 0, 0, 0.35f), 1.8f);
        box.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -46), new Vector2(width, BOTTOM_HEIGHT - 64f));
        var s = new CarriedSlot { Group = Tweens.Group(box) };
        s.Stripe = CreatePanel("Stripe", box.transform, Color.clear);
        s.Stripe.raycastTarget = false;
        TopStretch(s.Stripe.rectTransform, -12, 6, 16);
        s.Name = InkLabel("Name", box.transform, "", 20, TextAnchor.MiddleCenter, FontStyle.Bold);
        s.Name.supportRichText = true;
        TopStretch(s.Name.rectTransform, -20, 50, 10);
        FitText(s.Name, 13, 20);
        float half = (width - 28f) * 0.5f;
        s.Combine = SmallButton("Combine", box.transform, "Combine", ButtonStyle.Red, () => Loadout.Instance.TryCombine(slot), out _);
        ((RectTransform)s.Combine.transform).Place(Vector2.zero, Vector2.zero, new Vector2(12, 12), new Vector2(half, 46));
        s.Sell = SmallButton("Sell", box.transform, "", ButtonStyle.Wood, () => Loadout.Instance.TrySell(slot, GameManager.Instance.NextWave), out s.SellLabel);
        ((RectTransform)s.Sell.transform).Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-12, 12), new Vector2(half, 46));
        return s;
    }

    private static Button SmallButton(string name, Transform parent, string text, ButtonStyle style, Action onClick, out Text label) {
        Button b = CreateButton(name, parent, text, 18, onClick, out label, style, 1.8f);
        label.rectTransform.Stretch(6f);
        FitText(label, 11, 18);
        return b;
    }

    private static void FitText(Text t, int min, int max) {
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = min;
        t.resizeTextMaxSize = max;
        t.verticalOverflow = VerticalWrapMode.Truncate;
    }

    private static GameObject CoinIcon(Transform parent, float x, float size) {
        Image icon = SkinPanel("Coin", parent, k => k.IconCoin, Gold);
        icon.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(size, size));
        return icon.gameObject;
    }

    private void BuildSectionTitle(Window w, string text, float y) {
        Text t = Title(text, w.Frame, text, 30, TextAnchor.MiddleLeft, InkLight);
        t.supportRichText = true;
        TopLeft(t.rectTransform, PAD + 8, y, 1000, 42);
    }

    private void BuildReroll(Window w, float right, float y, Func<bool> reroll) {
        w.Reroll = SmallButton("Reroll", w.Frame, "", ButtonStyle.Wood, () => reroll(), out w.RerollLabel);
        ((RectTransform)w.Reroll.transform).Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(right, y), new Vector2(220, 48));
    }

    private void BuildLoot() {
        BuildSectionTitle(_loot, "Choose a blessing  <size=21>It is free and lasts all run</size>", -96);
        for (int i = 0; i < 3; i++) {
            int index = i;
            _blessings.Add(BuildCard(_loot.Frame, i, -142, () => _gm.PickBuff(_gm.DraftChoices[index]), false));
        }
        const float weaponsTop = -380f;
        BuildSectionTitle(_loot, "Weapons found  <size=21>Buy as many as you like. Two identical weapons combine into a rarer one</size>", weaponsTop);
        BuildReroll(_loot, -PAD, weaponsTop + 3f, () => {
            bool rolled = Offers.Instance.TryRerollWeapons();
            if (rolled) DealCards(_weapons, 0f);
            return rolled;
        });
        for (int i = 0; i < 3; i++) {
            int index = i;
            _weapons.Add(BuildCard(_loot.Frame, i, weaponsTop - 52f, () => Offers.Instance.TryBuyWeapon(index), true));
        }
    }

    private static Card BuildCard(Transform parent, int column, float y, Action onClick, bool priced) {
        const float width = (INNER - CARD_GAP * 2f) / 3f;
        Button b = CreateButton("Card" + column, parent, "", 20, onClick, out Text unused, ButtonStyle.Parchment, 1.1f);
        UnityEngine.Object.Destroy(unused.gameObject);
        ColorBlock colors = b.colors;
        colors.disabledColor = Color.white;
        b.colors = colors;
        b.GetComponent<ButtonJuice>().HoverScale = 1.03f;
        TopLeft((RectTransform)b.transform, PAD + column * (width + CARD_GAP), y, width, CARD_HEIGHT);

        var card = new Card { Button = b, Group = Tweens.Group(b) };
        card.Tag = SkinPanel("Rarity", b.transform, k => k.BarWhite, Color.white, 1.6f);
        card.Tag.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(150, 28));
        card.TagLabel = Title("Label", card.Tag.transform, "", 17, TextAnchor.MiddleCenter, new Color(0.18f, 0.1f, 0.04f), false);
        card.TagLabel.rectTransform.Stretch(2);
        card.Name = Title("Name", b.transform, "", 29, TextAnchor.MiddleCenter, Ink, false);
        TopStretch(card.Name.rectTransform, -46, 38, 24);
        card.Body = InkLabel("Body", b.transform, "", 20, TextAnchor.UpperCenter);
        card.Body.supportRichText = true;
        TopStretch(card.Body.rectTransform, -86, 74, 24);
        FitText(card.Body, 13, 20);

        Image action = SkinPanel("Action", b.transform, k => k.ButtonRed, new Color(0.88f, 0.27f, 0.2f), 1.1f);
        action.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(210, 48));
        if (priced) card.Coin = CoinIcon(action.transform, 24, 28);
        card.Action = Title("Label", action.transform, "", 23, TextAnchor.MiddleCenter, InkLight);
        card.Action.rectTransform.Stretch(4);
        return card;
    }

    private void BuildShop() {
        const float top = -110f;
        const float leftWidth = 1020f;
        const float listHeight = HEIGHT - 162f - BOTTOM_HEIGHT - PAD - 20f;
        BuildSectionTitle(_shop, "Relics for sale", top);
        BuildReroll(_shop, -(WIDTH - PAD - leftWidth), top + 3f, () => Offers.Instance.TryRerollRelics());

        Image list = SkinPanel("RelicPanel", _shop.Frame, k => k.Parchment, new Color(0, 0, 0, 0.3f), 1.2f);
        TopLeft(list.rectTransform, PAD, -162, leftWidth, listHeight);
        RectTransform column = NewRect("Relics", list.transform).Stretch(18);
        VerticalLayoutGroup layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 8;
        layout.childForceExpandWidth = layout.childForceExpandHeight = true;
        layout.childControlWidth = layout.childControlHeight = true;
        for (int i = 0; i < MAX_RELIC_ROWS; i++) {
            int index = i;
            _relics.Add(BuildRelicRow(column, () => Offers.Instance.TryBuyRelic(index)));
        }

        _buildTitle = Title("BuildTitle", _shop.Frame, "", 30, TextAnchor.MiddleLeft, InkLight);
        TopLeft(_buildTitle.rectTransform, PAD + leftWidth + 32f, top, 400, 42);
        Image build = SkinPanel("BuildPanel", _shop.Frame, k => k.Parchment, new Color(0, 0, 0, 0.3f), 1.2f);
        TopLeft(build.rectTransform, PAD + leftWidth + 24f, -162, INNER - leftWidth - 24f, listHeight);
        _build = InkLabel("Build", build.transform, "", 19, TextAnchor.UpperLeft);
        _build.supportRichText = true;
        _build.rectTransform.Stretch(24);
        FitText(_build, 11, 19);
    }

    private static RelicRow BuildRelicRow(Transform parent, Action onBuy) {
        Button b = CreateButton("Relic", parent, "", 21, onBuy, out Text label, ButtonStyle.Wood, 2f);
        b.GetComponent<ButtonJuice>().HoverScale = 1.02f;
        label.alignment = TextAnchor.MiddleLeft;
        label.font = UIFactory.Font;
        label.supportRichText = true;
        label.rectTransform.offsetMin = new Vector2(34, 4);
        label.rectTransform.offsetMax = new Vector2(-150, -4);
        FitText(label, 13, 21);
        var row = new RelicRow { Button = b, Label = label };
        row.Stripe = CreatePanel("Stripe", b.transform, Color.clear);
        row.Stripe.raycastTarget = false;
        row.Stripe.rectTransform.anchorMin = Vector2.zero;
        row.Stripe.rectTransform.anchorMax = new Vector2(0, 1);
        row.Stripe.rectTransform.offsetMin = new Vector2(12, 12);
        row.Stripe.rectTransform.offsetMax = new Vector2(20, -12);
        Image badge = SkinPanel("CostBadge", b.transform, k => k.Wood, ButtonColor, 2.4f);
        badge.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(124, 44));
        CoinIcon(badge.transform, 12, 24);
        row.Cost = Title("Cost", badge.transform, "", 23, TextAnchor.MiddleRight, InkLight);
        row.Cost.rectTransform.Stretch();
        row.Cost.rectTransform.offsetMin = new Vector2(38, 2);
        row.Cost.rectTransform.offsetMax = new Vector2(-14, -2);
        return row;
    }

    #endregion

    #region Refreshing

    private void Refresh() {
        if (_gm.State == GameState.Draft) RefreshLoot();
        else if (_gm.State == GameState.Shop) RefreshShop();
    }

    private void RefreshWindow(Window w) {
        w.Coins.text = $"{Wallet.Instance.Coins}";
        int cost = Offers.Instance.RerollCost;
        w.RerollLabel.text = $"Reroll: {cost} coins";
        w.Reroll.interactable = Wallet.Instance.CanAfford(cost);

        w.CarriedTitle.text = $"Your weapons {Loadout.Weapons.Count}/{Loadout.MAX_WEAPONS}";
        for (int i = 0; i < w.Carried.Count; i++) {
            CarriedSlot slot = w.Carried[i];
            bool filled = i < Loadout.Weapons.Count;
            slot.Group.alpha = filled ? 1f : 0.5f;
            slot.Combine.gameObject.SetActive(filled && Loadout.CanCombine(i));
            slot.Sell.gameObject.SetActive(filled && Loadout.CanSell);
            if (!filled) {
                slot.Name.text = "Empty";
                slot.Stripe.color = Color.clear;
                continue;
            }
            WeaponItem item = Loadout.Weapons[i];
            slot.Name.text = $"{item.Def.Name}\n<size=15><color={Muted}>{item.Rarity}   Cure {item.Cure:0.#}</color></size>";
            slot.Stripe.color = Rarities.ColorOf(item.Rarity);
            slot.SellLabel.text = $"Sell +{Loadout.SellValueOf(item, _gm.NextWave)}";
        }
    }

    private void RefreshLoot() {
        RefreshWindow(_loot);
        var r = _gm.LastWaveResult;
        _loot.Header.text = $"WAVE {r.Wave} OF {WaveManager.LAST_WAVE} SURVIVED";
        _loot.Summary.text = $"{r.Survivors} healthy +{r.SurvivorCoins}     Survival bonus +{r.ClearBonus}     Village health +{r.HealthBonus}     {r.Cured} cured";

        for (int i = 0; i < _blessings.Count; i++) {
            Card card = _blessings[i];
            bool shown = i < _gm.DraftChoices.Count;
            card.Button.gameObject.SetActive(shown);
            if (!shown) continue;
            BuffDef buff = _gm.DraftChoices[i];
            bool chosen = _gm.ChosenBuff == buff;
            int stacks = Run.BuffStacks(buff);
            SetTag(card, buff.Rarity);
            card.Name.text = buff.Name;
            card.Body.text = stacks > 0 && !chosen ? $"{buff.Description}\n<size=17><color={Muted}>You have {stacks}</color></size>" : buff.Description;
            card.Action.text = chosen ? "Chosen" : "Choose";
            card.Button.interactable = _gm.ChosenBuff == null;
            card.Group.alpha = _gm.ChosenBuff == null || chosen ? 1f : 0.45f;
        }

        WeaponItem[] offers = Offers.Instance.Weapons;
        for (int i = 0; i < _weapons.Count; i++) {
            Card card = _weapons[i];
            WeaponItem item = i < offers.Length ? offers[i] : null;
            card.Coin.SetActive(item != null);
            card.Tag.gameObject.SetActive(item != null);
            card.Group.alpha = item != null ? 1f : 0.45f;
            if (item == null) {
                card.Name.text = "Bought";
                card.Body.text = "";
                card.Action.text = "Sold out";
                card.Button.interactable = false;
                continue;
            }
            int price = Loadout.PriceOf(item, _gm.NextWave);
            bool room = Loadout.HasRoomFor(item);
            WeaponDef def = item.Def;
            SetTag(card, item.Rarity);
            card.Name.text = def.Name;
            string note = Loadout.CombinesWithCarried(item) ? $"<color={Good}>Combines with the one you carry</color>"
                : !room ? $"<color=#b0291a>Your weapon slots are full: sell or combine one first</color>"
                : $"<color={Muted}>{def.Family} weapon</color>";
            card.Body.text = $"{def.Description}\n<size=17><color={Muted}>Cure {item.Cure:0.#}   Every {item.Cooldown:0.##}s   Range {def.Range:0.#}m   Contact {def.Contact:0.#}m</color>\n{note}</size>";
            card.Action.text = room ? $"Buy {price}" : "Full";
            bool affordable = Wallet.Instance.CanAfford(price);
            card.Button.interactable = room && affordable;
            card.Action.color = affordable ? InkLight : new Color(1f, 0.75f, 0.65f);
            if (!affordable) card.Group.alpha = 0.7f;
        }

        _loot.Next.interactable = _gm.CanLeaveDraft;
        _loot.NextLabel.text = _gm.CanLeaveDraft ? "To the relic shop" : "Choose a blessing first";
    }

    private static void SetTag(Card card, Rarity rarity) {
        card.Tag.color = Rarities.ColorOf(rarity);
        card.TagLabel.text = rarity.ToString().ToUpper();
    }

    private void RefreshShop() {
        RefreshWindow(_shop);
        _shop.Header.text = "RELIC SHOP";
        _shop.Summary.text = "Relics last for the rest of the run.";
        _shop.NextLabel.text = _gm.NextWave >= WaveManager.LAST_WAVE ? "Start the final wave" : $"Start wave {_gm.NextWave}";

        RelicDef[] offers = Offers.Instance.Relics;
        for (int i = 0; i < _relics.Count; i++) {
            RelicRow row = _relics[i];
            row.Button.gameObject.SetActive(i < offers.Length);
            if (i >= offers.Length) continue;
            RelicDef relic = offers[i];
            if (relic == null) {
                row.Label.text = $"<color={Muted}>Bought</color>";
                row.Stripe.color = Color.clear;
                row.Cost.text = "-";
                row.Button.interactable = false;
                continue;
            }
            int price = Rarities.Price(relic.Rarity, _gm.NextWave);
            string owned = relic.Max > 1 ? $"  <size=17><color={Good}>{Run.RelicCount(relic.Id)}/{relic.Max}</color></size>" : "";
            row.Label.text = $"{relic.Name}{owned}  <size=16><color={Muted}>{relic.Rarity}</color></size>\n<size=18><color={Muted}>{relic.Description}</color></size>";
            row.Stripe.color = Rarities.ColorOf(relic.Rarity);
            row.Cost.text = $"{price}";
            row.Button.interactable = Wallet.Instance.CanAfford(price);
        }
        _buildTitle.text = Characters.Current.Name;
        _build.text = DescribeRun();
    }

    private string DescribeRun() {
        PlayerStats s = PlayerStats.Instance;
        var sb = new StringBuilder();
        sb.Append($"{Characters.Current.PassiveText}\n\n<size=22>Stats</size>\n");
        sb.Append($"<color={Muted}>Hearts</color> {(Player.Exists ? Player.Instance.Health : 0)}/{s.GetInt(StatType.MaxHealth)}    ");
        sb.Append($"<color={Muted}>Speed</color> {s.Get(StatType.MoveSpeed):0.#}    <color={Muted}>Luck</color> {s.Get(StatType.Luck):0}\n");
        sb.Append($"<color={Muted}>Cure power</color> {Percent(StatType.CurePower)}    <color={Muted}>Attack speed</color> {Percent(StatType.AttackSpeed)}\n");
        sb.Append($"<color={Muted}>Contact area</color> {Percent(StatType.ContactArea)}    <color={Muted}>Range</color> {Percent(StatType.Range)}\n");
        sb.Append($"<color={Muted}>Miracle chance</color> {Percent(StatType.MiracleChance)}    <color={Muted}>Coins</color> {Percent(StatType.CoinMultiplier)}\n");

        sb.Append("\n<size=22>Relics</size>\n");
        int before = sb.Length;
        foreach (RelicDef r in ItemCatalog.Relics) AppendOwned(sb, before, r.Name, Run.RelicCount(r.Id));
        if (sb.Length == before) sb.Append($"<color={Muted}>None yet</color>");

        sb.Append("\n\n<size=22>Blessings</size>\n");
        before = sb.Length;
        foreach (BuffDef b in ItemCatalog.Buffs) AppendOwned(sb, before, b.Name, Run.BuffStacks(b));
        if (sb.Length == before) sb.Append($"<color={Muted}>None yet</color>");
        return sb.ToString();
    }

    private static string Percent(StatType stat) => $"{PlayerStats.Instance.Get(stat) * 100f:0}%";

    private static void AppendOwned(StringBuilder sb, int start, string name, int count) {
        if (count <= 0) return;
        if (sb.Length > start) sb.Append(", ");
        sb.Append(name);
        if (count > 1) sb.Append(" x").Append(count);
    }

    private static void DealCards(List<Card> cards, float delay) {
        for (int i = 0; i < cards.Count; i++) {
            Transform t = cards[i].Button.transform;
            t.DOKill(true);
            t.localScale = Vector3.one * 0.6f;
            t.DOScale(1f, 0.4f).SetDelay(delay + i * 0.08f).SetEase(Ease.OutBack, 1.6f).SetUpdate(true);
        }
    }

    #endregion
}
