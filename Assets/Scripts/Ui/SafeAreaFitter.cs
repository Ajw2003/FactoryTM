namespace Ui
{
    using UnityEngine;

    /// <summary>Sizes this RectTransform to Screen.safeArea; re-applies when the safe area or resolution changes.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private Rect lastSafe;
        private Vector2Int lastSize;

        private void OnEnable() { lastSize = Vector2Int.zero; Refresh(); }

        private void Update() => Refresh();

        private void Refresh()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            if (Screen.safeArea == lastSafe && size == lastSize) return;
            lastSafe = Screen.safeArea;
            lastSize = size;
            Apply(lastSafe, size);
        }

        /// <summary>Anchor to a safe rect given in screen pixels. Public so tools can simulate insets.</summary>
        public void Apply(Rect safe, Vector2 screen)
        {
            if (screen.x <= 0 || screen.y <= 0) return;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(safe.xMin / screen.x, safe.yMin / screen.y);
            rt.anchorMax = new Vector2(safe.xMax / screen.x, safe.yMax / screen.y);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
