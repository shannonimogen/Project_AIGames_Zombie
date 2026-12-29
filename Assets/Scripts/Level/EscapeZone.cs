using UnityEngine;
using UnityEngine.SceneManagement;

public class EscapeZone : MonoBehaviour
{
    [Header("References")]
    public GameObject victoryPanel;
    public PlayerHealth playerHealth;

    private bool hasEscaped;

    void Start()
    {
        if (playerHealth == null)
        {
            playerHealth = FindFirstObjectByType<PlayerHealth>();
        }

        if (victoryPanel != null)
        {
            victoryPanel.SetActive(false);
        }

        hasEscaped = false;
    }

    void OnTriggerEnter(Collider other)
    {
        if (hasEscaped)
            return;

        if (playerHealth != null && playerHealth.isDead)
            return;

        // Pastikan yang masuk zona adalah Player
        if (other.GetComponentInParent<PlayerHealth>() != null || other.CompareTag("Player"))
        {
            TriggerVictory();
        }
    }

    void TriggerVictory()
    {
        hasEscaped = true;

        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
        }

        // Hentikan pergerakan dan aksi player saat menang
        if (playerHealth != null)
        {
            var movement = playerHealth.GetComponent<PlayerMovement>();
            if (movement != null) movement.enabled = false;

            var combat = playerHealth.GetComponent<PlayerCombat>();
            if (combat != null) combat.enabled = false;

            var takedown = playerHealth.GetComponent<PlayerTakedown>();
            if (takedown != null) takedown.enabled = false;

            var weaponGrip = playerHealth.GetComponent<PlayerWeaponGrip>();
            if (weaponGrip != null) weaponGrip.enabled = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log("Player Escaped! Victory!");
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.buildIndex);
    }
}
