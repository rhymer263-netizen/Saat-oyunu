using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SaatOyunu.Views
{
    /// <summary>
    /// Bilgisayarda (Editor) mini oyunları klavyeyle denemek için: ok tuşları, WASD, boşluk.
    /// Eski Input Manager açıksa onu, değilse yeni Input System'i (paket kuruluysa, yansımayla) kullanır.
    /// Telefonda klavye yoktur; yalnızca Back çalışır (Android'in geri tuşu Escape olarak gelir).
    /// </summary>
    public static class KeyInput
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        public static bool Left => Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
        public static bool Right => Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
        public static bool Up => Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space);
        public static bool Down => Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
        public static bool Back => Input.GetKeyDown(KeyCode.Escape);
#else
        public static bool Left => Pressed("leftArrowKey") || Pressed("aKey");
        public static bool Right => Pressed("rightArrowKey") || Pressed("dKey");
        public static bool Up => Pressed("upArrowKey") || Pressed("wKey") || Pressed("spaceKey");
        public static bool Down => Pressed("downArrowKey") || Pressed("sKey");
        public static bool Back => Pressed("escapeKey");

        private static bool _searched;
        private static PropertyInfo _current;
        private static PropertyInfo _wasPressed;
        private static readonly Dictionary<string, PropertyInfo> Keys = new Dictionary<string, PropertyInfo>();

        private static bool Pressed(string control)
        {
            try
            {
                if (!_searched)
                {
                    _searched = true;
                    var keyboard = Type.GetType("UnityEngine.InputSystem.Keyboard, Unity.InputSystem");
                    _current = keyboard?.GetProperty("current", BindingFlags.Public | BindingFlags.Static);
                    var keyControl = Type.GetType("UnityEngine.InputSystem.Controls.ButtonControl, Unity.InputSystem");
                    _wasPressed = keyControl?.GetProperty("wasPressedThisFrame");
                }
                var kb = _current?.GetValue(null);
                if (kb == null || _wasPressed == null) return false;
                if (!Keys.TryGetValue(control, out var prop))
                {
                    prop = kb.GetType().GetProperty(control);
                    Keys[control] = prop;
                }
                var key = prop?.GetValue(kb);
                return key != null && (bool)_wasPressed.GetValue(key);
            }
            catch (Exception)
            {
                return false;
            }
        }
#endif
    }
}
