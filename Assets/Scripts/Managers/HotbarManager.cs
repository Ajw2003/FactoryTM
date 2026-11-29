using Managers;
using Placeables;
using Ui;
using Weapons;
using Nodes;
using EventTypes;
using Code.Scripts.Interfaces.EventTypes;
using Code.Scripts.EventSystems;
namespace Managers
{
    using System.Collections.Generic;
    using Buildings;
    using Items;
    using Singleton;
    using UnityEngine;

    public class HotbarManager : SingletonBase<HotbarManager>
    {
        public int slotCount = 9;
        private int selectedSlot = 0;

        // Reverse lookup from a hotbar slot's ItemData back to the BuildingData it represents -
        // built once from every BuildingData asset that has an itemData reference (Phase 1).
        private Dictionary<specificItemType, BuildingData> buildingByItemType = new Dictionary<specificItemType, BuildingData>();

        protected override void Awake()
        {
            persistBetweenScenes = false;
            base.Awake();
        }

        private void Start()
        {
            EventManager.Instance?.Subscribe(this, (PlayerHotbarSlotEvent e) => OnSlotKey(e.Index));
            foreach (var data in Resources.LoadAll<BuildingData>("BuildingData"))
            {
                if (data != null && data.itemData != null)
                {
                    buildingByItemType[data.itemData.specificItemType] = data;
                }
            }
        }

        private void Update()
        {
            if (PauseManager.IsPaused) return;
            if (PlayerController.Instance == null) return;

            // Scrolling to change the selected slot is a single unified action allowed in both
            // modes - it only ever changes what's highlighted, PlacementManager independently
            // gates whether that selection can actually be placed.
            float scroll = PlayerInputController.HotbarScroll;
            if (scroll > 0f) SelectSlot((selectedSlot + 1) % slotCount);
            else if (scroll < 0f) SelectSlot((selectedSlot - 1 + slotCount) % slotCount);
        }

        // Number keys only select in Building mode - actually placing is separately gated there
        // too, so this just avoids the keys doing anything during combat.
        private void OnSlotKey(int index)
        {
            if (PauseManager.IsPaused || PlayerController.Instance == null) return;
            if (PlayerController.Instance.CurrentMode != PlayerController.PlayerMode.Combat) SelectSlot(index);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (EventManager.HasInstance) EventManager.Instance.Unsubscribe<PlayerHotbarSlotEvent>(this);
        }

        /// <summary>Hotbar click/tap: select the slot, then enter Build so the selection becomes the active building.</summary>
        public void ClickSlot(int index)
        {
            SelectSlot(index);
            if (GetBuildingInSlot(index) == null) return; // an empty slot (faint, often under the dialogue box) must not flip the mode and kill tap-to-mine
            if (PlayerController.Instance != null && PlayerController.Instance.CurrentMode != PlayerController.PlayerMode.Building)
                PlayerController.Instance.SetMode(PlayerController.PlayerMode.Building);
        }

        public void SelectSlot(int index)
        {
            if (index < 0 || index >= slotCount) return;
            selectedSlot = index;

            if (PlacementManager.Instance != null)
            {
                PlacementManager.Instance.ChangeSelection(GetSelectedBuilding());
            }
        }

        /// <summary>Resolves the BuildingData a hotbar slot represents via its ItemData - null if
        /// that slot is empty or currently holds a resource rather than a building.</summary>
        public BuildingData GetBuildingInSlot(int index)
        {
            if (!HotbarUI.HasInstance || HotbarUI.Instance.slots == null || index < 0 || index >= HotbarUI.Instance.slots.Length)
            {
                return null;
            }

            InventorySlot slot = HotbarUI.Instance.slots[index];
            if (slot == null || !slot.slotFilled) return null;

            return buildingByItemType.TryGetValue(slot._itemData.specificItemType, out BuildingData data) ? data : null;
        }

        public BuildingData GetSelectedBuilding()
        {
            return GetBuildingInSlot(selectedSlot);
        }

        /// <summary>Removes 1 unit of `data` from whichever hotbar slot currently holds it, so the
        /// visible count tracks what's actually left to place (called on placement).</summary>
        public void RemoveFromHotbar(BuildingData data)
        {
            if (data == null || data.itemData == null || !HotbarUI.HasInstance || HotbarUI.Instance.slots == null) return;

            foreach (var slot in HotbarUI.Instance.slots)
            {
                if (slot != null && slot.slotFilled && slot._itemData.specificItemType == data.itemData.specificItemType)
                {
                    slot.TryRemove(1);
                    return;
                }
            }
        }

        public int SelectedSlot => selectedSlot;
    }

}
