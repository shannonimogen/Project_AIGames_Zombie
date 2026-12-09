using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerMovement))]
[RequireComponent(typeof(CharacterController))]
public class PlayerTakedown : MonoBehaviour
{
    [Header("Takedown Settings")]
    public float takedownRange = 1.2f;
    public float behindAngle = 60f;
    public float positionOffset = 0.65f;
    public float takedownDuration = 3f;

    [Header("Animation Settings")]
    public float playerAnimationSpeed = 1f;
    public float zombieAnimationSpeed = 1f;

    [Header("Debug")]
    public bool canTakedown;
    public bool isPerformingTakedown;
    public ZombieAI currentTarget;

    private PlayerMovement movement;
    private CharacterController controller;
    private Animator animator;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        if (isPerformingTakedown)
            return;

        currentTarget = FindTarget();
        canTakedown = currentTarget != null;

        if (Keyboard.current == null)
            return;

        if (canTakedown &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            StartCoroutine(
                PerformTakedown(currentTarget)
            );
        }
    }

    // Find a valid zombie
    ZombieAI FindTarget()
    {
        if (!movement.IsCrouching ||
            !controller.isGrounded)
        {
            return null;
        }

        ZombieAI[] zombies =
            FindObjectsByType<ZombieAI>(
                FindObjectsSortMode.None
            );

        ZombieAI closest = null;
        float closestDistance = takedownRange;

        foreach (ZombieAI zombie in zombies)
        {
            if (!zombie.isActiveAndEnabled)
                continue;

            if (zombie.currentState ==
                ZombieAI.ZombieState.Chase)
            {
                continue;
            }

            if (zombie.canSeePlayer)
                continue;

            float distance = Vector3.Distance(
                transform.position,
                zombie.transform.position
            );

            if (distance > closestDistance)
                continue;

            Vector3 directionToPlayer =
                transform.position -
                zombie.transform.position;

            directionToPlayer.y = 0f;

            if (directionToPlayer.sqrMagnitude < 0.001f)
                continue;

            float angle = Vector3.Angle(
                -zombie.transform.forward,
                directionToPlayer.normalized
            );

            if (angle > behindAngle)
                continue;

            closest = zombie;
            closestDistance = distance;
        }

        return closest;
    }

    // Perform synchronized animation
    IEnumerator PerformTakedown(ZombieAI zombie)
    {
        Animator zombieAnimator =
            zombie.GetComponentInChildren<Animator>();

        NavMeshAgent zombieAgent =
            zombie.GetComponent<NavMeshAgent>();

        int playerState = Animator.StringToHash(
            "Base Layer.Takedown"
        );

        int zombieState = Animator.StringToHash(
            "Base Layer.TakedownVictim"
        );

        if (animator == null ||
            zombieAnimator == null ||
            !animator.HasState(0, playerState) ||
            !zombieAnimator.HasState(0, zombieState))
        {
            Debug.LogWarning(
                "Takedown animation state missing."
            );

            yield break;
        }

        isPerformingTakedown = true;
        canTakedown = false;

        // Stop movement and AI
        movement.enabled = false;
        zombie.enabled = false;

        if (zombieAgent != null &&
            zombieAgent.enabled)
        {
            if (zombieAgent.isOnNavMesh)
            {
                zombieAgent.isStopped = true;
                zombieAgent.ResetPath();
            }

            zombieAgent.enabled = false;
        }

        // Align player behind zombie
        Vector3 targetPosition =
            zombie.transform.position -
            zombie.transform.forward * positionOffset;

        targetPosition.y = transform.position.y;

        controller.enabled = false;

        transform.position = targetPosition;
        transform.rotation = zombie.transform.rotation;

        // Reset movement animation
        animator.SetFloat("Speed", 0f);
        animator.SetBool("IsCrouching", false);
        zombieAnimator.SetFloat("Speed", 0f);

        // Store original animation speeds
        float originalPlayerSpeed = animator.speed;
        float originalZombieSpeed = zombieAnimator.speed;

        animator.applyRootMotion = false;
        zombieAnimator.applyRootMotion = false;

        animator.speed = playerAnimationSpeed;
        zombieAnimator.speed = zombieAnimationSpeed;

        // Play both animations
        animator.Play(playerState, 0, 0f);
        zombieAnimator.Play(zombieState, 0, 0f);

        yield return new WaitForSeconds(
            takedownDuration
        );

        // Keep zombie in final pose
        zombieAnimator.Play(zombieState, 0, 1f);
        zombieAnimator.Update(0f);
        zombieAnimator.speed = 0f;

        zombieAnimator.SetBool("IsDead", true);

        // Restore player
        animator.speed = originalPlayerSpeed;

        animator.Play(
            "Base Layer.Locomotion",
            0,
            0f
        );

        controller.enabled = true;
        movement.enabled = true;

        currentTarget = null;
        isPerformingTakedown = false;
    }

    // Temporary interaction prompt
    void OnGUI()
    {
        if (!canTakedown ||
            isPerformingTakedown ||
            currentTarget == null ||
            Camera.main == null)
        {
            return;
        }

        Vector3 screenPosition =
            Camera.main.WorldToScreenPoint(
                currentTarget.transform.position +
                Vector3.up * 2.2f
            );

        if (screenPosition.z <= 0f)
            return;

        GUIStyle style = new GUIStyle(GUI.skin.box);
        style.fontSize = 20;
        style.alignment = TextAnchor.MiddleCenter;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.white;

        GUI.Box(
            new Rect(
                screenPosition.x - 90f,
                Screen.height - screenPosition.y,
                180f,
                40f
            ),
            "[E] TAKEDOWN",
            style
        );
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;

        Gizmos.DrawWireSphere(
            transform.position,
            takedownRange
        );
    }
}
