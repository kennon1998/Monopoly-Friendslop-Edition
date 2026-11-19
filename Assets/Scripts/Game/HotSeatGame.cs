using System;
using System.Collections.Generic;
using System.Linq;
using Monopoly.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using static Monopoly.Game.Gui;
using EventType = UnityEngine.EventType;

namespace Monopoly.Game
{
    /// <summary>
    /// First playable: every player shares this screen. Runs the engine locally (as the host would) and draws a
    /// Monopoly Plus style interface with IMGUI: player cards along the bottom with owned-property grids, green
    /// dialogs for each decision, hold-to-roll, and deed cards for buying, auctions and rent.
    /// Button clicks are deferred to the end of OnGUI so state never changes in the middle of a layout pass.
    /// </summary>
    public sealed partial class HotSeatGame : MonoBehaviour
    {
        const float ChargeTime = 0.75f;
        /// <summary>The classic pewter pieces; <see cref="TokenStudio.Make"/> builds them in this order.</summary>
        static readonly string[] TokenNames = { "Top Hat", "Thimble", "Iron", "Wheelbarrow", "Race Car", "Scottie Dog", "Battleship", "Boot", "Billy", "The Doorman", "Viscous", "Cat" };
        public const int TokenCount = 12;
        public static string TokenName(int token) => token >= 0 && token < TokenNames.Length ? TokenNames[token] : "Token";
        /// <summary>Columns of the owned-property grid on each player card, in board order.</summary>
        static readonly string[] GridGroups = { "Brown", "LightBlue", "Pink", "Orange", "Red", "Yellow", "Green", "DarkBlue", "Railroad", "Utility" };


        GameData data;
        GameEngine engine;
        BoardView view;
        GameState S => engine.State;

        int playerCount = 4;
        readonly string[] names = { "Player 1", "Player 2", "Player 3", "Player 4", "Player 5", "Player 6" };
        /// <summary>Each seat's piece on the setup screen (click the name to cycle through the free ones).</summary>
        readonly int[] seatTokens = { 0, 1, 2, 3, 4, 5 };

        /// <summary>Online session, or null for the hot-seat test.</summary>
        NetSession net;
        /// <summary>The seat this screen controls online; -1 in hot seat, where every seat is yours.</summary>
        int localPlayer = -1;
        /// <summary>Called when the player leaves the game for the main menu.</summary>
        public Action Exit;
        /// <summary>Called when a disconnected player chooses to rejoin the same online game.</summary>
        public Action Rejoin;

        bool Mine(int player) => localPlayer < 0 || player == localPlayer;

        Action pending;
        string toast;
        float toastUntil;

        float rollCharge;
        bool spaceHolding, mouseHolding, wasHolding;

        bool showProperties, showTrade, showLog = true;
        /// <summary>Enter was pressed: the next dialog strip drawn presses its first button.</summary>
        bool confirmKey;
        /// <summary>A dialog was drawn this GUI pass, so the board behind it is dimmed.</summary>
        bool wantDim;
        /// <summary>How dark the board is behind dialogs right now; eases toward <see cref="DialogDim"/> or 0.</summary>
        float dim;
        const float DialogDim = 0.38f;
        int manageFor;
        Vector2 logScroll;
        /// <summary>The color set shown in the property manager (Q / E), and the lot within it (arrows or the tabs).</summary>
        int setCursor, propCursor;
        /// <summary>The player being asked "Are you sure?" about declaring bankruptcy, or -1.</summary>
        int confirmBankrupt = -1;
        /// <summary>R / F pressed while managing properties: press the red / green button on the next GUI pass.</summary>
        bool redKey, greenKey;
        /// <summary>The deed whose purchase card is showing, and when it popped up (for the pop-in animation).</summary>
        int popDeed = -1;
        float popStart;
        int lastLogCount;

        int tradeFrom, tradeTo = -1;
        /// <summary>The id of the offer the trade window is answering with a counter-offer; 0 for a fresh trade.</summary>
        int counterOf;
        readonly HashSet<int> giveDeeds = new HashSet<int>(), getDeeds = new HashSet<int>();
        int giveCash, getCash;
        bool giveJailCard, getJailCard;

        GUIStyle label, bold, small, header, big, money, button, stripButton, field, centered, dialogTitle,
            deedTiny, deedName, deedRow, deedRowRight, cardTitle, cardText, keyPill, promptText, iconText;
        float W, H;

        void Awake()
        {
            string Text(string file) => Resources.Load<TextAsset>("GameData/" + file).text;
            data = GameData.Load(Text("board"), Text("deeds"), Text("chance"), Text("community_chest"), Text("rules"));
            houseRules = data.Rules.HouseRules.Clone();
        }

        /// <summary>Nothing playing or queued, no side screen open, and it's this screen's player's turn.</summary>
        bool Settled => engine != null && view != null && !view.Busy
                        && S.Auction == null && S.Debts.Count == 0 && S.MortgageTransfers.Count == 0
                        && !showProperties && !showTrade && Mine(S.CurrentPlayer);

        bool CanRoll => Settled && !introActive && !MenuUp
                        && (S.Phase == TurnPhase.PreRoll || (S.Phase == TurnPhase.PostRoll && S.CanRollAgain));

        void Update()
        {
            if (view == null) return;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (engine != null && UpdateRoam(kb)) return;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && confirmBankrupt >= 0 && !showProperties) confirmBankrupt = -1;
            else if (kb != null && kb.escapeKey.wasPressedThisFrame && !showProperties && !showTrade && engine != null) OnEscape();
            // Enter presses a dialog's first button, like the confirm button on a controller (the intro uses it itself).
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) && !introActive) confirmKey = true;
            UpdatePause();
            UpdateFlow();
            if (kb != null && !view.Busy && !MenuUp && !introActive && netProblem == null && S.Phase != TurnPhase.GameOver)
            {
                int me = localPlayer >= 0 ? localPlayer : S.CurrentPlayer;
                if (kb.pKey.wasPressedThisFrame)
                {
                    if (showProperties) CloseProperties();
                    else OpenProperties(me);
                }
                if (kb.tKey.wasPressedThisFrame && !S.Player(me).Bankrupt)
                {
                    if (showTrade) showTrade = false;
                    else OpenTrade(me);
                }
            }
            view.Speed = (kb != null && (kb.leftShiftKey.isPressed || kb.fKey.isPressed) ? 4f : 1f) * GameSettings.AnimationSpeed;
            if (kb != null && kb.spaceKey.wasPressedThisFrame && view.Busy) view.SkipAll();
            if (kb != null && kb.tabKey.wasPressedThisFrame && !view.Busy) view.ToggleOverview();
            if (kb != null && kb.lKey.wasPressedThisFrame) showLog = !showLog;
            if (kb != null && kb.kKey.wasPressedThisFrame && !flyover) view.CycleFunCamera();
            if (!Buying) popDeed = -1;
            if (showProperties && confirmBankrupt >= 0 && kb != null && kb.escapeKey.wasPressedThisFrame) confirmBankrupt = -1;
            else if ((showProperties || Buying) && kb != null && !view.Busy && confirmBankrupt < 0)
            {
                if (kb.rKey.wasPressedThisFrame) redKey = true;
                if (kb.fKey.wasPressedThisFrame) greenKey = true;
                if (showProperties)
                {
                    if (kb.qKey.wasPressedThisFrame) StepSet(-1);
                    if (kb.eKey.wasPressedThisFrame) StepSet(1);
                    if (kb.leftArrowKey.wasPressedThisFrame) StepInSet(-1);
                    if (kb.rightArrowKey.wasPressedThisFrame) StepInSet(1);
                    if (kb.escapeKey.wasPressedThisFrame) CloseProperties();
                }
            }

            // Hold to roll: fill the meter, release when full to throw. Releasing early cancels. The same hold throws
            // the dice for turn order at the start of a game.
            bool forOrder = CanRollForOrder;
            bool canRoll = CanRoll || forOrder;
            if (kb != null && kb.spaceKey.wasPressedThisFrame && canRoll) spaceHolding = true;
            bool held = canRoll && ((spaceHolding && kb != null && kb.spaceKey.isPressed)
                                    || (mouseHolding && mouse != null && mouse.leftButton.isPressed));
            if (held) rollCharge = Mathf.Min(1f, rollCharge + Time.deltaTime / ChargeTime);
            else if (wasHolding && rollCharge >= 1f && canRoll)
            {
                rollCharge = 0f;
                if (forOrder) ThrowOrderRoll();
                else Act(S.CurrentPlayer, GameAction.Of(ActionType.Roll));
            }
            else rollCharge = Mathf.Max(0f, rollCharge - Time.deltaTime * 2.5f);
            wasHolding = held;
            if (kb == null || !kb.spaceKey.isPressed) spaceHolding = false;
            if (mouse == null || !mouse.leftButton.isPressed) mouseHolding = false;

            view.ShowReach = !RollingForOrder;
            view.SetRollCharge(RollingForOrder ? OrderRoller : S.CurrentPlayer, rollCharge);
        }

        void StartGame()
        {
            var list = names.Take(playerCount)
                .Select((n, i) => string.IsNullOrWhiteSpace(n) ? "Player " + (i + 1) : n.Trim()).ToList();
            var rng = new SystemRandom();
            engine = GameEngine.NewGame(data, list, rng, rng, houseRules);
            for (int i = 0; i < playerCount; i++) engine.State.Players[i].Token = seatTokens[i];
            StartBoard();
        }

        /// <summary>Gives a seat the next piece that no other seat holds.</summary>
        void NextSeatToken(int seat)
        {
            for (int step = 1; step < TokenCount; step++)
            {
                int t = (seatTokens[seat] + step) % TokenCount;
                if (System.Array.IndexOf(seatTokens, t) < 0)
                {
                    seatTokens[seat] = t;
                    return;
                }
            }
        }

        /// <summary>After a game: the hot-seat test goes back to its setup screen, an online game back to the main menu.</summary>
        void EndGame()
        {
            if (net != null)
            {
                ExitToMenu();
                return;
            }
            TearDownBoard();
        }

        void TearDownBoard()
        {
            if (view != null)
            {
                StopRoam();
                view.Teardown();
                Destroy(view);
            }
            view = null;
            engine = null;
        }

        /// <summary>Leaves the game (and the online session) and hands control back to the main menu.</summary>
        void ExitToMenu()
        {
            if (net != null && engine != null && S.Phase == TurnPhase.GameOver) NetSession.ForgetRejoin();
            Leave(Exit);
        }

        /// <summary>Tears down the board, leaves any online session, then hands control to <paramref name="then"/>.</summary>
        void Leave(Action then)
        {
            TearDownBoard();
            if (net != null) net.Leave();
            net = null;
            then?.Invoke();
            Destroy(this);
        }

        /// <summary>Runs after the current OnGUI pass.</summary>
        void Do(Action action) => pending = action;

        /// <summary>
        /// Performs a player action. Hot seat and the online host run it through the engine (the host then sends the
        /// result to everyone); an online client sends it to the host and waits for the update.
        /// </summary>
        bool Act(int player, GameAction action)
        {
            if (net != null && !net.IsHost)
            {
                net.SendAction(action);
                return true;
            }
            string error = HostApply(player, action);
            if (error == null) return true;
            Toast(error);
            return false;
        }

        /// <summary>Applies an action on the authoritative engine and publishes the result; returns the rejection reason, if any.</summary>
        string HostApply(int player, GameAction action)
        {
            var result = engine.Apply(player, action);
            if (!result.Ok) return result.Error;
            Publish(result.Events);
            return null;
        }

        /// <summary>Plays the events here and, online, sends the new state and events to the other players.</summary>
        void Publish(List<GameEvent> events)
        {
            if (net != null) net.BroadcastUpdate(S, events);
            view.Play(events);
        }

        void Toast(string text)
        {
            toast = text;
            toastUntil = Time.time + 4f;
        }

        // ---- GUI ----

        void OnGUI()
        {
            EnsureStyles();
            W = BeginScaled();
            H = RefHeight;

            // While a dialog is open the board behind it is dimmed (fading in and out), so the panel and its white text stand out.
            if (dim > 0.005f) Fill(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, dim));
            if (Event.current.type == EventType.Layout) wantDim = false;

            if (engine == null)
            {
                if (net != null) DrawWaitingForHost();
                else DrawSetup();
            }
            else if (Roaming) DrawRoam();
            else
            {
                // Property management and the purchase card have a tip banner across the top, so the log and toolbar step aside.
                bool paused = MenuUp;
                bool banner = showProperties || Buying;
                if (showLog && !banner) DrawLog();
                DrawFunCameraLabel();
                if (!paused) DrawPromptBar();
                DrawPlayerCards();
                DrawMoneyFlights();
                if (!paused) DrawTrades();
                if (!paused && RollingForOrder) DrawOrderPanel();

                bool idle = !view.Busy;
                GUI.enabled = idle;
                // While paused nothing under the pause menu is drawn as clickable.
                if (!paused)
                {
                    if (confirmBankrupt >= 0)
                    {
                        if (idle) DrawBankruptConfirm();
                    }
                    // The property panel stays up through the short build / mortgage animations (its buttons wait).
                    else if (showProperties && S.Phase != TurnPhase.GameOver) DrawManage();
                    else if (idle)
                    {
                        if (netProblem != null) DrawConnectionLost();
                        else if (S.Phase == TurnPhase.GameOver) DrawResults();
                        else if (introActive) DrawIntro();
                        else if (showTrade) DrawTradeWindow();
                        else DrawDecision();
                    }
                }
                GUI.enabled = true;

                if (!paused)
                {
                    if (view.ShownCard != null) DrawCard();
                    else if (view.ShownNotice != null) DrawNotice(view.ShownNotice);
                }
                if (view.Busy) DrawSkipHint();
                DrawToast();
                if (paused) DrawPauseMenu();
            }

            if (Event.current.type == EventType.Repaint)
            {
                dim = Mathf.MoveTowards(dim, wantDim ? DialogDim : 0f, Time.unscaledDeltaTime * 2.5f);
                confirmKey = false;
            }
            if (pending != null && Event.current.type != EventType.Layout)
            {
                var a = pending;
                pending = null;
                a();
            }
        }

        /// <summary>The dialog for whatever decision the game is waiting on.</summary>
        void DrawDecision()
        {
            // Online, only the player the game is waiting on gets the dialog; everyone can bid in an auction.
            int acting = S.Debts.Count > 0 ? S.Debts[0].Debtor : S.MortgageTransfers.Count > 0 ? S.MortgageTransfers[0].Player : S.CurrentPlayer;
            if (S.Auction == null && !Mine(acting)) DrawWaiting(acting);
            else if (S.Debts.Count > 0) DrawDebt();
            else if (S.MortgageTransfers.Count > 0) DrawMortgageTransfer();
            else if (S.Auction != null) DrawAuction();
            else if (S.Phase == TurnPhase.AwaitingBuyDecision) DrawBuy();
            else if (S.Phase == TurnPhase.PreRoll || S.CanRollAgain) DrawRoll();
            else DrawEndTurn();
        }

        // ---- setup ----

        void DrawSetup()
        {
            var r = new Rect(W / 2f - 300f, H / 2f - 390f, 600f, 780f);
            DialogFrame(r, -1, "Friendslop Monopoly");
            GUILayout.BeginArea(new Rect(r.x + 28f, r.y + 70f, r.width - 56f, r.height - 140f));
            GUILayout.Label("Hot seat: everyone plays on this screen.", label);
            GUILayout.Space(12f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Players", bold, GUILayout.Width(90f));
            for (int n = 2; n <= 6; n++)
            {
                int count = n;
                if (GUILayout.Toggle(playerCount == n, n.ToString(), button, GUILayout.Width(52f), GUILayout.Height(34f)) && playerCount != n)
                    Do(() => playerCount = count);
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(10f);
            for (int i = 0; i < playerCount; i++)
            {
                GUILayout.BeginHorizontal();
                Swatch(GUILayoutUtility.GetRect(22f, 30f, GUILayout.Width(22f)), BoardView.PlayerColors[i]);
                GUILayout.Space(8f);
                names[i] = GUILayout.TextField(names[i], 16, field, GUILayout.Width(240f), GUILayout.Height(30f));
                GUILayout.Space(10f);
                int seat = i;
                if (GUILayout.Button(TokenNames[seatTokens[i]] + "  >", small)) Do(() => NextSeatToken(seat));
                GUILayout.EndHorizontal();
            }
            GUILayout.Space(14f);
            DrawHouseRuleToggles();
            GUILayout.FlexibleSpace();
            GUILayout.Label("Hold Space to roll. Tab: whole board. Right drag: orbit. Scroll: zoom. L: log.", small);
            GUILayout.EndArea();
            switch (StripButtons(r, "Main Menu", "Start Game"))
            {
                case 0: Do(ExitToMenu); break;
                case 1: Do(StartGame); break;
            }
        }

        // ---- player cards ----

        const float CardWidth = 212f, ActiveCardWidth = 252f, CardHeight = 136f, ActiveCardHeight = 196f, DiceStrip = 42f;

        /// <summary>Top edge of the player cards (the active one is tallest); prompts and strips above them sit here.</summary>
        float CardsTop => H - ActiveCardHeight - 6f;

        void DrawPlayerCards()
        {
            var order = S.TurnOrder;
            const float gap = 10f;
            float total = order.Count * (CardWidth + gap) - gap + (order.Contains(S.CurrentPlayer) ? ActiveCardWidth - CardWidth : 0f);
            float x = W / 2f - total / 2f;
            int hovered = -1;
            var mouse = Event.current.mousePosition;
            foreach (int id in order)
            {
                bool active = id == S.CurrentPlayer && S.Phase != TurnPhase.GameOver;
                float w = active ? ActiveCardWidth : CardWidth, h = active ? ActiveCardHeight : CardHeight;
                var r = new Rect(x, H - h - 6f, w, h);
                DrawPlayerCard(r, id, active);
                if (r.Contains(mouse) && !S.Player(id).Bankrupt) hovered = id;
                x += w + gap;
            }
            // Hovering a card's property grid blows it up into mini deed cards; anywhere else on the card shows
            // that player's cash as a hand of Monopoly money.
            if (hovered >= 0)
            {
                if (gridRects.TryGetValue(hovered, out var grid) && grid.Contains(mouse)) DrawOwnedProperties(cardRects[hovered], hovered);
                else DrawHand(cardRects[hovered], hovered);
            }
        }

        /// <summary>
        /// A Monopoly Plus player card: frosted rim, a header in the player's color with token and name, a darker cash
        /// row with the money in gold, and the owned-property grid on a dark panel. The active player's card is taller,
        /// with the dice in a dark strip on top.
        /// </summary>
        void DrawPlayerCard(Rect r, int id, bool active)
        {
            var p = S.Player(id);
            var color = BoardView.PlayerColors[id];
            if (p.Bankrupt) color = Color.Lerp(color, Color.gray, 0.7f);
            cardRects[id] = r;

            Shadow(r, 8f, 6f, 4f);
            GlassRim(r, 8f, active ? 5f : 3f);
            float y = r.y;
            if (active)
            {
                TopRounded(new Rect(r.x, y, r.width, DiceStrip), new Color(0.11f, 0.33f, 0.22f), new Color(0.05f, 0.19f, 0.12f), 8f);
                float shake = rollCharge > 0f ? Mathf.Sin(Time.time * 50f) * 18f * rollCharge : 0f;
                DrawDie(new Rect(r.center.x - 38f, y + 7f, 28f, 28f), Mathf.Max(1, S.LastDice[0]), -6f + shake);
                DrawDie(new Rect(r.center.x + 10f, y + 7f, 28f, 28f), Mathf.Max(1, S.LastDice[1]), 8f - shake);
                y += DiceStrip;
            }

            var head = new Rect(r.x, y, r.width, 32f);
            var headTop = Color.Lerp(color, Color.white, 0.28f);
            if (active) Gradient(head, headTop, color);
            else TopRounded(head, headTop, color, 8f);
            Fill(new Rect(head.x, head.y, head.width, 1.5f), new Color(1f, 1f, 1f, 0.35f));
            TokenIcon(new Rect(r.x + 2f, y - 9f, 44f, 44f), id);
            ShadowLabel(new Rect(r.x + 46f, y, r.width - 50f, 32f), p.Name, Style(bold, active ? 19 : 17, TextAnchor.MiddleLeft));
            y += head.height;

            // The counter ticks toward the real cash; green while rising, red while falling.
            var cashRow = new Rect(r.x, y, r.width, active ? 40f : 32f);
            Gradient(cashRow, Color.Lerp(color, Color.black, 0.38f), Color.Lerp(color, Color.black, 0.55f));
            float shown = ShownCash(id);
            int direction = CashDirection(id);
            var cashColor = direction > 0 ? new Color(0.45f, 1f, 0.5f) : direction < 0 ? new Color(1f, 0.45f, 0.4f) : active ? Gold : Color.white;
            ShadowLabel(new Rect(r.x + 12f, y, r.width - 24f, cashRow.height), p.Bankrupt ? "Bankrupt" : Money(Mathf.RoundToInt(shown)),
                Style(money, active ? 30 : 22, TextAnchor.MiddleLeft, color: cashColor));
            if (!p.Bankrupt) BillStackIcon(new Vector2(cashRow.xMax - 26f, cashRow.center.y), active ? 1.15f : 0.95f);
            string tag = !Online(id) ? "OFFLINE" : p.InJail ? "IN JAIL" : p.JailCards.Count > 0 ? "JAIL FREE" : null;
            if (tag != null && !p.Bankrupt)
            {
                var tagStyle = Style(small, 11, TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
                float tw = tagStyle.CalcSize(new GUIContent(tag)).x + 14f;
                var pill = new Rect(cashRow.xMax - tw - 54f, cashRow.center.y - 10f, tw, 20f);
                Fill(pill, tag == "JAIL FREE" ? new Color(0.95f, 0.6f, 0.1f) : new Color(0.75f, 0.15f, 0.12f), 10f);
                GUI.Label(pill, tag, tagStyle);
            }
            y += cashRow.height;

            var body = new Rect(r.x, y, r.width, r.yMax - y);
            gridRects[id] = body;
            BottomRounded(body, new Color(0.10f, 0.12f, 0.14f, 0.94f), new Color(0.04f, 0.05f, 0.06f, 0.96f), 8f);
            float cell = active ? 14f : 11.5f, cellGap = 3f;
            float gridW = GridGroups.Length * (cell + cellGap) - cellGap;
            DrawPropertyGrid(new Vector2(r.center.x - gridW / 2f, y + 9f), id, cell, cellGap);
        }

        /// <summary>A gradient block whose top corners are rounded and bottom corners square.</summary>
        static void TopRounded(Rect r, Color top, Color bottom, float radius)
        {
            Gradient(r, top, bottom, radius);
            Gradient(new Rect(r.x, r.yMax - radius, r.width, radius), Color.Lerp(top, bottom, 1f - radius / r.height), bottom);
        }

        /// <summary>A gradient block whose bottom corners are rounded and top corners square.</summary>
        static void BottomRounded(Rect r, Color top, Color bottom, float radius)
        {
            Gradient(r, top, bottom, radius);
            Gradient(new Rect(r.x, r.y, r.width, radius), top, Color.Lerp(top, bottom, radius / r.height));
        }

        /// <summary>
        /// One column per color group (plus railroads and utilities): dark slots, lit in the group color when owned,
        /// with houses as a number and a hotel as a red block.
        /// </summary>
        /// <summary>The property-grid area of each player card (hovering it opens <see cref="DrawOwnedProperties"/>).</summary>
        readonly Dictionary<int, Rect> gridRects = new Dictionary<int, Rect>();

        const float MiniDeedW = 108f, MiniDeedH = 78f, MiniDeedGap = 8f;

        /// <summary>
        /// The hovered player's property grid blown up: a mini title deed for each property they own, one column per
        /// color group in board order, showing the name, buildings (or MORTGAGED) and the rent it charges right now.
        /// Complete color sets get a gold border.
        /// </summary>
        void DrawOwnedProperties(Rect card, int player)
        {
            var columns = new List<List<int>>();
            foreach (string group in GridGroups)
            {
                var owned = data.GroupMembers(group).Where(i => S.Deed(i).Owner == player).ToList();
                if (owned.Count > 0) columns.Add(owned);
            }

            const float pad = 14f, header = 34f;
            int rows = columns.Count == 0 ? 0 : columns.Max(c => c.Count);
            float w = Mathf.Max(260f, columns.Count * (MiniDeedW + MiniDeedGap) - MiniDeedGap + 2f * pad);
            float h = header + pad + Mathf.Max(30f, rows * (MiniDeedH + MiniDeedGap) - MiniDeedGap) + pad;
            var r = new Rect(Mathf.Clamp(card.center.x - w / 2f, 8f, W - w - 8f), Mathf.Max(8f, card.y - h - 14f), w, h);
            Shadow(r, 10f, 6f, 3f);
            GlassRim(r, 10f, 3f);
            Gradient(r, new Color(0.17f, 0.50f, 0.33f, 0.97f), new Color(0.08f, 0.32f, 0.20f, 0.97f), 10f);
            int count = columns.Sum(c => c.Count);
            ShadowLabel(new Rect(r.x, r.y + 6f, r.width, header - 6f),
                $"{S.Player(player).Name}'s properties  ·  {count} owned", Style(bold, 16, TextAnchor.MiddleCenter), 0.35f);

            if (count == 0)
            {
                GUI.Label(new Rect(r.x, r.y + header + 6f, r.width, 30f), "No properties yet", Style(label, 15, TextAnchor.MiddleCenter));
                return;
            }
            for (int c = 0; c < columns.Count; c++)
            for (int k = 0; k < columns[c].Count; k++)
                DrawMiniDeed(new Rect(r.x + pad + c * (MiniDeedW + MiniDeedGap), r.y + header + pad + k * (MiniDeedH + MiniDeedGap), MiniDeedW, MiniDeedH), columns[c][k]);
        }

        /// <summary>A small title deed: color bar with the name, buildings or MORTGAGED, and the current rent.</summary>
        void DrawMiniDeed(Rect r, int index)
        {
            var deed = data.Deed(index);
            var d = S.Deed(index);
            var ink = new Color(0.08f, 0.08f, 0.08f);
            bool fullSet = deed.Kind == SpaceType.Property && engine.OwnsWholeGroup(d.Owner, deed.Group);

            Fill(new Rect(r.x + 2f, r.y + 3f, r.width, r.height), new Color(0f, 0f, 0f, 0.3f), 5f);
            if (fullSet) Fill(Inset(r, -3f), Gold, 7f);
            Fill(r, new Color(0.99f, 0.99f, 0.97f), 4f);
            var inner = Inset(r, 3f);
            Outline(inner, ink, 1f);

            // Color bar with the name, white or black text depending on how dark the color is.
            var bar = new Rect(inner.x + 3f, inner.y + 3f, inner.width - 6f, 30f);
            var color = DeedColor(deed);
            Fill(bar, color);
            Outline(bar, ink, 1f);
            var text = color.r * 0.3f + color.g * 0.59f + color.b * 0.11f < 0.45f ? Color.white : ink;
            GUI.Label(Inset(bar, 1f), deed.Name.ToUpperInvariant(), Style(deedName, 10, TextAnchor.MiddleCenter, color: text, wrap: true));

            // Buildings: a row of green houses, or a red hotel.
            var middle = new Rect(inner.x + 4f, bar.yMax + 4f, inner.width - 8f, 16f);
            if (d.Buildings == 5) HouseIcon(new Rect(middle.center.x - 8f, middle.y, 16f, 16f), new Color(0.80f, 0.14f, 0.12f), null);
            else if (d.Buildings > 0)
            {
                float x0 = middle.center.x - d.Buildings * 9f;
                for (int n = 0; n < d.Buildings; n++) HouseIcon(new Rect(x0 + n * 18f, middle.y, 15f, 15f), new Color(0.20f, 0.62f, 0.26f), null);
            }

            GUI.Label(new Rect(inner.x, inner.yMax - 18f, inner.width, 16f), RentNow(deed, d), Style(deedRow, 11, TextAnchor.MiddleCenter, FontStyle.Bold));

            if (d.Mortgaged)
            {
                Fill(inner, new Color(0.3f, 0.3f, 0.3f, 0.5f), 2f);
                GUI.Label(new Rect(inner.x, middle.y - 2f, inner.width, 20f), "MORTGAGED", Style(deedName, 12, TextAnchor.MiddleCenter, color: new Color(0.85f, 0.1f, 0.1f)));
            }
        }

        /// <summary>What landing on the deed would cost right now, in a few words.</summary>
        string RentNow(DeedData deed, DeedState d)
        {
            if (d.Mortgaged) return "No rent";
            if (deed.Kind == SpaceType.Utility)
            {
                int owned = engine.CountOwnedInGroup(d.Owner, deed.Group);
                return $"Rent {deed.DiceMultiplierByCount[owned - 1]}x dice";
            }
            return "Rent " + Money(engine.Rent(d.Index));
        }

        void DrawPropertyGrid(Vector2 origin, int player, float cell, float gap)
        {
            for (int col = 0; col < GridGroups.Length; col++)
            {
                var members = data.GroupMembers(GridGroups[col]);
                for (int row = 0; row < members.Count; row++)
                {
                    var deed = S.Deed(members[row]);
                    var r = new Rect(origin.x + col * (cell + gap), origin.y + row * (cell + gap), cell, cell);
                    if (deed.Owner != player)
                    {
                        Fill(r, new Color(0.20f, 0.23f, 0.26f, 0.95f), 2f);
                        Fill(new Rect(r.x, r.y, r.width, 1f), new Color(0f, 0f, 0f, 0.35f));
                        continue;
                    }
                    var c = DeedColor(data.Deed(members[row]));
                    if (deed.Mortgaged) Fill(r, new Color(c.r, c.g, c.b, 0.3f), 2f);
                    else Gradient(r, Color.Lerp(c, Color.white, 0.3f), c, 2f);
                    if (deed.Buildings == 5) Fill(new Rect(r.x + cell * 0.25f, r.y + cell * 0.25f, cell * 0.5f, cell * 0.5f), new Color(0.85f, 0.1f, 0.1f), 1f);
                    else if (deed.Buildings > 0)
                        GUI.Label(r, deed.Buildings.ToString(), Style(small, 9, TextAnchor.MiddleCenter, FontStyle.Bold));
                }
            }
        }

        // ---- bottom prompt bar ----

        /// <summary>
        /// The Monopoly Plus bottom bar: a green strip across the screen behind the player cards with the shortcuts as
        /// key prompts, Properties and Trade on the left, Board Map, Log and Pause on the right. Each is clickable.
        /// </summary>
        void DrawPromptBar()
        {
            if (S.Phase == TurnPhase.GameOver) return;
            var bar = new Rect(0f, H - 42f, W, 42f);
            Gradient(bar, new Color(0.30f, 0.70f, 0.47f, 0.97f), new Color(0.15f, 0.47f, 0.30f, 0.97f));
            Fill(new Rect(0f, bar.y, W, 1.5f), new Color(1f, 1f, 1f, 0.4f));
            bool free = !view.Busy && !introActive;
            int me = localPlayer >= 0 ? localPlayer : S.CurrentPlayer;

            float x = 18f;
            x += Prompt(x, bar, "P", "Properties", free, () => OpenProperties(me));
            x += Prompt(x, bar, "T", "Trade", free && !S.Player(me).Bankrupt, () => OpenTrade(me));
            // Bankrupt: roam the city as one of its citizens, or in one of its cars (HotSeatGame.Roam).
            if (RoamAllowed)
            {
                x += Prompt(x, bar, "V", "Roam", true, () => StartRoam(false));
                Prompt(x, bar, "C", "Drive", true, () => StartRoam(true));
            }

            float right = W - 18f;
            right -= PromptWidth("Esc", "Menu");
            Prompt(right, bar, "Esc", "Menu", true, ToggleMenu);
            right -= PromptWidth("L", "Log");
            Prompt(right, bar, "L", "Log", true, () => showLog = !showLog);
            right -= PromptWidth("Tab", "Board Map");
            Prompt(right, bar, "Tab", "Board Map", free, view.ToggleOverview);
        }

        float PromptWidth(string key, string text) =>
            Mathf.Max(22f, keyPill.CalcSize(new GUIContent(key)).x + 12f) + 8f + promptText.CalcSize(new GUIContent(text)).x + 26f;

        /// <summary>A key pill and its label at x; returns the width it took.</summary>
        float Prompt(float x, Rect bar, string key, string text, bool enabled, Action act)
        {
            float w = PromptWidth(key, text);
            var area = new Rect(x, bar.y, w - 14f, bar.height);
            bool hover = enabled && area.Contains(Event.current.mousePosition);
            var saved = GUI.color;
            if (!enabled) GUI.color = new Color(1f, 1f, 1f, 0.45f);
            float pill = KeyPill(new Vector2(x, bar.center.y - 11f), key, keyPill);
            GUI.Label(new Rect(x + pill + 8f, bar.y, w - pill - 8f, bar.height), text, hover ? Style(promptText, color: Gold) : promptText);
            GUI.color = saved;
            if (enabled && GUI.Button(area, GUIContent.none, GUIStyle.none)) Do(act);
            return w;
        }

        void DrawSkipHint()
        {
            var r = new Rect(W / 2f - 200f, 10f, 400f, 30f);
            Fill(r, new Color(0f, 0f, 0f, 0.35f), 15f);
            float x = r.x + 16f;
            x += KeyPill(new Vector2(x, r.y + 4f), "Space", keyPill) + 6f;
            GUI.Label(new Rect(x, r.y, 70f, r.height), "Skip", promptText);
            x += 64f;
            x += KeyPill(new Vector2(x, r.y + 4f), "Shift", keyPill) + 6f;
            GUI.Label(new Rect(x, r.y, 140f, r.height), "Hold: fast forward", promptText);
        }

        // ---- decisions ----

        void DrawRoll()
        {
            int pid = S.CurrentPlayer;
            var p = S.Player(pid);
            float h = p.InJail ? 330f : 280f;
            var r = DialogRect(440f, h);
            var strip = StripRect(r);

            // While charging, only the meter stays up so the dice in the player's hand are visible.
            if (rollCharge <= 0f)
            {
                DialogFrame(r, pid, p.Name);
                DrawDie(new Rect(r.center.x - 70f, r.y + 72f, 64f, 64f), Mathf.Max(1, S.LastDice[0]), -10f);
                DrawDie(new Rect(r.center.x + 4f, r.y + 78f, 64f, 64f), Mathf.Max(1, S.LastDice[1]), 12f);
                string text = S.CanRollAgain ? "Doubles! Roll again" : p.InJail ? $"In Jail (failed rolls {p.JailTurns}/{data.Rules.MaxJailTurns})" : "Time to Play!";
                ShadowLabel(new Rect(r.x, r.y + 152f, r.width, 34f), text, Style(dialogTitle, 26));
                if (p.InJail && !S.CanRollAgain)
                {
                    var row = new Rect(r.x + 30f, r.y + 196f, r.width - 60f, 40f);
                    float half = (row.width - 10f) / 2f;
                    if (p.JailTurns < data.Rules.MaxJailTurns - 1 && GUI.Button(new Rect(row.x, row.y, half, row.height), $"Pay {Money(data.Rules.JailFine)} fine", button))
                        Do(() => Act(pid, GameAction.Of(ActionType.PayJailFine)));
                    else if (p.JailTurns >= data.Rules.MaxJailTurns - 1)
                        GUI.Label(new Rect(row.x, row.y, half, row.height),
                            p.JailCards.Count > 0 ? "Last try: miss and your card is used" : $"Last try: miss and pay {Money(data.Rules.JailFine)}",
                            Style(small, align: TextAnchor.MiddleCenter, wrap: true));
                    if (p.JailCards.Count > 0 && GUI.Button(new Rect(row.x + half + 10f, row.y, half, row.height), "Use jail-free card", button))
                        Do(() => Act(pid, GameAction.Of(ActionType.UseJailCard)));
                }
            }

            RollStrip(strip, p.InJail ? "Hold to roll for doubles" : "Hold to roll the dice", CanRoll);
        }

        /// <summary>
        /// The hold-to-roll strip: a gold meter that fills while Space (or the mouse on the strip) is held, with the
        /// prompt and a Space key pill. Pressing the mouse on it starts a hold when <paramref name="canRoll"/>.
        /// </summary>
        void RollStrip(Rect strip, string holdPrompt, bool canRoll)
        {
            if (rollCharge > 0f) GlassRim(strip, 10f, 3f);
            Gradient(strip, StripTop, StripBottom, 10f);
            if (rollCharge > 0f)
                Gradient(new Rect(strip.x, strip.y, Mathf.Max(20f, strip.width * rollCharge), strip.height), new Color(1f, 0.9f, 0.45f), new Color(0.95f, 0.68f, 0.12f), 10f);
            string prompt = rollCharge >= 1f ? "Release to throw!" : holdPrompt;
            var promptStyle = Style(dialogTitle, 20, color: rollCharge > 0.5f ? new Color(0.25f, 0.16f, 0.02f) : Color.white);
            float textW = promptStyle.CalcSize(new GUIContent(prompt)).x;
            float pillW = rollCharge >= 1f ? 0f : Mathf.Max(22f, keyPill.CalcSize(new GUIContent("Space")).x + 12f) + 10f;
            float px = strip.center.x - (pillW + textW) / 2f;
            if (pillW > 0f) KeyPill(new Vector2(px, strip.center.y - 11f), "Space", keyPill);
            GUI.Label(new Rect(px + pillW, strip.y, textW + 4f, strip.height), prompt, promptStyle);
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && strip.Contains(e.mousePosition) && canRoll)
            {
                mouseHolding = true;
                e.Use();
            }
        }

        /// <summary>True while the current player is deciding whether to buy the property they landed on.</summary>
        bool Buying => Settled && S.Phase == TurnPhase.AwaitingBuyDecision;

        /// <summary>
        /// Monopoly Plus style purchase: the title deed pops up in the middle with a bounce, a tip banner says what
        /// buying would mean, and two big buttons sit under the card: red Auction (R) and green Buy (F).
        /// </summary>
        void DrawBuy()
        {
            int pid = S.CurrentPlayer;
            var p = S.Player(pid);
            var deed = data.Deed(S.PendingPurchase);
            if (popDeed != deed.Index)
            {
                popDeed = deed.Index;
                popStart = Time.time;
            }
            DrawTipBanner(BuyHint(pid, deed.Index));
            bool red = redKey, green = greenKey;
            redKey = greenKey = false;

            // Pop in: scale up from nothing with a little overshoot.
            float t = Mathf.Clamp01((Time.time - popStart) / 0.35f);
            float scale = Mathf.Max(0.01f, Ease.OutBack(t));
            var r = new Rect(W / 2f - 215f, 50f, 430f, 650f);
            var saved = GUI.matrix;
            ScaleAround(scale, r.center);

            wantDim = true;
            Frame(r, 46f);
            ShadowLabel(new Rect(r.x, r.y, r.width, 46f), p.Name, Style(dialogTitle, 24));
            TokenIcon(new Rect(r.x - 32f, r.y - 38f, 80f, 80f), pid);

            DrawDeed(new Rect(r.x + 26f, r.y + 60f, r.width - 52f, 440f), deed.Index);
            GUI.Label(new Rect(r.x, r.y + 508f, r.width, 24f), $"Price {Money(deed.Price)}   ·   You have {Money(p.Cash)}", centered);

            var left = new Rect(r.x + 14f, r.y + 540f, (r.width - 36f) / 2f, 88f);
            var right = new Rect(left.xMax + 8f, left.y, left.width, left.height);
            bool noAuctions = S.HouseRules.NoAuctions;
            if (ActionButton(left, ActionRed, "R", "", noAuctions ? "Pass" : "Auction", Gavel, true, red))
                Do(() => Act(pid, GameAction.Of(ActionType.DeclineBuy)));
            if (ActionButton(right, ActionGreen, "F", "-" + Money(deed.Price), "Buy", b => HouseIcon(b, Color.white, "+"), true, green))
                Do(() => Act(pid, GameAction.Of(ActionType.Buy)));

            GUI.matrix = saved;
        }

        /// <summary>What buying would mean for the player's color set, for the tip banner.</summary>
        string BuyHint(int pid, int index)
        {
            var deed = data.Deed(index);
            string group = deed.Kind == SpaceType.Railroad ? "Railroads" : deed.Kind == SpaceType.Utility ? "Utilities" : PrettyGroup(deed.Group);
            var members = data.GroupMembers(deed.Group);
            int mine = engine.CountOwnedInGroup(pid, deed.Group) + 1;
            if (mine == members.Count)
                return deed.Kind == SpaceType.Property ? $"Buying this completes your {group} color set!" : $"Buying this gives you all the {group}!";
            var rival = members.Select(m => S.Deed(m).Owner).Where(o => o >= 0 && o != pid).GroupBy(o => o).OrderByDescending(g => g.Count()).FirstOrDefault();
            if (rival != null) return $"{S.Player(rival.Key).Name} already owns {rival.Count()} {group}";
            return $"Buying this gives you {mine} of {members.Count} {group}";
        }

        /// <summary>An auction gavel: a head and handle tilted as if mid-swing, over a sound block.</summary>
        static void Gavel(Rect r)
        {
            Fill(new Rect(r.x + r.width * 0.1f, r.yMax - r.height * 0.18f, r.width * 0.8f, r.height * 0.16f), Color.white, 2f);
            var saved = GUI.matrix;
            Rotate(-35f, new Vector2(r.center.x, r.center.y));
            Fill(new Rect(r.center.x - r.width * 0.07f, r.y + r.height * 0.25f, r.width * 0.14f, r.height * 0.6f), Color.white, 2f);
            Fill(new Rect(r.center.x - r.width * 0.36f, r.y + r.height * 0.05f, r.width * 0.72f, r.height * 0.26f), Color.white, 3f);
            GUI.matrix = saved;
        }

        void DrawAuction()
        {
            var a = S.Auction;
            var deed = data.Deed(a.DeedIndex);
            var bidders = S.ActivePlayers.ToList();
            float h = Mathf.Max(440f, 160f + bidders.Count * 46f);
            var r = DialogRect(900f, h);
            DialogFrame(r, -1, "Auction");
            DrawDeed(new Rect(r.x + 24f, r.y + 68f, 240f, 300f), deed.Index);

            float x = r.x + 286f, w = r.width - 308f;
            string high = a.HighBidder < 0 ? $"No bids yet. Opening bid {Money(engine.MinimumBid)}" : $"High bid: {S.Player(a.HighBidder).Name}";
            GUI.Label(new Rect(x, r.y + 64f, w, 26f), high, label);
            if (a.HighBidder >= 0)
                GUI.Label(new Rect(x, r.y + 88f, w, 44f), Money(a.HighBid), Style(money, 36, color: Gold));

            int min = engine.MinimumBid;
            var amounts = a.HighBidder < 0
                ? new[] { min, Math.Max(min, 50), Math.Max(min, 100), Math.Max(min, 200) }.Distinct().ToArray()
                : new[] { a.HighBid + 1, a.HighBid + 10, a.HighBid + 50, a.HighBid + 100 };

            float y = r.y + 140f;
            foreach (var p in bidders)
            {
                int pid = p.Id;
                var row = new Rect(x, y, w, 40f);
                Fill(row, new Color(0f, 0f, 0f, 0.18f), 6f);
                TokenIcon(new Rect(row.x + 2f, row.y + 2f, 36f, 36f), pid);
                GUI.Label(new Rect(row.x + 42f, row.y + 6f, 140f, 28f), p.Name, bold);
                GUI.Label(new Rect(row.x + 182f, row.y + 6f, 80f, 28f), Money(p.Cash), label);
                float bx = row.x + 262f;
                if (a.Passed.Contains(pid)) GUI.Label(new Rect(bx, row.y + 6f, 200f, 28f), "Out", small);
                else if (a.HighBidder != pid && !Mine(pid)) GUI.Label(new Rect(bx, row.y + 6f, 260f, 28f), "Deciding...", small);
                else if (a.HighBidder == pid) GUI.Label(new Rect(bx, row.y + 6f, 200f, 28f), "High bidder", Style(bold, color: Gold));
                else
                {
                    // The bid buttons and Pass share the rest of the row evenly, so they always fit inside it.
                    const float spacing = 4f;
                    int buttons = amounts.Length + 1;
                    float bw = (row.xMax - 6f - bx - (buttons - 1) * spacing) / buttons;
                    var bidStyle = Style(button, 15);
                    foreach (int amount in amounts)
                    {
                        int bid = amount;
                        GUI.enabled = bid <= p.Cash;
                        if (GUI.Button(new Rect(bx, row.y + 4f, bw, 32f), Money(bid), bidStyle)) Do(() => Act(pid, GameAction.BidOf(bid)));
                        bx += bw + spacing;
                    }
                    GUI.enabled = true;
                    if (GUI.Button(new Rect(bx, row.y + 4f, bw, 32f), "Pass", bidStyle)) Do(() => Act(pid, GameAction.Of(ActionType.PassAuction)));
                }
                y += 46f;
            }

            // Countdown bar: every bid restarts it; when it runs out the high bidder wins.
            var strip = StripRect(r);
            BottomRounded(strip, StripTop, StripBottom, 10f);
            float left = AuctionTimeLeft;
            Fill(new Rect(strip.x, strip.y, strip.width * Mathf.Clamp01(left / AuctionSeconds), strip.height), left < 3f ? new Color(0.85f, 0.25f, 0.18f) : Gold, 10f);
            string call = a.HighBidder < 0 ? "Waiting for an opening bid" : left > 6f ? "Bidding is open" : left > 3f ? "Going once..." : "Going twice...";
            GUI.Label(strip, $"{call}   {Mathf.CeilToInt(left)}s", Style(dialogTitle, 19, color: left < 3f ? Color.white : new Color(0.15f, 0.12f, 0.05f)));
        }

        void DrawDebt()
        {
            var debt = S.Debts[0];
            int pid = debt.Debtor;
            var p = S.Player(pid);
            var r = DialogRect(520f, 450f);
            DialogFrame(r, pid, p.Name);
            PresenterIcon(new Rect(r.center.x - 50f, r.y + 58f, 100f, 100f));
            ShadowLabel(new Rect(r.x, r.y + 150f, r.width, 30f), "You owe", dialogTitle);
            ShadowLabel(new Rect(r.x, r.y + 178f, r.width, 54f), Money(debt.Total), Style(money, 44, TextAnchor.MiddleCenter, color: Gold));
            DrawBillFan(new Vector2(r.center.x, r.y + 258f), debt.Total, 0.9f);
            GUI.Label(new Rect(r.x + 30f, r.y + 294f, r.width - 60f, 60f),
                $"{debt.Reason}. You have {Money(p.Cash)} and could raise {Money(engine.MaxRaisable(pid))} more by selling and mortgaging.",
                Style(label, align: TextAnchor.UpperCenter));
            switch (StripButtons(r, "Properties", "Trade", "Bankrupt"))
            {
                case 0: Do(() => OpenProperties(pid)); break;
                case 1: Do(() => OpenTrade(pid)); break;
                case 2: Do(() => confirmBankrupt = pid); break;
            }
        }

        /// <summary>
        /// "Are you sure?" before a player declares bankruptcy, which they may do at any time, even when they could
        /// still pay. No is the first button, so Enter (or Esc) backs out.
        /// </summary>
        void DrawBankruptConfirm()
        {
            int pid = confirmBankrupt;
            var p = S.Player(pid);
            if (p.Bankrupt || S.Phase == TurnPhase.GameOver || !Mine(pid))
            {
                confirmBankrupt = -1;
                return;
            }
            var debt = S.Debts.FirstOrDefault(d => d.Debtor == pid);
            int creditor = debt != null && !debt.ToBank && debt.Payees.Count == 1 ? debt.Payees[0] : -1;
            var r = DialogRect(560f, 340f);
            DialogFrame(r, pid, "Declare Bankruptcy");
            ShadowLabel(new Rect(r.x, r.y + 66f, r.width, 50f), "Are you sure?", Style(dialogTitle, 34, color: Gold));
            string goesTo = creditor >= 0 ? S.Player(creditor).Name : "the Bank, which auctions your properties";
            string body = $"{p.Name} is out of the game. Your cash, properties and jail-free cards go to {goesTo}. This can't be undone.";
            if (debt != null && engine.MaxRaisable(pid) >= debt.Total)
                body += $"\n\nYou could still raise {Money(engine.MaxRaisable(pid))} to pay the {Money(debt.Total)} you owe.";
            else if (debt == null)
                body += $"\n\nYou have {Money(p.Cash)} and don't owe anything right now.";
            GUI.Label(new Rect(r.x + 34f, r.y + 124f, r.width - 68f, 150f), body, Style(label, align: TextAnchor.UpperCenter, wrap: true));
            switch (StripButtons(r, "No, keep playing", "Yes, go bankrupt"))
            {
                case 0: Do(() => confirmBankrupt = -1); break;
                case 1:
                    Do(() =>
                    {
                        confirmBankrupt = -1;
                        showProperties = showTrade = false;
                        Act(pid, GameAction.Of(ActionType.DeclareBankruptcy));
                    });
                    break;
            }
        }

        void DrawMortgageTransfer()
        {
            var transfer = S.MortgageTransfers[0];
            int pid = transfer.Player;
            var deed = data.Deed(transfer.DeedIndex);
            var r = DialogRect(640f, 430f);
            DialogFrame(r, pid, S.Player(pid).Name);
            DrawDeed(new Rect(r.x + 28f, r.y + 68f, 240f, 300f), deed.Index, true);
            GUI.Label(new Rect(r.x + 292f, r.y + 80f, r.width - 316f, 160f),
                $"You received {deed.Name}, which is mortgaged.\n\nLift the mortgage now for {Money(deed.Unmortgage)}, or keep it mortgaged and pay the 10% fee.",
                label);
            int index = transfer.DeedIndex;
            switch (StripButtons(r, $"Lift  {Money(deed.Unmortgage)}", "Keep mortgaged"))
            {
                case 0: Do(() => Act(pid, new GameAction { Type = ActionType.ResolveMortgageTransfer, DeedIndex = index, Lift = true })); break;
                case 1: Do(() => Act(pid, new GameAction { Type = ActionType.ResolveMortgageTransfer, DeedIndex = index, Lift = false })); break;
            }
        }

        void DrawEndTurn()
        {
            int pid = S.CurrentPlayer;
            var r = new Rect(W / 2f - 270f, CardsTop - 74f, 540f, 58f);
            Fill(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), new Color(1f, 1f, 1f, 0.35f), 12f);
            switch (StripButtons(r, "End Turn", "Properties", "Trade"))
            {
                case 0: Do(() => Act(pid, GameAction.Of(ActionType.EndTurn))); break;
                case 1: Do(() => OpenProperties(pid)); break;
                case 2: Do(() => OpenTrade(pid)); break;
            }
        }

        // ---- notices, cards, game over ----

        void DrawNotice(BoardView.Notice n)
        {
            if (n.Banner)
            {
                var b = new Rect(W / 2f - 190f, 44f, 380f, 64f);
                Fill(b, Gold, 12f);
                var ink = new Color(0.15f, 0.12f, 0.05f);
                GUI.Label(new Rect(b.x, b.y + 4f, b.width, 32f), n.Title, Style(dialogTitle, color: ink));
                GUI.Label(new Rect(b.x, b.y + 34f, b.width, 24f), n.Body, Style(dialogTitle, 15, font: FontStyle.Normal, color: ink));
                return;
            }

            bool hasDeed = n.Deed >= 0;
            var r = DialogRect(hasDeed ? 620f : 460f, hasDeed ? 430f : 260f);
            DialogFrame(r, n.Player, n.Player >= 0 ? S.Player(n.Player).Name : "Bank");
            float x = r.x + 24f, w = r.width - 48f;
            if (hasDeed)
            {
                DrawDeed(new Rect(r.x + 28f, r.y + 68f, 240f, 300f), n.Deed, S.Deed(n.Deed).Mortgaged);
                x = r.x + 290f;
                w = r.width - 314f;
            }
            GUI.Label(new Rect(x, r.y + (hasDeed ? 100f : 76f), w, 40f), n.Title, Style(dialogTitle, 30, hasDeed ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter));
            GUI.Label(new Rect(x, r.y + (hasDeed ? 150f : 124f), w, 70f), n.Body, Style(label, 20, hasDeed ? TextAnchor.UpperLeft : TextAnchor.UpperCenter));
            if (StripButtons(r, "OK") == 0) view.Dismiss();
        }

        void DrawCard()
        {
            var card = view.ShownCard;
            var r = DialogRect(560f, 380f);
            DialogFrame(r, S.CurrentPlayer, S.Player(S.CurrentPlayer).Name);
            // Like Monopoly Plus: a white card with a black border, the deck name on top, the text on the left and
            // Mr. Monopoly presenting it on the right.
            var face = new Rect(r.x + 36f, r.y + 70f, r.width - 72f, 238f);
            Shadow(face, 6f, 6f, 3f);
            Fill(Inset(face, -5f), Color.white, 8f);
            Fill(face, new Color(0.99f, 0.99f, 0.97f), 4f);
            Outline(Inset(face, 6f), new Color(0.1f, 0.1f, 0.12f), 2f);
            var accent = view.ShownCardIsChance ? new Color(0.97f, 0.58f, 0.11f) : new Color(0.20f, 0.55f, 0.85f);
            Fill(new Rect(face.x + 8f, face.y + 8f, face.width - 16f, 6f), accent);
            GUI.Label(new Rect(face.x, face.y + 18f, face.width, 34f), view.ShownCardIsChance ? "CHANCE" : "COMMUNITY CHEST",
                Style(cardTitle, color: new Color(0.08f, 0.08f, 0.1f)));
            GUI.Label(new Rect(face.x + 26f, face.y + 58f, face.width - 190f, 160f), card.Text.ToUpperInvariant(), Style(cardText, 18, TextAnchor.MiddleLeft));
            PresenterIcon(new Rect(face.xMax - 172f, face.y + 50f, 160f, 160f));
            if (StripButtons(r, "OK") == 0) view.Dismiss();
        }

        // ---- side panels ----

        /// <summary>While a ride-along camera is on: its name in a pill at the top, and that K moves on.</summary>
        void DrawFunCameraLabel()
        {
            string name = view.FunCameraName;
            if (name == null) return;
            var style = Style(bold, 17, TextAnchor.MiddleLeft);
            float width = style.CalcSize(new GUIContent(name)).x + 130f;
            var r = new Rect(W / 2f - width / 2f, 18f, width, 36f);
            Fill(r, new Color(0f, 0f, 0f, 0.5f), 18f);
            GUI.Label(new Rect(r.x + 16f, r.y, width, r.height), name, style);
            KeyPill(new Vector2(r.xMax - 92f, r.y + 7f), "K", Style(bold, 13));
            GUI.Label(new Rect(r.xMax - 64f, r.y, 60f, r.height), "next", Style(bold, 15, TextAnchor.MiddleLeft, color: new Color(1f, 1f, 1f, 0.8f)));
        }

        void DrawLog()
        {
            var r = new Rect(W - 342f, 12f, 330f, 220f);
            GlassRim(r, 8f, 2f);
            Gradient(r, new Color(0.08f, 0.12f, 0.10f, 0.72f), new Color(0.02f, 0.04f, 0.03f, 0.8f), 8f);
            GUILayout.BeginArea(Inset(r, 8f));
            if (view.PlayedTotal != lastLogCount)
            {
                lastLogCount = view.PlayedTotal;
                logScroll.y = float.MaxValue;
            }
            logScroll = GUILayout.BeginScrollView(logScroll);
            foreach (string line in view.Played) GUILayout.Label(line, small);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void DrawTrades()
        {
            if (S.Trades.Count == 0) return;
            float y = showLog ? 244f : 12f;
            GUI.enabled = !view.Busy;
            foreach (var t in S.Trades.ToList())
            {
                var from = S.Player(t.From);
                var to = S.Player(t.To);
                float giveH = OfferSideHeight(t.GiveCash, t.GiveDeeds, t.GiveJailCards.Count);
                float getH = OfferSideHeight(t.GetCash, t.GetDeeds, t.GetJailCards.Count);
                var r = new Rect(W - 342f, y, 330f, 44f + giveH + getH + 52f);
                GlassRim(r, 8f, 2f);
                Gradient(r, PanelBody, Color.Lerp(PanelBody, Color.black, 0.35f), 8f);

                // Header: both tokens with an arrow between them.
                Fill(new Rect(r.x, r.y, r.width, 40f), new Color(0f, 0f, 0f, 0.3f), 8f);
                TokenIcon(new Rect(r.x + 4f, r.y + 2f, 36f, 36f), t.From);
                TokenIcon(new Rect(r.xMax - 40f, r.y + 2f, 36f, 36f), t.To);
                GUI.Label(new Rect(r.x + 42f, r.y, r.width - 84f, 40f), $"{from.Name}  >  {to.Name}", Style(bold, 16, TextAnchor.MiddleCenter));

                float sy = r.y + 44f;
                OfferSide(new Rect(r.x + 10f, sy, r.width - 20f, giveH), $"{from.Name} gives", t.GiveCash, t.GiveDeeds, t.GiveJailCards.Count);
                OfferSide(new Rect(r.x + 10f, sy + giveH, r.width - 20f, getH), $"{to.Name} gives", t.GetCash, t.GetDeeds, t.GetJailCards.Count);

                // Buttons for whoever may act on this offer (both, in hot seat).
                var acts = new List<(string text, Color color, System.Action act)>();
                var offer = t;
                int id = t.Id, toId = t.To, fromId = t.From;
                if (Mine(toId))
                {
                    acts.Add(("Accept", ActionGreen, () => Act(toId, GameAction.OnTrade(ActionType.AcceptTrade, id))));
                    acts.Add(("Counter", new Color(0.78f, 0.55f, 0.08f), () => OpenCounter(offer)));
                    acts.Add(("Reject", ActionRed, () => Act(toId, GameAction.OnTrade(ActionType.RejectTrade, id))));
                }
                if (Mine(fromId)) acts.Add(("Withdraw", new Color(0.35f, 0.35f, 0.38f), () => Act(fromId, GameAction.OnTrade(ActionType.CancelTrade, id))));
                if (acts.Count == 0)
                    GUI.Label(new Rect(r.x, r.yMax - 44f, r.width, 36f), $"Waiting for {to.Name}...", Style(small, align: TextAnchor.MiddleCenter));
                float bw = (r.width - 20f - 6f * (acts.Count - 1)) / Mathf.Max(1, acts.Count);
                for (int i = 0; i < acts.Count; i++)
                {
                    var a = acts[i];
                    if (SmallButton(new Rect(r.x + 10f + i * (bw + 6f), r.yMax - 44f, bw, 36f), a.color, a.text)) Do(a.act);
                }
                y = r.yMax + 8f;
            }
            GUI.enabled = true;
        }

        const float OfferRow = 20f;

        float OfferSideHeight(int cash, ICollection<int> deeds, int jailCards) =>
            24f + OfferRow * Mathf.Max(1, (cash > 0 ? 1 : 0) + deeds.Count + jailCards) + 4f;

        /// <summary>One side of a pending offer: a caption, then the cash, each deed with its color chip, and any jail cards.</summary>
        void OfferSide(Rect r, string caption, int cash, IEnumerable<int> deeds, int jailCards)
        {
            GUI.Label(new Rect(r.x, r.y, r.width, 22f), caption, Style(bold, 14, TextAnchor.MiddleLeft, color: new Color(1f, 1f, 1f, 0.75f)));
            float y = r.y + 24f;
            var row = Style(small, align: TextAnchor.MiddleLeft);
            if (cash > 0)
            {
                GUI.Label(new Rect(r.x + 8f, y, r.width - 8f, OfferRow), Money(cash), Style(money, 17, TextAnchor.MiddleLeft, color: Gold));
                y += OfferRow;
            }
            foreach (int index in deeds)
            {
                var deed = data.Deed(index);
                Fill(new Rect(r.x + 8f, y + 4f, 14f, 12f), DeedColor(deed), 2f);
                GUI.Label(new Rect(r.x + 28f, y, r.width - 28f, OfferRow), deed.Name + (S.Deed(index).Mortgaged ? " (mortgaged)" : ""), row);
                y += OfferRow;
            }
            for (int i = 0; i < jailCards; i++)
            {
                GUI.Label(new Rect(r.x + 8f, y, r.width - 8f, OfferRow), "Get Out of Jail Free card", row);
                y += OfferRow;
            }
            if (y == r.y + 24f) GUI.Label(new Rect(r.x + 8f, y, r.width - 8f, OfferRow), "nothing", row);
        }

        /// <summary>One side of a deal in words: "$100, Boardwalk, jail-free card", or "nothing".</summary>
        string Describe(int cash, IEnumerable<int> deeds, int jailCards)
        {
            var parts = new List<string>();
            if (cash > 0) parts.Add(Money(cash));
            parts.AddRange(deeds.Select(i => data.Deed(i).Name));
            if (jailCards > 0) parts.Add(jailCards == 1 ? "jail-free card" : jailCards + " jail-free cards");
            return parts.Count == 0 ? "nothing" : string.Join(", ", parts);
        }

        void OpenProperties(int player)
        {
            manageFor = player;
            setCursor = propCursor = 0;
            showProperties = true;
            showTrade = false;
            FocusSelectedProperty();
        }

        void CloseProperties()
        {
            showProperties = false;
            view.FocusTile(S.Player(S.CurrentPlayer).Position);
        }

        /// <summary>The managed player's properties grouped into color sets (railroads and utilities are sets too), in board order.</summary>
        List<List<DeedState>> ManagedSets() =>
            S.DeedsOwnedBy(manageFor).OrderBy(d => d.Index).GroupBy(d => data.Deed(d.Index).Group).Select(g => g.ToList()).ToList();

        static int Wrap(int i, int count) => (i % count + count) % count;

        /// <summary>Steps to the previous or next color set, wrapping around, and moves the camera to it.</summary>
        void StepSet(int delta)
        {
            int count = ManagedSets().Count;
            if (count == 0) return;
            setCursor = Wrap(setCursor + delta, count);
            propCursor = 0;
            FocusSelectedProperty();
        }

        /// <summary>Steps between the lots of the color set on screen.</summary>
        void StepInSet(int delta)
        {
            var sets = ManagedSets();
            if (sets.Count == 0) return;
            propCursor = Wrap(propCursor + delta, sets[Mathf.Clamp(setCursor, 0, sets.Count - 1)].Count);
            FocusSelectedProperty();
        }

        void StepPlayer(int delta)
        {
            var active = S.TurnOrder.Where(id => !S.Player(id).Bankrupt).ToList();
            int at = Mathf.Max(0, active.IndexOf(manageFor));
            manageFor = active[Wrap(at + delta, active.Count)];
            setCursor = propCursor = 0;
            FocusSelectedProperty();
        }

        void FocusSelectedProperty()
        {
            var sets = ManagedSets();
            if (sets.Count == 0) return;
            var set = sets[Mathf.Clamp(setCursor, 0, sets.Count - 1)];
            view.FocusTile(set[Mathf.Clamp(propCursor, 0, set.Count - 1)].Index);
        }

        void OpenTrade(int player)
        {
            showTrade = true;
            showProperties = false;
            tradeFrom = player;
            tradeTo = -1;
            counterOf = 0;
            giveDeeds.Clear();
            getDeeds.Clear();
            giveCash = getCash = 0;
            giveJailCard = getJailCard = false;
        }

        /// <summary>Opens the trade window as the receiver of <paramref name="t"/>, filled with that offer from their side, to adjust and send back.</summary>
        void OpenCounter(TradeOffer t)
        {
            OpenTrade(t.To);
            tradeTo = t.From;
            counterOf = t.Id;
            giveDeeds.UnionWith(t.GetDeeds);
            getDeeds.UnionWith(t.GiveDeeds);
            giveCash = t.GetCash;
            getCash = t.GiveCash;
            giveJailCard = t.GetJailCards.Count > 0;
            getJailCard = t.GiveJailCards.Count > 0;
        }

        /// <summary>
        /// Monopoly Plus style property management: a tip banner across the top, and a panel on the right with the
        /// selected title deed (the rent row that applies now is highlighted) and two big buttons, red for
        /// mortgage / sell and green for building. Q / E (or the arrows) step through properties while the camera shows
        /// each one on the board.
        /// </summary>
        void DrawManage()
        {
            if (S.Player(manageFor).Bankrupt) manageFor = S.CurrentPlayer;
            var p = S.Player(manageFor);
            int pid = manageFor;
            var sets = ManagedSets();
            var r = new Rect(W - 394f, 56f, 374f, 600f);

            Frame(r, 46f);
            GUI.Label(new Rect(r.x + 40f, r.y, r.width - 80f, 46f), p.Name, Style(dialogTitle, 22));
            TokenIcon(new Rect(r.x - 30f, r.y - 34f, 72f, 72f), pid);
            if (S.ActivePlayers.Count() > 1)
            {
                if (GUI.Button(new Rect(r.x + 44f, r.y + 8f, 30f, 30f), "<", button)) Do(() => StepPlayer(-1));
                if (GUI.Button(new Rect(r.xMax - 38f, r.y + 8f, 30f, 30f), ">", button)) Do(() => StepPlayer(1));
            }

            if (sets.Count == 0)
            {
                GUI.Label(new Rect(r.x + 20f, r.y + 120f, r.width - 40f, 80f), $"{p.Name} has no properties yet.", Style(label, align: TextAnchor.MiddleCenter));
            }
            else
            {
                setCursor = Mathf.Clamp(setCursor, 0, sets.Count - 1);
                var set = sets[setCursor];
                propCursor = Mathf.Clamp(propCursor, 0, set.Count - 1);
                var d = set[propCursor];
                var deed = data.Deed(d.Index);
                int index = d.Index;
                DrawTipBanner(Hint(pid, index));

                // Q / E step through the player's color sets; the tabs (or the arrow keys) pick a lot in the set.
                var nav = new Rect(r.x + 12f, r.y + 52f, r.width - 24f, 30f);
                if (GUI.Button(new Rect(nav.x, nav.y, 40f, nav.height), "Q <", button)) Do(() => StepSet(-1));
                if (GUI.Button(new Rect(nav.xMax - 40f, nav.y, 40f, nav.height), "> E", button)) Do(() => StepSet(1));
                string setName = deed.Kind == SpaceType.Railroad ? "Railroads" : deed.Kind == SpaceType.Utility ? "Utilities" : PrettyGroup(deed.Group) + " set";
                GUI.Label(nav, $"{setName}  ({setCursor + 1} of {sets.Count})", centered);

                float gap = 6f, tabW = (r.width - 24f - gap * (set.Count - 1)) / set.Count;
                for (int k = 0; k < set.Count; k++)
                {
                    var tab = new Rect(r.x + 12f + k * (tabW + gap), r.y + 88f, tabW, 28f);
                    var tabDeed = data.Deed(set[k].Index);
                    var c = DeedColor(tabDeed);
                    bool selected = k == propCursor;
                    Fill(tab, selected ? c : Color.Lerp(c, Color.black, 0.5f), 6f);
                    if (selected) Outline(tab, Gold, 2f);
                    var ink = selected && c.grayscale > 0.6f ? new Color(0.1f, 0.1f, 0.12f) : Color.white;
                    GUI.Label(tab, tabDeed.Name.Replace(" Avenue", "").Replace(" Railroad", " RR"), Style(small, align: TextAnchor.MiddleCenter, color: ink));
                    int pick = k;
                    if (GUI.Button(tab, GUIContent.none, GUIStyle.none)) Do(() => { propCursor = pick; FocusSelectedProperty(); });
                }

                DrawDeed(new Rect(r.x + 18f, r.y + 122f, r.width - 36f, 358f), index, d.Mortgaged, RentRow(d));
                string status = d.Mortgaged ? "Mortgaged" : d.Buildings == 5 ? "Hotel" : d.Buildings > 0 ? (d.Buildings == 1 ? "1 house" : d.Buildings + " houses") : "No buildings";
                GUI.Label(new Rect(r.x + 12f, r.y + 484f, r.width - 24f, 22f), $"{status}  ·  Bank: {S.BankHouses} houses, {S.BankHotels} hotels", centered);

                // Red: sell a building, or mortgage / lift the mortgage. Green: build a house or the hotel.
                bool red = redKey, green = greenKey;
                redKey = greenKey = false;
                var left = new Rect(r.x + 12f, r.y + 514f, (r.width - 32f) / 2f, 74f);
                var right = new Rect(left.xMax + 8f, left.y, left.width, left.height);
                if (d.Buildings > 0)
                {
                    // A building put up this turn comes back at full price: an undo, not a sale.
                    string what = d.Buildings == 5 ? "hotel" : "house";
                    if (ActionButton(left, ActionRed, "R", "+" + Money(engine.SellRefund(index)), engine.IsUndo(index) ? "Undo " + what : "Sell " + what,
                            b => HouseIcon(b, Color.white, "-"), Mine(pid), red))
                        Do(() => Act(pid, GameAction.OnDeed(ActionType.SellBuilding, index)));
                }
                else if (d.Mortgaged)
                {
                    if (ActionButton(left, ActionRed, "R", "-" + Money(deed.Unmortgage), "Lift mortgage", b => LockIcon(b, Color.white, true), Mine(pid), red))
                        Do(() => Act(pid, GameAction.OnDeed(ActionType.Unmortgage, index)));
                }
                else if (ActionButton(left, ActionRed, "R", "+" + Money(deed.Mortgage), "Mortgage", b => LockIcon(b, Color.white, false), Mine(pid), red))
                    Do(() => Act(pid, GameAction.OnDeed(ActionType.Mortgage, index)));

                bool buildable = deed.Kind == SpaceType.Property && !d.Mortgaged && d.Buildings < 5;
                bool hotelNext = d.Buildings == 4;
                string caption = deed.Kind != SpaceType.Property ? "No houses here" : d.Mortgaged ? "Lift mortgage first" : d.Buildings == 5 ? "Hotel built" : hotelNext ? "Build hotel" : "Build house";
                string cost = buildable ? "-" + Money(hotelNext ? deed.HotelCost : deed.HouseCost) : "";
                if (ActionButton(right, ActionGreen, "F", cost, caption,
                        b => HouseIcon(b, hotelNext ? new Color(0.9f, 0.2f, 0.18f) : Color.white, "+"), buildable && Mine(pid), green))
                    Do(() => Act(pid, GameAction.OnDeed(ActionType.Build, index)));
            }

            bool canQuit = Mine(pid) && !p.Bankrupt;
            var close = canQuit ? new Rect(r.x + 12f, r.yMax + 10f, (r.width - 32f) / 2f, 32f) : new Rect(r.center.x - 70f, r.yMax + 10f, 140f, 32f);
            if (GUI.Button(close, "Close (Esc)", button)) Do(CloseProperties);
            if (canQuit && GUI.Button(new Rect(close.xMax + 8f, close.y, close.width, close.height), "Declare bankruptcy", button))
                Do(() => confirmBankrupt = pid);
        }

        /// <summary>Which rent row of the deed applies right now, for the highlight.</summary>
        int RentRow(DeedState d)
        {
            if (d.Owner < 0) return -1;
            var deed = data.Deed(d.Index);
            if (deed.Kind == SpaceType.Railroad || deed.Kind == SpaceType.Utility) return engine.CountOwnedInGroup(d.Owner, deed.Group) - 1;
            if (d.Buildings == 5) return 6;
            if (d.Buildings > 0) return 1 + d.Buildings;
            return engine.OwnsWholeGroup(d.Owner, deed.Group) ? 1 : 0;
        }

        /// <summary>A tip for the banner, like Monopoly Plus: who holds the rest of the color set, or what to do next.</summary>
        string Hint(int pid, int index)
        {
            var deed = data.Deed(index);
            string group = deed.Kind == SpaceType.Railroad ? "Railroad" : deed.Kind == SpaceType.Utility ? "Utility" : PrettyGroup(deed.Group);
            var members = data.GroupMembers(deed.Group);
            var missing = members.Where(m => S.Deed(m).Owner != pid).ToList();
            if (missing.Count == 0)
            {
                if (deed.Kind != SpaceType.Property) return $"You own every {group}, so this rent is at its highest";
                return members.Any(m => S.Deed(m).Mortgaged)
                    ? $"Lift every {group} mortgage to start building houses"
                    : $"You own the full {group} color set. Build houses to raise the rent!";
            }
            var owners = missing.Select(m => S.Deed(m).Owner).Distinct().ToList();
            if (owners.Count == 1 && owners[0] >= 0)
                return $"{S.Player(owners[0]).Name} has the {(missing.Count == 1 ? "last" : "other")} {group} you need to complete your {(deed.Kind == SpaceType.Property ? "full color set" : "set")}";
            if (owners.All(o => o < 0))
                return missing.Count == 1 ? $"One more {group} is still for sale" : $"{missing.Count} more {group} properties are still for sale";
            return $"You need {missing.Count} more {group} to complete the set";
        }

        static readonly Dictionary<string, string> prettyGroups = new Dictionary<string, string>();

        /// <summary>"LightBlue" to "Light Blue", worked out once per group.</summary>
        static string PrettyGroup(string group)
        {
            if (!prettyGroups.TryGetValue(group, out var pretty))
                prettyGroups[group] = pretty = System.Text.RegularExpressions.Regex.Replace(group, "(?<=.)([A-Z])", " $1");
            return pretty;
        }

        void DrawTipBanner(string text)
        {
            var bar = new Rect(0f, 0f, W, 50f);
            Gradient(bar, new Color(0.38f, 0.76f, 0.50f, 0.97f), new Color(0.22f, 0.56f, 0.36f, 0.97f));
            Fill(new Rect(0f, bar.yMax - 1.5f, W, 1.5f), new Color(1f, 1f, 1f, 0.35f));
            // A light bulb with rays, like the Monopoly Plus tip banner.
            var bulb = new Rect(W * 0.18f, 11f, 24f, 24f);
            var saved = GUI.matrix;
            for (int n = 0; n < 7; n++)
            {
                GUI.matrix = saved;
                Rotate(-90f + (n - 3) * 30f, bulb.center);
                Fill(new Rect(bulb.center.x + 16f, bulb.center.y - 1.5f, 7f, 3f), new Color(1f, 1f, 1f, 0.9f), 1.5f);
            }
            GUI.matrix = saved;
            Fill(bulb, new Color(1f, 0.94f, 0.55f), 12f);
            Fill(Inset(bulb, 5f), new Color(1f, 1f, 0.85f), 7f);
            Fill(new Rect(bulb.center.x - 5f, bulb.yMax - 2f, 10f, 7f), Color.white, 2f);
            ShadowLabel(new Rect(bulb.xMax + 22f, 0f, W * 0.7f, 50f), text, Style(label, 20, TextAnchor.MiddleLeft, wrap: false), 0.3f);
        }

        /// <summary>A big Monopoly Plus style action button: color block, key hint, icon, amount and a caption.</summary>
        bool ActionButton(Rect r, Color color, string key, string amount, string caption, Action<Rect> icon, bool enabled, bool keyPressed)
        {
            var c = enabled ? color : Color.Lerp(color, new Color(0.35f, 0.35f, 0.35f), 0.75f);
            bool hover = enabled && r.Contains(Event.current.mousePosition);
            if (hover) GlassRim(r, 8f, 3f);
            Gradient(r, Color.Lerp(c, Color.white, hover ? 0.3f : 0.18f), Color.Lerp(c, Color.black, 0.2f), 8f);
            Fill(new Rect(r.x + 4f, r.y + 1.5f, r.width - 8f, 1.5f), new Color(1f, 1f, 1f, 0.3f));
            KeyPill(new Vector2(r.x + 6f, r.y + 5f), key, keyPill, 20f);
            icon(new Rect(r.x + 14f, r.y + 26f, 32f, 32f));
            ShadowLabel(new Rect(r.x + 50f, r.y + 14f, r.width - 54f, 40f), amount, Style(money, 24, TextAnchor.MiddleCenter));
            GUI.Label(new Rect(r.x, r.yMax - 22f, r.width, 20f), caption, Style(small, 13, TextAnchor.MiddleCenter, FontStyle.Bold));
            bool clicked = GUI.Button(r, GUIContent.none, GUIStyle.none);
            return enabled && (clicked || keyPressed);
        }

        /// <summary>A little house: a body with a pitched roof (a square turned 45 degrees) and an optional label.</summary>
        void HouseIcon(Rect r, Color c, string text)
        {
            var saved = GUI.matrix;
            float s = r.width * 0.72f;
            var roof = new Rect(r.center.x - s / 2f, r.y + r.height * 0.42f - s / 2f, s, s);
            Rotate(45f, roof.center);
            Fill(roof, c, 2f);
            GUI.matrix = saved;
            var body = new Rect(r.x + r.width * 0.12f, r.y + r.height * 0.42f, r.width * 0.76f, r.height * 0.58f);
            Fill(body, c, 1f);
            if (text != null)
            {
                bool light = c.r + c.g + c.b > 2.4f;
                GUI.Label(body, text, Style(iconText, color: light ? new Color(0.1f, 0.1f, 0.1f) : Color.white));
            }
        }

        static void LockIcon(Rect r, Color c, bool open)
        {
            var shackle = new Rect(r.x + r.width * 0.22f, r.y + (open ? -r.height * 0.14f : 0f), r.width * 0.56f, r.height * 0.62f);
            GUI.DrawTexture(shackle, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, c, r.width * 0.12f, r.width * 0.28f);
            Fill(new Rect(r.x + r.width * 0.08f, r.y + r.height * 0.42f, r.width * 0.84f, r.height * 0.58f), c, 3f);
        }

        Color DeedColor(DeedData deed)
        {
            if (TryGroupColor(data, deed, out var c)) return c;
            return deed.Kind == SpaceType.Railroad ? new Color(0.55f, 0.55f, 0.58f) : new Color(0.85f, 0.85f, 0.80f);
        }

        void DrawToast()
        {
            if (toast == null || Time.time > toastUntil) return;
            var r = new Rect(W / 2f - 340f, 56f, 680f, 40f);
            Shadow(r, 10f, 6f, 3f);
            GlassRim(r, 10f, 3f);
            Gradient(r, new Color(0.82f, 0.22f, 0.18f, 0.97f), new Color(0.58f, 0.08f, 0.08f, 0.97f), 10f);
            ShadowLabel(Inset(r, 6f), toast, Style(centered, 16, font: FontStyle.Bold), 0.35f);
        }

        // ---- deed card ----

        /// <summary>
        /// A title deed in the Monopoly Plus style: white card with a black border, the name in a box of the group
        /// color, rent rows with little house and hotel icons, then costs. <paramref name="highlight"/> is the rent row
        /// that applies now (see <see cref="RentRow"/>), marked with a green tab; -1 for none.
        /// </summary>
        void DrawDeed(Rect r, int index, bool mortgaged = false, int highlight = -1)
        {
            var deed = data.Deed(index);
            var ink = new Color(0.08f, 0.08f, 0.08f);
            Fill(new Rect(r.x + 4f, r.y + 6f, r.width, r.height), new Color(0f, 0f, 0f, 0.3f), 8f);
            Fill(r, new Color(0.99f, 0.99f, 0.97f), 5f);
            var inner = Inset(r, 7f);
            Outline(inner, ink, 2f);

            var nameBox = new Rect(inner.x + 10f, inner.y + 10f, inner.width - 20f, 46f);
            bool colored = deed.Kind == SpaceType.Property;
            if (colored)
            {
                var barColor = DeedColor(deed);
                Fill(nameBox, barColor);
                Outline(nameBox, ink, 1.5f);
                var text = barColor.r * 0.3f + barColor.g * 0.59f + barColor.b * 0.11f < 0.45f ? Color.white : ink;
                GUI.Label(nameBox, deed.Name.ToUpperInvariant(), Style(deedName, color: text, wrap: true));
            }
            else
            {
                GUI.Label(new Rect(nameBox.x, nameBox.y, nameBox.width, 16f), deed.Kind == SpaceType.Railroad ? "RAILROAD" : "UTILITY", deedTiny);
                GUI.Label(new Rect(nameBox.x, nameBox.y + 14f, nameBox.width, 32f), deed.Name.ToUpperInvariant(), deedName);
            }

            var (rows, divider) = DeedRows(deed);
            float top = nameBox.yMax + 8f, rowH = Mathf.Min(24f, (inner.yMax - top - 10f) / rows.Length);
            float y = top;
            var dividerColor = new Color(0.1f, 0.1f, 0.1f, 0.6f);
            for (int n = 0; n < rows.Length; n++)
            {
                if (n == divider)
                {
                    Fill(new Rect(inner.x + 10f, y + 2f, inner.width - 20f, 1.5f), dividerColor);
                    y += 5f;
                }
                var row = new Rect(inner.x + 10f, y, inner.width - 20f, rowH);
                if (n == highlight)
                {
                    Fill(new Rect(row.x - 4f, row.y, row.width + 8f, row.height), new Color(0.78f, 0.92f, 0.80f), 3f);
                    Fill(new Rect(r.x - 10f, row.y + 2f, 18f, row.height - 4f), ActionGreen, 3f);
                }
                var (text, icon, value) = rows[n];
                GUI.Label(row, text, deedRow);
                if (icon > 0)
                {
                    float x = row.x + IconOffset(text);
                    HouseIcon(new Rect(x, row.y + 1f, row.height - 3f, row.height - 3f),
                        icon == 5 ? new Color(0.80f, 0.14f, 0.12f) : new Color(0.20f, 0.62f, 0.26f), icon == 5 ? null : icon.ToString());
                }
                GUI.Label(row, value, deedRowRight);
                y += rowH;
            }

            if (mortgaged)
            {
                Fill(inner, new Color(0.3f, 0.3f, 0.3f, 0.55f), 2f);
                GUI.Label(new Rect(inner.x, inner.center.y - 18f, inner.width, 36f), "MORTGAGED",
                    Style(deedName, 20, color: new Color(0.85f, 0.1f, 0.1f)));
            }
        }

        readonly Dictionary<int, ((string label, int icon, string value)[] rows, int divider)> deedRows =
            new Dictionary<int, ((string, int, string)[], int)>();
        readonly Dictionary<string, float> iconOffsets = new Dictionary<string, float>();

        /// <summary>
        /// A deed card's rows (label, icon: 0 none, 1-4 houses, 5 hotel, value), built once per deed; a divider comes
        /// before the cost rows.
        /// </summary>
        ((string label, int icon, string value)[] rows, int divider) DeedRows(DeedData deed)
        {
            if (deedRows.TryGetValue(deed.Index, out var cached)) return cached;
            var rows = new List<(string label, int icon, string value)>();
            int divider;
            if (deed.Kind == SpaceType.Property)
            {
                rows.Add(("Rent", 0, Money(deed.Rent)));
                rows.Add(("Rent with color set", 0, Money(deed.RentColorSet)));
                for (int h = 0; h < deed.RentHouses.Length; h++) rows.Add(("Rent with", h + 1, Money(deed.RentHouses[h])));
                rows.Add(("Rent with", 5, Money(deed.RentHotel)));
                divider = rows.Count;
                rows.Add(("Houses Price", 0, Money(deed.HouseCost) + " each"));
                rows.Add(("Hotel Price", 0, Money(deed.HotelCost) + " each"));
                rows.Add(("Mortgage", 0, Money(deed.Mortgage)));
            }
            else if (deed.Kind == SpaceType.Railroad)
            {
                for (int n = 0; n < deed.RentByCount.Length; n++) rows.Add((n == 0 ? "Rent" : $"If {n + 1} Railroads are owned", 0, Money(deed.RentByCount[n])));
                divider = rows.Count;
                rows.Add(("Mortgage", 0, Money(deed.Mortgage)));
            }
            else
            {
                var m = deed.DiceMultiplierByCount;
                rows.Add(("If one Utility is owned", 0, $"{m[0]} x dice"));
                rows.Add(("If both are owned", 0, $"{m[m.Length - 1]} x dice"));
                divider = rows.Count;
                rows.Add(("Mortgage", 0, Money(deed.Mortgage)));
            }
            return deedRows[deed.Index] = (rows.ToArray(), divider);
        }

        /// <summary>Where a rent row's house icon starts: just after the row's label.</summary>
        float IconOffset(string text)
        {
            if (!iconOffsets.TryGetValue(text, out float x))
                iconOffsets[text] = x = deedRow.CalcSize(new GUIContent(text + " ")).x;
            return x;
        }

        // ---- drawing helpers ----

        Rect DialogRect(float w, float h)
        {
            float top = Mathf.Max(64f, (H - 190f) / 2f - h / 2f + 24f);
            return new Rect(W / 2f - w / 2f, top, w, h);
        }

        static Rect StripRect(Rect dialog) => new Rect(dialog.x, dialog.yMax - 56f, dialog.width, 56f);

        /// <summary>
        /// Green Monopoly Plus panel (see <see cref="Gui.Frame"/>) with the title in the header and the player's token
        /// as a sticker over the top left corner. Drawing one also dims the board behind it.
        /// </summary>
        void DialogFrame(Rect r, int player, string title, float headerHeight = 54f, int titleSize = 28)
        {
            wantDim = true;
            Frame(r, headerHeight);
            ShadowLabel(new Rect(r.x, r.y, r.width, headerHeight), title, Style(dialogTitle, titleSize));
            if (player >= 0) TokenIcon(new Rect(r.x - 34f, r.y - 46f, 92f, 92f), player);
        }

        static readonly Color StripTop = new Color(0.40f, 0.80f, 0.52f), StripBottom = new Color(0.24f, 0.60f, 0.37f);

        /// <summary>
        /// Draws buttons across the dialog's bottom strip and returns the index clicked, or -1. The first button has
        /// an Enter key prompt and is pressed by Enter.
        /// </summary>
        int StripButtons(Rect dialog, params string[] labels)
        {
            var strip = StripRect(dialog);
            BottomRounded(strip, StripTop, StripBottom, 10f);
            Fill(new Rect(strip.x, strip.y, strip.width, 1.5f), new Color(1f, 1f, 1f, 0.35f));
            float w = strip.width / labels.Length;
            int clicked = -1;
            var mouse = Event.current.mousePosition;
            for (int i = 0; i < labels.Length; i++)
            {
                var b = new Rect(strip.x + i * w, strip.y, w, strip.height);
                if (i > 0) Fill(new Rect(b.x, b.y + 10f, 2f, b.height - 20f), new Color(1f, 1f, 1f, 0.35f));
                bool hover = GUI.enabled && b.Contains(mouse);
                if (hover) Fill(Inset(b, 4f), new Color(1f, 1f, 1f, 0.12f), 8f);
                var textStyle = hover ? Style(stripButton, color: Gold) : stripButton;
                float textW = textStyle.CalcSize(new GUIContent(labels[i])).x;
                float pillW = i == 0 ? Mathf.Max(22f, keyPill.CalcSize(new GUIContent("Enter")).x + 12f) + 10f : 0f;
                float x = b.center.x - (pillW + textW) / 2f;
                if (i == 0) KeyPill(new Vector2(x, b.center.y - 11f), "Enter", keyPill);
                ShadowLabel(new Rect(x + pillW, b.y, textW + 4f, b.height), labels[i], textStyle, 0.3f);
                if (GUI.Button(b, GUIContent.none, GUIStyle.none)) clicked = i;
            }
            if (clicked < 0 && confirmKey && GUI.enabled && labels.Length > 0)
            {
                confirmKey = false;
                clicked = 0;
            }
            return clicked;
        }

        void TokenIcon(Rect r, int player)
        {
            if (view == null || view.TokenIcons == null) return;
            GUI.DrawTextureWithTexCoords(r, view.TokenIcons, view.TokenIconRect(player), true);
        }

        /// <summary>Mr. Monopoly, who presents cards and bills in the dialogs.</summary>
        void PresenterIcon(Rect r)
        {
            if (view == null || view.TokenIcons == null) return;
            GUI.DrawTextureWithTexCoords(r, view.TokenIcons, view.PresenterIconRect, true);
        }

        /// <summary>A white die with pips, rotated by angle degrees around its center.</summary>
        static void DrawDie(Rect r, int value, float angle)
        {
            var saved = GUI.matrix;
            Rotate(angle, r.center);
            float round = r.width * 0.2f;
            Fill(new Rect(r.x + 2f, r.y + 5f, r.width, r.height), new Color(0f, 0f, 0f, 0.3f), round);
            // A light top edge shading to a cooler bottom gives the face a little depth, then a bright inner rim.
            Gradient(r, Color.white, new Color(0.80f, 0.82f, 0.86f), round);
            Gradient(Inset(r, r.width * 0.07f), new Color(1f, 1f, 1f), new Color(0.90f, 0.91f, 0.93f), round * 0.8f);
            float pip = r.width * 0.18f, spread = r.width * 0.27f;
            // The same pip table as the 3D dice, so the two always agree.
            foreach (var p in BoardView.Pips[Mathf.Clamp(value, 1, 6)])
            {
                var c = r.center + p * spread;
                Gradient(new Rect(c.x - pip / 2f, c.y - pip / 2f, pip, pip), new Color(0.02f, 0.02f, 0.04f), new Color(0.22f, 0.22f, 0.26f), pip / 2f);
            }
            GUI.matrix = saved;
        }

        static void Swatch(Rect r, Color c) => Fill(new Rect(r.x, r.y + (r.height - Mathf.Min(r.height, 22f)) / 2f, r.width, Mathf.Min(r.height, 22f)), c, 3f);

        void EnsureStyles()
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true, normal = { textColor = Color.white } };
            bold = new GUIStyle(label) { fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            small = new GUIStyle(label) { fontSize = 14 };
            header = new GUIStyle(label) { fontSize = 22, fontStyle = FontStyle.Bold, wordWrap = false };
            big = new GUIStyle(header) { fontSize = 42, alignment = TextAnchor.MiddleCenter, normal = { textColor = Gold } };
            money = new GUIStyle(header) { fontSize = 24 };
            centered = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
            dialogTitle = new GUIStyle(header) { fontSize = 24, alignment = TextAnchor.MiddleCenter };

            button = new GUIStyle(GUI.skin.button) { fontSize = 16, fontStyle = FontStyle.Bold };
            button.normal.background = Solid(new Color(0.12f, 0.40f, 0.26f));
            button.hover.background = Solid(new Color(0.20f, 0.52f, 0.35f));
            button.active.background = Solid(new Color(0.08f, 0.30f, 0.19f));
            button.onNormal.background = Solid(new Color(0.95f, 0.78f, 0.22f));
            button.onHover.background = button.onNormal.background;
            button.normal.textColor = button.hover.textColor = button.active.textColor = Color.white;
            button.onNormal.textColor = button.onHover.textColor = new Color(0.15f, 0.12f, 0.05f);

            stripButton = new GUIStyle(label) { fontSize = 21, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            stripButton.hover.background = Solid(new Color(1f, 1f, 1f, 0.15f));
            stripButton.active.background = Solid(new Color(0f, 0f, 0f, 0.15f));
            stripButton.hover.textColor = Gold;

            field = new GUIStyle(GUI.skin.textField) { fontSize = 17, alignment = TextAnchor.MiddleLeft };

            var ink = new Color(0.08f, 0.08f, 0.08f);
            deedTiny = new GUIStyle(label) { fontSize = 11, alignment = TextAnchor.MiddleCenter, normal = { textColor = ink } };
            deedName = new GUIStyle(label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = ink } };
            deedRow = new GUIStyle(label) { fontSize = 14, wordWrap = false, alignment = TextAnchor.MiddleLeft, normal = { textColor = ink } };
            deedRowRight = new GUIStyle(deedRow) { alignment = TextAnchor.MiddleRight };
            keyPill = new GUIStyle(small) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            promptText = new GUIStyle(label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, wordWrap = false };
            iconText = new GUIStyle(small) { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            cardTitle = new GUIStyle(header) { fontSize = 26, alignment = TextAnchor.MiddleCenter };
            cardText = new GUIStyle(label) { fontSize = 21, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = ink } };
        }
    }
}
