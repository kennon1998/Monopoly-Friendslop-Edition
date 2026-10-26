using System.Linq;
using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>
    /// Background music: the casual board game loops in Resources/Audio/Music (from the Music Loops Mini Set), in a
    /// shuffled order, each played twice through and then crossfaded into the next. Follows the Music volume setting
    /// live and keeps playing while the game is paused. Lives for the whole session.
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        const string Folder = "Audio/Music";
        const float CrossfadeSeconds = 2.5f;
        const int PlaysPerTrack = 2;

        static MusicPlayer instance;

        AudioClip[] tracks;
        readonly AudioSource[] sources = new AudioSource[2];
        int active, current = -1;
        float fade = 1f, trackEnds;

        public static void Ensure()
        {
            if (instance != null) return;
            var go = new GameObject("Music");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<MusicPlayer>();
        }

        void Awake()
        {
            tracks = Resources.LoadAll<AudioClip>(Folder).OrderBy(c => c.name).ToArray();
            for (int i = 0; i < sources.Length; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0f;
                source.volume = 0f;
                sources[i] = source;
            }
            // Music needs a listener even before the board's camera exists.
            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
        }

        void Start()
        {
            if (tracks.Length > 0) PlayNext();
            else Debug.LogWarning("No music found in Resources/" + Folder + ".");
        }

        /// <summary>Starts a different track on the idle source and fades over to it.</summary>
        void PlayNext()
        {
            int next = tracks.Length == 1 ? 0 : (current + Random.Range(1, tracks.Length)) % tracks.Length;
            current = next;
            active = 1 - active;
            var source = sources[active];
            source.clip = tracks[next];
            source.volume = 0f;
            source.Play();
            fade = 0f;
            trackEnds = Time.unscaledTime + tracks[next].length * PlaysPerTrack;
        }

        void Update()
        {
            if (tracks.Length == 0) return;
            fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime / CrossfadeSeconds);
            float volume = GameSettings.MusicVolume;
            sources[active].volume = volume * fade;
            var other = sources[1 - active];
            other.volume = volume * (1f - fade);
            if (fade >= 1f && other.isPlaying) other.Stop();
            if (tracks.Length > 1 && Time.unscaledTime >= trackEnds - CrossfadeSeconds) PlayNext();
        }
    }
}
