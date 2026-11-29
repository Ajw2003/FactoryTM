using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Weapons;

/// <summary>Batch play-mode check for issue #6 (-executeMethod TouchControlsPlayTest.Begin, with graphics). Never saves the scene.
/// Entering play mode reloads the domain, so the run flag lives in SessionState and this class is InitializeOnLoad.</summary>
[InitializeOnLoad]
public static class TouchControlsPlayTest
{
    static IEnumerator steps;
    static float wakeAt;
    static int wakeFrame;
    static Camera cam;
    static RenderTexture rt;
    static Touchscreen ts;
    static Ui.TouchControls tc;

    static TouchControlsPlayTest()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("tcpt", false)) return;
            steps = Run();
            EditorApplication.update += Tick;
        };
    }

    public static void Begin()
    {
        SessionState.SetBool("tcpt", true);
        EditorSceneManager.OpenScene("Assets/Scenes/RuleTileGym.unity");
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (Time.realtimeSinceStartup < wakeAt || Time.frameCount < wakeFrame) return;
        bool more;
        try { more = steps.MoveNext(); }
        catch (Exception e) { Debug.LogError("TCPT exception: " + e); EditorApplication.Exit(1); return; }
        if (!more) { Debug.Log("TCPT done"); EditorApplication.Exit(0); }
    }

    static object Wait(float s) { wakeAt = Time.realtimeSinceStartup + s; wakeFrame = Time.frameCount + 2; return null; }

    static Vector2 ScreenOf(string path) => RectTransformUtility.WorldToScreenPoint(null, tc.transform.Find("SafeArea/" + path).position);

    static void Touch(int id, UnityEngine.InputSystem.TouchPhase ph, Vector2 p) =>
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = id, phase = ph, position = p, pressure = 1 });

    static IEnumerator Run()
    {
        yield return Wait(3f);
        // Batch has no focused Game view; by default pointer events are dropped from the game then.
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        ts = InputSystem.AddDevice<Touchscreen>();
        tc = UnityEngine.Object.FindFirstObjectByType<Ui.TouchControls>();
        if (tc == null) { Debug.LogError("TCPT: TouchControls instance not found after scene load"); yield break; }
        var safe = tc.transform.Find("SafeArea").gameObject;
        Debug.Log($"TCPT screen={Screen.width}x{Screen.height} touchHiddenAtStart(before adding device)=n/a visibleNow={safe.activeSelf}");
        safe.SetActive(true);
        yield return Wait(1f);

        // (ii) left stick pushed right ~0.5 s
        var pc = PlayerController.Instance;
        float x0 = pc.transform.position.x;
        Vector2 ml = ScreenOf("MoveStick/Knob");
        Touch(1, UnityEngine.InputSystem.TouchPhase.Began, ml); yield return Wait(0.1f);
        Touch(1, UnityEngine.InputSystem.TouchPhase.Moved, ml + new Vector2(120, 0)); yield return Wait(0.5f);
        Debug.Log($"TCPT move: x before={x0:F3} after={pc.transform.position.x:F3} stickValue={PlayerInputController_Move()}");
        Touch(1, UnityEngine.InputSystem.TouchPhase.Ended, ml + new Vector2(120, 0)); yield return Wait(0.3f);

        // (iii) right stick up, past half deflection
        var w = UnityEngine.Object.FindFirstObjectByType<PlayerWeapon>();
        var f = typeof(BaseWeapon).GetField("roundsLeft", BindingFlags.NonPublic | BindingFlags.Instance);
        int r0 = (int)f.GetValue(w);
        Vector2 ar = ScreenOf("AimStick/Knob");
        Touch(2, UnityEngine.InputSystem.TouchPhase.Began, ar); yield return Wait(0.1f);
        Touch(2, UnityEngine.InputSystem.TouchPhase.Moved, ar + new Vector2(0, 120)); yield return Wait(0.5f);
        Debug.Log($"TCPT aim: rounds before={r0} after={(int)f.GetValue(w)} AimStick={PlayerInputController.AimStick} mode={pc.CurrentMode}");
        Touch(2, UnityEngine.InputSystem.TouchPhase.Ended, ar + new Vector2(0, 120)); yield return Wait(0.3f);

        // (iv) weapon slot after SetMode(Building)
        pc.SetMode(PlayerController.PlayerMode.Building);
        yield return Wait(0.3f);
        Vector2 wp = ScreenOf("WeaponSlot");
        Touch(3, UnityEngine.InputSystem.TouchPhase.Began, wp); yield return Wait(0.15f);
        Touch(3, UnityEngine.InputSystem.TouchPhase.Ended, wp); yield return Wait(0.5f);
        Debug.Log($"TCPT weaponSlot: CurrentMode after tap={pc.CurrentMode} (was Building)");

        // (v) mouse move hides
        var mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
        Debug.Log($"TCPT visible before mouse move={safe.activeSelf}");
        InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(300, 300) });
        yield return Wait(0.5f);
        Debug.Log($"TCPT visible after mouse move={safe.activeSelf}");
        Touch(4, UnityEngine.InputSystem.TouchPhase.Began, wp); yield return Wait(0.1f);
        Touch(4, UnityEngine.InputSystem.TouchPhase.Ended, wp); yield return Wait(0.3f);
        Debug.Log($"TCPT visible after touch again={safe.activeSelf}");

        // (i) captures: force-show, render the overlay canvases through a camera
        safe.SetActive(true);
        var go = new GameObject("TcptCam");
        cam = go.AddComponent<Camera>();
        if (Camera.main != null) cam.CopyFrom(Camera.main);
        cam.enabled = false; cam.depth = 100;
        int[][] jobs = { new[] { 2340, 1080, 0 }, new[] { 2340, 1080, 80 } };
        foreach (var j in jobs)
        {
            if (rt != null) rt.Release();
            rt = new RenderTexture(j[0], j[1], 24);
            cam.targetTexture = rt;
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1;
                foreach (var fit in c.GetComponentsInChildren<Ui.SafeAreaFitter>(true))
                {
                    fit.enabled = false;
                    fit.Apply(new Rect(j[2], 0, j[0] - j[2], j[1]), new Vector2(j[0], j[1]));
                }
            }
            yield return Wait(0.5f);
            cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(j[0], j[1], TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, j[0], j[1]), 0, 0); tex.Apply();
            RenderTexture.active = prev;
            Directory.CreateDirectory("docs/qa/mobile-edition/step3");
            string name = j[2] > 0 ? "touch-inset-2340x1080.png" : "touch-2340x1080.png";
            File.WriteAllBytes("docs/qa/mobile-edition/step3/" + name, tex.EncodeToPNG());
            Debug.Log("TCPT wrote " + name);
        }
    }

    static Vector2 PlayerInputController_Move() => InputSystem.GetDevice<Gamepad>() is Gamepad g ? g.leftStick.ReadValue() : Vector2.zero;
}
