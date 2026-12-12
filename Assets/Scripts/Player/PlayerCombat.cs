
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{
    [Header("Combat Settings")]
    public float attackDamage = 50f;
    public float attackRange = 1.5f;
    public float attackAngle = 90f;

    [Header("Attack Timing")]
    [Range(0f, 1f)]
    public float hitTime = 0.4f;

    [Header("Debug")]
    public bool isAttacking;
    public bool damageApplied;

    private Animator animator;
    private PlayerWeaponGrip weaponGrip;
    private PlayerTakedown takedown;
    private PlayerMovement movement;
    private CharacterController controller;

    private int attackState;
    private int locomotionState;

    private bool attackStarted;
    private float attackTimer;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        weaponGrip = GetComponent<PlayerWeaponGrip>();
        takedown = GetComponent<PlayerTakedown>();
        movement = GetComponent<PlayerMovement>();
        controller = GetComponent<CharacterController>();

        attackState = Animator.StringToHash(
            "Base Layer.BatAttack"
        );

        locomotionState = Animator.StringToHash(
            "Base Layer.Locomotion"
        );
    }

    void Update()
    {
        if (isAttacking)
        {
            UpdateAttack();
            return;
        }

        if (Mouse.current == null)
            return;

        if (!weaponGrip.IsEquipped)
            return;

        if (takedown.isPerformingTakedown)
            return;

        if (movement.IsCrouching ||
            !controller.isGrounded)
            return;

        if (Keyboard.current != null &&
            Keyboard.current.qKey.wasPressedThisFrame)
            return;

        if (animator.IsInTransition(0))
            return;

        if (animator.GetCurrentAnimatorStateInfo(0)
            .fullPathHash != locomotionState)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            Attack();
        }
    }

    void Attack()
    {
        isAttacking = true;
        damageApplied = false;
        attackStarted = false;
        attackTimer = 0f;

        movement.enabled = false;

        animator.SetFloat("Speed", 0f);
        animator.SetTrigger("Attack");
    }

    void UpdateAttack()
    {
        attackTimer += Time.deltaTime;

        AnimatorStateInfo state =
            animator.GetCurrentAnimatorStateInfo(0);

        if (state.fullPathHash == attackState)
        {
            attackStarted = true;

            if (!damageApplied &&
                state.normalizedTime >= hitTime)
            {
                damageApplied = true;
                ApplyDamage();
            }
        }

        if (attackStarted &&
            state.fullPathHash == locomotionState &&
            !animator.IsInTransition(0))
        {
            FinishAttack();
        }

        // Prevent permanent movement lock.
        if (attackTimer > 5f)
        {
            animator.ResetTrigger("Attack");

            animator.CrossFadeInFixedTime(
                locomotionState, 0.1f, 0, 0f
            );

            FinishAttack();
        }
    }

    void FinishAttack()
    {
        isAttacking = false;
        movement.enabled = true;
    }

    void ApplyDamage()
    {
        ZombieHealth[] zombies =
            FindObjectsByType<ZombieHealth>(
                FindObjectsSortMode.None
            );

        foreach (ZombieHealth zombie in zombies)
        {
            if (zombie.IsDead)
                continue;

            Vector3 direction =
                zombie.transform.position -
                transform.position;

            if (Mathf.Abs(direction.y) > 1.5f)
                continue;

            direction.y = 0f;

            if (direction.magnitude > attackRange)
                continue;

            float angle = Vector3.Angle(
                transform.forward,
                direction
            );

            if (angle > attackAngle * 0.5f)
                continue;

            zombie.TakeDamage(attackDamage);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position, attackRange
        );

        Vector3 left =
            Quaternion.Euler(
                0f, -attackAngle / 2f, 0f
            ) * transform.forward;

        Vector3 right =
            Quaternion.Euler(
                0f, attackAngle / 2f, 0f
            ) * transform.forward;

        Gizmos.DrawRay(
            transform.position, left * attackRange
        );

        Gizmos.DrawRay(
            transform.position, right * attackRange
        );
    }
}
