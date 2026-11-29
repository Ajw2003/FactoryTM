using System;
using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Buildings;
using Managers;

/// <summary>Batch play-mode check for issue #7 (-executeMethod TouchBuildPlayTest.Begin, with graphics). Drives TouchBuildGesture outputs through
/// PlacementManager's real execution path (batch drops simulated touches). Never saves the scene.</summary>
[InitializeOnLoad]
public static class TouchBuildPlayTest
{
    static IEnumerator steps;
    static float wakeAt;
    static int wakeFrame;

    static TouchBuildPlayTest()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("tbpt", false)) return;
            steps = Run();
            EditorApplication.update += Tick;
        };
    }

    public static void Begin()
    {
        SessionState.SetBool("tbpt", true);
        EditorSceneManager.OpenScene("Assets/Scenes/RuleTileGym.unity");
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (Time.realtimeSinceStartup < wakeAt || Time.frameCount < wakeFrame) return;
        bool more;
        try { more = steps.MoveNext(); }
        catch (Exception e) { Debug.LogError("TBPT exception: " + e); EditorApplication.Exit(1); return; }
        if (!more) { Debug.Log("TBPT done"); EditorApplication.Exit(0); }
    }

    static object Wait(float s) { wakeAt = Time.realtimeSinceStartup + s; wakeFrame = Time.frameCount + 2; return null; }

    static InventoryManager.InventoryItem Item(BuildingData d) => InventoryManager.Instance.items.Find(i => i.data == d);
    static int Stock(BuildingData d) { var i = Item(d); return i == null ? 0 : i.count; }
    static void SetStock(BuildingData d, int n) { if (Item(d) == null) InventoryManager.Instance.AddBuilding(d, n); else Item(d).count = n; }
    static int Built() => PlacementManager.Instance.GetActiveBuildings().Count;

    static IEnumerator Run()
    {
        yield return Wait(3f);
        var pc = PlayerController.Instance;
        var pm = PlacementManager.Instance;
        var conv = Resources.Load<BuildingData>("BuildingData/Conveyor");
        if (pc == null || pm == null || conv == null) { Debug.LogError($"TBPT setup missing pc={pc != null} pm={pm != null} conveyor={conv != null}"); yield break; }

        // Touch becomes the active input (what TouchControls does on a real touchscreen).
        var ts = InputSystem.AddDevice<Touchscreen>();
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Began, position = new Vector2(5, 5), pressure = 1 });
        yield return Wait(0.3f);
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = new Vector2(5, 5), pressure = 0 });
        yield return Wait(0.3f);
        Debug.Log($"TBPT start TouchActive={Ui.TouchControls.TouchActive} mode={pc.CurrentMode}");

        // Hotbar click -> Build
        pc.SetMode(PlayerController.PlayerMode.Combat); yield return Wait(0.3f);
        var slot = HotbarUI.Instance.slots[3].gameObject;
        ExecuteEvents.Execute(slot, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
        yield return Wait(0.3f);
        Debug.Log($"TBPT hotbar click slot 3: CurrentMode={pc.CurrentMode} (was Combat) SelectedSlot={HotbarManager.Instance.SelectedSlot}");

        pm.ChangeSelection(conv);
        var g = pm.Gesture;
        g.Clear();
        var pcell = GridManager.Instance.WorldToCellConversion((Vector2)pc.transform.position);
        Vector2Int C(int dx, int dy) => pcell + new Vector2Int(dx, dy);
        void Tap(Vector2Int c) { g.Press(c, false); g.Release(c); }
        void Line(Vector2Int from, Vector2Int to) { g.Press(from, false); g.Drag(to); g.Release(to); }

        // 1. Lock then place one
        SetStock(conv, 20); int b0 = Built(); int s0 = Stock(conv);
        Tap(C(-2, 2)); yield return Wait(0.2f);
        Debug.Log($"TBPT lock: locked={g.Locked} buildings {b0}->{Built()} stock {s0}->{Stock(conv)}");
        Tap(C(-2, 2)); yield return Wait(0.2f);
        Debug.Log($"TBPT place one: buildings {b0}->{Built()} stock {s0}->{Stock(conv)}");

        // 2. Five-tile line
        b0 = Built(); s0 = Stock(conv);
        Tap(C(-2, 3)); Line(C(-2, 3), C(2, 3)); yield return Wait(0.2f);
        Debug.Log($"TBPT line 5: buildings {b0}->{Built()} (+{Built() - b0}) stock {s0}->{Stock(conv)} (-{s0 - Stock(conv)})");

        // 3. Line longer than stock
        SetStock(conv, 3); b0 = Built(); s0 = Stock(conv);
        Tap(C(-2, 1)); Line(C(-2, 1), C(2, 1)); yield return Wait(0.2f);
        Debug.Log($"TBPT line capped: stock was 3, dragged 5 tiles: buildings +{Built() - b0} stock {s0}->{Stock(conv)}");

        // 3b. Facing of dragged lines
        var dirF = typeof(Placeables.ConveyorLogic).GetField("direction", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var rotF = typeof(PlacementManager).GetField("rotationIndex", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        SetStock(conv, 20);
        foreach (var (name, from, to) in new[] { ("right", C(-2, -2), C(1, -2)), ("up", C(3, -3), C(3, 0)) })
        {
            int r0 = (int)rotF.GetValue(pm);
            Tap(from); Line(from, to); yield return Wait(0.2f);
            string f = "";
            for (int i = 0; i < 4; i++)
            {
                var step = name == "right" ? new Vector2Int(i, 0) : new Vector2Int(0, i);
                pm.GetActiveBuildings().TryGetValue(from + step, out var go);
                var cl = go != null ? go.GetComponent<Placeables.ConveyorLogic>() : null;
                f += cl != null ? ((Vector2Int)dirF.GetValue(cl)).ToString() : "none";
            }
            Debug.Log($"TBPT facing {name}: {f} rotationIndex {r0}->{(int)rotF.GetValue(pm)}");
        }

        // 4. Remove button path (PlacementManager.RemoveLocked, what the Remove on-screen button triggers) on a placed tile
        SetStock(conv, 5); Tap(C(0, 3)); b0 = Built(); s0 = Stock(conv);
        bool had = pm.GetActiveBuildings().ContainsKey(C(0, 3));
        pm.RemoveLocked(); yield return Wait(0.3f);
        Debug.Log($"TBPT remove: locked={g.Locked} buildingThere={had} buildings {b0}->{Built()} stock {s0}->{Stock(conv)} stillThere={pm.GetActiveBuildings().ContainsKey(C(0, 3))}");
    }
}
