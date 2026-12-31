using UnityEngine;

namespace GravityPortals
{
    /// <summary>
    /// Main menu and lobby screen. Not connected: name, create lobby, join with a code, settings,
    /// quit. In a lobby, three screens (run by LobbyState's phase): the invite code and who's in (the host
    /// presses Next), the game mode vote, then the stage vote (cards in rows of five, each a picture and a name).
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        public const string SensitivityKey = "MouseSensitivity";
        public const string VolumeKey = "MasterVolume";

        enum Screen { Main, Settings }
        Screen screen = Screen.Main;
        string nameInput, codeInput = "";
        Texture2D background;

        void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            nameInput = ConnectionApproval.LocalName;
            Sfx.MasterVolume = PlayerPrefs.GetFloat(VolumeKey, Sfx.MasterVolume);
            background = Gradient();
        }

        void OnDestroy()
        {
            if (background != null) Destroy(background);
        }

        static Texture2D Gradient()
        {
            var t = new Texture2D(1, 64) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
            {
                float k = y / 63f;
                t.SetPixel(0, y, Color.Lerp(new Color(0.01f, 0.01f, 0.02f), new Color(0.03f, 0.09f, 0.16f), k));
            }
            t.Apply();
            return t;
        }

        void OnGUI()
        {
            var flow = SessionFlow.Instance;
            float w = UnityEngine.Screen.width, h = UnityEngine.Screen.height;
            GUI.DrawTexture(new Rect(0, 0, w, h), background);

            GUI.Label(new Rect(0, h * 0.06f, w, 90), "AXIS-FALL", MenuStyles.Title);
            GUI.Label(new Rect(0, h * 0.06f + 80, w, 30), "<color=#7fe8ff>gravity portal arena</color>",
                new GUIStyle(MenuStyles.Rich) { alignment = TextAnchor.MiddleCenter, fontSize = 18 });
            GUI.Label(new Rect(w - 310, h - 30, 300, 24), $"v{Application.version}", new GUIStyle(MenuStyles.Rich) { alignment = TextAnchor.MiddleRight });

            if (flow == null)
            {
                GUI.Label(new Rect(0, h * 0.5f, w, 30), "Network setup missing from this scene.", MenuStyles.Rich);
                return;
            }

            if (PadKeyboard.IsOpen && !flow.InSession) { PadKeyboard.Draw(w, h); return; }
            if (flow.InSession) LobbyScreen(flow, w, h);
            else if (screen == Screen.Settings) SettingsScreen(w, h);
            else MainScreen(flow, w, h);
            PadMenu.End();
            if (GamepadInput.UsingPad)
                GUI.Label(new Rect(16, h - 30, 500, 24), "<color=#9aa>D-pad / left stick: move    A: select    B: back</color>", MenuStyles.Rich);
        }

        void OpenMain() { PlayerPrefs.Save(); screen = Screen.Main; }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------------ screens

        void MainScreen(SessionFlow flow, float w, float h)
        {
            PadMenu.Begin("main", null, "Create lobby");
            var r = new Rect((w - 380) / 2f, h * 0.3f, 380, 420);
            MenuStyles.Panel(r);
            GUILayout.BeginArea(new Rect(r.x + 24, r.y + 20, r.width - 48, r.height - 40));

            GUILayout.Label("Your name", MenuStyles.Rich);
            string edited = PadMenu.TextField(nameInput, 16, MenuStyles.Field, "name", "Your name",
                t => { nameInput = t; ConnectionApproval.LocalName = t; });
            if (edited != nameInput) { nameInput = edited; ConnectionApproval.LocalName = edited; }
            GUILayout.Space(14);

            GUI.enabled = !flow.Busy;
            PadMenu.Button("Create lobby", MenuStyles.Big, flow.CreateLobby);
            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            codeInput = PadMenu.TextField(codeInput, 12, MenuStyles.Field, "code", "Lobby code",
                t => codeInput = t.ToUpperInvariant(), GUILayout.Width(170)).ToUpperInvariant();
            PadMenu.Button("Join lobby", MenuStyles.Button, () => flow.JoinLobby(codeInput));
            GUILayout.EndHorizontal();
            GUI.enabled = true;

            GUILayout.Space(14);
            PadMenu.Button("Settings", MenuStyles.Button, () => screen = Screen.Settings);
            PadMenu.Button("Quit", MenuStyles.Button, Quit);
            if (!string.IsNullOrEmpty(flow.Message)) { GUILayout.Space(8); GUILayout.Label(flow.Message, MenuStyles.Rich); }
            GUILayout.EndArea();
        }

        void SettingsScreen(float w, float h)
        {
            PadMenu.Begin("settings", OpenMain, "sensitivity");
            var r = new Rect((w - 780) / 2f, h * 0.3f, 780, 390);
            MenuStyles.Panel(r);
            var toggle = new GUIStyle(GUI.skin.toggle) { fontSize = 16 };
            GUILayout.BeginArea(new Rect(r.x + 24, r.y + 20, 342, r.height - 40));
            GUILayout.Label("<size=22><b>Settings</b></size>", MenuStyles.Rich);
            GUILayout.Space(10);

            float sens = PlayerPrefs.GetFloat(SensitivityKey, 2f);
            GUILayout.Label($"Mouse sensitivity: {sens:0.0}", MenuStyles.Rich);
            PadMenu.Slider(sens, 0.2f, 6f, 0.1f, "sensitivity", v => PlayerPrefs.SetFloat(SensitivityKey, v));
            GUILayout.Space(12);

            float vol = PlayerPrefs.GetFloat(VolumeKey, 0.8f);
            GUILayout.Label($"Volume: {Mathf.RoundToInt(vol * 100)}%", MenuStyles.Rich);
            PadMenu.Slider(vol, 0f, 1f, 0.05f, "volume", v =>
            {
                PlayerPrefs.SetFloat(VolumeKey, v);
                Sfx.MasterVolume = v;
            });
            GUILayout.Space(12);

            PadMenu.Toggle(UnityEngine.Screen.fullScreen, " Fullscreen", toggle, v => UnityEngine.Screen.fullScreen = v);
            GUILayout.Space(6);
            PadMenu.Toggle(FpsCounter.Visible, " Show FPS (F3)", toggle, v => FpsCounter.Visible = v);
            GUILayout.FlexibleSpace();
            PadMenu.Button("Back", MenuStyles.Button, OpenMain);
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

        // ================================================================== in a lobby: three screens

        void LobbyScreen(SessionFlow flow, float w, float h)
        {
            var lobby = LobbyState.Instance;
            if (lobby == null)
            {
                PadMenu.Begin("connecting");
                var r = new Rect((w - 760) / 2f, h * 0.27f, 760, 200);
                MenuStyles.Panel(r);
                GUI.Label(new Rect(r.x + 24, r.y + 24, r.width - 48, 30), "Connecting to the lobby...", MenuStyles.PanelLabel);
                PadMenu.Button(new Rect(r.x + 24, r.yMax - 64, 200, 40), new GUIContent("Cancel"), MenuStyles.Button, "cancel", flow.Leave);
                return;
            }
            switch (lobby.Phase)
            {
                case LobbyPhase.ModeVote: ModeVoteScreen(flow, lobby, w, h); break;
                case LobbyPhase.StageVote:
                case LobbyPhase.Loading: StageVoteScreen(flow, lobby, w, h); break;
                default: LobbyPanel(flow, lobby, w, h); break;
            }
        }

        /// <summary>Who's in, the invite code, the last match's result; the host presses Next.</summary>
        void LobbyPanel(SessionFlow flow, LobbyState lobby, float w, float h)
        {
            var manager = flow.Manager;
            PadMenu.Begin("lobby", null, manager.IsServer ? "next" : null);
            var r = new Rect((w - 760) / 2f, h * 0.27f, 760, Mathf.Min(520, h * 0.68f));
            MenuStyles.Panel(r);

            // Header: the invite code.
            GUILayout.BeginArea(new Rect(r.x + 24, r.y + 18, r.width - 48, 70));
            GUILayout.BeginHorizontal();
            GUILayout.Label($"<size=22><b>LOBBY</b></size>     Code: <size=26><b><color=#7fe8ff>{flow.JoinCode}</color></b></size>", MenuStyles.Rich);
            GUILayout.FlexibleSpace();
            if (!string.IsNullOrEmpty(flow.JoinCode))
                PadMenu.Button("Copy code", MenuStyles.Button, () => GUIUtility.systemCopyBuffer = flow.JoinCode, null, GUILayout.Width(130));
            GUILayout.EndHorizontal();
            GUILayout.Label("Invite friends by sending them this code; they enter it under Join lobby.", MenuStyles.Rich);
            GUILayout.EndArea();

            float top = r.y + 96, colH = r.height - 96 - 76;

            // Players
            GUILayout.BeginArea(new Rect(r.x + 24, top, 340, colH));
            GUILayout.Label($"<b>Players ({lobby.Members.Count}/{ConnectionApproval.MaxPlayers})</b>", MenuStyles.PanelLabel);
            for (int i = 0; i < lobby.Members.Count; i++)
            {
                var m = lobby.Members[i];
                string host = m.ClientId == NetworkManagerServerId ? "  <color=#ffd860>(host)</color>" : "";
                string you = m.ClientId == manager.LocalClientId ? "  <color=#7fe8ff>(you)</color>" : "";
                GUILayout.Label($"{m.Name}{host}{you}", MenuStyles.Rich);
            }
            GUILayout.EndArea();

            // What happens next, and the last match.
            GUILayout.BeginArea(new Rect(r.x + 390, top, r.width - 414, colH));
            if (!string.IsNullOrEmpty(lobby.LastResult))
            {
                GUILayout.Label($"<color=#ffd860><b>Last match</b>\n{lobby.LastResult}</color>", MenuStyles.Rich);
                GUILayout.Space(12);
            }
            GUILayout.Label("<color=#9aa>When everyone is here, the host presses Next. Everyone votes for a game mode " +
                            $"({GameModes.ModeVoteSeconds:0} s), then for a stage ({GameModes.StageVoteSeconds:0} s), " +
                            "and the match starts after a short countdown.</color>", MenuStyles.Rich);
            GUILayout.EndArea();

            // Footer
            GUILayout.BeginArea(new Rect(r.x + 24, r.yMax - 64, r.width - 48, 50));
            GUILayout.BeginHorizontal();
            PadMenu.Button(manager.IsServer ? "Close lobby" : "Leave lobby", MenuStyles.Button, flow.Leave, "leave", GUILayout.Width(170));
            GUILayout.FlexibleSpace();
            if (manager.IsServer) PadMenu.Button("Next  >", MenuStyles.Big, lobby.ServerNext, "next", GUILayout.Width(220));
            else GUILayout.Label("Waiting for the host...", MenuStyles.PanelLabel);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        /// <summary>One card per game mode; the host also sets the deathmatch limits here.</summary>
        void ModeVoteScreen(SessionFlow flow, LobbyState lobby, float w, float h)
        {
            var manager = flow.Manager;
            PadMenu.Begin("mode vote", null, "mode0");
            var r = new Rect((w - 760) / 2f, h * 0.22f, 760, 470);
            MenuStyles.Panel(r);
            VoteHeader(r, "VOTE FOR A GAME MODE", lobby);

            int mine = lobby.ModeVoteOf(manager.LocalClientId);
            int n = GameModes.All.Length;
            float gap = 16f, cardW = (r.width - 48 - gap * (n - 1)) / n, cardH = 230f, y = r.y + 80;
            for (int i = 0; i < n; i++)
            {
                var m = GameModes.All[i];
                var card = new Rect(r.x + 24 + i * (cardW + gap), y, cardW, cardH);
                bool picked = mine == (int)m;
                Card(card, picked);
                GUI.Label(new Rect(card.x + 16, card.y + 14, card.width - 32, 34), $"<size=24><b>{GameModes.Name(m)}</b></size>", MenuStyles.Rich);
                GUI.Label(new Rect(card.x + 16, card.y + 54, card.width - 32, 90), $"<color=#bcc>{GameModes.Description(m)}</color>", MenuStyles.Rich);
                if (m == GameMode.Deathmatch)
                    GUI.Label(new Rect(card.x + 16, card.y + 146, card.width - 32, 26), $"<color=#9aa>{LimitsText(lobby)}</color>", MenuStyles.Rich);
                GUI.Label(new Rect(card.x + 16, card.yMax - 40, card.width - 32, 30), VotesText(lobby.ModeVotesFor(m)), MenuStyles.PanelLabel);
                PadMenu.Button(card, GUIContent.none, GUIStyle.none, "mode" + i, () => lobby.VoteMode(picked ? -1 : (int)m));
            }

            // Host: deathmatch limits.
            if (manager.IsServer)
            {
                GUILayout.BeginArea(new Rect(r.x + 24, y + cardH + 12, r.width - 48, 44));
                GUILayout.BeginHorizontal();
                GUILayout.Label("<b>Deathmatch limits</b>", MenuStyles.PanelLabel, GUILayout.Width(180));
                LimitStepper("kills", $"Kills: {GameModes.LimitText(lobby.KillLimit, "")}", 96, lobby.ServerCycleKillLimit);
                GUILayout.Space(12);
                LimitStepper("time", $"Time: {GameModes.LimitText(lobby.TimeLimit, "min")}", 110, lobby.ServerCycleTimeLimit);
                GUILayout.EndHorizontal();
                GUILayout.EndArea();
            }

            VoteFooter(flow, lobby, r);
        }

        const int StageColumns = 5;

        /// <summary>Every stage as a card (its picture with its name under it), in rows of five. Cards are as big
        /// as the window allows with every stage on screen at once, so nothing scrolls.</summary>
        void StageVoteScreen(SessionFlow flow, LobbyState lobby, float w, float h)
        {
            var manager = flow.Manager;
            PadMenu.Begin("stage vote", null, "map0");
            var maps = MapList.All;
            int n = maps.Count;
            int cols = Mathf.Clamp(n, 1, StageColumns), rows = Mathf.Max(1, (n + StageColumns - 1) / StageColumns);
            const float gap = 14f, below = 70f, chrome = 90f + 80f; // under the picture; header + footer
            float pw = Mathf.Min(w - 32f, 1500f);
            float avail = pw - 48f;
            float cardW = (avail - gap * (cols - 1)) / cols;
            // Shrink to fit the window's height if needed (picture is 16:9).
            float gridHMax = h - 32f - chrome;
            float fitW = ((gridHMax - gap * (rows - 1)) / rows - below) * 16f / 9f;
            cardW = Mathf.Max(120f, Mathf.Min(cardW, fitW));
            float imgH = cardW * 9f / 16f, cardH = imgH + below;
            float gridW = cols * cardW + (cols - 1) * gap, gridH = rows * cardH + (rows - 1) * gap;
            float ph = chrome + gridH + 10f;
            var r = new Rect((w - pw) / 2f, Mathf.Max(16f, h * 0.5f - ph / 2f), pw, ph);
            MenuStyles.Panel(r);
            bool loading = lobby.Phase == LobbyPhase.Loading;
            VoteHeader(r, loading ? "STARTING..." : "VOTE FOR A STAGE", lobby);
            GUI.Label(new Rect(r.x + 24, r.y + 50, r.width - 48, 26),
                $"<color=#9aa>Mode: <b>{GameModes.Name(lobby.Mode)}</b>{(lobby.Mode == GameMode.Deathmatch ? "   " + LimitsText(lobby) : "")}</color>",
                MenuStyles.Rich);

            int mine = lobby.VoteOf(manager.LocalClientId);
            float x0 = r.x + (r.width - gridW) / 2f, y0 = r.y + 90f;
            var nameStyle = new GUIStyle(MenuStyles.Rich) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Clip, fontSize = 17 };
            var centred = new GUIStyle(MenuStyles.Rich) { alignment = TextAnchor.MiddleCenter };
            for (int i = 0; i < n; i++)
            {
                int row = i / StageColumns, col = i % StageColumns;
                // A short last row sits in the middle.
                int inRow = Mathf.Min(StageColumns, n - row * StageColumns);
                float rowX = x0 + (gridW - (inRow * cardW + (inRow - 1) * gap)) / 2f;
                var card = new Rect(rowX + col * (cardW + gap), y0 + row * (cardH + gap), cardW, cardH);
                bool picked = i == mine;
                Card(card, picked);
                var img = new Rect(card.x + 6, card.y + 6, card.width - 12, imgH - 6);
                var tex = Thumbnail(maps[i].scene);
                if (tex != null) GUI.DrawTexture(img, tex, ScaleMode.ScaleAndCrop);
                else
                {
                    GUI.color = Color.HSVToRGB((i * 0.13f) % 1f, 0.45f, 0.35f);
                    GUI.DrawTexture(img, Texture2D.whiteTexture);
                    GUI.color = Color.white;
                    GUI.Label(img, "<color=#ccd>no picture yet</color>", centred);
                }
                GUI.Label(new Rect(card.x + 8, img.yMax + 6, card.width - 16, 26), $"<b>{maps[i].name}</b>", nameStyle);
                GUI.Label(new Rect(card.x + 8, img.yMax + 32, card.width - 16, 26), VotesText(lobby.VotesFor(i)), centred);
                int map = i;
                if (!loading) PadMenu.Button(card, GUIContent.none, GUIStyle.none, "map" + i, () => lobby.Vote(picked ? -1 : map));
            }

            if (!loading) VoteFooter(flow, lobby, r);
        }

        static readonly System.Collections.Generic.Dictionary<string, Texture2D> thumbnails =
            new System.Collections.Generic.Dictionary<string, Texture2D>();

        /// <summary>Folder under Resources holding one PNG per map scene, made by
        /// Tools > Gravity Portals > Render Map Thumbnails.</summary>
        public const string MapThumbnailsFolder = "MapThumbnails";

        static Texture2D Thumbnail(string scene)
        {
            if (!thumbnails.TryGetValue(scene, out var tex))
                thumbnails[scene] = tex = Resources.Load<Texture2D>(MapThumbnailsFolder + "/" + scene);
            return tex;
        }

        static void VoteHeader(Rect r, string title, LobbyState lobby)
        {
            GUI.Label(new Rect(r.x + 24, r.y + 14, r.width - 48, 36), $"<size=24><b>{title}</b></size>", MenuStyles.Rich);
            if (lobby.Phase != LobbyPhase.ModeVote && lobby.Phase != LobbyPhase.StageVote) return;
            int s = Mathf.CeilToInt(lobby.PhaseSecondsLeft);
            GUI.Label(new Rect(r.xMax - 124, r.y + 10, 100, 44),
                $"<size=34><b><color={(s <= 5 ? "#ff9a60" : "#7fe8ff")}>{s}</color></b></size>",
                new GUIStyle(MenuStyles.Rich) { alignment = TextAnchor.MiddleRight });
        }

        static void VoteFooter(SessionFlow flow, LobbyState lobby, Rect r)
        {
            var manager = flow.Manager;
            GUILayout.BeginArea(new Rect(r.x + 24, r.yMax - 64, r.width - 48, 50));
            GUILayout.BeginHorizontal();
            PadMenu.Button(manager.IsServer ? "Close lobby" : "Leave lobby", MenuStyles.Button, flow.Leave, "leave", GUILayout.Width(170));
            GUILayout.FlexibleSpace();
            int voted = 0;
            bool modeVote = lobby.Phase == LobbyPhase.ModeVote;
            for (int i = 0; i < lobby.Members.Count; i++)
                if ((modeVote ? lobby.Members[i].ModeVote : lobby.Members[i].Vote) >= 0) voted++;
            GUILayout.Label($"<color=#9aa>{voted}/{lobby.Members.Count} voted</color>", MenuStyles.PanelLabel);
            if (manager.IsServer)
            {
                GUILayout.Space(16);
                PadMenu.Button("End vote now", MenuStyles.Button, lobby.ServerSkip, null, GUILayout.Width(170));
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        static void LimitStepper(string key, string label, float width, System.Action<int> cycle)
        {
            var small = new GUIStyle(MenuStyles.Button) { fontSize = 15 };
            PadMenu.Button("<", small, () => cycle(-1), key + "<", GUILayout.Width(30));
            GUILayout.Label(label, new GUIStyle(MenuStyles.Rich) { alignment = TextAnchor.MiddleCenter, wordWrap = false },
                GUILayout.Width(width), GUILayout.Height(40));
            PadMenu.Button(">", small, () => cycle(1), key + ">", GUILayout.Width(30));
        }

        static string LimitsText(LobbyState lobby) =>
            (lobby.KillLimit > 0 ? $"first to {lobby.KillLimit} kills" : "no kill limit") + ", " +
            (lobby.TimeLimit > 0 ? $"{lobby.TimeLimit} min" : "no time limit");

        static string VotesText(int votes) =>
            votes > 0 ? $"<color=#7fe8ff>{new string('|', votes)}</color> {votes} vote{(votes == 1 ? "" : "s")}" : "<color=#667>no votes</color>";

        /// <summary>A card's background, outlined when it's your vote.</summary>
        static void Card(Rect r, bool picked)
        {
            GUI.color = picked ? new Color(0.05f, 0.22f, 0.3f, 0.95f) : new Color(0.1f, 0.13f, 0.18f, 0.95f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            if (picked)
            {
                GUI.color = new Color(0.5f, 0.9f, 1f);
                GUI.DrawTexture(new Rect(r.x, r.y, r.width, 3), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.x, r.yMax - 3, r.width, 3), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.x, r.y, 3, r.height), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.xMax - 3, r.y, 3, r.height), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
        }

        static ulong NetworkManagerServerId => Unity.Netcode.NetworkManager.ServerClientId;
    }
}
