using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Ui;

/// <summary>One-shot, idempotent: scaler + SafeArea child + corner anchors for step 2 (issue #5).</summary>
public static class Step2UiSetup
{
    const string PrefabPath = "Assets/Resources/prefabs/Ui/Canvas.prefab";

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var canvas = Object.FindFirstObjectByType<Canvas>();
        var cs = canvas.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;
        // Old 800x600 centre-origin offsets -> edge anchors (300 px from centre to top/bottom).
        Anchor(canvas.transform, "Money", new Vector2(0.5f, 1), new Vector2(0, -98.5f));
        Anchor(canvas.transform, "Sellerbutton", new Vector2(0.5f, 0), new Vector2(-70.5f, 89));
        Anchor(canvas.transform, "Minebutton", new Vector2(0.5f, 0), new Vector2(-232.5f, 87.5f));
        Anchor(canvas.transform, "Conveyorbutton", new Vector2(0.5f, 0), new Vector2(-394.6f, 86.5f));
        WrapInSafeArea(canvas.transform);
        EditorSceneManager.SaveScene(scene);

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        WrapInSafeArea(root.transform);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
        Debug.Log("Step2UiSetup done");
    }

    static void Anchor(Transform parent, string name, Vector2 anchor, Vector2 pos)
    {
        var rt = (RectTransform)(parent.Find(name) ?? parent.Find("SafeArea/" + name));
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
    }

    static void WrapInSafeArea(Transform canvas)
    {
        if (canvas.Find("SafeArea") != null) return;
        var go = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeAreaFitter));
        go.layer = canvas.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(canvas, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        for (int i = canvas.childCount - 2; i >= 0; i--) canvas.GetChild(i).SetParent(rt, false);
        rt.SetAsFirstSibling();
    }
}
