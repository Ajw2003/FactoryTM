using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using Managers;
using Nodes;

/// <summary>Batch play-mode check for issue #9 phone fixes (-executeMethod PhoneFixPlayTest.Begin, with graphics). Never saves the scene.</summary>
[InitializeOnLoad]
public static class PhoneFixPlayTest
{
    static IEnumerator steps;
    static float wakeAt;
    static int wakeFrame;
    static Camera cam;
    static RenderTexture rt;

    static PhoneFixPlayTest()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("pfpt", false)) return;
            steps = Run();
            EditorApplication.update += Tick;
        };
    }

    public static void Begin()
    {
        SessionState.SetBool("pfpt", true);
        EditorSceneManager.OpenScene("Assets/Scenes/RuleTileGym.unity");
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (Time.realtimeSinceStartup < wakeAt || Time.frameCount < wakeFrame) return;
        bool more;
        try { more = steps.MoveNext(); }
        catch (Exception e) { Debug.LogError("PFPT exception: " + e); EditorApplication.Exit(1); return; }
        if (!more) { Debug.Log("PFPT done"); EditorApplication.Exit(0); }
    }

    static object Wait(float s) { wakeAt = Time.realtimeSinceStartup + s; wakeFrame = Time.frameCount + 2; return null; }

    static string Path(Transform t) { string p = t.name; while (t.parent != null) { t = t.parent; p = t.name + "/" + p; } return p; }

    static Rect ScreenRect(RectTransform r)
    {
        var c = new Vector3[4]; r.GetWorldCorners(c);
        var cv = r.GetComponentInParent<Canvas>().rootCanvas;
        Camera uc = cv.renderMode == RenderMode.ScreenSpaceOverlay ? null : cv.worldCamera;
        var a = RectTransformUtility.WorldToScreenPoint(uc, c[0]); var b = RectTransformUtility.WorldToScreenPoint(uc, c[2]);
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }

    static IEnumerator Run()
    {
        yield return Wait(4f);
        var tc = UnityEngine.Object.FindFirstObjectByType<Ui.TouchControls>();
        var pc = PlayerController.Instance;
        if (tc == null || pc == null) { Debug.LogError("PFPT: TouchControls or player missing"); yield break; }
        var safe = tc.transform.Find("SafeArea").gameObject;
        Debug.Log($"PFPT start mode={pc.CurrentMode} buildBarActive={safe.transform.Find("BuildBar").gameObject.activeSelf}");
        Debug.Log($"PFPT fps targetFrameRate={Application.targetFrameRate} vSyncCount={QualitySettings.vSyncCount} isMobilePlatform={Application.isMobilePlatform}");

        var hb = HotbarUI.Instance;
        if (hb == null) Debug.Log("PFPT hotbar: HotbarUI.Instance null");
        else
        {
            var cgs = hb.GetComponentsInParent<CanvasGroup>(true).Select(g => g.name + ":a=" + g.alpha).ToArray();
            Debug.Log($"PFPT hotbar path={Path(hb.transform)} activeInHierarchy={hb.gameObject.activeInHierarchy} slots={hb.slots?.Length} filled={hb.slots?.Count(s => s != null && s.slotFilled)} canvasGroups=[{string.Join(",", cgs)}]");
            var hrt = hb.GetComponent<RectTransform>();
            Debug.Log($"PFPT hotbar rect anchors={hrt.anchorMin}-{hrt.anchorMax} anchoredPos={hrt.anchoredPosition} size={hrt.rect.size} screen={ScreenRect(hrt)} display={Screen.width}x{Screen.height}");
        }

        // Finding 1: dialogue click
        safe.SetActive(true);
        var dm = DialogueManager.Instance;
        for (int i = 0; i < 20 && !(dm != null && dm.IsDialogueActive); i++) yield return Wait(0.5f);
        yield return Wait(6f);
        var box = GameObject.Find("DialoguePanel_Programmatic");
        var es = EventSystem.current;
        Debug.Log($"PFPT dialogue active={dm != null && dm.IsDialogueActive} box={(box != null)} boxActive={(box != null && box.activeInHierarchy)}");
        if (box != null)
        {
            int i0 = dm.currentDialogueIndex;
            string prompt = box.GetComponentsInChildren<TMPro.TMP_Text>().Select(x => x.text).FirstOrDefault(x => x.Contains("CONTINUE") || x.Contains("ACTIVE"));
            var pos = RectTransformUtility.WorldToScreenPoint(null, box.transform.position);
            ExecuteEvents.Execute(box, new PointerEventData(es) { position = pos, button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
            yield return Wait(0.5f);
            Debug.Log($"PFPT dialogue click: line index before={i0} after={dm.currentDialogueIndex} promptBefore='{prompt}' dialogueStillActive={dm.IsDialogueActive}");
        }

        if (hb != null) { var s0 = hb.slots[0]; var s9 = hb.slots[hb.slots.Length - 1]; Debug.Log($"PFPT hotbar slots first={ScreenRect((RectTransform)s0.transform)} last={ScreenRect((RectTransform)s9.transform)} emptyAlpha={s0._image.color.a} dialogueBox={(box != null ? ScreenRect((RectTransform)box.transform).ToString() : "none")}"); }
        foreach (var q in new[] { new Vector2(960, 540), new Vector2(1500, 700), new Vector2(960, 100) })
        {
            var hits = new System.Collections.Generic.List<RaycastResult>();
            es.RaycastAll(new PointerEventData(es) { position = q }, hits);
            Debug.Log($"PFPT raycast at {q}: {string.Join(",", hits.Select(h => Path(h.gameObject.transform)))}");
        }

        // Finding 2: mining
        var node = UnityEngine.Object.FindObjectsByType<ResourceNode>(FindObjectsSortMode.None).FirstOrDefault(n => n.minedItemPrefab != null);
        if (node == null) { Debug.LogError("PFPT: no ResourceNode"); yield break; }
        var item = node.minedItemPrefab.GetComponent<ConveyorItem>()._itemData.specificItemType;
        var bui = BuildingUiManager.Instance;
        pc.SetMode(PlayerController.PlayerMode.Combat); yield return Wait(0.3f);
        pc.transform.position = node.transform.position + new Vector3(6, 0, 0); yield return Wait(0.3f);
        Vector2 sp = Camera.main.WorldToScreenPoint(node.transform.position);
        int c0 = bui.GetResourceCount(item);
        bui.ShowInfoAtTap(sp);
        bool hov = bui.HoveredNode == node;
        bool ok = pc.TryMineHoveredNode();
        Debug.Log($"PFPT mine tap: node={node.name} cell={node.myCell} screenPt={sp} hoveredIsNode={hov} mined={ok} {item} count before={c0} after={bui.GetResourceCount(item)} state={pc.StateMachine.CurrentState.GetType().Name}");

        int u0 = bui.GetResourceCount(item);
        bool far = pc.TryMineNearestNode();
        pc.transform.position = node.transform.position + new Vector3(1.5f, 0, 0); yield return Wait(0.3f);
        bool near = pc.TryMineNearestNode();
        Debug.Log($"PFPT use mine: far(6 tiles) mined={far}; near(1.5 tiles) mined={near}; {item} count before={u0} after={bui.GetResourceCount(item)}");

        // Finding 3, hotbar rect, screenshot
        pc.SetMode(PlayerController.PlayerMode.Building); yield return Wait(0.5f);
        var go = new GameObject("PFCam");
        cam = go.AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.enabled = false; cam.depth = 100;
        foreach (var r in new[] { new[] { 2340, 1080 }, new[] { 1920, 1080 } })
        {
            if (rt != null) rt.Release();
            rt = new RenderTexture(r[0], r[1], 24); cam.targetTexture = rt;
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1;
                foreach (var f in c.GetComponentsInChildren<Ui.SafeAreaFitter>(true))
                { f.enabled = false; f.Apply(new Rect(0, 0, r[0], r[1]), new Vector2(r[0], r[1])); }
            }
            yield return Wait(0.7f);
            var sa = (RectTransform)tc.transform.Find("SafeArea");
            var saR = ScreenRect(sa);
            string[] names = { "MoveStick", "AimStick", "WeaponSlot", "AmmoSlot", "DodgeSlot", "HealSlot", "InteractSlot", "BuildBar/RotateSlot", "BuildBar/RemoveSlot" };
            var rects = names.Select(n => (n, rc: ScreenRect((RectTransform)sa.Find(n)))).ToList();
            bool anyOverlap = false, allInside = true;
            foreach (var (n, rc) in rects)
            {
                Debug.Log($"PFPT rect {r[0]}x{r[1]} {n} {rc}");
                if (rc.xMin < saR.xMin || rc.xMax > saR.xMax || rc.yMin < saR.yMin || rc.yMax > saR.yMax) allInside = false;
            }
            for (int i = 0; i < rects.Count; i++) for (int j = i + 1; j < rects.Count; j++)
                if (rects[i].rc.Overlaps(rects[j].rc)) { anyOverlap = true; Debug.Log($"PFPT OVERLAP {rects[i].n} x {rects[j].n}"); }
            var barR = ScreenRect((RectTransform)sa.Find("BuildBar"));
            float inset = Mathf.Min(saR.xMax - barR.xMax, barR.xMin - saR.xMin, barR.yMin - saR.yMin);
            Debug.Log($"PFPT overlapCheck {r[0]}x{r[1]}: pairwiseOverlap={anyOverlap} allInsideSafeArea={allInside} safeArea={saR} buildBar={barR} buildBarMinInset={inset} buildBarActive={sa.Find("BuildBar").gameObject.activeInHierarchy}");
            var hbr = HotbarUI.Instance != null ? ScreenRect(HotbarUI.Instance.GetComponent<RectTransform>()) : default;
            Debug.Log($"PFPT hotbar {r[0]}x{r[1]} rect={hbr} activeInHierarchy={HotbarUI.Instance != null && HotbarUI.Instance.gameObject.activeInHierarchy}");
            if (r[0] == 2340)
            {
                cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(r[0], r[1], TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, r[0], r[1]), 0, 0); tex.Apply(); RenderTexture.active = prev;
                Directory.CreateDirectory("docs/qa/mobile-edition/phone-fix");
                File.WriteAllBytes("docs/qa/mobile-edition/phone-fix/build-2340x1080.png", tex.EncodeToPNG());
            }
        }
    }
}
