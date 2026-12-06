using UnityEngine;

public class GhostTrail : MonoBehaviour
{
    public PlayerMovement pm;
    public GameObject ghostPrefab;
    public Transform playerModel;

    public float ghostInterval = 0.05f;
    public float ghostLifetime = 0.4f;

    private float ghostTimer;

    private void Update()
    {
        if (pm.dashing)
        {
            ghostTimer -= Time.deltaTime;

            if (ghostTimer <= 0f)
            {
                GameObject ghost = Instantiate(
                    ghostPrefab,
                    playerModel.position,
                    playerModel.rotation);

                Destroy(ghost, ghostLifetime);

                ghostTimer = ghostInterval;
            }
        }
        else
        {
            ghostTimer = 0f;
        }
    }
}
