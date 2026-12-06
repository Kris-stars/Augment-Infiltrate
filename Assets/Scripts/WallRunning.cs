
using UnityEngine;

// controls wall running and wall jumping
public class WallRunning : MonoBehaviour
{
    [Header("Wallrunning")]
    public LayerMask whatIsWall;
    public LayerMask whatIsGround;
    public float wallJumpUpForce;
    public float wallJumpSideForce;
    public float wallClimbSpeed;
    public float maxWallRunTime;
    private float wallRunTimer;

    [Header("Input")]
    private bool downwardsRunning;
    private float horizontalInput;
    private float verticalInput;

    [Header("Detection")]
    public float wallCheckDistance = 0.8f;
    public float minJumpHeight;
    private RaycastHit leftWallhit;
    private RaycastHit rightWallhit;
    public bool wallLeft;
    public bool wallRight;

    [Header("Exiting")]
    private bool exitingWall;
    public float exitWallTime;
    private float exitWallTimer;

    [Header("Gravity")]
    public bool useGravity;
    public float gravityCounterForce;

    [Header("References")]
    public Transform orientation;

    private PlayerMovement pm;
    private Rigidbody rb;
    private SpeedManager sm;

    // get the player components
    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        pm = GetComponent<PlayerMovement>();
        sm = GetComponent<SpeedManager>();
    }

    // check nearby walls and update the state
    private void Update()
    {
        CheckForWall();
        StateMachine();
    }

    // apply wall running movement during physics updates
    private void FixedUpdate()
    {
        if (pm.wallRunning && !pm.dashing && !pm.activeGrapple)
        {
            WallRunningMovement();
        }

    }

    // check for walls on both sides
    private void CheckForWall()
    {
        wallRight = Physics.Raycast(transform.position, orientation.right, out rightWallhit, wallCheckDistance, whatIsWall);
        wallLeft = Physics.Raycast(transform.position, -orientation.right, out leftWallhit, wallCheckDistance, whatIsWall);

    }

    // check if the player is far enough above the ground
    private bool AboveGround()
    {
        return !Physics.Raycast(transform.position, Vector3.down, minJumpHeight, whatIsGround);
    }

    // choose the wall running state
    private void StateMachine()
    {
        // getting inputs
        horizontalInput = pm.moveInput.x;
        verticalInput = pm.moveInput.y;


        downwardsRunning = pm.crouchHeld;

        // state 1 - wallrunning
        if ((wallLeft || wallRight) && verticalInput > 0 && AboveGround() && !exitingWall && !pm.dashing && !pm.activeGrapple)
        {
            if (!pm.wallRunning)
                StartWallRun();

            // wallrun timer
            if (wallRunTimer > 0)
                wallRunTimer -= Time.deltaTime;

            if (wallRunTimer <= 0 && pm.wallRunning)
            {
                exitingWall = true;
                exitWallTimer = exitWallTime;
            }

            // wall jump
            if (pm.wallJump) WallJump();
        }

        // state 2 - exiting
        else if (exitingWall)
        {
            if (pm.wallRunning)
                StopWallRun();

            if (exitWallTimer > 0)
                exitWallTimer -= Time.deltaTime;

            if (exitWallTimer <= 0)
                exitingWall = false;
        }

        // state 3 - none
        else
        {
            if (pm.wallRunning)
                StopWallRun();
        }
    }

    // start wall running and reset vertical speed
    private void StartWallRun()
    {
        pm.wallRunning = true;

        wallRunTimer = maxWallRunTime;

        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);


    }

    // apply movement along the wall
    private void WallRunningMovement()
    {
        rb.useGravity = useGravity;

        // get the wall normal and direction along the wall
        Vector3 wallNormal = wallRight ? rightWallhit.normal : leftWallhit.normal;

        Vector3 wallForward = Vector3.Cross(wallNormal, transform.up);

        // make the wall direction match the player direction
        if (Vector3.Dot(orientation.forward, wallForward) < 0f)
        {
            wallForward = -wallForward;
        }

        // calculate the current wall-running speed
        float currentWallRunSpeed = sm.GetSpeed(
            pm.wallrunSpeed, pm.maxWallrunSpeed);

        // calculate the velocity along the wall
        Vector3 wallVelocity = wallForward.normalized
            * currentWallRunSpeed;

        // apply the speed immediately
        rb.linearVelocity = new Vector3(
            wallVelocity.x,
            rb.linearVelocity.y,
            wallVelocity.z);

        // upwards/downwards force

        if (downwardsRunning)
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, -wallClimbSpeed, rb.linearVelocity.z);

        // push to wall force
        if (!(wallLeft && horizontalInput > 0) && !(wallRight && horizontalInput < 0))
            rb.AddForce(-wallNormal * 100, ForceMode.Force);

        // weaken gravity
        if (useGravity)
            rb.AddForce(transform.up * gravityCounterForce, ForceMode.Force);
    }

    // stop wall running and restore gravity
    private void StopWallRun()
    {
        pm.wallRunning = false;
        pm.wallJump = false;

        if (!pm.dashing)
        {
            rb.useGravity = true;
        }
    }

    // jump away from the wall
    private void WallJump()
    {
        // enter exiting wall state
        exitingWall = true;
        exitWallTimer = exitWallTime;

        Vector3 wallNormal = wallRight ? rightWallhit.normal : leftWallhit.normal;

        Vector3 forceToApply = transform.up * wallJumpUpForce + wallNormal * wallJumpSideForce;

        // reset y velocity and add force
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        StopWallRun();

        rb.AddForce(forceToApply, ForceMode.Impulse);
    }
}