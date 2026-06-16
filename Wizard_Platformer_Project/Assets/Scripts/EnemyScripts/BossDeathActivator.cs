using UnityEngine;

public class BossDeathActivator : MonoBehaviour
{
    [Tooltip("Drag the BossEnemy GameObject here.")]
    public GameObject bossTarget;

    [Tooltip("Post-boss NPC — keep INACTIVE by default.")]
    public GameObject postBossNPC;

    [Tooltip("Exit door GO — keep INACTIVE by default.")]
    public GameObject exitDoor;

    private bool _activated = false;

    private void Awake()
    {
        // Hide as early as possible — before any other script's Start runs
        if (postBossNPC != null) postBossNPC.SetActive(false);
        if (exitDoor != null) exitDoor.SetActive(false);
    }

    private void Start()
    {
        // Second guard in case something re-enabled them between Awake and Start
        if (postBossNPC != null) postBossNPC.SetActive(false);
        if (exitDoor != null) exitDoor.SetActive(false);

        if (bossTarget == null)
            Debug.LogError("[BossDeathActivator] bossTarget not assigned!");
    }

    private void Update()
    {
        if (_activated) return;
        if (bossTarget != null) return;

        // Boss destroyed
        _activated = true;

        if (postBossNPC != null) postBossNPC.SetActive(true);
        if (exitDoor != null) exitDoor.SetActive(true);

        Debug.Log("[BossDeathActivator] Boss defeated — NPC and door revealed.");
        enabled = false;
    }
}