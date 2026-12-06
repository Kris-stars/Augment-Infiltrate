using UnityEngine;

// detects when the player reaches the finish zone
public class FinshZone : MonoBehaviour
{
    public GameManager gameManager;

    // check if the player enters the trigger
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            gameManager.LevelComplete();
        }
    }
}
