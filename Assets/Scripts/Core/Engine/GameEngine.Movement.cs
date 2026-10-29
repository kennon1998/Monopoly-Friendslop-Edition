using System.Linq;

namespace Monopoly.Core
{
    /// <summary>Rent modifiers from "advance to nearest" cards.</summary>
    sealed class RentContext
    {
        public int RailroadMultiplier = 1;
        /// <summary>When above 0, replaces the 4x / 10x utility multiplier.</summary>
        public int UtilityMultiplier;
        public bool RollNewDiceForUtility;
        public int UtilityDiceTotal = -1;
    }

    public sealed partial class GameEngine
    {
        const int LuxuryTaxIndex = 38;

        void Roll(int pid)
        {
            RequireCurrent(pid);
            RequireNotBlocked();
            bool allowed = State.Phase == TurnPhase.PreRoll || (State.Phase == TurnPhase.PostRoll && State.CanRollAgain);
            if (!allowed) throw new RuleException(State.Phase == TurnPhase.AwaitingBuyDecision ? "Buy or decline the property first." : "You cannot roll now.");

            var p = State.Player(pid);
            var d = dice.Roll();
            State.LastDice = d;
            bool doubles = d[0] == d[1];
            int total = d[0] + d[1];
            Emit(new GameEvent { Type = EventType.DiceRolled, Player = pid, Dice = d, Amount = total, Text = $"{p.Name} rolled {d[0]} + {d[1]}" + (doubles ? " (doubles)" : "") });

            State.Phase = TurnPhase.PostRoll;
            State.CanRollAgain = false;

            if (p.InJail)
            {
                RollInJail(p, doubles, total);
                return;
            }

            if (doubles)
            {
                State.DoublesThisTurn++;
                if (State.DoublesThisTurn >= Rules.DoublesInARowToJail)
                {
                    SendToJail(p, "rolled doubles three times in a row");
                    return;
                }
            }

            MoveBy(p, total, null);
            if (doubles && !p.InJail) State.CanRollAgain = true;
        }

        void RollInJail(PlayerState p, bool doubles, int total)
        {
            if (doubles)
            {
                // Doubles out of jail: move by that roll, no extra roll.
                ReleaseFromJail(p, "rolled doubles");
                MoveBy(p, total, null);
                return;
            }

            p.JailTurns++;
            if (p.JailTurns >= Rules.MaxJailTurns)
            {
                if (p.JailCards.Count > 0)
                {
                    // Third failure with a Get Out of Jail Free card in hand: the card is used instead of the fine.
                    SpendJailCard(p);
                    ReleaseFromJail(p, "used a Get Out of Jail Free card");
                    MoveBy(p, total, null);
                    return;
                }
                // Third failure: must pay the fine, then move by this roll (ProcessQueue moves once the fine is paid).
                Charge(p.Id, null, Rules.JailFine, "Jail fine", toPot: true);
                State.PendingJailMove = total;
                return;
            }
            Emit(new GameEvent { Type = EventType.StayedInJail, Player = p.Id, Text = $"{p.Name} stays in jail ({p.JailTurns}/{Rules.MaxJailTurns})" });
        }

        void PayJailFine(int pid)
        {
            RequireCurrent(pid);
            RequireNotBlocked();
            var p = State.Player(pid);
            if (!p.InJail) throw new RuleException("You are not in jail.");
            if (State.Phase != TurnPhase.PreRoll) throw new RuleException("Pay the fine before rolling.");
            if (p.JailTurns >= Rules.MaxJailTurns - 1) throw new RuleException("On your third turn in jail you must roll first.");
            if (p.Cash < Rules.JailFine) throw new RuleException($"You need ${Rules.JailFine}.");

            PayToBank(p, Rules.JailFine, "Jail fine", toPot: true);
            ReleaseFromJail(p, "paid the fine");
        }

        void UseJailCard(int pid)
        {
            RequireCurrent(pid);
            RequireNotBlocked();
            var p = State.Player(pid);
            if (!p.InJail) throw new RuleException("You are not in jail.");
            if (State.Phase != TurnPhase.PreRoll) throw new RuleException("Use the card before rolling.");
            if (p.JailCards.Count == 0) throw new RuleException("You have no Get Out of Jail Free card.");

            SpendJailCard(p);
            ReleaseFromJail(p, "used a Get Out of Jail Free card");
        }

        void SpendJailCard(PlayerState p)
        {
            string card = p.JailCards[0];
            p.JailCards.RemoveAt(0);
            ReturnCardToDeck(card);
            Emit(new GameEvent { Type = EventType.JailCardUsed, Player = p.Id, CardId = card, Text = $"{p.Name} used a Get Out of Jail Free card" });
        }

        void ReleaseFromJail(PlayerState p, string how)
        {
            p.InJail = false;
            p.JailTurns = 0;
            Emit(new GameEvent { Type = EventType.LeftJail, Player = p.Id, Text = $"{p.Name} left jail ({how})" });
        }

        void SendToJail(PlayerState p, string why)
        {
            p.Position = Rules.JailIndex;
            p.InJail = true;
            p.JailTurns = 0;
            State.CanRollAgain = false;
            State.DoublesThisTurn = 0;
            Emit(new GameEvent { Type = EventType.SentToJail, Player = p.Id, DeedIndex = Rules.JailIndex, Text = $"{p.Name} goes to jail ({why})" });
        }

        void MoveBy(PlayerState p, int steps, RentContext ctx)
        {
            int from = p.Position;
            int to = (from + steps) % GameData.BoardSize;
            p.Position = to;
            Emit(new GameEvent { Type = EventType.Moved, Player = p.Id, DeedIndex = to, Amount = steps, Text = $"{p.Name} moves to {SpaceName(to)}" });
            if (from + steps >= GameData.BoardSize) CollectGo(p, to == 0);
            ResolveSpace(p, ctx);
        }

        /// <summary>Card movement forward to a target space.</summary>
        void MoveTo(PlayerState p, int target, bool collectGo, RentContext ctx)
        {
            int from = p.Position;
            p.Position = target;
            int steps = (target - from + GameData.BoardSize) % GameData.BoardSize;
            Emit(new GameEvent { Type = EventType.Moved, Player = p.Id, DeedIndex = target, Amount = steps, Text = $"{p.Name} advances to {SpaceName(target)}" });
            if (collectGo && target <= from) CollectGo(p, target == 0);
            ResolveSpace(p, ctx);
        }

        void MoveBack(PlayerState p, int spaces)
        {
            int to = (p.Position - spaces + GameData.BoardSize) % GameData.BoardSize;
            p.Position = to;
            Emit(new GameEvent { Type = EventType.Moved, Player = p.Id, DeedIndex = to, Amount = -spaces, Text = $"{p.Name} goes back {spaces} spaces to {SpaceName(to)}" });
            ResolveSpace(p, null);
        }

        void CollectGo(PlayerState p, bool landedOnGo)
        {
            int amount = Rules.GoSalary * (landedOnGo && House.DoubleGoOnLanding ? 2 : 1);
            p.Cash += amount;
            p.HasPassedGo = true;
            Emit(new GameEvent { Type = EventType.PassedGo, Player = p.Id, Amount = amount, Text = $"{p.Name} collects ${amount} from GO" });
        }

        void ResolveSpace(PlayerState p, RentContext ctx)
        {
            var space = Data.Space(p.Position);
            switch (space.Type)
            {
                case SpaceType.Property:
                case SpaceType.Railroad:
                case SpaceType.Utility:
                    LandOnDeed(p, ctx);
                    break;
                case SpaceType.Tax:
                    int tax = space.Index == LuxuryTaxIndex
                        ? (House.LuxuryTax75 ? 75 : Rules.LuxuryTax)
                        : Rules.IncomeTax;
                    Charge(p.Id, null, tax, space.Name, toPot: true);
                    break;
                case SpaceType.Chance:
                    DrawCard(p, DeckType.Chance);
                    break;
                case SpaceType.CommunityChest:
                    DrawCard(p, DeckType.CommunityChest);
                    break;
                case SpaceType.GoToJail:
                    SendToJail(p, "landed on Go To Jail");
                    break;
                case SpaceType.FreeParking:
                    if (House.FreeParkingPot && State.FreeParkingPot > 0)
                    {
                        int pot = State.FreeParkingPot;
                        State.FreeParkingPot = 0;
                        p.Cash += pot;
                        Emit(new GameEvent { Type = EventType.FreeParkingPayout, Player = p.Id, Amount = pot, Text = $"{p.Name} collects ${pot} from Free Parking" });
                    }
                    break;
            }
        }

        void LandOnDeed(PlayerState p, RentContext ctx)
        {
            var deed = State.Deed(p.Position);
            if (deed.Owner == Bank)
            {
                if (House.FirstLapNoBuy && !p.HasPassedGo) return;
                State.Phase = TurnPhase.AwaitingBuyDecision;
                State.PendingPurchase = deed.Index;
                return;
            }
            if (deed.Owner == p.Id) return;

            if (ctx != null && ctx.RollNewDiceForUtility && Data.Deed(deed.Index).Kind == SpaceType.Utility && !deed.Mortgaged)
            {
                var d = dice.Roll();
                ctx.UtilityDiceTotal = d[0] + d[1];
                Emit(new GameEvent { Type = EventType.DiceRolled, Player = p.Id, Dice = d, Amount = ctx.UtilityDiceTotal, Text = $"{p.Name} rolls {d[0]} + {d[1]} for utility rent" });
            }

            int rent = Rent(deed.Index, ctx);
            if (rent > 0) Charge(p.Id, new[] { deed.Owner }, rent, "Rent for " + SpaceName(deed.Index));
        }

        void DrawCard(PlayerState p, DeckType deckType)
        {
            var deck = deckType == DeckType.Chance ? State.ChanceDeck : State.CommunityChestDeckOrder;
            if (deck.Count == 0) return;

            string id = deck[0];
            deck.RemoveAt(0);
            var card = Data.Card(id);
            if (card.Action != CardAction.GetOutOfJailFree) deck.Add(id);
            Emit(new GameEvent { Type = EventType.CardDrawn, Player = p.Id, CardId = id, Text = $"{p.Name} draws {(deckType == DeckType.Chance ? "Chance" : "Community Chest")}: {card.Text}" });
            ApplyCard(p, card);
        }

        void ApplyCard(PlayerState p, CardData card)
        {
            switch (card.Action)
            {
                case CardAction.AdvanceTo:
                    MoveTo(p, card.Target, card.CollectGoIfPassed, null);
                    break;

                case CardAction.AdvanceToNearest:
                {
                    var kind = card.Kind == "Utility" ? SpaceType.Utility : SpaceType.Railroad;
                    int target = Nearest(p.Position, kind);
                    var ctx = kind == SpaceType.Railroad
                        ? new RentContext { RailroadMultiplier = card.RentMultiplier > 0 ? card.RentMultiplier : 2 }
                        : new RentContext { UtilityMultiplier = card.DiceMultiplier > 0 ? card.DiceMultiplier : 10, RollNewDiceForUtility = card.RollNewDice };
                    MoveTo(p, target, card.CollectGoIfPassed, ctx);
                    break;
                }

                case CardAction.Collect:
                    p.Cash += card.Amount;
                    Emit(new GameEvent { Type = EventType.ReceivedMoney, Player = p.Id, Other = Bank, Amount = card.Amount, Text = $"{p.Name} collects ${card.Amount}" });
                    break;

                case CardAction.Pay:
                    Charge(p.Id, null, card.Amount, card.Text, toPot: true);
                    break;

                case CardAction.GetOutOfJailFree:
                    p.JailCards.Add(card.Id);
                    Emit(new GameEvent { Type = EventType.JailCardReceived, Player = p.Id, CardId = card.Id, Text = $"{p.Name} keeps a Get Out of Jail Free card" });
                    break;

                case CardAction.MoveBack:
                    MoveBack(p, card.Spaces);
                    break;

                case CardAction.GoToJail:
                    SendToJail(p, "card");
                    break;

                case CardAction.Repairs:
                {
                    var owned = State.DeedsOwnedBy(p.Id).ToList();
                    int houses = owned.Where(d => d.Buildings > 0 && d.Buildings < 5).Sum(d => d.Buildings);
                    int hotels = owned.Count(d => d.Buildings == 5);
                    int cost = houses * card.PerHouse + hotels * card.PerHotel;
                    if (cost > 0) Charge(p.Id, null, cost, $"Repairs ({houses} houses, {hotels} hotels)", toPot: true);
                    break;
                }

                case CardAction.PayEachPlayer:
                {
                    var others = State.ActivePlayers.Where(o => o.Id != p.Id).Select(o => o.Id).ToArray();
                    if (others.Length > 0) Charge(p.Id, others, card.Amount, card.Text);
                    break;
                }

                case CardAction.CollectFromEachPlayer:
                    foreach (var o in State.ActivePlayers.Where(o => o.Id != p.Id).ToList())
                        Charge(o.Id, new[] { p.Id }, card.Amount, card.Text);
                    break;
            }
        }

        int Nearest(int from, SpaceType kind)
        {
            for (int step = 1; step <= GameData.BoardSize; step++)
            {
                int i = (from + step) % GameData.BoardSize;
                if (Data.Space(i).Type == kind) return i;
            }
            return from;
        }

        void ReturnCardToDeck(string cardId)
        {
            if (Data.DeckOf(cardId) == DeckType.Chance) State.ChanceDeck.Add(cardId);
            else State.CommunityChestDeckOrder.Add(cardId);
        }
    }
}
