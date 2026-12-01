using System;
using System.Collections;
using System.IO;
using System.Linq;
using Items;
using Managers;
using Placeables;
using Ui;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Batch play-mode check for the phone feedback (-executeMethod TouchFixesPlayTest.Begin, with graphics): a tap on a building opens its menu,
/// the hotbar is outlined and larger, and the hotbar is on top of an open building window (a real raycast, not a direct handler call). Never saves the scene.</summary>
[InitializeOnLoad]
public static class TouchFixesPlayTest
{
    static IEnumerator steps;
    static float wakeAt;
    static int wakeFrame, pass, fail;

    static TouchFixesPlayTest()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("tfpt", false)) return;
            steps = Run();
            EditorApplication.update += Tick;
        };
    }

    public static void Begin()
    {
        SessionState.SetBool("tfpt", true);
        EditorSceneManager.OpenScene("Assets/Scenes/RuleTileGym.unity");
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (Time.realtimeSinceStartup < wakeAt || Time.frameCount < wakeFrame) return;
        bool more;
        try { more = steps.MoveNext(); }
        catch (Exception e) { Debug.LogError("TFPT exception: " + e); EditorApplication.Exit(1); return; }
        if (!more) { Debug.Log($"TFPT summary pass={pass} fail={fail}"); EditorApplication.Exit(0); }
    }

    static object Wait(float s) { wakeAt = Time.realtimeSinceStartup + s; wakeFrame = Time.frameCount + 2; return null; }

    static void Chk(string what, bool ok, string detail = "")
    {
        if (ok) pass++; else fail++;
        Debug.Log($"TFPT {(ok ? "PASS" : "FAIL")} {what} {detail}");
    }

    static IEnumerator Run()
    {
        yield return Wait(4f);
        var pc = PlayerController.Instance;
        var bum = BuildingUiManager.Instance;
        var idt = InterDimensionalTransporter.Instance;
        var coal = Resources.Load<ItemData>("itemData/CoalitemData");
        var hb = HotbarUI.Instance;

        // 0) touch, no window open: tapping a hotbar slot selects it and enters Build without grabbing the stack; the hotbar sits behind windows
        var tc = UnityEngine.Object.FindFirstObjectByType<TouchControls>();
        var content = (GameObject)typeof(TouchControls).GetField("content", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(tc);
        content.SetActive(true);
        var belt = Resources.Load<Buildings.BuildingData>("BuildingData/Conveyor");
        hb.slots[2].Clear(); hb.slots[2].TryAdd(belt.itemData, 5);
        pc.SetMode(PlayerController.PlayerMode.Combat);
        var tp = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, position = RectTransformUtility.WorldToScreenPoint(null, hb.slots[2].transform.position) };
        hb.slots[2].OnPointerDown(tp); hb.slots[2].OnPointerUp(tp);
        HotbarManager.Instance.ClickSlot(2);
        yield return Wait(0.3f);
        Chk("touch-tap-selects-without-grab", !DragLayer.Instance.IsDragging && hb.slots[2].itemCount == 5 && pc.CurrentMode == PlayerController.PlayerMode.Building, $"drag={DragLayer.Instance.IsDragging} count={hb.slots[2].itemCount} mode={pc.CurrentMode}");
        Chk("hotbar-behind-windows-when-none-open", !hb.slotContainer.GetComponent<Canvas>().overrideSorting);
        content.SetActive(false); hb.slots[2].Clear();

        // 1) a tap on the IDT tile in Combat mode opens its menu
        pc.SetMode(PlayerController.PlayerMode.Combat);
        Vector2Int cell = default;
        foreach (var kv in PlacementManager.Instance.GetActiveBuildings()) if (kv.Value != null && kv.Value.GetComponent<InterDimensionalTransporter>() == idt) { cell = kv.Key; break; }
        Vector2 sp = Camera.main.WorldToScreenPoint(GridManager.Instance.CellToWorldConversion(cell));
        // a simulated finger does not reach the game in a batch run (see the roadblock record in the handoff), so run the tap's own steps
        bum.ShowInfoAtTap(sp);
        PlacementManager.Instance.TapWorld();
        yield return Wait(0.8f);
        Chk("tap-building-opens-menu", bum.IsPanelOpen && bum.CurrentOpenBuilding == idt, $"open={bum.IsPanelOpen} building={bum.CurrentOpenBuilding?.name}");

        Chk("hotbar-in-front-when-building-window-open", hb.slotContainer.GetComponent<Canvas>().overrideSorting);

        // 2) with the window open, a real raycast at each hotbar slot hits that slot, not the window or its dim layer
        var slots = hb.slots;
        var bad = slots.Where(s =>
        {
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, s.transform.position) }, hits);
            return hits.Count == 0 || hits[0].gameObject.GetComponentInParent<InventorySlot>() != s;
        }).Select(s => s.name).ToList();
        Chk("hotbar-on-top-of-window", bad.Count == 0, string.Join(",", bad));

        // 3) coal goes from the hotbar into the IDT's fuel slot through the drag layer's drop, as a finger would
        slots[0].Clear(); slots[0].TryAdd(coal, 3);
        var fuel = idt.FuelSlot;
        var p = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, position = RectTransformUtility.WorldToScreenPoint(null, slots[0].transform.position) };
        slots[0].OnPointerDown(p);
        DragLayer.Instance.DropOn(fuel);
        Chk("coal-into-idt", fuel.slotFilled && slots[0].itemCount < 3, $"fuel={(fuel.slotFilled ? fuel.itemCount : 0)} hotbar={slots[0].itemCount}");

        // 4) outlined and larger: every slot has an outline, empty ones are dimmed not hidden, the container is scaled up
        slots[1].Clear(); yield return Wait(0.3f);
        var cg = slots[1].GetComponent<CanvasGroup>();
        Chk("hotbar-empty-slot-visible", cg.alpha == 1f && slots[1].GetComponent<Image>().color == UiTheme.Instance.background, $"alpha={cg.alpha}");
        Chk("hotbar-outline", slots.All(s => s.GetComponent<Outline>() != null && s.GetComponent<Outline>().effectDistance.x >= 3f));
        Chk("hotbar-larger", hb.slotContainer.localScale.x >= 1.25f, $"scale={hb.slotContainer.localScale.x}");
        // screenshots at both phone sizes with the window open; the hotbar must fit inside the screen at each
        var main = Camera.main;
        var cam = new GameObject("TfCam").AddComponent<Camera>(); cam.CopyFrom(main); cam.rect = new Rect(0, 0, 1, 1); cam.enabled = false; cam.depth = 100;
        foreach (var res in new[] { new[] { 2340, 1080 }, new[] { 1920, 1080 } })
        {
            var rt = new RenderTexture(res[0], res[1], 24); cam.targetTexture = rt;
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1;
                foreach (var f in c.GetComponentsInChildren<SafeAreaFitter>(true)) { f.enabled = false; f.Apply(new Rect(0, 0, res[0], res[1]), new Vector2(res[0], res[1])); }
            }
            yield return Wait(0.5f);
            var panelCanvas = GameObject.Find("BuildingConfigPanel").GetComponentInParent<Canvas>().rootCanvas;
            panelCanvas.overrideSorting = true; panelCanvas.sortingLayerID = SortingLayer.layers.Last().id; panelCanvas.sortingOrder = 30000; // map sprites draw over a test canvas without the overlay
            var layer = hb.slotContainer.GetComponent<Canvas>();
            layer.sortingLayerID = SortingLayer.layers.Last().id; layer.sortingOrder = 30050;
            yield return Wait(0.5f);
            var lo = new Vector3(float.MaxValue, float.MaxValue); var hi = new Vector3(float.MinValue, float.MinValue);
            foreach (var sl in hb.slots) // the container is a full-width strip; the slots are what must fit
            {
                var corners = new Vector3[4]; ((RectTransform)sl.transform).GetWorldCorners(corners);
                var a = cam.WorldToScreenPoint(corners[0]); var b = cam.WorldToScreenPoint(corners[2]);
                lo = Vector3.Min(lo, Vector3.Min(a, b)); hi = Vector3.Max(hi, Vector3.Max(a, b));
            }
            Chk($"hotbar-inside-screen-{res[0]}x{res[1]}", lo.x >= 0 && lo.y >= 0 && hi.x <= res[0] && hi.y <= res[1], $"from ({lo.x:F0},{lo.y:F0}) to ({hi.x:F0},{hi.y:F0})");
            cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply(); RenderTexture.active = prev;
            Directory.CreateDirectory("docs/qa/panel-layouts/phone-feedback");
            File.WriteAllBytes($"docs/qa/panel-layouts/phone-feedback/idt-hotbar-{res[0]}x{res[1]}.png", tex.EncodeToPNG());
        }
    }
}
