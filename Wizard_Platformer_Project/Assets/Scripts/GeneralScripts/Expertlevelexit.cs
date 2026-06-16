using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class ExpertLevelExit : MonoBehaviour
{
    [Header("Visual Feedback")]
    public GameObject lockedVisual;
    public GameObject unlockedVisual;

    [Header("Interact Prompt")]
    [Tooltip("Hidden by default — only shows when unlocked AND player is in range.")]
    public GameObject interactPrompt;

    [Header("Fade Settings")]
    public float fadeDuration = 1.5f;
    public float delayBeforeFade = 0.5f;

    private bool _isUnlocked = false;
    private bool _playerInRange = false;
    private bool _triggered = false;

    private PlayerControls _controls;
    private Collider _col;

    private void Awake()
    {
        _controls = new PlayerControls();
        _col = GetComponent<Collider>();
    }

    private void OnEnable()
    {
        _controls.Enable();
        _controls.Player.Interact.performed += OnInteract;

        // Always hide prompt on enable — shown only when player walks in
        if (interactPrompt != null) interactPrompt.SetActive(false);

        // Set locked/unlocked visuals correctly
        RefreshVisuals();

        // Player might already be inside the trigger zone when this GO activates
        // Do an overlap check and set _playerInRange accordingly
        StartCoroutine(CheckOverlapNextFrame());
    }

    private void OnDisable()
    {
        _controls.Player.Interact.performed -= OnInteract;
        _controls.Disable();
        _playerInRange = false;
        if (interactPrompt != null) interactPrompt.SetActive(false);
    }

    // Check if player is already inside the trigger when door becomes active
    private IEnumerator CheckOverlapNextFrame()
    {
        yield return null; // wait one frame for physics to settle

        if (_col == null) yield break;

        Collider[] hits = Physics.OverlapBox(
            _col.bounds.center,
            _col.bounds.extents,
            transform.rotation
        );

        foreach (Collider hit in hits)
        {
            if (hit.CompareTag("Player"))
            {
                _playerInRange = true;
                if (_isUnlocked && interactPrompt != null)
                    interactPrompt.SetActive(true);
                break;
            }
        }
    }

    private void RefreshVisuals()
    {
        if (_isUnlocked)
        {
            if (lockedVisual != null) lockedVisual.SetActive(false);
            if (unlockedVisual != null) unlockedVisual.SetActive(true);
        }
        else
        {
            if (lockedVisual != null) lockedVisual.SetActive(true);
            if (unlockedVisual != null) unlockedVisual.SetActive(false);
        }
        // Prompt never shown in RefreshVisuals — only shown when player enters range
    }

    // -----------------------------------------------------------------------
    // Called by LevelKey when key is collected
    // -----------------------------------------------------------------------

    public void Unlock()
    {
        if (_isUnlocked) return;
        _isUnlocked = true;

        if (lockedVisual != null) lockedVisual.SetActive(false);
        if (unlockedVisual != null) unlockedVisual.SetActive(true);

        // Only show prompt if player is already in range
        if (_playerInRange && interactPrompt != null)
            interactPrompt.SetActive(true);

        SFXManager.Instance?.Play("door_unlock");
        Debug.Log("[ExpertLevelExit] Unlocked.");
    }

    // -----------------------------------------------------------------------
    // Input
    // -----------------------------------------------------------------------

    private void OnInteract(InputAction.CallbackContext ctx)
    {
        if (!_isUnlocked || !_playerInRange || _triggered) return;
        _triggered = true;
        if (interactPrompt != null) interactPrompt.SetActive(false);
        StartCoroutine(EnterDoor());
    }

    // -----------------------------------------------------------------------
    // Trigger detection — prompt shows/hides exactly like NPCInteractable
    // -----------------------------------------------------------------------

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

    // -----------------------------------------------------------------------
    // Fade in end game panel
    // -----------------------------------------------------------------------

    private IEnumerator EnterDoor()
    {
        SFXManager.Instance?.Play("door_interact");

        yield return new WaitForSeconds(delayBeforeFade);

        GameObject panel = UIManager.Instance?.endGamePanel;
        if (panel == null)
        {
            GameManager.Instance?.TriggerGameOver();
            yield break;
        }

        int score = GameManager.Instance?.GetScore() ?? 0;
        int coins = GameManager.Instance?.GetCoins() ?? 0;
        float time = GameManager.Instance?.GetTime() ?? 0f;
        string formattedTime = GameManager.Instance?.FormatTime(time) ?? "00:00";

        UIManager.Instance?.ShowEndGameScreen(score, coins, formattedTime);

        CanvasGroup cg = panel.GetComponent<CanvasGroup>();
        if (cg == null) cg = panel.AddComponent<CanvasGroup>();
        cg.alpha = 0f;

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            cg.alpha = Mathf.Clamp01(elapsed / fadeDuration);
            yield return null;
        }
        cg.alpha = 1f;

        GameManager.Instance?.TriggerGameOver();
    }
}