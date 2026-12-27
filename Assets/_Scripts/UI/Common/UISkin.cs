using UnityEngine;

[CreateAssetMenu(fileName = "UISkin", menuName = "Poison Prison/UI Skin")]
public class UISkin : ScriptableObject {
    [Header("Fonts")]
    public Font BodyFont;
    public Font TitleFont;

    [Header("Panels")]
    public Sprite Parchment;
    public Sprite ParchmentCorners;
    public Sprite Wood;
    public Sprite WoodCorners;
    public Sprite Frame;
    public Sprite Metal;

    [Header("Buttons")]
    public Sprite Button;
    public Sprite ButtonRed;
    public Sprite ButtonGrey;

    [Header("Banners")]
    public Sprite BannerHanging;
    public Sprite BannerCurtain;
    public Sprite Ribbon;

    [Header("Bars")]
    public Sprite BarBack;
    public Sprite BarGreen;
    public Sprite BarRed;
    public Sprite BarBlue;
    public Sprite BarWhite;
    public Sprite BarSmallBack;
    public Sprite BarSmallWhite;

    [Header("Round")]
    public Sprite Round;
    public Sprite RoundDark;
    public Sprite RoundGrey;

    [Header("Minimap")]
    public Sprite MinimapRing;
    public Sprite MinimapMask;
    public Sprite CompassNorth;
    public Sprite PlayerArrow;
    public Sprite IconHealthy;
    public Sprite IconInfected;
    public Sprite IconPatientZero;
    public Sprite IconCrate;
    public Sprite IconLoot;

    [Header("Icons")]
    public Sprite IconHeart;
    public Sprite IconHeartEmpty;
    public Sprite IconCoin;
    public Sprite IconStar;

    [Header("Patterns")]
    public Sprite PatternDiagonal;
    public Sprite PatternDiagonalRed;
    public Sprite PatternGrid;

    [Header("Colours")]
    public Color InkDark = new Color(0.36f, 0.22f, 0.11f);
    public Color InkLight = new Color(1f, 0.96f, 0.86f);
    public Color Shadow = new Color(0.29f, 0.18f, 0.08f, 0.9f);
    public Color Highlight = new Color(0.55f, 0.85f, 0.3f);
    public Color Danger = new Color(0.9f, 0.3f, 0.25f);

    private static UISkin _current;
    private static bool _loaded;

    public static UISkin Current {
        get {
            if (!_loaded) {
                _loaded = true;
                _current = Resources.Load<UISkin>("Visuals/UISkin");
            }
            return _current;
        }
    }
}
