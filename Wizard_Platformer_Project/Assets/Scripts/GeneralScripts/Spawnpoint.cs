using UnityEngine;

/// <summary>
/// Attach this to your spawn point GameObject.
/// It registers itself with GameManager the moment it wakes up.
/// No tags needed. Works across every scene reload.
/// </summary>
public class SpawnPoint : MonoBehaviour
{
    private void OnEnable()
    {
        GameManager.RegisterSpawnPoint(transform);
    }

    private void OnDisable()
    {
        GameManager.UnregisterSpawnPoint();
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, 0.4f);
        Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 1.5f);
    }
}