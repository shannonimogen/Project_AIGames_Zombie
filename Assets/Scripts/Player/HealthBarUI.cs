using UnityEngine;
using UnityEngine.UI;

public class HealthBarUI : MonoBehaviour
{
    [Header("References")]
    public PlayerHealth playerHealth;
    public Slider healthSlider;

    void Awake()
    {
        if (healthSlider == null)
            healthSlider = GetComponent<Slider>();
    }

    void Start()
    {
        if (playerHealth == null || healthSlider == null)
            return;

        healthSlider.minValue = 0f;
        healthSlider.maxValue = playerHealth.maxHealth;
        healthSlider.value = playerHealth.currentHealth;
        healthSlider.interactable = false;
    }

    void Update()
    {
        if (playerHealth == null || healthSlider == null)
            return;

        healthSlider.value = playerHealth.currentHealth;
    }
}
