using System;
using System.Collections;
using System.IO;
using Managers;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Batch play-mode check for issue #12 (-executeMethod ObjectivesLinePlayTest.Begin, with graphics). Never saves the scene.</summary>
[InitializeOnLoad]
public static class ObjectivesLinePlayTest
{
    const string OutDir = "docs/qa/factory-computer-look/step2/";
    static IEnumerator steps;
    static float wakeAt;
    static int wakeFrame;
    static int fails;

    static ObjectivesLinePlayTest()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("olpt", false)) return;
            steps = Run();
            EditorApplication.update += Tick;
        };
    }

    public static void Begin()
    {
        SessionState.SetBool("olpt", true);
        EditorSceneManager.OpenScene("Assets/Scenes/RuleTileGym.unity");
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (Time.realtimeSinceStartup < wakeAt || Time.frameCount < wakeFrame) return;
        bool more;
        try { more = steps.MoveNext(); }
        catch (Exception e) { Debug.LogError("OLPT exception: " + e); EditorApplication.Exit(1); return; }
        if (!more) { Debug.Log("OLPT done fails=" + fails); EditorApplication.Exit(fails == 0 ? 0 : 1); }
    }

    static object Wait(float s) { wakeAt = Time.realtimeSinceStartup + s; wakeFrame = Time.frameCount + 2; return null; }
    static void Check(string what, bool ok) { if (!ok) fails++; Debug.Log($"OLPT {(ok ? "PASS" : "FAIL")} {what}"); }

    static Rect WorldRect(RectTransform rt)
    {
        var c = new Vector3[4]; rt.GetWorldCorners(c);
        return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
    }

    static void Tap(GameObject go)
    {
        var ev = new PointerEventData(EventSystem.current);
        ExecuteEvents.Execute(go, ev, ExecuteEvents.pointerClickHandler);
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
        Debug.Log($"OLPT wrote {OutDir}{file}");
        foreach (var (c, m, cam) in changed) { c.renderMode = m; c.worldCamera = cam; }
        UnityEngine.Object.Destroy(ui.gameObject);
    }

    static IEnumerator Run()
    {
        yield return Wait(3f);
        var tm = TutorialManager.Instance;
        var panel = GameObject.Find("ObjectivesStrip").transform; // the strip is on the canvas, top middle
        var header = panel.Find("ObjectiveHeader");
        if (header == null) { Debug.LogError("OLPT FAIL no ObjectiveHeader"); fails++; yield break; }
        var hdrText = header.GetComponent<TextMeshProUGUI>();
        Debug.Log($"OLPT state={tm.currentState} header='{hdrText.text}'");

        int Visible() { int n = 0; foreach (Transform t in panel) if (t.name == "ObjectiveItem" && t.gameObject.activeSelf) n++; return n; }
        Check($"one objective line shown, full list hidden (items visible={Visible()}) text='{hdrText.text}'", Visible() == 0 && hdrText.text.StartsWith("> "));
        string first = hdrText.text;

        Tap(header.gameObject); yield return Wait(0.5f);
        Check($"tap opens the full list (items visible={Visible()})", Visible() >= 1);
        foreach (Transform t in panel) Debug.Log($"OLPT open child {t.name} active={t.gameObject.activeInHierarchy} h={((RectTransform)t).rect.height:0} y={((RectTransform)t).anchoredPosition.y:0} text='{t.GetComponent<TextMeshProUGUI>()?.text}'");
        Shot(2340, 1080, "open-2340x1080.png"); Shot(1920, 1080, "open-1920x1080.png");
        Tap(header.gameObject); yield return Wait(0.5f);
        Check($"second tap closes it (items visible={Visible()})", Visible() == 0);

        // the objectives box shown beside the strip
        var dm = DialogueManager.Instance;
        if (dm.currentDialogue != null) dm.DisplayTutorialObjective(UnityEngine.Object.Instantiate(dm.currentDialogue), "TEST OBJECTIVE");
        yield return Wait(1f);
        var box = (GameObject)typeof(DialogueManager).GetField("dialogueBox", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(dm);
        Check($"objectives box is shown (active={box.activeInHierarchy})", box.activeInHierarchy);
        foreach (var (w, h) in new[] { (2340, 1080), (1920, 1080) })
        {
            // size the canvases for this resolution by pointing them at a camera first, then read the rects
            var rt = new RenderTexture(w, h, 24);
            var ui = new GameObject("RectCam").AddComponent<Camera>(); ui.orthographic = true; ui.targetTexture = rt; ui.enabled = false;
            var changed = new System.Collections.Generic.List<(Canvas, RenderMode, Camera)>();
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { changed.Add((c, c.renderMode, c.worldCamera)); c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = ui; c.planeDistance = 1; }
            Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)panel);
            var a = WorldRect((RectTransform)header); var b = WorldRect(box.GetComponent<RectTransform>());
            Check($"{w}x{h}: strip {a} and objectives box {b} do not overlap", !a.Overlaps(b));
            foreach (var (c, m, cam) in changed) { c.renderMode = m; c.worldCamera = cam; }
            UnityEngine.Object.Destroy(ui.gameObject);
            yield return null;
        }
        Shot(2340, 1080, "line-2340x1080.png"); Shot(1920, 1080, "line-1920x1080.png");

        // complete an objective: the tutorial moves on and the line changes
        tm.ChangeState(tm.mineCoalState); tm.UpdateObjectiveText(); yield return Wait(1.5f);
        hdrText = panel.Find("ObjectiveHeader").GetComponent<TextMeshProUGUI>(); // the header is rebuilt on a new objective
        Check($"line text changes when the objective moves on: '{first}' -> '{hdrText.text}' (state {tm.currentState})", hdrText.text != first && hdrText.text.StartsWith("> "));
        Shot(2340, 1080, "next-2340x1080.png"); Shot(1920, 1080, "next-1920x1080.png");
    }
}
