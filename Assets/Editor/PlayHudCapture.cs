using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Play-mode HUD capture (batch, with graphics). Args: -capPrefix before|after. Never saves the scene.
/// Entering play mode reloads the domain, so state lives in SessionState and this class is InitializeOnLoad.</summary>
[InitializeOnLoad]
public static class PlayHudCapture
{
    static readonly int[][] Jobs = { new[] { 1920, 1080, 0 }, new[] { 2340, 1080, 0 }, new[] { 2340, 1080, 80 } };
    static int idx, waitFrames;
    static float t0;
    static string prefix;
    static Camera cam;
    static RenderTexture rt;
    static bool ready;

    static PlayHudCapture()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("phc", false)) return;
            prefix = SessionState.GetString("phcp", "after");
            t0 = Time.realtimeSinceStartup;
            EditorApplication.update += Tick;
        };
    }

    public static void Begin()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-capPrefix");
        SessionState.SetString("phcp", i >= 0 ? a[i + 1] : "after");
        SessionState.SetBool("phc", true);
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (Time.realtimeSinceStartup - t0 < 3f) return; // let managers build their UI
        if (!ready)
        {
            var main = Camera.main;
            var go = new GameObject("PlayCaptureCam");
            cam = go.AddComponent<Camera>();
            if (main != null) cam.CopyFrom(main);
            cam.enabled = false; cam.depth = 100;
            ready = true;
            Setup();
            return;
        }
        if (waitFrames-- > 0) return;
        var j = Jobs[idx];
        cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(j[0], j[1], TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, j[0], j[1]), 0, 0); tex.Apply();
        RenderTexture.active = prev;
        Directory.CreateDirectory("docs/qa/mobile-edition/step2");
        string name = j[2] > 0 ? $"play-{prefix}-inset-{j[0]}x{j[1]}.png" : $"play-{prefix}-{j[0]}x{j[1]}.png";
        File.WriteAllBytes("docs/qa/mobile-edition/step2/" + name, tex.EncodeToPNG());
        int n = 0; foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) n++;
        Debug.Log($"PlayHudCapture wrote {name}; canvases={n}");
        if (++idx >= Jobs.Length)
        {
            EditorApplication.update -= Tick;
            Debug.Log("PlayHudCapture done");
            EditorApplication.Exit(0);
            return;
        }
        Setup();
    }

    static void Setup()
    {
        var j = Jobs[idx];
        if (rt != null) rt.Release();
        rt = new RenderTexture(j[0], j[1], 24);
        cam.targetTexture = rt;
        foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (!c.isRootCanvas) continue;
            c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1;
            foreach (var f in c.GetComponentsInChildren<Ui.SafeAreaFitter>(true))
            {
                f.enabled = false; // keep the simulated rect from being overwritten
                f.Apply(new Rect(j[2], 0, j[0] - j[2], j[1]), new Vector2(j[0], j[1]));
            }
        }
        waitFrames = 5;
    }
}
