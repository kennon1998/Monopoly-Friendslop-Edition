using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Monopoly.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// Online play over Unity Multiplayer Services: the host creates a private session with Relay networking (its join
    /// code is what friends type in), clients join by code. On top of the Netcode connection it runs a small message
    /// protocol: the lobby (names and tokens), the start signal, player actions sent to the host, and state updates the
    /// host broadcasts after every change. Only the host runs the rules engine.
    /// <para>Rejoining: at the start every player is sent a private rejoin key, saved in PlayerPrefs with the join code.
    /// When someone drops, their seat stays in the game marked offline; joining the same code again with that key (or,
    /// failing that, the same name, or the only empty seat) puts them back in it with the current state.</para>
    /// </summary>
    public sealed class NetSession : MonoBehaviour
    {
        public const int MaxPlayers = 6;
        /// <summary>Session capacity, above <see cref="MaxPlayers"/> so a rejoining player always has room.</summary>
        const int SessionCapacity = 12;
        public const string RejoinCodeKey = "rejoin.code", RejoinSeatKey = "rejoin.key";
        const string MsgHello = "fm.hello", MsgProfile = "fm.profile", MsgLobby = "fm.lobby", MsgStart = "fm.start", MsgKey = "fm.key";
        const string MsgAction = "fm.action", MsgUpdate = "fm.update", MsgError = "fm.error", MsgPresence = "fm.presence", MsgPause = "fm.pause";
        /// <summary>Every named message and its handler: <see cref="Hook"/> registers them and <see cref="Leave"/> unregisters them.</summary>
        Dictionary<string, CustomMessagingManager.HandleNamedMessageDelegate> handlers;

        public sealed class LobbyPlayer
        {
            public ulong ClientId;
            public string Name;
            public int Token;
        }

        /// <summary>Seats are lobby order: Names[i] and Tokens[i] belong to player i; Seats maps each connection to its player.</summary>
        public sealed class StartInfo
        {
            public List<string> Names = new List<string>();
            public List<int> Tokens = new List<int>();
            public Dictionary<ulong, int> Seats = new Dictionary<ulong, int>();
            /// <summary>The host's house rule choices from the lobby (all off = official rules).</summary>
            public HouseRules HouseRules = new HouseRules();
            /// <summary>True when sent to a player getting back into a game already under way (no turn order intro).</summary>
            public bool Rejoin;
        }

        /// <summary>What the host sends the other players whenever the lobby changes.</summary>
        sealed class LobbyState
        {
            public List<LobbyPlayer> Players = new List<LobbyPlayer>();
            public HouseRules HouseRules = new HouseRules();
        }

        sealed class Hello
        {
            public string Name;
            public string Key;
            public string PlayerId;
        }

        sealed class Profile
        {
            public string Name;
            public int Token = -1;
        }

        sealed class SeatKey
        {
            public string Code;
            public string Key;
        }

        sealed class PauseState
        {
            public bool Paused;
            public string By;
        }

        /// <summary>The state and events as raw JSON inside the message, so they aren't escaped into strings a second time.</summary>
        sealed class StateUpdate
        {
            public JRaw State;
            public JRaw Events;
        }

        /// <summary>
        /// Leaves the event log out of routine updates: clients already get the new events alongside, and only read the
        /// log when a board starts (the first update and rejoins still carry it).
        /// </summary>
        sealed class SkipLog : DefaultContractResolver
        {
            protected override JsonProperty CreateProperty(System.Reflection.MemberInfo member, MemberSerialization memberSerialization)
            {
                var property = base.CreateProperty(member, memberSerialization);
                if (property.DeclaringType == typeof(GameState) && property.UnderlyingName == nameof(GameState.Log)) property.ShouldSerialize = _ => false;
                return property;
            }
        }

        static readonly JsonSerializerSettings WithoutLog = new JsonSerializerSettings { ContractResolver = new SkipLog() };

        public readonly List<LobbyPlayer> Players = new List<LobbyPlayer>();
        /// <summary>The rules the game will be played with; the host picks them in the lobby, everyone else sees them.</summary>
        public HouseRules HouseRules { get; private set; } = new HouseRules();
        public string JoinCode { get; private set; }
        public bool IsHost { get; private set; }
        public bool Started { get; private set; }
        public StartInfo Info { get; private set; }
        /// <summary>Per seat, once the game has started: false while that player is disconnected.</summary>
        public bool[] SeatConnected { get; private set; }
        public bool Paused { get; private set; }
        public string PausedBy { get; private set; }
        public ulong LocalClientId => nm != null ? nm.LocalClientId : 0;

        public event Action<StartInfo> GameStarted;
        /// <summary>Client side: the host's state (JSON) and the events (JSON) that produced it.</summary>
        public event Action<string, string> UpdateReceived;
        /// <summary>Host side: a player's seat and the action (JSON) they sent.</summary>
        public event Action<int, string> ActionReceived;
        /// <summary>Host side: a player got back into their seat; send them the current state.</summary>
        public event Action<ulong> PlayerRejoined;
        public event Action<string> ErrorReceived;
        /// <summary>This screen lost its connection (clients), or the lobby fell apart before the game.</summary>
        public event Action<string> Disconnected;

        ISession session;
        NetworkManager nm;
        string pendingName;
        string[] seatKeys;
        readonly Dictionary<ulong, string> authIds = new Dictionary<ulong, string>();

        public static NetSession Create() => new GameObject("Net Session").AddComponent<NetSession>();

        // ---- connecting ----

        public async Task HostAsync(string name)
        {
            await PrepareAsync();
            var options = new SessionOptions { MaxPlayers = SessionCapacity, IsPrivate = true }.WithRelayNetwork();
            session = await MultiplayerService.Instance.CreateSessionAsync(options);
            IsHost = true;
            JoinCode = session.Code;
            Hook();
            Players.Clear();
            Players.Add(new LobbyPlayer { ClientId = nm.LocalClientId, Name = CleanName(name, 1), Token = 0 });
        }

        public async Task JoinAsync(string code, string name)
        {
            await PrepareAsync();
            pendingName = name;
            session = await MultiplayerService.Instance.JoinSessionByCodeAsync(code.Trim().ToUpperInvariant());
            IsHost = false;
            JoinCode = session.Code;
            Hook();
            if (nm.IsConnectedClient) SendHello();
        }

        async Task PrepareAsync()
        {
            // A rejoin can start while the previous connection is still shutting down; give it a moment.
            for (int wait = 0; wait < 50 && NetworkManager.Singleton != null && (NetworkManager.Singleton.IsListening || NetworkManager.Singleton.ShutdownInProgress); wait++)
                await Task.Delay(100);

            if (NetworkManager.Singleton == null)
            {
                var go = new GameObject("NetworkManager");
                DontDestroyOnLoad(go);
                var transport = go.AddComponent<UnityTransport>();
                var manager = go.AddComponent<NetworkManager>();
                manager.NetworkConfig = new NetworkConfig { NetworkTransport = transport, ConnectionApproval = false, EnableSceneManagement = false };
            }
            nm = NetworkManager.Singleton;

            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                // A random profile lets two copies of the game on one PC sign in as different players.
                var options = new InitializationOptions().SetProfile("p" + UnityEngine.Random.Range(0, 100000000));
                await UnityServices.InitializeAsync(options);
            }
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        void Hook()
        {
            handlers = new Dictionary<string, CustomMessagingManager.HandleNamedMessageDelegate>
            {
                [MsgHello] = (sender, reader) => OnHello(sender, Read(reader)),
                [MsgProfile] = (sender, reader) => OnProfile(sender, Read(reader)),
                [MsgLobby] = (sender, reader) => OnLobby(Read(reader)),
                [MsgStart] = (sender, reader) => OnStart(Read(reader)),
                [MsgKey] = (sender, reader) => OnKey(Read(reader)),
                [MsgAction] = (sender, reader) => OnAction(sender, Read(reader)),
                [MsgUpdate] = (sender, reader) => OnUpdate(Read(reader)),
                [MsgError] = (sender, reader) => ErrorReceived?.Invoke(Read(reader)),
                [MsgPresence] = (sender, reader) => OnPresence(Read(reader)),
                [MsgPause] = (sender, reader) => OnPause(Read(reader)),
            };
            foreach (var pair in handlers) nm.CustomMessagingManager.RegisterNamedMessageHandler(pair.Key, pair.Value);
            nm.OnClientConnectedCallback += OnClientConnected;
            nm.OnClientDisconnectCallback += OnClientDisconnected;
        }

        public async void Leave()
        {
            if (nm != null)
            {
                nm.OnClientConnectedCallback -= OnClientConnected;
                nm.OnClientDisconnectCallback -= OnClientDisconnected;
                if (nm.CustomMessagingManager != null && handlers != null)
                    foreach (var name in handlers.Keys) nm.CustomMessagingManager.UnregisterNamedMessageHandler(name);
            }
            var leaving = session;
            session = null;
            Destroy(gameObject);
            try
            {
                if (leaving != null) await leaving.LeaveAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning("Leaving the session failed: " + e.Message);
            }
            if (nm != null && nm.IsListening) nm.Shutdown();
        }

        void OnClientConnected(ulong id)
        {
            if (!IsHost)
            {
                if (id == nm.LocalClientId) SendHello();
                return;
            }
            if (id == nm.LocalClientId || Started) return; // after the start, the hello decides whether this is a rejoin
            if (Players.Count >= MaxPlayers)
            {
                nm.DisconnectClient(id);
                return;
            }
            Players.Add(new LobbyPlayer { ClientId = id, Name = "Player " + (Players.Count + 1), Token = FreeToken() });
            BroadcastLobby();
        }

        void OnClientDisconnected(ulong id)
        {
            if (!IsHost)
            {
                if (id == nm.LocalClientId || id == NetworkManager.ServerClientId) Disconnected?.Invoke("Lost connection to the host.");
                return;
            }
            if (!Started)
            {
                if (Players.RemoveAll(p => p.ClientId == id) > 0) BroadcastLobby();
            }
            else if (Info.Seats.TryGetValue(id, out int seat))
            {
                // Keep the seat for a rejoin; just mark it offline.
                Info.Seats.Remove(id);
                SeatConnected[seat] = Info.Seats.ContainsValue(seat);
                BroadcastPresence();
            }
            ReleaseSessionSlot(id);
        }

        /// <summary>Frees the dropped player's place in the session so the same person can join again.</summary>
        async void ReleaseSessionSlot(ulong client)
        {
            if (!authIds.TryGetValue(client, out string playerId) || session == null) return;
            authIds.Remove(client);
            // The same person may already be back on a new connection (the old one timed out after they rejoined).
            if (authIds.ContainsValue(playerId)) return;
            try
            {
                await session.AsHost().RemovePlayerAsync(playerId);
            }
            catch (Exception e)
            {
                Debug.Log("Session slot already released: " + e.Message);
            }
        }

        // ---- hello, lobby and rejoin ----

        void SendHello()
        {
            string key = PlayerPrefs.GetString(RejoinCodeKey, "") == JoinCode ? PlayerPrefs.GetString(RejoinSeatKey, "") : "";
            SendToServer(MsgHello, JsonConvert.SerializeObject(new Hello { Name = pendingName, Key = key, PlayerId = AuthenticationService.Instance.PlayerId }));
        }

        void OnHello(ulong sender, string json)
        {
            if (!IsHost) return;
            var hello = JsonConvert.DeserializeObject<Hello>(json);
            if (!string.IsNullOrEmpty(hello.PlayerId)) authIds[sender] = hello.PlayerId;
            if (!Started)
            {
                ApplyProfile(sender, new Profile { Name = hello.Name });
                return;
            }

            int seat = FindRejoinSeat(hello);
            if (seat < 0)
            {
                Send(MsgError, "That game has already started and has no empty seat for you.", new[] { sender });
                nm.DisconnectClient(sender);
                return;
            }
            // A connection that dropped without the host noticing yet still holds the seat: let it go.
            foreach (ulong stale in Info.Seats.Where(s => s.Value == seat).Select(s => s.Key).ToList())
            {
                Info.Seats.Remove(stale);
                if (nm.ConnectedClientsIds.Contains(stale)) nm.DisconnectClient(stale);
            }
            Info.Seats[sender] = seat;
            SeatConnected[seat] = true;
            Info.Rejoin = true;
            Send(MsgStart, JsonConvert.SerializeObject(Info), new[] { sender });
            Info.Rejoin = false;
            SendKey(sender, seat);
            Send(MsgPause, JsonConvert.SerializeObject(new PauseState { Paused = Paused, By = PausedBy }), new[] { sender });
            PlayerRejoined?.Invoke(sender);
            BroadcastPresence();
        }

        /// <summary>
        /// The seat for a returning player: their rejoin key's seat (even while the host still thinks their old
        /// connection is alive, which lasts a while after a crash), then an offline seat with their name, then the only offline seat.
        /// </summary>
        int FindRejoinSeat(Hello hello)
        {
            int hostSeat = SeatOf(nm.LocalClientId);
            if (!string.IsNullOrEmpty(hello.Key))
                for (int s = 0; s < seatKeys.Length; s++)
                    if (s != hostSeat && seatKeys[s] == hello.Key) return s;
            var empty = Enumerable.Range(0, SeatConnected.Length).Where(s => !SeatConnected[s] && s != hostSeat).ToList();
            foreach (int s in empty)
                if (string.Equals(Info.Names[s], (hello.Name ?? "").Trim(), StringComparison.OrdinalIgnoreCase)) return s;
            return empty.Count == 1 ? empty[0] : -1;
        }

        int SeatOf(ulong client) => Info != null && Info.Seats.TryGetValue(client, out int seat) ? seat : -1;

        /// <summary>Changes this player's name, and token if it is free (-1 keeps the current one).</summary>
        public void SetProfile(string name, int token)
        {
            if (IsHost) ApplyProfile(nm.LocalClientId, new Profile { Name = name, Token = token });
            else SendToServer(MsgProfile, JsonConvert.SerializeObject(new Profile { Name = name, Token = token }));
        }

        void OnProfile(ulong sender, string json)
        {
            if (IsHost) ApplyProfile(sender, JsonConvert.DeserializeObject<Profile>(json));
        }

        void ApplyProfile(ulong client, Profile profile)
        {
            var player = Players.FirstOrDefault(p => p.ClientId == client);
            if (player == null || Started) return;
            int seat = Players.IndexOf(player) + 1;
            if (!string.IsNullOrWhiteSpace(profile.Name)) player.Name = CleanName(profile.Name, seat);
            if (profile.Token >= 0 && profile.Token < HotSeatGame.TokenCount && Players.All(p => p == player || p.Token != profile.Token))
                player.Token = profile.Token;
            BroadcastLobby();
        }

        void OnLobby(string json)
        {
            if (IsHost) return;
            var lobby = JsonConvert.DeserializeObject<LobbyState>(json);
            Players.Clear();
            Players.AddRange(lobby.Players);
            HouseRules = lobby.HouseRules ?? new HouseRules();
        }

        void BroadcastLobby() => SendToRemotes(MsgLobby, JsonConvert.SerializeObject(new LobbyState { Players = Players, HouseRules = HouseRules }));

        /// <summary>Host only, before the start: changes the house rules and shows them to everyone in the lobby.</summary>
        public void SetHouseRules(HouseRules rules)
        {
            if (!IsHost || Started) return;
            HouseRules = rules.Clone();
            BroadcastLobby();
        }

        void OnKey(string json)
        {
            var key = JsonConvert.DeserializeObject<SeatKey>(json);
            PlayerPrefs.SetString(RejoinCodeKey, key.Code);
            PlayerPrefs.SetString(RejoinSeatKey, key.Key);
            PlayerPrefs.Save();
        }

        /// <summary>Forgets the saved rejoin key, for when a game has finished.</summary>
        public static void ForgetRejoin()
        {
            PlayerPrefs.DeleteKey(RejoinCodeKey);
            PlayerPrefs.DeleteKey(RejoinSeatKey);
            PlayerPrefs.Save();
        }

        /// <summary>Gives a client the private key that gets them their seat back if they drop.</summary>
        void SendKey(ulong client, int seat) =>
            Send(MsgKey, JsonConvert.SerializeObject(new SeatKey { Code = JoinCode, Key = seatKeys[seat] }), new[] { client });

        /// <summary>The first token nobody in the lobby has yet.</summary>
        int FreeToken()
        {
            for (int t = 0; t < HotSeatGame.TokenCount; t++)
                if (Players.All(p => p.Token != t)) return t;
            return 0;
        }

        static string CleanName(string name, int seat)
        {
            name = (name ?? "").Trim();
            if (name.Length > 16) name = name.Substring(0, 16);
            return name.Length == 0 ? "Player " + seat : name;
        }

        // ---- game ----

        /// <summary>Host only: seats everyone in lobby order, hands out rejoin keys and tells all players the game is starting.</summary>
        public bool StartGame()
        {
            if (!IsHost || Started || Players.Count < 2) return false;
            Started = true;
            Info = new StartInfo { HouseRules = HouseRules.Clone() };
            seatKeys = new string[Players.Count];
            SeatConnected = new bool[Players.Count];
            for (int i = 0; i < Players.Count; i++)
            {
                Info.Names.Add(Players[i].Name);
                Info.Tokens.Add(Players[i].Token);
                Info.Seats[Players[i].ClientId] = i;
                seatKeys[i] = Guid.NewGuid().ToString("N");
                SeatConnected[i] = true;
            }
            SendToRemotes(MsgStart, JsonConvert.SerializeObject(Info));
            for (int i = 0; i < Players.Count; i++)
                if (Players[i].ClientId != nm.LocalClientId) SendKey(Players[i].ClientId, i);
            BroadcastPresence();
            GameStarted?.Invoke(Info);
            return true;
        }

        void OnStart(string json)
        {
            // A second start (a repeated hello) would put a second game on this screen.
            if (IsHost || Started) return;
            Started = true;
            Info = JsonConvert.DeserializeObject<StartInfo>(json);
            SeatConnected ??= Enumerable.Repeat(true, Info.Names.Count).ToArray();
            GameStarted?.Invoke(Info);
        }

        void BroadcastPresence() => SendToRemotes(MsgPresence, JsonConvert.SerializeObject(SeatConnected));

        void OnPresence(string json)
        {
            if (!IsHost) SeatConnected = JsonConvert.DeserializeObject<bool[]>(json);
        }

        public void SendAction(GameAction action) => SendToServer(MsgAction, JsonConvert.SerializeObject(action));

        void OnAction(ulong sender, string json)
        {
            if (IsHost && Info != null && Info.Seats.TryGetValue(sender, out int seat)) ActionReceived?.Invoke(seat, json);
        }

        /// <summary>Host only: sends the full state and the events that led to it to every other player.</summary>
        /// <param name="withLog">True for the update that starts the board, so clients get the log (turn order rolls).</param>
        public void BroadcastUpdate(GameState state, List<GameEvent> events, bool withLog = false) =>
            SendToRemotes(MsgUpdate, UpdateJson(state, events, withLog));

        /// <summary>Host only: sends the full state, log included, to one player (a rejoin), with no events to replay.</summary>
        public void SendStateTo(ulong client, GameState state) => Send(MsgUpdate, UpdateJson(state, null, true), new[] { client });

        static string UpdateJson(GameState state, List<GameEvent> events, bool withLog) =>
            JsonConvert.SerializeObject(new StateUpdate
            {
                State = new JRaw(withLog ? JsonConvert.SerializeObject(state) : JsonConvert.SerializeObject(state, WithoutLog)),
                Events = new JRaw(JsonConvert.SerializeObject(events ?? new List<GameEvent>())),
            });

        void OnUpdate(string json)
        {
            if (IsHost) return;
            var update = JsonConvert.DeserializeObject<StateUpdate>(json);
            UpdateReceived?.Invoke(update.State.ToString(Formatting.None), update.Events.ToString(Formatting.None));
        }

        /// <summary>Host only: tells one player why their action was rejected.</summary>
        public void SendError(int seat, string text)
        {
            foreach (var pair in Info.Seats.Where(s => s.Value == seat && s.Key != nm.LocalClientId))
                Send(MsgError, text, new[] { pair.Key });
        }

        // ---- pause ----

        /// <summary>Pauses or resumes the whole table. Clients ask the host, which tells everyone.</summary>
        public void RequestPause(bool paused, string by)
        {
            var json = JsonConvert.SerializeObject(new PauseState { Paused = paused, By = by });
            if (IsHost) OnPause(json);
            else SendToServer(MsgPause, json);
        }

        void OnPause(string json)
        {
            var state = JsonConvert.DeserializeObject<PauseState>(json);
            Paused = state.Paused;
            PausedBy = state.By;
            if (IsHost) SendToRemotes(MsgPause, json);
        }

        // ---- transport ----

        static string Read(FastBufferReader reader)
        {
            reader.ReadValueSafe(out string text);
            return text;
        }

        void SendToServer(string message, string payload)
        {
            if (nm == null || !nm.IsConnectedClient) return;
            var writer = new FastBufferWriter(1024, Allocator.Temp, 8 * 1024 * 1024);
            using (writer)
            {
                writer.WriteValueSafe(payload);
                nm.CustomMessagingManager.SendNamedMessage(message, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableFragmentedSequenced);
            }
        }

        void SendToRemotes(string message, string payload)
        {
            if (nm == null || !nm.IsServer) return;
            Send(message, payload, nm.ConnectedClientsIds.Where(id => id != nm.LocalClientId).ToList());
        }

        void Send(string message, string payload, IReadOnlyList<ulong> targets)
        {
            if (targets.Count == 0 || nm == null || !nm.IsListening) return;
            var writer = new FastBufferWriter(1024, Allocator.Temp, 8 * 1024 * 1024);
            using (writer)
            {
                writer.WriteValueSafe(payload);
                nm.CustomMessagingManager.SendNamedMessage(message, targets, writer, NetworkDelivery.ReliableFragmentedSequenced);
            }
        }
    }
}
