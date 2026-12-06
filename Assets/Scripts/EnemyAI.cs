using UnityEngine;

// controls enemy movement attacks and health
public class EnemyAI : MonoBehaviour
{
    // possible enemy states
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
    public float attackCooldown = 0.6f;
    public float windUpTime = 0.5f;     // how long the enemy winds up before hitting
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

    Rigidbody rb;
    Rigidbody playerRb;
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

    [Header("Enemy Effects")]
    public ParticleSystem hitParticles;

    [Header("Enemy Audio")]
    public AudioClip enemyAttackSound;
    public AudioClip enemyDeathSound;
    public AudioClip enemyStunSound;

    // get the enemy and player components
    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        playerRb = player.GetComponentInParent<Rigidbody>();
        rb.freezeRotation = true;
        layerMask = LayerMask.GetMask("Block");
        meshRenderer = rb.GetComponent<MeshRenderer>();
        sm = player.GetComponentInParent<SpeedManager>();

        currentHealth = maxHealth;
    }

    // update enemy behaviour during physics updates
    void FixedUpdate()
    {

        if (isDead)
            return;

        // enemy state machine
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

        // check for a block during an attack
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

    // stun the enemy and reset its attack
    public void EnterStun()
    {
        if (isDead)
            return;

        // only play the sound when first stunned
        if (currentState != State.Stuned)
        {
            AudioSource.PlayClipAtPoint(enemyStunSound,
                transform.position, 0.5f);
        }

        StopMovement();

        windingUp = false;

        attackTimer = attackCooldown;
        stunTimer = stunCooldown;

        meshRenderer.material.color = Color.gray;

        currentState = State.Stuned;
    }

    // move between patrol points
    void Patrol()
    {
        if (patrolPoints != null &&
        patrolPoints.Length > 0)
        {
            Transform point = patrolPoints[patrolIndex];

            MoveTowards(point.position, patrolSpeed);

            // move to the next patrol point when close enough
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

        // start chasing when the player is close
        if (Vector3.Distance(
            transform.position,
            player.position) < chaseDistance)
        {
            currentState = State.Chase;
        }
    }

    // follow the player and check attack range
    void Chase()
    {
        meshRenderer.material.color = Color.black;
        MoveTowards(player.position, chaseSpeed);

        float dist = Vector3.Distance(transform.position, player.position);

        if (dist > chaseDistance + 2f)
            currentState = State.Patrol;

        // choose the range based on enemy type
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


    // control ranged attacks
    void Shoot()
    {
        float distance = Vector3.Distance(transform.position, player.position);

        // player left range: go back to chasing
        if (distance > shootDistance)
        {
            currentState = State.Chase;
            return;

        }

        // move away if the player gets too close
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

        // count down until the next shot
        bulletTimer -= Time.deltaTime;
        if (bulletTimer <= 0f)
        {

            animator.SetTrigger("Attack");

            AudioSource.PlayClipAtPoint(enemyAttackSound,
                transform.position, 0.5f);

            // calculate how long the bullet takes to reach the player
            float travelTime = Vector3.Distance(
                firePoint.position, player.position) / bulletSpeed;

            // predict where the player will be
            Vector3 predictedPosition = player.position +
                playerRb.linearVelocity * travelTime;

            // aim towards the predicted position
            Vector3 dir = (predictedPosition - firePoint.position).normalized;

            // spawn the bullet facing the predicted position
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
    // control melee attacks
    void Attack()
    {
        Vector3 lookPos = new Vector3(player.position.x, transform.position.y, player.position.z);

        transform.LookAt(lookPos);

        float dist = Vector3.Distance(transform.position, player.position);

        // player moved out of range: cancel any wind up and go back to chasing
        if (dist > attackDistance)
        {
            windingUp = false;
            currentState = State.Chase;
            return;
        }

        StopMovement();

        if (windingUp)
        {
            // wind up in progress
            windUpTimer -= Time.deltaTime;

            if (windUpTimer <= 0f)
            {
                // wind up finished without being blocked -> do the attack
                windingUp = false;

                animator.SetTrigger("Attack");

                AudioSource.PlayClipAtPoint(enemyAttackSound, transform.position, 0.5f);


                sm.TakeHit(meleeBoostLoss);


                attackTimer = attackCooldown;


            }
        }
        else if (attackTimer <= 0f)
        {
            // start winding up
            windingUp = true;
            windUpTimer = windUpTime;
            meshRenderer.material.color = Color.yellow;

        }
    }



    void Stuned()
    {
        stunTimer -= Time.deltaTime;

        if (stunTimer <= 0f)
        {

            currentState = State.Patrol;
        }
    }

    // move the enemy towards a target
    void MoveTowards(Vector3 target, float speed)
    {
        Vector3 dir = target - transform.position;

        dir.y = 0f;

        dir.Normalize();

        // calculate horizontal movement
        Vector3 velocity = dir * speed;

        // preserve gravity and vertical movement
        rb.linearVelocity = new Vector3(
            velocity.x,
            rb.linearVelocity.y,
            velocity.z);

        // face the movement direction
        if (dir != Vector3.zero)
        {
            transform.rotation =
                Quaternion.LookRotation(dir);
        }
    }

    // stop horizontal movement
    private void StopMovement()
    {
        rb.linearVelocity = new Vector3(
            0f,
            rb.linearVelocity.y,
            0f);
    }

    // draw the chase and attack ranges
    void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(transform.position, chaseDistance);
        Gizmos.DrawWireSphere(transform.position, attackDistance);
    }

    // reduce enemy health when hit
    public void TakeDamage(float damage)
    {
        if (isDead)
            return;

        // remove health
        currentHealth -= damage;

        hitParticles.Play();


        // check if the enemy has died
        if (currentHealth <= 0f)
        {
            Die(true);
        }
    }

    // handle enemy death
    public void Die(bool returnDisc)
    {
        if (isDead)
            return;

        isDead = true;
        currentHealth = 0f;

        AudioSource.PlayClipAtPoint(enemyDeathSound,
        transform.position, 0.7f);

        StopMovement();

        // play death animation
        animator.ResetTrigger("Attack");

        animator.SetInteger("Movement", 4);

        // return the disc if needed
        if (returnDisc)
        {
            DiscController disc = GetComponentInChildren<DiscController>();

            if (disc != null)
            {
                disc.ReturnAfterEnemyDeath();
            }
        }

        // reward the player for the kill
        if (sm != null)
        {
            sm.AddKill();
        }
        // disable enemy collisions and physics
        GetComponent<CapsuleCollider>().enabled = false;
        rb.isKinematic = true;



        Destroy(gameObject, 2f);
    }

    // update the enemy animation based on its state
    private void UpdateAnimation()
    {

        if (currentState == State.Stuned)
        {
            animator.SetInteger("Movement", 3);
        }
        else if (currentState == State.Chase)
        {
            animator.SetInteger("Movement", 2);
        }
        else if (currentState == State.Patrol && patrolPoints.Length > 1)
        {
            animator.SetInteger("Movement", 1);
        }
        else
        {
            animator.SetInteger("Movement", 0);
        }
    }


}