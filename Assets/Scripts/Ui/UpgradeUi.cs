using Managers;
using Placeables;
using Ui;
using Weapons;
using Nodes;
using EventTypes;
namespace Ui
{
    using System.Collections;
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.UI;
    using TMPro;
    using Singleton;
    using DG.Tweening;
    using Managers;
    using UnityEngine.EventSystems;
    
    public class UpgradeUi : SingletonBase<UpgradeUi>
    {
        private GameObject panelGo;
        private CanvasGroup canvasGroup;
        private List<GameObject> activeCards = new List<GameObject>();

        public bool IsOpen => panelGo != null && panelGo.activeSelf;
    
        protected override void Awake()
        {
            persistBetweenScenes = false;
            base.Awake();
            
            CreateUpgradePanelHierarchy();
        }
    
        private void CreateUpgradePanelHierarchy()
        {
            // Find main HUD canvas
            GameObject canvasGo = GameObject.Find("HUD Canvas");
            if (canvasGo == null) canvasGo = GameObject.Find("Canvas");
            if (canvasGo == null) canvasGo = FindFirstObjectByType<Canvas>()?.gameObject;
    
            if (canvasGo == null)
            {
                Debug.LogError("UpgradeUi: Canvas not found!");
                return;
            }
    
            // Create main background panel
            panelGo = new GameObject("UpgradeSelectionPanel", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            panelGo.transform.SetParent(HudSafeArea.PanelParent(canvasGo), false);
    
            RectTransform panelRt = panelGo.GetComponent<RectTransform>();
            panelRt.anchorMin = Vector2.zero;
            panelRt.anchorMax = Vector2.one;
            panelRt.offsetMin = Vector2.zero;
            panelRt.offsetMax = Vector2.zero;
    
            Image panelImg = panelGo.GetComponent<Image>();
            panelImg.color = new Color(0f, 0f, 0f, 0.65f); // dim layer: the cards are windows over the map (issue #24)
    
            canvasGroup = panelGo.GetComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;
            panelGo.SetActive(false);
    
            // Header Title
            GameObject titleGo = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.transform.SetParent(panelGo.transform, false);
    
            RectTransform titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 0.85f);
            titleRt.anchorMax = new Vector2(0.5f, 0.85f);
            titleRt.pivot = new Vector2(0.5f, 0.5f);
            titleRt.anchoredPosition = Vector2.zero;
            titleRt.sizeDelta = new Vector2(1500f, 60f);
    
            TextMeshProUGUI titleTxt = titleGo.GetComponent<TextMeshProUGUI>();
            titleTxt.text = "CHOOSE NEXT RESEARCH PROGRAM";
            titleTxt.alignment = TextAlignmentOptions.Center;
            HudTheme.Heading(titleTxt);
    
            // Subtitle
            GameObject subGo = new GameObject("SubtitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            subGo.transform.SetParent(panelGo.transform, false);
    
            RectTransform subRt = subGo.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.5f, 0.8f);
            subRt.anchorMax = new Vector2(0.5f, 0.8f);
            subRt.pivot = new Vector2(0.5f, 0.5f);
            subRt.anchoredPosition = Vector2.zero;
            subRt.sizeDelta = new Vector2(1800f, 50f);
    
            TextMeshProUGUI subTxt = subGo.GetComponent<TextMeshProUGUI>();
            subTxt.text = "SELECT AN UPGRADE TO UNLOCK IN THE DOCKED STORE";
            subTxt.alignment = TextAlignmentOptions.Center;
            HudTheme.Text(subTxt, UiTheme.Instance.detailAmber);
        }
    
        public void OpenUpgradePanel(List<UpgradeDefinition> choices)
        {
            // Clear previous cards
            foreach (var card in activeCards)
            {
                Destroy(card);
            }
            activeCards.Clear();
    
            // Create cards for each choice (at most three fit)
            float cardWidth = 440f;
            float cardSpacing = 480f;
            int count = Mathf.Min(choices.Count, 3);
            float startX = -((count - 1) * cardSpacing) / 2f;
    
            for (int i = 0; i < count; i++)
            {
                var choice = choices[i];
                GameObject cardGo = CreateUpgradeCard(choice, new Vector2(startX + (i * cardSpacing), -20f), cardWidth);
                activeCards.Add(cardGo);
            }
    
            // Display panel
            panelGo.SetActive(true); UiState.SetPanel("Upgrades", true);
            panelGo.transform.SetAsLastSibling();
            canvasGroup.DOComplete();
            canvasGroup.DOFade(1f, 0.3f).SetUpdate(true);
        }
    
        /// <summary>One card = a small UiWindow (title RESEARCH): icon, name, description, INSTALL key.</summary>
        private GameObject CreateUpgradeCard(UpgradeDefinition def, Vector2 position, float width)
        {
            GameObject cardGo = new GameObject("UpgradeCard_" + def.upgradeId, typeof(RectTransform));
            cardGo.transform.SetParent(panelGo.transform, false);
    
            RectTransform cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.45f);
            cardRt.anchorMax = new Vector2(0.5f, 0.45f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = position;
            cardRt.sizeDelta = new Vector2(width, 640f);
    
            var win = UiWindow.Build(cardRt, "RESEARCH", false, null, false);
            var col = win.Content.gameObject.AddComponent<VerticalLayoutGroup>();
            col.padding = new RectOffset(16, 16, 16, 16); col.spacing = 12;
            col.childControlWidth = col.childControlHeight = true; col.childForceExpandWidth = true; col.childForceExpandHeight = false;
    
            GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            iconGo.transform.SetParent(win.Content, false);
            iconGo.GetComponent<LayoutElement>().minHeight = iconGo.GetComponent<LayoutElement>().preferredHeight = 110f;
            Image iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = def.icon; iconImg.preserveAspect = true;
            iconGo.SetActive(def.icon != null); // no art yet: no placeholder block
            iconImg.color = Color.white;
    
            TextMeshProUGUI titleTxt = CardText(win.Content, "Title", def.upgradeName.ToUpper(), 0f);
            HudTheme.Heading(titleTxt); titleTxt.enableWordWrapping = true; titleTxt.alignment = TextAlignmentOptions.Center;
    
            TextMeshProUGUI descTxt = CardText(win.Content, "Description", def.description, 1f);
            HudTheme.Text(descTxt, UiTheme.Instance.detailAmber); descTxt.enableWordWrapping = true; descTxt.alignment = TextAlignmentOptions.Top;
    
            // Selection Action: the INSTALL key; fade out and apply unlock
            UiKey.Build(win.Content, "INSTALL", () => {
                cardGo.transform.DOPunchScale(new Vector3(0.05f, 0.05f, 0.05f), 0.2f, 10, 1f).SetUpdate(true);
                canvasGroup.DOFade(0f, 0.25f).SetUpdate(true).OnComplete(() => {
                    panelGo.SetActive(false); UiState.SetPanel("Upgrades", false);
                    UpgradeManager.Instance.UnlockUpgrade(def);
                });
            }).name = "InstallKey";
    
            return cardGo;
        }
    
        private static TextMeshProUGUI CardText(Transform parent, string name, string text, float flexible)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().flexibleHeight = flexible;
            var t = go.GetComponent<TextMeshProUGUI>(); t.text = text; t.raycastTarget = false;
            return t;
        }
    }
    
}
