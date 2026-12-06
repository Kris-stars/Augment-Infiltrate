using UnityEngine;

// controls throwing and recalling the disc
public class PlayerDiscThrower : MonoBehaviour
{
    [Header("Disc")]
    public GameObject discPrefab;
    public Transform throwOrigin;
    public float throwSpeed = 15f;

    [Header("Recall")]
    public float lookingAngle = 45f;

    [Header("Recall Visuals")]
    public LineRenderer discRecallLine;

    [Header("Camera")]
    public Transform playerCamera;

    private DiscController disc;



    // create and set up the player disc
    private void Start()
    {
        // create one disc
        GameObject newDisc = Instantiate(
            discPrefab,
            throwOrigin.position,
            throwOrigin.rotation
        );

        disc = newDisc.GetComponent<DiscController>();

        disc.Initialise(transform, throwOrigin);

        // start with the disc in the player's hand
        disc.SetHeld();

        // set up the recall line
        discRecallLine.positionCount = 2;
        discRecallLine.enabled = false;
    }

    // throw the disc if it is held
    public void ThrowDisc()
    {
        if (disc == null || !disc.IsHeld)
            return;

        if (playerCamera == null)
            return;

        // throw in the exact direction the camera is looking
        Vector3 throwDirection = playerCamera.forward;

        disc.Throw(throwDirection, throwSpeed);
    }

    // recall the disc if allowed
    public void RecallDisc()
    {
        if (CanRecallDisc())
        {
            disc.Recall();
        }
    }
    // check if the disc is in the player hand
    public bool IsDiscHeld()
    {
        return disc != null && disc.IsHeld;
    }

    // check if the player is looking at the disc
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

    // check if the disc can be recalled
    public bool CanRecallDisc()
    {
        if (disc == null)
            return false;

        if (disc.IsHeld)
            return false;

        if (disc.currentState ==
            DiscController.DiscState.Returning)
            return false;

        // check the player is looking at the disc
        if (!IsLookingAtDisc())
            return false;

        // check if a wall blocks the recall
        if (disc.IsDiscBlocked())
            return false;

        return true;
    }

    // update the recall line while the disc returns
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