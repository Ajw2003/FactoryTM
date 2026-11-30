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

/// <summary>Batch play-mode check for issue #23 (-executeMethod StoreWindowPlayTest.Begin, with graphics): the store as a window with a list and a detail pane. Never saves the scene.</summary>
[InitializeOnLoad]
public static class StoreWindowPlayTest
{
    static IEnumerator steps;
    static float wakeAt;
    static int wakeFrame, pass, fail;
    static Camera cam;
    static readonly int[][] Res = { new[] { 2340, 1080 }, new[] { 1920, 1080 } };

    static StoreWindowPlayTest()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("stpt", false)) return;
            steps = Run();
            EditorApplication.update += Tick;
        };
    }

    public static void Begin()
    {
        SessionState.SetBool("stpt", true);
        EditorSceneManager.OpenScene("Assets/Scenes/RuleTileGym.unity");
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (Time.realtimeSinceStartup < wakeAt || Time.frameCount < wakeFrame) return;
        bool more;
        try { more = steps.MoveNext(); }
        catch (Exception e) { Debug.LogError("STPT exception: " + e); EditorApplication.Exit(1); return; }
        if (!more) { Debug.Log($"STPT summary pass={pass} fail={fail}"); EditorApplication.Exit(0); }
    }

    static object Wait(float s) { wakeAt = Time.realtimeSinceStartup + s; wakeFrame = Time.frameCount + 2; return null; }

    static void Chk(string what, bool ok, string detail = "")
    {
        if (ok) pass++; else fail++;
        Debug.Log($"STPT {(ok ? "PASS" : "FAIL")} {what} {detail}");
    }

    static Vector4 ScreenRect(RectTransform t)
    {
        var c = new Vector3[4]; t.GetWorldCorners(c);
        var a = cam.WorldToScreenPoint(c[0]); var b = cam.WorldToScreenPoint(c[2]);
        return new Vector4(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }

    static void Shot(RenderTexture rt, string path)
    {
        cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        RenderTexture.active = prev;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, tex.EncodeToPNG());
    }

    static IEnumerator Run()
    {
        yield return Wait(4f);
        // every researchable upgrade goes on sale, so the shop has more than one page
        foreach (var u in UpgradeManager.Instance.AllUpgrades.ToList())
            if (!u.isResearched && u.addToShopAfterUnlock) UpgradeManager.Instance.UnlockUpgrade(u);
        yield return Wait(0.5f);

        var main = Camera.main;
        cam = new GameObject("StCam").AddComponent<Camera>(); cam.CopyFrom(main); cam.rect = new Rect(0, 0, 1, 1); cam.enabled = false; cam.depth = 100;

        foreach (var r in Res)
        {
            string rs = $"{r[0]}x{r[1]}";
            var rt = new RenderTexture(r[0], r[1], 24); cam.targetTexture = rt;
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1;
                foreach (var f in c.GetComponentsInChildren<SafeAreaFitter>(true)) { f.enabled = false; f.Apply(new Rect(0, 0, r[0], r[1]), new Vector2(r[0], r[1])); }
            }
            yield return Wait(0.5f);

            UiManager.Instance.OpenStore(); yield return Wait(4f);
            var panel = UiManager.Instance.StorePanel;
            var canvas = panel.GetComponentInParent<Canvas>().rootCanvas;
            canvas.overrideSorting = true; canvas.sortingLayerID = SortingLayer.layers.Last().id; canvas.sortingOrder = 30000; // D8: above the map sprites
            yield return Wait(0.5f);
            var store = StoreUiScript.Instance;
            Chk($"{rs}-open", panel.activeInHierarchy && UiState.IsOpen("Store"));

            UpgradeShopItem[] Rows() => panel.GetComponentsInChildren<UpgradeShopItem>(false);
            Button Key(string n) => panel.GetComponentsInChildren<Button>(false).First(x => x.name == n);
            string Txt(string n) => panel.GetComponentsInChildren<TMP_Text>(false).First(x => x.name == n).text;

            var rows = Rows();
            Chk($"{rs}-page-size-4", rows.Length >= 1 && rows.Length <= 4 && store.StorePages.Max(pg => pg.Count) == 4 && store.StorePages.All(pg => pg.Count <= 4), $"rows={rows.Length} pages={string.Join(",", store.StorePages.Select(pg => pg.Count))}");
            Chk($"{rs}-rows-priced", rows.All(x => x.GetComponentsInChildren<TMP_Text>().Any(t => t.text == x.PriceString())), string.Join(",", rows.Select(x => x.PriceString())));
            Chk($"{rs}-status-line", panel.GetComponentsInChildren<TMP_Text>(false).Any(t => t.name == "Status" && t.text.Length > 0 && !t.text.Contains("\n")), Txt("Status"));
            yield return Wait(0.3f);
            Shot(rt, $"docs/qa/panel-layouts/step4/store-{rs}.png");

            // tap the last row: the pane shows it
            var pick = rows[rows.Length - 1];
            pick.GetComponent<Button>().onClick.Invoke(); yield return Wait(0.3f);
            Chk($"{rs}-select-detail", Txt("DetailName") == pick.GetDisplayName() && Txt("DetailDesc") == pick.Definition.description && Txt("DetailType") == "[" + pick.GetTypeString() + "]", $"name={Txt("DetailName")}");
            Chk($"{rs}-select-buy-label", Key("BuyKey").GetComponentInChildren<TMP_Text>().text.Contains(pick.PriceString()), Key("BuyKey").GetComponentInChildren<TMP_Text>().text);
            Shot(rt, $"docs/qa/panel-layouts/step4/store-selected-{rs}.png");

            // every key at least 56 canvas units tall, nothing outside the screen
            var keys = panel.GetComponentsInChildren<Selectable>(false);
            Chk($"{rs}-keys>=56", keys.Length > 0 && keys.All(s => (ScreenRect((RectTransform)s.transform).w - ScreenRect((RectTransform)s.transform).y) / canvas.scaleFactor >= 55.5f),
                string.Join(",", keys.Select(s => { var q = ScreenRect((RectTransform)s.transform); return $"{s.name}:{(q.w - q.y) / canvas.scaleFactor:F0}"; })));
            var holder = (RectTransform)panel.transform.Find("WindowHolder");
            var outside = holder.GetComponentsInChildren<Graphic>(false).Where(g => { var q = ScreenRect(g.rectTransform); return q.x < -1 || q.y < -1 || q.z > r[0] + 1 || q.w > r[1] + 1; }).Select(g => g.name).ToList();
            Chk($"{rs}-inside-screen", outside.Count == 0, string.Join(",", outside.Take(5)));

            // buy: the ammo pack (money down, 30 rounds up)
            while (store.CurrentPageIndex > 0) { Key("Prev_Page_Button").onClick.Invoke(); yield return Wait(0.2f); }
            while (!Rows().Any(x => x.Definition.type == UpgradeType.Ammo) && store.CurrentPageIndex < store.StorePages.Count - 1) { Key("Next_Page_Button").onClick.Invoke(); yield return Wait(0.2f); }
            var ammo = Rows().FirstOrDefault(x => x.Definition.type == UpgradeType.Ammo);
            Chk($"{rs}-ammo-row", ammo != null);
            if (ammo != null)
            {
                ammo.GetComponent<Button>().onClick.Invoke(); yield return Wait(0.2f);
                CurrencyManager.Instance.currentCurrencyValue = 1000f;
                float money = CurrencyManager.Instance.currentCurrencyValue; int rounds = PlayerController.Instance.AmmoReserve;
                Key("BuyKey").onClick.Invoke(); yield return Wait(0.5f);
                Chk($"{rs}-buy-money", Mathf.Approximately(CurrencyManager.Instance.currentCurrencyValue, money - ammo.Definition.costInShop), $"{money} -> {CurrencyManager.Instance.currentCurrencyValue}");
                Chk($"{rs}-buy-item", PlayerController.Instance.AmmoReserve == rounds + 30, $"{rounds} -> {PlayerController.Instance.AmmoReserve}");
            }

            // page turn: the rows change
            while (store.CurrentPageIndex > 0) { Key("Prev_Page_Button").onClick.Invoke(); yield return Wait(0.2f); }
            var before = Rows().Select(x => x.Definition.upgradeId).ToList(); int page = store.CurrentPageIndex;
            Key("Next_Page_Button").onClick.Invoke(); yield return Wait(0.4f);
            var after = Rows().Select(x => x.Definition.upgradeId).ToList();
            Chk($"{rs}-page-turn", store.CurrentPageIndex == page + 1 && after.Count > 0 && !after.Intersect(before).Any(), $"{string.Join(",", before)} -> {string.Join(",", after)}");
            Chk($"{rs}-page-detail", Txt("DetailName") == Rows().First(x => x.Definition.upgradeId == after[0]).GetDisplayName(), Txt("DetailName"));

            // close key
            Key("CloseBtn").onClick.Invoke(); yield return Wait(1.2f);
            Chk($"{rs}-close-key", !panel.activeSelf && !UiState.IsOpen("Store"));
        }
    }
}
