using UnityEngine;

public class SpeedManager : MonoBehaviour
{
    [Header("Speed Boost")]
    [Range(0f, 1f)]
    public float speedBoost = 0f;

    public float boostPerKill = 0.2f;

    public float boostDelay = 5f;
    public float boostDecreaseRate = 0.05f;

    private float boostTimer = 0f;

    private void Update()
    {
        // decrease the speed boost over time
        if (boostTimer > 0f)
        {
            boostTimer -= Time.deltaTime;
        }
        else
        {
            speedBoost -= boostDecreaseRate * Time.deltaTime;
            // stop the boost going below the minimum
            if (speedBoost < 0f)
            {
                speedBoost = 0f;
            }
        }
    }


    // increase the speed boost when killing an enemy
    public void AddKill()
    {
        speedBoost += boostPerKill;

        // stop the boost going above the maximum
        if (speedBoost > 1f)
        {
            speedBoost = 1f;
        }

        // stop the boost going below the minimum
        if (speedBoost < 0f)
        {
            speedBoost = 0f;
        }

        boostTimer = boostDelay;
    }

    // Calculate the current movement speed
    public float GetSpeed(float minSpeed, float maxSpeed)
    {
        return Mathf.Lerp(minSpeed, maxSpeed, speedBoost);
    }
}