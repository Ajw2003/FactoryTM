namespace Ui
{
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>Marks a safety plate root: HudTheme.Panel leaves everything under it alone (issue #21).</summary>
    public class SafetyPlateMarker : MonoBehaviour { }

    /// <summary>The yellow operating-instructions plate for a machine (issue #21): WARNING band, then one row per rule (tick or cross tag, pictogram, text).</summary>
    public static class SafetyPlate
    {
        public enum Machine { Idt, Furnace, Miner }
        public struct Rule { public bool Do; public string Icon, Text; public Rule(bool d, string i, string t) { Do = d; Icon = i; Text = t; } }

        const float Edge = 10f, BandH = 48f, RowH = 80f, PictoW = 196f, TagSize = 30f, PicScale = 0.75f; // icons are exported at 2x; 0.75 = 1.5x their first size

        // Wording and drawings are the approved ones (docs/plans/src/build_ui_panel_layouts.py LABELS); each line is checked against the code listed there.
        static readonly Rule[] Idt =
        {
            new Rule(true, "fuel", "COAL +20 FUEL. URANIUM +60, AND SALES PAY x2 FOR A WHILE."),
            new Rule(true, "sell", "ANYTHING ELSE SELLS. BELTS FEED IT FROM ANY SIDE."),
            new Rule(false, "nofuel", "NO FUEL: IDT OFFLINE, NOTHING SELLS."),
            new Rule(false, "orefuel", "ONLY COAL AND URANIUM FIT THE FUEL SLOT."),
        };
        static readonly Rule[] Furnace =
        {
            new Rule(true, "back", "FEED THE BACK. PLATES LEAVE BY THE ARROW."),
            new Rule(true, "fuel", "COAL +25 FUEL. URANIUM +75."),
            new Rule(false, "side", "THE SIDES DO NOT TAKE ITEMS."),
            new Rule(false, "nofuel", "NO FUEL: NOTHING COOKS."),
        };
        static readonly Rule[] Miner =
        {
            new Rule(true, "deposit", "BUILD IT ON AN ORE DEPOSIT."),
            new Rule(true, "fuel", "TAKES COAL OR URANIUM AS FUEL."),
            new Rule(false, "offdeposit", "OFF A DEPOSIT IT DOES NOTHING."),
        };

        public static Rule[] Table(Machine m) => m == Machine.Idt ? Idt : m == Machine.Furnace ? Furnace : Miner;
        public static string Name(Machine m) => m == Machine.Idt ? "IDT REACTOR" : m == Machine.Furnace ? "FURNACE" : "MINER";

        static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); return (RectTransform)go.transform;
        }

        static Image Box(string name, Transform parent, Color c)
        {
            var i = Rect(name, parent).gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = false; return i;
        }

        static TMP_Text Text(string name, Transform parent, string s, Color c, TextAlignmentOptions align)
        {
            var th = UiTheme.Instance;
            var t = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            t.font = th.bodyFont; t.fontSize = th.plateTextSize; t.enableAutoSizing = false; t.color = c; t.alignment = align;
            t.enableWordWrapping = true; t.raycastTarget = false; t.text = s;
            return t;
        }

        static void Size(Component c, float minW, float minH, float flexW = 0)
        {
            var le = c.gameObject.AddComponent<LayoutElement>(); le.minWidth = minW; le.minHeight = minH; le.flexibleWidth = flexW;
        }

        static Image Icon(string name, Transform parent, string file, float scale = 0.5f)
        {
            var i = Box(name, parent, Color.white); i.sprite = Resources.Load<Sprite>("UiIcons/" + file); i.preserveAspect = true;
            if (i.sprite == null) Debug.LogError("SafetyPlate: missing icon UiIcons/" + file);
            else i.rectTransform.sizeDelta = i.sprite.rect.size * scale;
            return i;
        }

        public static RectTransform Build(Transform parent, Machine machine)
        {
            var th = UiTheme.Instance;
            var edge = Box("SafetyPlate", parent, th.plateInk); edge.gameObject.AddComponent<SafetyPlateMarker>();
            var root = edge.rectTransform;
            int nRules = Table(machine).Length;
            Size(edge, 0, 2 * Edge + BandH + nRules * (RowH + 2));
            var plate = Box("Plate", root, th.plateYellow); var pr = plate.rectTransform;
            pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one; pr.offsetMin = new Vector2(Edge, Edge); pr.offsetMax = new Vector2(-Edge, -Edge);
            var col = plate.gameObject.AddComponent<VerticalLayoutGroup>();
            col.childControlWidth = col.childControlHeight = true; col.childForceExpandWidth = true; col.childForceExpandHeight = false;

            // hazard-stripe border: four tiled edges over the black base
            var stripe = Resources.Load<Sprite>("UiIcons/stripe");
            for (int k = 0; k < 4; k++)
            {
                var e = Box("Stripe", root, Color.white); e.sprite = stripe; e.type = Image.Type.Tiled; e.pixelsPerUnitMultiplier = 2f; var r = e.rectTransform;
                if (k < 2) { r.anchorMin = new Vector2(0, k); r.anchorMax = new Vector2(1, k); r.pivot = new Vector2(0.5f, k); r.sizeDelta = new Vector2(0, Edge); }
                else { r.anchorMin = new Vector2(k - 2, 0); r.anchorMax = new Vector2(k - 2, 1); r.pivot = new Vector2(k - 2, 0.5f); r.sizeDelta = new Vector2(Edge, 0); }
                r.anchoredPosition = Vector2.zero;
            }

            var band = Box("Band", pr, th.plateInk); Size(band, 0, BandH);
            var bh = band.gameObject.AddComponent<HorizontalLayoutGroup>(); bh.padding = new RectOffset(10, 10, 0, 0); bh.spacing = 10; bh.childAlignment = TextAnchor.MiddleLeft;
            bh.childControlWidth = bh.childControlHeight = true; bh.childForceExpandWidth = false; bh.childForceExpandHeight = false;
            var warn = Icon("BandIcon", band.transform, "warn");
            var bt = Text("BandText", band.transform, "WARNING // " + Name(machine) + " OPERATING INSTRUCTIONS", th.plateYellow, TextAlignmentOptions.MidlineLeft);
            Size(bt, 0, 0, 1); bt.overflowMode = TextOverflowModes.Ellipsis; bt.enableWordWrapping = false;

            int n = 0;
            foreach (var rule in Table(machine))
            {
                if (n++ > 0) { var d = Box("Divider", pr, Color.Lerp(th.plateYellow, th.plateInk, 0.35f)); Size(d, 0, 2); }
                var row = Rect("Row", pr); Size(row, 0, RowH);
                var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.padding = new RectOffset(10, 10, 4, 4); h.spacing = 8; h.childAlignment = TextAnchor.MiddleLeft;
                h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
                var tag = Icon("Tag", row, rule.Do ? "tick" : "cross");
                var tl = tag.gameObject.AddComponent<LayoutElement>(); tl.minWidth = tl.preferredWidth = TagSize; tl.minHeight = tl.preferredHeight = TagSize;
                var slot = Rect("PictoSlot", row); Size(slot, PictoW, 0);
                var pic = Icon("Picto", slot, rule.Icon, PicScale); var rr = pic.rectTransform;
                rr.anchorMin = rr.anchorMax = new Vector2(0, 0.5f); rr.pivot = new Vector2(0, 0.5f); rr.anchoredPosition = Vector2.zero;
                var tx = Text("Text", row, rule.Text, th.plateInk, TextAlignmentOptions.MidlineLeft); Size(tx, 0, 0, 1);
            }
            return root;
        }
    }
}
