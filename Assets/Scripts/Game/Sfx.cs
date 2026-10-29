using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// Sound effects and the city ambience, by name from Resources/Audio/Sfx (any format Unity imports). A sound whose
    /// file isn't there yet is skipped silently, so hooks can go in before the audio does. Follows the Effects volume
    /// setting. The names the game uses are listed in Docs/Backlog.md under "Sounds".
    /// </summary>
    public sealed class Sfx : MonoBehaviour
    {
        const string Folder = "Audio/Sfx/";

        public const string DiceShake = "dice_shake", DiceThrow = "dice_throw", DiceBounce = "dice_bounce";
        public const string TokenStep = "token_step", TokenLand = "token_land";
        public const string Cash = "cash", CardDraw = "card_draw", Buy = "buy", Build = "build", Sell = "sell";
        public const string JailCage = "jail_cage", JailSiren = "jail_siren", Click = "ui_click", Doubles = "doubles", CityAmbience = "city_ambience";

        static Sfx instance;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        AudioSource oneShots, loop, ambience;
        float loopVolume = 1f, ambienceVolume = 0.5f;

        /// <summary>Loops follow the Effects volume live, including changes made in the pause menu.</summary>
        void Update()
        {
            loop.volume = loopVolume * GameSettings.EffectsVolume;
            ambience.volume = ambienceVolume * GameSettings.EffectsVolume;
        }

        static Sfx Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("Sound Effects");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<Sfx>();
                }
                return instance;
            }
        }

        void Awake()
        {
            oneShots = Source(false);
            loop = Source(true);
            ambience = Source(true);
        }

        AudioSource Source(bool looping)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = looping;
            s.spatialBlend = 0f;
            return s;
        }

        static AudioClip Clip(string name)
        {
            if (!clips.TryGetValue(name, out var clip)) clips[name] = clip = Resources.Load<AudioClip>(Folder + name);
            return clip;
        }

        /// <summary>Plays a sound once; <paramref name="pitchJitter"/> varies the pitch a little so repeats don't drone.</summary>
        public static void Play(string name, float volume = 1f, float pitchJitter = 0.05f)
        {
            var clip = Clip(name);
            if (clip == null) return;
            var s = Instance.oneShots;
            s.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            s.PlayOneShot(clip, volume * GameSettings.EffectsVolume);
        }

        /// <summary>Starts (or keeps) a looping effect such as the dice rattling in the hand; null stops it.</summary>
        public static void Loop(string name, float volume = 1f)
        {
            if (name == null && instance == null) return;
            var s = Instance.loop;
            var clip = name == null ? null : Clip(name);
            if (clip == null)
            {
                s.Stop();
                return;
            }
            Instance.loopVolume = volume;
            s.volume = volume * GameSettings.EffectsVolume;
            if (s.clip == clip && s.isPlaying) return;
            s.clip = clip;
            s.Play();
        }

        /// <summary>The background city sound while a board is up; null stops it.</summary>
        public static void Ambience(string name, float volume = 0.5f)
        {
            if (name == null && instance == null) return;
            var s = Instance.ambience;
            var clip = name == null ? null : Clip(name);
            if (clip == null)
            {
                s.Stop();
                return;
            }
            Instance.ambienceVolume = volume;
            s.volume = volume * GameSettings.EffectsVolume;
            if (s.clip == clip && s.isPlaying) return;
            s.clip = clip;
            s.Play();
        }
    }
}
