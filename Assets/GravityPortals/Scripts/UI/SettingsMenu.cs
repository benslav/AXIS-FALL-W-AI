using UnityEngine;

namespace GravityPortals
{
    /// <summary>
    /// The settings and controls screens, the same ones from the main menu, the lobby and the pause menu. Whoever
    /// shows them calls <see cref="Draw"/> in OnGUI; <see cref="SessionFlow"/>, which is always there, calls
    /// <see cref="Tick"/>. While they're open the match goes on, but your player ignores your keys.
    /// </summary>
    public static class SettingsMenu
    {
        const string SensitivityKey = "MouseSensitivity", VolumeKey = "MasterVolume";

        enum Page { Closed, Settings, Controls }
        static Page page;
        static bool openedInMenu;
        static float sensitivity = -1f;
        static GUIStyle toggle;

        public static bool IsOpen => page != Page.Closed;

        public static float MouseSensitivity
        {
            get => sensitivity >= 0f ? sensitivity : sensitivity = PlayerPrefs.GetFloat(SensitivityKey, 2f);
            set { sensitivity = value; PlayerPrefs.SetFloat(SensitivityKey, value); }
        }

        public static void LoadVolume() => Sfx.MasterVolume = PlayerPrefs.GetFloat(VolumeKey, Sfx.MasterVolume);

        /// <summary>The Editor can keep statics from the last time you pressed Play.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void StartClosed()
        {
            page = Page.Closed;
            sensitivity = -1f;
            ControlsMenu.Restart();
        }

        public static void Open()
        {
            page = Page.Settings;
            openedInMenu = MapList.InMenu;
        }

        public static void Close()
        {
            if (!IsOpen) return;
            page = Page.Closed;
            ControlsMenu.Restart();
            PlayerPrefs.Save();
        }

        static void Back()
        {
            if (page == Page.Controls) page = Page.Settings;
            else Close();
        }

        /// <summary>Once per frame.</summary>
        public static void Tick()
        {
            if (!IsOpen) return;

            // Something else needs the screen: a match started or ended, a vote began, or you're playing again.
            var lobby = LobbyState.Instance;
            bool voting = MapList.InMenu && lobby != null && lobby.IsSpawned && lobby.Phase != LobbyPhase.Lobby;
            if (openedInMenu != MapList.InMenu || voting || (!MapList.InMenu && Cursor.lockState == CursorLockMode.Locked))
            {
                Close();
                return;
            }

            if (ControlsMenu.Capturing) { ControlsMenu.Tick(); return; } // Esc cancels that first
            if (Input.GetKeyDown(KeyCode.Escape) || GamepadInput.Down(PadButton.Menu))
            {
                GamepadInput.SwallowHeld(); // back one step, and no further
                Back();
            }
        }

        /// <summary>Between PadMenu calls: the caller ends the menu with <see cref="PadMenu.End"/>.</summary>
        public static void Draw(float w, float h)
        {
            if (page == Page.Controls) ControlsMenu.Draw(w, h, Back);
            else if (page == Page.Settings) SettingsPage(w, h);
        }

        static void SettingsPage(float w, float h)
        {
            PadMenu.Begin("settings", Back, "sensitivity");
            var r = new Rect((w - 780) / 2f, h * 0.3f, 780, 390);
            MenuStyles.Panel(r);
            toggle ??= new GUIStyle(GUI.skin.toggle) { fontSize = 16 };
            GUILayout.BeginArea(new Rect(r.x + 24, r.y + 20, 342, r.height - 40));
            GUILayout.Label("<size=22><b>Settings</b></size>", MenuStyles.Rich);
            GUILayout.Space(10);

            GUILayout.Label($"Mouse sensitivity: {MouseSensitivity:0.0}", MenuStyles.Rich);
            PadMenu.Slider(MouseSensitivity, 0.2f, 6f, 0.1f, "sensitivity", v => MouseSensitivity = v);
            GUILayout.Space(12);

            GUILayout.Label($"Volume: {Mathf.RoundToInt(Sfx.MasterVolume * 100)}%", MenuStyles.Rich);
            PadMenu.Slider(Sfx.MasterVolume, 0f, 1f, 0.05f, "volume", v =>
            {
                PlayerPrefs.SetFloat(VolumeKey, v);
                Sfx.MasterVolume = v;
            });
            GUILayout.Space(12);

            PadMenu.Toggle(Screen.fullScreen, " Fullscreen", toggle, v => Screen.fullScreen = v);
            GUILayout.Space(6);
            PadMenu.Toggle(FpsCounter.Visible, $" Show FPS ({Controls.Bindings.Prompt(GameAction.ShowFps, false)})", toggle, v => FpsCounter.Visible = v);
            GUILayout.FlexibleSpace();
            PadMenu.Button("Controls: keys and buttons", MenuStyles.Button, () => { ControlsMenu.Restart(); page = Page.Controls; }, "controls");
            PadMenu.Button("Back", MenuStyles.Button, Back);
            GUILayout.EndArea();

            GUILayout.BeginArea(new Rect(r.x + 414, r.y + 20, 342, r.height - 40));
            GUILayout.Label("<size=22><b>Controller</b></size>", MenuStyles.Rich);
            GUILayout.Space(10);
            PadMenu.Toggle(GamepadInput.Enabled, " Use controller", toggle, v => GamepadInput.Enabled = v);
            GUILayout.Space(12);
            GUILayout.Label($"Stick look speed: {GamepadInput.LookSpeed:0.0}", MenuStyles.Rich);
            PadMenu.Slider(GamepadInput.LookSpeed, 0.2f, 3f, 0.1f, "look speed", v => GamepadInput.LookSpeed = v);
            GUILayout.Space(12);
            GUILayout.Label($"Stick deadzone: {Mathf.RoundToInt(GamepadInput.Deadzone * 100)}%", MenuStyles.Rich);
            PadMenu.Slider(GamepadInput.Deadzone, 0f, 0.5f, 0.01f, "deadzone", v => GamepadInput.Deadzone = v);
            GUILayout.Space(12);
            PadMenu.Toggle(GamepadInput.InvertY, " Invert stick up/down", toggle, v => GamepadInput.InvertY = v);
            GUILayout.FlexibleSpace();
            // Which pad the game sees and what it reads from it, for checking a setup.
            GUILayout.Label("<color=#9aa>" + GamepadInput.Describe() + "</color>", MenuStyles.Rich);
            GUILayout.EndArea();
        }
    }
}
