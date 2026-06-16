using UnityEngine;

/// <summary>
/// Attach to player projectile prefab.
/// Requires: Sphere Collider (Is Trigger ON) + Rigidbody (Kinematic ON, Gravity OFF)
/// Tag: PlayerProjectile
/// Plays "shoot_impact" on hit and "boss_hit" specifically when hitting the boss.
/// </summary>
public class PlayerProjectile : MonoBehaviour
{
    public float speed = 18f;
    public float lifetime = 3f;

    private Vector3 _direction;
    private Rigidbody _rb;

    public void SetDirection(Vector3 dir)
    {
        _direction = dir.normalized;
    }

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }

    private void Start()
    {
        if (_direction == Vector3.zero) _direction = transform.forward;

        if (_rb != null)
        {
            _rb.useGravity = false;
            _rb.isKinematic = true;
        }

        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        transform.position += _direction * speed * Time.deltaTime;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) return;
        if (other.CompareTag("PlayerProjectile")) return;

        BossEnemy boss = other.GetComponentInParent<BossEnemy>();
        if (boss == null) boss = other.GetComponent<BossEnemy>();

        if (boss != null)
        {
            // Boss-specific hit sounds
            SFXManager.Instance?.PlayAtPosition("boss_hit", transform.position);
            SFXManager.Instance?.PlayAtPosition("shoot_impact", transform.position);
            boss.TakeHit();
        }
        else
        {
            // Hit a wall or other surface
            SFXManager.Instance?.PlayAtPosition("shoot_impact", transform.position);
        }

        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) return;
        if (other.CompareTag("PlayerProjectile")) return;

        BossEnemy boss = other.GetComponentInParent<BossEnemy>();
        if (boss == null) boss = other.GetComponent<BossEnemy>();

        if (boss != null)
        {
            SFXManager.Instance?.PlayAtPosition("boss_hit", transform.position);
            SFXManager.Instance?.PlayAtPosition("shoot_impact", transform.position);
            boss.TakeHit();
        }
        else
        {
            SFXManager.Instance?.PlayAtPosition("shoot_impact", transform.position);
        }

        Destroy(gameObject);
    }
}