
using UnityEngine;

// handles bullet hits and blocking
public class Bulletlife : MonoBehaviour
{
    public float reflectSpeedMultiplier = 1.5f; // bounced bullets go a bit faster
    [Range(0f, 1f)]
    public float bulletBoostLoss = 0.1f;
    private Rigidbody rb;
    private bool reflected = false;


    // get the bullet rigidbody
    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

    }

    private void OnTriggerEnter(Collider other)
    {
        // hit the player (only before it's been blocked)
        if (!reflected && other.CompareTag("Player"))
        {
            // reduce the player speed boost
            SpeedManager sm = other.GetComponentInParent<SpeedManager>();
            sm.TakeHit(bulletBoostLoss);

            Destroy(gameObject);
            return;
        }

        // blocked: turn around
        if (!reflected && other.CompareTag("Block"))
        {
            Reflect();
            return;
        }

        // reflected bullet hits an enemy: stun it
        if (reflected && other.CompareTag("Enemy"))
        {
            EnemyAI enemy = other.GetComponentInParent<EnemyAI>();
            if (enemy != null)
                enemy.EnterStun();

            
            Destroy(gameObject);
        }
    }

    // send the bullet back towards the enemy
    private void Reflect()
    {
        reflected = true;

        // flip the direction so it flies back the way it came
        rb.linearVelocity = -rb.linearVelocity * reflectSpeedMultiplier;
        transform.rotation = Quaternion.LookRotation(rb.linearVelocity);

    }
}