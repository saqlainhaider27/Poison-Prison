using UnityEngine.InputSystem;

public static class MenuNav {
    public static bool WantsSelection() {
        Keyboard k = Keyboard.current;
        if (k != null && (k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame
            || k.wKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame)) {
            return true;
        }
        Gamepad g = Gamepad.current;
        return g != null && (g.leftStick.ReadValue().sqrMagnitude > 0.2f || g.dpad.ReadValue().sqrMagnitude > 0.2f
            || g.buttonSouth.wasPressedThisFrame);
    }
}
