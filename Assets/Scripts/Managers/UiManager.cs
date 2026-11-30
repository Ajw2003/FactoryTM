using Managers;
using Placeables;
using Ui;
using Weapons;
using Nodes;
using EventTypes;
namespace Managers
{
    using System;
    using System.Linq;
    using Code.Scripts.EventSystems;
    using EventTypes.PlayerEvents;
    using Singleton;
    using TMPro;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.Serialization;
    
    public class UiManager : SingletonBase<UiManager>
    {
       [SerializeField] private TMP_Text currentCurrency;
       public TMP_Text CurrentCurrency => currentCurrency;
       
       public GameObject StorePanel;
       public GameObject StatsPanel;
       public GameObject GameOverPanel;
       private bool isGameOver = false;
    
       private float lastCurrencyValue = -1f;
       private Coroutine currencyLerpCoroutine;
       private Coroutine currencyPulseCoroutine;
       
       [SerializeField] private TMP_Text healthText;
       [SerializeField] private TMP_Text staminaText;
       [SerializeField] private GameObject heartObject;
       [SerializeField] private GameObject playerHeartsContainer;
       [SerializeField] private GameObject playerStatsPanel;
       
       public GameObject PlayerStatsPanel => playerStatsPanel;
    
       public GameObject[] Hearts;
       
       private int heartCount;
       private GameObject staminaContainer;
    
       protected override void Awake()
       {
          persistBetweenScenes = false;
          base.Awake();
    
          if (StorePanel == null) StorePanel = GameObject.Find("StorePanel");
          if (StatsPanel == null) StatsPanel = GameObject.Find("StatsPanel");
          if (GameOverPanel == null) GameOverPanel = GameObject.Find("GameOverPanel");
    
          if (healthText == null)
          {
             GameObject go = GameObject.Find("HealthText");
             if (go != null) healthText = go.GetComponent<TMP_Text>();
          }
    
          if (currentCurrency == null)
          {
             GameObject go = GameObject.Find("CurrencyText");
             if (go != null) currentCurrency = go.GetComponent<TMP_Text>();
          }
    
          SetupStaminaUI();

          // Subscribed in Awake, not Start: PlayerController.Start() publishes the initial
          // health value and Unity gives no ordering guarantee between Start() calls.
          EventManager.Instance?.Subscribe(this, (PlayerHealthChangedEvent e) => UpdateHp(e.Health, e.MaxHealth));
       }

       protected override void OnDestroy()
       {
          // HasInstance, not Instance: the Instance getter creates a replacement singleton if one
          // does not exist, which during scene teardown spawns a stray EventManager GameObject.
          if (EventManager.HasInstance)
          {
             EventManager.Instance.UnsubscribeFromAllEvents(this);
          }
          base.OnDestroy();
       }

       private void SetupStaminaUI()
       {
          GameObject staminaGo = GameObject.Find("StaminaText");
          if (staminaGo != null)
          {
             staminaText = staminaGo.GetComponent<TMP_Text>();
             staminaContainer = staminaGo;
             return;
          }
    
          // Create stamina UI dynamically if not found
          if (healthText != null)
          {
             staminaGo = Instantiate(healthText.gameObject, PlayerStatsPanel.transform);
             staminaGo.name = "StaminaText";
             staminaGo.transform.SetParent(PlayerStatsPanel.transform);
             staminaText = staminaGo.GetComponent<TMP_Text>();
             staminaContainer = staminaGo;
             
             RectTransform rt = staminaGo.GetComponent<RectTransform>();
             rt.anchoredPosition += new Vector2(0, -30f); // Position below health
             
             HudTheme.Text(staminaText);
             staminaText.text = "STAMINA: 100 / 100";
             
             staminaContainer.SetActive(false); // Hide until unlocked
          }
       }
    
       public void AdjustHeartContainers(int maxHp)
       {
          if (Hearts == null)
          {
             Hearts = new GameObject[0];
          }
    
          if (Hearts.Length == maxHp) return;
    
          int oldLength = Hearts.Length;
          if (maxHp > oldLength)
          {
             Array.Resize(ref Hearts, maxHp);
             for (int i = oldLength; i < maxHp; i++)
             {
                Hearts[i] = Instantiate(heartObject, playerHeartsContainer.transform);
                HudTheme.Hearts(Hearts[i]);
             }
          }
          else if (maxHp < oldLength)
          {
             for (int i = maxHp; i < oldLength; i++)
             {
                if (Hearts[i] != null)
                {
                   Destroy(Hearts[i]);
                }
             }
             Array.Resize(ref Hearts, maxHp);
          }
       }
    
       public void UpdateHp(int currentHealth, int maxHp)
       {
          AdjustHeartContainers(maxHp);
    
          for (int i = 0; i < maxHp; i++)
          {
             if (Hearts[i] != null)
             {
                Hearts[i].SetActive(i < currentHealth);
             }
          }
       }
    
       public void UpdateStamina(float current, float max)
       {
          if (staminaText != null)
          {
             staminaText.text = $"STAMINA: {Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
          }
       }
    
       public void ShowGameOver()
       {
          if (GameOverPanel != null)
          {
             isGameOver = true; UiState.SetPanel("GameOver", true);
             GameOverPanel.SetActive(true);
             BuildFailureReport();
             HudTheme.Panel(GameOverPanel.transform); // issue #16
             var th = UiTheme.Instance;
             failureHeading.color = th.alarmRed; // after Panel, which would repaint it
             var gs = GameStatsManager.HasInstance ? GameStatsManager.Instance : null;
             failureValues[0].text = $"{(gs != null ? gs.daysSurvived : 0)}";
             failureValues[1].text = $"{(gs != null ? gs.oreMined : 0)}";
             failureValues[2].text = $"${(gs != null ? gs.moneyEarnedToDate : 0):F0}";
             GameOverPanel.transform.SetAsLastSibling();
             Time.timeScale = 0f;
          }
       }
    
       private TMP_Text failureHeading;
       private readonly TMP_Text[] failureValues = new TMP_Text[3];

       // Issue #25: the game over panel becomes a window: red heading, three stats, and the prefab's button as the key.
       private void BuildFailureReport()
       {
          if (failureHeading != null) return;
          var th = UiTheme.Instance;
          var holder = new GameObject("WindowHolder", typeof(RectTransform));
          holder.transform.SetParent(GameOverPanel.transform, false);
          var hrt = (RectTransform)holder.transform;
          hrt.anchorMin = hrt.anchorMax = hrt.pivot = new Vector2(0.5f, 0.5f); hrt.sizeDelta = new Vector2(860f, 620f);
          var window = UiWindow.Build(hrt, "OPERATOR STATUS", false, null, true);
          window.Status.text = "OPERATOR LOST  //  RUN ENDED";
          var col = window.Content.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
          col.padding = new RectOffset(48, 48, 24, 24); col.spacing = 20; col.childAlignment = TextAnchor.MiddleCenter;
          col.childControlWidth = col.childControlHeight = true; col.childForceExpandWidth = true; col.childForceExpandHeight = false;

          TMP_Text Text(Transform parent, string n, string t, TextAlignmentOptions al, Color c)
          {
             var go = new GameObject(n, typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(parent, false);
             var tmp = go.GetComponent<TextMeshProUGUI>(); tmp.text = t; tmp.alignment = al; tmp.enableWordWrapping = false; tmp.raycastTarget = false;
             HudTheme.Text(tmp, c); return tmp;
          }
          failureHeading = Text(window.Content, "FailureHeading", "SYSTEM FAILURE", TextAlignmentOptions.Center, th.alarmRed);
          HudTheme.Heading(failureHeading, th.alarmRed); failureHeading.fontSize = 72;
          failureHeading.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().minHeight = 100;
          string[] labels = { "DAYS SURVIVED", "ORE MINED", "MONEY EARNED" };
          for (int i = 0; i < 3; i++)
          {
             var row = new GameObject("StatRow", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup), typeof(UnityEngine.UI.LayoutElement));
             row.transform.SetParent(window.Content, false); row.GetComponent<UnityEngine.UI.LayoutElement>().minHeight = 56;
             var h = row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>(); h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = true;
             Text(row.transform, "Label", labels[i], TextAlignmentOptions.MidlineLeft, th.detailAmber);
             failureValues[i] = Text(row.transform, "Value" + i, "0", TextAlignmentOptions.MidlineRight, th.textAmber);
          }
          var key = GameOverPanel.transform.Find("RestartButton"); // TRY AGAIN stays the prefab's button
          if (key != null)
          {
             key.SetParent(window.Content, false);
             var le = key.gameObject.AddComponent<UnityEngine.UI.LayoutElement>(); le.minHeight = le.preferredHeight = 64;
             foreach (var t in key.GetComponentsInChildren<TMP_Text>(true)) t.text = "> TRY AGAIN";
          }
       }

       public void RestartGame()
       {
          if (GameStatsManager.HasInstance) { var gs = GameStatsManager.Instance; gs.daysSurvived = 0; gs.oreMined = 0; gs.moneyEarnedToDate = 0f; } // a new run starts from zero (D6)
          isGameOver = false;
          Time.timeScale = 1f;
          SceneManager.LoadScene(SceneManager.GetActiveScene().name);
       }
    
       private void Start()
       {
          Time.timeScale = 1f;
          HudTheme.Text(currentCurrency); HudTheme.Text(healthText);
          if (StorePanel != null) StorePanel.SetActive(false);
          
          if (StatsPanel == null)
          {
             GenerateStatsUI();
          }
          if (StatsPanel != null) StatsPanel.SetActive(false);
    
          if (GameOverPanel != null) GameOverPanel.SetActive(false);
          isGameOver = false;

          // Seed the heart row from the player's current health. PlayerHealthChangedEvent keeps it
          // up to date afterwards, but that event may already have fired before this UI was built
          // (Unity gives no Start()-to-Start() ordering guarantee), so poll the value once here.
          if (PlayerController.Instance != null)
          {
             UpdateHp(PlayerController.Instance.Health, PlayerController.Instance.MaxHealth);
          }
       }

       private void Update()
       {
          if (isGameOver) return;
    
          // Show stamina UI if dodge is unlocked
          if (staminaContainer != null && PlayerController.Instance != null)
          {
             if (PlayerController.Instance.CanDodgeRoll && !staminaContainer.activeSelf)
             {
                staminaContainer.SetActive(true);
             }
          }
       }
    
       public void OpenStore()
       {
          if (StorePanel != null)
          {
             StoreUiScript storeUi = StorePanel.GetComponent<StoreUiScript>();
             if (storeUi != null)
             {
                storeUi.OpenStore();
             }
             else
             {
                StorePanel.SetActive(true);
             }
          }
       }
    
       public void CloseStore()
       {
          if (StorePanel != null)
          {
             StoreUiScript storeUi = StorePanel.GetComponent<StoreUiScript>();
             if (storeUi != null)
             {
                storeUi.CloseStore();
             }
             else
             {
                StorePanel.SetActive(false);
             }
          }
       }
    
       public void OpenStats()
       {
          if (StatsPanel == null) GenerateStatsUI();
    
          if (StatsPanel != null)
          {
             StatsUiScript statsUi = StatsPanel.GetComponent<StatsUiScript>();
             if (statsUi != null)
             {
                statsUi.OpenStats();
             }
             else
             {
                StatsPanel.SetActive(true);
             }
             StatsPanel.transform.SetAsLastSibling();
          }
       }
    
       private void GenerateStatsUI()
       {
          GameObject canvas = GameObject.Find("Canvas");
          if (canvas == null) return;
    
          // A dim layer with a UiWindow in the middle (issue #24); StatsUiScript fills the window content with the rows.
          StatsPanel = new GameObject("StatsPanel", typeof(RectTransform), typeof(UnityEngine.UI.Image));
          StatsPanel.transform.SetParent(HudSafeArea.PanelParent(canvas), false);
    
          RectTransform panelRt = StatsPanel.GetComponent<RectTransform>();
          panelRt.anchorMin = Vector2.zero; // full screen inside the safe area (issue #8)
          panelRt.anchorMax = Vector2.one;
          panelRt.pivot = new Vector2(0.5f, 0.5f);
          panelRt.offsetMin = Vector2.zero;
          panelRt.offsetMax = Vector2.zero;
          StatsPanel.GetComponent<UnityEngine.UI.Image>().color = new Color(0f, 0f, 0f, 0.55f);
    
          var holder = new GameObject("WindowHolder", typeof(RectTransform));
          holder.transform.SetParent(StatsPanel.transform, false);
          var hrt = (RectTransform)holder.transform;
          hrt.anchorMin = hrt.anchorMax = hrt.pivot = new Vector2(0.5f, 0.5f); hrt.sizeDelta = new Vector2(860f, 640f);
          var window = UiWindow.Build(hrt, "RUN STATISTICS", true, () => {
              CloseStats();
              if (PauseManager.IsPaused && PauseManager.Instance != null)
              {
                  PauseManager.Instance.ShowPauseMenuOnly();
              }
          }, true);
          window.Status.text = "LOG 01 // END OF REPORT";
    
          StatsPanel.AddComponent<StatsUiScript>();
       }
    
       public void CloseStats()
       {
          if (StatsPanel != null)
          {
             StatsUiScript statsUi = StatsPanel.GetComponent<StatsUiScript>();
             if (statsUi != null)
             {
                statsUi.CloseStats();
             }
             else
             {
                StatsPanel.SetActive(false);
             }
          }
       }
    
       public void UpdateCurrency(float value)
       {
          if (lastCurrencyValue < 0f)
          {
             // Initial call (e.g. at Start)
             lastCurrencyValue = value;
             if (currentCurrency != null)
             {
                var dollar = "$";
                currentCurrency.text = dollar + value.ToString("F1");
             }
             return;
          }
    
          float delta = value - lastCurrencyValue;
          if (Mathf.Abs(delta) < 0.01f) return;
    
          if (currentCurrency != null)
          {
             if (delta < 0)
             {
                // Subtraction! Spawn beautiful red floating text (coral red)
                SpawnCurrencyFloatingText("-$" + Mathf.Abs(delta).ToString("F1"), new Color(1f, 0.36f, 0.36f, 1f));
                
                // Pulse/shrink currency text
                if (currencyPulseCoroutine != null) StopCoroutine(currencyPulseCoroutine);
                currencyPulseCoroutine = StartCoroutine(PulseCurrencyText(false));
             }
             else
             {
                // Addition! Spawn beautiful green floating text (mint green)
                SpawnCurrencyFloatingText("+$" + delta.ToString("F1"), Ui.HudTheme.Edge(1f));
                
                // Pulse/grow currency text
                if (currencyPulseCoroutine != null) StopCoroutine(currencyPulseCoroutine);
                currencyPulseCoroutine = StartCoroutine(PulseCurrencyText(true));
             }
    
             // Animate number tick counter
             if (currencyLerpCoroutine != null) StopCoroutine(currencyLerpCoroutine);
             currencyLerpCoroutine = StartCoroutine(AnimateCurrencyCounter(lastCurrencyValue, value));
          }
    
          lastCurrencyValue = value;
       }
    
       private System.Collections.IEnumerator PulseCurrencyText(bool isAddition)
       {
          Transform t = currentCurrency.transform;
          Vector3 originalScale = Vector3.one;
          float duration = 0.25f;
          float elapsed = 0f;
          
          while (elapsed < duration)
          {
             elapsed += Time.unscaledDeltaTime;
             float percent = elapsed / duration;
             
             float scaleFactor = 1f;
             if (isAddition)
             {
                if (percent < 0.3f)
                   scaleFactor = Mathf.Lerp(1f, 1.25f, percent / 0.3f);
                else
                   scaleFactor = Mathf.Lerp(1.25f, 1f, (percent - 0.3f) / 0.7f);
             }
             else
             {
                if (percent < 0.3f)
                   scaleFactor = Mathf.Lerp(1f, 0.82f, percent / 0.3f);
                else
                   scaleFactor = Mathf.Lerp(0.82f, 1f, (percent - 0.3f) / 0.7f);
             }
             
             t.localScale = originalScale * scaleFactor;
             yield return null;
          }
          
          t.localScale = originalScale;
       }
    
        private void SpawnCurrencyFloatingText(string text, Color color)
        {
           if (currentCurrency == null) return;
           
           GameObject go = new GameObject("FloatingCurrencyChange", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(UnityEngine.UI.LayoutElement));
           go.transform.SetParent(currentCurrency.transform.parent, false);
    
           UnityEngine.UI.LayoutElement layout = go.GetComponent<UnityEngine.UI.LayoutElement>();
           if (layout != null)
           {
               layout.ignoreLayout = true;
           }
          
          RectTransform rt = go.GetComponent<RectTransform>();
          RectTransform currencyRt = currentCurrency.GetComponent<RectTransform>();
          
          rt.anchorMin = currencyRt.anchorMin;
          rt.anchorMax = currencyRt.anchorMax;
          rt.pivot = currencyRt.pivot;
          
          // Position to the right of the currency text with a nice spacing offset
          rt.anchoredPosition = currencyRt.anchoredPosition + new Vector2(65f, 0f);
          
          TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
          tmp.text = text;
          tmp.color = color;
          tmp.fontSize = currentCurrency.fontSize * 0.9f;
          tmp.font = currentCurrency.font;
          tmp.fontStyle = FontStyles.Bold;
          tmp.alignment = TextAlignmentOptions.Left;
          
          StartCoroutine(AnimateCurrencyFloatingText(rt, tmp));
       }
    
       private System.Collections.IEnumerator AnimateCurrencyFloatingText(RectTransform rect, TextMeshProUGUI textComp)
       {
          float duration = 0.8f;
          float elapsed = 0f;
          Vector2 startPos = rect.anchoredPosition;
          Vector2 endPos = startPos + new Vector2(0f, 45f); // float up 45 units
          
          while (elapsed < duration)
          {
             elapsed += Time.unscaledDeltaTime;
             float t = elapsed / duration;
             
             // Smooth deceleration
             float tEase = t * (2f - t);
             rect.anchoredPosition = Vector2.Lerp(startPos, endPos, tEase);
             
             Color c = textComp.color;
             c.a = Mathf.Lerp(1f, 0f, t);
             textComp.color = c;
             
             if (t < 0.2f)
                rect.localScale = Vector3.Lerp(Vector3.one * 0.8f, Vector3.one * 1.2f, t / 0.2f);
             else
                rect.localScale = Vector3.Lerp(Vector3.one * 1.2f, Vector3.one * 1.0f, (t - 0.2f) / 0.8f);
                
             yield return null;
          }
          
          Destroy(rect.gameObject);
       }
    
       private System.Collections.IEnumerator AnimateCurrencyCounter(float startVal, float endVal)
       {
          float duration = 0.4f;
          float elapsed = 0f;
          
          while (elapsed < duration)
          {
             elapsed += Time.unscaledDeltaTime;
             float t = elapsed / duration;
             
             float tEase = t * (2f - t);
             float currentVal = Mathf.Lerp(startVal, endVal, tEase);
             
             if (currentCurrency != null)
             {
                currentCurrency.text = "$" + currentVal.ToString("F1");
             }
             yield return null;
          }
          
          if (currentCurrency != null)
          {
             currentCurrency.text = "$" + endVal.ToString("F1");
          }
       }
    
        [Header("Alerts")]
        public AudioClip buildingDamageAlertSound;
        public AudioClip outOfAmmoSound;
        public AudioClip noReserveAmmoSound;
    
        public void ShowAmmoAlert(string message, bool isReserve = false)
        {
            AudioClip clipToPlay = isReserve ? noReserveAmmoSound : outOfAmmoSound;
            if (clipToPlay != null && Code.Scripts.Audio.AudioManager.HasInstance)
            {
                Code.Scripts.EventSystems.EventManager.Instance?.Publish(new AudioClipEvent { Clip = clipToPlay, Channel = AudioChannel.Sfx, Volume = 1f, Duration = 0f });
            }
    
            FloatingTextSettings settings = Resources.Load<FloatingTextSettings>("FloatingTextSettings/UiAmmoAlertSettings");
            FloatingTextManager.Instance.Spawn(message, Vector3.zero, settings);
        }
    
        public void ShowBuildingDamageAlert()
        {
            if (buildingDamageAlertSound != null && Code.Scripts.Audio.AudioManager.HasInstance)
            {
                Code.Scripts.EventSystems.EventManager.Instance?.Publish(new AudioClipEvent { Clip = buildingDamageAlertSound, Channel = AudioChannel.Sfx, Volume = 1f, Duration = 0f });
            }
    
            FloatingTextSettings settings = Resources.Load<FloatingTextSettings>("FloatingTextSettings/UiBuildingDamageAlertSettings");
            FloatingTextManager.Instance.Spawn("[!] BUILDINGS UNDER ATTACK! [!]", Vector3.zero, settings);
        }
    
        /// <summary>Failures (isFailure) draw in the theme's alarm red, every other alert in plain amber (ledger K3, K9).</summary>
        public void ShowGeneralAlert(string message, bool isFailure = false)
        {
            FloatingTextSettings settings = Resources.Load<FloatingTextSettings>("FloatingTextSettings/UiGeneralAlertSettings");
            FloatingTextManager.Instance.Spawn(message, Vector3.zero, settings, HudTheme.AlertColor(isFailure));
        }
    }
    
}


