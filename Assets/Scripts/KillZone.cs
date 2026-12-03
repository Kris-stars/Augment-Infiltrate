using UnityEngine;
using UnityEngine.SceneManagement;

public class KillZone : MonoBehaviour
{
    public GameManager gameManager;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            gameManager.PlayerDied();
        }

        else if (other.CompareTag("Enemy"))
        {
            EnemyAI enemy =
                other.GetComponentInParent<EnemyAI>();

            if (enemy != null)
            {
                enemy.Die(false);
            }
        }
    }
}
