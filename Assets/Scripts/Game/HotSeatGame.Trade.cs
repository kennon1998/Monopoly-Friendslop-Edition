using System.Collections.Generic;
using System.Linq;
using Monopoly.Core;
using UnityEngine;
using static Monopoly.Game.Gui;

namespace Monopoly.Game
{
    /// <summary>
    /// Monopoly Plus style trade screen: both players side by side, each with their property grid (click a lot to
    /// add it to the deal), a cash stepper and their Get Out of Jail Free card, then red Cancel / green Propose.
    /// </summary>
    public sealed partial class HotSeatGame
    {
        string tradeHover;

        void DrawTradeWindow()
        {
            var from = S.Player(tradeFrom);
            var r = new Rect(W / 2f - 470f, 58f, 940f, 600f);
            tradeHover = null;
            // The offer being countered may have been withdrawn meanwhile: this becomes a fresh offer.
            if (counterOf > 0 && !S.Trades.Any(t => t.Id == counterOf)) counterOf = 0;

            DialogFrame(r, -1, counterOf > 0 ? "Counter-offer" : "Trade", 50f, 26);

            // Partner picker: one button per other player, with their token.
            float px = r.x + 24f;
            GUI.Label(new Rect(px, r.y + 60f, 110f, 40f), "Trade with", Style(bold, align: TextAnchor.MiddleLeft));
            px += 112f;
            foreach (var other in S.ActivePlayers.Where(x => x.Id != tradeFrom))
            {
                int id = other.Id;
                var b = new Rect(px, r.y + 58f, 150f, 44f);
                Fill(b, tradeTo == id ? Gold : new Color(0f, 0f, 0f, 0.25f), 8f);
                TokenIcon(new Rect(b.x + 2f, b.y, 44f, 44f), id);
                GUI.Label(new Rect(b.x + 46f, b.y, b.width - 50f, b.height), other.Name,
                    Style(bold, align: TextAnchor.MiddleLeft, color: tradeTo == id ? new Color(0.15f, 0.12f, 0.05f) : Color.white));
                if (GUI.Button(b, GUIContent.none, GUIStyle.none) && tradeTo != id)
                    Do(() => { tradeTo = id; counterOf = 0; getDeeds.Clear(); getCash = 0; getJailCard = false; });
                px += 158f;
            }

            var cancel = new Rect(r.x + 24f, r.yMax - 70f, 200f, 54f);
            if (tradeTo < 0)
            {
                GUI.Label(new Rect(r.x, r.y + 250f, r.width, 40f), "Choose who to trade with.", Style(dialogTitle, 22));
                if (BigButton(cancel, ActionRed, "Cancel (Esc)")) Do(() => showTrade = false);
                return;
            }

            var to = S.Player(tradeTo);
            var left = new Rect(r.x + 20f, r.y + 116f, 430f, 392f);
            var right = new Rect(r.xMax - 450f, left.y, 430f, left.height);
            TradeSide(left, from, giveDeeds, ref giveCash, ref giveJailCard);
            TradeSide(right, to, getDeeds, ref getCash, ref getJailCard);

            // Swap arrows between the two sides.
            var mid = new Vector2(r.center.x, left.center.y);
            var arrow = Style(dialogTitle, 30, color: Gold);
            GUI.Label(new Rect(mid.x - 20f, mid.y - 40f, 40f, 30f), ">", arrow);
            GUI.Label(new Rect(mid.x - 20f, mid.y + 10f, 40f, 30f), "<", arrow);

            bool empty = giveDeeds.Count == 0 && getDeeds.Count == 0 && giveCash == 0 && getCash == 0 && !giveJailCard && !getJailCard;
            if (BigButton(cancel, ActionRed, "Cancel (Esc)")) Do(() => showTrade = false);
            var propose = new Rect(r.xMax - 324f, r.yMax - 70f, 300f, 54f);
            GUI.enabled = !empty && !view.Busy;
            if (BigButton(propose, ActionGreen, counterOf > 0 ? $"Send counter to {to.Name}" : $"Propose to {to.Name}"))
            {
                var offer = new TradeOffer
                {
                    To = tradeTo,
                    GiveCash = giveCash,
                    GiveDeeds = giveDeeds.ToList(),
                    GiveJailCards = giveJailCard ? from.JailCards.Take(1).ToList() : new List<string>(),
                    GetCash = getCash,
                    GetDeeds = getDeeds.ToList(),
                    GetJailCards = getJailCard ? to.JailCards.Take(1).ToList() : new List<string>(),
                    CounterOf = counterOf,
                };
                int fromId = tradeFrom;
                Do(() =>
                {
                    if (Act(fromId, new GameAction { Type = ActionType.ProposeTrade, Trade = offer })) showTrade = false;
                });
            }
            GUI.enabled = !view.Busy;
            GUI.Label(new Rect(cancel.xMax + 10f, cancel.y, propose.x - cancel.xMax - 20f, cancel.height),
                empty ? "Click properties and add cash to build a deal"
                    : counterOf > 0 ? $"Sending this replaces {to.Name}'s offer"
                    : "The other player accepts, counters or rejects it on the right",
                Style(small, align: TextAnchor.MiddleCenter, wrap: true));

            if (tradeHover != null)
            {
                var mouse = Event.current.mousePosition;
                var size = small.CalcSize(new GUIContent(tradeHover));
                var tip = new Rect(mouse.x + 14f, mouse.y - 30f, size.x + 16f, 26f);
                Fill(tip, new Color(0.05f, 0.05f, 0.06f, 0.92f), 5f);
                GUI.Label(tip, tradeHover, centered);
            }
        }

        /// <summary>One side of the deal: header, property grid (click to add), cash stepper, jail card, and a summary.</summary>
        void TradeSide(Rect c, PlayerState p, HashSet<int> picked, ref int cash, ref bool jailCard)
        {
            Fill(c, new Color(0f, 0f, 0f, 0.18f), 10f);
            TokenIcon(new Rect(c.x + 6f, c.y + 2f, 44f, 44f), p.Id);
            GUI.Label(new Rect(c.x + 54f, c.y + 6f, c.width - 60f, 30f), $"{p.Name} gives", Style(bold, 20, TextAnchor.MiddleLeft));
            GUI.Label(new Rect(c.x + 54f, c.y + 6f, c.width - 64f, 30f), $"has {Money(p.Cash)}", Style(small, align: TextAnchor.MiddleRight));

            // The grid: one column per color group in board order, like the player cards but big enough to click.
            const float cell = 34f, gap = 7f;
            float gridW = GridGroups.Length * (cell + gap) - gap;
            var origin = new Vector2(c.center.x - gridW / 2f, c.y + 52f);
            var mouse = Event.current.mousePosition;
            for (int col = 0; col < GridGroups.Length; col++)
            {
                var members = data.GroupMembers(GridGroups[col]);
                bool groupBuilt = members.Any(m => S.Deed(m).Buildings > 0);
                for (int row = 0; row < members.Count; row++)
                {
                    int index = members[row];
                    var d = S.Deed(index);
                    var deed = data.Deed(index);
                    var box = new Rect(origin.x + col * (cell + gap), origin.y + row * (cell + gap), cell, cell);
                    if (d.Owner != p.Id)
                    {
                        Fill(box, new Color(1f, 1f, 1f, 0.08f), 4f);
                        continue;
                    }
                    // Lots in a color group with buildings can't be traded until the buildings are sold.
                    bool tradeable = !groupBuilt;
                    var color = DeedColor(deed);
                    if (d.Mortgaged || !tradeable) color = Color.Lerp(color, new Color(0.3f, 0.3f, 0.3f), 0.6f);
                    bool on = picked.Contains(index);
                    if (on) Fill(new Rect(box.x - 3f, box.y - 3f, box.width + 6f, box.height + 6f), Gold, 6f);
                    Fill(box, color, 4f);
                    string mark = d.Buildings == 5 ? "H" : d.Buildings > 0 ? d.Buildings.ToString() : d.Mortgaged ? "M" : on ? "+" : "";
                    if (mark.Length > 0) GUI.Label(box, mark, Style(iconText, 15));

                    if (box.Contains(mouse))
                        tradeHover = deed.Name + (d.Mortgaged ? " (mortgaged)" : "") + (!tradeable ? " (sell the group's buildings first)" : "");
                    if (tradeable && GUI.Button(box, GUIContent.none, GUIStyle.none))
                    {
                        if (on) picked.Remove(index);
                        else picked.Add(index);
                    }
                }
            }

            // Cash stepper.
            float y = origin.y + 4f * (cell + gap) + 8f;
            GUI.Label(new Rect(c.x + 14f, y, 80f, 40f), "Cash", Style(bold, align: TextAnchor.MiddleLeft));
            GUI.Label(new Rect(c.x + 70f, y, 110f, 40f), Money(cash), Style(money, 24, TextAnchor.MiddleCenter, color: Gold));
            float bx = c.x + 186f;
            foreach (int step in new[] { -100, -10, 10, 100 })
            {
                if (GUI.Button(new Rect(bx, y + 4f, 54f, 32f), (step > 0 ? "+" : "") + step, button))
                    cash = Mathf.Clamp(cash + step, 0, p.Cash);
                bx += 58f;
            }
            cash = Mathf.Clamp(cash, 0, p.Cash);

            // Get Out of Jail Free card.
            y += 46f;
            if (p.JailCards.Count > 0)
                jailCard = GUI.Toggle(new Rect(c.x + 14f, y, c.width - 28f, 30f), jailCard, "  Get Out of Jail Free card", button);
            else GUI.Label(new Rect(c.x + 14f, y, c.width - 28f, 30f), "No Get Out of Jail Free card", small);

            // What this side puts in.
            y += 38f;
            string summary = Describe(cash, picked, jailCard ? 1 : 0);
            GUI.Label(new Rect(c.x + 14f, y, c.width - 28f, c.yMax - y - 6f), summary == "nothing" ? "Nothing yet" : summary,
                Style(small, align: TextAnchor.UpperLeft, wrap: true));
        }

        bool BigButton(Rect r, Color color, string text)
        {
            var c = GUI.enabled ? color : Color.Lerp(color, new Color(0.35f, 0.35f, 0.35f), 0.75f);
            bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
            if (hover) GlassRim(r, 8f, 3f);
            Gradient(r, Color.Lerp(c, Color.white, hover ? 0.3f : 0.18f), Color.Lerp(c, Color.black, 0.2f), 8f);
            ShadowLabel(r, text, Style(dialogTitle, 20), 0.35f);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        /// <summary>A <see cref="BigButton"/> sized for the offer cards.</summary>
        bool SmallButton(Rect r, Color color, string text)
        {
            var c = GUI.enabled ? color : Color.Lerp(color, new Color(0.35f, 0.35f, 0.35f), 0.75f);
            bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
            if (hover) GlassRim(r, 6f, 2f);
            Gradient(r, Color.Lerp(c, Color.white, hover ? 0.3f : 0.18f), Color.Lerp(c, Color.black, 0.2f), 6f);
            ShadowLabel(r, text, Style(dialogTitle, 15), 0.35f);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }
    }
}
