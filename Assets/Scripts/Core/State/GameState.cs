using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Monopoly.Core
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum TurnPhase
    {
        /// <summary>Current player must roll (or, in jail, pay / use a card / roll for doubles).</summary>
        PreRoll,
        /// <summary>Current player landed on an unowned deed and must buy it or decline.</summary>
        AwaitingBuyDecision,
        /// <summary>Space resolved. Roll again if doubles, otherwise end turn.</summary>
        PostRoll,
        GameOver,
    }

    public sealed class PlayerState
    {
        public int Id;
        public string Name;
        public int Token;
        public int Cash;
        public int Position;
        public bool InJail;
        /// <summary>Failed attempts to roll doubles while in jail this stay.</summary>
        public int JailTurns;
        public bool Bankrupt;
        public bool HasPassedGo;
        public List<string> JailCards = new List<string>();
    }

    public sealed class DeedState
    {
        public int Index;
        /// <summary>Owning player id, or -1 for the Bank.</summary>
        public int Owner = -1;
        public bool Mortgaged;
        /// <summary>0 to 4 houses, 5 means a hotel.</summary>
        public int Buildings;
    }

    /// <summary>Money owed. Paid automatically as soon as the debtor has the cash.</summary>
    public sealed class Debt
    {
        public int Debtor;
        public bool ToBank;
        /// <summary>Players owed when not <see cref="ToBank"/>; each receives <see cref="AmountEach"/>.</summary>
        public List<int> Payees = new List<int>();
        public int AmountEach;
        public string Reason;
        /// <summary>With the Free Parking pot house rule, Bank payments of this kind go to the pot.</summary>
        public bool ToFreeParkingPot;

        [JsonIgnore] public int Total => ToBank ? AmountEach : AmountEach * Payees.Count;
    }

    public sealed class AuctionState
    {
        public int DeedIndex;
        public int HighBid;
        /// <summary>-1 while nobody has bid.</summary>
        public int HighBidder = -1;
        public List<int> Passed = new List<int>();
    }

    public sealed class TradeOffer
    {
        public int Id;
        public int From;
        public int To;
        public int GiveCash;
        public List<int> GiveDeeds = new List<int>();
        public List<string> GiveJailCards = new List<string>();
        public int GetCash;
        public List<int> GetDeeds = new List<int>();
        public List<string> GetJailCards = new List<string>();
        /// <summary>When proposing: the id of an offer made to you that this one answers (it is withdrawn); 0 for a fresh offer.</summary>
        public int CounterOf;
    }

    /// <summary>A mortgaged deed just received from another player: lift now or pay the 10% fee.</summary>
    public sealed class MortgageTransfer
    {
        public int Player;
        public int DeedIndex;
    }

    /// <summary>A house or hotel put up this turn: selling it back before the turn ends refunds its full price.</summary>
    public sealed class BuiltThisTurn
    {
        public int DeedIndex;
        public bool Hotel;
    }

    public sealed class GameState
    {
        public List<PlayerState> Players = new List<PlayerState>();
        public List<DeedState> Deeds = new List<DeedState>();
        public HouseRules HouseRules = new HouseRules();
        public string CommunityChestDeck;

        /// <summary>Player ids in play order, decided by the opening roll.</summary>
        public List<int> TurnOrder = new List<int>();
        public int CurrentPlayer;
        public TurnPhase Phase;
        public int TurnNumber;
        public int[] LastDice = new int[2];
        public int DoublesThisTurn;
        public bool CanRollAgain;
        /// <summary>Deed the current player may buy while in AwaitingBuyDecision.</summary>
        public int PendingPurchase = -1;

        public int BankHouses;
        public int BankHotels;
        public int FreeParkingPot;

        /// <summary>Card id queues: draw from the front, return to the back.</summary>
        public List<string> ChanceDeck = new List<string>();
        public List<string> CommunityChestDeckOrder = new List<string>();

        public List<Debt> Debts = new List<Debt>();
        public AuctionState Auction;
        public List<int> AuctionQueue = new List<int>();
        public List<MortgageTransfer> MortgageTransfers = new List<MortgageTransfer>();
        public List<TradeOffer> Trades = new List<TradeOffer>();
        public int NextTradeId = 1;

        /// <summary>Dice total to move by once the forced jail fine is paid (third failed jail roll).</summary>
        public int PendingJailMove = -1;
        /// <summary>The current player went bankrupt: end the turn once auctions and transfers finish.</summary>
        public bool EndTurnWhenClear;

        /// <summary>Buildings put up since the turn started; selling one of these back is an undo at full price.</summary>
        public List<BuiltThisTurn> BuiltThisTurn = new List<BuiltThisTurn>();

        public int Winner = -1;
        public List<GameEvent> Log = new List<GameEvent>();

        public PlayerState Player(int id) => Players[id];
        public DeedState Deed(int index)
        {
            // Plain loop: called for every deed on every GUI pass.
            foreach (var d in Deeds)
                if (d.Index == index) return d;
            throw new InvalidOperationException($"No deed at index {index}");
        }
        [JsonIgnore] public IEnumerable<PlayerState> ActivePlayers => Players.Where(p => !p.Bankrupt);
        public IEnumerable<DeedState> DeedsOwnedBy(int player) => Deeds.Where(d => d.Owner == player);

        /// <summary>True while something must be settled before the turn can continue.</summary>
        [JsonIgnore]
        public bool IsBlocked => Debts.Count > 0 || Auction != null || AuctionQueue.Count > 0
                                 || MortgageTransfers.Count > 0 || PendingJailMove >= 0 || EndTurnWhenClear;
    }
}
