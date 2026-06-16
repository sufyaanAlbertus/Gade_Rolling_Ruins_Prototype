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
    public int maxHits = 5;
    public float hitFlashDuration = 0.3f;

    [Header("Boss Settings")]
    public float reachDistance = 1.2f;
    [Tooltip("Seconds the boss waits at each waypoint before moving on.")]
    public float waitAtWaypoint = 2f;

    [System.Serializable]
    public struct EdgeEntry
    {
        public int from;
        public int to;
    }

    private WaypointGraph _graph = new WaypointGraph();
    private int _currentNodeIndex;
    private bool _graphReady = false;
    private bool _agentReady = false;
    private bool _isWaiting = false;

    private int _hitsRemaining;
    private bool _isFlashing = false;
    private Renderer _renderer;
    private Color _originalColor;

    protected override void OnSpawn()
    {
        base.OnSpawn();

        _hitsRemaining = maxHits;
        _renderer = GetComponentInChildren<Renderer>();
        if (_renderer != null) _originalColor = _renderer.material.color;

        BuildGraph();
        StartCoroutine(InitAfterFrame());
    }

    private IEnumerator InitAfterFrame()
    {
        yield return null;

        if (_agent != null && _agent.isOnNavMesh)
        {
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

        foreach (Transform wp in waypoints)
            _graph.AddNode(wp);

        foreach (EdgeEntry e in edges)
            _graph.AddEdge(e.from, e.to);

        _currentNodeIndex = Mathf.Clamp(startNodeIndex, 0, waypoints.Length - 1);
        _graphReady = true;
    }

    public override void Move()
    {
        if (!_graphReady || !_agentReady || _isWaiting) return;
        if (_agent == null || !_agent.isOnNavMesh) return;
        if (_agent.pathPending) return;

        float dist = _agent.remainingDistance;
        if (dist == Mathf.Infinity || dist > reachDistance) return;

        // Reached waypoint — stop and wait before picking next
        StartCoroutine(WaitThenAdvance());
    }

    private IEnumerator WaitThenAdvance()
    {
        _isWaiting = true;
        _agent.ResetPath();
        _agent.velocity = Vector3.zero;

        Debug.Log($"[BossEnemy] Waiting {waitAtWaypoint}s at node {_currentNodeIndex}");
        yield return new WaitForSeconds(waitAtWaypoint);

        _currentNodeIndex = _graph.GetRandomNextIndex(_currentNodeIndex);
        SetDestination(_currentNodeIndex);
        Debug.Log($"[BossEnemy] Moving to node {_currentNodeIndex}: " +
                  $"{_graph.GetWaypoint(_currentNodeIndex)?.name}");

        _isWaiting = false;
    }

    private void SetDestination(int index)
    {
        Transform wp = _graph.GetWaypoint(index);
        if (wp == null || _agent == null || !_agent.isOnNavMesh) return;
        _agent.SetDestination(wp.position);
    }

    // -----------------------------------------------------------------------
    // Hit — called by PlayerProjectile on collision
    // -----------------------------------------------------------------------

    public void TakeHit()
    {
        if (_hitsRemaining <= 0) return;

        _hitsRemaining--;
        Debug.Log($"[BossEnemy] HIT! {_hitsRemaining}/{maxHits} remaining.");

        if (_hitsRemaining <= 0)
            Die();
        else if (!_isFlashing)
            StartCoroutine(HitFlash());
    }

    private IEnumerator HitFlash()
    {
        _isFlashing = true;
        if (_renderer != null) _renderer.material.color = Color.white;
        yield return new WaitForSeconds(hitFlashDuration);
        if (_renderer != null) _renderer.material.color = _originalColor;
        _isFlashing = false;
    }

    public override void Attack() { }

    public override void Die()
    {
        Debug.Log("[BossEnemy] Boss defeated!");
        GameManager.Instance?.AddCoin(5);
        Destroy(gameObject);
    }

    public int HitsRemaining => _hitsRemaining;
    public int MaxHits => maxHits;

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