using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public abstract class EnemyBase : MonoBehaviour
{
    [Header("Enemy Stats")]
    public float speed = 3.5f;
    public float size = 1.0f;
    public Color enemyColor = Color.red;

    [Header("Detection")]
    public float detectionRange = 5f;

    // FIX: increased cooldown and made it resetable on respawn to stop
    // immediate re-damage when player respawns near an enemy
    private float _hitCooldown = 0f;
    private const float HIT_COOLDOWN_TIME = 2f;

    protected NavMeshAgent _agent;

    // -----------------------------------------------------------------------
    // Unity Lifecycle
    // -----------------------------------------------------------------------

    protected virtual void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
    }

    protected virtual void Start()
    {
        if (_agent != null) _agent.speed = speed;
        transform.localScale = Vector3.one * size;

        Renderer rend = GetComponentInChildren<Renderer>();
        if (rend != null)
        {
            rend.material = new Material(rend.material);
            rend.material.color = enemyColor;
        }

        OnSpawn();
    }

    protected virtual void Update()
    {
        if (_hitCooldown > 0f) _hitCooldown -= Time.deltaTime;
        Move();
    }

    // -----------------------------------------------------------------------
    // Abstract
    // -----------------------------------------------------------------------

    public abstract void Move();
    public abstract void Attack();
    public abstract void Die();

    protected virtual void OnSpawn()
    {
        Debug.Log($"[EnemyBase] {gameObject.name} spawned. Speed={speed} Size={size}");
    }

    // -----------------------------------------------------------------------
    // Player contact — FIX: cooldown now also checks GameManager guard
    // -----------------------------------------------------------------------

    private void HitPlayer()
    {
        // FIX: don't deal damage if game is not running or a respawn is in progress
        if (!GameManager.Instance.IsRunning()) return;
        if (_hitCooldown > 0f) return;

        _hitCooldown = HIT_COOLDOWN_TIME;
        Attack(); // subclass can override for custom contact behaviour

        SFXManager.Instance?.Play("player_hurt");
        GameManager.Instance?.LoseLife();
    }

    protected virtual void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) HitPlayer();
    }

    protected virtual void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.CompareTag("Player")) HitPlayer();
    }

    protected virtual void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) HitPlayer();
    }

    protected virtual void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.collider.CompareTag("Player")) HitPlayer();
    }
}