using System;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// Rolling for turn order in the colosseum (<see cref="Arena"/>): while <see cref="InArena"/> every piece stands on
    /// its pedestal, the dice are thrown into the arena floor and the camera frames the arena. Leaving puts the pieces
    /// back on GO and the dice by the board, and the flyover carries the camera from the arena over the city to GO.
    /// </summary>
    public sealed partial class BoardView
    {
        Arena arena;
        Vector3[] boardDiceRest;

        /// <summary>The pieces are in the colosseum rolling for turn order.</summary>
        public bool InArena { get; private set; }

        public void EnterArena()
        {
            if (InArena) return;
            InArena = true;
            boardDiceRest = (Vector3[])diceRest.Clone();
            for (int d = 0; d < 2; d++)
            {
                diceRest[d] = Arena.DiceLanding + new Vector3(d == 0 ? -0.3f : 0.3f, DieSize / 2f, -0.8f);
                dice[d].position = diceRest[d];
            }
            SyncAll();
            var (eye, look) = Arena.Overview;
            director.Place(eye, look);
        }

        public void LeaveArena()
        {
            if (!InArena) return;
            InArena = false;
            for (int d = 0; d < 2; d++)
            {
                diceRest[d] = boardDiceRest[d];
                diceRestRotation[d] = Quaternion.identity;
                dice[d].SetPositionAndRotation(diceRest[d], Quaternion.identity);
            }
            SyncAll();
            RetireArena();
        }

        /// <summary>The game is under way: the colosseum becomes a cheap stand-in and its crowd goes home.</summary>
        public void RetireArena()
        {
            arena?.Simplify();
            city.ClearSpectators();
        }

        /// <summary>A piece's travel direction: along its side of the board, or along the row of pedestals.</summary>
        Vector3 Travel(int player) => InArena ? Arena.Right : BoardLayout.TravelDirection(shownPos[player]);

        /// <summary>Back to the wide arena view (after a throw lands, or when a roll is cancelled).</summary>
        void ArenaOverview()
        {
            var (eye, look) = Arena.Overview;
            director.Shot(eye, look, 0.8f, 0.5f);
        }

        /// <summary>
        /// The flyover after the turn order is settled, from the colosseum: up over its wall looking south over the
        /// river to the skyline, down across the park, past the towers' flank, out over the south-east corner and in
        /// to the pieces on GO (about 10 seconds, skippable).
        /// </summary>
        public void FlyoverFromArena(Action done)
        {
            var eyes = new[]
            {
                new Vector3(0f, 4.2f, 30.5f), new Vector3(-1.5f, 3.2f, 15.5f), new Vector3(-5.2f, 2.4f, 5.5f),
                new Vector3(-4.5f, 2.2f, -4f), new Vector3(2.5f, 3f, -9.8f), new Vector3(8.5f, 4.6f, -10.5f),
            };
            var looks = new[]
            {
                new Vector3(0f, 1.2f, 12f), new Vector3(0f, 1.8f, 2f), new Vector3(0f, 1.8f, -0.5f),
                new Vector3(0.5f, 1.4f, 0f), new Vector3(4f, 0.6f, -4.5f), new Vector3(5.6f, 0f, -5.8f),
            };
            director.Cinematic(eyes, looks, 10f, done);
        }
    }
}
