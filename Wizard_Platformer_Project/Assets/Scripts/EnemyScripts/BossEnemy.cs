using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossEnemy : EnemyBase
{
    [Header("Boss Graph Patrol")]
    public Transform[] waypoints;
    public List<EdgeEntry> edges = new List<EdgeEntry>();
    public int startNodeIndex = 0;

    [Header("Boss Health")]
    public int maxHits = 6;
    public float hitFlashDuration = 0.3f;

    [Header("Boss Settings")]
    public float reachDistance = 1.2f;
    public float waitAtWaypoint = 2f;

    [Header("Rage Phase")]
    [Tooltip("Boss enters rage when hits drop to this value.")]
    public int rageThreshold = 3;
    public float rageSpeedMultiplier = 1.8f;
    public GameObject bossProjectilePrefab;
    [Tooltip("Empty child GO placed in front of boss — projectile spawns here.")]
    public Transform firePoint;
    [Tooltip("Empty child GO inside the Player — drag player chest GO here. Projectiles travel to this point.")]
    public Transform playerAimPoint;
    public float fireRate = 2f;
    public float projectileSpeed = 4f;
    public float projectileSpawnHeight = 1f;
    [Tooltip("Seconds the projectile travels before disappearing if it misses.")]
    public float projectileChaseTime = 3f;

    [System.Serializable]
    public struct EdgeEntry { public int from; public int to; }

    private WaypointGraph _graph = new WaypointGraph();
    private int _currentNodeIndex;
    private bool _graphReady = false;
    private bool _agentReady = false;
    private bool _isWaiting = false;

    private int _hitsRemaining;
    private bool _isFlashing = false;
    private bool _isEnraged = false;
    private bool _hitProcessed = false;
    private float _baseSpeed;
    private float _fireTimer = 0f;

    private Renderer _renderer;
    private Color _originalColor;
    private Transform _player;

    // Store original state for restart reset
    private Vector3 _startPosition;
    private Quaternion _startRotation;
    private int _startNodeIndex;

    // -----------------------------------------------------------------------
    // Init
    // -----------------------------------------------------------------------

    protected override void OnSpawn()
    {
        base.OnSpawn();

        // Cache starting transform for reset
        _startPosition = transform.position;
        _startRotation = transform.rotation;
        _startNodeIndex = startNodeIndex;

        _hitsRemaining = maxHits;
        _baseSpeed = speed;
        _renderer = GetComponentInChildren<Renderer>();
        if (_renderer != null) _originalColor = _renderer.material.color;

        FindPlayer();
        BuildGraph();
        StartCoroutine(InitAfterFrame());

        // Subscribe to game events
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameOver += OnGameOverHandler;
            GameManager.Instance.OnGameStart += OnGameStartHandler;
        }
    }

    private void OnDisable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameOver -= OnGameOverHandler;
            GameManager.Instance.OnGameStart -= OnGameStartHandler;
        }
    }

    // Player died / game over — freeze boss
    private void OnGameOverHandler()
    {
        StopAllCoroutines();
        _isWaiting = false;
        _agentReady = false;

        if (_agent != null)
        {
            _agent.ResetPath();
            _agent.velocity = Vector3.zero;
            _agent.isStopped = true;
        }

        // Destroy any projectiles still in the scene
        foreach (BossProjectile proj in FindObjectsOfType<BossProjectile>())
            Destroy(proj.gameObject);

        Debug.Log("[BossEnemy] Game over — boss frozen.");
    }

    // Restart — reset boss to original state
    private void OnGameStartHandler()
    {
        ResetBoss();
    }

    public void ResetBoss()
    {
        StopAllCoroutines();

        // Warp back to start position
        if (_agent != null && _agent.isOnNavMesh)
        {
            _agent.isStopped = false;
            _agent.Warp(_startPosition);
        }
        else
        {
            transform.position = _startPosition;
        }
        transform.rotation = _startRotation;

        // Reset graph patrol
        _currentNodeIndex = _startNodeIndex;
        _isWaiting = false;
        _graphReady = false;
        _graph = new WaypointGraph();
        BuildGraph();

        // Reset health and state
        _hitsRemaining = maxHits;
        _isEnraged = false;
        _isFlashing = false;
        _hitProcessed = false;
        _fireTimer = 0f;

        // Reset speed
        speed = _baseSpeed;
        if (_agent != null) _agent.speed = speed;

        // Reset colour
        if (_renderer != null) _renderer.material.color = _originalColor;

        // Destroy lingering projectiles
        foreach (BossProjectile proj in FindObjectsOfType<BossProjectile>())
            Destroy(proj.gameObject);

        Debug.Log("[BossEnemy] Boss reset — 6/6 HP, back at start position.");
        StartCoroutine(InitAfterFrame());
    }

    private void FindPlayer()
    {
        if (_player != null) return;
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            _player = playerObj.transform;
            Debug.Log($"[BossEnemy] Found player: {_player.name}");
        }
        else
        {
            Debug.LogWarning("[BossEnemy] Player not found — make sure Player tag is set.");
        }
    }

    private IEnumerator InitAfterFrame()
    {
        yield return null;
        if (_agent != null && _agent.isOnNavMesh)
        {
            _agent.isStopped = false;
            _agent.speed = speed;
            _agentReady = true;
            SetDestination(_currentNodeIndex);
            Debug.Log($"[BossEnemy] Ready — starting at node {_currentNodeIndex}");
        }
        else
        {
            Debug.LogError("[BossEnemy] NavMeshAgent NOT on NavMesh!");
        }
    }

    private void BuildGraph()
    {
        if (waypoints == null || waypoints.Length == 0)
        {
            Debug.LogError("[BossEnemy] No waypoints assigned!");
            return;
        }
        foreach (Transform wp in waypoints) _graph.AddNode(wp);
        foreach (EdgeEntry e in edges) _graph.AddEdge(e.from, e.to);
        _currentNodeIndex = Mathf.Clamp(startNodeIndex, 0, waypoints.Length - 1);
        _graphReady = true;
    }

    // -----------------------------------------------------------------------
    // Update
    // -----------------------------------------------------------------------

    protected override void Update()
    {
        // Freeze boss when game not running (game over / main menu)
        if (GameManager.Instance == null || !GameManager.Instance.IsRunning()) return;

        base.Update();

        if (_player == null) FindPlayer();

        if (_isEnraged && _isWaiting && _agentReady && _player != null && bossProjectilePrefab != null)
        {
            _fireTimer -= Time.deltaTime;
            if (_fireTimer <= 0f)
            {
                ShootAtPlayer();
                _fireTimer = fireRate;
            }
        }
    }

    // -----------------------------------------------------------------------
    // Patrol
    // -----------------------------------------------------------------------

    public override void Move()
    {
        if (!_graphReady || !_agentReady || _isWaiting) return;
        if (_agent == null || !_agent.isOnNavMesh) return;
        if (_agent.pathPending) return;

        float dist = _agent.remainingDistance;
        if (dist == Mathf.Infinity || dist > reachDistance) return;

        StartCoroutine(WaitThenAdvance());
    }

    private IEnumerator WaitThenAdvance()
    {
        _isWaiting = true;
        _agent.ResetPath();
        _agent.velocity = Vector3.zero;

        Debug.Log($"[BossEnemy] Reached node {_currentNodeIndex} — pausing {waitAtWaypoint}s");
        _fireTimer = 0.3f;

        yield return new WaitForSeconds(waitAtWaypoint);

        _currentNodeIndex = _graph.GetRandomNextIndex(_currentNodeIndex);
        SetDestination(_currentNodeIndex);
        Debug.Log($"[BossEnemy] Moving to node {_currentNodeIndex}");

        _isWaiting = false;
    }

    private void SetDestination(int index)
    {
        Transform wp = _graph.GetWaypoint(index);
        if (wp == null || _agent == null || !_agent.isOnNavMesh) return;
        _agent.SetDestination(wp.position);
    }

    // -----------------------------------------------------------------------
    // Rage phase
    // -----------------------------------------------------------------------

    private void EnterRage()
    {
        _isEnraged = true;
        _fireTimer = 0.5f;
        speed = _baseSpeed * rageSpeedMultiplier;
        if (_agent != null) _agent.speed = speed;

        if (_renderer != null) _renderer.material.color = Color.red;
        SFXManager.Instance?.Play("boss_rage");
        Debug.Log("[BossEnemy] RAGE PHASE!");
        StartCoroutine(RageFlash());
    }

    private IEnumerator RageFlash()
    {
        for (int i = 0; i < 5; i++)
        {
            if (_renderer != null) _renderer.material.color = Color.white;
            yield return new WaitForSeconds(0.08f);
            if (_renderer != null) _renderer.material.color = Color.red;
            yield return new WaitForSeconds(0.08f);
        }
    }

    private void ShootAtPlayer()
    {
        if (_player == null || bossProjectilePrefab == null) return;

        Vector3 spawnPos = firePoint != null
            ? firePoint.position
            : transform.position + Vector3.up * projectileSpawnHeight;

        Vector3 lookDir = _player.position - transform.position;
        lookDir.y = 0f;
        if (lookDir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(lookDir);

        GameObject proj = Instantiate(bossProjectilePrefab, spawnPos, transform.rotation);

        BossProjectile bp = proj.GetComponent<BossProjectile>();
        if (bp != null)
        {
            bp.ownerColliders = GetComponentsInChildren<Collider>(true);
            bp.speed = projectileSpeed;
            bp.chaseDuration = projectileChaseTime;
            bp.aimPoint = playerAimPoint != null ? playerAimPoint : _player;
        }

        SFXManager.Instance?.Play("boss_shoot");
        Debug.Log($"[BossEnemy] Fired projectile");
    }

    // -----------------------------------------------------------------------
    // Hit
    // -----------------------------------------------------------------------

    public void TakeHit()
    {
        if (_hitsRemaining <= 0) return;

        _hitsRemaining--;
        Debug.Log($"[BossEnemy] HIT! {_hitsRemaining}/{maxHits} remaining.");
        SFXManager.Instance?.Play("boss_hit");

        if (!_isEnraged && _hitsRemaining <= rageThreshold)
            EnterRage();

        if (_hitsRemaining <= 0)
            Die();
        else if (!_isFlashing)
            StartCoroutine(HitFlash());
    }

    private IEnumerator HitFlash()
    {
        _isFlashing = true;
        Color flash = _isEnraged ? Color.yellow : Color.white;
        if (_renderer != null) _renderer.material.color = flash;
        yield return new WaitForSeconds(hitFlashDuration);
        if (_renderer != null) _renderer.material.color = _isEnraged ? Color.red : _originalColor;
        _isFlashing = false;
    }

    public override void Attack() { }

    public override void Die()
    {
        Debug.Log("[BossEnemy] Boss defeated!");
        GameManager.Instance?.AddCoin(10);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameOver -= OnGameOverHandler;
            GameManager.Instance.OnGameStart -= OnGameStartHandler;
        }

        Destroy(gameObject);
    }

    public int HitsRemaining => _hitsRemaining;
    public int MaxHits => maxHits;
    public bool IsEnraged => _isEnraged;

    private void OnDrawGizmos()
    {
        if (waypoints == null) return;
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null) continue;
            Gizmos.color = (i == startNodeIndex) ? Color.green : Color.magenta;
            Gizmos.DrawSphere(waypoints[i].position, 0.35f);
        }
        if (edges == null) return;
        Gizmos.color = Color.yellow;
        foreach (EdgeEntry e in edges)
        {
            if (e.from < waypoints.Length && e.to < waypoints.Length &&
                waypoints[e.from] != null && waypoints[e.to] != null)
                Gizmos.DrawLine(waypoints[e.from].position, waypoints[e.to].position);
        }
    }
}