using UnityEngine;

// changes the speed lines based on the speed boost
public class SpeedLines : MonoBehaviour
{
    [Header("References")]
    public SpeedManager speedManager;
    public ParticleSystem speedParticles;

    [Header("Particle Settings")]
    public float minSpeed = 1f;
    public float maxSpeed = 8f;

    public float minEmission = 5f;
    public float maxEmission = 80f;

    public float minLength = 5f;
    public float maxLength = 25f;

    // update the particle effects every frame
    private void Update()
    {
        // get the current speed boost
        float boost = speedManager.speedBoost;

        // get the particle settings
        var main = speedParticles.main;
        var emission = speedParticles.emission;

        // get the particle renderer
        ParticleSystemRenderer particleRenderer =
            speedParticles.GetComponent<ParticleSystemRenderer>();

        // increase the speed of the particles
        main.startSpeed =
            Mathf.Lerp(minSpeed, maxSpeed, boost);

        // increase how many particles spawn
        emission.rateOverTime =
            Mathf.Lerp(minEmission, maxEmission, boost);

        // increase the length of the particles
        particleRenderer.lengthScale =
            Mathf.Lerp(minLength, maxLength, boost);

        // play the particles when we have a speed boost
        if (boost > 0f)
        {
            if (!speedParticles.isPlaying)
            {
                speedParticles.Play();
            }
        }
        else
        {
            if (speedParticles.isPlaying)
            {
                speedParticles.Stop();
            }
        }
    }
}
