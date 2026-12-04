
using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    public enum State
    {
        Patrol,
        Chase,
        Attack,
        Stuned
    }
    public State currentState = State.Patrol;

    [Header("References")]
    public Transform[] patrolPoints;
    public Transform player;
    public Animator animator;

    [Header("Settings")]
    public float patrolSpeed = 2f;
    public float chaseSpeed = 4f;
    public float chaseDistance = 8f;
    public float attackDistance = 1.5f;
    public float attackCooldown = 3f;
    public float windUpTime = 2f;      // how long the enemy winds up before hitting
    public float stunCooldown = 5f;    // how long the enemy stays stunned

    [Range(0f, 1f)]
    public float meleeBoostLoss = 0.1f;

    [Header("Health")]
    public float maxHealth = 100f;
    public float currentHealth;

    private bool isDead = false;

    private bool windingUp = false;
    private int patrolIndex = 0;
    private float attackTimer = 0f;
    private float windUpTimer = 0f;
    private float stunTimer = 0f;

    public float attackAnimationDuration = 0.6f;
    private float attackAnimationTimer = 0f;

    Rigidbody rb;
    LayerMask layerMask;
    MeshRenderer meshRenderer;
    private SpeedManager sm;

    [Header("Shooting")]
    public bool attack;                 // true = melee, false = shooter
    public GameObject bulletPrefab;
    public Transform firePoint;
    public float shootDistance = 12f;   // how close the player must be to start shooting
    public float fireRate = 2f;         // seconds between shots
    public float bulletSpeed = 20f;
    private float bulletTimer = 0f;
    public float minimumShootDistance = 5f;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
        layerMask = LayerMask.GetMask("Block");
        meshRenderer = rb.GetComponent<MeshRenderer>();
        sm = player.GetComponentInParent<SpeedManager>();

        currentHealth = maxHealth;
    }



    void FixedUpdate()
    {

        if (isDead)
            return;

        // Enemy state machine
        switch (currentState)
        {
            case State.Patrol:
                Patrol();
                break;

            case State.Chase:
                Chase();
                break;

            case State.Attack:

                if (attack)
                {
                    Attack();
                }
                else
                {
                    Shoot();
                }

                break;

            case State.Stuned:
                Stuned();
                break;
        }

        attackTimer -= Time.fixedDeltaTime;
        UpdateAnimation();

        // Check for a block during an attack
        if (currentState != State.Attack || !windingUp)
            return;

        RaycastHit hit;

        if (Physics.Raycast(
            transform.position,
            transform.forward,
            out hit,
            attackDistance,
            layerMask))
        {
            if (hit.collider.CompareTag("Block"))
            {
                EnterStun();
            }
        }
    }

    public void EnterStun()
    {
        if (isDead)
            return;

        StopMovement();

        windingUp = false;

        attackTimer = attackCooldown;
        stunTimer = stunCooldown;

        meshRenderer.material.color = Color.gray;

        currentState = State.Stuned;
    }

    void Patrol()
    {
        if (patrolPoints != null &&
        patrolPoints.Length > 0)
        {
            Transform point = patrolPoints[patrolIndex];

            MoveTowards(point.position, patrolSpeed);

            if (Vector3.Distance(
                transform.position,
                point.position) < 0.3f)
            {
                patrolIndex =
                    (patrolIndex + 1) % patrolPoints.Length;
            }
        }
        else
        {
            StopMovement();
        }

        if (Vector3.Distance(
            transform.position,
            player.position) < chaseDistance)
        {
            currentState = State.Chase;
        }
    }


    void Chase()
    {
        meshRenderer.material.color = Color.black;
        MoveTowards(player.position, chaseSpeed);

        float dist = Vector3.Distance(transform.position, player.position);

        if (dist > chaseDistance + 2f)
            currentState = State.Patrol;

        float range;

        if (attack)
        {
            range = attackDistance;
        }
        else
        {
            range = shootDistance;
        }
        if (dist < range)
            currentState = State.Attack;
    }

   
    void Shoot()
    {
        float distance = Vector3.Distance(transform.position, player.position);

        // player left range: go back to chasing
        if (distance > shootDistance)
        {
            currentState = State.Chase;
            return;

        }

        if (distance < minimumShootDistance)
        {
            Vector3 awayDirection =
                transform.position - player.position;

            awayDirection.y = 0f;

            awayDirection.Normalize();

            Vector3 velocity = awayDirection * chaseSpeed;

            rb.linearVelocity = new Vector3(
                velocity.x,
                rb.linearVelocity.y,
                velocity.z);
        }
        else
        {
            StopMovement();
        }

        // turn to face the player (flat, so the enemy doesn't tilt)
        Vector3 lookPos = new Vector3(player.position.x, transform.position.y, player.position.z);
        transform.LookAt(lookPos);

        bulletTimer -= Time.deltaTime;
        if (bulletTimer <= 0f)
        {
            // aim straight at the player from the gun
            Vector3 dir = (player.position - firePoint.position).normalized;

            GameObject bullet = Instantiate(bulletPrefab, firePoint.position, Quaternion.LookRotation(dir));
            Rigidbody bulletRb = bullet.GetComponent<Rigidbody>();
           

            if (bulletRb != null)
            {
                bulletRb.useGravity = false;  // fly straight
                bulletRb.linearVelocity = dir * bulletSpeed;
            }

            Destroy(bullet, 5f);              // clean up missed bullets
            bulletTimer = fireRate;
        }
    }
    void Attack()
    {
        Vector3 lookPos = new Vector3(player.position.x,transform.position.y,player.position.z);

        transform.LookAt(lookPos);

        float dist = Vector3.Distance(transform.position, player.position);

        // Player moved out of range: cancel any wind up and go back to chasing
        if (dist > attackDistance)
        {
            windingUp = false;
            currentState = State.Chase;
            return;
        }

        StopMovement();

        if (windingUp)
        {
            // Wind up in progress
            windUpTimer -= Time.deltaTime;

            if (windUpTimer <= 0f)
            {
                // Wind up finished without being blocked -> do the attack
                windingUp = false;

                

                sm.TakeHit(meleeBoostLoss);

                
               

                Debug.Log("Enemy attacked the player!");

                attackTimer = attackCooldown;

                meshRenderer.material.color = Color.blue;
            }
        }
        else if (attackTimer <= 0f)
        {
            // Start winding up
            windingUp = true;
            windUpTimer = windUpTime;
            meshRenderer.material.color = Color.yellow;
            Debug.Log("Enemy is winding up...");
        }
    }



    void Stuned()
    {
        stunTimer -= Time.deltaTime;

        if (stunTimer <= 0f)
        {
            Debug.Log("Enemy recovered from stun!");
            currentState = State.Patrol;
        }
    }

    void MoveTowards(Vector3 target, float speed)
    {
        Vector3 dir = target - transform.position;

        dir.y = 0f;

        dir.Normalize();

        // Calculate horizontal movement
        Vector3 velocity = dir * speed;

        // Preserve gravity and vertical movement
        rb.linearVelocity = new Vector3(
            velocity.x,
            rb.linearVelocity.y,
            velocity.z);

        // Face the movement direction
        if (dir != Vector3.zero)
        {
            transform.rotation =
                Quaternion.LookRotation(dir);
        }
    }

    private void StopMovement()
    {
        rb.linearVelocity = new Vector3(
            0f,
            rb.linearVelocity.y,
            0f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(transform.position, chaseDistance);
        Gizmos.DrawWireSphere(transform.position, attackDistance);
    }

    public void TakeDamage(float damage)
    {
        if (isDead)
            return;

        // Remove health
        currentHealth -= damage;

        Debug.Log("Enemy health: " + currentHealth);

        // Check if the enemy has died
        if (currentHealth <= 0f)
        {
            Die(true);
        }
    }

    public void Die(bool returnDisc)
    {
        if (isDead)
            return;

        isDead = true;
        currentHealth = 0f;

        if (returnDisc)
        {
            DiscController disc = GetComponentInChildren<DiscController>();

            if (disc != null)
            {
                disc.ReturnAfterEnemyDeath();
            }
        }
        if (sm != null)
        {
            sm.AddKill();
        }

        Debug.Log("Enemy killed!");

        Destroy(gameObject);
    }

    private void UpdateAnimation()
    {
        // Get horizontal movement speed
        Vector3 velocity = rb.linearVelocity;
        velocity.y = 0f;

        // Enemy is standing still
        if (velocity.magnitude < 0.1f)
        {
            animator.SetInteger("Movement", 0);
        }

        // Enemy is patrolling
        else if (currentState == State.Patrol)
        {
            animator.SetInteger("Movement", 1);
        }

        // Enemy is chasing or moving during combat
        else
        {
            animator.SetInteger("Movement", 2);
        }
    }
}