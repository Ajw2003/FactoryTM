using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
public static class HudPrefabFit
{
    public static void Run()
    {
        const string path = "Assets/Resources/prefabs/Scenes/LevelPrefab.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        var canvas = root.GetComponentInChildren<Canvas>(true);
        canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = 0.5f;
        // A full-stretch SafeArea root holds every HUD element; moving them under it keeps their anchors relative to the same rect.
        var go = new GameObject("SafeArea", typeof(RectTransform), typeof(Ui.SafeAreaFitter));
        var rt = (RectTransform)go.transform;
        rt.SetParent(canvas.transform, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        foreach (var n in new[] { "PlayerUi", "HealthBar", "HotBarContainer" })
            canvas.transform.Find(n).SetParent(rt, false);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        EditorApplication.Exit(0);
    }
}
