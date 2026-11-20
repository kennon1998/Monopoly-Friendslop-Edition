using UnityEngine;
using static Monopoly.Game.Gui;

namespace Monopoly.Game
{
    /// <summary>
    /// The Esc menu. Opening it is personal: the game keeps running for everyone else while you change your own sound
    /// and graphics settings (saved per machine in <see cref="GameSettings"/>). Its "Pause for everyone" button freezes
    /// the game (animations, auction countdown, the city) by stopping game time; online that pause is shared, any
    /// player can pause or resume, and everyone sees the menu with who paused.
    /// </summary>
    public sealed partial class HotSeatGame
    {
        bool localPause, showMenu;

        /// <summary>A lost connection overrides the pause so the Rejoin dialog can show.</summary>
        bool Paused => engine != null && netProblem == null && (net != null ? net.Paused : localPause);

        /// <summary>The menu is up: opened with Esc, or held open by a pause for everyone.</summary>
        bool MenuUp => engine != null && netProblem == null && (showMenu || Paused);

        void TogglePause()
        {
            if (net != null) net.RequestPause(!net.Paused, localPlayer >= 0 ? S.Player(localPlayer).Name : "The host");
            else localPause = !localPause;
        }

        /// <summary>Esc: resume a pause, otherwise open or close the menu.</summary>
        void OnEscape()
        {
            if (Paused)
            {
                TogglePause();
                showMenu = false;
            }
            else showMenu = !showMenu;
        }

        void ToggleMenu()
        {
            if (Paused) return;
            showMenu = !showMenu;
            if (!showMenu) PlayerPrefs.Save();
        }

        void UpdatePause() => Time.timeScale = Paused ? 0f : 1f;

        void OnDestroy() => Time.timeScale = 1f;

        void DrawPauseMenu()
        {
            Fill(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.55f));
            bool paused = Paused;
            float h = 640f + (paused ? 30f : 0f);
            var r = new Rect(W / 2f - 280f, Mathf.Max(20f, (H - h) / 2f), 560f, h);
            DialogFrame(r, -1, paused ? "Paused" : "Menu");
            float y = r.y + 64f;
            if (paused)
            {
                string by = net != null && !string.IsNullOrEmpty(net.PausedBy) ? $"Paused by {net.PausedBy}" : "The game is paused";
                GUI.Label(new Rect(r.x, y, r.width, 26f), by, centered);
                y += 30f;
            }

            // Back to the game, and the shared pause.
            float half = (r.width - 90f) / 2f;
            if (paused)
            {
                if (BigButton(new Rect(r.x + 40f, y, r.width - 80f, 46f), ActionGreen, "Resume for everyone (Esc)")) Do(OnEscape);
            }
            else
            {
                if (BigButton(new Rect(r.x + 40f, y, half, 46f), ActionGreen, "Back to game (Esc)")) Do(ToggleMenu);
                if (BigButton(new Rect(r.x + 50f + half, y, half, 46f), new Color(0.78f, 0.55f, 0.08f), "Pause for everyone"))
                    Do(() => { TogglePause(); showMenu = false; });
            }
            y += 58f;

            SettingsRows(r, ref y, label, centered, button, Style(bold, 18, TextAnchor.MiddleLeft, color: Gold));

            string leave = net != null ? "Leave game (you can rejoin)" : "Quit to main menu";
            if (BigButton(new Rect(r.x + 40f, r.yMax - 62f, r.width - 80f, 46f), ActionRed, leave))
                Do(() => { PlayerPrefs.Save(); ExitToMenu(); });
        }
    }
}
