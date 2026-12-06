
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(PlayerMovement))]
public class Grappling : MonoBehaviour
{
    [Header("References")]
    public Transform cam;
    public LayerMask whatIsGrappleable;
    public LayerMask grappleObstacles;

    [Header("Grapple Visuals")]
    public Transform grappleLaunchPoint;
    public LineRenderer grappleLine;

    public float retractTime = 0.15f;

    private Coroutine lineCoroutine;

    [Header("Grappling")]
    public float maxGrappleDistance = 30f;
    public float grappleDelayTime = 0.2f;

    // Grapple force
    public float grappleForce = 20f;
    public float maxGrappleForce = 40f;

    [Range(0f, 1f)]
    public float momentumRetention = 0.25f;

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

    public Animator armsAnimator;



    private void Start()
    {
        pm = GetComponent<PlayerMovement>();
        rb = GetComponent<Rigidbody>();
        sm = GetComponent<SpeedManager>();

        grappleLine.positionCount = 2;
        grappleLine.enabled = false;
    }

    private void Update()
    {
        if (grapplingCdTimer > 0f)
        {
            grapplingCdTimer -= Time.deltaTime;
        }
    }

    // Called by Unity's Input System.
    public void OnGrapple()
    {
        StartGrapple();
    }

    private void StartGrapple()
    {
        RaycastHit hit;

        if (!FindGrapplePoint(out hit))
            return;

        grapplePoint = hit.point;

        grappling = true;
        pm.activeGrapple = true;

        armsAnimator.SetTrigger("Grapple");

        if (lineCoroutine != null)
        {
            StopCoroutine(lineCoroutine);
        }

        lineCoroutine =
            StartCoroutine(GrappleLineAnimation());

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

        // Temporarily ignore ground detection
        pm.grappleGroundTimer = pm.grappleGroundIgnoreTime;

        // Retain some of the player's existing momentum
        rb.linearVelocity = rb.linearVelocity * momentumRetention;

        // Launch the player
        rb.AddForce(
            launchDirection.normalized * currentGrappleForce,
            ForceMode.Impulse);

        StopGrapple();
    }


    public void StopGrapple()
    {

        if (!grappling)
            return;

        grappling = false;

        pm.activeGrapple = false;

        grapplingCdTimer = grapplingCd;


    }

    private IEnumerator GrappleLineAnimation()
    {
        grappleLine.enabled = true;

        float timer = 0f;

        // Extend the line towards the wall
        while (timer < grappleDelayTime)
        {
            timer += Time.deltaTime;

            float t = Mathf.Clamp01(
                timer / grappleDelayTime);

            Vector3 start = grappleLaunchPoint.position;

            Vector3 end = Vector3.Lerp(
                start, grapplePoint, t);

            grappleLine.SetPosition(0, start);
            grappleLine.SetPosition(1, end);

            yield return null;
        }

        // Make sure the line reaches the wall
        grappleLine.SetPosition(
            0, grappleLaunchPoint.position);

        grappleLine.SetPosition(
            1, grapplePoint);

        // Launch the player using our existing code
        ExecuteGrapple();

        timer = 0f;

        // Retract the line back towards the launcher
        while (timer < retractTime)
        {
            timer += Time.deltaTime;

            float t = Mathf.Clamp01(
                timer / retractTime);

            Vector3 start = grappleLaunchPoint.position;

            Vector3 end = Vector3.Lerp(
                grapplePoint, start, t);

            grappleLine.SetPosition(0, start);
            grappleLine.SetPosition(1, end);

            yield return null;
        }

        // Hide the line
        grappleLine.enabled = false;
        lineCoroutine = null;
    }

    private bool FindGrapplePoint(out RaycastHit hit)
    {
        hit = default;

        if (cam == null || grappling ||
            grapplingCdTimer > 0f || pm.dashing)
        {
            return false;
        }

        // Detect grapple surfaces and obstacles
        if (Physics.Raycast(
            cam.position,
            cam.forward,
            out hit,
            maxGrappleDistance,
            whatIsGrappleable | grappleObstacles,
            QueryTriggerInteraction.Ignore))
        {
            // Check whether the first object hit
            // is actually grappleable
            return (whatIsGrappleable.value &
                (1 << hit.collider.gameObject.layer)) != 0;
        }

        return false;
    }

    public bool CanGrapple()
    {
        RaycastHit hit;

        return FindGrapplePoint(out hit);
    }
}
