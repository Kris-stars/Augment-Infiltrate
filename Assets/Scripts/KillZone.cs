using UnityEngine;
using UnityEngine.SceneManagement;

// handles objects falling into the kill zone
public class KillZone : MonoBehaviour
{
    public GameManager gameManager;

    // check what enters the kill zone
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // show the death screen for the player
            gameManager.PlayerDied();
        }

        else if (other.CompareTag("Enemy"))
        {
            // find the enemy script
            EnemyAI enemy =
                other.GetComponentInParent<EnemyAI>();

            if (enemy != null)
            {
                // kill the enemy without recalling the disc
                enemy.Die(false);
            }
        }
    }
}
