using System.Collections.Generic;
using NUnit.Framework;

namespace Monopoly.Core.Tests
{
    public class PropertyTests
    {
        static GameAction Build(int i) => GameAction.OnDeed(ActionType.Build, i);
        static GameAction Sell(int i) => GameAction.OnDeed(ActionType.SellBuilding, i);

        [Test]
        public void DecliningStartsAnAuctionTheDeclinerCanJoin()
        {
            var g = new TestGame(3);
            g.Roll(0, 1, 2);
            g.Ok(0, GameAction.Of(ActionType.DeclineBuy));
            Assert.IsNotNull(g.State.Auction);
            g.Rejected(0, GameAction.BidOf(5)); // below the $10 start
            g.Ok(0, GameAction.BidOf(10));
            g.Ok(1, GameAction.BidOf(25));
            g.Rejected(0, GameAction.BidOf(25));
            g.Ok(2, GameAction.Of(ActionType.PassAuction));
            g.Ok(0, GameAction.Of(ActionType.PassAuction));

            Assert.IsNull(g.State.Auction);
            Assert.AreEqual(1, g.Deed(3).Owner);
            Assert.AreEqual(1475, g.P(1).Cash);
            g.EndTurn(0);
        }

        [Test]
        public void AuctionWithNoBidsLeavesDeedWithBank()
        {
            var g = new TestGame();
            g.Roll(0, 1, 2);
            g.Ok(0, GameAction.Of(ActionType.DeclineBuy));
            g.Rejected(0, GameAction.Of(ActionType.EndTurn));
            g.Ok(0, GameAction.Of(ActionType.PassAuction));
            g.Ok(1, GameAction.Of(ActionType.PassAuction));
            Assert.AreEqual(GameEngine.Bank, g.Deed(3).Owner);
            g.EndTurn(0);
        }

        [Test]
        public void HostTimerClosesAuction()
        {
            var g = new TestGame(3);
            g.Roll(0, 1, 2);
            g.Ok(0, GameAction.Of(ActionType.DeclineBuy));
            g.Ok(2, GameAction.BidOf(40));
            Assert.IsTrue(g.Engine.CloseAuction().Ok);
            Assert.AreEqual(2, g.Deed(3).Owner);
        }

        [Test]
        public void BuildingRequiresTheWholeGroupAndEvenBuilding()
        {
            var g = new TestGame();
            g.Give(0, 1);
            g.Rejected(0, Build(1));
            g.Give(0, 3);

            g.Ok(0, Build(1));
            g.Rejected(0, Build(1)); // uneven
            g.Ok(0, Build(3));
            g.Ok(0, Build(1));
            Assert.AreEqual(29, g.State.BankHouses);
            Assert.AreEqual(1350, g.P(0).Cash);

            g.Rejected(0, Sell(3)); // must sell from Mediterranean (2) first
            g.Ok(0, Sell(1));
            Assert.AreEqual(1400, g.P(0).Cash); // built this turn, so taking it back refunds the full $50
        }

        [Test]
        public void BuildingIsBlockedByAMortgageInTheGroup()
        {
            var g = new TestGame();
            g.Give(0, 1, 3);
            g.Deed(3).Mortgaged = true;
            g.Rejected(0, Build(1));
        }

        [Test]
        public void HotelNeedsFourHousesEverywhereAndReturnsHouses()
        {
            var g = new TestGame();
            g.Give(0, 1, 3);
            g.Deed(1).Buildings = 4;
            g.Deed(3).Buildings = 3;
            g.State.BankHouses = 25;
            g.Rejected(0, Build(1));
            g.Ok(0, Build(3));
            g.Ok(0, Build(1));
            Assert.AreEqual(5, g.Deed(1).Buildings);
            Assert.AreEqual(28, g.State.BankHouses);
            Assert.AreEqual(11, g.State.BankHotels);

            g.Rejected(0, Sell(3)); // hotel lot must come down first
            g.Ok(0, Sell(1));
            Assert.AreEqual(4, g.Deed(1).Buildings);
            Assert.AreEqual(12, g.State.BankHotels);
        }

        [Test]
        public void HousingShortageBlocksBuildingAndHotelBreakdown()
        {
            var g = new TestGame();
            g.Give(0, 1, 3);
            g.State.BankHouses = 0;
            g.Rejected(0, Build(1));

            g.Deed(1).Buildings = 5;
            g.Deed(3).Buildings = 5;
            g.State.BankHotels = 10;
            g.Rejected(0, Sell(1));
            g.Ok(0, new GameAction { Type = ActionType.SellAllBuildingsInGroup, Group = "Brown" });
            Assert.AreEqual(1500 + 2 * 125, g.P(0).Cash);
            Assert.AreEqual(12, g.State.BankHotels);
        }

        [Test]
        public void MortgageNeedsAnEmptyGroupAndCostsTenPercentToLift()
        {
            var g = new TestGame();
            g.Give(0, 1, 3);
            g.Deed(3).Buildings = 1;
            g.Rejected(0, GameAction.OnDeed(ActionType.Mortgage, 1));
            g.Deed(3).Buildings = 0;

            g.Ok(0, GameAction.OnDeed(ActionType.Mortgage, 1));
            Assert.AreEqual(1530, g.P(0).Cash);
            g.Ok(0, GameAction.OnDeed(ActionType.Unmortgage, 1));
            Assert.AreEqual(1497, g.P(0).Cash);
        }

        [Test]
        public void TradingAMortgagedDeedForcesLiftOrFee()
        {
            var g = new TestGame();
            g.Give(1, 5);
            g.Deed(5).Mortgaged = true;
            g.Ok(0, new GameAction { Type = ActionType.ProposeTrade, Trade = new TradeOffer { To = 1, GiveCash = 100, GetDeeds = new List<int> { 5 } } });
            int id = g.State.Trades[0].Id;
            g.Rejected(0, GameAction.OnTrade(ActionType.AcceptTrade, id));
            g.Ok(1, GameAction.OnTrade(ActionType.AcceptTrade, id));

            Assert.AreEqual(0, g.Deed(5).Owner);
            Assert.AreEqual(1600, g.P(1).Cash);
            g.Dice.Push(1, 2);
            g.Rejected(0, GameAction.Of(ActionType.Roll)); // must settle the transfer first
            g.Rejected(0, GameAction.OnDeed(ActionType.Unmortgage, 5));

            g.Ok(0, new GameAction { Type = ActionType.ResolveMortgageTransfer, DeedIndex = 5, Lift = false });
            Assert.AreEqual(1390, g.P(0).Cash);
            Assert.IsTrue(g.Deed(5).Mortgaged);
            g.Ok(0, GameAction.Of(ActionType.Roll));
        }

        [Test]
        public void CannotTradeDeedsFromAGroupWithBuildings()
        {
            var g = new TestGame();
            g.Give(1, 1, 3);
            g.Deed(1).Buildings = 1;
            g.Rejected(0, new GameAction { Type = ActionType.ProposeTrade, Trade = new TradeOffer { To = 1, GetDeeds = new List<int> { 3 } } });
        }

        [Test]
        public void CounterOfferReplacesTheOriginal()
        {
            var g = new TestGame(3);
            g.Ok(0, new GameAction { Type = ActionType.ProposeTrade, Trade = new TradeOffer { To = 1, GiveCash = 50 } });
            int original = g.State.Trades[0].Id;
            g.Rejected(2, new GameAction { Type = ActionType.ProposeTrade, Trade = new TradeOffer { To = 0, GetCash = 10, CounterOf = original } });
            g.Ok(1, new GameAction { Type = ActionType.ProposeTrade, Trade = new TradeOffer { To = 0, GetCash = 100, CounterOf = original } });
            Assert.AreEqual(1, g.State.Trades.Count);
            Assert.AreEqual(1, g.State.Trades[0].From);
            Assert.AreEqual(100, g.State.Trades[0].GetCash);
        }

        [Test]
        public void JailCardsCanBeTraded()
        {
            var g = new TestGame();
            g.P(1).JailCards.Add("CC5");
            g.State.CommunityChestDeckOrder.Remove("CC5");
            g.Ok(0, new GameAction { Type = ActionType.ProposeTrade, Trade = new TradeOffer { To = 1, GiveCash = 30, GetJailCards = new List<string> { "CC5" } } });
            g.Ok(1, GameAction.OnTrade(ActionType.AcceptTrade, g.State.Trades[0].Id));
            CollectionAssert.Contains(g.P(0).JailCards, "CC5");
            Assert.IsEmpty(g.P(1).JailCards);
        }

        [Test]
        public void TakingBackABuildingThisTurnRefundsTheFullPrice()
        {
            var g = new TestGame();
            g.Give(0, 1, 3);
            g.Ok(0, Build(1));
            g.Ok(0, Sell(1));
            Assert.AreEqual(1500, g.P(0).Cash);
            Assert.IsEmpty(g.State.BuiltThisTurn);

            g.Ok(0, Build(1));
            g.Ok(0, Build(3));
            Assert.AreEqual(1400, g.P(0).Cash);
            g.Roll(0, 1, 2); // Baltic, their own lot
            g.EndTurn(0);
            Assert.IsEmpty(g.State.BuiltThisTurn);

            // A later turn: back to the normal half price.
            g.Ok(0, Sell(1));
            Assert.AreEqual(1425, g.P(0).Cash);
        }

        [Test]
        public void TakingBackAHotelBuiltThisTurnRefundsTheHotelOnly()
        {
            var g = new TestGame();
            g.Give(0, 1, 3);
            g.Deed(1).Buildings = 4;
            g.Deed(3).Buildings = 4;
            g.State.BankHouses = 24;
            g.Ok(0, Build(1));
            Assert.AreEqual(1450, g.P(0).Cash);
            g.Ok(0, Sell(1)); // the hotel: full $50 back
            Assert.AreEqual(1500, g.P(0).Cash);
            g.Ok(0, Sell(3)); // a house from an earlier turn: half price
            Assert.AreEqual(1525, g.P(0).Cash);
        }
    }
}
