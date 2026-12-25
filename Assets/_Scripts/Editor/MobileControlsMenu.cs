using UnityEditor;
using UnityEngine;

public static class MobileControlsMenu {
    private const string MENU = "Tools/Poison Prison/Mobile Controls";

    [MenuItem(MENU, false, 0)]
    private static void Toggle() {
        bool on = !IsOn();
        if (Application.isPlaying) {
            TouchControls.SetEnabled(on);
        }
        else {
            PlayerPrefs.SetInt(TouchControls.PREF_KEY, on ? 1 : 0);
            PlayerPrefs.Save();
        }
        Debug.Log($"Poison Prison: mobile controls {(on ? "ON" : "OFF")}");
    }

    [MenuItem(MENU, true)]
    private static bool Validate() {
        Menu.SetChecked(MENU, IsOn());
        return true;
    }

    private static bool IsOn() {
        return Application.isPlaying ? TouchControls.Enabled : TouchControls.SavedOrDetected();
    }
}
