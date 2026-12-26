using UnityEngine;
using UnityEngine.UI;
using static UIFactory;

// A square with a weapon's picture and a stripe in its rarity colour. The rest is in its tooltip.
public class WeaponTile {
    private static readonly Color Empty = new Color(0.78f, 0.72f, 0.66f, 0.55f);

    private readonly Image _box;
    private readonly Image _icon;
    private readonly Image _stripe;
    private WeaponItem _item;

    public RectTransform Rect => _box.rectTransform;

    public WeaponTile(Transform parent, float size) {
        _box = SkinPanel("WeaponTile", parent, k => k.Parchment, new Color(0, 0, 0, 0.55f), 1.5f);
        Rect.sizeDelta = new Vector2(size, size);
        _icon = CreateIcon("Icon", _box.transform);
        _icon.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, size * 0.05f), Vector2.one * size * 0.64f);
        _stripe = CreatePanel("Stripe", _box.transform, Color.clear);
        _stripe.raycastTarget = false;
        _stripe.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, size * 0.11f), new Vector2(size * 0.64f, size * 0.06f));
        HoverTip.Add(_box).Weapon = () => _item;
        Set(null);
    }

    public void Set(WeaponItem item) {
        _item = item;
        _icon.SetIcon(item != null ? item.Def.Icon : null);
        _stripe.color = item != null ? Rarities.ColorOf(item.Rarity) : Color.clear;
        _box.color = item != null ? Color.white : Empty;
    }
}
