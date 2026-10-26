using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;

namespace Monopoly.Core
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum SpaceType { Go, Property, CommunityChest, Tax, Railroad, Chance, Jail, Utility, FreeParking, GoToJail }

    [JsonConverter(typeof(StringEnumConverter))]
    public enum DeckType { Chance, CommunityChest }

    [JsonConverter(typeof(StringEnumConverter))]
    public enum CardAction
    {
        AdvanceTo, AdvanceToNearest, Collect, Pay, GetOutOfJailFree, MoveBack, GoToJail,
        Repairs, PayEachPlayer, CollectFromEachPlayer
    }

    public sealed class SpaceData
    {
        public int Index;
        public string Name;
        public SpaceType Type;
        public string Group;
        public int Tax;
    }

    public sealed class GroupData
    {
        public string Name;
        public string Color;
        public int HouseCost;
        public List<int> Members = new List<int>();
    }

    /// <summary>One title deed: a colored property, railroad or utility.</summary>
    public sealed class DeedData
    {
        public int Index;
        public string Name;
        public SpaceType Kind;
        public string Group;
        public int Price;
        public int Mortgage;
        public int Unmortgage;

        // Colored properties
        public int Rent;
        public int RentColorSet;
        public int[] RentHouses;
        public int RentHotel;
        public int HouseCost;
        public int HotelCost;

        // Railroads: rent by number owned (1-4). Utilities: dice multiplier by number owned (1-2).
        public int[] RentByCount;
        public int[] DiceMultiplierByCount;
    }

    public sealed class CardData
    {
        public string Id;
        public CardAction Action;
        public string Text;
        public int Target;
        public string Kind;
        public int RentMultiplier;
        public int DiceMultiplier;
        public bool RollNewDice;
        public bool CollectGoIfPassed;
        public int Amount;
        public int Spaces;
        public int PerHouse;
        public int PerHotel;
    }

    public sealed class HouseRules
    {
        public bool FreeParkingPot;
        public bool DoubleGoOnLanding;
        public bool NoAuctions;
        public bool FirstLapNoBuy;
        public bool NoRentInJail;
        public bool EvenBuildingOff;
        public bool LuxuryTax75;
        public bool AuctionStartAny;

        public HouseRules Clone() => (HouseRules)MemberwiseClone();
    }

    public sealed class RulesData
    {
        public int MinPlayers = 2;
        public int MaxPlayers = 6;
        public int StartingCash = 1500;
        public int GoSalary = 200;
        public int IncomeTax = 200;
        public int LuxuryTax = 100;
        public int DoublesInARowToJail = 3;
        public int JailIndex = 10;
        public int JailFine = 50;
        public int MaxJailTurns = 3;
        public int BankHouses = 32;
        public int BankHotels = 12;
        public int MaxHousesPerLot = 4;
        public double MortgageTransferFeeRate = 0.1;
        public int AuctionStartingBid = 10;
        public int AuctionMinIncrement = 1;
        public string CommunityChestDeck = "Classic2008";
        public HouseRules HouseRules = new HouseRules();
    }

    /// <summary>Static game data loaded from Assets/Resources/GameData/*.json.</summary>
    public sealed class GameData
    {
        public const int BoardSize = 40;

        public List<SpaceData> Spaces;
        public Dictionary<string, GroupData> Groups;
        public Dictionary<int, DeedData> Deeds;
        public List<CardData> ChanceCards;
        public Dictionary<string, List<CardData>> CommunityChestDecks;
        public RulesData Rules;

        Dictionary<string, CardData> cardsById;
        Dictionary<string, DeckType> deckById;

        public SpaceData Space(int index) => Spaces[index];
        public DeedData Deed(int index) => Deeds[index];
        public bool IsOwnable(int index) => Deeds.ContainsKey(index);

        public CardData Card(string id) => cardsById[id];
        public DeckType DeckOf(string cardId) => deckById[cardId];

        public List<CardData> CommunityChestCards(string deckName)
        {
            if (!CommunityChestDecks.TryGetValue(deckName ?? Rules.CommunityChestDeck, out var deck))
                throw new ArgumentException("Unknown Community Chest deck: " + deckName);
            return deck;
        }

        /// <summary>Indices of every deed in a group (color group, "Railroad" or "Utility").</summary>
        public List<int> GroupMembers(string group) => Groups[group].Members;

        public static GameData Load(string boardJson, string deedsJson, string chanceJson, string communityChestJson, string rulesJson)
        {
            var data = new GameData();

            var board = JObject.Parse(boardJson);
            data.Spaces = board["spaces"].ToObject<List<SpaceData>>();
            data.Groups = new Dictionary<string, GroupData>();
            foreach (var g in (JObject)board["groups"])
            {
                data.Groups[g.Key] = new GroupData
                {
                    Name = g.Key,
                    Color = (string)g.Value["color"],
                    HouseCost = (int)g.Value["houseCost"],
                };
            }
            data.Groups["Railroad"] = new GroupData { Name = "Railroad" };
            data.Groups["Utility"] = new GroupData { Name = "Utility" };

            var deeds = JObject.Parse(deedsJson);
            data.Deeds = new Dictionary<int, DeedData>();
            foreach (var d in deeds["properties"].ToObject<List<DeedData>>())
            {
                d.Kind = SpaceType.Property;
                data.Deeds[d.Index] = d;
            }
            foreach (var d in deeds["railroads"].ToObject<List<DeedData>>())
            {
                d.Kind = SpaceType.Railroad;
                d.Group = "Railroad";
                data.Deeds[d.Index] = d;
            }
            foreach (var d in deeds["utilities"].ToObject<List<DeedData>>())
            {
                d.Kind = SpaceType.Utility;
                d.Group = "Utility";
                data.Deeds[d.Index] = d;
            }
            foreach (var d in data.Deeds.Values.OrderBy(d => d.Index))
                data.Groups[d.Group].Members.Add(d.Index);

            data.ChanceCards = JObject.Parse(chanceJson)["cards"].ToObject<List<CardData>>();

            var cc = JObject.Parse(communityChestJson);
            data.CommunityChestDecks = cc["decks"].ToObject<Dictionary<string, List<CardData>>>();

            data.Rules = ParseRules(JObject.Parse(rulesJson));
            data.Rules.CommunityChestDeck = (string)cc["default"] ?? data.Rules.CommunityChestDeck;
            var rulesDeck = (string)JObject.Parse(rulesJson).SelectToken("decks.communityChest");
            if (rulesDeck != null) data.Rules.CommunityChestDeck = rulesDeck;

            data.cardsById = new Dictionary<string, CardData>();
            data.deckById = new Dictionary<string, DeckType>();
            foreach (var c in data.ChanceCards)
            {
                data.cardsById[c.Id] = c;
                data.deckById[c.Id] = DeckType.Chance;
            }
            foreach (var deck in data.CommunityChestDecks.Values)
            {
                foreach (var c in deck)
                {
                    data.cardsById[c.Id] = c;
                    data.deckById[c.Id] = DeckType.CommunityChest;
                }
            }

            data.Validate();
            return data;
        }

        static RulesData ParseRules(JObject j)
        {
            var r = new RulesData();
            int Int(string path, int fallback) => (int?)j.SelectToken(path) ?? fallback;
            bool Bool(string path) => (bool?)j.SelectToken(path) ?? false;

            r.MinPlayers = Int("players.min", r.MinPlayers);
            r.MaxPlayers = Int("players.max", r.MaxPlayers);
            r.StartingCash = Int("startingCash", r.StartingCash);
            r.GoSalary = Int("goSalary", r.GoSalary);
            r.IncomeTax = Int("incomeTax", r.IncomeTax);
            r.LuxuryTax = Int("luxuryTax", r.LuxuryTax);
            r.DoublesInARowToJail = Int("doublesInARowToJail", r.DoublesInARowToJail);
            r.JailIndex = Int("jail.index", r.JailIndex);
            r.JailFine = Int("jail.fine", r.JailFine);
            r.MaxJailTurns = Int("jail.maxTurnsBeforeForcedPay", r.MaxJailTurns);
            r.BankHouses = Int("bank.houses", r.BankHouses);
            r.BankHotels = Int("bank.hotels", r.BankHotels);
            r.MaxHousesPerLot = Int("buildings.maxHousesPerLot", r.MaxHousesPerLot);
            r.MortgageTransferFeeRate = (double?)j.SelectToken("mortgage.transferFeeRate") ?? r.MortgageTransferFeeRate;
            r.AuctionStartingBid = Int("auction.startingBid", r.AuctionStartingBid);
            r.AuctionMinIncrement = Int("auction.minIncrement", r.AuctionMinIncrement);

            r.HouseRules = new HouseRules
            {
                FreeParkingPot = Bool("houseRules.freeParkingPot"),
                DoubleGoOnLanding = Bool("houseRules.doubleGoOnLanding"),
                NoAuctions = Bool("houseRules.noAuctions"),
                FirstLapNoBuy = Bool("houseRules.firstLapNoBuy"),
                NoRentInJail = Bool("houseRules.noRentInJail"),
                EvenBuildingOff = Bool("houseRules.evenBuildingOff"),
                LuxuryTax75 = Bool("houseRules.luxuryTax75"),
                AuctionStartAny = Bool("houseRules.auctionStartAny"),
            };
            return r;
        }

        void Validate()
        {
            if (Spaces.Count != BoardSize)
                throw new InvalidOperationException($"board.json has {Spaces.Count} spaces, expected {BoardSize}");
            for (int i = 0; i < BoardSize; i++)
            {
                if (Spaces[i].Index != i)
                    throw new InvalidOperationException($"board.json space {i} has index {Spaces[i].Index}");
                bool ownable = Spaces[i].Type == SpaceType.Property || Spaces[i].Type == SpaceType.Railroad || Spaces[i].Type == SpaceType.Utility;
                if (ownable != Deeds.ContainsKey(i))
                    throw new InvalidOperationException($"Space {i} ({Spaces[i].Name}) and deeds.json disagree on ownability");
            }
            if (Deeds.Count != 28)
                throw new InvalidOperationException($"deeds.json has {Deeds.Count} deeds, expected 28");
        }
    }
}
