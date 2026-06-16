using UnityEngine;

/// <summary>
/// PlatformPassenger: Attach to the TriggerActivatedPlatform (or any moving platform).
/// When the player stands on it, the platform's movement delta is applied to the player
/// via CharacterController.Move() so they ride it correctly without sliding.
///
/// Works alongside PlayerMovementController — does NOT replace it.
///
/// SETUP:
///   Attach this to the same GameObject as TriggerActivatedPlatform / MovingPlatform.
///   The platform needs a Collider (non-trigger) on top for the player to stand on.
/// </summary>
public class PlatformPassenger : MonoBehaviour
{
    // Rider currently on this platform
    private Transform _rider;
    private CharacterController _riderCC;
    private Vector3 _previousPosition;

    private void LateUpdate()
    {
        if (_rider == null) return;

        // How far did the platform move this frame?
        Vector3 delta = transform.position - _previousPosition;
        _previousPosition = transform.position;

        if (delta == Vector3.zero) return;

        // Push the rider by the same delta
        if (_riderCC != null)
            _riderCC.Move(delta);
        else
            _rider.position += delta;
    }

    // -----------------------------------------------------------------------
    // Detect player landing / leaving
    // -----------------------------------------------------------------------

    private void OnCollisionEnter(Collision collision)
    {
        if (!collision.collider.CompareTag("Player")) return;
        SetRider(collision.collider.transform);
    }

    private void OnCollisionExit(Collision collision)
    {
        if (!collision.collider.CompareTag("Player")) return;
        ClearRider();
    }

    // 2D support
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!collision.collider.CompareTag("Player")) return;
        SetRider(collision.collider.transform);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (!collision.collider.CompareTag("Player")) return;
        ClearRider();
    }

    private void SetRider(Transform rider)
    {
        _rider = rider;
        _riderCC = rider.GetComponent<CharacterController>();
        _previousPosition = transform.position;
    }

    private void ClearRider()
    {
        _rider = null;
        _riderCC = null;
    }
}