using System.Collections;
using UnityEngine;

/// <summary>
/// Boss projectile — travels to a locked world position then disappears.
/// Uses Physics.OverlapSphere each frame instead of OnTriggerEnter
/// so it works regardless of Rigidbody/kinematic setup on player.
///
/// SETUP: NO Rigidbody needed. Just:
///   - Sphere Collider (Is Trigger ON, optional — only used as visual reference)
///   - Tag: BossProjectile
/// </summary>
public class BossProjectile : MonoBehaviour
{
    [HideInInspector] public Collider[] ownerColliders;
    [HideInInspector] public float speed = 4f;
    [HideInInspector] public float chaseDuration = 3f;
    [HideInInspector] public Transform aimPoint;

    [Tooltip("Radius of the hit detection sphere.")]
    public float hitRadius = 0.6f;

    private Vector3 _targetPoint;
    private bool _moving = true;
    private bool _hitProcessed = false;

    private void Start()
    {
        // Ignore boss colliders
        if (ownerColliders != null)
        {
            Collider own = GetComponent<Collider>();
            foreach (Collider c in ownerColliders)
                if (c != null && own != null)
                    Physics.IgnoreCollision(own, c, true);
        }

        // Lock target position at spawn
        if (aimPoint != null)
        {
            _targetPoint = aimPoint.position;
        }
        else
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                float h = 1.8f;
                CharacterController cc = playerObj.GetComponent<CharacterController>();
                if (cc != null) h = cc.height;
                _targetPoint = playerObj.transform.position + Vector3.up * (h * 0.55f);
            }
            else
            {
                Destroy(gameObject);
                return;
            }
        }

        // Face target
        Vector3 dir = (_targetPoint - transform.position).normalized;
        if (dir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(dir);

        // Disable rigidbody physics entirely — we move manually
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) Destroy(rb);

        StartCoroutine(Timeout());
    }

    private void Update()
    {
        if (!_moving || _hitProcessed) return;

        // Move toward locked point
        Vector3 dir = (_targetPoint - transform.position).normalized;
        transform.position += dir * speed * Time.deltaTime;

        if (dir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(dir);

        // Check player hit via OverlapSphere — works with any player setup
        Collider[] hits = Physics.OverlapSphere(transform.position, hitRadius);
        foreach (Collider hit in hits)
        {
            if (hit.CompareTag("BossProjectile")) continue;
            if (hit.CompareTag("Enemy")) continue;

            if (hit.CompareTag("Player"))
            {
                if (!_hitProcessed)
                {
                    _hitProcessed = true;
                    _moving = false;
                    Debug.Log("[BossProjectile] Hit player via OverlapSphere!");
                    GameManager.Instance?.LoseLife();
                    SFXManager.Instance?.Play("player_hurt");
                    Destroy(gameObject);
                }
                return;
            }
        }

        // Reached target — disappear
        if (Vector3.Distance(transform.position, _targetPoint) < 0.25f)
        {
            _moving = false;
            Destroy(gameObject);
        }
    }

    private IEnumerator Timeout()
    {
        yield return new WaitForSeconds(chaseDuration);
        if (!_hitProcessed)
        {
            _moving = false;
            Destroy(gameObject);
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, hitRadius);
    }
}