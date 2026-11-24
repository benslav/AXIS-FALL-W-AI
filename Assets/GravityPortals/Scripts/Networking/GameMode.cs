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
