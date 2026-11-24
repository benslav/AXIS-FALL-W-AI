using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace GravityPortals
{
    public struct LobbyMember : INetworkSerializable, IEquatable<LobbyMember>
    {
        public ulong ClientId;
        public FixedString32Bytes Name;
        public int Vote; // index into MapList.All, or -1

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref ClientId);
            s.SerializeValue(ref Name);
            s.SerializeValue(ref Vote);
        }

        public bool Equals(LobbyMember o) => ClientId == o.ClientId && Name.Equals(o.Name) && Vote == o.Vote;
    }

    /// <summary>
    /// The lobby everyone shares: who's in it and which map each of them voted for. Spawned by
    /// the host and kept across map changes, so names are available in-game too.
    /// </summary>
    public class LobbyState : NetworkBehaviour
    {
        public static LobbyState Instance { get; private set; }

        NetworkList<LobbyMember> members;
        public NetworkList<LobbyMember> Members => members;

        // Seed for maps that generate a new layout each match (the Shifting Pavilion). Rolled
        // while everyone is in the lobby, so it has reached every player long before a map loads.
        readonly NetworkVariable<int> mapSeed = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public int MapSeed => mapSeed.Value;

        /// <summary>Server: pick a new seed for the next match.</summary>
        public void RollMapSeed()
        {
            if (IsServer) mapSeed.Value = UnityEngine.Random.Range(1, int.MaxValue);
        }

        // ------------------------------------------------------------------ game mode (host picks in the lobby)

        const string ModeKey = "LobbyGameMode", KillLimitKey = "LobbyKillLimit", TimeLimitKey = "LobbyTimeLimit";

        readonly NetworkVariable<byte> mode = new NetworkVariable<byte>(
            (byte)GameMode.FreePlay, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        readonly NetworkVariable<int> killLimit = new NetworkVariable<int>(
            GameModes.DefaultKillLimit, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        readonly NetworkVariable<int> timeLimit = new NetworkVariable<int>(
            GameModes.DefaultTimeLimit, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public GameMode Mode => (GameMode)mode.Value;
        public int KillLimit => killLimit.Value;
        /// <summary>Minutes; 0 = no time limit.</summary>
        public int TimeLimit => timeLimit.Value;

        /// <summary>Server, in the lobby: change the mode or its limits (remembered for the host's next lobby).
        /// Kill and time limit can't both be "none" (the match would never end).</summary>
        public void ServerSetMode(GameMode m)
        {
            if (!IsServer || !MapList.InMenu) return;
            mode.Value = (byte)m;
            PlayerPrefs.SetInt(ModeKey, (int)m);
        }

        public void ServerCycleKillLimit(int step)
        {
            if (!IsServer || !MapList.InMenu) return;
            int v = GameModes.Cycle(GameModes.KillLimits, killLimit.Value, step);
            if (v == 0 && timeLimit.Value == 0) v = GameModes.Cycle(GameModes.KillLimits, v, step);
            killLimit.Value = v;
            PlayerPrefs.SetInt(KillLimitKey, v);
        }

        public void ServerCycleTimeLimit(int step)
        {
            if (!IsServer || !MapList.InMenu) return;
            int v = GameModes.Cycle(GameModes.TimeLimits, timeLimit.Value, step);
            if (v == 0 && killLimit.Value == 0) v = GameModes.Cycle(GameModes.TimeLimits, v, step);
            timeLimit.Value = v;
            PlayerPrefs.SetInt(TimeLimitKey, v);
        }

        /// <summary>A deathmatch is being played on the current map (false in the lobby, and when a map scene
        /// was opened directly, which has no lobby).</summary>
        public static bool IsDeathmatch => Instance != null && Instance.Mode == GameMode.Deathmatch && !MapList.InMenu;

        // ------------------------------------------------------------------ the match (server-authoritative)

        public const ulong NoWinner = ulong.MaxValue;

        readonly NetworkVariable<double> matchEnd = new NetworkVariable<double>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server); // server time; 0 = no clock
        readonly NetworkVariable<bool> overtime = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        readonly NetworkVariable<bool> matchOver = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        readonly NetworkVariable<ulong> winner = new NetworkVariable<ulong>(
            NoWinner, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        readonly NetworkVariable<double> resultsUntil = new NetworkVariable<double>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server); // server time
        readonly NetworkVariable<FixedString128Bytes> lastResult = new NetworkVariable<FixedString128Bytes>(
            default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>Deathmatch over: weapons hold fire and nobody scores while the results show.</summary>
        public static bool MatchOver => IsDeathmatch && Instance.matchOver.Value;
        public bool Overtime => overtime.Value;
        public ulong Winner => winner.Value;
        /// <summary>The last finished match, for the lobby ("Bob won on Skybridge, 25 points").</summary>
        public string LastResult => lastResult.Value.ToString();

        double ServerNow => NetworkManager != null ? NetworkManager.ServerTime.Time : 0;

        /// <summary>Seconds of the time limit left (negative: no time limit).</summary>
        public float SecondsLeft => matchEnd.Value > 0 ? Mathf.Max(0f, (float)(matchEnd.Value - ServerNow)) : -1f;
        public float ResultsSecondsLeft => Mathf.Max(0f, (float)(resultsUntil.Value - ServerNow));

        /// <summary>Server: a map has finished loading; start its match clock.</summary>
        public void ServerBeginMatch()
        {
            if (!IsServer) return;
            matchOver.Value = false;
            overtime.Value = false;
            winner.Value = NoWinner;
            resultsUntil.Value = 0;
            matchEnd.Value = Mode == GameMode.Deathmatch && timeLimit.Value > 0 ? ServerNow + timeLimit.Value * 60.0 : 0;
        }

        /// <summary>Server: someone's score changed; end the match if they reached the kill limit
        /// (or took the lead in sudden death).</summary>
        public void ServerScoreChanged()
        {
            if (!IsServer || !IsDeathmatch || matchOver.Value) return;
            var leader = Leader(out bool unique);
            if (leader == null) return;
            if (killLimit.Value > 0 && leader.Score >= killLimit.Value) ServerEndMatch(leader);
            else if (overtime.Value && unique) ServerEndMatch(leader);
        }

        void Update()
        {
            if (!IsServer || !IsDeathmatch) return;
            if (matchOver.Value)
            {
                if (resultsUntil.Value > 0 && ServerNow >= resultsUntil.Value)
                {
                    resultsUntil.Value = 0;
                    if (SessionFlow.Instance != null) SessionFlow.Instance.BackToLobby();
                }
                return;
            }
            if (overtime.Value || matchEnd.Value <= 0 || ServerNow < matchEnd.Value) return;
            // Time's up: the leader wins; a tie at the top goes to sudden death (the next point decides it).
            var leader = Leader(out bool unique);
            if (leader == null) ServerEndMatch(null);
            else if (unique) ServerEndMatch(leader);
            else overtime.Value = true;
        }

        void ServerEndMatch(PlayerCombat best)
        {
            matchOver.Value = true;
            winner.Value = best != null ? best.OwnerClientId : NoWinner;
            resultsUntil.Value = ServerNow + GameModes.ResultsSeconds;
            string map = MapList.Pretty(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            string text = best != null
                ? $"{best.DisplayName} won {GameModes.Name(Mode)} on {map} ({best.Score} points)"
                : $"{GameModes.Name(Mode)} on {map}: nobody won";
            if (text.Length > 120) text = text.Substring(0, 120);
            lastResult.Value = new FixedString128Bytes(text);
        }

        /// <summary>The player with the highest score (fewest deaths breaks ties for display; <paramref name="unique"/>
        /// says whether nobody else has the same score). Null with no players.</summary>
        public static PlayerCombat Leader(out bool unique)
        {
            PlayerCombat best = null;
            unique = false;
            foreach (var p in PlayerCombat.All)
            {
                if (best == null || p.Score > best.Score || (p.Score == best.Score && p.Deaths < best.Deaths))
                {
                    unique = best == null || p.Score > best.Score;
                    best = p;
                }
                else if (p.Score == best.Score) unique = false;
            }
            return best;
        }

        void Awake() => members = new NetworkList<LobbyMember>();

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (GetComponent<MatchHud>() == null) gameObject.AddComponent<MatchHud>();
            if (!IsServer) return;
            mode.Value = (byte)Mathf.Clamp(PlayerPrefs.GetInt(ModeKey, (int)GameMode.FreePlay), 0, GameModes.All.Length - 1);
            killLimit.Value = PlayerPrefs.GetInt(KillLimitKey, GameModes.DefaultKillLimit);
            timeLimit.Value = PlayerPrefs.GetInt(TimeLimitKey, GameModes.DefaultTimeLimit);
            if (killLimit.Value == 0 && timeLimit.Value == 0) killLimit.Value = GameModes.DefaultKillLimit;
            RollMapSeed();
            foreach (var id in NetworkManager.ConnectedClientsIds) AddMember(id);
            NetworkManager.OnClientConnectedCallback += AddMember;
            NetworkManager.OnClientDisconnectCallback += RemoveMember;
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
            if (NetworkManager == null) return;
            NetworkManager.OnClientConnectedCallback -= AddMember;
            NetworkManager.OnClientDisconnectCallback -= RemoveMember;
        }

        void AddMember(ulong clientId)
        {
            for (int i = 0; i < members.Count; i++) if (members[i].ClientId == clientId) return;
            members.Add(new LobbyMember { ClientId = clientId, Name = ConnectionApproval.NameOf(clientId), Vote = -1 });
        }

        void RemoveMember(ulong clientId)
        {
            for (int i = members.Count - 1; i >= 0; i--)
                if (members[i].ClientId == clientId) members.RemoveAt(i);
            ConnectionApproval.Forget(clientId);
        }

        /// <summary>Anyone: vote for a map (index into MapList.All). Voting again changes your vote.</summary>
        public void Vote(int mapIndex) => VoteRpc(mapIndex);

        [Rpc(SendTo.Server)]
        void VoteRpc(int mapIndex, RpcParams rpcParams = default)
        {
            if (mapIndex < -1 || mapIndex >= MapList.All.Count) return;
            ulong sender = rpcParams.Receive.SenderClientId;
            for (int i = 0; i < members.Count; i++)
            {
                if (members[i].ClientId != sender) continue;
                var m = members[i];
                m.Vote = mapIndex;
                members[i] = m;
            }
        }

        public int VotesFor(int mapIndex)
        {
            int n = 0;
            for (int i = 0; i < members.Count; i++) if (members[i].Vote == mapIndex) n++;
            return n;
        }

        public int VoteOf(ulong clientId)
        {
            for (int i = 0; i < members.Count; i++) if (members[i].ClientId == clientId) return members[i].Vote;
            return -1;
        }

        /// <summary>The winning map: most votes; ties go to the host's pick if it's among them,
        /// otherwise a random one of the tied maps. No votes at all: a random map.</summary>
        public int PickWinner()
        {
            int best = -1;
            var tied = new List<int>();
            for (int map = 0; map < MapList.All.Count; map++)
            {
                int v = VotesFor(map);
                if (v == 0) continue;
                if (v > best) { best = v; tied.Clear(); }
                if (v == best) tied.Add(map);
            }
            if (tied.Count == 0) return UnityEngine.Random.Range(0, MapList.All.Count);
            int hostVote = VoteOf(NetworkManager.ServerClientId);
            return tied.Contains(hostVote) ? hostVote : tied[UnityEngine.Random.Range(0, tied.Count)];
        }

        /// <summary>Server: clear everyone's vote (after a match starts).</summary>
        public void ClearVotes()
        {
            for (int i = 0; i < members.Count; i++)
            {
                var m = members[i];
                m.Vote = -1;
                members[i] = m;
            }
        }

        /// <summary>Anyone: a player's display name (falls back to "Player N").</summary>
        public static string NameOf(ulong clientId)
        {
            var lobby = Instance;
            if (lobby != null)
                for (int i = 0; i < lobby.members.Count; i++)
                    if (lobby.members[i].ClientId == clientId) return lobby.members[i].Name.ToString();
            return $"Player {clientId + 1}";
        }
    }
}
