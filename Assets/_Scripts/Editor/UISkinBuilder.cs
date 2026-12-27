using System.IO;
using UnityEditor;
using UnityEngine;

public static class UISkinBuilder {
    private const string SPRITES = "Assets/kenney_ui-pack-adventure/PNG/Double/";
    private const string RESOURCES_DIR = "Assets/_SOs/Resources/Visuals";
    private const string SKIN_PATH = RESOURCES_DIR + "/UISkin.asset";

    [MenuItem("Tools/Poison Prison/Build UI Skin")]
    public static void Build() {
        int imported = ConfigureImports();

        if (!AssetDatabase.IsValidFolder(RESOURCES_DIR)) {
            Directory.CreateDirectory(RESOURCES_DIR);
            AssetDatabase.Refresh();
        }
        UISkin skin = AssetDatabase.LoadAssetAtPath<UISkin>(SKIN_PATH);
        if (skin == null) {
            skin = ScriptableObject.CreateInstance<UISkin>();
            AssetDatabase.CreateAsset(skin, SKIN_PATH);
        }

        skin.BodyFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Fredoka-SemiBold.ttf");
        skin.TitleFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Fredoka-Bold.ttf");
        if (skin.BodyFont == null || skin.TitleFont == null) Debug.LogWarning("UISkinBuilder: Fredoka fonts missing in Assets/Fonts");

        skin.Parchment = S("panel_brown");
        skin.ParchmentCorners = S("panel_brown_corners_a");
        skin.Wood = S("panel_brown_dark");
        skin.WoodCorners = S("panel_brown_dark_corners_a");
        skin.Frame = S("panel_border_brown_detail");
        skin.Metal = S("panel_grey_bolts_dark");

        skin.Button = S("button_brown");
        skin.ButtonRed = S("button_red");
        skin.ButtonGrey = S("button_grey");

        skin.BannerHanging = S("banner_hanging");
        skin.BannerCurtain = S("banner_classic_curtain");
        skin.Ribbon = S("banner_modern");

        skin.BarBack = S("progress_transparent");
        skin.BarGreen = S("progress_green");
        skin.BarRed = S("progress_red");
        skin.BarBlue = S("progress_blue");
        skin.BarWhite = S("progress_white");
        skin.BarSmallBack = S("progress_transparent_small");
        skin.BarSmallWhite = S("progress_white_small");

        skin.Round = S("round_brown");
        skin.RoundDark = S("round_brown_dark");
        skin.RoundGrey = S("round_grey");

        skin.MinimapRing = S("minimap_ring_brown");
        skin.MinimapMask = S("round_grey");
        skin.CompassNorth = S("minimap_compass_toon_n");
        skin.PlayerArrow = S("minimap_arrow_a");
        skin.IconHealthy = S("minimap_icon_jewel_white");
        skin.IconInfected = S("minimap_icon_jewel_red");
        skin.IconPatientZero = S("minimap_icon_exclamation_red");
        skin.IconCrate = S("minimap_icon_star_yellow");
        skin.IconLoot = S("minimap_icon_jewel_yellow");

        skin.IconHeart = S("minimap_icon_jewel_red");
        skin.IconHeartEmpty = S("minimap_icon_jewel_white");
        skin.IconCoin = S("minimap_icon_jewel_yellow");
        skin.IconStar = S("minimap_icon_star_yellow");

        skin.PatternDiagonal = S("pattern_diagonal_transparent_small");
        skin.PatternDiagonalRed = S("pattern_diagonal_red_small");
        skin.PatternGrid = S("pattern_grid_paper");

        EditorUtility.SetDirty(skin);
        AssetDatabase.SaveAssets();
        Selection.activeObject = skin;
        Debug.Log($"Poison Prison: UI skin built at {SKIN_PATH} ({imported} sprites configured).");
    }

    private static Sprite S(string name) {
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(SPRITES + name + ".png");
        if (s == null) Debug.LogWarning($"UISkinBuilder: missing sprite {name}");
        return s;
    }

    private static Vector4 BorderFor(string name, int width, int height) {
        if (name.StartsWith("panel_border")) return new Vector4(32, 32, 32, 32);
        if (name.StartsWith("panel_brown_dark_corners") || name.StartsWith("panel_brown_corners")) return new Vector4(34, 34, 34, 34);
        if (name.StartsWith("panel_grey_bolts")) return new Vector4(28, 28, 28, 28);
        if (name.StartsWith("panel_")) return new Vector4(24, 24, 24, 24);
        if (name.StartsWith("button_")) return new Vector4(16, 16, 16, 18);
        if (name == "banner_modern") return new Vector4(70, 24, 70, 24);
        if (name.StartsWith("banner_")) return new Vector4(90, 46, 90, 30);
        if (name.StartsWith("progress_") && height >= 64) return new Vector4(15, 15, 15, 15);
        if (name.StartsWith("progress_")) return new Vector4(14, 14, 14, 14);
        if (name.StartsWith("scrollbar_")) return new Vector4(14, 14, 14, 14);
        if (name.StartsWith("checkbox_")) return new Vector4(14, 14, 14, 14);
        return Vector4.zero;
    }

    private static int ConfigureImports() {
        int count = 0;
        foreach (string file in Directory.GetFiles(SPRITES, "*.png")) {
            string path = file.Replace('\\', '/');
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            string name = Path.GetFileNameWithoutExtension(path);
            importer.GetSourceTextureWidthAndHeight(out int w, out int h);
            bool pattern = name.StartsWith("pattern_");
            Vector4 border = BorderFor(name, w, h);

            bool changed = importer.textureType != TextureImporterType.Sprite ||
                           importer.spriteImportMode != SpriteImportMode.Single ||
                           importer.spriteBorder != border ||
                           importer.mipmapEnabled ||
                           importer.textureCompression != TextureImporterCompression.Uncompressed;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = pattern ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.spritePixelsPerUnit = 100;
            importer.spriteBorder = border;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteMeshType != SpriteMeshType.FullRect) {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                changed = true;
            }
            if (changed) {
                importer.SaveAndReimport();
            }
            count++;
        }
        return count;
    }
}
