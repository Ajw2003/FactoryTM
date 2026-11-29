using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Batch capture of the HUD canvases to PNG (never saves the scene).
/// Args: -capPrefix before|after, -capInset &lt;leftPx&gt; (optional extra 2340x1080 shot).</summary>
public static class HudCapture
{
    public static void Run()
    {
        string prefix = Arg("-capPrefix", "after");
        Shot(prefix, 1920, 1080, 0, false);
        Shot(prefix, 2340, 1080, 0, false);
        Shot(prefix, 1920, 1080, 0, true);
        Shot(prefix, 2340, 1080, 0, true);
        if (Arg("-capInset", null) != null) { int l = int.Parse(Arg("-capInset", "0")); Shot(prefix + "-inset", 2340, 1080, l, false); Shot(prefix + "-inset", 2340, 1080, l, true); }
        Debug.Log("HudCapture done");
    }

    static string Arg(string name, string def)
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, name);
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : def;
    }

    static void Shot(string prefix, int w, int h, int insetLeft, bool prefab)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        Canvas canvas;
        if (prefab)
        {
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/prefabs/Ui/Canvas.prefab"));
            canvas = inst.GetComponent<Canvas>();
        }
        else canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();

        var rt = new RenderTexture(w, h, 24);
        var camGo = new GameObject("CaptureCam");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.25f, 0.3f, 0.25f); cam.cullingMask = 1 << 5; cam.targetTexture = rt;
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1;

        var fitter = canvas.GetComponentInChildren<Ui.SafeAreaFitter>(true);
        if (fitter != null)
        {
            fitter.enabled = false; // keep our simulated rect from being overwritten
            fitter.Apply(new Rect(insetLeft, 0, w - insetLeft, h), new Vector2(w, h));
        }
        var scaler = canvas.GetComponent<CanvasScaler>();
        typeof(CanvasScaler).GetMethod("Handle", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(scaler, null);
        Canvas.ForceUpdateCanvases();
        cam.Render();

        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        RenderTexture.active = prev;
        Directory.CreateDirectory("docs/qa/mobile-edition/step2");
        string path = $"docs/qa/mobile-edition/step2/{prefix}-{w}x{h}{(prefab ? "-prefab" : "")}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Debug.Log($"HudCapture wrote {path}; canvas rect {((RectTransform)canvas.transform).rect}");
        rt.Release();
    }
}
