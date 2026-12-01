using Managers;
using Placeables;
using Ui;
using Weapons;
using Nodes;
using EventTypes;
using Items;
using Singleton;

namespace Managers
{
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;
    
    /// <summary>Clicking or tapping a hotbar slot selects it and switches to Build (issue #7).</summary>
    public class HotbarSlotClick : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler
    {
        public int index;
        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData e) => HotbarManager.Instance.ClickSlot(index);
    }

    public class HotbarUI : SingletonBase<HotbarUI>
    {
        const int SortingOrder = 50; // above windows (0), below the drag layer (1000)
        const float Scale = 1.3f;

        public GameObject slotPrefab;
        public Transform slotContainer;
        
        public InventorySlot[] slots;
        private Canvas layer;
        private CanvasGroup[] groups;
        private Image[] backs;
        private Color[] filledColors;
    
        private void Start()
        {
            InitializeHotbar();
        }
    
        private void InitializeHotbar()
        {
            int count = HotbarManager.Instance.slotCount;
            slots = new InventorySlot[count];
            groups = new CanvasGroup[count];
            backs = new Image[count];
            filledColors = new Color[count];

            // Own canvas above the windows so items can be dragged from the hotbar into their slots.
            layer = slotContainer.gameObject.AddComponent<Canvas>();
            layer.overrideSorting = false; layer.sortingOrder = SortingOrder;
            slotContainer.gameObject.AddComponent<GraphicRaycaster>();
            slotContainer.localScale = Vector3.one * Scale;
            
            for (int i = 0; i < count; i++)
            {
                GameObject go = Instantiate(slotPrefab, slotContainer);
                slots[i] = go.GetComponent<InventorySlot>();
                go.AddComponent<HotbarSlotClick>().index = i;
                HudTheme.Slot(go);
                go.GetComponent<Outline>().effectDistance = new Vector2(3, -3);
                backs[i] = go.GetComponent<Image>(); filledColors[i] = backs[i].color;
                if (!go.TryGetComponent(out groups[i])) groups[i] = go.AddComponent<CanvasGroup>(); // not ?? : Unity's fake null
            }
        }

        // An empty slot is a dark box with the amber outline and still receives drops (a CanvasGroup kept at alpha 1).
        private void Update()
        {
            if (groups == null) return;
            // Above the window only while a building window is open (items are dragged from here into it); the store and other windows cover it.
            bool front = UiState.IsOpen("Building");
            if (layer.overrideSorting != front) { layer.overrideSorting = front; layer.sortingOrder = SortingOrder; } // the order only sticks while overriding
            for (int i = 0; i < slots.Length; i++)
            {
                bool filled = slots[i] != null && slots[i].slotFilled;
                groups[i].alpha = 1f;
                backs[i].color = filled ? filledColors[i] : UiTheme.Instance.background; // a filled slot's image is the item icon: keep it
            }
        }
    }
    
}


