using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Monopoly.Core.Tests
{
    /// <summary>Dice that return queued values, so every test controls movement exactly.</summary>
    public sealed class ScriptedDice : IDice
    {
        readonly Queue<int[]> rolls = new Queue<int[]>();

        public void Push(int a, int b) => rolls.Enqueue(new[] { a, b });

        public int[] Roll()
        {
            if (rolls.Count == 0) throw new InvalidOperationException("Test rolled more dice than it scripted.");
            return rolls.Dequeue();
        }
    }

    /// <summary>A game with scripted dice, seat order turns and helpers to set up board positions.</summary>
    public sealed class TestGame
    {
        static GameData data;

        public static GameData Data => data ??= LoadData();

        public readonly GameEngine Engine;
        public readonly ScriptedDice Dice = new ScriptedDice();
        public GameState State => Engine.State;

        public TestGame(int players = 2, HouseRules houseRules = null)
        {
            var names = Enumerable.Range(0, players).Select(i => "P" + i).ToList();
            Engine = GameEngine.NewGame(Data, names, Dice, new SystemRandom(1234), houseRules, rollForOrder: false);
        }

        public PlayerState P(int id) => State.Player(id);
        public DeedState Deed(int index) => State.Deed(index);

        public ActionResult Do(int pid, GameAction action) => Engine.Apply(pid, action);

        public ActionResult Ok(int pid, GameAction action)
        {
            var r = Engine.Apply(pid, action);
            Assert.IsTrue(r.Ok, $"{action.Type} by P{pid} was rejected: {r.Error}");
            return r;
        }

        public void Rejected(int pid, GameAction action)
        {
            var r = Engine.Apply(pid, action);
            Assert.IsFalse(r.Ok, $"{action.Type} by P{pid} should have been rejected");
        }

        public ActionResult Roll(int pid, int a, int b)
        {
            Dice.Push(a, b);
            return Ok(pid, GameAction.Of(ActionType.Roll));
        }

        public void EndTurn(int pid) => Ok(pid, GameAction.Of(ActionType.EndTurn));

        public void Give(int pid, params int[] deeds)
        {
            foreach (int d in deeds) Deed(d).Owner = pid;
        }

        /// <summary>Puts a card on top of its deck.</summary>
        public void TopCard(string id)
        {
            var deck = Data.DeckOf(id) == DeckType.Chance ? State.ChanceDeck : State.CommunityChestDeckOrder;
            deck.Remove(id);
            deck.Insert(0, id);
        }

        static GameData LoadData()
        {
            string dir = FindDataDirectory();
            string Read(string file) => File.ReadAllText(Path.Combine(dir, file));
            return GameData.Load(Read("board.json"), Read("deeds.json"), Read("chance.json"), Read("community_chest.json"), Read("rules.json"));
        }

        /// <summary>Walks up from the working and assembly directories to find Assets/Resources/GameData.</summary>
        static string FindDataDirectory()
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            {
                for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
                {
                    string candidate = Path.Combine(dir.FullName, "Assets", "Resources", "GameData");
                    if (File.Exists(Path.Combine(candidate, "board.json"))) return candidate;
                }
            }
            throw new DirectoryNotFoundException("Could not find Assets/Resources/GameData");
        }
    }
}
