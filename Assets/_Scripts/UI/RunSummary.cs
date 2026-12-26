using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using static UIFactory;
using static GameHUD;

// A picture and a value for each stat, with the name in its tooltip; green is better than the base value, red is worse.
public class StatGrid {
    private const float INSET = 24f;
    private const float COLUMN_GAP = 28f;

    private static readonly Color Better = Skinned ? new Color(0.2f, 0.45f, 0.08f) : new Color(0.6f, 0.9f, 0.5f);
    private static readonly Color Worse = Skinned ? new Color(0.7f, 0.16f, 0.1f) : new Color(1f, 0.5f, 0.4f);

    private readonly List<Text> _values = new List<Text>();

    public float Height { get; }

    public StatGrid(Transform parent, float top, float width, int columns, float rowHeight) {
        float column = (width - INSET * 2f - COLUMN_GAP * (columns - 1)) / columns;
        for (int i = 0; i < StatInfo.Shown.Count; i++) {
            float x = INSET + i % columns * (column + COLUMN_GAP);
            float y = top - i / columns * rowHeight;
            _values.Add(Cell(parent, StatInfo.Shown[i], x, y, column, rowHeight));
        }
        Height = Mathf.CeilToInt(StatInfo.Shown.Count / (float)columns) * rowHeight;
    }

    public void Refresh() {
        for (int i = 0; i < _values.Count; i++) {
            StatDef def = StatInfo.Shown[i];
            float value = PlayerStats.Instance.GetStat(def.Stat).Value;
            _values[i].text = def.Format(value);
            int change = StatInfo.Compare(def, value);
            _values[i].color = change > 0 ? Better : change < 0 ? Worse : Ink;
        }
    }

    private static Text Cell(Transform parent, StatDef stat, float x, float y, float width, float height) {
        Image area = CreatePanel(stat.Name, parent, Color.clear);
        TopLeft(area.rectTransform, x, y, width, height);
        HoverTip tip = HoverTip.Add(area);
        tip.Stat = stat;
        float iconSize = Mathf.Min(height * 0.8f, 52f);
        tip.Anchor = TopLeft(CreateIcon("Icon", area.transform, stat.Icon).rectTransform, 0f, (iconSize - height) * 0.5f, iconSize, iconSize);
        Text value = InkLabel("Value", area.transform, "", Mathf.RoundToInt(iconSize * 0.54f), TextAnchor.MiddleLeft, FontStyle.Bold);
        TopLeft(value.rectTransform, iconSize + 12f, 0f, width - iconSize - 12f, height);
        return value;
    }

    // One line: label, value on the right, and a faint rule underneath.
    public static Text Row(Transform parent, string name, float x, float y, float width, float height) {
        int size = Mathf.RoundToInt(Mathf.Min(height * 0.6f, 24f));
        Text label = InkLabel(name, parent, name, size, TextAnchor.MiddleLeft);
        TopLeft(label.rectTransform, x, y, width, height);
        Text value = InkLabel(name + "Value", parent, "", size, TextAnchor.MiddleRight, FontStyle.Bold);
        TopLeft(value.rectTransform, x, y, width, height);
        Image rule = CreatePanel("Rule", parent, new Color(0.35f, 0.2f, 0.08f, 0.18f));
        rule.raycastTarget = false;
        TopLeft(rule.rectTransform, x, y - height + 1f, width, 2f);
        return value;
    }
}

// The screen after a run: what happened, the final stats, and everything that was carried.
public class RunSummary {
    private const float WIDTH = 1640f;
    private const float HEIGHT = 850f;
    private const float PAD = 44f;
    private const float GAP = 24f;
    private const float TOP = 176f;
    private const float PANEL_HEIGHT = 500f;
    private const float COLUMN = (WIDTH - PAD * 2f - GAP * 2f) / 3f;
    private const float ROW = 46f;

    private static readonly string Muted = Skinned ? "#8a6542" : "#cccccc";

    private readonly GameManager _gm;
    private readonly bool _lost;
    private readonly Text _title;
    private readonly Text _headline;
    private readonly Text[] _results;
    private readonly StatGrid _stats;
    private readonly WeaponTile[] _weapons = new WeaponTile[Loadout.MAX_WEAPONS];
    private readonly Text _owned;

    public RectTransform Window { get; }

    public RunSummary(GameManager gm, Transform screen, bool lost, string again) {
        _gm = gm;
        _lost = lost;
        Window = Plaque("Window", screen, 0.8f).rectTransform;
        Window.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -14), new Vector2(WIDTH, HEIGHT));
        _title = HeaderPlate(Window, "", 820, lost);
        _headline = Title("Headline", Window, "", 28, TextAnchor.MiddleCenter, InkLight);
        TopStretch(_headline.rectTransform, -66, 40, PAD);

        Transform results = Panel(0, "This run");
        string[] names = { "Character", "Waves cleared", "Villagers cured", "Best cure combo", "Coins earned", "Relics", "Blessings", "Best wave ever", "Runs won" };
        _results = new Text[names.Length];
        for (int i = 0; i < names.Length; i++) _results[i] = StatGrid.Row(results, names[i], 24f, -26f - i * ROW, COLUMN - 48f, ROW);

        _stats = new StatGrid(Panel(1, "Final stats"), -30f, COLUMN, 2, 73f);

        Transform build = Panel(2, "Your build");
        const float tileGap = 8f;
        const float tile = (COLUMN - 48f - tileGap * (Loadout.MAX_WEAPONS - 1)) / Loadout.MAX_WEAPONS;
        for (int i = 0; i < _weapons.Length; i++) {
            _weapons[i] = new WeaponTile(build, tile);
            TopLeft(_weapons[i].Rect, 24f + i * (tile + tileGap), -26f, tile, tile);
        }
        const float ownedTop = 26f + tile + 20f;
        _owned = InkLabel("Owned", build, "", 19, TextAnchor.UpperLeft);
        _owned.supportRichText = true;
        TopStretch(_owned.rectTransform, -ownedTop, PANEL_HEIGHT - ownedTop - 20f, 24);
        _owned.resizeTextForBestFit = true;
        _owned.resizeTextMinSize = 11;
        _owned.resizeTextMaxSize = 19;
        _owned.verticalOverflow = VerticalWrapMode.Truncate;

        Button restart = CreateButton("Restart", Window, again, 32, () => _gm.Restart(), out _, ButtonStyle.Red, 0.6f);
        ((RectTransform)restart.transform).Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-200, 42), new Vector2(370, 92));
        Button menu = CreateButton("MainMenu", Window, "Main menu", 32, () => _gm.QuitToMenu(), out _, ButtonStyle.Wood, 0.6f);
        ((RectTransform)menu.transform).Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(200, 42), new Vector2(370, 92));
    }

    private Transform Panel(int column, string title) {
        float x = PAD + column * (COLUMN + GAP);
        Text heading = Title(title, Window, title, 28, TextAnchor.MiddleLeft, InkLight);
        TopLeft(heading.rectTransform, x + 8f, -TOP + 48f, COLUMN - 8f, 40f);
        Image panel = SkinPanel(title + "Panel", Window, k => k.Parchment, new Color(0, 0, 0, 0.3f), 1.2f);
        TopLeft(panel.rectTransform, x, -TOP, COLUMN, PANEL_HEIGHT);
        return panel.transform;
    }

    public void Refresh() {
        SaveSystem.Records records = SaveSystem.GetRecords();
        RunProgress run = RunProgress.Instance;
        if (_lost) {
            _title.text = string.IsNullOrEmpty(_gm.GameOverReason) ? "GAME OVER" : _gm.GameOverReason;
            _headline.text = _gm.NewBestThisRun ? "New record!" : $"You fell on wave {_gm.Waves.CurrentWave} of {WaveManager.LAST_WAVE}";
        } else {
            _title.text = "THE VILLAGE IS SAVED!";
            _headline.text = _gm.UnlockedCharacter != null
                ? $"New character unlocked: {_gm.UnlockedCharacter.Name}!"
                : $"{Characters.Current.Name} survived all {WaveManager.LAST_WAVE} waves";
        }

        string[] values = {
            Characters.Current.Name,
            $"{Mathf.Max(0, _gm.NextWave - 1)} of {WaveManager.LAST_WAVE}",
            $"{_gm.RunCured}",
            $"x{(CoinCombo.Instance != null ? CoinCombo.Instance.BestThisRun : 0)}",
            $"{Wallet.Instance.TotalEarned}",
            $"{Total(run.AllRelics)}",
            $"{Total(run.AllBuffStacks)}",
            $"{records.BestWave}",
            $"{records.RunsWon} of {records.RunsPlayed}",
        };
        for (int i = 0; i < values.Length; i++) _results[i].text = values[i];

        _stats.Refresh();
        IReadOnlyList<WeaponItem> carried = Loadout.Instance.Weapons;
        for (int i = 0; i < _weapons.Length; i++) _weapons[i].Set(i < carried.Count ? carried[i] : null);
        _owned.text = OwnedItems();
    }

    private static int Total(IReadOnlyDictionary<string, int> owned) {
        int total = 0;
        foreach (int count in owned.Values) total += count;
        return total;
    }

    public static string OwnedItems() {
        RunProgress run = RunProgress.Instance;
        var relics = new StringBuilder();
        foreach (RelicDef r in ItemCatalog.Relics) Append(relics, r.Name, run.RelicCount(r.Id));
        var blessings = new StringBuilder();
        foreach (BuffDef b in ItemCatalog.Buffs) Append(blessings, b.Name, run.BuffStacks(b));
        return $"<color={Muted}>Relics</color>\n{OrNone(relics)}\n\n<color={Muted}>Blessings</color>\n{OrNone(blessings)}";
    }

    private static string OrNone(StringBuilder items) => items.Length > 0 ? items.ToString() : "None yet";

    private static void Append(StringBuilder items, string name, int count) {
        if (count <= 0) return;
        if (items.Length > 0) items.Append(", ");
        items.Append(name);
        if (count > 1) items.Append(" x").Append(count);
    }
}
