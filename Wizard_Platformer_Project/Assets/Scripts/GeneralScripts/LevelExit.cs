using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class LevelExit : MonoBehaviour
{
    [Header("Scene Transition")]
    public string nextSceneName;
    public float exitDelay = 0.8f;

    [Header("Visual Feedback")]
    public GameObject lockedVisual;
    public GameObject unlockedVisual;

    [Header("Interact Prompt")]
    public GameObject interactPrompt;

    [Header("Audio (optional)")]
    public AudioClip unlockSound;
    public AudioClip exitSound;

    private bool _isUnlocked = false;
    private bool _playerInRange = false;
    private bool _exiting = false;

    private PlayerControls _controls;

    private void Awake() { _controls = new PlayerControls(); }

    private void OnEnable()
    {
        _controls.Enable();
        _controls.Player.Interact.performed += OnInteract;
    }

    private void OnDisable()
    {
        _controls.Player.Interact.performed -= OnInteract;
        _controls.Disable();
    }

    private void Start()
    {
        if (lockedVisual != null) lockedVisual.SetActive(true);
        if (unlockedVisual != null) unlockedVisual.SetActive(false);
        if (interactPrompt != null) interactPrompt.SetActive(false);
    }

    private void OnInteract(InputAction.CallbackContext ctx)
    {
        if (!_isUnlocked || !_playerInRange || _exiting) return;
        _exiting = true;

        // Hide all UI then show loading screen instantly
        UIManager.Instance?.HideAllPanels();
        LoadingScreen.Instance?.ShowPanel();

        StartCoroutine(GoToNextLevel());
    }

    public void Unlock()
    {
        if (_isUnlocked) return;
        _isUnlocked = true;

        if (lockedVisual != null) lockedVisual.SetActive(false);
        if (unlockedVisual != null) unlockedVisual.SetActive(true);

        if (_playerInRange && interactPrompt != null)
            interactPrompt.SetActive(true);

        if (unlockSound != null)
            AudioSource.PlayClipAtPoint(unlockSound, transform.position);

        SFXManager.Instance?.Play("door_unlock");
        Debug.Log("[LevelExit] Unlocked — press Interact to enter.");
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        _playerInRange = true;
        if (_isUnlocked && interactPrompt != null) interactPrompt.SetActive(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        _playerInRange = false;
        if (interactPrompt != null) interactPrompt.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        _playerInRange = true;
        if (_isUnlocked && interactPrompt != null) interactPrompt.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        _playerInRange = false;
        if (interactPrompt != null) interactPrompt.SetActive(false);
    }

    private IEnumerator GoToNextLevel()
    {
        if (interactPrompt != null) interactPrompt.SetActive(false);

        if (exitSound != null)
            AudioSource.PlayClipAtPoint(exitSound, transform.position);

        SFXManager.Instance?.Play("door_interact");

        // Determine scene name first
        string scene = !string.IsNullOrEmpty(nextSceneName) ? nextSceneName : null;

        if (scene == null)
        {
            int next = SceneManager.GetActiveScene().buildIndex + 1;
            if (next < SceneManager.sceneCountInBuildSettings)
                scene = SceneManager.GetSceneByBuildIndex(next).name;
            else
            {
                Debug.LogWarning("[LevelExit] No next scene.");
                yield break;
            }
        }

        // Wait for exit sound to play
        yield return new WaitForSeconds(exitDelay);

        // Hand off to persistent GameManager/LoadingScreen BEFORE this GO is destroyed
        // GameManager is DontDestroyOnLoad so its coroutines survive the scene change
        if (GameManager.Instance != null)
            GameManager.Instance.LoadNextLevel(scene);
        else if (LoadingScreen.Instance != null)
            LoadingScreen.Instance.LoadScene(scene);
        else
            SceneManager.LoadScene(scene);
    }
}