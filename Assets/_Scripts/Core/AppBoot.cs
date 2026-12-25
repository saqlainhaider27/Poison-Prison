using UnityEngine;

public static class AppBoot {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot() {
        if (!Debug.isDebugBuild) {
            Debug.unityLogger.filterLogType = LogType.Warning;
        }
        if (Application.isMobilePlatform) {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }
        Application.runInBackground = false;
        Tweens.Init();
        ScreenFader.SetBlack();
    }
}
