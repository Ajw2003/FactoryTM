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
using UnityEngine.UI;

/// <summary>Batch play-mode check for issue #8 (-executeMethod Step5PanelsPlayTest.Begin, with graphics). Never saves the scene.
/// Part 1: inventory tap and hover-on-tap (overlay canvases, ExecuteEvents). Part 2: panel captures at two resolutions.</summary>
[InitializeOnLoad]
public static class Step5PanelsPlayTest
{
    static IEnumerator steps;
    static float wakeAt;
    static int wakeFrame;
    static Camera cam;
    static RenderTexture rt;
    static readonly int[][] Res = { new[] { 2340, 1080 }, new[] { 1920, 1080 } };

    static Step5PanelsPlayTest()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("s5pt", false)) return;
            steps = Run();
            EditorApplication.update += Tick;
        };
    }

    public static void Begin()
    {
        SessionState.SetBool("s5pt", true);
        EditorSceneManager.OpenScene("Assets/Scenes/RuleTileGym.unity");
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (Time.realtimeSinceStartup < wakeAt || Time.frameCount < wakeFrame) return;
        bool more;
        try { more = steps.MoveNext(); }
        catch (Exception e) { Debug.LogError("S5PT exception: " + e); EditorApplication.Exit(1); return; }
        if (!more) { Debug.Log("S5PT done"); EditorApplication.Exit(0); }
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

    static IEnumerator Run()
    {
        yield return Wait(4f);
        var pc = PlayerController.Instance;
        var tc = UnityEngine.Object.FindFirstObjectByType<Ui.TouchControls>();
        var ts = InputSystem.AddDevice<Touchscreen>();
        var mouse = InputSystem.AddDevice<Mouse>();
        yield return Wait(0.5f);

        // ---- c) inventory tap ----
        var slots = HotbarUI.Instance.slots;
        var items = Resources.FindObjectsOfTypeAll<ItemData>().Where(i => i.sprite != null).Take(2).ToArray();
        InventorySlot A = slots[0], B = slots[1], C = slots[2], D = slots[3];
        foreach (var s in new[] { A, B, C, D }) s.Clear();
        A.TryAdd(items[0], 5); C.TryAdd(items[1], 3); D.TryAdd(items[0], 2);
        string Row() => $"A={Slot(A)} B={Slot(B)} C={Slot(C)} D={Slot(D)}";
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Began, position = new Vector2(10, 10), pressure = 1 });
        yield return Wait(0.3f);
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = new Vector2(10, 10) });
        yield return Wait(0.3f);
        Debug.Log($"S5PT c touchActive={Ui.TouchControls.TouchActive}");
        Debug.Log($"S5PT c before: {Row()}");
        Tap(A); yield return Wait(0.2f);
        Debug.Log($"S5PT c tap A (pick up): {Row()} dragging={DragLayer.Instance.IsDragging}");
        Tap(B); yield return Wait(0.2f);
        Debug.Log($"S5PT c tap B (empty): {Row()} dragging={DragLayer.Instance.IsDragging}");
        Tap(B); yield return Wait(0.2f);
        Tap(C); yield return Wait(0.2f);
        Debug.Log($"S5PT c B -> C (occupied, other type; today's rule: refused, back to B): {Row()} dragging={DragLayer.Instance.IsDragging}");
        Tap(B); yield return Wait(0.2f);
        Tap(D); yield return Wait(0.2f);
        Debug.Log($"S5PT c B -> D (same type, merge): {Row()} dragging={DragLayer.Instance.IsDragging}");
        Tap(D); yield return Wait(0.2f);
        Tap(D); yield return Wait(0.2f);
        Debug.Log($"S5PT c pick D, tap D again (cancel): {Row()} dragging={DragLayer.Instance.IsDragging}");

        // drag A->B with a mouse (TouchActive false), same as today
        InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(20, 20) });
        yield return Wait(0.3f);
        foreach (var s in new[] { A, B, C, D }) s.Clear();
        A.TryAdd(items[0], 5);
        Debug.Log($"S5PT c drag before: touchActive={Ui.TouchControls.TouchActive} {Row()}");
        var pa = Ped(ScreenOf(A)); var pb = Ped(ScreenOf(B));
        ExecuteEvents.Execute(A.gameObject, pa, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(A.gameObject, pb, ExecuteEvents.beginDragHandler);
        ExecuteEvents.Execute(A.gameObject, pb, ExecuteEvents.dragHandler);
        ExecuteEvents.Execute(A.gameObject, pb, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(A.gameObject, pb, ExecuteEvents.endDragHandler);
        yield return Wait(0.2f);
        Debug.Log($"S5PT c drag after A->B (mouse left drag takes 1): {Row()} dragging={DragLayer.Instance.IsDragging}");
        foreach (var s in new[] { A, B, C, D }) s.Clear();

        // ---- d) hover on tap ----
        var bum = BuildingUiManager.Instance;
        var idt = InterDimensionalTransporter.Instance;
        Debug.Log($"S5PT d idt={(idt != null ? idt.name : "NULL")}");
        pc.SetMode(PlayerController.PlayerMode.Combat);
        Vector2 sp = Camera.main.WorldToScreenPoint(idt.transform.position);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = sp });
        yield return Wait(0.4f);
        string hover = $"building={bum.HoveredBuilding?.data?.buildingName} interactable={bum.HoveredInteractable?.name} node={bum.HoveredNode} item={bum.HoveredItem}";
        InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(5, 5) });
        yield return Wait(0.4f);
        Debug.Log($"S5PT d mouse away: building={bum.HoveredBuilding} touchActive={Ui.TouchControls.TouchActive}");
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = 2, phase = UnityEngine.InputSystem.TouchPhase.Began, position = sp, pressure = 1 });
        yield return Wait(0.4f);
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = 2, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = sp });
        yield return Wait(0.4f);
        string tap = $"building={bum.HoveredBuilding?.data?.buildingName} interactable={bum.HoveredInteractable?.name} node={bum.HoveredNode} item={bum.HoveredItem}";
        Debug.Log($"S5PT d touchActive={Ui.TouchControls.TouchActive} hover: {hover}");
        Debug.Log($"S5PT d tap: {tap} same={hover == tap}");
        pc.SetMode(PlayerController.PlayerMode.Building);
        yield return Wait(0.3f);
        Debug.Log($"S5PT d Build mode tap shows nothing: building={bum.HoveredBuilding}");
        pc.SetMode(PlayerController.PlayerMode.Combat);

        // ---- b) panel captures ----
        var main = Camera.main;
        var go = new GameObject("S5Cam");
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

            bum.OpenPanel(idt); yield return Wait(1f);
            Shot("building", r, "BuildingConfigPanel");
            bum.ClosePanel(); yield return Wait(0.5f);

            UiManager.Instance.OpenStore(); yield return Wait(4f);
            Shot("store", r, null, UiManager.Instance.StorePanel);
            Ui.StoreUiScript.Instance.CloseStore(); yield return Wait(1.5f);

            UpgradeManager.Instance.ShowUpgradeSelection(); yield return Wait(1f);
            Shot("upgrade", r, "UpgradeSelectionPanel");
            var up = GameObject.Find("UpgradeSelectionPanel"); if (up != null) up.SetActive(false);
            yield return Wait(0.3f);

            PauseManager.Instance.PauseGame(); yield return Wait(1f);
            Shot("pause", r, "PausePanel_Programmatic");
            UiManager.Instance.OpenStats(); yield return Wait(0.5f);
            Shot("stats", r, null, UiManager.Instance.StatsPanel);
            UiManager.Instance.CloseStats();
            PauseManager.Instance.ResumeGame(); yield return Wait(1f);

            UiManager.Instance.ShowGameOver(); yield return Wait(1f);
            Shot("gameover", r, null, UiManager.Instance.GameOverPanel);
            UiManager.Instance.GameOverPanel.SetActive(false); Time.timeScale = 1f; yield return Wait(0.3f);

            var dso = ScriptableObject.CreateInstance<DialogueSO>();
            dso.dialogues = new[] { new Dialogue { text = "Welcome back, operator. The inter-dimensional transporter is online, so mine some ore, feed the furnace, and sell the bars through the seller to earn enough money for your first upgrade and the next zone.", color = Color.green } };
            DialogueManager.Instance.currentDialogue = dso;
            DialogueManager.Instance.ToggleUi(true); yield return Wait(6f);
            Shot("dialogue", r, "DialoguePanel_Programmatic");
            DialogueManager.Instance.ToggleUi(false); yield return Wait(0.5f);
        }
    }

    // Saves the camera render and logs the smallest Button / InventorySlot rect (reference units) under the panel.
    static void Shot(string panel, int[] r, string findName, GameObject direct = null)
    {
        var root = direct != null ? direct : GameObject.Find(findName);
        cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(r[0], r[1], TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, r[0], r[1]), 0, 0); tex.Apply();
        RenderTexture.active = prev;
        Directory.CreateDirectory("docs/qa/mobile-edition/step5");
        string name = $"{panel}-{r[0]}x{r[1]}.png";
        File.WriteAllBytes("docs/qa/mobile-edition/step5/" + name, tex.EncodeToPNG());
        string min = "no buttons";
        if (root == null) min = "PANEL NOT FOUND";
        else
        {
            float best = float.MaxValue; string who = null;
            var canvasScale = root.GetComponentInParent<Canvas>().rootCanvas.transform.lossyScale;
            var rects = root.GetComponentsInChildren<Selectable>(false).Select(s => (RectTransform)s.transform)
                .Concat(root.GetComponentsInChildren<InventorySlot>(false).Select(s => (RectTransform)s.transform));
            foreach (var t in rects)
            {
                if (!t.gameObject.activeInHierarchy) continue;
                var sz = t.rect.size; var ls = t.lossyScale;
                float w = sz.x * ls.x / canvasScale.x, h = sz.y * ls.y / canvasScale.y;
                float m = Mathf.Min(w, h);
                if (m < best) { best = m; who = $"{t.name} {w:F0}x{h:F0}"; }
            }
            if (who != null) min = $"{best:F0} ({who})";
        }
        Debug.Log($"S5PT shot {name} active={(root != null && root.activeInHierarchy)} smallest={min}");
    }
}
