
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health Settings")]
    public float maxHealth = 100f;

    [Header("Death Animation")]
    public string deathStateName = "Death";
    public float deathTransitionDuration = 0.15f;

    [Header("Debug")]
    public float currentHealth;
    public bool isDead;

    private Animator animator;
    private PlayerMovement movement;
    private PlayerCombat combat;
    private PlayerTakedown takedown;
    private PlayerWeaponGrip weaponGrip;

    void Awake()
    {
        currentHealth = maxHealth;
        isDead = false;

        animator = GetComponent<Animator>();
        movement = GetComponent<PlayerMovement>();
        combat = GetComponent<PlayerCombat>();
        takedown = GetComponent<PlayerTakedown>();
        weaponGrip = GetComponent<PlayerWeaponGrip>();
    }

    public void TakeDamage(float damage)
    {
        if (isDead || damage <= 0f)
            return;

        // Prevent damage during takedown.
        if (takedown != null &&
            takedown.isPerformingTakedown)
            return;

        currentHealth = Mathf.Max(
            0f, currentHealth - damage
        );

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    public void Heal(float amount)
    {
        if (isDead || amount <= 0f)
            return;

        currentHealth = Mathf.Min(
            maxHealth,
            currentHealth + amount
        );
    }

    void Die()
    {
        isDead = true;

        if (movement != null)
            movement.enabled = false;

        if (combat != null)
            combat.enabled = false;

        if (takedown != null)
            takedown.enabled = false;

        if (weaponGrip != null)
            weaponGrip.enabled = false;

        if (animator != null && !string.IsNullOrEmpty(deathStateName))
        {
            animator.CrossFadeInFixedTime(deathStateName, deathTransitionDuration);
        }

        Debug.Log("Player Died!");
    }
}
