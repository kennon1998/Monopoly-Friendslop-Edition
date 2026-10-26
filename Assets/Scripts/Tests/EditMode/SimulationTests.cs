using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Monopoly.Core.Tests
{
    /// <summary>
    /// Plays whole games with simple bots and checks invariants after every action: no stuck states,
    /// no negative cash, and every house and hotel accounted for.
    /// </summary>
    public class SimulationTests
    {
        const int Games = 200;
        const int MaxSteps = 4000;

        [Test]
        public void RandomGamesNeverGetStuckOrBreakInvariants()
        {
            int finished = 0;
            for (int seed = 1; seed <= Games; seed++)
            {
                if (PlayGame(seed)) finished++;
            }
            Assert.Greater(finished, Games / 4, "Too few simulated games reached a winner");
        }

        static bool PlayGame(int seed)
        {
            var rng = new Random(seed);
            int players = 2 + seed % 5;
            var names = Enumerable.Range(0, players).Select(i => "Bot" + i).ToList();
            var engine = GameEngine.NewGame(TestGame.Data, names, new SystemRandom(seed), new SystemRandom(seed * 7));
            var s = engine.State;

            for (int step = 0; step < MaxSteps; step++)
            {
                if (s.Phase == TurnPhase.GameOver) return true;
                var (pid, action) = ChooseAction(engine, rng);
                var result = engine.Apply(pid, action);
                Assert.IsTrue(result.Ok, $"seed {seed} step {step}: {action.Type} by {pid} rejected: {result.Error}");
                CheckInvariants(engine, seed, step);
            }
            return false;
        }

        static (int, GameAction) ChooseAction(GameEngine engine, Random rng)
        {
            var s = engine.State;
            var data = engine.Data;

            if (s.Debts.Count > 0)
            {
                int debtor = s.Debts[0].Debtor;
                return (debtor, RaiseMoney(engine, debtor));
            }

            if (s.Auction != null)
            {
                var a = s.Auction;
                var bidder = s.ActivePlayers.First(p => !a.Passed.Contains(p.Id) && p.Id != a.HighBidder);
                int bid = engine.MinimumBid;
                bool wants = bid <= data.Deed(a.DeedIndex).Price * 1.2 && bidder.Cash >= bid + 100 && rng.NextDouble() < 0.6;
                return (bidder.Id, wants ? GameAction.BidOf(bid + rng.Next(0, 20)) : GameAction.Of(ActionType.PassAuction));
            }

            if (s.MortgageTransfers.Count > 0)
            {
                var m = s.MortgageTransfers[0];
                bool lift = s.Player(m.Player).Cash >= data.Deed(m.DeedIndex).Unmortgage + 200;
                return (m.Player, new GameAction { Type = ActionType.ResolveMortgageTransfer, DeedIndex = m.DeedIndex, Lift = lift });
            }

            if (s.Trades.Count > 0)
            {
                var t = s.Trades[0];
                return (t.To, GameAction.OnTrade(rng.NextDouble() < 0.5 ? ActionType.AcceptTrade : ActionType.RejectTrade, t.Id));
            }

            var me = s.Player(s.CurrentPlayer);
            switch (s.Phase)
            {
                case TurnPhase.AwaitingBuyDecision:
                    bool buy = me.Cash >= data.Deed(s.PendingPurchase).Price + 50 && rng.NextDouble() < 0.8;
                    return (me.Id, GameAction.Of(buy ? ActionType.Buy : ActionType.DeclineBuy));

                case TurnPhase.PreRoll:
                    if (me.InJail && me.JailCards.Count > 0) return (me.Id, GameAction.Of(ActionType.UseJailCard));
                    if (me.InJail && me.JailTurns < 2 && me.Cash > 300 && rng.NextDouble() < 0.5) return (me.Id, GameAction.Of(ActionType.PayJailFine));
                    return (me.Id, GameAction.Of(ActionType.Roll));

                default:
                    var optional = OptionalAction(engine, me, rng);
                    if (optional != null) return (me.Id, optional);
                    return (me.Id, GameAction.Of(s.CanRollAgain ? ActionType.Roll : ActionType.EndTurn));
            }
        }

        /// <summary>Building, unmortgaging or trading, but only when the move is legal.</summary>
        static GameAction OptionalAction(GameEngine engine, PlayerState me, Random rng)
        {
            var s = engine.State;
            var data = engine.Data;
            double roll = rng.NextDouble();

            if (roll < 0.3)
            {
                foreach (var deed in s.DeedsOwnedBy(me.Id).OrderBy(_ => rng.Next()))
                {
                    var d = data.Deed(deed.Index);
                    if (d.Kind != SpaceType.Property || me.Cash < d.HouseCost + 150 || deed.Buildings == 5) continue;
                    var group = data.GroupMembers(d.Group).Select(i => s.Deed(i)).ToList();
                    if (group.Any(g => g.Owner != me.Id || g.Mortgaged)) continue;
                    if (deed.Buildings > group.Min(g => g.Buildings)) continue;
                    if (deed.Buildings < 4 ? s.BankHouses == 0 : s.BankHotels == 0) continue;
                    return GameAction.OnDeed(ActionType.Build, deed.Index);
                }
            }
            else if (roll < 0.4)
            {
                var mortgaged = s.DeedsOwnedBy(me.Id).FirstOrDefault(d => d.Mortgaged && me.Cash >= data.Deed(d.Index).Unmortgage + 300
                                                                          && s.MortgageTransfers.All(m => m.DeedIndex != d.Index));
                if (mortgaged != null) return GameAction.OnDeed(ActionType.Unmortgage, mortgaged.Index);
            }
            else if (roll < 0.43)
            {
                var partner = s.ActivePlayers.Where(p => p.Id != me.Id).OrderBy(_ => rng.Next()).FirstOrDefault();
                var wanted = partner == null ? null : s.DeedsOwnedBy(partner.Id).FirstOrDefault(d =>
                    data.GroupMembers(data.Deed(d.Index).Group).All(i => s.Deed(i).Buildings == 0));
                int price = wanted == null ? 0 : data.Deed(wanted.Index).Price;
                if (wanted != null && me.Cash >= price)
                    return new GameAction { Type = ActionType.ProposeTrade, Trade = new TradeOffer { To = partner.Id, GiveCash = price, GetDeeds = new List<int> { wanted.Index } } };
            }
            return null;
        }

        static GameAction RaiseMoney(GameEngine engine, int pid)
        {
            var s = engine.State;
            var data = engine.Data;
            var owned = s.DeedsOwnedBy(pid).ToList();

            var built = owned.Where(d => d.Buildings > 0).OrderByDescending(d => d.Buildings).FirstOrDefault();
            if (built != null)
            {
                var group = data.Deed(built.Index).Group;
                bool hotelStuck = built.Buildings == 5 && s.BankHouses < 4;
                return hotelStuck
                    ? new GameAction { Type = ActionType.SellAllBuildingsInGroup, Group = group }
                    : GameAction.OnDeed(ActionType.SellBuilding, built.Index);
            }

            var unmortgaged = owned.FirstOrDefault(d => !d.Mortgaged);
            if (unmortgaged != null) return GameAction.OnDeed(ActionType.Mortgage, unmortgaged.Index);

            return GameAction.Of(ActionType.DeclareBankruptcy);
        }

        static void CheckInvariants(GameEngine engine, int seed, int step)
        {
            var s = engine.State;
            string at = $"seed {seed} step {step}";
            foreach (var p in s.Players)
            {
                Assert.GreaterOrEqual(p.Cash, 0, $"{at}: {p.Name} has negative cash");
                if (p.Bankrupt) Assert.IsFalse(s.DeedsOwnedBy(p.Id).Any(), $"{at}: bankrupt {p.Name} still owns deeds");
            }

            int housesOnBoard = s.Deeds.Where(d => d.Buildings < 5).Sum(d => d.Buildings);
            int hotelsOnBoard = s.Deeds.Count(d => d.Buildings == 5);
            Assert.AreEqual(32, housesOnBoard + s.BankHouses, $"{at}: houses not conserved");
            Assert.AreEqual(12, hotelsOnBoard + s.BankHotels, $"{at}: hotels not conserved");

            foreach (var d in s.Deeds)
            {
                if (d.Buildings > 0) Assert.IsFalse(d.Mortgaged, $"{at}: mortgaged lot {d.Index} has buildings");
                if (d.Owner == GameEngine.Bank) Assert.AreEqual(0, d.Buildings, $"{at}: Bank lot {d.Index} has buildings");
            }

            int jailCards = s.Players.Sum(p => p.JailCards.Count);
            Assert.AreEqual(32, s.ChanceDeck.Count + s.CommunityChestDeckOrder.Count + jailCards, $"{at}: cards not conserved");

            // A bankrupt current player keeps the turn only until their deeds are auctioned or transferred.
            if (s.Phase != TurnPhase.GameOver && s.Player(s.CurrentPlayer).Bankrupt)
                Assert.IsTrue(s.EndTurnWhenClear && s.IsBlocked, $"{at}: bankrupt player holds the turn");
        }
    }
}
