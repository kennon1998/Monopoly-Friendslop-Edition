using System;
using System.Collections.Generic;
using System.Linq;
using Monopoly.Core;
using UnityEngine;
using static Monopoly.Game.Gui;
using UnityEngine.InputSystem;

namespace Monopoly.Game
{
    /// <summary>
    /// Monopoly Plus game-flow touches: house rule choices on the setup screen, the turn order intro, the auction
    /// countdown and the results screen. Money animations are in HotSeatGame.Money.cs.
    /// </summary>
    public sealed partial class HotSeatGame
    {
        // ---- house rules (setup screen) ----

        HouseRules houseRules;

        /// <summary>Every house rule with its setup-screen label; the online lobby shows the same list.</summary>
        internal static readonly (string label, Func<HouseRules, bool> get, Action<HouseRules, bool> set)[] RuleToggles =
        {
            ("Free Parking jackpot", h => h.FreeParkingPot, (h, v) => h.FreeParkingPot = v),
            ("Double salary on GO", h => h.DoubleGoOnLanding, (h, v) => h.DoubleGoOnLanding = v),
            ("No auctions", h => h.NoAuctions, (h, v) => h.NoAuctions = v),
            ("No buying on lap one", h => h.FirstLapNoBuy, (h, v) => h.FirstLapNoBuy = v),
            ("No rent while in jail", h => h.NoRentInJail, (h, v) => h.NoRentInJail = v),
            ("Build unevenly", h => h.EvenBuildingOff, (h, v) => h.EvenBuildingOff = v),
            ("Luxury Tax $75", h => h.LuxuryTax75, (h, v) => h.LuxuryTax75 = v),
            ("Auctions start at $1", h => h.AuctionStartAny, (h, v) => h.AuctionStartAny = v),
        };

        void DrawHouseRuleToggles()
        {
            GUILayout.Label("House rules (all off = official rules)", bold);
            for (int i = 0; i < RuleToggles.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                for (int j = i; j < Math.Min(i + 2, RuleToggles.Length); j++)
                {
                    var rule = RuleToggles[j];
                    bool on = rule.get(houseRules);
                    if (GUILayout.Toggle(on, rule.label, button, GUILayout.Width(262f), GUILayout.Height(32f)) != on)
                        Do(() => rule.set(houseRules, !on));
                }
                GUILayout.EndHorizontal();
            }
        }

        // ---- start of game and per-frame updates ----

        bool introActive;
        float introStart;
        /// <summary>Each player's opening roll for turn order so far, shown in the intro.</summary>
        readonly Dictionary<int, int> openingRolls = new Dictionary<int, int>();

        /// <summary>
        /// The turn order rolls the engine made when the game was created (ties roll again), thrown one at a time at
        /// the start: in hot seat each player holds to roll, online other players' throws play by themselves.
        /// </summary>
        readonly List<GameEvent> orderRolls = new List<GameEvent>();
        /// <summary>The roll waiting to be thrown; equal to the count once all are done.</summary>
        int orderStep;
        /// <summary>The current roll's dice are in the air.</summary>
        bool orderThrown;
        /// <summary>When a throw for a player this screen doesn't control plays by itself.</summary>
        float orderAutoAt;

        bool RollingForOrder => introActive && orderStep < orderRolls.Count;
        /// <summary>The city flyover between the turn order rolls and the Turn Order list.</summary>
        bool flyover;
        int OrderRoller => orderRolls[orderStep].Player;
        bool CanRollForOrder => RollingForOrder && !orderThrown && view != null && !view.Busy && !MenuUp && Mine(OrderRoller);
        /// <summary>The current roller already rolled once: a tie, rolling again.</summary>
        bool OrderReroll => RollingForOrder && orderRolls.Take(orderStep).Any(e => e.Player == OrderRoller);

        void BeginFlow()
        {
            introActive = true;
            introStart = Time.time;
            openingRolls.Clear();
            orderRolls.Clear();
            foreach (var e in S.Log)
                if (e.Type == Monopoly.Core.EventType.TurnOrderRoll) orderRolls.Add(e);
            orderStep = 0;
            orderThrown = false;
            // Like Monopoly Plus, the order is rolled away from the board, here in the colosseum.
            if (orderRolls.Count > 0 && S.TurnNumber <= 1 && !rejoined) view.EnterArena();
            else view.RetireArena();
            orderAutoAt = Time.time + 1f;
            shownCash = S.Players.Select(p => (float)p.Cash).ToArray();
            cashTarget = S.Players.Select(p => p.Cash).ToArray();
            flights.Clear();
            popups.Clear();
            cardRects.Clear();
            auctionKey = null;
            view.MoneyMoved += OnMoneyMoved;
        }

        void UpdateFlow()
        {
            var kb = Keyboard.current;
            bool enter = kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
            if (RollingForOrder) UpdateOrderRolls(enter);
            else if (flyover)
            {
                // Space, Enter or a click skips the flyover.
                var mouse = Mouse.current;
                if (enter || (kb != null && kb.spaceKey.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame)) view.SkipFlyover();
            }
            else if (introActive && (Time.time - introStart > 9f || enter)) EndIntro();
            if (showTrade && kb != null && kb.escapeKey.wasPressedThisFrame) showTrade = false;
            UpdateAuctionTimer();
            UpdateCash();
        }

        void EndIntro()
        {
            introActive = false;
            view.FocusTile(S.Player(S.CurrentPlayer).Position);
        }

        // ---- rolling for turn order ----

        /// <summary>Waits for each throw to land, records it, and moves on; Enter skips to the results.</summary>
        void UpdateOrderRolls(bool enter)
        {
            if (enter)
            {
                if (view.Busy) view.SkipAll();
                while (orderStep < orderRolls.Count) RecordOrderRoll();
                FinishOrderRolls();
                return;
            }
            if (orderThrown)
            {
                if (view.Busy) return;
                RecordOrderRoll();
                if (orderStep >= orderRolls.Count) FinishOrderRolls();
                else orderAutoAt = Time.time + 0.8f;
                return;
            }
            if (!Mine(OrderRoller) && !view.Busy && !Paused && Time.time >= orderAutoAt) ThrowOrderRoll();
        }

        /// <summary>Throws the dice for the current turn order roll; they land on the values the engine rolled.</summary>
        void ThrowOrderRoll()
        {
            if (!RollingForOrder || orderThrown) return;
            var roll = orderRolls[orderStep];
            orderThrown = true;
            view.PlayUnlogged(new GameEvent { Type = Monopoly.Core.EventType.DiceRolled, Player = roll.Player, Dice = roll.Dice, Amount = roll.Amount });
        }

        void RecordOrderRoll()
        {
            var roll = orderRolls[orderStep];
            openingRolls[roll.Player] = roll.Amount;
            orderStep++;
            orderThrown = false;
        }

        void FinishOrderRolls()
        {
            orderThrown = false;
            // Like Monopoly Plus, once the order is settled the camera shows off the whole city, then comes back to
            // the tokens on GO for the turn order list and its numbered pins.
            flyover = true;
            bool fromArena = view.InArena;
            view.LeaveArena();
            Action<Action> fly = fromArena ? (Action<Action>)view.FlyoverFromArena : view.Flyover;
            fly(() =>
            {
                flyover = false;
                introStart = Time.time;
                view.FocusTile(S.Player(S.CurrentPlayer).Position);
            });
        }

        /// <summary>
        /// The left panel while players roll for turn order: everyone in seat order with their roll so far, the
        /// current roller highlighted.
        /// </summary>
        void DrawOrderPanel()
        {
            var players = S.Players;
            var r = new Rect(40f, 110f, 400f, 92f + players.Count * 54f);
            Shadow(r, 14f);
            GlassRim(r, 14f);
            Gradient(r, new Color(1f, 1f, 0.99f, 0.98f), new Color(0.90f, 0.91f, 0.89f, 0.98f), 14f);
            var pill = new Rect(r.center.x - 140f, r.y - 18f, 280f, 40f);
            GlassRim(pill, 20f, 3f);
            Gradient(pill, new Color(0.80f, 0.68f, 0.24f), new Color(0.56f, 0.45f, 0.12f), 20f);
            ShadowLabel(pill, "Roll for Turn Order", Style(dialogTitle, 21));

            int roller = OrderRoller;
            for (int n = 0; n < players.Count; n++)
            {
                var p = players[n];
                var color = BoardView.PlayerColors[p.Id];
                var row = new Rect(r.x + 16f, r.y + 36f + n * 54f, r.width - 32f, 46f);
                bool current = p.Id == roller;
                if (current) Fill(Inset(row, -4f), Gold, 27f);
                Fill(Inset(row, -2f), new Color(1f, 1f, 1f, 0.9f), 25f);
                Gradient(row, Color.Lerp(color, Color.white, 0.25f), Color.Lerp(color, Color.black, 0.12f), 23f);
                var disc = new Rect(row.x + 2f, row.y + 2f, 42f, 42f);
                Fill(disc, new Color(0.96f, 0.96f, 0.96f), 21f);
                TokenIcon(Inset(disc, -4f), p.Id);
                ShadowLabel(new Rect(row.x + 54f, row.y, row.width - 170f, row.height), p.Name, Style(bold, 20, TextAnchor.MiddleLeft), 0.35f);
                string result = current ? (orderThrown ? "Rolling..." : OrderReroll ? "Tie! Again" : "Up next")
                    : openingRolls.TryGetValue(p.Id, out int roll) ? roll.ToString() : "-";
                int size = openingRolls.ContainsKey(p.Id) && !current ? 26 : 15;
                ShadowLabel(new Rect(row.xMax - 116f, row.y, 104f, row.height), result, Style(bold, size, TextAnchor.MiddleRight), 0.35f);
            }
        }

        /// <summary>The roller's dialog: hold to throw for turn order (or a waiting strip when it is someone else's online).</summary>
        void DrawOrderRollDialog()
        {
            if (orderThrown) return;
            int pid = OrderRoller;
            if (!Mine(pid))
            {
                DrawWaiting(pid);
                return;
            }
            var p = S.Player(pid);
            var r = DialogRect(440f, 280f);
            if (rollCharge <= 0f)
            {
                DialogFrame(r, pid, p.Name);
                DrawDie(new Rect(r.center.x - 70f, r.y + 72f, 64f, 64f), 6, -10f);
                DrawDie(new Rect(r.center.x + 4f, r.y + 78f, 64f, 64f), 5, 12f);
                ShadowLabel(new Rect(r.x, r.y + 152f, r.width, 34f), OrderReroll ? "Tie! Roll again" : "Roll for turn order", Style(dialogTitle, 26));
            }
            RollStrip(StripRect(r), "Hold to roll", CanRollForOrder);
        }

        /// <summary>A small skip prompt at the bottom while the city flyover plays.</summary>
        void DrawFlyoverHint()
        {
            var style = Style(bold, 17, TextAnchor.MiddleLeft);
            var r = new Rect(W / 2f - 90f, H - 64f, 180f, 36f);
            Fill(r, new Color(0f, 0f, 0f, 0.45f), 18f);
            float pill = KeyPill(new Vector2(r.x + 14f, r.y + 7f), "Space", Style(bold, 13));
            ShadowLabel(new Rect(r.x + 14f + pill + 10f, r.y, r.width, r.height), "Skip", style);
        }

        // ---- turn order intro ----

        /// <summary>
        /// Like Monopoly Plus: a "Turn Order" list of numbered, colored rows (with each player's opening roll), and a
        /// numbered pin floating over each token on the board.
        /// </summary>
        void DrawIntro()
        {
            if (RollingForOrder)
            {
                DrawOrderRollDialog();
                return;
            }
            if (flyover)
            {
                DrawFlyoverHint();
                return;
            }
            var order = S.TurnOrder;
            var r = new Rect(40f, 110f, 400f, 92f + order.Count * 54f);
            Shadow(r, 14f);
            GlassRim(r, 14f);
            Gradient(r, new Color(1f, 1f, 0.99f, 0.98f), new Color(0.90f, 0.91f, 0.89f, 0.98f), 14f);
            var pill = new Rect(r.center.x - 110f, r.y - 18f, 220f, 40f);
            GlassRim(pill, 20f, 3f);
            Gradient(pill, new Color(0.80f, 0.68f, 0.24f), new Color(0.56f, 0.45f, 0.12f), 20f);
            ShadowLabel(pill, "Turn Order", Style(dialogTitle, 22));

            for (int n = 0; n < order.Count; n++)
            {
                int id = order[n];
                var color = BoardView.PlayerColors[id];
                var row = new Rect(r.x + 16f, r.y + 36f + n * 54f, r.width - 32f, 46f);
                var badge = new Rect(row.x, row.y + 4f, 38f, 38f);
                Gradient(badge, new Color(0.25f, 0.25f, 0.28f), new Color(0.08f, 0.08f, 0.10f), 19f);
                GUI.Label(badge, (n + 1).ToString(), Style(dialogTitle, 20));
                var bar = new Rect(row.x + 46f, row.y, row.width - 46f, row.height);
                Fill(Inset(bar, -2f), new Color(1f, 1f, 1f, 0.9f), 25f);
                Gradient(bar, Color.Lerp(color, Color.white, 0.25f), Color.Lerp(color, Color.black, 0.12f), 23f);
                ShadowLabel(new Rect(bar.x + 16f, bar.y, bar.width - 120f, bar.height), S.Player(id).Name, Style(bold, 20, TextAnchor.MiddleLeft), 0.35f);
                if (openingRolls.TryGetValue(id, out int roll))
                    GUI.Label(new Rect(bar.xMax - 118f, bar.y, 60f, bar.height), "rolled " + roll, Style(small, align: TextAnchor.MiddleRight));
                var disc = new Rect(bar.xMax - 46f, bar.y + 2f, 42f, 42f);
                Fill(disc, new Color(0.96f, 0.96f, 0.96f), 21f);
                TokenIcon(Inset(disc, -4f), id);
            }

            var go = new Rect(r.center.x - 120f, r.yMax + 16f, 240f, 46f);
            GlassRim(go, 10f, 3f);
            Gradient(go, new Color(0.35f, 0.74f, 0.47f), new Color(0.15f, 0.48f, 0.29f), 10f);
            float pillW = KeyPill(new Vector2(go.x + 20f, go.center.y - 11f), "Enter", keyPill);
            ShadowLabel(new Rect(go.x + 28f + pillW, go.y, go.width - pillW - 36f, go.height), "Let's play!", Style(dialogTitle, 21, TextAnchor.MiddleLeft));
            if (GUI.Button(go, GUIContent.none, GUIStyle.none)) Do(EndIntro);

            // Numbered pins over the tokens, projected from the board into screen space.
            var cam = Camera.main;
            if (cam == null) return;
            for (int n = 0; n < order.Count; n++)
            {
                int id = order[n];
                var sp = cam.WorldToScreenPoint(view.TokenPosition(id) + Vector3.up * 0.75f);
                if (sp.z < 0f) continue;
                var at = FromScreen(sp);
                var color = BoardView.PlayerColors[id];
                // A map pin in the player's color with their number, pointing down at the token.
                var head = new Rect(at.x - 20f, at.y - 48f, 40f, 40f);
                var saved = GUI.matrix;
                Rotate(45f, new Vector2(at.x, at.y - 16f));
                Fill(new Rect(at.x - 10f, at.y - 26f, 20f, 20f), Color.white, 3f);
                Fill(new Rect(at.x - 8f, at.y - 24f, 16f, 16f), color, 2f);
                GUI.matrix = saved;
                Fill(Inset(head, -2.5f), Color.white, 22.5f);
                Gradient(head, Color.Lerp(color, Color.white, 0.3f), Color.Lerp(color, Color.black, 0.15f), 20f);
                ShadowLabel(head, (n + 1).ToString(), Style(dialogTitle, 21), 0.35f);
                if (n == 0) Crown(new Rect(at.x - 16f, head.y - 22f, 32f, 20f));

                // The player's name in a pill of their color under the token, as on the Monopoly Plus intro.
                var below = cam.WorldToScreenPoint(view.TokenPosition(id) - Vector3.up * 0.05f);
                if (below.z < 0f) continue;
                var foot = FromScreen(below);
                var nameStyle = Style(bold, 16, TextAnchor.MiddleCenter);
                float nameW = Mathf.Min(170f, nameStyle.CalcSize(new GUIContent(S.Player(id).Name)).x + 24f);
                var tag = new Rect(foot.x - nameW / 2f, foot.y + 8f, nameW, 28f);
                Fill(Inset(tag, -2.5f), Color.white, 16.5f);
                Gradient(tag, Color.Lerp(color, Color.white, 0.2f), Color.Lerp(color, Color.black, 0.15f), 14f);
                ShadowLabel(tag, S.Player(id).Name, nameStyle, 0.35f);
            }
        }

        /// <summary>A small gold crown: a band with three points.</summary>
        static void Crown(Rect r)
        {
            var gold = new Color(1f, 0.80f, 0.20f);
            var saved = GUI.matrix;
            for (int k = 0; k < 3; k++)
            {
                var tip = new Vector2(r.x + r.width * (0.18f + 0.32f * k), r.y + r.height * 0.45f);
                GUI.matrix = saved;
                Rotate(45f, tip);
                float s = r.width * 0.26f;
                Fill(new Rect(tip.x - s / 2f, tip.y - s / 2f, s, s), gold, 1f);
            }
            GUI.matrix = saved;
            Gradient(new Rect(r.x, r.y + r.height * 0.45f, r.width, r.height * 0.55f), new Color(1f, 0.88f, 0.35f), new Color(0.85f, 0.6f, 0.1f), 2f);
        }

        // ---- auction countdown ----

        const float AuctionSeconds = 10f;
        float auctionDeadline;
        string auctionKey;

        float AuctionTimeLeft => Mathf.Max(0f, auctionDeadline - Time.time);

        /// <summary>
        /// Every bid or pass restarts a 10 second countdown; when it runs out the host closes the auction and the high
        /// bidder wins. It pauses while animations play or a player is raising money in another window.
        /// </summary>
        void UpdateAuctionTimer()
        {
            var a = S.Auction;
            if (a == null)
            {
                auctionKey = null;
                return;
            }
            string key = $"{a.DeedIndex}:{a.HighBid}:{a.HighBidder}:{a.Passed.Count}";
            if (key != auctionKey)
            {
                auctionKey = key;
                auctionDeadline = Time.time + AuctionSeconds;
                return;
            }
            if (view.Busy || showProperties || showTrade)
            {
                auctionDeadline += Time.deltaTime;
                return;
            }
            if (Time.time < auctionDeadline) return;
            // Online clients only show the countdown; the host's engine closes the auction and sends the result.
            if (net != null && !net.IsHost) return;

            auctionKey = null;
            var result = engine.CloseAuction();
            if (result.Ok) Publish(result.Events);
            else Toast(result.Error);
        }

        // ---- results ----

        /// <summary>Cash plus property (half price if mortgaged) plus what was spent on buildings.</summary>
        int NetWorth(int pid)
        {
            var p = S.Player(pid);
            if (p.Bankrupt) return 0;
            int worth = p.Cash;
            foreach (var d in S.DeedsOwnedBy(pid))
            {
                var deed = data.Deed(d.Index);
                worth += d.Mortgaged ? deed.Price / 2 : deed.Price;
                // What the buildings cost: twice what the Bank pays back for them.
                worth += 2 * engine.BuildingSaleValue(d.Index);
            }
            return worth;
        }

        /// <summary>
        /// The winner screen: confetti over the board, the last player standing's piece large on a spinning burst of
        /// gold rays with their name, then the final standings.
        /// </summary>
        void DrawResults()
        {
            int winner = S.Winner;
            float t = Time.unscaledTime;
            DrawConfetti(t);

            var ranking = S.Players.Select(p => p.Id).OrderByDescending(id => id == winner ? 1 : 0).ThenByDescending(NetWorth).ToList();
            const float hero = 300f, rowStep = 52f;
            var r = DialogRect(660f, hero + ranking.Count * rowStep + 70f);
            DialogFrame(r, -1, winner >= 0 ? "WINNER!" : "Game Over", 54f, 32);

            if (winner >= 0)
            {
                var center = new Vector2(r.center.x, r.y + 148f);
                var saved = GUI.matrix;
                for (int n = 0; n < 16; n++)
                {
                    GUI.matrix = saved;
                    Rotate(t * 18f + n * (360f / 16f), center);
                    Fill(new Rect(center.x, center.y - 7f, 130f, 14f), new Color(1f, 0.86f, 0.35f, n % 2 == 0 ? 0.32f : 0.16f), 7f);
                }
                GUI.matrix = saved;
                Fill(new Rect(center.x - 78f, center.y - 78f, 156f, 156f), new Color(1f, 0.9f, 0.5f, 0.28f), 78f);
                // The winning piece bobs and breathes in the middle of the burst.
                float size = 176f * (1f + Mathf.Sin(t * 3f) * 0.03f);
                var icon = new Rect(center.x - size / 2f, center.y - size / 2f + Mathf.Sin(t * 2.2f) * 6f, size, size);
                TokenIcon(icon, winner);

                var w = S.Player(winner);
                ShadowLabel(new Rect(r.x, r.y + 222f, r.width, 50f), w.Name + " wins!", Style(big, 44));
                GUI.Label(new Rect(r.x, r.y + 266f, r.width, 24f), $"The {TokenName(w.Token)} is the last one standing after {S.TurnNumber} turns", centered);
            }
            else GUI.Label(new Rect(r.x, r.y + 120f, r.width, 50f), "Game over", big);

            var medals = new[] { new Color(0.95f, 0.78f, 0.25f), new Color(0.78f, 0.80f, 0.84f), new Color(0.80f, 0.52f, 0.30f) };
            for (int n = 0; n < ranking.Count; n++)
            {
                int id = ranking[n];
                var p = S.Player(id);
                var row = new Rect(r.x + 24f, r.y + hero + n * rowStep, r.width - 48f, rowStep - 6f);
                Fill(row, new Color(0f, 0f, 0f, 0.18f), 8f);
                var badge = new Rect(row.x + 8f, row.y + 5f, 36f, 36f);
                Fill(badge, n < medals.Length ? medals[n] : new Color(0.3f, 0.3f, 0.32f), 18f);
                GUI.Label(badge, (n + 1).ToString(), Style(dialogTitle, 18, color: new Color(0.12f, 0.12f, 0.14f)));
                TokenIcon(new Rect(row.x + 50f, row.y - 1f, 48f, 48f), id);
                GUI.Label(new Rect(row.x + 104f, row.y, 200f, row.height), p.Name, Style(bold, 20, TextAnchor.MiddleLeft));
                string detail = p.Bankrupt ? "Bankrupt" : $"{S.DeedsOwnedBy(id).Count()} properties";
                GUI.Label(new Rect(row.x + 300f, row.y, 130f, row.height), detail, Style(small, align: TextAnchor.MiddleLeft));
                GUI.Label(new Rect(row.xMax - 160f, row.y, 150f, row.height), Money(NetWorth(id)), Style(money, 22, TextAnchor.MiddleRight, color: n == 0 ? Gold : Color.white));
            }
            if (StripButtons(r, "New Game") == 0) Do(EndGame);
        }

        /// <summary>Paper confetti tumbling down the whole screen; positions come from the time, so it keeps no state.</summary>
        void DrawConfetti(float t)
        {
            var colors = new[] { Gold, new Color(0.90f, 0.22f, 0.20f), new Color(0.20f, 0.55f, 0.90f), new Color(0.25f, 0.75f, 0.35f), Color.white, new Color(0.95f, 0.50f, 0.80f) };
            var saved = GUI.matrix;
            for (int n = 0; n < 80; n++)
            {
                float a = Mathf.Repeat(Mathf.Sin(n * 12.9898f) * 43758.55f, 1f);
                float b = Mathf.Repeat(Mathf.Sin(n * 78.233f) * 24634.63f, 1f);
                float speed = 70f + 110f * b;
                float y = Mathf.Repeat(t * speed + a * H * 1.7f, H + 40f) - 20f;
                float x = a * W + Mathf.Sin(t * (1f + b) + n) * 28f;
                GUI.matrix = saved;
                Rotate(t * (120f + 240f * b) + n * 37f, new Vector2(x, y));
                Fill(new Rect(x - 6f, y - 3.5f, 12f, 7f), colors[n % colors.Length]);
            }
            GUI.matrix = saved;
        }
    }
}
