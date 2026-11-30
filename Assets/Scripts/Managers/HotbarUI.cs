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
        public GameObject slotPrefab;
        public Transform slotContainer;
        
        public InventorySlot[] slots;
        private CanvasGroup[] groups;
    
        private void Start()
        {
            InitializeHotbar();
        }
    
        private void InitializeHotbar()
        {
            int count = HotbarManager.Instance.slotCount;
            slots = new InventorySlot[count];
            groups = new CanvasGroup[count];
            
            for (int i = 0; i < count; i++)
            {
                GameObject go = Instantiate(slotPrefab, slotContainer);
                slots[i] = go.GetComponent<InventorySlot>();
                go.AddComponent<HotbarSlotClick>().index = i;
                HudTheme.Slot(go);
                if (!go.TryGetComponent(out groups[i])) groups[i] = go.AddComponent<CanvasGroup>(); // not ?? : Unity's fake null
            }
        }

        // Empty slots are invisible but still receive drops (a CanvasGroup, not SetActive).
        private void Update()
        {
            if (groups == null) return;
            for (int i = 0; i < slots.Length; i++) groups[i].alpha = slots[i] != null && slots[i].slotFilled ? 1f : 0f;
        }
    }
    
}


