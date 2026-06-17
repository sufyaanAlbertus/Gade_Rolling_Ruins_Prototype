using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class LoadingScreen : MonoBehaviour
{
    public static LoadingScreen Instance { get; private set; }

    [Header("Loading UI — drag children here")]
    public GameObject loadingPanel;
    public TextMeshProUGUI loadingText;
    public Slider progressBar;
    public TextMeshProUGUI tipText;

    public string[] tips = new string[]
    {
        "Tip: pull the lever to activate the platform!",
        "Tip: hit the boss 3 times to defeat it!",
        "Tip: collect the key before the exit unlocks!",
        "Tip: step on checkpoints to save your progress!",
        "Tip: right click or right trigger to shoot!",
        "Tip: the boss speeds up at half health!",
        "Tip: collect coins to boost your score!",
        "Tip: talk to NPCs to learn how each level works!"
    };

    [Header("Timing")]
    public float minDisplayTime = 2f;
    public float fakeProgressTime = 2f;
    public float fadeOutDuration = 0.4f;

    private CanvasGroup _cg;
    private bool _isLoading = false;

    public bool IsLoading => _isLoading;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (loadingPanel != null)
        {
            _cg = loadingPanel.GetComponent<CanvasGroup>();
            if (_cg == null) _cg = loadingPanel.AddComponent<CanvasGroup>();
            _cg.alpha = 0f;
            loadingPanel.SetActive(false);
        }
        else
        {
            Debug.LogError("[LoadingScreen] loadingPanel is NULL! Drag the white panel GO into the Loading Panel field.");
        }
    }

    private void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; }
    private void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartCoroutine(ForceHideAfterDelay());
    }

    private IEnumerator ForceHideAfterDelay()
    {
        yield return new WaitForSecondsRealtime(2f);
        if (!_isLoading && loadingPanel != null && loadingPanel.activeSelf)
        {
            loadingPanel.SetActive(false);
            if (_cg != null) _cg.alpha = 0f;
            SetPlayerMovement(true);
        }
    }

    public void ShowPanel()
    {
        if (loadingPanel == null)
        {
            Debug.LogError("[LoadingScreen] loadingPanel is NULL — check Inspector!");
            return;
        }

        if (_cg == null)
        {
            _cg = loadingPanel.GetComponent<CanvasGroup>();
            if (_cg == null) _cg = loadingPanel.AddComponent<CanvasGroup>();
        }

        if (tipText != null && tips.Length > 0)
            tipText.text = tips[Random.Range(0, tips.Length)];
        if (loadingText != null) loadingText.text = "0%";
        if (progressBar != null) progressBar.value = 0f;

        _cg.alpha = 1f;
        _cg.blocksRaycasts = false;
        loadingPanel.SetActive(true);

        Canvas c = loadingPanel.GetComponentInParent<Canvas>();
        if (c != null) c.gameObject.SetActive(true);

        SetPlayerMovement(false);
        Debug.Log("[LoadingScreen] Panel shown.");
    }

    public void LoadScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("[LoadingScreen] Empty scene name!"); return;
        }
        if (_isLoading)
        {
            Debug.LogWarning("[LoadingScreen] Already loading."); return;
        }

        bool found = false;
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string n = System.IO.Path.GetFileNameWithoutExtension(
                SceneUtility.GetScenePathByBuildIndex(i));
            if (n == sceneName) { found = true; break; }
        }
        if (!found)
        {
            Debug.LogError($"[LoadingScreen] '{sceneName}' not in Build Settings! Available:");
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
                Debug.LogError($"  [{i}] {System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i))}");
            return;
        }

        ShowPanel();
        StartCoroutine(LoadRoutine(sceneName));
    }

    private IEnumerator LoadRoutine(string sceneName)
    {
        _isLoading = true;

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        if (op == null)
        {
            _isLoading = false;
            if (loadingPanel != null) loadingPanel.SetActive(false);
            SetPlayerMovement(true);
            yield break;
        }
        op.allowSceneActivation = false;

        float elapsed = 0f;
        float displayedPct = 0f;

        while (elapsed < minDisplayTime || displayedPct < 0.99f)
        {
            elapsed += Time.unscaledDeltaTime;
            float real = Mathf.Clamp01(op.progress / 0.9f);
            float fake = Mathf.Clamp01(elapsed / fakeProgressTime) * 0.85f;
            float target = (op.progress >= 0.9f && elapsed >= minDisplayTime)
                           ? 1f : Mathf.Max(real, fake);

            displayedPct = Mathf.MoveTowards(displayedPct, target, Time.unscaledDeltaTime * 0.4f);

            if (progressBar != null) progressBar.value = displayedPct;
            if (loadingText != null) loadingText.text = Mathf.RoundToInt(displayedPct * 100f) + "%";
            yield return null;
        }

        if (progressBar != null) progressBar.value = 1f;
        if (loadingText != null) loadingText.text = "100%";
        yield return new WaitForSecondsRealtime(0.2f);

        op.allowSceneActivation = true;
        while (!op.isDone) yield return null;

        yield return null;
        if (_cg != null)
        {
            float t = 0f;
            while (t < fadeOutDuration)
            {
                t += Time.unscaledDeltaTime;
                _cg.alpha = Mathf.Lerp(1f, 0f, t / fadeOutDuration);
                yield return null;
            }
            _cg.alpha = 0f;
        }

        if (loadingPanel != null) loadingPanel.SetActive(false);
        SetPlayerMovement(true);

        // Set false BEFORE showing UI so IsLoading guard doesn't block ShowPlayerUI
        _isLoading = false;

        // Re-show player HUD after loading is complete
        if (UIManager.Instance != null && GameManager.Instance != null && GameManager.Instance.IsRunning())
            UIManager.Instance.ShowPlayerUI();

        Debug.Log($"[LoadingScreen] Done: '{sceneName}'");
    }

    private void SetPlayerMovement(bool enable)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        var mover = player.GetComponent<PlayerMovementController>();
        var shooter = player.GetComponent<PlayerShoot>();
        if (mover != null) mover.enabled = enable;
        if (shooter != null) shooter.enabled = enable;
    }
}