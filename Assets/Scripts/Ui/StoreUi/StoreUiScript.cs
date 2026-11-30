using Managers;
using Placeables;
using Ui;
using Weapons;
using Nodes;
using EventTypes;
namespace Ui
{
    using UnityEngine;
    using UnityEngine.UI;
    using TMPro;
    using DG.Tweening;
    using System.Collections.Generic;
    using System.Collections;
    using Managers;
    using Singleton;
    using UnityEngine.EventSystems;
    
    public class StoreUiScript: SingletonBase<StoreUiScript>
    {
        private CanvasGroup canvasGroup;
        private RectTransform rectTransform;
        
        // UI elements we'll create/find programmatically
        private Image bgImage;
        private Image scanlineOverlay;
        private Image vignetteOverlay;
        
        // Right terminal panel log text
        private TMP_Text terminalLogText;
        private ScrollRect terminalScroll;
        private List<string> activeLogs = new List<string>();
        private bool isTypingLog = false;
        
        // Message Queue for Terminal
        private Queue<string> logQueue = new Queue<string>();
        private bool isProcessingQueue = false;
        
        private Coroutine bootLogsCoroutine;
        private Coroutine processLogQueueCoroutine;
        private Coroutine typeLogLineCoroutine;
        
        // Blinking cursor
        private float cursorTimer = 0f;
        private bool cursorVisible = true;
        private string cursorChar = "_"; // Retro terminal cursor block
        
        private List<List<Button>> storePages = new List<List<Button>>();
        private Dictionary<Button, Vector3> buttonOriginalScales = new Dictionary<Button, Vector3>();
        private Dictionary<Button, TMP_Text> buttonTexts = new Dictionary<Button, TMP_Text>();
        private Dictionary<Button, string> buttonOriginalTexts = new Dictionary<Button, string>();
    
        // Dynamically created upgrade shop buttons (from UpgradeManager)
        private List<GameObject> dynamicUpgradeButtons = new List<GameObject>();
        private GameObject[] cachedMapCells = null;
        
    
        
        // Pagination fields
        [SerializeField]private int maxItemsPerPage = 3;
        private int currentPageIndex = 0;
        private int totalPages = 1;
        private Button prevPageBtn;
        private Button nextPageBtn;
        private TMP_Text pageIndicatorText;

        // Window, list and detail pane (issue #23)
        private UiWindow window;
        private Transform winContent;
        private UpgradeShopItem selectedItem;
        private TMP_Text detailName, detailType, detailDesc;
        private Button buyKey;
        private const float WindowW = 1700f, WindowH = 1000f;
    
        public int CurrentPageIndex => currentPageIndex;
        public List<List<Button>> StorePages => storePages;
    
        // Tabs & Map Grid UI panels
        private GameObject upgradesContainer;
        private GameObject mapGridPanel;
        private Button upgradesTabBtn;
        private Button mapTabBtn;
        private TMP_Text upgradesTabTxt;
        private TMP_Text mapTabTxt;

        public enum StoreTab { Upgrades, Map }
        private StoreTab activeTab = StoreTab.Upgrades;
        
        private void Awake()
        {
            maxItemsPerPage = 4; // four list rows per page (issue #23)
            rectTransform = GetComponent<RectTransform>();
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
            
            SetupTerminalAesthetics();
            CreatePaginationControls();
            RenderPage();
        }
        
    
    
        private void OnEnable()
        {
            // Subscribe to upgrade unlock events to dynamically add shop entries
            if (UpgradeManager.HasInstance)
            {
                UpgradeManager.Instance.onUpgradesChanged += OnUpgradesChanged;
                // Catch up on any upgrades that were unlocked while the store was disabled
                OnUpgradesChanged();
            }
            if (CurrencyManager.HasInstance)
            {
                CurrencyManager.Instance.onCurrencyChange += OnCurrencyChange;
            }
        }
    
        private void OnDisable()
        {
            if (UpgradeManager.HasInstance)
            {
                UpgradeManager.Instance.onUpgradesChanged -= OnUpgradesChanged;
            }
            if (CurrencyManager.HasInstance)
            {
                CurrencyManager.Instance.onCurrencyChange -= OnCurrencyChange;
            }
            EnableOtherUi();
        }
    
        private void OnCurrencyChange()
        {
            if (activeTab == StoreTab.Map && mapGridPanel != null && mapGridPanel.activeSelf)
            {
                RefreshMapGrid();
            }
        }
    
        private void OnUpgradesChanged()
        {
            if (!UpgradeManager.HasInstance) return;
            var shop = UpgradeManager.Instance.ActiveUpgradesInShop;
            foreach (var upg in shop)
            {
                if (upg == null) continue;
                bool alreadySpawned = dynamicUpgradeButtons.Find(go => go != null && go.name == "UpgradeShopBtn_" + upg.upgradeId) != null;
                if (!alreadySpawned)
                {
                    SpawnUpgradeShopButton(upg);
                }
            }
        }
    
        private void SpawnUpgradeShopButton(UpgradeDefinition def)
        {
            // Create button GameObject
            GameObject btnGo = new GameObject("UpgradeShopBtn_" + def.upgradeId,
                typeof(RectTransform), typeof(Image), typeof(Button), typeof(UpgradeShopItem));
            btnGo.transform.SetParent(upgradesContainer != null ? upgradesContainer.transform : transform, false);
    
            RectTransform rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.02f, 0.87f);
            rt.anchorMax = new Vector2(0.5f, 0.87f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, RowH);

            Image img = btnGo.GetComponent<Image>();
            img.color = RowRest; // rows are keys: SetRowSelected fills the chosen one
            Outline outline = btnGo.AddComponent<Outline>();
            outline.effectColor = Ui.HudTheme.Edge(0.8f);
            outline.effectDistance = new Vector2(2f, 2f);

            // Name on the left, price on the right; type and description live in the detail pane.
            TextMeshProUGUI nameTxt = RowText(btnGo.transform, "NameText", 0f, 0.7f, TextAlignmentOptions.MidlineLeft);
            RowText(btnGo.transform, "PriceText", 0.7f, 1f, TextAlignmentOptions.MidlineRight);

            // Setup the UpgradeShopItem component
            UpgradeShopItem shopItem = btnGo.GetComponent<UpgradeShopItem>();
            shopItem.Setup(def);
    
            // Wire purchase button
            Button btn = btnGo.GetComponent<Button>();
            btn.onClick.AddListener(() => Select(shopItem)); // tapping a row selects it; BUY buys
    
            // Track it and add to the paged list
            dynamicUpgradeButtons.Add(btnGo);
            
            bool added = false;
            foreach (var page in storePages)
            {
                if (page.Count > 0 && page.Count < maxItemsPerPage)
                {
                    var firstItem = page[0].GetComponent<UpgradeShopItem>();
                    if (firstItem != null && firstItem.GetTypeString() == shopItem.GetTypeString())
                    {
                        page.Add(btn);
                        added = true;
                        break;
                    }
                }
            }
            
            if (!added)
            {
                var newPage = new List<Button>();
                newPage.Add(btn);
                storePages.Add(newPage);
            }
    
            buttonOriginalScales[btn] = btnGo.transform.localScale;
            buttonTexts[btn] = nameTxt;
            buttonOriginalTexts[btn] = def.upgradeName;
    
    
            // Rebuild pagination
            totalPages = Mathf.Max(1, storePages.Count);
            RenderPage();
        }
        
        private const float RowH = 130f;
        private static Color RowRest { get { var c = UiTheme.Instance.textAmber; c.a = 0.12f; return c; } }

        private static TextMeshProUGUI RowText(Transform parent, string name, float x0, float x1, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform; r.anchorMin = new Vector2(x0, 0f); r.anchorMax = new Vector2(x1, 1f); r.offsetMin = new Vector2(16f, 0f); r.offsetMax = new Vector2(-16f, 0f);
            var t = go.GetComponent<TextMeshProUGUI>(); t.fontSize = 40; t.alignment = align; t.enableWordWrapping = false; t.overflowMode = TextOverflowModes.Ellipsis; t.raycastTarget = false;
            return t;
        }

        private static void SetRowSelected(UpgradeShopItem item, bool on)
        {
            var c = on ? UiTheme.Instance.textAmber : RowRest;
            item.restColor = c; item.GetComponent<Image>().color = c;
            foreach (var t in item.GetComponentsInChildren<TMP_Text>(true)) Ui.HudTheme.Text(t, on ? UiTheme.Instance.background : UiTheme.Instance.textAmber);
        }

        /// <summary>Picks a row: it fills like a selected key and the right pane shows its details.</summary>
        private void Select(UpgradeShopItem item)
        {
            selectedItem = item;
            foreach (var go in dynamicUpgradeButtons) { var it = go.GetComponent<UpgradeShopItem>(); SetRowSelected(it, it == item); }
            RefreshDetail();
        }

        private void RefreshDetail()
        {
            var it = selectedItem;
            detailName.text = it == null ? "" : it.GetDisplayName();
            detailType.text = it == null ? "" : "[" + it.GetTypeString() + "]";
            detailDesc.text = it == null ? "NOTHING FOR SALE." : it.Definition.description;
            var k = buyKey.GetComponent<UiKeyState>(); k.label = it == null ? "BUY" : "BUY  " + it.PriceString(); k.Apply(true);
            buyKey.gameObject.SetActive(it != null);
        }

        private void Update()
        {
            // Blinking terminal cursor
            cursorTimer += Time.unscaledDeltaTime;
            if (cursorTimer >= 0.4f)
            {
                cursorTimer = 0f;
                cursorVisible = !cursorVisible;
                UpdateLogDisplay();
            }
        }
        
        private void SetupTerminalAesthetics()
        {
            // Disable old HUD zone panel if found in the scene
            ZoneUiManager oldZoneUi = FindFirstObjectByType<ZoneUiManager>(FindObjectsInactive.Include);
            if (oldZoneUi != null)
            {
                oldZoneUi.gameObject.SetActive(false);
            }
    
            // 1. Force the StorePanel to cover the entire screen
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            
            // 2. Add full screen solid background to obfuscate game scene
            GameObject bgGo = new GameObject("Terminal_Background", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(transform, false);
            bgGo.transform.SetAsFirstSibling();
            
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            
            bgImage = bgGo.GetComponent<Image>();
            // Pure dark retro CRT black-green tint
            bgImage.color = Ui.HudTheme.Ink;
            
            // Create an inner grid line effect
            GameObject gridGo = new GameObject("Terminal_GridLines", typeof(RectTransform), typeof(Image));
            gridGo.transform.SetParent(transform, false);
            gridGo.transform.SetSiblingIndex(1);
            RectTransform gridRt = gridGo.GetComponent<RectTransform>();
            gridRt.anchorMin = Vector2.zero;
            gridRt.anchorMax = Vector2.one;
            gridRt.offsetMin = new Vector2(20f, 20f);
            gridRt.offsetMax = new Vector2(-20f, -20f);
            Image gridImg = gridGo.GetComponent<Image>();
            gridImg.color = Ui.HudTheme.Edge(0.05f); // Subtle grid opacity
            
            // 3. Create Scanline overlay
            GameObject scanlineGo = new GameObject("Terminal_Scanlines", typeof(RectTransform), typeof(Image));
            scanlineGo.transform.SetParent(transform, false);
            scanlineGo.transform.SetSiblingIndex(2);
            
            RectTransform scanlineRt = scanlineGo.GetComponent<RectTransform>();
            scanlineRt.anchorMin = new Vector2(0f, 0f);
            scanlineRt.anchorMax = new Vector2(1f, 0.02f); // Thin horizontal band
            scanlineRt.anchoredPosition = Vector2.zero;
            
            scanlineOverlay = scanlineGo.GetComponent<Image>();
            scanlineOverlay.color = Ui.HudTheme.Edge(0.07f);
            
            // Tween the scanline down the screen continuously
            scanlineRt.anchorMin = new Vector2(0f, 1f);
            scanlineRt.anchorMax = new Vector2(1f, 1.02f);
            scanlineRt.DOAnchorMin(new Vector2(0f, -0.05f), 4.5f).SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart).SetUpdate(true);
            scanlineRt.DOAnchorMax(new Vector2(1f, -0.03f), 4.5f).SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart).SetUpdate(true);
            
            // 4. Vignette overlay for retro CRT curvature shadow
            GameObject vignetteGo = new GameObject("Terminal_Vignette", typeof(RectTransform), typeof(Image));
            vignetteGo.transform.SetParent(transform, false);
            vignetteGo.transform.SetSiblingIndex(3);
            RectTransform vigRt = vignetteGo.GetComponent<RectTransform>();
            vigRt.anchorMin = Vector2.zero;
            vigRt.anchorMax = Vector2.one;
            vigRt.offsetMin = Vector2.zero;
            vigRt.offsetMax = Vector2.zero;
            vignetteOverlay = vignetteGo.GetComponent<Image>();
            vignetteOverlay.raycastTarget = false;
            
            // Let's draw a programmatic radial black gradient for the CRT glass look
            Texture2D vignetteTex = new Texture2D(128, 128);
            for (int y = 0; y < 128; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    float dx = (x - 64f) / 64f;
                    float dy = (y - 64f) / 64f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.SmoothStep(0f, 0.75f, dist);
                    vignetteTex.SetPixel(x, y, new Color(0f, 0f, 0f, alpha));
                }
            }
            vignetteTex.Apply();
            vignetteOverlay.sprite = Sprite.Create(vignetteTex, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f));
    
            // The store is a UiWindow over a dim layer (issue #23); everything below goes inside its content.
            var dim = new GameObject("DimLayer", typeof(RectTransform), typeof(Image));
            dim.transform.SetParent(transform, false); Stretch(dim);
            dim.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            foreach (var old in new[] { bgGo, gridGo, scanlineGo, vignetteGo }) old.SetActive(false); // the full-screen terminal look is replaced by the window
            var holder = new GameObject("WindowHolder", typeof(RectTransform));
            holder.transform.SetParent(transform, false);
            var hrt = (RectTransform)holder.transform;
            hrt.anchorMin = hrt.anchorMax = hrt.pivot = new Vector2(0.5f, 0.5f); hrt.sizeDelta = new Vector2(WindowW, WindowH);
            window = UiWindow.Build(hrt, "DECK_04 // STORE", true, () => CloseStore(), true);
            winContent = window.Content;
            terminalLogText = window.Status; // the console shrinks to its last line

            // Create container for upgrades page
            upgradesContainer = new GameObject("UpgradesContainer", typeof(RectTransform));
            upgradesContainer.transform.SetParent(winContent, false);
            Stretch(upgradesContainer);

            // Create container for map grid
            mapGridPanel = new GameObject("MapGridPanel", typeof(RectTransform));
            mapGridPanel.transform.SetParent(winContent, false);
            RectTransform mgRt = mapGridPanel.GetComponent<RectTransform>();
            mgRt.anchorMin = new Vector2(0.02f, 0.02f);
            mgRt.anchorMax = new Vector2(0.5f, 0.87f);
            mgRt.offsetMin = Vector2.zero;
            mgRt.offsetMax = Vector2.zero;
            mapGridPanel.SetActive(false);

            CreateDetailPane();

            // Create Tabs Panel
            CreateTabsPanel();
            
            // 5. Layout existing UI elements on the LEFT
            // Destroy existing static buttons since we unify to UpgradeDefinition
            DestroyStaticButtons();
            
        }
    
        private static void Stretch(GameObject go)
        {
            var r = (RectTransform)go.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
        }

        private void CreateDetailPane()
        {
            var pane = new GameObject("DetailPane", typeof(RectTransform), typeof(Image));
            pane.transform.SetParent(upgradesContainer.transform, false);
            var pr = (RectTransform)pane.transform; pr.anchorMin = new Vector2(0.52f, 0.02f); pr.anchorMax = new Vector2(0.98f, 0.87f); pr.offsetMin = pr.offsetMax = Vector2.zero;
            pane.GetComponent<Image>().color = Ui.HudTheme.Fill(0.9f);
            TextMeshProUGUI Field(string n, float y0, float y1, float size, TextAlignmentOptions al)
            {
                var t = RowText(pane.transform, n, 0f, 1f, al); var r = t.rectTransform; r.anchorMin = new Vector2(0f, y0); r.anchorMax = new Vector2(1f, y1);
                t.fontSize = size; t.enableWordWrapping = true; return t;
            }
            detailName = Field("DetailName", 0.84f, 1f, 52, TextAlignmentOptions.MidlineLeft);
            detailType = Field("DetailType", 0.74f, 0.84f, 32, TextAlignmentOptions.MidlineLeft);
            detailDesc = Field("DetailDesc", 0.22f, 0.74f, 38, TextAlignmentOptions.TopLeft);
            buyKey = UiKey.Build(pane.transform, "BUY", () => {
                if (selectedItem == null) return;
                selectedItem.PurchaseUpgrade();
                LogCommand("EXECUTE_BUY: " + selectedItem.Definition.upgradeName.ToUpper());
                RefreshDetail();
            });
            buyKey.name = "BuyKey";
            var br = (RectTransform)buyKey.transform; br.anchorMin = new Vector2(0f, 0f); br.anchorMax = new Vector2(1f, 0.18f); br.offsetMin = new Vector2(16f, 16f); br.offsetMax = new Vector2(-16f, 0f);
        }

        private void DestroyStaticButtons()
        {
            var itemBtns = GetComponentsInChildren<UiItemButton>(true);
            foreach(var btn in itemBtns) Destroy(btn.gameObject);
    
            var zoneBtns = GetComponentsInChildren<UiZoneButton>(true);
            foreach(var btn in zoneBtns) Destroy(btn.gameObject);
        }
        
    
        
        private void AddHoverAnimations(Button btn)
        {
            EventTrigger trigger = btn.gameObject.GetComponent<EventTrigger>() ?? btn.gameObject.AddComponent<EventTrigger>();
    
            // Hover enter
            EventTrigger.Entry entryEnter = new EventTrigger.Entry();
            entryEnter.eventID = EventTriggerType.PointerEnter;
            entryEnter.callback.AddListener((data) => {
                if (btn.interactable)
                {
                    btn.transform.DOScale(buttonOriginalScales[btn] * 1.05f, 0.15f).SetUpdate(true);
                }
                
                if (buttonTexts.ContainsKey(btn))
                {
                    string currentText = buttonTexts[btn].text;
                    if (!currentText.StartsWith("> "))
                    {
                        buttonTexts[btn].text = "> " + currentText + " <";
                    }
                }
            });
            trigger.triggers.Add(entryEnter);
            
            // Pointer Exit
            EventTrigger.Entry entryExit = new EventTrigger.Entry();
            entryExit.eventID = EventTriggerType.PointerExit;
            entryExit.callback.AddListener((data) => {
                btn.transform.DOScale(buttonOriginalScales[btn], 0.15f).SetUpdate(true);
                
                if (buttonTexts.ContainsKey(btn))
                {
                    string currentText = buttonTexts[btn].text;
                    if (currentText.StartsWith("> ") && currentText.EndsWith(" <"))
                    {
                        buttonTexts[btn].text = currentText.Substring(2, currentText.Length - 4);
                    }
                }
            });
            trigger.triggers.Add(entryExit);
        }
        
        private Sequence transitionSequence;
        private List<GameObject> temporarilyDisabledUiElements = new List<GameObject>();
    
        private void DisableOtherUi()
        {
            temporarilyDisabledUiElements.Clear();
            
            if (UiManager.Instance != null && UiManager.Instance.PlayerStatsPanel != null)
            {
                UiManager.Instance.PlayerStatsPanel.SetActive(false);
            }
            
            // Find the canvas containing StorePanel, or fallback canvas
            Transform canvasTransform = transform.parent;
            if (canvasTransform == null)
            {
                GameObject canvasGo = GameObject.Find("HUD Canvas") ?? GameObject.Find("Canvas");
                if (canvasGo != null) canvasTransform = canvasGo.transform;
            }
    
            if (canvasTransform == null) return;
            
            GameObject moneyUiObj = null;
            if (UiManager.Instance != null && UiManager.Instance.CurrentCurrency != null)
            {
                moneyUiObj = UiManager.Instance.CurrentCurrency.gameObject;
            }
            else
            {
                var currencyGo = GameObject.Find("CurrencyText");
                if (currencyGo != null) moneyUiObj = currencyGo;
            }
    
            // We also check other canvases if they exist and are different
            List<Transform> canvases = new List<Transform> { canvasTransform };
            GameObject hudCanvasGo = GameObject.Find("HUD Canvas");
            if (hudCanvasGo != null && hudCanvasGo.transform != canvasTransform)
            {
                canvases.Add(hudCanvasGo.transform);
            }
            GameObject mainCanvasGo = GameObject.Find("Canvas");
            if (mainCanvasGo != null && mainCanvasGo.transform != canvasTransform && !canvases.Contains(mainCanvasGo.transform))
            {
                canvases.Add(mainCanvasGo.transform);
            }
    
            foreach (var canvas in canvases)
            {
                for (int i = 0; i < canvas.childCount; i++)
                {
                    Transform child = canvas.GetChild(i);
                    GameObject childGo = child.gameObject;
    
                    // Don't disable ourselves or descendants
                    if (childGo == this.gameObject || IsAncestorOrSelf(child, this.transform)) continue;
    
                    // Don't disable the money UI or its parent/ancestors
                    if (moneyUiObj != null && IsAncestorOrSelf(child, moneyUiObj.transform))
                    {
                        continue;
                    }
    
                    // Don't disable EventSystem or other essential UI/Managers
                    if (childGo.name.Contains("EventSystem") || childGo.name.Contains("Manager"))
                    {
                        continue;
                    }
    
                    // If active, disable and record
                    if (childGo.activeSelf)
                    {
                        childGo.SetActive(false);
                        temporarilyDisabledUiElements.Add(childGo);
                    }
                }
            }
        }
    
        private bool IsAncestorOrSelf(Transform potentialAncestor, Transform child)
        {
            Transform current = child;
            while (current != null)
            {
                if (current == potentialAncestor) return true;
                current = current.parent;
            }
            return false;
        }
    
        private void EnableOtherUi()
        {
            foreach (var go in temporarilyDisabledUiElements)
            {
                if (go != null)
                {
                    go.SetActive(true);
                }
            }
            temporarilyDisabledUiElements.Clear();

            if (UiManager.Instance != null && UiManager.Instance.PlayerStatsPanel != null)
            {
                UiManager.Instance.PlayerStatsPanel.SetActive(true);
            }
        }
    
        public void OpenStore()
        {
            // Kill existing transitions
            rectTransform.DOComplete();
            canvasGroup.DOComplete();
            if (transitionSequence != null) transitionSequence.Kill();
            
            // 1. Initial State: scale to a thin central line
            rectTransform.localScale = new Vector3(1f, 0.002f, 1f);
            canvasGroup.alpha = 0f;
            gameObject.SetActive(true); UiState.SetPanel("Store", true);
            transform.SetAsLastSibling(); // draw above the HUD siblings
            DisableOtherUi();
            
            Ui.HudTheme.Panel(transform); // issue #16: amber on near-black, before the tab and map code sets its own states
            // Reset active tab to Upgrades
            activeTab = StoreTab.Map;
            SwitchTab(StoreTab.Upgrades);
            RenderPage(); // the theme pass above recoloured the rows: put the selection back
            
            // 2. Play boot animation sequence
            transitionSequence = DOTween.Sequence();
            transitionSequence.Append(canvasGroup.DOFade(1f, 0.12f))
                        .Append(rectTransform.DOScaleY(1f, 0.35f).SetEase(Ease.OutExpo))
                        .AppendCallback(() => {
                            if (!gameObject.activeInHierarchy) return;
                            // Trigger screen glitch/flicker effect
                            PlayFlickerGlitch();
                            // Trigger terminal boot-up printout logs
                            if (bootLogsCoroutine != null) StopCoroutine(bootLogsCoroutine);
                            bootLogsCoroutine = StartCoroutine(PlayBootLogs());
                        });
            
            transitionSequence.SetUpdate(true);
        }
        
        public void CloseStore()
        {
            rectTransform.DOComplete();
            canvasGroup.DOComplete();
            if (transitionSequence != null) transitionSequence.Kill();
            
            // Stop coroutines
            if (bootLogsCoroutine != null)
            {
                StopCoroutine(bootLogsCoroutine);
                bootLogsCoroutine = null;
            }
            if (processLogQueueCoroutine != null)
            {
                StopCoroutine(processLogQueueCoroutine);
                processLogQueueCoroutine = null;
            }
            if (typeLogLineCoroutine != null)
            {
                StopCoroutine(typeLogLineCoroutine);
                typeLogLineCoroutine = null;
            }
            isProcessingQueue = false;
            logQueue.Clear();
    
            // Play collapse/shut down sequence
            transitionSequence = DOTween.Sequence();
            transitionSequence.Append(rectTransform.DOScaleY(0.003f, 0.25f).SetEase(Ease.InExpo))
                            .Append(canvasGroup.DOFade(0f, 0.1f))
                            .AppendCallback(() => {
                                gameObject.SetActive(false); UiState.SetPanel("Store", false);
                                EnableOtherUi();
                            });
            
            transitionSequence.SetUpdate(true);
        }
        
        private void PlayFlickerGlitch()
        {
            // Simulates CRT flicker
            Sequence flicker = DOTween.Sequence();
            flicker.Append(canvasGroup.DOFade(0.7f, 0.04f))
                   .Append(canvasGroup.DOFade(1f, 0.03f))
                   .Append(canvasGroup.DOFade(0.85f, 0.05f))
                   .Append(canvasGroup.DOFade(1f, 0.04f))
                   .SetLoops(2)
                   .SetUpdate(true);
        }
        
        private System.Collections.IEnumerator PlayBootLogs()
        {
            activeLogs.Clear();
            terminalLogText.text = "";
            
            yield return new WaitForSecondsRealtime(0.08f);
            yield return StartCoroutine(TypeLogLine("FACTORY INDUSTRIAL INT. DECK 04 v4.81"));
            yield return new WaitForSecondsRealtime(0.12f);
            yield return StartCoroutine(TypeLogLine("CONNECTING LOGS SYSTEM..."));
            yield return new WaitForSecondsRealtime(0.15f);
            yield return StartCoroutine(TypeLogLine("LOCAL NETWORK PROTOCOLS LOADED."));
            yield return new WaitForSecondsRealtime(0.08f);
            yield return StartCoroutine(TypeLogLine("GRID INTERRUPT: OK."));
            yield return new WaitForSecondsRealtime(0.1f);
            yield return StartCoroutine(TypeLogLine("SYS READY. TYPE COMMAND OR CLICK MODULES."));
        }
        
        private IEnumerator TypeLogLine(string line)
        {
            isTypingLog = true;
            
            string baseText = ""; // the status line shows one line: the one being typed
            
            float typeSpeed = 0.015f;
            int charactersCount = line.Length;
            
            for (int i = 0; i <= charactersCount; i++)
            {
                string currentLineText = line.Substring(0, i);
                terminalLogText.text = baseText + currentLineText + (cursorVisible ? cursorChar : "<color=#00000000>" + cursorChar + "</color>");
                
                if (terminalScroll != null) terminalScroll.verticalNormalizedPosition = 0f;
                
                yield return new WaitForSecondsRealtime(typeSpeed);
            }
            
            activeLogs.Add(line);
            // Keep logs compact
            if (activeLogs.Count > 25) activeLogs.RemoveAt(0);
    
            // Auto scroll to bottom only once after the entire line is typed
            Canvas.ForceUpdateCanvases();
            if (terminalScroll != null) terminalScroll.verticalNormalizedPosition = 0f;
            
            isTypingLog = false;
            UpdateLogDisplay(true);
        }
        
        public void LogCommand(string cmd)
        {
            logQueue.Enqueue(cmd);
            if (!isProcessingQueue)
            {
                if (processLogQueueCoroutine != null) StopCoroutine(processLogQueueCoroutine);
                processLogQueueCoroutine = StartCoroutine(ProcessLogQueue());
            }
        }
    
        private IEnumerator ProcessLogQueue()
        {
            isProcessingQueue = true;
            while (logQueue.Count > 0)
            {
                string msg = logQueue.Dequeue();
                
                // If it's a purchase command, add a prefix and a suffix response
                if (msg.StartsWith("EXECUTE_BUY:"))
                {
                    if (typeLogLineCoroutine != null) StopCoroutine(typeLogLineCoroutine);
                    typeLogLineCoroutine = StartCoroutine(TypeLogLine("> " + msg));
                    yield return typeLogLineCoroutine;
                    
                    yield return new WaitForSecondsRealtime(0.05f);
                    
                    if (typeLogLineCoroutine != null) StopCoroutine(typeLogLineCoroutine);
                    typeLogLineCoroutine = StartCoroutine(TypeLogLine("SYS: COMMAND_OK. EXECUTING TRANSACTION..."));
                    yield return typeLogLineCoroutine;
                }
                else
                {
                    if (typeLogLineCoroutine != null) StopCoroutine(typeLogLineCoroutine);
                    typeLogLineCoroutine = StartCoroutine(TypeLogLine(msg));
                    yield return typeLogLineCoroutine;
                }
                yield return new WaitForSecondsRealtime(0.02f);
            }
            isProcessingQueue = false;
        }
        private void UpdateLogDisplay(bool forceScroll = false)
        {
            if (isTypingLog) return;
            
            string baseText = activeLogs.Count > 0 ? activeLogs[activeLogs.Count - 1] : "";
            terminalLogText.text = baseText + (cursorVisible ? cursorChar : "<color=#00000000>" + cursorChar + "</color>");
            
            if (forceScroll)
            {
                // Keep scroll at bottom
                Canvas.ForceUpdateCanvases();
                if (terminalScroll != null) terminalScroll.verticalNormalizedPosition = 0f;
            }
        }
        
        private void CreatePaginationControls()
        {
            totalPages = Mathf.Max(1, storePages.Count);
    
            // Container panel for pagination buttons
            GameObject pagPanel = new GameObject("Pagination_Panel", typeof(RectTransform));
            pagPanel.transform.SetParent(upgradesContainer != null ? upgradesContainer.transform : transform, false);
            RectTransform pagRt = pagPanel.GetComponent<RectTransform>();
            
            // Position it at the bottom left area
            pagRt.anchorMin = new Vector2(0.02f, 0.02f);
            pagRt.anchorMax = new Vector2(0.5f, 0.14f);
            pagRt.offsetMin = Vector2.zero;
            pagRt.offsetMax = Vector2.zero;
    
            // 1. and 2. Full-size page keys
            prevPageBtn = UiKey.Build(pagPanel.transform, "<", () => {
                if (currentPageIndex > 0) { currentPageIndex--; PlayPageTransition(); }
            });
            prevPageBtn.name = "Prev_Page_Button"; prevPageBtn.GetComponentInChildren<TMP_Text>().alignment = TextAlignmentOptions.Center;
            nextPageBtn = UiKey.Build(pagPanel.transform, ">", () => {
                if (currentPageIndex < totalPages - 1) { currentPageIndex++; PlayPageTransition(); }
            });
            nextPageBtn.name = "Next_Page_Button"; nextPageBtn.GetComponentInChildren<TMP_Text>().alignment = TextAlignmentOptions.Center;
            var pr = (RectTransform)prevPageBtn.transform; pr.anchorMin = new Vector2(0f, 0f); pr.anchorMax = new Vector2(0.3f, 1f); pr.offsetMin = pr.offsetMax = Vector2.zero;
            var nr = (RectTransform)nextPageBtn.transform; nr.anchorMin = new Vector2(0.7f, 0f); nr.anchorMax = new Vector2(1f, 1f); nr.offsetMin = nr.offsetMax = Vector2.zero;

            // 3. Page Indicator Text
            GameObject indGo = new GameObject("Page_Indicator_Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            indGo.transform.SetParent(pagPanel.transform, false);
            RectTransform indRt = indGo.GetComponent<RectTransform>();
            indRt.anchorMin = new Vector2(0.3f, 0f);
            indRt.anchorMax = new Vector2(0.7f, 1f);
            indRt.offsetMin = Vector2.zero;
            indRt.offsetMax = Vector2.zero;
            
            pageIndicatorText = indGo.GetComponent<TextMeshProUGUI>();
            pageIndicatorText.alignment = TextAlignmentOptions.Center;
            pageIndicatorText.fontSize = 40;
            Ui.HudTheme.Text(pageIndicatorText, UiTheme.Instance.textAmber);
        }
    
        private void AddHoverToNavButton(Button btn, TextMeshProUGUI txt, string origText)
        {
            EventTrigger trigger = btn.gameObject.GetComponent<EventTrigger>();
            if (trigger == null) trigger = btn.gameObject.AddComponent<EventTrigger>();
            
            EventTrigger.Entry entryEnter = new EventTrigger.Entry();
            entryEnter.eventID = EventTriggerType.PointerEnter;
            entryEnter.callback.AddListener((data) => {
                if (btn.interactable)
                {
                    btn.transform.DOScale(1.05f, 0.15f).SetUpdate(true);
                    Image btnImg = btn.GetComponent<Image>();
                    if (btnImg != null) btnImg.DOColor(Ui.HudTheme.Bar(true), 0.15f).SetUpdate(true);
                    txt.text = "> " + origText + " <";
                    txt.color = Ui.HudTheme.Ink;
                }
            });
            trigger.triggers.Add(entryEnter);
            
            EventTrigger.Entry entryExit = new EventTrigger.Entry();
            entryExit.eventID = EventTriggerType.PointerExit;
            entryExit.callback.AddListener((data) => {
                btn.transform.DOScale(1f, 0.15f).SetUpdate(true);
                Image btnImg = btn.GetComponent<Image>();
                if (btnImg != null) btnImg.DOColor(Ui.HudTheme.Bar(), 0.15f).SetUpdate(true);
                txt.text = origText;
                txt.color = Ui.HudTheme.Ink;
            });
            trigger.triggers.Add(entryExit);
        }
    
        private void PlayPageTransition()
        {
            LogCommand("NAVIGATED TO PAGE " + (currentPageIndex + 1));
            RenderPage();
        }
    
        private void RenderPage()
        {
            // 1. Hide all buttons first
            foreach (var page in storePages)
            {
                foreach (var btn in page)
                {
                    btn.gameObject.SetActive(false);
                }
            }
    
            // 2. Reposition and show active page buttons
            float startY = 0f;
            float spacingY = -(RowH + 12f);
    
            if (currentPageIndex < storePages.Count)
            {
                var activePage = storePages[currentPageIndex];
                for (int i = 0; i < activePage.Count; i++)
                {
                    Button btn = activePage[i];
                    btn.gameObject.SetActive(true);
                    RectTransform btnRt = btn.GetComponent<RectTransform>();
                    
                    btnRt.anchoredPosition = new Vector2(0f, startY + (i * spacingY));
                }
            }
    
            // 3. Update Nav Button states and pagination panel visibility
            if (prevPageBtn != null && prevPageBtn.gameObject.transform.parent != null)
            {
                GameObject pagPanel = prevPageBtn.gameObject.transform.parent.gameObject;
                pagPanel.SetActive(totalPages > 1);
            }
    
            if (prevPageBtn != null)
            {
                prevPageBtn.interactable = (currentPageIndex > 0);
                prevPageBtn.GetComponentInChildren<TMP_Text>().alpha = prevPageBtn.interactable ? 1f : 0.35f;
            }
            if (nextPageBtn != null)
            {
                nextPageBtn.interactable = (currentPageIndex < totalPages - 1);
                nextPageBtn.GetComponentInChildren<TMP_Text>().alpha = nextPageBtn.interactable ? 1f : 0.35f;
            }
    
            if (pageIndicatorText != null)
            {
                pageIndicatorText.text = $"PAGE {currentPageIndex + 1}/{totalPages}";
            }

            // the selected row stays selected across pages; a page without it selects its first row
            if (buyKey != null)
            {
                var onPage = currentPageIndex < storePages.Count ? storePages[currentPageIndex] : null;
                if (onPage != null && onPage.Count > 0 && (selectedItem == null || !onPage.Exists(b => b.GetComponent<UpgradeShopItem>() == selectedItem)))
                    Select(onPage[0].GetComponent<UpgradeShopItem>());
                else Select(selectedItem);
            }
        }
    
        private void CreateTabsPanel()
        {
            GameObject tabsPanel = new GameObject("TabsPanel", typeof(RectTransform));
            tabsPanel.transform.SetParent(winContent, false);
            RectTransform tpRt = tabsPanel.GetComponent<RectTransform>();
            tpRt.anchorMin = new Vector2(0.02f, 0.89f);
            tpRt.anchorMax = new Vector2(0.62f, 0.98f);
            tpRt.offsetMin = Vector2.zero;
            tpRt.offsetMax = Vector2.zero;
    
            // 1. Upgrades Tab
            GameObject upgGo = new GameObject("UpgradesTabBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            upgGo.transform.SetParent(tabsPanel.transform, false);
            upgradesTabBtn = upgGo.GetComponent<Button>();
            RectTransform upgRt = upgGo.GetComponent<RectTransform>();
            upgRt.anchorMin = new Vector2(0f, 0f);
            upgRt.anchorMax = new Vector2(0.31f, 1f);
            upgRt.offsetMin = Vector2.zero;
            upgRt.offsetMax = Vector2.zero;
            
            Image upgImg = upgGo.GetComponent<Image>();
            upgImg.color = Ui.HudTheme.Edge(0.95f); // Active by default
            Outline upgOutline = upgGo.AddComponent<Outline>();
            upgOutline.effectColor = Ui.HudTheme.Edge(0.8f);
            upgOutline.effectDistance = new Vector2(2f, 2f);
    
            GameObject upgTxtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            upgTxtGo.transform.SetParent(upgGo.transform, false);
            RectTransform utRt = upgTxtGo.GetComponent<RectTransform>();
            utRt.anchorMin = Vector2.zero;
            utRt.anchorMax = Vector2.one;
            utRt.offsetMin = Vector2.zero;
            utRt.offsetMax = Vector2.zero;
            upgradesTabTxt = upgTxtGo.GetComponent<TextMeshProUGUI>();
            upgradesTabTxt.text = "UPGRADES SHOP";
            upgradesTabTxt.color = Ui.HudTheme.Ink; // Dark text for active tab
            upgradesTabTxt.alignment = TextAlignmentOptions.Center;
            upgradesTabTxt.fontSize = 32;
            upgradesTabTxt.fontStyle = FontStyles.Bold;
    
            // 2. Map Tab
            GameObject mapGo = new GameObject("MapTabBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            mapGo.transform.SetParent(tabsPanel.transform, false);
            mapTabBtn = mapGo.GetComponent<Button>();
            RectTransform mapRt = mapGo.GetComponent<RectTransform>();
            mapRt.anchorMin = new Vector2(0.345f, 0f);
            mapRt.anchorMax = new Vector2(0.655f, 1f);
            mapRt.offsetMin = Vector2.zero;
            mapRt.offsetMax = Vector2.zero;
    
            Image mapImg = mapGo.GetComponent<Image>();
            mapImg.color = Ui.HudTheme.Edge(0.85f); // Inactive by default
            Outline mapOutline = mapGo.AddComponent<Outline>();
            mapOutline.effectColor = Ui.HudTheme.Edge(0.5f);
            mapOutline.effectDistance = new Vector2(2f, 2f);
    
            GameObject mapTxtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            mapTxtGo.transform.SetParent(mapGo.transform, false);
            RectTransform mtRt = mapTxtGo.GetComponent<RectTransform>();
            mtRt.anchorMin = Vector2.zero;
            mtRt.anchorMax = Vector2.one;
            mtRt.offsetMin = Vector2.zero;
            mtRt.offsetMax = Vector2.zero;
            mapTabTxt = mapTxtGo.GetComponent<TextMeshProUGUI>();
            mapTabTxt.text = "SATELLITE MAP";
            mapTabTxt.color = Ui.HudTheme.Ink; // Bright text for inactive tab
            mapTabTxt.alignment = TextAlignmentOptions.Center;
            mapTabTxt.fontSize = 32;
            mapTabTxt.fontStyle = FontStyles.Bold;
            
        }

        private void AddTabHoverEffect(Button btn, TMP_Text txt, string origText, bool startsActive)
        {
            EventTrigger trigger = btn.gameObject.GetComponent<EventTrigger>() ?? btn.gameObject.AddComponent<EventTrigger>();

            EventTrigger.Entry entryEnter = new EventTrigger.Entry();
            entryEnter.eventID = EventTriggerType.PointerEnter;
            entryEnter.callback.AddListener((data) => {
                if (IsActiveTabButton(btn)) return;

                btn.transform.DOScale(1.03f, 0.1f).SetUpdate(true);
                txt.color = Ui.HudTheme.Ink;
            });
            trigger.triggers.Add(entryEnter);

            EventTrigger.Entry entryExit = new EventTrigger.Entry();
            entryExit.eventID = EventTriggerType.PointerExit;
            entryExit.callback.AddListener((data) => {
                btn.transform.DOScale(1f, 0.1f).SetUpdate(true);
                txt.color = Ui.HudTheme.Ink;
            });
            trigger.triggers.Add(entryExit);
        }

        private bool IsActiveTabButton(Button btn)
        {
            return (activeTab == StoreTab.Upgrades && btn == upgradesTabBtn) ||
                   (activeTab == StoreTab.Map && btn == mapTabBtn);
        }

        public void SwitchTab(StoreTab tab)
        {
            if (activeTab == tab) return;
            activeTab = tab;

            SetTabButtonVisual(upgradesTabBtn, upgradesTabTxt, activeTab == StoreTab.Upgrades);
            SetTabButtonVisual(mapTabBtn, mapTabTxt, activeTab == StoreTab.Map);

            if (upgradesContainer != null) upgradesContainer.SetActive(activeTab == StoreTab.Upgrades);
            if (mapGridPanel != null) mapGridPanel.SetActive(activeTab == StoreTab.Map);
            

            switch (activeTab)
            {
                case StoreTab.Upgrades:
                    LogCommand("NAVIGATED TO UPGRADES SHOP");
                    break;
                case StoreTab.Map:
                    LogCommand("INITIALIZING SATELLITE MAP GRID...");
                    RefreshMapGrid();
                    break;
            }
        }

        private void SetTabButtonVisual(Button btn, TMP_Text txt, bool active)
        {
            if (btn == null) return;
            btn.GetComponent<Image>().color = Ui.HudTheme.Bar(active);
            btn.GetComponent<Outline>().effectColor = Ui.HudTheme.Edge(active ? 1f : 0.6f);
            if (txt != null) txt.color = Ui.HudTheme.Ink;
        }
    
        private void RefreshMapGrid()
        {
            if (mapGridPanel == null) return;
            if (ZoneManager.Instance == null) return;
    
            // Initialize cached cells array if needed
            if (cachedMapCells == null || cachedMapCells.Length != 25)
            {
                // Clear any stray children just in case
                foreach (Transform child in mapGridPanel.transform)
                {
                    Destroy(child.gameObject);
                }
                cachedMapCells = new GameObject[25];
            }
    
            Vector2Int centerZone = ZoneManager.Instance.GetCurrentZone();
            float cellMargin = 0.008f;
            float cellSize = 0.2f;
    
            for (int row = 0; row < 5; row++)
            {
                for (int col = 0; col < 5; col++)
                {
                    int zoneX = centerZone.x + (col - 2);
                    int zoneY = centerZone.y + (2 - row);
                    Vector2Int zoneCoords = new Vector2Int(zoneX, zoneY);
    
                    int cellIndex = row * 5 + col;
                    CreateOrUpdateGridCell(cellIndex, col, row, zoneCoords, cellMargin, cellSize);
                }
            }
        }
    
        private void CreateOrUpdateGridCell(int cellIndex, int col, int row, Vector2Int zoneCoords, float margin, float size)
        {
            bool isUnlocked = ZoneManager.Instance.IsZoneUnlocked(zoneCoords);
            bool isCurrent = (zoneCoords == ZoneManager.Instance.GetCurrentZone());
            bool isAdjacent = false;
    
            // Check if adjacent to ANY unlocked zone
            if (!isUnlocked)
            {
                Vector2Int[] neighbors = new Vector2Int[] {
                    zoneCoords + Vector2Int.up,
                    zoneCoords + Vector2Int.down,
                    zoneCoords + Vector2Int.left,
                    zoneCoords + Vector2Int.right
                };
                foreach (var n in neighbors)
                {
                    if (ZoneManager.Instance.IsZoneUnlocked(n))
                    {
                        isAdjacent = true;
                        break;
                    }
                }
            }
    
            GameObject cellGo = cachedMapCells[cellIndex];
            Image img;
            Button btn;
            Outline outline;
            TextMeshProUGUI txt;
    
            if (cellGo == null)
            {
                // Create the cell GameObject
                cellGo = new GameObject($"Cell_{cellIndex}", typeof(RectTransform), typeof(Image), typeof(Button));
                cellGo.transform.SetParent(mapGridPanel.transform, false);
    
                RectTransform rt = cellGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(col * size + margin, (4 - row) * size + margin);
                rt.anchorMax = new Vector2((col + 1) * size - margin, (4 - row + 1) * size - margin);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
    
                img = cellGo.GetComponent<Image>();
                btn = cellGo.GetComponent<Button>();
                outline = cellGo.AddComponent<Outline>();
                outline.effectColor = Ui.HudTheme.Edge(0.5f);
                outline.effectDistance = new Vector2(2f, 2f);
    
                // Text display on cell
                GameObject txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                txtGo.transform.SetParent(cellGo.transform, false);
                RectTransform txtRt = txtGo.GetComponent<RectTransform>();
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.offsetMin = new Vector2(5f, 5f);
                txtRt.offsetMax = new Vector2(-5f, -5f);
                txt = txtGo.GetComponent<TextMeshProUGUI>();
                txt.alignment = TextAlignmentOptions.Center;
                txt.textWrappingMode = TextWrappingModes.Normal;
                txt.fontSize = 28;
                txt.fontStyle = FontStyles.Bold;
    
                cachedMapCells[cellIndex] = cellGo;
            }
            else
            {
                cellGo.name = $"Cell_{zoneCoords.x}_{zoneCoords.y}";
                img = cellGo.GetComponent<Image>();
                btn = cellGo.GetComponent<Button>();
                outline = cellGo.GetComponent<Outline>();
                txt = cellGo.GetComponentInChildren<TextMeshProUGUI>();
            }
    
            // Clean up previous listeners
            btn.onClick.RemoveAllListeners();
    
            if (isUnlocked)
            {
                // Owned / Active zone
                if (isCurrent)
                {
                    img.color = Ui.HudTheme.Bar(true); // brighter active green for current zone
                    outline.effectColor = Ui.HudTheme.Edge(0.9f);
                    txt.text = $"ZONE {zoneCoords.x},{zoneCoords.y}\n[ CURRENT ]";
                    txt.color = Ui.HudTheme.Ink;
                }
                else
                {
                    img.color = Ui.HudTheme.Bar(false, true);
                    outline.effectColor = Ui.HudTheme.Edge(0.6f);
                    txt.text = $"ZONE {zoneCoords.x},{zoneCoords.y}\n[ OWNED ]";
                    txt.color = Ui.HudTheme.Ink;
                }
    
                // Unlocked zones are owned, clicking does nothing
                btn.interactable = false;
            }
            else if (isAdjacent)
            {
                // Available to purchase
                btn.interactable = true;
                img.color = Ui.HudTheme.Bar();
                outline.effectColor = Ui.HudTheme.Edge(0.5f);
                float cost = ZoneManager.Instance.GetUnlockCost();
                txt.text = $"ZONE {zoneCoords.x},{zoneCoords.y}\n${cost:F0}";
                txt.color = Ui.HudTheme.Ink;
    
                btn.onClick.AddListener(() => {
                    PurchaseZone(zoneCoords);
                });
    
                // Hover animation for purchasable zone
                AddCellHoverEffect(btn, txt, img, outline, $"ZONE {zoneCoords.x},{zoneCoords.y}\n${cost:F0}", true);
            }
            else
            {
                // Obscured / Locked zone (out of range)
                btn.interactable = true;
                img.color = UiTheme.Instance.background;
                outline.effectColor = Ui.HudTheme.Edge(0.3f);
                txt.text = "[ ??? ]\nOFFLINE";
                txt.color = Ui.HudTheme.Edge();
    
                btn.onClick.AddListener(() => {
                    LogCommand("SYS: CONNECTION ERROR. ZONE OUT OF RANGE.");
                });
    
                // Hover animation for obscured zone
                AddCellHoverEffect(btn, txt, img, outline, "[ ??? ]\nOFFLINE", false);
            }
        }
    
        private void PurchaseZone(Vector2Int zoneCoords)
        {
            LogCommand($"EXECUTE_UNLOCK: ZONE {zoneCoords.x},{zoneCoords.y}");
            bool success = ZoneManager.Instance.TryUnlockZone(zoneCoords);
            if (success)
            {
                LogCommand($"SYS: ZONE {zoneCoords.x},{zoneCoords.y} ONLINE.");
                RefreshMapGrid();
            }
            else
            {
                LogCommand("SYS: ERROR. INSUFFICIENT CAPITAL.");
            }
        }
    
        private void AddCellHoverEffect(Button btn, TextMeshProUGUI txt, Image img, Outline outline, string origText, bool isPurchasable)
        {
            EventTrigger trigger = btn.gameObject.GetComponent<EventTrigger>() ?? btn.gameObject.AddComponent<EventTrigger>();
            trigger.triggers.Clear();
    
            EventTrigger.Entry entryEnter = new EventTrigger.Entry();
            entryEnter.eventID = EventTriggerType.PointerEnter;
            entryEnter.callback.AddListener((data) => {
                if (!btn.interactable) return;
    
                btn.transform.DOScale(1.04f, 0.1f).SetUpdate(true);
                if (isPurchasable)
                {
                    img.color = Ui.HudTheme.Bar(true);
                    outline.effectColor = Ui.HudTheme.Edge(0.9f);
                    txt.color = Ui.HudTheme.Ink;
                }
                else
                {
                    // Obscured cell hover feedback
                    txt.text = "[ !!! ]\nBLOCKED";
                    txt.color = UiTheme.Instance.alarmRed;
                    outline.effectColor = UiTheme.Instance.alarmRed;
                }
            });
            trigger.triggers.Add(entryEnter);
    
            EventTrigger.Entry entryExit = new EventTrigger.Entry();
            entryExit.eventID = EventTriggerType.PointerExit;
            entryExit.callback.AddListener((data) => {
                btn.transform.DOScale(1f, 0.1f).SetUpdate(true);
                if (isPurchasable)
                {
                    img.color = Ui.HudTheme.Bar();
                    outline.effectColor = Ui.HudTheme.Edge(0.5f);
                    txt.color = Ui.HudTheme.Ink;
                }
                else
                {
                    img.color = UiTheme.Instance.background;
                    outline.effectColor = Ui.HudTheme.Edge(0.3f);
                    txt.text = origText;
                    txt.color = Ui.HudTheme.Edge();
                }
            });
            trigger.triggers.Add(entryExit);
        }
    }
    
}


