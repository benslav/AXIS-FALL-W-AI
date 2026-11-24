using Unity.Netcode;
using UnityEngine;

namespace GravityPortals
{
    /// <summary>
    /// Deathmatch on screen: the clock, the target and the leader at the top while it's on; the winner and the
    /// final scoreboard once it's decided, until the server sends everyone back to the lobby. Added to the
    /// <see cref="LobbyState"/> object at runtime (on every machine), so it lives as long as the session.
    /// </summary>
    public class MatchHud : MonoBehaviour
    {
        GUIStyle top, sub, big, huge;

        void OnGUI()
        {
            var lobby = LobbyState.Instance;
            if (lobby == null || !lobby.IsSpawned || MapList.InMenu) return;
            GUI.depth = -10; // over the player HUD
            top ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 24, fontStyle = FontStyle.Bold, richText = true };
            sub ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 15, richText = true };
            big ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 44, fontStyle = FontStyle.Bold, richText = true };
            huge ??= new GUIStyle(big) { fontSize = 120 };

            float w = Screen.width, h = Screen.height;

            // Start countdown (every mode): 3, 2, 1, GO.
            if (LobbyState.CountingDown)
            {
                GUI.Label(new Rect(0, h * 0.3f, w, 140), $"<color=#7fe8ff>{Mathf.CeilToInt(lobby.CountdownLeft)}</color>", huge);
                GUI.Label(new Rect(0, h * 0.3f + 140, w, 30), $"{GameModes.Name(lobby.Mode)}{(LobbyState.IsDeathmatch ? "   " + Target(lobby) : "")}", sub);
            }
            else if (lobby.SinceStart >= 0f && lobby.SinceStart < 0.8f)
                GUI.Label(new Rect(0, h * 0.3f, w, 140), "<color=#a0ff90>GO!</color>", huge);

            if (!LobbyState.IsDeathmatch) return;
            if (LobbyState.MatchOver) { Results(lobby, w, h); return; }

            string clock = lobby.Overtime ? "<color=#ff7060>SUDDEN DEATH</color>"
                : lobby.SecondsLeft >= 0f ? Clock(lobby.SecondsLeft) : "";
            var leader = LobbyState.Leader(out bool unique);
            var me = Mine();
            string target = Target(lobby);
            string lead = leader == null ? "" : unique
                ? $"Leader: <b>{(leader == me ? "you" : leader.DisplayName)}</b> {leader.Score}"
                : $"Tied at {leader.Score}";
            string mine = me != null ? $"You: <b>{me.Score}</b>" : "";

            var bar = new Rect(w * 0.5f - 230f, 6f, 460f, 58f);
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(bar.x, bar.y + 2, bar.width, 28), clock.Length > 0 ? clock : "DEATHMATCH", top);
            GUI.Label(new Rect(bar.x, bar.y + 30, bar.width, 24), $"{target}     {lead}     {mine}", sub);
        }

        void Results(LobbyState lobby, float w, float h)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;

            var nm = NetworkManager.Singleton;
            ulong winner = lobby.Winner;
            string title = winner == LobbyState.NoWinner ? "MATCH OVER"
                : nm != null && winner == nm.LocalClientId ? "<color=#7fe8ff>YOU WIN</color>"
                : $"<color=#ffd860>{LobbyState.NameOf(winner).ToUpperInvariant()} WINS</color>";
            GUI.Label(new Rect(0, h * 0.1f, w, 60), title, big);
            GUI.Label(new Rect(0, h * 0.1f + 58, w, 26),
                $"Back to the lobby in {Mathf.CeilToInt(lobby.ResultsSecondsLeft)}...", sub);
            PlayerCombat.DrawScoreboard(h * 0.1f + 100);
        }

        static string Target(LobbyState lobby) => lobby.KillLimit > 0 ? $"First to {lobby.KillLimit}" : "Most points wins";

        static PlayerCombat Mine()
        {
            foreach (var p in PlayerCombat.All) if (p.IsOwner) return p;
            return null;
        }

        static string Clock(float seconds)
        {
            int s = Mathf.CeilToInt(seconds);
            string text = $"{s / 60}:{s % 60:00}";
            return s <= 30 ? $"<color=#ff9a60>{text}</color>" : text;
        }
    }
}
