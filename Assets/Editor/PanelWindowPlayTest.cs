using System;
using System.Collections;
using System.IO;
using System.Linq;
using TMPro;
using Ui;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Batch play-mode check for issue #20 (-executeMethod PanelWindowPlayTest.Begin, with graphics): one shared window with two keys. Never saves the scene.</summary>
[InitializeOnLoad]
public static class PanelWindowPlayTest
{
    static IEnumerator steps;
    static float wakeAt;
    static int wakeFrame, pass, fail;
    static readonly int[][] Res = { new[] { 2340, 1080 }, new[] { 1920, 1080 } };

    static PanelWindowPlayTest()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("pwpt", false)) return;
            steps = Run();
            EditorApplication.update += Tick;
        };
    }

    public static void Begin()
    {
        SessionState.SetBool("pwpt", true);
        EditorSceneManager.OpenScene("Assets/Scenes/RuleTileGym.unity");
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (Time.realtimeSinceStartup < wakeAt || Time.frameCount < wakeFrame) return;
        bool more;
        try { more = steps.MoveNext(); }
        catch (Exception e) { Debug.LogError("PWPT exception: " + e); EditorApplication.Exit(1); return; }
        if (!more) { Debug.Log($"PWPT summary pass={pass} fail={fail}"); EditorApplication.Exit(0); }
    }

    static object Wait(float s) { wakeAt = Time.realtimeSinceStartup + s; wakeFrame = Time.frameCount + 2; return null; }

    static void Chk(string what, bool ok, string detail = "")
    {
        if (ok) pass++; else fail++;
        Debug.Log($"PWPT {(ok ? "PASS" : "FAIL")} {what} {detail}");
    }

    static IEnumerator Run()
    {
        yield return Wait(4f);
        var th = UiTheme.Instance;
        var canvas = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).FirstOrDefault(c => c.isRootCanvas && c.GetComponent<CanvasScaler>() != null);
        if (canvas == null) { var cg = new GameObject("PwCanvas", typeof(Canvas), typeof(CanvasScaler)); canvas = cg.GetComponent<Canvas>(); }
        var cam = new GameObject("PwCam").AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.enabled = false; cam.depth = 100;
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1;

        var holder = new GameObject("PwHolder", typeof(RectTransform)); holder.transform.SetParent(canvas.transform, false);
        var hr = (RectTransform)holder.transform; hr.anchorMin = new Vector2(0.25f, 0.1f); hr.anchorMax = new Vector2(0.75f, 0.9f); hr.offsetMin = hr.offsetMax = Vector2.zero;
        var w = Ui.UiWindow.Build(hr, "IDT REACTOR MODULE", true, null, true);
        w.Status.text = "STATUS: ONLINE";
        var lay = w.Content.gameObject.AddComponent<VerticalLayoutGroup>(); lay.spacing = 16; lay.padding = new RectOffset(24, 24, 24, 24); lay.childControlHeight = true; lay.childControlWidth = true; lay.childForceExpandHeight = false;
        var k1 = Ui.UiKey.Build(w.Content, "UNSELECTED KEY", null);
        var k2 = Ui.UiKey.Build(w.Content, "SELECTED KEY", null); k2.SetSelected(true);
        yield return Wait(0.5f);

        var sc = canvas.rootCanvas.transform.lossyScale;
        var screws = w.Root.GetComponentsInChildren<Image>(true).Where(i => i.name == "Screw").ToList();
        Chk("4-screws-active", screws.Count == 4 && screws.All(i => i.gameObject.activeInHierarchy), screws.Count.ToString());
        var knob = th.screwSprite;
        Chk("screw-sprite-is-theme-sprite", knob != null && screws.All(i => i.sprite == knob), knob == null ? "screwSprite null" : knob.name);
        Chk("title-heading-font", th.headingFont != null && w.Title.font == th.headingFont && w.Title.text == "IDT REACTOR MODULE", w.Title.font.name);
        var cr = (RectTransform)w.Close.transform; var ls = cr.lossyScale;
        float cw = cr.rect.width * ls.x / sc.x, ch = cr.rect.height * ls.y / sc.y;
        Chk("close>=56", cw >= 55.5f && ch >= 55.5f, $"{cw:F0}x{ch:F0}");
        Chk("status-present", w.Status != null && w.Status.text == "STATUS: ONLINE");
        Chk("scanlines-no-raycast", w.ScanLines != null && !w.ScanLines.raycastTarget && w.ScanLines.texture != null);
        var i1 = k1.GetComponent<Image>(); var l1 = k1.GetComponentInChildren<TMP_Text>();
        Chk("unselected-no-fill-amber-label", i1.color.a == 0 && l1.color == th.textAmber, l1.text);
        var i2 = k2.GetComponent<Image>(); var l2 = k2.GetComponentInChildren<TMP_Text>();
        Chk("selected-fill-amber-dark-label", i2.color == th.textAmber && l2.color == th.background && l2.text.StartsWith("> "), l2.text);
        Chk("no-frame-sprite", th.frameSprite == null || w.Root.GetComponentsInChildren<Image>(true).All(i => i.sprite != th.frameSprite));

        HudTheme.Panel(hr);
        Chk("survives-HudTheme.Panel", k1.GetComponent<Image>().color.a == 0 && w.Root.GetComponent<Image>().color == th.frameColor && w.Content.parent.GetComponent<Image>().color == th.background);

        foreach (var r in Res)
        {
            var rt = new RenderTexture(r[0], r[1], 24); cam.targetTexture = rt;
            foreach (var f in canvas.GetComponentsInChildren<Ui.SafeAreaFitter>(true)) { f.enabled = false; f.Apply(new Rect(0, 0, r[0], r[1]), new Vector2(r[0], r[1])); }
            yield return Wait(0.5f);
            cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(r[0], r[1], TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, r[0], r[1]), 0, 0); tex.Apply();
            RenderTexture.active = prev;
            Directory.CreateDirectory("docs/qa/panel-layouts/step1");
            File.WriteAllBytes($"docs/qa/panel-layouts/step1/window-{r[0]}x{r[1]}.png", tex.EncodeToPNG());
        }
    }
}
