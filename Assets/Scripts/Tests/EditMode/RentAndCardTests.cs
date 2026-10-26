using NUnit.Framework;

namespace Monopoly.Core.Tests
{
    public class RentAndCardTests
    {
        [Test]
        public void ColorSetDoublesUnimprovedRent()
        {
            var g = new TestGame();
            g.Give(1, 3);
            Assert.AreEqual(4, g.Engine.Rent(3));
            g.Give(1, 1);
            Assert.AreEqual(8, g.Engine.Rent(3));

            g.Roll(0, 1, 2);
            Assert.AreEqual(1492, g.P(0).Cash);
            Assert.AreEqual(1508, g.P(1).Cash);
        }

        [Test]
        public void HousesHotelsAndMortgagesChangeRent()
        {
            var g = new TestGame();
            g.Give(1, 37, 39);
            g.Deed(39).Buildings = 3;
            Assert.AreEqual(1400, g.Engine.Rent(39));
            g.Deed(39).Buildings = 5;
            Assert.AreEqual(2000, g.Engine.Rent(39));

            g.Deed(37).Mortgaged = true;
            Assert.AreEqual(0, g.Engine.Rent(37));
        }

        [Test]
        public void MortgagedLotStillLeavesColorSetDoubleOnTheOther()
        {
            var g = new TestGame();
            g.Give(1, 37, 39);
            g.Deed(37).Mortgaged = true;
            Assert.AreEqual(100, g.Engine.Rent(39));
        }

        [Test]
        public void RailroadRentCountsMortgagedRailroads()
        {
            var g = new TestGame();
            g.Give(1, 5, 15, 25);
            g.Deed(15).Mortgaged = true;
            Assert.AreEqual(100, g.Engine.Rent(5));
        }

        [Test]
        public void UtilityRentUsesTheMovementRoll()
        {
            var g = new TestGame();
            g.Give(1, 12);
            g.P(0).Position = 9;
            g.Roll(0, 1, 2);
            Assert.AreEqual(1500 - 12, g.P(0).Cash);

            g.EndTurn(0);
            g.Roll(1, 4, 6);
            g.EndTurn(1);

            g.Give(1, 28);
            g.P(0).Position = 25;
            g.Roll(0, 1, 2);
            Assert.AreEqual(1488 - 30, g.P(0).Cash);
        }

        [Test]
        public void NearestRailroadCardChargesDoubleRent()
        {
            var g = new TestGame();
            g.Give(1, 15);
            g.TopCard("C5");
            g.P(0).Position = 3;
            g.Roll(0, 1, 3); // Chance at 7 -> Pennsylvania Railroad
            Assert.AreEqual(15, g.P(0).Position);
            Assert.AreEqual(1450, g.P(0).Cash);
            Assert.AreEqual(1550, g.P(1).Cash);
        }

        [Test]
        public void NearestRailroadFromLastChancePassesGo()
        {
            var g = new TestGame();
            g.TopCard("C5");
            g.P(0).Position = 33;
            g.Roll(0, 1, 2); // Chance at 36 -> Reading Railroad, passing GO
            Assert.AreEqual(5, g.P(0).Position);
            Assert.AreEqual(1700, g.P(0).Cash);
            Assert.AreEqual(TurnPhase.AwaitingBuyDecision, g.State.Phase);
        }

        [Test]
        public void NearestUtilityCardRollsAgainAndPaysTenTimes()
        {
            var g = new TestGame();
            g.Give(1, 12);
            g.TopCard("C7");
            g.P(0).Position = 3;
            g.Dice.Push(1, 3); // movement to Chance at 7
            g.Dice.Push(2, 3); // the fresh roll for utility rent
            g.Ok(0, GameAction.Of(ActionType.Roll));
            Assert.AreEqual(12, g.P(0).Position);
            Assert.AreEqual(1450, g.P(0).Cash);
        }

        [Test]
        public void GoBackThreeFromLastChanceChainsIntoCommunityChest()
        {
            var g = new TestGame();
            g.TopCard("C10");
            g.TopCard("CC2");
            g.P(0).Position = 33;
            g.Roll(0, 1, 2);
            Assert.AreEqual(33, g.P(0).Position);
            Assert.AreEqual(1700, g.P(0).Cash);
        }

        [Test]
        public void BirthdayCollectsFromEveryPlayer()
        {
            var g = new TestGame(3);
            g.TopCard("CC9");
            g.Roll(0, 1, 1);
            Assert.AreEqual(1520, g.P(0).Cash);
            Assert.AreEqual(1490, g.P(1).Cash);
            Assert.AreEqual(1490, g.P(2).Cash);
        }

        [Test]
        public void ChairmanPaysEveryPlayer()
        {
            var g = new TestGame(4);
            g.TopCard("C15");
            g.P(0).Position = 3;
            g.Roll(0, 1, 3);
            Assert.AreEqual(1350, g.P(0).Cash);
            Assert.AreEqual(1550, g.P(3).Cash);
        }

        [Test]
        public void RepairsCountHousesAndHotelsSeparately()
        {
            var g = new TestGame();
            g.Give(0, 1, 3);
            g.Deed(1).Buildings = 5;
            g.Deed(3).Buildings = 4;
            g.TopCard("C12");
            g.P(0).Position = 3;
            g.Roll(0, 1, 3);
            Assert.AreEqual(1500 - 4 * 25 - 100, g.P(0).Cash);
        }

        [Test]
        public void TaxesGoToTheFreeParkingPotOnlyWithTheHouseRule()
        {
            var g = new TestGame(2, new HouseRules { FreeParkingPot = true });
            g.Roll(0, 1, 3); // Income Tax
            Assert.AreEqual(1300, g.P(0).Cash);
            Assert.AreEqual(200, g.State.FreeParkingPot);
            g.EndTurn(0);
            g.P(1).Position = 10;
            g.Roll(1, 4, 6);
            Assert.AreEqual(1700, g.P(1).Cash);
            Assert.AreEqual(0, g.State.FreeParkingPot);
        }
    }
}
