namespace Ui
{
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.UI;

    /// <summary>Fits the HUD canvas to the phone screen at runtime: scaler match 0.5 and a safe-area root holding the HUD.</summary>
    public static class HudSafeArea
    {
        private static readonly string[] HudChildren = { "PlayerUi", "HealthBar", "HotBarContainer" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
            Apply();
        }

        /// <summary>Where phone-safe panels go: the canvas's SafeArea child when it exists, else the canvas itself.</summary>
        public static Transform PanelParent(GameObject canvasGo)
        {
            var safe = canvasGo.transform.Find("SafeArea");
            return safe != null ? safe : canvasGo.transform;
        }

        private static void OnLoaded(Scene s, LoadSceneMode m) => Apply();

        private static void Apply()
        {
            Canvas hud = null;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.isRootCanvas && c.transform.Find("PlayerUi") && c.transform.Find("HealthBar") && c.transform.Find("HotBarContainer")) { hud = c; break; }
            if (hud == null)
            {
                // The HUD only exists in the level scene; other scenes legitimately have none.
                if (SceneManager.GetActiveScene().name == "RuleTileGym") Debug.LogWarning("HudSafeArea: HUD canvas not found");
                return;
            }
            if (hud.transform.Find("SafeArea") != null) return;
            var scaler = hud.GetComponent<CanvasScaler>();
            if (scaler != null) scaler.matchWidthOrHeight = 0.5f;
            var go = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaFitter));
            var rt = (RectTransform)go.transform;
            rt.SetParent(hud.transform, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            foreach (var n in HudChildren) hud.transform.Find(n).SetParent(rt, false);
        }
    }
}
