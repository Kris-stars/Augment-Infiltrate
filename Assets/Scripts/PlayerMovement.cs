using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;


[RequireComponent(typeof(PlayerInput))]
// controls player movement input and feedback
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    private float moveSpeed;
    public float walkSpeed;
    public float sprintSpeed;
    public float wallrunSpeed;

    // maximum movement speeds
    public float maxWalkSpeed;
    public float maxSprintSpeed;
    public float maxWallrunSpeed;

    public float groundDrag;

    [Header("Dashing")]
    public float maxYSpeed; // maximum upward speed during a dash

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
    public bool IsGrounded => grounded; // allows other scripts to check if the player is grounded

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

    [Header("Movement Sounds")]
    public AudioSource audioSource;
    public AudioClip footstepSound;
    public AudioClip jumpSound;
    public AudioClip landingSound;

    public float walkStepTime = 0.45f;
    public float sprintStepTime = 0.25f;
    public float wallRunStepTime = 0.2f;

    private float footstepTimer;
    private bool wasGrounded;

    [Header("Disc Audio")]
    public AudioClip discThrowSound;
    public AudioClip discRecallSound;

    // current movement state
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

    // keep momentum after a dash or slide
    private MovementState lastState;
    private bool keepMomentum;

    // get the player components and starting values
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

    // read the movement input
    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    // handle jump and wall jump input
    public void OnJump()
    {
        // do not jump during a dash or active grapple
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



    // toggle sprint when the button is pressed
    public void OnSprint(InputValue value)
    {
        if (value.isPressed)
            sprintHeld = !sprintHeld;

    }

    // throw or recall the disc
    public void OnDisc()
    {
        if (discThrower == null)
            return;

        // choose the disc action and play its sound
        if (discThrower.IsDiscHeld())
        {
            armsAnimator.SetTrigger("Attack");
            audioSource.PlayOneShot(discThrowSound);
            discThrower.ThrowDisc();
        }
        else
        {
            armsAnimator.SetTrigger("Grapple");
            audioSource.PlayOneShot(discRecallSound);
            discThrower.RecallDisc();
        }
    }

    // update movement states animations sounds and ui
    private void Update()
    {
        // ground check
        CheckGround();

        // temporarily ignore the ground after grappling
        if (grappleGroundTimer > 0f)
        {
            grappleGroundTimer -= Time.deltaTime;

            grounded = false;
        }

        // end grapple momentum when another movement takes over
        if (grappleMomentum)
        {
            if (grounded || sliding || wallRunning || dashing)
            {
                grappleMomentum = false;
            }
        }

        StateHandler();
        SpeedControl();
        FootstepSounds();
        LandingSound();
        UpdateArmAnimations();
        UpdateScale();

        // stop sprinting when crouching or not moving
        if (crouchHeld || moveInput == Vector2.zero)
            sprintHeld = false;

        // apply drag during normal walking and sprinting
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

    // apply movement during physics updates
    private void FixedUpdate()
    {
        MovePlayer();
    }

    // choose the current movement state and speed
    private void StateHandler()
    {
        if (activeGrapple)
            return;

        // calculate normal movement speed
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

        // dashing
        if (dashing)
        {
            state = MovementState.dashing;
            keepMomentum = false;
        }

        // wall running
        else if (wallRunning)
        {
            state = MovementState.wallrunning;
            keepMomentum = false;

            moveSpeed = speedManager.GetSpeed(
                wallrunSpeed, maxWallrunSpeed);
        }

        // sliding
        else if (sliding)
        {
            state = MovementState.sliding;
            keepMomentum = false;

            Vector3 flatVelocity = rb.linearVelocity;
            flatVelocity.y = 0f;

            moveSpeed = flatVelocity.magnitude;
        }

        // normal grounded movement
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

        // air movement
        else
        {
            state = MovementState.air;

            // keep speed after a dash or slide in the air
            if (lastState == MovementState.dashing || lastState == MovementState.sliding)
            {
                Vector3 flatVelocity = rb.linearVelocity;
                flatVelocity.y = 0f;

                moveSpeed = Mathf.Max(
                    flatVelocity.magnitude, normalSpeed);

                keepMomentum = true;
            }

            // do not retain an old dash limit during a grapple
            if (grappleMomentum)
            {
                keepMomentum = false;
            }

            // normal air movement
            if (!keepMomentum)
            {
                moveSpeed = normalSpeed;
            }
        }

        // save the state for the next update
        lastState = state;
    }

    // change player height for crouching and sliding
    private void UpdateScale()
    {
        float targetY = startYScale;

        if (sliding)
            targetY = slideYScale;
        else if (crouchHeld)
            targetY = crouchYScale;

        transform.localScale = new Vector3(transform.localScale.x, targetY, transform.localScale.z);
    }

    // apply normal movement forces
    private void MovePlayer()
    {

        // let other movement scripts control the player
        if (dashing || sliding || wallRunning || activeGrapple)
        {
            return;
        }

        // stop moving on the ground with no input
        if (grounded && moveInput == Vector2.zero && grappleGroundTimer <= 0f)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);

            return;
        }

        // calculate movement direction from player input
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

    // choose when to limit player speed
    private void SpeedControl()
    {
        if (activeGrapple)
            return;
        if ((grappleMomentum || sliding || wallRunning) && !dashing)
        {
            return;
        }

        // limit upward speed while dashing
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

    // limit movement to the current allowed speed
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

    // play the jump sound and apply upward force
    private void Jump()
    {
        audioSource.PlayOneShot(jumpSound);
        exitingSlope = true;

        // reset y velocity
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        rb.AddForce(transform.up * jumpForce, ForceMode.Impulse);
    }
    // allow jumping again after the cooldown
    private void ResetJump()
    {
        readyToJump = true;

        exitingSlope = false;
    }

    // check the ground using the player collider
    private void CheckGround()
    {
        // get the current size of the player collider
        Bounds bounds = groundBodyCollider.bounds;

        // calculate the ground check radius
        float radius = Mathf.Min(
            bounds.extents.x,
            bounds.extents.z) * 0.85f;

        radius = Mathf.Min(
            radius, bounds.extents.y * 0.85f);

        // calculate how far down to check
        float distance =
            bounds.extents.y - radius + groundCheckExtra;

        // check for ground underneath the player
        grounded = Physics.SphereCast(
            bounds.center,
            radius,
            Vector3.down,
            out slopeHit,
            distance,
            whatIsGround,
            QueryTriggerInteraction.Ignore
        );

        // do not count walls as ground
        if (grounded)
        {
            float angle = Vector3.Angle(
                Vector3.up, slopeHit.normal);

            if (angle > maxSlopeAngle)
            {
                grounded = false;
            }
        }

        // ignore the ground while jumping upwards
        if (exitingSlope && rb.linearVelocity.y > 0.1f)
        {
            grounded = false;
        }
    }

    // check if the player is on a slope
    public bool OnSlope()
    {
        return GetSlopeAngle() > 0.1f;
    }

    // get the angle of the ground
    public float GetSlopeAngle()
    {
        if (!grounded)
            return 0f;

        return Vector3.Angle(
            Vector3.up, slopeHit.normal);
    }

    // get the movement direction along the slope
    public Vector3 GetSlopeMoveDirection(Vector3 direction)
    {
        return Vector3.ProjectOnPlane(direction, slopeHit.normal).normalized;
    }

    // display horizontal player speed
    private void UpdateSpeedDisplay()
    {
        // get horizontal movement speed
        Vector3 velocity = rb.linearVelocity;
        velocity.y = 0f;

        float currentSpeed = velocity.magnitude;

        // update the canvas text
        if (speedText != null)
        {
            speedText.text = "Speed: " +
                currentSpeed.ToString("F1") + " m/s";
        }
    }

    // update the level timer display
    private void UpdateTimeDisplay()
    {
        // count upwards
        if (timerRunning)
        {
            timer += Time.deltaTime;
        }
        // calculate minutes seconds and milliseconds

        int minutes = (int)(timer / 60) % 60;
        int seconds = (int)timer % 60;
        int milliseconds = (int)((timer % 1f) * 1000);

        // display the clock
        timeText.text =
            minutes.ToString("00") + ":" +
            seconds.ToString("00") + "." +
            milliseconds.ToString("000");



    }

    // stop the level timer
    public void StopTimer()
    {
        timerRunning = false;
    }

    // return the player's completion time
    public string GetCompletionTime()
    {
        int minutes = (int)(timer / 60);
        int seconds = (int)(timer % 60);
        int milliseconds = (int)((timer % 1) * 1000);

        return minutes.ToString("00") + ":" +
               seconds.ToString("00") + "." +
               milliseconds.ToString("000");
    }

    // update the first person arm animations
    private void UpdateArmAnimations()
    {

        // wall running animations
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
        // set the air animation state
        armsAnimator.SetBool("Air", state == MovementState.air);

        // choose idle walking or sprinting animation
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

    // play footsteps during walking sprinting or wall running
    private void FootstepSounds()
    {
        if ((grounded && moveInput != Vector2.zero &&
       (state == MovementState.walking ||
        state == MovementState.sprinting)) ||
        (wallRunning && !dashing && !activeGrapple))
        {
            // count down to the next footstep
            footstepTimer -= Time.deltaTime;

            if (footstepTimer <= 0f)
            {
                audioSource.PlayOneShot(footstepSound);

                // choose the time between footsteps
                if (wallRunning)
                {
                    footstepTimer = wallRunStepTime;
                }
                else if (state == MovementState.sprinting)
                {
                    footstepTimer = sprintStepTime;
                }
                else
                {
                    footstepTimer = walkStepTime;
                }
            }
        }
        else
        {
            // reset the timer when not taking steps
            footstepTimer = 0f;
        }
    }

    // play a sound when the player becomes grounded
    private void LandingSound()
    {
        if (grounded && !wasGrounded)
        {

            audioSource.PlayOneShot(landingSound);
        }

        // save the ground state for the next frame
        wasGrounded = grounded;
    }
}