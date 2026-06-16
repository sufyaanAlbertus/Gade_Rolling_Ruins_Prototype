using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Attach to Player. Right Mouse Button or Right Trigger to shoot.
/// Plays "shoot" SFX on fire.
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
    private PlayerControls _controls;
    private Camera _cam;

    private void Awake()
    {
        _controls = new PlayerControls();
        _cam = Camera.main;
    }

    private void OnEnable()
    {
        _controls.Enable();
        _controls.Player.Fire.performed += OnFire;
    }

    private void OnDisable()
    {
        _controls.Player.Fire.performed -= OnFire;
        _controls.Disable();
    }

    private void Update()
    {
        if (_cooldown > 0f) _cooldown -= Time.deltaTime;
    }

    private void OnFire(InputAction.CallbackContext ctx)
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsRunning()) return;
        if (_cooldown > 0f) return;

        Shoot();
        _cooldown = fireRate;
    }

    private void Shoot()
    {
        if (projectilePrefab == null) return;

        Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position + transform.forward;
        Vector3 direction = GetAimDirection(spawnPos);

        GameObject proj = Instantiate(projectilePrefab, spawnPos, Quaternion.LookRotation(direction));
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

            Rigidbody2D rb2d = proj.GetComponent<Rigidbody2D>();
            if (rb2d != null) rb2d.linearVelocity = new Vector2(direction.x, direction.y) * projectileSpeed;
        }

        // --- SFX ---
        SFXManager.Instance?.Play("shoot");
    }

    private Vector3 GetAimDirection(Vector3 fromPos)
    {
        if (_cam == null) _cam = Camera.main;

        bool isGamepad = Gamepad.current != null && Gamepad.current.wasUpdatedThisFrame;
        if (isGamepad) return transform.forward;

        Ray ray = _cam.ScreenPointToRay(Mouse.current.position.ReadValue());

        if (Physics.Raycast(ray, out RaycastHit hit3d, 200f))
            return (hit3d.point - fromPos).normalized;

        Plane plane = new Plane(Vector3.up, fromPos);
        if (plane.Raycast(ray, out float enter))
        {
            Vector3 worldPoint = ray.GetPoint(enter);
            Vector3 dir = worldPoint - fromPos;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) return dir.normalized;
        }

        return transform.forward;
    }
}