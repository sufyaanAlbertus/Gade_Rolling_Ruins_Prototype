using UnityEngine;

public class PlayerRespawn : MonoBehaviour
{
    [Header("Default Spawn Point")]
    public Transform defaultSpawnPoint;

    [HideInInspector]
    public Transform currentCheckpoint;

    private CharacterController characterController;
    private bool _hasSpawnedOnce = false;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();

        if (FindObjectsOfType<PlayerRespawn>().Length > 1)
        {
            Destroy(gameObject);
            return;
        }
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable() { GameManager.RegisterPlayer(this); }
    private void OnDisable() { GameManager.UnregisterPlayer(); }

    private void Start()
    {
        if (defaultSpawnPoint != null)
        {
            currentCheckpoint = defaultSpawnPoint;
            MoveToPosition(defaultSpawnPoint.position);
        }
        else
        {
            currentCheckpoint = transform;
        }
    }

    public void SetCheckpoint(Transform checkpoint)
    {
        if (checkpoint == null) return;
        currentCheckpoint = checkpoint;
        Debug.Log($"[PlayerRespawn] Checkpoint set: {checkpoint.name}");
    }

    public void LoseLife() { GameManager.Instance?.LoseLife(); }

    /// <summary>Called by GameManager on every scene load — suppresses SFX on first spawn.</summary>
    public void ResetSpawnFlag() => _hasSpawnedOnce = false;

    public void Respawn()
    {
        Transform spawnPoint = currentCheckpoint != null ? currentCheckpoint
                             : defaultSpawnPoint != null ? defaultSpawnPoint
                             : null;

        if (spawnPoint == null)
        {
            Debug.LogWarning("[PlayerRespawn] No spawn point assigned!");
            return;
        }

        MoveToPosition(spawnPoint.position);
        Debug.Log($"[PlayerRespawn] Respawned at: {spawnPoint.name}");

        // Only play SFX after the first spawn in a level
        if (_hasSpawnedOnce)
            SFXManager.Instance?.Play("respawn");
        else
            _hasSpawnedOnce = true;
    }

    public void ResetToDefaultSpawn()
    {
        currentCheckpoint = defaultSpawnPoint;
        if (defaultSpawnPoint != null)
            MoveToPosition(defaultSpawnPoint.position);
    }

    private void MoveToPosition(Vector3 position)
    {
        if (characterController != null)
        {
            characterController.enabled = false;
            transform.position = position;
            characterController.enabled = true;
        }
        else
        {
            transform.position = position;
        }

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) rb.linearVelocity = Vector3.zero;
    }
}