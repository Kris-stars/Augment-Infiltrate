using UnityEngine;
using UnityEngine.SceneManagement;

// controls the main menu buttons
public class MainMenu : MonoBehaviour
{
    // reset time and show the mouse cursor
    private void Start()
    {
        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // load the first level
    public void PlayGame()
    {
        SceneManager.LoadScene(1);
    }

    // close the game
    public void QuitGame()
    {
        Application.Quit();


    }
}