
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(PlayerMovement))]
// controls the grapple movement and line effect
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

    // grapple force
    public float grappleForce = 20f;
    public float maxGrappleForce = 40f;

    [Range(0f, 1f)]
    public float momentumRetention = 0.25f;

    // launch direction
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

    [Header("Grapple Audio")]
    public AudioClip grappleSound;



    // get the player components and set up the line
    private void Start()
    {
        pm = GetComponent<PlayerMovement>();
        rb = GetComponent<Rigidbody>();
        sm = GetComponent<SpeedManager>();

        grappleLine.positionCount = 2;
        grappleLine.enabled = false;
    }

    // count down the grapple cooldown
    private void Update()
    {
        if (grapplingCdTimer > 0f)
        {
            grapplingCdTimer -= Time.deltaTime;
        }
    }

    // called by unity's input system
    public void OnGrapple()
    {
        StartGrapple();
    }

    // check for a grapple point and start the grapple
    private void StartGrapple()
    {
        RaycastHit hit;

        // stop if there is no valid grapple point
        if (!FindGrapplePoint(out hit))
            return;

        grapplePoint = hit.point;

        grappling = true;
        pm.activeGrapple = true;

        // play the grapple animation and sound
        armsAnimator.SetTrigger("Grapple");
        pm.audioSource.PlayOneShot(grappleSound);
        // stop any old line animation
        if (lineCoroutine != null)
        {
            StopCoroutine(lineCoroutine);
        }

        lineCoroutine =
            StartCoroutine(GrappleLineAnimation());

    }
    // apply the grapple force to the player
    private void ExecuteGrapple()
    {
        if (!grappling)
            return;
        // get the direction towards the grapple point
        Vector3 grappleDirection =
            (grapplePoint - transform.position).normalized;

        // calculate the upward launch direction
        Vector3 launchDirection = Vector3.Slerp(
            grappleDirection,
            Vector3.up,
            grappleSlerp);

        // calculate the boosted grapple force
        float currentGrappleForce = sm.GetSpeed(
            grappleForce, maxGrappleForce);

        // enable normal gravity
        rb.useGravity = true;

        // keep grapple momentum
        pm.grappleMomentum = true;

        // temporarily ignore ground detection
        pm.grappleGroundTimer = pm.grappleGroundIgnoreTime;

        // retain some of the player's existing momentum
        rb.linearVelocity = rb.linearVelocity * momentumRetention;

        // launch the player
        rb.AddForce(
            launchDirection.normalized * currentGrappleForce,
            ForceMode.Impulse);

        StopGrapple();
    }


    // end the grapple and start the cooldown
    public void StopGrapple()
    {

        if (!grappling)
            return;

        grappling = false;

        pm.activeGrapple = false;

        grapplingCdTimer = grapplingCd;


    }

    // animate the grapple line
    private IEnumerator GrappleLineAnimation()
    {
        grappleLine.enabled = true;

        float timer = 0f;

        // extend the line towards the wall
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

        // make sure the line reaches the wall
        grappleLine.SetPosition(
            0, grappleLaunchPoint.position);

        grappleLine.SetPosition(
            1, grapplePoint);

        // launch the player using our existing code
        ExecuteGrapple();

        timer = 0f;

        // retract the line back towards the launcher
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

        // hide the line
        grappleLine.enabled = false;
        lineCoroutine = null;
    }

    // check if a valid grapple surface is in range
    private bool FindGrapplePoint(out RaycastHit hit)
    {
        hit = default;

        if (cam == null || grappling ||
            grapplingCdTimer > 0f || pm.dashing)
        {
            return false;
        }

        // detect grapple surfaces and obstacles
        if (Physics.Raycast(
            cam.position,
            cam.forward,
            out hit,
            maxGrappleDistance,
            whatIsGrappleable | grappleObstacles,
            QueryTriggerInteraction.Ignore))
        {
            // check whether the first object hit
            // is actually grappleable
            return (whatIsGrappleable.value &
                (1 << hit.collider.gameObject.layer)) != 0;
        }

        return false;
    }

    // tell the crosshair if grappling is available
    public bool CanGrapple()
    {
        RaycastHit hit;

        return FindGrapplePoint(out hit);
    }
}