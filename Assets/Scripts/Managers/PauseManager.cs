using Managers;
using Placeables;
using Ui;
using Weapons;
using Nodes;
using EventTypes;
namespace Managers
{
    using System.Collections;
    using Singleton;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;
    using UnityEngine.EventSystems;
    using DG.Tweening;
    using Code.Scripts.Interfaces.EventTypes;
    using Code.Scripts.EventSystems;
    
    public class PauseManager : SingletonBase<PauseManager>
    {
        private GameObject pauseMenuPanel;
        private GameObject mainMenuContainer;
        private GameObject settingsMenuContainer;
    
        private UiKeyState tutorialToggleKey;
        
        private bool isPaused = false;
        private float originalTimeScale = 1f;
    
        public static bool IsPaused => HasInstance && Instance.isPaused;
    
        protected override void Awake()
        {
            persistBetweenScenes = false;
            base.Awake();
        }
    
        private void Start()
        {
            CreatePauseMenuUIProgrammatically();
            EventManager.Instance?.Subscribe(this, (PlayerPauseEvent e) => TogglePause());
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (EventManager.HasInstance) EventManager.Instance.Unsubscribe<PlayerPauseEvent>(this);
        }

        private void TogglePause()
        {
            {
                if (isPaused)
                {
                    // If StatsPanel is currently active, we close it and reopen the Pause Menu
                    if (UiManager.Instance != null && UiManager.Instance.StatsPanel != null && UiManager.Instance.StatsPanel.activeSelf)
                    {
                        UiManager.Instance.CloseStats();
                        ShowPauseMenuOnly();
                    }
                    else
                    {
                        ResumeGame();
                    }
                }
                else
                {
                    PauseGame();
                }
            }
        }
    
        public void PauseGame()
        {
            if (isPaused) return;
            isPaused = true; UiState.SetPanel("Pause", true);
    
            originalTimeScale = Time.timeScale;
            Time.timeScale = 0f;
    
            if (pauseMenuPanel != null)
            {
                // Show main menu container by default
                mainMenuContainer.SetActive(true);
                settingsMenuContainer.SetActive(false);
                
                pauseMenuPanel.SetActive(true);
                pauseMenuPanel.transform.SetAsLastSibling();
    
                // CRT flicker animation opening effect
                pauseMenuPanel.transform.localScale = new Vector3(1f, 0.05f, 1f);
                pauseMenuPanel.transform.DOScaleY(1f, 0.25f).SetEase(Ease.OutBack).SetUpdate(true);
            }
        }
    
        public void ResumeGame()
        {
            if (!isPaused) return;
            isPaused = false; UiState.SetPanel("Pause", false);
    
            Time.timeScale = originalTimeScale;
    
            if (pauseMenuPanel != null)
            {
                pauseMenuPanel.transform.DOScaleY(0.005f, 0.2f).SetEase(Ease.InExpo).SetUpdate(true).OnComplete(() => {
                    pauseMenuPanel.SetActive(false);
                });
            }
        }
    
        private void OpenStatsFromPauseMenu()
        {
            if (pauseMenuPanel != null)
            {
                pauseMenuPanel.SetActive(false);
            }
    
            if (UiManager.Instance != null)
            {
                UiManager.Instance.OpenStats();
            }
        }
    
        public void ShowPauseMenuOnly()
        {
            if (pauseMenuPanel != null)
            {
                mainMenuContainer.SetActive(true);
                settingsMenuContainer.SetActive(false);
                pauseMenuPanel.SetActive(true);
                pauseMenuPanel.transform.SetAsLastSibling();
            }
        }
    
        private void ToggleTutorial()
        {
            bool current = PlayerPrefs.GetInt("PlayTutorial", 1) == 1;
            bool next = !current;
            PlayerPrefs.SetInt("PlayTutorial", next ? 1 : 0);
            PlayerPrefs.Save();
    
            // Update TutorialManager if it exists in the scene
            if (TutorialManager.Instance != null)
            {
                if (!next)
                {
                    // If they disabled it midway, complete and shut down the tutorial cleanly
                    TutorialManager.Instance.CompleteTutorial(false);
                }
                else
                {
                    // If they enabled it, restart it immediately
                    TutorialManager.Instance.RestartTutorial();
                }
            }
    
            UpdateTutorialToggleText();
        }
    
        private void UpdateTutorialToggleText()
        {
            if (tutorialToggleKey == null) return;
            bool enabled = PlayerPrefs.GetInt("PlayTutorial", 1) == 1;
            tutorialToggleKey.label = enabled ? "TUTORIAL: [ENABLED]" : "TUTORIAL: [DISABLED]";
            tutorialToggleKey.Apply(false);
        }
    
        private void OpenSettingsSubmenu()
        {
            mainMenuContainer.SetActive(false);
            settingsMenuContainer.SetActive(true);
            UpdateTutorialToggleText();
        }
    
        private void CloseSettingsSubmenu()
        {
            settingsMenuContainer.SetActive(false);
            mainMenuContainer.SetActive(true);
        }
    
        private void QuitGame()
        {
            Debug.Log("PAUSE_MANAGER: Shutting down game systems...");
    #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
    #else
            Application.Quit();
    #endif
        }
    
        private void CreatePauseMenuUIProgrammatically()
        {
            GameObject canvasGo = GameObject.Find("HUD Canvas");
            if (canvasGo == null) canvasGo = GameObject.Find("Canvas");
            if (canvasGo == null) canvasGo = FindFirstObjectByType<Canvas>()?.gameObject;
    
            if (canvasGo == null)
            {
                Debug.LogError("PauseManager: No Canvas found to attach Pause UI!");
                return;
            }
    
            // Main Panel: a dim layer with a small UiWindow in the middle (issue #24)
            pauseMenuPanel = new GameObject("PausePanel_Programmatic", typeof(RectTransform), typeof(Image));
            pauseMenuPanel.transform.SetParent(HudSafeArea.PanelParent(canvasGo), false);
    
            RectTransform panelRt = pauseMenuPanel.GetComponent<RectTransform>();
            panelRt.anchorMin = Vector2.zero; // full screen inside the safe area (issue #8)
            panelRt.anchorMax = Vector2.one;
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.offsetMin = Vector2.zero;
            panelRt.offsetMax = Vector2.zero;
            pauseMenuPanel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
    
            var holder = new GameObject("WindowHolder", typeof(RectTransform));
            holder.transform.SetParent(pauseMenuPanel.transform, false);
            var hrt = (RectTransform)holder.transform;
            hrt.anchorMin = hrt.anchorMax = hrt.pivot = new Vector2(0.5f, 0.5f); hrt.sizeDelta = new Vector2(760f, 580f);
            var window = UiWindow.Build(hrt, "SYSTEM PAUSED", true, () => ResumeGame(), true); // the close key resumes
            window.Status.text = "TIME HALTED // AWAITING OPERATOR";
    
            // ------------------ MAIN MENU PANEL ------------------
            mainMenuContainer = MenuColumn("MainMenuContainer", window.Content);
            CreateMenuButton("ResumeBtn", mainMenuContainer.transform, "RESUME GAME", () => ResumeGame());
            CreateMenuButton("StatsBtn", mainMenuContainer.transform, "VIEW STATS", () => OpenStatsFromPauseMenu());
            CreateMenuButton("SettingsBtn", mainMenuContainer.transform, "SETTINGS MENU", () => OpenSettingsSubmenu());
            CreateMenuButton("QuitBtn", mainMenuContainer.transform, "ABORT RUN [QUIT]", () => QuitGame());
    
            // ------------------ SETTINGS SUB-MENU ------------------
            settingsMenuContainer = MenuColumn("SettingsMenuContainer", window.Content);
            tutorialToggleKey = CreateMenuButton("ToggleTutorialBtn", settingsMenuContainer.transform, "TUTORIAL: [ENABLED]", () => ToggleTutorial()).GetComponent<UiKeyState>();
            CreateMenuButton("BackBtn", settingsMenuContainer.transform, "RETURN TO MENU", () => CloseSettingsSubmenu());
    
            settingsMenuContainer.SetActive(false);
            pauseMenuPanel.SetActive(false);
        }
    
        private static GameObject MenuColumn(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var col = go.GetComponent<VerticalLayoutGroup>();
            col.padding = new RectOffset(24, 24, 24, 24); col.spacing = 16;
            col.childControlWidth = col.childControlHeight = true; col.childForceExpandWidth = true; col.childForceExpandHeight = false;
            return go;
        }
    
        private GameObject CreateMenuButton(string name, Transform parent, string labelText, System.Action onClickAction)
        {
            var key = UiKey.Build(parent, labelText, onClickAction);
            key.name = name;
            return key.gameObject;
        }
    }
    
}
