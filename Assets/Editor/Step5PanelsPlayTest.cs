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
        Touchscreen ts = null;
        var mouse = InputSystem.AddDevice<Mouse>();
        yield return Wait(0.5f);

        // ---- d) hover on tap ----
        var bum = BuildingUiManager.Instance;
        var idt = InterDimensionalTransporter.Instance;
        pc.SetMode(PlayerController.PlayerMode.Combat);
        Vector2Int cell = default; bool found = false;
        foreach (var kv in PlacementManager.Instance.GetActiveBuildings()) if (kv.Value != null && kv.Value.GetComponent<InterDimensionalTransporter>() == idt) { cell = kv.Key; found = true; break; }
        Vector3 world = GridManager.Instance.CellToWorldConversion(cell);
        Vector2 sp = Camera.main.WorldToScreenPoint(world);
        Debug.Log($"S5PT d idt cell={cell} inDict={found} world={world} screen={sp} screenSize={Screen.width}x{Screen.height}");
        string Info() => $"building={bum.HoveredBuilding?.name} interactable={bum.HoveredInteractable?.name} node={bum.HoveredNode} item={bum.HoveredItem}";
        InputSystem.QueueStateEvent(mouse, new MouseState { position = sp });
        yield return Wait(0.4f);
        Debug.Log($"S5PT d mouse pointer={PlayerInputController.PointerPosition} touchActive={Ui.TouchControls.TouchActive} hover: {Info()}");
        string hover = Info();
        InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(5, 5) });
        yield return Wait(0.4f);
        Debug.Log($"S5PT d mouse away: {Info()}");
        ts = InputSystem.AddDevice<Touchscreen>();
        yield return Wait(0.3f);
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = 2, phase = UnityEngine.InputSystem.TouchPhase.Began, position = sp, pressure = 1 });
        yield return Wait(0.4f);
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = 2, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = sp });
        yield return Wait(0.4f);
        Debug.Log($"S5PT d tap touchActive={Ui.TouchControls.TouchActive}: {Info()}");
        Debug.Log($"S5PT d same={hover == Info()}");
        bum.ShowInfoAtTap(sp);
        Debug.Log($"S5PT K3 direct tap at {sp}: {Info()}");
        bum.InteractWithHovered();
        Debug.Log($"S5PT K3 interact: HoveredInteractable={bum.HoveredInteractable?.name} panelOpen={bum.IsPanelOpen}");
        bum.ClosePanel();
        pc.SetMode(PlayerController.PlayerMode.Building);
        yield return Wait(0.3f);
        Debug.Log($"S5PT d Build mode tap shows nothing: {Info()}");
        pc.SetMode(PlayerController.PlayerMode.Combat);

        // dialogue box: shown for the captures, logged hidden while a panel is open and visible after
        var dlg = GameObject.Find("DialoguePanel_Programmatic");
        if (dlg != null) { dlg.SetActive(true); dlg.transform.localScale = Vector3.one; }
        string Dlg() { var g = dlg == null ? null : dlg.GetComponent<CanvasGroup>(); return dlg == null ? "no box" : $"active={dlg.activeSelf} alpha={(g == null ? 1 : g.alpha)} raycasts={(g == null || g.blocksRaycasts)}"; }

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

            UiManager.Instance.OpenStore(); yield return Wait(4f);
            Shot("store", r, null, UiManager.Instance.StorePanel);
            Debug.Log("S5PT dlg store open: " + Dlg());
            Ui.StoreUiScript.Instance.CloseStore(); yield return Wait(1.5f);
            Debug.Log("S5PT dlg after store closed: " + Dlg());

            UpgradeManager.Instance.ShowUpgradeSelection(); yield return Wait(1f);
            Shot("upgrade", r, "UpgradeSelectionPanel");
            var up = GameObject.Find("UpgradeSelectionPanel"); if (up != null) up.SetActive(false);
            yield return Wait(0.3f);

            PauseManager.Instance.PauseGame(); yield return Wait(1f);
            Shot("pause", r, "PausePanel_Programmatic");
            typeof(PauseManager).GetMethod("OpenStatsFromPauseMenu", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(PauseManager.Instance, null); // the way the pause button does it
            yield return Wait(0.5f);
            Shot("stats", r, null, UiManager.Instance.StatsPanel);
            Debug.Log("S5PT dlg stats open: " + Dlg());
            UiManager.Instance.CloseStats();
            PauseManager.Instance.ResumeGame(); yield return Wait(1f);
            Debug.Log("S5PT dlg after stats closed: " + Dlg());

            UiManager.Instance.ShowGameOver(); yield return Wait(1f);
            Shot("gameover", r, null, UiManager.Instance.GameOverPanel);
            UiManager.Instance.GameOverPanel.SetActive(false); Time.timeScale = 1f; yield return Wait(0.3f);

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
