using UnityEngine;
using UnityEngine.InputSystem;

// Put this on the SAME GameObject as PlayerMovement and PlayerInput.
// Add a "Dash" action (Button) to your Input Actions asset.
[RequireComponent(typeof(PlayerMovement))]
public class Dashing : MonoBehaviour
{
    [Header("References")]
    public Transform orientation;
    public Transform playerCam;

    Rigidbody rb;
    PlayerMovement pm;

    [Header("Dashing")]
    public float dashForce = 20f;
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



    private Vector3 delayedForceToApply;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        pm = GetComponent<PlayerMovement>();
    }

    private void Update()
    {
        if (dashCdTimer > 0)
            dashCdTimer -= Time.deltaTime;
    }

    // Called automatically by PlayerInput (Behavior = Send Messages) for the "Dash" action
    public void OnDash()
    {
        Dash();
    }

    private void Dash()
    {
        if (dashCdTimer > 0) return;

        Transform forwardT = (useCameraForward && playerCam != null) ? playerCam : orientation;


        dashCdTimer = dashCd;

        Vector3 direction = GetDirection(forwardT);
        Vector3 forceToApply = direction * dashForce + orientation.up * dashUpwardForce;

        pm.dashing = true;
        pm.maxYSpeed = maxDashYSpeed;

        if (disableGravity)
            rb.useGravity = false;

        delayedForceToApply = forceToApply;
        Invoke(nameof(DelayedDashForce), 0.025f);

        Invoke(nameof(ResetDash), dashDuration);
    }

    private void DelayedDashForce()
    {
        if (resetVel)
            rb.linearVelocity = Vector3.zero;

        rb.AddForce(delayedForceToApply, ForceMode.Impulse);
        
    }

    private void ResetDash()
    {
        pm.dashing = false;
        pm.maxYSpeed = 0;

        if (disableGravity)
            rb.useGravity = true;
    }

    private Vector3 GetDirection(Transform forwardT)
    {
        float horizontalInput = pm.moveInput.x;
        float verticalInput = pm.moveInput.y;

        Vector3 direction;

        if (allowAllDirections)
            direction = forwardT.forward * verticalInput + forwardT.right * horizontalInput;
        else
            direction = forwardT.forward;

        // no input -> dash forward
        if (horizontalInput == 0 && verticalInput == 0)
            direction = forwardT.forward;

        return direction.normalized;
    }
}