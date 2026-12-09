using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace SkySentinel
{
    public enum Key2 { Gun, Cannon, Missile, Zoom, Thermal, Fly, Pause, Reload, Fire, Med, Grn, Drn }

    /// <summary>
    /// Works with either input backend (old Input Manager or the new Input System package).
    /// Pointers are reported in GUI coordinates (origin top-left). id -1 is the mouse.
    /// </summary>
    public static class InputHub
    {
        public struct Pointer { public int id; public Vector2 pos; }
        static readonly List<Pointer> current = new List<Pointer>(10);

        public static bool HasMouse
        {
            get
            {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
                return Mouse.current != null && Touchscreen.current == null;
#else
                return Input.mousePresent && !Input.touchSupported;
#endif
            }
        }

        /// <summary>Mouse position in GUI coordinates (for the desktop crosshair).</summary>
        public static Vector2 MousePos
        {
            get
            {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
                Vector2 p = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
                Vector2 p = Input.mousePosition;
#endif
                return new Vector2(p.x, Screen.height - p.y);
            }
        }

        public static List<Pointer> Poll()
        {
            current.Clear();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            if (Touchscreen.current != null)
            {
                foreach (var t in Touchscreen.current.touches)
                {
                    if (!t.press.isPressed) continue;
                    Vector2 p = t.position.ReadValue();
                    current.Add(new Pointer { id = t.touchId.ReadValue(), pos = new Vector2(p.x, Screen.height - p.y) });
                }
            }
            if (current.Count == 0 && Mouse.current != null && Mouse.current.leftButton.isPressed)
            {
                Vector2 p = Mouse.current.position.ReadValue();
                current.Add(new Pointer { id = -1, pos = new Vector2(p.x, Screen.height - p.y) });
            }
#else
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                current.Add(new Pointer { id = t.fingerId, pos = new Vector2(t.position.x, Screen.height - t.position.y) });
            }
            if (Input.touchCount == 0 && Input.GetMouseButton(0))
                current.Add(new Pointer { id = -1, pos = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y) });
#endif
            return current;
        }

        public static bool Down(Key2 k)
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var kb = Keyboard.current;
            if (kb == null) return false;
            switch (k)
            {
                case Key2.Gun: return kb.digit1Key.wasPressedThisFrame;
                case Key2.Cannon: return kb.digit2Key.wasPressedThisFrame;
                case Key2.Missile: return kb.digit3Key.wasPressedThisFrame;
                case Key2.Zoom: return kb.zKey.wasPressedThisFrame;
                case Key2.Thermal: return kb.tKey.wasPressedThisFrame;
                case Key2.Fly: return kb.bKey.wasPressedThisFrame;
                case Key2.Pause: return kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame;
                case Key2.Reload: return kb.rKey.wasPressedThisFrame;
                case Key2.Fire: return kb.spaceKey.isPressed;
                case Key2.Med: return kb.hKey.wasPressedThisFrame;
                case Key2.Grn: return kb.gKey.wasPressedThisFrame;
                case Key2.Drn: return kb.vKey.wasPressedThisFrame;
            }
            return false;
#else
            switch (k)
            {
                case Key2.Gun: return Input.GetKeyDown(KeyCode.Alpha1);
                case Key2.Cannon: return Input.GetKeyDown(KeyCode.Alpha2);
                case Key2.Missile: return Input.GetKeyDown(KeyCode.Alpha3);
                case Key2.Zoom: return Input.GetKeyDown(KeyCode.Z);
                case Key2.Thermal: return Input.GetKeyDown(KeyCode.T);
                case Key2.Fly: return Input.GetKeyDown(KeyCode.B);
                case Key2.Pause: return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
                case Key2.Reload: return Input.GetKeyDown(KeyCode.R);
                case Key2.Fire: return Input.GetKey(KeyCode.Space);
                case Key2.Med: return Input.GetKeyDown(KeyCode.H);
                case Key2.Grn: return Input.GetKeyDown(KeyCode.G);
                case Key2.Drn: return Input.GetKeyDown(KeyCode.V);
            }
            return false;
#endif
        }
    }
}
