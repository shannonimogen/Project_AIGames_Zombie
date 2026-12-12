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
    public float animationTimeout = 30f;

    [Header("Animation Settings")]
    public float playerAnimationSpeed = 1f;
    public float zombieAnimationSpeed = 1f;

    [Header("Debug")]
    [Range(0f, 1f)] public float playerProgress;
    [Range(0f, 1f)] public float zombieProgress;
    public bool canTakedown;
    public bool isPerformingTakedown;
    public ZombieAI currentTarget;

    private PlayerMovement movement;
    private CharacterController controller;
    private Animator animator;
    private PlayerWeaponGrip weaponGrip;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
        weaponGrip = GetComponent<PlayerWeaponGrip>();
    }

    void Update()
    {
        if (isPerformingTakedown)
            return;

        // Disable takedown while armed.
        if (weaponGrip != null && weaponGrip.IsEquipped)
        {
            currentTarget = null;
            canTakedown = false;
            return;
        }

        // Give Q priority when Q and E are pressed together.
        if (weaponGrip != null &&
            Keyboard.current != null &&
            Keyboard.current.qKey.wasPressedThisFrame)
        {
            currentTarget = null;
            canTakedown = false;
            return;
        }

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

        animator.applyRootMotion = false;
        zombieAnimator.applyRootMotion = false;

        animator.speed = Mathf.Max(0.01f, playerAnimationSpeed);
        zombieAnimator.speed = Mathf.Max(0.01f, zombieAnimationSpeed);

        // Play both animations
        animator.CrossFadeInFixedTime(
        playerState, 0.12f, 0, 0f
        );

        zombieAnimator.CrossFadeInFixedTime(
            zombieState, 0.12f, 0, 0f
        );

        playerProgress = zombieProgress = 0f;
        float elapsed = 0f;
        while (elapsed < animationTimeout)
        {
            playerProgress = ReadProgress(animator, playerState, playerProgress);
            zombieProgress = ReadProgress(zombieAnimator, zombieState, zombieProgress);
            if (zombieProgress >= 1f && zombieAnimator.speed != 0f)
            {
                zombieAnimator.Play(zombieState, 0, 0.99999f);
                zombieAnimator.Update(0f);
                zombieAnimator.speed = 0f;
            }
            if (playerProgress >= 1f && zombieProgress >= 1f)
                break;
            elapsed += Time.deltaTime;
            yield return null;
        }
        if (playerProgress < 1f || zombieProgress < 1f)
            Debug.LogWarning("Takedown animation timed out. Check state transitions and clip settings.");

        // Stealth kill: retain the victim pose, never play combat Death.
        zombieAnimator.speed = 0f;
        zombieAnimator.SetBool("IsDead", true);

        // Restore player
        animator.speed = originalPlayerSpeed;

        animator.CrossFadeInFixedTime(
        "Base Layer.Locomotion",
         0.15f,
         0, 0f
         );

        controller.enabled = true;
        movement.enabled = true;

        currentTarget = null;
        isPerformingTakedown = false;

    }

    static float ReadProgress(Animator target, int state, float previous)
    {
        AnimatorStateInfo info = target.GetCurrentAnimatorStateInfo(0);
        if (info.fullPathHash == state)
            return Mathf.Max(previous, Mathf.Clamp01(info.normalizedTime));
        if (target.IsInTransition(0))
        {
            info = target.GetNextAnimatorStateInfo(0);
            if (info.fullPathHash == state)
                return Mathf.Max(previous, Mathf.Clamp01(info.normalizedTime));
        }
        return previous;
    }

    // Temporary interaction prompt
    void OnGUI()
    {
        if (weaponGrip != null && weaponGrip.IsEquipped)
            return;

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
