using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

public enum K { W, A, S, D, Up, Down, Left, Right, Space, Tab, Esc, M, N1, N2, N3, N4, N5, N6, N7, N8, N9, E, F, Q, Z, X, C }

// Обёртка над вводом: работает и со старым Input Manager, и с новым Input System.
public static class Inp
{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
    static Key Map(K k)
    {
        switch (k)
        {
            case K.W: return Key.W;
            case K.A: return Key.A;
            case K.S: return Key.S;
            case K.D: return Key.D;
            case K.Up: return Key.UpArrow;
            case K.Down: return Key.DownArrow;
            case K.Left: return Key.LeftArrow;
            case K.Right: return Key.RightArrow;
            case K.Space: return Key.Space;
            case K.Tab: return Key.Tab;
            case K.Esc: return Key.Escape;
            case K.N1: return Key.Digit1;
            case K.N2: return Key.Digit2;
            case K.N3: return Key.Digit3;
            case K.N4: return Key.Digit4;
            case K.N5: return Key.Digit5;
            case K.N6: return Key.Digit6;
            case K.N7: return Key.Digit7;
            case K.N8: return Key.Digit8;
            case K.N9: return Key.Digit9;
            case K.E: return Key.E;
            case K.F: return Key.F;
            case K.Q: return Key.Q;
            case K.Z: return Key.Z;
            case K.X: return Key.X;
            case K.C: return Key.C;
            default: return Key.M;
        }
    }
    public static bool Held(K k) { var kb = Keyboard.current; return kb != null && kb[Map(k)].isPressed; }
    public static bool Down(K k) { var kb = Keyboard.current; return kb != null && kb[Map(k)].wasPressedThisFrame; }
    public static bool Fire { get { var m = Mouse.current; return m != null && m.leftButton.isPressed; } }
    public static bool Aim { get { var m = Mouse.current; return m != null && m.rightButton.isPressed; } }
    public static Vector2 MouseDelta { get { var m = Mouse.current; return m == null ? Vector2.zero : m.delta.ReadValue() * 0.1f; } }
#else
    static KeyCode Map(K k)
    {
        switch (k)
        {
            case K.W: return KeyCode.W;
            case K.A: return KeyCode.A;
            case K.S: return KeyCode.S;
            case K.D: return KeyCode.D;
            case K.Up: return KeyCode.UpArrow;
            case K.Down: return KeyCode.DownArrow;
            case K.Left: return KeyCode.LeftArrow;
            case K.Right: return KeyCode.RightArrow;
            case K.Space: return KeyCode.Space;
            case K.Tab: return KeyCode.Tab;
            case K.Esc: return KeyCode.Escape;
            case K.N1: return KeyCode.Alpha1;
            case K.N2: return KeyCode.Alpha2;
            case K.N3: return KeyCode.Alpha3;
            case K.N4: return KeyCode.Alpha4;
            case K.N5: return KeyCode.Alpha5;
            case K.N6: return KeyCode.Alpha6;
            case K.N7: return KeyCode.Alpha7;
            case K.N8: return KeyCode.Alpha8;
            case K.N9: return KeyCode.Alpha9;
            case K.E: return KeyCode.E;
            case K.F: return KeyCode.F;
            case K.Q: return KeyCode.Q;
            case K.Z: return KeyCode.Z;
            case K.X: return KeyCode.X;
            case K.C: return KeyCode.C;
            default: return KeyCode.M;
        }
    }
    public static bool Held(K k) { return Input.GetKey(Map(k)); }
    public static bool Down(K k) { return Input.GetKeyDown(Map(k)); }
    public static bool Fire { get { return Input.GetMouseButton(0); } }
    public static bool Aim { get { return Input.GetMouseButton(1); } }
    public static Vector2 MouseDelta { get { return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")); } }
#endif
}
