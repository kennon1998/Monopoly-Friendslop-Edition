using NUnit.Framework;

namespace Monopoly.Core.Tests
{
    public class MovementAndJailTests
    {
        [Test]
        public void DataLoadsTheFullBoard()
        {
            var data = TestGame.Data;
            Assert.AreEqual(40, data.Spaces.Count);
            Assert.AreEqual(28, data.Deeds.Count);
            Assert.AreEqual(16, data.ChanceCards.Count);
            Assert.AreEqual(16, data.CommunityChestCards("Classic2008").Count);
            Assert.AreEqual(4, data.GroupMembers("Railroad").Count);
            Assert.AreEqual(2, data.GroupMembers("DarkBlue").Count);
            Assert.AreEqual(193, data.Deed(37).Unmortgage);
        }

        [Test]
        public void NewGameDealsStartingCashAndBank()
        {
            var g = new TestGame(4);
            Assert.AreEqual(1500, g.P(3).Cash);
            Assert.AreEqual(32, g.State.BankHouses);
            Assert.AreEqual(12, g.State.BankHotels);
            Assert.AreEqual(16, g.State.ChanceDeck.Count);
            Assert.AreEqual(TurnPhase.PreRoll, g.State.Phase);
        }

        [Test]
        public void RollMovesAndOffersUnownedProperty()
        {
            var g = new TestGame();
            g.Roll(0, 1, 2);
            Assert.AreEqual(3, g.P(0).Position);
            Assert.AreEqual(TurnPhase.AwaitingBuyDecision, g.State.Phase);
            g.Rejected(0, GameAction.Of(ActionType.EndTurn));
            g.Ok(0, GameAction.Of(ActionType.Buy));
            Assert.AreEqual(1440, g.P(0).Cash);
            Assert.AreEqual(0, g.Deed(3).Owner);
            g.EndTurn(0);
            Assert.AreEqual(1, g.State.CurrentPlayer);
        }

        [Test]
        public void OnlyTheCurrentPlayerCanRoll()
        {
            var g = new TestGame();
            g.Dice.Push(1, 2);
            g.Rejected(1, GameAction.Of(ActionType.Roll));
        }

        [Test]
        public void PassingGoPaysSalary()
        {
            var g = new TestGame();
            g.P(0).Position = 36;
            g.Roll(0, 2, 3);
            Assert.AreEqual(1, g.P(0).Position);
            Assert.AreEqual(1700, g.P(0).Cash);
        }

        [Test]
        public void DoublesRollAgainAndThirdDoublesGoesToJail()
        {
            var g = new TestGame();
            g.Roll(0, 3, 3); // Oriental Avenue
            g.Ok(0, GameAction.Of(ActionType.Buy));
            Assert.IsTrue(g.State.CanRollAgain);
            g.Rejected(0, GameAction.Of(ActionType.EndTurn));

            g.Roll(0, 2, 2); // Just Visiting
            Assert.AreEqual(10, g.P(0).Position);
            Assert.IsFalse(g.P(0).InJail);

            g.Roll(0, 1, 1); // third doubles: jail without moving to 12
            Assert.IsTrue(g.P(0).InJail);
            Assert.AreEqual(10, g.P(0).Position);
            Assert.IsFalse(g.State.CanRollAgain);
            g.EndTurn(0);
        }

        [Test]
        public void GoToJailSpaceCancelsDoublesAndPaysNoSalary()
        {
            var g = new TestGame();
            g.P(0).Position = 26;
            g.Roll(0, 2, 2);
            Assert.IsTrue(g.P(0).InJail);
            Assert.AreEqual(10, g.P(0).Position);
            Assert.AreEqual(1500, g.P(0).Cash);
            Assert.IsFalse(g.State.CanRollAgain);
        }

        [Test]
        public void JailFailedRollEndsTurn()
        {
            var g = new TestGame();
            g.P(0).InJail = true;
            g.P(0).Position = 10;
            g.Roll(0, 1, 2);
            Assert.IsTrue(g.P(0).InJail);
            Assert.AreEqual(1, g.P(0).JailTurns);
            Assert.AreEqual(10, g.P(0).Position);
            g.EndTurn(0);
        }

        [Test]
        public void JailDoublesLeaveAndMoveWithoutExtraRoll()
        {
            var g = new TestGame();
            g.P(0).InJail = true;
            g.P(0).Position = 10;
            g.Roll(0, 2, 2);
            Assert.IsFalse(g.P(0).InJail);
            Assert.AreEqual(14, g.P(0).Position);
            g.Ok(0, GameAction.Of(ActionType.Buy));
            Assert.IsFalse(g.State.CanRollAgain);
            g.EndTurn(0);
        }

        [Test]
        public void ThirdFailedJailRollPaysFineAndMoves()
        {
            var g = new TestGame();
            g.P(0).InJail = true;
            g.P(0).Position = 10;
            g.P(0).JailTurns = 2;
            g.Rejected(0, GameAction.Of(ActionType.PayJailFine)); // third turn: must roll first
            g.Roll(0, 1, 2);
            Assert.IsFalse(g.P(0).InJail);
            Assert.AreEqual(13, g.P(0).Position);
            Assert.AreEqual(1450, g.P(0).Cash);
            Assert.AreEqual(TurnPhase.AwaitingBuyDecision, g.State.Phase);
        }

        [Test]
        public void ThirdFailedJailRollUsesAHeldCardInsteadOfTheFine()
        {
            var g = new TestGame();
            g.P(0).InJail = true;
            g.P(0).Position = 10;
            g.P(0).JailTurns = 2;
            g.P(0).JailCards.Add("C9");
            g.Roll(0, 1, 2);
            Assert.IsFalse(g.P(0).InJail);
            Assert.AreEqual(13, g.P(0).Position);
            Assert.AreEqual(1500, g.P(0).Cash);
            Assert.IsEmpty(g.P(0).JailCards);
        }

        [Test]
        public void PayingTheFineThenDoublesGrantsAnotherRoll()
        {
            var g = new TestGame();
            g.P(0).InJail = true;
            g.P(0).Position = 10;
            g.Ok(0, GameAction.Of(ActionType.PayJailFine));
            Assert.AreEqual(1450, g.P(0).Cash);
            g.Roll(0, 5, 5); // Free Parking
            Assert.AreEqual(20, g.P(0).Position);
            Assert.IsTrue(g.State.CanRollAgain);
        }

        [Test]
        public void JailCardIsHeldOutOfTheDeckAndReturnedWhenUsed()
        {
            var g = new TestGame();
            g.TopCard("C9");
            g.P(0).Position = 3;
            g.Roll(0, 1, 3); // Chance at 7
            CollectionAssert.Contains(g.P(0).JailCards, "C9");
            Assert.AreEqual(15, g.State.ChanceDeck.Count);
            g.EndTurn(0);
            g.Roll(1, 4, 6);
            g.EndTurn(1);

            g.P(0).InJail = true;
            g.P(0).Position = 10;
            g.Ok(0, GameAction.Of(ActionType.UseJailCard));
            Assert.IsFalse(g.P(0).InJail);
            Assert.AreEqual(16, g.State.ChanceDeck.Count);
            Assert.AreEqual("C9", g.State.ChanceDeck[15]);
        }
    }
}
