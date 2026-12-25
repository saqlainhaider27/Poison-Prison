using UnityEngine;
using UnityEngine.SceneManagement;

public static class GroundLayer {
    public const string NAME = "Ground";

    public static int Layer => LayerMask.NameToLayer(NAME);

    public static int Mask {
        get {
            int layer = Layer;
            return layer >= 0 ? 1 << layer : ~LayerMask.GetMask("Player", "Villager", "Ignore Raycast", "UI");
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot() {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        AssignAll();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => AssignAll();

    public static void AssignAll() {
        int layer = Layer;
        if (layer < 0) return;
        foreach (VillageGenerator gen in Object.FindObjectsByType<VillageGenerator>(FindObjectsSortMode.None)) {
            Transform ground = gen.transform.Find("Generated/Ground");
            if (ground != null) Apply(ground, layer);
        }
        foreach (Terrain t in Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None)) {
            t.gameObject.layer = layer;
        }
    }

    public static void Apply(Transform root, int layer) {
        root.gameObject.layer = layer;
        foreach (Transform child in root) Apply(child, layer);
    }
}
