using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class GroundLayerSetup {
    static GroundLayerSetup() {
        EditorApplication.delayCall += Ensure;
    }

    private static void Ensure() {
        if (LayerMask.NameToLayer(GroundLayer.NAME) >= 0) return;
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0) return;
        var so = new SerializedObject(assets[0]);
        SerializedProperty layers = so.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++) {
            SerializedProperty p = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(p.stringValue)) {
                p.stringValue = GroundLayer.NAME;
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                Debug.Log("Added layer '" + GroundLayer.NAME + "' at index " + i);
                return;
            }
        }
    }
}
