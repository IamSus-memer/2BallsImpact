using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ShadowFight2D.Core
{
    public static class InputHelper
    {
        public static bool IsKeyDown(KeyCode legacyKey, string newKeyName = null)
        {
#if ENABLE_INPUT_SYSTEM
            try
            {
                var kb = Keyboard.current;
                if (kb != null)
                {
                    Key k = MapKeyCodeToKey(legacyKey, newKeyName);
                    if (k != Key.None && kb[k] != null && kb[k].wasPressedThisFrame)
                        return true;
                }
            }
            catch { }
#endif
            try
            {
                return Input.GetKeyDown(legacyKey);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsKey(KeyCode legacyKey, string newKeyName = null)
        {
#if ENABLE_INPUT_SYSTEM
            try
            {
                var kb = Keyboard.current;
                if (kb != null)
                {
                    Key k = MapKeyCodeToKey(legacyKey, newKeyName);
                    if (k != Key.None && kb[k] != null && kb[k].isPressed)
                        return true;
                }
            }
            catch { }
#endif
            try
            {
                return Input.GetKey(legacyKey);
            }
            catch
            {
                return false;
            }
        }

#if ENABLE_INPUT_SYSTEM
        private static Key MapKeyCodeToKey(KeyCode code, string fallbackName)
        {
            switch (code)
            {
                case KeyCode.W: return Key.W;
                case KeyCode.A: return Key.A;
                case KeyCode.S: return Key.S;
                case KeyCode.D: return Key.D;
                case KeyCode.Space: return Key.Space;
                case KeyCode.LeftShift: return Key.LeftShift;
                case KeyCode.RightShift: return Key.RightShift;
                case KeyCode.J: return Key.J;
                case KeyCode.K: return Key.K;
                case KeyCode.U: return Key.U;
                case KeyCode.I: return Key.I;
                case KeyCode.L: return Key.L;
                case KeyCode.O: return Key.O;
                case KeyCode.P: return Key.P;

                // Player 2 keys
                case KeyCode.UpArrow: return Key.UpArrow;
                case KeyCode.DownArrow: return Key.DownArrow;
                case KeyCode.LeftArrow: return Key.LeftArrow;
                case KeyCode.RightArrow: return Key.RightArrow;
                case KeyCode.Keypad0: return Key.Numpad0;
                case KeyCode.Keypad1: return Key.Numpad1;
                case KeyCode.Keypad2: return Key.Numpad2;
                case KeyCode.Keypad3: return Key.Numpad3;
                case KeyCode.Keypad4: return Key.Numpad4;
                case KeyCode.Keypad5: return Key.Numpad5;
                case KeyCode.Keypad6: return Key.Numpad6;
                case KeyCode.Keypad8: return Key.Numpad8;

                // P2 Alt standard keys (for keyboards without numpad)
                case KeyCode.B: return Key.B;
                case KeyCode.N: return Key.N;
                case KeyCode.M: return Key.M;
                case KeyCode.H: return Key.H;
                case KeyCode.Y: return Key.Y;

                case KeyCode.Return: return Key.Enter;
                case KeyCode.Escape: return Key.Escape;
                case KeyCode.Tab: return Key.Tab;
                case KeyCode.R: return Key.R;
                default: return Key.None;
            }
        }
#endif
    }
}
