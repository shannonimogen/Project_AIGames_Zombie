using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class ZombieHealth : MonoBehaviour
{
    [Header("Health Settings")]
    public float maxHealth = 100f;

    [Header("Debug")]
    public float currentHealth;
    public bool isDead;
    public bool isHit;

    private Animator animator;
    private ZombieAI zombieAI;
    private ZombieAttack zombieAttack;
    private NavMeshAgent agent;
    private Coroutine hitRoutine;

    private int hitState;
    private int deathState;
    private int locomotionState;

    public bool IsDead =>
        isDead || (animator != null &&
        animator.GetBool("IsDead"));

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        zombieAI = GetComponent<ZombieAI>();
        zombieAttack = GetComponent<ZombieAttack>();
        agent = GetComponent<NavMeshAgent>();

        currentHealth = maxHealth;

        hitState = Animator.StringToHash("Base Layer.Hit");
        deathState = Animator.StringToHash("Base Layer.Death");
        locomotionState = Animator.StringToHash(
            "Base Layer.Locomotion"
        );
    }

    void Update()
    {
        // Synchronize health after stealth takedown.
        if (!isDead && animator.GetBool("IsDead"))
        {
            isDead = true;
            currentHealth = 0f;
        }
    }

    public void TakeDamage(float damage)
    {
        if (IsDead || damage <= 0f)
            return;

        bool isAttacking =
            zombieAttack != null && zombieAttack.isAttacking;

        // Ignore zombies undergoing stealth takedown,
        // but allow damage while the zombie is attacking.
        if (!zombieAI.enabled && !isHit && !isAttacking)
            return;

        currentHealth = Mathf.Max(
            0f, currentHealth - damage
        );

        if (hitRoutine != null)
        {
            StopCoroutine(hitRoutine);
            hitRoutine = null;
        }

        if (currentHealth <= 0f)
        {
            Die();
        }
        else
        {
            hitRoutine = StartCoroutine(HitReaction());
        }
    }

    IEnumerator HitReaction()
    {
        isHit = true;

        zombieAI.enabled = false;

        if (agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        animator.SetFloat("Speed", 0f);

        animator.CrossFadeInFixedTime(
            hitState, 0.05f, 0, 0f
        );

        yield return WaitForAnimation(hitState);

        if (IsDead)
            yield break;

        animator.CrossFadeInFixedTime(
            locomotionState, 0.1f, 0, 0f
        );

        if (agent.enabled && agent.isOnNavMesh)
            agent.isStopped = false;

        zombieAI.enabled = true;

        isHit = false;
        hitRoutine = null;
    }

    void Die()
    {
        isDead = true;
        isHit = false;

        zombieAI.enabled = false;

        if (agent.enabled)
        {
            if (agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }

            agent.enabled = false;
        }

        animator.speed = 1f;
        animator.applyRootMotion = false;
        animator.SetFloat("Speed", 0f);

        animator.CrossFadeInFixedTime(
            deathState, 0.05f, 0, 0f
        );

        StartCoroutine(FinishDeath());
    }

    IEnumerator FinishDeath()
    {
        yield return WaitForAnimation(deathState);

        animator.Play(deathState, 0, 0.99999f);
        animator.Update(0f);
        animator.speed = 0f;

        // Ground alignment starts after death finishes.
        animator.SetBool("IsDead", true);
    }

    IEnumerator WaitForAnimation(int stateHash)
    {
        float elapsed = 0f;

        while (elapsed < 15f)
        {
            AnimatorStateInfo state =
                animator.GetCurrentAnimatorStateInfo(0);

            if (state.fullPathHash == stateHash &&
                state.normalizedTime >= 1f &&
                !animator.IsInTransition(0))
            {
                yield break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        Debug.LogWarning("Zombie animation timed out.");
    }
}
