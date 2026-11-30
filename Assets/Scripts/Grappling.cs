
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(PlayerMovement))]
public class Grappling : MonoBehaviour
{
    [Header("References")]
    public Transform cam;
    public LayerMask whatIsGrappleable;

    [Header("Grappling")]
    public float maxGrappleDistance = 30f;
    public float grappleDelayTime = 0.2f;
    public float maxGrappleTime = 3f;

    // Grapple force
    public float grappleForce = 20f;
    public float maxGrappleForce = 40f;

    // Launch direction
    [Range(0f, 1f)]
    public float grappleSlerp = 0.25f;

    [Header("Cooldown")]
    public float grapplingCd = 2f;

    private float grapplingCdTimer;

    private PlayerMovement pm;
    private Rigidbody rb;
    private SpeedManager sm;

    private Vector3 grapplePoint;

    private bool grappling;
    private bool launched;
    private float launchTime;
    private bool hasLeftGround = false;


    private void Start()
    {
        pm = GetComponent<PlayerMovement>();
        rb = GetComponent<Rigidbody>();
        sm = GetComponent<SpeedManager>();
    }

    private void Update()
    {
        if (grapplingCdTimer > 0f)
        {
            grapplingCdTimer -= Time.deltaTime;
        }

        if (grappling && launched)
        {
            if (Time.time - launchTime >= maxGrappleTime)
            {
                StopGrapple();
            }
        }
    }

    // Called by Unity's Input System.
    public void OnGrapple()
    {
        StartGrapple();
    }

    private void StartGrapple()
    {
        if (grappling || grapplingCdTimer > 0f)
            return;

        if (cam == null)
        {
           
            return;
        }

        RaycastHit hit;

        bool foundPoint = Physics.Raycast(
            cam.position,
            cam.forward,
            out hit,
            maxGrappleDistance,
            whatIsGrappleable,
            QueryTriggerInteraction.Ignore
        );

        if (!foundPoint)
        {
           
            return;
        }

        grapplePoint = hit.point;
        grappling = true;
        launched = false;

        // Temporarily disable normal movement controls
        pm.activeGrapple = true;

        Invoke(nameof(ExecuteGrapple), grappleDelayTime);

    }

    private void ExecuteGrapple()
    {
        if (!grappling)
            return;
        // Get the direction towards the grapple point
        Vector3 grappleDirection =
            (grapplePoint - transform.position).normalized;

        // Calculate the upward launch direction
        Vector3 launchDirection = Vector3.Slerp(
            grappleDirection,
            Vector3.up,
            grappleSlerp);

        // Calculate the boosted grapple force
        float currentGrappleForce = sm.GetSpeed(
            grappleForce, maxGrappleForce);

        // Enable normal gravity
        rb.useGravity = true;

        // NEW - Remember grapple momentum
        pm.grappleMomentum = true;

        // Launch the player
        rb.AddForce(
            launchDirection.normalized * currentGrappleForce,
            ForceMode.Impulse);

        launched = true;
        launchTime = Time.time;
    }


    public void StopGrapple()
    {
        
        if (!grappling)
            return;

        CancelInvoke(nameof(ExecuteGrapple));

        grappling = false;
        launched = false;

        pm.activeGrapple = false;

        grapplingCdTimer = grapplingCd;

       
    }

    public bool IsGrappling()
    {
        return grappling;
    }

    public Vector3 GetGrapplePoint()
    {
        return grapplePoint;
    }
}
