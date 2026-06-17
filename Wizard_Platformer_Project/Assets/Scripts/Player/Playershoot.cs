using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Attach to Player. Right Mouse Button or Right Trigger to shoot.
/// Uses Mouse.current and Gamepad.current directly — no Fire action needed
/// in PlayerControls, so no MissingMethodException.
/// </summary>
public class PlayerShoot : MonoBehaviour
{
    [Header("Projectile")]
    public GameObject projectilePrefab;

    [Tooltip("Child Transform at the player's gun/hand tip.")]
    public Transform firePoint;

    [Header("Settings")]
    public float fireRate = 0.4f;
    public float projectileSpeed = 18f;

    private float _cooldown = 0f;
    private Camera _cam;

    private void Awake()
    {
        _cam = Camera.main;
    }

    private void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsRunning()) return;

        if (_cooldown > 0f) _cooldown -= Time.deltaTime;

        // Right mouse button OR right trigger on gamepad
        bool fired = false;

        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            fired = true;

        if (Gamepad.current != null && Gamepad.current.rightTrigger.wasPressedThisFrame)
            fired = true;

        if (fired && _cooldown <= 0f)
        {
            Shoot();
            _cooldown = fireRate;
        }
    }

    private void Shoot()
    {
        if (projectilePrefab == null)
        {
            Debug.LogWarning("[PlayerShoot] No projectilePrefab assigned!");
            return;
        }

        Vector3 spawnPos = firePoint != null ? firePoint.position
                                              : transform.position + transform.forward;
        Vector3 direction = GetAimDirection(spawnPos);

        GameObject proj = Instantiate(projectilePrefab, spawnPos,
                                      Quaternion.LookRotation(direction));
        proj.tag = "PlayerProjectile";

        PlayerProjectile pp = proj.GetComponent<PlayerProjectile>();
        if (pp != null)
        {
            pp.SetDirection(direction);
        }
        else
        {
            Rigidbody rb = proj.GetComponent<Rigidbody>();
            if (rb != null) rb.linearVelocity = direction * projectileSpeed;
        }

        SFXManager.Instance?.Play("shoot");
    }

    private Vector3 GetAimDirection(Vector3 fromPos)
    {
        if (_cam == null) _cam = Camera.main;

        bool isGamepad = Gamepad.current != null && Gamepad.current.wasUpdatedThisFrame;
        if (isGamepad) return transform.forward;

        // Mouse: raycast from camera through cursor into world
        if (Mouse.current != null)
        {
            Ray ray = _cam.ScreenPointToRay(Mouse.current.position.ReadValue());

            if (Physics.Raycast(ray, out RaycastHit hit, 200f))
                return (hit.point - fromPos).normalized;

            Plane plane = new Plane(Vector3.up, fromPos);
            if (plane.Raycast(ray, out float enter))
            {
                Vector3 worldPoint = ray.GetPoint(enter);
                Vector3 dir = worldPoint - fromPos;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f) return dir.normalized;
            }
        }

        return transform.forward;
    }
}