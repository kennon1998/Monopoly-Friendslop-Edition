using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Monopoly.Core.Tests
{
    public class BankruptcyAndStateTests
    {
        [Test]
        public void UnaffordableRentWaitsForTheDebtorToRaiseMoney()
        {
            var g = new TestGame();
            g.Give(1, 5);
            g.Give(0, 37);
            g.P(0).Cash = 10;
            g.Roll(0, 2, 3);

            Assert.AreEqual(1, g.State.Debts.Count);
            g.Rejected(0, GameAction.Of(ActionType.EndTurn));

            g.Ok(0, GameAction.OnDeed(ActionType.Mortgage, 37));
            Assert.AreEqual(0, g.State.Debts.Count);
            Assert.AreEqual(10 + 175 - 25, g.P(0).Cash);
            Assert.AreEqual(1525, g.P(1).Cash);
            g.EndTurn(0);
        }

        [Test]
        public void BankruptcyToAPlayerHandsOverEverything()
        {
            var g = new TestGame(3);
            g.Give(1, 37, 39);
            g.Deed(39).Buildings = 5;
            g.Give(0, 1);
            g.Deed(1).Mortgaged = true;
            g.P(0).Cash = 10;
            g.P(0).JailCards.Add("C9");
            g.P(0).Position = 36;

            g.Roll(0, 1, 2); // Boardwalk with a hotel: $2000
            g.Ok(0, GameAction.Of(ActionType.DeclareBankruptcy));

            Assert.IsTrue(g.P(0).Bankrupt);
            Assert.AreEqual(1510, g.P(1).Cash);
            Assert.AreEqual(1, g.Deed(1).Owner);
            CollectionAssert.Contains(g.P(1).JailCards, "C9");

            // The creditor must settle the mortgaged deed before play moves on.
            Assert.AreEqual(0, g.State.CurrentPlayer);
            g.Ok(1, new GameAction { Type = ActionType.ResolveMortgageTransfer, DeedIndex = 1, Lift = true });
            Assert.AreEqual(1510 - 33, g.P(1).Cash);
            Assert.AreEqual(1, g.State.CurrentPlayer);
            Assert.AreEqual(TurnPhase.PreRoll, g.State.Phase);
        }

        [Test]
        public void BankruptcyToTheBankAuctionsEveryDeed()
        {
            var g = new TestGame(3);
            g.Give(0, 1, 3);
            g.Deed(3).Buildings = 1;
            g.Deed(1).Buildings = 1;
            g.P(0).Cash = 0;

            g.Roll(0, 1, 3); // Income Tax $200, can raise only 25 + 25 + 30 + 30
            g.Ok(0, GameAction.Of(ActionType.DeclareBankruptcy));
            Assert.AreEqual(34, g.State.BankHouses); // both houses returned (the setup never took them from the Bank)
            Assert.AreEqual(1, g.State.Auction.DeedIndex);
            Assert.AreEqual(1, g.State.AuctionQueue.Count);

            g.Ok(1, GameAction.BidOf(10));
            g.Ok(2, GameAction.Of(ActionType.PassAuction));
            Assert.AreEqual(1, g.Deed(1).Owner);
            Assert.IsFalse(g.Deed(1).Mortgaged);

            Assert.AreEqual(3, g.State.Auction.DeedIndex);
            g.Ok(1, GameAction.Of(ActionType.PassAuction));
            g.Ok(2, GameAction.Of(ActionType.PassAuction));
            Assert.AreEqual(GameEngine.Bank, g.Deed(3).Owner);

            Assert.AreEqual(1, g.State.CurrentPlayer);
            Assert.AreEqual(TurnPhase.PreRoll, g.State.Phase);
        }

        [Test]
        public void LastPlayerStandingWins()
        {
            var g = new TestGame();
            g.P(0).Cash = 0;
            g.Roll(0, 1, 3);
            g.Ok(0, GameAction.Of(ActionType.DeclareBankruptcy));
            Assert.AreEqual(TurnPhase.GameOver, g.State.Phase);
            Assert.AreEqual(1, g.State.Winner);
            g.Rejected(1, GameAction.Of(ActionType.Roll));
        }

        [Test]
        public void StateSurvivesAJsonRoundTrip()
        {
            var g = new TestGame(3);
            g.Roll(0, 1, 2);
            g.Ok(0, GameAction.Of(ActionType.DeclineBuy));
            g.Ok(1, GameAction.BidOf(30));

            string json = JsonConvert.SerializeObject(g.State);
            var copy = JsonConvert.DeserializeObject<GameState>(json);
            Assert.AreEqual(json, JsonConvert.SerializeObject(copy));

            var dice = new ScriptedDice();
            var engine = new GameEngine(TestGame.Data, copy, dice, new SystemRandom(1));
            Assert.IsTrue(engine.Apply(0, GameAction.Of(ActionType.PassAuction)).Ok);
            Assert.IsTrue(engine.Apply(2, GameAction.Of(ActionType.PassAuction)).Ok);
            Assert.AreEqual(1, copy.Deed(3).Owner);
        }

        [Test]
        public void ActionsSurviveAJsonRoundTrip()
        {
            var action = new GameAction { Type = ActionType.ProposeTrade, Trade = new TradeOffer { To = 2, GiveCash = 50 } };
            var copy = JsonConvert.DeserializeObject<GameAction>(JsonConvert.SerializeObject(action));
            Assert.AreEqual(ActionType.ProposeTrade, copy.Type);
            Assert.AreEqual(50, copy.Trade.GiveCash);
        }

        [Test]
        public void BankruptcyIsAllowedEvenWhenTheDebtCouldBePaid()
        {
            var g = new TestGame();
            g.Give(1, 5);
            g.Give(0, 37);
            g.P(0).Cash = 10;
            g.Roll(0, 2, 3);

            Assert.AreEqual(1, g.State.Debts.Count);
            Assert.Greater(g.Engine.MaxRaisable(0), g.State.Debts[0].Total); // could mortgage Park Place
            g.Ok(0, GameAction.Of(ActionType.DeclareBankruptcy));
            Assert.IsTrue(g.P(0).Bankrupt);
            Assert.AreEqual(1, g.Deed(37).Owner);
            Assert.AreEqual(TurnPhase.GameOver, g.State.Phase);
            Assert.AreEqual(1, g.State.Winner);
        }

        [Test]
        public void AnyoneCanGiveUpWithoutADebtAndTheBankTakesEverything()
        {
            var g = new TestGame(3);
            g.Give(1, 1, 3);
            g.Ok(1, GameAction.Of(ActionType.DeclareBankruptcy));
            Assert.IsTrue(g.P(1).Bankrupt);
            Assert.AreEqual(0, g.P(1).Cash);
            Assert.AreEqual(-1, g.Deed(1).Owner);
            CollectionAssert.AreEquivalent(new[] { 1, 3 }, g.State.AuctionQueue.Concat(g.State.Auction != null ? new[] { g.State.Auction.DeedIndex } : new int[0]));
            Assert.AreEqual(TurnPhase.PreRoll, g.State.Phase);
        }
    }
}
