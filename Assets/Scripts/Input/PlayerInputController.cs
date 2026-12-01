using Managers;
using Placeables;
using Ui;
using Weapons;
using Nodes;
using EventTypes;
using System;
using Code.Scripts.EventSystems;
using Code.Scripts.Interfaces.EventTypes;
using NUnit.Framework.Internal.Execution;
using StateMachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputController : MonoBehaviour
{
    private InputSystem_Actions _playerInputs;
    private bool _dialogueEnabled;
    private bool _speakingEnabled;
    private static PlayerInputController _current;

    // Continuous state is read through these, null-safe so a caller never needs the player to exist.
    // Pause gating stays with each caller, exactly as when they read Input directly.
    public static Vector2 PointerPosition => _current != null ? _current._playerInputs.Player.PointerPosition.ReadValue<Vector2>() : Vector2.zero;
    public static Vector2 AimStick => _current != null ? _current._playerInputs.Player.Look.ReadValue<Vector2>() : Vector2.zero;
    public static bool FireHeld => _current != null && _current._playerInputs.Player.Fire.IsPressed();
    public static bool FirePressed => _current != null && _current._playerInputs.Player.Fire.WasPressedThisFrame();
    public static bool PlaceHeld => _current != null && _current._playerInputs.Player.Place.IsPressed();
    public static bool RemovePressed => _current != null && _current._playerInputs.Player.Remove.WasPressedThisFrame();
    public static bool RotatePressed => _current != null && _current._playerInputs.Player.Rotate.WasPressedThisFrame();
    public static bool ReloadPressed => _current != null && _current._playerInputs.Player.Reload.WasPressedThisFrame();
    public static float HotbarScroll => _current != null ? _current._playerInputs.Player.HotbarScroll.ReadValue<float>() : 0f;
    public static float ZoomScroll => _current != null ? _current._playerInputs.Player.Zoom.ReadValue<float>() : 0f;

    // Touch (issue #7): read-only, null-safe. Place/Remove/Rotate stay on their actions; the touch build gesture needs raw press and position.
    public static bool TouchPressed => Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed;
    public static bool TouchPressedThisFrame => Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
    public static Vector2 TouchPosition => Touchscreen.current != null ? Touchscreen.current.primaryTouch.position.ReadValue() : Vector2.zero;
    public static int TouchId => Touchscreen.current != null ? Touchscreen.current.primaryTouch.touchId.ReadValue() : 0;
    public static bool TouchPinching => TwoWorldTouches(Touchscreen.current);

    // Two fingers count as a pinch only when neither is on UI: the move and aim sticks are UI, and holding both is not a zoom.
    static bool TwoWorldTouches(Touchscreen ts)
    {
        if (ts == null || !ts.touches[0].isInProgress || !ts.touches[1].isInProgress) return false;
        var es = UnityEngine.EventSystems.EventSystem.current;
        return es == null || (!es.IsPointerOverGameObject(ts.touches[0].touchId.ReadValue()) && !es.IsPointerOverGameObject(ts.touches[1].touchId.ReadValue()));
    }

    /// <summary>+1 for one frame when two fingers have spread a step (zoom in), -1 when pinched together; 0 otherwise. Computed once per frame on first read.</summary>
    public static float PinchZoom
    {
        get
        {
            if (_pinchFrame != Time.frameCount)
            {
                _pinchFrame = Time.frameCount; _pinchValue = 0f;
                var ts = Touchscreen.current;
                if (TwoWorldTouches(ts))
                {
                    float dist = Vector2.Distance(ts.touches[0].position.ReadValue(), ts.touches[1].position.ReadValue());
                    if (_pinchPrev > 0f) _pinchAccum += dist - _pinchPrev;
                    _pinchPrev = dist;
                    float step = Screen.height * 0.12f; // one zoom level per 12% of screen height of finger travel
                    if (Mathf.Abs(_pinchAccum) >= step) { _pinchValue = Mathf.Sign(_pinchAccum); _pinchAccum = 0f; }
                }
                else { _pinchPrev = 0f; _pinchAccum = 0f; }
            }
            return _pinchValue;
        }
    }
    static int _pinchFrame = -1; static float _pinchValue, _pinchPrev, _pinchAccum;

    void OnEnable()
    {
        if (_playerInputs == null)
            _playerInputs = new InputSystem_Actions();
        EventManager.Instance?.Subscribe(this, (MovementInputEvent e) => MovementInputs(e.IsEnabled));
        EventManager.Instance?.Subscribe(this, (InventoryInputEvent e) => InventoryInputs(e.IsEnabled));

        _playerInputs.Enable();
        _current = this;
    }

    void OnDisable()
    {
        if (_current == this) _current = null;
        if (_playerInputs != null)
        {
            PermanentInputs(false);
            MovementInputs(false);
            InventoryInputs(false);
            _playerInputs.Disable();
        }
    }

    private void Start()
    {
        PermanentInputs(true);
        MovementInputs(true);
        InventoryInputs(true);
    }

    void PermanentInputs(bool isEnabled)
    {
        switch (isEnabled)
        {
            case true:
                _playerInputs.Player.OpenStore.started += OnOpenStorePerformed;
                // Esc, Space and Tab were never pause-gated when read directly, so these are not either.
                _playerInputs.Player.Pause.started += OnPauseStarted;
                _playerInputs.Player.AdvanceDialogue.started += OnAdvanceDialogueStarted;
                _playerInputs.Player.ToggleMode.started += OnToggleModeStarted;
                _playerInputs.Player.HotbarSlot.started += OnHotbarSlotStarted;
                break;
            case false:
                _playerInputs.Player.OpenStore.started -= OnOpenStorePerformed;
                _playerInputs.Player.Pause.started -= OnPauseStarted;
                _playerInputs.Player.AdvanceDialogue.started -= OnAdvanceDialogueStarted;
                _playerInputs.Player.ToggleMode.started -= OnToggleModeStarted;
                _playerInputs.Player.HotbarSlot.started -= OnHotbarSlotStarted;
                break;
        }
    }

    void MovementInputs(bool isEnabled)
    {
        switch (isEnabled)
        {
            case true:
                _playerInputs.Player.Move.performed += OnMovePerformed;
                _playerInputs.Player.Move.canceled += OnMovePerformed;
                _playerInputs.Player.Dodge.performed += OnDodgePerformed;
                _playerInputs.Player.Heal.performed += OnHealPerformed;
                _playerInputs.Player.Place.performed += OnPlacePerformed;
                _playerInputs.Player.Remove.performed += OnRemovePerformed;
                _playerInputs.Player.Rotate.performed += OnRotatePerformed;
                _playerInputs.Player.Next.performed += OnNextPerformed;
                _playerInputs.Player.Previous.performed += OnPreviousPerformed;
                break;
            case false:
                _playerInputs.Player.Move.performed -= OnMovePerformed;
                _playerInputs.Player.Move.canceled -= OnMovePerformed;
                _playerInputs.Player.Dodge.performed -= OnDodgePerformed;
                _playerInputs.Player.Heal.performed -= OnHealPerformed;
                _playerInputs.Player.Place.performed -= OnPlacePerformed;
                _playerInputs.Player.Remove.performed -= OnRemovePerformed;
                _playerInputs.Player.Rotate.performed -= OnRotatePerformed;
                _playerInputs.Player.Next.performed -= OnNextPerformed;
                _playerInputs.Player.Previous.performed -= OnPreviousPerformed;
                break;
        }
    }

    void InventoryInputs(bool isEnabled)
    {
        switch (isEnabled)
        {
            // case true:
            //     _playerInputs.Player.Inventory.performed += OnInventoryPerformed;
            //     break;
            // case false:
            //     _playerInputs.Player.Inventory.performed -= OnInventoryPerformed;
            //     break;
        }
    }

    #region ActionHandling

    // Event Handler Methods

    void OnInventoryPerformed(InputAction.CallbackContext val)
    {
        // For now, keep as is or publish event if needed
        // _playerStateMachine.OpenInventory(); 
    }

    void OnOpenStorePerformed(InputAction.CallbackContext val)
    {
        if (PauseManager.IsPaused) return;
        EventManager.Instance?.Publish(new PlayerOpenStoreEvent());
    }
    void OnPauseStarted(InputAction.CallbackContext val)
    {
        EventManager.Instance?.Publish(new PlayerPauseEvent());
    }

    void OnAdvanceDialogueStarted(InputAction.CallbackContext val)
    {
        EventManager.Instance?.Publish(new PlayerAdvanceDialogueEvent());
    }

    void OnToggleModeStarted(InputAction.CallbackContext val)
    {
        EventManager.Instance?.Publish(new PlayerToggleModeEvent());
    }

    void OnHotbarSlotStarted(InputAction.CallbackContext val)
    {
        // Slot keys are bound in order 1..9, so the control name ("1".."9") is the slot number.
        if (int.TryParse(val.control.name, out int number))
            EventManager.Instance?.Publish(new PlayerHotbarSlotEvent(number - 1));
    }

    void OnMovePerformed(InputAction.CallbackContext val)
    {
        if (PauseManager.IsPaused)
        {
            EventManager.Instance?.Publish(new PlayerMoveEvent(Vector2.zero));
            return;
        }
        EventManager.Instance?.Publish(new PlayerMoveEvent(val.ReadValue<Vector2>()));
    }

    // Place/Remove/Rotate/Next/Previous publish no events: PlacementManager polls them through
    // the static properties above (painting and rotate depend on per-frame state).
    void OnPlacePerformed(InputAction.CallbackContext val)
    {
    }

    void OnRemovePerformed(InputAction.CallbackContext val)
    {
    }

    void OnRotatePerformed(InputAction.CallbackContext val)
    {
    }

    void OnNextPerformed(InputAction.CallbackContext val)
    {
    }

    void OnPreviousPerformed(InputAction.CallbackContext val)
    {
    }

    void OnDodgePerformed(InputAction.CallbackContext val)
    {
        if (PauseManager.IsPaused) return;
        EventManager.Instance?.Publish(new PlayerDodgeEvent());
    }

    void OnHealPerformed(InputAction.CallbackContext val)
    {
        if (PauseManager.IsPaused) return;
        EventManager.Instance?.Publish(new PlayerHealEvent());
    }

    #endregion
}
