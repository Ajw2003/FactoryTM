using Managers;
using Placeables;
using Ui;
using Weapons;
using Nodes;
using EventTypes;
namespace Ui
{
    using Managers;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;
    
    public class StatsUiScript : MonoBehaviour
    {
        private TMP_Text moneyEarnedText;
        private TMP_Text totalKillsText;
        private TMP_Text upgradesPurchasedText;
        private TMP_Text daysSurvivedText;
        private TMP_Text oreMinedText;
    
        private void Awake()
        {
            // The rows go in the window's content (issue #24); a hand-built panel with its own Content still works.
            var window = GetComponentInChildren<UiWindowContent>(true);
            Transform contentTransform = window != null ? window.transform : transform.Find("Content") ?? transform;
            if (window != null)
            {
                var col = window.gameObject.AddComponent<VerticalLayoutGroup>();
                col.padding = new RectOffset(32, 32, 24, 24); col.spacing = 12;
                col.childControlWidth = col.childControlHeight = true; col.childForceExpandWidth = true; col.childForceExpandHeight = false;
            }

            moneyEarnedText = FindOrCreateRow(contentTransform, "MoneyEarned", "MONEY EARNED");
            totalKillsText = FindOrCreateRow(contentTransform, "TotalKills", "TOTAL KILLS");
            upgradesPurchasedText = FindOrCreateRow(contentTransform, "UpgradesPurchased", "UPGRADES");
            daysSurvivedText = FindOrCreateRow(contentTransform, "DaysSurvived", "DAYS SURVIVED");
            oreMinedText = FindOrCreateRow(contentTransform, "OreMined", "ORE MINED");
        }
    
        private void OnEnable()
        {
            RefreshStats();
        }
    
        private void Update()
        {
            RefreshStats();
        }
    
        /// <summary>One row: label, dotted leader, value (the value text is returned).</summary>
        private TMP_Text FindOrCreateRow(Transform parent, string key, string label)
        {
            Transform existing = parent.Find(key + "Text");
            if (existing != null) return existing.GetComponent<TMP_Text>();

            var row = new GameObject(key + "Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            row.GetComponent<LayoutElement>().minHeight = 56;
            var h = row.GetComponent<HorizontalLayoutGroup>();
            h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = true; h.spacing = 8;

            TMP_Text Cell(string n, string t, TextAlignmentOptions al, Color c)
            {
                var go = new GameObject(n, typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(row.transform, false);
                var tmp = go.GetComponent<TextMeshProUGUI>(); tmp.text = t; tmp.alignment = al; tmp.enableWordWrapping = false; tmp.raycastTarget = false;
                HudTheme.Text(tmp, c); return tmp;
            }
            Cell("Label", label, TextAlignmentOptions.MidlineLeft, UiTheme.Instance.detailAmber);
            var leader = Cell("Leader", new string('.', 120), TextAlignmentOptions.MidlineLeft, UiTheme.Instance.detailAmber);
            leader.overflowMode = TextOverflowModes.Truncate;
            var le = leader.gameObject.AddComponent<LayoutElement>(); le.minWidth = 0; le.preferredWidth = 0; le.flexibleWidth = 1;
            var value = Cell(key + "Text", "0", TextAlignmentOptions.MidlineRight, UiTheme.Instance.textAmber);
            value.name = key + "Text";
            return value;
        }
    
        public void RefreshStats()
        {
            if (GameStatsManager.HasInstance)
            {
                if (moneyEarnedText != null) moneyEarnedText.text = $"${GameStatsManager.Instance.moneyEarnedToDate:F0}";
                if (totalKillsText != null) totalKillsText.text = $"{GameStatsManager.Instance.totalKills}";
                if (upgradesPurchasedText != null) upgradesPurchasedText.text = $"{GameStatsManager.Instance.upgradesPurchased}";
                if (daysSurvivedText != null) daysSurvivedText.text = $"{GameStatsManager.Instance.daysSurvived}";
                if (oreMinedText != null) oreMinedText.text = $"{GameStatsManager.Instance.oreMined}";
            }
        }
    
        public void CloseStats()
        {
            gameObject.SetActive(false); UiState.SetPanel("Stats", false);
        }
    
        public void OpenStats()
        {
            gameObject.SetActive(true); UiState.SetPanel("Stats", true);
            RefreshStats();
        }
    }
    
}
