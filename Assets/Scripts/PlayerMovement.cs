using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;


[RequireComponent(typeof(PlayerInput))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    private float moveSpeed;
    public float walkSpeed;
    public float sprintSpeed;
    public float wallrunSpeed;

    //maximum movement speeds
    public float maxWalkSpeed;
    public float maxSprintSpeed;
    public float maxWallrunSpeed;

    public float groundDrag;

    [Header("Dashing")] 
    public float maxYSpeed; // set by the Dashing script while a dash is active (0 = no limit)

    public bool activeGrapple = false;
    public bool grappleMomentum = false;

    public float grappleGroundIgnoreTime = 0.2f;
    public float grappleGroundTimer = 0f;

    public float grappleAirMultiplier = 0.2f;

    [Header("Jumping")]
    public float jumpForce;
    public float jumpCooldown;
    public float airMultiplier;
    public bool wallJump;
    bool readyToJump;

    [Header("Crouching")]
    public float crouchSpeed;
    public float maxCrouchSpeed;
    public float crouchYScale;
    public float slideYScale;
    private float startYScale;

    [Header("Ground Check")]
    public LayerMask whatIsGround;

    public Collider groundBodyCollider;
    public float groundCheckExtra = 0.15f;

    bool grounded;
    public bool IsGrounded => grounded; // read by WallRunning

    [Header("Slope Handling")]
    public float maxSlopeAngle;
    private RaycastHit slopeHit;
    private bool exitingSlope;


    [Header("UI")]
    public TextMeshProUGUI speedText;
    public TextMeshProUGUI timeText;
    private bool timerRunning = true;
    private float timer = 0f;

    public Transform orientation;

    [HideInInspector] public Vector2 moveInput;
    [HideInInspector] public bool sprintHeld;


    PlayerInput playerInput;
    InputAction crouchAction;
    public bool crouchHeld => crouchAction != null && crouchAction.IsPressed();

    PlayerDiscThrower discThrower;

    SpeedManager speedManager;

    Vector3 moveDirection;

    Rigidbody rb;

    [Header("Arm Animations")]
    public Animator armsAnimator;
    public WallRunning wr;

    public MovementState state;
    public enum MovementState
    {
        walking,
        sprinting,
        crouching,
        sliding,
        wallrunning,
        dashing,
        air,
    }

    public bool dashing;


    public bool sliding;
    public bool wallRunning = false;

    // DASH: momentum handling after a dash ends
    private MovementState lastState;
    private bool keepMomentum;


    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;

        readyToJump = true;

        startYScale = transform.localScale.y;

        playerInput = GetComponent<PlayerInput>();
        crouchAction = playerInput.actions["Crouch"];

        discThrower = GetComponent<PlayerDiscThrower>();

        speedManager = GetComponent<SpeedManager>();

    }

    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    public void OnJump()
    {
        // when to jump (still allows holding the button to keep jumping)
        if (dashing || activeGrapple)
            return;

        if (readyToJump && grounded)
        {
            readyToJump = false;

            Jump();

            Invoke(nameof(ResetJump), jumpCooldown);
        }

        if (wallRunning)
        {
            wallJump = true;
        }
    }



    public void OnSprint(InputValue value)
    {
        if (value.isPressed)
            sprintHeld = !sprintHeld;

    }

    public void OnDisc()
    {
        if (discThrower == null)
            return;

        if (discThrower.IsDiscHeld())
        {
            armsAnimator.SetTrigger("Attack");
            discThrower.ThrowDisc();
        }
        else
        {
            armsAnimator.SetTrigger("Grapple");
            discThrower.RecallDisc();
        }
    }

    private void Update()
    {
        // ground check
        CheckGround();

        // Temporarily ignore the ground after grappling
        if (grappleGroundTimer > 0f)
        {
            grappleGroundTimer -= Time.deltaTime;

            grounded = false;
        }

        // NEW - End grapple momentum when another movement takes over
        if (grappleMomentum)
        {
            if (grounded || sliding || wallRunning || dashing)
            {
                grappleMomentum = false;
            }
        }

        StateHandler();
        SpeedControl();
        UpdateArmAnimations();
        UpdateScale();

        if (crouchHeld || moveInput == Vector2.zero)
            sprintHeld = false;

        // handle drag (no drag while dashing so it doesn't fight the dash force)
        if (!activeGrapple && !grappleMomentum && !sliding && (state == MovementState.walking || state == MovementState.sprinting))
        {
            rb.linearDamping = groundDrag;
        }
        else
        {
            rb.linearDamping = 0f;
        }

        UpdateSpeedDisplay();
        UpdateTimeDisplay();



    }

    private void FixedUpdate()
    {
        MovePlayer();
    }



    private void StateHandler()
    {
        if (activeGrapple)
            return;

        // Calculate normal movement speed
        float normalSpeed = speedManager.GetSpeed(
            walkSpeed, maxWalkSpeed);

        if (crouchHeld)
        {
            normalSpeed = speedManager.GetSpeed(
                crouchSpeed, maxCrouchSpeed);
        }
        else if (sprintHeld)
        {
            normalSpeed = speedManager.GetSpeed(
                sprintSpeed, maxSprintSpeed);
        }

        // Dashing
        if (dashing)
        {
            state = MovementState.dashing;
            keepMomentum = false;
        }

        // Wall running
        else if (wallRunning)
        {
            state = MovementState.wallrunning;
            keepMomentum = false;

            moveSpeed = speedManager.GetSpeed(
                wallrunSpeed, maxWallrunSpeed);
        }

        // Sliding
        else if (sliding)
        {
            state = MovementState.sliding;
            keepMomentum = false;

            Vector3 flatVelocity = rb.linearVelocity;
            flatVelocity.y = 0f;

            moveSpeed = flatVelocity.magnitude;
        }

        // Normal grounded movement
        else if (grounded)
        {
            keepMomentum = false;
            moveSpeed = normalSpeed;

            if (crouchHeld)
                state = MovementState.crouching;

            else if (sprintHeld)
                state = MovementState.sprinting;

            else
                state = MovementState.walking;
        }

        // Air movement
        else
        {
            state = MovementState.air;

            // Preserve the speed after an airborne dash
            if (lastState == MovementState.dashing || lastState == MovementState.sliding)
            {
                Vector3 flatVelocity = rb.linearVelocity;
                flatVelocity.y = 0f;

                moveSpeed = Mathf.Max(
                    flatVelocity.magnitude, normalSpeed);

                keepMomentum = true;
            }

            // Do not retain an old dash limit during a grapple
            if (grappleMomentum)
            {
                keepMomentum = false;
            }

            // Normal air movement
            if (!keepMomentum)
            {
                moveSpeed = normalSpeed;
            }
        }

        lastState = state;
    }

    private void UpdateScale()
    {
        float targetY = startYScale;

        if (sliding)
            targetY = slideYScale;
        else if (crouchHeld)
            targetY = crouchYScale;

        transform.localScale = new Vector3(transform.localScale.x, targetY, transform.localScale.z);
    }


    private void MovePlayer()
    {

        if (dashing || sliding || wallRunning || activeGrapple)
        {
            return;
        }

        // NEW - Stop moving when grounded with no input
        if (grounded && moveInput == Vector2.zero && grappleGroundTimer <= 0f)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);

            return;
        }

        // calculate movement direction (moveInput.y = vertical, moveInput.x = horizontal)
        moveDirection = orientation.forward * moveInput.y + orientation.right * moveInput.x;

        // on slope
        if (OnSlope() && !exitingSlope)
        {
            rb.AddForce(GetSlopeMoveDirection(moveDirection) * moveSpeed * 20f, ForceMode.Force);

            if (rb.linearVelocity.y > 0)
                rb.AddForce(Vector3.down * 80f, ForceMode.Force);
        }

        // on ground
        else if (grounded)
            rb.AddForce(moveDirection.normalized * moveSpeed * 10f, ForceMode.Force);

        // in air
        else
        {
            float currentAirMultiplier = airMultiplier;

            if (grappleMomentum)
            {
                currentAirMultiplier *= grappleAirMultiplier;
            }

            rb.AddForce(moveDirection.normalized
                * moveSpeed * 10f * currentAirMultiplier,
                ForceMode.Force);
        }


    }

    private void SpeedControl()
    {
        if (activeGrapple)
            return;
        if ((grappleMomentum || sliding || wallRunning)&& !dashing)
        {
            return;
        }

        if (dashing)
        {
            if (maxYSpeed != 0 && rb.linearVelocity.y > maxYSpeed)
                rb.linearVelocity = new Vector3(
                    rb.linearVelocity.x,
                    maxYSpeed,
                    rb.linearVelocity.z);
        }
        else
        {
            ClampMoveSpeed();
        }
    }

    private void ClampMoveSpeed()
    {
        // limiting speed on slope
        if (OnSlope() && !exitingSlope)
        {
            if (rb.linearVelocity.magnitude > moveSpeed)
                rb.linearVelocity = rb.linearVelocity.normalized * moveSpeed;
        }

        // limiting speed on ground or in air
        else
        {
            Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

            // limit velocity if needed
            if (flatVel.magnitude > moveSpeed)
            {
                Vector3 limitedVel = flatVel.normalized * moveSpeed;
                rb.linearVelocity = new Vector3(limitedVel.x, rb.linearVelocity.y, limitedVel.z);
            }
        }


    }

    private void Jump()
    {
        exitingSlope = true;

        // reset y velocity
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        rb.AddForce(transform.up * jumpForce, ForceMode.Impulse);
    }
    private void ResetJump()
    {
        readyToJump = true;

        exitingSlope = false;
    }

    private void CheckGround()
    {
        // Get the current size of the player collider
        Bounds bounds = groundBodyCollider.bounds;

        // Calculate the ground check radius
        float radius = Mathf.Min(
            bounds.extents.x,
            bounds.extents.z) * 0.85f;

        radius = Mathf.Min(
            radius, bounds.extents.y * 0.85f);

        // Calculate how far down to check
        float distance =
            bounds.extents.y - radius + groundCheckExtra;

        // Check for ground underneath the player
        grounded = Physics.SphereCast(
            bounds.center,
            radius,
            Vector3.down,
            out slopeHit,
            distance,
            whatIsGround,
            QueryTriggerInteraction.Ignore
        );

        // Do not count walls as ground
        if (grounded)
        {
            float angle = Vector3.Angle(
                Vector3.up, slopeHit.normal);

            if (angle > maxSlopeAngle)
            {
                grounded = false;
            }
        }

        // Ignore the ground while jumping upwards
        if (exitingSlope && rb.linearVelocity.y > 0.1f)
        {
            grounded = false;
        }
    }

    public bool OnSlope()
    {
        return GetSlopeAngle() > 0.1f;
    }

    public float GetSlopeAngle()
    {
        if (!grounded)
            return 0f;

        return Vector3.Angle(
            Vector3.up, slopeHit.normal);
    }

    public Vector3 GetSlopeMoveDirection(Vector3 direction)
    {
        return Vector3.ProjectOnPlane(direction, slopeHit.normal).normalized;
    }

    private void UpdateSpeedDisplay()
    {
        // Get horizontal movement speed
        Vector3 velocity = rb.linearVelocity;
        velocity.y = 0f;

        float currentSpeed = velocity.magnitude;

        // Update the Canvas text
        if (speedText != null)
        {
            speedText.text = "Speed: " +
                currentSpeed.ToString("F1") + " m/s";
        }
    }

    private void UpdateTimeDisplay()
    {
        // Count upwards
        if (timerRunning)
        {
            timer += Time.deltaTime;
        }
        // Calculate hours, minutes and seconds

        int minutes = (int)(timer / 60) % 60;
        int seconds = (int)timer % 60;
        int milliseconds = (int)((timer % 1f) * 1000);

        // Display the clock
        timeText.text =
            minutes.ToString("00") + ":" +
            seconds.ToString("00") + "." +
            milliseconds.ToString("000");



    }
    public void StopTimer()
    {
        timerRunning = false;
    }

    // Return the player's completion time
    public string GetCompletionTime()
    {
        int minutes = (int)(timer / 60);
        int seconds = (int)(timer % 60);
        int milliseconds = (int)((timer % 1) * 1000);

        return minutes.ToString("00") + ":" +
               seconds.ToString("00") + "." +
               milliseconds.ToString("000");
    }

    private void UpdateArmAnimations()
    {

        // Wall running animations
        if (wallRunning && wr.wallRight)
        {
            armsAnimator.SetInteger("WallRun", 2);
        }
        else if (wallRunning && wr.wallLeft)
        {
            armsAnimator.SetInteger("WallRun", 1);
        }
        else
        {
            armsAnimator.SetInteger("WallRun", 0);
        }
        armsAnimator.SetBool("Air", state == MovementState.air);

        if (moveInput == Vector2.zero)
        {
            armsAnimator.SetInteger("Movement", 0);
        }
        else if (state == MovementState.sprinting)
        {
            armsAnimator.SetInteger("Movement", 2);
        }
        else if (state == MovementState.walking)
        {
            armsAnimator.SetInteger("Movement", 1);
        }
        else
        {
            armsAnimator.SetInteger("Movement", 0);
        }
    }
}