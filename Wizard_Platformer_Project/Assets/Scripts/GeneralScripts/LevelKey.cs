using UnityEngine;
using UnityEngine.InputSystem;

public class LevelKey : MonoBehaviour
{
    [Header("Audio (optional)")]
    public AudioClip pickupSound;

    [Header("References")]
    [Tooltip("For Beginner/Advanced — drag LevelExit here.")]
    public LevelExit levelExit;

    [Tooltip("For Expert level — drag ExpertLevelExit here.")]
    public ExpertLevelExit expertLevelExit;

    [Header("Prompt (optional)")]
    public GameObject pickupPrompt;

    private bool _playerInRange;
    private bool _collected;
    private PlayerControls controls;

    private void Awake()
    {
        controls = new PlayerControls();
    }

    private void OnEnable()
    {
        controls.Enable();
        controls.Player.Pick.performed += OnPick;
    }

    private void OnDisable()
    {
        controls.Player.Pick.performed -= OnPick;
        controls.Disable();
    }

    private void Start()
    {
        if (pickupPrompt != null)
            pickupPrompt.SetActive(false);

        // Auto-find — searches inactive objects too so it works
        // even if the door is hidden before boss dies
        if (levelExit == null && expertLevelExit == null)
        {
            // Try active first
            levelExit = FindObjectOfType<LevelExit>();

            if (levelExit == null)
                expertLevelExit = FindObjectOfType<ExpertLevelExit>();

            // If still null, search inactive objects
            if (levelExit == null && expertLevelExit == null)
            {
                ExpertLevelExit[] allExpert =
                    FindObjectsOfType<ExpertLevelExit>(true); // true = include inactive
                if (allExpert.Length > 0)
                    expertLevelExit = allExpert[0];
            }

            if (levelExit == null && expertLevelExit == null)
            {
                LevelExit[] allExit = FindObjectsOfType<LevelExit>(true);
                if (allExit.Length > 0)
                    levelExit = allExit[0];
            }
        }

        Debug.Log($"[LevelKey] Exit refs — LevelExit: {(levelExit != null ? levelExit.name : "null")} " +
                  $"| ExpertLevelExit: {(expertLevelExit != null ? expertLevelExit.name : "null")}");
    }

    private void OnPick(InputAction.CallbackContext ctx)
    {
        if (_collected || !_playerInRange) return;
        CollectKey();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_collected || !other.CompareTag("Player")) return;
        _playerInRange = true;
        if (pickupPrompt != null) pickupPrompt.SetActive(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        _playerInRange = false;
        if (pickupPrompt != null) pickupPrompt.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_collected || !other.CompareTag("Player")) return;
        _playerInRange = true;
        if (pickupPrompt != null) pickupPrompt.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        _playerInRange = false;
        if (pickupPrompt != null) pickupPrompt.SetActive(false);
    }

    private void CollectKey()
    {
        _collected = true;

        if (pickupPrompt != null) pickupPrompt.SetActive(false);

        if (pickupSound != null)
            AudioSource.PlayClipAtPoint(pickupSound, transform.position);

        SFXManager.Instance?.Play("door_unlock");
        UIManager.Instance?.ShowKeyCollected();

        if (levelExit != null)
        {
            levelExit.Unlock();
            Debug.Log("[LevelKey] Unlocked LevelExit: " + levelExit.name);
        }
        else if (expertLevelExit != null)
        {
            expertLevelExit.Unlock();
            Debug.Log("[LevelKey] Unlocked ExpertLevelExit: " + expertLevelExit.name);
        }
        else
        {
            Debug.LogError("[LevelKey] No exit found — cannot unlock!");
        }

        Destroy(gameObject);
    }
}