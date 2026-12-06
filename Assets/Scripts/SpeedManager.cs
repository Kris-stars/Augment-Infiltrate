using UnityEngine;
using UnityEngine.UI;
using TMPro;

// controls the player speed boost and its display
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

    [Header("Damage Audio")]
    public AudioSource audioSource;
    public AudioClip playerHitSound;

    [Header("Boost Audio")]
    public AudioClip boostSound;

    // update the boost timer and ui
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

        // update the boost bar
        if (speedBoostBar != null)
        {
            speedBoostBar.value = speedBoost;
        }
        // show the boost as a percentage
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
        audioSource.PlayOneShot(boostSound);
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

    // reduce the boost when the player gets hit
    public void TakeHit(float boostLoss)
    {
        audioSource.PlayOneShot(playerHitSound);
        speedBoost -= boostLoss;

        if (speedBoost < 0f)
        {
            speedBoost = 0f;
        }
    }

    // calculate the current movement speed
    public float GetSpeed(float minSpeed, float maxSpeed)
    {
        return Mathf.Lerp(minSpeed, maxSpeed, speedBoost);
    }

    // change the boost bar colour based on the boost level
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