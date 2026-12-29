using UnityEngine;
using TMPro;

public class ObjectiveUI : MonoBehaviour
{
    [Header("References")]
    public TMP_Text objectiveText;
    public PlayerHealth playerHealth;
    public GameObject gameOverPanel;
    public GameObject victoryPanel;

    [Header("Text")]
    public string currentObjective = "OBJECTIVE: Reach the Escape Point";

    void Start()
    {
        if (playerHealth == null)
        {
            playerHealth = FindFirstObjectByType<PlayerHealth>();
        }

        if (objectiveText != null)
        {
            objectiveText.text = currentObjective;
            objectiveText.gameObject.SetActive(true);
        }
    }

    void Update()
    {
        if (objectiveText == null)
            return;

        bool isGameEnded =
            (playerHealth != null && playerHealth.isDead) ||
            (gameOverPanel != null && gameOverPanel.activeSelf) ||
            (victoryPanel != null && victoryPanel.activeSelf);

        objectiveText.gameObject.SetActive(!isGameEnded);
    }
}
