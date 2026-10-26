using UnityEngine;

namespace Monopoly.Game
{
    /// <summary>Pressing Play in any scene opens the main menu; no scene setup needed.</summary>
    static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartGame()
        {
            if (Object.FindAnyObjectByType<MainMenu>() != null || Object.FindAnyObjectByType<HotSeatGame>() != null) return;
            MusicPlayer.Ensure();
            new GameObject("Monopoly").AddComponent<MainMenu>();
            Debug.Log("Monopoly: main menu started.");
        }
    }
}
