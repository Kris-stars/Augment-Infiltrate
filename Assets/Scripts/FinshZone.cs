using UnityEngine;

public class FinshZone : MonoBehaviour
{
    public PlayerMovement playersTimer;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playersTimer.StopTimer();

        }
    }
}
