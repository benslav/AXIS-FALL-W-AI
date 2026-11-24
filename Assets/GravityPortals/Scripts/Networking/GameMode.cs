namespace GravityPortals
{
    /// <summary>The match rules the host picks in the lobby (kept in <see cref="LobbyState"/>).</summary>
    public enum GameMode : byte
    {
        /// <summary>Open-ended: kills and respawns, no score to reach, no end.</summary>
        FreePlay = 0,
        /// <summary>Free-for-all to a kill limit and/or a time limit; then results and back to the lobby.</summary>
        Deathmatch = 1,
    }

    /// <summary>Where the menu is: lobby (host presses Next) -> mode vote -> stage vote -> loading the stage.</summary>
    public enum LobbyPhase : byte
    {
        Lobby = 0,
        ModeVote = 1,
        StageVote = 2,
        Loading = 3,
    }

    public static class GameModes
    {
        public static readonly GameMode[] All = { GameMode.FreePlay, GameMode.Deathmatch };

        public static string Name(GameMode mode) => mode == GameMode.Deathmatch ? "Deathmatch" : "Free play";

        // Choices the host cycles through in the lobby. 0 = no limit.
        public static readonly int[] KillLimits = { 10, 15, 20, 25, 30, 40, 50, 0 };
        public static readonly int[] TimeLimits = { 5, 7, 10, 15, 20, 30, 0 }; // minutes

        public const int DefaultKillLimit = 25;
        public const int DefaultTimeLimit = 10;

        /// <summary>How long the results screen shows before everyone goes back to the lobby (seconds).</summary>
        public const float ResultsSeconds = 12f;

        // Lobby voting (seconds).
        public const float ModeVoteSeconds = 15f;
        public const float StageVoteSeconds = 20f;
        /// <summary>Once everyone has voted, the vote ends this soon (a moment to see the result).</summary>
        public const float AllVotedSeconds = 3f;
        /// <summary>Spawned and frozen on the map before the match starts.</summary>
        public const float CountdownSeconds = 3f;

        public static string Description(GameMode mode) => mode == GameMode.Deathmatch
            ? "Everyone for themselves. Kills score, suicides cost a point. First to the kill limit, or the leader when time runs out, wins."
            : "No score to reach and no end. Kill, respawn, explore the map.";

        /// <summary>The next (step +1) or previous (-1) choice in a list, wrapping round.</summary>
        public static int Cycle(int[] choices, int value, int step)
        {
            int i = System.Array.IndexOf(choices, value);
            if (i < 0) i = 0;
            return choices[((i + step) % choices.Length + choices.Length) % choices.Length];
        }

        public static string LimitText(int value, string unit) => value > 0 ? $"{value} {unit}".TrimEnd() : "off";
    }
}
