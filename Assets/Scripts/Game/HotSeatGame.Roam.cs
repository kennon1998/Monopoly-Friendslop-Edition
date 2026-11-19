using System.Linq;
using Monopoly.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using static Monopoly.Game.Gui;

namespace Monopoly.Game
{
    /// <summary>
    /// Roam mode for bankrupt players: V takes over a citizen, C jumps straight into a car (<see cref="CityView"/>
    /// Roam does the moving). The board camera is switched off and the game UI is hidden except a small ticker and the
    /// key help; the game carries on underneath. V or Esc comes back. Online it is offered when this screen's seat
    /// is bankrupt; in hot seat when any seat is.
    /// </summary>
    public sealed partial class HotSeatGame
    {
        bool Roaming => view != null && view.City != null && view.City.Roaming;

        bool RoamAllowed => engine != null && view != null && S.Phase != TurnPhase.GameOver && netProblem == null
                            && (localPlayer >= 0 ? S.Player(localPlayer).Bankrupt : S.Players.Any(p => p.Bankrupt));

        static readonly (string key, string text)[] WalkKeys =
        {
            ("WASD", "Walk"), ("Shift", "Run"), ("Space", "Jump"), ("E", "Get in a car (walk up to one)"),
            ("Right mouse", "Look around"), ("Scroll", "Zoom"), ("V / Esc", "Back to the game"),
        };
        static readonly (string key, string text)[] WalkKeysNearCar =
        {
            ("WASD", "Walk"), ("Shift", "Run"), ("Space", "Jump"), ("E", "Get in the car"),
            ("Right mouse", "Look around"), ("Scroll", "Zoom"), ("V / Esc", "Back to the game"),
        };
        static readonly (string key, string text)[] DriveKeys =
        {
            ("W / S", "Drive / brake and reverse"), ("A / D", "Steer"), ("Shift", "Boost"), ("Space", "Handbrake"),
            ("E", "Get out"), ("Right mouse", "Look around"), ("Scroll", "Zoom"), ("V / Esc", "Back to the game"),
        };

        void StartRoam(bool drive)
        {
            if (Roaming || !RoamAllowed) return;
            if (!view.City.BeginRoam(drive))
            {
                Toast("There is no one free to take over");
                return;
            }
            view.Director.enabled = false;
            view.Director.SetDepthOfField(false);
        }

        void StopRoam()
        {
            if (!Roaming) return;
            view.City.EndRoam();
            view.Director.enabled = true;
            view.Director.SetDepthOfField(true);
        }

        /// <summary>
        /// V / C start roaming; while roaming this takes over the frame's input (the rest of Update is skipped, so
        /// the Esc that leaves roam does not also open the menu) and returns true.
        /// </summary>
        bool UpdateRoam(Keyboard kb)
        {
            if (!Roaming)
            {
                if (kb == null || !RoamAllowed || MenuUp || showProperties || showTrade || confirmBankrupt >= 0) return false;
                if (kb.vKey.wasPressedThisFrame) StartRoam(false);
                else if (kb.cKey.wasPressedThisFrame) StartRoam(true);
                return Roaming;
            }
            if (!RoamAllowed || (kb != null && (kb.vKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))) StopRoam();
            else if (kb != null && kb.eKey.wasPressedThisFrame && !view.City.RoamToggleCar()) Toast("Walk up to a car to get in");
            // The game keeps going: pause, auction countdowns and money animations still run.
            UpdatePause();
            UpdateFlow();
            view.Speed = GameSettings.AnimationSpeed;
            return true;
        }

        /// <summary>The roaming HUD: a ticker of whose turn it is and the latest events, and the keys.</summary>
        void DrawRoam()
        {
            var played = view.Played;
            int from = Mathf.Max(0, played.Count - 3);
            var tick = new Rect(W / 2f - 320f, 12f, 640f, 38f + (played.Count - from) * 22f);
            Fill(tick, new Color(0f, 0f, 0f, 0.45f), 10f);
            GUI.Label(new Rect(tick.x + 14f, tick.y + 6f, tick.width - 28f, 26f), S.Player(S.CurrentPlayer).Name + "'s turn",
                Style(bold, 16, TextAnchor.MiddleLeft, color: Gold));
            for (int i = from; i < played.Count; i++)
                GUI.Label(new Rect(tick.x + 14f, tick.y + 32f + (i - from) * 22f, tick.width - 28f, 22f), played[i], small);

            var city = view.City;
            var rows = city.RoamDriving ? DriveKeys : city.RoamCarNearby ? WalkKeysNearCar : WalkKeys;
            const float row = 28f;
            var panel = new Rect(16f, H - 24f - rows.Length * row - 44f, 380f, rows.Length * row + 44f);
            Fill(panel, new Color(0f, 0f, 0f, 0.5f), 10f);
            GUI.Label(new Rect(panel.x + 14f, panel.y + 6f, panel.width, 28f), city.RoamDriving ? "Driving" : "Roaming the city",
                Style(bold, 17, TextAnchor.MiddleLeft, color: Gold));
            float y = panel.y + 40f;
            foreach (var (key, text) in rows)
            {
                KeyPill(new Vector2(panel.x + 14f, y + 3f), key, keyPill);
                GUI.Label(new Rect(panel.x + 150f, y, panel.width - 160f, row), text, promptText);
                y += row;
            }
            DrawToast();
            if (MenuUp) DrawPauseMenu();
        }
    }
}
