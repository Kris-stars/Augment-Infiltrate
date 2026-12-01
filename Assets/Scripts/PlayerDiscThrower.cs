using UnityEngine;

public class PlayerDiscThrower : MonoBehaviour
{
    [Header("Disc")]
    public GameObject discPrefab;
    public Transform throwOrigin;
    public float throwSpeed = 15f;

    [Header("Recall")]
    public float lookingAngle = 45f;

    public LayerMask recallObstacles;

    [Header("Recall Visuals")]
    public LineRenderer discRecallLine;

    [Header("Camera")]
    public Transform playerCamera;

    private DiscController disc;

    

    private void Start()
    {
        // Create one disc.
        GameObject newDisc = Instantiate(
            discPrefab,
            throwOrigin.position,
            throwOrigin.rotation
        );

        disc = newDisc.GetComponent<DiscController>();

        disc.Initialise(transform, throwOrigin);

        // Start with the disc in the player's hand.
        disc.SetHeld();

        discRecallLine.positionCount = 2;
        discRecallLine.enabled = false;
    }


    public void ThrowDisc()
    {
        if (disc == null || !disc.IsHeld)
            return;

        if (playerCamera == null)
            return;

        // Throw in the exact direction the camera is looking.
        Vector3 throwDirection = playerCamera.forward;

        disc.Throw(throwDirection, throwSpeed);
    }

    public void RecallDisc()
    {
        if (CanRecallDisc())
        {
            disc.Recall();
        }
    }
    public bool IsDiscHeld()
    {
        return disc != null && disc.IsHeld;
    }

    private bool IsLookingAtDisc()
    {
        if (disc == null || playerCamera == null)
            return false;

        Vector3 directionToDisc =
            (disc.transform.position - playerCamera.position).normalized;

        float angle = Vector3.Angle(
            playerCamera.forward,
            directionToDisc
        );

        return angle <= lookingAngle;
    }

    private bool IsDiscBlocked()
    {
        if (disc == null)
            return true;

        Vector3 start = throwOrigin.position;

        Vector3 direction =
            disc.transform.position - start;

        float distance = direction.magnitude;

        // Check whether a wall is between us and the disc
        return Physics.Raycast(
            start,
            direction.normalized,
            Mathf.Max(0f, distance - 0.05f),
            recallObstacles,
            QueryTriggerInteraction.Ignore
        );
    }

    public bool CanRecallDisc()
    {
        if (disc == null)
            return false;

        if (disc.IsHeld)
            return false;

        if (disc.currentState ==
            DiscController.DiscState.Returning)
            return false;

        if (!IsLookingAtDisc())
            return false;

        if (IsDiscBlocked())
            return false;

        return true;
    }

    private void LateUpdate()
    {
        if (disc != null &&
            disc.currentState ==
            DiscController.DiscState.Returning)
        {
            discRecallLine.enabled = true;

            discRecallLine.SetPosition(
                0, throwOrigin.position);

            discRecallLine.SetPosition(
                1, disc.transform.position);
        }
        else
        {
            discRecallLine.enabled = false;
        }
    }


}
