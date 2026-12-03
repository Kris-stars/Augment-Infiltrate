using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

public class GameManager : MonoBehaviour
{
    [Header("UI")]
    public GameObject deathPanel;
    public GameObject victoryPanel;
    public TextMeshProUGUI completionTime;

    public TextMeshProUGUI victoryTitle;
    public GameObject nextLevelButton;

    [Header("Player References")]
    public PlayerInput playerInput;
    public PlayerCamInput playerCamera;
    public PlayerMovement playerMovement;

    private bool gameEnded = false;

    private void Start()
    {
        Time.timeScale = 1f;

        deathPanel.SetActive(false);
        victoryPanel.SetActive(false);
    }

    // Player has died
    public void PlayerDied()
    {
        if (gameEnded)
            return;

        EndGame();

        deathPanel.SetActive(true);
    }

    // Player has reached the finish line
    public void LevelComplete()
    {
        if (gameEnded)
            return;

        EndGame();

        completionTime.text = "Time: " +
            playerMovement.GetCompletionTime();

        // Check whether another level exists
        int nextLevel =
            SceneManager.GetActiveScene().buildIndex + 1;

        if (nextLevel < SceneManager.sceneCountInBuildSettings)
        {
            victoryTitle.text = "LEVEL COMPLETE!";
            nextLevelButton.SetActive(true);
        }
        else
        {
            victoryTitle.text = "YOU WIN!";
            nextLevelButton.SetActive(false);
        }

        victoryPanel.SetActive(true);
    }

    // Pause the game and disable controls
    private void EndGame()
    {
        gameEnded = true;

        playerMovement.StopTimer();

        playerInput.enabled = false;
        playerCamera.enabled = false;

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Restart current level
    public void Retry()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex);
    }

    // Load the next level
    public void NextLevel()
    {
        int nextLevel =
            SceneManager.GetActiveScene().buildIndex + 1;

        if (nextLevel < SceneManager.sceneCountInBuildSettings)
        {
            Time.timeScale = 1f;

            SceneManager.LoadScene(nextLevel);
        }
    }

    // Return to main menu
    public void Quit()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(0);
    }
}