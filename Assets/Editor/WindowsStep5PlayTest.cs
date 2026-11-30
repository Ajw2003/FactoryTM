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

/// <summary>Batch play-mode check for issue #24 (-executeMethod WindowsStep5PlayTest.Begin, with graphics): pause, stats, upgrades and objectives as windows. Never saves the scene.</summary>
[InitializeOnLoad]
public static class WindowsStep5PlayTest
{
    static IEnumerator steps;
    static float wakeAt;
    static int wakeFrame, pass, fail;
    static Camera cam;
    static RenderTexture rt;
    static Canvas canvas;
    static int[] res;
    static readonly int[][] Res = { new[] { 2340, 1080 }, new[] { 1920, 1080 } };

    static WindowsStep5PlayTest()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("w5pt", false)) return;
            steps = Run();
            EditorApplication.update += Tick;
        };
    }

    public static void Begin()
    {
        SessionState.SetBool("w5pt", true);
        EditorSceneManager.OpenScene("Assets/Scenes/RuleTileGym.unity");
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (Time.realtimeSinceStartup < wakeAt || Time.frameCount < wakeFrame) return;
        bool more;
        try { more = steps.MoveNext(); }
        catch (Exception e) { Debug.LogError("W5PT exception: " + e); EditorApplication.Exit(1); return; }
        if (!more) { Debug.Log($"W5PT summary pass={pass} fail={fail}"); EditorApplication.Exit(0); }
    }

    static object Wait(float s) { wakeAt = Time.realtimeSinceStartup + s; wakeFrame = Time.frameCount + 2; return null; }

    static void Chk(string what, bool ok, string detail = "")
    {
        if (ok) pass++; else fail++;
        Debug.Log($"W5PT {(ok ? "PASS" : "FAIL")} {what} {detail}");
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
        string path = $"docs/qa/panel-layouts/step5/{name}-{res[0]}x{res[1]}.png";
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
        cam = new GameObject("W5Cam").AddComponent<Camera>(); cam.CopyFrom(main); cam.rect = new Rect(0, 0, 1, 1); cam.enabled = false; cam.depth = 100;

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

            // ---- pause ----
            PauseManager.Instance.PauseGame(); yield return Wait(1f);
            var pause = GameObject.Find("PausePanel_Programmatic");
            canvas = pause.GetComponentInParent<Canvas>().rootCanvas;
            canvas.overrideSorting = true; canvas.sortingLayerID = SortingLayer.layers.Last().id; canvas.sortingOrder = 30000;
            yield return Wait(0.3f);
            Chk($"{rs}-pause-open", pause.activeInHierarchy && PauseManager.IsPaused && UiState.IsOpen("Pause"));
            Chk($"{rs}-pause-keys", new[] { "ResumeBtn", "StatsBtn", "SettingsBtn", "QuitBtn", "CloseBtn" }.All(n => pause.GetComponentsInChildren<Button>(false).Any(b => b.name == n)),
                string.Join(",", pause.GetComponentsInChildren<Button>(false).Select(b => b.name)));
            Shot("pause");
            Geometry("pause", pause);

            // settings and back
            Key(pause, "SettingsBtn").onClick.Invoke(); yield return Wait(0.3f);
            var settings = pause.transform.Find("WindowHolder/UiWindow/Screen/Content/SettingsMenuContainer").gameObject;
            var mainMenu = pause.transform.Find("WindowHolder/UiWindow/Screen/Content/MainMenuContainer").gameObject;
            Chk($"{rs}-pause-settings", settings.activeSelf && !mainMenu.activeSelf);
            var toggle = Key(pause, "ToggleTutorialBtn"); string t0 = toggle.GetComponentInChildren<TMP_Text>().text; int pref0 = PlayerPrefs.GetInt("PlayTutorial", 1);
            toggle.onClick.Invoke(); yield return Wait(0.3f);
            Chk($"{rs}-pause-tutorial-toggle", PlayerPrefs.GetInt("PlayTutorial", 1) != pref0 && toggle.GetComponentInChildren<TMP_Text>().text != t0, $"{t0} -> {toggle.GetComponentInChildren<TMP_Text>().text}");
            toggle.onClick.Invoke(); yield return Wait(0.3f); // back to how it was
            Chk($"{rs}-pause-tutorial-restored", PlayerPrefs.GetInt("PlayTutorial", 1) == pref0);
            Key(pause, "BackBtn").onClick.Invoke(); yield return Wait(0.3f);
            Chk($"{rs}-pause-back", mainMenu.activeSelf && !settings.activeSelf);

            // stats from the pause key
            Key(pause, "StatsBtn").onClick.Invoke(); yield return Wait(0.5f);
            var stats = UiManager.Instance.StatsPanel;
            Chk($"{rs}-stats-open", stats.activeInHierarchy && !pause.activeSelf && UiState.IsOpen("Stats"));
            yield return Wait(0.3f);
            Shot("stats");
            var rows = stats.GetComponentsInChildren<Transform>(false).Where(t => t.name.EndsWith("Row")).ToList();
            Chk($"{rs}-stats-five-rows-leaders", rows.Count == 5 && rows.All(t => t.Find("Leader") != null && t.Find("Leader").GetComponent<TMP_Text>().text.Contains(".") && ScreenRect((RectTransform)t.Find("Leader")).z - ScreenRect((RectTransform)t.Find("Leader")).x > 40f),
                string.Join(",", rows.Select(t => t.name + ":" + (t.Find("Leader") == null ? "none" : ((ScreenRect((RectTransform)t.Find("Leader")).z - ScreenRect((RectTransform)t.Find("Leader")).x)).ToString("F0")))));
            Chk($"{rs}-stats-leader-on-label-line", rows.All(t => { var l = t.Find("Label").GetComponent<TMP_Text>(); var d = t.Find("Leader").GetComponent<TMP_Text>(); l.ForceMeshUpdate(); d.ForceMeshUpdate(); float ly = l.transform.TransformPoint(l.textBounds.center).y, dy = d.transform.TransformPoint(d.textBounds.center).y, h = l.textBounds.size.y * l.transform.lossyScale.y; return Mathf.Abs(dy - ly) <= h; }),
                string.Join(",", rows.Select(t => { var l = t.Find("Label").GetComponent<TMP_Text>(); var d = t.Find("Leader").GetComponent<TMP_Text>(); return (d.transform.TransformPoint(d.textBounds.center).y - l.transform.TransformPoint(l.textBounds.center).y).ToString("F1") + "/" + (l.textBounds.size.y * l.transform.lossyScale.y).ToString("F1"); })));
            Chk($"{rs}-stats-values", stats.GetComponentsInChildren<TMP_Text>(false).Any(t => t.name == "MoneyEarnedText" && t.text.StartsWith("$")), string.Join(",", stats.GetComponentsInChildren<TMP_Text>(false).Where(t => t.name.EndsWith("Text")).Select(t => t.text)));
            Geometry("stats", stats);
            Key(stats, "CloseBtn").onClick.Invoke(); yield return Wait(0.5f);
            Chk($"{rs}-stats-close-back-to-pause", !stats.activeSelf && pause.activeSelf && PauseManager.IsPaused && !UiState.IsOpen("Stats"));

            // quit key: present and live, but pressing it would stop play mode
            var quit = Key(pause, "QuitBtn");
            Chk($"{rs}-pause-quit-key", quit.interactable && quit.GetComponentInChildren<TMP_Text>().text.Contains("QUIT"));

            // resume key
            Key(pause, "ResumeBtn").onClick.Invoke(); yield return Wait(1f);
            Chk($"{rs}-pause-resume", !PauseManager.IsPaused && !pause.activeSelf && !UiState.IsOpen("Pause") && Time.timeScale > 0f, $"timeScale={Time.timeScale}");
            // close key resumes
            PauseManager.Instance.PauseGame(); yield return Wait(1f);
            Key(pause, "CloseBtn").onClick.Invoke(); yield return Wait(1f);
            Chk($"{rs}-pause-close-key-resumes", !PauseManager.IsPaused && !pause.activeSelf && Time.timeScale > 0f);

            // ---- upgrades ----
            UpgradeManager.Instance.ShowUpgradeSelection(); yield return Wait(1.5f);
            var up = GameObject.Find("UpgradeSelectionPanel");
            Chk($"{rs}-upgrades-open", up != null && up.activeInHierarchy && UiState.IsOpen("Upgrades"));
            var cards = up.GetComponentsInChildren<Transform>(false).Where(t => t.name.StartsWith("UpgradeCard_")).ToList();
            Chk($"{rs}-upgrades-cards<=3", cards.Count >= 1 && cards.Count <= 3, $"cards={cards.Count}");
            Chk($"{rs}-upgrades-install-per-card", cards.All(c => c.GetComponentsInChildren<Button>(false).Count(b => b.name == "InstallKey" && b.GetComponentInChildren<TMP_Text>().text.Contains("INSTALL")) == 1));
            Shot("upgrades");
            Geometry("upgrades", up);
            var card = cards[0]; string id = card.name.Substring("UpgradeCard_".Length);
            var def = UpgradeManager.Instance.AllUpgrades.First(u => u.upgradeId == id);
            card.GetComponentsInChildren<Button>(false).First(b => b.name == "InstallKey").onClick.Invoke(); yield return Wait(1f);
            Chk($"{rs}-upgrades-install-unlocks", def.isResearched && !up.activeSelf && !UiState.IsOpen("Upgrades"), $"{id} researched={def.isResearched}");

            // ---- objectives ----
            var dlg = GameObject.Find("DialoguePanel_Programmatic");
            var so = ScriptableObject.CreateInstance<DialogueSO>();
            dlg.SetActive(true); dlg.transform.localScale = Vector3.one;
            DialogueManager.Instance.DisplayTutorialObjective(so, "- Hover Coal deposits and hold [E] to mine\n- Mine Coal (0/5)");
            yield return Wait(8f); // the text types out
            var screen = dlg.transform.Find("UiWindow/Screen").GetComponent<Image>();
            var boxImg = dlg.GetComponent<Image>();
            Chk($"{rs}-objectives-not-amber", !Amber(screen.color) && !Amber(boxImg.color), $"screen={screen.color} box={boxImg.color}");
            var texts = dlg.GetComponentsInChildren<TMP_Text>(false).Select(t => t.text).ToList();
            Chk($"{rs}-objectives-title", texts.Any(t => t.Contains("MISSION OBJECTIVES")), string.Join(" | ", texts));
            Chk($"{rs}-objectives-text", texts.Any(t => t.Contains("Mine Coal")), string.Join(" | ", texts));
            Shot("objectives");
            Geometry("objectives", dlg);
            DialogueManager.Instance.gameObject.SetActive(true);
            dlg.SetActive(false);
        }
    }
}
