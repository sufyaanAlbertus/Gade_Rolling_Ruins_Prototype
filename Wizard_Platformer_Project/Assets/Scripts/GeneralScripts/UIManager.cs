using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Screens")]
    public GameObject mainMenuPanel;
    public GameObject playerUIPanel;
    public GameObject endGamePanel;

    [Header("Level Chooser")]
    public GameObject levelChooserPanel;

    [Header("Main Menu")]
    public Button playButton;
    public Button quitButtonMain;

    [Header("Scene Names — must match Build Settings exactly")]
    public string beginnerSceneName = "BeginnerLevel";
    public string advancedSceneName = "AdvanceLevel";
    public string expertSceneName = "ExpertLevel";

    [Header("Player HUD")]
    public TextMeshProUGUI coinText;
    public Image coinIcon;
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI timerText;

    [Header("Lives UI")]
    public Image heartIcon;
    public TextMeshProUGUI livesText;

    [Header("Key HUD")]
    public GameObject keySection;
    public Image keyIcon;
    public TextMeshProUGUI keyLabel;
    public Sprite keyLockedSprite;
    public Sprite keyCollectedSprite;

    [Header("Dialogue UI")]
    public GameObject dialoguePanel;
    public Image dialogueIconImage;
    public TextMeshProUGUI dialogueAlertNameText;
    public TextMeshProUGUI dialogueBodyText;
    public Button dialogueNextButton;
    public Sprite dialogueDefaultIcon;

    [Header("Controls UI")]
    public GameObject controlsPanel;
    public Button closeControlsButton;

    [Header("End Game Screen")]
    public TextMeshProUGUI endTitleText;
    public TextMeshProUGUI endScoreText;
    public TextMeshProUGUI endCoinsText;
    public TextMeshProUGUI endTimeText;
    public Button restartButton;
    public Button mainMenuButtonEnd;
    public Button quitButtonEnd;

    private PlayerControls _controls;
    private bool _controlsVisible = false;

    private void Awake()
    {
        Instance = this;
        HideAllPanels();
        _controls = new PlayerControls();
    }

    private void OnEnable()
    {
        _controls.Enable();
        _controls.Player.Show.performed += OnToggleControls;
    }

    private void OnDisable()
    {
        _controls.Player.Show.performed -= OnToggleControls;
        _controls.Disable();
    }

    private void Start()
    {
        playButton?.onClick.AddListener(() => ShowLevelChooser());
        quitButtonMain?.onClick.AddListener(() => GameManager.Instance?.QuitGame());
        restartButton?.onClick.AddListener(OnRestartClicked);
        mainMenuButtonEnd?.onClick.AddListener(OnMainMenuClicked);
        quitButtonEnd?.onClick.AddListener(() => GameManager.Instance?.QuitGame());
        dialogueNextButton?.onClick.AddListener(() => DialogueManager.Instance?.ShowNext());
        closeControlsButton?.onClick.AddListener(() => HideControls());

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnCoinsChanged += UpdateCoins;
            GameManager.Instance.OnScoreChanged += UpdateScore;
            GameManager.Instance.OnLivesChanged += UpdateLives;
            GameManager.Instance.OnTimeChanged += UpdateTimer;
        }

        ResetTextValues();
        if (controlsPanel != null) controlsPanel.SetActive(false);
    }

    // Hide all UI, show loading panel, then action
    private void OnRestartClicked()
    {
        HideAllPanels();
        LoadingScreen.Instance?.ShowPanel();
        GameManager.Instance?.RestartGame();
    }

    private void OnMainMenuClicked()
    {
        HideAllPanels();
        LoadingScreen.Instance?.ShowPanel();
        GameManager.Instance?.ReturnToMainMenu();
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnCoinsChanged -= UpdateCoins;
            GameManager.Instance.OnScoreChanged -= UpdateScore;
            GameManager.Instance.OnLivesChanged -= UpdateLives;
            GameManager.Instance.OnTimeChanged -= UpdateTimer;
        }
        if (Instance == this) Instance = null;
    }

    // -----------------------------------------------------------------------
    // Level Chooser
    // -----------------------------------------------------------------------

    public void ShowLevelChooser()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (levelChooserPanel != null) levelChooserPanel.SetActive(true);
    }

    public void HideLevelChooser()
    {
        if (levelChooserPanel != null) levelChooserPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
    }

    public void LoadBeginner()
    {
        SFXManager.Instance?.Play("ui_click");
        HideAllPanels();
        GameManager.Instance?.LoadLevel(beginnerSceneName);
    }

    public void LoadAdvanced()
    {
        SFXManager.Instance?.Play("ui_click");
        HideAllPanels();
        GameManager.Instance?.LoadLevel(advancedSceneName);
    }

    public void LoadExpert()
    {
        SFXManager.Instance?.Play("ui_click");
        HideAllPanels();
        GameManager.Instance?.LoadLevel(expertSceneName);
    }

    // -----------------------------------------------------------------------
    // Controls panel
    // -----------------------------------------------------------------------

    private void OnToggleControls(InputAction.CallbackContext ctx)
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsRunning()) return;
        if (IsDialogueVisible) return;
        if (_controlsVisible) HideControls();
        else ShowControls();
    }

    public void ShowControls()
    {
        if (controlsPanel == null) return;
        controlsPanel.SetActive(true);
        _controlsVisible = true;
        Time.timeScale = 0f;
    }

    public void HideControls()
    {
        if (controlsPanel == null) return;
        controlsPanel.SetActive(false);
        _controlsVisible = false;
        if (!IsDialogueVisible) Time.timeScale = 1f;
    }

    // -----------------------------------------------------------------------
    // Screen control
    // -----------------------------------------------------------------------

    public void ShowMainMenu()
    {
        HideAllPanels();
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        ResetTextValues();
        ResetKeyIcon();
    }

    public void ShowPlayerUI()
    {
        HideAllPanels();
        if (playerUIPanel != null) playerUIPanel.SetActive(true);
        ResetKeyIcon();

        if (GameManager.Instance != null)
        {
            UpdateCoins(GameManager.Instance.GetCoins());
            UpdateScore(GameManager.Instance.GetScore());
            UpdateLives(GameManager.Instance.GetLives());
            UpdateTimer(GameManager.Instance.GetTime());
        }
    }

    public void ShowEndGameScreen(int score, int coins, string formattedTime)
    {
        HideAllPanels();
        if (endGamePanel != null) endGamePanel.SetActive(true);
        if (endTitleText != null) endTitleText.text = "GAME OVER";
        if (endScoreText != null) endScoreText.text = "Score: " + score;
        if (endCoinsText != null) endCoinsText.text = "Coins: " + coins;
        if (endTimeText != null) endTimeText.text = "Time: " + formattedTime;
    }

    public void HideAllPanels()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (playerUIPanel != null) playerUIPanel.SetActive(false);
        if (endGamePanel != null) endGamePanel.SetActive(false);
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (levelChooserPanel != null) levelChooserPanel.SetActive(false);
        if (controlsPanel != null) controlsPanel.SetActive(false);
        _controlsVisible = false;
        Time.timeScale = 1f;
    }

    private void ResetTextValues()
    {
        if (coinText != null) coinText.text = "0";
        if (scoreText != null) scoreText.text = "Score: 0";
        if (timerText != null) timerText.text = "00:00";
        if (livesText != null) livesText.text = "3";
    }

    private void UpdateCoins(int count) { if (coinText != null) coinText.text = count.ToString(); }
    private void UpdateScore(int score) { if (scoreText != null) scoreText.text = "Score: " + score; }
    private void UpdateLives(int lives)
    {
        if (livesText != null) livesText.text = lives.ToString();
        if (heartIcon != null) heartIcon.color = lives > 0 ? Color.red : Color.gray;
    }
    private void UpdateTimer(float time)
    {
        if (timerText != null && GameManager.Instance != null)
            timerText.text = GameManager.Instance.FormatTime(time);
    }

    public void ShowKeyCollected()
    {
        if (keyIcon != null && keyCollectedSprite != null)
            keyIcon.sprite = keyCollectedSprite;
        SetKeyAlpha(1f);
        if (keyLabel != null) keyLabel.text = "KEY";
        if (keySection != null) StartCoroutine(PunchScale(keySection.transform));
    }

    private void ResetKeyIcon()
    {
        if (keyIcon != null && keyLockedSprite != null)
            keyIcon.sprite = keyLockedSprite;
        SetKeyAlpha(0.35f);
        if (keyLabel != null) keyLabel.text = "KEY";
    }

    private void SetKeyAlpha(float a)
    {
        if (keyIcon == null) return;
        Color c = keyIcon.color; c.a = a; keyIcon.color = c;
    }

    public void DisplayDialogue(DialogueItem item)
    {
        if (dialoguePanel == null) return;
        if (dialogueAlertNameText != null) dialogueAlertNameText.text = item.alertName;
        if (dialogueBodyText != null) dialogueBodyText.text = item.dialogue;

        Sprite icon = Resources.Load<Sprite>("DialogueIcons/" + item.iconName);
        if (dialogueIconImage != null)
            dialogueIconImage.sprite = icon != null ? icon : dialogueDefaultIcon;

        dialoguePanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void HideDialogue()
    {
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (!_controlsVisible) Time.timeScale = 1f;
    }

    public bool IsDialogueVisible =>
        dialoguePanel != null && dialoguePanel.activeSelf;

    private System.Collections.IEnumerator PunchScale(Transform target)
    {
        Vector3 original = target.localScale;
        Vector3 big = original * 1.35f;
        float duration = 0.12f;
        float t = 0f;

        while (t < duration)
        {
            target.localScale = Vector3.Lerp(original, big, t / duration);
            t += Time.unscaledDeltaTime; yield return null;
        }
        t = 0f;
        while (t < duration)
        {
            target.localScale = Vector3.Lerp(big, original, t / duration);
            t += Time.unscaledDeltaTime; yield return null;
        }
        target.localScale = original;
    }
}