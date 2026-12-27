using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UIFactory;
using static GameHUD;

// Portraits on the left, stats on the right; the chosen character stands in the village between them.
public class CharacterSelect {
    private const float PANEL_HEIGHT = 942f;
    private const float GRID_WIDTH = 620f;
    private const float INFO_WIDTH = 560f;
    private const float EDGE = 40f;
    private const int COLUMNS = 4;
    private const float TILE = 132f;
    private const float TILE_GAP = 12f;
    private const float SLIDE = 720f;
    private const int MAX_START_WEAPONS = 2;
    private const float START_TILE = 116f;

    private static readonly StatType[] StatRows = {
        StatType.MaxHealth, StatType.MoveSpeed, StatType.CurePower, StatType.AttackSpeed,
        StatType.Range, StatType.ContactArea, StatType.InfectionTaken, StatType.Luck,
    };

    private static readonly string Muted = Skinned ? "#8a6542" : "#cccccc";
    private static readonly Color Good = new Color(0.35f, 0.7f, 0.2f);
    private static readonly Color Bad = new Color(0.85f, 0.3f, 0.2f);
    private static readonly Color Neutral = new Color(0.85f, 0.65f, 0.3f);
    private static readonly Color SelectedTile = new Color(1f, 0.78f, 0.3f);
    private static readonly Color HiddenPortrait = new Color(0.12f, 0.08f, 0.05f, 0.9f);

    private class StatRow {
        public RectTransform Fill;
        public Image FillImage;
        public Text Value;
    }

    private readonly RectTransform _root;
    private readonly RectTransform _gridPanel;
    private readonly RectTransform _infoPanel;
    private readonly List<Image> _tiles = new List<Image>();
    private readonly List<StatRow> _stats = new List<StatRow>();
    private readonly Text _name;
    private readonly Text _status;
    private readonly Text _passive;
    private readonly WeaponTile[] _weapons = new WeaponTile[MAX_START_WEAPONS];
    private readonly Button _start;
    private readonly Text _startLabel;
    private CharacterDef _shown;

    public bool IsOpen { get; private set; }

    public CharacterSelect(Transform parent, Action onStart, Action onBack) {
        _root = NewRect("Characters", parent).Stretch();

        _gridPanel = Plaque("Grid", _root, 0.8f).rectTransform;
        _gridPanel.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(EDGE, -14), new Vector2(GRID_WIDTH, PANEL_HEIGHT));
        HeaderPlate(_gridPanel, $"CHARACTERS {Characters.UnlockedCount}/{Characters.All.Count}", 480, false);
        for (int i = 0; i < Characters.All.Count; i++) BuildTile(i);

        _infoPanel = Plaque("Info", _root, 0.8f).rectTransform;
        _infoPanel.Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-EDGE, -14), new Vector2(INFO_WIDTH, PANEL_HEIGHT));
        _name = HeaderPlate(_infoPanel, "", 480, false);
        Image page = SkinPanel("Page", _infoPanel, k => k.Parchment, new Color(0, 0, 0, 0.3f), 1.1f);
        TopStretch(page.rectTransform, -58, 738, 30);
        _status = InkLabel("Status", page.transform, "", 22, TextAnchor.MiddleCenter);
        TopStretch(_status.rectTransform, -22, 32, 24);

        for (int i = 0; i < StatRows.Length; i++) _stats.Add(BuildStat(page.transform, StatInfo.Get(StatRows[i]), -66f - i * 42f));

        _passive = InkLabel("Passive", page.transform, "", 22, TextAnchor.UpperLeft);
        _passive.supportRichText = true;
        TopStretch(_passive.rectTransform, -418, 130, 32);
        Text startsWith = InkLabel("StartsWith", page.transform, $"<color={Muted}>Starts with</color>", 22, TextAnchor.MiddleLeft);
        startsWith.supportRichText = true;
        TopStretch(startsWith.rectTransform, -544, 32, 32);
        for (int i = 0; i < MAX_START_WEAPONS; i++) {
            _weapons[i] = new WeaponTile(page.transform, START_TILE);
            TopLeft(_weapons[i].Rect, 32f + i * (START_TILE + 14f), -584, START_TILE, START_TILE);
        }

        Button back = CreateButton("Back", _infoPanel, "Back", 28, onBack, out _, ButtonStyle.Wood, 0.8f);
        ((RectTransform)back.transform).Place(Vector2.zero, Vector2.zero, new Vector2(30, 32), new Vector2(150, 92));
        _start = CreateButton("Start", _infoPanel, "Start", 34, onStart, out _startLabel, ButtonStyle.Red, 0.6f);
        ((RectTransform)_start.transform).Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 32), new Vector2(INFO_WIDTH - 224f, 92));

        _root.gameObject.SetActive(false);
    }

    public void Open() {
        IsOpen = true;
        _root.gameObject.SetActive(true);
        Slide(_gridPanel, EDGE - SLIDE, EDGE);
        Slide(_infoPanel, SLIDE - EDGE, -EDGE);
        CanvasGroup g = Tweens.Group(_root);
        g.blocksRaycasts = true;
        Show(Characters.Selected);
        if (Gamepad.current != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_start.gameObject);
    }

    public void Close() {
        if (!IsOpen) return;
        IsOpen = false;
        Tweens.Group(_root).blocksRaycasts = false;
        CharacterModel.Show(Characters.Selected);
        _infoPanel.DOKill();
        _gridPanel.DOKill();
        _infoPanel.DOAnchorPosX(SLIDE - EDGE, 0.35f).SetEase(Ease.InBack).SetUpdate(true);
        _gridPanel.DOAnchorPosX(EDGE - SLIDE, 0.35f).SetEase(Ease.InBack).SetUpdate(true).OnComplete(() => _root.gameObject.SetActive(false));
    }

    private static void Slide(RectTransform panel, float from, float to) {
        panel.DOKill();
        panel.anchoredPosition = new Vector2(from, panel.anchoredPosition.y);
        panel.DOAnchorPosX(to, 0.55f).SetEase(Ease.OutBack, 1.1f).SetUpdate(true);
    }

    private void BuildTile(int index) {
        CharacterDef character = Characters.All[index];
        bool unlocked = Characters.IsUnlocked(character);
        Button b = CreateButton(character.Id, _gridPanel, "", 16, () => Show(character), out Text label, ButtonStyle.Parchment, 1.6f);
        const float left = (GRID_WIDTH - COLUMNS * TILE - (COLUMNS - 1) * TILE_GAP) * 0.5f;
        TopLeft((RectTransform)b.transform, left + index % COLUMNS * (TILE + TILE_GAP), -60f - index / COLUMNS * (TILE + TILE_GAP), TILE, TILE);
        _tiles.Add(b.GetComponent<Image>());

        if (character.Portrait == null) {
            label.text = unlocked ? character.Name : "?";
            return;
        }
        UnityEngine.Object.Destroy(label.gameObject);
        Image picture = CreatePanel("Portrait", b.transform, unlocked ? Color.white : HiddenPortrait);
        picture.sprite = character.Portrait;
        picture.preserveAspect = true;
        picture.raycastTarget = false;
        picture.rectTransform.Stretch(11f);
    }

    private static StatRow BuildStat(Transform parent, StatDef stat, float y) {
        string name = stat.Name;
        Image area = CreatePanel(name, parent, Color.clear);
        TopLeft(area.rectTransform, 30, y + 3f, 438, 40);
        HoverTip tip = HoverTip.Add(area);
        tip.Stat = stat;
        tip.Anchor = TopLeft(CreateIcon(name + "Icon", parent, stat.Icon).rectTransform, 30, y + 1f, 36, 36);
        var row = new StatRow();
        row.FillImage = CreateBar(name + "Bar", parent, new Color(0, 0, 0, 0.4f), Neutral, out row.Fill, true);
        TopLeft((RectTransform)row.FillImage.transform.parent.parent, 82, y - 9f, 296, 16);
        row.Value = InkLabel(name + "Value", parent, "", 21, TextAnchor.MiddleRight);
        TopLeft(row.Value.rectTransform, 384, y, 84, 34);
        return row;
    }

    private void Show(CharacterDef c) {
        bool unlocked = Characters.IsUnlocked(c);
        if (unlocked) SaveSystem.SelectedCharacter = c.Id;
        if (_shown != c && Player.Exists) {
            Transform body = Player.Instance.transform;
            body.DOKill(true);
            body.DOPunchScale(Vector3.one * 0.08f, 0.3f, 6, 0.6f).SetUpdate(true).SetLink(body.gameObject);
        }
        _shown = c;
        CharacterModel.Show(c, !unlocked);
        for (int i = 0; i < _tiles.Count; i++) _tiles[i].color = Characters.All[i] == c ? SelectedTile : Color.white;

        _name.text = c.Name;
        int best = SaveSystem.BestWaveOf(c.Id);
        _status.text = !unlocked ? $"Clear wave {WaveManager.LastWave} to unlock" : best > 0 ? $"Best wave: {best}" : "Not played yet";

        SetStat(0, c.Hearts / 5f, c.Hearts);
        SetStat(1, (c.MoveSpeed - 5f) / 4f, c.MoveSpeed);
        SetPercent(2, c.CurePower);
        SetPercent(3, c.AttackSpeed);
        SetPercent(4, c.Range);
        SetPercent(5, c.ContactArea);
        SetPercent(6, -c.InfectionResistance);
        float baseLuck = StatInfo.Get(StatType.Luck).Base;
        SetStat(7, (baseLuck + c.Luck) / (baseLuck * 2f), baseLuck + c.Luck);

        _passive.text = $"<color={Muted}>Passive</color>\n{c.PassiveText}";
        WeaponItem[] weapons = c.CreateWeapons();
        for (int i = 0; i < MAX_START_WEAPONS; i++) {
            WeaponItem w = i < weapons.Length ? weapons[i] : null;
            _weapons[i].Set(w);
            _weapons[i].Rect.gameObject.SetActive(w != null);
        }

        _start.interactable = unlocked;
        _startLabel.text = unlocked ? "Start" : "Locked";
    }

    private void SetPercent(int row, float percent) {
        float bonus = percent / 100f;
        SetStat(row, 0.5f + bonus / 0.7f, StatInfo.Get(StatRows[row]).Base * (1f + bonus));
    }

    private void SetStat(int index, float fill, float value) {
        StatRow row = _stats[index];
        StatDef def = StatInfo.Get(StatRows[index]);
        int better = StatInfo.Compare(def, value);
        SetBar(row.Fill, Mathf.Clamp(fill, 0.06f, 1f));
        row.FillImage.color = better > 0 ? Good : better < 0 ? Bad : Neutral;
        row.Value.text = def.Format(value);
    }
}
