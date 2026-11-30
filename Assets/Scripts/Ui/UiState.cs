namespace Ui
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.SceneManagement;

    /// <summary>The one place that records whether any pop-up panel is open and the player's mode (issue #11).
    /// Panels call SetPanel on open and close; PlayerController calls SetMode. Listeners subscribe to Changed.</summary>
    public static class UiState
    {
        private static readonly HashSet<string> open = new HashSet<string>();
        public static bool AnyPanelOpen => open.Count > 0;
        public static PlayerController.PlayerMode Mode { get; private set; } = PlayerController.PlayerMode.Combat;
        public static event Action Changed;

        public static bool IsOpen(string panel) => open.Contains(panel);
        public static string OpenList() => string.Join(",", open);

        public static void SetPanel(string panel, bool isOpen)
        {
            if (isOpen ? open.Add(panel) : open.Remove(panel)) Changed?.Invoke();
        }

        public static void SetMode(PlayerController.PlayerMode mode)
        {
            if (Mode == mode) return;
            Mode = mode;
            Changed?.Invoke();
        }

        // A reloaded scene (restart) starts with no panel open and Combat; static state would otherwise keep the old ones.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad()
        {
            open.Clear(); Mode = PlayerController.PlayerMode.Combat;
            SceneManager.sceneLoaded -= OnSceneLoaded; SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene s, LoadSceneMode m) { open.Clear(); Mode = PlayerController.PlayerMode.Combat; }
    }
}
