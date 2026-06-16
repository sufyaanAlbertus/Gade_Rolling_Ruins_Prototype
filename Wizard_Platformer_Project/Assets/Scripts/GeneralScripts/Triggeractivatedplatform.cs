using UnityEngine;

public class TriggerActivatedPlatform : MonoBehaviour
{
    [Header("Path")]
    [Tooltip("Starting position — platform sits here while locked.")]
    public Transform pointA;

    [Tooltip("End position — platform travels here once activated.")]
    public Transform pointB;

    [Header("Movement")]
    public float speed = 3f;

    [Tooltip("Loop back and forth between A and B once activated.")]
    public bool loop = true;

    private bool _isActivated = false;
    private Vector3 _targetPos;
    private Vector3 _pointAPos;
    private Vector3 _pointBPos;

    private void Start()
    {
        if (pointA == null || pointB == null)
        {
            Debug.LogError($"[TriggerActivatedPlatform] {name}: " +
                           "pointA or pointB not assigned!");
            enabled = false;
            return;
        }

        // Cache positions so moving the empty GOs later doesn't break anything
        _pointAPos = pointA.position;
        _pointBPos = pointB.position;
        _targetPos = _pointBPos;

        // Snap to pointA start position
        transform.position = _pointAPos;

        Debug.Log($"[TriggerActivatedPlatform] {name}: Ready. " +
                  $"A={_pointAPos}  B={_pointBPos}  dist={Vector3.Distance(_pointAPos, _pointBPos):F2}");
    }

    private void Update()
    {
        if (!_isActivated) return;

        transform.position = Vector3.MoveTowards(
            transform.position, _targetPos, speed * Time.deltaTime);

        if (Vector3.Distance(transform.position, _targetPos) < 0.01f)
        {
            if (loop)
                _targetPos = (_targetPos == _pointAPos) ? _pointBPos : _pointAPos;
        }
    }

    public void Activate()
    {
        if (_isActivated)
        {
            Debug.Log($"[TriggerActivatedPlatform] {name}: Already activated.");
            return;
        }

        _isActivated = true;
        _targetPos = _pointBPos;
        Debug.Log($"[TriggerActivatedPlatform] {name}: ACTIVATED — " +
                  $"moving from {transform.position} toward {_targetPos}");
    }

    private void OnDrawGizmos()
    {
        if (pointA == null || pointB == null) return;
        Gizmos.color = _isActivated ? Color.green : Color.red;
        Gizmos.DrawSphere(pointA.position, 0.2f);
        Gizmos.DrawSphere(pointB.position, 0.2f);
        Gizmos.DrawLine(pointA.position, pointB.position);
    }
}