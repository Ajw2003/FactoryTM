using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;
using TMPro;
using Ui;

/// <summary>Batch: builds Assets/Resources/prefabs/Ui/TouchControls.prefab (-executeMethod TouchControlsBuilder.Build). Positions are 1920x1080 reference px.</summary>
public static class TouchControlsBuilder
{
    const string Path = "Assets/Resources/prefabs/Ui/TouchControls.prefab";

    public static void Build()
    {
        var root = new GameObject("TouchControls", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(TouchControls));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
        var cs = root.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; cs.matchWidthOrHeight = 0.5f;

        var safe = Rect("SafeArea", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        safe.offsetMin = safe.offsetMax = Vector2.zero;
        safe.gameObject.AddComponent<SafeAreaFitter>();
        var sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        // Left: move stick, weapon + ammo bar above it. Right: aim stick, dodge + heal above it, interact beside it.
        Stick(safe, "MoveStick", new Vector2(0, 0), new Vector2(220, 220), "<Gamepad>/leftStick", sprite);
        Stick(safe, "AimStick", new Vector2(1, 0), new Vector2(-220, 220), "<Gamepad>/rightStick", sprite);
        var weapon = Slot(safe, "WeaponSlot", new Vector2(0, 0), new Vector2(110, 470), "WEAPON", sprite);
        weapon.gameObject.AddComponent<Button>();
        Slot(safe, "AmmoSlot", new Vector2(0, 0), new Vector2(270, 470), "AMMO", sprite).gameObject.AddComponent<OnScreenButton>().controlPath = "<Gamepad>/buttonEast";
        Slot(safe, "DodgeSlot", new Vector2(1, 0), new Vector2(-110, 470), "DODGE", sprite).gameObject.AddComponent<OnScreenButton>().controlPath = "<Gamepad>/buttonSouth";
        Slot(safe, "HealSlot", new Vector2(1, 0), new Vector2(-270, 470), "HEAL", sprite).gameObject.AddComponent<OnScreenButton>().controlPath = "<Gamepad>/buttonWest";
        Slot(safe, "InteractSlot", new Vector2(1, 0), new Vector2(-470, 180), "USE", sprite).gameObject.AddComponent<OnScreenButton>().controlPath = "<Gamepad>/buttonNorth";

        // Build bar (right, above USE and left of Heal; clear of both sticks; Build mode only): Rotate = gamepad right shoulder, Remove = left shoulder (bound in InputSystem_Actions).
        var bar = Rect("BuildBar", safe, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-610, 330), new Vector2(320, 140));
        Slot(bar, "RotateSlot", new Vector2(0, 0.5f), new Vector2(70, 0), "ROTATE", sprite).gameObject.AddComponent<OnScreenButton>().controlPath = "<Gamepad>/rightShoulder";
        Slot(bar, "RemoveSlot", new Vector2(1, 0.5f), new Vector2(-70, 0), "REMOVE", sprite).gameObject.AddComponent<OnScreenButton>().controlPath = "<Gamepad>/leftShoulder";

        var so = new SerializedObject(root.GetComponent<TouchControls>());
        so.FindProperty("buildBar").objectReferenceValue = bar.gameObject;
        so.FindProperty("content").objectReferenceValue = safe.gameObject;
        so.FindProperty("weaponSlot").objectReferenceValue = weapon.GetComponent<Button>();
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(root, Path);
        Object.DestroyImmediate(root);
        Debug.Log("TouchControlsBuilder wrote " + Path);
    }

    static RectTransform Rect(string name, Transform parent, Vector2 amin, Vector2 amax, Vector2 pos, Vector2 size)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = amin; rt.anchorMax = amax; rt.anchoredPosition = pos; rt.sizeDelta = size;
        return rt;
    }

    static Image Img(RectTransform rt, Sprite s, float alpha)
    {
        var i = rt.gameObject.AddComponent<Image>(); i.sprite = s; i.color = new Color(1, 1, 1, alpha);
        return i;
    }

    static void Stick(RectTransform parent, string name, Vector2 anchor, Vector2 pos, string path, Sprite s)
    {
        var bg = Rect(name, parent, anchor, anchor, pos, new Vector2(260, 260));
        Img(bg, s, 0.25f).raycastTarget = false;
        var knob = Rect("Knob", bg, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(150, 150));
        Img(knob, s, 0.6f);
        var st = knob.gameObject.AddComponent<OnScreenStick>();
        st.controlPath = path; st.movementRange = 80;
    }

    static RectTransform Slot(RectTransform parent, string name, Vector2 anchor, Vector2 pos, string label, Sprite s)
    {
        var rt = Rect(name, parent, anchor, anchor, pos, new Vector2(140, 140));
        Img(rt, s, 0.45f);
        var t = Rect("Label", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var tmp = t.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = label; tmp.alignment = TextAlignmentOptions.Center; tmp.fontSize = 28; tmp.raycastTarget = false;
        return rt;
    }
}
