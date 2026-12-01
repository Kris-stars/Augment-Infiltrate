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
    public float slideSpeed;
    public float wallrunSpeed;

    //maximum movement speeds
    public float maxWalkSpeed;
    public float maxSprintSpeed;
    public float maxWallrunSpeed;

    private float desiredMoveSpeed;
    private float lastDesiredMoveSpeed;

    public float speedIncreaseMultiplier;
    public float slopeIncreaseMultiplier;

    public float groundDrag;

    [Header("Dashing")] 
    public float dashSpeed;
    public float maxDashSpeed;
    public float dashSpeedChangeFactor;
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
    public float playerHeight;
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
    [HideInInspector] public bool jumpHeld;
    [HideInInspector] public bool sprintHeld;


    PlayerInput playerInput;
    InputAction crouchAction;
    public bool crouchHeld => crouchAction != null && crouchAction.IsPressed();

    PlayerDiscThrower discThrower;

    SpeedManager speedManager;

    Vector3 moveDirection;

    Rigidbody rb;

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
    //public bool crouching;
    public bool wallRunning = false;

    // DASH: momentum handling after a dash ends
    private MovementState lastState;
    private bool keepMomentum;
    private float speedChangeFactor;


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

    public void OnCrouch(InputValue value)
    {

        if (value.isPressed && !sprintHeld && !grounded)
        {
            rb.AddForce(Vector3.down * 5f, ForceMode.Impulse);
        }
    }

    public void OnDisc()
    {
        if (discThrower == null)
            return;

        if (discThrower.IsDiscHeld())
        {
            discThrower.ThrowDisc();
        }
        else
        {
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

        Debug.DrawRay(
     (transform.position),
      Vector3.down * (playerHeight * 0.5f + 0.2f),
     grounded ? Color.green : Color.red
    );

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
        
        UpdateScale();

        if (crouchHeld || moveInput == Vector2.zero)
            sprintHeld = false;

        // handle drag (no drag while dashing so it doesn't fight the dash force)
        if (activeGrapple || grappleMomentum)
        {
            rb.linearDamping = 0f;
        }
        else if (sliding)
        {
            rb.linearDamping = 0f;
        }

        else if (state == MovementState.walking ||
                 state == MovementState.sprinting)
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

        // NEW - Momentum-based sliding
        if (sliding && !dashing && !wallRunning)
        {
            if (lastState != MovementState.sliding)
            {
                StopAllCoroutines();
            }

            state = MovementState.sliding;

            keepMomentum = false;
            speedChangeFactor = 1f;

            Vector3 flatVelocity = new Vector3(
                rb.linearVelocity.x,
                0f,
                rb.linearVelocity.z);

            moveSpeed = flatVelocity.magnitude;
            desiredMoveSpeed = moveSpeed;

            lastDesiredMoveSpeed = desiredMoveSpeed;
            lastState = state;

            return;
        }


        if (grounded)
        {
            state = MovementState.walking;
            

            desiredMoveSpeed = speedManager.GetSpeed(
        walkSpeed, maxWalkSpeed);

            if (crouchHeld)
            {
                state = MovementState.crouching;
                desiredMoveSpeed = speedManager.GetSpeed(
        crouchSpeed, maxCrouchSpeed);
            }

            // Mode - Sprinting
            else if (sprintHeld)
            {
                state = MovementState.sprinting;
               

                desiredMoveSpeed = speedManager.GetSpeed(
            sprintSpeed, maxSprintSpeed);
            }
        }

        // Mode - Dashing
        if (dashing)
        {
            state = MovementState.dashing;
            desiredMoveSpeed = speedManager.GetSpeed(dashSpeed, maxDashSpeed);
            speedChangeFactor = dashSpeedChangeFactor;
        }

        // Mode - Air
        else if (wallRunning)
        {
            state = MovementState.wallrunning;
            desiredMoveSpeed = speedManager.GetSpeed(
        wallrunSpeed, maxWallrunSpeed);
        }
        else if (!grounded && !dashing)
        {
            state = MovementState.air;
        }


        // DASH: when a dash just ended, smoothly bleed off the dash speed instead of snapping
        bool desiredMoveSpeedHasChanged = desiredMoveSpeed != lastDesiredMoveSpeed;
        // While dashing
        if (dashing)
        {
            StopAllCoroutines();

            keepMomentum = false;
            moveSpeed = desiredMoveSpeed;
        }

        // When the dash has just finished
        else if (lastState == MovementState.dashing)
        {
            StopAllCoroutines();

            keepMomentum = true;

            // Get the current horizontal speed
            Vector3 flatVelocity = new Vector3(
                rb.linearVelocity.x,
                0f,
                rb.linearVelocity.z);

            // Keep the speed gained from dashing
            moveSpeed = Mathf.Max(
                flatVelocity.magnitude, desiredMoveSpeed);
        }

        // After dashing, while still in the air
        if (keepMomentum && !grounded && !wallRunning)
        {
            // Keep the dash movement speed limit
        }

        // After dashing, when landing or wall running
        else if (keepMomentum)
        {
            StopAllCoroutines();

            moveSpeed = desiredMoveSpeed;

            keepMomentum = false;
            speedChangeFactor = 1f;
        }
        else if (lastState == MovementState.sliding && grounded)
        {
            StopAllCoroutines();

            moveSpeed = desiredMoveSpeed;

            keepMomentum = false;
            speedChangeFactor = 1f;
        }
        // Immediately set speed when entering or leaving a wall run
        else if (state == MovementState.wallrunning ||
                 lastState == MovementState.wallrunning)
        {
            StopAllCoroutines();

            moveSpeed = desiredMoveSpeed;

            keepMomentum = false;
            speedChangeFactor = 1f;
        }

        // Normal movement speed changes
        else if (desiredMoveSpeedHasChanged && !dashing)
        {
            bool drasticChange =
                Mathf.Abs(desiredMoveSpeed - lastDesiredMoveSpeed) > 4f
                && moveSpeed != 0;

            StopAllCoroutines();

            if (drasticChange)
                StartCoroutine(SmoothlyLerpMoveSpeed());
            else
                moveSpeed = desiredMoveSpeed;
        }


        lastDesiredMoveSpeed = desiredMoveSpeed;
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

    private IEnumerator SmoothlyLerpMoveSpeed()
    {
        // smoothly lerp movementSpeed to desired value
        float time = 0;
        float difference = Mathf.Abs(desiredMoveSpeed - moveSpeed);
        float startValue = moveSpeed;

        // DASH: use the dash change factor when coming out of a dash
        // (never allow 0: time would never advance and moveSpeed would be stuck forever = no WASD)
        float boostFactor = Mathf.Max(0.1f, keepMomentum ? speedChangeFactor : speedIncreaseMultiplier);

        while (time < difference)
        {
            moveSpeed = Mathf.Lerp(startValue, desiredMoveSpeed, time / difference);

            if (OnSlope())
            {
                float slopeAngle = Vector3.Angle(Vector3.up, slopeHit.normal);
                float slopeAngleIncrease = 1 + (slopeAngle / 90f);

                time += Time.deltaTime * boostFactor * slopeIncreaseMultiplier * slopeAngleIncrease;
            }
            else
                time += Time.deltaTime * boostFactor;

            yield return null;
        }

        moveSpeed = desiredMoveSpeed;
        speedChangeFactor = 1f;
        keepMomentum = false;
    }

    private void MovePlayer()
    {

        if (dashing) return;

        if (sliding) return;

        if (wallRunning) return;

        // NEW - Stop moving when grounded with no input
        if (grounded && moveInput == Vector2.zero && !wallRunning && grappleGroundTimer <= 0f)
        {
            rb.linearVelocity = new Vector3(
                0f,
                rb.linearVelocity.y,
                0f);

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
        else if (!grounded)
        {
            if (grappleMomentum)
            {
                rb.AddForce(moveDirection.normalized
                    * moveSpeed * 10f * airMultiplier
                    * grappleAirMultiplier,
                    ForceMode.Force);
            }
            else
            {
                rb.AddForce(moveDirection.normalized
                    * moveSpeed * 10f * airMultiplier,
                    ForceMode.Force);
            }
        }


    }

    private void SpeedControl()
    {
        if (activeGrapple)
            return;

        // NEW - Keep grapple momentum
        if (grappleMomentum && !dashing)
            return;
        // NEW - Do not limit sliding speed
        if (sliding && !dashing)
            return;

        if (wallRunning && !dashing) // NEW
            return;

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

        // DASH: limit y velocity (only active while maxYSpeed is set by a dash)
        if (maxYSpeed != 0 && rb.linearVelocity.y > maxYSpeed)
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, maxYSpeed, rb.linearVelocity.z);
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
        if (!grounded)
            return false;

        float angle = Vector3.Angle(
            Vector3.up, slopeHit.normal);

        return angle > 0.1f &&
               angle <= maxSlopeAngle;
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
}