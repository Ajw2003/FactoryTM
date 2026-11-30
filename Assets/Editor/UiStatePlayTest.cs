using System;
using System.Collections;
using Managers;
using Ui;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Batch play-mode check for issue #11 (-executeMethod UiStatePlayTest.Begin, with graphics). Never saves the scene.</summary>
[InitializeOnLoad]
public static class UiStatePlayTest
{
    static IEnumerator steps;
    static float wakeAt;
    static int wakeFrame;
    static int fails;
    static readonly string[] Combat = { "MoveStick", "AimStick", "WeaponSlot", "AmmoSlot", "HealSlot", "DodgeSlot", "InteractSlot" };
    static readonly string[] BuildShown = { "MoveStick", "WeaponSlot", "InteractSlot", "BuildBar" };
    static readonly string[] All = { "MoveStick", "AimStick", "WeaponSlot", "AmmoSlot", "HealSlot", "DodgeSlot", "InteractSlot", "BuildBar" };

    static UiStatePlayTest()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("uspt", false)) return;
            steps = Run();
            EditorApplication.update += Tick;
        };
    }

    public static void Begin()
    {
        SessionState.SetBool("uspt", true);
        EditorSceneManager.OpenScene("Assets/Scenes/RuleTileGym.unity");
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (Time.realtimeSinceStartup < wakeAt || Time.frameCount < wakeFrame) return;
        bool more;
        try { more = steps.MoveNext(); }
        catch (Exception e) { Debug.LogError("USPT exception: " + e); EditorApplication.Exit(1); return; }
        if (!more) { Debug.Log("USPT done fails=" + fails); EditorApplication.Exit(fails == 0 ? 0 : 1); }
    }

    static object Wait(float s) { wakeAt = Time.realtimeSinceStartup + s; wakeFrame = Time.frameCount + 2; return null; }

    static void Check(string what, bool ok) { if (!ok) fails++; Debug.Log($"USPT {(ok ? "PASS" : "FAIL")} {what} [open: {UiState.OpenList()}]"); }

    static Transform safe;
    static bool Shown(string n) => safe.Find(n).gameObject.activeSelf;
    static bool Exactly(string[] shown)
    {
        foreach (var n in All) if (Shown(n) != Array.IndexOf(shown, n) >= 0) return false;
        return true;
    }

    static IEnumerator Run()
    {
        yield return Wait(3f);
        var tc = UnityEngine.Object.FindFirstObjectByType<TouchControls>();
        if (tc == null) { Debug.LogError("USPT FAIL no TouchControls"); fails++; yield break; }
        safe = tc.transform.Find("SafeArea");
        var pc = PlayerController.Instance;
        var none = new string[0];

        // The gym opens the tutorial's objectives box at start; close it so the per-mode sets can be seen.
        var objective = DialogueManager.Instance.currentDialogue;
        DialogueManager.Instance.ToggleUi(false); yield return Wait(0.3f);

        pc.SetMode(PlayerController.PlayerMode.Combat); yield return Wait(0.3f);
        Check("Combat, no panel: move, aim, WEAPON, AMMO, HEAL, DODGE, USE shown; Rotate/Remove bar hidden", Exactly(Combat));
        pc.SetMode(PlayerController.PlayerMode.Building); yield return Wait(0.3f);
        Check("Build, no panel: move, WEAPON, USE, Rotate/Remove bar shown; aim, AMMO, HEAL, DODGE hidden", Exactly(BuildShown));

        var building = UnityEngine.Object.FindFirstObjectByType<Placeables.BuildingLogic>();
        foreach (var mode in new[] { PlayerController.PlayerMode.Combat, PlayerController.PlayerMode.Building })
        {
            pc.SetMode(mode); yield return Wait(0.2f);
            // each entry: name, open, close
            var panels = new (string, Action, Action)[]
            {
                ("Store", () => UiManager.Instance.OpenStore(), () => StoreUiScript.Instance.CloseStore()),
                ("Stats", () => UiManager.Instance.OpenStats(), () => UiManager.Instance.CloseStats()),
                ("Upgrades", () => UpgradeManager.Instance.ShowUpgradeSelection(), null),
                ("Pause", () => PauseManager.Instance.PauseGame(), () => PauseManager.Instance.ResumeGame()),
                ("GameOver", () => UiManager.Instance.ShowGameOver(), () => { UiManager.Instance.GameOverPanel.SetActive(false); UiState.SetPanel("GameOver", false); Time.timeScale = 1f; }),
                ("Dialogue", () => DialogueManager.Instance.ToggleUi(true), () => DialogueManager.Instance.ToggleUi(false)),
                ("Building", () => { if (building != null) BuildingUiManager.Instance.OpenPanel(building); }, () => BuildingUiManager.Instance.ClosePanel()),
            };
            foreach (var (name, open, close) in panels)
            {
                if (name == "Building" && building == null) { Debug.Log("USPT SKIP Building panel: no BuildingLogic in the scene"); continue; }
                open(); yield return Wait(1f);
                Check($"{mode}: {name} open -> UiState says open={UiState.AnyPanelOpen}, every touch control inactive", UiState.AnyPanelOpen && Exactly(none));
                if (name == "Upgrades") { var g = GameObject.Find("UpgradeSelectionPanel"); if (g != null) g.SetActive(false); UiState.SetPanel("Upgrades", false); }
                else close?.Invoke();
                yield return Wait(1.5f);
                Check($"{mode}: {name} closed -> controls back for the mode", !UiState.AnyPanelOpen && Exactly(mode == PlayerController.PlayerMode.Combat ? Combat : BuildShown));
            }
        }

        // Objectives box (owner, 2026-11-29): top middle, and the touch controls stay up beside it.
        if (objective == null) { Debug.Log("USPT FAIL no tutorial objective was shown at start"); fails++; }
        else
        {
            pc.SetMode(PlayerController.PlayerMode.Combat); yield return Wait(0.2f);
            DialogueManager.Instance.DisplayTutorialObjective(UnityEngine.Object.Instantiate(objective), "TEST OBJECTIVE"); // a copy counts as a new objective
            yield return Wait(1f);
            var box = (GameObject)typeof(DialogueManager).GetField("dialogueBox", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(DialogueManager.Instance);
            var rt = box.GetComponent<RectTransform>();
            Check($"objectives box shown top middle (active={box.activeInHierarchy}, anchor={rt.anchorMin}, pivot={rt.pivot})", box.activeInHierarchy && rt.anchorMin == new Vector2(0.5f, 1f) && rt.pivot == new Vector2(0.5f, 1f));
            Check("objectives box shown -> UiState has no panel open and the Combat controls stay up", !UiState.AnyPanelOpen && Exactly(Combat));
            DialogueManager.Instance.ToggleUi(false); yield return Wait(0.3f);
        }

        // Hotbar: empty slots hidden, filled shown.
        var hb = HotbarUI.Instance;
        int hidden = 0, shown = 0, filled = 0;
        for (int i = 0; i < hb.slots.Length; i++)
        {
            float a = hb.slots[i].GetComponent<CanvasGroup>().alpha;
            if (hb.slots[i].slotFilled) { filled++; if (a == 1f) shown++; } else if (a == 0f) hidden++;
        }
        Check($"hotbar: {hidden} empty slots hidden of {hb.slots.Length - filled} empty; {shown} filled shown of {filled}", hidden == hb.slots.Length - filled && shown == filled);
    }
}
