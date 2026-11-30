using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Managers;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

/// <summary>Batch play-mode check for issue #13, the phone camera (-executeMethod PhoneCameraPlayTest.Begin, with graphics). Never saves the scene.</summary>
[InitializeOnLoad]
public static class PhoneCameraPlayTest
{
    const string OutDir = "docs/qa/factory-computer-look/step3/";
    static IEnumerator steps;
    static readonly System.Collections.Generic.Stack<IEnumerator> stack = new System.Collections.Generic.Stack<IEnumerator>();
    static float wakeAt;
    static int wakeFrame;
    static int fails;

    static PhoneCameraPlayTest()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("pcpt", false)) return;
            steps = Run();
            EditorApplication.update += Tick;
        };
    }

    public static void Begin()
    {
        SessionState.SetBool("pcpt", true);
        EditorSceneManager.OpenScene("Assets/Scenes/RuleTileGym.unity");
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (Time.realtimeSinceStartup < wakeAt || Time.frameCount < wakeFrame) return;
        bool more = true;
        try
        {
            if (stack.Count == 0) stack.Push(steps);
            // a yielded IEnumerator is run to its end first (nested steps)
            while (stack.Count > 0)
            {
                var top = stack.Peek();
                if (!top.MoveNext()) { stack.Pop(); continue; }
                if (top.Current is IEnumerator inner) { stack.Push(inner); continue; }
                break;
            }
            more = stack.Count > 0;
        }
        catch (Exception e) { Debug.LogError("PCPT exception: " + e); EditorApplication.Exit(1); return; }
        if (!more) { Debug.Log("PCPT done fails=" + fails); EditorApplication.Exit(fails == 0 ? 0 : 1); }
    }

    static object Wait(float s) { wakeAt = Time.realtimeSinceStartup + s; wakeFrame = Time.frameCount + 2; return null; }
    static void Check(string what, bool ok) { if (!ok) fails++; Debug.Log($"PCPT {(ok ? "PASS" : "FAIL")} {what}"); }

    static void SetTouch(bool on)
    {
        var tc = UnityEngine.Object.FindFirstObjectByType<Ui.TouchControls>();
        ((GameObject)typeof(Ui.TouchControls).GetField("content", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(tc)).SetActive(on);
    }

    // Pixels per world unit as the camera would draw at w x h: render into a w x h texture, then read the size the pixel-perfect camera chose.
    static float Ppu(int w, int h)
    {
        var rt = new RenderTexture(w, h, 24); var cam = Camera.main;
        cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
        float ppu = h / (2f * cam.orthographicSize);
        UnityEngine.Object.Destroy(rt); return ppu;
    }

    // Renders the world and every canvas into a w x h texture (the HUD is an Overlay canvas, so it is pointed at a camera for the shot).
    static void Shot(int w, int h, string file)
    {
        var rt = new RenderTexture(w, h, 24);
        var main = Camera.main;
        var oldTarget = main.targetTexture; main.targetTexture = rt; main.Render(); main.targetTexture = oldTarget;
        var ui = new GameObject("ShotCam").AddComponent<Camera>();
        ui.clearFlags = CameraClearFlags.Nothing; ui.cullingMask = 1 << 5; ui.orthographic = true; ui.targetTexture = rt; ui.enabled = false;
        var changed = new System.Collections.Generic.List<(Canvas, RenderMode, Camera)>();
        foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { changed.Add((c, c.renderMode, c.worldCamera)); c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = ui; c.planeDistance = 1; }
        Canvas.ForceUpdateCanvases();
        ui.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var img = new Texture2D(w, h, TextureFormat.RGB24, false); img.ReadPixels(new Rect(0, 0, w, h), 0, 0); img.Apply();
        RenderTexture.active = prev;
        Directory.CreateDirectory(OutDir); File.WriteAllBytes(OutDir + file, img.EncodeToPNG());
        Debug.Log($"PCPT wrote {OutDir}{file}");
        foreach (var (c, m, cam) in changed) { c.renderMode = m; c.worldCamera = cam; }
        UnityEngine.Object.Destroy(ui.gameObject);
    }

    static Vector2Int Cell() => GridManager.Instance.WorldToCellConversion(PlayerController.Instance.transform.position);
    static void Teleport(Vector2Int c) { PlayerController.Instance.transform.position = GridManager.Instance.CellToWorldConversion(c); }
    static void Push(Vector2 v) => typeof(PlayerController).GetField("rawInputDirection", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(PlayerController.Instance, v);

    // Holds a direction until the player stops (cell unchanged for 0.6 s) or 8 s pass.
    static IEnumerator Walk(Vector2Int from, Vector2 dir)
    {
        Teleport(from); yield return Wait(0.3f);
        Push(dir);
        var last = Cell(); float still = 0, t = 0;
        while (still < 0.6f && t < 8f)
        {
            yield return Wait(0.1f); t += 0.1f;
            var c = Cell(); if (c == last) still += 0.1f; else { still = 0; last = c; }
        }
        Push(Vector2.zero); yield return Wait(0.3f);
    }

    static IEnumerator Run()
    {
        yield return Wait(3f);
        var zm = ZoneManager.Instance; var cam = Camera.main; var pc = PlayerController.Instance;
        var ppc = cam.GetComponent<UnityEngine.Rendering.Universal.PixelPerfectCamera>();
        var zs = zm.ZoneSizeInTiles;
        Debug.Log($"PCPT zone={zs} ppc={(ppc != null)} ref={ppc.refResolutionX}x{ppc.refResolutionY} assetsPPU={ppc.assetsPPU} upscaleRT={ppc.upscaleRT} crop={ppc.cropFrame} snap={ppc.gridSnapping} unlocked={zm.UnlockedZonesCount} L={zm.IsZoneUnlocked(new Vector2Int(-1, 0))} R={zm.IsZoneUnlocked(new Vector2Int(1, 0))} D={zm.IsZoneUnlocked(new Vector2Int(0, -1))} U={zm.IsZoneUnlocked(new Vector2Int(0, 1))}");
        DialogueManager.Instance.ToggleUi(false);
        pc.SetMode(PlayerController.PlayerMode.Combat);

        // PC: touch off, today's camera
        SetTouch(false); yield return Wait(0.5f);
        Teleport(new Vector2Int(3, 3)); yield return Wait(0.5f);
        Vector3 pcPos = cam.transform.position;
        float p1080 = Ppu(2340, 1080), p720 = Ppu(1280, 720);
        Check($"PC: reference {ppc.refResolutionX}x{ppc.refResolutionY} (want 960x540), camera {pcPos} on the zone centre and not following the player", ppc.refResolutionX == 960 && ppc.refResolutionY == 540 && Mathf.Abs(pcPos.x - zs.x / 2f) < 0.01f && Mathf.Abs(pcPos.y - zs.y / 2f) < 0.01f);
        Debug.Log($"PCPT today ppu 2340x1080={p1080} 1280x720={p720}");
        Shot(2340, 1080, "pc-2340x1080.png");

        // Touch: tile size
        SetTouch(true); yield return Wait(0.5f);
        float t1080 = Ppu(2340, 1080), t720 = Ppu(1280, 720);
        Check($"touch 2340x1080: {t1080} px/unit vs today {p1080} = {t1080 / p1080:0.00}x (want 1.5)", Mathf.Abs(t1080 / p1080 - 1.5f) < 0.01f);
        Check($"touch 1280x720: {t720} px/unit vs today {p720} = {t720 / p720:0.00}x (want 2)", Mathf.Abs(t720 / p720 - 2f) < 0.01f);

        // follow, clamped inside zone 0 (the only unlocked one)
        float hw = ppc.refResolutionX / 32f / 2f, hh = ppc.refResolutionY / 32f / 2f;
        Teleport(new Vector2Int(15, 7)); yield return Wait(0.5f);
        Vector3 mid = cam.transform.position, pp = pc.transform.position;
        Check($"follow: player {pp} camera {mid} (camera on the player)", Mathf.Abs(mid.x - pp.x) < 0.1f && Mathf.Abs(mid.y - pp.y) < 0.1f);
        Shot(2340, 1080, "touch-2340x1080.png"); Shot(1280, 720, "touch-1280x720.png");
        float X0 = zm.IsZoneUnlocked(new Vector2Int(-1, 0)) ? -zs.x : 0, X1 = zm.IsZoneUnlocked(new Vector2Int(1, 0)) ? 2 * zs.x : zs.x;
        float Y0 = zm.IsZoneUnlocked(new Vector2Int(0, -1)) ? -zs.y : 0, Y1 = zm.IsZoneUnlocked(new Vector2Int(0, 1)) ? 2 * zs.y : zs.y;
        Teleport(new Vector2Int(2, 2)); yield return Wait(0.5f);
        Vector3 lo = cam.transform.position;
        Check($"clamp low corner: camera {lo} inside the unlocked area (x>={X0 + hw}, y>={Y0 + hh})", Mathf.Abs(lo.x - Mathf.Max(X0 + hw, 2.5f)) < 0.1f && Mathf.Abs(lo.y - Mathf.Max(Y0 + hh, 2.5f)) < 0.1f);
        Teleport(new Vector2Int(zs.x - 3, zs.y - 3)); yield return Wait(0.5f);
        Vector3 hi = cam.transform.position;
        Check($"clamp high corner: camera {hi} inside the unlocked area (x<={X1 - hw}, y<={Y1 - hh})", Mathf.Abs(hi.x - Mathf.Min(X1 - hw, zs.x - 2.5f)) < 0.1f && Mathf.Abs(hi.y - Mathf.Min(Y1 - hh, zs.y - 2.5f)) < 0.1f);

        // edges: reach each one; cross only where the next zone is unlocked
        var dirs = new (string, Vector2Int, Vector2, Vector2Int, Vector2Int)[]
        {
            ("left", new Vector2Int(4, 7), Vector2.left, new Vector2Int(0, 7), new Vector2Int(-1, 0)),
            ("right", new Vector2Int(zs.x - 5, 7), Vector2.right, new Vector2Int(zs.x - 1, 7), new Vector2Int(1, 0)),
            ("down", new Vector2Int(15, 4), Vector2.down, new Vector2Int(15, 0), new Vector2Int(0, -1)),
            ("up", new Vector2Int(15, zs.y - 5), Vector2.up, new Vector2Int(15, zs.y - 1), new Vector2Int(0, 1)),
        };
        foreach (var (name, from, dir, want, nb) in dirs)
        {
            zm.SetCurrentZone(Vector2Int.zero);
            yield return Walk(from, dir);
            var c = Cell(); bool open = zm.IsZoneUnlocked(nb);
            if (open) Check($"touch edge {name}: neighbour {nb} unlocked, player crossed to {c}, zone {zm.GetCurrentZone()}, camera {cam.transform.position}", zm.GetCurrentZone() == nb && !(c == want));
            else Check($"touch edge {name}: neighbour {nb} locked, player stopped at the edge {c} (wanted {want}), zone {zm.GetCurrentZone()}", c == want && zm.GetCurrentZone() == Vector2Int.zero);
        }
        Shot(2340, 1080, "touch-edge-2340x1080.png");

        // pinches (K7): two fingers on a Touchscreen
        zm.SetCurrentZone(Vector2Int.zero); Teleport(new Vector2Int(15, 7)); yield return Wait(0.5f);
        var ts = InputSystem.AddDevice<Touchscreen>();
        float H = Screen.height;
        IEnumerator Pinch(float from, float to)
        {
            Vector2 c = new Vector2(Screen.width / 2f, H / 2f);
            InputSystem.QueueStateEvent(ts, new TouchState { touchId = 11, phase = UnityEngine.InputSystem.TouchPhase.Began, position = c - Vector2.right * from / 2, pressure = 1 });
            InputSystem.QueueStateEvent(ts, new TouchState { touchId = 12, phase = UnityEngine.InputSystem.TouchPhase.Began, position = c + Vector2.right * from / 2, pressure = 1 });
            yield return Wait(0.2f);
            for (int i = 1; i <= 10; i++)
            {
                float d = Mathf.Lerp(from, to, i / 10f);
                InputSystem.QueueStateEvent(ts, new TouchState { touchId = 11, phase = UnityEngine.InputSystem.TouchPhase.Moved, position = c - Vector2.right * d / 2, pressure = 1 });
                InputSystem.QueueStateEvent(ts, new TouchState { touchId = 12, phase = UnityEngine.InputSystem.TouchPhase.Moved, position = c + Vector2.right * d / 2, pressure = 1 });
                yield return Wait(0.05f);
            }
            InputSystem.QueueStateEvent(ts, new TouchState { touchId = 11, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = c });
            InputSystem.QueueStateEvent(ts, new TouchState { touchId = 12, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = c });
            yield return Wait(0.5f);
        }
        yield return Wait(0.5f);
        float before = Ppu(2340, 1080);
        yield return Pinch(H * 0.8f, H * 0.1f); // fingers together = pinch inward
        float whole = Ppu(2340, 1080);
        Check($"pinch inward: close view {before} -> whole zone {whole} px/unit, ref {ppc.refResolutionX}x{ppc.refResolutionY}, camera {cam.transform.position} (today {p1080}, centre {zs.x / 2f},{zs.y / 2f})", Mathf.Abs(whole - p1080) < 0.01f && Mathf.Abs(cam.transform.position.x - zs.x / 2f) < 0.1f);
        Shot(2340, 1080, "pinch-in-whole-zone-2340x1080.png");
        yield return Pinch(H * 0.1f, H * 0.8f); // spread = pinch outward
        float back = Ppu(2340, 1080);
        Check($"pinch outward: back to close view {back} px/unit (want {t1080}), camera {cam.transform.position}", Mathf.Abs(back - t1080) < 0.01f);
    }
}
