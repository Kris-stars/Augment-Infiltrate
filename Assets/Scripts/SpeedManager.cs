using UnityEngine;

public class SpeedManager : MonoBehaviour
{
    [Header("Speed Boost")]
    [Range(0f, 1f)]
    public float speedBoost = 0f;

    public float boostPerKill = 0.2f;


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
    }

    // Calculate the current movement speed
    public float GetSpeed(float minSpeed, float maxSpeed)
    {
        return Mathf.Lerp(minSpeed, maxSpeed, speedBoost);
    }
}