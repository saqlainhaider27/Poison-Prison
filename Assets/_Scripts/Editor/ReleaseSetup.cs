using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

[InitializeOnLoad]
public static class ReleaseSetup {
    private const string GAME_SCENE = "Assets/Scenes/Game.unity";
    private const string PRODUCT = "Poison Prison";
    private const string VERSION = "1.0.0";

    static ReleaseSetup() {
        EditorApplication.delayCall += () => {
            if (PlayerSettings.bundleVersion == "0.1.0") Apply();
        };
    }

    [MenuItem("Tools/Poison Prison/Apply Release Settings")]
    public static void Apply() {
        PlayerSettings.productName = PRODUCT;
        PlayerSettings.bundleVersion = VERSION;
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.forceSingleInstance = true;
        PlayerSettings.runInBackground = false;
        PlayerSettings.visibleInBackground = false;
        PlayerSettings.allowFullscreenSwitch = true;
        PlayerSettings.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
        PlayerSettings.SetStackTraceLogType(LogType.Warning, StackTraceLogType.None);
        PlayerSettings.SetStackTraceLogType(LogType.Error, StackTraceLogType.ScriptOnly);
        PlayerSettings.SetStackTraceLogType(LogType.Exception, StackTraceLogType.ScriptOnly);

        var scenes = EditorBuildSettings.scenes.ToList();
        if (!scenes.Any(s => s.path == GAME_SCENE)) {
            scenes.Insert(0, new EditorBuildSettingsScene(GAME_SCENE, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Release settings applied: {PRODUCT} {VERSION}");
    }

    [MenuItem("Tools/Poison Prison/Build Windows")]
    public static void BuildWindows() {
        Apply();
        string dir = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "Windows");
        Directory.CreateDirectory(dir);
        var options = new BuildPlayerOptions {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = Path.Combine(dir, "PoisonPrison.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded) {
            Debug.Log($"Build succeeded: {options.locationPathName} ({report.summary.totalSize / (1024 * 1024)} MB)");
            EditorUtility.RevealInFinder(options.locationPathName);
        } else {
            Debug.LogError($"Build failed: {report.summary.result}, {report.summary.totalErrors} errors");
        }
    }
}
