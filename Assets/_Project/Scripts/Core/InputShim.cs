using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PCTrainer
{
    /// <summary>
    /// Єдина точка читання клавіатури/миші для ПК-режиму.
    /// Працює і зі старою системою вводу (UnityEngine.Input),
    /// і з новим пакетом Input System — залежно від налаштування
    /// Project Settings ▸ Player ▸ Active Input Handling.
    /// </summary>
    public static class InputShim
    {
#if ENABLE_INPUT_SYSTEM
        static bool Held(UnityEngine.InputSystem.Controls.KeyControl key) => key != null && key.isPressed;
        static bool Down(UnityEngine.InputSystem.Controls.KeyControl key) => key != null && key.wasPressedThisFrame;

        /// <summary>x: A/D, y: Q/E (вниз/вгору), z: S/W</summary>
        public static Vector3 MoveAxes()
        {
            var k = Keyboard.current;
            if (k == null) return Vector3.zero;
            float x = (Held(k.dKey) ? 1f : 0f) - (Held(k.aKey) ? 1f : 0f);
            float y = (Held(k.eKey) ? 1f : 0f) - (Held(k.qKey) ? 1f : 0f);
            float z = (Held(k.wKey) ? 1f : 0f) - (Held(k.sKey) ? 1f : 0f);
            return new Vector3(x, y, z);
        }

        public static bool SprintHeld() => Keyboard.current != null && (Held(Keyboard.current.leftShiftKey) || Held(Keyboard.current.rightShiftKey));
        public static bool LookHeld() => Mouse.current != null && Mouse.current.rightButton.isPressed;
        public static Vector2 LookDelta() => Mouse.current != null ? Mouse.current.delta.ReadValue() * 0.1f : Vector2.zero;
        public static bool PickupPressed() => Keyboard.current != null && Down(Keyboard.current.fKey);
        public static bool ThrowPressed() => Keyboard.current != null && Down(Keyboard.current.gKey);
        public static bool SpawnPressed() => Keyboard.current != null && Down(Keyboard.current.spaceKey);
        public static bool ResetPressed() => Keyboard.current != null && Down(Keyboard.current.rKey);
#else
        public static Vector3 MoveAxes()
        {
            float x = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
            float y = (Input.GetKey(KeyCode.E) ? 1f : 0f) - (Input.GetKey(KeyCode.Q) ? 1f : 0f);
            float z = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
            return new Vector3(x, y, z);
        }

        public static bool SprintHeld() => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        public static bool LookHeld() => Input.GetMouseButton(1);
        public static Vector2 LookDelta() => new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        public static bool PickupPressed() => Input.GetKeyDown(KeyCode.F);
        public static bool ThrowPressed() => Input.GetKeyDown(KeyCode.G);
        public static bool SpawnPressed() => Input.GetKeyDown(KeyCode.Space);
        public static bool ResetPressed() => Input.GetKeyDown(KeyCode.R);
#endif
    }
}
