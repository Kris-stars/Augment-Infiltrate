using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

// controls the game screens and level changes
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

    [Header("Game Audio")]
    public AudioSource audioSource;
    public AudioClip deathSound;
    public AudioClip victorySound;

    private bool gameEnded = false;

    // reset time and hide the end screens
    private void Start()
    {
        Time.timeScale = 1f;

        deathPanel.SetActive(false);
        victoryPanel.SetActive(false);
    }

    // player has died
    public void PlayerDied()
    {

        // stop the game ending more than once
        if (gameEnded)
            return;

        // play the death sound
        audioSource.PlayOneShot(deathSound);

        EndGame();

        deathPanel.SetActive(true);
    }

    // player has reached the finish line
    public void LevelComplete()
    {
        // stop the game ending more than once
        if (gameEnded)
            return;

        EndGame();

        // display the completion time
        completionTime.text = "Time: " +
            playerMovement.GetCompletionTime();

        // check whether another level exists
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

        // show the victory screen and play the sound
        victoryPanel.SetActive(true);
        audioSource.PlayOneShot(victorySound);
    }

    // pause the game and disable controls
    private void EndGame()
    {
        gameEnded = true;

        // stop the timer and player controls
        playerMovement.StopTimer();

        playerInput.enabled = false;
        playerCamera.enabled = false;



        // pause the game
        Time.timeScale = 0f;

        // unlock and show the mouse cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // restart current level
    public void Retry()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex);
    }

    // load the next level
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

    // return to main menu
    public void Quit()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(0);
    }
}