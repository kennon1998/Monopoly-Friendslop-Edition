using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Monopoly.Core
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum ActionType
    {
        Roll,
        Buy,
        DeclineBuy,
        EndTurn,
        PayJailFine,
        UseJailCard,
        Build,
        SellBuilding,
        SellAllBuildingsInGroup,
        Mortgage,
        Unmortgage,
        Bid,
        PassAuction,
        ProposeTrade,
        AcceptTrade,
        RejectTrade,
        CancelTrade,
        ResolveMortgageTransfer,
        DeclareBankruptcy,
    }

    /// <summary>A request from a player. Serializable so clients can send it to the host.</summary>
    public sealed class GameAction
    {
        public ActionType Type;
        /// <summary>Deed index for Build, SellBuilding, Mortgage, Unmortgage, ResolveMortgageTransfer.</summary>
        public int DeedIndex = -1;
        /// <summary>Bid amount.</summary>
        public int Amount;
        /// <summary>Group name for SellAllBuildingsInGroup.</summary>
        public string Group;
        /// <summary>Trade id for Accept / Reject / Cancel.</summary>
        public int TradeId;
        /// <summary>Offer for ProposeTrade (Id and From are filled in by the engine).</summary>
        public TradeOffer Trade;
        /// <summary>ResolveMortgageTransfer: true lifts the mortgage now, false pays the 10% fee and keeps it.</summary>
        public bool Lift;

        public static GameAction Of(ActionType type) => new GameAction { Type = type };
        public static GameAction OnDeed(ActionType type, int deed) => new GameAction { Type = type, DeedIndex = deed };
        public static GameAction BidOf(int amount) => new GameAction { Type = ActionType.Bid, Amount = amount };
        public static GameAction OnTrade(ActionType type, int tradeId) => new GameAction { Type = type, TradeId = tradeId };
    }

    public sealed class ActionResult
    {
        public bool Ok;
        public string Error;
        public List<GameEvent> Events = new List<GameEvent>();

        public override string ToString() => Ok ? "OK" : "Rejected: " + Error;
    }
}
