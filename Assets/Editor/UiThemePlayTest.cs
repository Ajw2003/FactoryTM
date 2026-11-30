using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Batch play-mode screen for issue #14 (-executeMethod UiThemePlayTest.Begin, with graphics). Builds one themed panel, saves a screenshot, and reports which canvases and volumes the gym has. Never saves the scene.</summary>
[InitializeOnLoad]
public static class UiThemePlayTest
{
    const string Out = "docs/qa/factory-computer-look/step4/theme-panel-960x540.png";
    static IEnumerator steps;
    static float wakeAt;

    static UiThemePlayTest()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("utpt", false)) return;
            steps = Run(); EditorApplication.update += Tick;
        };
    }

    public static void Begin()
    {
        SessionState.SetBool("utpt", true);
        EditorSceneManager.OpenScene("Assets/Scenes/RuleTileGym.unity");
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (Time.realtimeSinceStartup < wakeAt) return;
        bool more;
        try { more = steps.MoveNext(); }
        catch (Exception e) { Debug.LogError("UTPT exception: " + e); EditorApplication.Exit(1); return; }
        if (!more) EditorApplication.Exit(0);
    }

    static TextMeshProUGUI Label(Transform p, string text, TMP_FontAsset f, float size, Color c, Vector2 pos, Vector2 box)
    {
        var go = new GameObject(text, typeof(RectTransform)); go.transform.SetParent(p, false);
        var t = go.AddComponent<TextMeshProUGUI>(); t.text = text; t.font = f; t.fontSize = size; t.color = c; t.textWrappingMode = TextWrappingModes.NoWrap;
        var r = t.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = pos; r.sizeDelta = box;
        return t;
    }

    static IEnumerator Run()
    {
        wakeAt = Time.realtimeSinceStartup + 3f; yield return null;
        var th = UiTheme.Instance;
        Debug.Log("UTPT theme loaded via Resources: " + (th != null));
        if (th == null) { Debug.LogError("UTPT FAIL no theme"); EditorApplication.Exit(1); yield break; }

        // CRT finding: report every root canvas and every volume.
        foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.isRootCanvas) Debug.Log($"UTPT canvas {c.name} mode={c.renderMode} worldCamera={(c.worldCamera ? c.worldCamera.name : "null")}");
        foreach (var v in UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None))
            Debug.Log($"UTPT volume {v.name} global={v.isGlobal} profile={(v.sharedProfile ? v.sharedProfile.name : "null")}");

        var camGo = new GameObject("ThemeTestCam"); var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.1f, 0.1f, 0.1f); cam.depth = 100; cam.enabled = false;
        camGo.transform.position = new Vector3(5000, 5000, -10); cam.orthographic = true;
        var rt = new RenderTexture(960, 540, 24); cam.targetTexture = rt;

        var cgo = new GameObject("ThemeTestCanvas", typeof(Canvas), typeof(CanvasScaler));
        var canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1;
        cgo.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;

        var frame = new GameObject("Frame", typeof(RectTransform), typeof(Image)); frame.transform.SetParent(cgo.transform, false);
        ((RectTransform)frame.transform).sizeDelta = new Vector2(700, 420);
        var fi = frame.GetComponent<Image>(); fi.sprite = th.frameSprite; fi.type = th.frameSprite ? Image.Type.Sliced : Image.Type.Simple; fi.color = th.frameSprite ? Color.white : th.frameColor; // no sprite yet: flat frame colour
        var screen = new GameObject("Screen", typeof(RectTransform), typeof(Image)); screen.transform.SetParent(frame.transform, false);
        var sr = (RectTransform)screen.transform; sr.anchorMin = Vector2.zero; sr.anchorMax = Vector2.one; sr.offsetMin = new Vector2(15, 15); sr.offsetMax = new Vector2(-15, -15);
        screen.GetComponent<Image>().color = th.background;
        frame.transform.SetAsLastSibling(); screen.transform.SetAsFirstSibling();

        var head = Label(screen.transform, "REACTOR", th.headingFont, th.headingSize, th.textAmber, new Vector2(24, -16), new Vector2(400, 60));
        head.fontMaterial.EnableKeyword("UNDERLAY_ON");
        head.fontMaterial.SetColor("_UnderlayColor", new Color(th.textAmber.r, th.textAmber.g, th.textAmber.b, th.headingGlowAlpha));
        head.fontMaterial.SetFloat("_UnderlaySoftness", th.headingGlowSoftness);
        Label(screen.transform, "FUEL 0 / 5   body 24 px", th.bodyFont, th.bodySize, th.textAmber, new Vector2(24, -100), new Vector2(600, 40));
        Label(screen.transform, "Detail line in dimmer amber", th.bodyFont, th.bodySize, th.detailAmber, new Vector2(24, -140), new Vector2(600, 40));
        Label(screen.transform, "OFFLINE: no fuel", th.bodyFont, th.bodySize, th.alarmRed, new Vector2(24, -180), new Vector2(600, 40));

        // 56 px close button with a filled bar (K4)
        var btn = new GameObject("Close", typeof(RectTransform), typeof(Image), typeof(Button)); btn.transform.SetParent(screen.transform, false);
        var br = (RectTransform)btn.transform; br.anchorMin = br.anchorMax = br.pivot = new Vector2(1, 1); br.anchoredPosition = new Vector2(-16, -16); br.sizeDelta = new Vector2(th.closeButtonSize, th.closeButtonSize);
        btn.GetComponent<Image>().color = th.pressColor;
        var x = Label(btn.transform, "X", th.headingFont, th.headingSize, th.background, Vector2.zero, Vector2.zero);
        x.alignment = TextAlignmentOptions.Center; x.rectTransform.anchorMin = Vector2.zero; x.rectTransform.anchorMax = Vector2.one; x.rectTransform.offsetMin = x.rectTransform.offsetMax = Vector2.zero;

        // scan lines: one dark row every pitch pixels, faint, over the whole canvas
        var tex = new Texture2D(1, th.scanLinePitch, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
        for (int i = 0; i < th.scanLinePitch; i++) tex.SetPixel(0, i, i == 0 ? new Color(0, 0, 0, th.scanLineAlpha * 3f) : Color.clear);
        tex.Apply();
        var sl = new GameObject("ScanLines", typeof(RectTransform), typeof(RawImage)); sl.transform.SetParent(cgo.transform, false);
        var slr = (RectTransform)sl.transform; slr.anchorMin = Vector2.zero; slr.anchorMax = Vector2.one; slr.offsetMin = slr.offsetMax = Vector2.zero;
        var raw = sl.GetComponent<RawImage>(); raw.texture = tex; raw.raycastTarget = false; raw.uvRect = new Rect(0, 0, 1, 540f / th.scanLinePitch);

        wakeAt = Time.realtimeSinceStartup + 1f; yield return null;
        Canvas.ForceUpdateCanvases(); cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var img = new Texture2D(960, 540, TextureFormat.RGB24, false); img.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); img.Apply();
        RenderTexture.active = prev;
        Directory.CreateDirectory(Path.GetDirectoryName(Out)); File.WriteAllBytes(Out, img.EncodeToPNG());
        Debug.Log("UTPT wrote " + Out + " closeButton=" + br.rect.size + " bodySize=" + th.bodySize);
        Debug.Log("UTPT done");
    }
}
