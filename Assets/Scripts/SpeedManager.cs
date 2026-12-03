using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SpeedManager : MonoBehaviour
{
    [Header("Speed Boost")]
    [Range(0f, 1f)]
    public float speedBoost = 0f;

    public float boostPerKill = 0.2f;

    public float boostDelay = 5f;
    public float boostDecreaseRate = 0.05f;

    private float boostTimer = 0f;

    [Header("UI")]
    public Slider speedBoostBar;
    public TextMeshProUGUI speedBoostText;
    public Image speedBoostFill;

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

        if (speedBoostBar != null)
        {
            speedBoostBar.value = speedBoost;
        }
        if (speedBoostText != null)
        {
            speedBoostText.text =
                (speedBoost * 100f).ToString("F0") + "%";
        }

        UpdateBoostColour();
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

    public void TakeHit(float boostLoss)
    {
        speedBoost -= boostLoss;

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

    private void UpdateBoostColour()
    {
        if (speedBoostFill == null)
            return;

        if (speedBoost >= 1f)
        {
            speedBoostFill.color = Color.blue;
        }
        else if (speedBoost >= 0.75f)
        {
            speedBoostFill.color = Color.green;
        }
        else if (speedBoost >= 0.5f)
        {
            speedBoostFill.color = Color.yellow;
        }
        else if (speedBoost >= 0.25f)
        {
            speedBoostFill.color = Color.red;
        }
        else
        {
            speedBoostFill.color = Color.black;
        }
    }
}