using UnityEngine;

// creates a ghost trail when the player dashes
public class GhostTrail : MonoBehaviour
{
    // references for the ghost effect
    public PlayerMovement pm;
    public GameObject ghostPrefab;
    public Transform playerModel;

    // time between ghosts and how long they last
    public float ghostInterval = 0.05f;
    public float ghostLifetime = 0.4f;

    private float ghostTimer;

    // update the ghost trail each frame
    private void Update()
    {
        if (pm.dashing)
        {
            // count down to the next ghost
            ghostTimer -= Time.deltaTime;

            if (ghostTimer <= 0f)
            {
                // spawn a ghost at the player model
                GameObject ghost = Instantiate(
                    ghostPrefab,
                    playerModel.position,
                    playerModel.rotation);

                // remove the ghost after its lifetime
                Destroy(ghost, ghostLifetime);

                ghostTimer = ghostInterval;
            }
        }
        else
        {
            // reset the timer when not dashing
            ghostTimer = 0f;
        }
    }
}
