using System;
using System.Collections.Generic;
using System.Linq;

namespace Monopoly.Core
{
    /// <summary>Thrown by validation before any state is changed; turned into a rejected ActionResult.</summary>
    public sealed class RuleException : Exception
    {
        public RuleException(string message) : base(message) { }
    }

    /// <summary>
    /// Authoritative Monopoly rules. Only the host runs this. Every change goes through <see cref="Apply"/>,
    /// which validates first, then mutates <see cref="State"/>, then settles anything queued (debts, auctions,
    /// mortgage transfers) in <see cref="ProcessQueue"/>.
    /// </summary>
    public sealed partial class GameEngine
    {
        public const int Bank = -1;
        const int MaxLog = 200;

        public GameData Data { get; }
        public GameState State { get; }

        readonly IDice dice;
        readonly IRandom random;
        List<GameEvent> events = new List<GameEvent>();

        RulesData Rules => Data.Rules;
        HouseRules House => State.HouseRules;

        public GameEngine(GameData data, GameState state, IDice dice, IRandom random)
        {
            Data = data;
            State = state;
            this.dice = dice;
            this.random = random;
        }

        /// <summary>Creates a fresh game. With rollForOrder off, play order is seat order (useful for tests).</summary>
        public static GameEngine NewGame(GameData data, IList<string> playerNames, IDice dice, IRandom random,
            HouseRules houseRules = null, string communityChestDeck = null, bool rollForOrder = true)
        {
            var rules = data.Rules;
            if (playerNames.Count < rules.MinPlayers || playerNames.Count > rules.MaxPlayers)
                throw new ArgumentException($"Monopoly needs {rules.MinPlayers} to {rules.MaxPlayers} players.");

            var state = new GameState
            {
                HouseRules = (houseRules ?? rules.HouseRules).Clone(),
                CommunityChestDeck = communityChestDeck ?? rules.CommunityChestDeck,
                BankHouses = rules.BankHouses,
                BankHotels = rules.BankHotels,
                Phase = TurnPhase.PreRoll,
                TurnNumber = 1,
            };
            for (int i = 0; i < playerNames.Count; i++)
                state.Players.Add(new PlayerState { Id = i, Name = playerNames[i], Token = i, Cash = rules.StartingCash });
            foreach (var index in data.Deeds.Keys.OrderBy(k => k))
                state.Deeds.Add(new DeedState { Index = index });

            var engine = new GameEngine(data, state, dice, random);
            state.ChanceDeck = engine.Shuffle(data.ChanceCards.Select(c => c.Id));
            state.CommunityChestDeckOrder = engine.Shuffle(data.CommunityChestCards(state.CommunityChestDeck).Select(c => c.Id));

            state.TurnOrder = rollForOrder
                ? engine.RollForOrder(Enumerable.Range(0, playerNames.Count).ToList())
                : Enumerable.Range(0, playerNames.Count).ToList();
            state.CurrentPlayer = state.TurnOrder[0];

            engine.Emit(new GameEvent { Type = EventType.GameStarted, Text = "Game started: " + string.Join(", ", state.TurnOrder.Select(id => state.Player(id).Name)) });
            engine.EmitTurnStarted();
            return engine;
        }

        /// <summary>Validates and applies one player action. Never throws for rule violations.</summary>
        public ActionResult Apply(int playerId, GameAction action)
        {
            return Run(() =>
            {
                if (State.Phase == TurnPhase.GameOver) throw new RuleException("The game is over.");
                if (playerId < 0 || playerId >= State.Players.Count) throw new RuleException("Unknown player.");
                if (State.Player(playerId).Bankrupt) throw new RuleException("You are bankrupt.");
                if (action == null) throw new RuleException("No action.");

                switch (action.Type)
                {
                    case ActionType.Roll: Roll(playerId); break;
                    case ActionType.Buy: Buy(playerId); break;
                    case ActionType.DeclineBuy: DeclineBuy(playerId); break;
                    case ActionType.EndTurn: EndTurn(playerId); break;
                    case ActionType.PayJailFine: PayJailFine(playerId); break;
                    case ActionType.UseJailCard: UseJailCard(playerId); break;
                    case ActionType.Build: Build(playerId, action.DeedIndex); break;
                    case ActionType.SellBuilding: SellBuilding(playerId, action.DeedIndex); break;
                    case ActionType.SellAllBuildingsInGroup: SellAllBuildingsInGroup(playerId, action.Group); break;
                    case ActionType.Mortgage: Mortgage(playerId, action.DeedIndex); break;
                    case ActionType.Unmortgage: Unmortgage(playerId, action.DeedIndex); break;
                    case ActionType.Bid: Bid(playerId, action.Amount); break;
                    case ActionType.PassAuction: PassAuction(playerId); break;
                    case ActionType.ProposeTrade: ProposeTrade(playerId, action.Trade); break;
                    case ActionType.AcceptTrade: AcceptTrade(playerId, action.TradeId); break;
                    case ActionType.RejectTrade: RejectTrade(playerId, action.TradeId); break;
                    case ActionType.CancelTrade: CancelTrade(playerId, action.TradeId); break;
                    case ActionType.ResolveMortgageTransfer: ResolveMortgageTransfer(playerId, action.DeedIndex, action.Lift); break;
                    case ActionType.DeclareBankruptcy: DeclareBankruptcy(playerId); break;
                    default: throw new RuleException("Unknown action " + action.Type);
                }
            });
        }

        /// <summary>Host only: ends the running auction (called when the bidding timer runs out).</summary>
        public ActionResult CloseAuction()
        {
            return Run(() =>
            {
                if (State.Auction == null) throw new RuleException("No auction is running.");
                FinishAuction();
            });
        }

        ActionResult Run(Action body)
        {
            events = new List<GameEvent>();
            try
            {
                body();
                ProcessQueue();
                return new ActionResult { Ok = true, Events = events };
            }
            catch (RuleException e)
            {
                return new ActionResult { Ok = false, Error = e.Message, Events = events };
            }
        }

        /// <summary>Settles queued obligations in rule order until something needs a player decision.</summary>
        void ProcessQueue()
        {
            while (State.Phase != TurnPhase.GameOver)
            {
                if (State.Debts.Count > 0)
                {
                    var debt = State.Debts[0];
                    debt.Payees.RemoveAll(p => State.Player(p).Bankrupt);
                    if (State.Player(debt.Debtor).Bankrupt || (!debt.ToBank && debt.Payees.Count == 0))
                    {
                        State.Debts.RemoveAt(0);
                        continue;
                    }
                    if (State.Player(debt.Debtor).Cash < debt.Total)
                        return; // debtor must sell, mortgage, trade, or declare bankruptcy
                    State.Debts.RemoveAt(0);
                    PayDebt(debt);
                    continue;
                }

                if (State.Auction != null) return;
                if (State.AuctionQueue.Count > 0)
                {
                    int index = State.AuctionQueue[0];
                    State.AuctionQueue.RemoveAt(0);
                    StartAuction(index);
                    return;
                }

                if (State.MortgageTransfers.Count > 0) return;

                if (State.PendingJailMove >= 0)
                {
                    int steps = State.PendingJailMove;
                    State.PendingJailMove = -1;
                    var p = State.Player(State.CurrentPlayer);
                    ReleaseFromJail(p, "paid the fine after a third failed roll");
                    MoveBy(p, steps, null);
                    continue;
                }

                if (State.EndTurnWhenClear)
                {
                    State.EndTurnWhenClear = false;
                    AdvanceTurn();
                    continue;
                }
                return;
            }
        }

        void EndTurn(int pid)
        {
            RequireCurrent(pid);
            RequireNotBlocked();
            if (State.Phase == TurnPhase.PreRoll) throw new RuleException("Roll first.");
            if (State.Phase == TurnPhase.AwaitingBuyDecision) throw new RuleException("Buy or decline the property first.");
            if (State.CanRollAgain) throw new RuleException("You rolled doubles: roll again.");
            AdvanceTurn();
        }

        void AdvanceTurn()
        {
            if (CheckGameOver()) return;
            int i = State.TurnOrder.IndexOf(State.CurrentPlayer);
            do i = (i + 1) % State.TurnOrder.Count;
            while (State.Player(State.TurnOrder[i]).Bankrupt);

            State.CurrentPlayer = State.TurnOrder[i];
            State.Phase = TurnPhase.PreRoll;
            State.DoublesThisTurn = 0;
            State.CanRollAgain = false;
            State.PendingPurchase = -1;
            State.BuiltThisTurn.Clear();
            State.TurnNumber++;
            EmitTurnStarted();
        }

        bool CheckGameOver()
        {
            var active = State.ActivePlayers.ToList();
            if (active.Count > 1) return false;

            State.Phase = TurnPhase.GameOver;
            State.Winner = active.Count == 1 ? active[0].Id : -1;
            State.Debts.Clear();
            State.Auction = null;
            State.AuctionQueue.Clear();
            State.MortgageTransfers.Clear();
            State.Trades.Clear();
            State.PendingJailMove = -1;
            State.EndTurnWhenClear = false;
            State.CanRollAgain = false;
            Emit(new GameEvent { Type = EventType.GameOver, Player = State.Winner, Text = State.Winner >= 0 ? Name(State.Winner) + " wins!" : "Game over." });
            return true;
        }

        List<int> RollForOrder(List<int> contenders)
        {
            var rolls = new Dictionary<int, int>();
            foreach (int id in contenders)
            {
                var d = dice.Roll();
                rolls[id] = d[0] + d[1];
                Emit(new GameEvent { Type = EventType.TurnOrderRoll, Player = id, Dice = d, Amount = d[0] + d[1], Text = $"{State.Player(id).Name} rolled {d[0] + d[1]} for turn order" });
            }

            var order = new List<int>();
            foreach (var tied in contenders.GroupBy(id => rolls[id]).OrderByDescending(g => g.Key))
            {
                var group = tied.ToList();
                order.AddRange(group.Count == 1 ? group : RollForOrder(group));
            }
            return order;
        }

        List<string> Shuffle(IEnumerable<string> ids)
        {
            var list = ids.ToList();
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
            return list;
        }

        // ---- helpers ----

        void RequireCurrent(int pid)
        {
            if (State.CurrentPlayer != pid) throw new RuleException("It is not your turn.");
        }

        void RequireNotBlocked()
        {
            if (State.Auction != null || State.AuctionQueue.Count > 0) throw new RuleException("Wait for the auction to finish.");
            if (State.Debts.Count > 0) throw new RuleException($"Waiting for {Name(State.Debts[0].Debtor)} to pay ${State.Debts[0].Total}.");
            if (State.MortgageTransfers.Count > 0) throw new RuleException($"Waiting for {Name(State.MortgageTransfers[0].Player)} to settle a mortgaged property.");
            if (State.IsBlocked) throw new RuleException("Waiting for the game to settle.");
        }

        void RequireNoAuction()
        {
            if (State.Auction != null) throw new RuleException("Not allowed during an auction.");
        }

        string Name(int pid) => pid == Bank ? "the Bank" : State.Player(pid).Name;
        string SpaceName(int index) => Data.Space(index).Name;

        void EmitTurnStarted()
        {
            var p = State.Player(State.CurrentPlayer);
            Emit(new GameEvent { Type = EventType.TurnStarted, Player = p.Id, Text = $"{p.Name}'s turn" + (p.InJail ? " (in jail)" : "") });
        }

        void Emit(GameEvent e)
        {
            events.Add(e);
            State.Log.Add(e);
            if (State.Log.Count > MaxLog) State.Log.RemoveRange(0, State.Log.Count - MaxLog);
        }
    }
}
