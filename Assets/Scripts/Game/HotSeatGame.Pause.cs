using UnityEngine;
using static Monopoly.Game.Gui;

namespace Monopoly.Game
{
    /// <summary>
    /// Pause: Esc or the Pause button freezes the game (animations, auction countdown, the city) by stopping game time.
    /// Online the pause is shared: any player can pause or resume, and everyone sees who paused.
    /// </summary>
    public sealed partial class HotSeatGame
    {
        bool localPause;

        /// <summary>A lost connection overrides the pause so the Rejoin dialog can show.</summary>
        bool Paused => engine != null && netProblem == null && (net != null ? net.Paused : localPause);

        void TogglePause()
        {
            if (net != null) net.RequestPause(!net.Paused, localPlayer >= 0 ? S.Player(localPlayer).Name : "The host");
            else localPause = !localPause;
        }

        void UpdatePause() => Time.timeScale = Paused ? 0f : 1f;

        void OnDestroy() => Time.timeScale = 1f;

        void DrawPauseMenu()
        {
            Fill(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.55f));
            var r = DialogRect(440f, 400f);
            DialogFrame(r, -1, "Paused");
            float y = r.y + 64f;
            if (net != null && !string.IsNullOrEmpty(net.PausedBy))
            {
                GUI.Label(new Rect(r.x, y, r.width, 26f), $"Paused by {net.PausedBy}", centered);
                y += 32f;
            }

            if (GUI.Button(new Rect(r.x + 40f, y, r.width - 80f, 46f), "Resume  (Esc)", button)) Do(TogglePause);
            y += 60f;

            GUI.Label(new Rect(r.x + 40f, y, 180f, 34f), "Animation speed", label);
            int speed = GameSettings.SpeedIndex;
            if (GUI.Button(new Rect(r.xMax - 190f, y, 34f, 34f), "<", button)) GameSettings.SpeedIndex = (speed + GameSettings.SpeedOptions.Length - 1) % GameSettings.SpeedOptions.Length;
            GUI.Label(new Rect(r.xMax - 156f, y, 82f, 34f), GameSettings.AnimationSpeed + "x", Style(label, align: TextAnchor.MiddleCenter));
            if (GUI.Button(new Rect(r.xMax - 74f, y, 34f, 34f), ">", button)) GameSettings.SpeedIndex = (speed + 1) % GameSettings.SpeedOptions.Length;
            y += 44f;

            GUI.Label(new Rect(r.x + 40f, y, 180f, 34f), "Volume", label);
            GameSettings.MasterVolume = GUI.HorizontalSlider(new Rect(r.xMax - 190f, y + 12f, 150f, 20f), GameSettings.MasterVolume, 0f, 1f);
            y += 50f;

            string leave = net != null ? "Leave game (you can rejoin)" : "Quit to main menu";
            if (GUI.Button(new Rect(r.x + 40f, y, r.width - 80f, 42f), leave, button)) Do(ExitToMenu);
        }
    }
}
