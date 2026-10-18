//using UnityEngine;

//public class Bulletlife : MonoBehaviour
//{
//    private void OnTriggerEnter(Collider other)
//    {
//        if (other.CompareTag("Player"))
//        {
//            Destroy(gameObject);
//        }
//        if (other.CompareTag("Block"))
//        {
//            Destroy(gameObject);
//            Debug.Log("Bullet hit a block and was destroyed.");
//        }
//    }
//}

using UnityEngine;

public class Bulletlife : MonoBehaviour
{
    public float reflectSpeedMultiplier = 1.5f; // bounced bullets go a bit faster
    private Rigidbody rb;
    private bool reflected = false;


    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void OnTriggerEnter(Collider other)
    {
        // Hit the player (only before it's been blocked)
        if (!reflected && other.CompareTag("Player"))
        {
            Debug.Log("Player hit!");
            // TODO: damage the player here
            Destroy(gameObject);
            return;
        }

        // Blocked: turn around
        if (!reflected && other.CompareTag("Block"))
        {
            Reflect();
            return;
        }

        // Reflected bullet hits an enemy: stun it
        if (reflected && other.CompareTag("Enemy"))
        {
            EnemyAI enemy = other.GetComponentInParent<EnemyAI>();
            if (enemy != null)
                enemy.EnterStun();

            Debug.Log("Reflected bullet hit the enemy!");
            Destroy(gameObject);
        }
    }

    private void Reflect()
    {
        reflected = true;

        // flip the direction so it flies back the way it came
        rb.linearVelocity = -rb.linearVelocity * reflectSpeedMultiplier;
        transform.rotation = Quaternion.LookRotation(rb.linearVelocity);

        Debug.Log("Bullet blocked and sent back!");
    }
}