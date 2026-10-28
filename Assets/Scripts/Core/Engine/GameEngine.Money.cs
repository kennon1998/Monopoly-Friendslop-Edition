using System;
using System.Collections.Generic;
using System.Linq;

namespace Monopoly.Core
{
    public sealed partial class GameEngine
    {
        /// <summary>
        /// Queues a payment. payees null means the Bank. It is paid in <see cref="ProcessQueue"/> as soon as the
        /// debtor has the cash; until then the debtor must raise money or go bankrupt.
        /// </summary>
        void Charge(int debtor, IEnumerable<int> payees, int amountEach, string reason, bool toPot = false)
        {
            var debt = new Debt
            {
                Debtor = debtor,
                ToBank = payees == null,
                Payees = payees?.ToList() ?? new List<int>(),
                AmountEach = amountEach,
                Reason = reason,
                ToFreeParkingPot = toPot,
            };
            State.Debts.Add(debt);
            var p = State.Player(debtor);
            if (p.Cash < debt.Total)
                Emit(new GameEvent { Type = EventType.DebtCreated, Player = debtor, Amount = debt.Total, Text = $"{p.Name} owes ${debt.Total} ({reason}) and must raise money" });
        }

        void PayDebt(Debt debt)
        {
            var p = State.Player(debt.Debtor);
            p.Cash -= debt.Total;
            if (debt.ToBank)
            {
                if (debt.ToFreeParkingPot && House.FreeParkingPot) State.FreeParkingPot += debt.Total;
                Emit(new GameEvent { Type = EventType.PaidMoney, Player = p.Id, Other = Bank, Amount = debt.Total, Text = $"{p.Name} pays ${debt.Total} ({debt.Reason})" });
                return;
            }
            foreach (int payee in debt.Payees)
            {
                State.Player(payee).Cash += debt.AmountEach;
                Emit(new GameEvent { Type = EventType.PaidMoney, Player = p.Id, Other = payee, Amount = debt.AmountEach, Text = $"{p.Name} pays {Name(payee)} ${debt.AmountEach} ({debt.Reason})" });
            }
        }

        /// <summary>Immediate payment the caller has already checked the player can afford.</summary>
        void PayToBank(PlayerState p, int amount, string reason, bool toPot = false)
        {
            p.Cash -= amount;
            if (toPot && House.FreeParkingPot) State.FreeParkingPot += amount;
            Emit(new GameEvent { Type = EventType.PaidMoney, Player = p.Id, Other = Bank, Amount = amount, Text = $"{p.Name} pays ${amount} ({reason})" });
        }

        /// <summary>Rent owed on a deed by someone other than its owner.</summary>
        public int Rent(int index) => Rent(index, null);

        int Rent(int index, RentContext ctx)
        {
            var deed = State.Deed(index);
            var data = Data.Deed(index);
            if (deed.Owner == Bank || deed.Mortgaged) return 0;
            if (House.NoRentInJail && State.Player(deed.Owner).InJail) return 0;

            switch (data.Kind)
            {
                case SpaceType.Property:
                    if (deed.Buildings == 5) return data.RentHotel;
                    if (deed.Buildings > 0) return data.RentHouses[deed.Buildings - 1];
                    return OwnsWholeGroup(deed.Owner, data.Group) ? data.RentColorSet : data.Rent;

                case SpaceType.Railroad:
                {
                    int owned = CountOwnedInGroup(deed.Owner, data.Group);
                    return data.RentByCount[owned - 1] * (ctx?.RailroadMultiplier ?? 1);
                }

                case SpaceType.Utility:
                {
                    int owned = CountOwnedInGroup(deed.Owner, data.Group);
                    int multiplier = ctx != null && ctx.UtilityMultiplier > 0 ? ctx.UtilityMultiplier : data.DiceMultiplierByCount[owned - 1];
                    int diceTotal = ctx != null && ctx.UtilityDiceTotal >= 0 ? ctx.UtilityDiceTotal : State.LastDice[0] + State.LastDice[1];
                    return multiplier * diceTotal;
                }
            }
            return 0;
        }

        public bool OwnsWholeGroup(int pid, string group) => Data.GroupMembers(group).All(i => State.Deed(i).Owner == pid);
        public int CountOwnedInGroup(int pid, string group) => Data.GroupMembers(group).Count(i => State.Deed(i).Owner == pid);

        /// <summary>Half the cost of every building on the lot (a hotel counts as hotel plus four houses).</summary>
        public int BuildingSaleValue(int index)
        {
            var deed = State.Deed(index);
            var data = Data.Deed(index);
            if (deed.Buildings == 5) return (data.HotelCost + 4 * data.HouseCost) / 2;
            return deed.Buildings * data.HouseCost / 2;
        }

        /// <summary>
        /// What selling one building on the lot pays back: half a hotel or half a house, or the full price when that
        /// building went up this turn (taking it back is an undo).
        /// </summary>
        public int SellRefund(int index)
        {
            var data = Data.Deed(index);
            int cost = State.Deed(index).Buildings == 5 ? data.HotelCost : data.HouseCost;
            return IsUndo(index) ? cost : cost / 2;
        }

        /// <summary>True when the next building sold on the lot is one put up this turn.</summary>
        public bool IsUndo(int index)
        {
            bool hotel = State.Deed(index).Buildings == 5;
            return State.BuiltThisTurn.Any(b => b.DeedIndex == index && b.Hotel == hotel);
        }

        /// <summary>Returns every building on the lot to the Bank and gives the half-price value.</summary>
        int ReturnBuildingsToBank(DeedState deed)
        {
            int value = BuildingSaleValue(deed.Index);
            if (deed.Buildings == 5) State.BankHotels++;
            else State.BankHouses += deed.Buildings;
            deed.Buildings = 0;
            return value;
        }

        int TransferFee(int index) => (int)Math.Ceiling(Data.Deed(index).Mortgage * Rules.MortgageTransferFeeRate - 1e-9);

        /// <summary>Cash the player could have after selling every building and mortgaging every deed.</summary>
        public int MaxRaisable(int pid)
        {
            int total = State.Player(pid).Cash;
            foreach (var deed in State.DeedsOwnedBy(pid))
            {
                total += BuildingSaleValue(deed.Index);
                if (!deed.Mortgaged) total += Data.Deed(deed.Index).Mortgage;
            }
            return total;
        }

        /// <summary>
        /// A player can give up at any time, even when they could still pay (the interface asks "Are you sure?" first).
        /// While they owe someone, everything goes to that creditor; otherwise it goes to the Bank.
        /// </summary>
        void DeclareBankruptcy(int pid)
        {
            int creditor = Bank;
            var debt = State.Debts.FirstOrDefault(d => d.Debtor == pid);
            if (debt != null)
            {
                State.Debts.Remove(debt);
                // Several creditors at once (Chairman of the Board) is treated as bankruptcy to the Bank.
                if (!debt.ToBank && debt.Payees.Count == 1) creditor = debt.Payees[0];
            }
            GoBankrupt(pid, creditor);
        }

        void GoBankrupt(int pid, int creditor)
        {
            var p = State.Player(pid);
            var owned = State.DeedsOwnedBy(pid).ToList();

            // Buildings go back to the Bank at half price.
            foreach (var deed in owned.Where(d => d.Buildings > 0))
                p.Cash += ReturnBuildingsToBank(deed);

            Emit(new GameEvent { Type = EventType.Bankrupt, Player = pid, Other = creditor, Text = $"{p.Name} is bankrupt to {Name(creditor)}" });

            if (creditor != Bank)
            {
                var c = State.Player(creditor);
                if (p.Cash > 0)
                {
                    c.Cash += p.Cash;
                    Emit(new GameEvent { Type = EventType.ReceivedMoney, Player = creditor, Other = pid, Amount = p.Cash, Text = $"{c.Name} receives ${p.Cash} from {p.Name}" });
                }
                foreach (var deed in owned)
                {
                    deed.Owner = creditor;
                    if (deed.Mortgaged) State.MortgageTransfers.Add(new MortgageTransfer { Player = creditor, DeedIndex = deed.Index });
                }
                c.JailCards.AddRange(p.JailCards);
            }
            else
            {
                foreach (var deed in owned)
                {
                    deed.Owner = Bank;
                    deed.Mortgaged = false;
                    if (!House.NoAuctions) State.AuctionQueue.Add(deed.Index);
                }
                foreach (var card in p.JailCards) ReturnCardToDeck(card);
            }

            p.Cash = 0;
            p.JailCards.Clear();
            p.Bankrupt = true;
            p.InJail = false;

            State.Debts.RemoveAll(d => d.Debtor == pid);
            foreach (var d in State.Debts) d.Payees.Remove(pid);
            State.Trades.RemoveAll(t => t.From == pid || t.To == pid);
            State.MortgageTransfers.RemoveAll(m => m.Player == pid);
            State.BuiltThisTurn.RemoveAll(b => owned.Any(d => d.Index == b.DeedIndex));

            if (State.CurrentPlayer == pid)
            {
                State.PendingJailMove = -1;
                State.PendingPurchase = -1;
                State.CanRollAgain = false;
                State.Phase = TurnPhase.PostRoll;
                State.EndTurnWhenClear = true;
            }

            CheckGameOver();
        }
    }
}
