using System;
using System.Collections;
using System.IO;
using System.Linq;
using Code.Scripts.EventSystems;
using Items;
using Managers;
using Placeables;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TMPro;
using UnityEngine.UI;

/// <summary>Batch play-mode check for issue #16 (-executeMethod PanelThemePlayTest.Begin, with graphics): every restyled panel at two resolutions, with PASS/FAIL lines. Never saves the scene.</summary>
[InitializeOnLoad]
public static class PanelThemePlayTest
{
    static IEnumerator steps;
    static float wakeAt;
    static int wakeFrame;
    static int pass, fail;
    static Camera cam;
    static RenderTexture rt;
    static readonly int[][] Res = { new[] { 2340, 1080 }, new[] { 1920, 1080 } };

    static PanelThemePlayTest()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("ptpt", false)) return;
            steps = Run();
            EditorApplication.update += Tick;
        };
    }

    public static void Begin()
    {
        SessionState.SetBool("ptpt", true);
        EditorSceneManager.OpenScene("Assets/Scenes/RuleTileGym.unity");
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (Time.realtimeSinceStartup < wakeAt || Time.frameCount < wakeFrame) return;
        bool more;
        try { more = steps.MoveNext(); }
        catch (Exception e) { Debug.LogError("PTPT exception: " + e); EditorApplication.Exit(1); return; }
        if (!more) { Debug.Log("PTPT done"); EditorApplication.Exit(0); }
    }

    static object Wait(float s) { wakeAt = Time.realtimeSinceStartup + s; wakeFrame = Time.frameCount + 2; return null; }

    static PointerEventData Ped(Vector2 p) => new PointerEventData(EventSystem.current) { position = p, button = PointerEventData.InputButton.Left };
    static Vector2 ScreenOf(Component c) => RectTransformUtility.WorldToScreenPoint(null, c.transform.position);
    static string Slot(InventorySlot s) => s.slotFilled ? $"{s._itemData.itemName}x{s.itemCount}" : "empty";
    static void Tap(InventorySlot s)
    {
        var p = Ped(ScreenOf(s));
        ExecuteEvents.Execute(s.gameObject, p, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(s.gameObject, p, ExecuteEvents.pointerUpHandler);
    }

    static void Chk(string panel, string what, bool ok, string detail = "")
    {
        if (ok) pass++; else fail++;
        Debug.Log($"PTPT {(ok ? "PASS" : "FAIL")} {panel} {what} {detail}");
    }

    static IEnumerator Run()
    {
        yield return Wait(4f);
        var bum = BuildingUiManager.Instance;
        var idt = InterDimensionalTransporter.Instance;
        var main = Camera.main;
        var go = new GameObject("PtCam");
        cam = go.AddComponent<Camera>(); cam.CopyFrom(main); cam.enabled = false; cam.depth = 100;
        foreach (var r in Res)
        {
            if (rt != null) rt.Release();
            rt = new RenderTexture(r[0], r[1], 24);
            cam.targetTexture = rt;
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1;
                foreach (var f in c.GetComponentsInChildren<Ui.SafeAreaFitter>(true))
                { f.enabled = false; f.Apply(new Rect(0, 0, r[0], r[1]), new Vector2(r[0], r[1])); }
            }
            yield return Wait(0.5f);

            UiManager.Instance.OpenStore(); yield return Wait(4f);
            Shot("store", r, UiManager.Instance.StorePanel);
            Ui.StoreUiScript.Instance.CloseStore(); yield return Wait(1.5f);

            UpgradeManager.Instance.ShowUpgradeSelection(); yield return Wait(1f);
            Shot("upgrade", r, GameObject.Find("UpgradeSelectionPanel"));
            var up = GameObject.Find("UpgradeSelectionPanel"); if (up != null) up.SetActive(false);
            yield return Wait(0.3f);

            PauseManager.Instance.PauseGame(); yield return Wait(1f);
            Shot("pause", r, GameObject.Find("PausePanel_Programmatic"));
            typeof(PauseManager).GetMethod("OpenStatsFromPauseMenu", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(PauseManager.Instance, null);
            yield return Wait(0.5f);
            Shot("stats", r, UiManager.Instance.StatsPanel);
            UiManager.Instance.CloseStats();
            PauseManager.Instance.ResumeGame(); yield return Wait(1f);

            UiManager.Instance.ShowGameOver(); yield return Wait(1f);
            Shot("gameover", r, UiManager.Instance.GameOverPanel);
            UiManager.Instance.GameOverPanel.SetActive(false); Time.timeScale = 1f; yield return Wait(0.3f);

            bum.OpenPanel(idt); yield return Wait(1f);
            Shot("building", r, GameObject.Find("BuildingConfigPanel"));
            bum.ClosePanel(); yield return Wait(0.5f);

            var dlg = GameObject.Find("DialoguePanel_Programmatic");
            if (dlg != null) { dlg.SetActive(true); dlg.transform.localScale = Vector3.one; var cg = dlg.GetComponent<CanvasGroup>(); if (cg != null) cg.alpha = 1; foreach (var t in dlg.GetComponentsInChildren<TMP_Text>(true)) if (t.name == "DialogueText" || t.name == "Text") t.text = "Sample line of dialogue for the capture."; }
            yield return Wait(0.5f);
            Shot("dialogue", r, dlg);
            if (dlg != null) dlg.SetActive(false);
        }
        Debug.Log($"PTPT summary pass={pass} fail={fail}");
    }

    static bool Greenish(Color c) => c.g > c.r + 0.15f && c.g > c.b + 0.15f;

    static void Shot(string panel, int[] r, GameObject root)
    {
        cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(r[0], r[1], TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, r[0], r[1]), 0, 0); tex.Apply();
        RenderTexture.active = prev;
        const string dir = "docs/qa/factory-computer-look/step6";
        Directory.CreateDirectory(dir);
        string name = $"{panel}-{r[0]}x{r[1]}.png";
        File.WriteAllBytes($"{dir}/{name}", tex.EncodeToPNG());
        string tag = $"{panel}@{r[0]}x{r[1]}";
        bool found = root != null && root.activeInHierarchy;
        Chk(tag, "found-and-active", found, name);
        if (!found) return;

        var texts = root.GetComponentsInChildren<TMP_Text>(false).Where(t => t.gameObject.activeInHierarchy).ToList();
        var small = texts.OrderBy(t => t.fontSize).FirstOrDefault();
        Chk(tag, "text>=24", small == null || small.fontSize >= 24f, small == null ? "no text" : $"smallest={small.name} {small.fontSize}");

        var canvasScale = root.GetComponentInParent<Canvas>().rootCanvas.transform.lossyScale;
        var closes = root.GetComponentsInChildren<Button>(false).Where(b => b.gameObject.activeInHierarchy &&
            (b.name.Contains("Close") || b.GetComponentsInChildren<TMP_Text>(true).Any(t => t.text == "X"))).ToList();
        if (closes.Count == 0) Debug.Log($"PTPT NOTE {tag} no close button in this panel");
        foreach (var b in closes)
        {
            var t = (RectTransform)b.transform; var ls = t.lossyScale;
            float w = t.rect.width * ls.x / canvasScale.x, h = t.rect.height * ls.y / canvasScale.y;
            Chk(tag, "close>=56", w >= 55.5f && h >= 55.5f, $"{b.name} {w:F0}x{h:F0}");
        }

        var gt = texts.Where(t => Greenish(t.color)).Select(t => t.name).ToList();
        Chk(tag, "no-green-text", gt.Count == 0, string.Join(",", gt));
        var gi = root.GetComponentsInChildren<Image>(false).Where(i => i.gameObject.activeInHierarchy && Greenish(i.color)).Select(i => i.name).ToList();
        Chk(tag, "no-green-image", gi.Count == 0, string.Join(",", gi));
    }
}
