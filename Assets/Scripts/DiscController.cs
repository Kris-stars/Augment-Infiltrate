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
    public LayerMask recallObstacles;


    [Header("Enemy Pull")]
    public float pullForce = 3f;

    private Rigidbody rb;
    private Collider discCollider;
    private Renderer[] discRenderers;

    private Transform player;
    private Transform throwOrigin;

    private Rigidbody stuckEnemy;

    [Header("Disc Effects")]
    public TrailRenderer discTrail;
    public GameObject ghostPrefab;
    public Transform discModel;

    public float ghostInterval = 0.05f;
    public float ghostLifetime = 0.3f;

    private float ghostTimer;



    public bool IsHeld => currentState == DiscState.Held;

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

        foreach (Collider playerCollider in playerColliders)
        {
            Physics.IgnoreCollision(discCollider, playerCollider);
        }
    }

    private void Update()
    {
        if (currentState == DiscState.Flying ||
            currentState == DiscState.Returning)
        {
            discTrail.emitting = true;

            ghostTimer -= Time.deltaTime;

            if (ghostTimer <= 0f)
            {
                GameObject ghost = Instantiate(
                    ghostPrefab,
                    discModel.position,
                    discModel.rotation);

                ghost.transform.localScale = discModel.lossyScale;

                Destroy(ghost, ghostLifetime);

                ghostTimer = ghostInterval;
            }
        }
        else
        {
            discTrail.emitting = false;
            ghostTimer = 0f;
        }
    }
    // Show or hide the disc.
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

        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        rb.isKinematic = true;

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
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;



        if (hitObject.CompareTag("Enemy"))
        {
            
            stuckEnemy = hitObject.GetComponentInParent<Rigidbody>();
            EnemyAI enemyAI = hitObject.GetComponentInParent<EnemyAI>();

            if (enemyAI != null)
            {
                enemyAI.EnterStun();
            }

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

            if (!stuckEnemy.isKinematic)
            {
                Vector3 pullDirection =
                    (player.position - stuckEnemy.position).normalized;

                stuckEnemy.linearVelocity = Vector3.zero;

                stuckEnemy.AddForce(
                    pullDirection * pullForce,
                    ForceMode.VelocityChange
                );
            }


        }

        StartCoroutine(ReturnToPlayer());
    }

    public void ReturnAfterEnemyDeath()
    {
        // Remove the disc from the enemy
        transform.SetParent(null);

        // Remove the reference to the dead enemy
        stuckEnemy = null;

        // Return the disc to the player
        Recall();
    }

    public bool IsDiscBlocked()
    {
        Vector3 direction =
            transform.position - throwOrigin.position;

        float distance = direction.magnitude;

        return Physics.Raycast(
            throwOrigin.position,
            direction.normalized,
            Mathf.Max(0f, distance - 0.05f),
            recallObstacles,
            QueryTriggerInteraction.Ignore
        );
    }

    // Move the disc directly back to the player.
    private IEnumerator ReturnToPlayer()
    {
        currentState = DiscState.Returning;

        transform.SetParent(null);

        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        rb.isKinematic = true;

        discCollider.enabled = false;

        while (Vector3.Distance(
            transform.position,
            throwOrigin.position) > 0.05f)
        {
            // Stop returning if a wall blocks the path
            if (IsDiscBlocked())
            {
                currentState = DiscState.Stuck;

                discCollider.enabled = true;

                stuckEnemy = null;

                yield break;
            }

            // Continue moving towards the player
            transform.position = Vector3.MoveTowards(
                transform.position,
                throwOrigin.position,
                returnSpeed * Time.deltaTime);

            yield return null;
        }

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
