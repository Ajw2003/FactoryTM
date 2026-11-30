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
