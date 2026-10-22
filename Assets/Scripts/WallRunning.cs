//using System.Collections;
//using System.Collections.Generic;
//using UnityEngine;
//using UnityEngine.InputSystem;

//public class WallRunning : MonoBehaviour
//{
//    [Header("Wallrunning")]
//    public LayerMask whatIsWall;
//    public LayerMask whatIsGround;
//    public float wallRunForce;
//    public float wallJumpUpForce;
//    public float wallJumpSideForce;
//    public float wallClimbSpeed;
//    public float maxWallRunTime;
//    private float wallRunTimer;

//    [Header("Input")]
//    private bool upwardsRunning;
//    private bool downwardsRunning;
//    private float horizontalInput;
//    private float verticalInput;
//    private InputAction sprintAction; // real "held" state (PlayerMovement.sprintHeld is a toggle)

//    [Header("Detection")]
//    public float wallCheckDistance = 0.8f;
//    public float minJumpHeight = 1.5f;   // must be bigger than half your player height!
//    private RaycastHit leftWallhit;
//    private RaycastHit rightWallhit;
//    private bool wallLeft;
//    private bool wallRight;

//    [Header("Extra checks (stop random wallruns)")]
//    public float maxWallNormalY = 0.15f;  // 0 = perfectly vertical wall. Floors/slopes/ceilings are rejected
//    public float minSpeedToStart = 3f;    // must already be moving this fast (flat speed) to START a wallrun
//    public float maxAngleToWall = 50f;    // must be moving roughly ALONG the wall, not into it or away from it
//    private bool wallRunUsed;             // blocks re-starting on the same wall until you land or leave the wall

//    [Header("Exiting")]
//    private bool exitingWall;
//    public float exitWallTime;
//    private float exitWallTimer;

//    [Header("Gravity")]
//    public bool useGravity;
//    public float gravityCounterForce;

//    [Header("References")]
//    public Transform orientation;
//    private PlayerMovement pm;
//    private Rigidbody rb;

//    private void Start()
//    {
//        rb = GetComponent<Rigidbody>();
//        pm = GetComponent<PlayerMovement>();

//    }

//    // Called by PlayerInput (Send Messages) on press AND release of Jump.
//    public void OnJump()
//    {
//        if ( pm.wallrunning)
//            WallJump();
//    }

//    private void Update()
//    {
//        CheckForWall();
//        StateMachine();
//    }

//    private void FixedUpdate()
//    {
//        if (pm.wallrunning)
//            WallRunningMovement();
//    }

//    private void CheckForWall()
//    {
//        // CHECK: the surface must be (almost) vertical, so floors, ramps and ceilings never count as walls
//        wallRight = Physics.Raycast(transform.position, orientation.right, out rightWallhit, wallCheckDistance, whatIsWall);
//        //&& IsVerticalWall(rightWallhit);
//        wallLeft = Physics.Raycast(transform.position, -orientation.right, out leftWallhit, wallCheckDistance, whatIsWall);
//                   //&& IsVerticalWall(leftWallhit);
//    }

//    //private bool IsVerticalWall(RaycastHit hit)
//    //{
//    //    return Mathf.Abs(hit.normal.y) < maxWallNormalY;
//    //}

//    private bool AboveGround()
//    {
//        return !Physics.Raycast(transform.position, Vector3.down, minJumpHeight, whatIsGround);
//    }

//    private Vector3 GetWallForward()
//    {
//        Vector3 wallNormal = wallRight ? rightWallhit.normal : leftWallhit.normal;
//        Vector3 wallForward = Vector3.Cross(wallNormal, transform.up);

//        if ((orientation.forward - wallForward).magnitude > (orientation.forward - -wallForward).magnitude)
//            wallForward = -wallForward;

//        return wallForward;
//    }

//    private bool MovingAlongWall()
//    {
//        // CHECK: facing roughly along the wall (not head-on into it, not away from it)
//        return Vector3.Angle(orientation.forward, GetWallForward()) <= maxAngleToWall;
//    }

//    private bool FastEnough()
//    {
//        // CHECK: flat speed, ignores falling
//        Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
//        return flatVel.magnitude >= minSpeedToStart;
//    }

//    private void StateMachine()
//    {
//        horizontalInput = pm.moveInput.x;
//        verticalInput = pm.moveInput.y;

//        // Held state of the sprint button (not the toggle), so you only climb while actually holding it
//        upwardsRunning = sprintAction != null && sprintAction.IsPressed();
//        downwardsRunning = pm.crouchHeld;

//        bool wallDetected = wallLeft || wallRight;

//        // CHECK: the "already used" lock is released when you land or leave the wall
//        if (pm.IsGrounded || !wallDetected)
//            wallRunUsed = false;


//        //// no wallrun while dashing, and for restartDelay seconds after the dash ends
//        //if (pm.dashing)
//        //    restartTimer = restartDelay;
//        //else if (restartTimer > 0)
//        //    restartTimer -= Time.deltaTime;

//        // Conditions needed to KEEP wallrunning
//        bool canContinue = wallDetected
//                           && verticalInput > 0
//                           && !pm.IsGrounded          // CHECK: never while grounded
//                           && AboveGround()
//                           && !pm.dashing             // CHECK: not during a dash
//                           && !exitingWall;

//        // Extra conditions needed to START a wallrun
//        bool canStart = canContinue
//                        && !wallRunUsed
//                        && FastEnough()
//                        && MovingAlongWall();

//        //if (canStart)
//        //    startHoldTimer += Time.deltaTime;
//        //else
//        //    startHoldTimer = 0f;

//        //bool startReady = startHoldTimer >= minWallContactTime;   // 0.15s by default

//        if (pm.wallrunning ? canContinue : startReady)

//            // State 1 - Wallrunning
//            if (pm.wallrunning ? canContinue : canStart)
//        {
//            if (!pm.wallrunning)
//                StartWallRun();

//            // wallrun timer
//            if (wallRunTimer > 0)
//                wallRunTimer -= Time.deltaTime;

//            if (wallRunTimer <= 0 && pm.wallrunning)
//            {
//                exitingWall = true;
//                exitWallTimer = exitWallTime;
//                wallRunUsed = true; // can't instantly restart on the same wall
//            }
//        }

//        // State 2 - Exiting
//        else if (exitingWall)
//        {
//            if (pm.wallrunning)
//                StopWallRun();

//            if (exitWallTimer > 0)
//                exitWallTimer -= Time.deltaTime;

//            if (exitWallTimer <= 0)
//                exitingWall = false;
//        }

//        // State 3 - None
//        else
//        {
//            if (pm.wallrunning)
//                StopWallRun();
//        }
//    }

//    private void StartWallRun()
//    {
//        pm.wallrunning = true;

//        wallRunTimer = maxWallRunTime;

//        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
//    }

//    private void WallRunningMovement()
//    {
//        rb.useGravity = useGravity;

//        Vector3 wallNormal = wallRight ? rightWallhit.normal : leftWallhit.normal;
//        Vector3 wallForward = GetWallForward();

//        // forward force
//        rb.AddForce(wallForward * wallRunForce, ForceMode.Force);

//        // upwards/downwards force
//        if (upwardsRunning)
//            rb.linearVelocity = new Vector3(rb.linearVelocity.x, wallClimbSpeed, rb.linearVelocity.z);
//        if (downwardsRunning)
//            rb.linearVelocity = new Vector3(rb.linearVelocity.x, -wallClimbSpeed, rb.linearVelocity.z);

//        // push to wall force
//        if (!(wallLeft && horizontalInput > 0) && !(wallRight && horizontalInput < 0))
//            rb.AddForce(-wallNormal * 100, ForceMode.Force);

//        // weaken gravity
//        if (useGravity)
//            rb.AddForce(transform.up * gravityCounterForce, ForceMode.Force);
//    }

//    private void StopWallRun()
//    {
//        pm.wallrunning = false;

//        // always give gravity back when a wallrun ends (otherwise you can keep floating)
//        rb.useGravity = true;
//    }

//    private void WallJump()
//    {
//        exitingWall = true;
//        exitWallTimer = exitWallTime;

//        Vector3 wallNormal = wallRight ? rightWallhit.normal : leftWallhit.normal;

//        Vector3 forceToApply = transform.up * wallJumpUpForce + wallNormal * wallJumpSideForce;

//        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
//        rb.AddForce(forceToApply, ForceMode.Impulse);
//    }

using System.Collections;
using System.Collections.Generic;

using UnityEngine;

public class WallRunning: MonoBehaviour
{
    [Header("Wallrunning")]
    public LayerMask whatIsWall;
    public LayerMask whatIsGround;
    public float wallRunForce;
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
    private bool wallLeft;
    private bool wallRight;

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

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        pm = GetComponent<PlayerMovement>();
    }

    private void Update()
    {
        CheckForWall();
        StateMachine();
    }

    private void FixedUpdate()
    {
        if (pm.wallRunning)
            WallRunningMovement();
    }

    private void CheckForWall()
    {
        wallRight = Physics.Raycast(transform.position, orientation.right, out rightWallhit, wallCheckDistance, whatIsWall);
        wallLeft = Physics.Raycast(transform.position, -orientation.right, out leftWallhit, wallCheckDistance, whatIsWall);

        Debug.DrawRay(transform.position, orientation.right * wallCheckDistance, wallRight ? Color.green : Color.red);
        Debug.DrawRay(transform.position, -orientation.right * wallCheckDistance, wallLeft ? Color.green : Color.red);

        Debug.Log("Wall Left: " + wallLeft + "Hit: "  + leftWallhit.transform.gameObject.name + ", Wall Right: " + wallRight + rightWallhit.transform.gameObject.name);
    }

    private bool AboveGround()
    {
        return !Physics.Raycast(transform.position, Vector3.down, minJumpHeight, whatIsGround);
    }

    private void StateMachine()
    {
        // Getting Inputs
        horizontalInput = pm.moveInput.x;
        verticalInput = pm.moveInput.y;


        downwardsRunning = pm.crouchHeld;

        // State 1 - Wallrunning
        if ((wallLeft || wallRight) && verticalInput > 0 && AboveGround() && !exitingWall)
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

        // State 2 - Exiting
        else if (exitingWall)
        {
            if (pm.wallRunning)
                StopWallRun();

            if (exitWallTimer > 0)
                exitWallTimer -= Time.deltaTime;

            if (exitWallTimer <= 0)
                exitingWall = false;
        }

        // State 3 - None
        else
        {
            if (pm.wallRunning)
                StopWallRun();
        }
    }

    private void StartWallRun()
    {
        pm.wallRunning = true;

        wallRunTimer = maxWallRunTime;

        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);


    }

    private void WallRunningMovement()
    {
        rb.useGravity = useGravity;

        Vector3 wallNormal = wallRight ? rightWallhit.normal : leftWallhit.normal;

        Vector3 wallForward = Vector3.Cross(wallNormal, transform.up);

        if ((orientation.forward - wallForward).magnitude > (orientation.forward - -wallForward).magnitude)
            wallForward = -wallForward;

        // forward force
        rb.AddForce(wallForward * wallRunForce, ForceMode.Force);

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

    private void StopWallRun()
    {
        pm.wallRunning = false;
        rb.useGravity = true;
    }

    private void WallJump()
    {
        // enter exiting wall state
        exitingWall = true;
        exitWallTimer = exitWallTime;

        Vector3 wallNormal = wallRight ? rightWallhit.normal : leftWallhit.normal;

        Vector3 forceToApply = transform.up * wallJumpUpForce + wallNormal * wallJumpSideForce;

        // reset y velocity and add force
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        rb.AddForce(forceToApply, ForceMode.Impulse);
        pm.wallJump = false;
    }
}
