using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VillageBuilder {
    private const string ROOT = "Assets/PolygonWesternFrontier/Prefabs/";
    private const int SEED_DEFAULT = 1337;

    [MenuItem("Tools/Poison Prison/Build Village")]
    public static void BuildDefault() => Build(SEED_DEFAULT);

    [MenuItem("Tools/Poison Prison/Build Village (Random Layout)")]
    public static void BuildRandom() => Build(System.Environment.TickCount);

    public static void Build(int seed) {
        if (EditorApplication.isPlaying) {
            Debug.LogWarning("Stop Play mode before building the village.");
            return;
        }

        GameObject old = GameObject.Find("Village");
        if (old != null) Undo.DestroyObjectImmediate(old);
        GameObject oldEnv = GameObject.Find("Environment");
        if (oldEnv != null) {
            Undo.RecordObject(oldEnv, "Disable old environment");
            oldEnv.SetActive(false);
        }

        GameObject rootGo = new GameObject("Village");
        Undo.RegisterCreatedObjectUndo(rootGo, "Build Village");
        rootGo.AddComponent<VillageArea>();
        VillageGenerator gen = rootGo.AddComponent<VillageGenerator>();
        AssignPrefabs(gen);

        gen.Generate(gen.HalfSizeForWave(1), seed, false);

        ConfigureSceneObjects(gen);
        SetupAtmosphere();
        BakeNavMesh(gen);

        EditorSceneManager.MarkSceneDirty(rootGo.scene);
        EditorSceneManager.SaveScene(rootGo.scene);
        Selection.activeGameObject = rootGo;
        Debug.Log($"Poison Prison: village generator set up (seed {seed}), {rootGo.GetComponentsInChildren<Renderer>().Length} renderers. Each wave builds a new layout at runtime.");
    }

    private static void AssignPrefabs(VillageGenerator gen) {
        gen.SandMaterial = GetMaterial("VillageSand", new Color(0.78f, 0.63f, 0.42f));
        gen.DirtMaterial = GetMaterial("VillageDirt", new Color(0.6f, 0.45f, 0.3f));
        gen.WallPiece = Load("Buildings/SM_Bld_Fort_Wall_01");
        gen.Tower = Load("Buildings/SM_Bld_Fort_TowerCorner_01") ?? Load("Buildings/SM_Bld_Fort_Tower_01");
        gen.Gate = Load("Buildings/SM_Bld_Fort_Entrance_01");
        gen.Centerpiece = Load("Props/SM_Prop_Fountain_01");
        gen.PlazaProps = LoadAll("Props/SM_Prop_LogSeat_01", "Props/SM_Prop_Barrel_Dirt_01", "Props/SM_Prop_PlantPot_02", "Props/SM_Prop_Lantern_01", "Props/SM_Prop_PlantPot_03");
        gen.Houses = LoadAll(
            "Buildings/SM_Bld_Cabin_01", "Buildings/SM_Bld_Mexican_01", "Buildings/SM_Bld_Mexican_02",
            "Buildings/SM_Bld_Mexican_03", "Buildings/SM_Bld_Mexican_04", "Buildings/SM_Bld_Barn_01",
            "Buildings/SM_Bld_Tent_01", "Buildings/SM_Bld_Tent_02", "Buildings/SM_Bld_Outhouse_01",
            "Buildings/SM_Bld_Teepee_01");
        gen.Props = LoadAll(
            "Props/SM_Prop_Barrel_Dirt_01", "Props/SM_Prop_Alcohol_Barrel_01", "Props/SM_Prop_Crate_01", "Props/SM_Prop_Crate_02",
            "Props/SM_Prop_Cart_01", "Props/SM_Prop_Cart_02", "Props/SM_Prop_Wagon_Destroyed_01", "Props/SM_Prop_WaterTrough_01",
            "Props/SM_Prop_LogPile_01", "Props/SM_Prop_WoodPile_01", "Props/SM_Prop_WoodPile_02", "Props/SM_Prop_Campfire_01",
            "Props/SM_Prop_WashingLine_01", "Props/SM_Prop_Barricade_Wood_01", "Props/SM_Prop_Barricade_Sand_01", "Props/SM_Prop_Stack_01",
            "Props/SM_Prop_Stack_02", "Props/SM_Prop_Table_01", "Props/SM_Prop_Chair_01", "Props/SM_Prop_RockingChair_01",
            "Props/SM_Prop_Lantern_01", "Props/SM_Prop_FlagPole_01", "Props/SM_Prop_WagonWheel_01", "Props/SM_Prop_Basket_01",
            "Props/SM_Prop_Tnt_Barrel_01", "Props/SM_Prop_Weapon_Rack_01", "Props/SM_Prop_PlankFence_01", "Props/SM_Prop_PlankFence_02",
            "Props/SM_Prop_SkinRack_01", "Props/SM_Prop_WoodBox_01", "Props/SM_Prop_Chest_01", "Props/SM_Prop_PlantPot_01");
        gen.StreetProps = LoadAll(
            "Props/SM_Prop_Barrel_Dirt_01", "Props/SM_Prop_Alcohol_Barrel_01", "Props/SM_Prop_Crate_01", "Props/SM_Prop_Crate_02",
            "Props/SM_Prop_Lantern_01", "Props/SM_Prop_WaterTrough_01", "Props/SM_Prop_Basket_01", "Props/SM_Prop_WoodBox_01");
        gen.SmallDecor = LoadAll(
            "Environments/SM_Env_Grass_Desert_01", "Environments/SM_Env_Grass_Shrub_01", "Environments/SM_Env_Flower_01",
            "Environments/SM_Env_Flower_02", "Environments/SM_Env_ShrubGrass_01", "Environments/SM_Env_ShrubGrass_02",
            "Environments/SM_Env_RockSmall_01", "Environments/SM_Env_RockSmall_02");
        gen.MediumNature = LoadAll(
            "Environments/SM_Env_Cactus_01", "Environments/SM_Env_Cactus_02", "Environments/SM_Env_Shrub_01",
            "Environments/SM_Env_Shrub_02", "Environments/SM_Env_Tree_Desert_01", "Environments/SM_Env_TreeStump_01");
        gen.OuterNature = LoadAll(
            "Environments/SM_Env_Cactus_Large_01", "Environments/SM_Env_Cactus_Large_02", "Environments/SM_Env_Cactus_Large_03",
            "Environments/SM_Env_Cactus_Large_04", "Environments/SM_Env_RockTall_01", "Environments/SM_Env_RockTall_02",
            "Environments/SM_Env_RockFlat_01", "Environments/SM_Env_RockFlat_02", "Environments/SM_Env_Tree_Desert_01",
            "Environments/SM_Env_Tree_Desert_02", "Environments/SM_Env_Tree_Dead_01", "Environments/SM_Env_Shrub_03",
            "Environments/SM_Env_Birch_Clump_01");
        EditorUtility.SetDirty(gen);
    }

    private static void ConfigureSceneObjects(VillageGenerator gen) {
        Player player = Object.FindAnyObjectByType<Player>();
        if (player != null) {
            Undo.RecordObject(player.transform, "Move player");
            player.transform.SetPositionAndRotation(gen.PlayerSpawn, Quaternion.identity);
        }

        GameObject vcam = GameObject.Find("CinemachineCamera");
        if (vcam != null) {
            foreach (MonoBehaviour mb in vcam.GetComponents<MonoBehaviour>()) {
                var so = new SerializedObject(mb);
                SerializedProperty offset = so.FindProperty("FollowOffset");
                if (offset != null) offset.vector3Value = new Vector3(0f, 14f, -6.5f);
                SerializedProperty fov = so.FindProperty("Lens.FieldOfView");
                if (fov != null) fov.floatValue = 48f;
                so.ApplyModifiedProperties();
            }
        }

        float half = gen.MaxHalfSize;
        foreach (Spawner spawner in Object.FindObjectsByType<Spawner>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
            var so = new SerializedObject(spawner);
            so.FindProperty("_spawnBoundsMin").vector3Value = new Vector3(-half + 3f, 0f, -half + 3f);
            so.FindProperty("_spawnBoundsMax").vector3Value = new Vector3(half - 3f, 0f, half - 3f);
            so.ApplyModifiedProperties();
        }
    }

    private static void SetupAtmosphere() {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.85f, 0.75f, 0.6f);
        RenderSettings.fogStartDistance = 35f;
        RenderSettings.fogEndDistance = 90f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.75f, 0.8f, 0.9f);
        RenderSettings.ambientEquatorColor = new Color(0.75f, 0.65f, 0.5f);
        RenderSettings.ambientGroundColor = new Color(0.4f, 0.32f, 0.22f);
    }

    private static void BakeNavMesh(VillageGenerator gen) {
        if (Object.FindAnyObjectByType<NavMeshSurface>() == null) {
            GameObject go = new GameObject("NavMeshSurface");
            Undo.RegisterCreatedObjectUndo(go, "NavMesh");
            go.AddComponent<NavMeshSurface>();
        }
        NavMeshSurface surface = gen.ConfigureSurface();
        Undo.RecordObject(surface, "Bake NavMesh");

        string path = surface.navMeshData != null ? AssetDatabase.GetAssetPath(surface.navMeshData) : null;
        surface.RemoveData();
        surface.BuildNavMesh();
        if (surface.navMeshData != null) {
            if (string.IsNullOrEmpty(path)) {
                string scenePath = surface.gameObject.scene.path;
                string dir = string.IsNullOrEmpty(scenePath) ? "Assets" : System.IO.Path.GetDirectoryName(scenePath).Replace('\\', '/');
                path = $"{dir}/NavMesh-Village.asset";
            }
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) {
                AssetDatabase.DeleteAsset(path);
            }
            AssetDatabase.CreateAsset(surface.navMeshData, path);
            surface.AddData();
            EditorUtility.SetDirty(surface);
        }
        AssetDatabase.SaveAssets();
    }

    private static GameObject Load(string relative) {
        GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(ROOT + relative + ".prefab");
        if (go == null) Debug.LogWarning($"VillageBuilder: missing prefab {relative}");
        return go;
    }

    private static GameObject[] LoadAll(params string[] paths) => paths.Select(Load).Where(g => g != null).ToArray();

    private static Material GetMaterial(string name, Color color) {
        string path = $"Assets/Materials/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.color = color;
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.05f);
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
