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
    /// countdown, money animations (bills flying between player cards, cash counters ticking) and the results screen.
    /// </summary>
    public sealed partial class HotSeatGame
    {
        // ---- house rules (setup screen) ----

        HouseRules houseRules;

        static readonly (string label, Func<HouseRules, bool> get, Action<HouseRules, bool> set)[] RuleToggles =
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
        /// <summary>Each player's opening roll for turn order, shown in the intro.</summary>
        readonly Dictionary<int, int> openingRolls = new Dictionary<int, int>();

        void BeginFlow()
        {
            introActive = true;
            introStart = Time.time;
            openingRolls.Clear();
            foreach (var e in S.Log)
                if (e.Type == Monopoly.Core.EventType.TurnOrderRoll) openingRolls[e.Player] = e.Amount;
            shownCash = S.Players.Select(p => (float)p.Cash).ToArray();
            cashTarget = S.Players.Select(p => p.Cash).ToArray();
            flights.Clear();
            cardRects.Clear();
            auctionKey = null;
            view.MoneyMoved += OnMoneyMoved;
        }

        void UpdateFlow()
        {
            var kb = Keyboard.current;
            if (introActive && (Time.time - introStart > 9f || (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))))
                EndIntro();
            if (showTrade && kb != null && kb.escapeKey.wasPressedThisFrame) showTrade = false;
            UpdateAuctionTimer();
            UpdateCash();
        }

        void EndIntro()
        {
            introActive = false;
            view.FocusTile(S.Player(S.CurrentPlayer).Position);
        }

        // ---- turn order intro ----

        /// <summary>
        /// Like Monopoly Plus: a "Turn Order" list of numbered, colored rows (with each player's opening roll), and a
        /// numbered pin floating over each token on the board.
        /// </summary>
        void DrawIntro()
        {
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

        // ---- money animations ----

        const float FlightTime = 0.7f;
        readonly Dictionary<int, Rect> cardRects = new Dictionary<int, Rect>();
        readonly List<(int from, int to, float start)> flights = new List<(int, int, float)>();
        float[] shownCash;
        int[] cashTarget;

        /// <summary>
        /// Money changed hands in the event now playing: fly bills from payer to payee (-1 is the Bank, at the top of
        /// the screen) and let the cash counters run to the new totals.
        /// </summary>
        void OnMoneyMoved(int from, int to, int amount)
        {
            SyncCashTargets();
            int bills = Mathf.Clamp(amount / 100 + 1, 1, 6);
            for (int b = 0; b < bills; b++) flights.Add((from, to, Time.time + b * 0.07f));
        }

        void SyncCashTargets()
        {
            for (int i = 0; i < cashTarget.Length; i++) cashTarget[i] = S.Player(i).Cash;
        }

        float ShownCash(int id) => shownCash == null ? S.Player(id).Cash : shownCash[id];

        /// <summary>+1 while the counter is still rising, -1 while falling, 0 once it shows the real amount.</summary>
        int CashDirection(int id)
        {
            if (shownCash == null) return 0;
            float diff = cashTarget[id] - shownCash[id];
            return Mathf.Abs(diff) < 0.5f ? 0 : Math.Sign(diff);
        }

        void UpdateCash()
        {
            if (shownCash == null) return;
            // Between animations every counter catches up to the real totals (trades, skipped events).
            if (!view.Busy) SyncCashTargets();
            for (int i = 0; i < shownCash.Length; i++)
            {
                float diff = cashTarget[i] - shownCash[i];
                shownCash[i] = Mathf.MoveTowards(shownCash[i], cashTarget[i], Mathf.Max(40f, Mathf.Abs(diff) * 3f) * Time.deltaTime);
            }
        }

        void DrawMoneyFlights()
        {
            if (flights.Count == 0) return;
            var billText = Style(bold, 14, TextAnchor.MiddleCenter, color: new Color(0.12f, 0.32f, 0.12f));
            var bank = new Vector2(W / 2f, 70f);
            for (int n = flights.Count - 1; n >= 0; n--)
            {
                var (from, to, start) = flights[n];
                float t = (Time.time - start) / FlightTime;
                if (t < 0f) continue;
                if (t >= 1f)
                {
                    flights.RemoveAt(n);
                    continue;
                }
                var a = from >= 0 && cardRects.TryGetValue(from, out var ra) ? ra.center : bank;
                var b = to >= 0 && cardRects.TryGetValue(to, out var rb) ? rb.center : bank;
                var p = Vector2.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t)) + Vector2.down * (Mathf.Sin(t * Mathf.PI) * 90f);
                var bill = new Rect(p.x - 22f, p.y - 11f, 44f, 22f);
                var saved = GUI.matrix;
                Rotate(Mathf.Sin(t * 12f + n) * 15f, p);
                Fill(bill, new Color(0.30f, 0.55f, 0.30f), 3f);
                Fill(Inset(bill, 2f), new Color(0.66f, 0.85f, 0.58f), 2f);
                GUI.Label(bill, "$", billText);
                GUI.matrix = saved;
            }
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

        void DrawResults()
        {
            int winner = S.Winner;
            var ranking = S.Players.Select(p => p.Id).OrderByDescending(id => id == winner ? 1 : 0).ThenByDescending(NetWorth).ToList();
            var r = DialogRect(640f, 210f + ranking.Count * 58f);
            DialogFrame(r, winner, "Game Over");
            GUI.Label(new Rect(r.x, r.y + 58f, r.width, 50f), winner >= 0 ? S.Player(winner).Name + " wins!" : "Game over", big);
            GUI.Label(new Rect(r.x, r.y + 106f, r.width, 22f), $"After {S.TurnNumber} turns", centered);

            var medals = new[] { new Color(0.95f, 0.78f, 0.25f), new Color(0.78f, 0.80f, 0.84f), new Color(0.80f, 0.52f, 0.30f) };
            for (int n = 0; n < ranking.Count; n++)
            {
                int id = ranking[n];
                var p = S.Player(id);
                var row = new Rect(r.x + 24f, r.y + 136f + n * 58f, r.width - 48f, 50f);
                Fill(row, new Color(0f, 0f, 0f, 0.18f), 8f);
                var badge = new Rect(row.x + 8f, row.y + 7f, 36f, 36f);
                Fill(badge, n < medals.Length ? medals[n] : new Color(0.3f, 0.3f, 0.32f), 18f);
                GUI.Label(badge, (n + 1).ToString(), Style(dialogTitle, 18, color: new Color(0.12f, 0.12f, 0.14f)));
                TokenIcon(new Rect(row.x + 50f, row.y + 1f, 48f, 48f), id);
                GUI.Label(new Rect(row.x + 104f, row.y, 200f, row.height), p.Name, Style(bold, 20, TextAnchor.MiddleLeft));
                string detail = p.Bankrupt ? "Bankrupt" : $"{S.DeedsOwnedBy(id).Count()} properties";
                GUI.Label(new Rect(row.x + 300f, row.y, 130f, row.height), detail, Style(small, align: TextAnchor.MiddleLeft));
                GUI.Label(new Rect(row.xMax - 160f, row.y, 150f, row.height), Money(NetWorth(id)), Style(money, 22, TextAnchor.MiddleRight, color: n == 0 ? Gold : Color.white));
            }
            if (StripButtons(r, "New Game") == 0) Do(EndGame);
        }
    }
}
