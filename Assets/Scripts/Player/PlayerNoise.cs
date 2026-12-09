using UnityEngine;

[RequireComponent(typeof(PlayerMovement))]
[RequireComponent(typeof(CharacterController))]
public class PlayerNoise : MonoBehaviour
{
    [Header("Noise Radius")]
    public float idleRadius = 0f;
    public float crouchRadius = 1f;
    public float walkRadius = 4f;
    public float runRadius = 8f;
    public float landingRadius = 6f;

    [Header("Landing Settings")]
    public float landingNoiseDuration = 0.3f;

    [Header("Debug Settings")]
    public bool showNoiseRadius = true;

    [SerializeField]
    private float currentNoiseRadius;

    public float CurrentNoiseRadius =>
        currentNoiseRadius;

    private PlayerMovement movement;
    private CharacterController controller;

    private bool wasGrounded;
    private bool initialized;
    private float landingTimer;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        controller = GetComponent<CharacterController>();
    }

    void LateUpdate()
    {
        bool grounded = controller.isGrounded;

        // Detect landing
        if (initialized && !wasGrounded && grounded)
        {
            landingTimer = landingNoiseDuration;
        }

        initialized = true;
        wasGrounded = grounded;

        // Calculate movement noise
        if (!grounded)
        {
            currentNoiseRadius = 0f;
        }
        else if (!movement.IsMoving)
        {
            currentNoiseRadius = idleRadius;
        }
        else if (movement.IsCrouching)
        {
            currentNoiseRadius = crouchRadius;
        }
        else if (movement.IsRunning)
        {
            currentNoiseRadius = runRadius;
        }
        else
        {
            currentNoiseRadius = walkRadius;
        }

        // Landing noise
        if (landingTimer > 0f)
        {
            currentNoiseRadius = Mathf.Max(
                currentNoiseRadius,
                landingRadius
            );

            landingTimer -= Time.deltaTime;
        }
    }

    void OnDrawGizmos()
    {
        if (!showNoiseRadius)
            return;

        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(
            transform.position,
            currentNoiseRadius
        );
    }
}
