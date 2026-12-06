using UnityEngine;
using UnityEngine.InputSystem;


[RequireComponent(typeof(PlayerMovement))]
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


    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        pm = GetComponent<PlayerMovement>();
        speedManager = GetComponent<SpeedManager>();
    }

    private void Update()
    {
        if (dashCdTimer > 0)
            dashCdTimer -= Time.deltaTime;

        if (pm.IsGrounded && !pm.dashing)
        {
            canDash = true;
        }
    }

    // Called automatically by PlayerInput (Behavior = Send Messages) for the "Dash" action
    public void OnDash()
    {
        Dash();
    }

    private void Dash()
    {

        if (pm.dashing || pm.activeGrapple) return;

        if (dashCdTimer > 0) return;

        if (!canDash) return;

        canDash = false;

        Transform forwardT =
            (useCameraForward && playerCam != null)
            ? playerCam : orientation;

        dashCdTimer = dashCd;

        Vector3 direction = GetDirection(forwardT);

        float currentDashForce = speedManager.GetSpeed(
            dashForce, maxDashForce);

        Vector3 forceToApply = direction * currentDashForce
            + orientation.up * dashUpwardForce;

        pm.dashing = true;
        pm.maxYSpeed = maxDashYSpeed;


        rb.useGravity = !disableGravity;

        // Reset existing momentum if enabled
        if (resetVel)
        {
            rb.linearVelocity = Vector3.zero;
        }

        // Apply the dash force immediately
        rb.AddForce(forceToApply, ForceMode.Impulse);

        Invoke(nameof(ResetDash), dashDuration);
    }

    private void ResetDash()
    {
        pm.dashing = false;
        pm.maxYSpeed = 0;

        rb.useGravity = true;
    }

    private Vector3 GetDirection(Transform forwardT)
    {
        // Dash forward if directional dashing is disabled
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