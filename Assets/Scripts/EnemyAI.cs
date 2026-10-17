//using UnityEngine;

//public class EnemyAI : MonoBehaviour
//{
//    public enum State { 

//        Patrol, 
//        Chase, 
//        Attack,
//        Stuned
//    }
//    public State currentState = State.Patrol;

//    [Header("References")]
//    public Transform[] patrolPoints;
//    public Transform player;

//    [Header("Settings")]
//    public float patrolSpeed = 2f;
//    public float chaseSpeed = 4f;
//    public float chaseDistance = 8f;
//    public float attackDistance = 1.5f;
//    public float attackCooldown = 3f;
//    public float stunCooldown = 5f;

//    public bool attacking = false;
//    private int patrolIndex = 0;
//    private float attackTimer = 0f;
//    private float stunTimer = 0f;

//    Rigidbody rb;
//    LayerMask layerMask;

//    MeshRenderer meshRenderer;

//    private void Start()
//    {
//        rb = GetComponent<Rigidbody>();
//        rb.freezeRotation = true;
//        layerMask = LayerMask.GetMask("Block");
//        meshRenderer = rb.GetComponent<MeshRenderer>();
//    }


//        void Update()
//    {
//        switch (currentState)
//        {
//            case State.Patrol:
//                Patrol();
//                break;

//            case State.Chase:
//                Chase();
//                break;

//            case State.Attack:
//                Attack();
//                break;
//            case State.Stuned:
//                Stuned();
//                break;
//        }

//        attackTimer -= Time.deltaTime;
//        stunTimer -= Time.deltaTime;
//    }

//    void FixedUpdate()
//    {
//        if (currentState == State.Chase || currentState == State.Attack)
//        {
//            RaycastHit hit;
//            // Does the ray intersect any objects excluding the player layer
//            if (Physics.Raycast(transform.position, transform.TransformDirection(Vector3.forward), out hit, Mathf.Infinity, layerMask))

//            {
//                Debug.DrawRay(transform.position, transform.TransformDirection(Vector3.forward) * hit.distance, Color.yellow);
//                if (hit.collider.CompareTag("Block") && currentState == State.Attack)
//                {
//                    Debug.Log("blocked");
//                }
//                else
//                {
//                    Debug.Log("hit");

//                }

//            }
//            else
//            {
//                Debug.DrawRay(transform.position, transform.TransformDirection(Vector3.forward) * 1000, Color.white);

//            }
//        }

//    }
//    void Patrol()
//    {

//        Transform point = patrolPoints[patrolIndex];
//        MoveTowards(point.position, patrolSpeed);

//        if (Vector3.Distance(transform.position, point.position) < 0.3f)
//            patrolIndex = (patrolIndex + 1) % patrolPoints.Length;

//        if (Vector3.Distance(transform.position, player.position) < chaseDistance)
//            currentState = State.Chase;
//    }

//    void Chase()
//    {
//        meshRenderer.material.color = Color.black;
//        //Debug.Log("Enemy is chasing the player!");
//        MoveTowards(player.position, chaseSpeed);

//        float dist = Vector3.Distance(transform.position, player.position);

//        if (dist > chaseDistance + 2f)
//            currentState = State.Patrol;

//        if (dist < attackDistance)
//            currentState = State.Attack;
//    }

//    void Attack()
//    {

//        transform.LookAt(player);
//        float dist = Vector3.Distance(transform.position, player.position);

//        if (dist > attackDistance)
//        {
//            currentState = State.Chase;
//            return;
//        }

//        if (attackTimer <= 0f)
//        {
//            meshRenderer.material.color = Color.red;
//            attacking = true;
//            Debug.Log("Enemy attacked the player!");
//            attackTimer = attackCooldown;
//            attacking = false;
//            meshRenderer.material.color = Color.blue;
//        }
//    }
//    void Stuned()
//    {
//        Debug.Log("Enemy is stunned!");
//        if (stunTimer <= 0f)
//        {
//            Debug.Log("Enemy recovered from stun!");
//            stunTimer = stunCooldown;
//            currentState = State.Patrol;
//        }

//    }

//    void MoveTowards(Vector3 target, float speed)
//    {
//        Vector3 dir = (target - transform.position).normalized;
//        transform.position += dir * speed * Time.deltaTime;
//        transform.LookAt(target);
//    }

//    void OnDrawGizmosSelected()
//    {
//        //Gizmos.color = Color.yellow;
//        Gizmos.DrawWireSphere(transform.position, chaseDistance);

//        //Gizmos.color = Color.red;
//        Gizmos.DrawWireSphere(transform.position, attackDistance);
//    }
//}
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

    [Header("Settings")]
    public float patrolSpeed = 2f;
    public float chaseSpeed = 4f;
    public float chaseDistance = 8f;
    public float attackDistance = 1.5f;
    public float attackCooldown = 3f;
    public float windUpTime = 2f;      // how long the enemy winds up before hitting
    public float stunCooldown = 5f;    // how long the enemy stays stunned

    public bool attacking = false;
    private bool windingUp = false;
    private int patrolIndex = 0;
    private float attackTimer = 0f;
    private float windUpTimer = 0f;
    private float stunTimer = 0f;

    Rigidbody rb;
    LayerMask layerMask;
    MeshRenderer meshRenderer;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
        layerMask = LayerMask.GetMask("Block");
        meshRenderer = rb.GetComponent<MeshRenderer>();
    }

    void Update()
    {
        switch (currentState)
        {
            case State.Patrol:
                Patrol();
                break;
            case State.Chase:
                Chase();
                break;
            case State.Attack:
                Attack();
                break;
            case State.Stuned:
                Stuned();
                break;
        }

        attackTimer -= Time.deltaTime;
    }

    void FixedUpdate()
    {

        // Only check for a block while the enemy is winding up its attack
        if (currentState != State.Attack || !windingUp) return;

        RaycastHit hit;
        // Layer mask only contains the "Block" layer, and the ray is limited to attack range
        if (Physics.Raycast(transform.position, transform.forward, out hit, attackDistance, layerMask))
        {
            Debug.DrawRay(transform.position, transform.forward * hit.distance, Color.yellow);

            if (hit.collider.CompareTag("Block"))
            {
                Debug.Log("Attack blocked! Enemy stunned.");
                EnterStun();
            }
        }
        else
        {
            Debug.DrawRay(transform.position, transform.forward * attackDistance, Color.white);
        }
    }

    void EnterStun()
    {
        windingUp = false;
        attacking = false;

        attackTimer = attackCooldown;
        stunTimer = stunCooldown;
        meshRenderer.material.color = Color.gray;

        currentState = State.Stuned; // this is what makes the switch run Stuned() from now on
    }

    void Patrol()
    {
        Transform point = patrolPoints[patrolIndex];
        MoveTowards(point.position, patrolSpeed);

        if (Vector3.Distance(transform.position, point.position) < 0.3f)
            patrolIndex = (patrolIndex + 1) % patrolPoints.Length;

        if (Vector3.Distance(transform.position, player.position) < chaseDistance)
            currentState = State.Chase;
    }

    void Chase()
    {
        meshRenderer.material.color = Color.black;
        MoveTowards(player.position, chaseSpeed);

        float dist = Vector3.Distance(transform.position, player.position);

        if (dist > chaseDistance + 2f)
            currentState = State.Patrol;

        if (dist < attackDistance)
            currentState = State.Attack;
    }

    void Attack()
    {
        transform.LookAt(player);
        float dist = Vector3.Distance(transform.position, player.position);

        // Player moved out of range: cancel any wind up and go back to chasing
        if (dist > attackDistance)
        {
            windingUp = false;
            currentState = State.Chase;
            return;
        }

        if (windingUp)
        {
            // Wind up in progress
            windUpTimer -= Time.deltaTime;

            if (windUpTimer <= 0f)
            {
                // Wind up finished without being blocked -> do the attack
                windingUp = false;
                attacking = true;
                meshRenderer.material.color = Color.red;
                Debug.Log("Enemy attacked the player!");
                // TODO: damage the player here
                attackTimer = attackCooldown;
                attacking = false;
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
        Vector3 dir = (target - transform.position).normalized;
        transform.position += dir * speed * Time.deltaTime;
        transform.LookAt(target);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(transform.position, chaseDistance);
        Gizmos.DrawWireSphere(transform.position, attackDistance);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Slide"))
        {
           EnterStun();
        }
    }
}