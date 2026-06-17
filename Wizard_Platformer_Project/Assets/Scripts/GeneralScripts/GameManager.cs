using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // -----------------------------------------------------------------------
    // Static registration — SpawnPoint and PlayerRespawn call these directly
    // No tag search, no timing issues, no stale refs
    // -----------------------------------------------------------------------
    private static Transform _registeredSpawnPoint;
    private static PlayerRespawn _registeredPlayer;

    public static void RegisterSpawnPoint(Transform t)
    {
        _registeredSpawnPoint = t;
        Debug.Log($"[GameManager] SpawnPoint registered: {t.name}");
    }

    public static void UnregisterSpawnPoint()
    {
        _registeredSpawnPoint = null;
    }

    public static void RegisterPlayer(PlayerRespawn p)
    {
        _registeredPlayer = p;
        Debug.Log($"[GameManager] Player registered: {p.name}");
    }

    public static void UnregisterPlayer()
    {
        _registeredPlayer = null;
    }

    // -----------------------------------------------------------------------
    // Inspector fields kept for reference / legacy
    // -----------------------------------------------------------------------
    [Header("Game Settings")]
    public int maxLives = 3;

    [Header("Scene Names")]
    public string mainMenuScene = "BeginnerLevel";
    public string beginnerScene = "BeginnerLevel";

    private int currentLives;
    private int currentCoins;
    private int currentScore;
    private float elapsedTime;

    private bool isGameRunning = false;
    private bool isGameOver = false;
    private bool isRespawning = false;

    public System.Action<int> OnLivesChanged;
    public System.Action<int> OnCoinsChanged;
    public System.Action<int> OnScoreChanged;
    public System.Action<float> OnTimeChanged;
    public System.Action OnGameOver;
    public System.Action OnGameStart;

    // -----------------------------------------------------------------------
    // Unity Lifecycle
    // -----------------------------------------------------------------------

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void Start()
    {
        StartCoroutine(ShowMainMenuNextFrame());
    }

    private void Update()
    {
        if (!isGameRunning || isGameOver) return;
        elapsedTime += Time.deltaTime;
        currentScore = Mathf.FloorToInt(elapsedTime);
        OnScoreChanged?.Invoke(currentScore);
        OnTimeChanged?.Invoke(elapsedTime);
    }

    // -----------------------------------------------------------------------
    // Scene loading
    // -----------------------------------------------------------------------

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StopAllCoroutines();
        isRespawning = false;
        // Don't clear registered refs here — SpawnPoint.OnEnable fires
        // automatically as the new scene's objects wake up
        StartCoroutine(OnSceneLoadedNextFrame());
    }

    private IEnumerator OnSceneLoadedNextFrame()
    {
        // Two frames — all scene Awake/OnEnable/Start calls finish
        yield return null;
        yield return null;

        // Push spawn point into player now that both have registered
        SyncSpawnPointToPlayer();

        if (isGameRunning && !isGameOver)
        {
            UIManager.Instance?.ShowPlayerUI();
            NotifyAllUI();
            SpawnPlayerAtStart();
        }
        else
        {
            UIManager.Instance?.ShowMainMenu();
        }
    }

    private IEnumerator ShowMainMenuNextFrame()
    {
        yield return null;
        UIManager.Instance?.ShowMainMenu();
    }

    private void SyncSpawnPointToPlayer()
    {
        if (_registeredPlayer != null && _registeredSpawnPoint != null)
        {
            _registeredPlayer.defaultSpawnPoint = _registeredSpawnPoint;
            _registeredPlayer.currentCheckpoint = _registeredSpawnPoint;
            Debug.Log($"[GameManager] Synced spawn point '{_registeredSpawnPoint.name}' to player.");
        }
        else
        {
            if (_registeredSpawnPoint == null)
                Debug.LogError("[GameManager] No SpawnPoint registered! " +
                               "Add the SpawnPoint script to your spawn GO.");
            if (_registeredPlayer == null)
                Debug.LogError("[GameManager] No PlayerRespawn registered! " +
                               "Add the PlayerRespawn script to your player GO.");
        }
    }

    // -----------------------------------------------------------------------
    // Game flow
    // -----------------------------------------------------------------------

    public void LoadLevel(string sceneName)
    {
        ResetGameState();
        isGameOver = false;
        isGameRunning = true;
        isRespawning = false;

        SceneManager.LoadScene(sceneName);
    }

    public void StartGame()
    {
        ResetGameState();
        isGameOver = false;
        isGameRunning = true;
        isRespawning = false;

        NotifyAllUI();
        OnGameStart?.Invoke();

        UIManager.Instance?.ShowPlayerUI();
        SpawnPlayerAtStart();
    }

    public void RestartGame()
    {
        StopAllCoroutines();
        isRespawning = false;

        ResetGameState();
        isGameOver = false;
        isGameRunning = true;

        NotifyAllUI();

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToMainMenu()
    {
        StopAllCoroutines();
        isGameRunning = false;
        isGameOver = false;
        isRespawning = false;

        ResetGameState();
        SceneManager.LoadScene(mainMenuScene);
    }

    // ---------------------------------------
    // Spawn
    // ---------------------------------------

    private void SpawnPlayerAtStart()
    {
        if (_registeredPlayer == null || _registeredSpawnPoint == null)
        {
            Debug.LogError("[GameManager] SpawnPlayerAtStart failed — " +
                           "player or spawn point not registered.");
            return;
        }

        _registeredPlayer.defaultSpawnPoint = _registeredSpawnPoint;
        _registeredPlayer.SetCheckpoint(_registeredSpawnPoint);
        _registeredPlayer.Respawn();
    }

    // -----------------------------------------------------------------------
    // Gameplay
    // -----------------------------------------------------------------------

    public void AddCoin(int amount = 1)
    {
        if (!isGameRunning || isGameOver) return;
        currentCoins += amount;
        OnCoinsChanged?.Invoke(currentCoins);
    }

    public void LoseLife()
    {
        if (!isGameRunning || isGameOver || isRespawning) return;

        currentLives = Mathf.Max(0, currentLives - 1);
        OnLivesChanged?.Invoke(currentLives);

        if (currentLives <= 0)
        {
            TriggerGameOver();
        }
        else
        {
            isRespawning = true;
            StartCoroutine(RespawnAfterDelay());
        }
    }

    private IEnumerator RespawnAfterDelay()
    {
        yield return new WaitForSeconds(0.15f);

        if (_registeredPlayer != null)
            _registeredPlayer.Respawn();

        yield return null;
        isRespawning = false;
    }

    public void TriggerGameOver()
    {
        if (isGameOver) return;
        isGameOver = true;
        isGameRunning = false;

        OnGameOver?.Invoke();
        UIManager.Instance?.ShowEndGameScreen(
            currentScore, currentCoins, FormatTime(elapsedTime));
    }

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    private void ResetGameState()
    {
        currentLives = maxLives;
        currentCoins = 0;
        currentScore = 0;
        elapsedTime = 0f;
    }

    private void NotifyAllUI()
    {
        OnLivesChanged?.Invoke(currentLives);
        OnCoinsChanged?.Invoke(currentCoins);
        OnScoreChanged?.Invoke(currentScore);
        OnTimeChanged?.Invoke(elapsedTime);
    }

    public bool IsRunning() => isGameRunning;
    public bool IsGameOver() => isGameOver;
    public int GetLives() => currentLives;
    public int GetCoins() => currentCoins;
    public int GetScore() => currentScore;
    public float GetTime() => elapsedTime;

    public string FormatTime(float time)
    {
        int m = Mathf.FloorToInt(time / 60f);
        int s = Mathf.FloorToInt(time % 60f);
        return $"{m:00}:{s:00}";
    }
}