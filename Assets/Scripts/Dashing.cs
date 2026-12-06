using UnityEngine;
using UnityEngine.InputSystem;


[RequireComponent(typeof(PlayerMovement))]
// controls the player dash
public class Dashing : MonoBehaviour
{
    [Header("References")]
    public Transform orientation;
    public Transform playerCam;



    Rigidbody rb;
    PlayerMovement pm;
    SpeedManager speedManager;

    [Header("Dashing")]
    public float dashForce = 20f;
    public float maxDashForce = 40f;
    public float dashUpwardForce = 0f;
    public float maxDashYSpeed = 15f;
    public float dashDuration = 0.25f;

    [Header("Settings")]
    public bool useCameraForward = true;
    public bool allowAllDirections = true;
    public bool disableGravity = false;
    public bool resetVel = true;

    [Header("Cooldown")]
    public float dashCd = 1.5f;
    private float dashCdTimer;
    private bool canDash = true;

    [Header("Dash Audio")]
    public AudioClip dashSound;


    // get the player components
    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        pm = GetComponent<PlayerMovement>();
        speedManager = GetComponent<SpeedManager>();
    }

    // update the cooldown and reset the dash on the ground
    private void Update()
    {
        if (dashCdTimer > 0)
            dashCdTimer -= Time.deltaTime;

        if (pm.IsGrounded && !pm.dashing)
        {
            canDash = true;
        }
    }

    // called when the player presses dash
    public void OnDash()
    {
        Dash();
    }

    // check if the player can dash and apply the force
    private void Dash()
    {

        // stop if another dash or grapple is active
        if (pm.dashing || pm.activeGrapple) return;

        // check the dash cooldown
        if (dashCdTimer > 0) return;

        // check if the dash has already been used
        if (!canDash) return;

        canDash = false;

        // choose the direction reference
        Transform forwardT =
            (useCameraForward && playerCam != null)
            ? playerCam : orientation;

        dashCdTimer = dashCd;

        // get the direction of the dash
        Vector3 direction = GetDirection(forwardT);

        // get the dash force based on the speed boost
        float currentDashForce = speedManager.GetSpeed(
            dashForce, maxDashForce);

        Vector3 forceToApply = direction * currentDashForce
            + orientation.up * dashUpwardForce;

        // start the dash and play its sound
        pm.dashing = true;
        pm.maxYSpeed = maxDashYSpeed;
        pm.audioSource.PlayOneShot(dashSound);


        // set gravity during the dash
        rb.useGravity = !disableGravity;

        // reset existing momentum if enabled
        if (resetVel)
        {
            rb.linearVelocity = Vector3.zero;
        }

        // apply the dash force immediately
        rb.AddForce(forceToApply, ForceMode.Impulse);

        // end the dash after its duration
        Invoke(nameof(ResetDash), dashDuration);
    }

    // end the dash and restore gravity
    private void ResetDash()
    {
        pm.dashing = false;
        pm.maxYSpeed = 0;

        rb.useGravity = true;
    }

    // get the direction from player input
    private Vector3 GetDirection(Transform forwardT)
    {
        // dash forward if directional dashing is disabled
        // or the player is not pressing a movement key
        if (!allowAllDirections || pm.moveInput == Vector2.zero)
        {
            return forwardT.forward;
        }

        Vector3 direction =
            forwardT.forward * pm.moveInput.y +
            forwardT.right * pm.moveInput.x;

        return direction.normalized;
    }
}