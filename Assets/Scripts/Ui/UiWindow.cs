namespace Ui
{
    using System;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>The shared terminal window (issue #20): bezel, four screws, title bar, close key, status line, scan lines. Colours, fonts and sizes come from UiTheme.</summary>
    public class UiWindow
    {
        public RectTransform Root, Content;
        public TMP_Text Title, Status;
        public Button Close;
        public Image[] Screws;
        public RawImage ScanLines;

        const float Bezel = 22f, TitleH = 64f, StatusH = 48f, ScrewSize = 19f; // D8: screws about 19 px across at 1080
        static bool warned;
        static Texture2D scanTex;

        static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static Image Box(string name, Transform parent, Color c, bool raycast = false)
        {
            var r = Rect(name, parent); var i = r.gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = raycast; return i;
        }

        static void Stretch(RectTransform r, float l = 0, float b = 0, float rt = 0, float t = 0)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rt, -t);
        }

        static void Anchor(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = anchor; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size;
        }

        /// <summary>Four thin edge images: an outline that leaves the middle empty.</summary>
        static void Outline(Transform parent, Color c, float w)
        {
            var o = Rect("Outline", parent); Stretch(o);
            for (int k = 0; k < 4; k++)
            {
                var e = Box("Edge", o, c); var r = e.rectTransform;
                if (k < 2) { r.anchorMin = new Vector2(0, k); r.anchorMax = new Vector2(1, k); r.pivot = new Vector2(0.5f, k); r.sizeDelta = new Vector2(0, w); }
                else { r.anchorMin = new Vector2(k - 2, 0); r.anchorMax = new Vector2(k - 2, 1); r.pivot = new Vector2(k - 2, 0.5f); r.sizeDelta = new Vector2(w, 0); }
                r.anchoredPosition = Vector2.zero;
            }
        }

        static TMP_Text Label(string name, Transform parent, TextAlignmentOptions align)
        {
            var r = Rect(name, parent); var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.alignment = align; t.enableWordWrapping = false; t.raycastTarget = false; t.overflowMode = TextOverflowModes.Ellipsis;
            return t;
        }

        public static UiWindow Build(Transform parent, string title, bool closable, Action onClose, bool hasStatus)
        {
            var th = UiTheme.Instance; var w = new UiWindow();
            var root = w.Root = Rect("UiWindow", parent); Stretch(root); root.gameObject.AddComponent<UiWindowChrome>();
            var bezel = root.gameObject.AddComponent<Image>(); bezel.color = th.frameColor;
            var hi = Box("Highlight", root, Color.Lerp(th.frameColor, Color.white, 0.3f));
            Anchor(hi.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(-4, 3)); hi.rectTransform.anchorMin = new Vector2(0, 1); hi.rectTransform.anchorMax = new Vector2(1, 1);

            var screen = Box("Screen", root, th.background); Stretch(screen.rectTransform, Bezel, Bezel, Bezel, Bezel);

            // content first, so the scan lines (added last) draw over it
            w.Content = Rect("Content", screen.transform); w.Content.gameObject.AddComponent<UiWindowContent>();
            Stretch(w.Content, 0, hasStatus ? StatusH : 0, 0, TitleH + 2);

            var bar = Box("TitleBar", screen.transform, Color.Lerp(th.background, th.textAmber, 0.06f));
            Anchor(bar.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, TitleH));
            bar.rectTransform.anchorMin = new Vector2(0, 1); bar.rectTransform.anchorMax = new Vector2(1, 1);
            var rule = Box("TitleRule", bar.transform, th.detailAmber);
            Anchor(rule.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 2));
            rule.rectTransform.anchorMin = new Vector2(0, 0); rule.rectTransform.anchorMax = new Vector2(1, 0);
            w.Title = Label("Title", bar.transform, TextAlignmentOptions.MidlineLeft);
            Stretch(w.Title.rectTransform, 16, 0, closable ? th.closeButtonSize + 16 : 16, 0);
            w.Title.text = title; HudTheme.Heading(w.Title);

            if (closable)
            {
                var cb = Box("CloseBtn", bar.transform, new Color(0, 0, 0, 0), true);
                Anchor(cb.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-4, 0), new Vector2(th.closeButtonSize, th.closeButtonSize));
                Outline(cb.transform, th.textAmber, 3);
                var x = Label("X", cb.transform, TextAlignmentOptions.Center); Stretch(x.rectTransform); x.text = "X"; HudTheme.Heading(x);
                w.Close = cb.gameObject.AddComponent<Button>(); w.Close.targetGraphic = cb;
                cb.gameObject.AddComponent<PressTint>();
                if (onClose != null) w.Close.onClick.AddListener(() => onClose());
            }

            if (hasStatus)
            {
                var sr = Box("StatusRule", screen.transform, th.detailAmber);
                Anchor(sr.rectTransform, new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(0, StatusH), new Vector2(0, 2));
                sr.rectTransform.anchorMin = new Vector2(0, 0); sr.rectTransform.anchorMax = new Vector2(1, 0); sr.rectTransform.pivot = new Vector2(0.5f, 0);
                w.Status = Label("Status", screen.transform, TextAlignmentOptions.MidlineLeft);
                w.Status.rectTransform.anchorMin = Vector2.zero; w.Status.rectTransform.anchorMax = new Vector2(1, 0);
                w.Status.rectTransform.pivot = new Vector2(0.5f, 0); w.Status.rectTransform.offsetMin = new Vector2(16, 0); w.Status.rectTransform.offsetMax = new Vector2(-16, StatusH);
                HudTheme.Text(w.Status, th.detailAmber);
            }

            w.ScanLines = Scan(screen.transform);

            // screws last in the bezel, over the frame
            var sprite = th.screwSprite;
            if (sprite == null && !warned) { warned = true; Debug.LogWarning("UiWindow: UiTheme.screwSprite is empty, screws are squares"); }
            w.Screws = new Image[4];
            for (int k = 0; k < 4; k++)
            {
                var s = Box("Screw", root, Color.Lerp(th.frameColor, Color.black, 0.65f)); s.sprite = sprite;
                var c = new Vector2(k % 2, k / 2);
                Anchor(s.rectTransform, c, new Vector2(0.5f, 0.5f), new Vector2((c.x == 0 ? 1 : -1) * Bezel / 2, (c.y == 0 ? 1 : -1) * Bezel / 2), new Vector2(ScrewSize, ScrewSize));
                var slot = Box("Slot", s.transform, Color.Lerp(th.frameColor, Color.white, 0.4f));
                Anchor(slot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ScrewSize * 0.6f, 2));
                w.Screws[k] = s;
            }
            return w;
        }

        static RawImage Scan(Transform parent)
        {
            if (scanTex == null)
            {
                scanTex = new Texture2D(1, 3, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
                scanTex.SetPixels(new[] { new Color(0, 0, 0, 0.18f), Color.clear, Color.clear }); scanTex.Apply();
            }
            var r = Rect("ScanLines", parent); Stretch(r);
            var raw = r.gameObject.AddComponent<RawImage>(); raw.texture = scanTex; raw.raycastTarget = false;
            r.gameObject.AddComponent<ScanTiler>();
            return raw;
        }

    }

    /// <summary>One dark line per theme scan-line pitch: scales the tiled texture to the rect height.</summary>
    [RequireComponent(typeof(RawImage))]
    public class ScanTiler : UnityEngine.EventSystems.UIBehaviour
    {
        protected override void OnRectTransformDimensionsChange() => Fit();
        protected override void OnEnable() => Fit();
        void Fit()
        {
            var raw = GetComponent<RawImage>(); if (raw == null) return;
            raw.uvRect = new Rect(0, 0, 1, ((RectTransform)transform).rect.height / UiTheme.Instance.scanLinePitch);
        }
    }

    /// <summary>Marks a window root: HudTheme.Panel leaves everything under it alone, except what sits inside a UiWindowContent.</summary>
    public class UiWindowChrome : MonoBehaviour { }
    public class UiWindowContent : MonoBehaviour { }

    /// <summary>An outlined terminal key; SetSelected fills it with the cursor.</summary>
    public static class UiKey
    {
        /// <summary>True if t is window chrome or a key (not a panel's own content): HudTheme.Panel must skip it.</summary>
        public static bool IsChrome(Transform t)
        {
            for (; t != null; t = t.parent)
            {
                if (t.GetComponent<UiKeyState>() != null || t.GetComponent<UiWindowChrome>() != null || t.GetComponent<SafetyPlateMarker>() != null) return true;
                if (t.GetComponent<UiWindowContent>() != null) return false;
            }
            return false;
        }

        public static Button Build(Transform parent, string label, Action onClick)
        {
            var th = UiTheme.Instance;
            var go = new GameObject("Key", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>(); img.color = Color.clear;
            var le = go.GetComponent<LayoutElement>(); le.minHeight = th.closeButtonSize;
            ((RectTransform)go.transform).sizeDelta = new Vector2(0, th.closeButtonSize);
            var b = go.GetComponent<Button>(); b.targetGraphic = img; b.transition = Selectable.Transition.None;
            if (onClick != null) b.onClick.AddListener(() => onClick());
            var edges = new GameObject("Outline", typeof(RectTransform)); edges.transform.SetParent(go.transform, false);
            var k = go.AddComponent<UiKeyState>(); k.label = label;
            k.edges = edges.transform;
            var r = (RectTransform)edges.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            for (int i = 0; i < 4; i++)
            {
                var e = new GameObject("Edge", typeof(RectTransform), typeof(Image)); e.transform.SetParent(edges.transform, false);
                var im = e.GetComponent<Image>(); im.color = th.textAmber; im.raycastTarget = false; var rt = (RectTransform)e.transform;
                if (i < 2) { rt.anchorMin = new Vector2(0, i); rt.anchorMax = new Vector2(1, i); rt.pivot = new Vector2(0.5f, i); rt.sizeDelta = new Vector2(0, 3); }
                else { rt.anchorMin = new Vector2(i - 2, 0); rt.anchorMax = new Vector2(i - 2, 1); rt.pivot = new Vector2(i - 2, 0.5f); rt.sizeDelta = new Vector2(3, 0); }
                rt.anchoredPosition = Vector2.zero;
            }
            var tr = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)); tr.transform.SetParent(go.transform, false);
            var t = tr.GetComponent<TextMeshProUGUI>(); t.alignment = TextAlignmentOptions.MidlineLeft; t.enableWordWrapping = false; t.raycastTarget = false;
            var lr = (RectTransform)tr.transform; lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one; lr.offsetMin = new Vector2(16, 0); lr.offsetMax = new Vector2(-16, 0);
            k.text = t;
            go.AddComponent<PressTint>();
            k.Apply(false);
            return b;
        }

        public static void SetSelected(this Button key, bool selected) => key.GetComponent<UiKeyState>().Apply(selected);
    }

    public class UiKeyState : MonoBehaviour
    {
        public string label; public TMP_Text text; public Transform edges;

        public void Apply(bool selected)
        {
            var img = GetComponent<Image>();
            img.color = selected ? UiTheme.Instance.textAmber : Color.clear;
            text.text = (selected ? "> " : "  ") + label;
            HudTheme.Text(text, selected ? UiTheme.Instance.background : UiTheme.Instance.textAmber);
        }
    }
}
