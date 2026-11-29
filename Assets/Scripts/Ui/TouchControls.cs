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
        private System.Action<InputEventPtr, InputDevice> onEvent;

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
            weaponSlot.onClick.AddListener(() => PlayerController.Instance?.SetMode(PlayerController.PlayerMode.Combat));
            content.SetActive(Touchscreen.current != null);
            onEvent = OnEvent;
            InputSystem.onEvent += onEvent;
        }

        private void OnDestroy() => InputSystem.onEvent -= onEvent;

        // Runs for every input event; no allocation: type checks only.
        private void OnEvent(InputEventPtr e, InputDevice d)
        {
            if (!e.IsA<StateEvent>() && !e.IsA<DeltaStateEvent>()) return;
            if (d is Touchscreen) { if (!content.activeSelf) content.SetActive(true); }
            else if ((d is Mouse || d is Keyboard) && content.activeSelf) content.SetActive(false);
        }
    }
}
