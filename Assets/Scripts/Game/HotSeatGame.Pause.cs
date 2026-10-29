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

            Section(r, ref y, "Graphics");
            var sizes = GameSettings.Resolutions;
            int res = GameSettings.ResolutionIndex;
            string resLabel = res >= 0 && res < sizes.Length ? $"{sizes[res].width} x {sizes[res].height}" : $"{Screen.width} x {Screen.height}";
            int pick = Cycle(r, ref y, "Resolution", resLabel, res, sizes.Length);
            if (pick != res && sizes.Length > 0) { GameSettings.ResolutionIndex = pick; GameSettings.Apply(); }
            if (Toggle(r, ref y, "Fullscreen", GameSettings.Fullscreen, out bool full)) { GameSettings.Fullscreen = full; GameSettings.Apply(); }
            if (Toggle(r, ref y, "VSync", GameSettings.VSync, out bool vsync)) { GameSettings.VSync = vsync; GameSettings.Apply(); }
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !GameSettings.VSync;
            int fps = Cycle(r, ref y, "Frame rate cap", GameSettings.FpsLabel(GameSettings.FpsIndex), GameSettings.FpsIndex, GameSettings.FpsOptions.Length);
            if (fps != GameSettings.FpsIndex) { GameSettings.FpsIndex = fps; GameSettings.Apply(); }
            GUI.enabled = enabled;
            var names = QualitySettings.names;
            int quality = Cycle(r, ref y, "Graphics quality", names.Length > 0 ? names[GameSettings.Quality] : "Default", GameSettings.Quality, names.Length);
            if (quality != GameSettings.Quality) { GameSettings.Quality = quality; GameSettings.Apply(); }

            Section(r, ref y, "Sound");
            GameSettings.MasterVolume = Slider(r, ref y, "Master volume", GameSettings.MasterVolume);
            GameSettings.MusicVolume = Slider(r, ref y, "Music", GameSettings.MusicVolume);
            GameSettings.EffectsVolume = Slider(r, ref y, "Effects", GameSettings.EffectsVolume);

            Section(r, ref y, "Gameplay");
            int speed = Cycle(r, ref y, "Animation speed", GameSettings.AnimationSpeed + "x", GameSettings.SpeedIndex, GameSettings.SpeedOptions.Length);
            if (speed != GameSettings.SpeedIndex) GameSettings.SpeedIndex = speed;

            string leave = net != null ? "Leave game (you can rejoin)" : "Quit to main menu";
            if (BigButton(new Rect(r.x + 40f, r.yMax - 62f, r.width - 80f, 46f), ActionRed, leave))
                Do(() => { PlayerPrefs.Save(); ExitToMenu(); });
        }

        // ---- settings rows ----

        void Section(Rect r, ref float y, string heading)
        {
            GUI.Label(new Rect(r.x + 30f, y, r.width - 60f, 28f), heading, Style(bold, 18, TextAnchor.MiddleLeft, color: Gold));
            y += 30f;
        }

        int Cycle(Rect r, ref float y, string name, string value, int index, int count)
        {
            GUI.Label(new Rect(r.x + 40f, y, 200f, 32f), name, label);
            int result = index;
            if (count > 0)
            {
                if (GUI.Button(new Rect(r.xMax - 290f, y, 36f, 32f), "<", button)) result = ((index < 0 ? 0 : index) - 1 + count) % count;
                if (GUI.Button(new Rect(r.xMax - 76f, y, 36f, 32f), ">", button)) result = ((index < 0 ? -1 : index) + 1) % count;
            }
            GUI.Label(new Rect(r.xMax - 254f, y, 178f, 32f), value, centered);
            y += 36f;
            return result;
        }

        bool Toggle(Rect r, ref float y, string name, bool value, out bool result)
        {
            GUI.Label(new Rect(r.x + 40f, y, 200f, 32f), name, label);
            result = GUI.Toggle(new Rect(r.xMax - 290f, y, 250f, 32f), value, value ? "On" : "Off", button);
            y += 36f;
            return result != value;
        }

        float Slider(Rect r, ref float y, string name, float value)
        {
            GUI.Label(new Rect(r.x + 40f, y, 200f, 32f), name, label);
            float result = GUI.HorizontalSlider(new Rect(r.xMax - 290f, y + 10f, 190f, 20f), value, 0f, 1f);
            GUI.Label(new Rect(r.xMax - 92f, y, 52f, 32f), Mathf.RoundToInt(result * 100f) + "%", centered);
            y += 32f;
            return result;
        }
    }
}
