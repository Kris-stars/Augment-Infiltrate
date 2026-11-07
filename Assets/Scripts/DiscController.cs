using UnityEngine;
using System.Collections;

public class DiscController : MonoBehaviour
{
    public enum DiscState
    {
        Held,
        Flying,
        Stuck,
        Returning
    }

    [Header("State")]
    public DiscState currentState = DiscState.Held;

    [Header("Return Settings")]
    public float returnSpeed = 10f;
    public float returnArcHeight = 3f;
    public float minimumReturnTime = 0.25f;

    [Header("Enemy Pull")]
    public float pullForce = 3f;

    private Rigidbody rb;
    private Collider discCollider;
    private Renderer[] discRenderers;

    private Transform player;
    private Transform throwOrigin;

    private Rigidbody stuckEnemy;

    public bool IsHeld => currentState == DiscState.Held;
    public bool IsStuck => currentState == DiscState.Stuck;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        discCollider = GetComponent<Collider>();

        discRenderers = GetComponentsInChildren<Renderer>(true);
    }

    public void Initialise(Transform playerTransform,
                           Transform origin)
    {
        player = playerTransform;
        throwOrigin = origin;
        // Prevent the disc from colliding with the player.
        Collider[] playerColliders =
            playerTransform.GetComponentsInChildren<Collider>();
            playerTransform.GetComponentsInChildren<Collider>();

        foreach (Collider playerCollider in playerColliders)
        {
            Physics.IgnoreCollision(discCollider, playerCollider);
        }
    }
    //disc can be seen when it is flying or stuck, but not when it is held or returning
    private void SetDiscVisible(bool visible)
    {
        foreach (Renderer discRenderer in discRenderers)
        {
            discRenderer.enabled = visible;
        }
    }

    // Attach disc to player.
    public void SetHeld()
    {
        currentState = DiscState.Held;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        discCollider.enabled = false;

        transform.SetParent(throwOrigin);

        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        SetDiscVisible(false);
    }

    // Throw disc.
    public void Throw(Vector3 direction, float speed)
    {
        currentState = DiscState.Flying;

        transform.SetParent(null);

        rb.isKinematic = false;
        rb.linearVelocity = direction.normalized * speed;

        discCollider.enabled = true;
        SetDiscVisible(true);
    }

    // Detect wall and enemy collisions.
    private void OnCollisionEnter(Collision collision)
    {
        if (currentState != DiscState.Flying)
            return;

        if (collision.gameObject.CompareTag("Wall") ||
            collision.gameObject.CompareTag("Enemy"))
        {
            StickToObject(collision.gameObject);
        }
    }

    // Stick disc to the object it hits.
    private void StickToObject(GameObject hitObject)
    {
        currentState = DiscState.Stuck;

        rb.linearVelocity = Vector3.zero;
        rb.isKinematic = true;

        if (hitObject.CompareTag("Enemy"))
        {
            
            stuckEnemy = hitObject.GetComponentInParent<Rigidbody>();
            EnemyAI enemyAI = hitObject.GetComponentInParent<EnemyAI>();

            if (enemyAI != null)
            {
                enemyAI.EnterStun();
            }


            // DAMAGE CODE - IMPLEMENT YOUR OWN DAMAGE HERE.

            /*
            ItemHealth1 enemyHealth =
                hitObject.GetComponentInParent<ItemHealth1>();

            if (enemyHealth != null)
            {
                enemyHealth.Hit(1);
            }
            */
        }

        // Attach to the enemy's Rigidbody root if possible.
        Transform attachment = stuckEnemy != null
            ? stuckEnemy.transform
            : hitObject.transform;

        transform.SetParent(attachment, true);
    }

    // Recall disc.
    public void Recall()
    {
        if (currentState == DiscState.Held ||
    currentState == DiscState.Returning)
            return;

        if (stuckEnemy != null)
        {
            EnemyAI enemyAI = stuckEnemy.GetComponent<EnemyAI>();

            if (enemyAI == null)
            {
                enemyAI = stuckEnemy.GetComponentInChildren<EnemyAI>();
            }

            if (enemyAI != null)
            {
                enemyAI.EnterStun();
            }

            //if (!stuckEnemy.isKinematic)
            //{
                Vector3 pullDirection =
                    (player.position - stuckEnemy.position).normalized;

                stuckEnemy.linearVelocity = Vector3.zero;

                stuckEnemy.AddForce(
                    pullDirection * pullForce,
                    ForceMode.VelocityChange
                );

            //}
        }

        StartCoroutine(ReturnToPlayer());
    }

    // Return disc using Slerp.
    private IEnumerator ReturnToPlayer()
    {
        currentState = DiscState.Returning;

        transform.SetParent(null);

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;

        discCollider.enabled = false;

        // 1. Remember where the disc started returning.
        Vector3 startPosition = transform.position;

        // 2. Calculate how long the return should take.
        float distance = Vector3.Distance(
            startPosition,
            throwOrigin.position
        );

        float duration = Mathf.Max(
            distance / returnSpeed,
            minimumReturnTime
        );

        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            float t = Mathf.Clamp01(elapsedTime / duration);

            // 3. Find the current position of the player's hand.
            Vector3 endPosition = throwOrigin.position;

            // 4. Create a point above the middle of the path.
            Vector3 controlPoint =
                (startPosition + endPosition) * 0.5f
                + Vector3.up * returnArcHeight;

            // 5. Calculate the curved return position.
            Vector3 firstHalf = Vector3.Lerp(
                startPosition,
                controlPoint,
                t
            );

            Vector3 secondHalf = Vector3.Lerp(
                controlPoint,
                endPosition,
                t
            );

            transform.position = Vector3.Lerp(
                firstHalf,
                secondHalf,
                t
            );

            yield return null;
        }

        // 6. Catch the disc.
        SetHeld();

        stuckEnemy = null;
    }
    private void OnTriggerEnter(Collider other)
    {
        if (currentState != DiscState.Flying)
            return;

        EnemyAI enemy = other.GetComponentInParent<EnemyAI>();

        if (enemy == null)
            return;

        StickToObject(enemy.gameObject);
    }
}
