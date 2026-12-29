using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverUI : MonoBehaviour
{
    [Header("References")]
    public PlayerHealth playerHealth;
    public GameObject gameOverPanel;

    [Header("Settings")]
    public float showDelay = 1.5f;

    private bool hasTriggeredGameOver;
    private float timer;

    void Start()
    {
        if (playerHealth == null)
        {
            playerHealth = FindFirstObjectByType<PlayerHealth>();
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        hasTriggeredGameOver = false;
        timer = 0f;
    }

    void Update()
    {
        if (hasTriggeredGameOver || playerHealth == null)
            return;

        if (playerHealth.isDead)
        {
            timer += Time.deltaTime;
            if (timer >= showDelay)
            {
                ShowGameOver();
            }
        }
    }

    void ShowGameOver()
    {
        hasTriggeredGameOver = true;

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.buildIndex);
    }
}
