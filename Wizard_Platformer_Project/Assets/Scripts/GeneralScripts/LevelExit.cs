using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class LevelExit : MonoBehaviour
{
    [Header("Scene Transition")]
    [Tooltip("Exact name of the scene to load (must be in Build Settings).")]
    public string nextSceneName;

    [Tooltip("Seconds to wait after interact before loading next scene — lets exit sound play fully.")]
    public float exitDelay = 0.8f;

    [Header("Visual Feedback")]
    public GameObject lockedVisual;
    public GameObject unlockedVisual;

    [Header("Interact Prompt")]
    [Tooltip("'Press E to Enter' UI — shown when unlocked AND player is in range.")]
    public GameObject interactPrompt;

    [Header("Audio (optional)")]
    public AudioClip unlockSound;
    public AudioClip exitSound;

    private bool _isUnlocked = false;
    private bool _playerInRange = false;
    private bool _exiting = false;

    private PlayerControls _controls;

    private void Awake()
    {
        _controls = new PlayerControls();
    }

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
        if (_isUnlocked && interactPrompt != null)
            interactPrompt.SetActive(true);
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
        if (_isUnlocked && interactPrompt != null)
            interactPrompt.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        _playerInRange = false;
        if (interactPrompt != null) interactPrompt.SetActive(false);
    }

    private IEnumerator GoToNextLevel()
    {
        // Hide prompt so player knows something happened
        if (interactPrompt != null) interactPrompt.SetActive(false);

        // Play exit sound
        if (exitSound != null)
            AudioSource.PlayClipAtPoint(exitSound, transform.position);

        SFXManager.Instance?.Play("door_interact");

        // Wait for sound to play before loading
        yield return new WaitForSeconds(exitDelay);

        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
        else
        {
            int next = SceneManager.GetActiveScene().buildIndex + 1;
            if (next < SceneManager.sceneCountInBuildSettings)
                SceneManager.LoadScene(next);
            else
                Debug.LogWarning("[LevelExit] No next scene. Set nextSceneName or add scenes to Build Settings.");
        }
    }
}