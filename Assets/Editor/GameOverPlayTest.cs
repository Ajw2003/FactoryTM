using System;
using System.Collections;
using System.IO;
using System.Linq;
using Managers;
using TMPro;
using Ui;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Batch play-mode check for issue #25 (-executeMethod GameOverPlayTest.Begin, with graphics): game over as a failure report. Never saves the scene.</summary>
[InitializeOnLoad]
public static class GameOverPlayTest
{
    static IEnumerator steps;
    static float wakeAt;
    static int wakeFrame, pass, fail;
    static Camera cam;
    static RenderTexture rt;
    static Canvas canvas;
    static int[] res;
    static readonly int[][] Res = { new[] { 2340, 1080 }, new[] { 1920, 1080 } };

    static GameOverPlayTest()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("gopt", false)) return;
            steps = Run();
            EditorApplication.update += Tick;
        };
    }

    public static void Begin()
    {
        SessionState.SetBool("gopt", true);
        EditorSceneManager.OpenScene("Assets/Scenes/RuleTileGym.unity");
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (Time.realtimeSinceStartup < wakeAt || Time.frameCount < wakeFrame) return;
        bool more;
        try { more = steps.MoveNext(); }
        catch (Exception e) { Debug.LogError("GOPT exception: " + e); EditorApplication.Exit(1); return; }
        if (!more) { Debug.Log($"GOPT summary pass={pass} fail={fail}"); EditorApplication.Exit(0); }
    }

    static object Wait(float s) { wakeAt = Time.realtimeSinceStartup + s; wakeFrame = Time.frameCount + 2; return null; }

    static void Chk(string what, bool ok, string detail = "")
    {
        if (ok) pass++; else fail++;
        Debug.Log($"GOPT {(ok ? "PASS" : "FAIL")} {what} {detail}");
    }

    static Vector4 ScreenRect(RectTransform t)
    {
        var c = new Vector3[4]; t.GetWorldCorners(c);
        var a = cam.WorldToScreenPoint(c[0]); var b = cam.WorldToScreenPoint(c[2]);
        return new Vector4(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }

    static void Shot(string name)
    {
        cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        RenderTexture.active = prev;
        string path = $"docs/qa/panel-layouts/step6/{name}-{res[0]}x{res[1]}.png";
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, tex.EncodeToPNG());
    }

    static bool Amber(Color c) => c.a > 0.5f && c.r > 0.7f && c.g > 0.4f && c.b < 0.3f;

    // every key at least 56 canvas units tall (D10), nothing outside the screen
    static void Geometry(string tag, GameObject panel)
    {
        string rs = $"{res[0]}x{res[1]}";
        var keys = panel.GetComponentsInChildren<Selectable>(false);
        Chk($"{rs}-{tag}-keys>=56", keys.Length > 0 && keys.All(s => (ScreenRect((RectTransform)s.transform).w - ScreenRect((RectTransform)s.transform).y) / canvas.scaleFactor >= 55.5f),
            string.Join(",", keys.Select(s => { var q = ScreenRect((RectTransform)s.transform); return $"{s.name}:{(q.w - q.y) / canvas.scaleFactor:F0}"; })));
        var outside = panel.GetComponentsInChildren<Graphic>(false).Where(g => { var q = ScreenRect(g.rectTransform); return q.x < -1 || q.y < -1 || q.z > res[0] + 1 || q.w > res[1] + 1; }).Select(g => g.name).ToList();
        Chk($"{rs}-{tag}-inside-screen", outside.Count == 0, string.Join(",", outside.Take(5)));
    }

    static Button Key(GameObject panel, string n) => panel.GetComponentsInChildren<Button>(true).First(x => x.name == n);

    static IEnumerator Run()
    {
        yield return Wait(4f);
        var main = Camera.main;
        cam = new GameObject("GoCam").AddComponent<Camera>(); cam.CopyFrom(main); cam.rect = new Rect(0, 0, 1, 1); cam.enabled = false; cam.depth = 100;
        var gs = GameStatsManager.Instance;
        gs.daysSurvived = 3; gs.oreMined = 48; gs.moneyEarnedToDate = 120f;

        foreach (var r in Res)
        {
            res = r; string rs = $"{r[0]}x{r[1]}";
            if (rt != null) rt.Release();
            rt = new RenderTexture(r[0], r[1], 24); cam.targetTexture = rt;
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1;
                foreach (var f in c.GetComponentsInChildren<SafeAreaFitter>(true)) { f.enabled = false; f.Apply(new Rect(0, 0, r[0], r[1]), new Vector2(r[0], r[1])); }
            }
            yield return Wait(0.5f);

            UiManager.Instance.ShowGameOver(); yield return Wait(1f);
            var panel = UiManager.Instance.GameOverPanel;
            canvas = panel.GetComponentInParent<Canvas>().rootCanvas;
            canvas.overrideSorting = true; canvas.sortingLayerID = SortingLayer.layers.Last().id; canvas.sortingOrder = 30000;
            yield return Wait(0.3f);
            var th = UiTheme.Instance;
            var head = panel.GetComponentsInChildren<TMP_Text>(false).FirstOrDefault(t => t.text == "SYSTEM FAILURE");
            Chk($"{rs}-heading-alarm-red", head != null && Vector4.Distance(head.color, th.alarmRed) < 0.02f, head == null ? "missing" : head.color.ToString());
            var vals = panel.GetComponentsInChildren<TMP_Text>(false).Where(t => t.name.StartsWith("Value")).Select(t => t.text).ToArray();
            string want = $"{gs.daysSurvived},{gs.oreMined},${gs.moneyEarnedToDate:F0}";
            Chk($"{rs}-stats-match", string.Join(",", vals) == want, $"{string.Join(",", vals)} vs {want}");
            Chk($"{rs}-try-again-key", panel.GetComponentsInChildren<Button>(false).Any(b => b.name == "RestartButton" && b.GetComponentInChildren<TMP_Text>().text.Contains("TRY AGAIN")));
            Shot("gameover");
            Geometry("gameover", panel);
            panel.SetActive(false); Time.timeScale = 1f; yield return Wait(0.3f);
        }

        // TRY AGAIN reloads the run and the three stats start from 0
        UiManager.Instance.ShowGameOver(); yield return Wait(1f);
        var btn = UiManager.Instance.GameOverPanel.GetComponentsInChildren<Button>(false).First(b => b.name == "RestartButton");
        SessionState.SetBool("gopt-reloading", true);
        btn.onClick.Invoke(); yield return Wait(5f);
        var g2 = GameStatsManager.Instance;
        Chk("after-reload-stats-zero", g2.daysSurvived == 0 && g2.oreMined == 0 && g2.moneyEarnedToDate == 0f, $"{g2.daysSurvived},{g2.oreMined},{g2.moneyEarnedToDate}");
        Chk("after-reload-game-over-hidden", UiManager.Instance != null && !UiManager.Instance.GameOverPanel.activeSelf && Time.timeScale == 1f);
    }
}
