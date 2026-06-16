using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class LeverActivator : MonoBehaviour
{
    [Header("Lever Handle")]
    public Transform leverHandle;
    public Vector3 startRotation = new Vector3(0f, 0f, -45f);
    public Vector3 endRotation = new Vector3(0f, 0f, 45f);
    public float animDuration = 0.4f;

    [Header("Platform")]
    public TriggerActivatedPlatform targetPlatform;

    [Header("Prompt")]
    public GameObject interactPrompt;

    [Header("Audio (optional)")]
    public AudioClip pullSound;

    private bool _playerInRange = false;
    private bool _pulled = false;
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
        if (interactPrompt != null) interactPrompt.SetActive(false);
        if (leverHandle != null) leverHandle.localRotation = Quaternion.Euler(startRotation);

        if (targetPlatform == null)
            Debug.LogError($"[LeverActivator] {name}: targetPlatform not assigned!");
    }

    private void OnInteract(InputAction.CallbackContext ctx)
    {
        if (!_playerInRange || _pulled) return;
        StartCoroutine(PullLever());
    }

    private IEnumerator PullLever()
    {
        _pulled = true;
        if (interactPrompt != null) interactPrompt.SetActive(false);

        SFXManager.Instance?.Play("lever_pull");
        if (pullSound != null) AudioSource.PlayClipAtPoint(pullSound, transform.position);

        // Animate handle
        if (leverHandle != null)
        {
            Quaternion from = Quaternion.Euler(startRotation);
            Quaternion to = Quaternion.Euler(endRotation);
            float elapsed = 0f;

            while (elapsed < animDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / animDuration);
                leverHandle.localRotation = Quaternion.Lerp(from, to, t);
                yield return null;
            }
            leverHandle.localRotation = to;
        }

        if (targetPlatform != null)
        {
            targetPlatform.Activate();
            Debug.Log("[LeverActivator] Pulled — Activate() called on " +
                      targetPlatform.name);
        }
        else
        {
            Debug.LogError("[LeverActivator] targetPlatform is NULL — " +
                           "drag the platform GO into the Target Platform field.");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        _playerInRange = true;
        if (!_pulled && interactPrompt != null) interactPrompt.SetActive(true);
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
        if (!_pulled && interactPrompt != null) interactPrompt.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        _playerInRange = false;
        if (interactPrompt != null) interactPrompt.SetActive(false);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = _pulled ? Color.gray : Color.green;
        Gizmos.DrawWireCube(transform.position, Vector3.one * 0.6f);
        if (targetPlatform != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, targetPlatform.transform.position);
        }
    }
}