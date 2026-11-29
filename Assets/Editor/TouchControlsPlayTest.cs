using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Weapons;
using UnityEngine.EventSystems;
using Code.Scripts.EventSystems;
using Code.Scripts.Interfaces.EventTypes;
using UnityEngine.InputSystem.Controls;

/// <summary>Batch play-mode check for issue #6 (-executeMethod TouchControlsPlayTest.Begin, with graphics). Never saves the scene.
/// Entering play mode reloads the domain, so the run flag lives in SessionState and this class is InitializeOnLoad.</summary>
[InitializeOnLoad]
public static class TouchControlsPlayTest
{
    static IEnumerator steps;
    static float wakeAt;
    static int wakeFrame;
    static Camera cam;
    static RenderTexture rt;
    static Touchscreen ts;
    static Ui.TouchControls tc;

    static TouchControlsPlayTest()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("tcpt", false)) return;
            steps = Run();
            EditorApplication.update += Tick;
        };
    }

    public static void Begin()
    {
        SessionState.SetBool("tcpt", true);
        EditorSceneManager.OpenScene("Assets/Scenes/RuleTileGym.unity");
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (Time.realtimeSinceStartup < wakeAt || Time.frameCount < wakeFrame) return;
        bool more;
        try { more = steps.MoveNext(); }
        catch (Exception e) { Debug.LogError("TCPT exception: " + e); EditorApplication.Exit(1); return; }
        if (!more) { Debug.Log("TCPT done"); EditorApplication.Exit(0); }
    }

    static object Wait(float s) { wakeAt = Time.realtimeSinceStartup + s; wakeFrame = Time.frameCount + 2; return null; }

    static Vector2 ScreenOf(string path) => RectTransformUtility.WorldToScreenPoint(null, tc.transform.Find("SafeArea/" + path).position);

    static void Touch(int id, UnityEngine.InputSystem.TouchPhase ph, Vector2 p) =>
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = id, phase = ph, position = p, pressure = 1 });

    static int storeEv, dodgeEv, healEv;
    static Gamepad pad;

    static void Pad(Vector2 l, Vector2 r, GamepadButton? b = null)
    {
        var st = new GamepadState { leftStick = l, rightStick = r };
        if (b.HasValue) st = st.WithButton(b.Value);
        InputSystem.QueueStateEvent(pad, st);
    }

    static IEnumerator Run()
    {
        yield return Wait(3f);
        tc = UnityEngine.Object.FindFirstObjectByType<Ui.TouchControls>();
        if (tc == null) { Debug.LogError("TCPT: TouchControls instance not found after scene load"); yield break; }
        var safe = tc.transform.Find("SafeArea").gameObject;
        Debug.Log($"TCPT start screen={Screen.width}x{Screen.height} visibleAtStart(no touchscreen)={safe.activeSelf}");
        var pc = PlayerController.Instance;
        var w = UnityEngine.Object.FindFirstObjectByType<PlayerWeapon>();
        var f = typeof(BaseWeapon).GetField("roundsLeft", BindingFlags.NonPublic | BindingFlags.Instance);
        var wt = typeof(BaseWeapon).GetField("weaponType", BindingFlags.NonPublic | BindingFlags.Instance);
        var em = EventManager.Instance;
        em.Subscribe(w, (PlayerOpenStoreEvent e) => storeEv++);
        em.Subscribe(w, (PlayerDodgeEvent e) => dodgeEv++);
        em.Subscribe(w, (PlayerHealEvent e) => healEv++);

        // L1: game response. A plain Gamepad stands in for what the on-screen controls feed; no UI involved.
        pad = InputSystem.AddDevice<Gamepad>();
        yield return Wait(0.5f);
        float x0 = pc.transform.position.x;
        Pad(new Vector2(1, 0), Vector2.zero); yield return Wait(0.5f);
        Debug.Log($"TCPT L1 move: x before={x0:F3} after={pc.transform.position.x:F3}");
        Pad(Vector2.zero, Vector2.zero); yield return Wait(0.3f);

        int r0 = (int)f.GetValue(w);
        Pad(Vector2.zero, new Vector2(0, 1)); yield return Wait(0.25f);
        Debug.Log($"TCPT L1 aim mid: AimStick={PlayerInputController.AimStick} padRight={pad.rightStick.ReadValue()}"); yield return Wait(0.25f);
        Debug.Log($"TCPT L1 aim: weaponType={wt.GetValue(w)} mode={pc.CurrentMode} AimStick={PlayerInputController.AimStick} rounds before={r0} after={(int)f.GetValue(w)}");
        Pad(Vector2.zero, Vector2.zero); yield return Wait(0.3f);

        int r1 = (int)f.GetValue(w); int res0 = pc.AmmoReserve;
        Pad(Vector2.zero, Vector2.zero, GamepadButton.East); yield return Wait(0.1f);
        Pad(Vector2.zero, Vector2.zero); yield return Wait(2.5f);
        Debug.Log($"TCPT L1 reload: rounds before={r1} after={(int)f.GetValue(w)} reserve {res0}->{pc.AmmoReserve}");

        float st0 = pc.currentStamina;
        Pad(Vector2.zero, Vector2.zero, GamepadButton.South); yield return Wait(0.1f);
        Pad(Vector2.zero, Vector2.zero); yield return Wait(0.3f);
        Debug.Log($"TCPT L1 dodge: PlayerDodgeEvents={dodgeEv} canDodgeRoll={pc.CanDodgeRoll} isDodging={pc.IsDodging()} stamina {st0:F1}->{pc.currentStamina:F1}");
        yield return Wait(1.5f);

        Debug.Log($"TCPT L1 heal setup: health before damage={pc.Health}/{pc.MaxHealth} alive={pc.IsAlive}");
        pc.TakeDamage(1); pc.GrantHealthPacks(1); yield return Wait(0.2f);
        Debug.Log($"TCPT L1 heal setup: health after damage={pc.Health} alive={pc.IsAlive}");
        int h0 = pc.Health; int packs0 = pc.HealthPacksCount;
        Pad(Vector2.zero, Vector2.zero, GamepadButton.West); yield return Wait(0.1f);
        Pad(Vector2.zero, Vector2.zero); yield return Wait(0.5f);
        Debug.Log($"TCPT L1 heal: PlayerHealEvents={healEv} health {h0}->{pc.Health} packs {packs0}->{pc.HealthPacksCount}");

        Pad(Vector2.zero, Vector2.zero, GamepadButton.North); yield return Wait(0.1f);
        Pad(Vector2.zero, Vector2.zero); yield return Wait(0.3f);
        Debug.Log($"TCPT L1 interact: PlayerOpenStoreEvents={storeEv}");
        InputSystem.RemoveDevice(pad);
        yield return Wait(0.3f);

        // L2: component wiring with ExecuteEvents, no raycast. Real screen size.
        safe.SetActive(true);
        pc.SetMode(PlayerController.PlayerMode.Combat);
        yield return Wait(0.5f);
        var knob = tc.transform.Find("SafeArea/MoveStick/Knob");
        Vector2 k = RectTransformUtility.WorldToScreenPoint(null, knob.position);
        var es = EventSystem.current;
        PointerEventData Ped(Vector2 p) => new PointerEventData(es) { position = p, pressPosition = k, button = PointerEventData.InputButton.Left };
        x0 = pc.transform.position.x;
        ExecuteEvents.Execute(knob.gameObject, Ped(k), ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(knob.gameObject, Ped(k + new Vector2(100, 0)), ExecuteEvents.beginDragHandler);
        ExecuteEvents.Execute(knob.gameObject, Ped(k + new Vector2(100, 0)), ExecuteEvents.dragHandler);
        yield return Wait(0.5f);
        string pads = ""; foreach (var g in Gamepad.all) pads += g.leftStick.ReadValue() + " ";
        Debug.Log($"TCPT L2 stick: knob screen={k} es={(es != null)} gamepad leftStick values={pads}player x before={x0:F3} after={pc.transform.position.x:F3}");
        ExecuteEvents.Execute(knob.gameObject, Ped(k + new Vector2(100, 0)), ExecuteEvents.endDragHandler);
        ExecuteEvents.Execute(knob.gameObject, Ped(k + new Vector2(100, 0)), ExecuteEvents.pointerUpHandler);
        yield return Wait(0.3f);

        pc.SetMode(PlayerController.PlayerMode.Building); yield return Wait(0.3f);
        var slot = tc.transform.Find("SafeArea/WeaponSlot").gameObject;
        ExecuteEvents.Execute(slot, Ped(RectTransformUtility.WorldToScreenPoint(null, slot.transform.position)), ExecuteEvents.pointerClickHandler);
        yield return Wait(0.3f);
        Debug.Log($"TCPT L2 weaponSlot: CurrentMode after click={pc.CurrentMode} (was Building)");

        // L3: visibility
        var mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
        var ts = InputSystem.AddDevice<Touchscreen>();
        Debug.Log($"TCPT L3 before={safe.activeSelf}");
        InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(300, 300) });
        yield return Wait(0.5f);
        Debug.Log($"TCPT L3 after mouse event visible={safe.activeSelf}");
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Began, position = new Vector2(100, 100), pressure = 1 });
        yield return Wait(0.5f);
        Debug.Log($"TCPT L3 after touch event visible={safe.activeSelf}");

        // L4: hit-testing in real screen coordinates, then queued touches.
        safe.SetActive(true);
        pc.SetMode(PlayerController.PlayerMode.Combat);
        yield return Wait(0.5f);
        string[] names = { "MoveStick/Knob", "AimStick/Knob", "WeaponSlot", "AmmoSlot", "DodgeSlot", "HealSlot", "InteractSlot" };
        foreach (var n in names)
        {
            var rt2 = (RectTransform)tc.transform.Find("SafeArea/" + n);
            Vector2 c = RectTransformUtility.WorldToScreenPoint(null, rt2.TransformPoint(rt2.rect.center));
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = c }, hits);
            string top = hits.Count > 0 ? hits[0].gameObject.name + "<" + (hits[0].gameObject.transform.parent != null ? hits[0].gameObject.transform.parent.name : "-") : "none";
            Debug.Log($"TCPT L4 hit {n}: centre={c} screen={Screen.width}x{Screen.height} top={top} hits={hits.Count}");
        }
        var mod = EventSystem.current.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        var kn = (RectTransform)tc.transform.Find("SafeArea/MoveStick/Knob");
        Vector2 kc = RectTransformUtility.WorldToScreenPoint(null, kn.TransformPoint(kn.rect.center));
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = new Vector2(100, 100), pressure = 0 }); yield return Wait(0.3f); // end the L3 touch so L4 uses a clean touchscreen
        float xx0 = pc.transform.position.x;
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = 7, phase = UnityEngine.InputSystem.TouchPhase.Began, position = kc, pressure = 1 }); yield return Wait(0.2f);
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = 7, phase = UnityEngine.InputSystem.TouchPhase.Moved, position = kc + new Vector2(60, 0), pressure = 1 }); yield return Wait(0.2f);
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = 7, phase = UnityEngine.InputSystem.TouchPhase.Moved, position = kc + new Vector2(61, 0), pressure = 1 }); yield return Wait(0.3f);
        string pv = ""; foreach (var g in Gamepad.all) pv += g.leftStick.ReadValue() + " ";
        Debug.Log($"TCPT L4 drag mid: gamepad leftStick={pv} player x {xx0:F3}->{pc.transform.position.x:F3} touchActive={ts.touches[0].isInProgress} touchPos={ts.touches[0].position.ReadValue()}");
        if (mod != null)
            Debug.Log($"TCPT L4 uiModule: enabled={mod.enabled} pointerBehavior={mod.pointerBehavior} point.enabled={mod.point?.action?.enabled} point.controls={mod.point?.action?.controls.Count} leftClick.enabled={mod.leftClick?.action?.enabled} editorInputBehavior={InputSystem.settings.editorInputBehaviorInPlayMode} lastRaycastTouch={(mod.GetLastRaycastResult(7).gameObject != null ? mod.GetLastRaycastResult(7).gameObject.name : "none")}");
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = 7, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = kc + new Vector2(61, 0), pressure = 0 }); yield return Wait(0.3f);
        pc.SetMode(PlayerController.PlayerMode.Building); yield return Wait(0.3f);
        var wsr = (RectTransform)tc.transform.Find("SafeArea/WeaponSlot");
        Vector2 wc = RectTransformUtility.WorldToScreenPoint(null, wsr.TransformPoint(wsr.rect.center));
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = 8, phase = UnityEngine.InputSystem.TouchPhase.Began, position = wc, pressure = 1 }); yield return Wait(0.2f);
        InputSystem.QueueStateEvent(ts, new TouchState { touchId = 8, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = wc, pressure = 0 }); yield return Wait(0.5f);
        Debug.Log($"TCPT L4 tap weaponSlot: CurrentMode={pc.CurrentMode} (was Building)");
    }
}
