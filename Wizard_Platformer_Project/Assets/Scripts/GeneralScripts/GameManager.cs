using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    private static Transform _registeredSpawnPoint;
    private static PlayerRespawn _registeredPlayer;

    public static void RegisterSpawnPoint(Transform t)
    {
        _registeredSpawnPoint = t;
        Debug.Log($"[GameManager] SpawnPoint registered: {t.name}");
    }
    public static void UnregisterSpawnPoint() => _registeredSpawnPoint = null;

    public static void RegisterPlayer(PlayerRespawn p)
    {
        _registeredPlayer = p;
        Debug.Log($"[GameManager] Player registered: {p.name}");
    }
    public static void UnregisterPlayer() => _registeredPlayer = null;

    [Header("Game Settings")]
    public int maxLives = 3;

    [Header("Scene Names")]
    public string mainMenuScene = "BeginnerLevel";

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

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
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

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Do NOT call StopAllCoroutines — would kill LoadingScreen.LoadRoutine
        isRespawning = false;
        StartCoroutine(OnSceneLoadedNextFrame());
    }

    private IEnumerator OnSceneLoadedNextFrame()
    {
        yield return null;
        yield return null;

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
            _registeredPlayer.ResetSpawnFlag();
        }
        else
        {
            if (_registeredSpawnPoint == null)
                Debug.LogError("[GameManager] No SpawnPoint registered!");
            if (_registeredPlayer == null)
                Debug.LogError("[GameManager] No PlayerRespawn registered!");
        }
    }

    // -----------------------------------------------------------------------
    // Game flow
    // -----------------------------------------------------------------------

    public void StartGame()
    {
        ResetGameState();
        isGameOver = false;
        isGameRunning = true;
        isRespawning = false;

        if (_registeredPlayer != null) _registeredPlayer.ResetSpawnFlag();

        NotifyAllUI();
        OnGameStart?.Invoke();

        UIManager.Instance?.ShowPlayerUI();
        SpawnPlayerAtStart();
    }

    /// <summary>Called by level chooser — resets score and loads fresh.</summary>
    public void LoadLevel(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("[GameManager] LoadLevel — scene name is empty!");
            return;
        }

        ResetGameState();
        isGameOver = false;
        isGameRunning = true;
        isRespawning = false;

        NotifyAllUI();
        OnGameStart?.Invoke();

        if (LoadingScreen.Instance != null)
            LoadingScreen.Instance.LoadScene(sceneName);
        else
            SceneManager.LoadScene(sceneName);
    }

    /// <summary>Called by LevelExit — preserves lives/coins/score across levels.</summary>
    public void LoadNextLevel(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("[GameManager] LoadNextLevel — scene name is empty!");
            return;
        }

        isGameOver = false;
        isRespawning = false;

        // Route through LoadingScreen on this persistent GO — survives scene change
        if (LoadingScreen.Instance != null)
        {
            LoadingScreen.Instance.LoadScene(sceneName);
        }
        else
        {
            SceneManager.LoadScene(sceneName);
        }
    }

    public void RestartGame()
    {
        isRespawning = false;

        ResetGameState();
        isGameOver = false;
        isGameRunning = true;

        NotifyAllUI();

        string scene = SceneManager.GetActiveScene().name;
        if (LoadingScreen.Instance != null)
            LoadingScreen.Instance.LoadScene(scene);
        else
            SceneManager.LoadScene(scene);
    }

    public void ReturnToMainMenu()
    {
        isGameRunning = false;
        isGameOver = false;
        isRespawning = false;

        ResetGameState();

        if (LoadingScreen.Instance != null)
            LoadingScreen.Instance.LoadScene(mainMenuScene);
        else
            SceneManager.LoadScene(mainMenuScene);
    }

    private void SpawnPlayerAtStart()
    {
        if (_registeredPlayer == null || _registeredSpawnPoint == null)
        {
            Debug.LogError("[GameManager] SpawnPlayerAtStart failed — player or spawn not registered.");
            return;
        }

        _registeredPlayer.defaultSpawnPoint = _registeredSpawnPoint;
        _registeredPlayer.SetCheckpoint(_registeredSpawnPoint);
        _registeredPlayer.Respawn();
    }

    public void AddCoin(int amount = 1)
    {
        if (!isGameRunning || isGameOver) return;
        currentCoins += amount;
        OnCoinsChanged?.Invoke(currentCoins);
        SFXManager.Instance?.Play("coin");
    }

    public void LoseLife()
    {
        if (!isGameRunning || isGameOver || isRespawning) return;

        currentLives = Mathf.Max(0, currentLives - 1);
        OnLivesChanged?.Invoke(currentLives);
        SFXManager.Instance?.Play("player_hurt");

        if (currentLives <= 0)
            TriggerGameOver();
        else
        {
            isRespawning = true;
            StartCoroutine(RespawnAfterDelay());
        }
    }

    private IEnumerator RespawnAfterDelay()
    {
        yield return new WaitForSeconds(0.15f);
        if (_registeredPlayer != null) _registeredPlayer.Respawn();
        yield return null;
        isRespawning = false;
    }

    public void TriggerGameOver()
    {
        if (isGameOver) return;
        isGameOver = true;
        isGameRunning = false;

        SFXManager.Instance?.Play("game_over");
        OnGameOver?.Invoke();
        UIManager.Instance?.ShowEndGameScreen(currentScore, currentCoins, FormatTime(elapsedTime));
    }

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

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