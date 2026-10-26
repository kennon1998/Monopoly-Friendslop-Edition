using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// Player settings saved in PlayerPrefs: display, frame rate, quality, volume and animation speed. Values are read
    /// from PlayerPrefs once and kept in memory (some are read every frame); setters write through only on change.
    /// </summary>
    public static class GameSettings
    {
        /// <summary>Frame rate caps; -1 is unlimited. Ignored while VSync is on.</summary>
        public static readonly int[] FpsOptions = { 30, 60, 120, 144, 240, -1 };
        public static readonly float[] SpeedOptions = { 0.75f, 1f, 1.5f, 2f };

        public static bool Fullscreen { get => Get("fullscreen", 1) == 1; set => Set("fullscreen", value ? 1 : 0); }
        public static bool VSync { get => Get("vsync", 1) == 1; set => Set("vsync", value ? 1 : 0); }
        public static int FpsIndex { get => Mathf.Clamp(Get("fps", 1), 0, FpsOptions.Length - 1); set => Set("fps", value); }
        public static int Quality { get => Mathf.Clamp(Get("quality", QualitySettings.GetQualityLevel()), 0, QualitySettings.names.Length - 1); set => Set("quality", value); }
        /// <summary>Index into <see cref="Resolutions"/>, or -1 for the current one.</summary>
        public static int ResolutionIndex { get => Get("resolution", -1); set => Set("resolution", value); }
        public static int SpeedIndex { get => Mathf.Clamp(Get("speed", 1), 0, SpeedOptions.Length - 1); set => Set("speed", value); }

        /// <summary>Master volume; setting it also applies it to the audio listener.</summary>
        public static float MasterVolume
        {
            get => GetFloat("volume.master", 1f);
            set
            {
                if (value == MasterVolume) return;
                SetFloat("volume.master", value);
                AudioListener.volume = value;
            }
        }
        /// <summary>Music defaults to 30% so it sits under the game. (New key, so the old 80% default does not carry over.)</summary>
        public static float MusicVolume { get => GetFloat("volume.music.v2", 0.3f); set => SetFloat("volume.music.v2", value); }
        public static float EffectsVolume { get => GetFloat("volume.effects", 1f); set => SetFloat("volume.effects", value); }

        /// <summary>Animation speed multiplier applied on top of the hold-Shift fast forward.</summary>
        public static float AnimationSpeed => SpeedOptions[SpeedIndex];

        static Resolution[] resolutions;

        /// <summary>Distinct screen sizes, smallest first (worked out once).</summary>
        public static Resolution[] Resolutions =>
            resolutions ??= Screen.resolutions.GroupBy(r => (r.width, r.height)).Select(g => g.Last()).ToArray();

        public static string FpsLabel(int index) => FpsOptions[index] < 0 ? "Unlimited" : FpsOptions[index] + " FPS";

        public static void Apply()
        {
            if (QualitySettings.names.Length > 0) QualitySettings.SetQualityLevel(Quality, true);
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = VSync ? -1 : FpsOptions[FpsIndex];
            var mode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            var sizes = Resolutions;
            if (ResolutionIndex >= 0 && ResolutionIndex < sizes.Length)
                Screen.SetResolution(sizes[ResolutionIndex].width, sizes[ResolutionIndex].height, mode);
            else Screen.fullScreenMode = mode;
            AudioListener.volume = MasterVolume;
            PlayerPrefs.Save();
        }

        static readonly Dictionary<string, int> ints = new Dictionary<string, int>();
        static readonly Dictionary<string, float> floats = new Dictionary<string, float>();

        static int Get(string key, int fallback)
        {
            if (!ints.TryGetValue(key, out int value)) ints[key] = value = PlayerPrefs.GetInt("settings." + key, fallback);
            return value;
        }

        static void Set(string key, int value)
        {
            if (ints.TryGetValue(key, out int old) && old == value) return;
            ints[key] = value;
            PlayerPrefs.SetInt("settings." + key, value);
        }

        static float GetFloat(string key, float fallback)
        {
            if (!floats.TryGetValue(key, out float value)) floats[key] = value = PlayerPrefs.GetFloat(key, fallback);
            return value;
        }

        static void SetFloat(string key, float value)
        {
            if (floats.TryGetValue(key, out float old) && old == value) return;
            floats[key] = value;
            PlayerPrefs.SetFloat(key, value);
        }
    }
}
