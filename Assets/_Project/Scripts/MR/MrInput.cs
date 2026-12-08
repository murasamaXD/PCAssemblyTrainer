#if PCT_META_MR
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PCTrainer
{
    /// <summary>
    /// Керування лабораторною 6: контролери Meta (OVRInput) і клавіатура (дублює кнопки, зручно в Play Mode).
    /// Клавіатура читається так само, як в InputShim: працює і зі старим, і з новим Input System.
    /// </summary>
    public static class MrInput
    {
        public const string Hint =
            "A / 1 — закріпити вікно якорем   B / 2 — видалити якір\n" +
            "X / 3 — відновити з пам'яті (імітація перезапуску)\n" +
            "Grip / 4 — перенести вікно перед собою   Y / 5 — passthrough\n" +
            "Stick / 6 — показати/сховати площини";

#if ENABLE_INPUT_SYSTEM
        static bool Pressed(Key key)
        {
            var kb = Keyboard.current;
            return kb != null && kb[key].wasPressedThisFrame;
        }

        static bool Digit1() => Pressed(Key.Digit1);
        static bool Digit2() => Pressed(Key.Digit2);
        static bool Digit3() => Pressed(Key.Digit3);
        static bool Digit4() => Pressed(Key.Digit4);
        static bool Digit5() => Pressed(Key.Digit5);
        static bool Digit6() => Pressed(Key.Digit6);
#else
        static bool Digit1() => Input.GetKeyDown(KeyCode.Alpha1);
        static bool Digit2() => Input.GetKeyDown(KeyCode.Alpha2);
        static bool Digit3() => Input.GetKeyDown(KeyCode.Alpha3);
        static bool Digit4() => Input.GetKeyDown(KeyCode.Alpha4);
        static bool Digit5() => Input.GetKeyDown(KeyCode.Alpha5);
        static bool Digit6() => Input.GetKeyDown(KeyCode.Alpha6);
#endif

        /// <summary>A (правий контролер) або клавіша 1.</summary>
        public static bool SaveAnchor() =>
            Digit1() || OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.RTouch);

        /// <summary>B (правий контролер) або клавіша 2.</summary>
        public static bool EraseAnchor() =>
            Digit2() || OVRInput.GetDown(OVRInput.Button.Two, OVRInput.Controller.RTouch);

        /// <summary>X (лівий контролер) або клавіша 3.</summary>
        public static bool ReloadAnchor() =>
            Digit3() || OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.LTouch);

        /// <summary>Grip будь-якого контролера або клавіша 4.</summary>
        public static bool MovePanel() =>
            Digit4() || OVRInput.GetDown(OVRInput.Button.PrimaryHandTrigger, OVRInput.Controller.Touch);

        /// <summary>Y (лівий контролер) або клавіша 5.</summary>
        public static bool TogglePassthrough() =>
            Digit5() || OVRInput.GetDown(OVRInput.Button.Two, OVRInput.Controller.LTouch);

        /// <summary>Натискання стіка будь-якого контролера або клавіша 6.</summary>
        public static bool TogglePlanes() =>
            Digit6() || OVRInput.GetDown(OVRInput.Button.PrimaryThumbstick, OVRInput.Controller.Touch);
    }
}
#endif
