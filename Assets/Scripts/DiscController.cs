using UnityEngine;
using System.Collections;

// controls the disc movement and states
public class DiscController : MonoBehaviour
{
    // possible states of the disc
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


    [Header("Disc Audio")]
    public AudioClip impactSound;
    public bool IsHeld => currentState == DiscState.Held;

    // get the disc components
    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        discCollider = GetComponent<Collider>();

        discRenderers = GetComponentsInChildren<Renderer>(true);
    }

    // set up the disc and its player references
    public void Initialise(Transform playerTransform,
                           Transform origin)
    {
        player = playerTransform;
        throwOrigin = origin;
        // prevent the disc from colliding with the player
        Collider[] playerColliders =
            playerTransform.GetComponentsInChildren<Collider>();

        foreach (Collider playerCollider in playerColliders)
        {
            Physics.IgnoreCollision(discCollider, playerCollider);
        }
    }

    // update the disc trail and ghost effects
    private void Update()
    {
        if (currentState == DiscState.Flying ||
            currentState == DiscState.Returning)
        {
            discTrail.emitting = true;

            // count down to the next ghost
            ghostTimer -= Time.deltaTime;

            if (ghostTimer <= 0f)
            {
                // spawn a ghost at the disc model
                GameObject ghost = Instantiate(
                    ghostPrefab,
                    discModel.position,
                    discModel.rotation);

                ghost.transform.localScale = discModel.lossyScale;

                // remove the ghost after its lifetime
                Destroy(ghost, ghostLifetime);

                ghostTimer = ghostInterval;
            }
        }
        else
        {
            // stop the effects when the disc is not moving
            discTrail.emitting = false;
            ghostTimer = 0f;
        }
    }
    // show or hide the disc
    private void SetDiscVisible(bool visible)
    {
        foreach (Renderer discRenderer in discRenderers)
        {
            discRenderer.enabled = visible;
        }
    }

    // attach disc to player
    public void SetHeld()
    {
        currentState = DiscState.Held;

        // stop any remaining movement
        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        rb.isKinematic = true;

        // disable collisions while held
        discCollider.enabled = false;

        transform.SetParent(throwOrigin);

        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        SetDiscVisible(false);
    }

    // throw disc
    public void Throw(Vector3 direction, float speed)
    {
        currentState = DiscState.Flying;

        // detach the disc from the player
        transform.SetParent(null);

        // enable physics and launch the disc
        rb.isKinematic = false;
        rb.linearVelocity = direction.normalized * speed;

        discCollider.enabled = true;
        SetDiscVisible(true);
    }

    // detect wall and enemy collisions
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

    // stick disc to the object it hits
    private void StickToObject(GameObject hitObject)
    {

        currentState = DiscState.Stuck;

        // play the impact sound at the disc
        AudioSource.PlayClipAtPoint(impactSound,
    transform.position, 0.7f);

        // stop the disc moving and spinning
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;



        // stun the enemy if the disc hits one
        if (hitObject.CompareTag("Enemy"))
        {

            stuckEnemy = hitObject.GetComponentInParent<Rigidbody>();
            EnemyAI enemyAI = hitObject.GetComponentInParent<EnemyAI>();

            if (enemyAI != null)
            {
                enemyAI.EnterStun();
            }

        }

        // attach to the enemy's rigidbody root if possible
        Transform attachment = stuckEnemy != null
            ? stuckEnemy.transform
            : hitObject.transform;

        transform.SetParent(attachment, true);
    }

    // recall disc
    public void Recall()
    {
        // do not recall a held or returning disc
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

            // pull the enemy towards the player if it can move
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

        // start returning the disc
        StartCoroutine(ReturnToPlayer());
    }

    // recall the disc when the enemy dies
    public void ReturnAfterEnemyDeath()
    {
        // remove the disc from the enemy
        transform.SetParent(null);

        // remove the reference to the dead enemy
        stuckEnemy = null;

        // return the disc to the player
        Recall();
    }

    // check for objects between the player and disc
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

    // move the disc directly back to the player
    private IEnumerator ReturnToPlayer()
    {
        // set the disc to returning
        currentState = DiscState.Returning;

        transform.SetParent(null);

        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        // disable physics and collisions during recall
        rb.isKinematic = true;

        discCollider.enabled = false;

        while (Vector3.Distance(
            transform.position,
            throwOrigin.position) > 0.05f)
        {
            // stop returning if a wall blocks the path
            if (IsDiscBlocked())
            {
                currentState = DiscState.Stuck;

                discCollider.enabled = true;

                stuckEnemy = null;

                yield break;
            }

            // continue moving towards the player
            transform.position = Vector3.MoveTowards(
                transform.position,
                throwOrigin.position,
                returnSpeed * Time.deltaTime);

            yield return null;
        }

        // put the disc back in the player hand
        SetHeld();

        stuckEnemy = null;
    }
    // detect an enemy hit through a trigger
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



