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

    [Header("Enemy Pull")]
    public float pullForce = 3f;

    private Rigidbody rb;
    private Collider discCollider;

    private Transform player;
    private Transform throwOrigin;

    private Rigidbody stuckEnemy;

    public bool IsHeld => currentState == DiscState.Held;
    public bool IsStuck => currentState == DiscState.Stuck;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        discCollider = GetComponent<Collider>();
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

    // Attach disc to player.
    public void SetHeld()
    {
        currentState = DiscState.Held;

        rb.linearVelocity = Vector3.zero;
        rb.isKinematic = true;

        discCollider.enabled = false;

        transform.SetParent(throwOrigin);

        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    // Throw disc.
    public void Throw(Vector3 direction, float speed)
    {
        currentState = DiscState.Flying;

        transform.SetParent(null);

        rb.isKinematic = false;
        rb.linearVelocity = direction.normalized * speed;

        discCollider.enabled = true;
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
        if (currentState != DiscState.Stuck)
            return;

        // Pull enemy slightly towards player.
        if (stuckEnemy != null && !stuckEnemy.isKinematic)
        {
            Vector3 pullDirection =
                (player.position - stuckEnemy.position).normalized;

            stuckEnemy.AddForce(
                pullDirection * pullForce,
                ForceMode.Impulse
            );
        }

        StartCoroutine(ReturnToPlayer());
    }

    // Return disc using Slerp.
    private IEnumerator ReturnToPlayer()
    {
        currentState = DiscState.Returning;

        transform.SetParent(null);

        rb.linearVelocity = Vector3.zero;
        rb.isKinematic = true;

        discCollider.enabled = false;

        Vector3 startOffset = transform.position - throwOrigin.position;

        float distance = startOffset.magnitude;

        float duration = Mathf.Max(distance / returnSpeed, 0.1f);

        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            float t = Mathf.Clamp01(elapsedTime / duration);

            // Smooth the return movement.
            t = Mathf.SmoothStep(0f, 1f, t);

            Vector3 offset = Vector3.Slerp(
                startOffset,
                Vector3.zero,
                t
            );

            transform.position = throwOrigin.position + offset;

            yield return null;
        }

        // Catch the disc.
        SetHeld();

        stuckEnemy = null;
    }
}
