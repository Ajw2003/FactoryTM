using Managers;
using Placeables;
using Ui;
using Weapons;
using Nodes;
using EventTypes;
using Code.Scripts.Interfaces.EventTypes;
namespace Managers
{
    using System;
    using System.Collections;
    using Code.Scripts.EventSystems;
    using Singleton;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;
    using DG.Tweening;
    
    public enum DialoguePositionMode
    {
        DefaultBottom,
        AboveHotbar,
        PlacementTop,
        ShopLeftTop
    }
    
    public class DialogueManager : SingletonBase<DialogueManager>
    {
        public event Action OnDialogueEnded;
        public Func<bool> CanAdvanceDialogue;
        public DialogueSO currentDialogue;
        public int currentDialogueIndex;
        public float delayBetweenCharacters;
        public string currentDialogueText;
        
        private bool _currentlyWriting;
        private Coroutine _currentCoroutine;
        
        private GameObject dialogueBox;
        private bool _canWrite;
        private TMP_Text text;
        private TMP_Text speakerText;
        private TMP_Text promptText;
        
        private bool isDialogueActive = false;
        public bool IsDialogueActive => isDialogueActive;

        // The dialogue the player last dismissed with Space. Objective refreshes fire on every
        // inventory/currency change (mining an ore, selling an item), and each one calls
        // DisplayTutorialObjective; without this the box reopens on the next pickup.
        private DialogueSO dismissedDialogue;
    
        protected override void Awake()
        {
            base.Awake();
            CreateDialogueUIProgrammatically();
        }
    
        private void Start()
        {
            EventManager.Instance?.Subscribe(this, (PlayerAdvanceDialogueEvent e) => OnAdvanceDialoguePressed());
            bool playTutorial = PlayerPrefs.GetInt("PlayTutorial", 1) == 1;
            if (!playTutorial)
            {
                ToggleUi(false);
            }
            else
            {
                ToggleUi(false);
            }
        }
    
    
        // Issue #8: the box sits above the panels and covers their buttons, so it is invisible and
        // untouchable while one is open. A CanvasGroup (not SetActive) keeps its text and typing intact.
        private void HideUnderFullScreenPanels()
        {
            if (dialogueBox == null) return;
            var ui = UiManager.HasInstance ? UiManager.Instance : null;
            bool panelOpen = PauseManager.IsPaused
                || (UpgradeUi.HasInstance && UpgradeUi.Instance.IsOpen)
                || (BuildingUiManager.HasInstance && BuildingUiManager.Instance.IsPanelOpen) // issue #22: the building window would sit under the box
                || (ui != null && ((ui.StorePanel != null && ui.StorePanel.activeInHierarchy)
                    || (ui.StatsPanel != null && ui.StatsPanel.activeInHierarchy)
                    || (ui.GameOverPanel != null && ui.GameOverPanel.activeInHierarchy)));
            var group = dialogueBox.GetComponent<CanvasGroup>();
            if (group == null) group = dialogueBox.AddComponent<CanvasGroup>();
            group.alpha = panelOpen ? 0f : 1f;
            group.blocksRaycasts = !panelOpen;
        }

        private IEnumerator DialogueCoroutine()
        {
            _canWrite = true;
            _currentlyWriting = true;
    
            if (dialogueBox != null && !dialogueBox.activeSelf)
            {
                dialogueBox.SetActive(true);
            }
            if (text != null) text.text = "";
            foreach (var character in currentDialogueText)
            {
                yield return new WaitForSeconds(delayBetweenCharacters);
                if (text != null) text.text += character;
            }
    
            _currentlyWriting = false;
        }
    
        private void SetDialogue()
        {
            if (currentDialogue == null || currentDialogue.dialogues == null || currentDialogue.dialogues.Length == 0) return;
            
            currentDialogueText = TouchText(currentDialogue.dialogues[currentDialogueIndex].text);
            text.text = null;
    
            if (speakerText != null)
            {
                var currentType = currentDialogue.dialogues[currentDialogueIndex].type;
                if (currentType != DialogueType.None)
                {
                    speakerText.text = currentType.ToString().ToUpper() + " // TRANSMISSION";
                }
                else
                {
                    speakerText.text = "SYSTEM // INCOMING TRANSMISSION";
                }
            }
        }
    
    
    
        private void IncrementDialogueIndex()
        {
            if (_currentlyWriting)
            {
                StopCoroutine(_currentCoroutine);
                text.text = null;
                text.text = currentDialogueText;
                _currentlyWriting = false;
                return;
            }
    
            if (_currentCoroutine != null)
            {
                StopCoroutine(_currentCoroutine);
            }
            if (currentDialogueIndex + 1 >= currentDialogue.dialogues.Length)
            {
                DialogueSO oldDialogue = currentDialogue;
                OnDialogueEnded?.Invoke();
                if (currentDialogue == oldDialogue)
                {
                    ToggleUi(false);
                }
                return;
            }
            var newIndex = currentDialogueIndex + 1;
            currentDialogueIndex = newIndex;
            SetDialogue();
            _currentCoroutine = StartCoroutine(DialogueCoroutine());
        }
    
        private void Update()
        {
            HideUnderFullScreenPanels();
            if (PauseManager.IsPaused) return;
    
            bool playTutorial = PlayerPrefs.GetInt("PlayTutorial", 1) == 1;
            if (!playTutorial)
            {
                if (isDialogueActive)
                {
                    ToggleUi(false);
                }
                return;
            }
    
            if (isDialogueActive)
            {
                bool isStoreOpen = StoreUiScript.HasInstance && StoreUiScript.Instance.gameObject.activeInHierarchy;
                bool isBuildingOpen = BuildingUiManager.HasInstance && BuildingUiManager.Instance.IsPanelOpen;
                
                if (isStoreOpen || isBuildingOpen)
                {
                    DialoguePositionMode targetMode = isStoreOpen ? DialoguePositionMode.ShopLeftTop : DialoguePositionMode.PlacementTop;
                    if (dialogueBox != null && !dialogueBox.activeSelf)
                    {
                        dialogueBox.SetActive(true);
                        SetPositionMode(targetMode, true);
                        ReplayCurrentDialogue();
                    }
                    else
                    {
                        if (currentPositionMode != targetMode)
                        {
                            SetPositionMode(targetMode);
                        }
                        if (dialogueBox != null)
                        {
                            dialogueBox.transform.SetAsLastSibling();
                        }
                    }
                }
                else
                {
                    if (dialogueBox != null && !dialogueBox.activeSelf)
                    {
                        dialogueBox.SetActive(true);
                        SetPositionMode(DialoguePositionMode.PlacementTop, true);
                        ReplayCurrentDialogue();
                    }
                    else
                    {
                        if (currentPositionMode != DialoguePositionMode.PlacementTop)
                        {
                            SetPositionMode(DialoguePositionMode.PlacementTop);
                        }
                        if (dialogueBox != null)
                        {
                            dialogueBox.transform.SetAsLastSibling();
                        }
                    }
                }
            }
    
        }

        // Touch has no E key: tutorial text that names it points at USE or a tap instead.
        private static string TouchText(string s)
        {
            if (string.IsNullOrEmpty(s) || !TouchControls.TouchActive) return s;
            return s.Replace("Hover Coal deposits and hold [E] to mine", "Tap a Coal deposit or press USE to mine").Replace("[E]", "USE");
        }

        private void OnAdvanceDialoguePressed()
        {
            if (!_canWrite) return;
            if (CanAdvanceDialogue != null && !CanAdvanceDialogue()) return;

            IncrementDialogueIndex();
            _canWrite = true;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (EventManager.HasInstance) EventManager.Instance.Unsubscribe<PlayerAdvanceDialogueEvent>(this);
        }
    
        public void ToggleUi(bool enabled)
        {
            if (dialogueBox == null) return;
            
            switch (enabled)
            {
                case false :
                    // Remember what was on screen when it was dismissed, so a routine objective
                    // refresh doesn't pop the same dialogue straight back open.
                    dismissedDialogue = currentDialogue;
                    _canWrite = false;
                    isDialogueActive = false; UiState.SetPanel("Dialogue", false);
                    if (text != null) text.text = null;
                    dialogueBox.SetActive(false);
                    _currentlyWriting = false;
                    if (_currentCoroutine != null) StopCoroutine(_currentCoroutine);
                    break;
                case true :
                    isDialogueActive = true; UiState.SetPanel("Dialogue", true);
                    currentDialogueIndex = 0;
                    SetDialogue();
                    
                    bool isStoreOpen = StoreUiScript.HasInstance && StoreUiScript.Instance.gameObject.activeInHierarchy;
                    bool isBuildingOpen = BuildingUiManager.HasInstance && BuildingUiManager.Instance.IsPanelOpen;
                    bool wasActive = dialogueBox.activeSelf;
                    
                    DialoguePositionMode mode = DialoguePositionMode.PlacementTop;
                    if (isStoreOpen) mode = DialoguePositionMode.ShopLeftTop;
                    else if (isBuildingOpen) mode = DialoguePositionMode.PlacementTop;
                    
                    dialogueBox.SetActive(true);
                    if (!wasActive)
                    {
                        SetPositionMode(mode, true);
                        dialogueBox.transform.localScale = new Vector3(1f, 0.05f, 1f);
                        dialogueBox.transform.DOScaleY(1f, 0.2f).SetUpdate(true);
                    }
                    else 
                    {
                        SetPositionMode(mode);
                    }
                    if (_currentCoroutine != null) StopCoroutine(_currentCoroutine);
                    _currentCoroutine = StartCoroutine(DialogueCoroutine());
                    _canWrite = true;
                    break;
            }
        }
    
        public void ReplayCurrentDialogue()
        {
            if (!isDialogueActive || currentDialogue == null) return;
            
            if (_currentCoroutine != null) StopCoroutine(_currentCoroutine);
            _currentCoroutine = StartCoroutine(DialogueCoroutine());
        }
    
        private void CreateDialogueUIProgrammatically()
        {
            GameObject canvasGo = GameObject.Find("HUD Canvas");
            if (canvasGo == null) canvasGo = GameObject.Find("Canvas");
            if (canvasGo == null) canvasGo = FindFirstObjectByType<Canvas>()?.gameObject;
    
            if (canvasGo == null)
            {
                Debug.LogError("DialogueManager: No Canvas found to attach Dialogue UI!");
                return;
            }
    
            // Dialogue Box
            dialogueBox = new GameObject("DialoguePanel_Programmatic", typeof(RectTransform), typeof(Image));
            dialogueBox.transform.SetParent(HudSafeArea.PanelParent(canvasGo), false);
    
            RectTransform panelRt = dialogueBox.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0f);
            panelRt.anchorMax = new Vector2(0.5f, 0f);
            panelRt.pivot = new Vector2(0.5f, 0f);
            panelRt.anchoredPosition = new Vector2(0f, 20f);
            panelRt.sizeDelta = new Vector2(880f, 180f);
    
            Image panelImg = dialogueBox.GetComponent<Image>();
            panelImg.color = Ui.HudTheme.Fill(0.95f);
            panelImg.raycastTarget = true; // a tap on the box advances (touch has no Space)
            dialogueBox.AddComponent<Button>().onClick.AddListener(() => EventManager.Instance?.Publish(new PlayerAdvanceDialogueEvent()));
    
            Outline outline = dialogueBox.AddComponent<Outline>();
            outline.effectColor = Ui.HudTheme.Edge(0.8f);
            outline.effectDistance = new Vector2(3f, -3f);
    
            // Grid lines overlay
            GameObject gridGo = new GameObject("GridLines", typeof(RectTransform), typeof(Image));
            gridGo.transform.SetParent(dialogueBox.transform, false);
            RectTransform gridRt = gridGo.GetComponent<RectTransform>();
            gridRt.anchorMin = Vector2.zero;
            gridRt.anchorMax = Vector2.one;
            gridRt.offsetMin = Vector2.zero;
            gridRt.offsetMax = Vector2.zero;
            Image gridImg = gridGo.GetComponent<Image>();
            gridImg.color = Ui.HudTheme.Edge(0.05f);
            gridImg.raycastTarget = false;
    
            // Scanline overlay
            GameObject scanlineGo = new GameObject("Scanline", typeof(RectTransform), typeof(Image));
            scanlineGo.transform.SetParent(dialogueBox.transform, false);
            RectTransform scanlineRt = scanlineGo.GetComponent<RectTransform>();
            scanlineRt.anchorMin = new Vector2(0f, 0.95f);
            scanlineRt.anchorMax = new Vector2(1f, 1f);
            scanlineRt.offsetMin = Vector2.zero;
            scanlineRt.offsetMax = Vector2.zero;
            Image scanlineImg = scanlineGo.GetComponent<Image>();
            scanlineImg.color = Ui.HudTheme.Edge(0.08f);
            scanlineImg.raycastTarget = false;
    
            // Scanline animation
            scanlineRt.anchorMin = new Vector2(0f, 1f);
            scanlineRt.anchorMax = new Vector2(1f, 1.05f);
            scanlineRt.DOAnchorMin(new Vector2(0f, -0.05f), 3f).SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart).SetUpdate(true);
            scanlineRt.DOAnchorMax(new Vector2(1f, -0.01f), 3f).SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart).SetUpdate(true);
    
            // Speaker Label
            GameObject speakerGo = new GameObject("SpeakerText", typeof(RectTransform), typeof(TextMeshProUGUI));
            speakerGo.transform.SetParent(dialogueBox.transform, false);
            RectTransform speakerRt = speakerGo.GetComponent<RectTransform>();
            speakerRt.anchorMin = new Vector2(0f, 0.8f);
            speakerRt.anchorMax = new Vector2(1f, 1f);
            speakerRt.offsetMin = new Vector2(25f, 0f);
            speakerRt.offsetMax = new Vector2(-25f, -5f);
    
            speakerText = speakerGo.GetComponent<TextMeshProUGUI>();
            speakerText.fontSize = 32;
            speakerText.fontStyle = FontStyles.Bold;
            speakerText.color = Ui.HudTheme.Edge(1f);
            speakerText.alignment = TextAlignmentOptions.MidlineLeft;
            speakerText.raycastTarget = false;
    
            // Main Text
            GameObject textGo = new GameObject("MainText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(dialogueBox.transform, false);
            RectTransform textRt = textGo.GetComponent<RectTransform>();
            textRt.anchorMin = new Vector2(0f, 0.18f);
            textRt.anchorMax = new Vector2(1f, 0.8f);
            textRt.offsetMin = new Vector2(30f, 5f);
            textRt.offsetMax = new Vector2(-30f, -5f);
    
            text = textGo.GetComponent<TextMeshProUGUI>();
            text.fontSize = 36;
            text.color = Ui.HudTheme.Edge(1f);
            text.alignment = TextAlignmentOptions.TopLeft;
            text.enableWordWrapping = true;
            text.enableAutoSizing = true; // long lines shrink to fit the box instead of overflowing
            text.fontSizeMax = 36; text.fontSizeMin = 22;
            text.text = "";
            text.raycastTarget = false;
    
            // Continue prompt
            GameObject promptGo = new GameObject("PromptText", typeof(RectTransform), typeof(TextMeshProUGUI));
            promptGo.transform.SetParent(dialogueBox.transform, false);
            RectTransform promptRt = promptGo.GetComponent<RectTransform>();
            promptRt.anchorMin = new Vector2(0.5f, 0f);
            promptRt.anchorMax = new Vector2(1f, 0.18f);
            promptRt.offsetMin = new Vector2(0f, 5f);
            promptRt.offsetMax = new Vector2(-30f, 0f);
    
            promptText = promptGo.GetComponent<TextMeshProUGUI>();
            promptText.fontSize = 32;
            promptText.fontStyle = FontStyles.Italic;
            promptText.color = Ui.HudTheme.Edge(0.6f);
            promptText.alignment = TextAlignmentOptions.MidlineRight;
            promptText.raycastTarget = false;
    
            StartCoroutine(BlinkPromptCursor());
            HudTheme.Panel(dialogueBox.transform); // issue #16
    
            dialogueBox.SetActive(false);
        }
    
        private DialoguePositionMode currentPositionMode = DialoguePositionMode.DefaultBottom;
        private bool hasPositionInitialized = false;
    
        public void SetPositionMode(DialoguePositionMode mode, bool force = false)
        {
            if (dialogueBox == null) return;
            if (hasPositionInitialized && currentPositionMode == mode && !force) return;
    
            currentPositionMode = mode;
            hasPositionInitialized = true;
    
            Vector2 targetAnchorMin = new Vector2(0.5f, 0f);
            Vector2 targetAnchorMax = new Vector2(0.5f, 0f);
            Vector2 targetPivot = new Vector2(0.5f, 0f);
            Vector2 targetAnchoredPosition = new Vector2(0f, 20f);
            Vector2 targetSizeDelta = new Vector2(880f, 180f);
    
            switch (mode)
            {
                case DialoguePositionMode.DefaultBottom:
                    targetAnchorMin = new Vector2(0.5f, 0f);
                    targetAnchorMax = new Vector2(0.5f, 0f);
                    targetPivot = new Vector2(0.5f, 0f);
                    targetAnchoredPosition = new Vector2(0f, 20f);
                    targetSizeDelta = new Vector2(880f, 180f);
                    break;
                case DialoguePositionMode.AboveHotbar:
                    targetAnchorMin = new Vector2(0.5f, 0f);
                    targetAnchorMax = new Vector2(0.5f, 0f);
                    targetPivot = new Vector2(0.5f, 0f);
                    targetAnchoredPosition = new Vector2(0f, 160f);
                    targetSizeDelta = new Vector2(880f, 180f);
                    break;
                case DialoguePositionMode.PlacementTop:
                    targetAnchorMin = new Vector2(0.5f, 1f);
                    targetAnchorMax = new Vector2(0.5f, 1f);
                    targetPivot = new Vector2(0.5f, 1f);
                    targetAnchoredPosition = new Vector2(0f, -60f); // below the one-line objectives strip (TutorialManager)
                    targetSizeDelta = new Vector2(880f, 180f);
                    break;
                case DialoguePositionMode.ShopLeftTop:
                    targetAnchorMin = new Vector2(0.5f, 0f);
                    targetAnchorMax = new Vector2(0.5f, 0f);
                    targetPivot = new Vector2(0.5f, 0f);
                    targetAnchoredPosition = new Vector2(0f, 20f);
                    targetSizeDelta = new Vector2(880f, 180f);
                    break;
            }
    
            RectTransform rt = dialogueBox.GetComponent<RectTransform>();
            rt.DOComplete();
            rt.DOAnchorMin(targetAnchorMin, 0.35f).SetUpdate(true);
            rt.DOAnchorMax(targetAnchorMax, 0.35f).SetUpdate(true);
            rt.DOPivot(targetPivot, 0.35f).SetUpdate(true);
            rt.DOAnchorPos(targetAnchoredPosition, 0.35f).SetUpdate(true);
            rt.DOSizeDelta(targetSizeDelta, 0.35f).SetUpdate(true);
        }
    
        private IEnumerator BlinkPromptCursor()
        {
            bool showCursor = true;
            while (true)
            {
                if (promptText != null)
                {
                    if (_canWrite)
                    {
                        string verb = TouchControls.TouchActive ? "TAP" : "PRESS SPACE"; promptText.text = $"{verb} TO CONTINUE " + (showCursor ? "[#]" : "[ ]");
                    }
                    else
                    {
                        promptText.text = showCursor ? "SYSTEM ACTIVE [#]" : "SYSTEM ACTIVE [ ]";
                    }
                }
                showCursor = !showCursor;
                yield return new WaitForSecondsRealtime(0.4f);
            }
        }
    
        public void DisplayTutorialObjective(DialogueSO dialogueSO, string overrideText)
        {
            if (dialogueSO == null) return;
    
            bool isNewDialogue = (currentDialogue != dialogueSO);
            if (isNewDialogue) dismissedDialogue = null;

            currentDialogue = dialogueSO;
            currentDialogueIndex = 0;
            currentDialogueText = TouchText(overrideText);
    
            if (speakerText != null)
            {
                speakerText.text = "MISSION OBJECTIVES //";
            }
    
            if (!isDialogueActive)
            {
                // Player dismissed this exact objective already - update the text silently rather
                // than reopening the box. A genuinely new objective clears the flag above.
                if (dialogueSO == dismissedDialogue) return;

                isDialogueActive = true; // not a pop-up: objectives sit top middle and the touch controls stay up (ledger K11)
                if (dialogueBox != null)
                {
                    dialogueBox.SetActive(true);
                    SetPositionMode(DialoguePositionMode.PlacementTop, true);
                    
                    // CRT flicker opening effect
                    dialogueBox.transform.localScale = new Vector3(1f, 0.05f, 1f);
                    dialogueBox.transform.DOScaleY(1f, 0.2f).SetUpdate(true);
                }
                _canWrite = false;
                if (_currentCoroutine != null) StopCoroutine(_currentCoroutine);
                _currentCoroutine = StartCoroutine(DialogueCoroutine());
            }
            else
            {
                if (isNewDialogue)
                {
                    _canWrite = false;
                    if (_currentCoroutine != null) StopCoroutine(_currentCoroutine);
                    _currentCoroutine = StartCoroutine(DialogueCoroutine());
                }
                else if (!_currentlyWriting)
                {
                    if (text != null) text.text = TouchText(overrideText);
                }
            }
        }
    }
    
}


