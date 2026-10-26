using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Monopoly.Core
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum EventType
    {
        GameStarted,
        TurnOrderRoll,
        TurnStarted,
        DiceRolled,
        Moved,
        PassedGo,
        BoughtDeed,
        AuctionStarted,
        BidPlaced,
        AuctionPassed,
        AuctionWon,
        AuctionNoSale,
        PaidMoney,
        ReceivedMoney,
        DebtCreated,
        CardDrawn,
        JailCardReceived,
        JailCardUsed,
        SentToJail,
        LeftJail,
        StayedInJail,
        BuildingBuilt,
        BuildingSold,
        Mortgaged,
        Unmortgaged,
        MortgageTransferResolved,
        TradeProposed,
        TradeAccepted,
        TradeRejected,
        TradeCancelled,
        Bankrupt,
        FreeParkingPayout,
        GameOver,
    }

    /// <summary>Something that happened, for logs, animation and sound. Never needed to rebuild state.</summary>
    public sealed class GameEvent
    {
        public EventType Type;
        /// <summary>Player the event is about, or -1.</summary>
        public int Player = -1;
        /// <summary>Other player involved (payee, trade partner, creditor), or -1 for the Bank.</summary>
        public int Other = -1;
        public int Amount;
        public int DeedIndex = -1;
        public string CardId;
        public int[] Dice;
        public string Text;

        public override string ToString() => Text ?? Type.ToString();
    }
}
