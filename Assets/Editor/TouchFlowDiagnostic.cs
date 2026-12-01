using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Buildings;
using Managers;

/// <summary>Throwaway diagnostic (-executeMethod TouchFlowDiagnostic.Begin, with graphics): what blocks a world tap in Build mode, and what the pinch reads with both sticks held.</summary>
[InitializeOnLoad]
public static class TouchFlowDiagnostic
{
    static IEnumerator steps; static float wakeAt; static int wakeFrame;

    static TouchFlowDiagnostic()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("tfd", false)) return;
            steps = Run(); EditorApplication.update += Tick;
        };
    }

    public static void Begin() { SessionState.SetBool("tfd", true); EditorSceneManager.OpenScene("Assets/Scenes/RuleTileGym.unity"); EditorApplication.isPlaying = true; }

    static void Tick()
    {
        if (Time.realtimeSinceStartup < wakeAt || Time.frameCount < wakeFrame) return;
        bool more;
        try { more = steps.MoveNext(); } catch (Exception e) { Debug.LogError("TFD exception: " + e); EditorApplication.Exit(1); return; }
        if (!more) { Debug.Log("TFD done"); EditorApplication.Exit(0); }
    }

    static object Wait(float s) { wakeAt = Time.realtimeSinceStartup + s; wakeFrame = Time.frameCount + 2; return null; }

    static IEnumerator Run()
    {
        yield return Wait(4f);
        var pc = PlayerController.Instance; var pm = PlacementManager.Instance;
        Debug.Log($"TFD screen={Screen.width}x{Screen.height} pc={pc != null} pm={pm != null} cam={Camera.main?.orthographicSize}");
        var ts = InputSystem.AddDevice<Touchscreen>();
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Began, position = new Vector2(5, 5), pressure = 1 });
        yield return Wait(0.3f);
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = new Vector2(5, 5), pressure = 0 });
        yield return Wait(0.3f);
        Debug.Log($"TFD TouchActive={Ui.TouchControls.TouchActive} mode={pc.CurrentMode} tutorial state present={TutorialManager.HasInstance}");

        // Which hotbar slots hold a building right now (tutorial start)?
        var hb = HotbarManager.Instance; string slots = "";
        for (int i = 0; i < HotbarUI.Instance.slots.Length; i++) slots += $"[{i}:{hb.GetBuildingInSlot(i)?.name ?? "-"}]";
        Debug.Log("TFD hotbar " + slots);

        // Give a conveyor, put it on the hotbar, tap it like the player does.
        var conv = Resources.Load<BuildingData>("BuildingData/Conveyor");
        InventoryManager.Instance.AddBuilding(conv, 5);
        BuildingUiManager.Instance.ResourcesToHotBar(conv.itemData, 5);
        yield return Wait(0.3f);
        slots = ""; int idx = -1;
        for (int i = 0; i < HotbarUI.Instance.slots.Length; i++) { var b = hb.GetBuildingInSlot(i); slots += $"[{i}:{b?.name ?? "-"}]"; if (b == conv && idx < 0) idx = i; }
        Debug.Log($"TFD hotbar after AddBuilding {slots} conveyorSlot={idx}");
        if (idx >= 0)
        {
            ExecuteEvents.Execute(HotbarUI.Instance.slots[idx].gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
            yield return Wait(0.3f);
            Debug.Log($"TFD after hotbar tap: mode={pc.CurrentMode} selected={hb.GetSelectedBuilding()?.name}");
        }

        // What would a world tap hit? Raycast the EventSystem across the screen.
        var es = EventSystem.current; int blocked = 0, total = 0; var names = new Dictionary<string, int>();
        for (int fx = 1; fx < 10; fx++) for (int fy = 1; fy < 6; fy++)
        {
            var p = new Vector2(Screen.width * fx / 10f, Screen.height * fy / 6f);
            var res = new List<RaycastResult>(); es.RaycastAll(new PointerEventData(es) { position = p }, res);
            total++; if (res.Count > 0) { blocked++; var n = res[0].gameObject.name + " <" + (res[0].gameObject.transform.parent?.name) + ">"; names[n] = names.TryGetValue(n, out var c) ? c + 1 : 1; }
        }
        Debug.Log($"TFD ui-raycast: {blocked}/{total} grid points hit UI");
        foreach (var kv in names) Debug.Log($"TFD   top hit {kv.Key} x{kv.Value}");
        Debug.Log($"TFD state={pc.StateMachine.CurrentState?.GetType().Name} idle={pc.StateMachine.CurrentState == pc.StateMachine.idleState}");

        // Gesture through the real PlacementManager.Update: tap-lock then tap-place at a free cell near the player.
        var g = pm.Gesture; var pcell = GridManager.Instance.WorldToCellConversion((Vector2)pc.transform.position);
        var c1 = pcell + new Vector2Int(-2, 2);
        int b0 = pm.GetActiveBuildings().Count;
        g.Press(c1, false); g.Release(c1); g.Press(c1, false); g.Release(c1);
        Debug.Log($"TFD two taps on one cell: buildings {b0}->{pm.GetActiveBuildings().Count}");
        g.Clear(); b0 = pm.GetActiveBuildings().Count;
        g.Press(c1 + Vector2Int.up, false); g.Release(c1 + Vector2Int.up);
        Debug.Log($"TFD ONE tap on a fresh cell: buildings {b0}->{pm.GetActiveBuildings().Count} (the flow you asked for places 1)");

        // Fix 1: open the store, close it with its own X, and read the player state.
        var sm = pc.StateMachine; sm.ChangeState(sm.storeState); yield return Wait(0.5f);
        Debug.Log($"TFD store open: state={sm.CurrentState?.GetType().Name} storePanelOpen={Ui.UiState.IsOpen("Store")}");
        var store = UnityEngine.Object.FindFirstObjectByType<Ui.StoreUiScript>(FindObjectsInactive.Include);
        var close = store.GetComponentsInChildren<UnityEngine.UI.Button>(true).First(b => b.name == "CloseBtn");
        close.onClick.Invoke(); yield return Wait(0.1f);
        Debug.Log($"TFD store X pressed: state={sm.CurrentState?.GetType().Name} (idle expected at once)");
        yield return Wait(0.8f);
        Debug.Log($"TFD store closed: state={sm.CurrentState?.GetType().Name} storePanelOpen={Ui.UiState.IsOpen("Store")}");

        // Fix 3: build, switch to combat, read the state; then force the stuck cases and see the player freed.
        pc.SetMode(PlayerController.PlayerMode.Building); yield return Wait(0.3f);
        pc.SetMode(PlayerController.PlayerMode.Combat); yield return Wait(0.3f);
        Debug.Log($"TFD build->combat: state={sm.CurrentState?.GetType().Name}");
        sm.ChangeState(sm.buildingUiState); yield return Wait(0.3f);
        Debug.Log($"TFD stuck buildingUiState with no panel: now state={sm.CurrentState?.GetType().Name}");

        // Use opens the IDT menu; its keys open the store and the satellite map.
        var idt = Placeables.InterDimensionalTransporter.Instance;
        Debug.Log($"TFD idt present={idt != null} storeLocked={TutorialManager.Instance.IsStoreLocked()}");
        Code.Scripts.EventSystems.EventManager.Instance.Publish(new Code.Scripts.Interfaces.EventTypes.PlayerOpenStoreEvent()); yield return Wait(0.5f);
        Debug.Log($"TFD Use pressed: state={sm.CurrentState?.GetType().Name} buildingPanelOpen={Ui.UiState.IsOpen("Building")} storeOpen={Ui.UiState.IsOpen("Store")}");
        TutorialManager.Instance.CompleteTutorial(false); yield return Wait(0.3f);
        Debug.Log($"TFD tutorial completed: storeLocked={TutorialManager.Instance.IsStoreLocked()}");
        var keys = UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(b => b.name == "Key").Select(b => b.GetComponentInChildren<TMPro.TMP_Text>()?.text).ToList();
        Debug.Log("TFD visible keys in the IDT menu: " + string.Join(" | ", keys));
        var mapKey = UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(b => b.name == "Key" && b.GetComponentInChildren<TMPro.TMP_Text>()?.text.Contains("SATELLITE") == true);
        if (mapKey != null)
        {
            mapKey.onClick.Invoke(); yield return Wait(0.6f);
            Debug.Log($"TFD has={Ui.StoreUiScript.HasInstance} sameObj={Ui.StoreUiScript.Instance == store} activeTab={typeof(Ui.StoreUiScript).GetField("activeTab", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(store)} instancesInScene={UnityEngine.Object.FindObjectsByType<Ui.StoreUiScript>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length}");
            Debug.Log($"TFD SATELLITE MAP key: state={sm.CurrentState?.GetType().Name} storeOpen={Ui.UiState.IsOpen("Store")} buildingPanelOpen={Ui.UiState.IsOpen("Building")} mapTabShown={store.GetComponentsInChildren<Transform>(true).First(t => t.name == "MapGridPanel").gameObject.activeSelf}");
        }
        sm.ChangeState(sm.idleState); BuildingUiManager.Instance.ClosePanel(); yield return Wait(1f);

        // Full screen: how much of the screen does the main camera draw?
        var cam = Camera.main; var ppc = cam.GetComponent<UnityEngine.Rendering.Universal.PixelPerfectCamera>();
        yield return Wait(0.5f);
        Debug.Log($"TFD camera screen={Screen.width}x{Screen.height} pixelRect={cam.pixelRect} rect={cam.rect} ppc={(ppc != null ? ppc.cropFrame + " ref " + ppc.refResolutionX + "x" + ppc.refResolutionY + " enabled=" + ppc.enabled : "none")}");
    }
}
