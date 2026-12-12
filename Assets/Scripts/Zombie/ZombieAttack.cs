using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(100)]
public class ZombieAttack : MonoBehaviour
{
    [Header("Attack Settings")]
    public float attackDamage = 10f;
    public float attackRange = 1.5f;
    public float attackCooldown = 1.5f;
    public float rotationSpeed = 10f;

    [Header("Attack Timing")]
    [Range(0f, 1f)]
    public float hitTime = 0.4f;

    [Header("Debug")]
    public bool isAttacking;
    public bool damageApplied;
    public float distanceToPlayer;

    private Animator animator;
    private NavMeshAgent agent;
    private ZombieAI zombieAI;
    private ZombieHealth zombieHealth;
    private PlayerHealth playerHealth;

    private int attackState;
    private int locomotionState;

    private float nextAttackTime;
    private float attackTimer;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        agent = GetComponent<NavMeshAgent>();
        zombieAI = GetComponent<ZombieAI>();
        zombieHealth = GetComponent<ZombieHealth>();

        attackState = Animator.StringToHash(
            "Base Layer.Attack"
        );

        locomotionState = Animator.StringToHash(
            "Base Layer.Locomotion"
        );
    }

    void Start()
    {
        playerHealth = FindFirstObjectByType<PlayerHealth>();
    }

    void Update()
    {
        if (playerHealth == null ||
            animator == null ||
            zombieAI == null ||
            agent == null)
            return;

        // Dead zombies cannot attack.
        if (animator.GetBool("IsDead") ||
            (zombieHealth != null && zombieHealth.IsDead))
        {
            isAttacking = false;
            return;
        }

        // Cancel attack when hit by the player.
        if (zombieHealth != null && zombieHealth.isHit)
        {
            isAttacking = false;
            return;
        }

        distanceToPlayer = Vector3.Distance(
            transform.position,
            playerHealth.transform.position
        );

        if (isAttacking)
        {
            UpdateAttack();
            return;
        }

        if (playerHealth.isDead)
            return;

        if (!zombieAI.enabled)
            return;

        if (zombieAI.currentState !=
            ZombieAI.ZombieState.Chase)
            return;

        if (distanceToPlayer > attackRange)
            return;

        if (Time.time < nextAttackTime)
            return;

        StartAttack();
    }

    void StartAttack()
    {
        if (!animator.HasState(0, attackState))
        {
            Debug.LogWarning(
                "Zombie Attack state missing.", this
            );

            nextAttackTime = Time.time + attackCooldown;
            return;
        }

        isAttacking = true;
        damageApplied = false;
        attackTimer = 0f;

        zombieAI.enabled = false;

        if (agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        animator.SetFloat("Speed", 0f);

        animator.CrossFadeInFixedTime(
            attackState, 0.05f, 0, 0f
        );
    }

    void UpdateAttack()
    {
        attackTimer += Time.deltaTime;

        if (playerHealth.isDead)
        {
            FinishAttack();
            return;
        }

        // Face the player before impact.
        if (!damageApplied)
        {
            Vector3 direction =
                playerHealth.transform.position -
                transform.position;

            direction.y = 0f;

            if (direction.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation =
                    Quaternion.LookRotation(direction);

                transform.rotation =
                    Quaternion.Slerp(
                        transform.rotation,
                        targetRotation,
                        rotationSpeed * Time.deltaTime
                    );
            }
        }

        AnimatorStateInfo state =
            animator.GetCurrentAnimatorStateInfo(0);

        if (state.fullPathHash == attackState)
        {
            // Apply damage once per attack.
            if (!damageApplied &&
                state.normalizedTime >= hitTime)
            {
                damageApplied = true;

                if (distanceToPlayer <= attackRange)
                {
                    playerHealth.TakeDamage(
                        attackDamage
                    );
                }
            }

            if (state.normalizedTime >= 1f)
            {
                FinishAttack();
                return;
            }
        }

        // Prevent animation lock.
        if (attackTimer > 5f)
            FinishAttack();
    }

    void FinishAttack()
    {
        isAttacking = false;

        nextAttackTime =
            Time.time + attackCooldown;

        if (zombieHealth != null &&
            (zombieHealth.IsDead || zombieHealth.isHit))
            return;

        if (animator.GetBool("IsDead"))
            return;

        animator.CrossFadeInFixedTime(
            locomotionState, 0.1f, 0, 0f
        );

        if (agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
        }

        zombieAI.enabled = true;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;

        Gizmos.DrawWireSphere(
            transform.position,
            attackRange
        );
    }
}
