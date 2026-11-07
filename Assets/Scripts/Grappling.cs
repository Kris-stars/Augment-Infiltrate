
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
    public float overshootYAxis = 2f;
    public float maxGrappleTime = 3f;
    public float grappleSpeedMultiplier = 2f;

    [Header("Cooldown")]
    public float grapplingCd = 2f;

    private float grapplingCdTimer;

    private PlayerMovement pm;
    private Rigidbody rb;

    private Vector3 grapplePoint;

    private bool grappling;
    private bool launched;
    private float launchTime;

    private void Start()
    {
        pm = GetComponent<PlayerMovement>();
        rb = GetComponent<Rigidbody>();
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
            Debug.LogWarning("Grapple camera is missing!");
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
            Debug.Log("No grappleable surface found.");
            return;
        }

        grapplePoint = hit.point;
        grappling = true;
        launched = false;

        // Temporarily stop player movement.
        pm.activeGrapple = true;

        rb.linearVelocity = Vector3.zero;

        Invoke(nameof(ExecuteGrapple), grappleDelayTime);
    }

    private void ExecuteGrapple()
    {
        if (!grappling)
            return;

        Vector3 startPoint = transform.position;

        float highestY = Mathf.Max(
            startPoint.y,
            grapplePoint.y
        ) + overshootYAxis;

        float trajectoryHeight = highestY - startPoint.y;

        Vector3 launchVelocity = CalculateJumpVelocity(
            startPoint,
            grapplePoint,
            trajectoryHeight
        );

        rb.useGravity = true;
        rb.linearVelocity = launchVelocity;

        launched = true;
        launchTime = Time.time;

        Debug.Log("Grapple launched!");
    }

    private Vector3 CalculateJumpVelocity(
        Vector3 startPoint,
        Vector3 endPoint,
        float trajectoryHeight)
    {
        float gravity = -Physics.gravity.y;

        float displacementY = endPoint.y - startPoint.y;

        Vector3 displacementXZ = new Vector3(
            endPoint.x - startPoint.x,
            0f,
            endPoint.z - startPoint.z
        );

        float velocityY = Mathf.Sqrt(
            2f * gravity * trajectoryHeight
        );

        float timeUp = velocityY / gravity;

        float fallHeight = trajectoryHeight - displacementY;

        float timeDown = Mathf.Sqrt(
            2f * fallHeight / gravity
        );

        float totalTime = timeUp + timeDown;

        Vector3 velocityXZ = displacementXZ / totalTime;

        return velocityXZ + Vector3.up * velocityY;
    }

    private void OnCollisionEnter(Collision collision)
    {
        //if (!grappling || !launched)
        //    return;

        //// Ignore collisions for the first 0.5 seconds.
        //if (Time.time - launchTime < 0.5f)
        //    return;

        //// Only stop if we land on a surface below us.
        //foreach (ContactPoint contact in collision.contacts)
        //{
        //    if (contact.normal.y > 0.5f)
        //    {
        //        StopGrapple();
        //        return;
        //    }
        //}
    }

    public void StopGrapple()
    {
        Debug.Log("STOP GRAPPLE WAS CALLED!");
        if (!grappling)
            return;

        CancelInvoke(nameof(ExecuteGrapple));

        grappling = false;
        launched = false;

        pm.activeGrapple = false;

        grapplingCdTimer = grapplingCd;

        Debug.Log("Grapple finished!");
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
