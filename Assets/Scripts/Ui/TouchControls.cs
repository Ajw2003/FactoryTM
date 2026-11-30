namespace Ui
{
    using UnityEngine;
    using UnityEngine.InputSystem;
    using UnityEngine.InputSystem.LowLevel;
    using UnityEngine.UI;

    /// <summary>Touch overlay (issue #6). The bootstrap adds the prefab only in the level; the instance shows while touch was the last input.</summary>
    public class TouchControls : MonoBehaviour
    {
        [SerializeField] private GameObject content;
        [SerializeField] private Button weaponSlot;
        [SerializeField] private GameObject buildBar;
        private static TouchControls instance;

        /// <summary>True while touch was the last input (the overlay is showing). PlacementManager uses it to pick the touch build path.</summary>
        public static bool TouchActive => instance != null && instance.content.activeSelf;
        private System.Action<InputEventPtr, InputDevice> onEvent;
        private GameObject[] combatOnly, buildOnly, always;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            // PlayerController only exists in the level, so menus and other scenes get no touch layer.
            if (Object.FindFirstObjectByType<PlayerController>() == null) return;
            if (Object.FindFirstObjectByType<TouchControls>() != null) return;
            var prefab = Resources.Load<GameObject>("prefabs/Ui/TouchControls");
            if (prefab == null) { Debug.LogWarning("TouchControls: prefab missing in Resources/prefabs/Ui"); return; }
            Instantiate(prefab);
        }

        private void Awake()
        {
            instance = this;
            weaponSlot.onClick.AddListener(() => PlayerController.Instance?.SetMode(PlayerController.PlayerMode.Combat));
            content.SetActive(Touchscreen.current != null);
            onEvent = OnEvent;
            InputSystem.onEvent += onEvent;
            GameObject Child(string n) => content.transform.Find(n).gameObject;
            combatOnly = new[] { Child("AimStick"), Child("AmmoSlot"), Child("HealSlot"), Child("DodgeSlot") };
            always = new[] { Child("MoveStick"), Child("WeaponSlot"), Child("InteractSlot") };
            buildOnly = new[] { buildBar };
            if (PlayerController.Instance != null) UiState.SetMode(PlayerController.Instance.CurrentMode);
            UiState.Changed += Refresh;
            HudTheme.Touch(transform);
            Refresh();
        }

        private void OnDestroy() { InputSystem.onEvent -= onEvent; UiState.Changed -= Refresh; if (instance == this) instance = null; }

        // While a pop-up panel is open nothing shows; otherwise each control shows only in the modes that use it.
        private void Refresh()
        {
            bool open = UiState.AnyPanelOpen, build = UiState.Mode == PlayerController.PlayerMode.Building;
            foreach (var g in always) g.SetActive(!open);
            foreach (var g in combatOnly) g.SetActive(!open && !build);
            foreach (var g in buildOnly) g.SetActive(!open && build);
        }

        // Runs for every input event; no allocation: type checks only.
        private void OnEvent(InputEventPtr e, InputDevice d)
        {
            if (!e.IsA<StateEvent>() && !e.IsA<DeltaStateEvent>()) return;
            if (d is Touchscreen) { if (!content.activeSelf) content.SetActive(true); }
            else if ((d is Mouse || d is Keyboard) && content.activeSelf) content.SetActive(false);
        }
    }
}
