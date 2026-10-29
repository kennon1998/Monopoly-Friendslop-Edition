using System.Collections.Generic;
using System.Linq;

namespace Monopoly.Core
{
    public sealed partial class GameEngine
    {
        // ---- buying and auctions ----

        void Buy(int pid)
        {
            RequireCurrent(pid);
            if (State.Phase != TurnPhase.AwaitingBuyDecision) throw new RuleException("There is nothing to buy.");
            var p = State.Player(pid);
            int index = State.PendingPurchase;
            int price = Data.Deed(index).Price;
            if (p.Cash < price) throw new RuleException($"You need ${price}. Mortgage or sell to raise money, or decline.");

            p.Cash -= price;
            State.Deed(index).Owner = pid;
            State.PendingPurchase = -1;
            State.Phase = TurnPhase.PostRoll;
            Emit(new GameEvent { Type = EventType.BoughtDeed, Player = pid, DeedIndex = index, Amount = price, Text = $"{p.Name} buys {SpaceName(index)} for ${price}" });
        }

        void DeclineBuy(int pid)
        {
            RequireCurrent(pid);
            if (State.Phase != TurnPhase.AwaitingBuyDecision) throw new RuleException("There is nothing to decline.");
            int index = State.PendingPurchase;
            State.PendingPurchase = -1;
            State.Phase = TurnPhase.PostRoll;
            if (!House.NoAuctions) State.AuctionQueue.Add(index);
        }

        void StartAuction(int index)
        {
            State.Auction = new AuctionState { DeedIndex = index };
            Emit(new GameEvent { Type = EventType.AuctionStarted, DeedIndex = index, Amount = AuctionStartingBid, Text = $"Auction for {SpaceName(index)} (bids from ${AuctionStartingBid})" });
        }

        int AuctionStartingBid => House.AuctionStartAny ? 1 : Rules.AuctionStartingBid;

        /// <summary>The lowest bid the auction will accept right now.</summary>
        public int MinimumBid => State.Auction == null ? 0
            : State.Auction.HighBidder < 0 ? AuctionStartingBid
            : State.Auction.HighBid + Rules.AuctionMinIncrement;

        void Bid(int pid, int amount)
        {
            var a = State.Auction ?? throw new RuleException("No auction is running.");
            var p = State.Player(pid);
            if (a.Passed.Contains(pid)) throw new RuleException("You already left this auction.");
            if (a.HighBidder == pid) throw new RuleException("You are already the high bidder.");
            if (amount < MinimumBid) throw new RuleException($"Bid at least ${MinimumBid}.");
            if (amount > p.Cash) throw new RuleException($"You only have ${p.Cash}.");

            a.HighBid = amount;
            a.HighBidder = pid;
            Emit(new GameEvent { Type = EventType.BidPlaced, Player = pid, DeedIndex = a.DeedIndex, Amount = amount, Text = $"{p.Name} bids ${amount}" });
            CheckAuctionEnd();
        }

        void PassAuction(int pid)
        {
            var a = State.Auction ?? throw new RuleException("No auction is running.");
            if (a.Passed.Contains(pid)) throw new RuleException("You already left this auction.");
            if (a.HighBidder == pid) throw new RuleException("You are the high bidder.");

            a.Passed.Add(pid);
            Emit(new GameEvent { Type = EventType.AuctionPassed, Player = pid, DeedIndex = a.DeedIndex, Text = $"{Name(pid)} drops out" });
            CheckAuctionEnd();
        }

        void CheckAuctionEnd()
        {
            var a = State.Auction;
            var remaining = State.ActivePlayers.Select(p => p.Id).Where(id => !a.Passed.Contains(id)).ToList();
            bool onlyWinnerLeft = a.HighBidder >= 0 && remaining.All(id => id == a.HighBidder);
            bool nobodyLeft = a.HighBidder < 0 && remaining.Count == 0;
            if (onlyWinnerLeft || nobodyLeft) FinishAuction();
        }

        void FinishAuction()
        {
            var a = State.Auction;
            State.Auction = null;
            if (a.HighBidder >= 0 && !State.Player(a.HighBidder).Bankrupt && State.Player(a.HighBidder).Cash >= a.HighBid)
            {
                var winner = State.Player(a.HighBidder);
                winner.Cash -= a.HighBid;
                State.Deed(a.DeedIndex).Owner = winner.Id;
                Emit(new GameEvent { Type = EventType.AuctionWon, Player = winner.Id, DeedIndex = a.DeedIndex, Amount = a.HighBid, Text = $"{winner.Name} wins {SpaceName(a.DeedIndex)} for ${a.HighBid}" });
            }
            else
            {
                Emit(new GameEvent { Type = EventType.AuctionNoSale, DeedIndex = a.DeedIndex, Text = $"No sale: {SpaceName(a.DeedIndex)} stays with the Bank" });
            }
        }

        // ---- buildings ----

        DeedState OwnedDeed(int pid, int index)
        {
            if (!Data.IsOwnable(index)) throw new RuleException("That space is not a property.");
            var deed = State.Deed(index);
            if (deed.Owner != pid) throw new RuleException($"You do not own {SpaceName(index)}.");
            return deed;
        }

        List<DeedState> GroupDeeds(string group) => Data.GroupMembers(group).Select(i => State.Deed(i)).ToList();

        void Build(int pid, int index)
        {
            RequireNoAuction();
            var deed = OwnedDeed(pid, index);
            var data = Data.Deed(index);
            if (data.Kind != SpaceType.Property) throw new RuleException("You can only build on colored properties.");
            var group = GroupDeeds(data.Group);
            if (group.Any(d => d.Owner != pid)) throw new RuleException("You need the whole color group to build.");
            if (group.Any(d => d.Mortgaged)) throw new RuleException("Unmortgage every property in the group first.");
            if (deed.Buildings == 5) throw new RuleException("That property already has a hotel.");
            if (!House.EvenBuildingOff && deed.Buildings > group.Min(d => d.Buildings))
                throw new RuleException("Build evenly: add to the lots with fewer houses first.");

            var p = State.Player(pid);
            if (deed.Buildings < Rules.MaxHousesPerLot)
            {
                if (State.BankHouses == 0) throw new RuleException("The Bank has no houses left.");
                if (p.Cash < data.HouseCost) throw new RuleException($"A house costs ${data.HouseCost}.");
                p.Cash -= data.HouseCost;
                deed.Buildings++;
                State.BankHouses--;
                State.BuiltThisTurn.Add(new BuiltThisTurn { DeedIndex = index });
                Emit(new GameEvent { Type = EventType.BuildingBuilt, Player = pid, DeedIndex = index, Amount = data.HouseCost, Text = $"{p.Name} builds a house on {SpaceName(index)}" });
            }
            else
            {
                if (group.Any(d => d.Buildings < Rules.MaxHousesPerLot)) throw new RuleException("Every lot in the group needs 4 houses first.");
                if (State.BankHotels == 0) throw new RuleException("The Bank has no hotels left.");
                if (p.Cash < data.HotelCost) throw new RuleException($"A hotel costs ${data.HotelCost}.");
                p.Cash -= data.HotelCost;
                deed.Buildings = 5;
                State.BankHotels--;
                State.BankHouses += Rules.MaxHousesPerLot;
                State.BuiltThisTurn.Add(new BuiltThisTurn { DeedIndex = index, Hotel = true });
                Emit(new GameEvent { Type = EventType.BuildingBuilt, Player = pid, DeedIndex = index, Amount = data.HotelCost, Text = $"{p.Name} builds a hotel on {SpaceName(index)}" });
            }
        }

        void SellBuilding(int pid, int index)
        {
            RequireNoAuction();
            var deed = OwnedDeed(pid, index);
            var data = Data.Deed(index);
            if (deed.Buildings == 0) throw new RuleException("There is nothing to sell there.");
            var group = GroupDeeds(data.Group);
            if (!House.EvenBuildingOff && deed.Buildings < group.Max(d => d.Buildings))
                throw new RuleException("Sell evenly: sell from the lots with more buildings first.");

            var p = State.Player(pid);
            int refund = SellRefund(index);
            bool undo = IsUndo(index), hotel = deed.Buildings == 5;
            if (hotel)
            {
                if (State.BankHouses < Rules.MaxHousesPerLot)
                    throw new RuleException("The Bank lacks the 4 houses to break this hotel down. Sell the whole group's buildings instead.");
                deed.Buildings = Rules.MaxHousesPerLot;
                State.BankHotels++;
                State.BankHouses -= Rules.MaxHousesPerLot;
            }
            else
            {
                deed.Buildings--;
                State.BankHouses++;
            }
            p.Cash += refund;
            string what = hotel ? "hotel" : "house";
            if (undo)
            {
                State.BuiltThisTurn.RemoveAt(State.BuiltThisTurn.FindLastIndex(b => b.DeedIndex == index && b.Hotel == hotel));
                Emit(new GameEvent { Type = EventType.BuildingSold, Player = pid, DeedIndex = index, Amount = refund, Text = $"{p.Name} takes back the {what} on {SpaceName(index)} (${refund} refunded)" });
            }
            else Emit(new GameEvent { Type = EventType.BuildingSold, Player = pid, DeedIndex = index, Amount = refund, Text = $"{p.Name} sells a {what} on {SpaceName(index)} for ${refund}" });
        }

        void SellAllBuildingsInGroup(int pid, string group)
        {
            RequireNoAuction();
            if (group == null || !Data.Groups.ContainsKey(group)) throw new RuleException("Unknown color group.");
            var deeds = GroupDeeds(group);
            if (deeds.Any(d => d.Owner != pid)) throw new RuleException("You do not own that whole group.");
            if (deeds.All(d => d.Buildings == 0)) throw new RuleException("There are no buildings in that group.");

            var p = State.Player(pid);
            int refund = 0;
            foreach (var deed in deeds) refund += ReturnBuildingsToBank(deed);
            State.BuiltThisTurn.RemoveAll(b => deeds.Any(d => d.Index == b.DeedIndex));
            p.Cash += refund;
            Emit(new GameEvent { Type = EventType.BuildingSold, Player = pid, Amount = refund, Text = $"{p.Name} sells every building in the {group} group for ${refund}" });
        }

        // ---- mortgages ----

        void Mortgage(int pid, int index)
        {
            RequireNoAuction();
            var deed = OwnedDeed(pid, index);
            var data = Data.Deed(index);
            if (deed.Mortgaged) throw new RuleException("Already mortgaged.");
            if (data.Kind == SpaceType.Property && GroupDeeds(data.Group).Any(d => d.Buildings > 0))
                throw new RuleException("Sell every building in the color group first.");

            var p = State.Player(pid);
            deed.Mortgaged = true;
            p.Cash += data.Mortgage;
            Emit(new GameEvent { Type = EventType.Mortgaged, Player = pid, DeedIndex = index, Amount = data.Mortgage, Text = $"{p.Name} mortgages {SpaceName(index)} for ${data.Mortgage}" });
        }

        void Unmortgage(int pid, int index)
        {
            RequireNoAuction();
            var deed = OwnedDeed(pid, index);
            var data = Data.Deed(index);
            if (!deed.Mortgaged) throw new RuleException("Not mortgaged.");
            if (State.MortgageTransfers.Any(m => m.DeedIndex == index)) throw new RuleException("Settle the mortgage transfer first.");
            var p = State.Player(pid);
            if (p.Cash < data.Unmortgage) throw new RuleException($"Lifting the mortgage costs ${data.Unmortgage}.");

            p.Cash -= data.Unmortgage;
            deed.Mortgaged = false;
            Emit(new GameEvent { Type = EventType.Unmortgaged, Player = pid, DeedIndex = index, Amount = data.Unmortgage, Text = $"{p.Name} lifts the mortgage on {SpaceName(index)} for ${data.Unmortgage}" });
        }

        void ResolveMortgageTransfer(int pid, int index, bool lift)
        {
            RequireNoAuction();
            var transfer = State.MortgageTransfers.FirstOrDefault(m => m.Player == pid && m.DeedIndex == index)
                           ?? throw new RuleException("No mortgaged transfer to settle there.");
            var p = State.Player(pid);
            var data = Data.Deed(index);

            if (lift)
            {
                if (p.Cash < data.Unmortgage) throw new RuleException($"Lifting costs ${data.Unmortgage}. You can keep it mortgaged for ${TransferFee(index)}.");
                State.MortgageTransfers.Remove(transfer);
                p.Cash -= data.Unmortgage;
                State.Deed(index).Mortgaged = false;
                Emit(new GameEvent { Type = EventType.MortgageTransferResolved, Player = pid, DeedIndex = index, Amount = data.Unmortgage, Text = $"{p.Name} lifts the mortgage on {SpaceName(index)} for ${data.Unmortgage}" });
            }
            else
            {
                State.MortgageTransfers.Remove(transfer);
                int fee = TransferFee(index);
                Charge(pid, null, fee, "10% fee to keep " + SpaceName(index) + " mortgaged");
                Emit(new GameEvent { Type = EventType.MortgageTransferResolved, Player = pid, DeedIndex = index, Amount = fee, Text = $"{p.Name} keeps {SpaceName(index)} mortgaged (fee ${fee})" });
            }
        }

        // ---- trades ----

        void ProposeTrade(int pid, TradeOffer offer)
        {
            RequireNoAuction();
            if (offer == null) throw new RuleException("No trade offer.");
            var t = new TradeOffer
            {
                Id = State.NextTradeId,
                From = pid,
                To = offer.To,
                GiveCash = offer.GiveCash,
                GiveDeeds = offer.GiveDeeds?.Distinct().ToList() ?? new List<int>(),
                GiveJailCards = offer.GiveJailCards?.Distinct().ToList() ?? new List<string>(),
                GetCash = offer.GetCash,
                GetDeeds = offer.GetDeeds?.Distinct().ToList() ?? new List<int>(),
                GetJailCards = offer.GetJailCards?.Distinct().ToList() ?? new List<string>(),
            };
            ValidateTrade(t);
            if (offer.CounterOf > 0)
            {
                // A counter-offer replaces the offer it answers.
                var answered = State.Trades.FirstOrDefault(x => x.Id == offer.CounterOf) ?? throw new RuleException("That trade no longer exists.");
                if (answered.To != pid || answered.From != t.To) throw new RuleException("You can only counter an offer made to you.");
                State.Trades.Remove(answered);
                Emit(new GameEvent { Type = EventType.TradeRejected, Player = pid, Other = answered.From, Amount = answered.Id, Text = $"{Name(pid)} counters {Name(answered.From)}'s trade" });
            }
            State.NextTradeId++;
            State.Trades.Add(t);
            Emit(new GameEvent { Type = EventType.TradeProposed, Player = pid, Other = t.To, Amount = t.Id, Text = $"{Name(pid)} proposes a trade to {Name(t.To)}" });
        }

        void AcceptTrade(int pid, int tradeId)
        {
            RequireNoAuction();
            var t = State.Trades.FirstOrDefault(x => x.Id == tradeId) ?? throw new RuleException("That trade no longer exists.");
            if (t.To != pid) throw new RuleException("That trade is not addressed to you.");
            ValidateTrade(t);

            State.Trades.Remove(t);
            var from = State.Player(t.From);
            var to = State.Player(t.To);
            from.Cash += t.GetCash - t.GiveCash;
            to.Cash += t.GiveCash - t.GetCash;
            TransferDeeds(t.GiveDeeds, to.Id);
            TransferDeeds(t.GetDeeds, from.Id);
            MoveJailCards(t.GiveJailCards, from, to);
            MoveJailCards(t.GetJailCards, to, from);
            Emit(new GameEvent { Type = EventType.TradeAccepted, Player = to.Id, Other = from.Id, Amount = t.Id, Text = $"{to.Name} accepts {from.Name}'s trade" });
        }

        void RejectTrade(int pid, int tradeId)
        {
            var t = State.Trades.FirstOrDefault(x => x.Id == tradeId) ?? throw new RuleException("That trade no longer exists.");
            if (t.To != pid) throw new RuleException("That trade is not addressed to you.");
            State.Trades.Remove(t);
            Emit(new GameEvent { Type = EventType.TradeRejected, Player = pid, Other = t.From, Amount = t.Id, Text = $"{Name(pid)} rejects {Name(t.From)}'s trade" });
        }

        void CancelTrade(int pid, int tradeId)
        {
            var t = State.Trades.FirstOrDefault(x => x.Id == tradeId) ?? throw new RuleException("That trade no longer exists.");
            if (t.From != pid) throw new RuleException("Only the proposer can cancel a trade.");
            State.Trades.Remove(t);
            Emit(new GameEvent { Type = EventType.TradeCancelled, Player = pid, Other = t.To, Amount = t.Id, Text = $"{Name(pid)} cancels a trade" });
        }

        void ValidateTrade(TradeOffer t)
        {
            if (t.To == t.From) throw new RuleException("You cannot trade with yourself.");
            if (t.To < 0 || t.To >= State.Players.Count || State.Player(t.To).Bankrupt) throw new RuleException("Unknown trade partner.");
            if (t.GiveCash < 0 || t.GetCash < 0) throw new RuleException("Cash amounts cannot be negative.");
            bool empty = t.GiveCash == 0 && t.GetCash == 0 && t.GiveDeeds.Count == 0 && t.GetDeeds.Count == 0
                         && t.GiveJailCards.Count == 0 && t.GetJailCards.Count == 0;
            if (empty) throw new RuleException("The trade is empty.");

            var from = State.Player(t.From);
            var to = State.Player(t.To);
            if (from.Cash < t.GiveCash) throw new RuleException($"{from.Name} does not have ${t.GiveCash}.");
            if (to.Cash < t.GetCash) throw new RuleException($"{to.Name} does not have ${t.GetCash}.");
            ValidateTradeDeeds(t.GiveDeeds, t.From);
            ValidateTradeDeeds(t.GetDeeds, t.To);
            if (t.GiveJailCards.Any(c => !from.JailCards.Contains(c))) throw new RuleException($"{from.Name} does not hold that card.");
            if (t.GetJailCards.Any(c => !to.JailCards.Contains(c))) throw new RuleException($"{to.Name} does not hold that card.");
        }

        void ValidateTradeDeeds(List<int> deeds, int owner)
        {
            foreach (int index in deeds)
            {
                if (!Data.IsOwnable(index)) throw new RuleException("Only properties can be traded.");
                if (State.Deed(index).Owner != owner) throw new RuleException($"{Name(owner)} does not own {SpaceName(index)}.");
                if (GroupDeeds(Data.Deed(index).Group).Any(d => d.Buildings > 0))
                    throw new RuleException($"Sell the buildings in {SpaceName(index)}'s color group before trading it.");
                if (State.MortgageTransfers.Any(m => m.DeedIndex == index))
                    throw new RuleException($"Settle the mortgage transfer on {SpaceName(index)} first.");
            }
        }

        void TransferDeeds(List<int> deeds, int newOwner)
        {
            foreach (int index in deeds)
            {
                var deed = State.Deed(index);
                deed.Owner = newOwner;
                if (deed.Mortgaged) State.MortgageTransfers.Add(new MortgageTransfer { Player = newOwner, DeedIndex = index });
            }
        }

        static void MoveJailCards(List<string> cards, PlayerState from, PlayerState to)
        {
            foreach (var card in cards)
            {
                from.JailCards.Remove(card);
                to.JailCards.Add(card);
            }
        }
    }
}
