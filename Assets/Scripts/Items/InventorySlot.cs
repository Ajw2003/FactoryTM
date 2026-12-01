using System;
using System.Collections.Generic;
using Code.Scripts.EventSystems;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Items
{
    public class InventorySlot : MonoBehaviour,IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IDragHandler, IEndDragHandler
    {
        // An Image with no sprite still renders as a solid block, so empty slots use a faint tint
        // (matching the hotbar's own pre-authored ~20% alpha) rather than full opacity or full
        // invisibility - visible enough to tell a slot is there, subtle enough not to look filled.
        private static readonly Color EmptyColor = new Color(1f, 1f, 1f, 0.2f);

        public ItemData _itemData;
        public int itemCount;
        public Image _image;
        public bool slotFilled;
        private RectTransform _rectTransform;

        /// <summary>When set, TryAdd rejects any ItemData whose specificItemType isn't in this set -
        /// used for fuel-only slots (Coal/Uranium) on Furnace/Miner/IDT. Null means no restriction.</summary>
        public HashSet<specificItemType> allowedTypes;
        [SerializeField] private TMP_Text textPrefab;
        [SerializeField] private Vector2 textSpawnOffset = new Vector2(0, 5);
        [SerializeField] private float textSpacing = 20f;
        private TMP_Text _nameText;
        private TMP_Text _countText;

        // Tap-to-move (touch only, issue #8): a tap on a filled slot keeps the stack held until another slot is tapped.
        private static InventorySlot tapHeld;
        private static bool dragMoved;
        private static readonly Color HeldColor = new Color(1f, 0.9f, 0.3f, 0.8f);

        public event Action<InventorySlot> OnSlotChanged;
        public event Action<InventorySlot> OnSlotHovered;
        public event Action<InventorySlot> OnSlotUnhovered;

        // Building-owned slots are created inactive (BuildingSlotFactory) and only ever activated
        // later when their panel opens - Start() would never fire for them since Unity defers Start
        // to the next frame and they're deactivated before that frame arrives. Awake() runs
        // synchronously during Instantiate instead, so initialization always happens.
        private void Awake()
        {
            _image = GetComponent<Image>();
            _rectTransform = GetComponent<RectTransform>();
            _image.color = EmptyColor;
            var textOffset = textSpawnOffset;

            _nameText = Instantiate(textPrefab, _rectTransform);
            _nameText.transform.SetParent(_rectTransform);
            _nameText.rectTransform.anchoredPosition += textOffset;
            _countText = Instantiate(textPrefab, _rectTransform);
            _countText.transform.SetParent(_rectTransform);
            _countText.rectTransform.anchoredPosition += textOffset + new Vector2(0, textSpacing);
            EventManager.Instance.Subscribe(this, (CollisionItemExchangeEvent e) => CheckCollision(e.rectangle, e.item));
        }

        private void OnDestroy()
        {
            if (EventManager.HasInstance)
            {
                EventManager.Instance.Unsubscribe<CollisionItemExchangeEvent>(this);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            OnSlotHovered?.Invoke(this);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            OnSlotUnhovered?.Invoke(this);
        }

        public Rectangle2D GetBoundingBox()
        {
            float angleRadians = transform.eulerAngles.z * Mathf.Deg2Rad;
            return TwoDCollision.CreateFromRotated(_rectTransform.position.x, _rectTransform.position.y, _rectTransform.sizeDelta.x, _rectTransform.sizeDelta.y, angleRadians);
        }

        /// <summary>Adds `amount` of `data` to this slot if it's empty or already holds the same specificItemType. Returns whether the add happened.</summary>
        public bool TryAdd(ItemData data, int amount)
        {
            if (data == null || amount <= 0) return false;
            if (allowedTypes != null && !allowedTypes.Contains(data.specificItemType)) return false;
            if (slotFilled && _itemData.specificItemType != data.specificItemType) return false;

            if (!slotFilled)
            {
                slotFilled = true;
                _itemData = data;
                _image.sprite = data.sprite;
                _image.color = Color.white;
                _nameText.text = data.itemName;
            }

            itemCount += amount;
            _countText.text = itemCount.ToString();
            OnSlotChanged?.Invoke(this);
            return true;
        }

        /// <summary>Removes up to `amount` from this slot, clearing it if it hits 0. Returns how much was actually removed.</summary>
        public int TryRemove(int amount)
        {
            if (!slotFilled || amount <= 0) return 0;

            int removed = Mathf.Min(amount, itemCount);
            itemCount -= removed;
            _countText.text = itemCount.ToString();

            if (itemCount <= 0)
            {
                Clear();
            }
            else
            {
                OnSlotChanged?.Invoke(this);
            }

            return removed;
        }

        public void Clear()
        {
            slotFilled = false;
            _itemData = null;
            itemCount = 0;
            _image.sprite = null;
            _image.color = EmptyColor;
            _nameText.text = "";
            _countText.text = "";
            OnSlotChanged?.Invoke(this);
        }

        public void CheckCollision(Rectangle2D itemBox, Item item)
        {
            if (item.IsClaimed) return; // another overlapping slot already took this drop this cycle

            Rectangle2D boundingBox = GetBoundingBox();

            if (Rectangle2D.CheckCollision(boundingBox, itemBox))
            {
                if (TryAdd(item.itemData, item.carriedCount))
                {
                    item.MarkClaimed();
                }
            }
        }

        /// <summary>Grabs this slot's contents instantly on press - left click takes 1, right click
        /// takes the whole stack - and hands it to the always-on-top DragLayer cursor to follow the
        /// mouse from this exact frame, no separate drag-start step required.</summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (Ui.TouchControls.TouchActive && tapHeld != null && DragLayer.Instance.IsDragging)
            {
                // Second tap: put it down here, or tap the held slot to cancel; both are an ordinary drop.
                InventorySlot origin = tapHeld;
                tapHeld = null;
                DragLayer.Instance.DropOn(this);
                origin.ShowHeld(false);
                return;
            }
            if (!slotFilled) return;
            // A tap on a hotbar slot with no building window open only selects it (HotbarSlotClick); grabbing the stack here emptied the slot and blocked placing.
            if (Ui.TouchControls.TouchActive && !Ui.UiState.IsOpen("Building") && GetComponent<Managers.HotbarSlotClick>() != null) return;

            // A phone has no right click, so touch takes the whole stack.
            int requested = eventData.button == PointerEventData.InputButton.Right || Ui.TouchControls.TouchActive ? itemCount : 1;
            ItemData grabbedData = _itemData;
            int removed = TryRemove(requested);
            if (removed <= 0) return;

            DragLayer.Instance.BeginDrag(grabbedData, removed, this, eventData.position);
            dragMoved = false;
            if (Ui.TouchControls.TouchActive) { tapHeld = this; ShowHeld(true); }
        }

        private void ShowHeld(bool held) => _image.color = held ? HeldColor : (slotFilled ? Color.white : EmptyColor);

        public void OnDrag(PointerEventData eventData)
        {
            dragMoved = true;
            DragLayer.Instance.UpdateDrag(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            ReleaseHeld();
            DragLayer.Instance.EndDrag();
        }

        /// <summary>Unity only fires OnBeginDrag/OnDrag/OnEndDrag once the pointer has moved past a
        /// pixel threshold - a quick click-without-moving (a common way to "drop in place") never
        /// crosses it, so OnEndDrag would never come and the grabbed stack would be stuck floating,
        /// forever, un-resolved. OnPointerUp fires unconditionally on release regardless of movement,
        /// so it's the reliable place to resolve the drop. EndDrag() is a no-op if already resolved.</summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            if (tapHeld != null && !dragMoved) return; // a tap: stay held until the next slot tap
            ReleaseHeld();
            DragLayer.Instance.EndDrag();
        }

        private static void ReleaseHeld()
        {
            var h = tapHeld;
            tapHeld = null;
            if (h != null) h.ShowHeld(false);
        }
    }


}
