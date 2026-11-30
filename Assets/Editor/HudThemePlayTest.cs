using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Managers;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Batch play-mode check for issue #15 (-executeMethod HudThemePlayTest.Begin, with graphics). Never saves the scene.</summary>
[InitializeOnLoad]
public static class HudThemePlayTest
{
    const string OutDir = "docs/qa/factory-computer-look/step5/";
    static IEnumerator steps;
    static float wakeAt;
    static int wakeFrame;
    static int fails;

    static HudThemePlayTest()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("htpt", false)) return;
            steps = Run();
            EditorApplication.update += Tick;
        };
    }

    public static void Begin()
    {
        SessionState.SetBool("htpt", true);
        EditorSceneManager.OpenScene("Assets/Scenes/RuleTileGym.unity");
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (Time.realtimeSinceStartup < wakeAt || Time.frameCount < wakeFrame) return;
        bool more;
        try { more = steps.MoveNext(); }
        catch (Exception e) { Debug.LogError("HTPT exception: " + e); EditorApplication.Exit(1); return; }
        if (!more) { Debug.Log("HTPT done fails=" + fails); EditorApplication.Exit(fails == 0 ? 0 : 1); }
    }

    static object Wait(float s) { wakeAt = Time.realtimeSinceStartup + s; wakeFrame = Time.frameCount + 2; return null; }
    static void Check(string what, bool ok) { if (!ok) fails++; Debug.Log($"HTPT {(ok ? "PASS" : "FAIL")} {what}"); }

    static Rect WorldRect(RectTransform rt) { var c = new Vector3[4]; rt.GetWorldCorners(c); return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y); }
    static Rect TextRect(TMP_Text t)
    {
        t.ForceMeshUpdate();
        var b = t.textBounds; var tr = t.transform;
        var a = tr.TransformPoint(b.min); var z = tr.TransformPoint(b.max);
        return Rect.MinMaxRect(Mathf.Min(a.x, z.x), Mathf.Min(a.y, z.y), Mathf.Max(a.x, z.x), Mathf.Max(a.y, z.y));
    }
    static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f;
    static string Path(Component c) { var s = c.name; for (var p = c.transform.parent; p != null; p = p.parent) s = p.name + "/" + s; return s; }
    static string Parent(string path) { int i = path.LastIndexOf('/'); return i < 0 ? path : path.Substring(0, i); }

    // Points every overlay canvas at a w x h camera, runs the checks, saves a UI-over-flat-background shot, restores.
    static void Capture(string tag, int w, int h, string file)
    {
        var th = UiTheme.Instance;
        var rt = new RenderTexture(w, h, 24);
        var ui = new GameObject("ShotCam").AddComponent<Camera>();
        ui.clearFlags = CameraClearFlags.SolidColor; ui.backgroundColor = new Color(0.25f, 0.3f, 0.2f); ui.cullingMask = 1 << 5; ui.orthographic = true; ui.targetTexture = rt; ui.enabled = false;
        var changed = new List<(Canvas, RenderMode, Camera)>();
        foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { changed.Add((c, c.renderMode, c.worldCamera)); c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = ui; c.planeDistance = 1; }
        var tcc = UnityEngine.Object.FindFirstObjectByType<Ui.TouchControls>(); // the touch prefab is on layer Default; the shot camera sees only UI
        if (tcc != null) foreach (var tr in tcc.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = 5;
        Canvas.ForceUpdateCanvases();

        var texts = new List<TMP_Text>();
        foreach (var t in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
        {
            if (!t.gameObject.activeInHierarchy || string.IsNullOrWhiteSpace(t.text) || t.GetComponentInParent<Canvas>() == null) continue;
            var cg = t.GetComponentInParent<CanvasGroup>(); if (cg != null && cg.alpha < 0.5f) continue;
            texts.Add(t);
        }
        int badColor = 0, badFont = 0, small = 0;
        foreach (var t in texts)
        {
            bool col = Near(t.color, th.textAmber) || Near(t.color, th.detailAmber) || Near(t.color, th.alarmRed) || Near(t.color, th.background);
            bool font = t.font == th.bodyFont || t.font == th.headingFont;
            if (!col) { badColor++; Debug.Log($"HTPT   color {t.color} on {Path(t)} '{t.text}'"); }
            if (!font) { badFont++; Debug.Log($"HTPT   font {t.font?.name} on {Path(t)}"); }
            if (t.fontSize < th.bodySize) { small++; Debug.Log($"HTPT   size {t.fontSize} on {Path(t)}"); }
        }
        Check($"{tag}: {texts.Count} HUD texts, {badColor} off-theme colour, {badFont} off-theme font, {small} under {th.bodySize} px", texts.Count > 0 && badColor == 0 && badFont == 0 && small == 0);

        int overlaps = 0;
        var rects = new List<(string, Rect)>();
        foreach (var t in texts) rects.Add((Path(t), TextRect(t)));
        var tc = UnityEngine.Object.FindFirstObjectByType<Ui.TouchControls>();
        if (tc != null) foreach (var img in tc.GetComponentsInChildren<Image>())
            if (img.gameObject.activeInHierarchy && (img.name.EndsWith("Slot") || img.name.EndsWith("Stick"))) rects.Add((Path(img), WorldRect(img.rectTransform)));
        for (int i = 0; i < rects.Count; i++) for (int j = i + 1; j < rects.Count; j++)
        {
            // a label sits inside its own button, a hotbar slot's two texts share a slot: neither counts
            if (rects[i].Item1.StartsWith(rects[j].Item1 + "/") || rects[j].Item1.StartsWith(rects[i].Item1 + "/")) continue;
            if (Parent(rects[i].Item1) == Parent(rects[j].Item1) && rects[i].Item1.Contains("Clone")) continue;
            if (rects[i].Item2.Overlaps(rects[j].Item2)) { overlaps++; Debug.Log($"HTPT   overlap {rects[i].Item1} {rects[i].Item2} x {rects[j].Item1} {rects[j].Item2}"); }
        }
        Check($"{tag}: {rects.Count} text and button rects, {overlaps} overlaps", overlaps == 0);
        int tooWide = 0, labels = 0;
        if (tc != null) foreach (var img in tc.GetComponentsInChildren<Image>())
            if (img.gameObject.activeInHierarchy && img.name.EndsWith("Slot"))
                foreach (var l in img.GetComponentsInChildren<TMP_Text>())
                {
                    labels++;
                    if (l.preferredWidth > img.rectTransform.rect.width) { tooWide++; Debug.Log($"HTPT   label '{l.text}' {l.preferredWidth:0} wide in a {img.rectTransform.rect.width:0} button"); }
                }
        Check($"{tag}: {labels} button labels, {tooWide} wider than their button", labels > 0 && tooWide == 0);

        ui.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var img2 = new Texture2D(w, h, TextureFormat.RGB24, false); img2.ReadPixels(new Rect(0, 0, w, h), 0, 0); img2.Apply();
        RenderTexture.active = prev;
        Directory.CreateDirectory(OutDir); File.WriteAllBytes(OutDir + file, img2.EncodeToPNG());
        Debug.Log($"HTPT wrote {OutDir}{file}");
        foreach (var (c, m, cam) in changed) { c.renderMode = m; c.worldCamera = cam; }
        UnityEngine.Object.Destroy(ui.gameObject);
    }

    static IEnumerator Run()
    {
        yield return Wait(3f);
        var pc = PlayerController.Instance;
        var tc = UnityEngine.Object.FindFirstObjectByType<Ui.TouchControls>();
        ((GameObject)typeof(Ui.TouchControls).GetField("content", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(tc)).SetActive(true);
        DialogueManager.Instance.ToggleUi(false); yield return Wait(0.3f);
        var stam = GameObject.Find("StaminaText"); if (stam != null) stam.SetActive(true); // as if dodge were unlocked
        Debug.Log($"HTPT hearts={UiManager.Instance.Hearts?.Length} stamina={(stam != null)}");

        // press colour (K4): pointer down shows it, pointer up restores the rest colour
        pc.SetMode(PlayerController.PlayerMode.Combat); yield return Wait(0.3f);
        Image btn = null;
        foreach (var im in tc.GetComponentsInChildren<Image>()) if (im.name.EndsWith("Slot")) { btn = im; break; }
        var ev = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        var rest = btn.color;
        btn.GetComponent<Ui.PressTint>().OnPointerDown(ev);
        Check($"press: {btn.name} turns the press colour while held ({btn.color})", Near(btn.color, UiTheme.Instance.pressColor));
        btn.GetComponent<Ui.PressTint>().OnPointerUp(ev);
        Check($"press: {btn.name} returns to its rest colour on release ({btn.color})", Near(btn.color, rest));

        foreach (var mode in new[] { PlayerController.PlayerMode.Combat, PlayerController.PlayerMode.Building })
        {
            pc.SetMode(mode); yield return Wait(2.8f); // the game's own mode alert fades first, so alerts do not stack
            UiManager.Instance.ShowGeneralAlert("TEST MODE SWITCH ALERT"); yield return Wait(0.3f);
            AlertColourIs("TEST MODE SWITCH ALERT", UiTheme.Instance.textAmber, $"{mode}: mode-switch alert is amber");
            Capture($"{mode} 2340x1080", 2340, 1080, $"{mode}-2340x1080.png".ToLower());
            Capture($"{mode} 1920x1080", 1920, 1080, $"{mode}-1920x1080.png".ToLower());
            yield return Wait(2.8f);
            UiManager.Instance.ShowGeneralAlert("TEST FAILURE ALERT", true); yield return Wait(0.3f);
            AlertColourIs("TEST FAILURE ALERT", UiTheme.Instance.alarmRed, $"{mode}: failure alert is red");
            Capture($"{mode} failure 1920x1080", 1920, 1080, $"{mode}-failure-1920x1080.png".ToLower());
            yield return Wait(2.5f);
        }
    }

    static void AlertColourIs(string text, Color want, string what)
    {
        foreach (var t in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
            if (t.gameObject.activeInHierarchy && t.text == text) { Check($"{what} (colour {t.color})", Near(t.color, want)); return; }
        Check(what + " (alert text not found)", false);
    }
}
