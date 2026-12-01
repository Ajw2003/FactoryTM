using Managers;
using Placeables;
using Ui;
using Weapons;
using Nodes;
using EventTypes;
namespace Weapons
{
    using System;
    using System.Collections;
    using Code.Scripts.EventSystems;
    using EventTypes.PlayerEvents;
    using UnityEngine;
    using UnityEngine.InputSystem.LowLevel;
    
    public class PlayerWeapon : BaseWeapon
    {
        
        private Camera cam;
        private AmmoUI ammoUI;
        
        private bool stickWasAiming;
        private int tapTouchId = -1; private bool tapWasAiming;
        private float lastNoAmmoWarningTime = -999f;
        private float lastNoReserveWarningTime = -999f;
    
        public static event System.Action OnPlayerShoot;
    
        public void UpdateAmmoUI()
        {
            if (ammoUI != null)
            {
                int reserve = PlayerController.Instance != null ? PlayerController.Instance.AmmoReserve : 0;
                ammoUI.UpdateAmmo(roundsLeft, magazineSize, reserve);
            }
        }
    
        protected override void SpawnBullet()
        {
            base.SpawnBullet();
            UpdateAmmoUI();
        }
    
        public override void ApplyStats()
        {
            base.ApplyStats();
            UpdateAmmoUI();
        }
    
        protected override void Start()
        {
            base.Start();
            cam = GameManager.Instance.MainCamera;
            ammoUI = FindFirstObjectByType<AmmoUI>();
            EventManager.Instance?.Subscribe(this, (PlayerAmmoChangedEvent e) => UpdateAmmoUI());
            UpdateAmmoUI();
        }

        private void OnDestroy()
        {
            // HasInstance, not Instance: the Instance getter creates a replacement singleton if
            // one does not exist, spawning a stray EventManager during scene teardown.
            if (EventManager.HasInstance)
            {
                EventManager.Instance.UnsubscribeFromAllEvents(this);
            }
        }
    
        protected override void Update()
        {
            base.Update();
           
            if (PauseManager.IsPaused) return;
    
            if (PlayerController.Instance == null || PlayerController.Instance.CurrentMode != PlayerController.PlayerMode.Combat) return;
    
            if (PlayerController.Instance.StateMachine.CurrentState == PlayerController.Instance.StateMachine.storeState ||
                PlayerController.Instance.StateMachine.CurrentState == PlayerController.Instance.StateMachine.buildingUiState ||
                PlayerController.Instance.StateMachine.CurrentState == PlayerController.Instance.StateMachine.deadState)
            {
                return;
            }

            // Dragging an inventory item holds the same mouse button firing does - don't shoot
            // out from under a drag in progress.
            if (DragLayer.HasInstance && DragLayer.Instance.IsDragging) return;

            if (cam == null) cam = Camera.main;
            // Right touch stick past half deflection aims from the player and fires; idle, the pointer path below is unchanged.
            Vector2 stick = PlayerInputController.AimStick;
            bool stickAim = stick.sqrMagnitude > 0.25f;
            bool stickCrossed = stickAim && !stickWasAiming;
            stickWasAiming = stickAim;
            if (stickAim)
            {
                target = (Vector2)PlayerController.Instance.transform.position + stick.normalized * 10f;
            }
            else if (TapAim(out Vector2 tapPoint))
            {
                target = tapPoint;
            }
            else if (cam != null)
            {
                target = cam.ScreenToWorldPoint(PlayerInputController.PointerPosition);
            }
            bool tapAiming = tapTouchId != -1 && !stickAim;
            bool tapStarted = tapAiming && !tapWasAiming;
            tapWasAiming = tapAiming;
    
            if (Stats == null) return;
    
            // Manual reload
            if (PlayerInputController.ReloadPressed && !isReloading && roundsLeft < magazineSize)
            {
                int reserve = PlayerController.Instance != null ? PlayerController.Instance.AmmoReserve : 0;
                if (reserve > 0)
                {
                    StartCoroutine(Reload());
                }
                else
                {
                    Debug.Log("No ammo reserve left to reload!");
                    if (Time.time - lastNoReserveWarningTime > 1.5f)
                    {
                        lastNoReserveWarningTime = Time.time;
                        if (UiManager.HasInstance) UiManager.Instance.ShowAmmoAlert("NO RESERVE AMMO!", true);
                    }
                }
            }
    
            if (weaponType == WeaponType.Automatic)
            {
                if (PlayerInputController.FireHeld || stickAim || tapAiming)
                {
                    CheckAndWarnAmmo();
                    Shoot();
                    UpdateAmmoUI();
                }
            }
            else
            {
                if (PlayerInputController.FirePressed || stickCrossed || tapStarted)
                {
                    CheckAndWarnAmmo();
                    Shoot();
                    UpdateAmmoUI();
                }
            }
        }
    
        /// <summary>Touch: a finger that lands on open ground (not on UI, an ore node or a building with a menu) aims at that point and fires while it stays down. Any finger counts, so it works while the other thumb holds the move stick.</summary>
        private bool TapAim(out Vector2 point)
        {
            point = default;
            var ts = UnityEngine.InputSystem.Touchscreen.current;
            if (!TouchControls.TouchActive || cam == null || ts == null || PlayerInputController.TouchPinching) { tapTouchId = -1; return false; }
            UnityEngine.InputSystem.Controls.TouchControl found = null;
            foreach (var t in ts.touches)
            {
                if (!t.isInProgress) continue;
                if (tapTouchId != -1 && t.touchId.ReadValue() == tapTouchId) { found = t; break; }
                if (tapTouchId == -1 && found == null && t.press.wasPressedThisFrame && IsOpenGround(t.position.ReadValue()))
                {
                    tapTouchId = t.touchId.ReadValue(); found = t;
                }
            }
            if (found == null) { tapTouchId = -1; return false; }
            point = cam.ScreenToWorldPoint(found.position.ReadValue());
            return true;
        }

        // RaycastAll, not IsPointerOverGameObject: the latter lags a frame on a new touch and a stick press would fire a shot.
        private static bool IsOpenGround(Vector2 screen)
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            if (es != null) es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = screen }, hits);
            if (hits.Count > 0) return false;
            var ui = BuildingUiManager.Instance;
            if (ui == null) return true;
            ui.ShowInfoAtTap(screen);
            return ui.HoveredNode == null && ui.HoveredInteractable == null;
        }

        private void OnDisable()
        {
            tapTouchId = -1;
            isReloading = false;
            canFire = true;
            if (ammoUI != null) ammoUI.SetReloading(false);
        }
    
        private void CheckAndWarnAmmo()
        {
            if (isReloading) return;
            if (roundsLeft <= 0)
            {
                int reserve = PlayerController.Instance != null ? PlayerController.Instance.AmmoReserve : 0;
                if (reserve <= 0)
                {
                    if (Time.time - lastNoReserveWarningTime > 1.5f)
                    {
                        lastNoReserveWarningTime = Time.time;
                        if (UiManager.HasInstance) UiManager.Instance.ShowAmmoAlert("NO RESERVE AMMO!", true);
                    }
                }
                else
                {
                    if (Time.time - lastNoAmmoWarningTime > 1.5f)
                    {
                        lastNoAmmoWarningTime = Time.time;
                        if (UiManager.HasInstance) UiManager.Instance.ShowAmmoAlert("RELOADING...", false);
                    }
                }
            }
        }
    
        public override void Shoot()
        {
            if (isReloading) return;
    
            if (roundsLeft <= 0)
            {
                int reserve = PlayerController.Instance != null ? PlayerController.Instance.AmmoReserve : 0;
                if (reserve <= 0)
                {
                    canFire = false;
                    return;
                }
    
                canFire = false;
                StartCoroutine(Reload());
                return;
            }
    
            base.Shoot();
            OnPlayerShoot?.Invoke();
        }
    
        protected override IEnumerator Reload()
        {
            if (isReloading) yield break;
    
            int needed = magazineSize - roundsLeft;
            if (needed <= 0) yield break;
    
            int reserve = PlayerController.Instance != null ? PlayerController.Instance.AmmoReserve : 0;
            if (reserve <= 0)
            {
                Debug.Log("No ammo reserve left to reload!");
                if (Time.time - lastNoReserveWarningTime > 1.5f)
                {
                    lastNoReserveWarningTime = Time.time;
                    if (UiManager.HasInstance) UiManager.Instance.ShowAmmoAlert("NO RESERVE AMMO!", true);
                }
                yield break;
            }
    
            Debug.Log("Reloading player weapon from reserve");
            isReloading = true;
            if (ammoUI != null) ammoUI.SetReloading(true);
    
            yield return new WaitForSeconds(reloadSpeed);
    
            int toLoad = Mathf.Min(needed, reserve);
            roundsLeft += toLoad;
            if (PlayerController.Instance != null)
            {
                // Publishes PlayerAmmoChangedEvent, which refreshes the ammo UI (roundsLeft is
                // already updated above, so the event-driven redraw picks up both numbers).
                PlayerController.Instance.ConsumeAmmoReserve(toLoad);
            }

            isReloading = false;
            canFire = true;
            if (ammoUI != null) ammoUI.SetReloading(false);
        }
    }
    
}


