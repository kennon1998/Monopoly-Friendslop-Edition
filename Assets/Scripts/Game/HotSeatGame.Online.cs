using System.Collections.Generic;
using Monopoly.Core;
using Newtonsoft.Json;
using UnityEngine;
using static Monopoly.Game.Gui;

namespace Monopoly.Game
{
    /// <summary>
    /// Online games. The host runs the engine exactly like the hot-seat game and sends the full state plus the events
    /// after every change; clients keep a mirror engine whose state is replaced by each update and play the same
    /// events, so animations match. Each screen only controls its own seat.
    /// </summary>
    public sealed partial class HotSeatGame
    {
        static readonly JsonSerializerSettings ReplaceLists = new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace };
        string netProblem;
        /// <summary>This screen got back into a game already under way, so it skips the turn order rolls and intro.</summary>
        bool rejoined;

        /// <summary>Called by the main menu when the lobby's host starts the game.</summary>
        public void BeginOnline(NetSession session, NetSession.StartInfo info)
        {
            net = session;
            localPlayer = info.Seats.TryGetValue(session.LocalClientId, out int seat) ? seat : -1;
            manageFor = Mathf.Max(0, localPlayer);
            rejoined = info.Rejoin;
            net.ErrorReceived += Toast;
            net.Disconnected += message => netProblem = message;

            if (net.IsHost)
            {
                net.ActionReceived += OnNetAction;
                net.PlayerRejoined += client => { if (engine != null) net.SendStateTo(client, S); };
                var rng = new SystemRandom();
                engine = GameEngine.NewGame(data, info.Names, rng, rng, info.HouseRules ?? houseRules);
                for (int i = 0; i < info.Tokens.Count; i++) S.Players[i].Token = info.Tokens[i];
                StartBoard();
                net.BroadcastUpdate(S, new List<GameEvent>(), withLog: true);
            }
            else net.UpdateReceived += OnNetUpdate;
        }

        void StartBoard()
        {
            view = gameObject.AddComponent<BoardView>();
            view.Init(engine);
            showProperties = showTrade = false;
            lastLogCount = 0;
            rollCharge = 0f;
            BeginFlow();
            // Rejoining a game already under way skips the turn order intro.
            // (TurnNumber only counts up when the first turn ends, so a rejoin during it needs the flag.)
            if (S.TurnNumber > 1 || rejoined) introActive = false;
        }

        /// <summary>Is this seat's player currently connected? Always true in hot seat.</summary>
        bool Online(int player) => net == null || net.SeatConnected == null || player >= net.SeatConnected.Length || net.SeatConnected[player];

        /// <summary>After a dropped connection: back to the menu, which joins the same game again with the saved key.</summary>
        void RejoinAfterDrop()
        {
            Time.timeScale = 1f;
            Leave(Rejoin);
        }

        /// <summary>Host: a player sent an action from their seat.</summary>
        void OnNetAction(int seat, string json)
        {
            if (engine == null) return;
            var action = JsonConvert.DeserializeObject<GameAction>(json);
            string error = HostApply(seat, action);
            if (error != null) net.SendError(seat, error);
        }

        /// <summary>Client: the host's new state and the events that produced it.</summary>
        void OnNetUpdate(string stateJson, string eventsJson)
        {
            if (engine == null)
            {
                var state = JsonConvert.DeserializeObject<GameState>(stateJson);
                // The mirror engine never applies actions; it is there for the views and rule helpers to read.
                var rng = new SystemRandom();
                engine = new GameEngine(data, state, rng, rng);
                StartBoard();
                return;
            }
            JsonConvert.PopulateObject(stateJson, engine.State, ReplaceLists);
            view.Play(JsonConvert.DeserializeObject<List<GameEvent>>(eventsJson));
        }

        void DrawWaitingForHost()
        {
            var r = DialogRect(460f, 220f);
            DialogFrame(r, -1, "Starting game");
            string dots = new string('.', 1 + (int)(Time.time * 2f) % 3);
            GUI.Label(new Rect(r.x, r.y + 70f, r.width, 60f), netProblem ?? "Waiting for the host" + dots, Style(label, align: TextAnchor.MiddleCenter));
            if (StripButtons(r, "Leave") == 0) Do(ExitToMenu);
        }

        /// <summary>Online: someone else is deciding. A small strip above the player cards says who.</summary>
        void DrawWaiting(int player)
        {
            var r = new Rect(W / 2f - 230f, CardsTop - 66f, 460f, 52f);
            Fill(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), new Color(1f, 1f, 1f, 0.3f), 12f);
            Fill(r, PanelBody, 10f);
            TokenIcon(new Rect(r.x + 6f, r.y + 2f, 48f, 48f), player);
            string dots = new string('.', 1 + (int)(Time.realtimeSinceStartup * 2f) % 3);
            string text = Online(player) ? $"Waiting for {S.Player(player).Name}{dots}" : $"Waiting for {S.Player(player).Name} to reconnect{dots}";
            GUI.Label(new Rect(r.x + 60f, r.y, r.width - 70f, r.height), text, Style(label, 20, TextAnchor.MiddleLeft));
        }

        /// <summary>Online: a disconnect ends the game with a message and a way back to the menu.</summary>
        void DrawConnectionLost()
        {
            var r = DialogRect(500f, 260f);
            DialogFrame(r, -1, "Connection lost");
            GUI.Label(new Rect(r.x + 20f, r.y + 64f, r.width - 40f, 110f),
                netProblem + "\n\nYour seat is kept. Rejoin to pick up where you left off.", Style(label, align: TextAnchor.MiddleCenter));
            switch (StripButtons(r, "Rejoin", "Main Menu"))
            {
                case 0: Do(RejoinAfterDrop); break;
                case 1: Do(ExitToMenu); break;
            }
        }
    }
}
