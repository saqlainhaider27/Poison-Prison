using UnityEngine;
using UnityEngine.InputSystem;

public class InputController : Singleton<InputController>{
    private InputActions _inputActions;
    private InputAction _aim;
    private readonly InputAction[] _items = new InputAction[4];

    private void Awake() {
        _inputActions = new InputActions();
        _aim = _inputActions.FindAction("Aim");
        for (int i = 0; i < _items.Length; i++) {
            _items[i] = _inputActions.FindAction($"Item{i + 1}");
        }
    }
    public Vector2 GetInputVector() {
        return _inputActions.Player.Move.ReadValue<Vector2>();
    }
    public Vector2 GetInputVectorNormalized() {
        return _inputActions.Player.Move.ReadValue<Vector2>().normalized;
    }
    public Vector2 GetAimVector() {
        return _aim != null ? Vector2.ClampMagnitude(_aim.ReadValue<Vector2>(), 1f) : Vector2.zero;
    }
    public bool IsItemPressed(int index) {
        return index >= 0 && index < _items.Length && _items[index] != null && _items[index].triggered;
    }
    public bool IsJumpPressed() {
        return _inputActions.Player.Jump.triggered;
    }
    public bool IsAttackPressed() {
        return _inputActions.Player.Attack.triggered;
    }
    public bool AttackCameFromMouse() {
        InputControl control = _inputActions.Player.Attack.activeControl;
        return control == null || control.device is Mouse;
    }
    public bool IsShiftPressed() {
        return _inputActions.Player.Sprint.triggered;
    }
    private void OnEnable() {
        _inputActions.Enable();
    }
    private void OnDisable() {
        _inputActions.Disable();
    }
}
