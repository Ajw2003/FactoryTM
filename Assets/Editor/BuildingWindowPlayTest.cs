using System;
using System.Collections;
using System.IO;
using System.Linq;
using Buildings;
using Items;
using Managers;
using Placeables;
using TMPro;
using Ui;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Batch play-mode check for issue #22 (-executeMethod BuildingWindowPlayTest.Begin, with graphics): the IDT, furnace, miner and chest windows. Never saves the scene.</summary>
[InitializeOnLoad]
public static class BuildingWindowPlayTest
{
    static IEnumerator steps;
    static float wakeAt;
    static int wakeFrame, pass, fail;
    static Camera cam;
    static readonly int[][] Res = { new[] { 2340, 1080 }, new[] { 1920, 1080 } };

    static BuildingWindowPlayTest()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("bwpt", false)) return;
            steps = Run();
            EditorApplication.update += Tick;
        };
    }

    public static void Begin()
    {
        SessionState.SetBool("bwpt", true);
        EditorSceneManager.OpenScene("Assets/Scenes/RuleTileGym.unity");
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (Time.realtimeSinceStartup < wakeAt || Time.frameCount < wakeFrame) return;
        bool more;
        try { more = steps.MoveNext(); }
        catch (Exception e) { Debug.LogError("BWPT exception: " + e); EditorApplication.Exit(1); return; }
        if (!more) { Debug.Log($"BWPT summary pass={pass} fail={fail}"); EditorApplication.Exit(0); }
    }

    static object Wait(float s) { wakeAt = Time.realtimeSinceStartup + s; wakeFrame = Time.frameCount + 2; return null; }

    static void Chk(string what, bool ok, string detail = "")
    {
        if (ok) pass++; else fail++;
        Debug.Log($"BWPT {(ok ? "PASS" : "FAIL")} {what} {detail}");
    }

    /// <summary>Screen-pixel rect (xmin, ymin, xmax, ymax) of a UI rect, through the capture camera.</summary>
    static Vector4 ScreenRect(RectTransform t)
    {
        var c = new Vector3[4]; t.GetWorldCorners(c);
        var a = cam.WorldToScreenPoint(c[0]); var b = cam.WorldToScreenPoint(c[2]);
        return new Vector4(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }

    static string Slot(InventorySlot s) => s.slotFilled ? $"{s._itemData.itemName}x{s.itemCount}" : "empty";

    /// <summary>A tap on a slot that holds something grabs it; a second tap on another slot drops it there (the touch path, through the slot's own handlers).</summary>
    static void TapMove(InventorySlot from, InventorySlot to)
    {
        var p = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { button = UnityEngine.EventSystems.PointerEventData.InputButton.Left };
        from.OnPointerDown(p);
        DragLayer.Instance.DropOn(to);
    }

    static Texture2D Grab(RenderTexture rt)
    {
        cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        RenderTexture.active = prev;
        return tex;
    }

    static IEnumerator Run()
    {
        yield return Wait(4f);
        var bum = BuildingUiManager.Instance;
        var coal = Resources.Load<ItemData>("itemData/CoalitemData");
        Chk("coal-data", coal != null);

        // the IDT is in the scene; the other three are made the way PlacementManager makes them
        var idt = InterDimensionalTransporter.Instance;
        var baseCell = GridManager.Instance.WorldToCellConversion(idt.transform.position);
        BuildingLogic Make<T>(string dataName, int dx) where T : BuildingLogic
        {
            var go = new GameObject("BwptTest_" + typeof(T).Name); go.transform.position = GridManager.Instance.CellToWorldConversion(baseCell + new Vector2Int(dx, 6));
            var b = go.AddComponent<T>(); b.Setup(Resources.Load<BuildingData>("BuildingData/" + dataName), baseCell + new Vector2Int(dx, 6)); return b;
        }
        var furnace = Make<Furnace>("Furnace", 0); var miner = Make<MinerLogic>("Mine", 5); var chest = Make<Chest>("Chest", 10);
        yield return Wait(0.5f);
        var cases = new (string name, BuildingLogic b, bool plate)[] { ("idt", idt, true), ("furnace", furnace, true), ("miner", miner, true), ("chest", chest, false) };

        var dlg = GameObject.Find("DialoguePanel_Programmatic");
        if (dlg != null) { dlg.SetActive(true); dlg.transform.localScale = Vector3.one; }
        float DlgAlpha() { var g = dlg == null ? null : dlg.GetComponent<CanvasGroup>(); return g == null ? 1f : g.alpha; }
        Chk("dialogue-box-found", dlg != null);

        var main = Camera.main;
        cam = new GameObject("BwCam").AddComponent<Camera>(); cam.CopyFrom(main); cam.rect = new Rect(0, 0, 1, 1); cam.enabled = false; cam.depth = 100; // the main camera letterboxes; capture the whole screen
        var hotbar = HotbarUI.Instance.slots[0];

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
            var closedPx = Grab(rt).GetPixel(30, 30); // map pixel away from the window and the HUD, panel closed

            foreach (var (name, b, plate) in cases)
            {
                string k = $"{name}-{rs}";
                bum.OpenPanel(b); yield return Wait(1f);
                var panel = GameObject.Find("BuildingConfigPanel");
                var canvas = panel.GetComponentInParent<Canvas>().rootCanvas;
                canvas.overrideSorting = true; canvas.sortingLayerID = SortingLayer.layers.Last().id; canvas.sortingOrder = 30000; // D8: above the map sprites
                yield return Wait(0.5f);

                Chk($"{k}-open", bum.IsPanelOpen && bum.CurrentOpenBuilding == b);
                var holder = (RectTransform)panel.transform.Find("WindowHolder");
                var wr = ScreenRect(holder);
                Chk($"{k}-centred", Mathf.Abs((wr.x + wr.z) / 2 - r[0] / 2f) <= 2f && Mathf.Abs((wr.y + wr.w) / 2 - r[1] / 2f) <= 2f, $"centre=({(wr.x + wr.z) / 2:F0},{(wr.y + wr.w) / 2:F0}) size={wr.z - wr.x:F0}x{wr.w - wr.y:F0}");
                var dim = panel.transform.Find("DimLayer");
                var dr = dim == null ? Vector4.zero : ScreenRect((RectTransform)dim);
                Chk($"{k}-dim-layer", dim != null && dim.gameObject.activeInHierarchy && dr.x <= 1 && dr.y <= 1 && dr.z >= r[0] - 1 && dr.w >= r[1] - 1 && dim.GetComponent<Image>().color.a > 0.3f, dim == null ? "none" : $"rect={dr} a={dim.GetComponent<Image>().color.a} active={dim.gameObject.activeInHierarchy}");
                var openPx = Grab(rt).GetPixel(30, 30);
                Chk($"{k}-dim-pixel", openPx.grayscale < closedPx.grayscale * 0.8f, $"closed={closedPx} open={openPx}");
                Chk($"{k}-status", panel.GetComponentsInChildren<TMP_Text>().Any(t => t.text.StartsWith("STATUS:")));

                var plates = panel.GetComponentsInChildren<SafetyPlateMarker>(false);
                var grid = panel.transform.Find("WindowHolder/UiWindow/Screen/Content/ChestInventoryZone/SlotGrid");
                if (plate) Chk($"{k}-plate", plates.Length == 1 && plates[0].GetComponentsInChildren<TMP_Text>().Any(t => t.text.Contains(SafetyPlate.Name(name == "idt" ? SafetyPlate.Machine.Idt : name == "furnace" ? SafetyPlate.Machine.Furnace : SafetyPlate.Machine.Miner))));
                else Chk($"{k}-grid", plates.Length == 0 && grid != null && grid.gameObject.activeInHierarchy && grid.GetComponentsInChildren<InventorySlot>().Length == 6, grid == null ? "no grid" : grid.GetComponentsInChildren<InventorySlot>().Length + " slots");

                var slots = panel.GetComponentsInChildren<InventorySlot>(false);
                Chk($"{k}-slots-square", slots.Length > 0 && slots.All(s => { var q = ScreenRect((RectTransform)s.transform); return Mathf.Abs((q.z - q.x) - (q.w - q.y)) <= 1f; }), string.Join(",", slots.Select(s => { var q = ScreenRect((RectTransform)s.transform); return $"{q.z - q.x:F0}x{q.w - q.y:F0}"; })));
                var keys = panel.GetComponentsInChildren<Selectable>(false);
                Chk($"{k}-keys>=56", keys.Length > 0 && keys.All(s => { var q = ScreenRect((RectTransform)s.transform); return (q.w - q.y) / canvas.scaleFactor >= 55.5f; }), string.Join(",", keys.Select(s => { var q = ScreenRect((RectTransform)s.transform); return $"{s.name}:{(q.w - q.y) / canvas.scaleFactor:F0}"; })));
                var outside = holder.GetComponentsInChildren<Graphic>(false).Where(g => { var q = ScreenRect(g.rectTransform); return q.x < -1 || q.y < -1 || q.z > r[0] + 1 || q.w > r[1] + 1; }).Select(g => g.name).ToList();
                Chk($"{k}-inside-screen", outside.Count == 0, string.Join(",", outside.Take(5)));
                Chk($"{k}-objectives-hidden", dlg == null || DlgAlpha() == 0f, $"alpha={DlgAlpha()}");

                // tap coal into FUEL and back out (not the chest: it has no FUEL)
                if (name != "chest")
                {
                    InventorySlot fuel = b is InterDimensionalTransporter i ? i.FuelSlot : b is Furnace f ? f.FuelSlot : ((MinerLogic)b).FuelInputSlot;
                    hotbar.Clear(); hotbar.TryAdd(coal, 3);
                    TapMove(hotbar, fuel);
                    Chk($"{k}-coal-in", fuel.slotFilled && fuel.itemCount == 1 && hotbar.itemCount == 2, $"fuel={Slot(fuel)} hotbar={Slot(hotbar)}");
                    TapMove(fuel, hotbar);
                    Chk($"{k}-coal-out", !fuel.slotFilled && hotbar.slotFilled && hotbar.itemCount == 3, $"fuel={Slot(fuel)} hotbar={Slot(hotbar)}");
                    hotbar.Clear();
                }

                yield return Wait(0.3f);
                var tex = Grab(rt);
                Directory.CreateDirectory("docs/qa/panel-layouts/step3");
                File.WriteAllBytes($"docs/qa/panel-layouts/step3/{k}.png", tex.EncodeToPNG());

                var close = panel.GetComponentsInChildren<Button>(false).First(x => x.name == "CloseBtn");
                close.onClick.Invoke(); yield return Wait(0.6f);
                Chk($"{k}-close-key", !bum.IsPanelOpen && bum.CurrentOpenBuilding == null);
                Chk($"{k}-objectives-back", dlg == null || DlgAlpha() == 1f, $"alpha={DlgAlpha()}");
            }
        }
    }
}
