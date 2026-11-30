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

/// <summary>Batch play-mode check for issue #21 (-executeMethod SafetyPlatePlayTest.Begin, with graphics): the three safety plates inside a UiWindow. Never saves the scene.</summary>
[InitializeOnLoad]
public static class SafetyPlatePlayTest
{
    static IEnumerator steps;
    static float wakeAt;
    static int wakeFrame, pass, fail;
    static readonly int[][] Res = { new[] { 2340, 1080 }, new[] { 1920, 1080 } };

    // The approved wording, copied from LABELS in docs/plans/src/build_ui_panel_layouts.py: idt, furnace, miner.
    static readonly string[][] Expected =
    {
        new[] { "COAL +20 FUEL. URANIUM +60, AND SALES PAY x2 FOR A WHILE.", "ANYTHING ELSE SELLS. BELTS FEED IT FROM ANY SIDE.", "NO FUEL: IDT OFFLINE, NOTHING SELLS.", "ONLY COAL AND URANIUM FIT THE FUEL SLOT." },
        new[] { "FEED THE BACK. PLATES LEAVE BY THE ARROW.", "COAL +25 FUEL. URANIUM +75.", "THE SIDES DO NOT TAKE ITEMS.", "NO FUEL: NOTHING COOKS." },
        new[] { "BUILD IT ON AN ORE DEPOSIT.", "TAKES COAL OR URANIUM AS FUEL.", "OFF A DEPOSIT IT DOES NOTHING." },
    };

    static SafetyPlatePlayTest()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("sppt", false)) return;
            steps = Run();
            EditorApplication.update += Tick;
        };
    }

    public static void Begin()
    {
        SessionState.SetBool("sppt", true);
        EditorSceneManager.OpenScene("Assets/Scenes/RuleTileGym.unity");
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (Time.realtimeSinceStartup < wakeAt || Time.frameCount < wakeFrame) return;
        bool more;
        try { more = steps.MoveNext(); }
        catch (Exception e) { Debug.LogError("SPPT exception: " + e); EditorApplication.Exit(1); return; }
        if (!more) { Debug.Log($"SPPT summary pass={pass} fail={fail}"); EditorApplication.Exit(0); }
    }

    static object Wait(float s) { wakeAt = Time.realtimeSinceStartup + s; wakeFrame = Time.frameCount + 2; return null; }

    static void Chk(string what, bool ok, string detail = "")
    {
        if (ok) pass++; else fail++;
        Debug.Log($"SPPT {(ok ? "PASS" : "FAIL")} {what} {detail}");
    }

    static IEnumerator Run()
    {
        yield return Wait(4f);
        var th = UiTheme.Instance;

        // icons import uncompressed, no mipmaps
        var pngs = Directory.GetFiles("Assets/Resources/UiIcons", "*.png");
        Chk("twelve-icons", pngs.Length == 12, pngs.Length.ToString());
        Chk("icons-uncompressed", pngs.All(p => { var ti = (TextureImporter)AssetImporter.GetAtPath(p.Replace('\\', '/')); return ti.textureCompression == TextureImporterCompression.Uncompressed && !ti.mipmapEnabled && ti.textureType == TextureImporterType.Sprite; }));
        Chk("theme-fields", th.plateYellow == (Color)new Color32(0xF2, 0xC2, 0x00, 0xFF) && th.plateInk == (Color)new Color32(0x11, 0x11, 0x11, 0xFF) && th.okGreen == (Color)new Color32(0x1F, 0x7A, 0x3A, 0xFF) && th.plateTextSize == 26f);

        var canvas = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).FirstOrDefault(c => c.isRootCanvas && c.GetComponent<CanvasScaler>() != null);
        if (canvas == null) { var cg = new GameObject("SpCanvas", typeof(Canvas), typeof(CanvasScaler)); canvas = cg.GetComponent<Canvas>(); }
        var cam = new GameObject("SpCam").AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.enabled = false; cam.depth = 100;
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1;
        canvas.overrideSorting = true; canvas.sortingLayerID = SortingLayer.layers.Last().id; canvas.sortingOrder = 30000; // above the map sprites

        var machines = new[] { SafetyPlate.Machine.Idt, SafetyPlate.Machine.Furnace, SafetyPlate.Machine.Miner };
        var counts = new[] { 4, 4, 3 };
        for (int m = 0; m < 3; m++)
        {
            var mach = machines[m]; string mn = mach.ToString().ToLower();
            var holder = new GameObject("SpHolder", typeof(RectTransform)); holder.transform.SetParent(canvas.transform, false);
            var hr = (RectTransform)holder.transform; hr.anchorMin = new Vector2(0.2f, 0.04f); hr.anchorMax = new Vector2(0.8f, 0.96f); hr.offsetMin = hr.offsetMax = Vector2.zero;
            foreach (Transform c in canvas.transform) if (c != holder.transform && c.gameObject.activeSelf) { c.gameObject.SetActive(false); } // hide the game's HUD and tutorial box so they do not cover the capture
            var w = UiWindow.Build(hr, SafetyPlate.Name(mach) + " MODULE", true, null, true);
            w.Status.text = "STATUS: ONLINE";
            var lay = w.Content.gameObject.AddComponent<VerticalLayoutGroup>(); lay.padding = new RectOffset(16, 16, 16, 16); lay.childControlHeight = true; lay.childControlWidth = true; lay.childForceExpandHeight = false;
            var plateRt = SafetyPlate.Build(w.Content, mach);
            HudTheme.Panel(hr);
            yield return Wait(0.5f);

            var rows = plateRt.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Row").ToList();
            Chk($"{mn}-plate-present", plateRt != null && plateRt.GetComponent<SafetyPlateMarker>() != null && plateRt.gameObject.activeInHierarchy);
            Chk($"{mn}-row-count", rows.Count == counts[m] && Expected[m].Length == counts[m], rows.Count.ToString());
            var table = SafetyPlate.Table(mach);
            Chk($"{mn}-table-matches-labels", table.Select(r => r.Text).SequenceEqual(Expected[m]));
            Chk($"{mn}-row-text", rows.Select(r => r.Find("Text").GetComponent<TMP_Text>().text).SequenceEqual(Expected[m]));
            Chk($"{mn}-text-26-ink", rows.All(r => { var t = r.Find("Text").GetComponent<TMP_Text>(); return t.fontSize == 26f && t.color == th.plateInk && t.font == th.bodyFont; }));
            Chk($"{mn}-sprites", rows.All(r => r.Find("Tag").GetComponent<Image>().sprite != null && r.Find("PictoSlot/Picto").GetComponent<Image>().sprite != null));
            Chk($"{mn}-tags-match-rules", rows.Select((r, i) => r.Find("Tag").GetComponent<Image>().sprite.name == (table[i].Do ? "tick" : "cross")).All(b => b));
            Chk($"{mn}-plate-yellow-after-Panel", plateRt.Find("Plate").GetComponent<Image>().color == th.plateYellow && plateRt.GetComponent<Image>().color == th.plateInk);

            var stripes = plateRt.GetComponentsInChildren<Image>(true).Where(i => i.name == "Stripe").ToList();
            Chk($"{mn}-stripe-4-sides", stripes.Count == 4 && stripes.All(i => i.sprite != null && i.sprite.name == "stripe" && i.type == Image.Type.Tiled));
            Chk($"{mn}-band-triangle", plateRt.Find("Plate/Band/BandIcon").GetComponent<Image>().sprite != null);
            var sc = canvas.rootCanvas.transform.lossyScale.x;
            var inner = new Vector3[4]; ((RectTransform)plateRt.Find("Plate")).GetWorldCorners(inner);
            var first = rows[0]; var tagRt = (RectTransform)first.Find("Tag"); var tc = new Vector3[4]; tagRt.GetWorldCorners(tc);
            float gap = (tc[0].x - inner[0].x) / sc;
            Chk($"{mn}-tag-left-within-8", gap <= 10f + 8f, $"gap={gap:F1}");
            var pc = new Vector3[4]; ((RectTransform)first.Find("PictoSlot/Picto")).GetWorldCorners(pc);
            Chk($"{mn}-picto-h>=40", rows.All(r => { var q = new Vector3[4]; ((RectTransform)r.Find("PictoSlot/Picto")).GetWorldCorners(q); return (q[1].y - q[0].y) / sc >= 40f; }), $"h={(pc[1].y - pc[0].y) / sc:F1}");
            Chk($"{mn}-dividers", plateRt.GetComponentsInChildren<Image>(true).Count(i => i.name == "Divider") == counts[m] - 1);

            foreach (var r in Res)
            {
                var rt = new RenderTexture(r[0], r[1], 24); cam.targetTexture = rt;
                foreach (var f in canvas.GetComponentsInChildren<SafeAreaFitter>(true)) { f.enabled = false; f.Apply(new Rect(0, 0, r[0], r[1]), new Vector2(r[0], r[1])); }
                yield return Wait(0.5f);
                cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(r[0], r[1], TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, r[0], r[1]), 0, 0); tex.Apply();
                RenderTexture.active = prev;
                Directory.CreateDirectory("docs/qa/panel-layouts/step2");
                File.WriteAllBytes($"docs/qa/panel-layouts/step2/plate-{mn}-{r[0]}x{r[1]}.png", tex.EncodeToPNG());
            }
            UnityEngine.Object.Destroy(holder);
            yield return Wait(0.2f);
        }
    }
}
