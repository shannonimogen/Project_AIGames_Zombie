
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float walkSpeed = 2f;
    public float runSpeed = 5f;
    public float rotationSpeed = 12f;

    [Header("Jump Settings")]
    public float jumpHeight = 1.2f;
    public float gravity = -9.81f;
    public float jumpAnimationOffset = 0f;

    [Header("Stealth Settings")]
    public float crouchSpeed = 1.5f;

    private CharacterController controller;
    private Animator animator;
    private Transform cameraTransform;

    private float verticalVelocity;
    private bool isJumping;

    public bool IsCrouching { get; private set; }
    public bool IsRunning { get; private set; }
    public bool IsMoving { get; private set; }

    void Start()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();

        if (Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    void Update()
    {
        if (Keyboard.current == null)
            return;

        var keyboard = Keyboard.current;

        // Keyboard Input
        float horizontal = 0f;
        float vertical = 0f;

        if (keyboard.wKey.isPressed)
            vertical += 1f;

        if (keyboard.sKey.isPressed)
            vertical -= 1f;

        if (keyboard.aKey.isPressed)
            horizontal -= 1f;

        if (keyboard.dKey.isPressed)
            horizontal += 1f;

        // Camera Relative Movement
        Vector3 direction;

        if (cameraTransform != null)
        {
            Vector3 forward = cameraTransform.forward;
            Vector3 right = cameraTransform.right;

            forward.y = 0f;
            right.y = 0f;

            forward.Normalize();
            right.Normalize();

            direction = (
                forward * vertical +
                right * horizontal
            ).normalized;
        }
        else
        {
            direction = new Vector3(
                horizontal, 0f, vertical
            ).normalized;
        }

        // Ground Check
        bool grounded = controller.isGrounded;

        // Crouch Input
        bool crouchPressed = keyboard.cKey.isPressed;

        IsCrouching =
            crouchPressed &&
            grounded &&
            !isJumping;

        IsMoving =
            direction.sqrMagnitude > 0.01f;

        IsRunning =
            keyboard.leftShiftKey.isPressed &&
            !IsCrouching &&
            IsMoving;

        // Movement Speed
        float moveSpeed = walkSpeed;

        if (IsCrouching)
            moveSpeed = crouchSpeed;
        else if (IsRunning)
            moveSpeed = runSpeed;

        // Player Rotation
        if (IsMoving)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(direction);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }

        // Ground Velocity
        if (grounded && !isJumping &&
            verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        // Jump
        if (grounded &&
            !isJumping &&
            !IsCrouching &&
            keyboard.spaceKey.wasPressedThisFrame)
        {
            isJumping = true;

            verticalVelocity = Mathf.Sqrt(
                jumpHeight * -2f * gravity
            );

            if (animator != null)
            {
                animator.SetBool("IsGrounded", false);
                animator.SetBool("IsCrouching", false);

                animator.CrossFadeInFixedTime(
                    "Base Layer.Jump",
                    0.04f,
                    0,
                    jumpAnimationOffset
                );
            }
        }

        // Gravity
        verticalVelocity += gravity * Time.deltaTime;

        // Apply Movement
        Vector3 velocity = direction * moveSpeed;
        velocity.y = verticalVelocity;

        CollisionFlags flags = controller.Move(
            velocity * Time.deltaTime
        );

        // Ceiling Collision
        if ((flags & CollisionFlags.Above) != 0 &&
            verticalVelocity > 0f)
        {
            verticalVelocity = 0f;
        }

        // Landing
        bool landed =
            (flags & CollisionFlags.Below) != 0 &&
            verticalVelocity <= 0f;

        if (landed)
        {
            isJumping = false;
            verticalVelocity = -2f;
        }

        // Animation Speed
        float animationSpeed = 0f;

        if (IsMoving)
        {
            if (IsCrouching)
                animationSpeed = 0.5f;
            else
                animationSpeed = IsRunning ? 1f : 0.5f;
        }

        // Update Animator
        if (animator != null)
        {
            animator.SetFloat(
                "Speed",
                animationSpeed,
                0.1f,
                Time.deltaTime
            );

            animator.SetBool(
                "IsGrounded",
                landed && !isJumping
            );

            animator.SetBool(
                "IsCrouching",
                IsCrouching
            );
        }
    }
}
