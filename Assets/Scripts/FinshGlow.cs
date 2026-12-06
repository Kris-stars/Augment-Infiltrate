using UnityEngine;

// makes the finish zone glow and pulse
public class FinshGlow : MonoBehaviour
{
    public float pulseSpeed = 2f;
    public float minGlow = 1f;
    public float maxGlow = 5f;

    public Color glowColor = Color.green;

    private Material mat;

    // get the material used by the finish zone
    private void Start()
    {
        mat = GetComponent<Renderer>().material;
    }

    // update the glow every frame
    private void Update()
    {
        // create a pulse between zero and one
        float pulse = (Mathf.Sin(Time.time * pulseSpeed) + 1f) / 2f;

        // calculate the glow strength
        float glow = Mathf.Lerp(minGlow, maxGlow, pulse);

        // apply the glow colour to the material
        mat.SetColor("_EmissionColor", glowColor * glow);
    }
}
