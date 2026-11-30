namespace Ui
{
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>Applies UiTheme to the always-on HUD from code (the HUD canvas lives in the uncommittable LevelPrefab, as with HudSafeArea).</summary>
    public static class HudTheme
    {
        /// <summary>Alert colour by role (ledger K3, K9): alarm red for failures, plain amber for everything else.</summary>
        public static Color AlertColor(bool isFailure) => isFailure ? UiTheme.Instance.alarmRed : UiTheme.Instance.textAmber;

        public static void Text(TMP_Text t, Color? color = null)
        {
            if (t == null) return;
            var th = UiTheme.Instance;
            t.color = color ?? th.textAmber;
            if (th.bodyFont != null) t.font = th.bodyFont;
            t.enableAutoSizing = false;
            if (t.fontSize < th.bodySize) t.fontSize = th.bodySize;
        }

        public static void AllText(Transform root, Color? color = null)
        {
            foreach (var t in root.GetComponentsInChildren<TMP_Text>(true)) Text(t, color);
        }

        // ---- Panels and full screens (issue #16) ----
        /// <summary>Edge colour for outlines: the dimmer amber at a given alpha.</summary>
        public static Color Edge(float a = 1f) { var c = UiTheme.Instance.detailAmber; c.a = a; return c; }
        /// <summary>Panel and zone fill: the theme background at a given alpha.</summary>
        public static Color Fill(float a = 1f) { var c = UiTheme.Instance.background; c.a = a; return c; }
        /// <summary>Button fill: plain amber, press colour when hovered or selected, dim amber when off.</summary>
        public static Color Bar(bool lit = false, bool off = false) => off ? UiTheme.Instance.detailAmber : lit ? UiTheme.Instance.pressColor : UiTheme.Instance.textAmber;
        /// <summary>Dark label colour for text sitting on an amber bar.</summary>
        public static Color Ink => UiTheme.Instance.background;

        public static void Heading(TMP_Text t, Color? color = null)
        {
            if (t == null) return;
            var th = UiTheme.Instance;
            t.color = color ?? th.textAmber;
            if (th.headingFont != null) t.font = th.headingFont;
            t.enableAutoSizing = false; t.fontSize = th.headingSize; t.fontStyle = FontStyles.Normal;
        }

        /// <summary>Themes a built panel in place and is safe to call again: background, flat frame outlines, amber button bars with dark labels,
        /// heading and body fonts, 56 px close buttons. Icons (images with a sprite) are left alone. Call it where the panel is built or opened.</summary>
        public static void Panel(Transform root)
        {
            if (root == null) return;
            var th = UiTheme.Instance;
            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                if (UiKey.IsChrome(img.transform)) continue; // shared window and keys keep their own look (issue #20)
                string n = img.name; var btn = img.GetComponent<Button>();
                var o = img.GetComponent<Outline>();
                if (btn != null)
                {
                    img.color = Bar(false, !btn.interactable);
                    if (o != null) o.effectColor = Edge(0.8f);
                    if (img.GetComponent<PressTint>() == null) img.gameObject.AddComponent<PressTint>();
                    foreach (var t in img.GetComponentsInChildren<TMP_Text>(true)) { if (IsHeading(t)) Heading(t, Ink); else Text(t, Ink); }
                    if (n.Contains("Close") || n.Contains("CloseBtn")) { var r = (RectTransform)img.transform; if (!IsStretched(r)) r.sizeDelta = new Vector2(Mathf.Max(r.sizeDelta.x, th.closeButtonSize), Mathf.Max(r.sizeDelta.y, th.closeButtonSize)); }
                    continue;
                }
                if (n.Contains("Vignette")) continue; // near-black texture, nothing green left in it
                if (n.Contains("Scanline")) { img.color = new Color(0, 0, 0, th.scanLineAlpha); continue; }
                if (n.Contains("Grid")) { var c = th.frameColor; c.a = 0.05f; img.color = c; continue; }
                if (n == "Fill") { img.color = Edge(0.45f); if (o != null) o.effectColor = th.frameColor; continue; }
                if (img.sprite != null && img.transform != root && !n.Contains("Panel")) continue; // item and upgrade icons keep their art
                var bg = th.background; if (img.transform != root && img.color.a < 1f) bg.a = Mathf.Max(0.85f, img.color.a); else bg.a = Mathf.Max(img.color.a, 0.95f);
                img.color = bg;
                if (o != null) o.effectColor = th.frameColor;
            }
            foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (t.GetComponentInParent<Button>(true) != null || UiKey.IsChrome(t.transform)) continue;
                if (IsHeading(t)) Heading(t);
                else Text(t, t.name.Contains("Desc") || t.name.Contains("Subtitle") || t.name.Contains("Prompt") || t.name.Contains("Type") ? th.detailAmber : th.textAmber);
                if (t.enableAutoSizing) { t.fontSizeMin = 24; t.fontSizeMax = Mathf.Max(t.fontSizeMax, th.bodySize); }
                t.fontStyle = FontStyles.Normal;
            }
        }

        static bool IsHeading(TMP_Text t) => t.name.Contains("Title") || t.name.Contains("Header_Text") || t.name.Contains("Speaker") || t.text == "X" || t.name.Contains("GameOver");
        static bool IsStretched(RectTransform r) => r.anchorMin != r.anchorMax;

        /// <summary>Touch sticks and buttons: filled amber bars with dark labels (K4); sticks a flat frame disc with an amber knob.</summary>
        public static void Touch(Transform root)
        {
            var th = UiTheme.Instance;
            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                string n = img.name, p = img.transform.parent != null ? img.transform.parent.name : "";
                if (n.EndsWith("Slot"))
                {
                    img.color = th.textAmber;
                    if (img.GetComponent<PressTint>() == null) img.gameObject.AddComponent<PressTint>();
                    foreach (var t in img.GetComponentsInChildren<TMP_Text>(true)) { Text(t, th.background); t.enableWordWrapping = false; }
                }
                else if (n.EndsWith("Stick")) { var c = th.frameColor; c.a = 0.5f; img.color = c; }
                else if (n == "Knob" && p.EndsWith("Stick")) { var c = th.textAmber; c.a = 0.8f; img.color = c; }
            }
        }

        /// <summary>Hotbar slot: themed texts and a plain amber outline (K4).</summary>
        public static void Slot(GameObject slot)
        {
            AllText(slot.transform);
            var o = slot.GetComponent<Outline>() ?? slot.AddComponent<Outline>();
            o.effectColor = UiTheme.Instance.detailAmber; o.effectDistance = new Vector2(2, -2); o.useGraphicAlpha = false;
        }

        public static void Hearts(GameObject heart)
        {
            foreach (var g in heart.GetComponentsInChildren<Graphic>(true))
            {
                if (g is Image im && im.sprite != null) im.sprite = Grey(im.sprite); // a tint cannot turn red art amber, so tint a greyscale copy
                g.color = UiTheme.Instance.textAmber;
            }
        }

        static readonly System.Collections.Generic.Dictionary<Sprite, Sprite> grey = new();
        static Sprite Grey(Sprite s)
        {
            if (grey.TryGetValue(s, out var g)) return g;
            var r = s.rect; var tex = s.texture;
            var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0); Graphics.Blit(tex, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D((int)r.width, (int)r.height, TextureFormat.RGBA32, false) { filterMode = tex.filterMode };
            t.ReadPixels(new Rect(r.x, r.y, r.width, r.height), 0, 0);
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            var px = t.GetPixels();
            for (int i = 0; i < px.Length; i++) { float l = Mathf.Clamp01(px[i].grayscale * 2.2f); px[i] = new Color(l, l, l, px[i].a); }
            t.SetPixels(px); t.Apply();
            return grey[s] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), s.pixelsPerUnit);
        }
    }
}
