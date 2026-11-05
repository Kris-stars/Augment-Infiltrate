using UnityEngine;

public class PlayerDiscThrower : MonoBehaviour
{
    [Header("Disc")]
    public GameObject discPrefab;
    public Transform throwOrigin;
    public float throwSpeed = 15f;

    [Header("Recall")]
    public float lookingAngle = 45f;

    [Header("Camera")]
    public Transform playerCamera;

    private DiscController disc;

    private Vector3 facingDirection = Vector3.forward;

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
    }

    public void SetFacingDirection(Vector3 direction)
    {
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            facingDirection = direction.normalized;
        }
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
        if (disc == null || !disc.IsStuck)
            return;

        if (IsLookingAtDisc())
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
        Vector3 directionToDisc =
            (disc.transform.position - transform.position).normalized;

        float angle = Vector3.Angle(
            facingDirection,
            directionToDisc
        );

        return angle <= lookingAngle;
    }
}
