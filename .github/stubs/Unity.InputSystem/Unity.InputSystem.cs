namespace UnityEngine.InputSystem
{
    public class InputControl
    {
    }
    public class InputControl<TValue> : global::UnityEngine.InputSystem.InputControl
    {
        public TValue ReadValue() => throw null;
    }
    public class InputDevice : global::UnityEngine.InputSystem.InputControl
    {
    }
    public class Keyboard : global::UnityEngine.InputSystem.InputDevice
    {
        public event global::System.Action<char> onTextInput { add { } remove { } }
        public global::UnityEngine.InputSystem.Controls.KeyControl backspaceKey { get => throw null; }
        public global::UnityEngine.InputSystem.Controls.KeyControl enterKey { get => throw null; }
        public global::UnityEngine.InputSystem.Controls.KeyControl escapeKey { get => throw null; }
        public global::UnityEngine.InputSystem.Controls.KeyControl aKey { get => throw null; }
        public global::UnityEngine.InputSystem.Controls.ButtonControl ctrlKey { get => throw null; }
        public static global::UnityEngine.InputSystem.Keyboard current { get => throw null; }
        public global::UnityEngine.InputSystem.Controls.KeyControl dKey { get => throw null; }
        public global::UnityEngine.InputSystem.Controls.KeyControl fKey { get => throw null; }
        public global::UnityEngine.InputSystem.Controls.KeyControl gKey { get => throw null; }
        public global::UnityEngine.InputSystem.Controls.KeyControl tKey { get => throw null; }
        public global::UnityEngine.InputSystem.Controls.KeyControl qKey { get => throw null; }
        public global::UnityEngine.InputSystem.Controls.KeyControl sKey { get => throw null; }
        public global::UnityEngine.InputSystem.Controls.KeyControl spaceKey { get => throw null; }
        public global::UnityEngine.InputSystem.Controls.KeyControl wKey { get => throw null; }
    }
    public class Mouse : global::UnityEngine.InputSystem.Pointer
    {
        public static global::UnityEngine.InputSystem.Mouse current { get => throw null; }
        public global::UnityEngine.InputSystem.Controls.ButtonControl leftButton { get => throw null; }
        public global::UnityEngine.InputSystem.Controls.ButtonControl rightButton { get => throw null; }
        public global::UnityEngine.InputSystem.Controls.DeltaControl scroll { get => throw null; }
    }
    public class Pointer : global::UnityEngine.InputSystem.InputDevice
    {
        public global::UnityEngine.InputSystem.Controls.DeltaControl delta { get => throw null; }
        public global::UnityEngine.InputSystem.Controls.Vector2Control position { get => throw null; }
    }
}

namespace UnityEngine.InputSystem.Controls
{
    public class AxisControl : global::UnityEngine.InputSystem.InputControl<float>
    {
    }
    public class ButtonControl : global::UnityEngine.InputSystem.Controls.AxisControl
    {
        public bool isPressed { get => throw null; }
        public bool wasPressedThisFrame { get => throw null; }
    }
    public class DeltaControl : global::UnityEngine.InputSystem.Controls.Vector2Control
    {
    }
    public class KeyControl : global::UnityEngine.InputSystem.Controls.ButtonControl
    {
    }
    public class Vector2Control : global::UnityEngine.InputSystem.InputControl<global::UnityEngine.Vector2>
    {
    }
}
