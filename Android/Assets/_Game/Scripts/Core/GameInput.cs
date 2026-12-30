using UnityEngine;
using UnityEngine.InputSystem;

namespace BoneClan
{
    public struct InputFrame
    {
        public Vector2 move, cursor;
        public bool run, fire, aim, grenade;                        // held
        public bool reload, light, wide, pause, restart, click, roll;     // pressed this frame
    }

    /// The only place that touches the new Input System. Tests can replace the whole frame with Override.
    [DefaultExecutionOrder(-200)]
    public class GameInput : MonoBehaviour
    {
        public static InputFrame Now;
        /// When set, the real mouse and keyboard are ignored (automatic tests).
        public static System.Func<InputFrame> Override;
        public static float Sensitivity { get => PlayerPrefs.GetFloat("bc_sens", 1f); set { PlayerPrefs.SetFloat("bc_sens", value); sens = value; } }
        /// The player slows the mouse a little on top of an enemy and while he aims.
        public static float Slow = 1f;
        /// Same number without reading the saved settings every frame.
        public static float Sensitivity01 => sens;
        static bool captured; static Vector2 cursor; static float sens = 1f;

        void Awake() { Now = default; Slow = 1f; cursor = new Vector2(Screen.width * 0.5f, Screen.height * 0.6f); sens = Sensitivity; }
        void OnDestroy() { Capture(false); }

        /// Play: the system cursor is hidden and the dot follows the mouse. Menus: normal cursor.
        public static void Capture(bool on)
        {
            captured = on; sens = Sensitivity; if (TouchControls.On) return;
            Cursor.visible = !on; Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
        }

        void OnApplicationFocus(bool focus) { if (focus && captured && Override == null) Capture(true); }

        void Update()
        {
            if (Override != null) { Now = Override(); return; }
            if (TouchControls.On) { Now = TouchControls.I.Read(); return; }
            var f = new InputFrame(); var k = Keyboard.current; var m = Mouse.current;
            if (k != null)
            {
                f.move = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
                f.run = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed; f.grenade = k.gKey.isPressed;
                f.reload = k.rKey.wasPressedThisFrame; f.light = k.fKey.wasPressedThisFrame; f.wide = k.tabKey.wasPressedThisFrame; f.roll = k.spaceKey.wasPressedThisFrame;
                f.pause = k.escapeKey.wasPressedThisFrame; f.restart = k.f9Key.wasPressedThisFrame;
            }
            if (m != null)
            {
                f.fire = m.leftButton.isPressed; f.aim = m.rightButton.isPressed; f.click = m.leftButton.wasPressedThisFrame;
                if (captured) cursor += m.delta.ReadValue() * (sens * Slow * Mathf.Max(1f, Screen.height / 1080f)); else cursor = m.position.ReadValue();
            }
            cursor.x = Mathf.Clamp(cursor.x, 0, Screen.width - 1); cursor.y = Mathf.Clamp(cursor.y, 0, Screen.height - 1);
            f.cursor = cursor; Now = f;
        }

        public static void CenterCursor() => cursor = new Vector2(Screen.width * 0.5f, Screen.height * 0.6f);
    }
}
