using System;
using System.Collections.Generic;
using UnityEngine;
using static Monopoly.Game.Gui;

namespace Monopoly.Game
{
    /// <summary>
    /// Monopoly money on screen, drawn with the real bill art (Resources/Art/MonopolySet: $1 to $500, fronts and backs):
    /// payments fly as the actual bills between player cards and the Bank, flipping over as they go, with a +/- amount
    /// floating off each card; cash counters tick to the new totals; hovering a player card fans out their money as a
    /// hand of bills; and the debt dialog shows the bills owed.
    /// </summary>
    public sealed partial class HotSeatGame
    {
        /// <summary>Denominations, largest first, and their bill art (the $50 file really is named "Fiffy").</summary>
        static readonly int[] Denominations = { 500, 100, 50, 20, 10, 5, 1 };
        static readonly string[] BillFiles = { "Five Hundred Dollar", "One Hundred Dollar", "Fiffy Dollar", "Twenty Dollar", "Ten Dollar", "Five Dollar", "One Dollar" };
        /// <summary>The official starting hand ($1500): 2 x $500, 2 x $100, 2 x $50, 6 x $20, 5 x $10, 5 x $5, 5 x $1.</summary>
        static readonly int[] StartingHand = { 2, 2, 2, 6, 5, 5, 5 };

        const float FlightTime = 1.0f, BillStagger = 0.09f, PopupTime = 1.6f;
        const int MaxFlyingBills = 8;
        /// <summary>A bill is twice as wide as it is tall, like the art.</summary>
        const float BillW = 76f, BillH = 38f;

        readonly Dictionary<int, Rect> cardRects = new Dictionary<int, Rect>();
        readonly List<(int from, int to, float start, int denomination)> flights = new List<(int, int, float, int)>();
        /// <summary>Amounts floating off player cards: who, how much (+ received, - paid), and when it appears.</summary>
        readonly List<(int player, int amount, float start)> popups = new List<(int, int, float)>();
        float[] shownCash;
        int[] cashTarget;
        Texture2D[] billFronts, billBacks;

        Texture2D BillFront(int denomination) => Bills(ref billFronts, "")[Array.IndexOf(Denominations, denomination)];
        Texture2D BillBack(int denomination) => Bills(ref billBacks, " Back")[Array.IndexOf(Denominations, denomination)];

        static Texture2D[] Bills(ref Texture2D[] cache, string suffix)
        {
            if (cache != null) return cache;
            cache = new Texture2D[BillFiles.Length];
            for (int i = 0; i < BillFiles.Length; i++) cache[i] = Resources.Load<Texture2D>("Art/MonopolySet/" + BillFiles[i] + suffix);
            return cache;
        }

        /// <summary>The bills a payment is shown as: the fewest bills, largest first, at most <see cref="MaxFlyingBills"/>.</summary>
        static List<int> BillsFor(int amount)
        {
            var bills = new List<int>();
            foreach (int d in Denominations)
                while (amount >= d && bills.Count < MaxFlyingBills)
                {
                    bills.Add(d);
                    amount -= d;
                }
            return bills;
        }

        /// <summary>
        /// How a player would hold their cash, counts per denomination (largest first): change first, as in the
        /// official starting hand, then the rest in the largest bills. $1500 comes out exactly as the starting hand.
        /// </summary>
        static int[] Hand(int cash)
        {
            var counts = new int[Denominations.Length];
            for (int i = Denominations.Length - 1; i >= 0; i--)
            {
                int take = Mathf.Min(StartingHand[i], cash / Denominations[i]);
                counts[i] = take;
                cash -= take * Denominations[i];
            }
            for (int i = 0; i < Denominations.Length; i++)
            {
                counts[i] += cash / Denominations[i];
                cash %= Denominations[i];
            }
            return counts;
        }

        /// <summary>
        /// Money changed hands in the event now playing: fly the bills from payer to payee (-1 is the Bank, at the top
        /// of the screen), float the amount off both cards, and let the cash counters run to the new totals.
        /// </summary>
        void OnMoneyMoved(int from, int to, int amount)
        {
            SyncCashTargets();
            var bills = BillsFor(amount);
            float now = Time.time;
            for (int b = 0; b < bills.Count; b++) flights.Add((from, to, now + b * BillStagger, bills[b]));
            if (from >= 0) popups.Add((from, -amount, now));
            if (to >= 0) popups.Add((to, amount, now + FlightTime + (bills.Count - 1) * BillStagger));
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

        /// <summary>Where money goes to and from the Bank: the middle of the screen's top edge.</summary>
        Vector2 BankSpot => new Vector2(W / 2f, 60f);

        void DrawMoneyFlights()
        {
            var bank = BankSpot;
            for (int n = flights.Count - 1; n >= 0; n--)
            {
                var (from, to, start, denomination) = flights[n];
                float t = (Time.time - start) / FlightTime;
                if (t < 0f) continue;
                if (t >= 1f)
                {
                    flights.RemoveAt(n);
                    continue;
                }
                var a = from >= 0 && cardRects.TryGetValue(from, out var ra) ? ra.center : bank;
                var b = to >= 0 && cardRects.TryGetValue(to, out var rb) ? rb.center : bank;
                // An arc up and over, a little bigger in the middle of the flight, turning and flipping as it goes.
                float e = Mathf.SmoothStep(0f, 1f, t);
                var p = Vector2.Lerp(a, b, e) + Vector2.down * (Mathf.Sin(t * Mathf.PI) * 170f) + Vector2.right * (Mathf.Sin(t * Mathf.PI) * (n % 3 - 1) * 50f);
                // Flying bills are drawn large (about 1.5 to 2.1 times the base size, biggest mid-flight).
                float scale = 1.5f + 0.6f * Mathf.Sin(t * Mathf.PI);
                float flip = Mathf.Cos(t * Mathf.PI * 2f);
                float alpha = Mathf.Clamp01((1f - t) * 6f);
                DrawBill(p, denomination, scale, Mathf.Sin(t * 9f + n) * 18f, flip, alpha);
            }
            DrawMoneyPopups();
        }

        /// <summary>
        /// One bill centered on <paramref name="center"/>: <paramref name="flip"/> runs from 1 (front) through 0 (edge
        /// on) to -1 (back), squeezing its width like a card turning over.
        /// </summary>
        void DrawBill(Vector2 center, int denomination, float scale, float angle, float flip = 1f, float alpha = 1f)
        {
            float w = BillW * scale * Mathf.Max(0.06f, Mathf.Abs(flip)), h = BillH * scale;
            var r = new Rect(center.x - w / 2f, center.y - h / 2f, w, h);
            var saved = GUI.matrix;
            Rotate(angle, center);
            Fill(new Rect(r.x + 2f, r.y + 4f, r.width, r.height), new Color(0f, 0f, 0f, 0.25f * alpha), 2f);
            var art = flip >= 0f ? BillFront(denomination) : BillBack(denomination);
            if (art != null) GUI.DrawTexture(r, art, ScaleMode.StretchToFill, false, 0f, new Color(1f, 1f, 1f, alpha), 0f, 2f);
            else
            {
                Fill(r, new Color(0.66f, 0.85f, 0.58f, alpha), 2f);
                if (flip >= 0f) GUI.Label(r, Money(denomination), Style(bold, 13, TextAnchor.MiddleCenter, color: new Color(0.12f, 0.32f, 0.12f)));
            }
            Outline(r, new Color(0f, 0f, 0f, 0.35f * alpha), 1f);
            GUI.matrix = saved;
        }

        /// <summary>"+$200" rising green off the card that got paid, "-$50" red off the one that paid.</summary>
        void DrawMoneyPopups()
        {
            for (int n = popups.Count - 1; n >= 0; n--)
            {
                var (player, amount, start) = popups[n];
                float t = (Time.time - start) / PopupTime;
                if (t < 0f) continue;
                if (t >= 1f || !cardRects.TryGetValue(player, out var card))
                {
                    popups.RemoveAt(n);
                    continue;
                }
                float rise = Mathf.Sqrt(t) * 64f, alpha = t < 0.75f ? 1f : (1f - t) / 0.25f;
                var color = amount >= 0 ? new Color(0.55f, 1f, 0.55f, alpha) : new Color(1f, 0.5f, 0.45f, alpha);
                var r = new Rect(card.x - 40f, card.y - 50f - rise, card.width + 80f, 50f);
                // Scale in quickly so it pops.
                var saved = GUI.matrix;
                ScaleAround(Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(t * 6f)), r.center);
                string text = (amount >= 0 ? "+" : "-") + Money(Mathf.Abs(amount));
                GUI.Label(new Rect(r.x + 2f, r.y + 3f, r.width, r.height), text, Style(money, 42, TextAnchor.MiddleCenter, color: new Color(0f, 0f, 0f, 0.55f * alpha)));
                GUI.Label(r, text, Style(money, 42, TextAnchor.MiddleCenter, color: color));
                GUI.matrix = saved;
            }
        }

        /// <summary>A small fanned stack of three bills, for the cash row of a player card.</summary>
        void BillStackIcon(Vector2 center, float scale)
        {
            DrawBill(center + new Vector2(-6f, 2f) * scale, 20, scale * 0.42f, -14f);
            DrawBill(center + new Vector2(0f, 0f) * scale, 100, scale * 0.42f, -2f);
            DrawBill(center + new Vector2(6f, -2f) * scale, 500, scale * 0.42f, 10f);
        }

        /// <summary>
        /// A player's cash as a hand of Monopoly money, shown above their card on hover: one pile per denomination
        /// (bills offset so you can see how many) with the count under it.
        /// </summary>
        void DrawHand(Rect card, int player)
        {
            var counts = Hand(S.Player(player).Cash);
            int piles = 0;
            foreach (int c in counts) if (c > 0) piles++;
            if (piles == 0) return;

            const float pileW = 62f, pileGap = 8f;
            float w = piles * (pileW + pileGap) - pileGap + 28f;
            var r = new Rect(Mathf.Clamp(card.center.x - w / 2f, 8f, W - w - 8f), card.y - 148f, w, 132f);
            Shadow(r, 10f, 6f, 3f);
            GlassRim(r, 10f, 3f);
            Gradient(r, new Color(0.17f, 0.50f, 0.33f, 0.97f), new Color(0.08f, 0.32f, 0.20f, 0.97f), 10f);
            GUI.Label(new Rect(r.x, r.y + 4f, r.width, 22f), $"{S.Player(player).Name}'s money", Style(bold, 15, TextAnchor.MiddleCenter));

            float x = r.x + 14f;
            for (int i = 0; i < Denominations.Length; i++)
            {
                if (counts[i] == 0) continue;
                int shown = Mathf.Min(counts[i], 6);
                var top = new Vector2(x + pileW / 2f, r.y + 54f);
                // Pile drawn bottom bill first, each one nudged up and to the side.
                for (int k = shown - 1; k >= 0; k--)
                    DrawBill(top + new Vector2(k * 2.5f, k * 3.5f), Denominations[i], 0.78f, (k % 2 == 0 ? -3f : 3f));
                GUI.Label(new Rect(x - 4f, r.yMax - 46f, pileW + 8f, 20f), Money(Denominations[i]), Style(small, 12, TextAnchor.MiddleCenter, FontStyle.Bold, Gold));
                GUI.Label(new Rect(x - 4f, r.yMax - 28f, pileW + 8f, 22f), "x" + counts[i], Style(bold, 16, TextAnchor.MiddleCenter));
                x += pileW + pileGap;
            }
        }

        /// <summary>The bills making up an amount, fanned out in a row centered on <paramref name="center"/>.</summary>
        void DrawBillFan(Vector2 center, int amount, float scale)
        {
            var bills = BillsFor(amount);
            if (bills.Count == 0) return;
            float spread = Mathf.Min(34f, 220f / bills.Count) * scale;
            for (int i = 0; i < bills.Count; i++)
            {
                float k = i - (bills.Count - 1) / 2f;
                DrawBill(center + new Vector2(k * spread, Mathf.Abs(k) * 3f * scale), bills[i], scale, k * 7f);
            }
        }
    }
}
