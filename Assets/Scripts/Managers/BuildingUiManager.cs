using Placeables;
using Ui;
using Nodes;
using Items;

namespace Managers
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.UI;
    using TMPro;
    using Singleton;
    using Buildings;
    using UnityEngine.EventSystems;
    
    public class BuildingUiManager : SingletonBase<BuildingUiManager>
    {
        [Header("Discovery Registry")]
        private HashSet<ItemData> discoveredResources = new HashSet<ItemData>();
    
        [Header("Player Resource Inventory")]
        private Dictionary<ItemData, int> playerResources = new Dictionary<ItemData, int>();
        private Dictionary<specificItemType, int> playerResourcesByType = new Dictionary<specificItemType, int>();
    
        [Header("UI Panels")]
    
        private GameObject buildingPanel;
        private TMP_Text buildingTitleText;
        private TMP_Text buildingDetailText;
        private GameObject fuelBarContainer;
        private Image fuelBarFillImage;
        private TMP_Text fuelBarText;
        
        private GameObject actionButton1Go;
        private Button actionButton1;
        private TMP_Text actionButton1Text;
        
        private GameObject actionButton2Go;
        private Button actionButton2;
        private TMP_Text actionButton2Text;
    
        private GameObject idtIntakeDropZone, idtMenuRow;

        private GameObject chestInventoryZone;

        private GameObject portStatusZone;
        private Transform portInputRegion;
        private Transform portOutputRegion;
        private Transform idtFuelSlotRegion;
        private Transform idtSellSlotRegion;
        private Transform chestSlotGrid;

        [Header("State")]
        private BuildingLogic currentOpenBuilding;
        public BuildingLogic CurrentOpenBuilding => currentOpenBuilding;
        private BuildingLogic lastConfiguredBuilding = null;
        private Canvas HUDCanvas;
    
        public bool IsPanelOpen => buildingPanel != null && buildingPanel.activeSelf;
        
        public BuildingLogic HoveredBuilding { get; private set; }
        public ResourceNode HoveredNode { get; private set; }
        public ConveyorItem HoveredItem { get; private set; }
        public BuildingLogic HoveredInteractable { get; private set; }
        
        protected override void Awake()
        {
            persistBetweenScenes = false;
            base.Awake();
        }
    
        private void Start()
        {
            FindCanvas();
            CreateBuildingUiPanel();
            
            // Start with Stone and Coal as undiscovered, but let player discover them systems-style!
            // We do not pre-register them, so they start as Unknown until mined!
        }
    
        private void FindCanvas()
        {
            GameObject canvasGo = GameObject.Find("HUD Canvas");
            if (canvasGo == null) canvasGo = GameObject.Find("Canvas");
            if (canvasGo == null) canvasGo = FindFirstObjectByType<Canvas>()?.gameObject;
    
            if (canvasGo != null)
            {
                HUDCanvas = canvasGo.GetComponent<Canvas>();
            }
        }
    
        #region Discovery
    
        public void DiscoverResource(ItemData type)
        {
            if (discoveredResources.Add(type))
            {
                if (UiManager.HasInstance)
                {
                    UiManager.Instance.ShowGeneralAlert($"NEW RESOURCE IDENTIFIED: {type.itemName.ToUpper()}");
                }
            }
        }
    
        public bool IsResourceDiscovered(ItemData type)
        {
            return discoveredResources.Contains(type);
        }
    
        public int GetResourceCount(specificItemType type)
        {
            if (playerResourcesByType.TryGetValue(type, out int count))
            {
                return count;
            }
            return 0;
        }
    
        public void AddResource(ItemData data, int count = 1)
        {
            if (playerResources.ContainsKey(data))
            {
                playerResources[data] += count;
                playerResourcesByType[data.specificItemType] +=  count;
            }
            else
            {
                playerResources[data] = count;
                playerResourcesByType[data.specificItemType] = count;
            }

            ResourcesToHotBar(data, count);
            DiscoverResource(data);

            if (TutorialManager.HasInstance)
            {
                TutorialManager.Instance.UpdateObjectiveText();
            }
        }

        /// <summary>Adds `amount` of `itemData` into the first hotbar slot that already holds
        /// that type, or the first empty slot if none does. Shared entry point for both mined
        /// resources (AddResource) and purchased buildings (see UpgradeShopItem/UiItemButton).</summary>
        public void ResourcesToHotBar(ItemData itemData, int amount = 1)
        {
            foreach (var slot in HotbarUI.Instance.slots)
            {
                if (slot.TryAdd(itemData, amount))
                {
                    break;
                }
            }
        }
        #endregion
    
    
        #region Machine Config Panel Creation
    
        private UiWindow window;
        private RectTransform windowHolder;
        private readonly GameObject[] plates = new GameObject[3]; // SafetyPlate.Machine order: Idt, Furnace, Miner
        private RectTransform fuelBarFillRt;
        private const float WindowW = 1000f, WindowChrome = 158f, SlotBox = 176f; // chrome = bezel 2x22 + title 64+2 + status 48

        private static RectTransform Stretch(GameObject go)
        {
            var r = (RectTransform)go.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return r;
        }

        private static void Size(GameObject go, float w, float h, float flexW = 0f)
        {
            var le = go.AddComponent<LayoutElement>(); le.minWidth = le.preferredWidth = w; le.minHeight = le.preferredHeight = h; le.flexibleWidth = flexW;
        }

        private void CreateBuildingUiPanel()
        {
            if (HUDCanvas == null) return;

            // Choice 1B: a centred window over a dimmed full-screen layer (issue #22).
            buildingPanel = new GameObject("BuildingConfigPanel", typeof(RectTransform));
            buildingPanel.transform.SetParent(HudSafeArea.PanelParent(HUDCanvas.gameObject), false);
            Stretch(buildingPanel);

            var dim = new GameObject("DimLayer", typeof(RectTransform), typeof(Image));
            dim.transform.SetParent(buildingPanel.transform, false); Stretch(dim);
            dim.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f); // taps on the map behind the window stop here

            var holder = new GameObject("WindowHolder", typeof(RectTransform));
            holder.transform.SetParent(buildingPanel.transform, false);
            windowHolder = (RectTransform)holder.transform;
            windowHolder.anchorMin = windowHolder.anchorMax = windowHolder.pivot = new Vector2(0.5f, 0.5f);
            windowHolder.sizeDelta = new Vector2(WindowW, 800f);

            window = UiWindow.Build(windowHolder, "BUILDING", true, () => ClosePanel(), true);
            buildingTitleText = window.Title;
            Transform content = window.Content;
            var col = content.gameObject.AddComponent<VerticalLayoutGroup>();
            col.padding = new RectOffset(16, 16, 16, 16); col.spacing = 12;
            col.childControlWidth = col.childControlHeight = true; col.childForceExpandWidth = true; col.childForceExpandHeight = false;

            // Detail text (kept for D3, hidden today)
            GameObject detailGo = new GameObject("DetailText", typeof(RectTransform), typeof(TextMeshProUGUI));
            detailGo.transform.SetParent(content, false);
            Size(detailGo, 0, 120f);
            buildingDetailText = detailGo.GetComponent<TextMeshProUGUI>();
            buildingDetailText.fontSize = 40;
            buildingDetailText.color = Ui.HudTheme.Edge();
            buildingDetailText.alignment = TextAlignmentOptions.TopLeft;

            // IDT intake zone: label on top, FUEL and SELL squares side by side.
            idtIntakeDropZone = new GameObject("IdtIntakeDropZone", typeof(RectTransform), typeof(Image));
            idtIntakeDropZone.transform.SetParent(content, false);
            Size(idtIntakeDropZone, 0, 280f);
            idtIntakeDropZone.GetComponent<Image>().color = Ui.HudTheme.Fill(0.9f);
            Outline intakeOutline = idtIntakeDropZone.AddComponent<Outline>();
            intakeOutline.effectColor = Ui.HudTheme.Edge(0.8f);
            intakeOutline.effectDistance = new Vector2(2f, -2f);

            GameObject labelGo = new GameObject("LabelText", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelGo.transform.SetParent(idtIntakeDropZone.transform, false);
            RectTransform labelRt = labelGo.GetComponent<RectTransform>();
            labelRt.anchorMin = new Vector2(0f, 0.84f);
            labelRt.anchorMax = new Vector2(1f, 1f);
            labelRt.offsetMin = labelRt.offsetMax = Vector2.zero;
            TextMeshProUGUI labelTxt = labelGo.GetComponent<TextMeshProUGUI>();
            labelTxt.text = "REACTOR INTAKE";
            labelTxt.fontSize = 26;
            labelTxt.color = Ui.HudTheme.Edge();
            labelTxt.alignment = TextAlignmentOptions.Center;

            // Two regions the IDT's real FuelSlot/SellSlot get reparented into while its panel is
            // open - drag targets the same way any other InventorySlot is, side by side within the zone.
            var intakeRow = new GameObject("Slots", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            intakeRow.transform.SetParent(idtIntakeDropZone.transform, false);
            var ir = Stretch(intakeRow); ir.anchorMax = new Vector2(1f, 0.84f);
            var irl = intakeRow.GetComponent<HorizontalLayoutGroup>(); irl.spacing = 56; irl.childAlignment = TextAnchor.MiddleCenter;
            irl.childControlWidth = irl.childControlHeight = true; irl.childForceExpandWidth = irl.childForceExpandHeight = false;
            idtFuelSlotRegion = CreatePortStatusRegion(intakeRow.transform, "FuelSlot", "FUEL");
            idtSellSlotRegion = CreatePortStatusRegion(intakeRow.transform, "SellSlot", "SELL");

            // Chest inventory zone - a small multi-slot grid of the chest's slots.
            chestInventoryZone = new GameObject("ChestInventoryZone", typeof(RectTransform), typeof(Image));
            chestInventoryZone.transform.SetParent(content, false);
            Size(chestInventoryZone, 0, 260f);
            chestInventoryZone.GetComponent<Image>().color = Ui.HudTheme.Fill(0.9f);
            Outline chestOutline = chestInventoryZone.AddComponent<Outline>();
            chestOutline.effectColor = Ui.HudTheme.Edge(0.8f);
            chestOutline.effectDistance = new Vector2(2f, -2f);

            GameObject chestGridGo = new GameObject("SlotGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            chestGridGo.transform.SetParent(chestInventoryZone.transform, false);
            Stretch(chestGridGo);
            GridLayoutGroup chestGridLayout = chestGridGo.GetComponent<GridLayoutGroup>();
            chestGridLayout.cellSize = new Vector2(100f, 100f);
            chestGridLayout.spacing = new Vector2(10f, 10f);
            chestGridLayout.childAlignment = TextAnchor.MiddleCenter;
            chestGridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            chestGridLayout.constraintCount = 3;
            chestSlotGrid = chestGridGo.transform;
            chestInventoryZone.SetActive(false);

            // Port status zone - shared by Miner/Furnace: FUEL, the furnace's cook bar, OUTPUT in one row.
            portStatusZone = new GameObject("PortStatusZone", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            portStatusZone.transform.SetParent(content, false);
            Size(portStatusZone, 0, SlotBox);
            var pl = portStatusZone.GetComponent<HorizontalLayoutGroup>(); pl.spacing = 24; pl.childAlignment = TextAnchor.MiddleCenter;
            pl.childControlWidth = pl.childControlHeight = true; pl.childForceExpandWidth = pl.childForceExpandHeight = false;
            portInputRegion = CreatePortStatusRegion(portStatusZone.transform, "FuelSlot", "FUEL");

            // Progress / Fuel Bar Container (the furnace's bar), between FUEL and OUTPUT
            fuelBarContainer = new GameObject("FuelBarContainer", typeof(RectTransform), typeof(Image));
            fuelBarContainer.transform.SetParent(portStatusZone.transform, false);
            var barLe = fuelBarContainer.AddComponent<LayoutElement>(); barLe.minWidth = 120f; barLe.preferredHeight = 50f; barLe.flexibleWidth = 1f;
            fuelBarContainer.GetComponent<Image>().color = Ui.HudTheme.Fill(0.8f);
            Outline barOutline = fuelBarContainer.AddComponent<Outline>();
            barOutline.effectColor = Ui.HudTheme.Edge(0.5f);
            barOutline.effectDistance = new Vector2(1f, -1f);

            GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(fuelBarContainer.transform, false);
            fuelBarFillRt = Stretch(fillGo);
            fuelBarFillRt.pivot = new Vector2(0f, 0.5f);
            fuelBarFillImage = fillGo.GetComponent<Image>();
            fuelBarFillImage.color = Ui.HudTheme.Edge(0.85f);

            GameObject barTextGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            barTextGo.transform.SetParent(fuelBarContainer.transform, false);
            Stretch(barTextGo);
            fuelBarText = barTextGo.GetComponent<TextMeshProUGUI>();
            fuelBarText.fontSize = 35;
            fuelBarText.color = Ui.HudTheme.Edge(); // themed by HudTheme.Panel
            fuelBarText.alignment = TextAlignmentOptions.Center;

            portOutputRegion = CreatePortStatusRegion(portStatusZone.transform, "OutputSlot", "OUTPUT");
            portStatusZone.SetActive(false);

            // IDT menu: the store and the satellite map are opened from here, so Use opens one menu (the IDT) with both inside.
            idtMenuRow = new GameObject("IdtMenuRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            idtMenuRow.transform.SetParent(content, false);
            var rowLayout = idtMenuRow.GetComponent<HorizontalLayoutGroup>(); rowLayout.spacing = 16;
            rowLayout.childControlWidth = rowLayout.childControlHeight = true; rowLayout.childForceExpandWidth = true; rowLayout.childForceExpandHeight = false;
            UiKey.Build(idtMenuRow.transform, "STORE", () => OpenStoreFromIdt(false));
            UiKey.Build(idtMenuRow.transform, "SATELLITE MAP", () => OpenStoreFromIdt(true));
            idtMenuRow.SetActive(false);

            // The machine's safety plate under the slots; the chest has none.
            foreach (SafetyPlate.Machine m in System.Enum.GetValues(typeof(SafetyPlate.Machine)))
            {
                plates[(int)m] = SafetyPlate.Build(content, m).gameObject;
                plates[(int)m].SetActive(false);
            }

            // Buttons 1 and 2 (Insert Fuel / Deposit All): deprecated and hidden, kept inside the window (D3).
            actionButton1 = UiKey.Build(content, "", null); actionButton1Go = actionButton1.gameObject; actionButton1Text = actionButton1Go.GetComponentInChildren<TMP_Text>();
            actionButton2 = UiKey.Build(content, "", null); actionButton2Go = actionButton2.gameObject; actionButton2Text = actionButton2Go.GetComponentInChildren<TMP_Text>();
            actionButton1Go.SetActive(false); actionButton2Go.SetActive(false);

            buildingPanel.SetActive(false);
        }

        /// <summary>IDT menu keys: close this panel and open the store, on the satellite map tab when asked. Same lock as the Use key had.</summary>
        private void OpenStoreFromIdt(bool map)
        {
            if (TutorialManager.HasInstance && TutorialManager.Instance.IsStoreLocked())
            {
                if (UiManager.HasInstance) UiManager.Instance.ShowGeneralAlert("STORE OFFLINE - REBOOT IDT FIRST", true);
                return;
            }
            var player = PlayerController.Instance;
            if (player == null) return;
            ClosePanel(); // returns the player to idle first
            player.StateMachine.ChangeState(player.StateMachine.storeState);
            if (map && UiManager.HasInstance && UiManager.Instance.StorePanel != null)
            {
                var storeUi = UiManager.Instance.StorePanel.GetComponent<StoreUiScript>(); // the same lookup UiManager.OpenStore uses; the singleton flag is unreliable here
                if (storeUi != null) storeUi.SwitchTab(StoreUiScript.StoreTab.Map);
            }
        }

        /// <summary>Builds the label + square box for a slot and returns the inner region that the
        /// building's own real InventorySlot gets reparented into while open.</summary>
        private Transform CreatePortStatusRegion(Transform parent, string name, string label)
        {
            GameObject slotGo = new GameObject(name, typeof(RectTransform), typeof(Image));
            slotGo.transform.SetParent(parent, false);
            Size(slotGo, SlotBox, SlotBox);

            Image slotImg = slotGo.GetComponent<Image>();
            slotImg.color = Ui.HudTheme.Fill(0.8f);
            Outline slotOutline = slotGo.AddComponent<Outline>();
            slotOutline.effectColor = Ui.HudTheme.Edge(0.4f);
            slotOutline.effectDistance = new Vector2(1f, -1f);

            GameObject labelGo = new GameObject("LabelText", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelGo.transform.SetParent(slotGo.transform, false);
            RectTransform labelRt = labelGo.GetComponent<RectTransform>();
            labelRt.anchorMin = new Vector2(0f, 0f);
            labelRt.anchorMax = new Vector2(1f, 0.26f);
            labelRt.offsetMin = Vector2.zero;
            labelRt.offsetMax = Vector2.zero;
            TextMeshProUGUI labelTxt = labelGo.GetComponent<TextMeshProUGUI>();
            labelTxt.text = label;
            labelTxt.fontSize = 16;
            labelTxt.color = Ui.HudTheme.Edge(0.8f);
            labelTxt.alignment = TextAlignmentOptions.Center;

            GameObject regionGo = new GameObject("SlotRegion", typeof(RectTransform));
            regionGo.transform.SetParent(slotGo.transform, false);
            RectTransform regionRt = regionGo.GetComponent<RectTransform>();
            regionRt.anchorMin = new Vector2(0.05f, 0.28f);
            regionRt.anchorMax = new Vector2(0.95f, 0.98f);
            regionRt.offsetMin = Vector2.zero;
            regionRt.offsetMax = Vector2.zero;

            return regionGo.transform;
        }
    
        
    
        public Sprite GetResourceSprite(specificItemType type)
        {
            if (GameManager.Instance != null && GameManager.Instance.ResourceNodeDefinitions != null)
            {
                foreach (var def in GameManager.Instance.ResourceNodeDefinitions)
                {
                    if (def != null && def.minedItemPrefab != null)
                    {
                        ConveyorItem citem = def.minedItemPrefab.GetComponentInChildren<ConveyorItem>();
                        if (citem != null && citem.itemType == type)
                        {
                            SpriteRenderer sr = def.minedItemPrefab.GetComponentInChildren<SpriteRenderer>();
                            if (sr != null) return sr.sprite;
                        }
                    }
                }
            }
            return null;
        }
    
        /// <summary>The raw-ore item prefab for a resource type, looked up the same way GetResourceSprite finds its icon.</summary>
        public GameObject GetResourceItemPrefab(specificItemType type)
        {
            if (GameManager.Instance != null && GameManager.Instance.ResourceNodeDefinitions != null)
            {
                foreach (var def in GameManager.Instance.ResourceNodeDefinitions)
                {
                    if (def != null && def.minedItemPrefab != null)
                    {
                        ConveyorItem citem = def.minedItemPrefab.GetComponentInChildren<ConveyorItem>();
                        if (citem != null && citem.itemType == type)
                        {
                            return def.minedItemPrefab;
                        }
                    }
                }
            }
            return null;
        }

        public float GetResourceValue(specificItemType type)
        {
            if (GameManager.Instance != null && GameManager.Instance.ResourceNodeDefinitions != null)
            {
                foreach (var def in GameManager.Instance.ResourceNodeDefinitions)
                {
                    if (def != null && def.minedItemPrefab != null)
                    {
                        ConveyorItem citem = def.minedItemPrefab.GetComponentInChildren<ConveyorItem>();
                        if (citem != null && citem.itemType == type)
                        {
                            return citem.value;
                        }
                    }
                }
            }
            switch (type)
            {
                case specificItemType.Stone: return 5f;
                case specificItemType.Copper: return 10f;
                case specificItemType.Iron: return 15f;
                case specificItemType.Quartz: return 20f;
                case specificItemType.Titanium: return 30f;
                case specificItemType.Diamond: return 50f;
                case specificItemType.Coal: return 4f;
                case specificItemType.Uranium: return 100f;
                default: return 10f;
            }
        }
    
        
    
        public bool IsMouseOverBuildingPanel(Vector2 screenPosition)
        {
            if (buildingPanel == null) return false;
            RectTransform rt = buildingPanel.GetComponent<RectTransform>();
            return RectTransformUtility.RectangleContainsScreenPoint(rt, screenPosition, null);
        }

        public bool IsMouseOverIntakeZone(Vector2 screenPosition)
        {
            if (idtIntakeDropZone == null || !idtIntakeDropZone.activeInHierarchy) return false;
            RectTransform rt = idtIntakeDropZone.GetComponent<RectTransform>();
            Camera cam = (HUDCanvas != null && HUDCanvas.renderMode == RenderMode.ScreenSpaceOverlay) ? null : Camera.main;
            return RectTransformUtility.RectangleContainsScreenPoint(rt, screenPosition, cam);
        }

        public bool IsMouseOverChestZone(Vector2 screenPosition)
        {
            if (chestInventoryZone == null || !chestInventoryZone.activeInHierarchy) return false;
            RectTransform rt = chestInventoryZone.GetComponent<RectTransform>();
            Camera cam = (HUDCanvas != null && HUDCanvas.renderMode == RenderMode.ScreenSpaceOverlay) ? null : Camera.main;
            return RectTransformUtility.RectangleContainsScreenPoint(rt, screenPosition, cam);
        }

        /// <summary>Hands whichever real InventorySlot(s) `building` owns back to it (reparented off
        /// the panel, deactivated) so the panel can display a different building next.</summary>
        private void HideBuildingSlots(BuildingLogic building)
        {
            if (building == null) return; // Unity-null: also true if the building was destroyed since it was last configured

            if (building is Furnace furnace)
            {
                ReturnSlotToOwner(furnace.FuelSlot, furnace.transform);
                ReturnSlotToOwner(furnace.OutputSlot, furnace.transform);
            }
            else if (building is MinerLogic miner)
            {
                ReturnSlotToOwner(miner.FuelInputSlot, miner.transform);
                ReturnSlotToOwner(miner.OutputSlot, miner.transform);
            }
            else if (building is InterDimensionalTransporter idt)
            {
                ReturnSlotToOwner(idt.FuelSlot, idt.transform);
                ReturnSlotToOwner(idt.SellSlot, idt.transform);
            }
            else if (building is Chest chest && chest.Slots != null)
            {
                foreach (var slot in chest.Slots)
                {
                    ReturnSlotToOwner(slot, chest.transform);
                }
            }
        }

        /// <summary>Reparents `building`'s own real InventorySlot(s) into this panel's designated
        /// region(s) and activates the surrounding zone, so this is the only building whose slots
        /// are currently live/interactable.</summary>
        private void ShowBuildingSlots(BuildingLogic building)
        {
            if (building == null) return;

            if (building is Furnace furnace)
            {
                portStatusZone.SetActive(true);
                PlaceSlotInRegion(furnace.FuelSlot, portInputRegion);
                PlaceSlotInRegion(furnace.OutputSlot, portOutputRegion);
            }
            else if (building is MinerLogic miner)
            {
                portStatusZone.SetActive(true);
                PlaceSlotInRegion(miner.FuelInputSlot, portInputRegion);
                PlaceSlotInRegion(miner.OutputSlot, portOutputRegion);
            }
            else if (building is InterDimensionalTransporter idt)
            {
                idtIntakeDropZone.SetActive(true);
                idtMenuRow.SetActive(true);
                PlaceSlotInRegion(idt.FuelSlot, idtFuelSlotRegion);
                PlaceSlotInRegion(idt.SellSlot, idtSellSlotRegion);
            }
            else if (building is Chest chest && chest.Slots != null)
            {
                chestInventoryZone.SetActive(true);
                foreach (var slot in chest.Slots)
                {
                    if (slot == null) continue;
                    slot.transform.SetParent(chestSlotGrid, false);
                    slot.gameObject.SetActive(true);
                }
            }
        }

        private void ReturnSlotToOwner(InventorySlot slot, Transform owner)
        {
            if (slot == null) return;
            slot.transform.SetParent(owner, false);
            slot.gameObject.SetActive(false);
        }

        // The InventorySlot prefab is authored as a large (200x200) square meant for the hotbar -
        // stretching it to fill an odd-shaped region distorts it and throws off its internally
        // positioned name/count text. Center it at a fixed, panel-appropriate size instead.
        private static readonly Vector2 DefaultSlotSize = new Vector2(96f, 96f); // square

        private void PlaceSlotInRegion(InventorySlot slot, Transform region)
        {
            PlaceSlotInRegion(slot, region, DefaultSlotSize);
        }

        private void PlaceSlotInRegion(InventorySlot slot, Transform region, Vector2 size)
        {
            if (slot == null || region == null) return;

            slot.transform.SetParent(region, false);
            RectTransform rt = slot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
            slot.gameObject.SetActive(true);
        }

        #endregion

        #region Panel Control (Open/Close/Interact)
    
        public void OpenPanel(BuildingLogic building)
        {
            if (building == null || buildingPanel == null) return;
    
            currentOpenBuilding = building;
            buildingPanel.SetActive(true); UiState.SetPanel("Building", true);
            RefreshBuildingPanel();
            Ui.HudTheme.Panel(window.Content); // issue #16; not the dim layer, which keeps its alpha
            UpdateWindowState();

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.StateMachine.ChangeState(PlayerController.Instance.StateMachine.buildingUiState);
            }
        }
    
        public void ClosePanel()
        {
            if (buildingPanel == null || !buildingPanel.activeSelf) return;

            buildingPanel.SetActive(false); UiState.SetPanel("Building", false);
            HideBuildingSlots(lastConfiguredBuilding);
            currentOpenBuilding = null;
            lastConfiguredBuilding = null;

            if (PlayerController.Instance != null && PlayerController.Instance.StateMachine.CurrentState == PlayerController.Instance.StateMachine.buildingUiState)
            {
                PlayerController.Instance.StateMachine.ChangeState(PlayerController.Instance.StateMachine.idleState);
            }
        }
    
        public void InteractWithHovered()
        {
            if (HoveredInteractable != null)
            {
                OpenPanel(HoveredInteractable);
            }
        }

        public void RefreshBuildingPanel()
        {
            if (currentOpenBuilding == null) return;

            bool needsLayoutSetup = currentOpenBuilding != lastConfiguredBuilding;

            RectTransform fuelBarRt = fuelBarContainer.GetComponent<RectTransform>();

            if (needsLayoutSetup)
            {
                HideBuildingSlots(lastConfiguredBuilding);
                lastConfiguredBuilding = currentOpenBuilding;

                buildingTitleText.text = currentOpenBuilding.data != null ? currentOpenBuilding.data.buildingName.ToUpper() : "BUILDING";

                // Buttons, the description, and the fuel/progress bar are deprecated on every panel
                // except the Furnace's cook-progress bar - slots are the primary UI now.
                buildingDetailText.gameObject.SetActive(false);
                actionButton1Go.SetActive(false);
                actionButton2Go.SetActive(false);
                actionButton1.onClick.RemoveAllListeners();
                actionButton2.onClick.RemoveAllListeners();

                if (idtIntakeDropZone != null)
                {
                    idtIntakeDropZone.SetActive(false);
                }
                if (idtMenuRow != null) idtMenuRow.SetActive(false);

                if (chestInventoryZone != null)
                {
                    chestInventoryZone.SetActive(false);
                }

                if (portStatusZone != null)
                {
                    portStatusZone.SetActive(false);
                }

                fuelBarContainer.SetActive(currentOpenBuilding is Furnace);
                for (int i = 0; i < plates.Length; i++) plates[i].SetActive(i == PlateIndex(currentOpenBuilding));

                if (currentOpenBuilding is InterDimensionalTransporter)
                {
                    buildingTitleText.text = "IDT REACTOR MODULE";
                }

                ShowBuildingSlots(currentOpenBuilding);

                // Size the window to what it holds, centred on the screen.
                var content = window.Content;
                LayoutRebuilder.ForceRebuildLayoutImmediate(content);
                windowHolder.sizeDelta = new Vector2(WindowW, Mathf.Min(WindowChrome + LayoutUtility.GetPreferredHeight(content), 1040f));
                LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            }
            UpdateWindowState();
        }

        private static int PlateIndex(BuildingLogic b) => b is InterDimensionalTransporter ? (int)SafetyPlate.Machine.Idt : b is Furnace ? (int)SafetyPlate.Machine.Furnace : b is MinerLogic ? (int)SafetyPlate.Machine.Miner : -1;

        /// <summary>Status line and the furnace's bar. shortcut: the bar shows fuel left, the cook progress is not exposed by Furnace (ledger D9).</summary>
        private void UpdateWindowState()
        {
            if (currentOpenBuilding == null || window == null) return;
            float fuel = -1f, max = 100f;
            if (currentOpenBuilding is Furnace f) { fuel = f.fuelRemaining; max = f.maxFuel; }
            else if (currentOpenBuilding is MinerLogic m) { fuel = m.fuelRemaining; max = m.maxFuel; }
            else if (currentOpenBuilding is InterDimensionalTransporter t) { fuel = t.fuelRemaining; max = t.maxFuel; }
            window.Status.text = fuel == 0f ? "STATUS: NO FUEL" : "STATUS: ONLINE";
            if (fuel < 0f) return;
            fuelBarFillRt.anchorMax = new Vector2(Mathf.Clamp01(fuel / max), 1f);
            fuelBarText.text = $"FUEL {fuel:F0}/{max:F0}";
        }


        private void Update()
        {
            if (PauseManager.IsPaused) return;
    
            // Perform raycasts to determine hovered target
            PerformHoverChecks();
    
            // Refresh panel if open
            if (IsPanelOpen)
            {
                RefreshBuildingPanel();
            }
        }
    
        private void PerformHoverChecks()
        {
            if (TouchControls.TouchActive)
            {
                // Touch (issue #8): a tap in Combat mode shows the info and it stays until the next tap.
                // In Build mode a tap locks a building (PlacementManager), so no info is shown there.
                if (PlayerController.Instance != null && PlayerController.Instance.CurrentMode == PlayerController.PlayerMode.Building)
                {
                    HoveredBuilding = null; HoveredNode = null; HoveredItem = null; HoveredInteractable = null;
                    return;
                }
                if (PlayerInputController.TouchPressedThisFrame) ShowInfoAtTap(PlayerInputController.TouchPosition);
                return;
            }
            ShowInfoAtTap(PlayerInputController.PointerPosition);
        }

        /// <summary>Resolves the building, node and item under a screen point: the one lookup both mouse hover and a touch tap use.</summary>
        public void ShowInfoAtTap(Vector2 pointer)
        {
            // 1. Check UI Hovering first
            bool isHoveringUi = false;
    
            if (EventSystem.current != null)
            {
                PointerEventData pointerData = new PointerEventData(EventSystem.current)
                {
                    position = pointer
                };
                List<RaycastResult> results = new List<RaycastResult>();
                EventSystem.current.RaycastAll(pointerData, results);
    
                if (results.Count > 0)
                {
                    foreach (var result in results)
                    {
                        // Check if it's a shop upgrade item
                        UpgradeShopItem shopItem = result.gameObject.GetComponentInParent<UpgradeShopItem>();
                        if (shopItem != null && shopItem.Definition != null)
                        {
                            isHoveringUi = true;
                            break;
                        }
                    }
                }
            }
    
            if (isHoveringUi)
            {
                HoveredBuilding = null;
                HoveredNode = null;
                HoveredItem = null;
                HoveredInteractable = null;
                return;
            }
    
            // 2. Check World Hovering
            if (GridManager.Instance == null || Camera.main == null) return;
    
            Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(pointer);
            mouseWorldPos.z = 0;
    
            Vector2Int cell = GridManager.Instance.WorldToCellConversion(mouseWorldPos);
    
            // Hovered building
            HoveredBuilding = null;
            HoveredInteractable = null;
            if (PlacementManager.HasInstance)
            {
                if (PlacementManager.Instance.GetActiveBuildings().TryGetValue(cell, out GameObject buildingObj))
                {
                    if (buildingObj != null)
                    {
                        HoveredBuilding = buildingObj.GetComponent<BuildingLogic>();
                        if (HoveredBuilding != null
                            && HoveredBuilding.data.type != BuildingType.Conveyor
                            && HoveredBuilding.data.type != BuildingType.Wall
                            && HoveredBuilding.data.type != BuildingType.Turret)
                        {
                            HoveredInteractable = HoveredBuilding;
                        }
                    }
                }
            }
    
            // Hovered conveyor item
            HoveredItem = null;
            if (ItemTracker.HasInstance)
            {
                List<ConveyorItem> itemsInCell = ItemTracker.Instance.GetItemsInCell(cell);
                if (itemsInCell != null && itemsInCell.Count > 0)
                {
                    // Take first item lying in the cell
                    HoveredItem = itemsInCell[0];
                }
            }
    
            // Hovered ore node
            HoveredNode = null;
            if (ResourceManager.Instance != null)
            {
                HoveredNode = ResourceManager.Instance.GetNodeAtPosition(cell);
            }
        }
    
        #endregion
    }
}
    


