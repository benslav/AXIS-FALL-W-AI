using UnityEngine;

namespace GravityPortals
{
    /// <summary>
    /// What the game asks instead of reading keys: is this action's key or button down? Uses the player's own
    /// bindings (Settings > Controls), kept in PlayerPrefs. Looking, the controller's left stick, Esc / Menu to pause
    /// and moving round the menus aren't bindable and are read directly.
    /// </summary>
    public static class Controls
    {
        const string PrefKey = "Controls.Bindings";
        static ControlBindings bindings;

        public static ControlBindings Bindings
        {
            get
            {
                if (bindings != null) return bindings;
                bindings = new ControlBindings();
                bindings.Load(PlayerPrefs.GetString(PrefKey, ""));
                return bindings;
            }
        }

        public static void Save()
        {
            PlayerPrefs.SetString(PrefKey, Bindings.Save());
            PlayerPrefs.Save();
        }

        /// <summary>Pressed this frame. <paramref name="pad"/> false leaves the controller out (while a menu has it).</summary>
        public static bool Down(GameAction a, bool pad = true) =>
            !Paused(a) && (KeyDown(Bindings.Key(a, 0)) || KeyDown(Bindings.Key(a, 1)) || (pad && PadDown(a)));

        public static bool Held(GameAction a, bool pad = true) =>
            !Paused(a) && (KeyHeld(Bindings.Key(a, 0)) || KeyHeld(Bindings.Key(a, 1)) || (pad && PadHeld(a)));

        /// <summary>In the settings your player stands still: a key you're binding shouldn't also do something.</summary>
        static bool Paused(GameAction a) => SettingsMenu.IsOpen && a != GameAction.ShowFps;

        public static bool PadDown(GameAction a) => PadDown(Bindings.Pad(a, 2)) || PadDown(Bindings.Pad(a, 3));
        public static bool PadHeld(GameAction a) => PadHeld(Bindings.Pad(a, 2)) || PadHeld(Bindings.Pad(a, 3));

        /// <summary>The movement keys: x right, y forward.</summary>
        public static Vector2 MoveKeys => new Vector2(
            (Held(GameAction.Right, false) ? 1f : 0f) - (Held(GameAction.Left, false) ? 1f : 0f),
            (Held(GameAction.Forward, false) ? 1f : 0f) - (Held(GameAction.Back, false) ? 1f : 0f));

        /// <summary>What to press, for on-screen text: the key, or the button while the controller is in use.</summary>
        public static string Prompt(GameAction a) => Bindings.Prompt(a, GamepadInput.UsingPad);

        static bool PadDown(PadButton b) => b != ControlBindings.NoButton && GamepadInput.Down(b);
        static bool PadHeld(PadButton b) => b != ControlBindings.NoButton && GamepadInput.Held(b);

        /// <summary>With the cursor free, clicks and the wheel belong to the menus, whatever they're bound to.</summary>
        static bool Off(KeyCode k) =>
            k == KeyCode.None || (ControlBindings.IsMouse(k) && Cursor.lockState != CursorLockMode.Locked);

        static bool KeyDown(KeyCode k) => !Off(k) && (ControlBindings.IsWheel(k) ? Wheel(k) : Input.GetKeyDown(k));
        static bool KeyHeld(KeyCode k) => !Off(k) && (ControlBindings.IsWheel(k) ? Wheel(k) : Input.GetKey(k));

        /// <summary>The wheel moved that way this frame.</summary>
        public static bool Wheel(KeyCode k)
        {
            float w = Input.GetAxis("Mouse ScrollWheel");
            return k == ControlBindings.WheelUp ? w > 0.01f : w < -0.01f;
        }
    }
}
