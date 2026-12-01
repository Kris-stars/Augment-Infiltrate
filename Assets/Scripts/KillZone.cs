using UnityEngine;
using UnityEngine.SceneManagement;

public class KillZone : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // Restart the current level
            SceneManager.LoadScene(
                SceneManager.GetActiveScene().buildIndex
            );
        }
        else if (other.CompareTag("Enemy"))
        {
            EnemyAI enemy = other.GetComponentInParent<EnemyAI>();

            if (enemy != null)
            {
                enemy.Die(false);
            }
        }
    }
}
