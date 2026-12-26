using UnityEngine;

// The player object carries every character model on one skeleton; this shows the right one.
public static class CharacterModel {
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly Color Silhouette = new Color(0.02f, 0.02f, 0.03f);

    public static void Show(CharacterDef character, bool silhouette = false) {
        if (!Player.Exists) return;
        MaterialPropertyBlock block = null;
        if (silhouette) {
            block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, Silhouette);
        }
        bool found = false;
        SkinnedMeshRenderer[] models = Player.Instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach (SkinnedMeshRenderer model in models) found |= model.name == character.Model;
        if (!found) {
            Debug.LogWarning($"No model named {character.Model} on the player.");
            return;
        }
        foreach (SkinnedMeshRenderer model in models) {
            model.gameObject.SetActive(model.name == character.Model);
            model.SetPropertyBlock(block);
        }
    }
}
