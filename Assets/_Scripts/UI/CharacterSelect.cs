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
    private const int BASE_HEARTS = 3;
    private const float BASE_SPEED = 7f;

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
    private readonly Text _weapons;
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

        string[] labels = { "Hearts", "Move speed", "Cure power", "Attack speed", "Range", "Contact area", "Resistance", "Luck" };
        for (int i = 0; i < labels.Length; i++) _stats.Add(BuildStat(page.transform, labels[i], -66f - i * 42f));

        _passive = InkLabel("Passive", page.transform, "", 22, TextAnchor.UpperLeft);
        _passive.supportRichText = true;
        TopStretch(_passive.rectTransform, -418, 130, 32);
        _weapons = InkLabel("Weapons", page.transform, "", 22, TextAnchor.UpperLeft);
        _weapons.supportRichText = true;
        TopStretch(_weapons.rectTransform, -560, 150, 32);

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

        Sprite portrait = Resources.Load<Sprite>("Portraits/" + character.Id);
        if (portrait == null) {
            label.text = unlocked ? character.Name : "?";
            return;
        }
        UnityEngine.Object.Destroy(label.gameObject);
        Image picture = CreatePanel("Portrait", b.transform, unlocked ? Color.white : HiddenPortrait);
        picture.sprite = portrait;
        picture.preserveAspect = true;
        picture.raycastTarget = false;
        picture.rectTransform.Stretch(11f);
    }

    private static StatRow BuildStat(Transform parent, string name, float y) {
        Text label = InkLabel(name, parent, name, 21, TextAnchor.MiddleLeft);
        TopLeft(label.rectTransform, 32, y, 150, 34);
        var row = new StatRow();
        row.FillImage = CreateBar(name + "Bar", parent, new Color(0, 0, 0, 0.4f), Neutral, out row.Fill, true);
        TopLeft((RectTransform)row.FillImage.transform.parent.parent, 184, y - 9f, 196, 16);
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
        _status.text = !unlocked ? $"Clear wave {WaveManager.LAST_WAVE} to unlock" : best > 0 ? $"Best wave: {best}" : "Not played yet";

        SetStat(0, c.Hearts / 5f, $"{c.Hearts}", c.Hearts - BASE_HEARTS);
        SetStat(1, (c.Speed - 5f) / 4f, $"{c.Speed:0.0}", c.Speed - BASE_SPEED);
        SetPercent(2, c.Cure);
        SetPercent(3, c.Haste);
        SetPercent(4, c.Range);
        SetPercent(5, c.Area);
        SetPercent(6, c.Resist);
        SetStat(7, 0.5f + c.Luck / 30f, c.Luck > 0 ? $"+{c.Luck}" : $"{c.Luck}", c.Luck);

        string muted = Skinned ? "#8a6542" : "#cccccc";
        _passive.text = $"<color={muted}>Passive</color>\n{c.PassiveText}";
        string weapons = "";
        foreach (WeaponItem w in c.CreateWeapons()) weapons += $"\n{w.Def.Name}  <size=18><color={muted}>{w.Rarity}</color></size>";
        _weapons.text = $"<color={muted}>Starts with</color>{weapons}";

        _start.interactable = unlocked;
        _startLabel.text = unlocked ? "Start" : "Locked";
    }

    private void SetPercent(int row, float value) {
        int percent = Mathf.RoundToInt(value * 100f);
        SetStat(row, 0.5f + value / 0.7f, percent > 0 ? $"+{percent}%" : $"{percent}%", value);
    }

    private void SetStat(int index, float fill, string text, float comparedToBase) {
        StatRow row = _stats[index];
        SetBar(row.Fill, Mathf.Max(0.06f, fill));
        row.FillImage.color = comparedToBase > 0.001f ? Good : comparedToBase < -0.001f ? Bad : Neutral;
        row.Value.text = text;
    }
}
