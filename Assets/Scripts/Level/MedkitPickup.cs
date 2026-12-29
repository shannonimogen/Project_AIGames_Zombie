using UnityEngine;

public class MedkitPickup : MonoBehaviour
{
    [Header("Healing Settings")]
    public float healAmount = 40f;

    [Header("Visual Feedback")]
    public bool rotateItem = true;
    public float rotationSpeed = 60f;

    private bool isCollected;

    void Update()
    {
        if (rotateItem)
        {
            transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (isCollected)
            return;

        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null && other.CompareTag("Player"))
        {
            playerHealth = other.GetComponent<PlayerHealth>();
        }

        if (playerHealth == null || playerHealth.isDead)
            return;

        // Jangan ambil medkit jika HP sudah penuh
        if (playerHealth.currentHealth >= playerHealth.maxHealth)
            return;

        isCollected = true;
        playerHealth.Heal(healAmount);

        Debug.Log($"Medkit picked up! +{healAmount} HP");
        Destroy(gameObject);
    }
}
